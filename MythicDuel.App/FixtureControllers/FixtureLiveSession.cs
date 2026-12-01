using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.Bots.FixtureRanking;
using MythicDuel.Engine.FixtureContracts;

namespace MythicDuel.App.FixtureControllers;

public sealed record FixtureCommandAttempt(
    FixtureSeat Seat, FixtureSubmission Submission, FixtureCommandFeedback Feedback);

public sealed record FixtureCommandStep(
    FixtureSeat Seat, FixtureStepResult Result, FixtureCommandFeedback Feedback);

/// <summary>Drives an existing fixture host from one serial caller at idle boundaries.</summary>
public sealed class FixtureLiveSession
{
    private readonly FixtureSessionHost host;
    private readonly IFixtureActor seat1;
    private readonly IFixtureActor seat2;
    private (IFixtureActor Actor, FixtureCommandKey Key)? pending;

    public FixtureLiveSession(FixtureSessionHost host)
    {
        this.host = host;
        seat1 = host.BindActor(FixtureSeat.Seat1);
        seat2 = host.BindActor(FixtureSeat.Seat2);
        RecoverPending();
    }

    public bool HasPendingCommand => pending.HasValue;

    public FixtureView Refresh(FixtureSeat seat) => ActorFor(seat).Refresh();

    public FixtureCommandFeedback? Poll(FixtureSeat seat, FixtureCommandKey key) => ActorFor(seat).Poll(key);

    // Keep the presented token with delayed input so the actor can reject stale choices.
    public FixtureCommandAttempt? SubmitChoice(FixtureSeat seat, FixtureDecisionToken token, FixtureAction action) =>
        pending.HasValue ? null : Submit(ActorFor(seat), token, action);

    public FixtureCommandAttempt? SubmitRanked(FixtureSeat seat)
    {
        if (pending.HasValue)
            return null;

        var actor = ActorFor(seat);
        var view = actor.Refresh();
        var candidate = FixturePolicy.Choose(view);
        return candidate is null ? null : Submit(actor, view.Decision!.Token, candidate.Action);
    }

    // An idle call without a submitted command leaves the current decision pending.
    public FixtureCommandStep? Advance(int workLimit)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(workLimit);
        if (pending is not { } current)
            return null;

        var result = host.Step(workLimit);
        var feedback = current.Actor.Poll(current.Key)
            ?? throw new InvalidOperationException("The queued fixture command lost its receipt.");
        if (feedback is not FixtureCommandFeedback.Queued)
            pending = null;

        return new(current.Actor.Seat, result, feedback);
    }

    private FixtureCommandAttempt Submit(IFixtureActor actor, FixtureDecisionToken token, FixtureAction action)
    {
        var submission = new FixtureSubmission(host.NextCommandKey(actor.Seat), token, action);
        var feedback = actor.Submit(submission);
        if (feedback is FixtureCommandFeedback.Queued)
            pending = (actor, submission.Key);

        return new(actor.Seat, submission, feedback);
    }

    private void RecoverPending()
    {
        // A restored command batch is already owned by the host. Follow its receipt without submitting again.
        foreach (var actor in new[] { seat1, seat2 })
        {
            if (actor.Refresh().OwnFeedback.OfType<FixtureCommandFeedback.Queued>().FirstOrDefault() is { } queued)
            {
                pending = (actor, queued.Key);
                return;
            }
        }
    }

    private IFixtureActor ActorFor(FixtureSeat seat) => seat switch
    {
        FixtureSeat.Seat1 => seat1,
        FixtureSeat.Seat2 => seat2,
        _ => throw new ArgumentOutOfRangeException(nameof(seat)),
    };
}
