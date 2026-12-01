#!/usr/bin/env python3
"""Open a private fixture desktop with a user-owned Unix VNC socket."""

import argparse
from contextlib import contextmanager
from hashlib import sha256
import os
from pathlib import Path
import select
import shlex
import shutil
import struct
import subprocess


def runtime_env(stage, profile):
    profile.mkdir(mode=0o700)
    env = {key: value for key, value in os.environ.items()
           if not key.startswith(("DOTNET_", "COREHOST_", "NUGET_"))}
    env["LD_LIBRARY_PATH"] = str(stage / "desktop-lib/usr/lib/x86_64-linux-gnu")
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
    return env


@contextmanager
def owned_process(argv, cwd, env, logfile):
    arguments = [os.fsencode(argument) for argument in argv]
    command_hash = sha256(b"\0".join(arguments)).hexdigest()
    with logfile.open("x") as log:
        print(f"cwd={cwd}\nargv.sha256={command_hash}\n{shlex.join(map(os.fsdecode, arguments))}", file=log, flush=True)
        process = subprocess.Popen(argv, cwd=cwd, env=env, stdout=log, stderr=subprocess.STDOUT)
        try:
            yield process
        finally:
            stop(process)
            print(f"pid={process.pid} exit={process.returncode}", file=log, flush=True)


def stop(process):
    if process.poll() is None:
        process.terminate()
        try:
            process.wait(timeout=5)
        except subprocess.TimeoutExpired:
            process.kill()
            process.wait(timeout=5)


@contextmanager
def private_display(stage, room, env):
    auth = room / "Xauthority"
    socket = room / "viewer.sock"
    fields = (b"", b"", b"MIT-MAGIC-COOKIE-1", os.urandom(16))
    with os.fdopen(os.open(auth, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600), "wb") as stream:
        stream.write(struct.pack(">H", 65535))
        for field in fields:
            stream.write(struct.pack(">H", len(field)) + field)
    env["XAUTHORITY"] = str(auth)

    reader, writer = os.pipe()
    command = [
        str(stage / "desktop-lib/usr/bin/Xtigervnc"), "-displayfd", str(writer), "-auth", str(auth),
        "-geometry", "1440x990", "-depth", "24", "-nolisten", "tcp",
        "-rfbport", "-1", "-rfbunixpath", str(socket), "-rfbunixmode", "0600",
        "-SecurityTypes", "None",
    ]
    try:
        with (room / "display.log").open("x") as log:
            print(shlex.join(command), file=log, flush=True)
            server = subprocess.Popen(command, pass_fds=(writer,), env=env, stdout=log, stderr=subprocess.STDOUT)
    finally:
        os.close(writer)
    try:
        with os.fdopen(reader, "rb") as pipe:
            if not select.select([pipe], [], [], 10)[0] or not (display := pipe.readline().strip()):
                raise RuntimeError(f"Private X11 failed. See {room / 'display.log'}.")
        env["DISPLAY"] = f":{int(display)}"
        if not socket.is_socket() or socket.stat().st_mode & 0o777 != 0o600:
            raise RuntimeError("Expected the VNC listener to be an owner-only Unix socket.")
        print(f"private X11 display={env['DISPLAY']} pid={server.pid} viewer={socket}", flush=True)
        yield socket
    finally:
        stop(server)
        with (room / "display.log").open("a") as log:
            print(f"pid={server.pid} exit={server.returncode}", file=log)


def protected_export(stage, checkout, install, cwd, profile, auth, *args, output=None):
    source_paths = [
        root / relative
        for root in (checkout, stage / "source")
        for relative in ("content/fixture/duel.json", "MythicDuel.Godot/FixtureLive/FixtureLive.tscn")
    ]
    if not all(path.is_file() for path in source_paths):
        raise RuntimeError("Expected both real source roots for the isolation check.")
    rules = {
        Path("/usr"): "execute,read-file,read-dir",
        Path("/etc"): "read-file,read-dir",
        Path("/dev"): "read-file,read-dir,write-file",
        Path("/proc"): "read-file,read-dir",
        Path("/sys"): "read-file,read-dir",
        Path("/run"): "read-file,read-dir",
        Path("/tmp/.X11-unix"): "read-dir",
        stage / "desktop-lib": "read-file,read-dir",
        cwd: "read-dir",
        install: "execute,read-file,read-dir",
        profile: "read-file,read-dir,write-file,make-dir,make-reg,remove-file,truncate",
        Path(auth): "read-file",
    }
    if output is not None:
        rules[output] = "read-file,read-dir,write-file,make-reg,remove-file,truncate"
    wrapper = ["setpriv", "--nnp", "--landlock-access", "fs"]
    for path, rights in rules.items():
        wrapper.extend(("--landlock-rule", f"path-beneath:{rights}:{path}"))
    return [
        *wrapper, "/bin/bash", "-ec",
        'for asset in "${@:1:4}"; do if cat "$asset" >/dev/null; then exit 2; fi; done; shift 4; exec "$@"',
        "_", *source_paths, install / "fixture.x86_64", "--display-driver", "x11", "--audio-driver", "Dummy",
        "--resolution", "1360x920", "--position", "20,20", *args,
    ]


def walkthrough():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("stage", type=Path)
    parser.add_argument("room", type=Path)
    parser.add_argument("checkout", type=Path)
    parser.add_argument("--diagnostics", action="store_true")
    args = parser.parse_args()
    stage = args.stage.resolve(strict=True)
    checkout = args.checkout.resolve(strict=True)
    room = args.room.resolve()
    room.mkdir(mode=0o700)
    install = room / "install"
    shutil.copytree(stage / "play", install)
    cwd = room / "work"
    cwd.mkdir()
    profile = room / "profile"
    env = runtime_env(stage, profile)
    try:
        with private_display(stage, room, env):
            flags = ("--", "--fixture-diagnostics") if args.diagnostics else ()
            command = protected_export(stage, checkout, install, cwd, profile, env["XAUTHORITY"], *flags)
            with owned_process(command, cwd, env, room / "game.log") as game:
                print(f"Game PID {game.pid}. Ctrl-C closes this private desktop.", flush=True)
                return game.wait()
    except KeyboardInterrupt:
        return 0


if __name__ == "__main__":
    raise SystemExit(walkthrough())
