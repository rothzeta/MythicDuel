using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Checkpoints;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Checkpoints;
using Raqia.Runtime.Contracts.Commands;

internal static class Program
{
    private const FixtureSeat First = FixtureSeat.Seat1;
    private const FixtureSeat Second = FixtureSeat.Seat2;

    private static void Main()
    {
        const string package = "Support/MD-003/Package";
        using var application = new FixtureSessionApplication(package);
        IFixtureHostFactory factory = application;
        using var first = application.Create(new(package, 123));
        using var other = (FixtureSessionHost)factory.Create(new(package, 456));
        Require(first.InstanceId != other.InstanceId, "Opening a second session must create another instance.");

        var seat1 = first.BindActor(First);
        var seat2 = first.BindActor(Second);
        var heldOwner = first.ReadPosition();
        var heldView = seat1.Refresh();
        var otherBefore = other.Capture();

        var decision = heldView.Decision ?? throw new InvalidOperationException("Missing the Main1 decision.");
        Require(heldView is { Viewer: First, Turn: 1, Window: FixtureWindow.Main1, RequiredActor: First } &&
            decision.Token == new FixtureDecisionToken("d-1"), "Expected Seat1's initial Main1 decision.");
        Require(decision.Candidates.SequenceEqual(
            [
                new(new FixtureAction.Play(new("S1-C0001")), new(1, 0, 0)),
                new(new FixtureAction.Play(new("S1-C0003")), default),
                new(new FixtureAction.Play(new("S1-C0005")), default),
                new(new FixtureAction.Advance(), default),
            ]), "Expected the ordered affordable Plays followed by Advance.");
        Require(seat2.Refresh() is { Viewer: Second, RequiredActor: First, Decision: null } defender &&
            heldView.Hand.All(card => card.Id.Value.StartsWith("S1-", StringComparison.Ordinal)) &&
            defender.Hand.All(card => card.Id.Value.StartsWith("S2-", StringComparison.Ordinal)) &&
            heldView.Hand.Length == 5 && defender.Hand.Length == 5 &&
            defender.Seats.All(seat => seat.Deck.Faction.Value == "fixture" && seat.DeckCount == 2 && seat.Shrines.Length == 3),
            "The two seats must retain their own hands and share public counts and faction.");

        var beforeRejects = first.Capture();
        Reject(first, seat2, new("wrong-actor"), FixtureRejection.WrongActor,
            () => seat2.Submit(Play("wrong-actor", decision.Token, "S2-C0001")));
        Require(seat1.Refresh().Revision == heldView.Revision && seat1.Refresh().OwnFeedback.IsEmpty &&
            seat2.Refresh().OwnFeedback.Single() is FixtureCommandFeedback.Rejected && seat1.Poll(new("wrong-actor")) is null,
            "The wrong-seat receipt must stay private, including in the observing seat's local revision.");
        Reject(first, seat1, new("invalid-target"), FixtureRejection.IllegalChoice,
            () => seat1.Submit(Play("invalid-target", decision.Token, "S2-C0001")));

        var raw = first.BindRawCommands(First);
        var malformed = new CommandRequest(new("malformed"), FixturePlay.ActionId, FixturePlay.PayloadVersion,
            CanonicalPayload.CopyOf("{"u8), default, default);
        Reject(first, seat1, new("malformed"), FixtureRejection.InvalidSubmission, () =>
        {
            var receipt = raw.Submit(malformed);
            Require(receipt is { Status: CommandStatus.Queued, Sequence: not null },
                "A malformed payload with a valid schema must be admitted for resolution.");
            return seat1.Poll(new("malformed"))!;
        });
        Require(raw.ReadReceipt(malformed.Id)?.Reason?.Code == FixturePlay.InvalidPayload, "Expected the trusted payload rejection.");

        Reject(first, seat1, new("cost"), FixtureRejection.CostUnavailable,
            () => seat1.Submit(Play("cost", decision.Token, "S1-C0002")));
        var afterRejects = first.Capture();
        Require(SameWorld(beforeRejects, afterRejects), "Rejected work changed the owner, RNG, fact IDs or facts.");
        var refusedId = new CommandId("schema-refusal");
        var refused = raw.Submit(malformed with { Id = refusedId, SchemaVersion = FixturePlay.PayloadVersion + 1 });
        Require(refused is { Status: CommandStatus.NotAdmitted, Sequence: null } &&
            raw.ReadReceipt(refusedId) is null && seat1.Poll(new(refusedId.Value)) is null &&
            CheckpointEqual(afterRejects, first.Capture()), "Fresh admission refusal must leave the ledger and projection intact.");
        Console.WriteLine("Rejections: WrongActor, IllegalChoice, InvalidSubmission, CostUnavailable. World, RNG, IDs and facts unchanged.");
        Console.WriteLine("Unsupported schema admission refused with no sequence or pollable receipt.");

        var key = first.NextCommandKey(First);
        Require(key == new FixtureCommandKey("command-1"), "Expected the initial unused local command key.");
        var play = Play(key.Value, decision.Token, "S1-C0001");
        Commit(first, seat1, play);
        var captured = first.Capture();
        var playedOwner = first.ReadPosition();
        var playedView = seat1.Refresh();
        var accepted = new FixtureCommandFeedback.Committed(key);
        var terminal = raw.ReadReceipt(new(key.Value));
        var watcher = seat2.Refresh();
        var side = playedOwner.For(First);
        Require(side is { Offerings: 0, Hand.Length: 4 } &&
            side.Battlefield.Single() == new DuelBeing(heldOwner.For(First).Hand[0], 1, 0, false) &&
            playedView.Decision?.Token == new FixtureDecisionToken("d-2"),
            "Play must spend one Offering, reveal the exact exhausted instance and replace the decision token.");
        Require(heldOwner.For(First) is { Offerings: 1, Hand.Length: 5, Battlefield.IsEmpty: true } &&
            heldView.Seats[0].Battlefield.IsEmpty && heldView.Hand.Length == 5,
            "The previous owner's values and retained actor view must stay intact.");
        Require(CheckpointEqual(otherBefore, other.Capture()) && other.BindActor(First).Refresh().Hand.Length == 5,
            "Operations in one session must leave the other session untouched.");
        Require(watcher.Decision is null && watcher.Hand.Length == 5 &&
            watcher.PublicFeedback.SequenceEqual(["Seat1 played Hunter (S1-C0001)."]) &&
            watcher.OwnFeedback.Length == 1 && seat2.Poll(key) is null,
            "The other actor must see the public play and its own hand and feedback.");
        Require(terminal is { Status: CommandStatus.Committed } && terminal.Revision?.Value == 1 && terminal.Sequence?.Value == 5 &&
            terminal.Key.Issuer == FixtureSessionHost.IssuerFor(First) &&
            captured.Execution.Step.Value == 5 && captured.Execution.Revision.Value == 1 &&
            captured.Ledger.Length == 5 && captured.Counters.Single() == new SemanticCounter(FixturePlay.FactIds, 2),
            "The trusted capture must contain the committed owner and runtime receipt at step 5 and revision 1.");
        var fact = FixturePlay.DecodeFact(captured.UndeliveredFacts.Single());
        Require(fact == new DuelPlayFact(1, First, new("S1-C0001"), new("hunter")) &&
            playedOwner.LastPlay == fact && captured.Composition == application.Identity,
            "The committed fact and checkpoint must identify the expected play and composition.");
        Require(seat1.Submit(play with { }) == accepted && CheckpointEqual(captured, first.Capture()),
            "Identical live retry must return the stored receipt and keep the capture identical.");
        Console.WriteLine($"Capture {captured.Composition.AuthoritativeHash} {captured.Composition.RuntimeTarget}.");
        Console.WriteLine($"Step {captured.Execution.Step.Value}, world revision {captured.Execution.Revision.Value}, " +
            $"issuer {terminal!.Key.Issuer.Value}, sequence {terminal.Sequence!.Value.Value}, {terminal.Status}.");
        Console.WriteLine($"Play {fact.Id}: {fact.Seat} {fact.Card.Value} ({fact.Definition.Value}). " +
            $"Hand {side.Hand.Length}, Offerings {side.Offerings}, Battlefield {side.Battlefield.Length}, exhausted.");

        CheckOwnerCodecAndRestore(application, first, captured, playedOwner);
        using var restored = application.Restore(captured);
        var restoredSeat = restored.BindActor(First);
        Require(restored.InstanceId != first.InstanceId && CheckpointEqual(captured, restored.Capture()) &&
            restored.ReadPosition().For(First).Battlefield.Single().Card.Id == fact.Card &&
            restoredSeat.Refresh().Revision == playedView.Revision && restoredSeat.Poll(key) == accepted &&
            restoredSeat.Submit(play with { }) == accepted && CheckpointEqual(captured, restored.Capture()),
            "Restore, poll and identical retry must preserve the captured single application and local view.");

        var nextKey = restored.NextCommandKey(First);
        Require(nextKey == new FixtureCommandKey("command-2") && nextKey == first.NextCommandKey(First) &&
            restored.BindRawCommands(First).Issuer == terminal.Key.Issuer, "Restore must rebind the issuer and recover the next unused key.");
        var next = Play(nextKey.Value, restoredSeat.Refresh().Decision!.Token, "S1-C0003");
        Commit(restored, restoredSeat, next);
        Commit(first, seat1, next);
        var continued = restored.Capture();
        Require(CheckpointEqual(continued, first.Capture()) &&
            continued.Execution.Revision.Value == 2 && restored.ReadPosition().For(First).Battlefield.Length == 2 &&
            continued.UndeliveredFacts.Select(FixturePlay.DecodeFact).Select(result => result.Id).SequenceEqual([1L, 2L]),
            "A fresh command must continue identically after restore and add exactly one play.");
        var beforeIdleView = restoredSeat.Refresh();
        restored.Step(1);
        Require(SameWorld(continued, restored.Capture()) && restoredSeat.Refresh().Revision == beforeIdleView.Revision,
            "Idle work must keep the world, RNG, facts and local view revision intact.");
        Console.WriteLine("Restore retained the committed receipt and issuer. command-2 committed once in both histories; captures matched.");

        var otherActor = other.BindActor(First);
        var otherToken = otherActor.Refresh().Decision!.Token;
        Commit(other, otherActor, Play("other-play", otherToken, "S1-C0001"));
        Reject(other, otherActor, new("stale"), FixtureRejection.StaleDecision,
            () => otherActor.Submit(Play("stale", otherToken, "S1-C0003")));
        Require(CheckpointEqual(continued, first.Capture()) &&
            heldOwner.For(First).Hand.Length == 5 && heldView.Hand.Length == 5,
            "Work in the second session must preserve the first session and its earlier snapshots.");

        var isolated = other.Capture();
        first.Close();
        Require(seat1.Poll(key) is null &&
            seat1.Submit(play) == new FixtureCommandFeedback.Rejected(key, FixtureRejection.SessionClosed) &&
            CheckpointEqual(isolated, other.Capture()), "Closed ports must refuse safely and cannot change a different session.");

        CheckCompositionIdentity(application, package, captured);
        OwnerRollbackCheck.Run(application.Setup);
        Console.WriteLine("Live fixture session checks passed.");
    }

