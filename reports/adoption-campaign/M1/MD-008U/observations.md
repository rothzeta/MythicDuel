# Graphical fixture observations

On 2026-12-01 from 18:47:59 to 18:48:11 UTC, `xdotool` drove the Godot
window using native X11 pointer input. The runner captured the 1120×780 window
with XGetImage after each marked step. The fixture positions are authored from
the [MD-001F oracle](../../../adoption/reference/fixture/README.md). Each sample
starts from a clean capture history. See [desktop-sequence.txt](desktop-sequence.txt)
for the exact window-relative clicks and [capture.txt](capture.txt) for
Godot's typed captures and boundary results.

| Key | Viewer | Typed action | Exact decision token | Post-work poll and identical retry |
| --- | --- | --- | --- | --- |
| `preview-1` | Seat 1 | `DeclareAttack(FixtureInstanceId("X"), Shrine(FixtureShrineId("S2-1")))` | `preview-combat-1` | `Rejected(StaleDecision)` |
| `preview-2` | Seat 1 | `DeclareAttack(FixtureInstanceId("Y"), Being(FixtureInstanceId("C")))` | `preview-combat-2` | `Committed` |
| `preview-3` | Seat 2 | `Block(FixtureInstanceId("A"))` | `preview-defense-1` | `Committed` |
| `preview-4` | Seat 2 | `PassBlock()` | `preview-defense-1` | `Committed` |
| `preview-5` | Seat 1 | `RetainOne(FixtureInstanceId("H1"))` | `preview-retain-1` | `Committed` |
| `preview-6` | Seat 1 | `RetainNone()` | `preview-retain-1` | `Committed` |

The boundary check compared exactly six capture records and 30 receipt results
against independently written expectations. Each key was absent before submit,
queued at submit and pre-work poll, and terminal after work. Each identical
retry returned the stored terminal status. The click on the disabled target
area during the queued state and the click on the defender's control area as
Seat 1 produced zero extra captures.

- Selecting River Hunter `X` exposed the three Being targets and three Shrine
  targets from the decision. The target click captured the typed Shrine ID.
  [Combat target selection](01-combat-targets.png)
- The first submission showed `Queued` and disabled gameplay controls until
  the preview work button was clicked. The scripted rejection displayed the
  safe reason and restored the attacker controls. The next choice captured
  Young Hunter `Y` attacking Being `C` under the refreshed token.
  [Queued](02-combat-queued.png) · [Rejected and ready for input](03-combat-rejected.png)
- Both Seats saw the same declared attack, public board, resources and target.
  Seat 1 saw River Scout `H4`, its prior attack receipt, and a wait message
  even while Seat 2's new block was queued. Seat 2 saw Marsh Warden `H5`,
  its prior stale-reply feedback, and controls for block `A`, block `B` and
  pass. The run clicked block `A` and pass in separate copies.
  [Seat 1 during the queued defense](04-defense-seat-1.png) · [Seat 2 before replying](05-defense-seat-2.png)
- Retain exposed both authored hand instances and a distinct Retain none
  button. Separate copies captured Retain `H1` and Retain none.
  [Retain choices](06-retain-choices.png) · [Retain none receipt](07-retain-none-captured.png)

The runner ended Godot with SIGTERM after capture and waited for its private
Xvfb to exit. These observations cover automated interaction with authored
views and scripted receipts. Human play, live session behavior, save exchange
and exported builds remain downstream. Main-window play/advance and the
terminal winner display were outside this graphical sequence.
