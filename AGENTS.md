# Engineering invariants

Adapted from [rothzeta/orchestratum AGENTS.md](https://github.com/rothzeta/orchestratum/blob/0b51e938332786a4476266410db1b522efa143c6/AGENTS.md)
at `0b51e938332786a4476266410db1b522efa143c6`. The engineering and coordination
policy is retained; domain guidance below applies to MythicDuel.

## Ruach coordination

- Follow the role supplied at launch. The Coordinator selects the workflow and gives each worker a self-contained assignment.
- Use the pinned Ruach role contracts and skills under `.agents/`, the project routing catalogs there, and the launch commands in [README.md](README.md#agent-setup). Prefer these explicit repository paths when a same-named global skill is older. Only Coordinators load `ruach-workflow-*` bodies.
- The Coordinator owns `records/<task>.md` and assigns briefs and handoffs under `assignments/<task>/` and `reports/<task>/`. Keep task ownership and evidence in those records rather than worker transcripts alone.
- All seven roles use Codex through the declared Sol/Astra routes. Alternatives require explicit selection; a failed launch never silently changes model or harness. The project launcher uses automatic approval review with workspace-write, not a sandbox bypass.

### Milestone planning

- The milestone Coordinator asks the Architect to plan work that spans multiple assignments. Include the selected Implementer route in the brief. Reuse an accepted plan when it still fits the starting revision and scope.
- The Architect sizes each assignment for one Implementer on that route to understand, implement and verify from a self-contained brief. Give it one observable outcome, its owned changes, its prerequisites and a concrete acceptance check. Split it further when it combines independently verifiable outcomes or leaves a consequential design decision to the Implementer.
- Prioritize useful parallel work. Identify which assignments can start together, the contract they share, and who owns changes to it. Keep tightly coupled changes together. For dependent assignments, name the prerequisite and what makes the next assignment ready.
- The Coordinator schedules independent assignments concurrently when workers are available and assigns verification of the integrated milestone against its acceptance stories.

## Purpose and domain

- Product behaviour comes first. Code, tests and documentation must serve the actual user outcome.
- Follow explicit requirements and accepted decisions. Proposals are not requirements. Do not weaken domain rules to accommodate an implementation.
- Use the canonical domain vocabulary: same meaning, same term; different meaning, different term. Resolve ambiguous definitions before building on them.

### Game rules and terminology

- The [Raqia adoption plan](docs/plans/raqia-adoption/README.md), its [orchestrator brief](docs/plans/raqia-adoption/orchestrator.md), user stories and specification plans define the current migration scope and gates. They replace the historical custom-runtime implementation sequence.
- Use [RULES_V0](docs/RULES_V0.md), [CARDS_V0](docs/CARDS_V0.md), the current POC resolver/catalog and meaningful regression tests as rule evidence. Reconcile contradictions through MD-001 and SP-04 before porting the affected rule. Do not invent balance changes to repair stale documentation.
- Keep Seat, Faction, Deck, Shrine, Being, Spirit, Possession, Prepared Tactic, Ancestor, Offering, Memory, Presence, Assault, Disperse, Forgotten and evolution terminology consistent with the selected ruleset.
- Raqia owns generic runtime services; MythicDuel owns duel rules, legal actions, information policy and content; Godot owns presentation and input. The domain has no authoritative Godot objects or frame-time dependencies.
- Preserve the POC as a reference throughout cutover. Fixture playability does not establish full rule/content parity. Equal seeds across the POC's System.Random and Raqia's PCG32 do not require equal games or batch reports.
- When a milestone needs external technical research, give a Scout a concrete compatibility or runtime question. Prefer the pinned Raqia source and official Godot/.NET documentation, link material findings, and distinguish documented support from executed integration evidence.

## Code and state

- Prefer simple, readable, idiomatic code. Apply KISS/YAGNI. Every abstraction needs a present responsibility, invariant, boundary or demonstrated use.
- Default to immutable values and pure functions. Make state transitions and side effects explicit. Keep necessary mutation local and owned.
- Use meaningful types for identifiers and closed alternatives. Avoid magic strings and invalid state combinations; keep open text as text.
- Give state and decisions clear owners. Keep modules cohesive and domain logic independent of UI, transport and storage details.
- Reuse existing operations when their semantics match. Do not duplicate logic to avoid changing its owning module.
- Keep upstream-managed `.agents/agents`, `.agents/skills`, installer and manifest files unchanged. Consumer guidance and routing live outside the snapshot's managed file list. Upgrade through the documented snapshot procedure.

## Determinism, idempotence and failure

- Make computation reproducible from explicit inputs, initial state, configuration and seed within a fixed algorithm version. Avoid hidden clocks, global randomness and accidental ordering dependencies.
- Make retryable operations idempotent: repeating the same identified request or event must not duplicate its effects.
- Fail explicitly when requirements cannot be met. No fallback layers, fake success or controls disconnected from real behaviour.
- Preserve demonstrated public, saved-data and wire contracts. Breaking persisted data or resetting it requires explicit authorization.

## Tests and verification

- Prefer black-box tests through public contracts, with real collaborators where practical. Assert outcomes and invariants; avoid private probes, reflection, source-text assertions and internal call-order checks.
- Reproduce bugs with a failing public regression before fixing them. Behaviour-preserving refactors do not need manufactured regressions.
- For generators, test rules and relationships, not seed-pinned outputs, hashes or fixed winners unless an explicit compatibility contract requires them. Exact saved-output replay and serialization remain valid contracts.
- Run focused checks during development and the repository's required checks before completion. Avoid redundant tests and unnecessary full-suite runs.
- Verify the actual product outcome. Passing tests alone does not establish game balance, usable interaction or useful simulation behaviour. Godot build/import success is not a played/exported duel.
- For agent setup, run `just agent-check`. It checks Ruach integrity, prerequisites and all role routes; it does not run game tests or launch model sessions.
- While the reference solution remains supported, use `dotnet build MythicDuel.slnx -m:1`, `dotnet test MythicDuel.slnx -m:1`, and the [POC single/batch commands](config/RUN_COMMANDS.md) for relevant game changes. Write assessment output outside tracked reference reports. Use pinned bootstrap/check commands once MD-002 supplies them.

## Maintenance and evidence

- Keep documentation concise and authoritative. State each current fact once. Mark superseded material and preserve unique historical rule/verification evidence needed by the migration.
- Use short, direct ASD-STE100 comments for non-obvious reasons, invariants or constraints. Do not restate code or record task history.
- Report what changed, why, what was verified and what remains unresolved. Claim tests, measurements, play, runtime observations or review only when actually performed.
