using System.Collections.Immutable;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Operations;

namespace MythicDuel.Engine.FixtureTurns;

public static class FixtureTurnRules
{
    private static readonly ImmutableArray<FixtureSeat> Initiative =
    [
        FixtureSeat.Seat1, FixtureSeat.Seat2, FixtureSeat.Seat1, FixtureSeat.Seat2,
        FixtureSeat.Seat2, FixtureSeat.Seat1, FixtureSeat.Seat2, FixtureSeat.Seat1,
    ];

    public static FixtureSeat SeatForTurn(int turn)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(turn);
        return Initiative[(turn - 1) % Initiative.Length];
    }

    public static int PersonalTurnsThrough(int turn, FixtureSeat seat) =>
        turn / Initiative.Length * (Initiative.Length / 2) +
        Initiative.Take(turn % Initiative.Length).Count(actor => actor == seat);

    internal static DuelPosition Start(DuelSeat first, DuelSeat second) =>
        new(1, FixtureSeat.Seat1, FixtureWindow.Main1,
            [DrawFromDeck(ReadyAndResource(first)), DrawFromDeck(second)],
            new(FixtureSeat.Seat1, 1), null, null, null);

    public static DuelPosition OpenDecision(DuelPosition position, FixtureWindow window, FixtureSeat actor)
    {
        var previous = position.Decision ?? throw new InvalidOperationException("A live decision is required.");
        return position with
        {
            Window = window,
            Decision = new(actor, checked(previous.Version + 1)),
            LastCombat = default,
        };
    }

    internal static bool CanAdvance(FixtureWindow window) =>
        window is FixtureWindow.Main1 or FixtureWindow.Combat or FixtureWindow.Main2;

    internal static DuelPosition AdvanceWindow(DuelPosition position)
    {
        var active = position.ActiveSeat;
        return position.Window switch
        {
            FixtureWindow.Main1 => OpenDecision(position.WithSeat(position.For(active) with
            {
                StandardAssaultsRemaining = FixtureSetup.StandardAssaultLimit,
            }), FixtureWindow.Combat, active),
            FixtureWindow.Combat => OpenDecision(position, FixtureWindow.Main2, active),
            FixtureWindow.Main2 => OpenDecision(position, FixtureWindow.Retain, active),
            _ => throw new InvalidOperationException("This fixture window cannot advance."),
        };
    }

    internal static DuelPosition EndTurn(DuelPosition position, DuelCard? retained, IOperationDraft draft)
    {
        var side = position.For(position.ActiveSeat);
        var discarded = side.Hand.Where(card => card.Id != retained?.Id);
        side = side with
        {
            Hand = retained is null ? [] : [retained],
            Discard = side.Discard.AddRange(discarded),
        };
        var cleared = position.WithSeat(side);
        cleared = cleared with
        {
            Seats = [.. cleared.Seats.Select(seat => seat with
            {
                Battlefield = [.. seat.Battlefield.Select(being => being with { Damage = 0 })],
            })],
        };

        var turn = checked(position.Turn + 1);
        var active = SeatForTurn(turn);
        var ready = ReadyAndResource(cleared.For(active));
        var drawn = Draw(ready, draft);
        return OpenDecision(cleared.WithSeat(drawn) with { Turn = turn, ActiveSeat = active },
            FixtureWindow.Main1, active);
    }

    internal static Reason? CheckDecision(DuelPosition position, ActorId actor, string token)
    {
        if (position.Decision is not { } decision || actor != FixturePlay.ActorFor(decision.Actor))
            return new(FixturePlay.WrongActor, "The actor does not own the current decision.");
        return decision.Token.Value == token
            ? null
            : new(FixturePlay.StaleDecision, "The fixture decision has changed.");
    }

    private static DuelSeat ReadyAndResource(DuelSeat seat)
    {
        var personalTurn = checked(seat.PersonalTurn + 1);
        var offerings = Math.Min(personalTurn, FixtureSetup.OfferingLimit);
        return seat with
        {
            PersonalTurn = personalTurn,
            Offerings = offerings,
            MaximumOfferings = offerings,
            StandardAssaultsRemaining = 0,
            Battlefield = [.. seat.Battlefield.Select(being => being with { IsReady = true })],
        };
    }

    private static DuelSeat Draw(DuelSeat seat, IOperationDraft draft)
    {
        var drawn = DrawFromDeck(seat);
        if (drawn.Hand.Length == FixtureSetup.HandLimit || drawn.Discard.IsEmpty)
            return drawn;

        // A draw can recycle the Discard once. No effect adds to it during Draw.
        var deck = drawn.Discard.ToArray();
        if (deck.Length > 1)
        {
            var random = draft.Random(DuelOwner.OwnerId);
            for (var index = deck.Length - 1; index > 0; index--)
            {
                var other = (int)random.NextUInt32((uint)(index + 1));
                (deck[index], deck[other]) = (deck[other], deck[index]);
            }
        }
        return DrawFromDeck(drawn with { Deck = [.. deck], Discard = [] });
    }

    private static DuelSeat DrawFromDeck(DuelSeat seat)
    {
        var count = Math.Min(FixtureSetup.HandLimit - seat.Hand.Length, seat.Deck.Length);
        return seat with
        {
            Hand = seat.Hand.AddRange(seat.Deck.Take(count)),
            Deck = seat.Deck.RemoveRange(0, count),
        };
    }
}
