using System.Collections.Immutable;
using MythicDuel.App.FixtureCheckpointFiles;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureCombat.Calculation;
using MythicDuel.Engine.FixtureCombat.Resolution;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.FixtureTurns;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Checkpoints;
using Raqia.Runtime.Contracts.Checkpoints;

namespace MythicDuel.Support.MD007D;

internal static partial class Program
{
    private const FixtureSeat First = FixtureSeat.Seat1;
    private const FixtureSeat Second = FixtureSeat.Seat2;
    private const ulong Seed = 123;

    private static string CheckPending(FixtureSessionHost host, bool queued)
    {
        var attacker = host.BindActor(First).Refresh();
        var defender = host.BindActor(Second);
        var view = defender.Refresh();
        var position = host.ReadPosition();
        Require(attacker.Decision is null && attacker.RequiredActor == Second && attacker.PendingAttack == view.PendingAttack &&
            view is { Turn: DeclarationTurn, ActiveSeat: First, RequiredActor: Second, Window: FixtureWindow.PendingDefense, Result: null } &&
            view.PendingAttack == new FixturePendingAttack(X, Shrine) &&
            view.Decision is { } decision && decision.Token == position.Decision?.Token &&
            decision.Candidates.SequenceEqual(Replies.Select(reply => new FixtureCandidate(reply.Action, default))),
            "The live defender must retain the exact published attack, token and ordered free Block A, Block B, Pass options.");
        var key = new FixtureCommandKey($"command-{ReplyNumber}");
        var prior = new FixtureCommandFeedback.Committed(new($"command-{ReplyNumber - 1}"));
        var admission = new FixtureCommandFeedback.Queued(key);
        var declarationKey = new FixtureCommandKey($"command-{DeclarationNumber}");
        var expectedFeedback = Enumerable.Range(1, ReplyNumber - 1)
            .Select(number => (FixtureCommandFeedback)new FixtureCommandFeedback.Committed(new($"command-{number}")));
        if (queued)
            expectedFeedback = expectedFeedback.Append(admission);
        Require(defender.Poll(prior.Key) == prior &&
            host.BindActor(First).Poll(declarationKey) == new FixtureCommandFeedback.Committed(declarationKey) &&
            defender.Poll(key) == (queued ? admission : null) &&
            view.OwnFeedback.SequenceEqual(expectedFeedback.OrderBy(feedback => feedback.Key.Value, StringComparer.Ordinal)) &&
            host.NextCommandKey(Second).Value == $"command-{ReplyNumber + (queued ? 1 : 0)}",
            "Seat2 must recover its earlier key and the correct generated key and idle feedback at this split.");
        Require(position.PendingAttack == new DuelPendingAttack(X, Shrine, Second, FixtureWindow.Combat) &&
            position.For(First) is { Offerings: 5, StandardAssaultsRemaining: 1 } &&
            position.For(Second) is { Offerings: 3, Deck.Length: 2, Discard.Length: 6 } &&
            position.For(First).Battlefield.Single(unit => unit.Card.Id == X) is { IsReady: false, Damage: 0 } &&
            position.Seats.SelectMany(side => side.Battlefield).All(being => being.Damage == 0) &&
            position.Seats.SelectMany(side => side.Shrines).All(shrine => shrine.Damage == 0),
            "Declaration alone must exhaust X, charge one slot, keep all damage unchanged and retain Combat as the resume window.");
        var checkpoint = host.Capture();
        CheckOpeningFacts(checkpoint);
        Require(checkpoint.Execution is { Step.Value: DeclarationStep, Revision.Value: DeclarationStep } &&
            checkpoint.PendingCommands.Length == (queued ? 1 : 0) &&
            checkpoint.UndeliveredFacts.Length == OpeningFacts.Length + 1 &&
            FixtureCombatFacts.Decode(checkpoint.UndeliveredFacts[^1]) == Declared,
            "The split must retain the live opening history and exactly one declaration.");
        Console.WriteLine($"pending Seat2 {view.Decision!.Token.Value} {X.Value}->{Shrine.Value} Block({A.Value}), Block({B.Value}), Pass; " +
            $"Seat2 {prior.Key.Value}=Committed {key.Value}={(queued ? "Queued" : "unused")}");
        return Views(host);
    }

