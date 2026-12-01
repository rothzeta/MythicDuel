using System.Collections.Immutable;
using MythicDuel.Engine.FixtureContracts;
using static MythicDuel.Engine.FixtureContracts.FixtureSeat;

namespace MythicDuel.Support.MD006T;

internal static class AuthoredObservations
{
    private static readonly FixtureCardView Watcher = Card("watcher-in-hand", "Watcher", 5);
    private static readonly ImmutableArray<FixtureCardView> SharedHand =
    [
        Card("seat2-common-1", "Companion", 5),
        Card("seat2-common-2", "Companion", 5),
        Card("seat2-common-3", "Companion", 5),
        Card("seat2-common-4", "Companion", 5)
    ];

    private static readonly ImmutableArray<FixtureCardView> NextDraw =
    [
        Card("seat2-next-1", "Companion", 5),
        Card("seat2-next-2", "Companion", 5),
        Card("seat2-next-3", "Companion", 5),
        Card("seat2-next-4", "Companion", 5)
    ];

    public static HistoryInputs Inputs { get; } = new(
        Watcher,
        Card("private-cedar-instance", "Cedar", 1),
        Card("private-rush-instance", "Rush", 1),
        new("seat2-private-rejection"),
        FixtureRejection.IllegalChoice,
        new("seat1-advance"),
        new("seat1-stale"),
        new("seat2-reveal"));

    public static FixtureCardView Card(string id, string name, int offeringCost, int attack = 2, int vitality = 3) =>
        new(new(id), new(name), name, attack, vitality, offeringCost);

    public static CommandTrace Admitted(FixtureCommandFeedback terminal) =>
        new(null, new FixtureCommandFeedback.Queued(terminal.Key), new FixtureCommandFeedback.Queued(terminal.Key),
            terminal, terminal);

    public static HistoryTrace History(FixtureCardView privateCard, bool extraWork)
    {
        var initial = HistoryPair(1, Seat1, FixtureWindow.Retain, 1, 1, SharedHand, 12, 0, 0,
            "turn-one-retain", [new(new FixtureAction.RetainOne(Watcher.Id), default), new(new FixtureAction.RetainNone(), default)]);

        var afterDraw = HistoryPair(2, Seat2, FixtureWindow.Main1, 2, 2, SharedHand.Add(privateCard), 11, 1, 0,
            "turn-two-main", PlayAndAdvance(privateCard), publicFeedback: ["Seat2 drew one card."]);

        var extra = new FixtureCommandFeedback.Rejected(Inputs.ExtraKey, Inputs.ExtraReason);
        var afterPrivateRequest = extraWork
            ? afterDraw with { Seat2 = afterDraw.Seat2 with { Revision = new(3), OwnFeedback = [extra] } }
            : afterDraw;

        var beforeAdvance = HistoryPair(3, Seat1, FixtureWindow.Main1, 3, 4, [privateCard], 11, 1, 0,
            "turn-three-main", [new(new FixtureAction.Advance(), default)],
            ownerDiscard: SharedHand, publicFeedback: ["Seat2 drew one card.", "Seat2 discarded four cards."]);

        var queued = new FixtureCommandFeedback.Queued(Inputs.AdvanceKey);
        var advanced = new FixtureCommandFeedback.Committed(Inputs.AdvanceKey);
        var stale = new FixtureCommandFeedback.Rejected(Inputs.StaleKey, FixtureRejection.StaleDecision);
        var awaiting = beforeAdvance with
        {
            Seat1 = beforeAdvance.Seat1 with { Revision = new(4), OwnFeedback = [queued] }
        };
        var afterAdvance = HistoryPair(3, Seat1, FixtureWindow.Combat, 5, 5, [privateCard], 11, 1, 0,
            "turn-three-combat", [new(new FixtureAction.Advance(), default)], observerFeedback: [advanced],
            ownerDiscard: SharedHand, publicFeedback: ["Seat2 drew one card.", "Seat2 discarded four cards."]);
        var afterStale = afterAdvance with
        {
            Seat1 = afterAdvance.Seat1 with { Revision = new(6), OwnFeedback = [advanced, stale] }
        };

        var beforeReveal = HistoryPair(4, Seat2, FixtureWindow.Main1, 7, 6, NextDraw.Add(privateCard), 7, 2, 0,
            "turn-four-main", PlayAndAdvance(privateCard), observerFeedback: [advanced, stale],
            ownerDiscard: SharedHand, publicFeedback: ["Seat2 drew four cards."]);
        var revealed = new FixtureCommandFeedback.Committed(Inputs.RevealKey);
        var afterReveal = HistoryPair(4, Seat2, FixtureWindow.Main1, 8, 7, NextDraw, 7, 1, 1,
            "turn-four-next-main", [new(new FixtureAction.Advance(), default)],
            observerFeedback: [advanced, stale], ownerFeedback: [revealed], ownerDiscard: SharedHand,
            ownerBattlefield: [new(privateCard, 0, false)], publicFeedback: [$"Seat2 played {privateCard.Name}."]);

        return new(initial, afterDraw, afterPrivateRequest, afterPrivateRequest, null, beforeAdvance,
            Admitted(advanced), awaiting, afterAdvance, Admitted(stale), afterStale, beforeReveal,
            afterReveal, Admitted(revealed), extraWork ? Admitted(extra) : null);
    }

