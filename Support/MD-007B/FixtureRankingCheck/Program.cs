using System.Collections.Immutable;
using MythicDuel.Engine.Bots.FixtureRanking;
using MythicDuel.Engine.FixtureContracts;

var advance = new FixtureAction.Advance();
var pass = new FixtureAction.PassBlock();
var blockA = new FixtureAction.Block(new("A"));
var blockB = new FixtureAction.Block(new("B"));
var retainNone = new FixtureAction.RetainNone();
var retainH2 = new FixtureAction.RetainOne(new("H2"));
var playH2 = new FixtureAction.Play(new("H2"));
var h1 = Card("H1", 2, 1);
var h2 = Card("H2", 3, 2, cost: 2);
var h3 = Card("H3", 4, 3, cost: 3);

var emptyOwnBoard = Seat(FixtureSeat.Seat1, [], [Shrine("S1-1"), Shrine("S1-2"), Shrine("S1-3")]);
var ownBoard = WithBattlefield(emptyOwnBoard, [Being("X", 3, 2), Being("Y", 2, 1)]);
var opponent = Seat(FixtureSeat.Seat2,
    [Being("A", 1, 4), Being("B", 2, 3), Being("C", 2, 1, ready: false)],
    [Shrine("S2-1", damage: 4), Shrine("S2-2"), Shrine("S2-3")]);

var main = View(FixtureWindow.Main1, FixtureSeat.Seat1, emptyOwnBoard, opponent,
    [h1, h2, h3], [Candidate(advance), Candidate(new FixtureAction.Play(new("H1")), offerings: 1),
        Candidate(playH2, offerings: 2)]);
ExpectChoice("Main1 plays the strongest offered card", main, playH2);
ExpectChoice("Main2 plays the strongest offered card", main with { Window = FixtureWindow.Main2 }, playH2);
ExpectChoice("Main2 advances when no play is offered",
    main with
    {
        Window = FixtureWindow.Main2,
        Hand = [h3],
        Seats = [emptyOwnBoard with { HandCount = 1 }, opponent],
        Decision = Decision(Candidate(advance)),
    }, advance);

var combat = View(FixtureWindow.Combat, FixtureSeat.Seat1, ownBoard, opponent, [],
    [AttackBeing("X", "A"), AttackBeing("X", "B"), AttackBeing("X", "C"),
        AttackShrine("X", "S2-1"), AttackShrine("X", "S2-2"), AttackShrine("X", "S2-3"),
        AttackBeing("Y", "A"), AttackBeing("Y", "B"), AttackBeing("Y", "C"),
        AttackShrine("Y", "S2-1"), AttackShrine("Y", "S2-2"), AttackShrine("Y", "S2-3"),
        Candidate(advance)]);
ExpectChoice("Combat trades to remove a ready blocker", combat,
    new FixtureAction.DeclareAttack(new("X"), new FixtureAttackTarget.Being(new("B"))));
var damagedDefender = opponent with { Battlefield = opponent.Battlefield.SetItem(0, Being("A", 1, 4, damage: 1)) };
ExpectChoice("Combat removes a ready blocker while keeping its attacker",
    combat with { Seats = [ownBoard, damagedDefender] },
    new FixtureAction.DeclareAttack(new("X"), new FixtureAttackTarget.Being(new("A"))));

var lastShrine = WithBattlefield(opponent, [Being("C", 2, 1, ready: false)]) with
{
    Shrines = [Shrine("S2-1", damage: 7), Shrine("S2-2", damage: 10), Shrine("S2-3", damage: 10)],
};
ExpectChoice("Combat takes the offered attack that can break the third Shrine unopposed",
    combat with
    {
        Seats = [ownBoard, lastShrine],
        Decision = Decision(Candidate(advance), AttackBeing("Y", "C"), AttackShrine("Y", "S2-1"),
            AttackBeing("X", "C"), AttackShrine("X", "S2-1")),
    }, new FixtureAction.DeclareAttack(new("X"), new FixtureAttackTarget.Shrine(new("S2-1"))));
ExpectChoice("Combat advances when no Assault is offered",
    combat with
    {
        Seats = [ownBoard with { Resources = ownBoard.Resources with { StandardAssaultsRemaining = 0 } }, opponent],
        Decision = Decision(Candidate(advance)),
    }, advance);

