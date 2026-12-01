# SP-05 — Desktop Godot host and first playable interaction

Status: specification plan. Owners: MD-002, MD-008, MD-020 and MD-023.

## First compatibility gate

MD-002D selects exact Godot .NET editor/export-template and .NET SDK versions and
one supported desktop OS/architecture. Raqia targets `net10.0`. Verify the
selected editor, game target framework and exported runtime actually execute the
pinned runtime before a broad port. Installing a newer SDK alone is not evidence
that an exported game uses a compatible runtime.

Godot permits a project to target a newer .NET version than its API package's
minimum; target/export compatibility must still be exercised for the chosen
versions. [Official .NET targeting guidance](https://godotengine.org/article/godotsharp-packages-net8/),
[C# setup](https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/c_sharp_basics.html).
The links explain the integration mechanism, not a tested version combination.

MD-002D owns and releases `project.godot`, the managed project and reference
layout, a passing build of the shared project, and the named-scene launch
command for that checkout. MD-008U uses those files from the MD-003C base.
MD-002 owns the probe scene, package and export preset. It starts the packaged
probe on the MD-002D build while MD-003C and
the headless session work proceed. The probe must create a real Raqia session
in a Godot process and its desktop
export. Submit an operation whose committed result uses a numeric value from
the packaged definition, read it in the changed view and close the session.
Record editor, template, SDK, runtime, artifact and result.

## Packaged fixture and host exchange

MD-002 packages a physical `content/fixture/package.json` and its declared
definition JSON alongside the delivered application. Resolve that package
directory from the install location and pass its ordinary filesystem path to
the loader. Copy the complete export outside the source tree. Launch it from
an unrelated cwd with the source checkout/assets inaccessible. Exercise the
packaged value through the operation and view. Change only that definition
value in the copied package and relaunch. The committed result must reflect
the new value with the same executable. This probe uses one manifest
and one authoritative definition. MD-002's probe data and MD-004's playable
fixture data have separate source directories. Both stage their own copies
at this same installation-relative path in isolated artifacts. MD-009 owns the
broader authoring pipeline.
[Loader and sample identity evidence](../../../../reports/raqia-plan-review/astra.md#4-medium--exercise-packaged-content-in-the-exported-fixture)

The supported pair is the `MythicDuel.Engine.Sim` fixture entry point and the
MythicDuel Godot .NET desktop fixture export for the MD-002 target. MD-002 records the planned entry points and probe export.
MD-008 records each actual artifact, version, launch command and package root. MD-008 repeats the relocated run with
a playable fixture built from identical authoritative artifacts. Compare both
reported composition identities for exact equality. Save a pending fixture
decision headlessly, open and answer it in the export, then save in the export
and resume headlessly. Compare each continuation to its uninterrupted control.
Change one authoritative fixture definition value, recompile the package and
verify that the affected host reports a different identity and refuses the old
save while its live duel stays usable. M1 may use host test controls for file
I/O. MD-018 owns the player save/load UI and its error states. MD-020 exercises
those controls within full-deck play.

## Host responsibilities

The application composition owns session creation/selection/restore and binds
the human to one actor and the bot to the other. Godot scenes own presentation
resources, input selection and animation. Authoritative state has no nodes,
resources, textures, object instance IDs or framework callbacks.

Proposed initial pacing is short synchronous steps on the main thread, with a
declared work limit and no blocking input calls. If measurements require a worker,
one authority executes the session there and transfers complete immutable views
to Godot's main thread. Do not make a worker architecture a prerequisite without
evidence. All scene mutations obey Godot's thread rules.

Submit external input only at allowed runtime admission boundaries. Retain late
input deliberately or report it safely; do not drop it and show success. Resolve
through the actor adapter’s safe receipts, then render the latest permitted view. Never treat
Queued as Committed.

## First playable screen (MD-008)

MD-008U owns the scene and sends selected fixture IDs/tokens to a capture
receiver in a labeled preview. It uses the frozen safe contract and authored
examples. MD-008P connects that same scene to MD-007L after the actual export
probe passes. MD-008X exercises file exchange through a separate entry in the
same shipped export. MD-008 qualifies human play and exchange on the combined
fixture build.

- Start/restart fixture duel and identify its simplified ruleset.
- Render each hand/battlefield/objective area with resources and acting seat.
- Show actionable cards/targets from domain candidates, current window and an
  explicit advance/end option when legal.
- Show blocking/pass and zero-or-one retain prompts.
- Present public outcome feedback and an accurate terminal result.

Use simple text/cards/placeholders where sufficient. No generated art, polished
animation or reusable UI framework is required for M1. Meaningful card selection,
targeting and prompts must work in an actual runtime.

## Complete interaction (MD-020)

Extend the same candidate-driven controls for:

| Interaction | Domain information required |
| --- | --- |
| Play/attach/Rite target | Available source, cost, valid target/host combinations |
| Attack/defend | Legal attacker/target, required defender actor, legal blocker/pass |
| Evolution | Eligible host/source and current cost/condition explanation |
| Awakening | Legal visible Ancestor and current cost |
| Prepared replacement | Owner-only current slots and replacement choices |
| Retain/discard/optional effects | Explicit decision count and decline rules |
| Save/load | Application result and exact-composition compatibility feedback |

The UI can explain public rules and presentation labels, but cannot compute its
own legality/damage/cost results. Local previews use permitted domain data and
are revalidated by the authority. Inspecting a card is not an action.

## Receipts and lifecycle

- A submitted action has a command identity; duplicate input/retry cannot execute
  it twice. Controls reflect the current decision and pending submission.
- Reject stale prompts against the decision token and recover to the latest view.
  A rejected request must not strand the interface in a disabled state.
- Animation may queue presentation events or coalesce to a current view, but
  cannot resubmit gameplay or advance domain turns by elapsed time.
- Recreating/closing a duel view releases that view's reader/resources. Session
  closure/replacement is an explicit application action, not an accidental node destructor.
- Old listeners and commands remain tied to their old session. Loading/restarting
  cannot direct them into a replacement duel.
- Failed load preserves the current usable duel. Saving/loading does not reveal
  privileged state through ordinary opponent UI paths.

## Runtime evidence

MD-008 captures actual human play in the relocated export including attack,
defend, retain and the third opposing Shrine break. Show the final board,
winning seat and matching terminal reason. MD-020 adds the
full mechanics, faction/mirror and advanced-effect walkthroughs and restores an
outstanding decision after relaunch. MD-023 repeats the supported flow from a
fresh environment and exported artifact.

Each record names code revision, editor/template/SDK versions, desktop target,
seed/decks/bots, inputs, observed outcomes, logs and screenshots/recording.
Distinguish automated smoke checks from observed interaction and unresolved UI
issues. Build/import success alone is not runtime or usability evidence.
