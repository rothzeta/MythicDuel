task: MD-007L-FIX-1
status: complete
outcome: Corrected MD-007L-SEED-1 on the candidate. The human console opening is identical across two private seeds, and operator provenance is available in ranked-only mode.
source_baseline: 37d551ec622661676eb549f681010c46a4247b67
red_tested_revision: 37d551ec622661676eb549f681010c46a4247b67
blocking_review_revision: 172a370b4cd6c4a8439d44a5654739b4da6c3b57
live_evidence_revision: a7207d6b1becf3bf1c504db109dd7891538f5357
workload_revision: 3ac1e412033d769ed3e1acd5a95c98dabf8d7b20
workload_evidence_revision: 37d551ec622661676eb549f681010c46a4247b67
candidate_revision: c594fef2efb4e21654be33a1b0d0442be6beec85
tested_revision: c594fef2efb4e21654be33a1b0d0442be6beec85
artifacts:
  - assignments/adoption-campaign/M1/MD-007L.md
  - MythicDuel.Engine.Sim/LiveFixture/FixtureConsole.cs
  - Support/MD-007L/check-console-privacy.py
  - reports/adoption-campaign/M1/MD-007L-fix-1.md
  - /tmp/md007l-fix.7r2XEI0J/MD-007L-FIX-1-evidence.tar.gz
verification:
  - The same two-seed transcript check exited 1 on the baseline and 0 on the corrected candidate. Both channels were captured before any input.
  - The external stdin replay, focused controller, ranked CLI, legacy CLI and batch, POC single and batch, and all 84 solution tests passed.
  - An invalid seed still exited 2 with usage on stderr. Ranked-only mode still reported the seed and authoritative identity.
  - Replayed the unchanged frozen workload on the corrected DLLs. Ten normal wins, the forced work-limit control and both effective-input comparisons passed.
review: not-run
discoveries:
  - Rebuilding changed the authoritative composition fingerprint despite matching gameplay source. Fresh workload evidence applies to the loaded corrected DLLs and package.
  - Across 14 workload cases the only changed checkpoint field was the composition hash. The command trace summaries reflect their new checkpoint digests, and all ordered facts and pre-summary trace lines match the prior evidence.
blockers: []

## Player and operator boundaries

