# Disputed reference positions

Source is the Reference POC at `69407109647d415650f42c0be775a77dbea389e4`.
The [observations](positions.json) come from the same source at the
[assignment base](README.md). These runs use the factory and public
`GameEngine.Run` or `ExecuteTurn` with small scripted policies. The reusable
scenario inputs are below. Each branch starts from a fresh state at seed 123.
MD-001 owns reconciliation. The maintainer owns decisions that change
entitlement or balance.

## Equal broken-Shrine counts after 80 player turns

Run `GameFactory.Create(123, seat1Deck, seat2Deck)` and then
`GameEngine.Run(state, passBot, passBot)`. Both scripted policies return an
empty `TurnDecision` and decline retain, block, awakening and replacement.
For positive broken-Shrine counts set the indicated number of leading Shrines
on each side to their full Vitality in damage before starting. Both sides have
empty Battlefields.

| Seat1 deck | Seat2 deck | Broken at 80, Seat1 / Seat2 | Reference winner | Reference outcome |
| --- | --- | --- | --- | --- |
| Red Hunter Evolution | Iron Snarecraft Control | 0 / 0 | Seat1, Red faction | `AdjudicatedRed` |
| Iron Snarecraft Control | Red Hunter Evolution | 0 / 0 | Seat1, Iron faction | `AdjudicatedRed` |
| Iron Snarecraft Control | Iron Snarecraft Control | 0 / 0 | Seat1, Iron faction | `AdjudicatedRed` |
| Iron Snarecraft Control | Red Hunter Evolution | 1 / 1 | Seat1, Iron faction | `AdjudicatedRed` |
| Iron Snarecraft Control | Red Hunter Evolution | 1 / 0 | Seat2, Red faction | `AdjudicatedIron` |