    private static FixtureSubmission Reply(FixtureSessionHost host, FixtureAction action) =>
        new(new($"command-{ReplyNumber}"), host.BindActor(Second).Refresh().Decision!.Token, action);

    private static string Continue(FixtureSessionHost host, FixtureSubmission request, Checkpoint queued)
    {
        var trace = new List<string> { Describe("idle admitted defense", queued) };
        trace.Add(Finish(host, Second, request));
        var resolved = host.Capture();
        CheckResolved(host, request);
        Require(resolved.RandomStreams.SequenceEqual(queued.RandomStreams), "Combat must preserve the owned RNG.");
        trace.Add(Describe("resolved defense", resolved));

        trace.Add(Commit(host, First, DeclarationNumber + 1, new FixtureAction.Advance()));
        trace.Add(Commit(host, First, DeclarationNumber + 2, new FixtureAction.Advance()));
        var before = host.ReadPosition().For(Second);
        var preDraw = host.Capture();
        Require(preDraw.UndeliveredFacts.SequenceEqual(resolved.UndeliveredFacts) &&
            preDraw.RandomStreams.SequenceEqual(queued.RandomStreams) &&
            before.Deck.Length == 2 && before.Discard.Length == (request.Action == new FixtureAction.Block(B) ? 7 : 6) &&
            before.Hand.Single().Id == SecondRetain, "The next Draw must need two cards from a real multi-card recycle.");

        trace.Add(Commit(host, First, DeclarationNumber + 3, new FixtureAction.RetainOne(FirstRetain)));
        var after = host.ReadPosition();
        var drawn = after.For(Second);
        var recycled = host.Capture();
        var stream = recycled.RandomStreams.Single();
        var prior = queued.RandomStreams.Single();
        Require(after is { Turn: 10, ActiveSeat: Second, Window: FixtureWindow.Main1, Decision.Actor: Second } &&
            drawn is { PersonalTurn: 5, Offerings: 5, Discard.IsEmpty: true, Hand.Length: 5 } &&
            drawn.Hand.Take(3).SequenceEqual(before.Hand.Concat(before.Deck)) &&
            drawn.Hand.Skip(3).Concat(drawn.Deck).ToHashSet().SetEquals(before.Discard) &&
            drawn.Deck.Length + 2 == before.Discard.Length &&
            drawn.Battlefield.All(being => being is { IsReady: true, Damage: 0 }) &&
            drawn.Shrines.SequenceEqual(before.Shrines) &&
            stream.Stream == prior.Stream && stream.Algorithm == prior.Algorithm &&
            stream.Increment == prior.Increment && stream.State != prior.State &&
            recycled.UndeliveredFacts.Length == resolved.UndeliveredFacts.Length + 1 &&
            recycled.UndeliveredFacts.Take(resolved.UndeliveredFacts.Length).SequenceEqual(resolved.UndeliveredFacts) &&
            FixtureTurnActions.DecodeTurnStarted(recycled.UndeliveredFacts[^1]) == new FixtureTurnStarted(10, Second, 5, 5),
            "Draw must keep the retained card and old Deck order, recycle the exact Discard and advance the owned RNG.");
        trace.Add(Describe("recycled Discard", recycled));
        Console.WriteLine($"Seat2 draw hand=[{string.Join(',', drawn.Hand.Select(card => card.Id.Value))}] " +
            $"deck=[{string.Join(',', drawn.Deck.Select(card => card.Id.Value))}]");

        trace.Add(Commit(host, Second, ReplyNumber + 1, new FixtureAction.Play(SecondRetain)));
        var future = host.Capture();
        var played = host.ReadPosition().For(Second);
        Require(played is { Offerings: 4, Hand.Length: 4 } &&
            played.Battlefield.Single(being => being.Card.Id == SecondRetain) is
            { EnteredOnTurn: 10, IsReady: false, Damage: 0 } &&
            played.Hand.SequenceEqual(drawn.Hand.Skip(1)) && played.Deck.SequenceEqual(drawn.Deck) &&
            played.Shrines.SequenceEqual(drawn.Shrines) && future.RandomStreams.SequenceEqual(recycled.RandomStreams) &&
            future.UndeliveredFacts.Length == recycled.UndeliveredFacts.Length + 1 &&
            future.UndeliveredFacts.Take(recycled.UndeliveredFacts.Length).SequenceEqual(recycled.UndeliveredFacts) &&
            FixturePlay.DecodeFact(future.UndeliveredFacts[^1]) == new DuelPlayFact(6, Second, SecondRetain, new("fixture.raider")),
            "The same restored defender must issue a fresh Play and append exactly its expected fact.");
        trace.Add(Describe("next defender command", future));
        return string.Join('\n', trace);
    }

