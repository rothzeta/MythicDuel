using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using MythicDuel.Support.MD006T;
using Raqia.Runtime.Contracts.Checkpoints;

namespace MythicDuel.Support.MD006;

internal static partial class Program
{
    private static void CheckHistories(FixtureSessionApplication application, Checkpoint baseline, DuelPosition dealt)
    {
        var inputs = new HistoryInputs(
            new(new("S1-C0001"), new("fixture.raider"), "Fixture Raider", 3, 2, 1),
            new(new("S2-C0003"), new("fixture.lookout"), "Fixture Lookout", 2, 1, 1),
            new(new("S2-C0005"), new("fixture.lookout"), "Fixture Lookout", 2, 1, 1),
            new("history-private-extra"), FixtureRejection.IllegalChoice, new("history-visible-advance"),
            new("history-visible-stale"), new("history-private-reveal"));

        using var left = RestorePosition(application, baseline, PrepareHistory(dealt, inputs, right: false));
        using var right = RestorePosition(application, baseline, PrepareHistory(dealt, inputs, right: true));
        var observedLeft = PlayHistory(left, inputs, inputs.LeftDraw.Id, extraWork: false);
        var observedRight = PlayHistory(right, inputs, inputs.RightDraw.Id, extraWork: true);
        HistoryOracle.CheckPair(inputs, observedLeft.Actor, observedRight.Actor);
        HistoryOracle.CheckTrustedDivergence(inputs, observedLeft.Trusted, observedRight.Trusted);
        Require(observedRight.AdvanceSequence == observedLeft.AdvanceSequence + 1,
            "The common visible Advance must keep its actor receipt despite a different raw sequence.");

        var revealLeft = observedLeft.Actor.AfterReveal.Seat1.PublicFeedback.Single();
        var revealRight = observedRight.Actor.AfterReveal.Seat1.PublicFeedback.Single();
        Require(revealLeft == "Seat2 played Fixture Lookout (S2-C0003)." &&
            revealRight == "Seat2 played Fixture Lookout (S2-C0005).",
            "Only the public reveal may publish the two distinct draw identities.");
        var afterDraw = observedLeft.Actor.AfterDraw.Seat1.Seats[1];
        var beforeDraw = observedLeft.Actor.Initial.Seat1.Seats[1];
        var matchingAdvance = observedLeft.Actor;
        Console.WriteLine($"HistoryOracle matched nine complete Seat1 refreshes. " +
            $"Seat2 Hand {beforeDraw.HandCount}→{afterDraw.HandCount}, Deck {beforeDraw.DeckCount}→{afterDraw.DeckCount}.");
        Console.WriteLine($"Actor-local Advance revisions {matchingAdvance.BeforeAdvance.Seat1.Revision.Value} → " +
            $"{matchingAdvance.AfterAdvanceQueued.Seat1.Revision.Value} → {matchingAdvance.AfterAdvance.Seat1.Revision.Value}. " +
            $"Stale rejection revision {matchingAdvance.AfterStale.Seat1.Revision.Value}.");
        Console.WriteLine($"Public reveal left '{revealLeft}' and right '{revealRight}'.");
        Console.WriteLine("Trusted witness only. " +
            $"Admission left {observedLeft.Trusted.AdmissionBeforePrivateRequest}→{observedLeft.Trusted.AdmissionAfterPrivateRequest}, " +
            $"right {observedRight.Trusted.AdmissionBeforePrivateRequest}→{observedRight.Trusted.AdmissionAfterPrivateRequest}. " +
            $"Idle step left {observedLeft.Trusted.CompletedBeforeIdle}→{observedLeft.Trusted.CompletedAfterIdle}, " +
            $"right {observedRight.Trusted.CompletedBeforeIdle}→{observedRight.Trusted.CompletedAfterIdle}. " +
            $"Visible Advance raw sequences {observedLeft.AdvanceSequence}/{observedRight.AdvanceSequence}.");
    }