var equalAttackers = WithBattlefield(ownBoard, [Being("a", 3, 2), Being("Z", 3, 2)]);
var equalShrines = WithBattlefield(opponent, []) with
{
    Shrines = [Shrine("S2-a"), Shrine("S2-Z"), Shrine("S2-z")],
};
var tie = View(FixtureWindow.Combat, FixtureSeat.Seat1, equalAttackers, equalShrines, [],
    [AttackShrine("a", "S2-a"), AttackShrine("Z", "S2-z"), AttackShrine("Z", "S2-Z"),
        AttackShrine("a", "S2-Z"), AttackShrine("a", "S2-z"), AttackShrine("Z", "S2-a"), Candidate(advance)]);
var expectedTie = new FixtureAction.DeclareAttack(new("Z"), new FixtureAttackTarget.Shrine(new("S2-Z")));
var firstChoice = ExpectChoice("Combat resolves equal ranks by ordinal attacker and Shrine IDs", tie, expectedTie);
var reordered = tie with
{
    Decision = tie.Decision! with { Candidates = [.. tie.Decision.Candidates.Reverse()] },
};
var permutedChoice = ExpectChoice("Combat chooses the same exact candidate after reversing enumeration",
    reordered, expectedTie);
Require(ReferenceEquals(firstChoice, permutedChoice), "The ordinal tie returned a different offered object.");

var pending = ownBoard with
{
    Battlefield = [Being("X", 3, 2, ready: false), Being("Y", 2, 1)],
    Resources = ownBoard.Resources with { StandardAssaultsRemaining = 1 },
};
var defense = View(FixtureWindow.PendingDefense, FixtureSeat.Seat2, pending, opponent, [],
    [Candidate(blockB), Candidate(pass), Candidate(blockA)]) with
{
    PendingAttack = new(new("X"), new("S2-1")),
};
ExpectChoice("Defense uses the surviving block from the oracle position", defense, blockA);

var fragileDefense = WithBattlefield(opponent, [Being("A", 1, 4, damage: 2), Being("C", 2, 1, ready: false)]);
var decline = defense with { Seats = [pending, fragileDefense], Decision = Decision(Candidate(blockA), Candidate(pass)) };
ExpectChoice("Defense passes on a nonbreaking hit instead of losing its only blocker for free", decline, pass);
ExpectChoice("Defense sacrifices a blocker to save the last Shrine",
    decline with { Seats = [pending, fragileDefense with { Shrines = lastShrine.Shrines }] }, blockA);
ExpectChoice("Defense trades its only blocker for the attacker before passing",
    defense with
    {
        Seats = [pending, WithBattlefield(opponent, [Being("B", 2, 3), Being("C", 2, 1, ready: false)])],
        Decision = Decision(Candidate(pass), Candidate(blockB)),
    }, blockB);

var retain = View(FixtureWindow.Retain, FixtureSeat.Seat1, ownBoard, opponent, [h1, h2],
    [Candidate(retainNone), Candidate(new FixtureAction.RetainOne(new("H1"))), Candidate(retainH2)]);
ExpectChoice("Retain keeps one offered card when a hand is present", retain, retainH2);
ExpectChoice("Retain chooses none when the hand is empty",
    retain with { Hand = [], Seats = [ownBoard, opponent], Decision = Decision(Candidate(retainNone)) }, retainNone);

ExpectNoChoice("The non-acting viewer has no defense decision", defense with { Viewer = FixtureSeat.Seat1, Decision = null });
ExpectNoChoice("A decision owned by another viewer is never selected", defense with { Viewer = FixtureSeat.Seat1 });
ExpectNoChoice("An actor view with no published decision yields no selection", main with { Decision = null });
ExpectNoChoice("An empty candidate list yields no selection", main with { Decision = Decision() });
ExpectNoChoice("A terminal view yields no selection",
    combat with
    {
        Window = FixtureWindow.Terminal,
        RequiredActor = null,
        Seats = [pending, lastShrine with { Shrines = lastShrine.Shrines.SetItem(0, Shrine("S2-1", damage: 10)) }],
        Decision = null,
        Result = new(FixtureSeat.Seat1, FixtureSeat.Seat2),
    });

