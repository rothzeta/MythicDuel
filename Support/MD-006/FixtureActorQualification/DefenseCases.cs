using System.Collections.Immutable;
using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureCombat.Calculation;
using MythicDuel.Engine.FixtureCombat.Resolution;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using MythicDuel.Support.MD006T;
using Raqia.Runtime.Contracts.Checkpoints;

namespace MythicDuel.Support.MD006;

internal static partial class Program
{
    private static readonly ImmutableDictionary<FixtureInstanceId, FixtureInstanceId> LiveIds =
        new Dictionary<FixtureInstanceId, FixtureInstanceId>
        {
            [DefenseOracle.X] = new("S1-C0001"),
            [DefenseOracle.Y] = new("S1-C0003"),
            [DefenseOracle.A] = new("S2-C0002"),
            [DefenseOracle.B] = new("S2-C0004"),
            [DefenseOracle.C] = new("S2-C0005"),
        }.ToImmutableDictionary();

    private static readonly ImmutableDictionary<FixtureInstanceId, FixtureInstanceId> OracleIds =
        LiveIds.ToImmutableDictionary(entry => entry.Value, entry => entry.Key);

    private static void CheckDefense(FixtureSessionApplication app, Checkpoint baseline, DuelPosition dealt)
    {
        using var prepared = RestorePosition(app, baseline, PrepareDefense(dealt));
        var opening = Observe(prepared);
        DefenseOracle.CheckOpening(Alias(opening));
        var start = prepared.Capture();
        var openingChoices = opening.Seat1.Decision!.Candidates;
        foreach (var choice in openingChoices)
        {
            using var host = app.Restore(start);
            EqualPair("unchanged candidate copy", opening, Observe(host));
            Commit(host, host.BindActor(First), "opening-offer", choice.Action);
            var after = Observe(host).Seat1;
            var window = choice.Action switch
            {
                FixtureAction.Advance => FixtureWindow.Main2,
                FixtureAction.DeclareAttack { Target: FixtureAttackTarget.Shrine } => FixtureWindow.PendingDefense,
                FixtureAction.DeclareAttack => FixtureWindow.Combat,
                _ => throw new InvalidOperationException("Unexpected opening choice."),
            };
            Require(after.Window == window &&
                after.Seats[0].Resources.StandardAssaultsRemaining == DefenseOracle.OpeningAssaults - choice.Cost.StandardAssaults,
                "Every offered opening command must execute with its previewed cost.");
        }

        foreach (var reply in DefenseOracle.Replies)
        {
            using var host = app.Restore(start);
            EnterPending(host);
            var defender = host.BindActor(Second);
            const string key = "exact-reply";
            Commit(host, defender, key, ToLive(reply.Action));
            DefenseOracle.CheckResolved(reply.Action, Alias(Observe(host)));
            CheckReplyFacts(host, reply);
            Require(host.BindActor(First).Poll(new(key)) is null, "Reply key must be unavailable to the other issuer.");

            if (reply.Action is FixtureAction.Block block && block.Blocker == DefenseOracle.B)
            {
                var removedTarget = new FixtureAction.DeclareAttack(LiveIds[DefenseOracle.Y],
                    new FixtureAttackTarget.Being(LiveIds[DefenseOracle.B]));
                RefuseDefenseInput(host, host.BindActor(First), "removed-being", removedTarget, FixtureRejection.IllegalChoice);
            }
        }
        CheckDefenseRefusals(app, start);

        using var noBlockers = RestorePosition(app, baseline, PrepareDefense(dealt, exhaustBlockers: true));
        DefenseOracle.CheckOpening(Alias(Observe(noBlockers)), exhaustBlockers: true);
        Commit(noBlockers, noBlockers.BindActor(First), "no-blockers-attack", ToLive(DefenseOracle.Declaration));
        DefenseOracle.CheckNoBlockers(Alias(Observe(noBlockers)));
        ExpectFacts(noBlockers, DeclarationFact(), new FixtureCombatFact.ShrineDamaged(DefenseOracle.Target, 3, 7));
        CheckTerminalOffers(app, baseline, dealt);
        Console.WriteLine($"DefenseOracle matched {openingChoices.Length} executable opening offers and three separate replies.");
        Console.WriteLine("Block A dealt 3/1, Block B dealt 3/2 and discarded B then X, and Pass took S2-1 from 4 to 7. Replies cost zero.");
        Console.WriteLine("Forged C, wrong Seat, consumed token and removed target rejected. No blockers resolved immediately; Terminal offered no candidates.");
    }

