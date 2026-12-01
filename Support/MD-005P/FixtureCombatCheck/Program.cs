using System.Collections.Immutable;
using System.Text;
using MythicDuel.Engine.FixtureCombat.Calculation;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Ids;
using MythicDuel.Engine.Session;
using static MythicDuel.Engine.FixtureCombat.Calculation.FixtureCombatFact;
using static MythicDuel.Engine.FixtureContracts.FixtureSeat;

// MD-001F's named Being instances and three opposing Shrines.
var x = new FixtureInstanceId("S1-C0001");
var y = new FixtureInstanceId("S1-C0002");
var a = new FixtureInstanceId("S2-C0001");
var b = new FixtureInstanceId("S2-C0002");
var c = new FixtureInstanceId("S2-C0003");
var s1 = new FixtureShrineId("S2-1");
var s2 = new FixtureShrineId("S2-2");
var s3 = new FixtureShrineId("S2-3");
var charge = new FixtureCost(0, 0, 1);
var free = new FixtureCost(0, 0, 0);
var win = new FixtureWin(Seat1, Seat2);
var blockA = new FixtureAction.Block(a);
var blockB = new FixtureAction.Block(b);
var blockC = new FixtureAction.Block(c);
var pass = new FixtureAction.PassBlock();
var shrineAttack = new FixtureAction.DeclareAttack(x, new FixtureAttackTarget.Shrine(s1));
var beingAttack = new FixtureAction.DeclareAttack(x, new FixtureAttackTarget.Being(c));
var passDamage = new ShrineDamaged(s1, 3, 7);
FixtureAttackTarget[] allTargets = [new FixtureAttackTarget.Being(a), new FixtureAttackTarget.Being(b),
    new FixtureAttackTarget.Being(c), new FixtureAttackTarget.Shrine(s1), new FixtureAttackTarget.Shrine(s2),
    new FixtureAttackTarget.Shrine(s3)];

var setup = new FixtureSetup(
    [new(new("x"), "X", 3, 2, 0), new(new("y"), "Y", 2, 1, 0), new(new("a"), "A", 1, 4, 0),
        new(new("b"), "B", 2, 3, 0), new(new("c"), "C", 2, 1, 0)],
    new(new("test"), new("offense"), Definitions("x", "y", "x", "y", "x", "y")),
    new(new("test"), new("defense"), Definitions("a", "b", "c", "a", "b", "c")));
var owner = new DuelOwner(setup);

var original = Prepare();
CheckAttacks(original, [x, y], allTargets);
Require(FixtureCombat.Candidates(original, Seat2).IsEmpty, "No offense candidates for Seat2.");
var pendingA = DeclareShrine(original);
CheckBlocks(pendingA, a, b);
Require(FixtureCombat.Candidates(pendingA, Seat1).IsEmpty, "No defense candidates for Seat1.");
Console.WriteLine("Declaration: cost (0,0,1), X exhausted, Seat1 active, Seat2 d-13 has A/B/pass, budgets 1/1, no damage.");
var blockAExpected = Resume(pendingA, 14,
    pendingA.For(Seat1) with { Battlefield = [Being(pendingA, x) with { Damage = 1 }, Being(pendingA, y)] },
    pendingA.For(Seat2) with { Battlefield = [Being(pendingA, a) with { Damage = 3 }, Being(pendingA, b), Being(pendingA, c)] });
var afterA = Accept("Block A", pendingA, blockA, blockAExpected, free,
    new BeingDamaged(a, 3, 3), new BeingDamaged(x, 1, 1));
CheckAttacks(afterA, [y], allTargets);
Console.WriteLine("Block A: X damage 1/2 exhausted, A damage 3/4 ready, S2-1 damage 4, budgets 1/1, Combat d-14.");

var again = new FixtureAction.DeclareAttack(y, new FixtureAttackTarget.Shrine(s2));
var nextPendingExpected = afterA with
{
    Window = FixtureWindow.PendingDefense,
    Decision = new(Seat2, 15),
    PendingAttack = new(y, s2, Seat2, FixtureWindow.Combat),
    Seats = [afterA.For(Seat1) with
        { StandardAssaultsRemaining = 0, Battlefield = [Being(afterA, x), Being(afterA, y) with { IsReady = false }] },
        afterA.For(Seat2)],
};
var nextPending = Accept("Y declares against S2-2", afterA, again, nextPendingExpected, charge,
    new AttackDeclared(Seat1, y, again.Target));
