# SP-03 — Legal actions, information rights and controllers

Status: specification plan. MD-003 owns the trusted adapter contract, MD-006
qualifies it, and MD-007 and MD-017 own the fixture and full-deck policies.
Each mechanic extends these contracts when introducing actions or choices.

## One player-facing boundary

Both controllers use the same actor-bound application interface for three
operations. Submit a candidate and receive the actor's local command ID, allowed
status and filtered reason. Poll that ID for its safe receipt. Refresh a retained
actor view with its local revision, decision token, candidates and permitted
feedback. The domain validates each request against current rules.

The trusted adapter owns Raqia's raw port, persistent issuer binding and
projection reader. It translates results from the single runtime command ledger
on submit and on poll. It withholds global admission sequence, committed world
revision, completed-step clock, raw receipt and diagnostic fact payloads from
controllers. Polling an unavailable/foreign key cannot disclose another actor's
activity. Keep raw timing and revision data on the privileged diagnostics path.
MD-003C freezes fixture-only signatures and actor-visible examples. MD-006T,
MD-007B and MD-008U can use them concurrently. MD-003 implements the trusted
adapter and MD-006 qualifies its actual outputs before MD-007L binds a controller. [Review finding 2](../../../../reports/raqia-plan-review/astra.md#2-high--make-the-player-facing-command-result-enforce-the-information-policy)

### Fixture contract released by MD-003C

The fixture contract uses the present play, advance, declare attack, block/pass
and retain zero/one decisions. MD-003C supplies typed declarations and two
worked values from MD-001F. Keep the release small enough to review before
writing any combat resolver.

| Consumer | Values and permitted operations |
| --- | --- |
| UI and policy | Seat, actor-safe instance/objective IDs, visible board/hand/resources, actor-local revision, required actor and current decision token. An offered choice names its action, source, target or selected card as applicable. |
| Actor submission and feedback | Submit the selected action/parameters with the decision token. Return the local command key, allowed status and safe reason. Poll that key or refresh the permitted view. Receipt status distinguishes queued, committed and rejected. |
| Trusted host | Create the fixture, obtain each actor's safe interface, advance bounded work at the allowed boundary and close. Raw session, clocks, global receipt fields, checkpoint bytes and privileged diagnostics stay here. |

MD-003C owns the declarations and sample values. MD-003 owns the actual state,
filtering and runtime calls. MD-006T supplies independent expected histories,
MD-007B supplies ranking and MD-008U supplies the scene. None of these three
needs to edit the declarations. Extend them for a later named mechanic when
its actor decision has been resolved.

## Candidate contract

Expose enough typed data for the host to render/select each currently permitted
choice: action/decision ID, actor-safe source card, parameter values or bounded
target options, cardinality, cost preview and permitted explanation. Define stable
ordering and stable public identifiers; a collection's incidental storage order
cannot determine bot policy or effect order.

Prefer complete candidate combinations for the small card-game state. If a
multi-stage selection is needed to avoid combinatorial expansion, specify its
bound, public preview rules and final validation. Never return a silently
truncated list that a bot or UI mistakes for every legal move.

For each small controlled position, independently write the exact expected
action/target combinations, costs and outcomes from the selected rule **before**
calling the generator. Compare set equality, including empty lists and distinct
eligible hosts. Exercise each option on an independent copy through the real
actor path, assert the payment and outcome, then submit a deliberately illegal
option. A missing choice, wrong price or silent substitution of a private
heuristic for a granted choice fails. MD-006 starts with block/pass. MD-015 and
MD-016 apply the same procedure to the [Smith and Rite positions](04-content-rules.md#required-controlled-positions).

Share validated rule predicates between enumeration and command handling.
Repeated queries preserve state, RNG, IDs and facts. Every fresh candidate on
unchanged conditions must execute. The only external-condition case admitted
here is closing that specific session after listing and before submit. Reproduce
the closure and assert a safe refusal and intact state in a separate live duel.
A stale decision is tested separately by changing the position.

Every gameplay request has a versioned payload codec. The catalog, decoder and
handler agree on schema, required values and failure reason codes. Typed local
facades may hide canonical byte encoding from UI code. Do not copy Raqia's entire
command ledger into a second public domain API.

## Information matrix

| Information | Own actor | Opponent | Privileged diagnostics |
| --- | --- | --- | --- |
| Own hand identities and actionable targets | Yes | No | Yes |
| Public battlefield, attachments, Shrines, resources, visible Lineage | Yes | Yes | Yes |
| Face-down Prepared identity and private replacement options | Owner only | No until reveal | Yes |
| Prepared occupancy/count if selected rules make it public | Yes | Yes | Yes |
| Exact future deck order, RNG seed/state, undisclosed bot memory | No | No | Explicit diagnostic path only |
| Public revealed effects and outcomes | Yes | Yes | Yes |
| Receipt/rejection details | Own permitted subset | Only explicit public outcomes | Full diagnostics |
| Global revision/sequence, completed step, raw port/receipts, diagnostic fact payloads | No | No | Trusted host only |

MD-001/MD-006 decide whether deck selection/composition, discard and Forgotten
identities and other zone counts are public. Record those rights and test them;
do not infer them from an old DTO accidentally exposing a field. The public
definition catalog may describe all cards without revealing which hidden instance
the opponent holds or what order it will appear in.

Raqia supplies action descriptions, payload infrastructure and retained views.
MythicDuel owns legal candidate enumeration and the authority that validates
targets and costs. The domain projector filters the authoritative state it
receives from Raqia. Returning read-only wrappers around private mutable objects is not
safe projection or retained immutability.

## Revision and stale-input policy

Use actor-visible revisions and the SP-02 decision token for UI freshness. Do not
expose a global authoritative revision merely because the runtime accepts one in
`RevisionRequirement`; its changes can disclose hidden work. The initial domain
can revalidate with no global revision requirement and reject an obsolete
decision token through domain validation. Record the final policy in MD-006.

MD-006 exercises the actual actor adapter in two histories. Perform real private
opponent draws with different identities and identical public consequences,
and admit an extra private opponent request in one history. Witness the raw
sequence divergence in the trusted harness. Compare the complete actor outputs
at matched observations, including initial and refreshed views, submission,
polling (queued and terminal), safe rejection and public fact text. The same
actor-local command and allowed choices/revisions must agree despite the
hidden work. Advance the hidden history through an extra idle completed step
while no public decision changes and check refresh again. Play the differing
card openly and require different revealed identities. MD-014 repeats the
feedback test with real private preparation and its later public reveal.

## Bots

For M1, MD-007B implements a stateless deterministic ranking on fixture values.
MD-007L binds that ranking after MD-006 passes. Rank legal actions by
documented priority and stable actor-visible IDs for ties. Read the most recent
permitted published view, handle active/defending/retain decisions and submit
once for the current input through the actor adapter. The fixture policy needs
no private RNG draw or memory update. Issuer and next command ID are part of
continuation even for a stateless policy.

MD-017P exercises stateful policy execution on a qualified fixture with its
allocated memory/codec; MD-017 integrates it on full decks. Record the actor inputs, memory owner,
commit stage and rejection semantics per policy. For a deterministic cursor,
advance it in the accepted command's resolution draft together with the move.
An admission refusal, rejected draft or duplicate cannot advance the cursor.
The decision actor can use its own policy memory and permitted view only.
A bounded retry refreshes the actor view and uses a new key for a new attempt.

If a policy needs randomness to select a command, commit one choice for its
decision token in a declared-write system operation during DomainPhases. Use
the actor's permitted candidates, its own policy memory and the duel owner's
draft RNG. Keep the selected option/token in owned state until consumed or made
obsolete. The controller submits that recorded choice at the next permitted
admission boundary. Refusal or rejection leaves the committed choice/draw
intact. Retrying the same token uses it again without drawing. A valid resolution
consumes it once. Invalidate obsolete choices in a legal operation. Test these
boundaries and include outstanding selections, RNG and memory in checkpoints.

An internal port can admit in ControllerDecisions. External submissions can
use an idle admission boundary. Admission is separate from command-resolution
drafts and registered system callbacks where operations can publish. Controllers
receive only their allowed inputs. [Pinned stage and operation evidence](../../../../reports/raqia-plan-review/astra.md#1-high--prove-a-pending-decision-and-its-controller-can-resume-before-m2)

## Acceptance evidence

MD-006 records the concrete DTO/candidate schemas, ordering/bounds, identity
exposure, freshness and receipt filters. Test legitimate options, forged/stale
requests, zero and multiple candidate cases, repeated pure queries and paired
hidden worlds with equal visible results. Include a deliberate public difference
that changes the view to show the equality check is not vacuous.

MD-017 records supported bot policies, effective inputs, RNG owner and persisted
memory. MD-021 combines its noninitial state and rejection case with MD-018
disk restore and compares subsequent choices and receipts.
