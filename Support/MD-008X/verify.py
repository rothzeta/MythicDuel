#!/usr/bin/env python3
"""Exercise the installed pair in private processes and compare the disk boundaries."""

from hashlib import sha256
import json
import os
from pathlib import Path
import re
import select
import shlex
import shutil
import struct
import subprocess
import sys


AUTHORITY = (
    "MythicDuel.App",
    "MythicDuel.Engine",
    "Raqia.Runtime",
    "Raqia.Runtime.Contracts",
    "Raqia.Kernel",
)
GODOT_DATA = "data_MythicDuel.Godot_linuxbsd_x86_64"


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def document(path):
    return json.loads(path.read_bytes())


def inventory(root):
    return {
        str(path.relative_to(root)): digest(path)
        for path in sorted(root.rglob("*"))
        if path.is_file()
    }


def require_equal(left, right):
    assert left.read_bytes() == right.read_bytes(), f"{left} differs from {right}"
    print(f"cmp {left} {right} sha256={digest(left)}", flush=True)


def validate_payload(managed, entry):
    deps = managed / f"{entry}.deps.json"
    config = managed / f"{entry}.runtimeconfig.json"
    graph = document(deps)
    target = graph["runtimeTarget"]["name"]
    assert target == ".NETCoreApp,Version=v10.0/linux-x64"
    libraries = graph["targets"][target]
    runtime = document(config)["runtimeOptions"]
    assert runtime["tfm"] == "net10.0" and "framework" not in runtime
    assert len(runtime["includedFrameworks"]) == 1
    framework = runtime["includedFrameworks"][0]
    assert framework["name"] == "Microsoft.NETCore.App"
    for name in (*AUTHORITY, entry):
        package, = (key for key in libraries if key.split("/", 1)[0] == name)
        assert f"{name}.dll" in libraries[package]["runtime"]
        print(f"dependency {deps} {package}", flush=True)
    for assets in libraries.values():
        for group in ("runtime", "native"):
            for declared in assets.get(group, {}):
                path = managed / Path(declared).name
                assert path.is_file() and path.stat().st_size > 0, f"missing managed payload {path}"
    for path in (deps, config, managed / "libhostfxr.so", managed / "libcoreclr.so"):
        print(f"payload {digest(path)} {path}", flush=True)
    return framework["version"]


def start_display(scratch, env):
    profile = scratch / "runtime-profile"
    for key, relative in (
        ("XDG_CONFIG_HOME", "config"),
        ("XDG_CACHE_HOME", "cache"),
        ("XDG_DATA_HOME", "data"),
        ("XDG_RUNTIME_DIR", "runtime"),
    ):
        directory = profile / relative
        directory.mkdir(mode=0o700)
        env[key] = str(directory)
    env["TMPDIR"] = env["XDG_RUNTIME_DIR"]
    auth = profile / "Xauthority"
    env["XAUTHORITY"] = str(auth)
    # A wildcard Xauthority record lets Xvfb choose the unused display number.
    with os.fdopen(os.open(auth, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600), "wb") as stream:
        stream.write(struct.pack(">H", 65535))
        for field in (b"", b"", b"MIT-MAGIC-COOKIE-1", os.urandom(16)):
            stream.write(struct.pack(">H", len(field)))
            stream.write(field)

    reader, writer = os.pipe()
    try:
        command = ["Xvfb", "-displayfd", str(writer), "-screen", "0", "1024x768x24",
                   "-nolisten", "tcp", "-auth", str(auth)]
        print(shlex.join(command), flush=True)
        with (scratch / "logs/xvfb.log").open("xb") as log:
            server = subprocess.Popen(command, pass_fds=(writer,), stdout=log, stderr=log)
    finally:
        os.close(writer)
    with os.fdopen(reader, "rb") as stream:
        try:
            readable, _, _ = select.select([stream], [], [], 10)
            assert readable, "Xvfb did not report a display"
            env["DISPLAY"] = f":{int(stream.readline())}"
            print(f"private display={env['DISPLAY']} pid={server.pid}", flush=True)
        except BaseException:
            server.terminate()
            server.wait()
            raise
    return server


