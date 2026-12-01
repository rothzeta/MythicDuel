using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Operations;
using Raqia.Runtime.Contracts.Scheduling;
using Raqia.Runtime.Operations;
using Raqia.Runtime.Scheduling;
using Raqia.Runtime.Sessions;

internal static class OwnerRollbackCheck
{
    // Exercise the production owner with a draft that uses RNG as well as state, a fact and an ID.
    internal static void Run(FixtureSetup setup)
    {
        var phase = new PhaseId("fixture");
        var system = new SystemId("check.owner-rollback");
        var built = RuntimeComposition.Build([DuelOwner.Register(() => setup)], [new(DuelOwner.PluginId, [phase])],
            [new(DuelOwner.PluginId, system, phase, [], [new(DuelOwner.OwnerId, StateAccessMode.Write)])],
            [DuelOwner.OwnerId], new("md003-owner-rollback", "net10.0"));
        var composition = built.Composition ?? throw new InvalidOperationException("Could not compose the rollback check.");
        using var scope = composition.OpenApplicationScope();
        SessionOperations? world = null;
        OperationResult? outcome = null;
        var proposed = new List<(uint Draw, long Id)>();
        using var manager = new SessionManager(composition, scope, (sessionScope, options, _) =>
        {
            var owner = sessionScope.Resolve(DuelOwner.Capability);
            var operations = new SessionOperations(options!.Seed, [OwnerState.Register(owner, owner.CreatePosition())]);
            world = operations;
            return new(new SessionServices(
                (_, _) => { },
                (_, step) => outcome = operations.Execute(draft =>
                {
                    var position = draft.Read(owner);
                    var seat = position.For(FixtureSeat.Seat1);
                    var draw = draft.Random(owner.Name).NextUInt32();
                    var id = draft.AllocateId(new("check.rollback")).Value;
                    proposed.Add((draw, id));
                    draft.Propose(owner, position with
                    {
                        Seats = position.Seats.SetItem(0, seat with { Offerings = step.Value == 1 ? -1 : 0 }),
                    });
                    draft.Record(new(new("check.rollback"), CanonicalPayload.CopyOf("proof"u8)));
                    return PreparationResult.Prepared;
                }),
                () => throw new InvalidOperationException("Use operation snapshots in this check."),
                (_, _) => throw new InvalidOperationException("This check runs a scheduled system."),
                _ => throw new InvalidOperationException("This check uses owner snapshots."),
                _ => throw new InvalidOperationException("This check has no actor actions."))
            {
                Operations = operations,
            }, []);
        });

        var created = manager.Create(new(new(19)));
        var session = created.Session ?? throw new InvalidOperationException(string.Join(", ", created.Failures));
        var ownerWorld = world ?? throw new InvalidOperationException("The owner was not registered.");
        var before = ownerWorld.Capture();
        Program.Require(session.Control.Advance().Accepted && outcome?.Rejection?.Code == "duel.invalid-position",
            "The owner must reject the proposed negative resource state.");
        var rejected = ownerWorld.Capture();
        Program.Require(rejected.Revision == before.Revision && rejected.Owners.SequenceEqual(before.Owners) &&
            rejected.RandomStreams.SequenceEqual(before.RandomStreams) && rejected.Counters.SequenceEqual(before.Counters) &&
            rejected.UndeliveredFacts.SequenceEqual(before.UndeliveredFacts),
            "The rejected operation must preserve the owner, RNG, IDs and facts.");

        Program.Require(session.Control.Advance().Accepted && outcome?.Committed == true,
            "The valid draft must commit.");
        var accepted = ownerWorld.Capture();
        Program.Require(accepted.Revision.Value == 1 && !accepted.RandomStreams.SequenceEqual(before.RandomStreams) &&
            accepted.Counters.Single() == new Raqia.Runtime.Contracts.Checkpoints.SemanticCounter(new("check.rollback"), 2) &&
            accepted.UndeliveredFacts.Length == 1 && proposed.Count == 2 && proposed[0] == proposed[1] && proposed[1].Id == 1 &&
            DuelPositionCodec.Decode(accepted.Owners.Single().Data).For(FixtureSeat.Seat1).Offerings == 0,
            "The following valid draft must use the same first draw and ID and publish only once.");
        Console.WriteLine($"Owner veto discarded a proposed state, fact, RNG draw and ID. The valid draft reused draw {proposed[1].Draw} and ID 1.");
    }
}
