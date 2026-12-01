# MD-006T actor observation oracle

Build and run the authored checks from the checkout root after
[bootstrapping the pinned Foundation](../../docs/adoption/ownership.md#clean-consumer-setup).

```sh
dotnet build Support/MD-006T/MD-006T.csproj -m:1
dotnet run --project Support/MD-006T/MD-006T.csproj --no-build
```

The inputs and expected effects come from [MD-001F], [SP-02], [SP-03] and
[SP-06]. The executable exercises the comparisons with independently built
actor values. MD-006 constructs the real histories and captures the posted
views and receipts through its adapter.

## Use the comparisons from MD-006

Add a project reference to `Support/MD-006T/MD-006T.csproj` from the live
qualification consumer and import `MythicDuel.Support.MD006T`. Each
`ActorPair` contains Seat1 and Seat2's real `IFixtureActor.Refresh()` values,
captured at the same stable boundary.

For a new admitted command, populate `CommandTrace` in this order:

1. Poll its unused local key. Submit using the actor's applicable token and
   chosen action. Poll the key again before stepping the host.
2. Step to the next stable boundary and poll the same key for the terminal
   result. Submit the identical key, token and action again.
3. Pass the trace to `CommandOracle.CheckAdmitted` with the independently
   expected committed or rejected receipt. For an admission refusal such as
   a port from a closed session, use `CheckAdmissionRefusal` and poll the
   unused key on both sides of the refusal without stepping.

`ActorComparison.EqualView` and `EqualReceipt` compare complete typed
observations, including nested immutable values, token, revision, costs,
candidate explanations and public and own feedback. Candidate comparisons
use exact membership and multiplicity of combinations. Use
`RequireCandidateOrder` separately to assert the released ordinal order.
Other observed sequences, including feedback, retain their order across
matched histories. If a boundary supplies its own serialized capture, use
`EqualCapture` with the complete typed reference encoded by `Capture` or
`CaptureReceipt` and the observed JSON in the same format. Extra fields and
missing fields fail, including through nested values. Typed capture also
checks the public field allowlist. The capture format is test support.

## Controlled Shrine defense

Use `DefenseOracle.Beings`, `Shrines` and the named turn, resource and budget
inputs. Use these published instance and Shrine IDs in the prepared position
or map the controlled aliases to actor-visible IDs before comparing. The
Beings entered before the controlled turn. Both Discards start empty. Seat1
opens turn 6 Combat with two Offerings, two Standard Assault slots and
zero Memory. Seat2 has one Offering, no slots and zero Memory. Both seats
have a Presence cap of five. All Beings start undamaged.

Call `CheckOpening` on both views. X and Y each have exactly three enemy
Being and three unbroken enemy Shrine targets. Each declaration costs one
Standard Assault and no Offerings or Memory. Advance is free. Submit
`DefenseOracle.Declaration` through Seat1. Use `CheckPending` to verify X
exhausted, the budget at one, the declared target S2-1 at four damage, both
actors' public attack context and the exact free responses available to
Seat2 alone. It returns the defender's observed token D.

| Reply for D | Effective target and charges | Expected result |
| --- | --- | --- |
| Block A | A. Zero Offerings, Memory and Assault. | A takes 3 and remains ready. X takes 1 and remains exhausted. S2-1 remains at 4 damage. |
| Block B | B. Zero Offerings, Memory and Assault. | B takes 3 and X takes 2. Both move once to their owners' Discards. S2-1 remains at 4 damage. |
| Pass | S2-1. Zero Offerings, Memory and Assault. | S2-1 takes 3 and reaches 7 damage. No units take damage. X stays exhausted. |

The reply data is executable in `DefenseOracle.Replies`. Save the prepared
position in a trusted in-memory capture and open a fresh session copy for
each reply. Drive the declaration and read the live D in that copy before
submitting the branch response. Use `CheckResolved` at the next boundary.
Seat1 resumes Combat with one slot and only Y's attacks and Advance. Y can
target the surviving enemy Beings and the three opposing Shrines. For
lethal damage, the views expose the exact Discard destinations and surviving
board. Check any permitted combat facts and use trusted resolution evidence
for damage to units that are already off the Battlefield.

Use separate copies for rejection and zero-blocker cases.

- Forge Block C from Seat2 with D while C is exhausted. Use
  `CheckRefusal` with `IllegalChoice` to check the admitted trace, preserved
  public position, unchanged D and choices, and the requester's own
  rejection. Capture the trusted state, gameplay facts, RNG and semantic ID
  counters before and after to verify their preservation. Then submit a
  fresh legal answer against the same D and observe the expected branch.
- For an isolated stale test, resolve D with Block A. Have Y declare against
  the same Shrine and capture the new Seat2 decision and choices. Submit
  Block A with the old D under a fresh key and use `CheckRefusal` with
  `StaleDecision`. Seat2 is the correct actor and A is still eligible. The
  identical key retry of the previously committed answer is covered by
  `CheckAdmitted`. A wrong-seat attempt can use the same refusal checks and
  the release's safe reason.
- Start with A and B also exhausted and use `CheckOpening` with
  `exhaustBlockers: true`. Drive the same declaration and use
  `CheckNoBlockers`. There is no defending decision. The Shrine reaches
  seven damage immediately, X exhausts and Seat1 resumes with one slot.

## Matched hidden histories

Prepare two independent sessions with the same public state and decks with
the same composition. Use a retained Seat1 card and an exhausted Seat1 deck
and Discard to keep that single hand identity fixed. At the initial Seat1
Retain boundary use four shared Seat2 hand instances and legal fixed Seat2
deck orders. The next drawn instance is distinct on each side. Give both
differing instances one Offering cost and the same public play consequences
apart from their intended identity. Put enough shared cards next in both
decks to keep later draw counts and public Discards equal. Pass the
independently known identities and the local keys in `HistoryInputs`. Use
unique controlled IDs distinct from definition IDs, public text and other
local keys. The two differing instance IDs may be public after play.

Populate the two `HistoryTrace` values in the following order. The numbered
actions explain the real setup. The snapshots and receipts are the
comparator inputs.

1. Capture `Initial` at the Seat1 Retain boundary, then keep the fixed Seat1
   card and step through Seat2's real draw. Capture `AfterDraw` in Seat2
   Main1. Its hand increased by one and its Deck decreased by one.
2. On the right only, submit and resolve a private admitted Seat2 request
   with no public effects. For example, use a current token to play a
   same-seat instance from the wrong zone, and expect `IllegalChoice`.
   Record the admitted trace as `ExtraRequest`; leave it null on the
   left. Capture `AfterPrivateRequest`, then complete one idle step on the
   right only and capture `AfterIdle`. Seat1 polls the extra Seat2 key in
   both worlds for `ForeignPoll`, with no coincident Seat1 key.
3. Advance Seat2 without play and retain the differing card in each world.
   The four common Discards are identical. Capture `BeforeAdvance` in
   Seat1 Main1. Submit the same free Advance through Seat1 in both worlds.
   Record `Advance` including pre-step polls, `AfterAdvanceQueued` before
   the host step and `AfterAdvance` after the committed result.
4. Submit another Seat1 Advance using the obsolete Main1 token and a fresh
   local key. Capture the `Stale` trace and `AfterStale` following the
   rejection. Use the same commands to reach Seat2's next Main1 and capture
   `BeforeReveal` with the private card still in Seat2's hand.
5. Play the differing card from each Seat2 hand. Capture the committed
   `Reveal` trace and `AfterReveal` in both worlds. The other actor can
   now see the corresponding instance on the public Battlefield.

Call `HistoryOracle.CheckPair(inputs, left, right)`. This checks the complete
matched Seat1 observations and command replies, the private hand and
feedback rights of both actors, mirrored public information within each
session and the exact publicly revealed identity, play payment and zone
change. Actual revision numbers, tokens and public feedback text are
observed. The oracle checks matched equality, owner-visible changes and
freshness without prescribing the literal values. The owner of the hidden
work can see its allowed differences. The opponent must see equality until
the reveal.

Call `HistoryOracle.CheckTrustedDivergence(inputs, leftTrusted, rightTrusted)`
separately. Populate `TrustedHistory` from a trusted draw/hand observer, the
privileged admission watermark just before and after the extra request and
the completed-step clock just before and after the isolated idle step. Use
the same relative milestones on the left without the extra work. An extra
admission and completed idle step on the right must be visible in the trusted
values. Keep raw values out of `HistoryTrace`, actor outputs and public
feedback. Live host construction, diagnostic capture and lifecycle
qualification belong to MD-006.

[MD-001F]: ../../reports/adoption/reference/fixture/README.md
[SP-02]: ../../docs/plans/raqia-adoption/specs/02-turns-choices.md
[SP-03]: ../../docs/plans/raqia-adoption/specs/03-actions-views.md
[SP-06]: ../../docs/plans/raqia-adoption/specs/06-verification-saves.md
