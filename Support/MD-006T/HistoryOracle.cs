using MythicDuel.Engine.FixtureContracts;
using static MythicDuel.Engine.FixtureContracts.FixtureSeat;
using static MythicDuel.Support.MD006T.ActorComparison;

namespace MythicDuel.Support.MD006T;

public sealed record HistoryTrace(
    ActorPair Initial,
    ActorPair AfterDraw,
    ActorPair AfterPrivateRequest,
    ActorPair AfterIdle,
    FixtureCommandFeedback? ForeignPoll,
    ActorPair BeforeAdvance,
    CommandTrace Advance,
    ActorPair AfterAdvanceQueued,
    ActorPair AfterAdvance,
    CommandTrace Stale,
    ActorPair AfterStale,
    ActorPair BeforeReveal,
    ActorPair AfterReveal,
    CommandTrace Reveal,
    CommandTrace? ExtraRequest);

public sealed record HistoryInputs(
    FixtureCardView Seat1Retained,
    FixtureCardView LeftDraw,
    FixtureCardView RightDraw,
    FixtureCommandKey ExtraKey,
    FixtureRejection ExtraReason,
    FixtureCommandKey AdvanceKey,
    FixtureCommandKey StaleKey,
    FixtureCommandKey RevealKey);

// Values read by the trusted harness at the specified checkpoints.
public sealed record TrustedHistory(
    FixtureInstanceId DrawnIdentity,
    ulong AdmissionBeforePrivateRequest,
    ulong AdmissionAfterPrivateRequest,
    ulong CompletedBeforeIdle,
    ulong CompletedAfterIdle);

public static class HistoryOracle
{
    public static void CheckPair(HistoryInputs inputs, HistoryTrace left, HistoryTrace right)
    {
        Require(inputs.LeftDraw.Id != inputs.RightDraw.Id, "history inputs", "controlled draw IDs must differ");

        var matched = new (string Label, ActorPair Left, ActorPair Right)[]
        {
            ("initial refresh", left.Initial, right.Initial),
            ("refresh after private draw", left.AfterDraw, right.AfterDraw),
            ("refresh after extra private request", left.AfterPrivateRequest, right.AfterPrivateRequest),
            ("refresh after extra idle step", left.AfterIdle, right.AfterIdle),
            ("refresh before advance", left.BeforeAdvance, right.BeforeAdvance),
            ("refresh while advance is queued", left.AfterAdvanceQueued, right.AfterAdvanceQueued),
            ("refresh after committed advance", left.AfterAdvance, right.AfterAdvance),
            ("refresh after stale rejection", left.AfterStale, right.AfterStale),
            ("refresh before public reveal", left.BeforeReveal, right.BeforeReveal)
        };

        foreach (var (label, first, second) in matched)
        {
            CheckPairRights(label, first);
            CheckPairRights(label, second);
            EqualView(label, first.Seat1, second.Seat1);
            Require(first.Seat1.Hand.SequenceEqual([inputs.Seat1Retained]), label, "Seat1 lost its retained hand");
            foreach (var view in new[] { first.Seat1, second.Seat1 })
            {
                RequireAbsent(label, view, inputs.LeftDraw.Id.Value);
                RequireAbsent(label, view, inputs.RightDraw.Id.Value);
                RequireAbsent(label, view, inputs.ExtraKey.Value);
                RequireAbsent(label, view, inputs.RevealKey.Value);
            }
            RequireAbsent(label, first.Seat2, inputs.AdvanceKey.Value);
            RequireAbsent(label, second.Seat2, inputs.AdvanceKey.Value);
            RequireAbsent(label, first.Seat2, inputs.StaleKey.Value);
            RequireAbsent(label, second.Seat2, inputs.StaleKey.Value);
        }

        CheckPublicPlay("left public reveal", inputs.LeftDraw, left.BeforeReveal, left.AfterReveal);
        CheckPublicPlay("right public reveal", inputs.RightDraw, right.BeforeReveal, right.AfterReveal);
        RequireAbsent("left reveal", left.AfterReveal.Seat1, inputs.RightDraw.Id.Value);
        RequireAbsent("right reveal", right.AfterReveal.Seat1, inputs.LeftDraw.Id.Value);
        RequireAbsent("left reveal", left.AfterReveal.Seat1, inputs.RevealKey.Value);
        RequireAbsent("right reveal", right.AfterReveal.Seat1, inputs.RevealKey.Value);
        Require(left.AfterReveal.Seat1.Hand.SequenceEqual([inputs.Seat1Retained]) &&
                right.AfterReveal.Seat1.Hand.SequenceEqual([inputs.Seat1Retained]),
            "reveal", "Seat1 lost its retained hand");

        CheckSequence("left", inputs, inputs.LeftDraw, left);
        CheckSequence("right", inputs, inputs.RightDraw, right);
        CommandOracle.Equal("same advance", left.Advance, right.Advance);
        CommandOracle.Equal("same stale request", left.Stale, right.Stale);

        var extra = new FixtureCommandFeedback.Rejected(inputs.ExtraKey, inputs.ExtraReason);
        Require(left.ExtraRequest is null && right.ExtraRequest is not null,
            "private request", "expected one observed extra private request on the right");
        CommandOracle.CheckAdmitted("right extra request", inputs.ExtraKey, right.ExtraRequest!, extra);
        Require(!left.AfterPrivateRequest.Seat2.OwnFeedback.Any(feedback => feedback.Key == inputs.ExtraKey),
            "left owner feedback", "unexpected private command");
        Require(right.AfterPrivateRequest.Seat2.Revision != right.AfterDraw.Seat2.Revision,
            "right owner feedback", "private rejection did not change owner revision");
        Require(right.AfterPrivateRequest.Seat2.OwnFeedback.Contains(extra),
            "right owner feedback", "missing permitted private rejection");
    }

