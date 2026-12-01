# User stories: rules and content

All statuses are Pending. Read [SP-04](../specs/04-content-rules.md) and the
MD-001 coverage matrix for exact rule decisions and content lists. Each story
extends legal candidates, actor views, codecs and meaningful tests for the
mechanics it introduces. Resolve each affected MD-001 row before implementing
its rule. Write exact expected action/target sets and payable costs from that
row before querying the generator. Submit each option on its own copy and
assert its cost, outcome and invalid-boundary case.

## MD-009C — Freeze the shared content and zone contracts

Depends on: MD-008, MD-001. Parent story: MD-009. Spec: [SP-04](../specs/04-content-rules.md).

The MD-009 contract owner records typed definition and instance IDs, costs,
owner/controller and zone/attachment representation, and the signatures for
Presence queries, transitions, facts and codec updates. Demonstrate that a
compiled definition and a controlled in-memory position can use the same types
and describe the same card, host and cost. Record the exact shared-file owners and per-effect allocations in the
MD-002D path manifest before their consumers edit. Freeze the small module
inputs and explicit registration/call sites needed for these known rules. This releases package compilation, resources and zone transitions. MD-014P
uses MD-011's actual Forgotten transition. MD-015A consumes MD-010's actual
resource rules. Assign MD-017P its memory field and codec extension for the
single duel owner. Use local rule scenarios until
the named joins connect them to the complete combat/evolution event flow.

Delivery: Pending.

## MD-009 — Compile versioned card and deck content

As a content author, I want validated definitions and explicit C# effect bindings
so that cards can change without duplicating rules in the UI or rebuilding a catalog framework.

Depends on: MD-009C. Spec: [SP-04](../specs/04-content-rules.md).

Acceptance:

1. A host-selected exact-version content package compiles typed immutable card,
   deck, Shrine and Ancestor definitions through Raqia's content compiler.
2. Define costs, levels, tags, keywords, Presence, evolution links, effect IDs and
   authoritative parameters with source origins and stable IDs. Validate cross-
   references, deck multiplicities and resolved effect requirements before play.
3. Duplicate IDs, unknown behavior bindings, invalid values and broken references
   reject selected playable content before session activation, with useful diagnostics.
4. Canonical encoding covers authoritative fields; authoritative content changes
   affect composition identity, while presentation-only changes follow the declared
   identity policy. Input ordering does not change the compiled semantics.
5. Maintain a full inventory of POC definitions and a staged implemented subset.
   Unsupported decks cannot be advertised or launched. Fixture definitions remain
   distinguishable until the complete catalog passes MD-016.

Delivery: Pending.

## MD-010 — Complete turn, resource, Presence and Pack rules

As a player, I want the real turn cadence and combat budgets so that deck choices
operate under the same limits as the selected ruleset.

Depends on: MD-009C. Specs: [SP-02](../specs/02-turns-choices.md),
[SP-04](../specs/04-content-rules.md).

Acceptance:

1. Both seats receive one Offering on their first personal turn, ramp to the cap
   of eight, refresh Offerings and retain Memory under the selected default rules.
2. Start hands, draw-to-five, zero-or-one retain, discarded-card reshuffle and
   Forgotten exclusion operate on the actual tested state, not a separate simulation.
3. Four-player-turn initiative phases reverse with the boundary double turn;
   explicit scenarios assert at least the first eight active seats. Experimental
   alternate cadence is either separately configured/tested or explicitly excluded
   by the MD-001 scope decision.
4. Presence is enforced for play and token creation. Its replacement-cost predicate
   permits a replacement that fits at full Presence; MD-013 exercises that predicate
   through actual evolution. Attached cards add no unintended extra Presence.
   Control is distinct from faction/seat labels.
5. Combat starts with two Standard slots plus ready-Pack-Being-derived Pack slots,
   up to five total attacks. Pack spends Pack first; non-Pack cannot use Pack
   slots. Exhausted, ineligible or already-used attackers cannot create extra attacks.

Delivery: Pending.

## MD-011 — Resolve zones, attachments, death and Disperse

As a player, I want cards and attachments to reach the correct destinations so
that removal, recovery and Memory have predictable consequences.

Depends on: MD-009C. Spec: [SP-04](../specs/04-content-rules.md).

Acceptance:

1. Every instance has one valid location and consistent owner/controller and host
   links. Proposed invalid references, duplicate membership and attachment cycles
   reject without partial publication.
2. Beings/tokens, Spirits, resolved Rites/Tactics, displaced attachments, consumed
   hosts, Mythic and Ascend cards follow the reconciled destination rules.
3. Spirit death/displacement applies Disperse, destination and Memory once.
   A Being has at most one Possession; replacing it Disperses the old one.
4. Host removal handles Relic/Possession detachment and secondary effects in
   defined order. Optional transfer/attach choices persist instead of using a
   hidden bot heuristic. Later card-specific transfer rules extend this path.
