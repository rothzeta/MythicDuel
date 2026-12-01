# MD-001F fixture oracle

Plan-bearing worktree base `ac83a8f82fca10100f3d35de5461b8c5f5c05d64`.
POC reference `69407109647d415650f42c0be775a77dbea389e4`. The tables below are
hand-derived fixture expectations written before inspecting any generated fixture
candidates or implementation outcomes. The [baseline] identifies the reference.
[SP-04] assigns these rows to MD-001F. Scenario labels stand for stable typed
identities in the public contract. MD-003C owns the actual declarations and
MD-004 owns the playable fixture package.

## Fixture rules and stable boundaries

| Rule | Selected fixture behavior and expected observation | Basis and disposition |
| --- | --- | --- |
| Seat and setup | Seat1 opens. Each seat owns three separately addressed 10-Vitality Shrines, a small legal deck and its own zones. The default workload uses the same deck for both seats. Faction and deck selection are content metadata. Changing or mirroring them leaves actor, owner, initiative and winner keyed by seat. | [Win condition], [POC factory], [POC defaults], [MD-004], [fixture workload]. The POC uses legacy Red/Iron player IDs for the two seats. Fixture Shrines and cards have dedicated identities and simple effects. |
| Turn and initiative | Ready → Resource → Draw → Main1 → Combat → Main2 → End. The first eight active seats are 1, 2, 1, 2, 2, 1, 2, 1. Turn 5 is Seat2's third personal turn and gets its own Ready, refresh and draw. Only the acting seat readies on its Ready. | [Turn and draw rules], [initiative rules], [POC turn], [POC initiative], [initiative regression], [SP-02]. The oracle uses the four-player-turn default. Experimental initiative variants stay with MD-001/MD-010. |
| Resources and play | On personal turn N, set maximum and available Offerings to min(N, 8). Refresh replaces the unspent balance. Ordinary fixture Beings pay their declared Offering cost and zero Memory, consume one Presence each against a cap of five, and enter exhausted. The active seat plays an affordable card from its hand in Main1 or Main2. Spend once and move that exact instance onto the public Battlefield. Wrong actor, zone, window, Presence or shortfall rejects without payment or movement. Memory has no fixture sources or spending. | [Offering rules], [Presence rules], [POC turn], [POC play], [POC payment], [POC Presence], [Offering regressions], [Presence regression], [printed Being examples], [catalog Being examples], [SP-02]. Basic Being play retains the cap and resource semantics. Memory effects and nonbasic entries belong to later stories. |
| Draw and Retain | Deal up to five each at setup, top the active hand up to five during Draw, and stop short if both Deck and Discard are empty. When a draw needs a card and Deck is empty, shuffle Discard with the declared seeded generator and keep drawing. Forgotten never returns. Main2 advance opens an active-seat Retain decision, with one option per current hand instance plus retain none. With an empty hand the only option is retain none. Commit one answer, discard the other hand cards, clear surviving unit damage on both sides, then advance to the scheduled seat's next Main1 through Ready/Resource/Draw. Shrine damage persists. | [Turn and draw rules], [POC setup], [POC turn], [POC draw/reshuffle], [POC End], [zero-retain regression], [SP-02], [MD-004]. Use a fixture decision even for the empty hand and publish Retain before End cleanup. The POC skips empty-hand retain and clears damage before its bot callback. Seeded shuffle uses the selected runtime generator. |
| Stable input boundaries | Main1, Combat with no stored attack, Main2 and Retain belong to the active seat. A Shrine attack with a blocker option opens Pending defense for the other seat while the active seat stays the same. Automatic work runs through to the next published decision or the terminal result. An idle step, refresh or render grants no resource, causes no draw, spends no RNG and repeats no gameplay fact. A legal advance closes only its current input window and then runs the prescribed automatic work. Two selected retain cards, foreign hand instances and obsolete or wrong-seat replies reject without cleanup. | [SP-02], [SP-03], [MD-004], [MD-005]. Explicit decisions and resumable steps replace the POC's synchronous bot calls and whole-turn script. |
| Budget and attack declaration | Start Combat with two Standard Assault slots and zero Pack slots. A ready, unattached Being controlled by the active seat and on the Battlefield since before this turn can attack. Declare one attacker/target pair. Validate first, then exhaust that attacker and spend one of that seat's slots in the declaration, including before publishing Pending defense. Every declaration costs 0 Offerings and 0 Memory. A reply costs neither seat an additional slot or resource. Recompute choices from the new position after each resolution. | [Combat and targeting rules], [POC combat entry and declaration], [POC Assault budget], [POC legal attack targets], [SP-02]. Pack, Ambush and other advanced modifiers are outside this fixture. |
| Targets and blocking | Target an opposing Battlefield unit or an unbroken opposing Shrine by exact ID. A friendly, broken, off-Battlefield or missing target is illegal. A direct unit target counterattacks even if exhausted and gets no additional blocker. For a Shrine, eligible blockers are ready defending Beings on the Battlefield. The defending seat may pick exactly one or pass. With zero eligible blockers, resolve unblocked in the declaration and continue. Blocking neither exhausts the blocker nor spends Assault. A surviving ready Being may block again. | [Combat and targeting rules], [POC legal attack targets], [POC block callback], [POC damage resolution], [MD-005]. The fixture has no Guard, tokens, Spirits or attachments. The POC allows ready Tokens as blockers and has an optional single-block rule, which is outside the fixture. |
| Damage, break and result | Compute both combatants' Attack from the position before damage. Apply their mutual damage, then move lethal Beings to their respective Discard piles. A basic block absorbs the whole attack on the declared Shrine and deals zero to the Shrine. An unblocked attack adds its full Attack to that Shrine's damage. At damage ≥ Vitality the Shrine breaks once and stays on the board. Its displayed remaining Vitality reaches zero. The first two breaks allow play to continue. The third opposing break publishes the attacking seat's win and losing seat in the same resolution, ending gameplay with no subsequent attack/window/End cleanup, draw or retain. Read/save/close remain available through the appropriate boundary. | [Damage rules], [zone rules], [Win condition], [POC damage resolution], [POC Shrine damage], [POC Shrine state], [POC winner], [POC terminal result], [non-Pierce regression], [SP-02], [MD-005]. Fixture unit damage is temporary without persistent Wounded or other modifiers. The POC can still reach end-turn cleanup after winning within combat. The fixture stops at the win. |

