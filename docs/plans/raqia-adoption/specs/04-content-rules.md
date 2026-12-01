# SP-04 — Rule reconciliation, content and effect coverage

Status: specification plan. Owner: MD-001 for rule decisions; MD-009–MD-016 for
implementation. Current source links refer to the inspected repository; record
exact revisions in the resulting matrix.

## Evidence and rule decisions

Start with [RULES_V0](../../../RULES_V0.md), [CARDS_V0](../../../CARDS_V0.md),
the [POC resolver](../../../../MythicDuel.Core/Game/GameEngine.cs),
[definitions](../../../../MythicDuel.Core/Cards/CardCatalog.cs),
[deck construction](../../../../MythicDuel.Core/Cards/DeckCatalog.cs) and
[behavior tests](../../../../MythicDuel.Tests/RulesTests.cs).

The POC is the reference implementation, not automatic authority over a
contradictory intended rule. Prefer specific later rule evidence with a matching
meaningful regression. Reproduce behavior on the actual prepared state. Do not
call a behavior tested when its test constructs one state and runs another.

Known reconciliation inputs:

| Topic | Conflicting/stale evidence | Initial direction for MD-001 |
| --- | --- | --- |
| Prepared capacity/expiry | Rules initiative section and named tests say two slots/no default expiry; later keyword section still says one/expiry next opponent turn | Confirm the patched two-slot behavior and explicitly supersede stale text |
| Evolution deeds | Some prose says this turn; the persistent-deed test and resolver support stored markers inherited by evolved forms | Separate persistent evolution eligibility from turn-local triggers; document exact selected conditions |
| Red deck size | Cards document says 30; current listed multiplicities and committed catalog export total 28 | Record actual 28-card reference; do not invent two cards or rebalance to meet a heading |
| Catalog export freshness | Committed export omits the Pack Pressure deck present in current DeckCatalog | Regenerate from the exact baseline; source catalog and export are different evidence |
| Recall | Keyword/API exists but L3 discard evolution is disabled in current tests; generic prose suggests Recall costs | Inventory enabled definitions and conditions; no accidental enabling of L3 Recall |
| Experimental rule strings | Tests cover no-hardcast, strict alternation, six-turn phases and blocking variants | Select the default and explicitly retain/configure or defer each alternative |
| Automatic target choices | Several effects use deterministic POC heuristics | Preserve effect meaning; expose a player choice only where the card/rule grants one, record changed selection semantics |
| Pack/Underworld | Some old content assumptions can imply Pack on all Hyenas; a regression removes Pack from Iron L3 | Use actual keyword membership, not faction/tag inference |
| Tied 80-turn adjudication | Ordinary victory breaks the third opposing Shrine. At 80 player turns with equal broken Shrines the resolver and its regression favor the player stored as Red, which the factory binds to Seat1 even when Seat1 selects Iron. | MD-001 records the supported timeout rule, winner/draw, seat/faction meaning and reporting reason before MD-016 implements full-game adjudication. A change to who wins needs the maintainer's ruling. |
| Ritual of Red Moon | The printed and catalog text grant one Memory if the damaged Being dies this turn. The resolver awards Memory only for an immediate kill by the Rite. | MD-001 records the beneficiary and the award/expiry timing before MD-016R implements the Rite. Refer an unresolved change in entitlement to the maintainer. The ruling determines MD-018's delayed-award save case. |

The review cites the resolver, catalog, printed text, seat factory and relevant
tests at the inspected revision. [Independent review, findings and rule evidence](../../../../reports/raqia-plan-review/astra.md)

The findings above are planning inputs, not permission to introduce balance
changes. Escalate an unresolved design conflict only when evidence cannot settle
it and the decision changes game meaning. Continue unaffected work.

## Coverage matrix

MD-001F releases the fixture rows, expected decisions and simplifying rules.
MD-001R independently inventories the reference catalog and 84 test cases.
Before MD-009C, MD-001 completes the full catalog, all 84 prior test dispositions
and the coverage inventory. An unresolved row names the conflict, the maintainer
or evidence owner, its first affected implementation and the evidence or decision
needed to release that work. Resolve it before coding that rule. MD-016 requires
a reviewed disposition and coverage for every selected row.

MD-001 creates a durable matrix with at least these fields:

```text
Rule/definition/effect ID
Source revision + file/section/test
Selected semantic behavior
Conflicting evidence and disposition / decision reference
Owning story
Controlled scenario and meaningful assertion
Implementation/test revision
State: reference only | selected | implemented | verified | explicitly deferred
```

Rows must cover every selected definition and every effect, including costs and
targets. One test for a keyword does not establish every card's bespoke behavior.
Maintain a separate test disposition list for all 77 old tests and seven V2 tests;
do not preserve misleading tests just to reproduce a count.

Required rule groups:

- Start/turn/draw/retain/reshuffle; Forgotten exclusion; Offerings and Memory;
  initiative reversal, terminal handling and explicit timeout/adjudication policy.
- Zones, card type targeting, enter-turn restrictions, readiness/exhaustion,
  Presence, token creation, control/seat/faction separation and mirror matches.