    private static void CheckDefenseRefusals(FixtureSessionApplication app, Checkpoint start)
    {
        using var host = app.Restore(start);
        var token = EnterPending(host);
        var attacker = host.BindActor(First);
        var defender = host.BindActor(Second);
        RefuseDefenseInput(host, attacker, "wrong-seat-reply", new FixtureAction.PassBlock(), FixtureRejection.WrongActor, token);
        RefuseDefenseInput(host, defender, "forge-block-c", ToLive(DefenseOracle.ForgedBlock), FixtureRejection.IllegalChoice);
        Require(DefenseOracle.CheckPending(Alias(Observe(host))) == token,
            "Invalid replies must keep the same live defender token.");

        var blockA = ToLive(DefenseOracle.Replies[0].Action);
        var firstReply = Request(defender, "first-block-a", blockA);
        CommandOracle.CheckAdmitted("fresh block after rejections", firstReply.Key, Trace(host, defender, firstReply),
            new FixtureCommandFeedback.Committed(firstReply.Key));
        DefenseOracle.CheckResolved(DefenseOracle.Replies[0].Action, Alias(Observe(host)));
        var followup = new FixtureAction.DeclareAttack(LiveIds[DefenseOracle.Y], new FixtureAttackTarget.Shrine(DefenseOracle.Target));
        Commit(host, attacker, "followup-on-shrine", followup);
        var pending = Observe(host);
        Require(pending.Seat2.Decision is { } next && next.Token != token &&
            next.Candidates.Select(candidate => candidate.Action).SequenceEqual(DefenseOracle.Replies.Select(reply => ToLive(reply.Action))),
            "A surviving blocker must be offered again under a new token.");
        var beforeRetry = host.Capture();
        ActorComparison.EqualReceipt("prior reply retry at a later decision",
            new FixtureCommandFeedback.Committed(firstReply.Key), defender.Submit(firstReply with { }));
        Require(SameCapture(beforeRetry, host.Capture()), "Retry must not consume the new decision.");
        RefuseDefenseInput(host, defender, "consumed-token", blockA, FixtureRejection.StaleDecision, token);
        Commit(host, defender, "block-active-token", blockA);
        Require(Observe(host).Seat1 is { Window: FixtureWindow.Combat, PendingAttack: null },
            "The new token must still execute after rejecting the previous token.");
    }

    private static void RefuseDefenseInput(
        FixtureSessionHost host, IFixtureActor actor, string key, FixtureAction action,
        FixtureRejection reason, FixtureDecisionToken? token = null)
    {
        var before = host.Capture();
        var views = Alias(Observe(host));
        var request = Request(actor, key, action, token);
        var trace = Trace(host, actor, request);
        DefenseOracle.CheckRefusal(key, views, Alias(Observe(host)), actor.Seat, request.Key, reason, trace);
        Require(SameWorld(before, host.Capture()), "Refusal must preserve the owner, gameplay facts, RNG and IDs.");
        ActorComparison.EqualReceipt("foreign refusal lookup", null,
            host.BindActor(DuelPosition.Opponent(actor.Seat)).Poll(request.Key));
    }

