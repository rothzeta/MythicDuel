using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureCombat.Calculation;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.FixtureTurns;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Contracts.Checkpoints;

namespace MythicDuel.Support.MD007D;

internal static partial class Program
{
    private static readonly FixtureInstanceId X = new("S1-C0001");
    private static readonly FixtureInstanceId Y = new("S1-C0003");
    private static readonly FixtureInstanceId A = new("S2-C0002");
    private static readonly FixtureInstanceId B = new("S2-C0009");
    private static readonly FixtureInstanceId C = new("S2-C0005");
    private static readonly FixtureShrineId Shrine = new("S2-1");
    private static readonly FixtureAction.DeclareAttack Attack = new(X, new FixtureAttackTarget.Shrine(Shrine));
    private static readonly FixtureCombatFact.AttackDeclared Declared = new(First, X, Attack.Target);
    private static readonly (string Name, FixtureAction Action)[] Replies =
        [("block-a", new FixtureAction.Block(A)), ("block-b", new FixtureAction.Block(B)), ("pass", new FixtureAction.PassBlock())];

    private static readonly FixtureInstanceId FirstRetain = new("S1-C0007");
    private static readonly FixtureInstanceId SecondRetain = new("S2-C0010");
    private const int DeclarationTurn = 9;
    private const int DeclarationStep = 39;
    private const int DeclarationNumber = 20;
    private const int ReplyNumber = 20;

    private sealed record PaidPlay(FixtureInstanceId Card, int Cost);

    private sealed record OpeningTurn(int Turn, FixtureSeat Seat, int PersonalTurn, int FirstKey,
        FixtureInstanceId Retain, PaidPlay? Play = null);

    private static readonly OpeningTurn[] SetupTurns =
    [
        new(1, First, 1, 1, Y, new(X, 1)),
        new(2, Second, 1, 1, A),
        new(3, First, 2, 6, FirstRetain, new(Y, 1)),
        new(4, Second, 2, 5, B, new(A, 2)),
        new(5, Second, 3, 10, SecondRetain, new(B, 2)),
        new(6, First, 3, 11, FirstRetain),
        new(7, Second, 4, 15, SecondRetain, new(C, 1)),
        new(8, First, 4, 15, FirstRetain),
    ];

    private static readonly object[] OpeningFacts =
    [
        new DuelPlayFact(1, First, X, new("fixture.raider")),
        new FixtureTurnStarted(2, Second, 1, 5),
        new FixtureTurnStarted(3, First, 2, 5),
        new DuelPlayFact(2, First, Y, new("fixture.lookout")),
        new FixtureTurnStarted(4, Second, 2, 5),
        new DuelPlayFact(3, Second, A, new("fixture.warden")),
        new FixtureTurnStarted(5, Second, 3, 5),
        new DuelPlayFact(4, Second, B, new("fixture.smith")),
        new FixtureTurnStarted(6, First, 3, 5),
        new FixtureTurnStarted(7, Second, 4, 5),
        new DuelPlayFact(5, Second, C, new("fixture.lookout")),
        new FixtureTurnStarted(8, First, 4, 5),
        new FixtureTurnStarted(9, First, 5, 5),
    ];

    private static FixtureSessionHost Declare(FixtureSessionApplication app, string package)
    {
        var host = app.Create(new(package, Seed));
        try
        {
            Console.WriteLine($"live history seed={Seed}; physical cards={app.Setup.Seat1.Cards.Length + app.Setup.Seat2.Cards.Length}");
            var dealt = host.ReadPosition();
            foreach (var turn in SetupTurns)
                PlayOpeningTurn(host, turn);

            Commit(host, First, DeclarationNumber - 1, new FixtureAction.Advance());
            var opening = host.ReadPosition();
            var offense = opening.For(First);
            var defense = opening.For(Second);
            Require(opening is { Turn: DeclarationTurn, ActiveSeat: First, Window: FixtureWindow.Combat } &&
                offense is { PersonalTurn: 5, Offerings: 5, MaximumOfferings: 5, Hand.Length: 5, StandardAssaultsRemaining: 2 } &&
                offense.Battlefield.Select(Entry).SequenceEqual([(X, 1, 0, true), (Y, 3, 0, true)]) &&
                defense is { PersonalTurn: 4, Offerings: 3, MaximumOfferings: 4, Deck.Length: 2, Discard.Length: 6 } &&
                defense.Hand.Single().Id == SecondRetain &&
                defense.Battlefield.Select(Entry).SequenceEqual([(A, 4, 0, true), (B, 5, 0, true), (C, 7, 0, false)]) &&
                opening.Seats.SelectMany(side => side.Shrines).All(shrine => shrine.Damage == 0),
                "Combat must begin with the legally purchased Beings, exact readiness, balances, retained card and recycle supply.");
            CheckZones(offense, dealt.For(First));
            CheckZones(defense, dealt.For(Second));
            DescribeZones("before declaration", offense);
            DescribeZones("before declaration", defense);
            var checkpoint = host.Capture();
            Require(checkpoint.UndeliveredFacts.Length == OpeningFacts.Length, "Only Play and turn-start facts precede the declaration.");
            CheckOpeningFacts(checkpoint);

            Commit(host, First, DeclarationNumber, Attack);
            return host;
        }
        catch
        {
            host.Dispose();
            throw;
        }
    }

    private static (FixtureInstanceId, int, int, bool) Entry(DuelBeing being) =>
        (being.Card.Id, being.EnteredOnTurn, being.Damage, being.IsReady);

