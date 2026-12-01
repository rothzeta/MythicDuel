task: MD-008P-FIX-1
status: complete
outcome: Corrected cross-prompt double-click admission and empty executable staging. Both fixes passed local red and green checks.
source_baseline: a1d89b8c6f6ac034d0153abf859b519fff7a61db
original_tested_revision: d5d51142f48e11d39725822769fc8e9e6111e3ad
finding_evidence_revision: 4c2d5a078d33304b411643cfc49966450ba907a9
candidate_revision: 5e9c0b6d48cfd80c89864f768608ba41ac3f87d4
tested_revision: 5e9c0b6d48cfd80c89864f768608ba41ac3f87d4
artifacts:
  - assignments/adoption-campaign/M1/MD-008P.md
  - MythicDuel.Godot/FixtureLive/FixtureLive.cs
  - Support/MD-008P/stage-fixture-export.sh
  - reports/adoption-campaign/M1/MD-008P-fix-1.md
  - /tmp/md008p-fix1.Nuf0O3ly/
verification:
  - Both 130 ms cross-prompt failures reproduced in the copied ordinary baseline. The same gestures on the freshly built copied fix stopped at Combat and Retain. A deliberate later click at the same point continued each prompt.
  - The rapid ordinary click and scripted duplicate, stale, recreation, restart, victory and defense controls passed on the corrected export.
  - The original staging script accepted a zero-byte regular executable with mode 0755. The correction refused it and the prior incomplete and occupied controls. A new complete stage passed and ran.
  - Bounded release measurements and a full paced replay preserved one step per command and no normal idle Refresh or Step work.
  - The pinned Godot build and export, all 84 solution tests, and the pinned handoff validator passed.
review: not-run
discoveries:
  - The matched 205-file inventories differ only in MythicDuel.Godot.dll and fixture.pck. The copied package, five loaded authority binaries and reported composition match.
  - Whole-window PNG equality includes hover shading. An oracle that excludes the single hovered button matched each fixed double-click to its single-click control.
blockers:
  - The original human walkthrough remains a separate pending gate. Codex drove the correction checks through XTest.

# MD-008P correction 1

The retained branch started at `a1d89b8c6f6ac034d0153abf859b519fff7a61db`.
The assignment still has SHA-256
`1aee9b0020ad72714a26dd34bec0342fe03ae76e5c1b2ae3e75c4a4a949038ee`.
The findings are **MD-008P-INPUT-1** and **MD-008P-STAGE-1** in
`4c2d5a078d33304b411643cfc49966450ba907a9:reports/adoption-campaign/M1/MD-008P-review.md`.
[Original brief](../../../assignments/adoption-campaign/M1/MD-008P.md) · [Original producer evidence](MD-008P.md)

## MD-008P-INPUT-1

A graphical button can change between the two presses of a double-click.
The original input callback checked only admission for the current screen
and decision. After the first command committed, the next prompt had an
enabled button under the pointer and the second press targeted that button.
The ordinary baseline double-clicks issued a second distinct command.
Each involved the same pointer position and a 130 ms inter-click delay.

The live scene now consumes Godot's left-button double-click press and its
release before GUI dispatch. The scene owns this state across control rebuilds
and retains the existing one-request admission and listener checks. The first
press and a subsequent distinct gesture can activate their offered controls.
The change adds no wait between submit, poll, resolution and refresh. The
existing typed candidates, actor tokens, stale rejection and receipt path
are used as before. [Live input handler](../../../MythicDuel.Godot/FixtureLive/FixtureLive.cs)

Codex drove both ordinary exports through the same XTest script, using
seed 123, Seat1 as the input actor and the two `fixture-mirror` decks.
Each ordinary run used a separate copied install and private profile, with
fixture diagnostics off. Each phase had a one-click control.
A restart and the same opening actions restored its precondition. All four
pre-gesture PNGs for each phase were byte-identical across baseline and fix.
Both versions used client coordinates `1090,351` for the gesture.

| Case | Single-click reference | Original double-click | Fixed double-click | Deliberate later click on the fix |
| --- | --- | --- | --- | --- |
| Finish Main 1 after playing Raider `S1-C0001` | Turn 1 Combat, `command-2` committed | Turn 1 Main 2, `command-3` committed | Combat remains offered, `command-2` committed | At the same position, Finish Combat commits `command-3` and opens Main 2. |
| Finish Main 2 after deliberately passing Combat | Turn 1 Retain, `command-4` committed and four cards in hand | Warden retained via `command-5`, advanced to turn 3 after ranked play | Retain remains offered with four cards and `command-4` committed | At the same position, Retain Warden commits `command-5`. Turn 3 shows `S1-C0002` in hand. |

The deliberate click was a separate XTest invocation after a 600 ms capture
wait. The first full PNG comparison on the fix exited 1 because a matching
action button had different hover shading. Image inspection identified the
difference. The corrected pixel oracle checks the entire window outside
the hovered button rectangle and compares the original, fixed and deliberate
states. It passed. Full unmodified PNGs remain in `ordinary-red` and
`ordinary-fixed` in scratch, including `combat-double.png`,
`retain-double.png` and the two `*-next-deliberate.png` images.
See `logs/window-oracle.log`.

