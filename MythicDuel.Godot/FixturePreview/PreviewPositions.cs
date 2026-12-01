using System.Collections.Immutable;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Ids;

namespace MythicDuel.Godot.FixturePreview;

internal static class PreviewPositions
{
    private static readonly FixtureCost Free = new(0, 0, 0);
    private static readonly FixtureInstanceId X = new("X");
    private static readonly FixtureInstanceId Y = new("Y");
    private static readonly FixtureInstanceId A = new("A");
    private static readonly FixtureInstanceId B = new("B");
    private static readonly FixtureShrineId Shrine = new("S2-1");

    public static FixtureView Create(FixtureWindow window, FixtureSeat viewer)
    {
        var defense = window == FixtureWindow.PendingDefense;
        var required = defense ? FixtureSeat.Seat2 : FixtureSeat.Seat1;
        var seat1Hand = window == FixtureWindow.Retain
            ? ImmutableArray.Create(Card("H1", "Reed Keeper", 1, 2), Card("H2", "Stone Watch", 2, 3))
            : [Card("H4", "River Scout", 2, 1)];
        var seat2Hand = ImmutableArray.Create(Card("H5", "Marsh Warden", 1, 4));
        var seat1 = new FixtureSeatView(
            FixtureSeat.Seat1,
            Deck("river"),
            seat1Hand.Length,
            9,
            new(2, 3, 0, 2, 5, window == FixtureWindow.Combat ? 2 : 1),
            [new(Card(X.Value, "River Hunter", 3, 2), 0, !defense), new(Card(Y.Value, "Young Hunter", 2, 1), 0, true)],
            Shrines("S1", 0),
            []);
        var seat2 = new FixtureSeatView(
            FixtureSeat.Seat2,
            Deck("stone"),
            seat2Hand.Length,
            8,
            new(1, 3, 0, 3, 5, 0),
            [
                new(Card(A.Value, "Stone Guard", 1, 4), 0, true),
                new(Card(B.Value, "Black-Tooth Smith", 2, 3), 0, true),
                new(Card("C", "Young Hunter", 2, 1), 0, false),
            ],
            Shrines("S2", 4),
            []);

        return new FixtureView(
            viewer,
            new(1),
            6,
            FixtureSeat.Seat1,
            window,
            required,
            [seat1, seat2],
            viewer == FixtureSeat.Seat1 ? seat1Hand : seat2Hand,
            defense ? new FixturePendingAttack(X, Shrine) : null,
            viewer == required ? Decision(window, seat2, seat1Hand) : null,
            null,
            defense ? ["Seat 1 declared an attack on Seat 2's River Shrine."] : [],
            defense ? DefenseFeedback(viewer) : []);
    }

    private static FixtureDecision Decision(
        FixtureWindow window,
        FixtureSeatView defender,
        ImmutableArray<FixtureCardView> hand) => window switch
    {
        FixtureWindow.Combat => new(new("preview-combat-1"), CombatChoices(defender)),
        FixtureWindow.PendingDefense => new(new("preview-defense-1"),
            [
                new(new FixtureAction.Block(A), Free),
                new(new FixtureAction.Block(B), Free),
                new(new FixtureAction.PassBlock(), Free),
            ]),
        FixtureWindow.Retain => new(new("preview-retain-1"),
            [..hand.Select(card => new FixtureCandidate(new FixtureAction.RetainOne(card.Id), Free)),
                new(new FixtureAction.RetainNone(), Free)]),
        _ => throw new ArgumentOutOfRangeException(nameof(window)),
    };

    private static ImmutableArray<FixtureCandidate> CombatChoices(FixtureSeatView defender)
    {
        var targets = defender.Battlefield.Select(being => (FixtureAttackTarget)new FixtureAttackTarget.Being(being.Card.Id))
            .Concat(defender.Shrines.Select(shrine => new FixtureAttackTarget.Shrine(shrine.Id)));
        var attacks =
            from attacker in new[] { X, Y }
            from target in targets
            select new FixtureCandidate(new FixtureAction.DeclareAttack(attacker, target), new(0, 0, 1));
        return [..attacks, new(new FixtureAction.Advance(), Free)];
    }

    private static ImmutableArray<FixtureCommandFeedback> DefenseFeedback(FixtureSeat viewer) =>
        viewer == FixtureSeat.Seat1
            ? [new FixtureCommandFeedback.Committed(new("preview-prior-attack"))]
            : [new FixtureCommandFeedback.Rejected(new("preview-prior-reply"), FixtureRejection.StaleDecision)];

    private static FixtureCardView Card(string id, string name, int attack, int vitality) =>
        new(new FixtureInstanceId(id), new CardDefinitionId(name), name, attack, vitality, 1);

    private static FixtureDeckView Deck(string id) => new(new FactionId(id), new DeckId(id), []);

    private static ImmutableArray<FixtureShrineView> Shrines(string seat, int firstDamage) =>
        [
            new(new($"{seat}-1"), "River Shrine", 10, firstDamage),
            new(new($"{seat}-2"), "Stone Shrine", 10, 0),
            new(new($"{seat}-3"), "Grove Shrine", 10, 0),
        ];
}