Finding MD-007L-SEED-1 in `172a370b4cd6c4a8439d44a5654739b4da6c3b57:reports/adoption-campaign/M1/MD-007T-review.md`
identified an unconditional startup write before `ReadChoiceAsync`. That
write interpolated the CLI seed onto the human player's stdout, bypassing the
actor view's information boundary. The fix gates the existing seed and
composition banner on explicit `--bots`, the ranked-only operator invocation.
Human mode begins with the public opening prompt. CLI parsing still passes the
supplied seed to the host. Usage and work-limit diagnostics retain their
existing code paths. Scoped source comparisons confirmed the product change
is limited to the console write and that the original briefs, reports, fixture
package, gameplay, save identity inputs and workload verifier match their
released trees. [Information matrix](../../../docs/plans/raqia-adoption/specs/03-actions-views.md#information-matrix) · [Console entry](../../../MythicDuel.Engine.Sim/LiveFixture/FixtureConsole.cs#L25)

The focused regression launched actual Sim processes at seeds 123 and 124
with the same physical package and human mode. It kept stdin open without
sending anything, waited for the first `Choose` prompt and captured stdout
and stderr separately through the idle prompt. It sent `q` only after saving
both opening streams and required both child exits to be 0. The regression
compared raw opening bytes with no filtering. Its source SHA-256 was
`7696472d8c3d00a9d7c417383802da1e942857684119a6940b5127123a1c2694` in both runs.
[Public transcript check](../../../Support/MD-007L/check-console-privacy.py)

| Boundary | Baseline | Corrected candidate |
| --- | --- | --- |
| Opening stdout | Exit 1 from the checker. Each transcript was 484 bytes. Only the first line differed, `Fixture seed 123, composition …` versus `Fixture seed 124, composition …`. | Exit 0 from the same checker. Both transcripts were 389 identical bytes, starting at Seat1 Main1 and offering the same board, hand, choices and `d-1` token. These bytes also match the baseline after its single banner line. |
| Opening stderr | Both empty. | Both empty. The complete transcripts through `q` also matched on both streams. |
| Human play and defense | Reviewed behavior remains reference evidence. | Real external stdin paused at `d-1` and `d-102`. The replay played Raider, retained Smith and blocked with Smith on `command-48`, queued then committed. `S1-2` stayed intact and the attacking Lookout left the Battlefield. |
| Ranked operator | Existing seed and composition startup banner. | The same banner printed the requested seed 123 and the corrected build's identity. Seat2 won on turn 31. |

## Verification and integrated evidence

Builds used SDK `10.0.401`, Python `3.13.5`, Debug `net10.0` and Foundation
gitlink and checkout `82abe6517d02cb416cb4c0ff08cddeaf2dace26a`. The baseline
composition was `116FA38049A0227E14E3AC2611695F0CD2D75E5A36258CD33D173EA13D11CFAC`.
The corrected ranked CLI, focused controller and all three workload processes
reported `2479620E8C1276E1A318D3A0404E67521BFDE71E73B30441AD5C6B82E9DF81C4`.
The workload's loaded authoritative DLL hashes match the files beside the
corrected Sim. The raw DLL hashes for both builds and private package hashes
are in the evidence archive. The two package files match the frozen manifest.

The original MD-007T workload and evidence remain valid for their recorded
artifacts. App and Engine DLL bytes in the corrected build differed from the
MD-007T evidence, so this follow-up replayed `batch`, `forced` and `compare`
from the unchanged manifest. It recorded the corrected revision and inputs
before replay. Ten seeds finished on third Shrine breaks with zero adjudications,
work limits or faults. The separate one-step run stopped with a playable
decision and no winner. Within the corrected composition the seed-1 repeats
matched in full canonical bytes and ordered facts, and seed 2 changed the
checkpoint, owner state, RNG and facts. Cross-build diagnostics compared all
14 cases. The only checkpoint difference was the authoritative composition hash.
Every ordered fact file and every trace line before its summary matched byte
for byte. The summary's only difference was the verified checkpoint digest.
The first scratch comparison assumed complete trace-byte equality and failed
on that digest. The retained corrected comparison checks that exact field
against each checkpoint file. The within-composition checks used untouched
bytes throughout. At integrated MD-007, match the actual runner, DLLs, package,
policy and schedule before reusing the workload evidence. Rerun the affected
human checks on the final Sim and use MD-007D for disk splits. [Frozen workload](../../../Support/MD-007T/workload.md) · [Original workload evidence](MD-007T.md)

Commands below use `root` for the retained checkout, `s` for
`/tmp/md007l-fix.7r2XEI0J`, and `sim` for
`$root/MythicDuel.Engine.Sim/bin/Debug/net10.0/MythicDuel.Engine.Sim.dll`.
`$s/package` was copied from the root's `content/fixture` before red. Builds,
controller, workload and POC commands ran at the root. Sim and transcript
invocations ran from scratch. The archive stores exact revision and exit logs.

| Command | Result |
| --- | --- |
| `dotnet build MythicDuel.Engine.Sim/MythicDuel.Engine.Sim.csproj -m:1 --tl:off` at baseline | Exit 0. |
| `python3 "$root/Support/MD-007L/check-console-privacy.py" "$sim" "$s/package" "$s/red/player"` and the same command with `$s/green/player` at the candidate | Exit 1 for the reproduced disclosure and 0 for the correction. |
| `dotnet build <project> -m:1 --tl:off` for `MythicDuel.slnx`, `Support/MD-007L/FixtureControllerCheck/FixtureControllerCheck.csproj` and `Support/MD-007T/FixtureWorkload.csproj` | Each exit 0. Existing CS8603 and NU1900 warnings on solution build. |
| `python3 "$root/Support/MD-007L/check-console-input.py" "$sim" "$s/package"` and `dotnet run --project Support/MD-007L/FixtureControllerCheck/FixtureControllerCheck.csproj --no-build` | Both exit 0. The focused consumer also verified idle stability, duplicate suppression, safe stale rejection and restored pending receipt continuity. |
| `timeout 30s dotnet "$sim" --mode fixture --package "$s/package" --seed 123 --bots`, `dotnet "$sim" <<< 'q'`, `dotnet "$sim" --mode batch --games 1 --out "$s/green/legacy-report"` | Each exit 0. Ranked provenance and both legacy modes passed. |
| `dotnet "$sim" --mode fixture --package "$s/package" --seed invalid` | Expected exit 2. Usage on stderr, empty stdout. |
| `dotnet test MythicDuel.slnx -m:1 --no-build --tl:off` | Exit 0 with VSTest loopback access. Seven Engine and 77 POC tests, zero skips. |
| `dotnet run --project MythicDuel.Sim --no-build -- --mode single --seed 123 --deck-red red-hunter-evolution --deck-iron iron-hyena-aggro --out "$s/green/poc-single"` | Exit 0. Red won at turn 24. |
| `dotnet run --project MythicDuel.Sim --no-build -- --mode batch --games 100 --seed 123 --deck-red red-hunter-evolution --deck-iron iron-hyena-aggro --out "$s/green/poc-batch"` | Exit 0. 74 Red wins, 26 Iron wins, zero timeouts. |
| `dotnet run --project Support/MD-007T/FixtureWorkload.csproj --no-build -- "$mode" "$s/package" "$s/green/$mode"` for `batch`, `forced` and `compare` | Each exit 0. Same frozen inputs, fresh directories. |
| `python3 "$s/compare-workload.py" /tmp/md007t.KSmYm78d "$s/green" "$(dirname "$sim")" "$(git rev-parse HEAD)"` | Exit 0. Matched the original cases and checked the new loaded identity. |
| `dotnet format whitespace --folder --verify-no-changes --include MythicDuel.Engine.Sim/LiveFixture/FixtureConsole.cs`, `python3 -m py_compile Support/MD-007L/check-console-privacy.py` with `PYTHONPYCACHEPREFIX` in scratch, `git diff --check` and scoped source comparisons | Exits 0. |

| Evidence | SHA-256 |
| --- | --- |
| Private `MD-007L-FIX-1-evidence.tar.gz` | `1aa5b9ce81846637656a537e0f3530d40582779624ec0050b902ee413d2702f9` |
| Baseline `red/console.log` | `153e19bbf77750168518ffdc3e140f45ced78791a70303301817a5626c6ae919` |
| Corrected `green/privacy.stdout` | `9cf8c5e101fdd7d10aa4ecf3f592b1633cb3315fd194f9b88f1fc927035475f2` |
| Corrected opening stdout for either seed | `4e2c5c23c79a8003c199848664ca18379acdb2c659bbf12aa2aac006f667a2e1` |
| Corrected `green/external-stdin.stdout` | `5c92be4f30dcc1470be1f160456977126e0cde3bead889cb245772429a26c335` |

`bun .agents/skills/ruach-handoff/scripts/validate.ts reports/adoption-campaign/M1/MD-007L-fix-1.md --repo .`
exited 0 with eight resolved revision fields and zero diagnostics.
