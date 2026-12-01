using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json.Serialization;
using MythicDuel.Engine.FixtureCombat.Calculation;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Ids;

namespace MythicDuel.Engine.Session;

public sealed record DuelCard(FixtureInstanceId Id, CardDefinitionId Definition, FixtureSeat Owner);

// The seat containing a Being on its Battlefield is its controller.
public sealed record DuelBeing(DuelCard Card, int EnteredOnTurn, int Damage, bool IsReady);

public sealed record DuelShrine(FixtureShrineId Id, int Damage);

public sealed record DuelSeat(
    FixtureSeat Seat,
    int PersonalTurn,
    int Offerings,
    int MaximumOfferings,
    int StandardAssaultsRemaining,
    ImmutableArray<DuelCard> Deck,
    ImmutableArray<DuelCard> Hand,
    ImmutableArray<DuelBeing> Battlefield,
    ImmutableArray<DuelCard> Discard,
    ImmutableArray<DuelCard> Forgotten,
    ImmutableArray<DuelShrine> Shrines);

public sealed record DuelDecision(FixtureSeat Actor, long Version)
{
    public FixtureDecisionToken Token => new($"d-{Version.ToString(CultureInfo.InvariantCulture)}");
}

public sealed record DuelPendingAttack(
    FixtureInstanceId Attacker,
    FixtureShrineId Shrine,
    FixtureSeat Defender,
    FixtureWindow ResumeWindow);

public sealed record DuelPlayFact(long Id, FixtureSeat Seat, FixtureInstanceId Card, CardDefinitionId Definition);

public sealed record DuelPosition(
    int Turn,
    FixtureSeat ActiveSeat,
    FixtureWindow Window,
    ImmutableArray<DuelSeat> Seats,
    DuelDecision? Decision,
    DuelPendingAttack? PendingAttack,
    FixtureWin? Result,
    DuelPlayFact? LastPlay)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<FixtureCombatFact> LastCombat { get; init; }

    public DuelSeat For(FixtureSeat seat) => seat switch
    {
        FixtureSeat.Seat1 => Seats[0],
        FixtureSeat.Seat2 => Seats[1],
        _ => throw new ArgumentOutOfRangeException(nameof(seat)),
    };

    public DuelPosition WithSeat(DuelSeat seat) => seat.Seat switch
    {
        FixtureSeat.Seat1 => this with { Seats = Seats.SetItem(0, seat) },
        FixtureSeat.Seat2 => this with { Seats = Seats.SetItem(1, seat) },
        _ => throw new ArgumentOutOfRangeException(nameof(seat)),
    };

    public static FixtureSeat Opponent(FixtureSeat seat) => seat switch
    {
        FixtureSeat.Seat1 => FixtureSeat.Seat2,
        FixtureSeat.Seat2 => FixtureSeat.Seat1,
        _ => throw new ArgumentOutOfRangeException(nameof(seat)),
    };
}
