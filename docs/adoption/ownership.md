# Adoption setup and file ownership

## Clean consumer setup

Use .NET SDK **10.0.401** and a GitHub identity with read access to the private
`rothzeta/raqia` repository. Use your existing Git HTTPS authentication, such as
a configured credential helper for that identity. From the MythicDuel checkout
root, fetch the repository recorded in `.gitmodules` at the committed Git link.

```sh
git submodule update --init -- vendor/raqia
git -C vendor/raqia rev-parse HEAD
dotnet --version
```

The expected Raqia Foundation commit is
`82abe6517d02cb416cb4c0ff08cddeaf2dace26a`. The submodule needs no sibling
checkout or separately built artifacts. `global.json` selects the exact SDK.
The managed build uses NuGet access to resolve `Godot.NET.Sdk/4.7.2`.

Run the headless check and shared managed build from the checkout root.

```sh
dotnet build Support/MD-002D/HeadlessCheck/HeadlessCheck.csproj -m:1
dotnet run --project Support/MD-002D/HeadlessCheck/HeadlessCheck.csproj --no-build
dotnet build MythicDuel.Godot/MythicDuel.Godot.csproj -m:1
```

The check registers a Raqia action, submits it through a bound controller, and
asserts its committed receipt and retained view. A passing run prints the
counter changing from 3 to 7. `MythicDuel.slnx` remains the reference solution.
The planned fixture headless entry point is `MythicDuel.Engine.Sim`.

## Desktop host

The selected target is Debian GNU/Linux 13 (trixie), x86-64. Use the Godot
**4.7.2-stable .NET** Linux x86-64 editor
(`4.7.2.stable.mono.official.ed1daf0bf`) and its **4.7.2-stable .NET** export
templates (`4.7.2.stable.mono`). Both are listed in the [Godot 4.7.2 release archive](https://godotengine.org/download/archive/4.7.2-stable/).

The project root is `MythicDuel.Godot/`. Set `GODOT` to the path of the .NET
editor executable. From the checkout root, import the project, then launch the
named scene once the scene's owner has added it.

```sh
"$GODOT" --headless --path MythicDuel.Godot --import
"$GODOT" --path MythicDuel.Godot --scene res://Probe/Probe.tscn
"$GODOT" --path MythicDuel.Godot --scene res://FixturePreview/FixturePreview.tscn
```

Set separate `XDG_DATA_HOME`, `XDG_CONFIG_HOME` and `XDG_CACHE_HOME` roots for
concurrent checks. Install the matching .NET templates into that profile for
exports. [Godot command-line options](https://docs.godotengine.org/en/4.7/tutorials/editor/command_line_tutorial.html)

The export's installation root is the directory containing the executable.
Place the physical package under that directory as follows.

```text
<install>/
  <exported executable>
  <other files emitted by Godot>
  content/
    fixture/
      package.json
      <definition files at the paths declared by package.json>
```

Resolve the package from the executable's directory so the same install works
from an unrelated working directory. Stage separate copies for the probe and
playable fixture.

## Managed references

| Project | Direct project references |
| --- | --- |
| `MythicDuel.Godot/MythicDuel.Godot.csproj` | `MythicDuel.App/MythicDuel.App.csproj`, `MythicDuel.Engine/MythicDuel.Engine.csproj` |
| `MythicDuel.App/MythicDuel.App.csproj` | `MythicDuel.Engine/MythicDuel.Engine.csproj`, `vendor/raqia/src/Raqia.Runtime/Raqia.Runtime.csproj` |
| `MythicDuel.Engine/MythicDuel.Engine.csproj` | `vendor/raqia/src/Raqia.Kernel/Raqia.Kernel.csproj`, `vendor/raqia/src/Raqia.Runtime.Contracts/Raqia.Runtime.Contracts.csproj` |
| `Support/MD-002D/HeadlessCheck/HeadlessCheck.csproj` | `MythicDuel.App/MythicDuel.App.csproj` |

## File ownership

The Coordinator records shared-file transfers in assignments. MD-009C owns the
later full-rule update to this manifest.

| Owner | Files and exclusive subtrees |
| --- | --- |
| MD-002D | `.gitmodules`, `vendor/raqia` Git link, `global.json`, additive build setup in `.gitignore` and `README.md`, the three managed project files above, `MythicDuel.Godot/project.godot`, `Support/MD-002D/`, and this manifest |
| MD-002 | `MythicDuel.Godot/Probe/` including `Probe.tscn`, `MythicDuel.Godot/export_presets.cfg`, `Support/MD-002/ProbePackage/`, and `Support/MD-002/stage-probe-export.sh` |
| MD-003C | `MythicDuel.Engine/FixtureContracts/` for actor-facing types, `MythicDuel.App/FixtureHostContract/` for host lifecycle signatures, and `Support/MD-003C/` for examples and their consumer check |
| MD-003 | `MythicDuel.Engine/Session/`, `MythicDuel.App/Session/`, and `MythicDuel.App/ActorAdapter/` |
| MD-004 | `MythicDuel.Engine/FixtureTurns/` and `content/fixture/` for the playable package source |
| MD-008U | `MythicDuel.Godot/FixtureScreen/` for shared presentation and input, and `MythicDuel.Godot/FixturePreview/` including `FixturePreview.tscn` for preview-only wiring |

See the [execution ledger](../plans/raqia-adoption/execution.md#bounded-dispatch-briefs)
for downstream transfers and integration checks.
