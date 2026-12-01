"""Compare the shipped human console's opening at two private seeds."""

import difflib
import os
from pathlib import Path
import re
import selectors
import subprocess
import sys
import time


PROMPT = re.compile(rb"^Choose \S+ <number> or q\r?$", re.MULTILINE)


def capture(cli, package, seed, artifacts):
    args = ["dotnet", cli, "--mode", "fixture", "--package", package, "--seed", str(seed)]
    with subprocess.Popen(
        args, stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE
    ) as child, selectors.DefaultSelector() as reader:
        output = {"stdout": bytearray(), "stderr": bytearray()}
        reader.register(child.stdout, selectors.EVENT_READ, "stdout")
        reader.register(child.stderr, selectors.EVENT_READ, "stderr")

        def receive(timeout):
            ready = reader.select(timeout)
            for key, _ in ready:
                data = os.read(key.fd, 65536)
                if data:
                    output[key.data].extend(data)
                else:
                    reader.unregister(key.fileobj)
            return bool(ready)

        try:
            deadline = time.monotonic() + 15
            while not PROMPT.search(output["stdout"]):
                if not reader.get_map() or time.monotonic() >= deadline:
                    raise AssertionError(f"Fixture did not present an opening prompt at seed {seed}")
                receive(0.1)

            # Hold stdin open without sending input while both streams settle at the prompt.
            deadline = time.monotonic() + 2
            while receive(0.2):
                if time.monotonic() >= deadline:
                    raise AssertionError(f"Fixture did not settle at the opening prompt at seed {seed}")
            opening = {stream: bytes(data) for stream, data in output.items()}
            for stream, data in opening.items():
                (artifacts / f"seed-{seed}.opening.{stream}").write_bytes(data)
            assert child.poll() is None, f"Fixture exited before its first input at seed {seed}"

            child.stdin.write(b"q\n")
            child.stdin.close()
            deadline = time.monotonic() + 15
            while reader.get_map():
                if time.monotonic() >= deadline:
                    raise AssertionError(f"Fixture did not close on q at seed {seed}")
                receive(0.1)

            exit_code = child.wait(timeout=15)
            for stream, data in output.items():
                (artifacts / f"seed-{seed}.full.{stream}").write_bytes(data)
            assert exit_code == 0 and output["stdout"].endswith(b"Fixture closed by input.\n"), (
                f"Unexpected exit at seed {seed}: {exit_code}"
            )
            print(f"Seed {seed}: captured both channels before first input; q exited {exit_code}.")
            return opening
        finally:
            if child.poll() is None:
                child.kill()


def main():
    cli, package, artifact_path = sys.argv[1:]
    artifacts = Path(artifact_path)
    artifacts.mkdir()
    reference = capture(cli, package, 123, artifacts)
    changed = capture(cli, package, 124, artifacts)
    same = True
    for stream in reference:
        if reference[stream] == changed[stream]:
            print(f"Opening {stream} is byte-identical ({len(reference[stream])} bytes).")
        else:
            same = False
            sys.stdout.flush()
            sys.stdout.buffer.writelines(difflib.diff_bytes(
                difflib.unified_diff,
                reference[stream].splitlines(keepends=True),
                changed[stream].splitlines(keepends=True),
                f"seed-123.{stream}".encode(),
                f"seed-124.{stream}".encode(),
            ))
    return 0 if same else 1


if __name__ == "__main__":
    sys.exit(main())
