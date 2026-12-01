namespace MythicDuel.Engine.FixtureContracts;

// A revealed instance keeps its actor-visible ID across permitted zone changes.
public readonly record struct FixtureInstanceId(string Value);

public readonly record struct FixtureShrineId(string Value);

// Opaque actor-local identity and version of the decision.
public readonly record struct FixtureDecisionToken(string Value);

public abstract record FixtureAttackTarget
{
    private FixtureAttackTarget() { }

    public sealed record Being(FixtureInstanceId Id) : FixtureAttackTarget;
    public sealed record Shrine(FixtureShrineId Id) : FixtureAttackTarget;
}

// Within a decision, action type and typed parameters identify the candidate.
public abstract record FixtureAction
{
    private FixtureAction() { }

    public sealed record Play(FixtureInstanceId Card) : FixtureAction;

    // Finish the current Main1, Combat, or Main2 window.
    public sealed record Advance : FixtureAction;

    public sealed record DeclareAttack(FixtureInstanceId Attacker, FixtureAttackTarget Target) : FixtureAction;

    // Both defense replies refer to the fixed Shrine in the pending attack.
    public sealed record Block(FixtureInstanceId Blocker) : FixtureAction;
    public sealed record PassBlock : FixtureAction;

    public sealed record RetainOne(FixtureInstanceId Card) : FixtureAction;
    public sealed record RetainNone : FixtureAction;
}

public readonly record struct FixtureCost(int Offerings, int Memory, int StandardAssaults);

public sealed record FixtureCandidate(FixtureAction Action, FixtureCost Cost, string? Explanation = null);