5. Check the resulting zone/attachment inputs to the shared Presence contract
   against a prepared position. MD-016 verifies derived Presence and legal
   actions with MD-010's rules integrated. Previously published views remain
   unchanged after each removal or attachment operation.

Delivery: Pending.

## MD-012 — Complete combat keywords and damage ordering

As a player, I want consistent targeting, blocking and damage rules so that the
combat preview and resolved outcome agree for the same known conditions.

Depends on: MD-010, MD-011. Specs: [SP-02](../specs/02-turns-choices.md),
[SP-04](../specs/04-content-rules.md).

Acceptance:

1. Guard targeting, Being/Spirit target restrictions, ready blockers, entry-turn
   restrictions and Ambush are enforced in candidates and command validation.
2. Each attack has its own defend/resolve boundary. Combat modifiers and mutual
   damage use a documented order, with state-based death and terminal checks at
   explicit safe boundaries.
3. Non-Pierce blocked attacks deal no Shrine combat damage. Pierce applies only
   fatal-blocker excess damage to the original Shrine. WeaponMaster and SoulSlayer
   depend on the relevant current attachment.
4. Wounded uses the selected floor/minimum formula and correct duration; unit
   damage clears separately from persistent Shrine damage. Querying candidates
   does not apply or duplicate effects or metric increments.
5. Cover exact damage, blocker death/survival, removed targets, broken Shrines,
   illegal repeat attacks and action exhaustion. Additional triggered damage is
   identified separately from Pierce overflow and base attack damage.

Delivery: Pending.

## MD-013 — Resolve evolution and Mythic progression

As a player, I want to select a legal evolution and retain earned progression so
that the game's central progression works without hard-cast shortcuts.

Depends on: MD-010, MD-011. Spec: [SP-04](../specs/04-content-rules.md).

Acceptance:

1. Match host tags/definition, controller, level, costs, source zone and selected
   deed conditions. Offer valid L1→L2 and L2→L3 evolutions; reject unsupported
   skips, same/downward levels and disabled discard/Recall entry.
2. Persist and inherit the selected deed markers. Distinguish persistent markers
   from turn-local trigger flags according to MD-001's rule decision.
3. L3/Mythic normal play is rejected; Unique is enforced by controller and card
   identity. L2 hard-cast behavior follows the selected ruleset rather than bot preference.
4. Replacement correctly computes Presence, transfers damage and attachments,
   handles host Discard/Forgotten destinations and preserves consistent instance IDs.
5. Evolution facts and on-evolve effects expose their actual resolutions. MD-014
   adds Prepared responses through the same persisted resolution structure.

Delivery: Pending.

## MD-014P — Prepare, replace and conceal tactics on a controlled board

Depends on: MD-011. Parent story: MD-014.

Using the typed zone contract and the selected Prepared row, implement private slots and the actual replacement choice on controlled positions. Test exact owner options, Forgotten placement and indistinguishable opponent output through the fixture actor boundary. Publish that decision shape for MD-020U. MD-014 integrates attack/damage/evolution triggers, suspension and the later real reveal.

Delivery: Pending.

## MD-014 — Resolve Prepared Tactics and effect choices

As a player, I want tactics to remain secret and resolve at their proper windows,
with explicit choices when needed, so that interaction survives suspension and restore.

Depends on: MD-012, MD-013, MD-014P. Specs: [SP-02](../specs/02-turns-choices.md),
[SP-03](../specs/03-actions-views.md), [SP-04](../specs/04-content-rules.md).

Acceptance:

1. Implement the reconciled two-slot/no-default-expiry behavior unless MD-001
   establishes a different accepted rule. Preparing with full slots requests the
   owner's replacement choice; the replaced card goes to Forgotten without triggering.
2. Attack, would-take-damage and evolution triggers execute in the documented
   order, reveal only when required and resolve/remove once, including Fade.
3. Persist any required target, discard, replacement or continuation choice. An
   effect waiting for input cannot leave an unrecorded call stack or partially
   mutate previously published state.
4. Explicit scenarios cover multiple simultaneous eligible tactics, an attacker
   or evolved unit removed during resolution, Possession Disperse, and expiry only
   when an implemented card/ruleset explicitly requests it.
5. Run paired real preparations of different tactics producing identical public
   occupancy. Compare opponent submit/poll/view/candidates and public facts
   through the MD-006 boundary. Trigger their permitted reveal and verify that
   the newly public card or effect distinguishes the histories.

Delivery: Pending.

## MD-015A — Resolve awakening and Lineage changes on a controlled board

Depends on: MD-010. Parent story: MD-015.

Implement the legal awakening/Lineage transition against a controlled position on the shared domain contract. Check the exact choices at the Memory threshold, payment, activation and previous Ancestor becoming Dormant. Deliver the player-facing decision for MD-020U. Combat-triggered eligibility and passive/trigger effects join their actual event sources in MD-015.

Delivery: Pending.