    private static FixtureSubmission Play(string key, FixtureDecisionToken token, string card) =>
        new(new(key), token, new FixtureAction.Play(new(card)));

    private static void Reject(FixtureSessionHost host, IFixtureActor actor, FixtureCommandKey key,
        FixtureRejection reason, Func<FixtureCommandFeedback> submit)
    {
        Require(actor.Poll(key) is null, $"Fresh {key.Value} must be unavailable.");
        var queued = new FixtureCommandFeedback.Queued(key);
        Require(submit() == queued && actor.Poll(key) == queued, $"{key.Value} must queue before resolution.");
        Require(host.Step(1) == FixtureStepResult.AwaitingInput &&
            actor.Poll(key) == new FixtureCommandFeedback.Rejected(key, reason), $"{key.Value} must reject at resolution.");
    }

    private static void Commit(FixtureSessionHost host, IFixtureActor actor, FixtureSubmission play)
    {
        var queued = new FixtureCommandFeedback.Queued(play.Key);
        Require(actor.Poll(play.Key) is null && actor.Submit(play) == queued &&
            actor.Submit(play with { }) == queued && actor.Poll(play.Key) == queued,
            $"{play.Key.Value} must queue once before resolution.");
        Require(host.Step(1) == FixtureStepResult.AwaitingInput &&
            actor.Poll(play.Key) == new FixtureCommandFeedback.Committed(play.Key),
            $"{play.Key.Value} must commit through the fixture owner.");
    }

