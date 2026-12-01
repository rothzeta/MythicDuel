task: MD-007D-FIX-1
status: complete
outcome: Replaced the unreachable setup with actor play from a new duel. All six disk restores matched their controls, and the incumbent committed its original Pass after semantic refusal.
source_baseline: 0d957dbde82c41b1fb9782cc1e1a7aee51ea1e14
prior_tested_revision: 4fdb82eaea3a69da28faabbf06c23547147895d5
independent_review_revision: 38002b394ed44ce86603c864f5544fa9d948ae3e
integration_revision: 9ebb530a57aa183bc9325c562dcbc25671c7bc74
candidate_revision: cfdd9e03622f6821ad174b72b1dbe5bbb5b67dc1
tested_revision: cfdd9e03622f6821ad174b72b1dbe5bbb5b67dc1
artifacts:
  - assignments/adoption-campaign/M1/MD-007D.md
  - Support/MD-007D/
  - reports/adoption-campaign/M1/MD-007D-fix-1.md
  - reports/adoption-campaign/M1/MD-007D-fix-1/SHA256SUMS
  - reports/adoption-campaign/M1/MD-007D-fix-1/trace.txt
  - reports/adoption-campaign/M1/MD-007D-fix-1/original-repro.txt
  - reports/adoption-campaign/M1/MD-007D-fix-1/verification.txt
verification:
  - Reproduced the original verifier output at the source baseline and independently exercised both unaffordable Plays on its exact DLLs.
  - Verified each paid Play, its prior budget and Hand, actual entry turn, readiness, Retain, and physical card conservation through the turn-nine Combat opening.
  - Pending and queued splits matched uninterrupted controls for Block A, Block B and Pass through the first fresh commands, ordered facts, real recycle and full canonical successors.
  - The canonical one-reference mutation reached owner validation. The incumbent retained its bound actor and decision and committed the original answer once.
  - MD-006, MD-006T, MD-005P and MD-003 each built and ran with exit 0. Both package trees and both evidence manifests verified.
review: not-run
discoveries:
  - Turn-nine readiness permits the same two distinct block outcomes with the later payable Smith. The single Pass now deals 3 to an undamaged Shrine.
  - Turn ten draws the final two Deck cards before taking two from the recycled Discard. Block B adds its discarded Smith to the shuffle.
blockers: []

## Original reproduction

The blocking review is
`38002b394ed44ce86603c864f5544fa9d948ae3e:reports/adoption-campaign/M1/MD-007D-review.md`.
At `source_baseline`, `bash Support/MD-007D/verify.sh` built and exited 0
under `/tmp/md-007d.TMgckGzE`. Decoding its generated pending save confirmed
that Warden `S2-C0002` entered in turn 2 at price 2 with budget 1. Smith
`S2-C0004` and Lookout `S2-C0005` had both entered in turn 4 at total price 3
with budget 2. The old driver also supplied a five-card Retain Hand and
1/3 Offerings on turn 5.

The live probe used that baseline build's DLLs and original package copy.
On turn 2 the Warden was in Hand, absent from candidates and returned
`CostUnavailable` when submitted. On turn 4 a legal Smith used both
Offerings and took Hand size from five to four. A one-Offering Lookout in the
same Hand then returned `CostUnavailable`. On turn 5 a legal two-Offering
Play left one Offering and four cards. This isolates the defect to the
prepared history accepted by restore. The original verifier still exercised
disk continuation successfully from that input.

From the checkout root the probe commands were:

```sh
dotnet build /tmp/md007d-fix1-probe.XsSgyDwE/Probe.csproj -m:1
dotnet /tmp/md007d-fix1-probe.XsSgyDwE/bin/Debug/net10.0/Probe.dll /tmp/md-007d.TMgckGzE/parent-package
```

Both exited 0. Its composition was
`BD2C03046DE88B824BD48A0C2C44B7E658218BD6104C5FA243BF53AC6573203A`,
matching the baseline verifier. [Original runtime reproduction](MD-007D-fix-1/original-repro.txt)
· [Original archive](MD-007D.md)

## Lawful replacement and observed outcomes

