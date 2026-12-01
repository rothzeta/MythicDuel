# SP-06 — Verification, checkpoints and truthful simulation

Status: specification plan. MD-007 and MD-008 own fixture continuation and
portability. MD-018, MD-019, MD-021 and MD-023 own full-game qualification.

## Verification layers

| Layer | Required observation |
| --- | --- |
| Domain behavior | Controlled inputs produce specified legal actions, effects, costs, destinations and terminal outcomes |
| Raqia integration | Actor binding, rejection, duplicate receipts, state/RNG/ID publication, immutable retention and lifecycle work for the actual duel |
| Privacy | Paired hidden worlds retain equal permitted values/candidates/reasons/revisions; a public difference is observable |
| Determinism | Equal supported composition/inputs yield equal canonical semantic outcomes; an effective input change is detectable |
| Continuation | An actual disk checkpoint restored in another invocation reaches the same result under the same later inputs |
| Simulation | Declared seed/matchup batches produce truthful measured results and diagnose timeouts/faults |
| Godot runtime | Actual interaction, pending choices, feedback, save/relaunch and completion work in editor/game and desktop export |
| Delivery | A clean supported environment can obtain dependencies, run checks and launch the exported result |

Use the smallest public boundary that protects each contract. Assert actual state,
facts, receipts or permitted values. An assertion that a state object exists or
that an unsupported command returned success is not a rule test. Preserve useful
old tests; replace vacuous coverage without weakening the underlying contract.

## Reference parity

The old [migration plan](../../../../future_vision/11_v2_migration_plan.md) demands
identical equal-seed batch summaries. This plan replaces that criterion:

- The POC uses `System.Random`; Raqia uses versioned PCG32 streams. Equal seeds do
  not imply equal random draws, shuffled decks, bot choices or results.
- Raqia also changes command/decision boundaries; old bot whole-turn planning is
  not a semantic contract the new interaction must reproduce.
- Report field names and serialization layout are not gameplay semantics unless
  an explicit compatibility requirement selects them.

Compare controlled scenarios with prearranged boards, fixed deck order, matched
legal actions and controlled random outcomes where needed. Map equivalent IDs
and semantic outcomes. Exercise the real public command path in the new domain;
do not create a new bypass resolver just for tests. The old harness may be used
to observe reference cases but must run the intended prepared state.

Classify each difference: known POC defect, intentional reviewed rule decision,
random/control-policy difference, representation difference, or new regression.
An unexplained difference in a selected rule blocks that rule's parity claim.
Full batches provide health/coverage evidence, not exact old/new win-rate equality
or statistical game-balance proof.

## Canonical comparisons

Declare canonical semantic state/fact encoding and deterministic ordering.
Include future-affecting state, rule/configuration identity, counters, RNG state,
pending work/choices and controller state. For repeat/continuation comparisons,
normalize only explicitly nonsemantic host values such as timestamps, output
paths and new live session instance IDs. Do not normalize meaningful turn,
decision, command, random or receipt differences to make tests pass.

Include a changed-input case that changes an expected semantic value. Do not
freeze incidental implementation order unless ordering is part of the contract.

## Checkpoint completeness

Use Raqia's exact-composition checkpoint contract and selected state-owner codec.
Inventory the persistence owner of every future-affecting value:

| Group | Include |
| --- | --- |
| Runtime | Completed step, world/ledger revisions, admission watermark/sequence, retained receipts and pending requests with execution metadata |
| Domain | Cards/zones/resources, personal turn/initiative/window, budgets, event limits, result and relevant historical deeds |
| Resolution | Pending attack/choice, decision token, partial committed results, source/target references and exact resume position |
| Random/identity | Owned streams and their versioned state, semantic counters |
| Work/facts | Undelivered facts, pending work and any domain consumption cursors that affect future execution |
| Controllers | Persistent issuer binding, next fresh local command identity (or validated reconstruction), future-affecting policy memory, commitments, decision cursor and tie-break state |
| Projection | Actor revisions and retained publication metadata required by the selected provider |

Use the runtime's fields for runtime-owned data; the table does not request a
duplicate domain ledger. A derived cache may be omitted only with a demonstrated
equivalent reconstruction. A cursor alone cannot replace lost partial results.

Capture at a complete stable boundary. It has no gameplay, RNG or identity side
effects. A pending decision is a valid boundary when its full continuation is
published. Write immutable captured data atomically at the application layer so
an output failure retains the previous valid file.

Restore validates format, exact authoritative composition and supported runtime
target, then builds a private candidate, decodes references, restores runtime
providers and validates complete state before selection. Failed restore preserves
the incumbent. New-session grants, draws and IDs are not repeated. Restored ports
and views bind to a new live session; old ones do not migrate silently.

## Fixture disk continuation

MD-003 captures and restores the committed owner value and command history at
a matching boundary in memory. MD-007S calls the same trusted entry points to
exercise files and fresh-process continuation on the released session,
in parallel with turn and combat work. Once MD-005 supplies a real defending
choice and MD-006 qualifies the actor adapter, MD-007D uses the fixture host to save to
disk at two idle, capturable boundaries. For each split run an uninterrupted
control and a restore in a **fresh process** with the same composition and later
inputs. Compare with trusted diagnostics while keeping the player interface safe.

