using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureCombat.Calculation;
using MythicDuel.Engine.FixtureCombat.Resolution;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Checkpoints;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Checkpoints;
using Raqia.Runtime.Contracts.Commands;

internal static partial class Program
{
    private const string Package = "content/fixture";
    private const FixtureSeat First = FixtureSeat.Seat1;
    private const FixtureSeat Second = FixtureSeat.Seat2;
    private static readonly FixtureInstanceId X = new("S1-C0001");
    private static readonly FixtureInstanceId Y = new("S1-C0003");
    private static readonly FixtureInstanceId A = new("S2-C0002");
    private static readonly FixtureInstanceId B = new("S2-C0004");
    private static readonly FixtureInstanceId C = new("S2-C0005");
    private static readonly FixtureShrineId Shrine = new("S2-1");
    private static readonly FixtureShrineId OtherShrine = new("S2-2");
    private static readonly FixtureShrineId LastShrine = new("S2-3");
    private static readonly FixtureDecisionToken CombatToken = new("d-12");
    private static readonly FixtureDecisionToken DefenseToken = new("d-13");

    private static void Main()
    {
        using var application = new FixtureSessionApplication(Package);
        using var seed = application.Create(new(Package, 123));
        var starting = seed.Capture();
        var prepared = new PreparedCombat(application, starting, seed.ReadPosition());
        Console.WriteLine($"Fixture composition {application.Identity.AuthoritativeHash}.");
        CheckDeclarationAndBlockB(prepared);
        CheckBlockA(prepared);
        CheckPass(prepared);
        CheckDirectBeing(prepared);
        CheckSeat2Attack(prepared);
        CheckNoBlockers(prepared);
        CheckRemovedShrine(prepared);
        CheckTerminal(prepared);
        Console.WriteLine("Live fixture combat checks passed.");
    }