The correction is confined to the support scenario and its replay
instructions. Each control starts a new duel at seed 123 with the unedited
physical fixture, plays every turn through bound actors, and verifies the
paid entry, pre- and post-Play Hand and Offerings, Retain results and the
opening zones. The five Play facts and the eight turn starts before the
declaration match the independently stated order. [Exact opening trajectory](../../../Support/MD-007D/README.md)

| Turn | Paid Play | Offerings | Hand |
| --- | --- | --- | --- |
| 1 | Seat1 Raider X, `S1-C0001` | 1 → 0 | 5 → 4 |
| 3 | Seat1 Lookout Y, `S1-C0003` | 2 → 1 | 5 → 4 |
| 4 | Seat2 Warden A, `S2-C0002` | 2 → 0 | 5 → 4 |
| 5 | Seat2 Smith B, `S2-C0009` | 3 → 1 | 5 → 4 |
| 7 | Seat2 Lookout C, `S2-C0005` | 4 → 3 | 5 → 4 |

At turn-nine Combat, both Seat1 attackers were ready, Seat1 had 5/5
Offerings and two Standard Assaults, and all Shrines were undamaged. Seat2
had 3/4 Offerings and one retained Raider, `S2-C0010`. Its ordered Deck was
`S2-C0008, S2-C0004`, and six other cards were in Discard. All 24 instances
kept their original owners and definitions in exactly one zone each.
Turn-seven Ready readied Warden and Smith. Lookout entered afterward
exhausted and Seat2 had no intervening Ready.

The real declaration spent one Assault (2 → 1) and exhausted X, with
the exact published Seat2 options Block A, Block B and Pass for `d-40`.
The pending checkpoint at step/revision 39 recovered the unused Seat2
`command-20`, following the 19 committed keys. The queued file kept the
identical pending decision and exposed that key as Queued in refresh,
poll and identical resubmit. The raw reply fingerprint, issuer and token
matched, and one step committed admission sequence 40 at revision 40.

