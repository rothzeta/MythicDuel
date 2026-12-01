using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MythicDuel.App.ActorAdapter;
using MythicDuel.App.FixtureHostContract;
using MythicDuel.Engine.FixtureCombat.Resolution;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.FixtureTurns;
using MythicDuel.Engine.Session;
using Raqia.Kernel;
using Raqia.Runtime.Commands;
using Raqia.Runtime.Content;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Actions;
using Raqia.Runtime.Contracts.Checkpoints;
using Raqia.Runtime.Contracts.Commands;
using Raqia.Runtime.Operations;
using Raqia.Runtime.Randomness;
using Raqia.Runtime.Scheduling;
using Raqia.Runtime.Sessions;

namespace MythicDuel.App.Session;

/// <summary>Owns the fixed authoritative fixture composition and its live sessions.</summary>
public sealed class FixtureSessionApplication : IFixtureHostFactory, IDisposable
{
    private const int CheckpointVersion = 1;
    private const string RuntimeTarget = "net10.0";
    private readonly string packageDirectory;
    private readonly LifetimeScope application;
    private readonly SessionManager sessions;

    public FixtureSessionApplication(string packageDirectory)
    {
        this.packageDirectory = NormalizeDirectory(packageDirectory);
        FixtureSetup? selected = null;
        var plugin = DuelOwner.Register(() => selected ?? throw new InvalidOperationException("Missing compiled fixture setup."));
        var schema = new ContentSchema<FixtureSetup>(FixtureSetup.Kind, FixtureSetup.ContractVersion,
            FixtureSetup.DocumentVersion, ParseSetup, setup => setup.Encode());
        var built = RuntimeComposition.Build([plugin], [new(DuelOwner.PluginId, [new("fixture")])],
            [], [DuelOwner.OwnerId], BuildIdentity(), new([this.packageDirectory], [schema]));
        var composition = built.Composition ?? throw new InvalidOperationException(
            $"Fixture composition failed: {string.Join(", ", built.KernelDiagnostics)} " +
            $"{string.Join(", ", built.ScheduleDiagnostics)} {string.Join(", ", built.PackageDiagnostics)} " +
            $"{string.Join(", ", built.ContentDiagnostics)}");

        Setup = selected = composition.Definitions.Find<FixtureSetup>(
            new(FixtureSetup.Kind, FixtureSetup.DefinitionId))?.Value
            ?? throw new InvalidOperationException("The package must define the duel fixture setup.");
        Identity = composition.Identity;
        application = composition.OpenApplicationScope();
        sessions = new(composition, application, BuildSession);
    }

    public FixtureSetup Setup { get; }

    public CompositionIdentity Identity { get; }

    public FixtureSessionHost Create(FixtureHostOptions options)
    {
        if (!StringComparer.Ordinal.Equals(packageDirectory, NormalizeDirectory(options.PackageDirectory)))
            throw new ArgumentException("The session must use the application's selected package.", nameof(options));

        return Open(sessions.Create(new(new(options.Seed))));
    }

    IFixtureHost IFixtureHostFactory.Create(FixtureHostOptions options) => Create(options);

    public FixtureSessionHost Restore(Checkpoint checkpoint)
    {
        ArgumentNullException.ThrowIfNull(checkpoint);
        if (checkpoint.Header.FormatVersion != CheckpointVersion ||
            !checkpoint.HasRuntimeCommandState || checkpoint.ProjectionPublication is null)
            throw new ArgumentException("Expected a fixture checkpoint with runtime command and projection state.", nameof(checkpoint));

        return Open(sessions.Restore(checkpoint));
    }

    public void Dispose()
    {
        try
        {
            sessions.Dispose();
        }
        finally
        {
            application.Dispose();
        }
    }

    private FixtureSessionHost Open(Raqia.Runtime.Contracts.Sessions.SessionResult result) =>
        result.Session is { } session
            ? new(sessions, session)
            : throw new InvalidOperationException(string.Join(", ", result.Failures.Select(reason =>
                $"{reason.Code}: {reason.Detail}")));

    private SessionCandidate BuildSession(
        LifetimeScope scope,
        Raqia.Runtime.Contracts.Sessions.SessionOptions? options,
        Checkpoint? checkpoint)
    {
        var owner = scope.Resolve(DuelOwner.Capability);
        var random = new Pcg32RandomProvider();
        var operations = checkpoint is null
            ? new SessionOperations(options!.Seed, [OwnerState.Register(owner, owner.CreatePosition())], random)
            : RestoreOperations(owner, checkpoint, random);
        var completedStep = checkpoint?.Execution.Step ?? default;
        var decisionBoundary = operations.Revision;
        var handlers = FixtureTurnActions.Handlers(owner).Add(new FixturePlay(owner, Setup))
            .AddRange(FixtureCombatActions.Handlers(owner, Setup))
            .Select(handler => new PublishedDecisionHandler(handler, () => decisionBoundary));
        var services = new SessionServices(
            (stage, step) =>
            {
                if (stage == StepStage.CommandBatch)
                    decisionBoundary = operations.Revision;
                if (stage == StepStage.StableBoundary)
                    completedStep = step;
            },
            (_, _) => throw new InvalidOperationException("The fixture has no scheduled domain system."),
            () =>
            {
                var snapshot = operations.Capture();
                return new(new(new(CheckpointVersion, new(completedStep, snapshot.Revision, default)),
                    Identity, new(completedStep, snapshot.Revision, new(1), 0), snapshot.Owners,
                    snapshot.Counters, snapshot.RandomStreams, [], [], snapshot.Work, snapshot.UndeliveredFacts), null);
            },
            (_, _) => throw new InvalidOperationException("The fixture command provider is required."),
            _ => throw new InvalidOperationException("The fixture projection provider is required."),
            actor => new FixtureCatalog(actor, CurrentPosition, Setup))
        {
            Operations = operations,
            Commands = new(handlers, (_, reason) => reason, ValidateAdmission),
            Projection = FixtureProjection.Create(owner, Setup),
        };
        return new(services, []);

        DuelPosition CurrentPosition() => DuelPositionCodec.Decode(operations.Capture().Owners.Single().Data);

        Reason? ValidateAdmission(ActorId actor, IssuerId issuer, CommandRequest _)
        {
            if (!IsFixtureBinding(actor, issuer))
                return new("duel.invalid-issuer", "The command issuer does not match the fixture seat.");
            return CurrentPosition().Window == FixtureWindow.Terminal
                ? new(FixturePlay.IllegalChoice, "The fixture duel is complete.")
                : null;
        }
    }