    private static FixtureDecisionToken EnterPending(FixtureSessionHost host)
    {
        var attacker = host.BindActor(First);
        var defender = host.BindActor(Second);
        var opening = Observe(host);
        DefenseOracle.CheckOpening(Alias(opening));
        RefuseDefenseInput(host, defender, "defender-own-feedback", ToLive(DefenseOracle.Declaration),
            FixtureRejection.WrongActor, opening.Seat1.Decision!.Token);

        var declaration = Request(attacker, "declare-x", ToLive(DefenseOracle.Declaration));
        var before = Observe(host);
        CommandOracle.CheckAdmitted("live defense declaration", declaration.Key, Trace(host, attacker, declaration),
            new FixtureCommandFeedback.Committed(declaration.Key));
        var pending = Observe(host);
        var token = DefenseOracle.CheckPending(Alias(pending));
        Require(token != declaration.Token && pending.Seat1.Hand.SequenceEqual(before.Seat1.Hand) &&
            pending.Seat2.Hand.SequenceEqual(before.Seat2.Hand) && pending.Seat2.OwnFeedback.SequenceEqual(before.Seat2.OwnFeedback) &&
            pending.Seat1.OwnFeedback.Contains(new FixtureCommandFeedback.Committed(declaration.Key)) &&
            pending.Seat1.PublicFeedback.SequenceEqual(["Seat1 declared S1-C0001 against S2-1."]),
            "Both seats must keep their hands and their own receipts at the public declaration.");
        var expected = new DuelPendingAttack(LiveIds[DefenseOracle.X], DefenseOracle.Target, Second, FixtureWindow.Combat);
        Require(host.ReadPosition().PendingAttack == expected, "Trusted state must retain the fixed Shrine and Combat resume.");
        ExpectFacts(host, DeclarationFact());
        var captured = host.Capture();
        EqualPair("repeated pending refresh", pending, Observe(host));
        ActorComparison.EqualReceipt("unknown receipt", null, attacker.Poll(new("missing-actor-receipt")));
        ActorComparison.EqualReceipt("foreign declaration receipt", null, defender.Poll(declaration.Key));
        Require(SameCapture(captured, host.Capture()), "Repeated inquiries must leave capture unchanged.");
        return token;
    }

    private static void CheckReplyFacts(FixtureSessionHost host, DefenseReply reply)
    {
        if (reply.EffectiveTarget is FixtureAttackTarget.Shrine shrine)
        {
            ExpectFacts(host, DeclarationFact(), new FixtureCombatFact.ShrineDamaged(shrine.Id, reply.TargetDamageTaken, 7));
            return;
        }

        var target = ((FixtureAttackTarget.Being)reply.EffectiveTarget).Id;
        var being = LiveIds[target];
        var attacker = LiveIds[DefenseOracle.X];
        var dealt = new FixtureCombatFact.BeingDamaged(being, reply.TargetDamageTaken, reply.TargetDamageTaken);
        var counter = new FixtureCombatFact.BeingDamaged(attacker, reply.AttackerDamageTaken, reply.AttackerDamageTaken);
        if (target == DefenseOracle.B)
        {
            ExpectFacts(host, DeclarationFact(), dealt, counter,
                new FixtureCombatFact.BeingDiscarded(being, Second), new FixtureCombatFact.BeingDiscarded(attacker, First));
        }
        else
        {
            ExpectFacts(host, DeclarationFact(), dealt, counter);
        }
    }

    private static void CheckTerminalOffers(FixtureSessionApplication app, Checkpoint baseline, DuelPosition dealt)
    {
        var position = PrepareDefense(dealt);
        var defense = position.For(Second);
        using var host = RestorePosition(app, baseline, position.WithSeat(defense with
        {
            Shrines = [.. defense.Shrines.Select(shrine => shrine with { Damage = shrine.Id == DefenseOracle.Target ? 7 : 10 })],
        }));
        Commit(host, host.BindActor(First), "last-shrine-attack", ToLive(DefenseOracle.Declaration));
        var defender = host.BindActor(Second);
        var pass = Request(defender, "last-shrine-pass", new FixtureAction.PassBlock());
        CommandOracle.CheckAdmitted("terminal pass", pass.Key, Trace(host, defender, pass, result: FixtureStepResult.DuelComplete),
            new FixtureCommandFeedback.Committed(pass.Key));
        var stopped = host.Capture();
        var pair = Observe(host);
        foreach (var view in new[] { pair.Seat1, pair.Seat2 })
            Require(view is { Window: FixtureWindow.Terminal, Decision: null, RequiredActor: null, PendingAttack: null } &&
                view.Result == new FixtureWin(First, Second), "Terminal must expose the result and offer no candidates.");
        var rejected = Request(defender, "terminal-refusal", new FixtureAction.PassBlock(), pass.Token);
        CommandOracle.CheckAdmissionRefusal("terminal refusal", rejected.Key, FixtureRejection.IllegalChoice,
            defender.Poll(rejected.Key), defender.Submit(rejected), defender.Poll(rejected.Key));
        Require(SameCapture(stopped, host.Capture()), "Terminal refusal must leave the checkpoint intact.");
    }

