# Installed fixture save exchange

The opt-in build links the accepted MD-007D actor trajectory into both host
assemblies. The restored actions use the same typed actor and trusted file
service as the controls. Each control plays seed 123 from the physical
package, saves at the pending and idle queued boundaries, then continues
through Seat2's Discard recycle and next legal Play.

Prepare a new private scratch root with `source/` containing a clean MythicDuel
source tree and the repository's exact Foundation pin. Provide `logs/`,
`work/`, `runtime-profile/`, a cached NuGet setup with `feed/` as its local
restore source, and `desktop-lib/` with the Linux desktop dependencies used on
the MD-002 target. Point the SDK CLI home, NuGet cache and all four XDG
directories at private locations and provide the 4.7.2 Mono export templates
in the editor's private XDG data directory.

```bash
bash Support/MD-008X/stage.sh "$scratch/source" "$scratch" "$godot"
python3 Support/MD-008X/verify.py "$scratch" "$checkout"
```

The staging command uses `Exchange.targets` as a private MSBuild import. It
generates the scene preset in `source/` and requires fresh `export/` and
`sim/` directories. The fourth argument can supply the graphical entry scene
for a combined export. The generated preset includes both scenes and selects
the graphical scene for ordinary startup. A private startup override selects
the exchange scene in the relocated copy. The verifier passes
`--fixture-exchange` after Godot's `--` separator. The installed Sim selects it
with `--mode fixture-exchange`.

Both entries accept `identify OUT`, `control ANSWER OUT`,
`restore pending|queued ANSWER INPUT OUT`, and `refuse INPUT OUT`. Use an
existing empty private directory for `OUT`, an absolute file path for
`INPUT`, and `block-a`, `block-b` or `pass` for `ANSWER`. The verifier keeps
the process argv, working directories, exit statuses, staged manifests,
actor views, continuation traces and checkpoint bytes in the private scratch
root. Export processes run on a fresh cookie-authenticated Xvfb display. The
Landlock allowlist permits each host to read its own install and the named
checkpoint input and confirms that both source copies are inaccessible.