    private static DuelPosition PrepareHistory(DuelPosition dealt, HistoryInputs inputs, bool right)
    {
        var first = dealt.For(First);
        var firstCards = first.Hand.AddRange(first.Deck);
        var held = firstCards.Single(card => card.Id == inputs.Seat1Retained.Id);
        var second = dealt.For(Second);
        var secondCards = second.Hand.AddRange(second.Deck);
        DuelCard Card(int number) => secondCards.Single(card => card.Id.Value == FormattableString.Invariant($"S2-C{number:D4}"));
        var (draw, hidden) = right ? (Card(5), Card(3)) : (Card(3), Card(5));

        return dealt.WithSeat(first with
        {
            Hand = [held],
            Deck = [],
            Forgotten = [.. firstCards.Where(card => card != held)],
        }).WithSeat(second with
        {
            Hand = [Card(1), Card(2), Card(4), Card(6)],
            Deck = [draw, Card(7), Card(8), Card(9), Card(10), hidden, Card(11), Card(12)],
        }) with
        {
            Window = FixtureWindow.Retain,
            Decision = new(First, 10),
        };
    }

    private static (HistoryTrace Actor, TrustedHistory Trusted, long AdvanceSequence) PlayHistory(
        FixtureSessionHost host, HistoryInputs inputs, FixtureInstanceId retainedDraw, bool extraWork)
    {
        var first = host.BindActor(First);
        var second = host.BindActor(Second);
        var initial = Observe(host);
        var handBeforeDraw = host.ReadPosition().For(Second).Hand;
        Commit(host, first, "history-first-hold", new FixtureAction.RetainOne(inputs.Seat1Retained.Id));
        var afterDraw = Observe(host);
        var drawn = host.ReadPosition().For(Second).Hand.Single(card => !handBeforeDraw.Contains(card)).Id;
        var admissionBefore = host.Capture().Header.Boundary.AdmittedThrough.Value;
        CommandTrace? extra = null;
        if (extraWork)
        {
            var before = host.Capture();
            extra = Trace(host, second, Request(second, inputs.ExtraKey.Value, new FixtureAction.Play(new("S2-C0012"))));
            Require(SameWorld(before, host.Capture()), "Private wrong-zone Play must leave public gameplay intact.");
        }

        var afterPrivate = Observe(host);
        var beforeIdle = host.Capture();
        if (extraWork)
            Require(host.Step(1) == FixtureStepResult.AwaitingInput, "Expected an actual idle step.");
        var afterIdle = Observe(host);
        var idle = host.Capture();
        Require(SameWorld(beforeIdle, idle), "Idle work must preserve the world, facts, counters and RNG.");
        var foreignPoll = first.Poll(inputs.ExtraKey);
        FinishTurn(host, second, retainedDraw, "history-second");

        var beforeAdvance = Observe(host);
        ActorPair? afterQueued = null;
        var request = Request(first, inputs.AdvanceKey.Value, new FixtureAction.Advance());
        var advance = Trace(host, first, request, () => afterQueued = Observe(host));
        var advanceSequence = host.BindRawCommands(First).ReadReceipt(new(inputs.AdvanceKey.Value))!.Sequence!.Value.Value;
        var afterAdvance = Observe(host);
        var stale = Trace(host, first,
            Request(first, inputs.StaleKey.Value, new FixtureAction.Advance(), request.Token));
        var afterStale = Observe(host);
        Commit(host, first, "history-first-combat", new FixtureAction.Advance());
        Commit(host, first, "history-first-main2", new FixtureAction.Advance());
        Commit(host, first, "history-first-retain", new FixtureAction.RetainOne(inputs.Seat1Retained.Id));

        var beforeReveal = Observe(host);
        var reveal = Trace(host, second, Request(second, inputs.RevealKey.Value, new FixtureAction.Play(retainedDraw)));
        var afterReveal = Observe(host);
        var trusted = new TrustedHistory(drawn, checked((ulong)admissionBefore),
            checked((ulong)beforeIdle.Header.Boundary.AdmittedThrough.Value), checked((ulong)beforeIdle.Execution.Step.Value),
            checked((ulong)idle.Execution.Step.Value));
        var observed = new HistoryTrace(initial, afterDraw, afterPrivate, afterIdle, foreignPoll, beforeAdvance,
            advance, afterQueued ?? throw new InvalidOperationException("Missing queued refresh."), afterAdvance,
            stale, afterStale, beforeReveal, afterReveal, reveal, extra);
        return (observed, trusted, advanceSequence);
    }

    private static void FinishTurn(FixtureSessionHost host, IFixtureActor actor, FixtureInstanceId kept, string prefix)
    {
        Commit(host, actor, prefix + "-main1", new FixtureAction.Advance());
        Commit(host, actor, prefix + "-combat", new FixtureAction.Advance());
        Commit(host, actor, prefix + "-main2", new FixtureAction.Advance());
        Commit(host, actor, prefix + "-retain", new FixtureAction.RetainOne(kept));
    }
}
