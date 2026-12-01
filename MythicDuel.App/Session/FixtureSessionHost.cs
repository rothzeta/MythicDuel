using MythicDuel.App.ActorAdapter;
using MythicDuel.App.FixtureHostContract;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Checkpoints;
using Raqia.Runtime.Contracts.Commands;
using Raqia.Runtime.Contracts.Sessions;

namespace MythicDuel.App.Session;

/// <summary>Trusted access to an isolated fixture session. BindActor supplies the controller boundary.</summary>
public sealed class FixtureSessionHost : IFixtureHost, IDisposable
{
    private readonly ISessionManager manager;
    private readonly ISession session;
    private readonly FixtureActorAdapter seat1;
    private readonly FixtureActorAdapter seat2;

    internal FixtureSessionHost(ISessionManager manager, ISession session)
    {
        this.manager = manager;
        this.session = session;
        seat1 = Bind(FixtureSeat.Seat1);
        seat2 = Bind(FixtureSeat.Seat2);
    }

    public SessionInstanceId InstanceId => session.Id;

    public IFixtureActor BindActor(FixtureSeat seat) => seat switch
    {
        FixtureSeat.Seat1 => seat1,
        FixtureSeat.Seat2 => seat2,
        _ => throw new ArgumentOutOfRangeException(nameof(seat)),
    };

    public IActorCommandPort BindRawCommands(FixtureSeat seat) =>
        session.BindController(FixturePlay.ActorFor(seat), IssuerFor(seat));

    public static IssuerId IssuerFor(FixtureSeat seat) => seat switch
    {
        FixtureSeat.Seat1 => new("mythicduel.seat1"),
        FixtureSeat.Seat2 => new("mythicduel.seat2"),
        _ => throw new ArgumentOutOfRangeException(nameof(seat)),
    };

    public FixtureStepResult Step(int workLimit)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(workLimit);
        if (seat1.Refresh().Window == FixtureWindow.Terminal)
            return FixtureStepResult.DuelComplete;

        // A complete Foundation step reaches the next stable decision in this fixture.
        var result = session.Control.Advance();
        if (!result.Accepted)
            throw new InvalidOperationException(result.Refusal?.Detail ?? "Fixture step failed.");

        return seat1.Refresh().Window == FixtureWindow.Terminal
            ? FixtureStepResult.DuelComplete
            : FixtureStepResult.AwaitingInput;
    }

    public Checkpoint Capture()
    {
        var result = session.Control.RequestCheckpoint();
        return result.Checkpoint
            ?? throw new InvalidOperationException(result.Refusal?.Detail ?? "Fixture capture failed.");
    }

    public DuelPosition ReadPosition() => DuelPositionCodec.Decode(Capture().Owners.Single().Data);

    // Find the first generated key absent from the issuer's ledger.
    public FixtureCommandKey NextCommandKey(FixtureSeat seat)
    {
        var issuer = IssuerFor(seat);
        var used = Capture().Ledger.Where(entry => entry.Receipt.Key.Issuer == issuer)
            .Select(entry => entry.Receipt.Key.Command.Value).ToHashSet(StringComparer.Ordinal);
        for (long index = 1; ; index = checked(index + 1))
        {
            var key = FormattableString.Invariant($"command-{index}");
            if (!used.Contains(key))
                return new(key);
        }
    }

    public void Close()
    {
        if (session.Control.State != SessionState.Closed)
        {
            var result = manager.Close(session.Id);
            if (!result.Accepted)
                throw new InvalidOperationException(result.Refusal?.Detail ?? "Fixture close failed.");
        }

        seat1.Release();
        seat2.Release();
    }

    public void Dispose() => Close();

    private FixtureActorAdapter Bind(FixtureSeat seat) =>
        new(seat, session.Control, BindRawCommands(seat), session.OpenReader(FixturePlay.ActorFor(seat)));
}