Ready, Resource and Draw have no actor input. After each legal Main1 or Main2
play, stop in that same window. After resolving a nonterminal attack, return to
the active seat's Combat decision with current candidates, including finish Combat.
After a reply, the old token is consumed once. Duplicate command keys return the
stored receipt. A fresh command with a consumed token rejects. A technical work
limit has no winner and is a separate classification from a normal third-Shrine
finish. The 80-turn POC adjudication is outside this fixture. [SP-02], [SP-03],
[fixture workload], [POC timeout].

## Actor observations

| Audience | Expected visible information and choices |
| --- | --- |
| Both seats | Seat and turn/window, active seat, required actor, public Battlefield identities, stats/readiness/damage, Shrine state and IDs, resources, public results and public effects of a resolved attack or play. A declared attack identifies the same public attacker and Shrine for both seats. The fixture setup/deck selection, hand/deck counts and Discard identities are public. |
| Decision actor | Own hand identities and play/retain options when applicable, local revision, current decision token, exact candidate combinations with payable costs, own local command IDs and filtered queued/committed/rejected replies. During Pending defense Seat2 gets the block/pass actions and Seat1 has no gameplay candidates. During Retain the opponent sees the public window and required actor, with no retain options or private retained-card feedback. |
| Trusted host | Hidden opponent hand and draw identities, exact future deck order even for own deck, RNG input/state, raw receipts, global admission sequence/world revision, completed-step clock and unfiltered facts are outside actor refresh, submit and poll. Polling an unavailable key cannot disclose the other seat. |

Apply [SP-03]'s information matrix and paired-history rule. The fixture makes
public the deck selection/composition and Discard identities, using the
[POC projection] as evidence for those rights. The plan's paired-history check
supports public counts. Derive public identity from visible zone membership.
Although POC draw and retain events include card names, public fixture feedback
must omit those private identities and omit the POC seed. A discard or play
reveals the instance only when it enters the public zone. There is no enabled
fixture effect that puts a card into Forgotten. Full-deck Forgotten and Prepared
projection close with MD-001/MD-006 and MD-014. [POC draw/reshuffle], [POC End],
[POC projection], [hidden Prepared regression], [SP-03].

For MD-004's play check, use a basic Being with a declared cost of one Offering
and zero Memory, like the Young Hunter price. From two Offerings and four used
Presence, its valid play leaves one Offering and five used Presence. Try the
same play with no Offerings, with five Presence already used and from Combat.
Each refusal leaves the card in hand and both values unchanged. [POC play],
[POC payment], [POC Presence], [printed Being examples], [MD-004].