    private static void CheckDeclarationAndBlockB(PreparedCombat prepared)
    {
        using var host = prepared.Open();
        var attacker = host.BindActor(First);
        var defender = host.BindActor(Second);
        var start = host.ReadPosition();
        var attack = Attack(X, Shrine);
        ExpectCombat(attacker.Refresh(), CombatToken, [X, Y], [A, B, C], [Shrine, OtherShrine, LastShrine]);
        Reject(host, defender, "early-defender", attack, FixtureRejection.WrongActor, CombatToken);
        var heldAttacker = attacker.Refresh();
        var heldDefender = defender.Refresh();
        var before = host.Capture();
        var declaration = Queue(attacker, "attack-x", attack);
        Require(attacker.Submit(declaration with { }) == new FixtureCommandFeedback.Queued(declaration.Key) &&
            SameWorld(before, host.Capture()) && attacker.Refresh().Window == FixtureWindow.Combat,
            "Queuing the renewed declaration must preserve the pre-step world and decision.");
        Require(host.Step(128) == FixtureStepResult.AwaitingInput &&
            host.Capture().Execution.Step.Value == before.Execution.Step.Value + 1,
            "Bounded step must stop at the pending defense.");
        Require(attacker.Poll(declaration.Key) == new FixtureCommandFeedback.Committed(declaration.Key) &&
            defender.Poll(declaration.Key) is null, "Only the attacking issuer can poll the declaration.");
        var pending = host.ReadPosition();
        var afterAttacker = attacker.Refresh();
        var afterDefender = defender.Refresh();
        ExpectPending(afterAttacker, afterDefender, X, Shrine, DefenseToken);
        Require(heldAttacker.Hand.SequenceEqual(afterAttacker.Hand) && heldDefender.Hand.SequenceEqual(afterDefender.Hand) &&
            afterDefender.OwnFeedback.SequenceEqual(heldDefender.OwnFeedback) &&
            afterAttacker.OwnFeedback.SequenceEqual([new FixtureCommandFeedback.Committed(declaration.Key)]) &&
            afterDefender.PublicFeedback.SequenceEqual(["Seat1 declared S1-C0001 against S2-1."]) &&
            afterDefender.PublicFeedback.SequenceEqual(afterAttacker.PublicFeedback),
            "Both retain their own hands and feedback and see the same public declaration.");
        Require(pending.PendingAttack == new DuelPendingAttack(X, Shrine, Second, FixtureWindow.Combat) &&
            pending.For(First).Battlefield.SequenceEqual(
                [Find(start, First, X) with { IsReady = false }, Find(start, First, Y)]) &&
            pending.For(Second).Battlefield.SequenceEqual(start.For(Second).Battlefield) &&
            pending.For(Second).Shrines.SequenceEqual(start.For(Second).Shrines) &&
            pending.Seats.Zip(start.Seats).All(pair => pair.First.Discard.SequenceEqual(pair.Second.Discard)),
            "The declaration must exhaust X and preserve all damage, Shrines, and Discards.");
        ExpectPayment(pending, remaining: 1);
        ExpectFacts(host, new FixtureCombatFact.AttackDeclared(First, X, new FixtureAttackTarget.Shrine(Shrine)));

        var paid = host.Capture();
        Require(attacker.Submit(declaration with { }) == new FixtureCommandFeedback.Committed(declaration.Key) &&
            attacker.Submit(declaration with { Action = Attack(X, OtherShrine) }) ==
                new FixtureCommandFeedback.Rejected(declaration.Key, FixtureRejection.InvalidSubmission) &&
            attacker.Poll(declaration.Key) == new FixtureCommandFeedback.Committed(declaration.Key) &&
            CheckpointEqual(paid, host.Capture()), "Neither retry nor conflicting key reuse may alter the paid attack.");
        Require(host.Step(1) == FixtureStepResult.AwaitingInput && SameWorld(paid, host.Capture()) &&
            attacker.Refresh().Revision == afterAttacker.Revision && defender.Refresh().Revision == afterDefender.Revision,
            "Idle work must preserve the pending attack and both local revisions.");
        Reject(host, attacker, "wrong-seat-pass", new FixtureAction.PassBlock(), FixtureRejection.WrongActor, DefenseToken);
        var attackerAfterOwnReply = attacker.Refresh();
        Reject(host, defender, "exhausted-c", new FixtureAction.Block(C), FixtureRejection.IllegalChoice);
        Reject(host, defender, "stale-reply", new FixtureAction.PassBlock(), FixtureRejection.StaleDecision, CombatToken);
        Reject(host, defender, "skip-defense", new FixtureAction.Advance(), FixtureRejection.IllegalChoice);
        CheckForgedTarget(host, defender);
        ExpectPending(attacker.Refresh(), defender.Refresh(), X, Shrine, DefenseToken);
        Require(attacker.Refresh().Revision == attackerAfterOwnReply.Revision &&
            attacker.Refresh().OwnFeedback.SequenceEqual(attackerAfterOwnReply.OwnFeedback) &&
            attacker.Refresh().PublicFeedback.SequenceEqual(afterAttacker.PublicFeedback),
            "Private defender rejections cannot publish gameplay facts or alter the attacker's view.");

        var capture = host.Capture();
        var canonical = CheckpointCodec.Encode(capture);
        using var restored = prepared.Application.Restore(CheckpointCodec.Decode(canonical));
        var rejoined = restored.BindActor(Second);
        Require(CheckpointEqual(capture, restored.Capture()) &&
            rejoined.Refresh().Decision!.Candidates.SequenceEqual(defender.Refresh().Decision!.Candidates) &&
            rejoined.Refresh().PublicFeedback.SequenceEqual(afterDefender.PublicFeedback),
            "Capture and in-memory restore must preserve the paid pending decision and feedback.");
        CheckHiddenFactRefusal(prepared, host, capture);

        var reply = Commit(host, defender, "block-b", new FixtureAction.Block(B));
        Commit(restored, rejoined, "block-b", new FixtureAction.Block(B));
        Require(CheckpointEqual(host.Capture(), restored.Capture()),
            "A fresh legal reply must resolve exactly the same once before and after in-memory restore.");

        var resolved = host.ReadPosition();
        var expectedFacts = new FixtureCombatFact[]
        {
            new FixtureCombatFact.AttackDeclared(First, X, new FixtureAttackTarget.Shrine(Shrine)),
            new FixtureCombatFact.BeingDamaged(B, 3, 3),
            new FixtureCombatFact.BeingDamaged(X, 2, 2),
            new FixtureCombatFact.BeingDiscarded(B, Second),
            new FixtureCombatFact.BeingDiscarded(X, First),
        };
        ExpectFacts(host, expectedFacts);
        Require(resolved.PendingAttack is null && resolved.Result is null &&
            resolved.For(First).Battlefield.SequenceEqual([Find(start, First, Y)]) &&
            resolved.For(Second).Battlefield.SequenceEqual([Find(start, Second, A), Find(start, Second, C)]) &&
            resolved.For(First).Discard.SequenceEqual(start.For(First).Discard.Add(Find(start, First, X).Card)) &&
            resolved.For(Second).Discard.SequenceEqual(start.For(Second).Discard.Add(Find(start, Second, B).Card)) &&
            resolved.For(Second).Shrines.SequenceEqual(start.For(Second).Shrines) &&
            attacker.Refresh().PublicFeedback.SequenceEqual(
                ["S2-C0004 took 3 damage.", "S1-C0001 took 2 damage.",
                    "S2-C0004 moved to Seat2 Discard.", "S1-C0001 moved to Seat1 Discard."]) &&
            attacker.Refresh().PublicFeedback.SequenceEqual(defender.Refresh().PublicFeedback),
            "Block B must discard exactly B then X with ordered public damage and leave the Shrine intact.");
        ExpectPayment(resolved, remaining: 1);
        ExpectCombat(attacker.Refresh(), new("d-14"), [Y], [A, C], [Shrine, OtherShrine, LastShrine]);
        var once = host.Capture();
        Require(defender.Submit(reply with { }) == new FixtureCommandFeedback.Committed(reply.Key) &&
            CheckpointEqual(once, host.Capture()), "Retrying the old reply must read its terminal receipt without another resolution.");
        Reject(host, defender, "consumed-defender", new FixtureAction.Block(B), FixtureRejection.WrongActor, reply.Token);
        Reject(host, attacker, "consumed-token", new FixtureAction.PassBlock(), FixtureRejection.StaleDecision, reply.Token);
        Reject(host, attacker, "removed-b", Attack(Y, B), FixtureRejection.IllegalChoice);
        Console.WriteLine($"Pending capture step {capture.Execution.Step.Value}, revision {capture.Execution.Revision.Value}, " +
            "d-13 for Seat2, Combat resume, one Assault left, Shrine damage 4. Restored Block B matched exactly.");
        Console.WriteLine("Block B dealt 3 to B and 2 to X. B then X moved once to their Discards. Y lost B as a target.");
        Console.WriteLine("Wrong seat, exhausted blocker, old token, forged target and removed target preserved the world. Identical retries reused receipts.");
    }

