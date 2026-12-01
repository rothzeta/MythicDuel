using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.FixtureTurns;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Checkpoints;
using Raqia.Runtime.Contracts.Checkpoints;

internal static partial class Program
{
    private const string Package = "content/fixture";
    private const FixtureSeat First = FixtureSeat.Seat1;
    private const FixtureSeat Second = FixtureSeat.Seat2;

    private static void Main()
    {
        using var application = new FixtureSessionApplication(Package);
        using var source = application.Create(new(Package, 123));
        var initial = source.ReadPosition();
        var setup = source.Capture();
        Console.WriteLine($"Fixture composition {application.Identity.AuthoritativeHash}.");
        CheckCadence(source);
        CheckPlayCases(application, setup, initial);
        CheckEmptyRetain(application, setup, initial);
        CheckReshuffle(application, setup, initial);
        CheckResourceCap(application, setup, initial);
        CheckPrivateDraws(application, setup, initial);
        CheckTerminal(application, setup, initial);
        Console.WriteLine("Live fixture turn checks passed.");
    }

    private static void CheckCadence(FixtureSessionHost host)
    {
        var expected = new[] { First, Second, First, Second, Second, First, Second, First };
        var personal = new int[2];
        var firstStart = host.BindActor(First).Refresh();
        var secondStart = host.BindActor(Second).Refresh();
        Require(firstStart.Hand.Length == 5 && secondStart.Hand.Length == 5 &&
            firstStart.Seats.All(seat => seat.HandCount == 5 && seat.DeckCount == 7 &&
                seat.Deck.Deck.Value == "fixture-mirror" && seat.Deck.Composition.Length == 4 &&
                seat.Shrines.Length == 3 && seat.Shrines.All(shrine => shrine.RemainingVitality == 10)),
            "Both seats must open with five cards, seven in Deck and three unbroken Shrines.");

        for (var turn = 1; turn <= expected.Length; turn++)
        {
            var seat = expected[turn - 1];
            var actor = host.BindActor(seat);
            var opponent = host.BindActor(DuelPosition.Opponent(seat));
            var view = RequireWindow(actor, FixtureWindow.Main1, turn);
            var own = view.Seats[(int)seat - 1];
            var offerings = ++personal[(int)seat - 1];
            Require(own.Resources.Offerings == offerings && own.Resources.MaximumOfferings == offerings &&
                own.Resources.StandardAssaultsRemaining == 0 && own.HandCount == 5,
                "Resource must replace the balance and Draw must top up the active seat.");
            Require(opponent.Refresh().Decision is null && opponent.Refresh().RequiredActor == seat,
                "The other seat must see the required actor and keep its own hand.");
            if (turn == 2)
                Require(!view.Seats[0].Battlefield.Single().IsReady, "Seat2 Ready must leave Seat1's exhausted Being alone.");
            if (turn == 3)
                Require(view.Seats[0].Battlefield.Single().IsReady && !view.Seats[1].Battlefield.Single().IsReady,
                    "Seat1 Ready must ready only Seat1's Being.");

            if (turn is 1 or 2)
            {
                var play = new FixtureAction.Play(new($"S{(int)seat}-C0001"));
                Require(view.Decision!.Candidates.Contains(new(play, new(1, 0, 0))), "Expected the affordable fixture Raider.");
                Commit(host, actor, play);
                var afterPlay = RequireWindow(actor, FixtureWindow.Main1, turn);
                Require(afterPlay.Seats[(int)seat - 1].Battlefield.Single() is { IsReady: false } &&
                    afterPlay.Hand.Length == 4 && afterPlay.Seats[(int)seat - 1].Resources.Offerings == 0,
                    "A new Being must enter exhausted in Main1 and spend the Offering once.");
            }

            if (turn == 1)
                CheckOneBoundaryBudget(host, actor);
            else
                Commit(host, actor, new FixtureAction.Advance());
            var combat = RequireWindow(actor, FixtureWindow.Combat, turn);
            var finish = new FixtureCandidate(new FixtureAction.Advance(), default);
            FixtureCandidate[] combatChoices = [finish];
            if (turn >= 3)
            {
                var attacker = new FixtureInstanceId($"S{(int)seat}-C0001");
                var enemy = $"S{(int)opponent.Seat}";
                combatChoices =
                [
                    new(new FixtureAction.DeclareAttack(attacker, new FixtureAttackTarget.Being(new($"{enemy}-C0001"))), new(0, 0, 1)),
                    .. Enumerable.Range(1, 3).Select(index => new FixtureCandidate(
                        new FixtureAction.DeclareAttack(attacker, new FixtureAttackTarget.Shrine(new($"{enemy}-{index}"))), new(0, 0, 1))),
                    finish,
                ];
            }
            Require(combat.Seats[(int)seat - 1].Resources.StandardAssaultsRemaining == 2 &&
                combat.Decision!.Candidates.SequenceEqual(combatChoices),
                "Combat must open with two Standard Assaults, ready attacker choices and finish last.");
            Commit(host, actor, new FixtureAction.Advance());
            RequireWindow(actor, FixtureWindow.Main2, turn);
            var otherFeedback = opponent.Refresh().OwnFeedback;
            Commit(host, actor, new FixtureAction.Advance());
            var retain = RequireWindow(actor, FixtureWindow.Retain, turn);
            Require(retain.Decision!.Candidates.Select(choice => choice.Action).SequenceEqual(
                retain.Hand.OrderBy(card => card.Id.Value, StringComparer.Ordinal)
                    .Select(card => (FixtureAction)new FixtureAction.RetainOne(card.Id)).Append(new FixtureAction.RetainNone())) &&
                retain.Decision.Candidates.All(choice => choice.Cost == default),
                "Retain must offer every own hand card in ID order and then none, all free.");
            Require(opponent.Refresh().Decision is null && opponent.Refresh().Window == FixtureWindow.Retain &&
                opponent.Refresh().OwnFeedback.SequenceEqual(otherFeedback),
                "The other seat must see Retain and keep exactly its own prior receipts.");

            if (turn == 1)
                CheckIdle(host, actor, retain);
            var chosen = turn == 1 ? retain.Hand[0].Id : (FixtureInstanceId?)null;
            FixtureAction answer = chosen is { } kept ? new FixtureAction.RetainOne(kept) : new FixtureAction.RetainNone();
            var reply = Commit(host, actor, answer);
            if (turn == 1)
            {
                var after = actor.Refresh();
                Require(after.Hand.Select(card => card.Id).SequenceEqual([chosen!.Value]) &&
                    after.Seats[0].Discard.Select(card => card.Id).SequenceEqual(retain.Hand.Skip(1).Select(card => card.Id)),
                    "Retain one must preserve the chosen instance and discard the others in hand order.");
                Require(actor.Submit(reply) == new FixtureCommandFeedback.Committed(reply.Key) &&
                    opponent.Poll(reply.Key) is null && opponent.Refresh().PublicFeedback.SequenceEqual(retain.PublicFeedback),
                    "Retry and public feedback must preserve Retain privacy.");
                Reject(host, actor, new FixtureAction.RetainNone(), FixtureRejection.WrongActor, reply.Token);
            }
            if (turn == 2)
                Require(actor.Refresh().Hand.IsEmpty && actor.Refresh().Seats[1].Discard.Length == retain.Hand.Length,
                    "Retain none must discard the whole hand before the other seat's Draw.");
            if (turn == 4)
            {
                var repeated = RequireWindow(actor, FixtureWindow.Main1, 5);
                Require(repeated.Seats[1].Resources.Offerings == 3 && repeated.Hand.Length == 5 &&
                    !repeated.Decision!.Token.Equals(retain.Decision.Token),
                    "Consecutive Seat2 turns must run distinct Ready, Resource and Draw work.");
                Reject(host, actor, new FixtureAction.RetainNone(), FixtureRejection.StaleDecision, reply.Token);
            }
        }

        var turns = host.Capture().UndeliveredFacts.Where(fact => fact.Kind == FixtureTurnActions.TurnStartedSchema)
            .Select(FixtureTurnActions.DecodeTurnStarted).ToArray();
        Require(turns.Select(fact => fact.Turn).SequenceEqual(Enumerable.Range(2, 8)) &&
            turns.Select(fact => fact.Seat).SequenceEqual(expected.Skip(1).Append(First)) &&
            turns.All(fact => fact.HandCount == 5),
            "Each Retain must publish exactly one start for the scheduled turn.");
        Console.WriteLine("Turns 1–8: Seat1, Seat2, Seat1, Seat2, Seat2, Seat1, Seat2, Seat1. Turn 5 gave Seat2 three Offerings and five cards.");
        Console.WriteLine("Live Retain kept S1-C0002 and discarded three; Retain none discarded Seat2's hand. Old, foreign and idle inputs left the turn intact.");
    }

