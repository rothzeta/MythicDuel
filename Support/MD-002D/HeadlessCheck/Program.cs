using System.Collections.Immutable;
using Raqia.Kernel;
using Raqia.Runtime.Commands;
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

internal static class Program
{
    private static readonly ActorId Actor = new("consumer-check");
    private static readonly ActionId Add = new("consumer-check.add");
    private static readonly ProjectionKey<Counter> View = new(new("consumer-check.counter"));
    private static readonly ExclusiveCapability<CounterOwner> Owner = new("consumer-check.owner");

    private static void Main()
    {
        var plugin = PluginDescriptor.Define("consumer-check", "1", registration =>
            registration.Provide(Owner, ScopeKind.Session, _ => new CounterOwner()));
        var result = RuntimeComposition.Build([plugin], [], [], [CounterOwner.Id], new("consumer-check", "net10.0"));
        var composition = result.Composition ?? throw new InvalidOperationException(
            $"Composition failed: {string.Join(", ", result.KernelDiagnostics)} {string.Join(", ", result.ScheduleDiagnostics)}");

        using var application = composition.OpenApplicationScope();
        using var manager = new SessionManager(composition, application, (scope, options, _) =>
        {
            var owner = scope.Resolve(Owner);
            var operations = new SessionOperations(options!.Seed, [OwnerState.Register(owner, new Counter(3))]);
            return new(new SessionServices(
                (_, _) => { },
                (_, _) => throw new NotSupportedException(),
                () => throw new NotSupportedException(),
                (_, _) => throw new NotSupportedException(),
                _ => throw new NotSupportedException(),
                actor => new Catalog(actor))
            {
                Operations = operations,
                Commands = new([owner], (_, reason) => reason),
                Projection = RetainedProjection.Create(View, [Actor], owner, (_, state, _) => state,
                    EqualityComparer<Counter>.Default),
            }, []);
        });

        var created = manager.Create(new(new(7)));
        var session = created.Session ?? throw new InvalidOperationException(string.Join(", ", created.Failures));
        using var reader = session.OpenReader(Actor);
        var before = reader.Read(View) ?? throw new InvalidOperationException("Initial view was unavailable.");
        Require(before.Value.Total == 3, "Initial view did not show 3.");

        var port = session.BindController(Actor, new("consumer-check.controller"));
        var request = new CommandRequest(new("add-4"), Add, 1, CanonicalPayload.CopyOf([4]), default, default);
        var queued = port.Submit(request);
        Require(queued.Status == CommandStatus.Queued, $"Expected Queued, received {queued.Status}. {queued.Reason}");
        Require(reader.Read(View)?.Value.Total == 3, "Queuing changed the view before execution.");

        var advanced = session.Control.Advance();
        Require(advanced.Accepted, $"Advance failed. {advanced.Refusal}");
        var committed = port.ReadReceipt(request.Id) ?? throw new InvalidOperationException("Receipt was unavailable.");
        Require(committed.Status == CommandStatus.Committed && committed.Key == queued.Key,
            $"Expected a committed receipt for {queued.Key}. Received {committed}.");
        var after = reader.Read(View) ?? throw new InvalidOperationException("Committed view was unavailable.");
        Require(after.Value.Total == 7 && after.ViewRevision > before.ViewRevision, "Add did not publish a total of 7.");
        Require(before.Value.Total == 3, "The previously retained view changed.");
        Require(manager.Close(session.Id).State == SessionState.Closed, "Session did not close.");

        Console.WriteLine($"Raqia headless check passed. {queued.Status} -> {committed.Status}. " +
            $"View {before.Value.Total} -> {after.Value.Total} (revision {before.ViewRevision} -> {after.ViewRevision}). Closed.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private sealed record Counter(int Total);

    private sealed class CounterOwner : IStateOwner<Counter>, ICommandHandler
    {
        public static readonly OwnerName Id = new("consumer-check.counter");

        public OwnerName Name => Id;
        public SchemaId Schema => new("consumer-check.counter-v1");
        public ActionId Action => Add;

        public OwnerVerdict Validate(Counter proposed, IDraftReader draft) =>
            proposed.Total is >= 0 and <= byte.MaxValue
                ? OwnerVerdict.Accepted
                : OwnerVerdict.Rejected(new("consumer-check.out-of-range", "Counter is outside the byte range."));

        public CanonicalPayload Encode(Counter state) => CanonicalPayload.CopyOf([(byte)state.Total]);
        public Counter Decode(CanonicalPayload payload) => new(payload.Span[0]);

        public PreparationResult Prepare(CommandContext command, IOperationDraft draft)
        {
            var payload = command.Request.Payload;
            if (payload.Length != 1)
                return PreparationResult.Rejected(new("consumer-check.invalid-amount", "Use a one-byte amount."));

            draft.Propose(this, new Counter(draft.Read(this).Total + payload.Span[0]));
            return PreparationResult.Prepared;
        }
    }

    private sealed class Catalog(ActorId actor) : IActionCatalog
    {
        public ActorId Actor => actor;
        public ImmutableArray<ActionDescriptor> Actions =>
            [new(Add, 1, [], [], StaleObservationPolicy.Revalidate, "Add a one-byte amount to the counter.")];

        public ActionAvailability? Evaluate(ActionId action) => action == Add ? new(Add, true, []) : null;
    }
}