    public static void CheckTrustedDivergence(HistoryInputs inputs, TrustedHistory left, TrustedHistory right)
    {
        Require(left.DrawnIdentity == inputs.LeftDraw.Id && right.DrawnIdentity == inputs.RightDraw.Id &&
                left.DrawnIdentity != right.DrawnIdentity,
            "trusted draw", "expected different private draws");
        Require(left.AdmissionBeforePrivateRequest == right.AdmissionBeforePrivateRequest &&
                left.AdmissionAfterPrivateRequest == left.AdmissionBeforePrivateRequest &&
                right.AdmissionAfterPrivateRequest > right.AdmissionBeforePrivateRequest &&
                right.AdmissionAfterPrivateRequest - right.AdmissionBeforePrivateRequest == 1,
            "trusted admission", "expected one extra admitted private request on the right");
        Require(left.CompletedAfterIdle == left.CompletedBeforeIdle &&
                right.CompletedAfterIdle > right.CompletedBeforeIdle &&
                right.CompletedAfterIdle - right.CompletedBeforeIdle == 1,
            "trusted idle", "expected one extra completed idle step on the right");
    }

    private static void CheckSequence(
        string label,
        HistoryInputs inputs,
        FixtureCardView drawn,
        HistoryTrace trace)
    {
        Require(!trace.Initial.Seat2.Hand.Any(card => card.Id == drawn.Id) &&
                trace.AfterDraw.Seat2.Hand.Contains(drawn), label, "owner did not receive the private draw");
        var afterDraw = Seat(trace.AfterDraw.Seat2, Seat2);
        var beforeDraw = Seat(trace.Initial.Seat2, Seat2);
        Require(trace.AfterDraw.Seat2.ActiveSeat == Seat2 && trace.AfterDraw.Seat2.Window == FixtureWindow.Main1 &&
                afterDraw.HandCount == beforeDraw.HandCount + 1 && afterDraw.DeckCount == beforeDraw.DeckCount - 1,
            label, "draw did not publish the expected window and counts");
        Require(trace.AfterPrivateRequest.Seat2.Hand.Contains(drawn) && trace.BeforeAdvance.Seat2.Hand.Contains(drawn),
            label, "owner lost the retained private draw");
        Require(trace.AfterDraw.Seat2.Revision != trace.Initial.Seat2.Revision,
            label, "private draw did not change owner revision");
        EqualView(label + " private request", trace.AfterDraw.Seat1, trace.AfterPrivateRequest.Seat1);
        EqualView(label + " idle", trace.AfterPrivateRequest.Seat1, trace.AfterIdle.Seat1);
        EqualView(label + " idle owner", trace.AfterPrivateRequest.Seat2, trace.AfterIdle.Seat2);
        EqualReceipt(label + " foreign poll", null, trace.ForeignPoll);

        var awaiting = trace.AfterAdvanceQueued.Seat1;
        var committed = trace.AfterAdvance.Seat1;
        var queued = new FixtureCommandFeedback.Queued(inputs.AdvanceKey);
        var done = new FixtureCommandFeedback.Committed(inputs.AdvanceKey);
        CommandOracle.CheckAdmitted(label + " advance", inputs.AdvanceKey, trace.Advance, done);
        CommandOracle.CheckAdmitted(label + " reveal", inputs.RevealKey, trace.Reveal,
            new FixtureCommandFeedback.Committed(inputs.RevealKey));
        Require(trace.AfterReveal.Seat2.OwnFeedback.Contains(new FixtureCommandFeedback.Committed(inputs.RevealKey)),
            label, "owner did not receive committed play feedback");
        EqualView(label + " opponent during queued advance", trace.BeforeAdvance.Seat2, trace.AfterAdvanceQueued.Seat2);
        var preSubmit = trace.BeforeAdvance.Seat1;
        EqualView(label + " while queued", preSubmit, awaiting with
        {
            Revision = preSubmit.Revision,
            OwnFeedback = preSubmit.OwnFeedback
        });
        Require(awaiting.OwnFeedback.Contains(queued) && committed.OwnFeedback.Contains(done),
            label, "queued or committed refresh lost own feedback");
        Require(awaiting.ActiveSeat == Seat1 && awaiting.Window == FixtureWindow.Main1 &&
                awaiting.RequiredActor == Seat1 && awaiting.Decision!.Candidates
                    .Any(candidate => candidate.Action is FixtureAction.Advance && candidate.Cost == default),
            label, "queued advance lost its Main1 decision");
        Require(committed.ActiveSeat == Seat1 && committed.Turn == awaiting.Turn &&
                committed.Window == FixtureWindow.Combat && committed.RequiredActor == Seat1 &&
                committed.Decision!.Token != awaiting.Decision!.Token && committed.Revision != awaiting.Revision,
            label, "committed advance did not publish a fresh Combat decision");

        DefenseOracle.CheckRefusal(label + " stale", trace.AfterAdvance, trace.AfterStale,
            Seat1, inputs.StaleKey, FixtureRejection.StaleDecision, trace.Stale);
    }