    private static void CheckResolved(FixtureSessionHost host, FixtureSubmission reply)
    {
        var checkpoint = host.Capture();
        var position = host.ReadPosition();
        var first = position.For(First);
        var second = position.For(Second);
        Require(checkpoint.Execution is { Step.Value: DeclarationStep + 1, Revision.Value: DeclarationStep + 1 } &&
            checkpoint.PendingCommands.IsEmpty &&
            position is
            {
                Turn: DeclarationTurn, ActiveSeat: First, Window: FixtureWindow.Combat, PendingAttack: null, Result: null,
                Decision.Actor: First
            } &&
            position.Decision.Token != reply.Token &&
            first is { Offerings: 5, StandardAssaultsRemaining: 1 } && second.Offerings == 3 &&
            host.BindActor(Second).Refresh().Decision is null && host.NextCommandKey(Second).Value == $"command-{ReplyNumber + 1}",
            "Exactly one reply must consume the token and return to Seat1 Combat without another charge.");
        var action = reply.Action;
        var blockedA = action == new FixtureAction.Block(A);
        var blockedB = action == new FixtureAction.Block(B);
        var shrineDamage = action is FixtureAction.PassBlock ? 3 : 0;
        (FixtureInstanceId Id, int Damage, bool Ready)[] expectedAttackers =
            blockedB ? [(Y, 0, true)] : [(X, blockedA ? 1 : 0, false), (Y, 0, true)];
        (FixtureInstanceId Id, int Damage, bool Ready)[] expectedDefenders =
            blockedB ? [(A, 0, true), (C, 0, false)] : [(A, blockedA ? 3 : 0, true), (B, 0, true), (C, 0, false)];
        Require(first.Battlefield.Select(BeingState).SequenceEqual(expectedAttackers) &&
            second.Battlefield.Select(BeingState).SequenceEqual(expectedDefenders) &&
            first.Discard.Count(card => card.Id == X) == (blockedB ? 1 : 0) &&
            second.Discard.Count(card => card.Id == B) == (blockedB ? 1 : 0) &&
            first.Shrines.All(shrine => shrine.Damage == 0) &&
            second.Shrines.Select(shrine => shrine.Damage).SequenceEqual([shrineDamage, 0, 0]),
            "The resolution must match the oracle's exact readiness, damage and Discard outcomes.");
        var targets = expectedDefenders.OrderBy(being => being.Id.Value, StringComparer.Ordinal)
            .Select(being => new FixtureAttackTarget.Being(being.Id)).Cast<FixtureAttackTarget>()
            .Concat(second.Shrines.Select(shrine => new FixtureAttackTarget.Shrine(shrine.Id)));
        var expectedOffers = targets.Select(target => new FixtureCandidate(new FixtureAction.DeclareAttack(Y, target), new(0, 0, 1)))
            .Append(new(new FixtureAction.Advance(), default));
        var view = host.BindActor(First).Refresh();
        Require(view.Decision!.Candidates.SequenceEqual(expectedOffers) &&
            view.Seats.All(seat => seat.Resources.Memory == 0), "Only Y's surviving opposing targets and Finish Combat may be offered.");

        ImmutableArray<FixtureCombatFact> expectedFacts = action switch
        {
            FixtureAction.Block { Blocker: var blocker } when blocker == A =>
                [Declared, new FixtureCombatFact.BeingDamaged(A, 3, 3), new FixtureCombatFact.BeingDamaged(X, 1, 1)],
            FixtureAction.Block =>
                [Declared, new FixtureCombatFact.BeingDamaged(B, 3, 3), new FixtureCombatFact.BeingDamaged(X, 2, 2),
                    new FixtureCombatFact.BeingDiscarded(B, Second), new FixtureCombatFact.BeingDiscarded(X, First)],
            FixtureAction.PassBlock => [Declared, new FixtureCombatFact.ShrineDamaged(Shrine, 3, 3)],
            _ => throw new InvalidOperationException("Expected a defense action."),
        };
        CheckOpeningFacts(checkpoint);
        Require(checkpoint.UndeliveredFacts.Skip(OpeningFacts.Length).Select(FixtureCombatFacts.Decode).SequenceEqual(expectedFacts),
            "The live history must be followed by one declaration and exactly the chosen resolution.");
    }

