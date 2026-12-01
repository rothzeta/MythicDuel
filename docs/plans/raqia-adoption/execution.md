# Dispatching the Raqia adoption plan

The [release ledger](README.md#story-backlog) gives 48 suggested work units.
The Coordinator can group related rows into one bounded `sol-high` assignment
with a single owner, worktree and handoff. For example, one worker can build
and bind the fixture policy (MD-007B and MD-007L). Release its checked ranking
as soon as another worker needs it, and wait for MD-006 before live binding.
Keep separate owners where parallel work helps. The [fixture](stories/01-first-playable.md),
[full rules](stories/02-rules-content.md) and [delivery stories](stories/03-delivery.md)
define each consumer's prerequisites and each milestone's acceptance.

## Three-worker schedule

Fill a free slot as outputs arrive. These are examples for a three-worker pool. A Reviewer or Tester uses a slot when independent verification is warranted. A focused author check and Coordinator inspection suffice for small changes.

| When an input arrives | Slot 1 | Slot 2 | Slot 3 |
| --- | --- | --- | --- |
| First dispatch | MD-001F writes the fixture oracle | MD-002D builds the pin and releases the shared Godot project | MD-001R inventories the reference |
| Fixture rows and pin ready | MD-003C freezes fixture signatures, then MD-003 builds the real session | MD-002 proves packaged loading in editor and relocated export | Finish MD-001R/MD-001 or independently review the contract |
| Fixture signatures ready | Continue MD-003, then MD-004 on the live turn flow | As soon as free, MD-008U exercises the scene/input | MD-006T writes independent actor observations, then MD-007B implements ranking |
| Owned session ready | Continue MD-004 | MD-005P implements combat on prepared positions | MD-007S exercises real fresh-process storage |
| Real turn flow and combat ready | MD-005 joins them, then MD-006 proves safety/exact choices | Complete any ready scene, storage, policy or oracle work | Review/test the real adapter and hidden-history scenarios on the candidate |
| MD-006 qualifies | MD-007L binds the real controllers, then release MD-007T | MD-007D runs the two defense splits and refusal | Review either branch, or finish the scene/probe if open |
| Live binding and export probe available | MD-008P runs the human walkthrough as soon as its scene is ready | MD-008X runs exchange as soon as the real saves are ready | MD-007T runs ten seeds if still outstanding, then MD-007 joins its receipts with MD-007D |
| M1 candidate assembled | MD-008 decides suitability | Tester repeats affected cases on the same revision | Independent Reviewer checks required evidence and dispositions |
| M1 passes | MD-009C releases the typed contracts, then MD-010 | MD-011 when released | MD-009 when released. Before that, pull MD-018U or MD-019P |
| Budget and zone rules ready | MD-012 combat | MD-013 evolution | Pull MD-014P after zones, MD-015A after resources, or MD-017P, then review the two real rule modules |
| Trigger inputs arrive | MD-014 tactics when its slots are ready | MD-015 after combat and awakening, independent of evolution | Pull MD-016R, MD-016E, MD-020U or independent scenario review as inputs release |
| Combined domain ready | MD-016 activates all three decks | Tester exercises mirrors and cross-rule positions | Reviewer checks row evidence. Finish any outstanding M3 preparation in a free slot |
| M2 passes | MD-017B binds the baseline, then MD-017 | MD-018A connects working controls to a full-deck decision, then MD-018 | MD-019 after the baseline, or MD-020 as soon as its three inputs arrive |
| M3 candidate assembled | MD-021 joins stateful policy and saves | Tester exercises full-deck batches and runtime/export | Reviewer checks one combined revision |
| M3 passes | MD-022 cutover, followed by MD-023 fresh-environment delivery | Retest the supported POC and entry points | Review the cutover and witness the fresh-checkout exported duel |

If a slot is waiting for the desktop, a maintainer ruling or another worker, choose a ready independent row or assign an independent review/test on an identified revision. Keep one writer per path. When all ready assignments have owners, leave the slot available. Reserve the desktop for interactive runs, or use separate supported displays/profiles. Give each job its own save, package copy, output and Godot user directory. Preserve failing evidence.

## File ownership

MD-001F and MD-001R may start in the fixed, disjoint `reports/adoption/reference/fixture/` and `reports/adoption/reference/inventory/` directories. MD-001 writes the separate `reports/adoption/reference/matrix/` inventory. Before any other parallel implementation edits, MD-002D alone chooses the project paths and publishes `docs/adoption/ownership.md`. Its initial scope is the dependency/bootstrap, project/build files, minimal probe build and that manifest. Its release revision contains the shared `project.godot`, managed `.csproj` and resolved project references. Build the managed project with the pinned SDK. Record the project root, exact build and named-scene preview commands, editor/template pair and package copy layout. The actual packaged-run checks belong to MD-002.

Before concurrent edits, allocate each active assignment its files or exclusive subtrees. Name the writer for each shared file and record transfers at joins. Allocate test, support and data paths where the work needs them. Later revisions to the manifest themselves have a single named writer, initially MD-002D and then MD-009C for full-rule allocations. The Coordinator records transfers in the assignment.

| Family | Path choice to bind in the manifest |
| --- | --- |
| Engine, App, Sim, Godot | New domain (proposed `MythicDuel.Engine/`), common host composition, headless entry (proposed `MythicDuel.Engine.Sim/`), and Godot project. A slash suffix below identifies a specific exclusive file/subtree within it. |
| Test, Support, Evidence | Use existing tests and helpers where applicable. Allocate exclusive `Test/<ID>/`, `Support/<ID>/` or `reports/adoption/<ID>/` paths where a batch needs new files. Reuse released helpers read-only. |
| Build and entry points | Name the actual solution/project files, bootstrap/check scripts, headless entry, Godot root scene/project/export presets, authoritative state/codec, command/actor contracts and install-time content paths individually. Include the probe and fixture in the distributable under distinct names. |

The table below allocates **production** ownership in addition to the unit's private tests, support and evidence. Within a row, mark which existing files the worker may modify. A family is exclusive unless the manifest records a serial transfer. MD-003C owns actor signatures. MD-003 owns the single state owner, codec, trusted raw ports, base composition and its live in-memory capture/restore entry points. MD-004, MD-005 and MD-006 take the required common fixture call sites in that order. MD-005P owns only the pure combat function. MD-007L owns live controller binding and common host creation, MD-007S the separate file service. MD-008P owns the live scene and MD-008X the export's file-exchange test entry. MD-002 owns the probe scene and configures the export preset to include the named scenes/resources. MD-008U owns the separate preview scene and launches it with the command from MD-002D. Both consume the shared project files released by MD-002D. Probe and playable package sources are disjoint; each build stages its own manifest/definition under the same installation-relative path. Each can launch a named scene/entry without changing the other's scenes or the shared project.

For M2, MD-009C records exact state members, rule inputs/outputs, codec contributors and explicit registration sites needed for the selected mechanics. Assign individual files for those members and round trips, including each extension of view/candidate construction. Keep one published duel state and one canonical codec. Workers can test a selected rule in a real session by explicitly composing the released rule plus its prerequisites in their own scenario setup. MD-016 alone owns the tied-game rule, final registration, ordered cross-rule calls, package activation and the combined coverage matrix after MD-001's handoff. An unexpected change to a common signature goes to its named owner in a narrow amendment, followed by retest of affected consumers. No worker edits shared files speculatively or creates a second scheduler, command ledger or state owner.

## Bounded dispatch briefs

Each row names its deliverable, the check that makes it usable and the receiver who integrates or qualifies it. Use the ledger prerequisites for that part of a batch. At qualification, the owning story accounts for its acceptance cases on the combined candidate. A result that already covers the same relevant inputs can serve both the producer and the join.

| ID | Owned production changes or durable output | Dispatch outcome and acceptance scenario | Receiver |
| --- | --- | --- | --- |
| MD-001F | reference/fixture | Record fixture costs, targets, windows and independent two-blocker/pass oracle against the identified POC. | MD-003C |
| MD-001R | reference/inventory | Export the actual catalog, disposition all 77 + 7 tests and reproduce the disputed positions. | MD-001 |
| MD-001 | reference/matrix | Join both inventories with source, ruling/owner and scenario for every row. | MD-009C |
| MD-002D | Pin, build files, shared `project.godot` and `.csproj` with managed references, ownership manifest | In the clean consumer checkout, observe a real headless operation and build the shared Godot project. Record its root, reference paths and named-scene preview command. | MD-003C |
| MD-002 | Godot/Probe, probe preset/package and export-copy recipe | In-process and relocated export observe file-backed value, edit it and relaunch, plus required Foundation checks. | MD-008 |
| MD-003C | Engine/FixtureContracts and App/FixtureHostContract | Compile a consumer of the safe actor/host shapes with retain, two-blocker defense and safe feedback examples. | MD-003 |
| MD-003 | Engine/Session, App/Session and App/ActorAdapter | Check isolation and safe submit/poll/refresh. After a fixture commit, capture in memory at the live boundary and restore its owner value and stored receipt. Publish trusted capture/restore calls to MD-007S and the immutable position to turn/combat workers. | MD-005 |
| MD-004 | Engine/FixtureTurns, playable fixture content and turn call site | Real draw, play, retain, reshuffle and active window. Waiting leaves the duel intact. | MD-005 |
| MD-005P | Engine/FixtureCombat/Calculation | Exact direct/blocked/unblocked damage, costs, targets and terminal change on prepared immutable positions. | MD-005 |
| MD-005 | Engine/FixtureCombat/Resolution, persisted attack fields and turn/combat join | Live Shrine attack pauses, stale reply rejects and the selected defense charges/resolves once. | MD-006 |
| MD-006T | Test and Support only | Compare independent expected choices and complete actor observations. Show that deliberate sample omissions/leaks fail the comparator. | MD-006 |
| MD-006 | Engine/FixtureProjection and fixture actor/adapter qualification | Real private draws, extra private admission/idle step, later reveal, exact blockers and cost and damage outcomes on separate copies. | MD-007L |
| MD-007B | Engine/Bots/FixtureRanking | The same production ranking picks legal attack, defense and retain using safe inputs even if listed candidates are reordered. | MD-007L |
| MD-007S | App/FixtureCheckpointFiles, Sim/CheckpointChild | Wrap the MD-003 capture/restore calls with file I/O and resume in a fresh process against an uninterrupted control. | MD-007D |
| MD-007L | App/FixtureControllers and Sim/LiveFixture | Bind real actors, alternate a human command and ranked bot across defense/retain, observe safe receipts. | MD-008P |
| MD-007D | Support and Test for defense splits and impossible-save input | Run both fresh-process defense splits, check queued/new keys, facts/RNG and incumbent after failed semantic restore. | MD-007 |
| MD-007T | Sim/FixtureWorkload and declared workload data | Log seeds 1–10, all normal third-Shrine finishes, plus a separate deliberate limit failure. | MD-007 |
| MD-007 | Headless fixture integration tests/evidence | Qualify one headless candidate using applicable ten-seed and disk results, run missing or affected cases and check the effective-input control. | MD-008 |
| MD-008U | Godot/FixtureScreen and preview-only scene harness | Launch the dedicated scene in the released MD-002D project from the MD-003C base. Select a candidate/token and display queued/rejected feedback from authored actor examples. | MD-008P |
| MD-008P | Godot/LiveFixture scene and input adapter | Human third-Shrine victory in relocated export, final board, restart and stale/duplicate controls. | MD-008 |
| MD-008X | Godot/Exchange and Sim/Exchange | Exchange both ways on the named shipped pair, reject a changed package with live duel intact. | MD-008 |
| MD-008 | Fixture qualification evidence and suitability decision | Review one integrated export/host pin with one schedule, ledger and owner. Resolve a material runtime cost under the orchestrator's decision policy. | MD-009C |
| MD-009C | Engine/ContentContracts, common full-rule state/codec seams and path manifest | Compiled definition and prepared position identify the same host and cost. Allocate every rule row, state field and call site. | MD-016 |
| MD-009 | Engine/ContentCompiler and full package files | Real compiled definitions, canonical identity, negative bindings and an explicitly staged subset. | MD-016 |
| MD-010 | Engine/Rules/Resources | Eight-turn seat sequence, cap/retain, Presence replacement, Pack-first budgets at the boundary. | MD-012 |
| MD-011 | Engine/Rules/Zones | Disperse/replacement moves exact cards and Memory, preserves old view, refuses invalid links. | MD-013 |
| MD-012 | Engine/Rules/Combat | Run real combat against budgets/zones, assert Guard, Pierce, damage, cleanup and exact legal replies. | MD-014 |
| MD-013 | Engine/Rules/Evolution | Evolve at full Presence with real zone transitions, inherit deeds/attachments and reject illegal levels. | MD-014 |
| MD-014P | Engine/Rules/PreparedSlots | Real owner replacement, private identities and correct Forgotten destination on controlled boards. | MD-014 |
| MD-014 | Engine/Rules/PreparedTriggers | Actual attack/damage/evolution triggers suspend/resume once and distinguish the permitted public reveal. | MD-016 |
| MD-015A | Engine/Rules/Awakening | Choose, pay, awaken and switch Lineage at the Memory threshold; verify legal options. | MD-015 |
| MD-015 | Engine/Rules/Objectives | Exercise the selected Shrine/Ancestor triggers and exact two zero-cost Smith attachments. | MD-016 |
| MD-016R | Engine/Effects/Rites | Resolve assigned Rites with real payments/destinations, both Milk and Ash thresholds and the ruled Red Moon positions. | MD-016 |
| MD-016E | Engine/Effects/CardEvents | Test each assigned residual non-Rite binding on the actual event and on a changed input. | MD-016 |
| MD-016 | Engine/Rules/Adjudication, final registration, matrix and activation | Activate three complete decks, replay timeout/mirrors and cross-rule cases, reject an unsupported binding. | MD-021 |
| MD-017P | Engine/Bots/PolicyMemory | Commit a selected nontrivial policy state in a legal operation and verify the declared refusal/rejection behavior. | MD-017 |
| MD-017B | Engine/Bots/Baseline | A named baseline chooses a real attack, defense and effect on full-deck candidates. | MD-017 |
| MD-017 | Engine/Bots/FullPolicies | Qualify the selected policy equivalents, matchup bounds and the noninitial state position. | MD-021 |
| MD-018U | Godot/SaveControls and App/PlayerSaves | Drive callable controls to restore a pending fixture and leave the incumbent playable on a load error. | MD-018A |
| MD-018A | App/FullDeckSaveBinding and Godot/FullSaveHarness | Save, relaunch, answer a real full-deck choice and reject an incompatible save. | MD-020 |
| MD-018 | App/SaveValidation, save error UI following MD-018U handoff | Qualify actual advanced splits, failed writes, full host exchange and conditional Red Moon continuation. | MD-021 |
| MD-019P | Sim/ReportReducer | Recompute result totals and realized counters from real fixture traces, including a forced-limit run. | MD-019 |
| MD-019 | Sim/FullReports and single/batch/catalog CLI | Run the declared 100-game measured full-deck batch and check the ruled tie and aggregate arithmetic. | MD-021 |
| MD-020U | Godot/DecisionControls | Map supplied advanced permitted views to exact candidate choices in a running scene. | MD-020 |
| MD-020 | Godot/FullDuel | Actual plays across factions and mirror, advanced prompts, integrated save/load and recovery. | MD-021 |
| MD-021 | Combined qualification evidence and cross-story tests | Qualify the matrix, batch and privacy evidence for one build and exercise the joint stateful-policy/save and rejection cases on that build. | MD-022 |
| MD-022 | Supported entry points, reference labels, root docs and obsolete V2 scaffolding | Supported commands invoke real domain, required checks fail if missing, POC remains runnable. | MD-023 |
| MD-023 | Release recipes, operator guide and final evidence | Fresh supported environment builds, checks, exports and plays a completed duel. | Coordinator |

### First assignment to copy

> **MD-001F v1 · Implementer · sol-high.** From the worktree root, read AGENTS.md, MD-001F and SP-04. Use the Coordinator's recorded plan-bearing base and unused branch `task/adoption-md-001f`. No predecessors. Own `reports/adoption/reference/fixture/**` and your report `reports/adoption/MD-001F/handoff.md`. Preserve code, prior evidence and MD-001R's inventory. Record `git rev-parse HEAD` as the worker base. Record the historical POC commit separately with `git rev-parse 69407109647d415650f42c0be775a77dbea389e4^{commit}` and inspect its resolver with `git show 69407109647d415650f42c0be775a77dbea389e4:MythicDuel.Core/Game/GameEngine.cs`. Trace the fixture Shrine attack, two eligible blockers, an ineligible unit and pass against the supplied sources. List exact targets, charges, damaged objects, choices and allowed feedback before inspecting any new generator. Identify the rule evidence for the retain and terminal boundaries. Record actual commands/results and flag any missing ruling. MD-003C receives the checked fixture rows. Return a validated Ruach handoff and the unchanged assignment under the repository's delivery convention. No desktop, GPU or private package access is required.

For a later assignment, copy the relevant rows into one brief. Record the
plan-bearing base, owned paths, inputs required by each row, focused acceptance
and handoff destination. Allocate a separate branch, worktree and runtime
resources for concurrent work. Keep the POC and other owners' paths protected.
A batch can report several released inputs in one handoff.

## Reading the graph

The preceding plan had 23 stories plus four subgates, 27 nodes, 41 prerequisite edges, 17 full-ready layers and a largest layer of four. This plan has 23 stories plus 25 release units, 48 suggested cuts. The actual number of assignments depends on grouping. The ledger has 84 edges, 20 unweighted layers (a longest path of 20 nodes) and a largest layer of five. Counting only the **same 27 acceptance IDs**, contracting paths through new releases while retaining predecessor reachability, gives 17 layers and a largest layer of four in both plans. These counts describe dependencies between usable outputs. The maintainer response time for any open row is external. A delayed Red Moon award adds MD-016R’s prepared position as a direct MD-018 input, already an ancestor via MD-016. This adds one explicit edge while preserving layer counts. Layer width counts every ready node at once with unlimited workers. The three-slot schedule dispatches continuously as real outputs arrive.

The fixture's serial authority path still runs through the owned session, live turn/combat join, actor privacy qualification and live controller binding. The new concurrency comes from moving actual work off that path. The Godot probe overlaps headless construction, the scene/oracle/ranking precede live defense, combat math and disk tooling overlap turn rules, and exported play can start before the ten seeds or disk qualification finish. Full-domain activation, the stateful-policy/save join and the fresh exported duel remain serial acceptance points. After the first assignments, record active work, integration/review time and waits for desktop access or rulings separately before estimating elapsed delivery.
