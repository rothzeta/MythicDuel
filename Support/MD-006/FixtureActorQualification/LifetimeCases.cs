using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureCombat.Resolution;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using MythicDuel.Support.MD006T;
using Raqia.Runtime.Contracts.Checkpoints;
using Raqia.Runtime.Contracts.Commands;

namespace MythicDuel.Support.MD006;

internal static partial class Program
{
    private static void CheckLifetimes(FixtureSessionApplication app, Checkpoint baseline, DuelPosition dealt)
    {
        using var source = RestorePosition(app, baseline, PrepareDefense(dealt));
        using var incumbent = app.Create(new(Package, 123));
        var token = EnterPending(source);
        var saved = source.Capture();
        var incumbentBefore = incumbent.Capture();
        var bound = source.BindActor(Second);
        var held = bound.Refresh();
        var heldCapture = ActorComparison.Capture(held);
        var offer = held.Decision!.Candidates[0].Action;
        var submission = Request(bound, "lifetime-decision", offer);
        source.Close();
        CommandOracle.CheckAdmissionRefusal("closed session after listing", submission.Key, FixtureRejection.SessionClosed,
            bound.Poll(submission.Key), bound.Submit(submission), bound.Poll(submission.Key));
        ActorComparison.EqualReceipt("closed old receipt", null, bound.Poll(new("defender-own-feedback")));
        ExpectClosedRefresh(bound);

        using var replacement = app.Restore(saved);
        var live = replacement.BindActor(Second);
        Require(replacement.InstanceId != source.InstanceId && live.Refresh().Decision?.Token == token &&
            SameCapture(incumbentBefore, incumbent.Capture()) && SameCapture(saved, replacement.Capture()),
            "Closure and a stale port must preserve the separate live incumbent and replacement.");

        var viewWasRead = ReadConsumerView(live);
        var beforeQueue = Observe(replacement);
        Require(viewWasRead == beforeQueue.Seat2.Revision && SameCapture(saved, replacement.Capture()),
            "A scoped consumer read must leave the same live duel usable.");
        CheckQueuedRestore(app, replacement, live, submission, beforeQueue);
        ActorComparison.EqualCapture("held snapshot after closure and other work", heldCapture, ActorComparison.Capture(held));
        ActorComparison.EqualReceipt("closed port cannot see replacement reply", null, bound.Poll(submission.Key));
        Require(SameCapture(incumbentBefore, incumbent.Capture()), "Replacement commands cannot reach the incumbent.");
        Console.WriteLine($"Closed session {source.InstanceId.Value} refused its listed {token.Value} reply. " +
            $"Replacement {replacement.InstanceId.Value} resolved it; separate session {incumbent.InstanceId.Value} stayed intact.");
        Console.WriteLine("Held view stayed immutable and dropping a scoped consumer view left the duel usable.");
        CheckScheduledReply(app, saved);
    }

    private static void CheckScheduledReply(FixtureSessionApplication app, Checkpoint pending)
    {
        using var host = app.Restore(pending);
        var defender = host.BindActor(Second);
        var reply = Request(defender, "scheduled-defense", new FixtureAction.PassBlock());
        var raw = host.BindRawCommands(Second);
        var due = pending.Execution.Step.Value + 2;
        var encoded = FixtureCombatActions.TryEncode(reply, out var request)
            ? request
            : throw new InvalidOperationException("Expected an encodable fixture reply.");
        Require(raw.Submit(encoded with { Schedule = new(new(due)) }).Status == CommandStatus.Queued,
            "Trusted future reply must queue.");
        var before = Observe(host);
        var captured = host.Capture();
        Require(before.Seat2.OwnFeedback.Contains(new FixtureCommandFeedback.Queued(reply.Key)) &&
            host.Step(1) == FixtureStepResult.AwaitingInput && SameWorld(captured, host.Capture()),
            "An idle step before the scheduled reply is due must keep the pending world intact.");
        EqualPair("scheduled receipt across retained publication", before, Observe(host));
        Require(host.Step(1) == FixtureStepResult.AwaitingInput &&
            defender.Poll(reply.Key) == new FixtureCommandFeedback.Committed(reply.Key),
            "The scheduled reply must resolve at its due step.");
        Console.WriteLine("A future queued reply crossed a retained publication with identical actor views and resolved at its due step.");
    }

    private static FixtureViewRevision ReadConsumerView(IFixtureActor actor)
    {
        var scoped = actor.Refresh();
        return scoped.Revision;
    }

    private static void ExpectClosedRefresh(IFixtureActor actor)
    {
        try
        {
            actor.Refresh();
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        throw new InvalidOperationException("A closed bound actor must refuse refresh.");
    }

    private static void CheckQueuedRestore(
        FixtureSessionApplication app, FixtureSessionHost host, IFixtureActor actor, FixtureSubmission submission, ActorPair before)
    {
        Checkpoint? resumed = null;
        var queuedReceipt = new FixtureCommandFeedback.Queued(submission.Key);
        var committed = new FixtureCommandFeedback.Committed(submission.Key);
        var trace = Trace(host, actor, submission, () =>
        {
            var withQueue = host.Capture();
            var queued = Observe(host);
            Require(queued.Seat2.OwnFeedback.Contains(queuedReceipt) && queued.Seat2.Revision.Value > before.Seat2.Revision.Value,
                "Idle refresh must show the owning actor's admitted key before the host step.");
            ActorComparison.EqualView("foreign queued receipt absent", before.Seat1, queued.Seat1);
            EqualPair("repeated queued read", queued, Observe(host));
            Require(SameCapture(withQueue, host.Capture()), "Queued refresh must not change the checkpoint.");

            using var restored = app.Restore(withQueue);
            var issuer = restored.BindActor(Second);
            EqualPair("restored queued views", queued, Observe(restored));
            Require(SameCapture(withQueue, restored.Capture()) && issuer.Poll(submission.Key) == queuedReceipt &&
                issuer.Submit(submission with { }) == queuedReceipt, "Restore must read the same outstanding command from the ledger.");
            Require(restored.Step(1) == FixtureStepResult.AwaitingInput && issuer.Poll(submission.Key) == committed,
                "Restored pending reply must commit once.");
            resumed = restored.Capture();
        });
        CommandOracle.CheckAdmitted("usable replacement", submission.Key, trace, committed);
        Require(resumed is not null && SameCapture(resumed, host.Capture()), "Queued restore and uninterrupted reply must match exactly.");
        Console.WriteLine("Queued Refresh, Poll and identical retry matched after in-memory restore. The next step committed once in both sessions.");
    }
}
