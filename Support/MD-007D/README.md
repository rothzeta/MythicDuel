# MD-007D fixture defense continuation

From the repository root, with SDK 10.0.401 and the pinned Raqia checkout:

```sh
bash Support/MD-007D/verify.sh
```

The script builds once and creates two identical copies of `content/fixture`
in private scratch. It prints the scratch path and leaves the build, saves,
and process observations there. Each restore uses the same build and has
its own working directory.

## Legal opening

The driver starts a new seed-123 duel on the physical package. It reaches
the turn-nine declaration using only commands offered by the bound actors.
For each turn in the table, play the listed card in Main1 if applicable, then
Advance through Main1, Combat, and Main2. Use the listed Retain in End.

| Turn | Active seat | Play and available Offerings | Retained card |
| --- | --- | --- | --- |
| 1 | Seat1 | X, Raider `S1-C0001`, costs 1 of 1 | `S1-C0003` |
| 2 | Seat2 | No Play, 1 available | `S2-C0002` |
| 3 | Seat1 | Y, Lookout `S1-C0003`, costs 1 of 2 | `S1-C0007` |
| 4 | Seat2 | A, Warden `S2-C0002`, costs 2 of 2 | `S2-C0009` |
| 5 | Seat2 | B, Smith `S2-C0009`, costs 2 of 3 | `S2-C0010` |
| 6 | Seat1 | No Play, 3 available | `S1-C0007` |
| 7 | Seat2 | C, Lookout `S2-C0005`, costs 1 of 4 | `S2-C0010` |
| 8 | Seat1 | No Play, 4 available | `S1-C0007` |

The driver checks that each paid Play takes the active Hand from five
cards to four, charges the printed price, and enters the Being exhausted
on that turn. It checks the Hand when reaching Retain and verifies the
card supply through the next turn. The turn-seven Ready readies A and B.
C enters afterward and has no intervening Seat2 Ready before the attack.
The turn-nine Combat opening has X and Y ready, both Assault slots, five
Seat1 Offerings and three Seat2 Offerings. All Shrines are undamaged.
Seat2 has retained `S2-C0010`, with two cards in Deck and six in Discard.

## Split and continuation

| Seat and key | Action |
| --- | --- |
| Seat1 `command-19` | Advance turn-nine Main1 to Combat. |
| Seat1 `command-20` | Declare X against Shrine `S2-1`. Save the published pending split after the declaration commits. |
| Seat2 `command-20` | Block with A, Block with B, or Pass. For the queued split, save after observing Queued and before stepping. |
| Seat1 `command-21` | Advance Combat to Main2. |
| Seat1 `command-22` | Advance Main2 to Retain. |
| Seat1 `command-23` | Retain `S1-C0007`. Seat2 begins turn ten, draws the last two Deck cards, and recycles Discard to draw two more. |
| Seat2 `command-21` | Play retained Raider `S2-C0010`. |

The defense options are Block A, Block B, and Pass, all free. Block A deals
3 to Warden A and 1 to Raider X. Block B deals 3 to Smith B and 2 to X,
discarding B then X. Pass deals 3 to the Shrine. Both blocks leave the Shrine
undamaged. These results follow from the printed stats and the
[independent defense oracle](../../reports/adoption/reference/fixture/README.md#prepared-defense).
The test compares exact actor views, command receipts, ordered facts and
canonical checkpoints, including the later Draw and Play.

## Replay inputs

`pending.json` is common to the three replies. Each `*-queued.json` has
already admitted its named reply. Use a fresh working directory and output
path for every invocation:

```sh
dotnet /absolute/path/FixtureDefenseCheck.dll resume pending block-a \
    /absolute/path/fixture /absolute/path/pending.json /absolute/path/successor.json

dotnet /absolute/path/FixtureDefenseCheck.dll resume queued block-b \
    /absolute/path/fixture /absolute/path/block-b-queued.json /absolute/path/successor.json
```

Use the exact recorded authoritative binary and package bytes for archived
checkpoints. Regenerate them with the runtime artifacts selected for the
headless/export exchange. The [corrected handoff](../../reports/adoption-campaign/M1/MD-007D-fix-1.md)
records the build, saves, and trace.
