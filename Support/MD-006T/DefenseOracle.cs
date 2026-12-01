using System.Collections.Immutable;
using MythicDuel.Engine.FixtureContracts;
using static MythicDuel.Engine.FixtureContracts.FixtureSeat;
using static MythicDuel.Support.MD006T.ActorComparison;

namespace MythicDuel.Support.MD006T;

public sealed record ActorPair(FixtureView Seat1, FixtureView Seat2)
{
    public FixtureView For(FixtureSeat seat) => seat == FixtureSeat.Seat1 ? Seat1 : Seat2;
}

public sealed record DefenseBeing(FixtureInstanceId Id, FixtureSeat Seat, int Attack, int Vitality, bool Ready);
public sealed record DefenseShrine(FixtureShrineId Id, FixtureSeat Seat, int Vitality, int Damage);

public sealed record DefenseReply(
    FixtureAction Action,
    FixtureAttackTarget EffectiveTarget,
    FixtureCost Cost,
    int TargetDamageTaken,
    int AttackerDamageTaken);

public static class DefenseOracle
{
    public static readonly FixtureInstanceId X = new("X");
    public static readonly FixtureInstanceId Y = new("Y");
    public static readonly FixtureInstanceId A = new("A");
    public static readonly FixtureInstanceId B = new("B");
    public static readonly FixtureInstanceId C = new("C");
    public static readonly FixtureShrineId Target = new("S2-1");
    public static readonly FixtureAction.DeclareAttack Declaration = new(X, new FixtureAttackTarget.Shrine(Target));
    public static readonly FixtureAction.Block ForgedBlock = new(C);
    public static readonly FixtureCost DeclarationCost = new(0, 0, 1);
    public static readonly FixtureCost ReplyCost = new(0, 0, 0);

    public const int Turn = 6;
    public const int OpeningAssaults = 2;
    public const int PendingAssaults = 1;
    public const int Seat1Offerings = 2;
    public const int Seat2Offerings = 1;

    public static ImmutableArray<DefenseBeing> Beings { get; } =
    [
        new(X, Seat1, 3, 2, true),
        new(Y, Seat1, 2, 1, true),
        new(A, Seat2, 1, 4, true),
        new(B, Seat2, 2, 3, true),
        new(C, Seat2, 2, 1, false)
    ];

    public static ImmutableArray<DefenseShrine> Shrines { get; } =
    [
        new(new("S1-1"), Seat1, 10, 0),
        new(new("S1-2"), Seat1, 10, 0),
        new(new("S1-3"), Seat1, 10, 0),
        new(Target, Seat2, 10, 4),
        new(new("S2-2"), Seat2, 10, 0),
        new(new("S2-3"), Seat2, 10, 0)
    ];

    public static ImmutableArray<DefenseReply> Replies { get; } =
    [
        new(new FixtureAction.Block(A), new FixtureAttackTarget.Being(A), ReplyCost, 3, 1),
        new(new FixtureAction.Block(B), new FixtureAttackTarget.Being(B), ReplyCost, 3, 2),
        new(new FixtureAction.PassBlock(), new FixtureAttackTarget.Shrine(Target), ReplyCost, 3, 0)
    ];

    public static void CheckOpening(ActorPair observed, bool exhaustBlockers = false)
    {
        var label = exhaustBlockers ? "zero-blocker opening" : "defense opening";
        CheckBoundary(label, observed, FixtureWindow.Combat, Seat1, null, OpeningAssaults);
        CheckBoard(label, observed.Seat1, exhaustedAttacker: false, exhaustBlockers);
        RequireAttackCandidates(label, observed.Seat1, [X, Y], [A, B, C]);
    }

    public static FixtureDecisionToken CheckPending(ActorPair observed)
    {
        const string label = "pending defense";
        CheckBoundary(label, observed, FixtureWindow.PendingDefense, Seat2, new(X, Target), PendingAssaults);
        CheckBoard(label, observed.Seat1, exhaustedAttacker: true);
        RequireCandidates(label, Replies.Select(reply => (reply.Action, reply.Cost)), observed.Seat2.Decision!.Candidates);
        return observed.Seat2.Decision.Token;
    }

    public static void CheckResolved(FixtureAction action, ActorPair observed)
    {
        var label = $"resolved {action}";
        CheckBoundary(label, observed, FixtureWindow.Combat, Seat1, null, PendingAssaults);

        var (removed, targets, damageA, damageX, shrineDamage) = action switch
        {
            FixtureAction.Block { Blocker: var id } when id == A =>
                (Array.Empty<FixtureInstanceId>(), new[] { A, B, C }, 3, 1, 4),
            FixtureAction.Block { Blocker: var id } when id == B =>
                (new[] { X, B }, new[] { A, C }, 0, 0, 4),
            FixtureAction.PassBlock =>
                (Array.Empty<FixtureInstanceId>(), new[] { A, B, C }, 0, 0, 7),
            _ => throw new ObservationMismatch($"{label}: unknown defense reply")
        };

        CheckBoard(label, observed.Seat1, exhaustedAttacker: true,
            removed: removed, damageA: damageA, damageX: damageX, shrineDamage: shrineDamage);
        RequireAttackCandidates(label, observed.Seat1, [Y], targets);
    }

    public static void CheckNoBlockers(ActorPair observed)
    {
        const string label = "zero eligible blockers";
        CheckBoundary(label, observed, FixtureWindow.Combat, Seat1, null, PendingAssaults);
        CheckBoard(label, observed.Seat1, exhaustedAttacker: true, exhaustBlockers: true, shrineDamage: 7);
        RequireAttackCandidates(label, observed.Seat1, [Y], [A, B, C]);
    }

