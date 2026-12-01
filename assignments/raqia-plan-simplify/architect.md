# Make plan acceptance proportionate to the change

The maintainer asks to review the plan for unduly complicated gates/checks on
simple changes that can be accepted locally and verified later. This continues
the current Astra xhigh planning work. Act as Architect, using the pinned
Architect contract, `ruach-simplification` and `ruach-handoff`. Target the
existing `sol-high` implementation route. Read root AGENTS and the full current
plan, especially the definition of done, execution.md's mandatory dispatch
language, orchestrator evidence/review requirements and SP-06 checks.

Edit only the existing plan README, orchestrator, execution schedule, stories
and six specs where needed; write `reports/raqia-plan-simplify/architect.md`.
Keep source reviews, baseline/evidence, code/configuration, root AGENTS and
Coordinator records/assignments unchanged. No commits, pushes, game work or
worker launches. Do not load Coordinator workflow bodies.

Make a bounded review and apply justified simplifications in place. Avoid a new
checklist system, document hierarchy or wholesale redesign of the backlog.

- Identify blanket gates lacking a concrete failure they prevent. In particular,
  remove mandatory one-worker/branch/test/report/independent-review ceremonies
  for every lettered row when a coherent batch is simpler. Keep useful parallel
  ownership and real producer/consumer contracts. Rows may be combined into one
  bounded assignment; a small release need not be a separate acceptance meeting.
- Give a short practical acceptance rule. Small reversible documentation, labels,
  presentation mapping, mechanical cleanup or straightforward plumbing can use
  a focused author check and Coordinator inspection and integrate without a
  separate Reviewer or Tester. Do not manufacture new tests for behavior-preserving
  changes, or require a rejection/changed-input case for every documentation edit.
- Require the smallest meaningful producer check before another worker relies
  on an output: present buildable project files, a callable session/checkpoint
  seam or an explicit typed contract. Full end-to-end suites are due at the
  named integrated gate, not repeated at every component handoff.
- Defer broader verification only with a clear owning existing milestone/story
  and a concrete check there. Preserve honest pending verification and distinguish
  usable/integrated code from a qualified playable feature. Do not let a deferred
  check disappear behind 'verify later'. No extra approval flow for deferral.
- Run focused checks on changed behavior; reuse applicable evidence on unchanged
  revisions/inputs. Retest after relevant changes/integration, not merely because
  a task boundary or document updated. Dependency conformance belongs at initial
  qualification and relevant pin/toolchain changes; expensive exports, batches,
  full tests and interactive play belong at their actual integration gates.
- Keep immediate focused checks for shared contract/authority, privacy, money-like
  game costs/idempotence, persisted-state/composition identity or rule semantics
  when changed. Preserve all five earlier review outcomes at the correct scale:
  complete M1 continuation/privacy/candidate/package/normal-win evidence before
  the broad port; full M2 matrix; combined stateful M3; fresh-environment M4.
- Keep the two corrected producer inputs from the last review (live in-memory
  capture from MD-003 and actual Godot shell from MD-002D). Keep game-rule
  disputes explicit and maintain useful early parallel work. Leave assignment
  count unchanged if appropriate, but describe it as suggested cuts, not a
  mandatory 48-session process. Do not claim elapsed speedup.

Reconcile conflicting wording across overview, schedule, brief, story acceptance
and specs. Explain a few concrete before/after examples and where each removed
or deferred check is still protected. Proportionate verification for this docs
change: changed links/anchors, dependency consistency if edited, no stale blanket
mandatory requirements, retained required milestone scenarios, whitespace and
source preservation. Do not rerun game/runtime suites. Validate the handoff;
report actual changes/checks and limits. Send brief progress, then finish.
