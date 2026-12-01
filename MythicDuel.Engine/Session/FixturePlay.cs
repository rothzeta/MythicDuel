using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using MythicDuel.Engine.FixtureContracts;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Actions;
using Raqia.Runtime.Contracts.Commands;
using Raqia.Runtime.Contracts.Operations;

namespace MythicDuel.Engine.Session;

public sealed class FixturePlay(DuelOwner owner, FixtureSetup setup) : ICommandHandler
{
    public const int PayloadVersion = 1;
    public const string WrongActor = "duel.wrong-actor";
    public const string StaleDecision = "duel.stale-decision";
    public const string IllegalChoice = "duel.illegal-choice";
    public const string CostUnavailable = "duel.cost-unavailable";
    public const string InvalidPayload = "duel.invalid-payload";

    public static readonly ActionId ActionId = new("mythicduel.fixture-play");
    public static readonly SchemaId FactSchema = new("mythicduel.fixture-played-v1");
    public static readonly IdSpace FactIds = new("mythicduel.public-fact");

    public static readonly ActionDescriptor Descriptor = new(ActionId, PayloadVersion,
        [
            new("token", new("mythicduel.decision-token"), true, "Current fixture decision token."),
            new("card", new("mythicduel.instance-id"), true, "A Being in the actor's hand."),
        ],
        [
            new(WrongActor, "The actor must own the current decision."),
            new(StaleDecision, "The decision token must be current."),
            new(IllegalChoice, "Play requires a Main window and a card in hand."),
            new(CostUnavailable, "Play requires Offerings and available Presence."),
            new(InvalidPayload, "The payload must use the current schema."),
        ], StaleObservationPolicy.Revalidate, "Play one fixture Being.");

    public ActionId Action => ActionId;

    public static ActorId ActorFor(FixtureSeat seat) => seat switch
    {
        FixtureSeat.Seat1 => new("seat1"),
        FixtureSeat.Seat2 => new("seat2"),
        _ => throw new ArgumentOutOfRangeException(nameof(seat)),
    };

    public static bool TryEncode(FixtureSubmission submission, [NotNullWhen(true)] out CommandRequest? request)
    {
        request = null;
        if (!Identifier.IsValid(submission.Key.Value) || !Identifier.IsValid(submission.Token.Value) ||
            submission.Action is not FixtureAction.Play play || !Identifier.IsValid(play.Card.Value))
            return false;

        request = new(new(submission.Key.Value), ActionId, PayloadVersion,
            FixtureEncoding.Encode(new PlayPayload(submission.Token.Value, play.Card.Value)),
            RevisionRequirement.None, SchedulingCondition.NextStep);
        return true;
    }

    public static DuelPlayFact DecodeFact(Fact fact) => fact.Kind == FactSchema
        ? FixtureEncoding.Decode<DuelPlayFact>(fact.Payload)
        : throw new ArgumentException("Expected a fixture play fact.", nameof(fact));

    public static ImmutableArray<FixtureCandidate> Candidates(FixtureSetup setup, DuelPosition position, FixtureSeat seat)
    {
        if (position.Decision?.Actor != seat || !IsMain(position.Window))
            return [];

        var side = position.For(seat);
        return [.. side.Hand.OrderBy(card => card.Id.Value, StringComparer.Ordinal)
            .Select(card => (card.Id, Cost: setup.Definition(card.Definition).OfferingCost))
            .Where(play => CanPay(side, play.Cost))
            .Select(play => new FixtureCandidate(new FixtureAction.Play(play.Id), new(play.Cost, 0, 0)))];
    }

    public PreparationResult Prepare(CommandContext command, IOperationDraft draft)
    {
        PlayPayload payload;
        try
        {
            if (command.Request.SchemaVersion != PayloadVersion)
                return Reject(InvalidPayload, "Unsupported fixture play schema.");
            payload = FixtureEncoding.Decode<PlayPayload>(command.Request.Payload);
            if (!Identifier.IsValid(payload.Token) || !Identifier.IsValid(payload.Card))
                return Reject(InvalidPayload, "Invalid fixture play identifiers.");
        }
        catch (JsonException)
        {
            return Reject(InvalidPayload, "Invalid fixture play payload.");
        }

        var position = draft.Read(owner);
        if (position.Decision is not { } decision || command.Actor != ActorFor(decision.Actor))
            return Reject(WrongActor, "The actor does not own the current decision.");
        if (decision.Token.Value != payload.Token)
            return Reject(StaleDecision, "The fixture decision has changed.");

        var side = position.For(decision.Actor);
        var card = side.Hand.FirstOrDefault(card => card.Id.Value == payload.Card);
        if (!IsMain(position.Window) || card is null)
            return Reject(IllegalChoice, "The chosen card cannot be played in the current window.");

        var cost = setup.Definition(card.Definition).OfferingCost;
        var changed = side with
        {
            Offerings = side.Offerings - cost,
            Hand = side.Hand.Remove(card),
            Battlefield = side.Battlefield.Add(new(card, position.Turn, 0, false)),
        };
        var fact = new DuelPlayFact(draft.AllocateId(FactIds).Value, side.Seat, card.Id, card.Definition);
        draft.Propose(owner, position with
        {
            Seats = position.Seats.SetItem((int)side.Seat - 1, changed),
            Decision = decision with { Version = checked(decision.Version + 1) },
            LastPlay = fact,
        });
        draft.Record(new(FactSchema, FixtureEncoding.Encode(fact)));

        return CanPay(side, cost)
            ? PreparationResult.Prepared
            : Reject(CostUnavailable, "The position cannot pay Offerings or Presence for this play.");
    }

    private static bool IsMain(FixtureWindow window) => window is FixtureWindow.Main1 or FixtureWindow.Main2;

    private static bool CanPay(DuelSeat side, int cost) =>
        side.Offerings >= cost && side.Battlefield.Length < FixtureSetup.PresenceLimit;

    private static PreparationResult Reject(string code, string detail) => PreparationResult.Rejected(new(code, detail));

    private sealed record PlayPayload(string Token, string Card);
}