    private static void CheckOneBoundaryBudget(FixtureSessionHost host, IFixtureActor actor)
    {
        var advance = Queue(host, actor, new FixtureAction.Advance());
        var guessed = new FixtureSubmission(new("guessed-token"), new("d-3"), new FixtureAction.Advance());
        Require(actor.Submit(guessed) == new FixtureCommandFeedback.Queued(guessed.Key),
            "The guessed token should be checked during resolution.");
        var before = host.Capture();
        try
        {
            host.Step(0);
            throw new InvalidOperationException("Zero budget must fail before runtime work.");
        }
        catch (ArgumentOutOfRangeException)
        {
            Require(CheckpointEqual(before, host.Capture()), "Zero budget must preserve the queued commands and stable view.");
        }

        Require(host.Step(128) == FixtureStepResult.AwaitingInput &&
            actor.Poll(advance.Key) == new FixtureCommandFeedback.Committed(advance.Key) &&
            actor.Poll(guessed.Key) == new FixtureCommandFeedback.Rejected(guessed.Key, FixtureRejection.StaleDecision) &&
            host.Capture().Execution.Step.Value == before.Execution.Step.Value + 1 &&
            actor.Refresh().Window == FixtureWindow.Combat && actor.Refresh().Result is null,
            "A step must stop at the first published decision, even with surplus budget and a guessed next token.");
        Console.WriteLine("Budget 0 left the queued batch untouched. Budget 128 used one step, stopped at Combat and rejected a guessed next token.");
    }

