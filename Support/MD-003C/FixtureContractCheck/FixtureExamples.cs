using System.Collections.Immutable;
using MythicDuel.App.FixtureHostContract;
using MythicDuel.Engine.FixtureContracts;

internal static class FixtureExamples
{
    private static readonly FixtureDeckView Deck = new(new("fixture"), new("fixture"),
    [
        new(new("fixture.bulwark"), 3),
        new(new("fixture.raider"), 3),
        new(new("fixture.smith"), 3),
        new(new("fixture.youngling"), 3),
    ]);

    internal static IFixtureHostFactory Retain()
    {
        var firstHand = ImmutableArray.Create(
            Card("H1", "youngling", "Youngling", 2, 1),
            Card("H2", "raider", "Raider", 3, 2));
        var secondHand = ImmutableArray.Create(Card("H3", "bulwark", "Bulwark", 1, 4));
        ImmutableArray<FixtureSeatView> seats =
        [
            SeatView(FixtureSeat.Seat1, firstHand.Length, 10, 2, 0, []),
            SeatView(FixtureSeat.Seat2, secondHand.Length, 11, 1, 0, []),
        ];
        var decision = new FixtureDecision(new("retain-6"),
        [
            new(new FixtureAction.RetainOne(firstHand[0].Id), default),
            new(new FixtureAction.RetainOne(firstHand[1].Id), default),
            new(new FixtureAction.RetainNone(), default),
        ]);
        var first = new FixtureView(FixtureSeat.Seat1, new(3), 6, FixtureSeat.Seat1,
            FixtureWindow.Retain, FixtureSeat.Seat1, seats, firstHand, null, decision, null, [], []);
        var second = first with
        {
            Viewer = FixtureSeat.Seat2,
            Revision = new(2),
            Hand = secondHand,
            Decision = null,
        };

        return new AuthoredFixture(new AuthoredActor(first, []), new AuthoredActor(second, []));
    }

    internal static IFixtureHostFactory PendingDefense()
    {
        var x = Card("X", "raider", "Raider", 3, 2);
        var a = Card("A", "bulwark", "Bulwark", 1, 4);
        var b = Card("B", "smith", "Smith", 2, 3);
        var c = Card("C", "youngling", "Youngling", 2, 1);
        var firstHand = ImmutableArray.Create(Card("H4", "youngling", "Youngling", 2, 1));
        var secondHand = ImmutableArray.Create(Card("H5", "bulwark", "Bulwark", 1, 4));
        ImmutableArray<FixtureSeatView> seats =
        [
            SeatView(FixtureSeat.Seat1, firstHand.Length, 9, 2, 1,
                [new(x, 0, false), new(Card("Y", "youngling", "Youngling", 2, 1), 0, true)]),
            SeatView(FixtureSeat.Seat2, secondHand.Length, 8, 1, 0,
                [new(a, 0, true), new(b, 0, true), new(c, 0, false)], firstShrineDamage: 4),
        ];
        var decision = new FixtureDecision(new("D"),
        [
            new(new FixtureAction.Block(a.Id), default),
            new(new FixtureAction.Block(b.Id), default),
            new(new FixtureAction.PassBlock(), default),
        ]);
        var first = new FixtureView(FixtureSeat.Seat1, new(5), 6, FixtureSeat.Seat1,
            FixtureWindow.PendingDefense, FixtureSeat.Seat2, seats, firstHand,
            new(x.Id, new("S2-1")), null, null, ["X declared an attack on S2-1."],
            [new FixtureCommandFeedback.Committed(new("attack-X"))]);
        var second = first with
        {
            Viewer = FixtureSeat.Seat2,
            Revision = new(7),
            Hand = secondHand,
            Decision = decision,
            OwnFeedback = [new FixtureCommandFeedback.Rejected(new("old-reply"), FixtureRejection.StaleDecision)],
        };
        var block = new FixtureSubmission(new("block-A"), decision.Token, new FixtureAction.Block(a.Id));
        var forge = new FixtureSubmission(new("block-C"), decision.Token, new FixtureAction.Block(c.Id));
        var rejected = new FixtureCommandFeedback.Rejected(forge.Key, FixtureRejection.IllegalChoice);

        return new AuthoredFixture(new AuthoredActor(first, []), new AuthoredActor(second,
        [
            new(block, new FixtureCommandFeedback.Queued(block.Key), new FixtureCommandFeedback.Committed(block.Key)),
            new(forge, rejected, rejected),
        ]));
    }

    private static FixtureCardView Card(string id, string definition, string name, int attack, int vitality) =>
        new(new(id), new($"fixture.{definition}"), name, attack, vitality, 1);

    private static FixtureSeatView SeatView(
        FixtureSeat seat,
        int handCount,
        int deckCount,
        int offerings,
        int assaultSlots,
        ImmutableArray<FixtureBeingView> battlefield,
        int firstShrineDamage = 0)
    {
        var prefix = seat == FixtureSeat.Seat1 ? "S1" : "S2";
        return new(seat, Deck, handCount, deckCount, new(offerings, 3, 0, battlefield.Length, 5, assaultSlots),
            battlefield,
            [
                new(new($"{prefix}-1"), "Shrine 1", 10, firstShrineDamage),
                new(new($"{prefix}-2"), "Shrine 2", 10, 0),
                new(new($"{prefix}-3"), "Shrine 3", 10, 0),
            ],
            []);
    }

    private sealed record AuthoredReply(
        FixtureSubmission Submission,
        FixtureCommandFeedback OnSubmit,
        FixtureCommandFeedback OnPoll);

    private sealed class AuthoredActor(FixtureView view, ImmutableArray<AuthoredReply> replies) : IFixtureActor
    {
        public FixtureSeat Seat => view.Viewer;

        public FixtureView Refresh() => view;

        public FixtureCommandFeedback Submit(FixtureSubmission submission) =>
            replies.Single(reply => reply.Submission == submission).OnSubmit;

        public FixtureCommandFeedback? Poll(FixtureCommandKey key) =>
            replies.SingleOrDefault(reply => reply.Submission.Key == key)?.OnPoll
            ?? view.OwnFeedback.SingleOrDefault(feedback => feedback.Key == key);
    }

    private sealed class AuthoredFixture(IFixtureActor first, IFixtureActor second) : IFixtureHostFactory
    {
        public IFixtureHost Create(FixtureHostOptions options) => new AuthoredHost(first, second);
    }

    // Supply authored snapshots and replies at the same interface as the live host.
    private sealed class AuthoredHost(IFixtureActor first, IFixtureActor second) : IFixtureHost
    {
        public IFixtureActor BindActor(FixtureSeat seat) => seat switch
        {
            FixtureSeat.Seat1 => first,
            FixtureSeat.Seat2 => second,
            _ => throw new ArgumentOutOfRangeException(nameof(seat)),
        };

        public FixtureStepResult Step(int workLimit) => FixtureStepResult.AwaitingInput;

        public void Close() { }
    }
}
