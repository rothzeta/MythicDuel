using System.Collections.Immutable;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;

namespace MythicDuel.Engine.FixtureCombat.Calculation;

public static class FixtureCombat
{
    private static readonly FixtureCost DeclarationCost = new(Offerings: 0, Memory: 0, StandardAssaults: 1);
    private static readonly FixtureCost ReplyCost = new(Offerings: 0, Memory: 0, StandardAssaults: 0);

    // Advance belongs to the turn calculation. These are the combat-specific candidates.
    public static ImmutableArray<FixtureCandidate> Candidates(DuelPosition position, FixtureSeat actor)
    {
        if (position.Result is not null || position.Decision?.Actor != actor)
            return [];

        if (position.Window == FixtureWindow.PendingDefense && position.PendingAttack is { } pending)
        {
            return [.. EligibleBlockers(position.For(pending.Defender))
                .OrderBy(being => being.Card.Id.Value, StringComparer.Ordinal)
                .Select(being => new FixtureCandidate(new FixtureAction.Block(being.Card.Id), ReplyCost)),
                new(new FixtureAction.PassBlock(), ReplyCost)];
        }

        if (position.Window != FixtureWindow.Combat)
            return [];

        var offense = position.For(actor);
        if (offense.StandardAssaultsRemaining == 0)
            return [];

        var defense = position.For(DuelPosition.Opponent(actor));
        var targets = AttackTargets(defense).ToImmutableArray();
        return [.. offense.Battlefield
            .Where(being => being.IsReady && being.EnteredOnTurn < position.Turn)
            .OrderBy(being => being.Card.Id.Value, StringComparer.Ordinal)
            .SelectMany(being => targets.Select(target => new FixtureCandidate(
                new FixtureAction.DeclareAttack(being.Card.Id, target), DeclarationCost)))];
    }

    public static FixtureCombatOutcome Apply(
        FixtureSetup setup,
        DuelPosition position,
        FixtureSeat actor,
        FixtureDecisionToken token,
        FixtureAction action)
    {
        if (position.Result is not null || position.Window == FixtureWindow.Terminal)
            return new FixtureCombatOutcome.Rejected(FixtureCombatRejection.Terminal);
        if (position.Decision is not { } decision || decision.Actor != actor)
            return new FixtureCombatOutcome.Rejected(FixtureCombatRejection.WrongActor);
        if (decision.Token != token)
            return new FixtureCombatOutcome.Rejected(FixtureCombatRejection.StaleDecision);
        if (action is FixtureAction.DeclareAttack && position.Window == FixtureWindow.Combat &&
            position.For(actor).StandardAssaultsRemaining == 0)
            return new FixtureCombatOutcome.Rejected(FixtureCombatRejection.NoAssaultsRemaining);
        if (!Candidates(position, actor).Any(candidate => candidate.Action == action))
            return new FixtureCombatOutcome.Rejected(FixtureCombatRejection.IllegalChoice);

        var facts = ImmutableArray.CreateBuilder<FixtureCombatFact>();
        if (action is FixtureAction.DeclareAttack attack)
        {
            var outcome = Declare(setup, position, attack, facts);
            return new FixtureCombatOutcome.Accepted(outcome, DeclarationCost, facts.ToImmutable());
        }

        // Only an eligible block or pass can reach the stored attack.
        var pending = position.PendingAttack!;
        var resolved = action is FixtureAction.Block block
            ? ResolveBeingCombat(setup, position, pending.Attacker, block.Blocker, facts)
            : ResolveShrineAttack(setup, position, pending.Attacker, pending.Shrine, facts);
        return new FixtureCombatOutcome.Accepted(resolved, ReplyCost, facts.ToImmutable());
    }

    private static IEnumerable<FixtureAttackTarget> AttackTargets(DuelSeat defense) =>
        defense.Battlefield.OrderBy(being => being.Card.Id.Value, StringComparer.Ordinal)
            .Select(being => (FixtureAttackTarget)new FixtureAttackTarget.Being(being.Card.Id))
            .Concat(defense.Shrines.Where(shrine => !IsBroken(shrine))
                .OrderBy(shrine => shrine.Id.Value, StringComparer.Ordinal)
                .Select(shrine => new FixtureAttackTarget.Shrine(shrine.Id)));

    private static IEnumerable<DuelBeing> EligibleBlockers(DuelSeat defense) =>
        defense.Battlefield.Where(being => being.IsReady);

    private static bool IsBroken(DuelShrine shrine) => shrine.Damage >= FixtureSetup.ShrineVitality;

