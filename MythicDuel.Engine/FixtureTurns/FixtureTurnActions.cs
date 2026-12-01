using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Actions;
using Raqia.Runtime.Contracts.Commands;
using Raqia.Runtime.Contracts.Operations;
using CombatCalculation = MythicDuel.Engine.FixtureCombat.Calculation.FixtureCombat;

namespace MythicDuel.Engine.FixtureTurns;

public sealed record FixtureTurnStarted(int Turn, FixtureSeat Seat, int Offerings, int HandCount);

public static class FixtureTurnActions
{
    public const int PayloadVersion = 1;
    public static readonly ActionId AdvanceId = new("mythicduel.fixture-advance");
    public static readonly ActionId RetainId = new("mythicduel.fixture-retain");
    public static readonly SchemaId TurnStartedSchema = new("mythicduel.fixture-turn-started-v1");

    private static readonly ActionParameter TokenParameter =
        new("token", new("mythicduel.decision-token"), true, "Current fixture decision token.");

    private static readonly ImmutableArray<ActionCondition> Conditions =
    [
        new(FixturePlay.WrongActor, "The actor must own the current decision."),
        new(FixturePlay.StaleDecision, "The decision token must be current."),
        new(FixturePlay.IllegalChoice, "The action and optional retained card must be permitted."),
        new(FixturePlay.InvalidPayload, "The payload must use the current schema."),
    ];

    // Ordinal action ID order is part of the runtime catalog contract.
    public static readonly ImmutableArray<ActionDescriptor> Descriptors =
    [
        new(AdvanceId, PayloadVersion, [TokenParameter], Conditions,
            StaleObservationPolicy.Revalidate, "Finish the current fixture window."),
        FixturePlay.Descriptor,
        new(RetainId, PayloadVersion,
            [TokenParameter, new("card", new("mythicduel.instance-id"), false, "One hand instance, or null to retain none.")],
            Conditions, StaleObservationPolicy.Revalidate, "Retain zero or one card at End."),
    ];

    public static ImmutableArray<ICommandHandler> Handlers(DuelOwner owner) =>
        [new TurnHandler(owner, AdvanceId), new TurnHandler(owner, RetainId)];

    public static bool TryEncode(FixtureSubmission submission, [NotNullWhen(true)] out CommandRequest? request)
    {
        request = null;
        if (!Identifier.IsValid(submission.Key.Value) || !Identifier.IsValid(submission.Token.Value))
            return false;

        var id = new CommandId(submission.Key.Value);
        var token = submission.Token.Value;
        request = submission.Action switch
        {
            FixtureAction.Advance => new(id, AdvanceId, PayloadVersion, FixtureEncoding.Encode(new AdvancePayload(token)),
                RevisionRequirement.None, SchedulingCondition.NextStep),
            FixtureAction.RetainNone => RetainRequest(id, token, null),
            FixtureAction.RetainOne one when Identifier.IsValid(one.Card.Value) => RetainRequest(id, token, one.Card.Value),
            _ => null,
        };
        return request is not null;
    }

    public static ImmutableArray<FixtureCandidate> Candidates(FixtureSetup setup, DuelPosition position, FixtureSeat seat)
    {
        if (position.Decision?.Actor != seat)
            return [];

        return position.Window switch
        {
            FixtureWindow.Main1 or FixtureWindow.Main2 =>
                FixturePlay.Candidates(setup, position, seat).Add(new(new FixtureAction.Advance(), default)),
            FixtureWindow.Combat => CombatCalculation.Candidates(position, seat).Add(new(new FixtureAction.Advance(), default)),
            FixtureWindow.PendingDefense => CombatCalculation.Candidates(position, seat),
            FixtureWindow.Retain => [.. position.For(seat).Hand.OrderBy(card => card.Id.Value, StringComparer.Ordinal)
                .Select(card => new FixtureCandidate(new FixtureAction.RetainOne(card.Id), default)),
                new(new FixtureAction.RetainNone(), default)],
            _ => [],
        };
    }

    public static FixtureTurnStarted DecodeTurnStarted(Fact fact) => fact.Kind == TurnStartedSchema
        ? FixtureEncoding.Decode<FixtureTurnStarted>(fact.Payload)
        : throw new ArgumentException("Expected a fixture turn-started fact.", nameof(fact));

    private static CommandRequest RetainRequest(CommandId id, string token, string? card) =>
        new(id, RetainId, PayloadVersion, FixtureEncoding.Encode(new RetainPayload(token, card)),
            RevisionRequirement.None, SchedulingCondition.NextStep);

    private sealed record AdvancePayload(string Token);
    private sealed record RetainPayload(string Token, string? Card);

    private sealed class TurnHandler(DuelOwner owner, ActionId id) : ICommandHandler
    {
        public ActionId Action => id;

        public PreparationResult Prepare(CommandContext command, IOperationDraft draft)
        {
            string token;
            string? selected = null;
            var advance = id == AdvanceId;
            try
            {
                if (command.Request.SchemaVersion != PayloadVersion)
                    return InvalidPayload();
                if (advance)
                    token = FixtureEncoding.Decode<AdvancePayload>(command.Request.Payload).Token;
                else
                {
                    var payload = FixtureEncoding.Decode<RetainPayload>(command.Request.Payload);
                    token = payload.Token;
                    selected = payload.Card;
                }
                if (!Identifier.IsValid(token) || selected is not null && !Identifier.IsValid(selected))
                    return InvalidPayload();
            }
            catch (JsonException)
            {
                return InvalidPayload();
            }

            var position = draft.Read(owner);
            if (FixtureTurnRules.CheckDecision(position, command.Actor, token) is { } rejection)
                return PreparationResult.Rejected(rejection);
            if (advance)
            {
                if (!FixtureTurnRules.CanAdvance(position.Window))
                    return IllegalChoice();

                draft.Propose(owner, FixtureTurnRules.AdvanceWindow(position));
                return PreparationResult.Prepared;
            }

            if (position.Window != FixtureWindow.Retain)
                return IllegalChoice();
            var retained = position.For(position.ActiveSeat).Hand.FirstOrDefault(card => card.Id.Value == selected);
            if (selected is not null && retained is null)
                return IllegalChoice();

            var next = FixtureTurnRules.EndTurn(position, retained, draft);
            var side = next.For(next.ActiveSeat);
            draft.Propose(owner, next);
            draft.Record(new(TurnStartedSchema,
                FixtureEncoding.Encode(new FixtureTurnStarted(next.Turn, next.ActiveSeat, side.Offerings, side.Hand.Length))));
            return PreparationResult.Prepared;
        }

        private static PreparationResult InvalidPayload() =>
            PreparationResult.Rejected(new(FixturePlay.InvalidPayload, "Invalid fixture turn payload."));

        private static PreparationResult IllegalChoice() =>
            PreparationResult.Rejected(new(FixturePlay.IllegalChoice, "This turn choice is outside the permitted window or hand."));
    }
}
