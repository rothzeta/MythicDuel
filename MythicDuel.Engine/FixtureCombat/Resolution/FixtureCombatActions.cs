using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using MythicDuel.Engine.FixtureCombat.Calculation;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Actions;
using Raqia.Runtime.Contracts.Commands;
using Raqia.Runtime.Contracts.Operations;
using CombatCalculation = MythicDuel.Engine.FixtureCombat.Calculation.FixtureCombat;

namespace MythicDuel.Engine.FixtureCombat.Resolution;

public static class FixtureCombatActions
{
    public const int PayloadVersion = 1;
    public static readonly ActionId AttackId = new("mythicduel.fixture-attack");
    public static readonly ActionId DefendId = new("mythicduel.fixture-defend");

    private static readonly ActionParameter TokenParameter =
        new("token", new("mythicduel.decision-token"), true, "Current fixture decision token.");

    private static readonly ImmutableArray<ActionCondition> Conditions =
    [
        new(FixturePlay.WrongActor, "The actor must own the current decision."),
        new(FixturePlay.StaleDecision, "The decision token must be current."),
        new(FixturePlay.IllegalChoice, "The attack or defense choice must be permitted."),
        new(FixturePlay.CostUnavailable, "An attack requires an available Standard Assault."),
        new(FixturePlay.InvalidPayload, "The payload must use the current schema."),
    ];

    public static readonly ImmutableArray<ActionDescriptor> Descriptors =
    [
        new(AttackId, PayloadVersion,
            [
                TokenParameter,
                new("attacker", new("mythicduel.instance-id"), true, "Attacking Being."),
                new("target", new("mythicduel.attack-target"), true, "An opposing Being or Shrine."),
            ], Conditions, StaleObservationPolicy.Revalidate, "Declare a single fixture attack."),
        new(DefendId, PayloadVersion,
            [TokenParameter, new("blocker", new("mythicduel.instance-id"), false, "Eligible blocker, or null to pass.")],
            Conditions, StaleObservationPolicy.Revalidate, "Answer the stored Shrine attack."),
    ];

    public static ImmutableArray<ICommandHandler> Handlers(DuelOwner owner, FixtureSetup setup) =>
        [new CombatHandler(owner, setup, AttackId), new CombatHandler(owner, setup, DefendId)];

    public static bool TryEncode(FixtureSubmission submission, [NotNullWhen(true)] out CommandRequest? request)
    {
        request = null;
        if (!Identifier.IsValid(submission.Key.Value) || !Identifier.IsValid(submission.Token.Value))
            return false;

        var id = new CommandId(submission.Key.Value);
        var token = submission.Token.Value;
        request = submission.Action switch
        {
            FixtureAction.DeclareAttack attack when Identifier.IsValid(attack.Attacker.Value) && ValidTarget(attack.Target) =>
                new(id, AttackId, PayloadVersion, FixtureEncoding.Encode(new AttackPayload(token, attack.Attacker.Value, attack.Target)),
                    RevisionRequirement.None, SchedulingCondition.NextStep),
            FixtureAction.Block block when Identifier.IsValid(block.Blocker.Value) =>
                DefendRequest(id, token, block.Blocker.Value),
            FixtureAction.PassBlock => DefendRequest(id, token, null),
            _ => null,
        };
        return request is not null;
    }

    private static CommandRequest DefendRequest(CommandId id, string token, string? blocker) =>
        new(id, DefendId, PayloadVersion, FixtureEncoding.Encode(new DefendPayload(token, blocker)),
            RevisionRequirement.None, SchedulingCondition.NextStep);

    private static bool ValidTarget(FixtureAttackTarget? target) => target switch
    {
        FixtureAttackTarget.Being being => Identifier.IsValid(being.Id.Value),
        FixtureAttackTarget.Shrine shrine => Identifier.IsValid(shrine.Id.Value),
        _ => false,
    };

    private sealed record AttackPayload(string Token, string Attacker, FixtureAttackTarget Target);
    private sealed record DefendPayload(string Token, string? Blocker);

    private sealed class CombatHandler(DuelOwner owner, FixtureSetup setup, ActionId id) : ICommandHandler
    {
        public ActionId Action => id;

        public PreparationResult Prepare(CommandContext command, IOperationDraft draft)
        {
            string token;
            FixtureAction choice;
            try
            {
                if (command.Request.SchemaVersion != PayloadVersion)
                    return InvalidPayload();
                if (id == AttackId)
                {
                    var attack = FixtureEncoding.Decode<AttackPayload>(command.Request.Payload);
                    if (!Identifier.IsValid(attack.Attacker) || !ValidTarget(attack.Target))
                        return InvalidPayload();
                    token = attack.Token;
                    choice = new FixtureAction.DeclareAttack(new(attack.Attacker), attack.Target);
                }
                else
                {
                    var reply = FixtureEncoding.Decode<DefendPayload>(command.Request.Payload);
                    if (reply.Blocker is not null && !Identifier.IsValid(reply.Blocker))
                        return InvalidPayload();
                    token = reply.Token;
                    choice = reply.Blocker is { } blocker ? new FixtureAction.Block(new(blocker)) : new FixtureAction.PassBlock();
                }
                if (!Identifier.IsValid(token))
                    return InvalidPayload();
            }
            catch (JsonException)
            {
                return InvalidPayload();
            }

            FixtureSeat actor;
            if (command.Actor == FixturePlay.ActorFor(FixtureSeat.Seat1))
                actor = FixtureSeat.Seat1;
            else if (command.Actor == FixturePlay.ActorFor(FixtureSeat.Seat2))
                actor = FixtureSeat.Seat2;
            else
                return PreparationResult.Rejected(new(FixturePlay.WrongActor, "Expected a bound fixture seat."));

            var outcome = CombatCalculation.Apply(setup, draft.Read(owner), actor, new(token), choice);
            if (outcome is FixtureCombatOutcome.Rejected rejected)
                return PreparationResult.Rejected(Rejection(rejected.Reason));

            var accepted = (FixtureCombatOutcome.Accepted)outcome;
            draft.Propose(owner, accepted.Position with { LastCombat = accepted.Facts });
            foreach (var fact in accepted.Facts)
                draft.Record(FixtureCombatFacts.Encode(fact));
            return PreparationResult.Prepared;
        }

        private static PreparationResult InvalidPayload() =>
            PreparationResult.Rejected(new(FixturePlay.InvalidPayload, "Invalid fixture combat payload."));

        private static Reason Rejection(FixtureCombatRejection reason) => reason switch
        {
            FixtureCombatRejection.WrongActor => new(FixturePlay.WrongActor, "The actor does not own the current decision."),
            FixtureCombatRejection.StaleDecision => new(FixturePlay.StaleDecision, "The fixture decision has changed."),
            FixtureCombatRejection.NoAssaultsRemaining => new(FixturePlay.CostUnavailable, "No Standard Assault remains."),
            FixtureCombatRejection.Terminal => new(FixturePlay.IllegalChoice, "The fixture duel is complete."),
            FixtureCombatRejection.IllegalChoice => new(FixturePlay.IllegalChoice, "The attack or defense choice is unavailable."),
            _ => throw new ArgumentOutOfRangeException(nameof(reason)),
        };
    }
}