For MD-003C's Retain example, use Seat1 with exactly `H1` and `H2` in hand
at End. Its exact choices are retain `H1`, retain `H2`, and retain none, all free.
Each choice keeps exactly the selected instance (or none) and places the other
instance(s) in Discard. For MD-004's draw check, use a one-card retained hand,
an empty Deck and at least four distinct cards in Discard. The seat finishes
Draw with five, including the retained instance and four distinct reshuffled
cards. A Forgotten sentinel, if included in a controlled state, stays there.
For MD-006's paired histories, use different private draws with equal counts
and identical public board, resources and Discard. Compare the whole permitted
actor response after extra private admission and idle work, then publicly play
the differing card and observe a different revealed identity. [SP-02], [SP-03],
[POC draw/reshuffle], [POC End], [MD-004], [MD-006].

## Prepared defense

Prepare one copy per action at the same starting position in Seat1 Combat (e.g.
turn 6). All five units are simple fixture Beings, have zero damage, no
modifiers, and entered before the current turn. The letter labels designate
instances. In particular, C stays on the Battlefield in every Shrine branch.

| ID | Seat | Attack / Vitality | Readiness |
| --- | --- | --- | --- |
| X | Seat1 | 3 / 2 | Ready |
| Y | Seat1 | 2 / 1 | Ready |
| A | Seat2 | 1 / 4 | Ready |
| B | Seat2 | 2 / 3 | Ready |
| C | Seat2 | 2 / 1 | Exhausted |

Both seats have three 10-Vitality Shrines. Seat1's are undamaged. Seat2's
`S2-1` has 4 damage and `S2-2` and `S2-3` have zero. Seat1 has two Standard
Assault slots and two available Offerings. Seat2 has one available Offering.
Both have zero Memory. Stats are controlled fixture values for distinct
outcomes. X, Y/C and B use base stat pairs that appear on River Hunter,
Young Hunter and Black-Tooth Smith respectively. A's 1/4 is authored.
No real card definition, printed effect, keyword or Shrine passive is carried
into the position. [Printed Being examples], [printed Smith], [catalog Being examples],
[catalog Smith], [catalog Shrines], [SP-02].

Before declaration, for each of X and Y the exact legal attack targets are
`{A, B, C, S2-1, S2-2, S2-3}`. Finish Combat is also legal. Commit
`DeclareAttack(X, S2-1)`. X exhausts and Seat1's budget becomes **2 → 1**.
All damage remains at the prepared values. Store X, `S2-1`, Seat2 as reply
actor, the live token `D`, the spent slot and the continuation to resolution.
Seat2 can reply with exactly **block A**, **block B**, or **pass** for `D`.
The declared Shrine remains fixed and is context in each choice. Only block
adds a selected unit ID. [POC legal attack targets], [POC combat entry and declaration],
[POC block callback], [SP-02], [SP-03], [MD-005].

| Reply for D | Effective target and payment | Outcome at the next published boundary |
| --- | --- | --- |
| Block A | X hits A, A counters X. `S2-1` remains the declared Shrine. Reply pays 0 Offerings, 0 Memory, 0 Assault. Seat1 stays at one slot. | A takes 3 of 4 and stays ready. X takes 1 of 2 and remains exhausted. Shrine damage stays 4 (6 remaining). Consume D and return to Seat1 Combat. |
| Block B | X hits B, B counters X. `S2-1` remains the declared Shrine. Reply pays 0 Offerings, 0 Memory, 0 Assault. Seat1 stays at one slot. | B takes 3 of 3 and X takes 2 of 2. Move both to their own Discard, exactly once. Shrine damage stays 4 (6 remaining). Consume D and return to Seat1 Combat. |
| Pass | X hits `S2-1` for 3. No unit counters. Reply pays 0 Offerings, 0 Memory, 0 Assault. Seat1 stays at one slot. | Shrine damage becomes 7 (3 remaining) and is persistent. No unit damage or removals. X stays exhausted. Consume D and return to Seat1 Combat. |
| Forge Block C | C is exhausted and absent from the set. The actor can receive a safe rejection for its command key. Charge nothing for the reply. | Preserve D, its actor and all three options, X's exhaustion, the existing one-slot balance, the declared target, resources, damage, zones, turn/window, RNG and semantic IDs. Publish no public combat outcome or gameplay fact. A subsequent fresh legal reply to D still works. |

