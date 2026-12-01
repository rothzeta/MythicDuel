using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureCombat.Calculation;
using MythicDuel.Engine.FixtureCombat.Resolution;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Contracts.Checkpoints;

internal static partial class Program
{
    private static void CheckBlockA(PreparedCombat prepared)
    {
        using var host = prepared.Open();
        var attacker = host.BindActor(First);
        var defender = host.BindActor(Second);
        Commit(host, attacker, "attack-a", Attack(X, Shrine));
        ExpectPending(attacker.Refresh(), defender.Refresh(), X, Shrine, DefenseToken);
        Commit(host, defender, "choose-a", new FixtureAction.Block(A));
        var blocked = host.ReadPosition();
        ExpectPayment(blocked, remaining: 1);
        Require(Find(blocked, First, X) is { Damage: 1, IsReady: false } &&
            Find(blocked, Second, A) is { Damage: 3, IsReady: true } &&
            blocked.For(Second).Shrines[0].Damage == 4, "Block A must exchange damage and leave A ready and the Shrine untouched.");
        ExpectFacts(host,
            new FixtureCombatFact.AttackDeclared(First, X, new FixtureAttackTarget.Shrine(Shrine)),
            new FixtureCombatFact.BeingDamaged(A, 3, 3),
            new FixtureCombatFact.BeingDamaged(X, 1, 1));
        ExpectCombat(attacker.Refresh(), new("d-14"), [Y], [A, B, C], [Shrine, OtherShrine, LastShrine]);

        Commit(host, attacker, "attack-second", Attack(Y, OtherShrine));
        ExpectPending(attacker.Refresh(), defender.Refresh(), Y, OtherShrine, new("d-15"));
        Commit(host, defender, "block-again", new FixtureAction.Block(A));
        var again = host.ReadPosition();
        ExpectPayment(again, remaining: 0);
        Require(again.For(First).Discard.Last().Id == Y && again.For(Second).Discard.Last().Id == A &&
            again.For(Second).Shrines[1].Damage == 0, "Surviving A must be able to block again for no additional charge.");
        ExpectCombat(attacker.Refresh(), new("d-16"), [], [B, C], [Shrine, OtherShrine, LastShrine]);
        Reject(host, attacker, "no-assault", Attack(X, Shrine), FixtureRejection.CostUnavailable);
        Console.WriteLine("Block A dealt 3 to A and 1 to X. A stayed ready and blocked Y again. Only finish remained at zero Assaults.");
    }

    private static void CheckPass(PreparedCombat prepared)
    {
        using var host = prepared.Open();
        var attacker = host.BindActor(First);
        var defender = host.BindActor(Second);
        Commit(host, attacker, "attack-pass", Attack(X, Shrine));
        ExpectPending(attacker.Refresh(), defender.Refresh(), X, Shrine, DefenseToken);
        Commit(host, defender, "pass", new FixtureAction.PassBlock());
        var passed = host.ReadPosition();
        ExpectPayment(passed, remaining: 1);
        Require(attacker.Refresh().Seats[1].Shrines[0] is { Damage: 7, RemainingVitality: 3, IsBroken: false } &&
            passed.Seats.SelectMany(seat => seat.Battlefield).All(being => being.Damage == 0) &&
            !Find(passed, First, X).IsReady && passed.Seats.All(seat => seat.Discard.Length == 1),
            "Pass must deal 3 to the fixed Shrine and leave the Being zones and damage intact.");
        ExpectFacts(host,
            new FixtureCombatFact.AttackDeclared(First, X, new FixtureAttackTarget.Shrine(Shrine)),
            new FixtureCombatFact.ShrineDamaged(Shrine, 3, 7));
        ExpectCombat(attacker.Refresh(), new("d-14"), [Y], [A, B, C], [Shrine, OtherShrine, LastShrine]);
        Commit(host, attacker, "finish-combat", new FixtureAction.Advance());
        Commit(host, attacker, "finish-main2", new FixtureAction.Advance());
        Commit(host, attacker, "end-pass-turn", new FixtureAction.RetainNone());
        Require(defender.Refresh() is { Window: FixtureWindow.Main1, ActiveSeat: Second, Turn: 7 } &&
            defender.Refresh().Seats[1].Shrines[0].Damage == 7, "Shrine damage must survive End and the next Ready.");
        Console.WriteLine("Pass moved S2-1 from 4 to 7 damage without counterdamage. It stayed at 7 through End into turn 7.");
    }

