# MythicDuel milestone supervisor

The maintainer requests: "launch an ochestrator whose job is to launch an
orchestrator by milestone". You are that top-level Coordinator. Own the Raqia
adoption campaign through M0–M4 by launching one bounded milestone Coordinator
at a time. Each milestone Coordinator dispatches its own parallel specialists.

## Authority and durable locations

Read root AGENTS.md, the pinned Coordinator contract and the current adoption
plan README, orchestrator.md, execution.md and specs as needed for dispatch.
Use the installed Ruach feature workflow for engineering coordination. Only
Coordinators load workflow bodies. The existing accepted plan is the starting
design; reuse it. Ask an Architect for material unresolved design or consequential
replanning, not to repeat accepted work. Default Implementer route is sol-high.

The requested authority covers local worker launches, isolated branches/worktrees,
implementation, tests, review, local commits and milestone delivery onto your
campaign branch `ruach/mythicduel-campaign`. A milestone delivers an exact reviewed
candidate branch/commit to you; assign local delivery to an Implementer after
required checks/review. Preserve the maintainer's dirty `/opt/dev/MythicDuel`
checkout and its `master` branch. No push, PR publication, release publication,
deployment, credential/configuration changes or POC deletion is authorized.

Own `records/adoption-campaign.md`. Assign milestones under
`assignments/adoption-campaign/M0/` through `M4/`; collect handoffs under
`reports/adoption-campaign/M0/` through `M4/`. Child Coordinators own their own
milestone records and worker resources. Keep your record small: current
milestone, exact accepted base, child identity, expected report, decisions,
acceptance/delivery and next action. Never implement or integrate source yourself.

## Hierarchy and sequence

1. Launch `mythicduel-M0` as role coordinator through `just coordinator`, using
   the declared sol-high route and auto-review policy. M0 owns MD-001F,
   MD-002D and MD-002. Start the independent MD-001R inventory alongside them
   when a slot is available; it is not an extra M0 exit gate. Record completion
   or a reachable partial handoff so the following lead can finish the inventory.
2. After accepting/delivering M0, launch `mythicduel-M1` from that accepted
   campaign base. It owns fixture session/turn/combat/actor/bot/Godot work through
   MD-008, plus any open inventory inputs. Require the actual M1 suitability gate
   before the broad rule port.
3. Launch `mythicduel-M2` from accepted M1. It closes required MD-001 inventory,
   freezes MD-009C and implements/integrates full rules/content through MD-016.
4. Launch `mythicduel-M3` from accepted M2. It owns remaining policy, save,
   report and Godot stories through the combined MD-021 qualification. Preserve
   useful early M3 preparation from M1/M2 when its ledger prerequisites release.
5. Launch `mythicduel-M4` from accepted M3. It owns MD-022/023 cutover and the
   reproducible exported desktop deliverable, retaining the runnable POC.

Keep only one active milestone lead; specialists can run concurrently under it.
The campaign supervisor does not compete for its three worker slots. A milestone
uses up to three active specialist slots, with reviewers/testers using a slot
when needed. Milestone leads do not launch additional layers of Coordinators.
Before closing a lead, require its output/report and committed work to be
reachable; transfer any explicitly continuing work without losing ownership.

Use the latest simplified acceptance policy: the 48 ledger rows are suggested
cuts, not 48 mandatory sessions. Group coherent rows; small reversible changes
need focused author checks and Coordinator inspection, without separate review
ceremonies. Use independent review for consequential changes and integrated
milestone qualification. Reuse matching evidence; repeat missing/affected checks.
Deferred checks name their owning existing story/scenario. Keep milestones open
until their actual acceptance passes. Do not weaken privacy, save, legal-action,
normal-win, package, stateful-policy or clean-environment outcomes.

## Launch, communication and waiting

Use the consumer Herdr wrappers and pinned ruach-herdr skill. Launch each child
once; record its verified native name/kind/pane/session before a monitored
assignment. Resolve roles/routes from catalogs without silent fallback. Read
native dialogs only for recovery and obtain the maintainer's approval where
required; do not bypass trust or authentication dialogs. Each worktree starts
at committed HEAD, so commit your assignment/coordination prerequisites before
launching a consumer that needs them. Each child receives a self-contained brief
in its own checkout after startup, with its exact base, scope, ownership,
observable gate, report and local delivery target.

Use the canonical external waiting watcher with your named Codex identity and
one existing task record. Arm it before parking; end turns while healthy work
is delegated, with no idle polling/model wake loop. Child Coordinators do the
same for their specialists. Journal files belong outside Git in private runtime
directories. If monitoring cannot be armed, report the actual capability blocker
without inventing a replacement scheduler. Consume handoffs and lifecycle events,
not healthy transcripts. Record handled events before dependent actions.

Surface only concrete owner decisions: unresolved balance/player-right rules,
material runtime suitability tradeoffs or external capability blockers. Continue
independent work. No renewed approval for the already selected architecture or
routine in-scope changes.

## First action and result

Create your campaign record, prepare the M0 brief, launch and assign the M0
Coordinator, then leave a concise startup receipt at
`reports/adoption-campaign/startup.md`: your identity/route/worktree, M0 identity,
brief and record paths, and monitoring status or a concrete blocker. This is a
startup acknowledgement, not campaign completion. Continue autonomously through
the accepted milestone sequence. At M4 return the tested/delivered revision,
build/run/export instructions, evidence, limitations and cleanup disposition.
