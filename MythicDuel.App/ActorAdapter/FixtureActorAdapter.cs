using System.Collections.Immutable;
using MythicDuel.Engine.FixtureCombat.Resolution;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.FixtureTurns;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Commands;
using Raqia.Runtime.Contracts.Projections;
using Raqia.Runtime.Contracts.Sessions;

namespace MythicDuel.App.ActorAdapter;

internal sealed class FixtureActorAdapter(
    FixtureSeat seat,
    IHostControlPort control,
    IActorCommandPort commands,
    IProjectionReader reader) : IFixtureActor
{
    public FixtureSeat Seat => seat;

    private bool IsClosed => control.State is SessionState.Closed or SessionState.Closing;

    public FixtureView Refresh()
    {
        var retained = reader.Read(FixtureProjection.Key)
            ?? throw new InvalidOperationException("The actor has no retained fixture view.");
        var captured = control.RequestCheckpoint();
        var checkpoint = captured.Checkpoint
            ?? throw new InvalidOperationException(captured.Refusal?.Detail ?? "Actor refresh requires an idle fixture boundary.");

        // Admission is visible to this issuer before the next retained publication.
        var queued = checkpoint.PendingCommands
            .Where(command => command.Actor == commands.Actor && command.Key.Issuer == commands.Issuer)
            .Select(command => new FixtureCommandFeedback.Queued(new(command.Key.Command.Value)));
        var feedback = retained.Value.OwnFeedback.Concat(queued)
            .OrderBy(receipt => receipt.Key.Value, StringComparer.Ordinal)
            .ToImmutableArray();

        return retained.Value with
        {
            Revision = new(checked((ulong)retained.ViewRevision + (ulong)feedback.Length)),
            OwnFeedback = feedback,
        };
    }

    public FixtureCommandFeedback Submit(FixtureSubmission submission)
    {
        if (IsClosed)
            return new FixtureCommandFeedback.Rejected(submission.Key, FixtureRejection.SessionClosed);

        return FixturePlay.TryEncode(submission, out var request) || FixtureTurnActions.TryEncode(submission, out request) ||
            FixtureCombatActions.TryEncode(submission, out request)
            ? Translate(commands.Submit(request))
            : new FixtureCommandFeedback.Rejected(submission.Key, FixtureRejection.InvalidSubmission);
    }

    public FixtureCommandFeedback? Poll(FixtureCommandKey key)
    {
        if (IsClosed || !Identifier.IsValid(key.Value))
            return null;

        var receipt = commands.ReadReceipt(new(key.Value));
        return receipt is null ? null : Translate(receipt);
    }

    internal void Release() => reader.Dispose();

    private static FixtureCommandFeedback Translate(CommandReceipt receipt) =>
        Translate(new(receipt.Key.Command.Value), receipt.Status, receipt.Reason?.Code);

    internal static FixtureCommandFeedback Translate(FixtureCommandKey key, CommandStatus status, string? reason) =>
        status switch
        {
            CommandStatus.Queued => new FixtureCommandFeedback.Queued(key),
            CommandStatus.Committed => new FixtureCommandFeedback.Committed(key),
            CommandStatus.Rejected or CommandStatus.NotAdmitted => new FixtureCommandFeedback.Rejected(key, reason switch
            {
                FixturePlay.WrongActor => FixtureRejection.WrongActor,
                FixturePlay.StaleDecision => FixtureRejection.StaleDecision,
                FixturePlay.IllegalChoice => FixtureRejection.IllegalChoice,
                FixturePlay.CostUnavailable => FixtureRejection.CostUnavailable,
                _ => FixtureRejection.InvalidSubmission,
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(status)),
        };
}