    private static void CheckDirectBeing(PreparedCombat prepared)
    {
        using var host = prepared.Open();
        var attacker = host.BindActor(First);
        var defender = host.BindActor(Second);
        Commit(host, attacker, "attack-c", Attack(X, C));
        var resolved = host.ReadPosition();
        ExpectPayment(resolved, remaining: 1);
        Require(resolved.PendingAttack is null && defender.Refresh().Decision is null &&
            resolved.For(Second).Discard.Last().Id == C && resolved.For(First).Discard.Last().Id == X &&
            resolved.For(Second).Shrines.Select(shrine => shrine.Damage).SequenceEqual([4, 0, 0]),
            "Direct attack must resolve with exhausted C countering, without a defending choice.");
        ExpectFacts(host,
            new FixtureCombatFact.AttackDeclared(First, X, new FixtureAttackTarget.Being(C)),
            new FixtureCombatFact.BeingDamaged(C, 3, 3),
            new FixtureCombatFact.BeingDamaged(X, 2, 2),
            new FixtureCombatFact.BeingDiscarded(C, Second),
            new FixtureCombatFact.BeingDiscarded(X, First));
        ExpectCombat(attacker.Refresh(), DefenseToken, [Y], [A, B], [Shrine, OtherShrine, LastShrine]);
        Console.WriteLine("Direct X → exhausted C resolved in one step. C and X dealt 2 and 3 to each other and both moved to Discard.");
    }

    private static void CheckNoBlockers(PreparedCombat prepared)
    {
        using var host = prepared.Open(readyBlockers: false);
        var attacker = host.BindActor(First);
        Commit(host, attacker, "attack-open-shrine", Attack(X, Shrine));
        var resolved = host.ReadPosition();
        ExpectPayment(resolved, remaining: 1);
        Require(resolved.PendingAttack is null && host.BindActor(Second).Refresh().Decision is null &&
            resolved.For(Second).Shrines[0].Damage == 7 && !Find(resolved, First, X).IsReady &&
            resolved.Seats.SelectMany(seat => seat.Battlefield).All(being => being.Damage == 0),
            "An undefended Shrine must resolve on declaration without touching Being damage.");
        ExpectFacts(host,
            new FixtureCombatFact.AttackDeclared(First, X, new FixtureAttackTarget.Shrine(Shrine)),
            new FixtureCombatFact.ShrineDamaged(Shrine, 3, 7));
        ExpectCombat(attacker.Refresh(), DefenseToken, [Y], [A, B, C], [Shrine, OtherShrine, LastShrine]);
        Console.WriteLine("With no ready blockers, S2-1 took 3 on declaration and Combat resumed immediately.");
    }

    private static void CheckSeat2Attack(PreparedCombat prepared)
    {
        using var host = prepared.Open(active: Second);
        var attacker = host.BindActor(Second);
        Commit(host, attacker, "seat2-direct", Attack(A, X));
        var resolved = host.ReadPosition();
        Require(attacker.Refresh() is { Window: FixtureWindow.Combat, ActiveSeat: Second, Turn: 5 } &&
            resolved.For(Second) is { Offerings: 1, StandardAssaultsRemaining: 0 } &&
            resolved.For(First) is { Offerings: 2, StandardAssaultsRemaining: 2 } &&
            Find(resolved, Second, A) is { IsReady: false, Damage: 3 } &&
            Find(resolved, First, X) is { IsReady: true, Damage: 1 },
            "Seat2 on turn 5 must pay its own Assault and exchange damage with X.");
        ExpectFacts(host,
            new FixtureCombatFact.AttackDeclared(Second, A, new FixtureAttackTarget.Being(X)),
            new FixtureCombatFact.BeingDamaged(X, 1, 1),
            new FixtureCombatFact.BeingDamaged(A, 3, 3));
        Console.WriteLine("Seat2 attacked on turn 5. Its Assault budget fell 1 to 0; X stayed ready with 1 damage and A exhausted with 3.");
    }

