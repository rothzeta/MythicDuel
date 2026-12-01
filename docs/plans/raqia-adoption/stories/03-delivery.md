# User stories: verification and delivery

All statuses are Pending. Follow the delivery guidance in the
[orchestrator brief](../orchestrator.md).

## MD-017P — Exercise a stateful policy commit and rejection

Depends on: MD-009C. Parent story: MD-017.

With the qualified fixture, exercise a selected stateful policy's noninitial memory on a real accepted action and a refused/rejected attempt. Follow SP-03's legal publication stage and checkpoint ownership. Supply the transition and controlled case for MD-017. Full-deck policy selection and matchups require the MD-017B binding.

Delivery: Pending.

## MD-017B — Bind the full-deck baseline policy

Depends on: MD-016. Parent story: MD-017. Spec: [SP-03](../specs/03-actions-views.md).

Publish the full-deck actor-facing baseline binding and supported decision kinds.
Record the binding's permitted memory publication and refusal semantics. MD-017P
owns the selected stateful policy implementation and its exercised commit case. Demonstrate
a baseline bot can select moves for all supported decision kinds, including
a full-deck attack/defense and an effect choice, through the MD-006 interface.
Record a usable named configuration for MD-019 and MD-020. Advanced policies
and their full matchup suite remain MD-017 work.

Delivery: Pending.

## MD-017 — Adapt bots to complete actor decisions

As a player and simulation author, I want bots that handle every legal decision
so that full games complete without a privileged rules path.

Depends on: MD-017B, MD-017P. Spec: [SP-03](../specs/03-actions-views.md).

Acceptance:

1. Supply a simple legal baseline and the selected Red/Iron/evolution/passive
   policy equivalents or explicit documented dispositions for each POC bot name.
2. All policies use the same actor views, candidates and validated action path as
   humans, including defense, targets, evolution, replacement, retain and effect choices.
