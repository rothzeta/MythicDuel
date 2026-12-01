using System.Collections.Immutable;
using System.Text.Json;
using Raqia.Kernel;
using Raqia.Runtime.Commands;
using Raqia.Runtime.Content;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Actions;
using Raqia.Runtime.Contracts.Commands;
using Raqia.Runtime.Contracts.Operations;
using Raqia.Runtime.Contracts.Owners;
using Raqia.Runtime.Contracts.Projections;
using Raqia.Runtime.Contracts.Sessions;
using Raqia.Runtime.Operations;
using Raqia.Runtime.Projections;
using Raqia.Runtime.Scheduling;
using Raqia.Runtime.Sessions;

namespace MythicDuel.GodotHost;

internal static class ProbeSession
{
    private const string PackageId = "mythicduel.probe";
    private const string Version = "1.0.0";
    private const int InitialTotal = 3;

    private static readonly DefinitionKey Definition = new("mythicduel.probe-counter", "counter-bonus");
    private static readonly ActorId Actor = new("probe.actor");
    private static readonly ActionId Add = new("probe.add-package-value");
    private static readonly SchemaId Added = new("probe.counter-added");
    private static readonly ProjectionKey<Counter> View = new(new("probe.counter-view"));
    private static readonly ExclusiveCapability<CounterOwner> Owner = new("probe.owner");
    private static readonly ContentSchema<CounterBonus> Schema = new(Definition.Kind, Version, 1,
        ParseBonus, bonus => CanonicalPayload.CopyOf([bonus.Amount]));

    internal static void Run(string packageRoot, Action<string> log)
    {
        var plugin = PluginDescriptor.Define(PackageId, Version, registration =>
            registration.Provide(Owner, ScopeKind.Session, _ => new CounterOwner()));
        var result = RuntimeComposition.Build([plugin], [], [], [CounterOwner.Id], new("md-002-probe-v1", "net10.0"),
            new([packageRoot], [Schema], new Dictionary<string, string> { [PackageId] = Version }));
        var composition = result.Composition ?? throw new InvalidOperationException(
            $"Composition failed for {packageRoot}: {string.Join(", ", result.KernelDiagnostics)} " +
            $"{string.Join(", ", result.ScheduleDiagnostics)} {string.Join(", ", result.PackageDiagnostics)} " +
            $"{string.Join(", ", result.ContentDiagnostics)}");
        var definition = composition.Definitions.Find<CounterBonus>(Definition) ??
            throw new InvalidOperationException($"Definition {Definition} is missing from {packageRoot}.");
        var manifestPath = Path.Combine(packageRoot, PackageManifestLoader.ManifestFileName);
        var definitionPath = Path.Combine(packageRoot, definition.Origin.RelativePath);
        log($"disk package={definition.Origin.PackageId}@{Version} manifest={manifestPath} " +
            $"definition={definitionPath} amount={definition.Value.Amount} " +
            $"composition={composition.Identity.AuthoritativeHash}");

        using var application = composition.OpenApplicationScope();
        SessionOperations? operations = null;
        using var manager = new SessionManager(composition, application, (scope, options, _) =>
        {
            var owner = scope.Resolve(Owner);
            operations = new SessionOperations(options!.Seed, [OwnerState.Register(owner, new Counter(InitialTotal))]);
            return new(new SessionServices(
                (_, _) => { },
                (_, _) => throw new NotSupportedException(),
                () => throw new NotSupportedException(),
                (_, _) => throw new NotSupportedException(),
                _ => throw new NotSupportedException(),
                actor => new Catalog(actor))
            {
                Operations = operations,
                Commands = new([new AddBonus(owner, definition.Value)], (_, reason) => reason),
                Projection = RetainedProjection.Create(View, [Actor], owner, (_, state, _) => state,
                    EqualityComparer<Counter>.Default),
            }, []);
        });

        var created = manager.Create(new(new(7)));
        var session = created.Session ?? throw new InvalidOperationException(string.Join(", ", created.Failures));
        Require(session.Control.State == SessionState.Paused, "A new session must be paused.");
        var action = session.OpenCatalog(Actor).Actions.Single();
        Require(action.Id == Add, $"Expected the registered action {Add}; received {action.Id}.");
        log($"created session={session.Id.Value} seed=7 state={session.Control.State} action={action.Id}");

        using var reader = session.OpenReader(Actor);
        var before = reader.Read(View) ?? throw new InvalidOperationException("Initial view is unavailable.");
        Require(before.Value.Total == InitialTotal && before.Boundary.Step.Value == 0,
            "The initial step and counter are invalid.");

        var port = session.BindController(Actor, new("probe.controller"));
        var request = new CommandRequest(new("apply-bonus"), Add, 1, CanonicalPayload.Empty, default, default);
        var queued = port.Submit(request);
        Require(queued.Status == CommandStatus.Queued && queued.Sequence is not null && queued.Revision is null,
            $"Expected an admitted command; received {queued}.");
        log($"admission status={queued.Status} key={queued.Key.Issuer}/{queued.Key.Command} " +
            $"sequence={queued.Sequence?.Value}");
        Require(reader.Read(View) == before, "Admission changed the retained view before advance.");

        var advanced = session.Control.Advance();
        Require(advanced.Accepted && advanced.State == SessionState.Paused, $"Advance failed: {advanced}.");
        var committed = port.ReadReceipt(request.Id) ?? throw new InvalidOperationException("Receipt is unavailable.");
        var snapshot = operations!.Capture();
        Require(committed.Status == CommandStatus.Committed && committed.Key == queued.Key &&
            committed.Sequence == queued.Sequence && committed.Revision == snapshot.Revision,
            $"Expected a committed receipt for the admitted command; received {committed}.");

        var expected = InitialTotal + definition.Value.Amount;
        var fact = snapshot.UndeliveredFacts.Single();
        Require(fact.Kind == Added && fact.Payload.Length == 1 && fact.Payload.Span[0] == expected,
            $"The committed operation did not record total {expected}.");
        log($"advance accepted={advanced.Accepted} state={advanced.State} commit={committed.Status} " +
            $"key={committed.Key.Issuer}/{committed.Key.Command} sequence={committed.Sequence?.Value} " +
            $"world_revision={committed.Revision?.Value} fact={fact.Kind} committed_total={fact.Payload.Span[0]}");

        var after = reader.Read(View) ?? throw new InvalidOperationException("Committed view is unavailable.");
        Require(after.Value.Total == expected && after.ViewRevision > before.ViewRevision &&
            after.Boundary.Step.Value == 1 && before.Value.Total == InitialTotal,
            "A single step must publish the definition's effect and preserve the old view.");
        var closed = manager.Close(session.Id);
        Require(closed.Accepted && closed.State == SessionState.Closed && manager.Find(session.Id) is null,
            $"Session did not close: {closed}.");
        Require(before.Value.Total == InitialTotal, "Session closure changed the previous view.");
        log($"view step={before.Boundary.Step.Value}->{after.Boundary.Step.Value} " +
            $"revision={before.ViewRevision}->{after.ViewRevision} total={InitialTotal}->{after.Value.Total} " +
            $"old_view={before.Value.Total} close={closed.State}");
    }

