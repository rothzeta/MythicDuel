using MythicDuel.Engine.FixtureCombat.Resolution;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.FixtureTurns;
using Raqia.Kernel;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Operations;
using Raqia.Runtime.Contracts.Owners;

namespace MythicDuel.Engine.Session;

public sealed class DuelOwner(FixtureSetup setup) : IStateOwner<DuelPosition>
{
    public const string PluginId = "mythicduel.fixture";
    public static readonly OwnerName OwnerId = new("mythicduel.duel");
    public static readonly ExclusiveCapability<DuelOwner> Capability = new("mythicduel.duel-owner");

    public static PluginDescriptor Register(Func<FixtureSetup> selectedSetup) =>
        PluginDescriptor.Define(PluginId, FixtureSetup.ContractVersion, registration =>
            registration.Provide(Capability, ScopeKind.Session, _ => new DuelOwner(selectedSetup())));

    public OwnerName Name => OwnerId;

    public SchemaId Schema => DuelPositionCodec.Schema;

    public DuelPosition CreatePosition()
    {
        var position = setup.CreatePosition();
        RequireValid(position);
        return position;
    }

    public CanonicalPayload Encode(DuelPosition state) => DuelPositionCodec.Encode(state);

    public DuelPosition Decode(CanonicalPayload payload)
    {
        var position = DuelPositionCodec.Decode(payload);
        RequireValid(position);
        return position;
    }

    public OwnerVerdict Validate(DuelPosition proposed, IDraftReader draft) =>
        FindViolation(proposed) is { } violation
            ? OwnerVerdict.Rejected(new("duel.invalid-position", violation))
            : OwnerVerdict.Accepted;

    private void RequireValid(DuelPosition state)
    {
        if (FindViolation(state) is { } violation)
            throw new ArgumentException(violation, nameof(state));
    }

    private string? FindViolation(DuelPosition state)
    {
        if (state.Turn < 1 || !IsSeat(state.ActiveSeat) || state.Seats.IsDefault ||
            state.Seats.Length != 2 ||
            state.Seats[0]?.Seat != FixtureSeat.Seat1 || state.Seats[1]?.Seat != FixtureSeat.Seat2)
            return "Expected a valid turn and the two ordered duel seats.";

        if (state.ActiveSeat != FixtureTurnRules.SeatForTurn(state.Turn) ||
            state.Seats.Any(seat => !ValidSeat(seat, state.Turn) ||
                seat.PersonalTurn != FixtureTurnRules.PersonalTurnsThrough(state.Turn, seat.Seat)))
            return "Invalid resources, zones or personal turn.";

        var cards = state.Seats.SelectMany(seat => seat.Deck.Concat(seat.Hand)
            .Concat(seat.Battlefield.Select(being => being.Card)).Concat(seat.Discard).Concat(seat.Forgotten)).ToArray();
        if (cards.Any(card => !Identifier.IsValid(card.Id.Value) || !IsSeat(card.Owner) ||
                !setup.Beings.Any(being => being.Id == card.Definition)) ||
            cards.Select(card => card.Id).Distinct().Count() != cards.Length)
            return "Invalid card reference or duplicate instance in the duel zones.";

        if (cards.Length != (long)setup.Seat1.Cards.Length + setup.Seat2.Cards.Length)
            return "Each seat must account for all cards in its loadout.";

        var byId = cards.ToDictionary(card => card.Id);
        foreach (var seat in state.Seats)
        {
            var expected = setup.Loadout(seat.Seat).Cards;
            for (var index = 0; index < expected.Length; index++)
            {
                if (!byId.TryGetValue(FixtureSetup.CardId(seat.Seat, index), out var card) ||
                    card.Owner != seat.Seat || card.Definition != expected[index])
                    return "Each instance must keep its allocated owner and definition.";
            }
        }

        if (state.LastPlay is { } play && (play.Id < 1 ||
            !cards.Any(card => card.Id == play.Card && card.Definition == play.Definition && card.Owner == play.Seat)))
            return "The public play must reference a card in the duel.";

        if (!FixtureCombatFacts.IsPublic(state))
            return "The latest combat facts must reference public zones and outcomes.";

        return ValidContinuation(state) ? null : "The decision, attack or result does not match the window.";
    }

