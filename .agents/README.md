# MythicDuel agent setup

This is a repository-local combined Ruach snapshot: **0.7.1**, release commit
`a66f7b8475ec20769f8535e981a069e2f5bc63e9`, from
[rothzeta/ruach](https://github.com/rothzeta/ruach/tree/v0.7.1). It contains all
15 skills and seven role contracts. `.agents/ruach.json` records upstream origin,
revision, release version, file hashes and modes.

The routing catalogs match
[Orchestratum](https://github.com/rothzeta/orchestratum/tree/0b51e938332786a4476266410db1b522efa143c6/.agents)
at `0b51e938332786a4476266410db1b522efa143c6`:

| Role | Preferred | Explicit alternative |
| --- | --- | --- |
| Coordinator | GPT-6.2 Sol / high | GPT-6.2 Astra / high |
| Architect | GPT-6.2 Astra / high | — |
| Scout | GPT-6.2 Sol / medium | — |
| Implementer | GPT-6.2 Sol / high | GPT-6.2 Astra / high |
| Reviewer | GPT-6.2 Astra / high | — |
| Tester | GPT-6.2 Sol / high | GPT-6.2 Astra / high |
| Librarian | GPT-6.2 Sol / medium | — |

Routes select Codex models, not another provider. Account/model availability is
checked by native preparation at launch; an offline resolution is not a model
access check. `.codex/config.toml` also sets ordinary project Codex sessions to
Sol/high; it does not override explicit role routes or edit user/global settings.

## Prepare and verify

Install Git, Bun, Just, Herdr and the Codex CLI, and sign in to Codex. Run:

```sh
just setup
just agent-check
just resolve coordinator
```

`setup` performs frozen installs in the executable skills. Dependencies remain
ignored; the snapshot files and consumer catalogs are reviewable repository
files. Codex discovers skills under `.agents/skills`; no global installation or
discovery link is required. Skills become available on the next turn/session
that reloads this repository's skill catalog. Same-named global skills can still
appear; use the explicit repository paths for this pinned setup.

`agent-check` verifies snapshot hashes, prerequisites/nested dependencies and all
seven offline role selections. It makes no model calls and creates no workers.
Readiness warnings about additional global copies do not authorize modifying
those copies. It does not qualify the game, Godot, model access or a live launch.

The project Just launcher passes `--permissions auto-review`: Codex uses
`--approve-for-me` with workspace-write, never a sandbox bypass. Explicit native
permission flags or a conflicting portable permission request are rejected.
Permissions are a launcher policy, not fields in the model routing catalogs.

## Launch when requested

Commit the intended plan/setup/product changes before a worktree launch: Ruach
starts from committed HEAD and does not copy uncommitted files. From an authorized
Herdr terminal:

```sh
just coordinator mythicduel-lead --dry-run
just coordinator mythicduel-lead
```

Use a fresh name for each live worker. The command returns a background workspace
and worktree; give the Coordinator its assignment there. For the migration, use
[the execution brief](../docs/plans/raqia-adoption/orchestrator.md).
`just start ROLE NAME` handles other roles; `--route astra-high` selects the
declared alternative where allowed. Failures do not switch routes automatically.

For monitored delegated work, supervise
`just agent-waiting watch --record RECORD --journal JOURNAL` outside the Coordinator
session. Follow the [waiting guide](skills/ruach-herdr/references/waiting.md) for
task records, private journal location, verified native identity and arming.
Installing the skills does not start a watcher or an orchestrator.

## Integrity and upgrades

Do not edit manifest-managed role/skill files in place. Consumer-owned files are
this README, the routing catalogs and ignore rules, root `AGENTS.md`/`justfile`,
and `.codex/config.toml`. Preserve them during an upstream upgrade.

To check this installation against a local checkout of the published release:

```sh
bun .agents/ruach-install.ts check --target .agents --source /path/to/ruach
```

To upgrade, inspect the desired published release, obtain a checkout containing
its Git tag and run that checkout's installer with `--version MAJOR.MINOR.PATCH`
and `--target /path/to/MythicDuel/.agents`. Use the upstream release instructions;
never treat an untagged preparation as the latest published release. Then run
`just setup`, `just agent-check`, and review the snapshot/catalog diff. The
installer refuses unexplained drift; inspect it before considering `--replace`.
