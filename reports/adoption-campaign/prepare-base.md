task: adoption-campaign/prepare-base
status: complete
outcome: Committed the accepted plan and setup as an isolated launch base.
artifacts:
  - reports/adoption-campaign/prepare-base.md
  - /opt/dev/MythicDuel-worktrees/mythicduel-launch-base
  - task/mythicduel-launch-base
source_baseline: 69407109647d415650f42c0be775a77dbea389e4
candidate_revision: c1336ecf98ccf7f481089a8cc231308963bf671a
tested_revision: c1336ecf98ccf7f481089a8cc231308963bf671a
verification:
  - Compared 191 source files with the launch worktree and committed Git blobs byte for byte and checked their Git modes.
  - Verified the payload changed exactly those 191 paths and retained four intentionally tracked evidence logs.
  - Git whitespace checks passed for the staged and committed payload.
  - just agent-check passed Ruach snapshot integrity, prerequisite checks and offline resolution of all seven roles.
review: not-run
discoveries: []
blockers: []

## Worktrees and scope

Source checkout is `/opt/dev/MythicDuel` on `master`. The launch worktree is
`/opt/dev/MythicDuel-worktrees/mythicduel-launch-base` on
`task/mythicduel-launch-base`, created from the source baseline. The payload
commit is the tested revision above. The launch HEAD is the subsequent commit
that records this report.

The payload includes the Git-visible files in `.agents/`, `.codex/config.toml`,
`AGENTS.md`, `justfile`, `README.md`, `.github/copilot-instructions.md`,
`docs/plans/`, `assignments/`, `records/`, and the four assigned
`reports/raqia-*` directories for plan review, update, parallel planning and
simplification. The changed `future_vision/` files are
`01_architecture_overview.md`, `08_development_plan.md`,
`11_v2_migration_plan.md`, `README.md` and `project_structure.md`.
The prior reports and SHA-256 manifests match the source files byte for byte.

## Verification

- `git ls-files --cached --others --exclude-standard` enumerated the declared
  source paths. Each payload file was regular UTF-8 text. Path checks and the
  committed path list confirmed exclusion of dependency caches, binaries,
  staging, private configuration and unrelated changes.
- `git diff --cached --check` and `git diff --check 6940710 c1336ec` exited 0.
  The committed payload descends directly from the source baseline.
- The integrity phase of `just agent-check` verified the 124-file Ruach 0.7.1
  snapshot. The first offline route check needed the local skill dependencies.
  After `bun install --frozen-lockfile` in each of the pinned `ruach-herdr` and
  `ruach-handoff` directories, `just agent-check` exited 0. It reported
  duplicate user skills and unavailable optional Pi and Goose executables.
  The two local dependency directories are ignored by Git.
- The pinned handoff validator ran against this report from each checkout with
  `--repo` to resolve the recorded revisions.

The retained resources are the local launch worktree, branch and its two
ignored skill dependency directories. Source status was checked against its
initial state with this report as the assigned addition. This task covered the
launch snapshot. Gameplay implementation and verification remain pending.
