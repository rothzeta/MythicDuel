# Inspected baseline

Recorded 2026-12-01. This is evidence for the revisions below, not a promise that
later revisions or another platform pass the same checks.

## MythicDuel

Revision: `69407109647d415650f42c0be775a77dbea389e4` (`master`). The working tree
was clean before planning. The locally available history ends on 2026-05-24.

| Area | Observed state |
| --- | --- |
| `MythicDuel.Core` / `.Sim` | Working POC rules, bots, content and report generation |
| `MythicDuel.Tests` | 77 passing tests; some assertions are weak and must be assessed individually |
| `MythicDuel.Engine` | Typed IDs, minimal models, draw/end-turn helpers; damage/evolution/Pack/Ancestor methods are empty, legal generation returns no candidates |
| Command pipeline | Only EndTurn resolves; other commands return success without doing work |
| `MythicDuel.Engine.Sim` | Fixed winner/turn count and fixed 50% batch win rate; not gameplay evidence |
| `MythicDuel.Engine.Tests` | Seven passing tests; six rule tests do not establish their named mechanics |
| Godot | No project, scenes, scripts or integration |

The branch `origin/v2-engine-iteration1-combat-damage-11006469362457677339`
at `37695bbaf2908017f1d0d249b2c13be95b27cca9` adds basic Shrine damage and attack
dispatch. It is not merged into the inspected master. Its source was reviewed;
that branch was not built or tested in this assessment. It omits attack/block
validation and unit-target resolution. MD-001 must assess it, not merge it blindly.

Executed checks:

- `dotnet test MythicDuel.slnx --nologo --verbosity minimal -m:1 -p:UseSharedCompilation=false`:
  exit 0, 77 POC plus seven V2 tests passed, zero failures/skips. The fresh compile
  reported V2 `RandomLegalBot` warning CS8603. [Test log](evidence/mythicduel-tests.log).
- `dotnet build MythicDuel.slnx --no-restore --nologo --verbosity minimal -m:1 -p:UseSharedCompilation=false`:
  exit 0, incremental solution build reported zero warnings/errors.
  [Build log](evidence/mythicduel-build.log). This does not erase the warning above.
- Built POC DLL, `--mode single --seed 123`: exit 0, Red won in 24 turns.
- Built POC DLL, `--mode batch --games 20 --seed 123`: exit 0, seeds 123–142,
  13 Red wins, seven Iron wins, zero timeouts, average 25.1 turns. Outputs were
  generated under `/tmp/mythicduel-audit`; MD-001 must capture durable reference
  scenarios and catalogs instead of depending on these temporary paths.

The first default solution test attempt failed because the sandbox refused
MSBuild named-pipe access. The successful run used permitted local IPC access.
That environment failure is not a game test failure.

## Raqia

Revision: `82abe6517d02cb416cb4c0ff08cddeaf2dace26a`, dated 2026-11-21,
Raqia 1.0.0 Foundation. [Source](https://github.com/rothzeta/raqia/tree/82abe6517d02cb416cb4c0ff08cddeaf2dace26a).

Inspected implementation: command admission/receipt ledger, operations and state
owners, registered systems, retained projections, content schemas, random
providers, exact-composition checkpoint serialization and disk continuation tests.
The supplied headless scenario is `counter-work`; no Godot adapter is supplied.
The projects target `net10.0` and currently set `IsPackable=false`.

Executed on Linux x64 with SDK 10.0.401:

1. `./build.sh` initially failed offline restore: MSTest 4.5.3 was absent from
   the package cache. No tests ran in that attempt.
2. Seeded a temporary package cache with the documented explicit-source restore:
   `NUGET_PACKAGES=/tmp/raqia-assessment-packages dotnet restore Raqia.sln -m:1 -s https://api.nuget.org/v3/index.json`.
3. `NUGET_PACKAGES=/tmp/raqia-assessment-packages ./build.sh`: restore and build
   passed with zero warnings/errors. The executable could not locate the user
   .NET installation, so the test stage exited 131. [Log](evidence/raqia-build.log).
4. `DOTNET_ROOT=/home/metatron/.dotnet NUGET_PACKAGES=/tmp/raqia-assessment-packages ./build.sh Debug --no-build`:
   exit 0; **353 succeeded, zero failed, one Windows-only test skipped**, total
   354. [Test log](evidence/raqia-tests.log).

The temporary paths above describe the assessment environment only. MD-002 must
make the actual consumer build reproducible without them. These checks establish
Foundation conformance on this target, not MythicDuel integration, a stable
cross-game SDK, Godot compatibility, or production multiplayer.

## Sources and authority

- [Current POC rules](../../RULES_V0.md), [cards](../../CARDS_V0.md),
  [metrics](../../METRICS_V0.md), [report format](../../REPORT_FORMAT_V0.md).
- [Current POC resolver](../../../MythicDuel.Core/Game/GameEngine.cs),
  [catalog](../../../MythicDuel.Core/Cards/CardCatalog.cs),
  [decks](../../../MythicDuel.Core/Cards/DeckCatalog.cs),
  [tests](../../../MythicDuel.Tests/RulesTests.cs).
- [Historical architecture](../../../future_vision/README.md) and
  [old migration plan](../../../future_vision/11_v2_migration_plan.md).
- [Raqia runtime guide](https://github.com/rothzeta/raqia/blob/82abe6517d02cb416cb4c0ff08cddeaf2dace26a/docs/r3-session-runtime.md),
  [specification](https://github.com/rothzeta/raqia/blob/82abe6517d02cb416cb4c0ff08cddeaf2dace26a/docs/raqia-engine-specification-v1.md).

The user selected the Raqia adoption direction in this conversation. Historical
design recommendations do not authorize silent rule/balance changes. MD-001
reconciles conflicts before porting the affected mechanics.