    private bool ValidSeat(DuelSeat seat, int turn)
    {
        if (seat.PersonalTurn < 0 || seat.MaximumOfferings != Math.Min(seat.PersonalTurn, FixtureSetup.OfferingLimit) ||
            seat.Offerings < 0 || seat.Offerings > seat.MaximumOfferings ||
            seat.StandardAssaultsRemaining is < 0 or > FixtureSetup.StandardAssaultLimit ||
            seat.Hand.IsDefault || seat.Hand.Length > FixtureSetup.HandLimit ||
            seat.Battlefield.IsDefault || seat.Battlefield.Length > FixtureSetup.PresenceLimit ||
            seat.Deck.IsDefault || seat.Discard.IsDefault || seat.Forgotten.IsDefault ||
            seat.Shrines.IsDefault || seat.Shrines.Length != FixtureSetup.ShrineCount)
            return false;

        if (seat.Hand.Concat(seat.Deck).Concat(seat.Discard).Concat(seat.Forgotten)
                .Any(card => card is null || card.Owner != seat.Seat) ||
            seat.Battlefield.Any(being => being?.Card is null || being.EnteredOnTurn < 1 ||
                being.EnteredOnTurn > turn || being.Damage < 0 ||
                !setup.Beings.Any(definition => definition.Id == being.Card.Definition && being.Damage < definition.Vitality)))
            return false;

        return seat.Shrines.Select((shrine, index) =>
            shrine is not null && shrine.Id == FixtureSetup.ShrineId(seat.Seat, index + 1) && shrine.Damage >= 0)
            .All(valid => valid);
    }

    private static bool ValidContinuation(DuelPosition state)
    {
        if (state.Window == FixtureWindow.Terminal)
        {
            return state.Decision is null && state.PendingAttack is null &&
                state.Result is { } result && result.Winner == state.ActiveSeat &&
                result.Loser == DuelPosition.Opponent(result.Winner) &&
                IsBroken(state.For(result.Loser)) && !IsBroken(state.For(result.Winner));
        }

        if (state.Result is not null || state.Seats.Any(IsBroken) ||
            state.Decision is not { Version: > 0 } decision)
            return false;

        if (state.Window != FixtureWindow.PendingDefense)
        {
            return state.Window is FixtureWindow.Main1 or FixtureWindow.Combat or FixtureWindow.Main2 or FixtureWindow.Retain &&
                decision.Actor == state.ActiveSeat && state.PendingAttack is null;
        }

        var defender = DuelPosition.Opponent(state.ActiveSeat);
        var offense = state.For(state.ActiveSeat);
        var defense = state.For(defender);
        return state.PendingAttack is { ResumeWindow: FixtureWindow.Combat } attack &&
            attack.Defender == defender && decision.Actor == defender &&
            offense.StandardAssaultsRemaining < FixtureSetup.StandardAssaultLimit &&
            offense.Battlefield.Any(being => being.Card.Id == attack.Attacker &&
                !being.IsReady && being.EnteredOnTurn < state.Turn) &&
            defense.Shrines.Any(shrine => shrine.Id == attack.Shrine && shrine.Damage < FixtureSetup.ShrineVitality) &&
            defense.Battlefield.Any(being => being.IsReady);
    }

    private static bool IsBroken(DuelSeat seat) =>
        seat.Shrines.All(shrine => shrine.Damage >= FixtureSetup.ShrineVitality);

    private static bool IsSeat(FixtureSeat seat) => seat is FixtureSeat.Seat1 or FixtureSeat.Seat2;
}
