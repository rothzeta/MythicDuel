using MythicDuel.Engine.FixtureContracts;

namespace MythicDuel.Engine.Bots.FixtureRanking;

public static class FixturePolicy
{
    /// <summary>Chooses an offered candidate from the current decision in the viewer's fixture view.</summary>
    public static FixtureCandidate? Choose(FixtureView view)
    {
        if (view.Window == FixtureWindow.Terminal || view.RequiredActor != view.Viewer ||
            view.Decision is not { } decision || decision.Candidates.IsDefaultOrEmpty)
        {
            return null;
        }

        return decision.Candidates
            .Select(candidate => (Candidate: candidate, Rank: RankCandidate(view, candidate.Action)))
            .OrderBy(choice => choice.Rank.Priority)
            .ThenBy(choice => choice.Rank.First)
            .ThenBy(choice => choice.Rank.Second)
            .ThenBy(choice => choice.Rank.Third)
            .ThenBy(choice => choice.Rank.SourceId, StringComparer.Ordinal)
            .ThenBy(choice => choice.Rank.TargetId, StringComparer.Ordinal)
            .First().Candidate;
    }

    private static Rank RankCandidate(FixtureView view, FixtureAction action) => action switch
    {
        FixtureAction.Play play => RankHandCard(view, play.Card),
        FixtureAction.RetainOne retain => RankHandCard(view, retain.Card),
        FixtureAction.DeclareAttack attack => RankAttack(view, attack),
        FixtureAction.Block block => RankBlock(view, block.Blocker),
        FixtureAction.Advance => new Rank(view.Window == FixtureWindow.Combat ? 6 : 1),
        FixtureAction.PassBlock => new Rank(4),
        FixtureAction.RetainNone => new Rank(1),
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    private static Rank RankHandCard(FixtureView view, FixtureInstanceId id)
    {
        var card = view.Hand.First(card => card.Id == id);
        return new Rank(0, -card.Attack, -card.Vitality, card.OfferingCost, id.Value);
    }

    private static Rank RankAttack(FixtureView view, FixtureAction.DeclareAttack attack)
    {
        var ownSeat = view.Seats.First(seat => seat.Seat == view.Viewer);
        var opponent = view.Seats.First(seat => seat.Seat != view.Viewer);
        var attacker = ownSeat.Battlefield.First(being => being.Card.Id == attack.Attacker);
        var power = attacker.Card.Attack;

        if (attack.Target is FixtureAttackTarget.Shrine shrineTarget)
        {
            var shrine = opponent.Shrines.First(shrine => shrine.Id == shrineTarget.Id);
            var hasReadyDefender = opponent.Battlefield.Any(being => being.IsReady);
            var priority = hasReadyDefender ? 5 : power >= shrine.RemainingVitality ? 0 : 2;
            return new Rank(priority, shrine.RemainingVitality, -power,
                SourceId: attack.Attacker.Value, TargetId: shrine.Id.Value);
        }

        var beingTarget = (FixtureAttackTarget.Being)attack.Target;
        var target = opponent.Battlefield.First(being => being.Card.Id == beingTarget.Id);
        var remaining = target.Card.Vitality - target.Damage;
        var removesTarget = power >= remaining;
        var survives = target.Card.Attack < attacker.Card.Vitality - attacker.Damage;

        // Removing or weakening a ready defender opens later Shrine attacks.
        var beingPriority = (removesTarget, survives, target.IsReady) switch
        {
            (true, true, _) => 1,
            (true, false, true) => 3,
            (false, true, true) when power > 0 => 4,
            _ => 7,
        };
        return new Rank(beingPriority, target.IsReady ? 0 : 1, remaining, -power,
            attack.Attacker.Value, target.Card.Id.Value);
    }

    private static Rank RankBlock(FixtureView view, FixtureInstanceId id)
    {
        var pending = view.PendingAttack ??
            throw new InvalidOperationException("An offered block requires a pending Shrine attack.");
        var defender = view.Seats.First(seat => seat.Seat == view.Viewer);
        var opponent = view.Seats.First(seat => seat.Seat != view.Viewer);
        var attacker = opponent.Battlefield.First(being => being.Card.Id == pending.Attacker);
        var blocker = defender.Battlefield.First(being => being.Card.Id == id);
        var shrine = defender.Shrines.First(shrine => shrine.Id == pending.Shrine);
        var vitalityAfterHit = blocker.Card.Vitality - blocker.Damage - attacker.Card.Attack;
        var removesAttacker = blocker.Card.Attack >= attacker.Card.Vitality - attacker.Damage;
        var preventsBreak = attacker.Card.Attack >= shrine.RemainingVitality;

        var priority = (vitalityAfterHit > 0, removesAttacker, preventsBreak) switch
        {
            (true, true, _) => 0,
            (true, false, _) => 1,
            (false, true, _) => 2,
            (false, false, true) => 3,
            _ => 5,
        };
        return new Rank(priority, -vitalityAfterHit, SourceId: id.Value);
    }

    private readonly record struct Rank(
        int Priority,
        int First = 0,
        int Second = 0,
        int Third = 0,
        string SourceId = "",
        string TargetId = "");
}
