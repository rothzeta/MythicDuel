set positional-arguments

default:
    @just --list

# Prepare the pinned executable skills without changing their lockfiles.
setup:
    cd .agents/skills/ruach-herdr && bun install --frozen-lockfile
    cd .agents/skills/ruach-handoff && bun install --frozen-lockfile
    cd .agents/skills/ruach-harness-eval && bun install --frozen-lockfile

worker := ".agents/skills/ruach-herdr/scripts/worker.ts"

# Resolve selection offline; native/account availability is not tested here.
resolve role *options:
    @role="$1"; shift; bun {{worker}} resolve --offline --cwd . --permissions auto-review --role "$role" --name "mythicduel-$role" "$@"

# Start only a requested named worker; --dry-run performs native preflight.
start role name *options:
    @role="$1"; name="$2"; shift 2; bun {{worker}} start --cwd . --permissions auto-review --role "$role" --name "$name" "$@"

coordinator name="mythicduel-lead" *options:
    @just start coordinator "$@"

# The caller supplies the task record and private event journal.
agent-waiting action *options:
    @bun .agents/skills/ruach-herdr/scripts/waiting.ts "$@"

# Agent setup checks only; gameplay checks are documented separately.
agent-check:
    bun .agents/ruach-install.ts check --target .agents
    bun .agents/ruach-install.ts ready --project . --route herdr
    @for contract in .agents/agents/*.md; do role=$(basename "$contract" .md); just resolve "$role" > /dev/null || exit 1; done
