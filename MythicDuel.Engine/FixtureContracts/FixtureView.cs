using System.Collections.Immutable;
using MythicDuel.Engine.Ids;

namespace MythicDuel.Engine.FixtureContracts;

public enum FixtureSeat
{
    Seat1 = 1,
    Seat2 = 2,
}

public enum FixtureWindow
{
    Main1,
    Combat,
    PendingDefense,
    Main2,
    Retain,
    Terminal,
}

public sealed record FixtureCardView(
    FixtureInstanceId Id,
    CardDefinitionId Definition,
    string Name,
    int Attack,
    int Vitality,
    int OfferingCost);

public sealed record FixtureBeingView(FixtureCardView Card, int Damage, bool IsReady);

public sealed record FixtureShrineView(FixtureShrineId Id, string Name, int Vitality, int Damage)
{
    public int RemainingVitality => Math.Max(0, Vitality - Damage);

    public bool IsBroken => RemainingVitality == 0;
}

public sealed record FixtureDeckEntry(CardDefinitionId Definition, int Count);

public sealed record FixtureDeckView(
    FactionId Faction,
    DeckId Deck,
    ImmutableArray<FixtureDeckEntry> Composition);

public sealed record FixtureResources(
    int Offerings,
    int MaximumOfferings,
    int Memory,
    int Presence,
    int MaximumPresence,
    int StandardAssaultsRemaining);

public sealed record FixtureSeatView(
    FixtureSeat Seat,
    FixtureDeckView Deck,
    int HandCount,
    int DeckCount,
    FixtureResources Resources,
    ImmutableArray<FixtureBeingView> Battlefield,
    ImmutableArray<FixtureShrineView> Shrines,
    ImmutableArray<FixtureCardView> Discard);

public sealed record FixturePendingAttack(FixtureInstanceId Attacker, FixtureShrineId Shrine);

// Order IDs ordinally. List plays by card ID, then advance. List attacks by
// attacker ID, target kind (Being before Shrine), and target ID, then advance.
// List blocks by blocker ID, then pass, and retain-one choices by card ID, then retain-none.
public sealed record FixtureDecision(
    FixtureDecisionToken Token,
    ImmutableArray<FixtureCandidate> Candidates);

public sealed record FixtureWin(FixtureSeat Winner, FixtureSeat Loser);

// Hand and OwnFeedback belong to Viewer. Decision belongs only to RequiredActor.
// PendingAttack and PublicFeedback are visible to both actors.
public sealed record FixtureView(
    FixtureSeat Viewer,
    FixtureViewRevision Revision,
    int Turn,
    FixtureSeat ActiveSeat,
    FixtureWindow Window,
    FixtureSeat? RequiredActor,
    ImmutableArray<FixtureSeatView> Seats,
    ImmutableArray<FixtureCardView> Hand,
    FixturePendingAttack? PendingAttack,
    FixtureDecision? Decision,
    FixtureWin? Result,
    ImmutableArray<string> PublicFeedback,
    ImmutableArray<FixtureCommandFeedback> OwnFeedback);
