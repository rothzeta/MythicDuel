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
    private static readonly FixtureInstanceId X = new("S1-C0001");
    private static readonly FixtureInstanceId Y = new("S1-C0003");
    private static readonly FixtureInstanceId A = new("S2-C0002");
    private static readonly FixtureInstanceId B = new("S2-C0004");
    private static readonly FixtureInstanceId C = new("S2-C0005");
    private static readonly FixtureShrineId Shrine = new("S2-1");
    private static readonly FixtureAction.DeclareAttack Attack = new(X, new FixtureAttackTarget.Shrine(Shrine));
    private static readonly FixtureCombatFact.AttackDeclared Declared = new(First, X, Attack.Target);
    private static readonly (string Name, FixtureAction Action)[] Replies =
        [("block-a", new FixtureAction.Block(A)), ("block-b", new FixtureAction.Block(B)), ("pass", new FixtureAction.PassBlock())];

    private static FixtureSessionHost Declare(FixtureSessionApplication app, string package)
    {
        using var dealt = app.Create(new(package, Seed));
        var start = dealt.Capture();
        var initial = dealt.ReadPosition();
        var first = PrepareSide(initial.For(First), 2, 2,
            [(X, 1, true), (Y, 3, true)], hand: 0, deck: 5);
        var second = PrepareSide(initial.For(Second), 3, 1,
            [(A, 2, true), (B, 4, true), (C, 4, false)], hand: 5, deck: 0);
        var prepared = new DuelPosition(5, Second, FixtureWindow.Retain,
            [first, second with { Shrines = second.Shrines.SetItem(0, new(Shrine, 4)) }],
            new(Second, 12), null, null, null);
        var host = app.Restore(start with
        {
            Owners = [start.Owners.Single() with { Data = DuelPositionCodec.Encode(prepared) }],
        });
        try
        {
            Console.WriteLine($"prepared seed={Seed} turn=5 actor=Seat2 retain d-12; physical cards={app.Setup.Seat1.Cards.Length + app.Setup.Seat2.Cards.Length}");
            Commit(host, Second, 1, "d-12", new FixtureAction.RetainOne(new("S2-C0001")));
            Commit(host, First, 1, "d-13", new FixtureAction.Advance());
            var opening = host.ReadPosition().For(First);
            Require(opening is { Offerings: 3, StandardAssaultsRemaining: 2 } &&
                opening.Battlefield.All(being => being is { IsReady: true, Damage: 0 }),
                "The live Combat entry must offer two slots with both attackers ready.");
            Commit(host, First, 2, "d-14", Attack);
            return host;
        }
        catch
        {
            host.Dispose();
            throw;
        }
    }

    private static DuelSeat PrepareSide(DuelSeat side, int turns, int offerings,
        (FixtureInstanceId Id, int Entered, bool Ready)[] units, int hand, int deck)
    {
        var cards = side.Hand.AddRange(side.Deck);
        var board = units.Select(unit => new DuelBeing(cards.Single(card => card.Id == unit.Id), unit.Entered, 0, unit.Ready));
        var supply = cards.Where(card => units.All(unit => unit.Id != card.Id)).ToArray();
        return side with
        {
            PersonalTurn = turns,
            MaximumOfferings = turns,
            Offerings = offerings,
            Battlefield = [.. board],
            Hand = [.. supply.Take(hand)],
            Deck = [.. supply.Skip(hand).Take(deck)],
            Discard = [.. supply.Skip(hand + deck)],
        };
    }

    private static string CheckPending(FixtureSessionHost host, bool queued)
    {
        var attacker = host.BindActor(First).Refresh();
        var defender = host.BindActor(Second);
        var view = defender.Refresh();
        Require(attacker.Decision is null && attacker.RequiredActor == Second && attacker.PendingAttack == view.PendingAttack &&
            view is { Turn: 6, ActiveSeat: First, RequiredActor: Second, Window: FixtureWindow.PendingDefense, Result: null } &&
            view.PendingAttack == new FixturePendingAttack(X, Shrine) && view.Decision?.Token.Value == "d-15" &&
            view.Decision.Candidates.SequenceEqual(Replies.Select(reply => new FixtureCandidate(reply.Action, default))),
            "The live defender must retain the exact published attack, token and ordered free Block A, Block B, Pass options.");
        var key = new FixtureCommandKey("command-2");
        var oldKey = new FixtureCommandKey("command-1");
        var prior = new FixtureCommandFeedback.Committed(oldKey);
        var admission = new FixtureCommandFeedback.Queued(key);
        Require(defender.Poll(oldKey) == prior && host.BindActor(First).Poll(key) is FixtureCommandFeedback.Committed &&
            defender.Poll(key) == (queued ? admission : null) &&
            view.OwnFeedback.SequenceEqual(queued ? [prior, admission] : [prior]) &&
            host.NextCommandKey(Second).Value == (queued ? "command-3" : "command-2"),
            "Seat2 must recover its earlier key and the correct generated key and idle feedback at this split.");
        var position = host.ReadPosition();
        Require(position.PendingAttack == new DuelPendingAttack(X, Shrine, Second, FixtureWindow.Combat) &&
            position.For(First) is { Offerings: 3, StandardAssaultsRemaining: 1 } &&
            position.For(Second) is { Offerings: 1, Deck.IsEmpty: true, Discard.Length: 8 } &&
            position.For(First).Battlefield.Single(unit => unit.Card.Id == X) is { IsReady: false, Damage: 0 } &&
            position.Seats.SelectMany(side => side.Battlefield).All(being => being.Damage == 0) &&
            position.For(Second).Shrines.Select(shrine => shrine.Damage).SequenceEqual([4, 0, 0]),
            "Declaration alone must exhaust X, charge one slot, keep all damage unchanged and retain Combat as the resume window.");
        var checkpoint = host.Capture();
        Require(checkpoint.Execution is { Step.Value: 3, Revision.Value: 3 } &&
            checkpoint.PendingCommands.Length == (queued ? 1 : 0) &&
            checkpoint.UndeliveredFacts.Length == 2 &&
            FixtureTurnActions.DecodeTurnStarted(checkpoint.UndeliveredFacts[0]) == new FixtureTurnStarted(6, First, 3, 5) &&
            FixtureCombatFacts.Decode(checkpoint.UndeliveredFacts[1]) == Declared,
            "The split must retain the pre-save turn start and exactly one declaration.");
        Console.WriteLine($"pending Seat2 d-15 {X.Value}->{Shrine.Value} Block({A.Value}), Block({B.Value}), Pass; " +
            $"Seat2 command-1=Committed command-2={(queued ? "Queued" : "unused")}");
        return Views(host);
    }

    private static FixtureSubmission Reply(FixtureAction action) => new(new("command-2"), new("d-15"), action);

    private static string Continue(FixtureSessionHost host, FixtureSubmission request, Checkpoint queued)
    {
        var trace = new List<string> { Describe("idle admitted defense", queued) };
        trace.Add(Finish(host, Second, request));
        var resolved = host.Capture();
        CheckResolved(host, request.Action);
        Require(resolved.RandomStreams.SequenceEqual(queued.RandomStreams), "Combat must preserve the owned RNG.");
        trace.Add(Describe("resolved defense", resolved));

        trace.Add(Commit(host, First, 3, "d-16", new FixtureAction.Advance()));
        trace.Add(Commit(host, First, 4, "d-17", new FixtureAction.Advance()));
        var before = host.ReadPosition().For(Second);
        var preDraw = host.Capture();
        Require(preDraw.UndeliveredFacts.SequenceEqual(resolved.UndeliveredFacts) &&
            preDraw.RandomStreams.SequenceEqual(queued.RandomStreams) &&
            before is { Deck.IsEmpty: true, Discard.Length: >= 8 } &&
            before.Hand.Single().Id.Value == "S2-C0001", "The next Draw must need a real multi-card recycle.");

        trace.Add(Commit(host, First, 5, "d-18", new FixtureAction.RetainOne(new("S1-C0002"))));
        var after = host.ReadPosition();
        var drawn = after.For(Second);
        var recycled = host.Capture();
        var stream = recycled.RandomStreams.Single();
        var prior = queued.RandomStreams.Single();
        Require(after is { Turn: 7, ActiveSeat: Second, Window: FixtureWindow.Main1, Decision.Token.Value: "d-19" } &&
            drawn is { PersonalTurn: 4, Offerings: 4, Discard.IsEmpty: true, Hand.Length: 5 } &&
            drawn.Hand[0] == before.Hand[0] &&
            drawn.Hand.Skip(1).Concat(drawn.Deck).ToHashSet().SetEquals(before.Discard) &&
            drawn.Deck.Length + 4 == before.Discard.Length &&
            drawn.Battlefield.All(being => being is { IsReady: true, Damage: 0 }) &&
            drawn.Shrines.SequenceEqual(before.Shrines) &&
            stream.Stream == prior.Stream && stream.Algorithm == prior.Algorithm &&
            stream.Increment == prior.Increment && stream.State != prior.State &&
            recycled.UndeliveredFacts.Length == resolved.UndeliveredFacts.Length + 1 &&
            recycled.UndeliveredFacts.Take(resolved.UndeliveredFacts.Length).SequenceEqual(resolved.UndeliveredFacts) &&
            FixtureTurnActions.DecodeTurnStarted(recycled.UndeliveredFacts[^1]) == new FixtureTurnStarted(7, Second, 4, 5),
            "The real Draw must recycle the exact Discard, preserve the retained card and advance the owned RNG once through the shuffle.");
        trace.Add(Describe("recycled Discard", recycled));
        Console.WriteLine($"Seat2 draw hand=[{string.Join(',', drawn.Hand.Select(card => card.Id.Value))}] " +
            $"deck=[{string.Join(',', drawn.Deck.Select(card => card.Id.Value))}]");

        trace.Add(Commit(host, Second, 3, "d-19", new FixtureAction.Play(new("S2-C0001"))));
        var future = host.Capture();
        var played = host.ReadPosition().For(Second);
        Require(played is { Offerings: 3, Hand.Length: 4 } &&
            played.Battlefield.Single(being => being.Card.Id.Value == "S2-C0001") is
            { EnteredOnTurn: 7, IsReady: false, Damage: 0 } &&
            played.Hand.SequenceEqual(drawn.Hand.Skip(1)) && played.Deck.SequenceEqual(drawn.Deck) &&
            played.Shrines.SequenceEqual(drawn.Shrines) && future.RandomStreams.SequenceEqual(recycled.RandomStreams) &&
            future.UndeliveredFacts.Length == recycled.UndeliveredFacts.Length + 1 &&
            future.UndeliveredFacts.Take(recycled.UndeliveredFacts.Length).SequenceEqual(recycled.UndeliveredFacts) &&
            FixturePlay.DecodeFact(future.UndeliveredFacts[^1]) == new DuelPlayFact(1, Second, new("S2-C0001"), new("fixture.raider")),
            "The same restored defender must issue a fresh Play and append exactly its expected fact.");
        trace.Add(Describe("next defender command", future));
        return string.Join('\n', trace);
    }

    private static void CheckResolved(FixtureSessionHost host, FixtureAction action)
    {
        var checkpoint = host.Capture();
        var position = host.ReadPosition();
        var first = position.For(First);
        var second = position.For(Second);
        Require(checkpoint.Execution is { Step.Value: 4, Revision.Value: 4 } && checkpoint.PendingCommands.IsEmpty &&
            position is
            {
                Turn: 6, ActiveSeat: First, Window: FixtureWindow.Combat, PendingAttack: null, Result: null,
                Decision.Token.Value: "d-16"
            } &&
            first is { Offerings: 3, StandardAssaultsRemaining: 1 } && second.Offerings == 1 &&
            host.BindActor(Second).Refresh().Decision is null && host.NextCommandKey(Second).Value == "command-3",
            "Exactly one reply must consume the token and return to Seat1 Combat without another charge.");
        var blockedA = action == new FixtureAction.Block(A);
        var blockedB = action == new FixtureAction.Block(B);
        var shrineDamage = action is FixtureAction.PassBlock ? 7 : 4;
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
        var targets = expectedDefenders.Select(being => new FixtureAttackTarget.Being(being.Id)).Cast<FixtureAttackTarget>()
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
            FixtureAction.PassBlock => [Declared, new FixtureCombatFact.ShrineDamaged(Shrine, 3, 7)],
            _ => throw new InvalidOperationException("Expected a defense action."),
        };
        Require(checkpoint.UndeliveredFacts.Length == expectedFacts.Length + 1 &&
            FixtureTurnActions.DecodeTurnStarted(checkpoint.UndeliveredFacts[0]) == new FixtureTurnStarted(6, First, 3, 5) &&
            checkpoint.UndeliveredFacts.Skip(1).Select(FixtureCombatFacts.Decode).SequenceEqual(expectedFacts),
            "Ordered facts must contain the pre-split turn start, one declaration and exactly the chosen resolution.");
    }

    private static (FixtureInstanceId, int, bool) BeingState(DuelBeing being) => (being.Card.Id, being.Damage, being.IsReady);

    private static void CheckRefusal(FixtureSessionApplication app, string package, string validSave, string saves)
    {
        using var incumbent = Declare(app, package);
        var holder = incumbent;
        var actor = holder.BindActor(Second);
        var id = holder.InstanceId;
        var view = CheckPending(holder, queued: false);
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
            ReferenceEquals(holder.BindActor(Second), actor) && actor.Refresh().Decision?.Token.Value == "d-15" &&
            Views(holder) == view && Capture(holder).AsSpan().SequenceEqual(good),
            "A failed restore must preserve the incumbent, original defending port, decision and full checkpoint.");
        var pass = Reply(new FixtureAction.PassBlock());
        Require(actor.Refresh().Decision!.Token == pass.Token, "Answer the incumbent's original token.");
        Commit(holder, Second, 2, pass.Token.Value, pass.Action);
        CheckResolved(holder, pass.Action);
        Describe("incumbent after original Pass", holder.Capture());
        Require(before.All(entry => Hash(File.ReadAllBytes(entry.Key)) == entry.Value) &&
            File.ReadAllBytes(impossible).AsSpan().SequenceEqual(bytes) && PackageHashes(package) == packageBefore,
            "Semantic refusal and incumbent play must preserve all existing files and the package.");
        Console.WriteLine($"incumbent id={id.Value} retained and original d-15 Pass committed.");
    }
}