All five runs ended with `GameEndReason.Timeout`, 80 executed and counted turns,
and zero draw increments. Each incremented only the legacy adjudication counter
for its winning Seat. Both reported winner labels equal the winning Seat's
supplied deck name. In the mirror those names coincide. The last actual turn
record is 80, while the report's `TurnCount` is 81. The loop advances
`TurnNumber` before checking the limit again, and metrics copy the advanced
value. The preexisting regression seeds `PlayerTurnCount=80` and checks the
adjudication without executing the preceding turns.
[Factory binding](../../../../MythicDuel.Core/Game/GameFactory.cs#L30) ·
[Run loop](../../../../MythicDuel.Core/Game/GameEngine.cs#L9) ·
[Turn advance](../../../../MythicDuel.Core/Game/GameEngine.cs#L1753) ·
[Metrics](../../../../MythicDuel.Core/Game/GameEngine.cs#L1843) ·
[Adjudicator](../../../../MythicDuel.Core/Game/GameEngine.cs#L1912) ·
[Legacy test](../../../../MythicDuel.Tests/RulesTests.cs#L1479)

**Ruling for MD-016.** The written ordinary win occurs when the third opposing
Shrine breaks. Legacy adjudication favors the Seat with fewer broken Shrines,
then Seat1 on a tie. The maintainer owns whether to carry that tie rule or
select a different winner/draw treatment. MD-019 should distinguish winner Seat,
Faction, deck and reason, and count executed turns. The old `Red` and `Iron`
labels here are player storage IDs.
[Ordinary win](../../../../docs/RULES_V0.md#L28) ·
[Terminal reporting contract](../../../../docs/plans/raqia-adoption/stories/03-delivery.md#L119)

## Ritual of Red Moon, subsequent death and expiry

Use the default factory decks. Seat1 casts held `red.ritualofredmoon` in Main 1.
Set Seat1's `TurnsTaken=1` so the resource step supplies two Offerings. Add one
ready Seat1 attacker and exactly one unattached Seat2 Being, both entered before
this turn. Start at zero Memory on each side with no awakened Ancestor or
Prepared Tactic. Submit the untargeted `PlayRiteAction` emitted by the POC. The
Rite takes both Offerings and enters Forgotten in every branch. For the combat
branches submit the named unit attack against the same target ID.

| Branch | Target and subsequent action | Reference outcome | Rite Memory / other Memory |
| --- | --- | --- | --- |
| Same turn | Iron Guard (3 Vitality) takes 2 from the Rite. Baobab Guardian then lands 2 in combat. | Guard dies in combat on turn 1 and goes to discard. | 0 / 0 on either Seat |
| Immediate control | Iron Hyena Raider (2 Vitality) takes 2 from the Rite. Submit no attack. | Raider dies from the Rite on turn 1 and goes to discard. | 1 to the casting Seat / 0 other |
| Expiry control | Iron Guard survives turn 1. Run an empty Seat2 turn. On turn 3 submit two attacks by separate Baobab Guardians. | Guard's damage clears at end of turn 1. Fresh combat damage kills it on turn 3. | 0 / 0 on either Seat |
| Attribution control | Use River Hunter for the same-turn attack on Iron Guard after the Rite hit. | Guard dies in combat on turn 1. | 0 from the Rite / 1 to Seat1 from River Hunter |

In the expiry branch, add the second Guardian before executing turn 3 with
`EnteredBattlefieldOnTurn=0`. `ExecuteTurn` leaves advancement to its caller,
so the expiry probe sets `TurnNumber` to 2 and then 3 before the public calls.
Read the Rite attribution from the reason on each `MemoryGained` fact and the
two Memory balances. The first attack branch has no other Memory source.
The seeded draw can produce a second same-name Rite, so use the played
instance ID when checking its Forgotten destination.
[Turn sequence](../../../../MythicDuel.Core/Game/GameEngine.cs#L48) ·
[Rite play](../../../../MythicDuel.Core/Game/GameEngine.cs#L865) ·
[Rite effect](../../../../MythicDuel.Core/Game/GameEngine.cs#L1056) ·
[Combat death and River Hunter](../../../../MythicDuel.Core/Game/GameEngine.cs#L278) ·
[Damage reset](../../../../MythicDuel.Core/Game/GameEngine.cs#L700) ·
[Memory attribution](../../../../MythicDuel.Core/Game/GameEngine.cs#L1689)

**Ruling for MD-016R.** The sheet and catalog say that the damaged Being's death
during that turn earns one Memory. The immediate award shows the acting caster
as beneficiary. The natural reading of the printed effect keeps that same
beneficiary for a later death, awarded when it occurs and expiring at the
end of the casting turn. The reference has no pending award. Its heuristic
chooses the enemy unattached unit with greatest remaining Vitality, then
ordinal name. That predicate also admits Spirits and tokens. MD-001 needs a
ruling on Being-only versus the broader targets, explicit selection versus
the heuristic, and the delayed award. The maintainer owns changes to who
may act or receive Memory. If the printed grant is selected, MD-018 saves
after the nonlethal hit and proves one caster award on a same-turn death
after restore, alongside the expiry control.
[Printed text](../../../../docs/CARDS_V0.md#L81) ·
[Catalog](../../../../MythicDuel.Core/Cards/CardCatalog.cs#L17) ·
[Targeting](../../../../MythicDuel.Core/Game/GameEngine.cs#L1955) ·
[Unit types](../../../../MythicDuel.Core/Models/CardInstance.cs#L33) ·
[Continuation acceptance](../../../../docs/plans/raqia-adoption/specs/06-verification-saves.md#advanced-continuation)

## First Bone Spear with Smith Who Passed the Fang

Use Iron Pack Pressure in Seat2 with the Smith already awakened, two ready
unattached Pack Beings (Bone-Cracker Cub and Pack Harrier), and Bone Spear and
Iron Guard in hand. Start Seat2 at `TurnsTaken=1`. Play Iron Guard in Main 1
for two Offerings then request Bone Spear on either named Pack host. Both fresh
branches ended at zero Offerings with the named host attached and one Offering
of realized savings. For the used-discount control, play another Bone Spear on
Pack Harrier before playing Iron Guard and request the second Spear on the Cub
at zero Offerings. The second stays unattached and is discarded by ordinary
cleanup. The public planning callback sees the pre-spend choices at two
Offerings. Source inspection establishes that its affordability predicate
uses the undiscounted definition price.
[Reference test](../../../../MythicDuel.Tests/RulesTests.cs#L1226) ·
[Relic resolution](../../../../MythicDuel.Core/Game/GameEngine.cs#L829) ·
[Candidate generation](../../../../MythicDuel.Core/Game/GameEngine.cs#L1446) ·
[Affordability](../../../../MythicDuel.Core/Game/GameEngine.cs#L1960)

**Acceptance for MD-015.** At a fresh zero-Offering decision with the discount
unused and exactly the two eligible hosts, enumerate one payable attachment
per host at zero. Submit each independently and attach only to the selected
host. With the discount already used and neither host attached, neither
zero-Offering candidate should appear. Exact zero-Offering publication was
documented for MD-015 and unexecuted in the probe. The legacy Relic host
predicate accepts any unattached unit, and Smith's death transfer selects the
first ready Pack Being or token without a prompt. The sheet says the controller
*may* move it to another ready Pack Being. MD-001 and the maintainer must settle
eligible types and the death transfer's choice/pass entitlement before MD-015.
[Printed Smith](../../../../docs/CARDS_V0.md#L145) ·
[Bone Spear definition](../../../../MythicDuel.Core/Cards/CardCatalog.cs#L33) ·
[Death transfer](../../../../MythicDuel.Core/Game/GameEngine.cs#L1274) ·
[Controlled-position requirement](../../../../docs/plans/raqia-adoption/specs/04-content-rules.md#required-controlled-positions)

## Offering of Milk and Ash after a Shrine attack

Use Seat1 with one Offering due on its first turn, zero or one Memory, a ready
Young Hunter and Milk and Ash in hand. Red Baobab begins at four damage. Submit
the unblocked Young Hunter attack against Iron Hyena Den, then Milk and Ash
in Main 2. At zero Memory the precombat Main 2 plan includes one untargeted
candidate, but the submitted action resolves with no spend or healing. The
Rite remains unplayed and reaches discard through cleanup. At one Memory the
Rite spent one Offering and one Memory, restored exactly three and moved to
Forgotten. With a second damaged friendly Shrine (Root-Stone, three damage),
supplying Root-Stone in the request still restored three to Red Baobab. The
resolver chooses the most-damaged unbroken friendly Shrine, then ordinal name.
[Printed Rite](../../../../docs/CARDS_V0.md#L85) ·
[Rite play and resource check](../../../../MythicDuel.Core/Game/GameEngine.cs#L865) ·
[Target resolution](../../../../MythicDuel.Core/Game/GameEngine.cs#L1076) ·
[Heuristic](../../../../MythicDuel.Core/Game/GameEngine.cs#L1945)

**Ruling for MD-016R.** MD-001 needs to settle who selects the Shrine. The card
text does not state the POC heuristic. The acting seat pays the surcharge
after declaring a Shrine attack that turn. At the actual postcombat actor
boundary publish no candidate at zero Memory and reject the forged Rite
without spending or healing. At one Memory publish the ruled target
representation and verify the three-point heal and both resource charges.
The POC plans both Main windows before combat. Live postcombat candidate
publication on the port awaits MD-016R.
[Planning boundary](../../../../MythicDuel.Core/Game/GameEngine.cs#L67) ·
[Controlled-position requirement](../../../../docs/plans/raqia-adoption/specs/04-content-rules.md#required-controlled-positions)

## Other reconciliation inputs

The following are source and existing-test evidence. Dedicated public probes
for these rows were unexecuted in MD-001R.

| Position | Evidence and follow-up |
| --- | --- |
| Prepared capacity, replacement and expiry | The preparing Seat can hold two, pays for the incoming Tactic, chooses which existing slot moves to Forgotten, and sees no default expiry. The old expiry field is assigned but the expiry routine returns immediately. Apply two slots and no default expiry in MD-014P/MD-014 under the later Rules text. Check both full-slot replacement choices, whether a rejected replacement may spend resources, and visibility through a real actor view. [Later text](../../../../docs/RULES_V0.md#L149) · [Conflicting keyword text](../../../../docs/RULES_V0.md#L265) · [Resolution](../../../../MythicDuel.Core/Game/GameEngine.cs#L893) · [Expiry](../../../../MythicDuel.Core/Game/GameEngine.cs#L666) |
| Evolution deeds and Recall | The evolving Seat uses the host's persistent kill or Shrine-damage deed and inherits it along with the other stored deeds. Awaken conditions can separately examine turn-local flags. The printed evolution conditions and enum names often say “this turn”. Grant the deed in controlled combat, advance a turn, then enumerate the named host and evolve. Also verify no discarded Kuma/Underworld candidate because neither has Recall. If any later definition enables Recall, rule it through MD-013 before exposing its costs or source zone. [Printed evolution](../../../../docs/CARDS_V0.md#L105) · [Persistent rule](../../../../docs/RULES_V0.md#L332) · [Inheritance](../../../../MythicDuel.Core/Game/GameEngine.cs#L961) · [Predicate](../../../../MythicDuel.Core/Game/GameEngine.cs#L2094) · [Recall gate](../../../../MythicDuel.Core/Game/GameEngine.cs#L1497) |
| Deck construction | Red has 28 cards and the Pack deck includes three counts above definition metadata. MD-009C needs the chosen validation contract before MD-009 enforces limits. The maintainer owns changes to authorial counts or metadata that shift balance. [Catalog discrepancies](README.md#catalog) |
| Optional rules and phase accounting | Default seat order reverses after four player turns, L2 hard-cast is available subject to cost, and the additional block restriction applies under `single-block-per-combat`. The optional `strict-alternation`, `phase-length-6`, `forbid-hardcast-evolution-cards` and `single-block-per-combat` are exercised by named existing tests. MD-001 should record whether each remains selectable. MD-010 owns initiative and should compare the scheduler's default four to the Shrine-damage metric's hard-coded six. MD-012 owns the optional blocker reuse constraint, and MD-013 owns L2 hard-cast. [Turn order](../../../../MythicDuel.Core/Game/GameEngine.cs#L1753) · [Metric](../../../../MythicDuel.Core/Game/GameEngine.cs#L604) · [Blockers](../../../../MythicDuel.Core/Game/GameEngine.cs#L373) · [Hard-cast](../../../../MythicDuel.Core/Game/GameEngine.cs#L1477) |
| Other automatic targets and effect text | Carry source choices into MD-001's per-effect review. For example, Bite the Roots selects a damaged enemy Shrine by heuristic and pays the caster only on the immediate break, while its card text says “if it breaks this turn”. Pack Ambush chooses a Shrine in the same way and counts Pack after summoning; the text names a target and “another Pack Being”. Smith transfer and Milk and Ash above demonstrate the general distinction between actor entitlement and resolver choice. Settle and test later same-turn breaks and secondary targets in MD-016R. [Definitions](../../../../MythicDuel.Core/Cards/CardCatalog.cs#L29) · [Resolution](../../../../MythicDuel.Core/Game/GameEngine.cs#L1088) · [Target ordering](../../../../MythicDuel.Core/Game/GameEngine.cs#L1950) |
| Mirror and Seat swaps | The factory separates deck Faction from Seat. Some effect guards still branch by legacy ID, for example Moonlit Roots in the end step. MD-015 should exercise that Shrine on Seat2 and both Seats in a mirror. MD-016 owns full mirror qualification. [Factory](../../../../MythicDuel.Core/Game/GameFactory.cs#L23) · [Moonlit Roots](../../../../MythicDuel.Core/Game/GameEngine.cs#L671) |