CheckBlocks(nextPending, a, b);
var reuseExpected = Resume(nextPending, 16,
    nextPending.For(Seat1) with
    {
        Battlefield = [Being(nextPending, x)],
        Discard = nextPending.For(Seat1).Discard.Add(Being(nextPending, y).Card)
    },
    nextPending.For(Seat2) with
    {
        Battlefield = [Being(nextPending, b), Being(nextPending, c)],
        Discard = nextPending.For(Seat2).Discard.Add(Being(nextPending, a).Card)
    });
var afterReuse = Accept("Block A again", nextPending, blockA, reuseExpected, free,
    new BeingDamaged(a, 2, 5), new BeingDamaged(y, 1, 1), new BeingDiscarded(a, Seat2), new BeingDiscarded(y, Seat1));
CheckAttacks(afterReuse, [], allTargets);
Console.WriteLine("Block A again: damage accumulates to 5 on A and 1 on Y, both discarded, S2-2 damage 0, budgets 0/1.");

var pendingB = DeclareShrine(Prepare());
var afterB = Accept("Block B", pendingB, blockB, MutualLethal(pendingB, b, a, c, 14), free,
    new BeingDamaged(b, 3, 3), new BeingDamaged(x, 2, 2), new BeingDiscarded(b, Seat2), new BeingDiscarded(x, Seat1));
CheckAttacks(afterB, [y], [allTargets[0], allTargets[2], .. allTargets[3..]]);
Console.WriteLine("Block B: B takes 3/3 and X takes 2/2, each exact instance goes to its owner's Discard, S2-1 damage 4.");

var pendingPass = DeclareShrine(Prepare());
var afterPass = Accept("Pass", pendingPass, pass, HitShrine(pendingPass, 7), free, passDamage);
CheckAttacks(afterPass, [y], allTargets);
Console.WriteLine("Pass: S2-1 damage 4 -> 7, units undamaged, budgets 1/1, Combat d-14.");

var forged = DeclareShrine(Prepare());
Reject("Forged exhausted Block C", forged, Seat2, new("d-13"), blockC, FixtureCombatRejection.IllegalChoice);
Reject("Wrong-seat reply", forged, Seat1, new("d-13"), pass, FixtureCombatRejection.WrongActor);
Reject("Wrong-token reply", forged, Seat2, new("d-12"), pass, FixtureCombatRejection.StaleDecision);
CheckBlocks(forged, a, b);
var afterForged = Accept("Pass after rejected replies", forged, pass, HitShrine(forged, 7), free, passDamage);
Reject("Replay by previous defender", afterForged, Seat2, new("d-13"), pass, FixtureCombatRejection.WrongActor);
Reject("Consumed defense token", afterForged, Seat1, new("d-13"), pass, FixtureCombatRejection.StaleDecision);
Reject("Block with no pending attack", afterForged, Seat1, new("d-14"), blockA, FixtureCombatRejection.IllegalChoice);
Accept("Reuse original after Block A and A reuse", original, shrineAttack, pendingA, charge,
    new AttackDeclared(Seat1, x, shrineAttack.Target));
Console.WriteLine("Invalid replies: IllegalChoice, WrongActor, StaleDecision; no position, payment or facts; pending input and original remain usable.");

var direct = Prepare();
var directExpected = MutualLethal(direct, c, a, b, 13);
directExpected = directExpected with { Seats = [directExpected.For(Seat1) with { StandardAssaultsRemaining = 1 }, directExpected.For(Seat2)] };
var afterDirect = Accept("Direct attack on exhausted C", direct, beingAttack, directExpected, charge,
    new AttackDeclared(Seat1, x, beingAttack.Target), new BeingDamaged(c, 3, 3), new BeingDamaged(x, 2, 2),
    new BeingDiscarded(c, Seat2), new BeingDiscarded(x, Seat1));
CheckAttacks(afterDirect, [y], [.. allTargets[..2], .. allTargets[3..]]);
Console.WriteLine("Direct C: C counters for 2 and takes 3, X and C discarded, S2-1 damage 4, Combat d-13 without defense.");

