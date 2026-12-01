task: raqia-plan-simplify
status: complete
outcome: "Accept the six-document simplification. Small reversible changes have a local acceptance path, and deferred verification retains an owner and an observable outcome."
artifacts:
  - reports/raqia-plan-simplify/review.md
  - reports/raqia-plan-simplify/architect.md
  - assignments/raqia-plan-simplify/candidate.sha256
verification:
  - "Read all six diffs against the verified 14-file snapshot. Verified 15 candidate fingerprints and the existing 650 protected-file fingerprints."
  - "Compared the 48 ledger rows byte for byte. All 48 Delivery records are Pending. The two M1 parent acceptance lists and 43 of the 48 story bodies match the prior candidate exactly."
  - "Checked all 65 local links and 15 heading anchors in the six changed files, candidate plan whitespace in those files and git diff --check. The pinned handoff validator passed for the Architect and Reviewer reports."
discoveries: []
blockers: []

# Independent review

**Accept. No material findings.** The 48 rows describe usable outputs. A worker can now group related rows in one assignment, worktree and handoff. For example, the worker can implement fixture ranking and later bind it once MD-006 qualifies the real actor interface. A wording edit can integrate after a read-through and a check of changed links. An input-mapping edit adds a check of the candidate the control submits. Each can use author and Coordinator inspection without a separate Reviewer or Tester. [Acceptance rule](../../docs/plans/raqia-adoption/README.md#definition-of-done-for-each-story) · [Dispatch guidance](../../docs/plans/raqia-adoption/execution.md)

The broader checks have specific owners. MD-018U exercises save, advance, load and answer through the real controls, including a load error with a playable incumbent. MD-018A then exercises those controls across a full-deck relaunch. MD-007 can reuse the ten-seed and disk runs when their relevant artifacts and inputs match its candidate. MD-008 still requires a human victory in the relocated export and bidirectional save exchange, and must run any case whose applicability is unproven. At M3, matching batch and play results can carry forward, while MD-021 exercises noninitial policy memory, rejection and fresh-process continuation together on the combined build. [Fixture stories](../../docs/plans/raqia-adoption/stories/01-first-playable.md) · [Delivery stories](../../docs/plans/raqia-adoption/stories/03-delivery.md) · [Evidence reuse](../../docs/plans/raqia-adoption/orchestrator.md#verification)

The build-checked shared Godot project, trusted live checkpoint capture/restore, independent exact-candidate tests and paired privacy histories remain prerequisites for their consumers. The M1 decision still gates the broad port. M2 retains the complete three-deck rule matrix and its rulings. M4 still requires a fresh-environment build, checks, export and completed duel. [Milestones](../../docs/plans/raqia-adoption/README.md#milestone-acceptance)

The reviewed candidate manifest has SHA-256 `6109b8ae09b0db1a9961d62e040ff83800882c3656c0cfc20fbcd64de2466afb`. I used `sha256sum --quiet -c`, a read-only comparison of changed files, ledger rows, story bodies and local link targets, `git diff --check`, and the pinned Ruach handoff validator with `--repo /opt/dev/MythicDuel`. Review covered the documentation changes and their acceptance consequences. Implementation, game runs, runtime integration and export remain Pending. [Candidate manifest](../../assignments/raqia-plan-simplify/candidate.sha256)