    private static (FixtureInstanceId, int, bool) BeingState(DuelBeing being) => (being.Card.Id, being.Damage, being.IsReady);

    private static void CheckRefusal(FixtureSessionApplication app, string package, string validSave, string saves)
    {
        using var incumbent = Declare(app, package);
        var holder = incumbent;
        var actor = holder.BindActor(Second);
        var id = holder.InstanceId;
        var view = CheckPending(holder, queued: false);
        var pass = Reply(holder, new FixtureAction.PassBlock());
        var good = File.ReadAllBytes(validSave);
        Require(good.AsSpan().SequenceEqual(Capture(holder)), "The incumbent must start from the identical valid defense.");
        var before = Directory.EnumerateFiles(saves).ToDictionary(path => path, path => Hash(File.ReadAllBytes(path)));
        var packageBefore = PackageHashes(package);
        var checkpoint = CheckpointCodec.Decode(good);
        var owner = checkpoint.Owners.Single();
        var position = DuelPositionCodec.Decode(owner.Data);
        var invalid = position with { PendingAttack = position.PendingAttack! with { Shrine = new("S2-missing") } };
        var impossible = Path.Combine(saves, "impossible-shrine.json");
        File.WriteAllBytes(impossible, CheckpointCodec.Encode(checkpoint with
        {
            Owners = [owner with { Data = DuelPositionCodec.Encode(invalid) }],
        }));
        var bytes = File.ReadAllBytes(impossible);
        var decoded = CheckpointCodec.Decode(bytes);
        var decodedPosition = DuelPositionCodec.Decode(decoded.Owners.Single().Data);
        Require(decoded.Composition == app.Identity &&
            decodedPosition.PendingAttack?.Shrine.Value == "S2-missing" &&
            DuelPositionCodec.Encode(decodedPosition with { PendingAttack = position.PendingAttack }).Equals(owner.Data) &&
            CheckpointCodec.Encode(decoded with { Owners = checkpoint.Owners }).AsSpan().SequenceEqual(good),
            "The file must be canonical and exact-identity with only the pending Shrine reference changed.");
        Describe("impossible-shrine.json", decoded);
        try
        {
            using var candidate = FixtureCheckpointFile.Restore(impossible, app);
            holder = candidate;
            throw new InvalidOperationException("An impossible pending Shrine was accepted.");
        }
        catch (InvalidOperationException error) when (error.Message.StartsWith(
            "session.candidate-failed: The decision, attack or result does not match the window.", StringComparison.Ordinal))
        {
            Console.WriteLine($"semantic refusal: {error.Message}");
        }
        Require(ReferenceEquals(holder, incumbent) && holder.InstanceId == id &&
            ReferenceEquals(holder.BindActor(Second), actor) && actor.Refresh().Decision?.Token == pass.Token &&
            Views(holder) == view && Capture(holder).AsSpan().SequenceEqual(good),
            "A failed restore must preserve the incumbent, original defending port, decision and full checkpoint.");
        Queue(holder, Second, pass);
        Finish(holder, Second, pass);
        CheckResolved(holder, pass);
        Describe("incumbent after original Pass", holder.Capture());
        Require(before.All(entry => Hash(File.ReadAllBytes(entry.Key)) == entry.Value) &&
            File.ReadAllBytes(impossible).AsSpan().SequenceEqual(bytes) && PackageHashes(package) == packageBefore,
            "Semantic refusal and incumbent play must preserve all existing files and the package.");
        Console.WriteLine($"incumbent id={id.Value} retained and original {pass.Token.Value} Pass committed.");
    }
}
