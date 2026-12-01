using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.FixtureTurns;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Checkpoints;
using Raqia.Runtime.Contracts.Commands;

internal static partial class Program
{
    private static void CheckPlayCases(FixtureSessionApplication app, Checkpoint setup, DuelPosition initial)
    {
        var cards = Cards(initial, First);
        var target = cards[0];
        var play = new FixtureAction.Play(target.Id);

        DuelPosition Prepare(int offerings, int presence, FixtureWindow window)
        {
            var position = AtTurn(initial, 3, First, window);
            return position.WithSeat(position.For(First) with
            {
                Offerings = offerings,
                StandardAssaultsRemaining = window == FixtureWindow.Combat ? 2 : 0,
                Hand = [target],
                Deck = [.. cards.Skip(presence + 1)],
                Battlefield = [.. cards.Skip(1).Take(presence).Select(card => new DuelBeing(card, 1, 0, true))],
            });
        }

        using var affordable = RestorePosition(app, setup, Prepare(2, 4, FixtureWindow.Main2));
        var actor = affordable.BindActor(First);
        Require(actor.Refresh().Decision!.Candidates.SequenceEqual([new(play, new(1, 0, 0)), new(new FixtureAction.Advance(), default)]),
            "An affordable Play in Main2 must preview one Offering at four Presence.");
        Commit(affordable, actor, play);
        var after = RequireWindow(actor, FixtureWindow.Main2, 3);
        var side = after.Seats[0];
        Require(after.Hand.IsEmpty && side.Resources is { Offerings: 1, Presence: 5, Memory: 0 } &&
            side.Battlefield.Last() is { IsReady: false } played && played.Card.Id == target.Id,
            "The affordable Play must move exactly the selected card and leave one Offering and five Presence.");

        CheckRefusal(0, 4, FixtureWindow.Main2, FixtureRejection.CostUnavailable);
        CheckRefusal(2, 5, FixtureWindow.Main2, FixtureRejection.CostUnavailable);
        CheckRefusal(2, 4, FixtureWindow.Combat, FixtureRejection.IllegalChoice);
        Console.WriteLine("Main2 Play used one Offering and one Presence (2→1, 4→5). No Offering, full Presence and Combat each rejected the same card.");

        void CheckRefusal(int offerings, int presence, FixtureWindow window, FixtureRejection reason)
        {
            using var host = RestorePosition(app, setup, Prepare(offerings, presence, window));
            var player = host.BindActor(First);
            Require(player.Refresh().Decision!.Candidates.All(candidate => candidate.Action != play),
                "An unavailable Play must not appear as a candidate.");
            Reject(host, player, play, reason);
            var unchanged = player.Refresh();
            Require(unchanged.Hand.Single().Id == target.Id && unchanged.Seats[0].Resources.Offerings == offerings &&
                unchanged.Seats[0].Resources.Presence == presence, "A refused Play must preserve hand, Offerings and Presence.");
        }
    }

    private static void CheckEmptyRetain(FixtureSessionApplication app, Checkpoint setup, DuelPosition initial)
    {
        var position = AtTurn(initial, 1, First, FixtureWindow.Main2);
        var first = position.For(First);
        var second = position.For(Second);
        position = position.WithSeat(first with { Hand = [], Discard = first.Hand })
            .WithSeat(second with { Hand = [], Deck = [], Forgotten = [.. Cards(initial, Second)] });
        using var host = RestorePosition(app, setup, position);
        var actor = host.BindActor(First);
        Commit(host, actor, new FixtureAction.Advance());
        var view = RequireWindow(actor, FixtureWindow.Retain, 1);
        Require(view.Hand.IsEmpty && view.Decision!.Candidates.SequenceEqual([new(new FixtureAction.RetainNone(), default)]),
            "An empty hand must publish a Retain decision with only retain none.");
        Reject(host, actor, new FixtureAction.Advance(), FixtureRejection.IllegalChoice);
        Reject(host, actor, new FixtureAction.RetainOne(first.Hand[0].Id), FixtureRejection.IllegalChoice);
        Commit(host, actor, new FixtureAction.RetainNone());
        var next = RequireWindow(host.BindActor(Second), FixtureWindow.Main1, 2);
        Require(next.Hand.IsEmpty && next.Seats[1].DeckCount == 0 &&
            host.ReadPosition().For(Second).Forgotten.SequenceEqual(position.For(Second).Forgotten),
            "Draw must stop short when Deck and Discard are exhausted and leave Forgotten untouched.");
        Console.WriteLine("Empty Retain offered only none and rejected Advance and a non-hand card. Draw stopped at zero with no supply.");
    }

