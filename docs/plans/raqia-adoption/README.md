# Raqia adoption and first Godot duel

Status: ready for orchestrator planning and execution; implementation has not started.

Requested by the maintainer on 2026-12-01: use Raqia beneath MythicDuel, retain the
POC as a reference, and deliver a Godot human-vs-bot duel. This directory is the
current implementation plan. Story acceptance establishes delivery; this document
does not establish that any planned behavior exists.

## Read first

1. [Baseline and evidence](baseline.md).
2. [Orchestrator instructions](orchestrator.md).
3. The story files and linked specification plans below.
4. [Execution schedule and dispatch briefs](execution.md).
5. [Independent plan review and source evidence](../../../reports/raqia-plan-review/astra.md).

## Product outcome

A player starts a local desktop duel, selects a supported deck independently of
their seat, plays against a bot, makes all required choices through Godot, and
reaches a truthful game result. The same rules run headlessly for tests and batch
reports. Saving and restoring an in-progress duel preserves its future behavior
for the exact supported composition, including an outstanding decision.

M1 qualifies a labeled fixture. A human plays to the third opposing Shrine break
in a desktop export. The fixture must survive fresh-process save/restore, keep
both players’ submissions and views within their information rights, and run
from the packaged files. Full POC coverage is
due at M2 and integrated qualification at M3.

## Responsibility boundaries

| Layer | Owns |
| --- | --- |
| Raqia | Composition, lifetimes, session steps, command admission and receipts, operation drafts/publication, random streams, retained projections, exact-composition checkpoint infrastructure |
| MythicDuel domain | Duel state/invariants, turn and decision state machine, legal candidates, command handlers, targeting, combat, effects, content schemas, information policy, bots, game facts and metrics |
| MythicDuel application/hosts | Select composition/content, initialize or restore a session, bind controllers, pace execution, write save/report files |
| Godot | Scenes, input, selection, prompts, animation, audio and presentation resources; consumes actor views and submits requests |

Use one duel state owner initially. Ordinary internal C# components can share it
and call each other inside an operation. A card, keyword or subsystem does not
require its own plugin, assembly, owner or command round trip. Add a RuleIndex or
contributor abstraction only when implemented rules need it.

Raqia remains domain-neutral. A verified upstream defect can receive a bounded
fix with regression evidence. A broad Raqia extension is not a prerequisite to
this plan. Godot is the presentation engine; Raqia is the simulation runtime.

## Source and dependency policy

