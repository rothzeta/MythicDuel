task: raqia-parallel-plan
status: complete
outcome: "Revise two fixture release contracts before accepting the dispatch plan. The dependency calculations, principal parallel streams and milestone joins are sound."
artifacts:
  - reports/raqia-parallel-plan/review.md
  - assignments/raqia-parallel-plan/candidate.sha256
  - reports/raqia-parallel-plan/architect.md
verification:
  - "All 15 candidate fingerprints, 13 original plan fingerprints in the comparison snapshot, and 650 protected fingerprints passed."
  - "Independent graph and document checks passed for all 48 ledger/body/dispatch IDs, Pending records and milestone ancestry. Recomputed all three reported graph comparisons."
  - "All 115 local plan links and 22 heading anchors resolved. All eight local links and both heading anchors in the Architect handoff resolved. Candidate whitespace passed."
  - "Reviewed the real pinned checkpoint provider and reference checkout, the old and revised plans, dispatch scopes and prior accepted test cases. The pinned handoff validator passed."
review:
  - "Independent Reviewer, gpt-6.2-astra at xhigh effort. Two medium findings affect early dispatch. One low finding affects provenance in the sample brief."
discoveries:
  - "MD-007S needs the live composition's checkpoint capture provider. MD-008U needs the shared Godot project inputs before the packaging probe finishes."
blockers:
  - "Clarify the producer and acceptance check for live in-memory capture and for the reusable Godot project shell before dispatching the dependent fixture workers."

# Parallel execution plan review

**Verdict — revise the release contracts for MD-007S and MD-008U.** The initial reference and headless assignments can start. Two later workers can currently receive passing predecessor evidence while missing a shared input they need for their own acceptance check. Both corrections fit the selected architecture and the existing three-worker budget.

## Required corrections

**1. Medium — MD-003 must release usable capture to the subprocess worker.** MD-003's acceptance requires the owner-codec round trip and separate create/restore paths. Its release lists the immutable combat position. MD-007S owns fixture file handling and a child process, and must save the *actual MD-003 session* while MD-004 takes the common turn call site. The pinned runtime constructs that session with a `SessionServices.Capture` callback. When the callback supplies no checkpoint, the manager refuses capture for a retained projection. It appends its command and projection sections only after the callback supplies a valid checkpoint at the actual boundary. A correct owner codec and successful submit/poll are therefore insufficient. The file worker would have to reopen the base composition or introduce its own composition to get a green test. [MD-003 release, lines 136–148](../../docs/plans/raqia-adoption/stories/01-first-playable.md#L136) · [MD-007S, line 266](../../docs/plans/raqia-adoption/stories/01-first-playable.md#L266) · [Production ownership, line 41](../../docs/plans/raqia-adoption/execution.md#L41) · [Pinned capture implementation, line 166](https://github.com/rothzeta/raqia/blob/82abe6517d02cb416cb4c0ff08cddeaf2dace26a/src/Raqia.Runtime/Sessions/SessionManager.cs#L166)

Have the MD-003 composition owner register and exercise trusted **in-memory** capture after the simple committed command. Require a successful checkpoint at the matching boundary with owner and command history, and give MD-007S the callable capture/restore entry points. Keep file I/O, process relaunch, pending defense and impossible-reference qualification at their existing owners. This can use the existing MD-003 → MD-007S edge.

**2. Medium — release the shared Godot project files to the scene worker.** The baseline contains no Godot project. MD-002D names minimal project roots and records the *intended* buildable project root. Its release check proves only a headless operation. MD-002 is where the story first requires building the Godot project. Meanwhile MD-008U can start from MD-003C alone and must run its C# input mapping in a real scene. Allocating paths to `project.godot` and the C# project does not prove those files are present on MD-008U's predecessor revision. If the probe worker creates them in its worktree, the scene worker has to wait for that unpublished work or write a second project. [Baseline, line 19](../../docs/plans/raqia-adoption/baseline.md#L19) · [MD-002D release, line 67](../../docs/plans/raqia-adoption/stories/01-first-playable.md#L67) · [MD-002 build, line 86](../../docs/plans/raqia-adoption/stories/01-first-playable.md#L86) · [MD-008U runtime acceptance, line 334](../../docs/plans/raqia-adoption/stories/01-first-playable.md#L334) · [Dispatch ownership, lines 31–39](../../docs/plans/raqia-adoption/execution.md#L31)

Specify that MD-002D delivers the actual shared project files and managed reference layout, with the base paths and preview launch command recorded. MD-008U can then be the first worker to run its own scene on those files. Alternatively, release the common project shell from the probe work as soon as it is usable and gate only the scene worker on that artifact. Keep the headless pin independent of successful export and leave the packaged-value qualification in MD-002.