def run_pair(scratch, checkout, env):
    staged = scratch / "export"
    godot = scratch / "relocated"
    sim = scratch / "sim"
    edited = scratch / "edited-export"
    shutil.copytree(godot, edited)
    staged_files = inventory(staged)
    relocated_files = inventory(godot)
    sim_files = inventory(sim)
    assert relocated_files == inventory(edited)
    assert staged_files.keys() == relocated_files.keys()
    assert all(staged_files[path] == relocated_files[path] for path in staged_files if path != "override.cfg")
    for label, files in (("export", staged_files), ("relocated", relocated_files), ("sim", sim_files)):
        (scratch / f"{label}.sha256").write_text(
            "".join(f"{checksum}  {name}\n" for name, checksum in files.items())
        )
        print(f"inventory {label} {len(files)} files {digest(scratch / f'{label}.sha256')}", flush=True)
    runtime = validate_payload(sim, "MythicDuel.Engine.Sim")
    assert runtime == validate_payload(godot / GODOT_DATA, "MythicDuel.Godot")
    executables = {sim: sim / "MythicDuel.Engine.Sim", godot: godot / "fixture.x86_64",
                   edited: edited / "fixture.x86_64"}
    originals = [
        root / relative
        for root in (checkout, scratch / "source")
        for relative in ("content/fixture/duel.json", "MythicDuel.Godot/Exchange/FixtureExchange.tscn")
    ]
    assert all(path.is_file() for path in originals)
    original_hashes = [digest(path) for path in originals]
    saves = scratch / "saves"
    saves.mkdir(mode=0o700)
    pids = set()

    def run(label, install, *args, input_file=None):
        output = saves / label
        output.mkdir(mode=0o700)
        cwd = scratch / "work" / label
        cwd.mkdir()
        command = [str(executables[install])]
        if install == sim:
            command += ["--mode", "fixture-exchange"]
            managed = sim
        else:
            command += ["--display-driver", "x11", "--audio-driver", "Dummy",
                        "--", "--fixture-exchange"]
            managed = install / GODOT_DATA
        command.extend(args)
        if input_file is not None:
            command.append(str(input_file))
        command.append(str(output))
        allowed = {
            Path("/usr"): "execute,read-file,read-dir",
            Path("/etc"): "read-file,read-dir",
            Path("/dev"): "read-file,read-dir,write-file",
            Path("/proc"): "read-file,read-dir",
            Path("/sys"): "read-file,read-dir",
            Path("/run"): "read-file,read-dir",
            Path("/tmp/.X11-unix"): "read-dir",
            (scratch / "desktop-lib").resolve(): "read-file,read-dir",
            cwd: "read-dir",
            install: "execute,read-file,read-dir",
            output: "read-file,read-dir,write-file,make-reg,remove-file,truncate",
            scratch / "runtime-profile": "read-file,read-dir,write-file,make-dir,make-reg,remove-file,truncate",
        }
        if input_file is not None:
            allowed[input_file] = "read-file"
        wrapper = ["setpriv", "--nnp", "--landlock-access", "fs"]
        for path, rights in allowed.items():
            wrapper += ["--landlock-rule", f"path-beneath:{rights}:{path}"]
        wrapper += [
            "/bin/bash", "-ec",
            'for asset in "${@:1:4}"; do if cat "$asset" >/dev/null; then exit 2; fi; done; shift 4; exec "$@"',
            "_", *map(str, originals),
        ]
        argv = wrapper + command
        command_hash = sha256(b"\0".join(map(os.fsencode, argv))).hexdigest()
        log_path = scratch / "logs" / f"{label}.log"
        with log_path.open("x") as log:
            log.write(f"cwd={cwd}\nargv.sha256={command_hash}\n{shlex.join(argv)}\n")
            log.flush()
            result = subprocess.run(argv, cwd=cwd, env=env, stdout=log, stderr=subprocess.STDOUT, timeout=40)
            log.write(f"exit={result.returncode}\n")
        result.check_returncode()
        raw = log_path.read_text()
        assert raw.count("Permission denied") >= 4
        assert all(f"{path}:" in raw for path in originals)
        assert re.search(r"^MD-008X PASS ", raw, re.MULTILINE)
        if install != sim:
            assert "Godot Engine v4.7.2.stable.mono.official.ed1daf0bf " in raw
            assert re.search(r"^godot=.* display=X11$", raw, re.MULTILINE)
        pid = int(re.search(r"^host=\w+ pid=(\d+)", raw, re.MULTILINE)[1])
        assert pid not in pids
        pids.add(pid)
        identity = document(output / "identity.json")
        assert identity["Runtime"] == f".NET {runtime}"
        assert identity["Identity"]["RuntimeTarget"] == "net10.0"
        assert identity["Architecture"] == "X64"
        assert identity["PackageFiles"] == inventory(install / "content/fixture")
        for name in AUTHORITY:
            dll = f"{name}.dll"
            expected = digest(godot / GODOT_DATA / dll)
            assert identity["Assemblies"][dll] == digest(managed / dll) == expected
            assert re.search(rf"^loaded \S+ {expected} {re.escape(str(managed / dll))}$", raw, re.MULTILINE)
        print(f"{label} pid={pid} exit=0 argv.sha256={command_hash} log.sha256={digest(log_path)}", flush=True)
        return output

    assert not os.path.samefile(sim / "content/fixture/duel.json", godot / "content/fixture/duel.json")
    sim_id = run("sim-identify", sim, "identify") / "identity.json"
    godot_id = run("godot-identify", godot, "identify") / "identity.json"
    require_equal(sim_id, godot_id)
    identity = document(sim_id)
    assert identity["RaiderAttack"] == 3
    for origin, reader, prefix, answer in (
        (sim, godot, "sim-to-godot", "block-b"),
        (godot, sim, "godot-to-sim", "pass"),
    ):
        control = run(f"{prefix}-control", origin, "control", answer)
        require_equal(sim_id, control / "identity.json")
        for split in ("pending", "queued"):
            input_file = control / f"{split}.json"
            checksum = digest(input_file)
            restore = run(f"{prefix}-{split}", reader, "restore", split, answer, input_file=input_file)
            assert digest(input_file) == checksum
            require_equal(sim_id, restore / "identity.json")
            for artifact in ("queued-views.json", "continuation.txt", "future.json"):
                require_equal(control / artifact, restore / artifact)
            if split == "pending":
                require_equal(control / "pending-views.json", restore / "pending-views.json")

    before = run("edit-baseline", edited, "identify")
    require_equal(sim_id, before / "identity.json")
    definition = "content/fixture/duel.json"
    edit = edited / definition
    old = edit.read_bytes()
    marker = b'"name": "Fixture Raider", "attack": 3'
    assert old.count(marker) == 1
    edit.write_bytes(old.replace(marker, marker[:-1] + b"4"))
    edited_files = inventory(edited)
    assert relocated_files.keys() == edited_files.keys()
    assert [name for name in relocated_files if relocated_files[name] != edited_files[name]] == [definition]
    print(f"edited only {definition} {relocated_files[definition]} -> {edited_files[definition]}", flush=True)
    prior_files = inventory(saves)
    source = saves / "sim-to-godot-control/pending.json"
    refusal = run("edit-refusal", edited, "refuse", input_file=source)
    changed = document(refusal / "identity.json")
    assert changed["Identity"] != identity["Identity"]
    assert changed["CompiledSetup"] != identity["CompiledSetup"] and changed["RaiderAttack"] == 4
    assert changed["PackageFiles"]["package.json"] == identity["PackageFiles"]["package.json"]
    require_equal(refusal / "before-refusal.json", refusal / "after-refusal.json")
    assert all(digest(saves / path) == checksum for path, checksum in prior_files.items())
    assert inventory(godot) == relocated_files and inventory(staged) == staged_files and inventory(sim) == sim_files
    assert inventory(edited) == edited_files and [digest(path) for path in originals] == original_hashes
    print("Both installed directions matched. Original packages, stages and prior saves verified.", flush=True)


if __name__ == "__main__":
    scratch, checkout = (Path(arg).resolve(strict=True) for arg in sys.argv[1:])
    os.umask(0o077)
    env = {key: value for key, value in os.environ.items()
           if not key.startswith(("DOTNET_", "COREHOST_", "NUGET_"))}
    env["LD_LIBRARY_PATH"] = str(scratch / "desktop-lib/usr/lib/x86_64-linux-gnu")
    server = start_display(scratch, env)
    try:
        run_pair(scratch, checkout, env)
    finally:
        server.terminate()
        server.wait(timeout=5)
