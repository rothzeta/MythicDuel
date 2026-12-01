using MythicDuel.Engine.FixtureContracts;
using static MythicDuel.Support.MD006T.ActorComparison;

namespace MythicDuel.Support.MD006T;

public sealed record CommandTrace(
    FixtureCommandFeedback? BeforeSubmit,
    FixtureCommandFeedback Submitted,
    FixtureCommandFeedback? QueuedPoll,
    FixtureCommandFeedback? TerminalPoll,
    FixtureCommandFeedback Retry);

public static class CommandOracle
{
    public static void CheckAdmitted(
        string label,
        FixtureCommandKey key,
        CommandTrace trace,
        FixtureCommandFeedback terminal)
    {
        Require(terminal.Key == key && terminal is FixtureCommandFeedback.Committed or FixtureCommandFeedback.Rejected,
            label, "expected a terminal receipt for the submitted key");
        var queued = new FixtureCommandFeedback.Queued(key);
        EqualReceipt(label + " before submit", null, trace.BeforeSubmit);
        EqualReceipt(label + " submit", queued, trace.Submitted);
        EqualReceipt(label + " pre-step poll", queued, trace.QueuedPoll);
        EqualReceipt(label + " post-step poll", terminal, trace.TerminalPoll);
        EqualReceipt(label + " identical retry", terminal, trace.Retry);
    }

    public static void CheckAdmissionRefusal(
        string label,
        FixtureCommandKey key,
        FixtureRejection reason,
        FixtureCommandFeedback? before,
        FixtureCommandFeedback submission,
        FixtureCommandFeedback? after)
    {
        EqualReceipt(label + " before refusal", null, before);
        EqualReceipt(label + " refused submit", new FixtureCommandFeedback.Rejected(key, reason), submission);
        EqualReceipt(label + " after refusal", null, after);
    }

    internal static void Equal(string label, CommandTrace first, CommandTrace second)
    {
        EqualReceipt(label + " before submit", first.BeforeSubmit, second.BeforeSubmit);
        EqualReceipt(label + " submit", first.Submitted, second.Submitted);
        EqualReceipt(label + " queued poll", first.QueuedPoll, second.QueuedPoll);
        EqualReceipt(label + " terminal poll", first.TerminalPoll, second.TerminalPoll);
        EqualReceipt(label + " retry", first.Retry, second.Retry);
    }
}