var noBlockers = Prepare(blockersReady: false);
var chargedNoBlockers = ExpectedCharge(noBlockers);
var unblocked = Accept("Shrine with no blockers", noBlockers, shrineAttack, HitShrine(chargedNoBlockers, 7, 13), charge,
    new AttackDeclared(Seat1, x, shrineAttack.Target), passDamage);
CheckAttacks(unblocked, [y], allTargets);
Console.WriteLine("No blockers: declaration and damage in one outcome, S2-1 damage 7, X exhausted, Combat d-13 without defense.");

var first = DeclareShrine(Prepare(shrineDamage: 7));
var firstBreak = Accept("First Shrine break", first, pass, HitShrine(first, 10), free,
    new ShrineDamaged(s1, 3, 10), new ShrineBroken(s1));
CheckAttacks(firstBreak, [y], [.. allTargets[..3], .. allTargets[4..]]);
Reject("Broken Shrine target", firstBreak, Seat1, new("d-14"), new FixtureAction.DeclareAttack(y, shrineAttack.Target),
    FixtureCombatRejection.IllegalChoice);
Console.WriteLine("First break: S2-1 damage 10, one break fact, no win, Y can attack S2-2/S2-3 and cannot target S2-1.");

var second = DeclareShrine(Prepare(shrineDamage: 8, otherShrineDamage: 10));
var secondBreak = Accept("Second Shrine break with overkill", second, pass, HitShrine(second, 11), free,
    new ShrineDamaged(s1, 3, 11), new ShrineBroken(s1));
CheckAttacks(secondBreak, [y], [.. allTargets[..3], allTargets[5]]);
Console.WriteLine("Second break: S2-1 damage 11 (0 displayed remaining), one break fact, no win, S2-3 is the only Shrine target.");

var thirdBlock = DeclareShrine(Prepare(shrineDamage: 7, otherShrineDamage: 10, lastShrineDamage: 10));
var thirdBlockExpected = blockAExpected with
{
    Seats = [blockAExpected.For(Seat1), blockAExpected.For(Seat2) with { Shrines = thirdBlock.For(Seat2).Shrines }],
};
Accept("Third Shrine blocked", thirdBlock, blockA, thirdBlockExpected, free,
    new BeingDamaged(a, 3, 3), new BeingDamaged(x, 1, 1));
var thirdPass = DeclareShrine(Prepare(shrineDamage: 7, otherShrineDamage: 10, lastShrineDamage: 10));
var terminalExpected = HitShrine(thirdPass, 10) with { Window = FixtureWindow.Terminal, Decision = null, Result = win };
var terminal = Accept("Third Shrine passed", thirdPass, pass, terminalExpected, free,
    new ShrineDamaged(s1, 3, 10), new ShrineBroken(s1), new DuelWon(win));
Require(FixtureCombat.Candidates(terminal, Seat1).IsEmpty && FixtureCombat.Candidates(terminal, Seat2).IsEmpty,
    "No candidates for either seat at Terminal.");
foreach (var action in new FixtureAction[] { shrineAttack, blockA, pass, new FixtureAction.Play(x), new FixtureAction.Advance(),
    new FixtureAction.RetainOne(x), new FixtureAction.RetainNone() })
{
    Reject("Terminal Seat1 action", terminal, Seat1, new("d-13"), action, FixtureCombatRejection.Terminal);
    Reject("Terminal Seat2 action", terminal, Seat2, new("d-13"), action, FixtureCombatRejection.Terminal);
}
Console.WriteLine("Third Shrine: Block A keeps damage 7 and Combat; Pass reaches 10, breaks, wins Seat1/Seat2, and all later actions reject.");

var controls = Prepare();
Reject("Friendly Being target", controls, Seat1, new("d-12"), new FixtureAction.DeclareAttack(x, new FixtureAttackTarget.Being(y)),
    FixtureCombatRejection.IllegalChoice);
Reject("Friendly Shrine target", controls, Seat1, new("d-12"),
    new FixtureAction.DeclareAttack(x, new FixtureAttackTarget.Shrine(new("S1-1"))), FixtureCombatRejection.IllegalChoice);