| Split | What the fresh invocation must do |
| --- | --- |
| Published pending defense, before an answer | Reopen the same defending seat, decision token, attacker/target and exact blocker/pass candidates. Rebind the persistent issuer and issue the answer with the expected new command ID. Observe its own queued and terminal receipt. |
| Immediately after externally admitting that answer | At idle between steps, admit the answer, observe its queued receipt and save before the next advance. On restore check the same pending actor/token/options and queued key. Poll or retry the identical key, advance and verify one terminal receipt and one resolution. Capture occurs after the submit call returns. |

Across each whole branch (including pre-save facts), assert exactly one attack
budget charge, one damage/defense resolution and the same final targets. From
each restored controller issue its **next new** legal command, verify its
persistent issuer, unused command ID, expected payload and queued/terminal
receipt against the uninterrupted control. Compare later canonical state,
ordered facts and RNG state through a subsequent RNG-consuming action. Reject
a structurally well-formed, exact-identity checkpoint containing an impossible
pending attack/decision reference. After the refusal, answer the incumbent
duel's original token and observe its expected resolution.

MD-008 uses these fixture saves for the [named host exchange](05-godot-host.md#packaged-fixture-and-host-exchange).
MD-018 owns full-disk coverage, application errors and the player save/load UI.
MD-020 integrates its controls with the complete duel screen.

## Advanced continuation

MD-018 qualifies full Prepared replacement, effect target/discard choices,
declared identity changes, malformed continuations and output failure. If the
Ritual of Red Moon ruling selects a delayed Memory grant, save after its
nonlethal hit and before a later same-turn kill. Restore, compare the named
beneficiary's single grant and exercise expiry past turn end. MD-021 joins
MD-017's stateful bot with MD-018's storage on one combined revision, with
a noninitial cursor or pending policy commitment, rejection and next choices,
command receipts, state, ordered facts and RNG equal across continuations.

Checkpoint continuation is included. Cross-release save migrations and an input
journal replaying an entire human game are separate extensions. Do not label a
receipt ledger or a saved checkpoint as a completed replay product.

## Simulation and reports

MD-019 maps the useful POC metrics/report fields into seat-based domain facts and
aggregates. Count realized value at committed resolution, not while generating
options. Record trigger damage separately from combat/Pierce, and classify terminal
results as normal Shrine finishes, rules adjudications (with the ruled winner
or draw), work-limit failures or faults.

Reports name seed sequence, seats, decks, factions, policies, ruleset, code/content
identity and limits. Save representative traces and list unexercised layers or
counter contradictions. A faulted game is not a normal win or silently omitted
observation. Time-based folder names and host diagnostics do not enter rules.

## Fixture batch

MD-007T freezes the ten-run workload before execution. It uses the live
MD-007L binding while MD-007D can qualify the defense splits separately. Use seeds 1 through 10,
one labeled MD-004 fixture configuration, Seat1 opening, the same default
fixture deck and stable-priority bot on both seats. Per duel allow up to 128
player turns, 4,096 submitted decisions and 8,192 completed steps. Bound each
step at 64 automatic domain transitions. Record the package identity, starting
resources/board, ranking and counted transitions with the workload. Log one
classification and its evidence for every seed. Accept **10/10 normal third
opposing Shrine breaks**, zero rules adjudications, zero work-limit failures,
zero faults. A rules adjudication follows the selected game rule. Hitting a
technical bound before a legal finish is a work-limit failure and has no winner. Exercise a separate
run deliberately stopped by a low work bound and verify its diagnostics and
exclusion from the original ten. Preserve failed attempts and identify any
revised workload before a rerun.

MD-019/MD-021 use a declared 100-game full ruleset batch plus supported-deck
and mirror scenario coverage. The orchestrator
records how the seed/matchup workload covers each selected deck; extra large
batches are justified by a specific concern rather than a substitute for scenario tests.

## Required checks and evidence records

MD-002D establishes pinned bootstrap/build/check commands and one desktop target.
Subsequent stories extend them so mandatory domain, integration and Godot checks
cannot disappear behind an optional no-project skip. Preserve the original
reference solution tests and POC single/batch path through cutover.

Run Foundation conformance at MD-002 and again when the pin, runtime toolchain
or integration changes in a way that could affect the result. Use Raqia's
documented `build.sh` / `build.cmd` for dependency qualification,
`-m:1` on multi-project dotnet commands and its self-hosted conformance runner.
Missing package-cache/SDK/runtime setup is an environment failure; preserve it
and the corrected rerun. Do not claim an unexecuted or blocked check passed.

For a focused change, record the check and observed result in its assignment.
For milestone runs, record the candidate, relevant toolchain, inputs/workload,
commands, exits, counts/skips and limitations once. Link matching producer
evidence. If a later candidate changes any input that could affect the result,
rerun that case. Keep durable evidence in the repository's report paths.

At MD-021 qualify one combined revision. At MD-023 repeat build/run/export from
a clean supported environment. Distinguish rule correctness, runtime interaction,
platform qualification and human enjoyment; none implies all the others.