    private static DuelPosition PrepareDefense(DuelPosition dealt, bool exhaustBlockers = false) =>
        dealt.WithSeat(DefenseSide(dealt, First, DefenseOracle.Seat1Offerings, DefenseOracle.OpeningAssaults, exhaustBlockers))
            .WithSeat(DefenseSide(dealt, Second, DefenseOracle.Seat2Offerings, 0, exhaustBlockers)) with
        {
            Turn = DefenseOracle.Turn,
            Window = FixtureWindow.Combat,
            Decision = new(First, 12),
        };

    private static DuelSeat DefenseSide(DuelPosition dealt, FixtureSeat seat, int offerings, int budget, bool exhaustBlockers)
    {
        var side = dealt.For(seat);
        var cards = side.Hand.AddRange(side.Deck);
        ImmutableArray<DuelBeing> board = [.. DefenseOracle.Beings.Where(being => being.Seat == seat)
            .Select(being => new DuelBeing(cards.Single(card => card.Id == LiveIds[being.Id]), 2, 0,
                being.Ready && !(seat == Second && exhaustBlockers)))];
        var supply = cards.Where(card => !board.Any(being => being.Card.Id == card.Id)).ToArray();
        return side with
        {
            PersonalTurn = 3,
            Offerings = offerings,
            MaximumOfferings = 3,
            StandardAssaultsRemaining = budget,
            Hand = [.. supply.Take(3)],
            Deck = [.. supply.Skip(3)],
            Battlefield = board,
            Shrines = [.. DefenseOracle.Shrines.Where(shrine => shrine.Seat == seat)
                .Select(shrine => new DuelShrine(shrine.Id, shrine.Damage))],
        };
    }

    private static FixtureCombatFact.AttackDeclared DeclarationFact() =>
        new(First, LiveIds[DefenseOracle.X], new FixtureAttackTarget.Shrine(DefenseOracle.Target));

    private static void ExpectFacts(FixtureSessionHost host, params FixtureCombatFact[] facts) =>
        Require(host.Capture().UndeliveredFacts.Where(fact => fact.Kind == FixtureCombatFacts.Schema)
            .Select(FixtureCombatFacts.Decode).SequenceEqual(facts), "Trusted combat facts must match the independent order and amounts.");

    private static void EqualPair(string label, ActorPair expected, ActorPair actual)
    {
        ActorComparison.EqualView(label + " Seat1", expected.Seat1, actual.Seat1);
        ActorComparison.EqualView(label + " Seat2", expected.Seat2, actual.Seat2);
    }

    private static FixtureAction ToLive(FixtureAction action) => MapAction(action, id => LiveIds.GetValueOrDefault(id, id));

    private static FixtureAction MapAction(FixtureAction action, Func<FixtureInstanceId, FixtureInstanceId> id) =>
        action switch
        {
            FixtureAction.DeclareAttack attack => attack with
            {
                Attacker = id(attack.Attacker),
                Target = attack.Target is FixtureAttackTarget.Being being ? being with { Id = id(being.Id) } : attack.Target,
            },
            FixtureAction.Block block => block with { Blocker = id(block.Blocker) },
            FixtureAction.Play play => play with { Card = id(play.Card) },
            FixtureAction.RetainOne retain => retain with { Card = id(retain.Card) },
            _ => action,
        };

    private static ActorPair Alias(ActorPair pair) => new(AliasView(pair.Seat1), AliasView(pair.Seat2));

    private static FixtureView AliasView(FixtureView view)
    {
        FixtureInstanceId Id(FixtureInstanceId id) => OracleIds.GetValueOrDefault(id, id);
        FixtureCardView Card(FixtureCardView card) => card with { Id = Id(card.Id) };

        return view with
        {
            Hand = [.. view.Hand.Select(Card)],
            PendingAttack = view.PendingAttack is { } attack ? attack with { Attacker = Id(attack.Attacker) } : null,
            Decision = view.Decision is { } decision
                ? decision with
                {
                    Candidates = [.. decision.Candidates.Select(candidate => candidate with { Action = MapAction(candidate.Action, Id) })],
                }
                : null,
            Seats = [.. view.Seats.Select(seat => seat with
            {
                Battlefield = [.. seat.Battlefield.Select(being => being with { Card = Card(being.Card) })],
                Discard = [.. seat.Discard.Select(Card)],
            })],
        };
    }
}
