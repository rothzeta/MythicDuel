# MD-007D fixture defense continuation

From the repository root, with SDK 10.0.401 and the pinned Raqia checkout:

```sh
bash Support/MD-007D/verify.sh
```

The script builds once and creates two identical copies of `content/fixture`
in private scratch. It prints the scratch path and leaves the build, saves, and
process observations there. Each restore uses the same build with its own
working directory. The trace records its exact invocation.

## Position and inputs

The driver starts with seed 123 and uses the real package to allocate the
24 cards and six Shrines. It arranges a controlled turn-five Seat2 Retain.
Every card keeps its owner and definition. Entry turns follow the initiative
schedule. The fixture owner validates the prepared state on restore.

| Seat | Battlefield before turn six | Other preconditions |
| --- | --- | --- |
| Seat1 | X is Raider `S1-C0001`, entered turn 1. Y is Lookout `S1-C0003`, entered turn 3. | Two personal turns, two Offerings, empty Hand, five Deck cards, five Discard cards. |
| Seat2 | A is Warden `S2-C0002`, entered turn 2. B is Smith `S2-C0004`, entered turn 4. C is exhausted Lookout `S2-C0005`, entered turn 4. | Three personal turns, one Offering, five Hand cards, empty Deck, four Discard cards. Only Shrine `S2-1` has damage (4). |

Take the other cards from the original Hand followed by Deck, in order.
Fill the indicated Hand and Deck, then put the remainder in Discard. Keep
all Being damage zero and all Beings except C ready. After the setup, the
following actions all use the real bound actor and one host step per command.

| Seat and key | Token | Action |
| --- | --- | --- |
| Seat2 `command-1` | `d-12` | Retain `S2-C0001`. Seat1 starts turn six with three Offerings and five cards. |
| Seat1 `command-1` | `d-13` | Advance Main1 to Combat and open two Assault slots. |
| Seat1 `command-2` | `d-14` | Declare X against Shrine `S2-1`. This publishes the pending split. |
| Seat2 `command-2` | `d-15` | Block with A, Block with B, or Pass. Save after observing Queued and before stepping for the queued split. |
| Seat1 `command-3` | `d-16` | Advance Combat to Main2. |
| Seat1 `command-4` | `d-17` | Advance Main2 to Retain. |
| Seat1 `command-5` | `d-18` | Retain `S1-C0002`. Seat2 starts turn seven and recycles its Discard into the empty Deck with the owned PCG stream. |
| Seat2 `command-3` | `d-19` | Play `S2-C0001`. This is the defender's first new command after its reply. |

The [independent defense oracle](../../reports/adoption/reference/fixture/README.md#prepared-defense)
supplies the attack, readiness, damage, payment and target expectations.
The real preceding Retain and turn entry refresh Seat1 to three Offerings.
The combat checks require all three to remain available.

## Replay inputs

`pending.json` is common to the three replies. Select a reply on the command
line for that split. Each `*-queued.json` has already admitted its named
reply. Use a fresh working directory and output name for each invocation:

```sh
dotnet /absolute/path/FixtureDefenseCheck.dll resume pending block-a \
    /absolute/path/fixture /absolute/path/pending.json /absolute/path/successor.json

dotnet /absolute/path/FixtureDefenseCheck.dll resume queued block-b \
    /absolute/path/fixture /absolute/path/block-b-queued.json /absolute/path/successor.json
```

Use the exact recorded authoritative binary and package bytes for archived
checkpoints. Regenerate them with the runtime artifacts selected for the later
headless/export exchange. The prepared turn-five state is a scenario input.
The defense, its queued command, the turn-seven shuffle and the successor
come from runtime transitions. See the [handoff](../../reports/adoption-campaign/M1/MD-007D.md)
for the recorded build, trace, and saves.