    private static void CheckRemovedShrine(PreparedCombat prepared)
    {
        using var host = prepared.Open(shrineDamage: 7);
        var attacker = host.BindActor(First);
        var defender = host.BindActor(Second);
        Commit(host, attacker, "attack-first-break", Attack(X, Shrine));
        Commit(host, defender, "allow-first-break", new FixtureAction.PassBlock());
        ExpectFacts(host,
            new FixtureCombatFact.AttackDeclared(First, X, new FixtureAttackTarget.Shrine(Shrine)),
            new FixtureCombatFact.ShrineDamaged(Shrine, 3, 10),
            new FixtureCombatFact.ShrineBroken(Shrine));
        ExpectCombat(attacker.Refresh(), new("d-14"), [Y], [A, B, C], [OtherShrine, LastShrine]);
        Reject(host, attacker, "broken-target", Attack(Y, Shrine), FixtureRejection.IllegalChoice);
        ExpectPayment(host.ReadPosition(), remaining: 1);
        Require(Find(host.ReadPosition(), First, Y).IsReady, "Stale Shrine targeting must not exhaust Y.");
    }

    private static void CheckTerminal(PreparedCombat prepared)
    {
        using var host = prepared.Open(shrineDamage: 7, otherDamage: 10, lastDamage: 10);
        var attacker = host.BindActor(First);
        var defender = host.BindActor(Second);
        Commit(host, attacker, "attack-last-shrine", Attack(X, Shrine));
        ExpectPending(attacker.Refresh(), defender.Refresh(), X, Shrine, DefenseToken);
        Require(defender.Refresh().Seats[1].Shrines[0].Damage == 7, "The final Shrine must survive the declaration.");
        var reply = Commit(host, defender, "pass-last-shrine", new FixtureAction.PassBlock(), FixtureStepResult.DuelComplete);
        var result = new FixtureWin(First, Second);
        ExpectFacts(host,
            new FixtureCombatFact.AttackDeclared(First, X, new FixtureAttackTarget.Shrine(Shrine)),
            new FixtureCombatFact.ShrineDamaged(Shrine, 3, 10),
            new FixtureCombatFact.ShrineBroken(Shrine),
            new FixtureCombatFact.DuelWon(result));
        var terminal = host.ReadPosition();
        ExpectPayment(terminal, remaining: 1);
        Require(terminal.Result == result && terminal.Decision is null && terminal.PendingAttack is null &&
            terminal.Turn == 6 && terminal.For(Second).Shrines.All(shrine => shrine.Damage == 10) &&
            attacker.Refresh().PublicFeedback.SequenceEqual(["S2-1 took 3 damage.", "S2-1 broke.", "Seat1 won."]),
            "The third Shrine break must publish the winner, consume defense and stop before End.");
        var stopped = host.Capture();
        Require(defender.Submit(reply with { }) == new FixtureCommandFeedback.Committed(reply.Key),
            "The finishing reply must stay idempotent after Terminal.");
        foreach (var actor in new[] { attacker, defender })
        {
            var view = actor.Refresh();
            Require(view is
            {
                Window: FixtureWindow.Terminal, Decision: null,
                PendingAttack: null, RequiredActor: null
            } && view.Result == result,
                "Both actors must see terminal with no gameplay decisions.");
            FixtureAction[] actions =
            [
                new FixtureAction.Play(view.Hand[0].Id),
                new FixtureAction.Advance(),
                Attack(Y, OtherShrine),
                new FixtureAction.Block(A),
                new FixtureAction.PassBlock(),
                new FixtureAction.RetainOne(view.Hand[0].Id),
                new FixtureAction.RetainNone(),
            ];
            for (var index = 0; index < actions.Length; index++)
            {
                var attempt = new FixtureSubmission(new($"terminal-{index}"), reply.Token, actions[index]);
                Require(actor.Submit(attempt) == new FixtureCommandFeedback.Rejected(attempt.Key, FixtureRejection.IllegalChoice) &&
                    actor.Poll(attempt.Key) is null, "Fresh terminal gameplay must refuse admission.");
            }
        }
        Require(host.Step(128) == FixtureStepResult.DuelComplete && CheckpointEqual(stopped, host.Capture()),
            "Further host work must preserve the exact terminal boundary.");
        Console.WriteLine("Final pass took S2-1 from 7 to 10. Damage, break and Seat1 win published in order; later gameplay and work preserved the checkpoint.");
    }

    private static void ExpectPending(FixtureView offense, FixtureView defense, FixtureInstanceId attacker,
        FixtureShrineId shrine, FixtureDecisionToken token)
    {
        var attack = new FixturePendingAttack(attacker, shrine);
        Require(offense.Window == FixtureWindow.PendingDefense && defense.Window == FixtureWindow.PendingDefense &&
            offense.Turn == 6 && defense.Turn == 6 && offense.ActiveSeat == First && defense.ActiveSeat == First &&
            offense.RequiredActor == Second && defense.RequiredActor == Second &&
            offense.PendingAttack == attack && defense.PendingAttack == attack && offense.Decision is null &&
            defense.Decision is { } reply && reply.Token == token && reply.Candidates.SequenceEqual(
            [
                new(new FixtureAction.Block(A), default),
                new(new FixtureAction.Block(B), default),
                new(new FixtureAction.PassBlock(), default),
            ]), "Only the defender must see the exact free Block A, Block B and Pass options for the fixed Shrine.");
    }