    private static ImmutableArray<FixtureCandidate> PlayAndAdvance(FixtureCardView card) =>
        [new(new FixtureAction.Play(card.Id), new(card.OfferingCost, 0, 0)), new(new FixtureAction.Advance(), default)];

    private static ActorPair HistoryPair(
        int turn,
        FixtureSeat active,
        FixtureWindow window,
        ulong observerRevision,
        ulong ownerRevision,
        ImmutableArray<FixtureCardView> ownerHand,
        int ownerDeckCount,
        int ownerOfferings,
        int ownerPresence,
        string token,
        ImmutableArray<FixtureCandidate> candidates,
        ImmutableArray<FixtureCommandFeedback> observerFeedback = default,
        ImmutableArray<FixtureCommandFeedback> ownerFeedback = default,
        ImmutableArray<FixtureCardView> ownerDiscard = default,
        ImmutableArray<FixtureBeingView> ownerBattlefield = default,
        ImmutableArray<string> publicFeedback = default)
    {
        // Build each seat array and its nested immutable collections independently.
        FixtureView View(FixtureSeat viewer)
        {
            var observer = new FixtureSeatView(Seat1, Deck(), 1, 0, new(1, 1, 0, 0, 5, 0),
                [], Shrines("observer"), []);
            var owner = new FixtureSeatView(Seat2, Deck(), ownerHand.Length, ownerDeckCount,
                new(ownerOfferings, turn >= 4 ? 2 : 1, 0, ownerPresence, 5, 0),
                OrEmpty(ownerBattlefield), Shrines("owner"), OrEmpty(ownerDiscard));
            return new(viewer, new(viewer == Seat1 ? observerRevision : ownerRevision),
                turn, active, window, active, [observer, owner], viewer == Seat1 ? [Watcher] : ownerHand,
                null, viewer == active ? new(new(token), candidates) : null, null,
                OrEmpty(publicFeedback), viewer == Seat1 ? OrEmpty(observerFeedback) : OrEmpty(ownerFeedback));
        }

        return new(View(Seat1), View(Seat2));
    }

    public static FixtureDeckView Deck() =>
        new(new("Fixture"), new("Shared"),
            [new(new("Cedar"), 1), new(new("Companion"), 14), new(new("Rush"), 1), new(new("Watcher"), 1)]);

    private static ImmutableArray<FixtureShrineView> Shrines(string side) =>
    [
        new(new($"{side}-shrine-1"), "First Shrine", 10, 0),
        new(new($"{side}-shrine-2"), "Second Shrine", 10, 0),
        new(new($"{side}-shrine-3"), "Third Shrine", 10, 0)
    ];

    private static ImmutableArray<T> OrEmpty<T>(ImmutableArray<T> items) => items.IsDefault ? [] : items;
}
