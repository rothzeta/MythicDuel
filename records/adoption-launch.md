# Milestone campaign launch

User request: launch an orchestrator whose job is to launch an orchestrator for
each milestone. The campaign will manage M0–M4 in sequence, with parallel
specialists under the active milestone lead.

Status: preparing an isolated committed launch base, preserving the dirty source
checkout. Route: configured coordinator sol-high, Codex gpt-6.2-sol/high,
automatic approval review. Top-level worker name: `mythicduel-campaign`.

Brief: `assignments/adoption-campaign/supervisor.md`.
Preparation assignment: `assignments/adoption-campaign/prepare-base.md`.
Preparation report: `reports/adoption-campaign/prepare-base.md`.
Intended launch base branch: `task/mythicduel-launch-base`.
Campaign worktree/branch: `MythicDuel-worktrees/mythicduel-campaign`,
`ruach/mythicduel-campaign`.

Native dry-run passed on 2026-12-01, using the matching existing Codex daemon.
No worker/workspace created by dry-run. Current source HEAD contains neither
the plan nor setup; its uncommitted files must be snapshotted before launch.

Next actions: collect the Implementer's committed snapshot; launch the campaign
once from that commit; verify native identity/readiness; send the supervisor
brief and observe startup/M0 delegation through durable acknowledgement metadata.
No push, master merge, release publication or POC deletion is authorized.