## MD-015 — Resolve Shrines and Ancestors

As a player, I want objectives and awakened Ancestors to affect play at the proper
times so that faction and deck identities produce their intended strategies.

Depends on: MD-012, MD-015A. Spec: [SP-04](../specs/04-content-rules.md).

Acceptance:

1. All selected Shrine passives/triggers apply at exact event boundaries with
   persistent damage, restoration, first-event limits and terminal handling.
2. Ancestors remain in visible Lineage; awakening checks its current legal
   condition and Memory cost. Awakening a new one makes the previous one Dormant.
3. Refresh awakening candidates after relevant combat/effect changes. Do not
   reuse stale candidates from a pre-turn bot plan.
4. Implement every selected Red, Snarecraft and Pack Pressure Ancestor, including
   declaration-time versus damage-time triggers, blocked-attack effects, Wounded
   bonuses, discounts, restoration, draw/discard and optional Relic transfer.
5. With Smith Who Passed the Fang awakened, zero Offerings, first Relic unused
   and two eligible hosts, check the exact two Bone Spear attachment choices.
   Submit each on a fresh copy, pay zero, attach to the selected host and use
   the discount once. At zero Offerings with the discount spent, neither is offered.
6. Exact scenarios assert once-per-turn/combat limits and genuine realized value
   facts. Potential bonuses and generated candidates are not reported as resolved value.

The selected Shrine and Ancestor definitions observe turn, attack, damage,
resource and zone events. MD-012 supplies the last of those rule inputs. The
combined interactions with evolved units are exercised at MD-016.
[POC definitions](../../../../MythicDuel.Core/Cards/CardCatalog.cs)

Delivery: Pending.

## MD-016R — Resolve the remaining Rite effects against ruled positions

Depends on: MD-012. Parent story: MD-016.

Implement the residual Rite rows assigned in the coverage matrix, including the Milk and Ash surcharge and the settled Red Moon award. Use the real attack/death/zone boundaries and test the ruled target, cost and future effects against prepared positions. Keep pending rulings local to the affected Rite. Supply the between-hit-and-kill position to MD-018 if the delayed award is selected.

Delivery: Pending.

## MD-016E — Resolve the remaining card effects at their actual events

Depends on: MD-012, MD-013. Parent story: MD-016.

Implement the residual non-Rite card effects assigned by definition/effect ID in MD-009C, outside the mechanics owned by MD-010–MD-015. Exercise their entry, combat/death or evolution outcomes on the actual released rules. Link each controlled positive/boundary position to its row. MD-016 installs these and the Rite effects once in the common three-deck package.

Delivery: Pending.

## MD-016 — Complete deck effects and catalog coverage

As a player, I want all supported decks to contain functioning cards so that a
deck marked playable has no inert or substituted effects.

Depends on: MD-009, MD-010, MD-011, MD-012, MD-013, MD-014, MD-015, MD-016R, MD-016E, MD-001.
Spec: [SP-04](../specs/04-content-rules.md).

Acceptance:

1. Account for each definition in MD-001's inventory for Red Hunter Evolution,
   Iron Snarecraft Control and Iron Pack Pressure, including shared Shrines,
   Ancestors, tokens, aliases and reconciled deck counts. Explain every excluded item explicitly.
2. Implement remaining entry, attack, death, survival, Rite, Relic and evolution
   effects and all required choices. No selected definition binds a no-op effect.
3. Each authoritative effect/keyword/condition has a controlled positive case
   and a relevant boundary, negative or changed-input case. Cross-mechanic cases
   cover attachment removal, combat-earned deeds followed by evolution under
   tactics, triggered Shrine breaks and Pack.
4. Red/Red and Iron/Iron mirrors run with independent seat state; faction labels
   never select the wrong player or share first-event flags.
5. The coverage matrix links every selected definition/effect to actual tests and
   its implementation revision. All intended decks activate successfully; an
   unsupported binding still fails activation deliberately.
6. For Offering of Milk and Ash after a Shrine attack, compare zero vs one
   Memory at one Offering with one friendly Shrine damaged by at least three.
   At zero Memory the Rite is absent and a forged request rejects. At one
   Memory assert the exact eligible Rite choice for the selected targeting rule,
   one Offering plus one Memory paid and three damage restored.
7. For Ritual of Red Moon, compare a nonlethal hit followed by a same-turn
   combat kill with a target that survives the turn. Assert the MD-001 ruling's
   beneficiary, award timing and count, including a direct-kill control. If the
   printed delayed award is selected, persist its target, beneficiary and expiry
   and hand the between-hit-and-kill position to MD-018.

MD-016 integrates package activation, cross-rule timing and exact candidate
oracles on the combined domain. Include the MD-001 adjudication ruling at 80
turns with equal broken Shrines in swapped-seat and same-faction mirror cases.
Record the selected winner/draw, reason and report classification in each.

This closes M2 only after domain tests, integration tests and rule review pass.

Delivery: Pending.