    private static DuelPosition Declare(
        FixtureSetup setup,
        DuelPosition position,
        FixtureAction.DeclareAttack attack,
        ImmutableArray<FixtureCombatFact>.Builder facts)
    {
        var offense = position.For(position.ActiveSeat);
        var defense = position.For(DuelPosition.Opponent(position.ActiveSeat));
        var attacker = FindBeing(offense, attack.Attacker);
        var charged = ReplaceSeat(position, offense with
        {
            Battlefield = offense.Battlefield.Replace(attacker, attacker with { IsReady = false }),
            StandardAssaultsRemaining = offense.StandardAssaultsRemaining - DeclarationCost.StandardAssaults,
        });
        facts.Add(new FixtureCombatFact.AttackDeclared(offense.Seat, attack.Attacker, attack.Target));

        if (attack.Target is FixtureAttackTarget.Being being)
            return ResolveBeingCombat(setup, charged, attack.Attacker, being.Id, facts);

        var shrine = ((FixtureAttackTarget.Shrine)attack.Target).Id;
        if (!EligibleBlockers(defense).Any())
            return ResolveShrineAttack(setup, charged, attack.Attacker, shrine, facts);

        return charged with
        {
            Window = FixtureWindow.PendingDefense,
            Decision = NextDecision(position, defense.Seat),
            PendingAttack = new(attack.Attacker, shrine, defense.Seat, FixtureWindow.Combat),
        };
    }

    private static DuelPosition ResolveBeingCombat(
        FixtureSetup setup,
        DuelPosition position,
        FixtureInstanceId attackerId,
        FixtureInstanceId defenderId,
        ImmutableArray<FixtureCombatFact>.Builder facts)
    {
        var offense = position.ActiveSeat;
        var defense = DuelPosition.Opponent(offense);
        var attacker = FindBeing(position.For(offense), attackerId);
        var defender = FindBeing(position.For(defense), defenderId);
        var attacking = setup.Definition(attacker.Card.Definition);
        var defending = setup.Definition(defender.Card.Definition);
        var defenderDamage = (long)defender.Damage + attacking.Attack;
        var attackerDamage = (long)attacker.Damage + defending.Attack;

        facts.Add(new FixtureCombatFact.BeingDamaged(defenderId, attacking.Attack, defenderDamage));
        facts.Add(new FixtureCombatFact.BeingDamaged(attackerId, defending.Attack, attackerDamage));
        var afterHit = ApplyBeingDamage(position, defense, defender, defenderDamage, defending.Vitality, facts);
        var afterCounter = ApplyBeingDamage(afterHit, offense, attacker, attackerDamage, attacking.Vitality, facts);
        return ResumeCombat(afterCounter);
    }

    private static DuelPosition ApplyBeingDamage(
        DuelPosition position,
        FixtureSeat controller,
        DuelBeing being,
        long damage,
        int vitality,
        ImmutableArray<FixtureCombatFact>.Builder facts)
    {
        var side = position.For(controller);
        if (damage < vitality)
        {
            return ReplaceSeat(position, side with
            {
                Battlefield = side.Battlefield.Replace(being, being with { Damage = (int)damage }),
            });
        }

        var removed = ReplaceSeat(position, side with { Battlefield = side.Battlefield.Remove(being) });
        var owner = removed.For(being.Card.Owner);
        facts.Add(new FixtureCombatFact.BeingDiscarded(being.Card.Id, owner.Seat));
        return ReplaceSeat(removed, owner with { Discard = owner.Discard.Add(being.Card) });
    }

    private static DuelPosition ResolveShrineAttack(
        FixtureSetup setup,
        DuelPosition position,
        FixtureInstanceId attackerId,
        FixtureShrineId shrineId,
        ImmutableArray<FixtureCombatFact>.Builder facts)
    {
        var offense = position.For(position.ActiveSeat);
        var defense = position.For(DuelPosition.Opponent(offense.Seat));
        var attacker = FindBeing(offense, attackerId);
        var shrine = defense.Shrines.Single(shrine => shrine.Id == shrineId);
        var attack = setup.Definition(attacker.Card.Definition).Attack;
        var hit = shrine with { Damage = checked(shrine.Damage + attack) };
        var changedDefense = defense with { Shrines = defense.Shrines.Replace(shrine, hit) };
        var damaged = ReplaceSeat(position, changedDefense);
        facts.Add(new FixtureCombatFact.ShrineDamaged(shrine.Id, attack, hit.Damage));
        if (IsBroken(hit))
            facts.Add(new FixtureCombatFact.ShrineBroken(shrine.Id));

        if (!changedDefense.Shrines.All(IsBroken))
            return ResumeCombat(damaged);

        var result = new FixtureWin(offense.Seat, defense.Seat);
        facts.Add(new FixtureCombatFact.DuelWon(result));
        return damaged with
        {
            Window = FixtureWindow.Terminal,
            Decision = null,
            PendingAttack = null,
            Result = result,
        };
    }

    private static DuelPosition ResumeCombat(DuelPosition position) => position with
    {
        Window = position.PendingAttack?.ResumeWindow ?? FixtureWindow.Combat,
        Decision = NextDecision(position, position.ActiveSeat),
        PendingAttack = null,
    };

    private static DuelDecision NextDecision(DuelPosition position, FixtureSeat actor) =>
        new(actor, checked(position.Decision!.Version + 1));

    private static DuelBeing FindBeing(DuelSeat seat, FixtureInstanceId id) =>
        seat.Battlefield.Single(being => being.Card.Id == id);

    private static DuelPosition ReplaceSeat(DuelPosition position, DuelSeat seat) =>
        position with { Seats = position.Seats.SetItem((int)seat.Seat - 1, seat) };
}
