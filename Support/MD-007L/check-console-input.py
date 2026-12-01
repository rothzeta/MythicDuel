"""Exercise the shipped fixture CLI with automated external stdin."""

import queue
import re
import subprocess
import sys
import threading


def main():
    cli, package = sys.argv[1:]
    with subprocess.Popen(
        ["dotnet", cli, "--mode", "fixture", "--package", package, "--seed", "123"],
        stdin=subprocess.PIPE,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
        text=True,
    ) as child:
        lines = queue.Queue()

        def read_output():
            for line in child.stdout:
                lines.put(line.rstrip())
            lines.put(None)

        threading.Thread(target=read_output, daemon=True).start()

        def read_line():
            line = lines.get(timeout=15)
            assert line is not None, f"CLI exited early with {child.poll()}"
            print(line, flush=True)
            return line

        def send(line):
            print(f"External input: {line}", flush=True)
            child.stdin.write(line + "\n")
            child.stdin.flush()

        def prompt():
            transcript = []
            while True:
                line = read_line()
                match = re.fullmatch(r"Choose (\S+) <number> or q", line)
                if match:
                    return match[1], transcript
                transcript.append(line)

        def choose(token, prompt_lines, action):
            index, = (
                line.split(")", 1)[0].strip()
                for line in prompt_lines
                if line.endswith(f") {action}")
            )
            send(f"{token} {index}")
            next_token, output = prompt()
            statuses = [re.fullmatch(r"(command-\d+) (Queued|Committed)", line) for line in output]
            queued, committed = [status.groups() for status in statuses if status]
            assert queued == (committed[0], "Queued") and committed[1] == "Committed"
            assert next_token != token
            return next_token, output

        def check_pause(token):
            try:
                unexpected = lines.get(timeout=0.3)
            except queue.Empty:
                print(f"No output during 300 ms with stdin open at {token}.")
            else:
                raise AssertionError(f"CLI advanced without input: {unexpected}")

        try:
            token, output = prompt()
            check_pause(token)
            opening = token
            token, output = choose(token, output, "Play S1-C0001")
            assert any("Beings [Fixture Raider S1-C0001" in line for line in output)
            current_offers = output
            send(f"{opening} 1")
            same_token, output = prompt()
            assert same_token == token and output == ["Input did not match the current decision and choice number."]
            output = current_offers
            for action in ("Finish window", "Finish window", "Finish window", "Retain S1-C0004"):
                token, output = choose(token, output, action)
            assert "Turn 3 | active Seat1 | Main1" in output
            assert any("Beings [Fixture Raider S2-C0001" in line for line in output)

            # Reach a live defense by playing the physical package from a fresh session.
            # Only Seat1's commands are supplied here. Seat2 runs the shipped ranking.
            finish = "Finish window"
            plays = {
                3: ("Play S1-C0007", finish, finish, finish, "Retain S1-C0006"),
                6: (
                    "Play S1-C0010", "Play S1-C0006", finish, "Attack S2-C0010 with S1-C0007",
                    finish, finish, "Retain S1-C0011",
                ),
                8: (
                    "Play S1-C0001", "Play S1-C0011", finish, finish,
                    "Play S1-C0003", finish, "Retain S1-C0009",
                ),
                9: (finish, "Attack S2-C0007 with S1-C0011", finish, finish, "Retain S1-C0007"),
                11: (
                    "Play S1-C0001", "Play S1-C0007", finish, "Attack S2-C0001 with S1-C0010",
                    finish, "Play S1-C0012", finish, "Retain none",
                ),
                14: (
                    "Play S1-C0002", "Play S1-C0011", finish, "Attack S2-C0007 with S1-C0007",
                    "Attack S2-1 with S1-C0001", finish, "Play S1-C0004", "Play S1-C0008",
                    finish, "Retain S1-C0009",
                ),
            }
            for turn, actions in plays.items():
                assert f"Turn {turn} | active Seat1 | Main1" in output
                for action in actions:
                    token, output = choose(token, output, action)
                    if action == "Attack S2-1 with S1-C0001":
                        human_board, bot_board = boards(output)
                        assert "S2-1 10/10" in bot_board and "S1-C0001" not in human_board
                        print(f"Ranked defense kept S2-1 intact; Seat1 resumed at {token}.")

            assert "Turn 15 | active Seat2 | PendingDefense" in output
            assert "Pending attack S2-C0003 → S1-2" in output
            check_pause(token)
            token, output = choose(token, output, "Block with S1-C0012")
            human_board, bot_board = boards(output)
            assert "S1-2 10/10" in human_board and "Fixture Smith S1-C0012" in human_board
            assert "S2-C0003" not in bot_board
            send("q")
            assert read_line() == "Fixture closed by input."
            assert child.wait(timeout=15) == 0
        finally:
            if child.poll() is None:
                child.kill()


def boards(output):
    return tuple(
        next(line for line in output if line.startswith(f"{seat} |"))
        for seat in ("Seat1", "Seat2")
    )


if __name__ == "__main__":
    main()
