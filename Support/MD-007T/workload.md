# MD-007T-1 frozen fixture workload

The starting handoff is `a7207d6b1becf3bf1c504db109dd7891538f5357`. Build the
released product tree `2d65a70ddb54435e751581a55ba6a76462639eb4` plus this
workload's support runner in Debug `net10.0` from the retained repository root.
Use SDK `10.0.401` and Foundation gitlink and checkout
`82abe6517d02cb416cb4c0ff08cddeaf2dace26a`. Record the exact runner commit and
actual loaded composition and five DLL digests before each invocation.

Use a byte-identical private copy of `content/fixture`, MD-004's
`mythicduel.fixture@1.0.0` and `mythicduel.fixture-setup@1.0.0` definition `duel`.

| File | SHA-256 |
| --- | --- |
| `package.json` | `1db3facd334234e0725b9a3a5125ccd009d85d642ded4068051273aee40fd4d5` |
| `duel.json` | `d3b3b96ddd4451873590055570cdcbcbab760dc2bbcc70bdd483601a6e9175cb` |

Both seats use faction `fixture`, deck `fixture-mirror`, with ordered stock
Raider, Warden, Lookout, Smith, Lookout, Warden, Raider, Lookout, Smith, Raider,
Warden, Smith. Both open with the first five cards in hand, seven in stock, no
Battlefield, Discard or Forgotten, and three intact 10-Vitality Shrines each.
Seat1 is active on player turn 1 in Main1, personal turn 1, with 1/1 Offerings.
Seat2 starts personal turn 0 and 0/0 Offerings. Both start with zero Memory,
Presence used and Standard Assaults. The released fixture schedule is the fixed
`fixture` phase with no registered domain systems. Both seats use the exact
MD-007B stable-priority `FixturePolicy.Choose` through the released MD-007L
`FixtureLiveSession`. It uses no bot RNG or memory. The host uses PCG32 during
play and assigns keys from the bound issuer's real ledger.

| Invocation | Predeclared input and acceptance |
| --- | --- |
| `batch` | Fresh duels, seeds 1 through 10 inclusive in ascending order. Require ten normal wins on breaking a third opposing Shrine and zero rules adjudications, technical limits and faults. |
| `forced` | Fresh seed 1. Override only the completed-step limit to 1. Require `work-limit`, exactly one queued admission and completed step, a still-playable position, a completed-step diagnostic and no winner. Exclude this control from `batch`. |
| `compare` | Two fresh seed-1 duels and one fresh seed-2 duel, with the same package, loaded composition, ranking and normal limits. Require identical full canonical checkpoints and ordered facts in the repeats and a detected seed change in the authoritative PCG32 state and canonical comparison. Record whether ordered facts and owner bytes also change. |

Normal per-duel ceilings are 128 player turns, 4,096 real submitted decisions,
8,192 completed steps and 64 automatic domain transitions per step. Check the
terminal result first at every stable boundary. Stop before submitting Retain
on turn 128 if it would start turn 129. Enforce both submission and step ceilings
before the next submission, and pass 64 on each bounded live advance. Count
actual non-null submissions and separately count queued admissions; confirm
queued/committed receipts and ledger count. Count completed steps from the
trusted checkpoint's execution step delta. Use one released host and one live
binding per duel. Preserve faults and stop classifications in standalone traces.

The pinned host completes one Foundation step per call and the fixed schedule
exposes no independent counter for internal rule-phase moves. For available
automatic-transition evidence, check every completed step's turn delta. A
committed Retain that increments the turn once and appends the matching
`TurnStarted` fact witnesses the fixed `End → Ready → Resource → Draw → Main1`
path, four automatic transitions after the selected Retain. Count all other
steps as zero automatic phase moves. Charged combat and replies resolve as
part of their submitted command. The single optional discard recycle is
internal Draw work. Record this derived total and maximum alongside measured
step and command counts. Treat any unrecognized turn movement as a fault.

Use whole, unnormalized `CheckpointCodec` bytes at the stable terminal or
stopped boundary. Compare every ordered checkpoint fact by schema and
canonical payload bytes using a deterministic JSON Lines encoding in commit
order. The repeated comparison includes runtime checkpoint metadata, owner
state, RNG, work, pending requests, projection metadata and command history.
For a normal finish require terminal `DuelWon`, preceding damage and break
of the last Shrine, three distinct broken opponent Shrines and matching
winner/loser and board. Retain the initial, per-command and final observations
in private scratch. Run each invocation into a fresh artifact directory and
preserve every attempt. Any workload correction is declared before executing
its rerun and records its relationship to this original manifest.
