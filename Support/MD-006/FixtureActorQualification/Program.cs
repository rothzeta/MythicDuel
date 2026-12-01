using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using MythicDuel.Support.MD006T;
using Raqia.Runtime.Checkpoints;
using Raqia.Runtime.Contracts.Checkpoints;

namespace MythicDuel.Support.MD006;

internal static partial class Program
{
    private const string Package = "content/fixture";
    private const FixtureSeat First = FixtureSeat.Seat1;
    private const FixtureSeat Second = FixtureSeat.Seat2;

    private static void Main()
    {
        using var application = new FixtureSessionApplication(Package);
        using var seed = application.Create(new(Package, 123));
        var baseline = seed.Capture();
        var dealt = seed.ReadPosition();
        Console.WriteLine($"Authoritative composition {application.Identity.AuthoritativeHash}.");
        CheckHistories(application, baseline, dealt);
        CheckDefense(application, baseline, dealt);
        CheckLifetimes(application, baseline, dealt);
        Console.WriteLine("Live fixture actor qualification passed.");
    }

    private static ActorPair Observe(FixtureSessionHost host) =>
        new(host.BindActor(First).Refresh(), host.BindActor(Second).Refresh());

    private static FixtureSessionHost RestorePosition(FixtureSessionApplication application, Checkpoint baseline, DuelPosition position) =>
        application.Restore(baseline with
        {
            Owners = [baseline.Owners.Single() with { Data = DuelPositionCodec.Encode(position) }],
        });

    private static CommandTrace Trace(
        FixtureSessionHost host,
        IFixtureActor actor,
        FixtureSubmission request,
        Action? afterQueue = null,
        FixtureStepResult result = FixtureStepResult.AwaitingInput)
    {
        var before = actor.Poll(request.Key);
        var submitted = actor.Submit(request);
        var queued = actor.Poll(request.Key);
        afterQueue?.Invoke();
        Require(host.Step(1) == result, $"Expected {result} after {request.Key.Value}.");
        return new(before, submitted, queued, actor.Poll(request.Key), actor.Submit(request with { }));
    }

    private static FixtureSubmission Request(
        IFixtureActor actor, string key, FixtureAction action, FixtureDecisionToken? token = null) =>
        new(new(key), token ?? actor.Refresh().Decision?.Token ??
            throw new InvalidOperationException($"Missing decision for {actor.Seat}."), action);

    private static void Commit(FixtureSessionHost host, IFixtureActor actor, string key, FixtureAction action)
    {
        var request = Request(actor, key, action);
        CommandOracle.CheckAdmitted(key, request.Key, Trace(host, actor, request), new FixtureCommandFeedback.Committed(request.Key));
    }

    private static bool SameWorld(Checkpoint left, Checkpoint right) =>
        left.Execution.Revision == right.Execution.Revision && left.Owners.SequenceEqual(right.Owners) &&
        left.RandomStreams.SequenceEqual(right.RandomStreams) && left.Counters.SequenceEqual(right.Counters) &&
        left.Work.SequenceEqual(right.Work) && left.UndeliveredFacts.SequenceEqual(right.UndeliveredFacts);

    private static bool SameCapture(Checkpoint left, Checkpoint right) =>
        CheckpointCodec.Encode(left).AsSpan().SequenceEqual(CheckpointCodec.Encode(right));

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
