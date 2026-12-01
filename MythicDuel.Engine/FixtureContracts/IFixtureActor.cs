namespace MythicDuel.Engine.FixtureContracts;

// Use a fresh actor-local key for each new attempt. Reuse it for identical retries.
public readonly record struct FixtureCommandKey(string Value);

// Tracks changes to the permitted view for this actor.
public readonly record struct FixtureViewRevision(ulong Value);

public sealed record FixtureSubmission(
    FixtureCommandKey Key,
    FixtureDecisionToken Token,
    FixtureAction Action);

public enum FixtureRejection
{
    InvalidSubmission,
    WrongActor,
    StaleDecision,
    IllegalChoice,
    CostUnavailable,
    SessionClosed,
}

public abstract record FixtureCommandFeedback
{
    private FixtureCommandFeedback(FixtureCommandKey key) => Key = key;

    public FixtureCommandKey Key { get; }

    public sealed record Queued(FixtureCommandKey Key) : FixtureCommandFeedback(Key);
    public sealed record Committed(FixtureCommandKey Key) : FixtureCommandFeedback(Key);
    public sealed record Rejected(FixtureCommandKey Key, FixtureRejection Reason) : FixtureCommandFeedback(Key);
}

public interface IFixtureActor
{
    FixtureSeat Seat { get; }

    FixtureView Refresh();

    FixtureCommandFeedback Submit(FixtureSubmission submission);

    // Return null for unknown or unavailable keys.
    FixtureCommandFeedback? Poll(FixtureCommandKey key);
}