    private static void ExpectCombat(FixtureView view, FixtureDecisionToken token, FixtureInstanceId[] attackers,
        FixtureInstanceId[] beings, FixtureShrineId[] shrines)
    {
        var targets = beings.Select(id => (FixtureAttackTarget)new FixtureAttackTarget.Being(id))
            .Concat(shrines.Select(id => new FixtureAttackTarget.Shrine(id)));
        var expected = attackers.SelectMany(attacker => targets.Select(target =>
            new FixtureCandidate(new FixtureAction.DeclareAttack(attacker, target), new(0, 0, 1))))
            .Append(new(new FixtureAction.Advance(), default));
        Require(view is
        {
            Viewer: First, Window: FixtureWindow.Combat, Turn: 6, ActiveSeat: First, RequiredActor: First,
            PendingAttack: null, Result: null
        } &&
            view.Decision?.Token == token && view.Decision.Candidates.SequenceEqual(expected),
            "Combat must publish the exact surviving attack pairs, one-slot prices and finish last.");
    }

    private static void ExpectPayment(DuelPosition position, int remaining) =>
        Require(position.For(First).Offerings == 2 && position.For(Second).Offerings == 1 &&
            position.For(First).StandardAssaultsRemaining == remaining && position.For(Second).StandardAssaultsRemaining == 1,
            "Each declaration may spend only its own Assault and replies must be free.");

    private static void ExpectFacts(FixtureSessionHost host, params FixtureCombatFact[] expected)
    {
        var observed = host.Capture().UndeliveredFacts.Where(fact => fact.Kind == FixtureCombatFacts.Schema)
            .Select(FixtureCombatFacts.Decode);
        Require(observed.SequenceEqual(expected), "The runtime must retain exactly the ordered combat facts.");
    }

    private static DuelBeing Find(DuelPosition position, FixtureSeat seat, FixtureInstanceId id) =>
        position.For(seat).Battlefield.Single(being => being.Card.Id == id);

    private sealed class PreparedCombat(FixtureSessionApplication application, Checkpoint baseline, DuelPosition initial)
    {
        internal FixtureSessionApplication Application => application;

        internal FixtureSessionHost Open(int shrineDamage = 4, int otherDamage = 0, int lastDamage = 0,
            bool readyBlockers = true, FixtureSeat active = First)
        {
            var first = Place(First, 2, 2, (X, true), (Y, true));
            var second = Place(Second, 1, 1, (A, readyBlockers), (B, readyBlockers), (C, false));
            if (active == Second)
                first = first with { PersonalTurn = 2, MaximumOfferings = 2 };
            var position = initial with
            {
                Turn = active == First ? 6 : 5,
                ActiveSeat = active,
                Window = FixtureWindow.Combat,
                Decision = new(active, 12),
                Seats =
                [
                    first,
                    second with { Shrines =
                    [
                        new(Shrine, shrineDamage),
                        new(OtherShrine, otherDamage),
                        new(LastShrine, lastDamage),
                    ] },
                ],
            };
            return application.Restore(baseline with { Owners = [baseline.Owners.Single() with { Data = DuelPositionCodec.Encode(position) }] });
        }

        private DuelSeat Place(FixtureSeat seat, int offerings, int assaults, params (FixtureInstanceId Id, bool Ready)[] beings)
        {
            var original = initial.For(seat);
            var cards = original.Hand.AddRange(original.Deck);
            var discarded = cards[^1];
            var inPlay = beings.Select(being => new DuelBeing(cards.Single(card => card.Id == being.Id), 2, 0, being.Ready)).ToArray();
            var supply = cards.Where(card => card != discarded && inPlay.All(being => being.Card.Id != card.Id)).ToArray();
            return original with
            {
                PersonalTurn = 3,
                Offerings = offerings,
                MaximumOfferings = 3,
                StandardAssaultsRemaining = assaults,
                Hand = [.. supply.Take(3)],
                Deck = [.. supply.Skip(3)],
                Discard = [discarded],
                Battlefield = [.. inPlay],
            };
        }
    }
}
