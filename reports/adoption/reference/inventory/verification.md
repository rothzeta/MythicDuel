# Reference verification

Source tested `ac83a8f82fca10100f3d35de5461b8c5f5c05d64`. Historical source
`69407109647d415650f42c0be775a77dbea389e4`. Linux x86_64, .NET SDK 10.0.401,
Bun 1.4.2. The reference solution and product/test source trees compare equal
across the two revisions. The worktree run used scratch
`/tmp/mythicduel-md-001r.lLIdXM`.

## Build, suite and exact identities

Run from the worktree root. These commands show the actual arguments, with a
variable for the scratch path.

```bash
scratch=/tmp/mythicduel-md-001r.lLIdXM
git diff --exit-code 69407109647d415650f42c0be775a77dbea389e4 ac83a8f82fca10100f3d35de5461b8c5f5c05d64 -- 'MythicDuel*' docs/RULES_V0.md docs/CARDS_V0.md config/RUN_COMMANDS.md
git cat-file -t 37695bbaf2908017f1d0d249b2c13be95b27cca9
dotnet build MythicDuel.slnx -m:1 > "$scratch/build.log" 2>&1
dotnet test MythicDuel.slnx -m:1 --logger 'trx;LogFilePrefix=reference' --results-directory "$scratch/test-results" > "$scratch/test.log" 2>&1
dotnet test MythicDuel.slnx -m:1 --no-build --no-restore --logger 'trx;LogFilePrefix=reference' --results-directory "$scratch/test-results-permitted" > "$scratch/test-permitted.log" 2>&1
```

The source diff exited 0 and the combat revision resolved as a commit. Build
exited 0 with five emitted warnings and zero errors. Restore reached the
local cache and emitted NU1900 warnings because the NuGet vulnerability
service was unavailable. Fresh V2 compilation emitted CS8603 in
`RandomLegalBot`. VSTest under the default sandbox exited 1 with
`SocketException (13): Permission denied` creating loopback IPC, before any
test case ran. The approved rerun against those same artifacts exited 0 with
77 POC and seven V2 passes, zero failures and zero skips.
[Full build and test output](build-test-output.txt)

The [disposition inventory](tests.md) was checked by parsing the two successful
TRX files with Python's `xml.etree.ElementTree`. Each listed source method's
fully qualified class and method matched one runner identity. The two
multisets were equal, all multiplicities were one, and every corresponding
result was `Passed`. Counts were 77 and seven.

## Catalog and simulations

```bash
dotnet run --project MythicDuel.Sim --no-build -- --mode catalog --out "$scratch/catalog" --catalog-file catalog.json
dotnet run --project MythicDuel.Sim --no-build -- --mode single --seed 123 --deck-red red-hunter-evolution --deck-iron iron-hyena-aggro --out "$scratch/single"
dotnet run --project MythicDuel.Sim --no-build -- --mode single --seed 123 --deck-red red-hunter-evolution --deck-iron iron-hyena-aggro --out "$scratch/repeat"
dotnet run --project MythicDuel.Sim --no-build -- --mode batch --games 100 --seed 123 --deck-red red-hunter-evolution --deck-iron iron-hyena-aggro --out "$scratch/batch"
dotnet run --project MythicDuel.Sim --no-build -- --mode single --seed 123 --bot-red random --bot-iron random --deck-red red-hunter-evolution --deck-iron iron-hyena-aggro --out "$scratch/random"
dotnet run --project MythicDuel.Sim --no-build -- --mode single --seed 123 --deck-red red-hunter-evolution --deck-iron iron-hyena-pack-pressure --out "$scratch/pack"
```

All commands exited 0. CLI catalog wrote 30 cards, six Shrines, nine Ancestors
and four deck labels. A direct API export included all six labels and their
three distinct deck/package compositions. The uppercase and unknown-label
controls passed. The documented direct-export snippet ran in a fresh scratch
console project and matched the durable JSON byte for byte. Initially
`dotnet new console` could not write `~/.templateengine` under the sandbox.
The documented scratch project uses a small explicit project file.

| Run | Inputs | Recorded result |
| --- | --- | --- |
| Single and repeat | Default RedBaobabBot and IronHyenaBot, seed 123 | Seat1 won by Shrine break in 24 turns and six phases in both runs. The parsed JSON documents were equal after removing only the scratch-path-bearing `Command`. |
| Random | Both RandomLegalBot, seed 123 | Seat1 won by Shrine break in 46 turns and twelve phases. |
| Pack Pressure | Default policies, Pack Pressure selected in Seat2, seed 123 | Seat1 won by Shrine break in 33 turns and nine phases. |
| Batch | Default policies and Red/Snarecraft as in the single, seeds 123–222 inclusive | 74 Seat1 wins, 26 Seat2 wins, all 100 by Shrine break, zero timeouts, average 25.39 reported turns. Per-game metrics confirm the losing Seat had three broken Shrines in each row. |

The [per-game projection](simulation-results.csv) comes from the scratch JSON
reports. Batch warnings include observed hard-cast choices while evolution
was available, repeated reshuffles, games above 40 turns and low Shrine attack
volume. This workload records a single POC matchup and supplies reference
health data. Full balance and cross-runtime comparisons require the later
controlled scenarios and selected workloads.

## Disputed positions

The scratch net10.0 executable references `MythicDuel.Core.csproj` and compiles
the existing `EngineTestHarness.cs` for setup only. It supplies scripted
`IGameBot` decisions to the public engine API. For the Rite combat branches,
the script required each Main 1 action and attack to be present in the public
planning callback before execution. The playback retains resolution traces
and authoritative state values. The final runs used these commands.

```bash
dotnet build "$scratch/probe/Probe.csproj" -m:1
dotnet "$scratch/probe/bin/Debug/net10.0/Probe.dll" catalog > "$scratch/definitions.json"
dotnet "$scratch/probe/bin/Debug/net10.0/Probe.dll" positions > "$scratch/positions.json"
```

Build and both probe modes exited 0. All 15 prepared cases ran (five timeout,
four Red Moon, three Smith and three Milk and Ash). The first expiry probe
used a Young Hunter as the second attacker and failed its zero-Memory
assertion because the attacking Hunter died and Red Baobab awarded its
controller Memory. The final probe used a second Guardian to keep that
independent effect out of the expiry control.
[Scenario inputs and limits](positions.md) · [Observed state and events](positions.json)

The scope includes the named reference cases and all 84 existing tests.
Dedicated public reproductions of the remaining source-only positions,
postcombat charged candidate publication in the port, Smith's zero-Offering
candidate publication, an optional printed-rule Red Moon checkpoint, the
MD-001F fixture oracle, V2 combat branch build/testing and the full MD-001
joined matrix are unexecuted here. The linked position notes identify the
affected owners and which existing tests supply narrower evidence.

## Handoff validator

The default sandbox returned `EROFS` for the in-place lockfile install.
Installing in a scratch copy with an empty cache also failed DNS resolution.
A scratch install using existing packages passed, but the checkout-local
validator requires its dependencies adjacent to the skill, so the
`NODE_PATH` attempt exited 2 with `DEPENDENCY_UNAVAILABLE`. The approved
in-place install then completed from the pinned lockfile, adding six ignored
packages. The following exact validation command exited 0. It resolved both
revision fields with no diagnostics.

```bash
bun install --frozen-lockfile --cwd .agents/skills/ruach-handoff
bun .agents/skills/ruach-handoff/scripts/validate.ts reports/adoption-campaign/M0/MD-001R.md --repo .
```
