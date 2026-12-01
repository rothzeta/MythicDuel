task: raqia-plan-simplify
status: complete
outcome: "Revised the plan so small changes can integrate on focused evidence. The 48 work units can be grouped, with broader verification owned by the existing integration stories."
artifacts:
  - docs/plans/raqia-adoption/README.md
  - docs/plans/raqia-adoption/orchestrator.md
  - docs/plans/raqia-adoption/execution.md
  - docs/plans/raqia-adoption/stories/01-first-playable.md
  - docs/plans/raqia-adoption/stories/03-delivery.md
  - docs/plans/raqia-adoption/specs/06-verification-saves.md
  - reports/raqia-plan-simplify/architect.md
verification:
  - "All 14 original plan fingerprints passed in the pre-edit snapshot. Six plan documents changed. All 48 dependency rows and 43 of 48 story sections are byte-identical."
  - "Checked all 48 dispatch IDs, prerequisites, Pending records, receivers and milestone ancestry, including conditional Red Moon continuation. All 116 local plan links and 24 heading anchors resolved."
  - "All 650 protected-source fingerprints and git diff whitespace checks passed. Checked whitespace in the untracked plan separately."
  - "Pinned handoff validator passed with --repo and zero diagnostics."
review: not-run
discoveries:
  - "The earlier eight-field delivery form, default separate review and wording requiring a worker per row imposed duplicate work on simple changes."
  - "The existing fixture and full-deck joins have explicit scenarios and can reuse producer evidence when the relevant artifacts and inputs match."
blockers: []

# Architecture handoff

The plan now lets the author run a focused check and the Coordinator inspect a small reversible change. Independent review remains appropriate for consequential changes and milestone qualification. An assigned worker can cover related rows in one worktree and handoff, publishing a checked input when a parallel consumer needs it. The ledger still describes 23 stories and 25 releases. The number of worker sessions depends on grouping. [Acceptance rule](../../docs/plans/raqia-adoption/README.md#definition-of-done-for-each-story) · [Dispatch guidance](../../docs/plans/raqia-adoption/execution.md)

| Change | What the author does now | Where the broader outcome is checked |
| --- | --- | --- |
| Fixture prompt wording or candidate mapping | Inspect the changed prompt and exercise the affected mapping in preview. The Coordinator can accept it directly. | MD-008P observes live input and receipt feedback through the third-Shrine victory in the relocated export. |
| Fixture save/load controls | Use the real controls to save, advance, load and answer the restored prompt. Check that a load error leaves the incumbent playable. | MD-018A exercises these controls across relaunch on a full-deck choice. MD-007D still proves both fresh-process defense boundaries on the fixture. |
| A ten-seed or full-deck batch already run on the qualifying inputs | MD-007 or MD-021 links the applicable result and runs missing or affected cases. | MD-008 still requires ten normal Shrine finishes, the disk splits, portability and actual human play. MD-021 still exercises noninitial policy state, rejection and fresh-process continuation on the combined build. |
| A change to the pin, runtime toolchain or integration | Repeat Foundation conformance when the change could affect its result. Routine edits use their focused checks. | MD-002 owns initial conformance and the packaged compatibility probe. MD-023 still performs the fresh-environment build/check/export and plays a duel. |

Both corrected producer contracts remain intact. MD-002D releases an actual build-checked Godot project and launch command. MD-003 releases working in-memory capture/restore with the matching owner state and command history. Actor privacy, exact legal choices, costs and retries still have checks before dependent binding. MD-016 retains the reviewed three-deck matrix. The 80-turn tie and Red Moon rulings remain open inputs to the affected implementation. [Fixture stories](../../docs/plans/raqia-adoption/stories/01-first-playable.md) · [Full rule acceptance](../../docs/plans/raqia-adoption/stories/02-rules-content.md)

## Verification

- `python3 /tmp/mythicduel_simplify_audit.py` compared all 14 input digests with the supplied pre-edit snapshot. Six documents changed, the full ledger matched byte for byte and 43 story sections were identical. Both M1 parent acceptance lists and the combined M3 stateful-policy scenario were preserved. A text audit confirmed removal of ten blanket instructions, including the per-row worker, independent-review and reporting requirements.
- `python3 /tmp/mythicduel_parallel_audit.py` verified all ledger/body/brief prerequisites, receivers, statuses, independent work groups and milestone ancestry. Its conditional checks covered the two disputed rules. Result was 48 units, 84 fixed edges, 20 unweighted layers and peak layer width five. All local plan links, headings and whitespace passed.
- `sha256sum --quiet -c assignments/raqia-parallel-plan/protected.sha256` and `git diff --check` passed. All 14 inputs also passed `sha256sum --quiet -c` against the original simplification manifest in the pre-edit snapshot.

This uncommitted candidate changes documentation only. Implementation, play and runtime qualification remain Pending. No builds, gameplay or elapsed-time measurements were run for this change.