    private static SessionOperations RestoreOperations(DuelOwner owner, Checkpoint checkpoint, Pcg32RandomProvider random)
    {
        if (!checkpoint.Work.IsEmpty || checkpoint.Ledger.Any(entry =>
                !IsFixtureBinding(entry.Actor, entry.Receipt.Key.Issuer)))
            throw new ArgumentException("Checkpoint contains work or issuers outside this fixture composition.");

        return SessionOperations.Restore(checkpoint,
            [OwnerState.Restore(owner, checkpoint.Owners.Single())], random);
    }

    private static bool IsFixtureBinding(ActorId actor, IssuerId issuer) =>
        actor == FixturePlay.ActorFor(FixtureSeat.Seat1) && issuer == FixtureSessionHost.IssuerFor(FixtureSeat.Seat1) ||
        actor == FixturePlay.ActorFor(FixtureSeat.Seat2) && issuer == FixtureSessionHost.IssuerFor(FixtureSeat.Seat2);

    private static DefinitionParseResult<FixtureSetup> ParseSetup(JsonElement document)
    {
        try
        {
            return DefinitionParseResult<FixtureSetup>.Accept(FixtureSetup.Parse(document));
        }
        catch (Exception error) when (error is JsonException or ArgumentException)
        {
            return DefinitionParseResult<FixtureSetup>.Reject("duel.invalid-setup", "setup", error.Message);
        }
    }

    private static CompositionIdentity BuildIdentity()
    {
        var assemblies = new[]
        {
            typeof(FixtureSessionApplication).Assembly,
            typeof(DuelOwner).Assembly,
            typeof(RuntimeComposition).Assembly,
            typeof(Checkpoint).Assembly,
            typeof(LifetimeScope).Assembly,
        };
        var inputs = assemblies.Select(assembly =>
            Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly.Location)))).Concat(
        [
            FixtureSetup.Kind,
            FixtureSetup.ContractVersion,
            DuelPositionCodec.Schema.Value,
            FixturePlay.ActionId.Value,
            FormattableString.Invariant($"action-v{FixturePlay.PayloadVersion}"),
            FixtureTurnActions.AdvanceId.Value,
            FixtureTurnActions.RetainId.Value,
            FormattableString.Invariant($"turn-actions-v{FixtureTurnActions.PayloadVersion}"),
            FixtureCombatActions.AttackId.Value,
            FixtureCombatActions.DefendId.Value,
            FormattableString.Invariant($"combat-actions-v{FixtureCombatActions.PayloadVersion}"),
            FixtureCombatFacts.Schema.Value,
            FixtureProjection.Key.Id.Value,
            FormattableString.Invariant($"projection-v{FixtureProjection.Key.SchemaVersion}"),
            new Pcg32RandomProvider().Algorithm.ToString(),
            FormattableString.Invariant($"limits:{FixtureSetup.HandLimit},{FixtureSetup.PresenceLimit},{FixtureSetup.OfferingLimit},{FixtureSetup.StandardAssaultLimit},{FixtureSetup.ShrineCount},{FixtureSetup.ShrineVitality}"),
        ]);
        var baseline = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', inputs)));
        return new(Convert.ToHexString(baseline), RuntimeTarget);
    }

    private static string NormalizeDirectory(string directory) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));

    private sealed class FixtureCatalog(ActorId actor, Func<DuelPosition> position, FixtureSetup setup) : IActionCatalog
    {
        public ActorId Actor => actor;

        public ImmutableArray<ActionDescriptor> Actions { get; } =
            [.. FixtureTurnActions.Descriptors.Concat(FixtureCombatActions.Descriptors)
                .OrderBy(descriptor => descriptor.Id.Value, StringComparer.Ordinal)];

        public ActionAvailability? Evaluate(ActionId action)
        {
            if (!Actions.Any(descriptor => descriptor.Id == action))
                return null;

            var seat = actor == FixturePlay.ActorFor(FixtureSeat.Seat1) ? FixtureSeat.Seat1 : FixtureSeat.Seat2;
            var candidates = FixtureTurnActions.Candidates(setup, position(), seat);
            var available = candidates.Any(candidate => candidate.Action switch
            {
                FixtureAction.Play => action == FixturePlay.ActionId,
                FixtureAction.Advance => action == FixtureTurnActions.AdvanceId,
                FixtureAction.RetainOne or FixtureAction.RetainNone => action == FixtureTurnActions.RetainId,
                FixtureAction.DeclareAttack => action == FixtureCombatActions.AttackId,
                FixtureAction.Block or FixtureAction.PassBlock => action == FixtureCombatActions.DefendId,
                _ => false,
            });
            return new(action, available, []);
        }
    }
}