    private static void PlayOpeningTurn(FixtureSessionHost host, OpeningTurn turn)
    {
        var position = host.ReadPosition();
        var start = position.For(turn.Seat);
        Require(position.Turn == turn.Turn && position.ActiveSeat == turn.Seat && position.Window == FixtureWindow.Main1 &&
            start.PersonalTurn == turn.PersonalTurn && start.MaximumOfferings == turn.PersonalTurn &&
            start.Offerings == turn.PersonalTurn && start.Hand.Length == 5 && start.Battlefield.All(being => being.IsReady),
            "The active seat must start with its expected personal turn, full Offerings and Hand, and readied Beings.");
        var key = turn.FirstKey;
        var afterPlay = start;
        if (turn.Play is { } play)
        {
            var card = start.Hand.Single(card => card.Id == play.Card);
            var action = new FixtureAction.Play(card.Id);
            var candidate = host.BindActor(turn.Seat).Refresh().Decision!.Candidates.Single(offer => offer.Action == action);
            Require(candidate.Cost == new FixtureCost(play.Cost, 0, 0) && start.Offerings >= play.Cost,
                "The physical card's complete cost must be payable from the real opening balance.");
            Commit(host, turn.Seat, key++, action);
            afterPlay = host.ReadPosition().For(turn.Seat);
            Require(afterPlay.Offerings == start.Offerings - play.Cost &&
                afterPlay.Hand.SequenceEqual(start.Hand.Remove(card)) &&
                afterPlay.Battlefield.SequenceEqual(start.Battlefield.Add(new DuelBeing(card, turn.Turn, 0, false))) &&
                afterPlay.Deck.SequenceEqual(start.Deck) && afterPlay.Discard.SequenceEqual(start.Discard),
                "Play must pay once, remove the card from Hand and enter it exhausted on its actual turn.");
            Console.WriteLine($"paid turn={turn.Turn} seat={turn.Seat} card={card.Id.Value}/{card.Definition.Value} cost={play.Cost} " +
                $"offerings={start.Offerings}->{afterPlay.Offerings} hand={start.Hand.Length}->{afterPlay.Hand.Length}");
        }

        for (var i = 0; i < 3; i++)
            Commit(host, turn.Seat, key++, new FixtureAction.Advance());

        var retain = host.ReadPosition();
        var closing = retain.For(turn.Seat);
        Require(retain.Window == FixtureWindow.Retain && closing.Offerings == afterPlay.Offerings &&
            closing.Hand.SequenceEqual(afterPlay.Hand) && closing.Battlefield.SequenceEqual(afterPlay.Battlefield),
            "The Retain Hand and Offerings must reflect the actual Play or lack of Play this turn.");
        DescribeZones($"turn {turn.Turn} before Retain", closing);
        var kept = closing.Hand.Single(card => card.Id == turn.Retain);
        Commit(host, turn.Seat, key, new FixtureAction.RetainOne(kept.Id));

        var next = host.ReadPosition();
        var retained = next.For(turn.Seat);
        Require(next.Turn == turn.Turn + 1 && retained.Hand[0] == kept, "Retain must preserve the selected instance.");
        if (next.ActiveSeat != turn.Seat)
        {
            Require(retained.Hand.Length == 1 &&
                retained.Discard.SequenceEqual(closing.Discard.AddRange(closing.Hand.Remove(kept))) &&
                retained.Deck.SequenceEqual(closing.Deck),
                "The remaining Hand must move to Discard when the other seat takes its turn.");
        }
        else
        {
            var beforeDraw = closing.Deck.Concat(closing.Discard).Concat(closing.Hand.Remove(kept)).ToArray();
            var afterDraw = retained.Hand.Skip(1).Concat(retained.Deck).Concat(retained.Discard).ToArray();
            Require(retained.Hand.Length == 5 && beforeDraw.Length == afterDraw.Length &&
                beforeDraw.ToHashSet().SetEquals(afterDraw),
                "Consecutive turns must draw from the same Deck and Discard supply after retaining one.");
        }
    }

    private static void CheckZones(DuelSeat side, DuelSeat dealt)
    {
        var cards = side.Hand.Concat(side.Deck).Concat(side.Discard).Concat(side.Battlefield.Select(being => being.Card)).ToArray();
        Require(cards.Length == 12 && side.Forgotten.IsEmpty && cards.ToHashSet().SetEquals(dealt.Hand.Concat(dealt.Deck)),
            "Every physical card must keep its original owner and definition in exactly one zone.");
    }

    private static void CheckOpeningFacts(Checkpoint checkpoint) =>
        Require(checkpoint.UndeliveredFacts.Take(OpeningFacts.Length).Select(fact => fact.Kind == FixturePlay.FactSchema
            ? (object)FixturePlay.DecodeFact(fact)
            : FixtureTurnActions.DecodeTurnStarted(fact)).SequenceEqual(OpeningFacts),
            "Keep all five paid Plays and the eight turn starts in their original order.");

    private static void DescribeZones(string label, DuelSeat side)
    {
        static string Ids(IEnumerable<DuelCard> cards) => string.Join(',', cards.Select(card => card.Id.Value));
        var board = string.Join(',', side.Battlefield.Select(being =>
            $"{being.Card.Id.Value}@{being.EnteredOnTurn}:{(being.IsReady ? "ready" : "exhausted")}"));
        Console.WriteLine($"{label} {side.Seat} offerings={side.Offerings}/{side.MaximumOfferings} " +
            $"hand=[{Ids(side.Hand)}] deck=[{Ids(side.Deck)}] discard=[{Ids(side.Discard)}] battlefield=[{board}]");
    }
}
