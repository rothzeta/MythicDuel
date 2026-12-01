# User stories: foundation and first playable

All statuses are Pending. Grouped rows can share the [delivery record](../orchestrator.md#delivery-record). Dependency IDs refer to the
[backlog](../README.md#story-backlog).

## MD-001F — Release fixture rule evidence

Depends on: none. Parent story: MD-001. Spec: [SP-04](../specs/04-content-rules.md).

Record the reference revision and the fixture rules for seats, turn/retain,
resource and attack charges, legal Shrine targets, block/pass, damage, break and
terminal result. Identify each fixture simplification, information right and
stable pause point. Write the expected choices, costs and outcomes for a small
prepared defense before looking at generated candidates. Label advanced
disputes with their owners. MD-001F and MD-002D release the fixture contract MD-003C.

Delivery: Pending.

## MD-001R — Inventory reference definitions, tests and disputed positions

Depends on: none. Parent story: MD-001.

Capture the POC catalog, deck aliases and all 84 test dispositions at the reference revision. Prepare source-linked positions for disputed rules, including the swapped-seat/mirror timeout and Red Moon's later kill. Deliver the reference inventory to MD-001. The separate MD-001F author owns the small fixture oracle.

Delivery: Pending.

## MD-001 — Reconcile rules and establish the reference

As a rule implementer, I want an explicit inventory of the current game and its
contradictions so that a port preserves intended behavior rather than inherited mistakes.

Depends on: MD-001F, MD-001R. Spec: [SP-04](../specs/04-content-rules.md).

Acceptance:

1. Record the actual POC revision, reproducible build/test/single/batch commands,
   exported catalog, supported deck aliases, definition counts and deck sizes.
   Keep durable fixture inputs and reference results under version control.
2. Classify each of the 77 POC tests and seven V2 tests: meaningful behavior,
   weak coverage needing replacement, reporting-only, or obsolete scaffolding.
   Map each relevant behavior to a new scenario and story. Preserve useful tests.
3. Create a rules/content coverage matrix with source, selected behavior,
   discrepancy/disposition, owning story and observable acceptance scenario.
   Include all items listed in SP-04, not only named keywords.
4. Record fixture and full-deck rule decisions separately. For Prepared capacity/
   expiry, evolution deeds, deck counts, optional rules, the 80-turn tied result
   and Ritual of Red Moon's delayed award, identify evidence, intended actor/
   beneficiary and timing. For unsettled design conflicts assign the maintainer
   and name the first affected story. Include seat-swapped and mirror timeout
   positions and a nonlethal Rite hit followed by a same-turn combat kill.
   Record target/cost oracles for Smith, Milk and Ash, and block/pass in SP-04.
5. Review the unmerged combat branch and record what is reusable, unsafe or
   superseded. No blind merge is required.

The full catalog, 84 test dispositions and scenario/owner matrix are due before
MD-009C. An open ruling may remain in that inventory with its evidence and
blocked consumer. Resolve it before implementing the affected behavior and
close selected rows with implementation evidence by MD-016.

Delivery: Pending.

## MD-002D — Release the pinned headless build and shared Godot project files

Depends on: none. Parent story: MD-002.

Release a reproducible consumer build of the Raqia pin. Run a registered headless operation and observe its changed view from a clean consumer checkout. Record the selected SDK, desktop target, Godot editor/template pair, bootstrap/check commands and physical package layout.

Include the actual shared `project.godot`, Godot .NET `.csproj` and its managed
project references on the release revision. Build that project with the pinned
SDK from the clean consumer checkout. Record the project root, reference paths
and the editor command for launching a named preview scene in the
[ownership manifest](../execution.md#file-ownership). MD-002 adds its probe
scene, export preset and package. MD-008U inherits the same project files via
MD-003C and adds its own preview scene. Those workers own disjoint scene files.
MD-003C can use the released headless build while MD-002 runs the actual
packaged editor/export probe.

Delivery: Pending.

## MD-002 — Pin Raqia and prove the Godot/.NET boundary

As a developer, I want a reproducible dependency and executable compatibility
check so that the game does not depend on a local checkout or an untested host assumption.

Depends on: MD-002D. Specs: [SP-01](../specs/01-runtime-state.md),
[SP-05](../specs/05-godot-host.md).

Acceptance:

1. Pin Raqia `82abe6517d02cb416cb4c0ff08cddeaf2dace26a` using the selected
   consumer mechanism. A clean clone can obtain/build it with documented private
   repository access; no `/tmp` or sibling checkout is required. Do not embed credentials.
2. Record exact SDK, Godot .NET editor and export-template versions, and one
   supported desktop OS/architecture. Establish bootstrap/build/check commands.
3. Build the probe scene in the shared MD-002D project. In an actual
   editor/game process, create a Raqia session, submit one registered action,
   advance it, read a changed retained view, and close the session cleanly.
4. Load a real fixture package manifest and definition from the intended
   installation layout in both hosts of the probe (Godot editor/game and its
   desktop export). Copy the export outside the checkout and launch from an
   unrelated working directory with no source assets available. Observe the
   packaged numeric value in the committed operation and changed view. Edit the
   packaged value and relaunch the same executable to observe its effect. Record
   paths relative to the artifact, versions, commands and observations. Name the
   headless and export entry points that MD-008 will pair for save exchange.
5. Raqia's documented Foundation checks pass on the selected development target;
   preserve legitimate OS-specific skips. Domain/Godot references do not enter
   Raqia's kernel/runtime projects. Record any upstream change and its reason.

A failed desktop combination blocks live export binding and M0/M1 acceptance.
Record the failing case and qualify any replacement combination. Headless work
can continue on the independently exercised pin while the desktop probe is open.

Delivery: Pending.

## MD-003C — Freeze the fixture actor and host signatures

Depends on: MD-001F, MD-002D. Parent story: MD-003.

Use the [fixture contract](../specs/03-actions-views.md#fixture-contract-released-by-md-003c) to publish compilable fixture-only IDs, decision token, candidate and view values, safe submit/poll/refresh signatures and the host create/step/close seam. Include a sample retain and pending block with two eligible blockers, and queued/rejected/committed feedback. Build a small consumer that can express these examples without importing runtime types. Confirm the signature files allocated by the MD-002D manifest. Keep the trusted host lifecycle seam separate from the actor-facing values. The real adapter, persistence and rules are downstream work. This release lets MD-006T, MD-007B and MD-008U consume the same types while MD-003 builds the session.

Delivery: Pending.

## MD-003 — Create an owned, command-driven duel session

As a game host, I want to create an isolated duel and submit validated requests
so that all authoritative state changes use Raqia's guarantees.

Depends on: MD-003C. Specs: [SP-01](../specs/01-runtime-state.md),
[SP-02](../specs/02-turns-choices.md), [SP-03](../specs/03-actions-views.md).

Acceptance:

1. A MythicDuel registration and application composition create two independent
   sessions with Seat1/Seat2, selected fixture content, stable definition/instance
   IDs and one registered duel state owner. Faction is not player identity.
2. Published duel state is deeply immutable or equivalently protected. A later
   accepted or rejected operation cannot mutate a previously retained state/view.
3. A legal fixture operation commits through an actor-bound command port and
   publishes the exact expected state/facts. Wrong actor, invalid target, invalid
   payload and unmet costs have deliberate failure behavior and safe reasons.
4. Rejection after proposed work preserves state, RNG and semantic IDs; repeating
   a command key returns its stored result without executing twice. A new attempt
   uses a new command ID. These cases exercise the domain's integration.
5. The state owner validates zone/reference/resource invariants and supplies a
   canonical codec with a round-trip test. Session creation and restore have
   separate paths. Runtime queues, receipts and RNG are not duplicated in the domain.
6. Record the state, action, decision and projection contracts and composition
   identity inputs. Define and exercise the trusted adapter for actor-local
   submit, poll and refresh using one runtime ledger. Keep the raw port, receipt
   metadata, clock and privileged facts in the host. Specify persistent issuer
   binding and next fresh command ID after relaunch. MD-006 qualifies the public
   boundary before binding either player controller.
7. Register the trusted live checkpoint provider in this same composition.
   At idle after the simple fixture command commits, capture the session in
   memory. Require the current composition identity, completed step and world
   revision, the committed owner value and the command's terminal receipt at
   that boundary. Restore in memory, read that owner value and retry the same
   key and payload. The stored receipt returns and the move stays applied once.
   Release these callable capture/restore entry points to MD-007S.

Release the immutable fixture position, including seat/instance/zone, readiness,
attack budget and Shrine damage fields. MD-004 builds the real turn flow while
MD-005P uses prepared values of the same types and MD-007S adds files and
process relaunch to the released checkpoint entry points.

Delivery: Pending.

## MD-004 — Advance a minimal duel through turns and choices

As a player, I want to draw, play, advance windows and retain a card so that I can
take a meaningful turn without a bot deciding the whole turn in advance.

Depends on: MD-003. Spec: [SP-02](../specs/02-turns-choices.md).

Acceptance:

1. An explicitly named fixture ruleset starts with two seats, three objectives
   each, small legal decks and declared resources. Fixture definitions use their
   own IDs in the package layout released by MD-002D and document simplified effects. Include
   two distinguishable private draws that can later be revealed through play.
2. The domain advances through Ready, Resource, Draw, Main1, Combat, Main2 and
   End. Automatic work stops at a required decision. A Raqia step is not assumed
   to be a rendered frame or a complete game turn.
3. Simple unit play deducts costs once and moves the selected instance to the
   battlefield. Invalid or out-of-window play leaves state unchanged.
4. End offers an explicit zero-or-one retain choice; the other hand cards go to
   Discard. Draw-to-five and seeded discard reshuffle work on nontrivial inputs.
5. A pass/advance request affects only the current legal window. Waiting for a
   human or rendering another frame cannot grant resources or advance the game.
6. A terminal duel rejects further gameplay changes. Turn and choice state is
   encoded by the state-owner codec, including the acting seat and resume location.

Delivery: Pending.

## MD-005P — Resolve a prepared attack with a pure fixture combat rule

Depends on: MD-003. Parent story: MD-005.

Use MD-003's immutable fixture position and the ruled MD-001F inputs to implement the combat calculation for one attack. On independent positions check direct attack, both legal blockers, pass, costs, damage and Shrine break. Deliver the actual function to MD-005. MD-004 can implement turn progression at the same time. MD-005 connects combat to that turn flow and tests suspension, stale answers and terminal state through the real session.

Delivery: Pending.

## MD-005 — Resolve attacks and a defending choice

As a defending player, I want to choose a blocker or pass after an attack is declared
so that combat is interactive and can be suspended safely.

Depends on: MD-004, MD-005P. Spec: [SP-02](../specs/02-turns-choices.md).

Acceptance:

1. The acting seat declares one attack with stable attacker/target IDs. Ownership,
   readiness, target type and the fixture attack budget are validated.
2. An eligible Shrine attack creates a persisted block/pass decision for the
   defending seat. No damage resolves until its valid response. A direct unit
   attack uses that unit as defender and does not request an extra blocker.
3. Valid block/pass resolves exact attack/counter-damage, death/removal and Shrine
   damage once. Shrine damage persists; unit damage has the specified cleanup.
4. Wrong-seat, wrong-decision, duplicate and obsolete answers cannot spend the
   attack twice, change its target or skip a required choice.
5. Later attacks are generated from the newly resolved state, not a cached list
   made before combat. Breaking all opposing Shrines produces a game result.

Cover both accepted outcomes and attempted invalid replies. Advanced modifiers
arrive in MD-012; fixture combat is not reported as full combat parity.

Delivery: Pending.

## MD-006T — Prepare exact actor observations and rejection cases

Depends on: MD-003C. Parent story: MD-006.

Turn MD-001F's independent expectations into executable comparisons of the entire actor response and exact defense options. Use authored sample histories to show the checks detect a missing blocker, an extra forbidden field or a lost public reveal. Publish the positions, expected sets and observation sequence. MD-006 must run them against real differentiated histories through the trusted adapter before any controller binds.

Delivery: Pending.

## MD-006 — Show permitted views and legal candidates

As a player or bot, I want one actor-facing view and candidate list so that I can
act without accessing authoritative state or reimplementing rules.

Depends on: MD-005, MD-006T. Spec: [SP-03](../specs/03-actions-views.md).

Acceptance:

1. The actor projection shows its hand, public battlefield/objectives/resources,
   current window, pending decision and safe receipt feedback. Opponent hand and
   deck order and private runtime metadata are absent.
2. Every available decision exposes bounded candidates with stable IDs and typed
   parameters; legal playable cards and valid targets are enumerated. Catalog
   action descriptions alone do not satisfy candidate generation.
3. For an actual pending defense, prewrite the exact set of blocker/target
   combinations plus pass, cost/budget and damage outcomes from MD-001F. Compare
   set equality, then replay each answer on a separate copy. Also try an
   ineligible blocker and a stale token. Apply the [same oracle](../specs/03-actions-views.md#candidate-contract)
   to each added mechanic. An unchanged-state mismatch fails. The sole external
   exception here is a deliberately closed session between listing and submit.
4. Use the same submit/poll/refresh interface later bound to both controllers.
   Execute real private draws with different identities but equal public counts
   in paired histories and admit an extra private opponent request in one.
   Submit the same visible action in both. Compare all actor-visible submission
   results, polled receipts, rejections, refreshes, public feedback, candidates
   and actor revisions. Later reveal the differing card through play and check
   that the visible identity changes. MD-014 repeats the case for preparation.
5. Host/controller lifetime tests show that closing a reader/view does not close
   the duel and ports from a closed session cannot operate on a new session.

Delivery: Pending.

## MD-007B — Rank fixture decisions through actor-safe inputs

Depends on: MD-003C. Parent story: MD-007.

Implement the stateless, stable-priority policy as a function of the frozen actor values. Exercise offense, defend/decline and retain cases, including a tie under permuted input ordering. Deliver that same policy function to MD-007L for live binding.

Delivery: Pending.

## MD-007S — Relaunch and resume a simple real session from disk

Depends on: MD-003. Parent story: MD-007.

Build fixture file and subprocess support around the trusted capture/restore entry points released and exercised by MD-003. Both invocations use that same composition. Save a simple legal position, start a second process, restore, issue the next fresh command and compare it with an uninterrupted control. Isolate files and capture invocations for reuse by MD-007D and MD-008X. Defense and semantic-corruption qualification still require MD-007D.

Delivery: Pending.

## MD-007L — Bind the bot and a human command source to real actors

Depends on: MD-006, MD-007B. Parent story: MD-007.

Bind the released policy and a nonblocking human command source to MD-006's qualified actor interface. Play a live active-seat decision, defender response and retain via safe receipts. Publish the same playable fixture host composition for headless and Godot callers. This releases MD-007T and, with the screen and packaged probe, MD-008P.

Delivery: Pending.

## MD-007D — Continue both defense splits and reject an impossible save

Depends on: MD-006, MD-007S. Parent story: MD-007.

Use MD-007S's two-process support with the actual MD-006 defense. Run both SP-06 splits (pending, then admitted/queued), the next new key and receipt, subsequent RNG-consuming play and the structurally valid impossible-reference rejection against a playable incumbent. Publish the real saves, identities and reproducible positions for MD-008X. This work can run while MD-007L binds the controllers.

Delivery: Pending.

## MD-007T — Run the predeclared ten-seed Shrine workload

Depends on: MD-007L. Parent story: MD-007.

Freeze the fixture configuration, policy, seeds and SP-06 limits before the run. Run the ten live duels plus the separate forced-limit case. Release the per-seed rows and classifications only on ten normal Shrine finishes and correct failure diagnostics. MD-007 joins this evidence with the disk splits.

Delivery: Pending.

## MD-007 — Complete headless fixture duels with a bot

As a player, I want an opponent that chooses through the same contracts so that
the first playable duel exercises real authority and decision handling.

Depends on: MD-007T, MD-007D. Specs: [SP-03](../specs/03-actions-views.md),
[SP-06](../specs/06-verification-saves.md).

Qualify one headless fixture candidate. Use the MD-007T workload and MD-007D
disk evidence when they exercised that candidate's relevant artifacts and inputs.
Run missing or affected cases and include the repeat/effective-input control.

Acceptance:

1. Bind the fixture bot only to the qualified actor interface. Use a stateless,
   stable ranking of legal candidates by explicit action priority and actor-safe
   IDs, including defense and retain. Record the ranking. No policy RNG or
   memory is needed for this fixture. Trusted issuer/command identity persists.
2. Before running, record the exact fixture package, starting position and
   policy for the [ten-seed workload and numeric bounds](../specs/06-verification-saves.md#fixture-batch). Record one
   row per seed with result category, counts and terminal evidence. Acceptance
   is ten normal third-Shrine finishes, zero rules adjudications, work-limit
   failures and faults. Exercise a deliberately low safety limit separately and
   verify the classification, diagnostics and absence of a fabricated winner.
3. Execute both [fixture disk splits](../specs/06-verification-saves.md#fixture-disk-continuation)
   in fresh processes. Compare pending actor/token/candidates, persistent issuer
   and next new command/receipt, single charge and resolution, and future
   state/facts/RNG. Reject a well-formed save with an impossible pending
   reference, then continue playing the incumbent duel.
4. Repeating a controlled fixture input under the same composition gives the
   same canonical semantic state and facts. Varying an effective input proves
   the comparison can detect a changed result.
5. An actual human command source can alternate with the bot across active-seat
   and defending-seat decisions; no callback blocks awaiting console or UI input.

Delivery: Pending.

## MD-008U — Exercise fixture input and prompts in a Godot scene

Depends on: MD-003C. Parent story: MD-008.

Add the fixture duel scene and C# input mapping to the shared MD-002D project on the MD-003C base. Build against the released actor types and use MD-002D's recorded preview command to launch this scene with supplied actor views. Exercise these inputs: select a unit/target, block or pass, retain zero/one, observe queued/rejected feedback and capture the exact candidate/token submitted. Label this harness preview-only and keep it outside the playable entry point. Reuse the scene and mappings at MD-008P.

Delivery: Pending.

## MD-008P — Play to the third opposing Shrine in the relocated export

Depends on: MD-002, MD-007L, MD-008U. Parent story: MD-008.

Wire the previewed scene to the common live fixture host and safe receipts. In the copied desktop export, have a human play, answer defense, retain, break the third opposing Shrine, inspect the winner and restart. Exercise duplicate/stale input and view lifecycle. Record the MD-008 walkthrough at its candidate revision. This can run during the headless workload and disk/host checks.

Delivery: Pending.

## MD-008X — Exchange a real pending save across the two hosts

Depends on: MD-002, MD-007L, MD-007D. Parent story: MD-008.

With the working packaged entry points, live composition and MD-007D's saved positions, capture on the actual headless/export composition and run both directions of headless/export save exchange in the relocated artifact. Compare identities and uninterrupted futures, then edit authoritative content and demonstrate mismatch rejection with a viable incumbent. Use fixture file controls in the export; this assignment does not require the human walkthrough.

Delivery: Pending.

## MD-008 — Play the fixture duel in Godot

As a player, I want a small readable duel screen so that I can finish a duel and
test the new architecture through actual interaction.

Depends on: MD-007, MD-008P, MD-008X. Spec: [SP-05](../specs/05-godot-host.md).

Qualify one fixture build with the headless, exported play and host-exchange
evidence. Record the actual binaries and authoritative identities. Accept an
existing run when its relevant artifacts and inputs match the integrated
candidate. Repeat the human walkthrough if the live interaction changed, and
both exchange directions if packaging, save handling or authoritative identity
changed. Run any case whose applicability to the packaged candidate is unproven.

Acceptance:

1. Launch a new fixture duel against the bot in an actual Godot runtime. Show
   hand, battlefield, three Shrines per seat, resources, acting seat/window,
   pending prompts and public resolution feedback using permitted projections.
2. Select and play a unit, declare an attack, answer a block/pass prompt and
   complete a retain choice. All choices submit domain candidates; UI code does
   not calculate legality, damage or costs.
3. Break the third opposing Shrine in the interactive walkthrough, verify the
   final board, winning seat and Shrine-break result on screen, then start a
   second duel. Recreate the view and verify the original session lifecycle.
   Detached views and stale controls cannot submit into a replacement session.
4. Animation/presentation waits do not change authoritative ordering. Rapid or
   duplicate input does not execute an action twice. Pending/rejected receipts
   leave the UI usable and show safe feedback.
5. Play the walkthrough in the copied desktop export outside the source tree,
   launched from an unrelated cwd with only packaged assets. Record revision,
   seed, choices, final board, result, versions and screenshots or recording.
6. Exercise the named [headless/export pair](../specs/05-godot-host.md#packaged-fixture-and-host-exchange).
   Record equal authoritative identities, exchange a fixture save in both
   directions, and reject the original save after changing an authoritative
   package value. The fixture harness may drive save/load for this gate.

MD-008 owns the [runtime suitability decision](../orchestrator.md#m1-runtime-suitability)
on the integrated fixture. Release broad rule implementation only after M1 passes.

Delivery: Pending.