    private static DefinitionParseResult<CounterBonus> ParseBonus(JsonElement document)
    {
        if (!document.TryGetProperty("amount", out var value) || value.ValueKind != JsonValueKind.Number ||
            !value.TryGetByte(out var amount) || amount is 0 or > byte.MaxValue - InitialTotal)
        {
            return DefinitionParseResult<CounterBonus>.Reject("probe.invalid-amount", "amount",
                $"Expected an integer between 1 and {byte.MaxValue - InitialTotal}.");
        }

        return DefinitionParseResult<CounterBonus>.Accept(new(amount));
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private sealed record CounterBonus(byte Amount);
    private sealed record Counter(int Total);

    private sealed class CounterOwner : IStateOwner<Counter>
    {
        internal static readonly OwnerName Id = new("probe.counter");

        public OwnerName Name => Id;
        public SchemaId Schema => new("probe.counter-v1");

        public OwnerVerdict Validate(Counter proposed, IDraftReader draft) =>
            proposed.Total is >= 0 and <= byte.MaxValue
                ? OwnerVerdict.Accepted
                : OwnerVerdict.Rejected(new("probe.out-of-range", "Counter is outside the byte range."));

        public CanonicalPayload Encode(Counter state) => CanonicalPayload.CopyOf([(byte)state.Total]);
        public Counter Decode(CanonicalPayload payload) => new(payload.Span[0]);
    }

    private sealed class AddBonus(CounterOwner owner, CounterBonus bonus) : ICommandHandler
    {
        public ActionId Action => Add;

        public PreparationResult Prepare(CommandContext command, IOperationDraft draft)
        {
            if (command.Request.Payload.Length != 0)
                return PreparationResult.Rejected(new("probe.unexpected-payload", "This action takes no payload."));

            var total = draft.Read(owner).Total + bonus.Amount;
            draft.Propose(owner, new Counter(total));
            draft.Record(new(Added, CanonicalPayload.CopyOf([checked((byte)total)])));
            return PreparationResult.Prepared;
        }
    }

    private sealed class Catalog(ActorId actor) : IActionCatalog
    {
        public ActorId Actor => actor;
        public ImmutableArray<ActionDescriptor> Actions =>
            [new(Add, 1, [], [], StaleObservationPolicy.Revalidate, "Add the compiled package value.")];

        public ActionAvailability? Evaluate(ActionId action) => action == Add ? new(Add, true, []) : null;
    }
}