    private static void CheckMultiRetain(FixtureSessionHost host, IFixtureActor actor, FixtureDecisionToken token)
    {
        var raw = host.BindRawCommands(actor.Seat);
        var hand = actor.Refresh().Hand;
        var bytes = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new
        {
            token = token.Value,
            card = new[] { hand[0].Id.Value, hand[1].Id.Value },
        });
        var command = new CommandRequest(new("select-two"), FixtureTurnActions.RetainId, FixtureTurnActions.PayloadVersion,
            CanonicalPayload.CopyOf(bytes), default, default);
        var before = host.Capture();
        Require(raw.Submit(command).Status == CommandStatus.Queued && host.Step(1) == FixtureStepResult.AwaitingInput &&
            actor.Poll(new(command.Id.Value)) == new FixtureCommandFeedback.Rejected(new(command.Id.Value), FixtureRejection.InvalidSubmission) &&
            SameWorld(before, host.Capture()), "Selecting two cards must reject without End cleanup.");
    }

    private static void CheckReshuffle(FixtureSessionApplication app, Checkpoint setup, DuelPosition initial)
    {
        var cards = Cards(initial, Second);
        var position = AtTurn(initial, 4, Second, FixtureWindow.Main2);
        var enemy = position.For(First);
        position = position.WithSeat(enemy with
        {
            Hand = enemy.Hand.RemoveAt(0),
            Battlefield = [new(enemy.Hand[0], 1, 1, false)],
        });
        var own = position.For(Second);
        position = position.WithSeat(own with
        {
            Hand = [cards[0], cards[1]],
            Battlefield = [new(cards[3], 2, 1, false)],
            Deck = [],
            Discard = [cards[2], .. cards.Skip(5)],
            Forgotten = [cards[4]],
            Shrines = own.Shrines.SetItem(0, own.Shrines[0] with { Damage = 4 }),
        });
        using var host = RestorePosition(app, setup, position);
        var owner = host.BindActor(Second);
        Commit(host, owner, new FixtureAction.Advance());
        var retain = RequireWindow(owner, FixtureWindow.Retain, 4);
        Require(retain.Decision!.Candidates.SequenceEqual(
            [
                new(new FixtureAction.RetainOne(cards[0].Id), default),
                new(new FixtureAction.RetainOne(cards[1].Id), default),
                new(new FixtureAction.RetainNone(), default),
            ]) && retain.Seats.All(seat => seat.Battlefield.Single().Damage == 1),
            "The two-card Retain must precede any damage cleanup.");
        CheckMultiRetain(host, owner, retain.Decision!.Token);
        Reject(host, owner, new FixtureAction.RetainOne(enemy.Hand[0].Id), FixtureRejection.IllegalChoice);

        var checkpoint = host.Capture();
        var encoded = checkpoint.Owners.Single().Data;
        var decoded = new DuelOwner(app.Setup).Decode(encoded);
        Require(DuelPositionCodec.Encode(decoded).Equals(encoded) &&
            decoded is { Window: FixtureWindow.Retain, ActiveSeat: Second } && decoded.Decision?.Token == retain.Decision.Token,
            "The live Retain owner must round-trip with its actor and token.");
        using var restored = app.Restore(checkpoint);
        var resumingActor = restored.BindActor(Second);
        Require(resumingActor.Refresh().Decision?.Token == retain.Decision.Token &&
            CheckpointEqual(checkpoint, restored.Capture()), "A genuine Retain checkpoint must restore exactly.");

        var answer = new FixtureAction.RetainOne(cards[0].Id);
        Commit(host, owner, answer);
        Commit(restored, resumingActor, answer);
        var live = host.Capture();
        Require(CheckpointEqual(live, restored.Capture()) && !live.RandomStreams.SequenceEqual(checkpoint.RandomStreams),
            "The same restored seed and Retain must reproduce ordered reshuffle and consume the runtime stream.");
        var after = host.ReadPosition();
        var drawn = after.For(Second);
        RequireWindow(owner, FixtureWindow.Main1, 5);
        var recycled = position.For(Second).Discard.Append(cards[1]).Select(card => card.Id).ToHashSet();
        Require(drawn.Hand.Length == 5 && drawn.Hand[0] == cards[0] && drawn.Deck.Length == recycled.Count - 4 &&
            drawn.Hand.Skip(1).Concat(drawn.Deck).Select(card => card.Id).ToHashSet().SetEquals(recycled) &&
            drawn.Discard.IsEmpty && drawn.Forgotten.SequenceEqual([cards[4]]) && drawn.Offerings == 3 &&
            drawn.Battlefield.Single() is { IsReady: true, Damage: 0 } &&
            after.For(First).Battlefield.Single() is { IsReady: false, Damage: 0 } &&
            drawn.Shrines[0].Damage == 4,
            "Reshuffle must draw four distinct cards, preserve the retained and Forgotten cards, and apply Ready and End correctly.");
        var publicView = host.BindActor(First).Refresh();
        Require(publicView.Decision is null && publicView.PublicFeedback.IsEmpty &&
            publicView.Seats[1].HandCount == 5 && publicView.Seats[1].DeckCount == drawn.Deck.Length,
            "The other actor must see counts without private draw or retained card identity.");
        Console.WriteLine("Retain round-tripped and resumed on Seat2. Seeded reshuffle repeated in order, kept one and drew four, cleared Being damage and preserved 4 Shrine damage.");
        Console.WriteLine($"Reshuffled Hand order: {string.Join(", ", drawn.Hand.Select(card => card.Id.Value))}.");
        Console.WriteLine("A two-card payload and a foreign Retain choice were rejected before cleanup.");
    }

    private static void CheckPrivateDraws(FixtureSessionApplication app, Checkpoint setup, DuelPosition initial)
    {
        var cards = Cards(initial, Second);
        var position = AtTurn(initial, 4, Second, FixtureWindow.Main2);
        var own = position.For(Second) with
        {
            Hand = [cards[0]],
            Deck = [.. cards.Skip(1).Take(5)],
            Discard = [.. cards.Skip(6)],
        };
        var alternate = own with { Deck = own.Deck.SetItem(3, cards[5]).SetItem(4, cards[4]) };
        using var left = RestorePosition(app, setup, position.WithSeat(own));
        using var right = RestorePosition(app, setup, position.WithSeat(alternate));
        var playerLeft = left.BindActor(Second);
        var playerRight = right.BindActor(Second);
        Commit(left, playerLeft, new FixtureAction.Advance());
        Commit(right, playerRight, new FixtureAction.Advance());
        Commit(left, playerLeft, new FixtureAction.RetainOne(cards[0].Id));
        Commit(right, playerRight, new FixtureAction.RetainOne(cards[0].Id));

        var leftOwner = left.ReadPosition();
        var rightOwner = right.ReadPosition();
        var leftPrivate = leftOwner.For(Second);
        var rightPrivate = rightOwner.For(Second);
        var leftWatcher = left.BindActor(First).Refresh();
        var rightWatcher = right.BindActor(First).Refresh();
        Require(leftPrivate.Hand.SequenceEqual(cards.Take(5)) &&
            rightPrivate.Hand.SequenceEqual(cards.Take(4).Append(cards[5])) &&
            leftPrivate.Deck.Single() == cards[5] && rightPrivate.Deck.Single() == cards[4] &&
            cards[4].Definition != cards[5].Definition &&
            DuelPositionCodec.Encode(leftOwner).Equals(DuelPositionCodec.Encode(rightOwner.WithSeat(rightPrivate with
            {
                Deck = leftPrivate.Deck,
                Hand = leftPrivate.Hand,
            }))),
            "Actual draws must differ only in private Hand and Deck values before reveal.");
        Require(leftWatcher.Decision is null && rightWatcher.Decision is null &&
            leftWatcher.Revision == rightWatcher.Revision && leftWatcher.Hand.SequenceEqual(rightWatcher.Hand) &&
            leftWatcher.PublicFeedback.SequenceEqual(rightWatcher.PublicFeedback) &&
            leftWatcher.Seats[1].HandCount == 5 && rightWatcher.Seats[1].HandCount == 5 &&
            leftWatcher.Seats[1].DeckCount == 1 && rightWatcher.Seats[1].DeckCount == 1 &&
            leftWatcher.Seats[1].Discard.SequenceEqual(rightWatcher.Seats[1].Discard),
            "Equal counts and public zones must preserve the other actor's observation.");

        Commit(left, playerLeft, new FixtureAction.Play(cards[4].Id));
        Commit(right, playerRight, new FixtureAction.Play(cards[5].Id));
        Require(left.BindActor(First).Refresh().Seats[1].Battlefield.Single().Card.Id == cards[4].Id &&
            right.BindActor(First).Refresh().Seats[1].Battlefield.Single().Card.Id == cards[5].Id,
            "A later Play must reveal the differing draw in each world.");
        Console.WriteLine($"Private draws differed at equal public counts (5 Hand, 1 Deck). Play revealed {cards[4].Id.Value} and {cards[5].Id.Value}.");
    }

    private static void CheckResourceCap(FixtureSessionApplication app, Checkpoint setup, DuelPosition initial)
    {
        var position = AtTurn(initial, 16, First, FixtureWindow.Main2);
        using var host = RestorePosition(app, setup, position.WithSeat(position.For(First) with { Offerings = 2 }));
        var actor = host.BindActor(First);
        Commit(host, actor, new FixtureAction.Advance());
        Commit(host, actor, new FixtureAction.RetainNone());
        var refreshed = RequireWindow(actor, FixtureWindow.Main1, 17).Seats[0].Resources;
        Require(refreshed is { Offerings: 8, MaximumOfferings: 8 } && host.ReadPosition().For(First).PersonalTurn == 9,
            "Personal turn nine must replace the prior balance and cap both Offering values at eight.");
        Console.WriteLine("Personal turn 9 replaced two unspent Offerings with the cap of eight.");
    }

    private static void CheckTerminal(FixtureSessionApplication app, Checkpoint setup, DuelPosition initial)
    {
        var loser = initial.For(Second);
        var position = initial.WithSeat(loser with
        {
            Shrines = [.. loser.Shrines.Select(shrine => shrine with { Damage = 10 })],
        }) with
        {
            Window = FixtureWindow.Terminal,
            Decision = null,
            Result = new(First, Second),
        };
        using var host = RestorePosition(app, setup, position);
        var actor = host.BindActor(First);
        var before = host.Capture();
        var request = new FixtureSubmission(new("after-win"), new("d-1"), new FixtureAction.Advance());
        Require(actor.Refresh() is { Decision: null, RequiredActor: null, Result.Winner: First } &&
            actor.Submit(request) == new FixtureCommandFeedback.Rejected(request.Key, FixtureRejection.IllegalChoice) &&
            actor.Poll(request.Key) is null && host.Step(1) == FixtureStepResult.DuelComplete &&
            CheckpointEqual(before, host.Capture()), "A terminal host must refuse new input and preserve the complete checkpoint.");
        Console.WriteLine("A prepared three-Shrine finish refused new gameplay and preserved its result, state and completed step.");
    }

    private static DuelCard[] Cards(DuelPosition initial, FixtureSeat seat) =>
        [.. initial.For(seat).Hand, .. initial.For(seat).Deck];

    private static DuelPosition AtTurn(DuelPosition initial, int turn, FixtureSeat active, FixtureWindow window)
    {
        var firstTurns = turn switch
        {
            1 => 1,
            3 or 4 => 2,
            16 => 8,
            _ => throw new ArgumentOutOfRangeException(nameof(turn)),
        };
        var secondTurns = turn - firstTurns;
        return initial.WithSeat(initial.For(First) with
        {
            PersonalTurn = firstTurns,
            MaximumOfferings = firstTurns,
        }).WithSeat(initial.For(Second) with
        {
            PersonalTurn = secondTurns,
            MaximumOfferings = secondTurns,
        }) with
        {
            Turn = turn,
            ActiveSeat = active,
            Window = window,
            Decision = new(active, 1),
        };
    }

    private static FixtureSessionHost RestorePosition(FixtureSessionApplication app, Checkpoint source, DuelPosition position)
    {
        var section = source.Owners.Single() with { Data = DuelPositionCodec.Encode(position) };
        return app.Restore(source with { Owners = [section] });
    }
}