All branches preserve Seat1's two and Seat2's one available Offering, zero
Memory for both, and the damage to all other Shrines. After every accepted
nonterminal reply the exact attack pairs are Y against the surviving opposing
units (all three except B on Block B) and the three unbroken opposing Shrines.
Finish Combat remains legal. The acting seat cannot attack with X again.
A surviving A remains a legal block option on a subsequent Shrine attack
if conditions otherwise stay the same. Damage remains on surviving units through
the turn and clears at End. With zero slots, the next attack is absent and
a forged declaration is rejected without exhaustion, damage or resource change.
A wrong-seat, wrong-token or consumed-token reply obeys the same no-mutation
rule as the forged Block C. The POC looks up a bot's blocker ID and treats a
missing match as unblocked. The fixture uses SP-02 rejection and preserves the
pending attack. [Combat and targeting rules], [Damage rules], [POC block callback],
[POC damage resolution], [POC discard destination], [POC End],
[non-Pierce regression], [SP-02], [SP-03].

## Direct attack and break boundaries

Each row starts afresh from the prepared position, with only the changes stated.
All legal declarations cost one Assault and 0 Offerings/Memory. Pass adds
zero charges where a defending choice occurs. [Win condition], [Damage rules],
[POC combat entry and declaration], [POC damage resolution], [POC Shrine damage],
[POC Shrine state], [POC winner], [POC terminal result], [MD-005].

| Case | Expected result |
| --- | --- |
| Direct attack on C | Declare X against exhausted C. X exhausts and the budget becomes one. C deals 2 and takes 3. Both die and move to their respective Discard. A and B remain untouched, Shrine damage stays 4/0/0, and Seat1 resumes Combat. There is no defense token. |
| Shrine with no eligible blocker | Start with A and B also exhausted. X attacks `S2-1` and resolves immediately for 3. Damage is 7 (3 remaining), X is exhausted, the budget is one and Seat1 resumes Combat. No defense token or unit damage. |
| First break at threshold | Start with `S2-1` at 7 damage. X declares, Seat2 passes, and damage reaches 10 exactly. Publish one damage and one break outcome for `S2-1`. Resume Seat1 Combat. Y may attack `S2-2` or `S2-3`, or an opposing unit, and `S2-1` is now illegal. A forged attack on `S2-1` preserves the one remaining slot and Y's readiness. |
| Second break on excess damage | Start with `S2-1` at 8 damage and `S2-2` broken at 10. X declares against `S2-1`, Seat2 passes, and damage totals 11 (0 displayed remaining). The next Shrine target for Y is `S2-3` only. There is no game result. |
| Third Shrine, blocked | Start with `S2-1` at 7 damage and both other opposing Shrines broken at 10. X declares against `S2-1` and Seat2 blocks with A. The same mutual damage as Block A applies. `S2-1` stays at 7 damage. Seat1 resumes Combat without a winner. |
| Third Shrine, passed | Use the same terminal-edge start, then Seat2 passes. `S2-1` reaches 10 damage and breaks, and Seat1 wins by the third opposing Shrine break. There is one slot left from the declaration and no further gameplay candidates for either seat. Preserve the final board/resources on later play, declare, advance, retain and old defense attempts. |

## Deferred decisions and source limits

- MD-001/MD-010 own optional turn and resource variants and full Pack semantics.
  MD-001/MD-012 own Guard target entitlement, default versus experimental
  block restrictions, Wounded and Pierce/trigger ordering. Guard in RULES_V0
  requires targeting a Guard before Shrines if able. The POC filters all Shrine
  attacks when an enemy Guard exists and still offers other enemy units. There
  is no Guard in the fixture, so this cannot settle full target rights.
  [Guard rules], [POC legal attack targets], [single-block regression], [SP-04].
- MD-001/MD-011 and MD-013 own Disperse, Possession, attachments, Mythic/Forgotten
  destinations and evolution deeds/Recall. MD-001/MD-014 own Prepared capacity,
  persistence, replacement, reveal and choices. MD-015 owns Shrine/Ancestor
  passives and Smith's attachment options. MD-016 owns Milk and Ash's price and
  target rights. Fixture basic cards and Shrines exclude those effects.
  [SP-04], [full-rule stories].
- MD-001 and the maintainer own the 80-turn tie ruling before MD-016 and its
  reporting checks in MD-019. The POC's tie awards the legacy Red/Seat1 win even
  when Seat1 selects Iron. MD-001 and the maintainer also own the Red Moon
  later-kill beneficiary/timing before MD-016R and MD-018's save case.
  Neither outcome enters the fixture. [POC factory], [POC timeout],
  [timeout regression], [SP-04], [full-rule stories], [delivery stories].
