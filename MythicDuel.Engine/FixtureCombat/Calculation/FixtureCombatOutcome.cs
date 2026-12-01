using System.Collections.Immutable;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;

namespace MythicDuel.Engine.FixtureCombat.Calculation;

public enum FixtureCombatRejection
{
    Terminal,
    WrongActor,
    StaleDecision,
    NoAssaultsRemaining,
    IllegalChoice,
}

public abstract record FixtureCombatOutcome
{
    private FixtureCombatOutcome() { }

    public sealed record Rejected(FixtureCombatRejection Reason) : FixtureCombatOutcome;

    public sealed record Accepted(
        DuelPosition Position,
        FixtureCost Cost,
        ImmutableArray<FixtureCombatFact> Facts) : FixtureCombatOutcome;
}

// The caller records these outcomes with the accepted position in one operation.
public abstract record FixtureCombatFact
{
    private FixtureCombatFact() { }

    public sealed record AttackDeclared(
        FixtureSeat Seat, FixtureInstanceId Attacker, FixtureAttackTarget Target) : FixtureCombatFact;

    public sealed record BeingDamaged(
        FixtureInstanceId Being, int Amount, long TotalDamage) : FixtureCombatFact;

    public sealed record BeingDiscarded(FixtureInstanceId Being, FixtureSeat Owner) : FixtureCombatFact;

    public sealed record ShrineDamaged(
        FixtureShrineId Shrine, int Amount, int TotalDamage) : FixtureCombatFact;

    public sealed record ShrineBroken(FixtureShrineId Shrine) : FixtureCombatFact;

    public sealed record DuelWon(FixtureWin Result) : FixtureCombatFact;
}
