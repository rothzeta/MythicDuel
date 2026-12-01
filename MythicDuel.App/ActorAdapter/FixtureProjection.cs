using System.Collections.Immutable;
using MythicDuel.Engine.FixtureCombat.Calculation;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.FixtureTurns;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Contracts.Commands;
using Raqia.Runtime.Contracts.Projections;
using Raqia.Runtime.Projections;

namespace MythicDuel.App.ActorAdapter;

internal static class FixtureProjection
{
    internal static readonly ProjectionKey<FixtureView> Key = new(new("mythicduel.fixture-view"), 1);

    internal static RetainedProjection Create(DuelOwner owner, FixtureSetup setup) =>
        RetainedProjection.Create(Key, [FixturePlay.ActorFor(FixtureSeat.Seat1), FixturePlay.ActorFor(FixtureSeat.Seat2)],
            owner, (actor, position, receipts) => Project(setup, position,
                actor == FixturePlay.ActorFor(FixtureSeat.Seat1) ? FixtureSeat.Seat1 : FixtureSeat.Seat2, receipts),
            new ViewEquality());

    private static FixtureView Project(
        FixtureSetup setup,
        DuelPosition position,
        FixtureSeat viewer,
        ImmutableArray<ProjectionReceipt> receipts)
    {
        var required = position.Decision?.Actor;
        var decision = position.Decision is { } current && required == viewer
            ? new FixtureDecision(current.Token, FixtureTurnActions.Candidates(setup, position, viewer))
            : null;
        var pending = position.PendingAttack is { } attack
            ? new FixturePendingAttack(attack.Attacker, attack.Shrine)
            : null;
        ImmutableArray<string> publicFeedback = position.LastPlay is { } played
            ? [$"{played.Seat} played {setup.Definition(played.Definition).Name} ({played.Card.Value})."]
            : [];
        if (!position.LastCombat.IsDefaultOrEmpty)
            publicFeedback = publicFeedback.AddRange(position.LastCombat.Select(DescribeCombat));

        return new(viewer, default, position.Turn, position.ActiveSeat, position.Window, required,
            [.. position.Seats.Select(seat => SeatView(setup, seat))],
            [.. position.For(viewer).Hand.Select(card => CardView(setup, card))],
            pending, decision, position.Result, publicFeedback,
            [.. receipts.Where(receipt => receipt.Status != CommandStatus.Queued)
                .Select(receipt => FixtureActorAdapter.Translate(new(receipt.Key.Command.Value),
                    receipt.Status, receipt.ReasonCode))]);
    }

    private static string DescribeCombat(FixtureCombatFact fact) => fact switch
    {
        FixtureCombatFact.AttackDeclared attack =>
            $"{attack.Seat} declared {attack.Attacker.Value} against {TargetName(attack.Target)}.",
        FixtureCombatFact.BeingDamaged damage =>
            FormattableString.Invariant($"{damage.Being.Value} took {damage.Amount} damage."),
        FixtureCombatFact.BeingDiscarded removed => $"{removed.Being.Value} moved to {removed.Owner} Discard.",
        FixtureCombatFact.ShrineDamaged damage =>
            FormattableString.Invariant($"{damage.Shrine.Value} took {damage.Amount} damage."),
        FixtureCombatFact.ShrineBroken broken => $"{broken.Shrine.Value} broke.",
        FixtureCombatFact.DuelWon won => $"{won.Result.Winner} won.",
        _ => throw new ArgumentOutOfRangeException(nameof(fact)),
    };

    private static string TargetName(FixtureAttackTarget target) => target switch
    {
        FixtureAttackTarget.Being being => being.Id.Value,
        FixtureAttackTarget.Shrine shrine => shrine.Id.Value,
        _ => throw new ArgumentOutOfRangeException(nameof(target)),
    };

    private static FixtureSeatView SeatView(FixtureSetup setup, DuelSeat seat)
    {
        var loadout = setup.Loadout(seat.Seat);
        var deck = new FixtureDeckView(loadout.Faction, loadout.Deck,
            [.. loadout.Cards.GroupBy(id => id).OrderBy(group => group.Key.Value, StringComparer.Ordinal)
                .Select(group => new FixtureDeckEntry(group.Key, group.Count()))]);
        return new(seat.Seat, deck, seat.Hand.Length, seat.Deck.Length,
            new(seat.Offerings, seat.MaximumOfferings, 0, seat.Battlefield.Length,
                FixtureSetup.PresenceLimit, seat.StandardAssaultsRemaining),
            [.. seat.Battlefield.Select(being => new FixtureBeingView(CardView(setup, being.Card), being.Damage, being.IsReady))],
            [.. seat.Shrines.Select(shrine => new FixtureShrineView(shrine.Id, shrine.Id.Value,
                FixtureSetup.ShrineVitality, shrine.Damage))],
            [.. seat.Discard.Select(card => CardView(setup, card))]);
    }

    private static FixtureCardView CardView(FixtureSetup setup, DuelCard card)
    {
        var definition = setup.Definition(card.Definition);
        return new(card.Id, definition.Id, definition.Name, definition.Attack, definition.Vitality, definition.OfferingCost);
    }

    private sealed class ViewEquality : IEqualityComparer<FixtureView>
    {
        public bool Equals(FixtureView? left, FixtureView? right)
        {
            if (left is null || right is null)
                return left is null && right is null;

            return left with
            {
                Seats = right.Seats,
                Hand = right.Hand,
                Decision = right.Decision,
                PublicFeedback = right.PublicFeedback,
                OwnFeedback = right.OwnFeedback,
            } == right &&
                left.Seats.Length == right.Seats.Length &&
                left.Seats.Zip(right.Seats).All(pair => SameSeat(pair.First, pair.Second)) &&
                left.Hand.SequenceEqual(right.Hand) &&
                SameDecision(left.Decision, right.Decision) &&
                left.PublicFeedback.SequenceEqual(right.PublicFeedback) &&
                left.OwnFeedback.SequenceEqual(right.OwnFeedback);
        }

        public int GetHashCode(FixtureView view) => view.Viewer.GetHashCode();

        private static bool SameSeat(FixtureSeatView left, FixtureSeatView right) =>
            left with
            {
                Deck = left.Deck with { Composition = right.Deck.Composition },
                Battlefield = right.Battlefield,
                Shrines = right.Shrines,
                Discard = right.Discard,
            } == right &&
            left.Deck.Composition.SequenceEqual(right.Deck.Composition) &&
            left.Battlefield.SequenceEqual(right.Battlefield) &&
            left.Shrines.SequenceEqual(right.Shrines) &&
            left.Discard.SequenceEqual(right.Discard);

        private static bool SameDecision(FixtureDecision? left, FixtureDecision? right) =>
            left is null || right is null
                ? left is null && right is null
                : left.Token == right.Token && left.Candidates.SequenceEqual(right.Candidates);
    }
}