Reject("Missing Shrine target", controls, Seat1, new("d-12"),
    new FixtureAction.DeclareAttack(x, new FixtureAttackTarget.Shrine(new("S2-9"))), FixtureCombatRejection.IllegalChoice);
Reject("Off-Battlefield Being target", controls, Seat1, new("d-12"),
    new FixtureAction.DeclareAttack(x, new FixtureAttackTarget.Being(new("S2-C0004"))), FixtureCombatRejection.IllegalChoice);
Reject("Opposing Being as attacker", controls, Seat1, new("d-12"), new FixtureAction.DeclareAttack(a, shrineAttack.Target),
    FixtureCombatRejection.IllegalChoice);
Reject("Exhausted attacker", afterPass, Seat1, new("d-14"), shrineAttack, FixtureCombatRejection.IllegalChoice);
var justEntered = controls with
{
    Seats = [controls.For(Seat1) with
    { Battlefield = [Being(controls, x) with { EnteredOnTurn = 6 }, Being(controls, y)] }, controls.For(Seat2)]
};
Reject("Attacker entered on current turn", justEntered, Seat1, new("d-12"), shrineAttack, FixtureCombatRejection.IllegalChoice);
var spent = Prepare(assaults: 0);
CheckAttacks(spent, [], allTargets);
Reject("Spent budget", spent, Seat1, new("d-12"), shrineAttack, FixtureCombatRejection.NoAssaultsRemaining);
Console.WriteLine("Declaration controls: wrong, missing, off-Battlefield and broken targets, opposing/exhausted/new attackers and spent budget preserve the input.");

// At seed 123, Seat1 plays X and Y on turn 1. Seat2 plays A, B and C on turn 4.
// On turn 5, C spends the first Assault against S1-1 and Seat1 passes.
var seat2Opening = setup.CreatePosition();
var openingSeat1 = seat2Opening.For(Seat1);
var openingSeat2 = seat2Opening.For(Seat2);
var firstShrine = openingSeat1.Shrines[0];
var reversed = seat2Opening with
{
    Turn = 5,
    ActiveSeat = Seat2,
    Window = FixtureWindow.Combat,
    Decision = new(Seat2, 25),
    LastPlay = new(5, Seat2, c, openingSeat2.Hand[2].Definition),
    LastCombat = [new ShrineDamaged(firstShrine.Id, 2, 2)],
    Seats =
    [
        openingSeat1 with
        {
            PersonalTurn = 2, Offerings = 2, MaximumOfferings = 2, StandardAssaultsRemaining = 2,
            Deck = [],
            Hand = [openingSeat1.Hand[2]],
            Battlefield = [new(openingSeat1.Hand[0], 1, 0, true), new(openingSeat1.Hand[1], 1, 0, true)],
            Discard = [openingSeat1.Deck[0], openingSeat1.Hand[3], openingSeat1.Hand[4]],
            Shrines = openingSeat1.Shrines.SetItem(0, firstShrine with { Damage = 2 }),
        },
        openingSeat2 with
        {
            PersonalTurn = 3, Offerings = 3, MaximumOfferings = 3, StandardAssaultsRemaining = 1,
            Deck = [],
            Hand = [openingSeat2.Deck[0], openingSeat2.Hand[3], openingSeat2.Hand[4]],
            Battlefield =
            [
                new(openingSeat2.Hand[0], 4, 0, true),
                new(openingSeat2.Hand[1], 4, 0, true),
                new(openingSeat2.Hand[2], 4, 0, false),
            ],
        },
    ],
};
FixtureSeat[] openingInitiative = [Seat1, Seat2, Seat1, Seat2, Seat2];
Require(reversed.Turn == openingInitiative.Length && reversed.ActiveSeat == openingInitiative[^1] &&
    reversed.Window == FixtureWindow.Combat && reversed.Decision?.Actor == Seat2 && reversed.PendingAttack is null,
    "Seat2 setup: Seat2 must own the turn 5 Combat decision.");
