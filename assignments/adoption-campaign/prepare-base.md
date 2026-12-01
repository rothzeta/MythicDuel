# Prepare the accepted plan as an isolated launch base

Act as Implementer on sol-high. The user explicitly requested a campaign
orchestrator that launches one orchestrator per milestone. A committed plan base
is necessary because Herdr workers start from committed HEAD. Prepare that base
without changing the maintainer's current checkout or master branch.

Source: `/opt/dev/MythicDuel`, currently at
`69407109647d415650f42c0be775a77dbea389e4` with the reviewed uncommitted plan/setup.
Create a clean worktree at `/opt/dev/MythicDuel-worktrees/mythicduel-launch-base`
on unused branch `task/mythicduel-launch-base` from that HEAD. Copy only Git-visible
files in the following explicit source scopes, preserving relative paths and
excluding ignored dependency caches/binaries/staging:

- `.agents/`, `.codex/config.toml`, `AGENTS.md`, `justfile`;
- `README.md`, `.github/copilot-instructions.md`, the currently changed
  `future_vision` documentation files (use source status for the exact list);
- `docs/plans/`, `assignments/`, `records/`;
- `reports/raqia-plan-review/`, `reports/raqia-plan-update/`,
  `reports/raqia-parallel-plan/`, `reports/raqia-plan-simplify/`.

Use `git ls-files --cached --others --exclude-standard -- <explicit scopes>`
or equivalent to avoid ignored caches. Do not copy or read private user config,
auth, runtime databases, node_modules, generated builds or unrelated files. The
source logs intentionally included through evidence/.gitignore must be retained.
Do not edit plan content or introduce gameplay changes. Preserve prior source
reports/manifests byte for byte. The source checkout remains unchanged apart from
your own report. All game implementation stays Pending.

Commit the copied accepted plan/setup/briefs on the isolated branch. Local commit
authorization is implied by the requested launch; no push, master merge or
publication. Verify snapshot equivalence of included files, Ruach integrity via
the installed check if portable, scoped whitespace and that the commit excludes
caches/binaries. No game suite or re-review of unchanged accepted docs is needed.
Report any pre-existing whitespace separately rather than expanding scope.

Write `/opt/dev/MythicDuel/reports/adoption-campaign/prepare-base.md` with the
canonical handoff and actual checks. Also put that report in the isolated branch
and commit it after the payload commit; report existing payload and final launch
commit IDs distinctly without predicting a report's own commit. Include source
and destination worktree/branch, copied scope, exclusions and retained resources.
Validate your handoff. Do not remove this worktree; the parent needs it as the
retained launch base. No native agents, Herdr workspaces or extra workers.