    // Call with a saved pending pair for Block C, or a saved resolved pair for a consumed token.
    public static void CheckRefusal(
        string label,
        ActorPair before,
        ActorPair after,
        FixtureSeat requester,
        FixtureCommandKey key,
        FixtureRejection reason,
        CommandTrace command)
    {
        CommandOracle.CheckAdmitted(label, key, command, new FixtureCommandFeedback.Rejected(key, reason));

        var other = requester == Seat1 ? Seat2 : Seat1;
        EqualView(label, before.For(other), after.For(other));
        var prior = before.For(requester);
        var current = after.For(requester);
        RequireRights(label, after.For(other), other);
        RequireRights(label, current, requester);
        Require(current.Revision != prior.Revision, label, "own rejection did not change actor revision");
        Require(current.OwnFeedback.Contains(new FixtureCommandFeedback.Rejected(key, reason)),
            label, "requester did not retain safe rejection feedback");
        EqualView(label, prior, current with { Revision = prior.Revision, OwnFeedback = prior.OwnFeedback });
    }

    private static void CheckBoundary(
        string label,
        ActorPair pair,
        FixtureWindow window,
        FixtureSeat required,
        FixturePendingAttack? attack,
        int assaults)
    {
        RequireRights(label, pair.Seat1, Seat1);
        RequireRights(label, pair.Seat2, Seat2);
        SharedView(label, pair.Seat1, pair.Seat2);
        var view = pair.Seat1;
        Require(view.Turn == Turn && view.ActiveSeat == Seat1 && view.Window == window &&
                view.RequiredActor == required && view.PendingAttack == attack && view.Result is null,
            label, "turn, decision owner, attack context or result differs");
        var first = Seat(view, Seat1).Resources;
        var second = Seat(view, Seat2).Resources;
        Require(first.Offerings == Seat1Offerings && second.Offerings == Seat2Offerings &&
                first.Memory == 0 && second.Memory == 0 && first.StandardAssaultsRemaining == assaults &&
                second.StandardAssaultsRemaining == 0,
            label, "available Offerings, Memory or Standard Assault budget differs");
        Require(first.Presence == Seat(view, Seat1).Battlefield.Length &&
                second.Presence == Seat(view, Seat2).Battlefield.Length &&
                first.MaximumPresence == 5 && second.MaximumPresence == 5,
            label, "Presence differs");
    }

    private static void CheckBoard(
        string label,
        FixtureView view,
        bool exhaustedAttacker,
        bool exhaustBlockers = false,
        FixtureInstanceId[]? removed = null,
        int damageA = 0,
        int damageX = 0,
        int shrineDamage = 4)
    {
        removed ??= [];
        foreach (var seat in view.Seats)
        {
            var expectedBeings = Beings.Where(being => being.Seat == seat.Seat && !removed.Contains(being.Id))
                .OrderBy(being => being.Id.Value, StringComparer.Ordinal);
            var observedBeings = seat.Battlefield.OrderBy(being => being.Card.Id.Value, StringComparer.Ordinal);
            var expected = expectedBeings.Select(being =>
            {
                var ready = being.Ready && !(being.Id == X && exhaustedAttacker) &&
                            !((being.Id == A || being.Id == B) && exhaustBlockers);
                var damage = being.Id == A ? damageA : being.Id == X ? damageX : 0;
                return (being.Id, being.Attack, being.Vitality, ready, damage);
            });
            Require(expected.SequenceEqual(observedBeings.Select(being =>
                    (being.Card.Id, being.Card.Attack, being.Card.Vitality, being.IsReady, being.Damage))),
                label, $"{seat.Seat} Battlefield differs");

            var discarded = Beings.Where(being => being.Seat == seat.Seat && removed.Contains(being.Id))
                .Select(being => being.Id).OrderBy(id => id.Value, StringComparer.Ordinal);
            Require(discarded.SequenceEqual(seat.Discard.Select(card => card.Id)
                    .OrderBy(id => id.Value, StringComparer.Ordinal)),
                label, $"{seat.Seat} Discard differs");

            var shrines = Shrines.Where(shrine => shrine.Seat == seat.Seat)
                .Select(shrine => (shrine.Id, shrine.Vitality, shrine.Id == Target ? shrineDamage : shrine.Damage))
                .OrderBy(shrine => shrine.Id.Value, StringComparer.Ordinal);
            Require(shrines.SequenceEqual(seat.Shrines.Select(shrine => (shrine.Id, shrine.Vitality, shrine.Damage))
                    .OrderBy(shrine => shrine.Id.Value, StringComparer.Ordinal)),
                label, $"{seat.Seat} Shrine damage or identity differs");
        }
    }

    private static void RequireAttackCandidates(
        string label,
        FixtureView view,
        FixtureInstanceId[] attackers,
        FixtureInstanceId[] defenders)
    {
        var targets = defenders.Select(id => (FixtureAttackTarget)new FixtureAttackTarget.Being(id))
            .Concat(Shrines.Where(shrine => shrine.Seat == Seat2)
                .Select(shrine => new FixtureAttackTarget.Shrine(shrine.Id)));
        var choices = from attacker in attackers
                      from target in targets
                      select ((FixtureAction)new FixtureAction.DeclareAttack(attacker, target), DeclarationCost);
        RequireCandidates(label, choices.Append((new FixtureAction.Advance(), ReplyCost)), view.Decision!.Candidates);
    }
}
