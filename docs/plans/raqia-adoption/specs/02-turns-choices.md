# SP-02 — Turns, explicit choices and resolution continuation

Status: specification plan. Owners: MD-001, MD-004, MD-005 and MD-014.

## Time and execution

Raqia's fixed execution stages are runtime scheduling, not MythicDuel's initiative
phases or card-game windows. Keep the game's Ready → Resource → Draw → Main1 →
Combat → Main2 → End position and its four-player-turn initiative phase in
domain state. Do not rebuild the runtime composition when the active player or
game window changes.

One step admits/resolves due requests and advances bounded automatic domain work
until the next stable input boundary or completion. Define the actual work bound
and behavior on exhaustion. Waiting with no relevant command cannot repeat
start-of-turn effects, draw more cards, spend RNG or advance the player's turn.
Rendering frame count and elapsed animation time are never rules inputs.

Automatic work may use direct internal calls within one operation. Pause only at
a valid published boundary with a complete continuation, not in the middle of
unpublished mutations. Multiple operations in a step are not collectively a
rollback transaction; design each publication as a valid state.

## Minimum state machine

| State/window | Decision actor | Typical accepted requests | Continues to |
| --- | --- | --- | --- |
| Initialization/start-turn | None | Host execution only | Main1 after one-time setup/ready/resource/draw |
| Main1 | Active seat | Play, prepare, attach, evolve, supported awaken, advance | More Main1 or Combat |
| Combat, no outstanding attack | Active seat | DeclareAttack, finish combat | Pending defense, next attack or Main2 |
| Pending defense | Defending seat | ChooseBlock, PassBlock | Resolve the stored attack |
| Main2 | Active seat | Play, prepare, attach, evolve, supported awaken, advance | More Main2 or End |
| Retain | Active seat | Retain one card or choose none | End cleanup then next personal turn |
| Effect-specific choice | Declared choice actor | Choose from the current decision's candidates | Stored effect continuation |
| Terminal | None | Read/save/close | No further gameplay |

MD-001F identifies the fixture windows, MD-003C names their public decision
forms, and MD-004 runs the windows on the actual session. MD-001 records awakening and
effect-choice windows before their respective full-deck mechanics enter
implementation. The selected ruleset adds no general live Reaction/priority stack.

## Decision envelope

Use a typed serializable pending decision with:

- Stable decision ID and local version/token.
- Kind, required actor and public source context.
- Required parameters/cardinality and permitted option identifiers.
- Pending attack/effect reference and explicit resume location.
- All future-affecting partial values, including already spent costs/budgets,
  selected targets and once-only trigger state.

Derive permitted options from the current published state and information policy.
Do not expose other actors' secret candidates through a shared envelope. Do not
persist delegates, Godot objects, live enumerators, blocked threads or an implicit
call stack. Derived caches may be rebuilt only if that preserves later choices.

A response names the decision and version. The authority validates actor,
currentness, option membership, count and conditions against current state.
An old answer cannot apply to the next decision. A duplicate command ID returns
the runtime receipt; a different command attempting an already answered decision
is rejected without another state change. Optional decline and cancellation are
explicit legal choices only where the rule permits them.

Separate local UI selection from submitted commitments. A player can inspect or
change an unsubmitted target locally. A committed attack/card payment follows
the domain's resolution rule and is not undone by closing a panel.

## Attack and effect ordering

MD-005P takes the actual MD-003 fixture position and the MD-001F oracle to
resolve one attack on prepared inputs while MD-004 implements turns. MD-005
joins the two in the authoritative turn flow and checks real suspension and reply. MD-012 through MD-016
extend the timing table from the affected MD-001 rows as each mechanic arrives.
The combined table must identify the following boundaries.

1. Validation, target commitment and the exact point for exhaustion/assault spending.
2. Attack-declaration effects, and what happens if they remove the attacker,
   target or final Shrine before a defense choice.
3. Block eligibility/choice and on-block triggers, including Pack effects.
4. Current attack modifiers and Wounded calculation for both combatants.
5. Damage prevention/replacement, mutual combat damage, Pierce overflow and
   distinct additional triggered damage.
6. Death/Disperse/attachment cleanup, their secondary effects and deed updates.
7. Timing and beneficiary of any delayed award after a marked Being dies, subject
   to the Ritual of Red Moon ruling in [SP-04](04-content-rules.md#required-controlled-positions).
8. Evolution responses, including an evolved card removed by a Prepared Tactic.
9. Once-per-turn/combat counters, remaining attacks and victory detection.

Effects that replace or prevent impending damage execute within the relevant
resolution, not as an unrelated future notification. Raqia facts record committed
outcomes; their recording alone does not implement the game's trigger ordering.

Store an ordered continuation if a required effect choice interrupts this path.
Any already committed costs/damage/facts remain represented explicitly and cannot
repeat after continuation or restore. Use deterministic stable tie-break rules
for simultaneous triggers; controller choice exists only where the game grants it.

## Fixture scope

For M1, use labeled fixture definitions with basic units, blocking and objectives;
the small fixture may omit advanced effects. Preserve the same command/decision
shape so later rules extend the model. MD-010 completes real resource/initiative/
budget semantics; MD-012–MD-015 complete triggered interactions. Do not silently
strip passives from a real card while displaying its original identity/text.

## Required cases

- Main windows permit the selected play/advance choices; wrong-window requests reject.
- The first eight seats follow the selected initiative order, including the
  phase-boundary consecutive turns, once full cadence is enabled.
- A Shrine attack waits for the defender; a direct unit attack needs no unrelated blocker.
- A reply from the attacker, an obsolete decision or a removed option rejects.
- A resolved attack changes the next candidate list; no whole-combat preselection is required.
- Retain allows zero or one; two selections reject without discarding anything.
- Two eligible effects have a reproducible order with one-shot counters.
- MD-007 captures a pending block and the idle boundary after its external answer
  has been admitted and before resolution. The two disk restores charge the
  attack once and resolve it once. [Fixture disk continuation](06-verification-saves.md#fixture-disk-continuation)
- MD-018 extends disk continuation to replacement/target choices and any selected
  delayed Rite award. MD-021 joins representative advanced splits and policy state.
- Waiting/rendering produces no autonomous gameplay changes or hidden RNG consumption.
