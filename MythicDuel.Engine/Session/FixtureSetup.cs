using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Ids;
using Raqia.Runtime.Contracts;

namespace MythicDuel.Engine.Session;

public sealed record DuelBeingDefinition(CardDefinitionId Id, string Name, int Attack, int Vitality, int OfferingCost);

public sealed record DuelLoadout(FactionId Faction, DeckId Deck, ImmutableArray<CardDefinitionId> Cards);

public sealed record FixtureSetup(ImmutableArray<DuelBeingDefinition> Beings, DuelLoadout Seat1, DuelLoadout Seat2)
{
    public const string Kind = "mythicduel.fixture-setup";
    public const string ContractVersion = "1.0.0";
    public const string DefinitionId = "duel";
    public const int DocumentVersion = 1;
    public const int HandLimit = 5;
    public const int PresenceLimit = 5;
    public const int OfferingLimit = 8;
    public const int StandardAssaultLimit = 2;
    public const int ShrineCount = 3;
    public const int ShrineVitality = 10;

    public DuelLoadout Loadout(FixtureSeat seat) => seat switch
    {
        FixtureSeat.Seat1 => Seat1,
        FixtureSeat.Seat2 => Seat2,
        _ => throw new ArgumentOutOfRangeException(nameof(seat)),
    };

    public DuelBeingDefinition Definition(CardDefinitionId id) => Beings.Single(being => being.Id == id);

    public static FixtureSetup Parse(JsonElement document)
    {
        var setup = document.Deserialize<PackageDefinition>(FixtureEncoding.Options)?.Setup
            ?? throw new ArgumentException("The definition must supply a fixture setup.");
        setup.Check();
        return setup;
    }

    public CanonicalPayload Encode() => FixtureEncoding.Encode(this);

    // This prepared Main1 position is the initialization seam for MD-004.
    public DuelPosition CreatePosition() => new(1, FixtureSeat.Seat1, FixtureWindow.Main1,
        [CreateSeat(FixtureSeat.Seat1), CreateSeat(FixtureSeat.Seat2)],
        new(FixtureSeat.Seat1, 1), null, null, null);

    public static FixtureShrineId ShrineId(FixtureSeat seat, int index) =>
        new(FormattableString.Invariant($"S{(int)seat}-{index}"));

    internal static FixtureInstanceId CardId(FixtureSeat seat, int index) =>
        new(FormattableString.Invariant($"S{(int)seat}-C{index + 1:D4}"));

    private DuelSeat CreateSeat(FixtureSeat seat)
    {
        // IDs are allocated from the loadout per seat and survive moves and restore.
        var cards = Loadout(seat).Cards.Select((definition, index) =>
            new DuelCard(CardId(seat, index), definition, seat))
            .ToImmutableArray();
        var turns = seat == FixtureSeat.Seat1 ? 1 : 0;
        ImmutableArray<DuelShrine> shrines = [.. Enumerable.Range(1, ShrineCount)
            .Select(index => new DuelShrine(ShrineId(seat, index), 0))];
        return new(seat, turns, turns, turns, 0,
            [.. cards.Skip(HandLimit)], [.. cards.Take(HandLimit)], [], [], [], shrines);
    }

    private void Check()
    {
        if (Beings.IsDefaultOrEmpty || Beings.Any(being => being is null ||
            !Identifier.IsValid(being.Id.Value) || string.IsNullOrWhiteSpace(being.Name) ||
            being.Attack < 0 || being.Vitality < 1 || being.OfferingCost is < 0 or > OfferingLimit) ||
            Beings.Select(being => being.Id).Distinct().Count() != Beings.Length)
            throw new ArgumentException("The fixture requires unique, valid Being definitions.");

        CheckLoadout(Seat1);
        CheckLoadout(Seat2);
        if (Seat1.Deck == Seat2.Deck &&
            (Seat1.Faction != Seat2.Faction || !Seat1.Cards.SequenceEqual(Seat2.Cards)))
            throw new ArgumentException("One Deck ID must identify one loadout.");
    }

    private void CheckLoadout(DuelLoadout loadout)
    {
        if (loadout is null || !Identifier.IsValid(loadout.Faction.Value) ||
            !Identifier.IsValid(loadout.Deck.Value) || loadout.Cards.IsDefaultOrEmpty ||
            loadout.Cards.Any(card => !Beings.Any(being => being.Id == card)))
            throw new ArgumentException("Each seat requires a legal fixture loadout.");
    }

    private sealed record PackageDefinition(int SchemaVersion, string Kind, string Id, FixtureSetup Setup);
}