In a separate ordinary launch, three zero-delay opening clicks left the
same four-card hand, one exhausted Raider and `command-1 · Committed` as
a single click. The diagnostic replay likewise observed one opening
submit, queued receipt, idle queued poll and terminal commit. One further click reached the existing admission guard and was suppressed. The gesture
filter handled the native double-click continuation before that guard.
F8 then queued the original `d-1` payload as `command-2` and resolved it
as `StaleDecision`, with `d-2` and the original board retained. F7
recreated the view at revision 4 and the same token. Its next action
committed as `command-3`. At restart from the opening, a diagnostic press
on an enabled detached button fired its signal and reached no new
session input. After victory, Restart opened session 3 with `d-1`,
two empty Battlefields and six full Shrines. [Original diagnostic contract](MD-008P.md#graphical-outcomes)

## MD-008P-STAGE-1

The fix includes the resolved native executable in the required nonempty
files checked before any stage write. Both empty-executable controls used
the intact baseline PCK and managed payload in fresh stage roots. The
command `install -m 0755 /dev/null "$stage/fixture.x86_64"` produced
a regular file with mode `755` and size zero as reported by
`stat -c '%F %a %s'`. [Stage check](../../../Support/MD-008P/stage-fixture-export.sh)

| Control | Result |
| --- | --- |
| Original script, empty executable | Exit 0. It created both the package and override. |
| Fixed script, empty executable | Exit 1 with the executable path in the missing-or-empty diagnostic. No content directory or override was created. |
| Fixed script, native executable and PCK only | Exit 1 for absent managed files. No content directory or override was created. |
| Fixed script, intact except for `System.Xml.dll` | Exit 1 naming the missing dependency. No content directory or override was created. |
| Fixed script, occupied stage | Exit 1. Its inventory matched before and after. |
| Fixed script, complete fresh export | Exit 0. It wrote the package and startup override. The copied install matched `diff -qr` and ran the ordinary and diagnostic checks. |

The command for each row was
`Support/MD-008P/stage-fixture-export.sh "$stage/fixture.x86_64"`, using
the respective source checkout and private stage. The first row ran before
the edit. The full exits and diagnostics are under `logs/stage-*.log`.
The private stage roots preserve the original and fixed controls.

## Runtime and artifacts

Scratch root `/tmp/md008p-fix1.Nuf0O3ly` contains the baseline copy
`baseline-install`, fresh candidate source archive `source`, qualified
`stage-fixed`, and its physical copy `fixed-install`. The baseline copy
matched the original 205-file inventory from MD-008P. The fixed copy
contains 205 files. Its complete inventory is
`logs/fixed-install-before.sha256` and matches `logs/fixed-install-after.sha256`. The pre-run comparison shows only the
following two changed files. The native executable still matches the
pinned template. Both package files and the actual loaded five DLLs match
the previous release. The diagnostic process reported composition
`84784D4432E4861DE7DCEA2583CE3047BEF3E417176A307F5EAA2ABCF381991A`
and assembly paths rooted in the copied install. [Prior authority hashes](MD-008P.md#artifact-identities)

| File | Baseline SHA-256 | Fixed SHA-256 |
| --- | --- | --- |
| `fixture.pck` | `9fd8688147c4d70047d1e467dfb9b4625c3f10c360eb1c6850664d94b0436d0f` | `c6eaab39c8eb57f687db3c877381e4f6f8e3bbcd56aa347b61a6dd8f2328f99c` |
| `MythicDuel.Godot.dll` | `c4666fa2cc572f429a776f99df07ae33450f0f9fac0d1b9f8221c778523faea2` | `3fd6c3dea3a68937e6851352595c0ff8f29a98ccb29a0f9fcb9a3c567c2eb221` |
| Full inventory | `31cf8dc6d2c82e6f519febf8cc6ae2c75dc506de4a250bbad94b0aeaff3f0d11` | `bfad3f60c074fed4f38e76345e6a3665fe84485c517347c1fe472024f1da1acf` |

The Debian 13 x86-64 runtime reported Godot
`4.7.2.stable.mono.official.ed1daf0bf`, Mesa 25.0.7 llvmpipe and .NET
10.0.12. The build used SDK 10.0.401, the 4.7.2 stable mono x86-64 template,
and Raqia `82abe6517d02cb416cb4c0ff08cddeaf2dace26a`. The editor and
template digests match MD-008P. Each launch had a new authenticated Xvfb
display, private HOME and XDG directories, a 1360×920 window, Dummy audio,
and a 60 FPS cap. The unrelated cwd was `$f/unrelated`. Landlock denied
the source scene and definition in the checkout and build archive. The
game used its install-relative package. The ordinary and rapid launches
logged no fixture diagnostics and exited 0. Diagnostic drivers stopped
their games with SIGTERM after verification. Owned Xvfb processes exited 0.

## Replay and cadence

The victory script again committed 126 Seat1 choices and 123 ranked
choices, with one added stale rejection. Seat1 broke the third opposing
Shrine on turn 33 and restarted. The separate defense replay reached
turn 26 at `d-196`. It committed Warden `S1-C0002` as `command-100`,
blocked Lookout `S2-C0008` and kept `S1-3` at 4/10.
The automation waited 600 ms between its distinct clicks when their
coordinates stayed within 10 pixels. This makes those actions separate
gestures while preserving the zero-delay Play burst. There is no pacing
delay in the product code. Screenshots and traces are under `fixed-walk`
and `fixed-defense`.

A dedicated measurement run on the fixed export repeated the victory
path. The first duel had 249 attempts and 249 steps. All 123 ranked
submissions resolved on the next process frame. The early held prompt
lasted 23 frames and 743 ms. The later held prompt lasted 24 frames and
398 ms. The normal Refresh, attempt and Step counters stayed fixed at
both prompts while the instrument performed its forced Refresh reads.
In six early and seven late consecutive ranked-step pairs, the steps
stayed two frames apart. Measured completion intervals were 30.6–33.6 ms
early and 32.9–33.8 ms late.

The instrument uses the main-thread stopwatch and managed allocation
counter around `Advance(64)` including its receipt poll, or around one
unchanged Refresh. Each Refresh band records 16 reads after four warmups.
Step records the first eight operations per actor and band, including
the cold opening step. The late idle sample was at turn 14 after 93 steps.
The first Play took 42.7 ms in the timed Advance. The measurements
cover the session calls. Rendering and compositor frame presentation
were outside the timing boundary. The full sample and counts are in
`logs/fixed-measure-isolated-summary.log`.

| Release sample | Count | Elapsed µs min / median / max | Main-thread bytes min–max |
| --- | ---: | --- | --- |
| Early unchanged Refresh | 16 | 221.2 / 262.6 / 334.4 | 10,208 |
| Late unchanged Refresh | 16 | 156.0 / 163.1 / 268.2 | 18,184 |
| Early Seat1 Step | 8 | 847.5 / 1,530.9 / 42,712.6 | 54,040–87,136 |
| Early ranked Step | 8 | 672.0 / 914.6 / 3,953.9 | 57,056–67,184 |
| Late Seat1 Step | 8 | 433.0 / 834.5 / 949.7 | 89,280–106,208 |
| Late ranked Step | 8 | 403.5 / 537.9 / 795.2 | 87,016–106,016 |

The prior authority and POC single/batch results apply to unchanged scoped
inputs. The actual paired Sim/export identity and exchange remain assigned
to MD-008X. Human play and frame presentation remain outside the automated
checks on this artifact.

## Verification commands

From the retained checkout, set `f=/tmp/md008p-fix1.Nuf0O3ly`. The desktop
drivers record exact launch argv and XTest coordinates. The two ordinary runs used identical input gestures and game flags.
The `--quit-after 1200` flag let Godot exit normally after the paired
controls. Repeating a command in the retained scratch root requires a new
private profile name.

```sh
python3 "$f/ordinary.py" "$f/baseline-install" ordinary-red plain "$PWD" /tmp/md008p.U1p984WZ/source-candidate
python3 "$f/ordinary.py" "$f/fixed-install" ordinary-fixed plain "$PWD" "$f/source"
python3 "$f/rapid.py" "$f/fixed-install" fixed-rapid plain "$PWD" "$f/source"
python3 "$f/check-window.py"
for mode in walk defense measure; do
  python3 "$f/desktop.py" "$f/fixed-install" "fixed-$mode" "$mode" "$PWD" "$f/source"
done
python3 "$f/desktop.py" "$f/fixed-install" fixed-measure-isolated measure "$PWD" "$f/source"
python3 "$f/summarize-cadence.py" fixed-measure-isolated
```

In `$f/source`, generated the project-local solution as in MD-008P.
`dotnet build MythicDuel.Godot/MythicDuel.Godot.csproj -m:1 --tl:off`
exited 0 with the existing CS8603 warning. The pinned editor's
`--headless --lsp-port 0 --dap-port 0 --path MythicDuel.Godot --import`
and `--export-release 'MD-008P Linux Fixture' "$f/stage-fixed/fixture.x86_64"`
both exited 0 in a private network namespace with loopback. Ran
`dotnet build MythicDuel.slnx -m:1 --tl:off` and
`dotnet test MythicDuel.slnx -m:1 --no-build --tl:off` there with exits 0.
Seven Engine and 77 POC tests passed. The scoped whitespace check
`dotnet format whitespace --folder --verify-no-changes --include MythicDuel.Godot/FixtureLive/FixtureLive.cs`
and `bash -n Support/MD-008P/stage-fixture-export.sh` passed.
`git diff --check a1d89b8 HEAD` and scoped source comparisons passed.
The pinned handoff validator command
`bun .agents/skills/ruach-handoff/scripts/validate.ts reports/adoption-campaign/M1/MD-008P-fix-1.md --repo .`
exited 0 with five resolved revisions.