    private static void CheckIdle(FixtureSessionHost host, IFixtureActor actor, FixtureView view)
    {
        var before = host.Capture();
        Require(host.Step(1) == FixtureStepResult.AwaitingInput && SameWorld(before, host.Capture()) &&
            actor.Refresh().Decision?.Token == view.Decision?.Token && actor.Refresh().Revision == view.Revision,
            "An idle step must preserve the turn, local revision, RNG, facts and resources.");
    }

    private static FixtureView RequireWindow(IFixtureActor actor, FixtureWindow window, int turn)
    {
        var view = actor.Refresh();
        Require(view.Window == window && view.Turn == turn && view.ActiveSeat == actor.Seat &&
            view.RequiredActor == actor.Seat && view.Decision is not null,
            $"Expected {actor.Seat} to own {window} on turn {turn}.");
        return view;
    }

    private static FixtureSubmission Queue(FixtureSessionHost host, IFixtureActor actor, FixtureAction action, FixtureDecisionToken? token = null)
    {
        var key = host.NextCommandKey(actor.Seat);
        var input = new FixtureSubmission(key, token ?? actor.Refresh().Decision!.Token, action);
        Require(actor.Poll(key) is null && actor.Submit(input) == new FixtureCommandFeedback.Queued(key) &&
            actor.Poll(key) == new FixtureCommandFeedback.Queued(key), $"{action} must queue once before execution.");
        return input;
    }

    private static FixtureSubmission Commit(FixtureSessionHost host, IFixtureActor actor, FixtureAction action)
    {
        var input = Queue(host, actor, action);
        Require(host.Step(1) == FixtureStepResult.AwaitingInput &&
            actor.Poll(input.Key) == new FixtureCommandFeedback.Committed(input.Key), $"{action} must commit.");
        return input;
    }

    private static void Reject(FixtureSessionHost host, IFixtureActor actor, FixtureAction action,
        FixtureRejection rejection, FixtureDecisionToken? token = null)
    {
        var before = host.Capture();
        var input = Queue(host, actor, action, token);
        Require(host.Step(1) == FixtureStepResult.AwaitingInput &&
            actor.Poll(input.Key) == new FixtureCommandFeedback.Rejected(input.Key, rejection) &&
            SameWorld(before, host.Capture()), $"{action} must reject with {rejection} and preserve the world.");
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