    private static void CheckOwnerCodecAndRestore(
        FixtureSessionApplication application, FixtureSessionHost incumbent, Checkpoint captured, DuelPosition position)
    {
        var owner = new DuelOwner(application.Setup);
        var section = captured.Owners.Single();
        Require(section.Owner == owner.Name && section.Schema == owner.Schema &&
            owner.Encode(owner.Decode(section.Data)).Equals(section.Data), "The nontrivial owner value must round-trip canonically.");
        var seat = position.For(First);
        var duplicate = position with
        {
            Seats = position.Seats.SetItem(0, seat with { Discard = [seat.Hand[0]] }),
        };
        RefuseRestore(application, captured with { Owners = [section with { Data = owner.Encode(duplicate) }] },
            "duplicate instance");
        var reassigned = position with
        {
            Seats = position.Seats.SetItem(0, seat with
            {
                Hand = seat.Hand.SetItem(0, seat.Hand[0] with { Id = new("reassigned") }),
            }),
        };
        RefuseRestore(application, captured with { Owners = [section with { Data = owner.Encode(reassigned) }] },
            "allocated owner and definition");

        var defender = position.For(Second);
        var pending = position with
        {
            Turn = 3,
            Window = FixtureWindow.PendingDefense,
            Seats =
            [
                seat with { PersonalTurn = 2, MaximumOfferings = 2, StandardAssaultsRemaining = 1 },
                defender with
                {
                    PersonalTurn = 1,
                    MaximumOfferings = 1,
                    Hand = defender.Hand.RemoveAt(0),
                    Battlefield = [new(defender.Hand[0], 2, 0, true)],
                },
            ],
            Decision = new(Second, 3),
            PendingAttack = new(seat.Battlefield.Single().Card.Id, new("S2-1"), Second, FixtureWindow.Combat),
        };
        var pendingData = owner.Encode(pending);
        Require(owner.Encode(owner.Decode(pendingData)).Equals(pendingData), "The pending defense continuation must round-trip.");
        using var staged = application.Restore(captured with { Owners = [section with { Data = pendingData }] });
        var attackerView = staged.BindActor(First).Refresh();
        var defenderView = staged.BindActor(Second).Refresh();
        Require(attackerView.Decision is null &&
            defenderView.Decision is { } defenseDecision && defenseDecision.Token == new FixtureDecisionToken("d-3") &&
            attackerView.PendingAttack == new FixturePendingAttack(new("S1-C0001"), new("S2-1")) &&
            attackerView.PendingAttack == defenderView.PendingAttack &&
            attackerView.Hand.Length == 4 && defenderView.Hand.Length == 4 &&
            attackerView.OwnFeedback.Any(reply => reply.Key == new FixtureCommandKey("command-1")) &&
            defenderView.OwnFeedback.Single().Key == new FixtureCommandKey("wrong-actor"),
            "During a prepared defense each actor must keep its hand and feedback, and only Seat2 receives the token.");
        var impossible = pending with { PendingAttack = pending.PendingAttack! with { Shrine = new("S2-9") } };
        RefuseRestore(application, captured with { Owners = [section with { Data = owner.Encode(impossible) }] },
            "does not match the window");
        Require(CheckpointEqual(captured, incumbent.Capture()), "A failed restore must preserve the incumbent.");
        Console.WriteLine("Canonical codec round-tripped play and prepared defense. Seat2 alone saw d-3.");
        Console.WriteLine("Restore rejected duplicate and reassigned instances and an absent Shrine.");
    }