- The historical `Shrine_damage_is_persistent` and
  `Empty_deck_reshuffles_discard_and_excludes_forgotten_cards` tests prepare a
  position and run a different one. The retain/draw metrics smoke case checks
  aggregate activity only. The oracle uses resolver and rules evidence for these
  invariants and leaves live proof to MD-004/MD-005. The non-Pierce regression
  checks the same prepared Shrine after its attack, establishing zero Shrine
  damage in that case. It does not establish either fixture blocker branch.
  [Weak persistence and draw tests], [non-Pierce regression].

[baseline]: ../../../../docs/plans/raqia-adoption/baseline.md
[SP-02]: ../../../../docs/plans/raqia-adoption/specs/02-turns-choices.md
[SP-03]: ../../../../docs/plans/raqia-adoption/specs/03-actions-views.md
[SP-04]: ../../../../docs/plans/raqia-adoption/specs/04-content-rules.md
[fixture workload]: ../../../../docs/plans/raqia-adoption/specs/06-verification-saves.md#fixture-batch
[MD-004]: ../../../../docs/plans/raqia-adoption/stories/01-first-playable.md#md-004--advance-a-minimal-duel-through-turns-and-choices
[MD-005]: ../../../../docs/plans/raqia-adoption/stories/01-first-playable.md#md-005--resolve-attacks-and-a-defending-choice
[MD-006]: ../../../../docs/plans/raqia-adoption/stories/01-first-playable.md#md-006--show-permitted-views-and-legal-candidates
[full-rule stories]: ../../../../docs/plans/raqia-adoption/stories/02-rules-content.md
[delivery stories]: ../../../../docs/plans/raqia-adoption/stories/03-delivery.md
[Win condition]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/docs/RULES_V0.md#L28-L40
[Offering rules]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/docs/RULES_V0.md#L42-L61
[Turn and draw rules]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/docs/RULES_V0.md#L77-L98
[zone rules]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/docs/RULES_V0.md#L104-L133
[initiative rules]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/docs/RULES_V0.md#L136-L147
[Combat and targeting rules]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/docs/RULES_V0.md#L155-L199
[Damage rules]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/docs/RULES_V0.md#L201-L207
[Presence rules]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/docs/RULES_V0.md#L233-L249
[Guard rules]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/docs/RULES_V0.md#L289-L299
[printed Being examples]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/docs/CARDS_V0.md#L50-L64
[printed Smith]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/docs/CARDS_V0.md#L249-L253
[catalog Being examples]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Cards/CardCatalog.cs#L11-L16
[catalog Smith]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Cards/CardCatalog.cs#L24-L27
[catalog Shrines]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Cards/CardCatalog.cs#L46-L56
[POC factory]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameFactory.cs#L13-L52
[POC defaults]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Models/GameState.cs#L14-L24
[POC Shrine state]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Models/ShrineModels.cs#L10-L18
[POC setup]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L39-L46
[POC turn]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L48-L121
[POC combat entry and declaration]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L179-L232
[POC damage resolution]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L260-L370
[POC block callback]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L373-L415
[POC Shrine damage]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L564-L655
[POC End]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L657-L746
[POC play]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L764-L789
[POC discard destination]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L1229-L1246
[POC legal attack targets]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L1560-L1607
[POC draw/reshuffle]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L1609-L1647
[POC payment]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L1649-L1670
[POC initiative]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L1752-L1829
[POC winner]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L1831-L1841
[POC timeout]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L1912-L1930
[POC terminal result]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L1932-L1943
[POC Assault budget]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L1966-L2002
[POC Presence]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L2004-L2033
[POC projection]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Core/Game/GameEngine.cs#L2158-L2237
[initiative regression]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Tests/RulesTests.cs#L35-L44
[Weak persistence and draw tests]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Tests/RulesTests.cs#L46-L85
[hidden Prepared regression]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Tests/RulesTests.cs#L87-L101
[zero-retain regression]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Tests/RulesTests.cs#L103-L126
[Offering regressions]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Tests/RulesTests.cs#L206-L265
[Presence regression]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Tests/RulesTests.cs#L380-L400
[non-Pierce regression]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Tests/RulesTests.cs#L706-L728
[single-block regression]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Tests/RulesTests.cs#L1103-L1146
[timeout regression]: https://github.com/rothzeta/MythicDuel/blob/69407109647d415650f42c0be775a77dbea389e4/MythicDuel.Tests/RulesTests.cs#L1478-L1495