Block A dealt 3 to A and 1 to X. A stayed ready and X stayed exhausted.
Block B dealt 3 to B and 2 to X, discarding B then X. Both blocks left Shrine
damage at zero. Pass dealt 3 to the Shrine, with no Being damage. Every
answer returned to Seat1 Combat with one remaining Assault and only Y's
surviving targets plus Finish Combat. The changed Pass result follows
from X's Attack of 3 and the undamaged opening Shrine. [Printed fixture cards](../../../content/fixture/duel.json)
· [Independent defense oracle](../../adoption/reference/fixture/README.md#prepared-defense)

Seat1's next unused key `command-21` queued and committed Advance at
sequence/revision 41 with token `d-41`. Its subsequent Retain started
turn ten. The Draw kept Seat2's retained card, drew the two old Deck cards
in order, and recycled six Discard cards for Block A or Pass, and seven
for Block B. Two recycled cards joined Hand and the rest formed Deck.
The RNG stayed at `15647975878713081657` through resolution, then advanced
to the state below, with increment `1948300085656060527` throughout.
Seat2 then used `command-21` with `d-44` for Play of `S2-C0010`,
queued and committed at sequence/revision 44. It paid one Offering,
appended Play fact 6 and left the RNG at the post-recycle state.

| Answer | Pending PID / exit | Queued PID / exit | PCG32 state after recycle |
| --- | --- | --- | --- |
| Block A | 363 / 0 | 377 / 0 | `2403951599378468072` |
| Block B | 385 / 0 | 393 / 0 | `615488713269403447` |
| Pass | 401 / 0 | 409 / 0 | `2403951599378468072` |

Parent PID 354 exited 0. For each reply, both children matched the
uninterrupted control's full actor views at their split and its canonical
checkpoints, receipts and ordered fact and RNG history through the
successor. All six independent `cmp` checks exited 0. [Exact process trace](MD-007D-fix-1/trace.txt)

The malformed-reference file was canonical and exact-identity. The only
decoded difference was `pendingAttack.shrine.value` set to `S2-missing`.
The real file restore reached owner validation and reported
`session.candidate-failed` with the window/attack diagnostic. Session 4
retained the incumbent holder, bound Seat2 actor, original views and
checkpoint bytes. Its original `d-40` Pass committed and damaged
`S2-1` from 0 to 3. All existing saves and both physical package trees
passed their preservation checks. [Direct artifact checks](MD-007D-fix-1/verification.txt)

## Exact commands and evidence

SDK `10.0.401` and Foundation `82abe6517d02cb416cb4c0ff08cddeaf2dace26a`
matched. On 2026-12-01 UTC the corrected run used .NET 10.0.12 on Debian
13 x64. One integrated build supplied all seven processes. Each reported
identical authoritative DLL, fixture file and runtime fingerprints with
composition `963084ED9AD302C0CB37620F8EFA9CC19B27C3581AA72724780B14C48284A97F`
for `net10.0`. The trace records the individual hashes and child argv.

From the root, `bash Support/MD-007D/verify.sh` exited 0. Its build exited
0 with the existing CS8603 in `RandomLegalBot.cs:11`. The exact build,
parent and child command forms from that run are:

```sh
R=/tmp/md-007d.hI5XjQ3g
D=/home/metatron/.dotnet/dotnet
F="$R/build/bin/FixtureDefenseCheck/debug/FixtureDefenseCheck.dll"
"$D" build Support/MD-007D/FixtureDefenseCheck.csproj -m:1 --artifacts-path "$R/build"
# Parent cwd is $R/work.
"$D" "$F" verify "$D" "$R/parent-package" "$R/child-package" "$R/work" "$R/saves"
# Child cwd is $R/work/$answer-$split. Input is pending.json or $answer-queued.json.
"$D" "$F" resume "$split" "$answer" "$R/child-package" "$input" "$R/saves/$answer-$split-resumed.json"
```

The private build, work, saves and package directories remain in scratch.
The trace copy trims the trailing separator on the parent printout. The
parent command above includes the executable argument immediately after
`verify`. The raw trace SHA-256 is
`df7a67b736c99e73fe3e18a0fbc231ae31cccf52a3e78d2eff8c593bf7b271ea`.
[Build output](MD-007D-fix-1/build.txt) · [Saved file and trace digests](MD-007D-fix-1/SHA256SUMS)

The common pending file and each queued input are ready for consumers using
the matching artifact fingerprint. Each control future matched both
corresponding child files. MD-008X owns the shipped build exchange and
regenerates these positions with its selected artifacts.
[Pending save](MD-007D-fix-1/pending.json) · [Queued Block A](MD-007D-fix-1/block-a-queued.json)
· [Queued Block B](MD-007D-fix-1/block-b-queued.json) · [Queued Pass](MD-007D-fix-1/pass-queued.json)
· [Impossible Shrine](MD-007D-fix-1/impossible-shrine.json)

## Other verification

The four baseline projects below built with
`dotnet build PROJECT -m:1 --artifacts-path /tmp/md007d-fix1-baseline.9n0F7zrS/build`
and ran with `dotnet /tmp/md007d-fix1-baseline.9n0F7zrS/build/bin/NAME/debug/NAME.dll`,
where NAME is the project filename stem. Each build and run exited 0.

- `Support/MD-006/FixtureActorQualification/FixtureActorQualification.csproj`
- `Support/MD-006T/MD-006T.csproj`
- `Support/MD-005P/FixtureCombatCheck/FixtureCombatCheck.csproj`
- `Support/MD-003/FixtureSessionCheck/FixtureSessionCheck.csproj`

The targeted `dotnet format whitespace --folder --verify-no-changes --include`
check covered the four owned C# files. It, `bash -n Support/MD-007D/verify.sh`,
`git diff --check 0d957db HEAD` and the scope diff exited 0. The original
assignment still hashes to
`3550124bffbb8307aa19c71af4f824923c57ae781bfda1c7c884c9063292925e`.
Both the original and corrected `sha256sum --check SHA256SUMS` invocations
exited 0. Reference build, tests and POC workloads reuse the original
handoff's matching evidence. [Baseline outputs](MD-007D-fix-1/verification.txt)

The pinned mechanical validator exited 0:
`bun .agents/skills/ruach-handoff/scripts/validate.ts reports/adoption-campaign/M1/MD-007D-fix-1.md --repo .`.
