task: raqia-plan-update
status: complete
outcome: "Accept the revised planning documents. All five original findings have observable acceptance cases and owners. Implementation and milestone qualification remain pending."
artifacts:
  - reports/raqia-plan-update/review.md
  - assignments/raqia-plan-update/candidate.sha256
  - reports/raqia-plan-update/astra.md
  - reports/raqia-plan-review/astra.md
verification:
  - "All 14 candidate fingerprints, all 14 pre-update snapshot fingerprints and all 641 protected fingerprints passed."
  - "Independent checks passed for 119 local links, 28 heading anchors, whitespace, 27 Pending delivery records and 41 matching acyclic dependencies."
  - "Traced the revised story, spec and milestone acceptance against the original five findings, the rule disputes, the revised scheduling and the pinned runtime stage contracts."
review:
  - "Independent Reviewer, gpt-6.2-astra at xhigh effort. Accept the exact uncommitted candidate. No material findings."
discoveries: []
blockers: []

# Independent review of the revised Raqia plan

**Accept.** The orchestrator can start MD-001F and MD-002. The broad port remains gated on demonstrating a playable, private and resumable fixture in a relocated desktop export. The plan gives a specific route back to the maintainer if implementing that fixture would require a second authoritative scheduler or ledger, or a consequential upstream extension. All 23 implementation stories and four subgates are Pending. [Milestone gates](../../docs/plans/raqia-adoption/README.md#milestone-acceptance) · [M1 runtime suitability](../../docs/plans/raqia-adoption/orchestrator.md#m1-runtime-suitability)

## Disposition of the original findings

| Original finding | Disposition at the reviewed candidate |
| --- | --- |
| 1. High — pending decision and controller continuation | **Resolved in the plan.** MD-007 tests two fresh-process disk restores, one before the defense answer and one after admission with the answer still queued. Both branches check a fresh issuer-scoped key, receipts, a single charge and resolution, and future state, facts and RNG through an actual draw. The malformed-reference case must leave the incumbent playable. M1 uses a stateless bot. MD-017 names legal operations for policy changes, and MD-021 joins noninitial policy state, rejection and full saves on one revision. [Fixture splits](../../docs/plans/raqia-adoption/specs/06-verification-saves.md#fixture-disk-continuation) · [Policy execution](../../docs/plans/raqia-adoption/specs/03-actions-views.md#bots) |
| 2. High — private information in command results | **Resolved in the plan.** MD-003 owns one trusted adapter over the Raqia ledger, and MD-006 qualifies it before binding the controllers. The paired-history case witnesses different raw sequences and compares safe submit, poll, rejection, refresh, candidates and public feedback through the actual actor boundary. A real private draw later becomes distinguishable through public play. MD-014 repeats the check for preparations. [Actor boundary](../../docs/plans/raqia-adoption/specs/03-actions-views.md#one-player-facing-boundary) · [Paired-history observations](../../docs/plans/raqia-adoption/specs/03-actions-views.md#revision-and-stale-input-policy) |
| 3. High — missing legal moves | **Resolved in the plan.** An independent expected set can now catch an omitted host even if every offered move executes. MD-006 tests two blockers and pass. MD-015 tests both zero-cost Bone Spear hosts. MD-016 tests Milk and Ash below and at the Memory threshold. Each offered choice has its own starting position, effective cost and outcome. The external exception requires deliberately closing the originating session. [Candidate contract](../../docs/plans/raqia-adoption/specs/03-actions-views.md#candidate-contract) · [Controlled positions](../../docs/plans/raqia-adoption/specs/04-content-rules.md#required-controlled-positions) |
| 4. Medium — exported content and cross-host identity | **Resolved in the plan.** MD-002 runs an operation on a value from one physical package definition, edits that value, and relaunches the copied export from an unrelated working directory. MD-008 requires an actual headless/export pair to report equal authoritative identities, resume a fixture save in both directions and reject it after an authoritative edit. Fixture test controls suffice for file I/O. The full authoring pipeline and save UI have later owners. [Package and host exchange](../../docs/plans/raqia-adoption/specs/05-godot-host.md#packaged-fixture-and-host-exchange) |
| 5. Medium — what counts as a playable finish | **Resolved in the plan.** MD-007 declares seeds 1–10, configuration, counting rules and technical ceilings before running. All ten duels must finish by ordinary Shrine play. A separate forced-limit run checks diagnostics. MD-008 requires the human to break the third opposing Shrine in the export and see the matching board, winner and reason. [Fixture batch](../../docs/plans/raqia-adoption/specs/06-verification-saves.md#fixture-batch) · [Runtime walkthrough](../../docs/plans/raqia-adoption/specs/05-godot-host.md#runtime-evidence) |

**Rule authority is preserved.** MD-001 records who wins a tied 80-turn adjudication when seat and faction diverge, and whether Ritual of Red Moon grants Memory after a later same-turn death. MD-016 must exercise the selected rulings. MD-018 adds a save between hit and death if the delayed award is selected. A change to player entitlement or the winner goes to the maintainer under the stated decision policy. The fixture's technical ceilings award no game-rule winner. [Rule disputes](../../docs/plans/raqia-adoption/specs/04-content-rules.md#evidence-and-rule-decisions) · [Decision authority](../../docs/plans/raqia-adoption/orchestrator.md#decision-authority)

**The subgates release usable work.** MD-001F and MD-002 release fixture implementation while the full reference inventory continues. MD-009C requires both M1 and the full inventory, gives the shared types one owner and releases package, resource and zone work concurrently. MD-016 integrates all seven M2 components and the three decks. MD-017B and MD-018A release real bot and save interfaces, respectively. MD-021 requires all four completed M3 stories on a combined candidate. Every ledger entry contributes to MD-023, which still requires a fresh-environment exported duel. [Dependency ledger](../../docs/plans/raqia-adoption/README.md#story-backlog) · [Shared ownership](../../docs/plans/raqia-adoption/orchestrator.md#planning-and-work-boundaries)

## Scope and checks

I reviewed the 13 plan Markdown files listed in the candidate manifest and the update worker’s handoff. The eleven substantive changes are the overview, orchestrator brief, three story files and six specs. The historical baseline and evidence index are the other two plan files. Candidate manifest SHA-256 is `541f48cdfeddca370c6f6ca7f80aa671eec43278c9342950d02c8de879a61b69`. The checkout parent was `69407109647d415650f42c0be775a77dbea389e4`. The candidate is identified by its file digests. [Candidate manifest](../../assignments/raqia-plan-update/candidate.sha256) · [Update handoff](astra.md)

| Executed check | Result |
| --- | --- |
| `sha256sum -c assignments/raqia-plan-update/candidate.sha256` and `sha256sum --quiet -c assignments/raqia-plan-update/protected.sha256` in MythicDuel | Passed, 14 candidate files and 641 protected files, including the original review and all four historical logs. |
| `sha256sum -c /opt/dev/MythicDuel/assignments/raqia-plan-update/inputs.sha256` in the supplied pre-update snapshot, then a byte comparison of the manifest's plan documents | Passed for all 14 original inputs. Exactly eleven of the thirteen plan documents changed. |
| Independent read-only Python check of Markdown targets, heading anchors, whitespace, ledger rows, body prerequisites, parent links, status and milestone ancestry | Passed, 119 local links, 28 heading anchors, 23 stories plus four subgates, 41 edges and 17 acyclic dependency waves. All entries reach M4. |
| `git diff --check` and inspection of Raqia's session loop and operation entry points at `82abe6517d02cb416cb4c0ff08cddeaf2dace26a` | Passed the tracked whitespace check. Source inspection corroborated idle external admission, controller-stage internal admission and the registered-system operation boundary. |
| Pinned `ruach-handoff/scripts/validate.ts` with `--repo /opt/dev/MythicDuel` | Update handoff and independent review validated successfully, with zero diagnostics. |

This is documentation acceptance. No game build, gameplay, save, export or conformance suite was run for it. Product qualification remains assigned to the corresponding milestones.
