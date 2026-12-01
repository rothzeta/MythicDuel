using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using MythicDuel.Engine.FixtureCombat.Calculation;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Operations;

namespace MythicDuel.Engine.FixtureCombat.Resolution;

public static class FixtureCombatFacts
{
    public static readonly SchemaId Schema = new("mythicduel.fixture-combat-v1");

    internal static Fact Encode(FixtureCombatFact fact) => new(Schema, FixtureEncoding.Encode(fact));

    public static FixtureCombatFact Decode(Fact fact) => fact.Kind == Schema
        ? FixtureEncoding.Decode<FixtureCombatFact>(fact.Payload)
        : throw new ArgumentException("Expected a fixture combat fact.", nameof(fact));

    internal static void ConfigureJsonType(JsonTypeInfo type)
    {
        if (type.Type == typeof(FixtureAttackTarget))
        {
            type.PolymorphismOptions = new()
            {
                TypeDiscriminatorPropertyName = "kind",
                DerivedTypes =
                {
                    new(typeof(FixtureAttackTarget.Being), "being"),
                    new(typeof(FixtureAttackTarget.Shrine), "shrine"),
                },
            };
        }
        if (type.Type == typeof(FixtureCombatFact))
        {
            type.PolymorphismOptions = new()
            {
                TypeDiscriminatorPropertyName = "kind",
                DerivedTypes =
                {
                    new(typeof(FixtureCombatFact.AttackDeclared), "attack-declared"),
                    new(typeof(FixtureCombatFact.BeingDamaged), "being-damaged"),
                    new(typeof(FixtureCombatFact.BeingDiscarded), "being-discarded"),
                    new(typeof(FixtureCombatFact.ShrineDamaged), "shrine-damaged"),
                    new(typeof(FixtureCombatFact.ShrineBroken), "shrine-broken"),
                    new(typeof(FixtureCombatFact.DuelWon), "duel-won"),
                },
            };
        }
    }

    internal static bool IsPublic(DuelPosition position)
    {
        if (position.LastCombat.IsDefault)
            return true;
        if (position.LastCombat.IsEmpty ||
            position.Window is not (FixtureWindow.Combat or FixtureWindow.PendingDefense or FixtureWindow.Terminal))
            return false;

        // A Being removed by the latest combat operation stays visible in Discard.
        bool KnownBeing(FixtureInstanceId id) => position.Seats.Any(seat =>
            seat.Battlefield.Any(being => being.Card.Id == id) || seat.Discard.Any(card => card.Id == id));
        bool KnownShrine(FixtureShrineId id) => position.Seats.Any(seat => seat.Shrines.Any(shrine => shrine.Id == id));

        return position.LastCombat.All(fact => fact switch
        {
            FixtureCombatFact.AttackDeclared declaration => declaration.Seat == position.ActiveSeat &&
                KnownBeing(declaration.Attacker) && (declaration.Target switch
                {
                    FixtureAttackTarget.Being target => KnownBeing(target.Id),
                    FixtureAttackTarget.Shrine target => KnownShrine(target.Id),
                    _ => false,
                }),
            FixtureCombatFact.BeingDamaged damage => KnownBeing(damage.Being) && damage.Amount >= 0 &&
                damage.TotalDamage >= damage.Amount,
            FixtureCombatFact.BeingDiscarded removed => removed.Owner is FixtureSeat.Seat1 or FixtureSeat.Seat2 &&
                position.For(removed.Owner).Discard.Any(card => card.Id == removed.Being),
            FixtureCombatFact.ShrineDamaged damage => KnownShrine(damage.Shrine) && damage.Amount >= 0 &&
                damage.TotalDamage >= damage.Amount,
            FixtureCombatFact.ShrineBroken broken => KnownShrine(broken.Shrine),
            FixtureCombatFact.DuelWon won => won.Result is not null && won.Result == position.Result,
            _ => false,
        });
    }
}