- Initial Raqia pin: `82abe6517d02cb416cb4c0ff08cddeaf2dace26a` in
  [rothzeta/raqia](https://github.com/rothzeta/raqia/tree/82abe6517d02cb416cb4c0ff08cddeaf2dace26a).
  MD-002 establishes a reproducible consumer dependency; no dependency on a
  temporary checkout or an assumed published NuGet package.
- POC baseline: MythicDuel `69407109647d415650f42c0be775a77dbea389e4`.
  Preserve `MythicDuel.Core`, `MythicDuel.Sim` and `MythicDuel.Tests` throughout
  migration. They are evidence, not an infallible rules specification.
- Reuse `MythicDuel.Engine` for the new domain if practical. Replace its placeholder
  runtime with Raqia integration; do not maintain two competing new runtimes.
- The old architecture dossier is historical input. This plan supersedes its
  instruction to build generic runtime infrastructure, its exact equal-seed
  batch comparison, and its automatic deletion of the POC at cutover.

## Story backlog

All entries are **Pending**. The 23 numbered stories retain their acceptance
cases. The lettered rows release specific inputs to consumers while the parent
story stays open. Group related rows when one worker can deliver a coherent
outcome. Each dependency applies where its output is first used, including
inside a grouped assignment. Publish a usable release when another worker needs it. Read
the [dispatch briefs and three-worker schedule](execution.md) for the owned
files, entry conditions, observable checks and integration owner. A completed
scene, policy or test vector only releases the uses named in its story body.

| ID | Release or qualification | Requires | Milestone |
| --- | --- | --- | --- |
| MD-001F | Fixture rules and independent defense oracle | — | M0 |
| MD-001R | Inventory reference definitions, tests and disputed positions | — | M2 input |
| MD-001 | Reconcile the reference matrix and assign open rulings | MD-001F, MD-001R | M2 input |
| MD-002D | Release the pinned headless build and shared Godot project files | — | M0 |
| MD-002 | Exercise the real editor and relocated package probe | MD-002D | M0 |
| MD-003C | Freeze the fixture actor and host signatures | MD-001F, MD-002D | M1 |
| MD-003 | Release the owned session, trusted actor adapter and in-memory checkpoint | MD-003C | M1 |
| MD-004 | Play a fixture turn and retain through the session | MD-003 | M1 |
| MD-005P | Resolve a prepared attack with a pure fixture combat rule | MD-003 | M1 |
| MD-005 | Suspend and answer an attack in the live turn flow | MD-004, MD-005P | M1 |
| MD-006T | Prepare exact actor observations and rejection cases | MD-003C | M1 |
| MD-006 | Qualify actor privacy, candidate membership and lifetimes | MD-005, MD-006T | M1 |
| MD-007B | Rank fixture decisions through actor-safe inputs | MD-003C | M1 |
| MD-007S | Relaunch and resume a simple real session from disk | MD-003 | M1 |
| MD-007L | Bind the bot and a human command source to real actors | MD-006, MD-007B | M1 |
| MD-007D | Continue both defense splits and reject an impossible save | MD-006, MD-007S | M1 |
| MD-007T | Run the predeclared ten-seed Shrine workload | MD-007L | M1 |
| MD-007 | Qualify headless fixture play and continuation | MD-007T, MD-007D | M1 |
| MD-008U | Exercise fixture input and prompts in a Godot scene | MD-003C | M1 |
| MD-008P | Play to the third opposing Shrine in the relocated export | MD-002, MD-007L, MD-008U | M1 |
| MD-008X | Exchange a real pending save across the two hosts | MD-002, MD-007L, MD-007D | M1 |
| MD-008 | Decide runtime suitability on the combined playable | MD-007, MD-008P, MD-008X | M1 |
| MD-009C | Freeze typed content, zone and rule integration contracts | MD-008, MD-001 | M2 |
| MD-009 | Compile versioned definitions and validate packages | MD-009C | M2 |
| MD-010 | Complete turn, resource, Presence and Pack budgets | MD-009C | M2 |
| MD-011 | Resolve zones, attachments, death and Disperse | MD-009C | M2 |
| MD-012 | Complete combat keywords and damage ordering | MD-010, MD-011 | M2 |
| MD-013 | Resolve evolution and deed inheritance | MD-010, MD-011 | M2 |
| MD-014P | Prepare, replace and conceal tactics on a controlled board | MD-011 | M2 |
| MD-014 | Integrate suspended attack, damage and evolution triggers | MD-012, MD-013, MD-014P | M2 |
| MD-015A | Resolve awakening and Lineage changes on a controlled board | MD-010 | M2 |
| MD-015 | Resolve timed Shrine and Ancestor effects | MD-012, MD-015A | M2 |
| MD-016R | Resolve the remaining Rite effects against ruled positions | MD-012 | M2 |
| MD-016E | Resolve the remaining card effects at their actual events | MD-012, MD-013 | M2 |
| MD-016 | Activate the three decks and qualify their rule matrix | MD-009, MD-010, MD-011, MD-012, MD-013, MD-014, MD-015, MD-016R, MD-016E, MD-001 | M2 |
| MD-017P | Exercise a stateful policy commit and rejection | MD-009C | M3 input |
| MD-017B | Bind the full-deck baseline and publish supported policy inputs | MD-016 | M3 |
| MD-017 | Qualify selected full-deck policies | MD-017B, MD-017P | M3 |
| MD-018U | Drive fixture save/load from callable Godot controls | MD-008 | M3 input |
| MD-018A | Restore a full-deck decision from the working controls | MD-016, MD-018U | M3 |
| MD-018 | Qualify full saves, advanced disk splits and failure recovery | MD-018A | M3 |
| MD-019P | Aggregate real fixture resolutions and classify outcomes | MD-008 | M3 input |
| MD-019 | Qualify simulation and diagnostics on a measured full batch | MD-017B, MD-019P | M3 |
| MD-020U | Render the full-rule decision prompts on supplied actor views | MD-013, MD-014P, MD-015A | M3 input |
| MD-020 | Play all supported mechanics with the integrated controls | MD-017B, MD-018A, MD-020U | M3 |
| MD-021 | Qualify one combined build and stateful policy continuation | MD-017, MD-018, MD-019, MD-020 | M3 |
| MD-022 | Cut over supported entry points and retire scaffolding | MD-021 | M4 |
| MD-023 | Deliver a reproducible desktop build and fresh exported duel | MD-022 | M4 |

MD-001 can close its inventory with a named open ruling. A disputed matrix row
also requires its recorded disposition before anyone codes that rule. The tied
80-turn result gates the adjudication in MD-016. Red Moon's entitlement gates
that Rite in MD-016R and determines whether MD-018 must test its delayed award.
When the delayed award is selected, MD-016R must release its actual
between-hit-and-kill position to MD-018. If the immediate award is selected,
record that disposition and exercise the ruled control. Both branches still
pass through full-deck activation and MD-021. Other assignments can proceed.

Story bodies:

- [MD-001–MD-008: foundation and first playable](stories/01-first-playable.md).
- [MD-009–MD-016: rules and content](stories/02-rules-content.md).
- [MD-017–MD-023: verification and delivery](stories/03-delivery.md).

## Specification plans

These define requirements, proposed defaults, unresolved decisions and evidence
gates. Their responsible stories must resolve the open items before dependent
implementation relies on them. They are not completed implementation reports.

| Plan | Owning stories | Subject |
| --- | --- | --- |
| [SP-01](specs/01-runtime-state.md) | MD-002, MD-003 | Dependency, ownership, composition, session integration |
| [SP-02](specs/02-turns-choices.md) | MD-001, MD-004, MD-005, MD-014 | Turns, blocking, resumable decisions and effect ordering |
| [SP-03](specs/03-actions-views.md) | MD-003, MD-006, MD-007, MD-017 | Trusted actor interface, candidate membership, information rights and bot execution |
| [SP-04](specs/04-content-rules.md) | MD-001, MD-009–MD-016 | Rule reconciliation, content coverage and effect modules |
| [SP-05](specs/05-godot-host.md) | MD-002, MD-008, MD-020, MD-023 | Desktop Godot host, packaged fixture, interaction and lifecycle |
| [SP-06](specs/06-verification-saves.md) | MD-007, MD-008, MD-018, MD-019, MD-021, MD-023 | Fixture and full checkpoints, host exchange, parity, diagnostics and qualification |

## Milestone acceptance

| Milestone | Exit gate |
| --- | --- |
| M0 — grounded integration | MD-001F and MD-002 pass. A real operation uses a file-backed fixture value in the Godot process and in a relocated desktop export. |
| M1 — first playable and runtime suitability | MD-008 closes after MD-007. The actor interface passes privacy and exact-choice checks, all ten predeclared runs finish by Shrine play, both disk splits continue in fresh processes, the named host pair exchanges a fixture save, and the human walkthrough breaks the third opposing Shrine. Record the runtime suitability finding. |
| M2 — full domain | MD-016 integrates the seven component stories, activates the three selected decks and accounts for each effect, test and explicit scope disposition in the matrix. |
| M3 — integrated qualification | MD-021 qualifies one combined build, including supported deck/mirror play and reports, full save/load, advanced choices and the joint stateful-policy continuation. |
| M4 — delivery | Supported launch/build/check paths use the new domain, fake outputs are gone, the POC is retained as reference, and clean-checkout instructions and evidence are delivered |

M1 releases the broad port. Its inventory and fixture engineering streams run
concurrently before that decision. MD-016 and MD-021 qualify their respective
combined revisions even when individual consumers received earlier releases.

## Scope boundary

The delivery target is a local desktop duel and a headless simulator. Roguelite
progression, accounts, collection economy, production networking, mobile/web
exports, save migration across releases, a general rules DSL, plugin discovery,
and a reusable cross-game Godot adapter are separate work. Exact-composition
checkpoint continuation is included; a full external-input replay journal is not.

## Definition of done for each story

For a small reversible change, the author checks the affected surface and
the Coordinator inspects the change. A wording edit needs a read-through and
a check of changed links. A label or input mapping needs a look at the affected
prompt and, for a mapping, the candidate it submits. This is sufficient to
integrate the change without a separate Reviewer or Tester. Use existing checks
for behavior-preserving cleanup. Add tests when a changed behavior needs coverage.

Before anyone uses a changed shared contract, exercise its smallest real consumer.
For changes to authority, privacy, costs, retries, save identity or rule semantics,
run the relevant public behavior case, including a rejection or boundary when it
can reveal an error. Keep reference behavior testable and record rule departures.

Close a story when its stated acceptance cases pass on the identified candidate.
A local change can be integrated while a broader case is pending. Record its
owning story and scenario in the existing handoff. For example, MD-008P still
owns the exported walkthrough after a fixture prompt change. Use independent
review for consequential changes and integrated milestone qualification.