3. Specify each policy's owned memory, RNG use, legal publication stage and
   handling of admission refusal, rejected resolution and duplicate submission
   under [SP-03](../specs/03-actions-views.md#bots). Exercise a real cursor or
   other nontrivial state change, including a refusal or rejection. Deliver
   the prepared policy position and expected next choices to MD-021.
4. A declared suite of full supported matchups and mirrors completes with bounded
   work. Unsupported/no-candidate states are diagnosed; bots never invent a win
   or silently bypass an outstanding decision.
5. Controlled policy scenarios check intended choices and show that changing an
   effective public input can change the choice; these are not claims of optimal
   strategy, game balance or human enjoyment.

Delivery: Pending.

## MD-018U — Drive fixture save/load from callable Godot controls

Depends on: MD-008. Parent story: MD-018.

Use the M1 storage service to implement callable player save/load controls on a real fixture decision. Save the pending prompt, advance the fixture, then load through the controls and answer the restored prompt. Show a load error while the incumbent remains usable. MD-018A verifies those controls across relaunch at a full-deck choice.

Delivery: Pending.

## MD-018A — Expose full-deck save and load controls

Depends on: MD-016, MD-018U. Parent story: MD-018. Spec: [SP-06](../specs/06-verification-saves.md).

Extend fixture storage to a real full-deck pending choice. Deliver the callable
application entry point and Godot save/load controls. Save to disk, relaunch,
load and answer the choice. Reject an incompatible save while the duel remains
playable. Record the callable results and controls for integration into MD-020.
MD-018A can run alongside MD-017B.

Delivery: Pending.

## MD-018 — Save and restore an in-progress duel

As a player, I want to continue a saved duel at the same decision so that closing
the application does not change the game's future.

Depends on: MD-018A. Spec: [SP-06](../specs/06-verification-saves.md).

Acceptance:

1. Save at a complete stable boundary, including a pending block or effect choice.
   State, random streams, IDs, commands/receipts, resolution continuation, bot
   state when attached, and view revisions are sufficient for future execution.
2. New-session initialization is not replayed on restore. Restored live session
   identity is new; domain identities and admitted command history remain valid.
3. Extend the M1 disk splits to full Prepared replacement and target/discard
   decisions with exact continuation and costs. If MD-001 selected Red Moon's
   delayed award, save after the nonlethal hit, restore, then kill the marked
   Being later that turn. Verify a single Memory award to the selected beneficiary
   and expiry when the Being survives. Compare uninterrupted play.
4. Wrong composition, malformed references, invalid pending choices and corrupted
   sections reject before replacing the existing usable session. Capture consumes
   no random draws or semantic IDs and does not advance gameplay.
5. File-write failure retains the previous valid save. The named headless and
   desktop compositions exchange full-deck saves under equal authoritative
   identities and reject changed authoritative content.
6. Complete the player save/load UI, including usable error and unsupported-
   version feedback. Exercise failed writes/loads from those controls. MD-020
   embeds the MD-018A controls in the complete duel. Publish the advanced disk
   cases for MD-021's integration with MD-017.

Delivery: Pending.

## MD-019P — Aggregate real fixture resolutions and classify outcomes

Depends on: MD-008. Parent story: MD-019.

Use MD-007T’s recorded fixture results and committed resolutions. Aggregate them by seat and result class, check arithmetic on the ten seed records and the forced-limit case, and check that repeated candidate reads add zero. Release the report reducer and its evidence. MD-019 adds full-deck counters and the measured 100-game run.

Delivery: Pending.

## MD-019 — Measure simulations and produce reports

As a rules designer, I want trustworthy batch results and resolution diagnostics
so that I can inspect the new game rather than a fabricated summary.

Depends on: MD-017B, MD-019P. Spec: [SP-06](../specs/06-verification-saves.md).

Acceptance:

1. Single/batch/catalog modes execute the selected Raqia-backed domain, accept
   explicit seeds/decks/bots/ruleset and report their exact composition identity.
2. Outcomes, turns, resource usage, Presence/assault budgets, evolution, tactics,
   Shrines, Ancestors and other selected metrics come from actual committed
   resolutions. Invalid requests and repeated reads do not inflate effect counts.
3. Reports separate seat, faction and deck and distinguish Shrine-break wins,
   rules adjudications (including a ruled draw), work-limit failures and faults.
   Check the MD-001 tied-80-turn scenarios against the reported seat, faction,
   winner or draw and reason. A faulted run exits unsuccessfully with diagnostics.
4. A declared 100-game batch has truthful aggregates and representative sample
   traces. Repetition under the same supported inputs/composition produces equal
   semantic results after excluding explicitly nonsemantic host metadata.
5. Preserve or intentionally map useful POC report fields/diagnostics. Validate
   arithmetic, impossible-counter warnings and missing-layer signals using small
   controlled inputs. Emit no hardcoded winners, durations or win rates.

Delivery: Pending.

## MD-020U — Render the full-rule decision prompts on supplied actor views

Depends on: MD-013, MD-014P, MD-015A. Parent story: MD-020.

Render the advanced controls from supplied actor views, including the released evolution, awakening and private replacement forms and explicit target/decline selections. In the real Godot scene capture the chosen candidate and token; no real full-deck session is bound here. MD-020 integrates every required choice with the full-deck bot and working save/load controls.

Delivery: Pending.

## MD-020 — Play the complete ruleset in Godot

As a player, I want readable controls for every supported mechanic and save/load
so that full decks are playable without console intervention.

Depends on: MD-017B, MD-018A, MD-020U. Spec: [SP-05](../specs/05-godot-host.md).

Acceptance:

1. Select any supported deck independently of seat, start against a supported
   bot and see public board state plus the permitted private hand/tactics.
2. Complete attack/block/pass, play/attach, target, evolution, awakening, prepared
   replacement, retain/discard and optional effect decisions using domain candidates.
3. Present pending/committed/rejected receipts, public combat outcomes and terminal
   results without exposing hidden state, raw IDs used only for diagnostics,
   runtime exceptions or internal composition machinery in ordinary play.
4. Save during a decision, close/relaunch, restore and finish. A failed load keeps
   the current duel usable. Animation does not consume gameplay time or resubmit
   actions, and view replacement releases resources correctly.
5. Record actual Godot runtime sessions covering both factions, one mirror, one
   advanced evolution/tactic interaction and one restored pending decision.
   Document UI findings separately from automated rule evidence.

Delivery: Pending.

## MD-021 — Qualify behavior, hidden information and continuation

As a maintainer, I want integrated evidence tied to one revision so that cutover
rests on real behavior rather than green placeholder tests.

Depends on: MD-017, MD-018, MD-019, MD-020. Spec: [SP-06](../specs/06-verification-saves.md).

Acceptance:

1. Inspect MD-016's closed rule/content matrix, test links and rulings for
   intentional departures on the integrated revision. No unresolved silently changed
   selected rule or unsupported playable definition remains.
2. Compare controlled POC/new-domain semantic scenarios with matched actions,
   prearranged state/random outcomes or equivalent fixture inputs. Explain
   differences. Do not require equal-seed System.Random and PCG32 games to match.
3. Qualify privacy pairs, illegal/stale/duplicate command cases, invariant tests,
   deterministic repeat checks and disk continuation at representative pending
   decisions. On this same revision join MD-017's stateful policy with MD-018
   storage. Save with noninitial policy memory and an outstanding choice,
   restore in a new process and require the same next choices, new command IDs
   and receipts, future memory/RNG, facts and state as uninterrupted play.
   Exercise the specified rejected-attempt behavior on both continuations.
4. Qualify the supported-deck and mirror batches and actual Godot play/export
   on this candidate. Use MD-019/MD-020 results that exercised the same relevant
   artifacts and inputs. Run any missing or affected cases and review faults,
   timeouts and coverage warnings.
5. Preserve exact revision, environment, commands, totals, logs, review and
   limitations. Original POC checks still pass or have a specific reviewed reason.
   Repeat Foundation conformance for a change to the pin, runtime toolchain or
   integration that can affect it.

This closes M3. Automated agent play and green tests do not establish enjoyment,
balance or support for untested operating systems.

Delivery: Pending.

## MD-022 — Cut over entry points and retire scaffolding

As a developer, I want one clearly supported new runtime so that launch commands
and tests cannot accidentally exercise placeholders or the reference implementation.

Depends on: MD-021. Specs: [SP-01](../specs/01-runtime-state.md),
[SP-06](../specs/06-verification-saves.md).

Acceptance:

1. Documented game, headless and catalog entry points select the qualified new
   composition. Reference POC commands remain separately identified and usable.
2. Replace/remove the fake V2 simulation outputs, no-op handlers and misleading
   rule tests. Preserve meaningful coverage and original evidence/history.
3. The solution/build/check graph distinguishes reference tests, domain tests,
   Raqia conformance and Godot checks; a missing mandatory check is a failure,
   not a success produced by a conditional no-project skip.
4. README, project guidance, commands and architecture navigation reflect the
   delivered layout and status. Clearly label historical design and fixture-only tools.
5. Retain the POC code/tests/reports. Do not execute the old migration plan's
   automatic deletion instruction. Do not delete unrelated starter files without
   establishing they are unused and within this cleanup scope.

Delivery: Pending.

## MD-023 — Deliver a reproducible desktop build and handoff

As a maintainer, I want a reviewable build and operating guide so that another
developer or player can run the delivered game without the implementer's workspace.

Depends on: MD-022. Specs: [SP-05](../specs/05-godot-host.md),
[SP-06](../specs/06-verification-saves.md).

Acceptance:

1. From a fresh checkout/environment on the declared supported desktop target,
   follow the dependency/bootstrap instructions, run all required checks, build
   and export, then launch the exported game and complete a duel.
2. Provide seed/deck/bot selection, build/run/export commands, save location and
   compatibility rules, troubleshooting and known limitations. Private dependency
   access requirements are documented without secrets.
3. Preserve final revision, dependency/editor/template versions, clean-environment
   evidence, runtime walkthrough, tests, rule matrix and independent review.
4. Update every story status truthfully, including unresolved work. Report exact
   supported scope; no implied multiplayer, cross-platform or cross-release-save qualification.
5. Prepare local deliverables for review and clean task resources. External
   publishing/distribution is not required by this story.

This closes M4 and the assignment when all acceptance gates are satisfied.

Delivery: Pending.