foreach (var side in reversed.Seats)
{
    var lastReady = Array.LastIndexOf(openingInitiative, side.Seat) + 1;
    Require(side.PersonalTurn == openingInitiative.Count(seat => seat == side.Seat) &&
        side.MaximumOfferings == side.PersonalTurn,
        $"Seat2 setup: {side.Seat} must have the personal turn and Offering maximum for turn 5.");
    foreach (var being in side.Battlefield)
    {
        Require(being.Card.Owner == side.Seat && being.EnteredOnTurn >= 1 && being.EnteredOnTurn <= lastReady &&
            openingInitiative[being.EnteredOnTurn - 1] == side.Seat,
            $"Seat2 setup: {being.Card.Id.Value} entered on turn {being.EnteredOnTurn}, outside {side.Seat}'s turns.");
        var isReady = being.EnteredOnTurn < lastReady && being.Card.Id != c;
        Require(being.IsReady == isReady,
            $"Seat2 setup: {being.Card.Id.Value} readiness disagrees with Ready on turn {lastReady} and C's Assault.");
    }
}
Require(reversed.For(Seat2).StandardAssaultsRemaining == 1 && Being(reversed, c).EnteredOnTurn < reversed.Turn,
    "Seat2 setup: C can spend the first Assault, leaving one Assault for A.");
Require(Being(reversed, a).IsReady && Being(reversed, x).IsReady,
    "Seat2 setup: A must be ready to attack and X ready before it is targeted.");
var seat2Attack = new FixtureAction.DeclareAttack(a, new FixtureAttackTarget.Being(x));
var seat2Expected = reversed with
{
    Decision = new(Seat2, 26),
    Seats =
    [
        reversed.For(Seat1) with { Battlefield = [Being(reversed, x) with { Damage = 1 }, Being(reversed, y)] },
        reversed.For(Seat2) with
        {
            StandardAssaultsRemaining = 0,
            Battlefield = [Being(reversed, a) with { Damage = 3, IsReady = false }, Being(reversed, b), Being(reversed, c)],
        },
    ],
};
Accept("Seat2 declares direct attack", reversed, seat2Attack, seat2Expected, charge,
    new AttackDeclared(Seat2, a, seat2Attack.Target), new BeingDamaged(x, 1, 1), new BeingDamaged(a, 3, 3));
Console.WriteLine("Seat2 declaration: Seat2 budget 1 -> 0, A exhausts with damage 3, X stays ready with damage 1.");
Console.WriteLine("Fixture combat oracle checks passed.");

static ImmutableArray<CardDefinitionId> Definitions(params string[] values) => [.. values.Select(value => new CardDefinitionId(value))];

DuelPosition Prepare(int shrineDamage = 4, int otherShrineDamage = 0, int lastShrineDamage = 0,
    bool blockersReady = true, int assaults = 2)
{
    var dealt = setup.CreatePosition();
    var offense = dealt.For(Seat1);
    var defense = dealt.For(Seat2);
    return dealt with
    {
        Turn = 6,
        Window = FixtureWindow.Combat,
        Decision = new(Seat1, 12),
        Seats =
        [
            offense with
            {
                PersonalTurn = 3, Offerings = 2, MaximumOfferings = 3, StandardAssaultsRemaining = assaults,
                Hand = [offense.Hand[2]], Battlefield = [new(offense.Hand[0], 4, 0, true), new(offense.Hand[1], 4, 0, true)],
                Discard = [offense.Hand[3]], Forgotten = [offense.Hand[4]],
            },
            defense with
            {
                PersonalTurn = 3, Offerings = 1, MaximumOfferings = 3, StandardAssaultsRemaining = 1,
                Hand = [defense.Hand[3]],
                Battlefield = [new(defense.Hand[0], 5, 0, blockersReady), new(defense.Hand[1], 5, 0, blockersReady),
                    new(defense.Hand[2], 5, 0, false)],
                Discard = [defense.Hand[4]],
                Shrines = [new(s1, shrineDamage), new(s2, otherShrineDamage), new(s3, lastShrineDamage)],
            },
        ],
    };
}

DuelPosition DeclareShrine(DuelPosition position)
{
    var expected = ExpectedCharge(position) with
    {
        Window = FixtureWindow.PendingDefense,
        Decision = new(Seat2, 13),
        PendingAttack = new(x, s1, Seat2, FixtureWindow.Combat),
    };
    return Accept("Declare X against S2-1", position, shrineAttack, expected, charge,
        new AttackDeclared(Seat1, x, shrineAttack.Target));
}