Console.WriteLine("Fixture ranking checks passed.");

static FixtureCandidate ExpectChoice(string name, FixtureView view, FixtureAction expected)
{
    var offered = view.Decision!.Candidates.ToArray();
    var hand = view.Hand.ToArray();
    var seats = view.Seats.ToArray();
    var battlefield = seats.Select(seat => seat.Battlefield.ToArray()).ToArray();
    var shrines = seats.Select(seat => seat.Shrines.ToArray()).ToArray();
    var chosen = FixturePolicy.Choose(view);
    if (chosen is null || chosen.Action != expected)
        throw new InvalidOperationException($"{name}. Expected {expected}, received {chosen?.Action}.");

    Require(offered.Any(candidate => ReferenceEquals(candidate, chosen)), $"{name}. Choice was not offered.");
    Require(view.Decision.Candidates.SequenceEqual(offered), $"{name}. Candidate list changed.");
    Require(view.Hand.SequenceEqual(hand), $"{name}. Hand changed.");
    Require(view.Seats.SequenceEqual(seats), $"{name}. Seats changed.");
    for (var index = 0; index < seats.Length; index++)
    {
        Require(view.Seats[index].Battlefield.SequenceEqual(battlefield[index]), $"{name}. Battlefield changed.");
        Require(view.Seats[index].Shrines.SequenceEqual(shrines[index]), $"{name}. Shrines changed.");
    }

    Console.WriteLine($"PASS {name}");
    return chosen;
}

static void ExpectNoChoice(string name, FixtureView view)
{
    Require(FixturePolicy.Choose(view) is null, $"{name}. Expected no choice.");
    Console.WriteLine($"PASS {name}");
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

static FixtureView View(FixtureWindow window, FixtureSeat actor, FixtureSeatView seat1, FixtureSeatView seat2,
    ImmutableArray<FixtureCardView> hand, ImmutableArray<FixtureCandidate> candidates)
{
    ImmutableArray<FixtureSeatView> seats = actor == FixtureSeat.Seat1
        ? [seat1 with { HandCount = hand.Length }, seat2]
        : [seat1, seat2 with { HandCount = hand.Length }];
    return new(actor, new(1), 6, FixtureSeat.Seat1, window, actor, seats, hand, null,
        new(new("authored-decision"), candidates), null, [], []);
}

static FixtureSeatView Seat(FixtureSeat seat, ImmutableArray<FixtureBeingView> battlefield,
    ImmutableArray<FixtureShrineView> shrines) =>
    new(seat, new(new("fixture-faction"), new("fixture-deck"), []), 0, 5,
        new(seat == FixtureSeat.Seat1 ? 2 : 1, 3, 0, battlefield.Length, 5, seat == FixtureSeat.Seat1 ? 2 : 0),
        battlefield, shrines, []);

static FixtureSeatView WithBattlefield(FixtureSeatView seat, ImmutableArray<FixtureBeingView> battlefield) =>
    seat with { Battlefield = battlefield, Resources = seat.Resources with { Presence = battlefield.Length } };

static FixtureDecision Decision(params FixtureCandidate[] candidates) => new(new("authored-decision"), [.. candidates]);

static FixtureCandidate Candidate(FixtureAction action, int offerings = 0, int assaults = 0) =>
    new(action, new(offerings, 0, assaults));

static FixtureCandidate AttackBeing(string attacker, string target) =>
    Candidate(new FixtureAction.DeclareAttack(new(attacker), new FixtureAttackTarget.Being(new(target))), assaults: 1);

static FixtureCandidate AttackShrine(string attacker, string target) =>
    Candidate(new FixtureAction.DeclareAttack(new(attacker), new FixtureAttackTarget.Shrine(new(target))), assaults: 1);

static FixtureCardView Card(string id, int attack, int vitality, int cost = 1) =>
    new(new(id), new($"card-{id}"), id, attack, vitality, cost);

static FixtureBeingView Being(string id, int attack, int vitality, int damage = 0, bool ready = true) =>
    new(Card(id, attack, vitality), damage, ready);

static FixtureShrineView Shrine(string id, int damage = 0) => new(new(id), id, 10, damage);
