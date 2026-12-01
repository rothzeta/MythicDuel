# SP-01 — Runtime integration and owned duel state

Status: specification plan. Owners: MD-002 and MD-003; cutover consumer: MD-022.
The requirements below constrain the implementation. Proposed layout and API
names remain implementation choices until those stories record their decisions.

## Purpose

Use Raqia's implemented runtime while keeping MythicDuel's model explicit and
small. Establish enough integration to execute a real duel operation and expose
its result to Godot before building the complete ruleset.

## Dependency and project boundary

Pin [Raqia Foundation](https://github.com/rothzeta/raqia/tree/82abe6517d02cb416cb4c0ff08cddeaf2dace26a)
at `82abe6517d02cb416cb4c0ff08cddeaf2dace26a`. Select a reproducible source
dependency or internally built artifact mechanism. The inspected projects are
not packable; do not assume a published `Raqia` NuGet package exists.

MD-002D binds these proposed paths in the [ownership manifest](../execution.md#file-ownership) before downstream edits.

| Component | References/responsibility |
| --- | --- |
| `MythicDuel.Engine` | Game state, rules, action/view contracts, codecs and domain plugin; Raqia Runtime.Contracts and Kernel for explicit registration |
| Shared application composition | Creates RuntimeComposition/SessionManager, wires standard providers and domain factories; may reference Raqia.Runtime and the domain |
| `MythicDuel.Engine.Sim` | Headless input, simulation/report commands and files through the shared composition |
| Godot game project | Scene/input adapter through the same application and actor-facing domain contracts |
| New-domain tests | Public integration/behavior tests; keep original POC tests distinct |

Extract a small application project if shared host code needs it. Do not create
empty architecture layers merely to match an old directory diagram. Domain
rules cannot depend on Godot nodes, rendering, file dialogs or host frame time.

## Ownership

One registered `DuelState` owner initially contains the complete authoritative
duel. Internal turn/combat/effect components can share that owner. Use immutable
records/collections or an equally strict copy-and-publish design that prevents
mutation of published or proposed values. A shallow record copy around mutable
POC lists/dictionaries does not satisfy this requirement.

Persist at least:

- Stable seat, card-instance, Shrine-instance and definition identities; owner
  and controller remain separate values. Seat identity is independent of faction.
- Zone membership and ordered deck/hand data, unit attributes/modifiers/deeds,
  attachment links, Shrine damage and Lineage/awakening state.
- Resources, personal-turn/initiative-phase counters, window, acting/decision
  actor, combat budgets, used attackers and turn/combat event limits.
- Pending attack, choice and resolution continuation from SP-02.
- Terminal result/reason and any controller memory, cursors or counters that can
  affect later choices.

Immutable definitions live in the compiled registry, not as repeated mutable
copies in each state. Reference them by validated IDs and include the registry's
canonical authoritative identity in the composition.

## Invariants

1. Every card instance has one valid zone/location and consistent collection
   membership; every referenced instance/definition/host exists.
2. Attachment links are reciprocal where required, acyclic and obey type/capacity
   rules. Removed hosts leave no unresolved authoritative references.
3. Resource, damage and budget values obey the selected ruleset. Costs and
   attack slots are spent once. Presence agrees with the actual controlled board.
4. Exactly the required actor can answer a pending decision. Its stored resume
   point is valid, and the current window agrees with the continuation.
5. Terminal state is coherent and no ordinary gameplay request changes it.
6. Previous published state and views remain stable after later work or rejection.

Owner validation protects complete proposed results. Shared domain predicates
also validate commands against current state; do not delegate semantic validation
to an action's presence in a catalog or a UI disabled state.

## Raqia integration

The host composition selects the domain registration, content and fixed schedule,
opens application/session resources, constructs providers and activates only a
validated candidate. Adapt the actual pinned runtime API, including
`SessionOperations`, `SessionCommands` and `RetainedProjection`; do not reproduce
their queues/ledgers/publication state inside `DuelState`. Only the trusted
application adapter binds raw command ports and reads raw receipts or projection
envelopes. MD-003C freezes the [actor interface](03-actions-views.md#one-player-facing-boundary)
from the fixture rules. MD-003 implements it against the single ledger, and
MD-006 qualifies the real interface before MD-007L binds either controller.

An action handler decodes its versioned canonical payload and prepares changes
inside an operation draft. Internal components call one another directly inside
that operation. Propose state, consume the owner's draft RNG, allocate semantic
IDs and record facts through the runtime. On rejection none of those proposals
publish; the terminal receipt still exists.

MD-003 registers the selected session's `SessionServices.Capture` callback.
It returns the owned operation snapshot in a checkpoint for the live composition,
completed step and world revision. Raqia's session manager validates that
boundary and adds the command history and retained projection metadata. At idle
after the fixture command commits, use the trusted capture entry point. Restore
its result in memory and observe the same owner value and stored terminal
receipt on an identical retry. MD-007S uses these callable application entry
points for files and process relaunch. [Pinned session capture](https://github.com/rothzeta/raqia/blob/82abe6517d02cb416cb4c0ff08cddeaf2dace26a/src/Raqia.Runtime/Sessions/SessionManager.cs#L166)

Initial creation applies starting allocations once. Restore decodes and validates
existing state without replaying grants, draws or content initialization. Session
creation failure preserves existing sessions. Ports/readers bind to their
originating session and enforce closure. Rebind a restored controller to its
persistent issuer and recover a collision-free next local command identity from
validated saved issuer state or a proven reconstruction. Reuse a key only for
an identical retry. MD-007 tests real submissions after both disk boundaries.

## Composition identity

The baseline identity must account for authoritative domain/runtime builds,
ruleset/configuration and numeric choices, owner/action/projection schema versions,
random algorithm and relevant controller policies. Raqia adds selected compiled
content and schedule identity. Verify the pinned API's ownership of these inputs.

Use a shared authoritative composition builder for the named headless and
desktop export pair. Hash the common future-affecting artifacts, content and
policy configuration. Keep presentation-only host assemblies and installation
paths out of the authoritative identity. MD-002 exercises one packaged definition.
MD-008 must demonstrate equal identities, successful fixture-save exchange and
refusal after an authoritative package edit through the two actual entry points.
[Packaged fixture and host exchange](05-godot-host.md#packaged-fixture-and-host-exchange)

Do not rely only on version labels. Godot assets that have no rule effect can
have a separate presentation identity. Host launch options that change gameplay
must be declared and covered.

## Decisions to close

MD-002D publishes the pin, reproducible headless build, shared Godot project
files and reference paths, editor/template selection and scene launch command. MD-002 runs the editor and relocated export probe.
MD-003C fixes only fixture IDs, decisions, commands, views and host signatures.
MD-003 records the immutable state strategy,
instance-ID allocation, codec format, identity construction and initialization/
restore entry points. Resolve these before concurrent work depends on them.

Evidence: independent sessions, retained old-state test, valid/rejected/duplicate
operations, wrong actor/target, codec round-trip, invalid state rejection and an
actual file-backed Godot operation/view probe. A build alone closes none of these behaviors.