    private static void CheckPublicPlay(string label, FixtureCardView card, ActorPair before, ActorPair after)
    {
        CheckPairRights(label, after);
        var ownerBefore = Seat(before.Seat1, Seat2);
        var ownerAfter = Seat(after.Seat1, Seat2);
        Require(before.Seat2.ActiveSeat == Seat2 && before.Seat2.Window == FixtureWindow.Main1 &&
                before.Seat2.RequiredActor == Seat2 && before.Seat2.Hand.Contains(card) &&
                before.Seat2.Decision!.Candidates.Any(candidate =>
                    candidate.Action == new FixtureAction.Play(card.Id) &&
                    candidate.Cost == new FixtureCost(card.OfferingCost, 0, 0)),
            label, "owner lost its playable private identity");
        RequireAbsent(label, before.Seat1, card.Id.Value);
        Require(after.Seat2.Turn == before.Seat2.Turn && after.Seat2.ActiveSeat == Seat2 &&
                after.Seat2.Window == FixtureWindow.Main1 && after.Seat2.RequiredActor == Seat2 &&
                after.Seat2.Decision!.Candidates.All(candidate => candidate.Action != new FixtureAction.Play(card.Id)),
            label, "play did not publish the next Main1 choices");
        Require(after.Seat1.Revision != before.Seat1.Revision && after.Seat2.Revision != before.Seat2.Revision,
            label, "reveal did not change local revisions for both actors");
        Require(ownerAfter.Battlefield.Count(being => being.Card.Id == card.Id) == 1 &&
                ownerAfter.Battlefield.Contains(new FixtureBeingView(card, 0, false)) &&
                !after.Seat2.Hand.Any(item => item.Id == card.Id),
            label, "expected drawn identity once on public Battlefield and gone from own hand");
        Require(ownerAfter.HandCount == ownerBefore.HandCount - 1 && ownerAfter.DeckCount == ownerBefore.DeckCount &&
                ownerAfter.Resources.Offerings == ownerBefore.Resources.Offerings - card.OfferingCost &&
                ownerAfter.Resources.Memory == ownerBefore.Resources.Memory &&
                ownerAfter.Resources.Presence == ownerBefore.Resources.Presence + 1,
            label, "play hand count, deck count or payment differs");
    }

    private static void CheckPairRights(string label, ActorPair pair)
    {
        RequireRights(label, pair.Seat1, Seat1);
        RequireRights(label, pair.Seat2, Seat2);
        SharedView(label, pair.Seat1, pair.Seat2);
    }
}