    private static void CheckForgedTarget(FixtureSessionHost host, IFixtureActor defender)
    {
        var raw = host.BindRawCommands(defender.Seat);
        var before = host.Capture();
        var request = new CommandRequest(new("forged-target"), FixtureCombatActions.DefendId, FixtureCombatActions.PayloadVersion,
            CanonicalPayload.CopyOf("""{"token":"d-13","blocker":null,"target":"S2-2"}"""u8), default, default);
        var key = new FixtureCommandKey(request.Id.Value);
        Require(raw.Submit(request).Status == CommandStatus.Queued && host.Step(1) == FixtureStepResult.AwaitingInput &&
            defender.Poll(key) == new FixtureCommandFeedback.Rejected(key, FixtureRejection.InvalidSubmission) &&
            SameWorld(before, host.Capture()), "A forged reply target must reject before resolution.");
    }

    private static void CheckHiddenFactRefusal(PreparedCombat prepared, FixtureSessionHost host, Checkpoint capture)
    {
        var pending = host.ReadPosition();
        var forged = pending with { LastCombat = [new FixtureCombatFact.BeingDamaged(pending.For(Second).Hand[0].Id, 1, 1)] };
        var section = capture.Owners.Single() with { Data = DuelPositionCodec.Encode(forged) };
        try
        {
            using var _ = prepared.Application.Restore(capture with { Owners = [section] });
        }
        catch (InvalidOperationException error) when (error.Message.Contains("public zones", StringComparison.Ordinal))
        {
            Require(CheckpointEqual(capture, host.Capture()), "A rejected capture must preserve the incumbent.");
            return;
        }
        throw new InvalidOperationException("A retained combat fact cannot reveal a hidden hand instance.");
    }

    private static FixtureAction.DeclareAttack Attack(FixtureInstanceId id, FixtureShrineId shrine) =>
        new(id, new FixtureAttackTarget.Shrine(shrine));

    private static FixtureAction.DeclareAttack Attack(FixtureInstanceId id, FixtureInstanceId being) =>
        new(id, new FixtureAttackTarget.Being(being));

    private static FixtureSubmission Queue(IFixtureActor actor, string key, FixtureAction action, FixtureDecisionToken? token = null)
    {
        var submission = new FixtureSubmission(new(key), token ?? actor.Refresh().Decision!.Token, action);
        var queued = new FixtureCommandFeedback.Queued(submission.Key);
        Require(actor.Poll(submission.Key) is null && actor.Submit(submission) == queued && actor.Poll(submission.Key) == queued,
            $"{key} must be unavailable, then queued on submit and poll.");
        return submission;
    }

    private static FixtureSubmission Commit(FixtureSessionHost host, IFixtureActor actor, string key, FixtureAction action,
        FixtureStepResult boundary = FixtureStepResult.AwaitingInput)
    {
        var submission = Queue(actor, key, action);
        Require(host.Step(1) == boundary && actor.Poll(submission.Key) == new FixtureCommandFeedback.Committed(submission.Key),
            $"{key} must commit at {boundary}.");
        return submission;
    }

    private static void Reject(FixtureSessionHost host, IFixtureActor actor, string key, FixtureAction action,
        FixtureRejection reason, FixtureDecisionToken? token = null)
    {
        var before = host.Capture();
        var submission = Queue(actor, key, action, token);
        Require(host.Step(1) == FixtureStepResult.AwaitingInput &&
            actor.Poll(submission.Key) == new FixtureCommandFeedback.Rejected(submission.Key, reason) &&
            SameWorld(before, host.Capture()), $"{key} must reject with {reason} and preserve the world.");
    }

    private static bool SameWorld(Checkpoint left, Checkpoint right) =>
        left.Execution.Revision == right.Execution.Revision && left.Owners.SequenceEqual(right.Owners) &&
        left.RandomStreams.SequenceEqual(right.RandomStreams) && left.Counters.SequenceEqual(right.Counters) &&
        left.Work.SequenceEqual(right.Work) && left.UndeliveredFacts.SequenceEqual(right.UndeliveredFacts);

    private static bool CheckpointEqual(Checkpoint left, Checkpoint right) =>
        CheckpointCodec.Encode(left).AsSpan().SequenceEqual(CheckpointCodec.Encode(right));

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