- Standard/Pack slots, one-at-a-time attacks, blocking/Guard, mutual damage,
  temporary damage, Wounded formula/duration, Pierce, Ambush, WeaponMaster/SoulSlayer.
- Death, Disperse, Possession replacement, Relic attachment/removal/transfer,
  Mythic/Ascend/Fade destinations, conditional recovery and supported Recall.
- Evolution hosts/levels/costs, hard-cast rules, Unique, deed conditions and
  inheritance, damage/attachment transfer and on-evolve timing.
- Prepared capacity, persistence/replacement, reveal/trigger order and effects.
- All Shrine and Ancestor conditions, discounts, first-event limits, awakening
  replacement, restoration, draw/discard and realized-value reporting.
- Every Rite/entry/attack/survival/death trigger; exact target-choice entitlement
  and what happens if its original or secondary target is no longer valid.

## Required controlled positions

Prepare these positions and set expectations from the selected rule before
calling the candidate generator. Enumerate every affected action/target pair
and its payable cost, submit each on a fresh copy and assert its own outcome.
Record card target rights explicitly where the POC chooses for the player.

| Position and owner | Observable acceptance |
| --- | --- |
| Fixture Shrine defense, MD-001F and MD-006 | Give the defender two named eligible blockers and an ineligible unit. Expect exactly block with A, block with B, or pass for the stored attack. Check budget, target and damage on each branch, and reject the ineligible blocker. |
| First Bone Spear with Smith Who Passed the Fang, MD-015 | Awaken Smith, keep two eligible hosts, zero Offerings and the first-Relic discount unused. Expect the two exact attachments, each at zero. Either selection attaches to the named host and consumes the discount once. With the discount used, both are absent at zero Offerings. |
| Offering of Milk and Ash, MD-016 | After a Shrine attack, keep one friendly Shrine damaged by at least three and one Offering. With zero Memory the Rite is absent. With one Memory expose the exact action/target required by the ruled selection rights, pay one Offering and one Memory and restore three. A forged attempt below the threshold leaves resources and board untouched. |
| Tied 80-turn outcome, MD-001 and MD-016 | Reproduce equal broken-Shrine counts at turn 80 with swapped decks/seats (including Iron in Seat1) and a same-faction mirror. Record legacy seat, winner and reason, then assert the ruled full-game outcome and its separate adjudication classification. MD-019 checks the aggregate. |
| Ritual of Red Moon, MD-001, MD-016 and MD-018 | Damage a Being nonlethally, then kill it in combat later that turn. Separately use an immediate kill and survival into the next turn. Check the Rite-specific Memory delta and beneficiary separately from other death rewards. If MD-001 selects the printed rule, save between hit and kill, restore in a fresh process, and require one award for the ruled beneficiary on death and no award after expiry. |

## Definition pipeline

Use host-selected exact-version Raqia packages. The domain supplies schema
handlers that validate into deeply immutable typed definitions and canonically
encode every authoritative value. Raqia supplies package selection/origins and
compilation infrastructure; MythicDuel still supplies domain validation.

Definitions include stable IDs, card type, costs, combat values, tags/keywords,
Presence, level, evolution/condition references, effect IDs/parameters and target
rules. Decks select card multiplicities plus compatible Shrine/Ancestor packages.
Faction is content metadata. Display labels/assets are presentation data unless
they affect a declared rule.

Complex behavior remains explicit registered C#. Data selects supported behavior;
no general expression interpreter is required. Rule modules may be shared and
stateless; temporary modifiers, trigger counters and continuation state belong
to the authoritative duel. Introduce a small ordered rule index only when useful
to concrete implemented interactions, and test rebuild/invalidation semantics.

Validate effect bindings, references and unsupported selections before playable
session activation. Stage the port through an explicitly declared supported
subset. Never load an inert substitute and call a selected deck complete.

## Required content scope

MD-001 records current exact IDs, aliases, counts and differences among:

1. Red Hunter Evolution / Red Baobab.
2. Iron Snarecraft Control, including its `iron` and legacy aliases.
3. Iron Pack Pressure.
4. Shared faction Shrines and deck-specific Ancestor packages.
5. Generated tokens and all referenced definitions outside the main deck lists.

Keep fixture content separate from real definitions. A balance adjustment to
deck counts or costs needs its own decision and scenarios. Preserve useful
historical catalog/report artifacts as evidence rather than editing them to look
like current exports.

## Closure

MD-002 uses a minimal physical manifest and authoritative definition. MD-004
and MD-008 reuse that layout for the playable fixture. After M1, MD-009C freezes
the typed content/zone contracts. MD-009 owns full compiler/validation behavior,
MD-010 owns resource and budget operations, and MD-011 owns zone transitions.
Those stories can use prepared positions while file loading is in progress.
MD-014P can exercise slot replacement on the real zone transition, and MD-015A
can exercise awakening on real resource values while combat and evolution
progress. MD-014 integrates Prepared with both event sources. MD-015 can
qualify its selected objective effects after combat and awakening. MD-016R
and MD-016E implement residual Rite and other card effects in
disjoint files. MD-016 activates the three decks and closes the combined matrix.

No fixed-seed old/new batch equality is required. Use controlled behavior
comparisons as specified in [SP-06](06-verification-saves.md).
