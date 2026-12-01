# Linux fixture export

Build from the candidate revision with SDK 10.0.401 and its checked-out
Raqia pin `82abe6517d02cb416cb4c0ff08cddeaf2dace26a`. Use the Godot 4.7.2
stable .NET editor and the matching Linux x64 release template. In the private
editor XDG data directory, install the template under
`godot/export_templates/4.7.2.stable.mono`. MD-002 records the expected template,
the editor environment, and the SDK's 10.0.12 Linux runtime-pack setup.

Run from the build source root. Use a fresh absolute `stage` and `install`
directory every time. The project-local solution is build scratch.

```sh
dotnet new sln --name MythicDuel.Godot --output MythicDuel.Godot --format sln
dotnet sln MythicDuel.Godot/MythicDuel.Godot.sln add MythicDuel.Godot/MythicDuel.Godot.csproj
dotnet build MythicDuel.Godot/MythicDuel.Godot.csproj -m:1
"$editor" --headless --lsp-port 0 --dap-port 0 --path MythicDuel.Godot --import
mkdir "$stage"
"$editor" --headless --lsp-port 0 --dap-port 0 --path MythicDuel.Godot \
  --export-release 'MD-008P Linux Fixture' "$stage/fixture.x86_64"
Support/MD-008P/stage-fixture-export.sh "$stage/fixture.x86_64"
cp -a "$stage" "$install"
diff -qr "$stage" "$install"
```

Check the Godot editor and managed build logs even when the editor exits 0.
The staging script checks the PCK, loose .NET payload and dependency inventory
before it writes the scene override and copies `content/fixture` to the install.
Use Python 3 and the private Linux x64 package cache for this recipe.
Keep the export, logs and profile outside the source tree.

On the private X11 display, launch from an unrelated working directory with
private HOME and XDG directories and the source trees inaccessible. The game
resolves its physical package alongside the executable. Append
`-- --fixture-diagnostics` to log the installed package, loaded DLL files and
hashes, composition, and safe outcomes. In this mode F5 logs the rendered
button coordinates, F7 recreates the view, and F8 replays the last received
human token and candidate through the admission path. Use
`-- --fixture-measure` for the separate timing and allocation run.

```sh
cd "$unrelated"
"$install/fixture.x86_64" --display-driver x11 --audio-driver Dummy
```

For MD-008X, use the loose DLLs below from the actual integrated export. Stage
the same DLLs in the Sim install as described in the identity Scout report.
Compare the hashes of the files loaded by both entries, the package bytes and
the composition printed by both running processes before using their saves.

```sh
managed="$install/data_MythicDuel.Godot_linuxbsd_x86_64"
sha256sum "$managed/"{MythicDuel.App,MythicDuel.Engine,Raqia.Runtime,Raqia.Runtime.Contracts,Raqia.Kernel}.dll
sha256sum "$install/content/fixture/"{package,duel}.json
```