DuelPosition ExpectedCharge(DuelPosition position) => position with
{
    Seats = [position.For(Seat1) with { StandardAssaultsRemaining = 1,
        Battlefield = [Being(position, x) with { IsReady = false }, Being(position, y)] }, position.For(Seat2)],
};

DuelPosition MutualLethal(DuelPosition position, FixtureInstanceId dead, FixtureInstanceId firstSurvivor,
    FixtureInstanceId secondSurvivor, long version) => Resume(position, version,
        position.For(Seat1) with
        {
            Battlefield = [Being(position, y)],
            Discard = position.For(Seat1).Discard.Add(Being(position, x).Card)
        },
        position.For(Seat2) with
        {
            Battlefield = [Being(position, firstSurvivor), Being(position, secondSurvivor)],
            Discard = position.For(Seat2).Discard.Add(Being(position, dead).Card)
        });

DuelPosition HitShrine(DuelPosition position, int damage, long version = 14) => Resume(position, version,
    position.For(Seat1), position.For(Seat2) with
    {
        Shrines = [new(s1, damage), position.For(Seat2).Shrines[1], position.For(Seat2).Shrines[2]],
    });

static DuelPosition Resume(DuelPosition position, long version, DuelSeat offense, DuelSeat defense) => position with
{
    Window = FixtureWindow.Combat,
    Decision = new(Seat1, version),
    PendingAttack = null,
    Seats = [offense, defense],
};

static DuelBeing Being(DuelPosition position, FixtureInstanceId id) => position.Seats
    .SelectMany(seat => seat.Battlefield).Single(being => being.Card.Id == id);

void CheckBlocks(DuelPosition position, params FixtureInstanceId[] blockers)
{
    FixtureCandidate[] expected = [.. blockers.Select(id => new FixtureCandidate(new FixtureAction.Block(id), free)),
        new(pass, free)];
    Require(FixtureCombat.Candidates(position, Seat2).SequenceEqual(expected), "Exact block and pass candidates.");
}

void CheckAttacks(DuelPosition position, FixtureInstanceId[] attackers, FixtureAttackTarget[] targets)
{
    var expected = from attacker in attackers
                   from target in targets
                   select new FixtureCandidate(new FixtureAction.DeclareAttack(attacker, target), charge);
    Require(FixtureCombat.Candidates(position, Seat1).SequenceEqual(expected), "Exact attack candidates.");
}

DuelPosition Accept(string label, DuelPosition input, FixtureAction action, DuelPosition expected,
    FixtureCost cost, params FixtureCombatFact[] facts)
{
    var before = owner.Encode(input);
    var decision = input.Decision!;
    var outcome = FixtureCombat.Apply(setup, input, decision.Actor, decision.Token, action);
    if (outcome is not FixtureCombatOutcome.Accepted accepted)
        throw new InvalidOperationException($"{label}: expected acceptance, observed {outcome}.");

    var actual = owner.Encode(accepted.Position);
    Require(actual.Equals(owner.Encode(expected)), $"{label}: exact position. Observed {Encoding.UTF8.GetString(actual.Span)}");
    Require(owner.Encode(owner.Decode(actual)).Equals(actual), $"{label}: canonical owner round-trip.");
    Require(accepted.Cost == cost, $"{label}: exact cost, observed {accepted.Cost}.");
    Require(accepted.Facts.SequenceEqual(facts), $"{label}: exact ordered facts, observed {string.Join(", ", accepted.Facts)}.");
    Require(owner.Encode(input).Equals(before), $"{label}: input preservation.");
    return accepted.Position;
}

void Reject(string label, DuelPosition input, FixtureSeat actor, FixtureDecisionToken token, FixtureAction action,
    FixtureCombatRejection expected)
{
    var before = owner.Encode(input);
    var outcome = FixtureCombat.Apply(setup, input, actor, token, action);
    Require(outcome == new FixtureCombatOutcome.Rejected(expected), $"{label}: exact rejection, observed {outcome}.");
    Require(owner.Encode(input).Equals(before), $"{label}: input preservation.");
}

static void Require(bool condition, string invariant)
{
    if (!condition)
        throw new InvalidOperationException(invariant);
}