## Minor provenance correction

**Low — the sample MD-001F brief labels the plan-bearing `HEAD` as the POC revision.** The same sentence instructs the worker to inspect the resolver at the explicitly pinned POC commit. On a plan-bearing successor those commit IDs differ even if the resolver bytes match. Label `git rev-parse HEAD` as the worker base and record the resolved historical commit separately for any source actually read with `git show`. [Copyable brief, line 102](../../docs/plans/raqia-adoption/execution.md#L102) · [POC pin, line 56](../../docs/plans/raqia-adoption/README.md#L56)

## What the revision delivers

- The first three jobs have distinct outputs. After MD-003C, the typed scene, production stateless ranking and independent actor oracle have separate owners. After MD-003, real turn flow and the pure combat calculation can run concurrently. After MD-006, controller binding and defense continuation have separate receiving paths. The tests on authored examples prepare reusable artifacts. The real actor adapter, actual receipts and per-branch outcomes qualify the integration. [Fixture stories](../../docs/plans/raqia-adoption/stories/01-first-playable.md)
- Worktrees, single-writer file allocation, resources per job and review slots are explicit. The three-worker schedule permits event-driven dispatch, reserves desktop use, and counts a reviewer or tester as a worker. The fixture jobs generally give a Sol-high worker one concrete release. For the larger full-domain rows, MD-009C must resolve the specified per-effect IDs and shared-file ownership before dispatch. Durations have not been measured. [Three-worker schedule](../../docs/plans/raqia-adoption/execution.md#three-worker-schedule) · [Ownership](../../docs/plans/raqia-adoption/execution.md#file-ownership)
- M1 still requires both fresh-process disk splits, failed semantic restore with a playable incumbent, actor-safe private histories and later reveal, independent exact candidate/cost oracles, ten normal Shrine finishes, the separate forced limit, relocated packaged content, bidirectional save exchange, human third-Shrine victory and a runtime suitability decision. All full-rule implementation descends from M1. The three-deck activation, stateful-policy/save join and fresh exported duel remain at M2, M3 and M4. MD-001 retains the tied-80-turn ruling and Red Moon entitlement, including the conditional between-hit-and-kill save. [Milestones](../../docs/plans/raqia-adoption/README.md#milestone-acceptance) · [Rule decisions](../../docs/plans/raqia-adoption/specs/04-content-rules.md#evidence-and-rule-decisions)

## Scope and verification

The candidate comprises the 14 uncommitted plan documents under `docs/plans/raqia-adoption/` and the Architect handoff. The candidate manifest's SHA-256 is `342a14cda3118279ee1fcce04e74e2f051f9f7be4cb339d5a72087c4a8283cb3`. Against the supplied prior snapshot, eleven of the thirteen original plan files changed and `execution.md` was added. The original findings, accepted update review and historical evidence remain protected. [Candidate manifest](../../assignments/raqia-parallel-plan/candidate.sha256) · [Architect handoff](architect.md)

| Check executed | Disposition |
| --- | --- |
| `sha256sum -c assignments/raqia-parallel-plan/candidate.sha256` and `sha256sum --quiet -c assignments/raqia-parallel-plan/protected.sha256`; input manifest against the original snapshot | Passed for 15, 650 and 13 files respectively. |
| Read-only Python comparison of ledger prerequisites, body headings, parent and receiver paths, dispatch rows and status | All 48 rows match and are Pending. No cycles. All rows reach MD-023. Verified five independently ready groups, M1/M2/M3 joins and the additional conditional MD-016R → MD-018 input. |
| Independent layer calculation and contraction through newly introduced releases | Prior graph **27 nodes / 41 edges / 17 layers / width 4**. New graph **48 / 84 / 20 / 5**. Projecting the new graph onto the same 27 IDs gives **27 / 56 / 17 / 4**. The conditional edge gives 85 new-graph edges and the same layers. These are unweighted counts. The Architect claims no elapsed speedup. |
| Independent local Markdown file/heading resolution and whitespace check over the candidate, plus `git diff --check` | Passed. The plan contains 115 local links and 22 heading anchors. The handoff adds eight links and two heading anchors. |
| `bun .agents/skills/ruach-handoff/scripts/validate.ts` for the Architect and Reviewer reports, each with `--repo /opt/dev/MythicDuel` | Passed with zero diagnostics. |

This review exercises the documentation and its dependency model. Runtime, Godot, build, gameplay and export checks remain assigned to future implementation.