    private static void CheckCompositionIdentity(FixtureSessionApplication original, string package, Checkpoint captured)
    {
        var relocated = Directory.CreateTempSubdirectory("md-003-package-");
        try
        {
            foreach (var file in Directory.EnumerateFiles(package))
                File.Copy(file, Path.Combine(relocated.FullName, Path.GetFileName(file)));
            using var same = new FixtureSessionApplication(relocated.FullName);
            Require(same.Identity == original.Identity, "Relocation must preserve composition identity.");
            using var reopened = same.Restore(captured);
            Require(CheckpointEqual(captured, reopened.Capture()), "Relocated package must restore the same capture.");

            var definition = Path.Combine(relocated.FullName, "duel.json");
            File.WriteAllText(definition, File.ReadAllText(definition).Replace("\"attack\": 2", "\"attack\": 3", StringComparison.Ordinal));
            using var edited = new FixtureSessionApplication(relocated.FullName);
            Require(edited.Identity != original.Identity, "The edited authoritative definition must change composition identity.");
            RefuseRestore(edited, captured, "session.composition-mismatch");
            Console.WriteLine("Relocated package restored identically; a Hunter Attack edit changed identity and refused restore.");
        }
        finally
        {
            relocated.Delete(recursive: true);
        }
    }

    private static void RefuseRestore(FixtureSessionApplication application, Checkpoint checkpoint, string reason)
    {
        try
        {
            using var _ = application.Restore(checkpoint);
        }
        catch (InvalidOperationException error) when (error.Message.Contains(reason, StringComparison.Ordinal))
        {
            return;
        }
        throw new InvalidOperationException($"Restore did not refuse {reason}.");
    }

    private static bool SameWorld(Checkpoint left, Checkpoint right) =>
        left.Execution.Revision == right.Execution.Revision && left.Owners.SequenceEqual(right.Owners) &&
        left.RandomStreams.SequenceEqual(right.RandomStreams) && left.Counters.SequenceEqual(right.Counters) &&
        left.Work.SequenceEqual(right.Work) && left.UndeliveredFacts.SequenceEqual(right.UndeliveredFacts);

    private static bool CheckpointEqual(Checkpoint left, Checkpoint right) =>
        CheckpointCodec.Encode(left).AsSpan().SequenceEqual(CheckpointCodec.Encode(right));

    internal static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
