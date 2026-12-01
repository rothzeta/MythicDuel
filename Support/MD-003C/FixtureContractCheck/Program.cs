using MythicDuel.App.FixtureHostContract;
using MythicDuel.Engine.FixtureContracts;

CheckFixture(FixtureExamples.Retain(), CheckRetain);
CheckFixture(FixtureExamples.PendingDefense(), CheckPendingDefense);
Console.WriteLine("Fixture contract examples passed.");

static void CheckFixture(IFixtureHostFactory factory, Action<IFixtureHost> check)
{
    var host = factory.Create(new("content/fixture", 7));
    try
    {
        check(host);
    }
    finally
    {
        host.Close();
    }
}

static void CheckRetain(IFixtureHost host)
{
    var first = Read(host.BindActor(FixtureSeat.Seat1));
    var second = Read(host.BindActor(FixtureSeat.Seat2));
    CheckDecision(first, second, FixtureWindow.Retain, FixtureSeat.Seat1);
    CheckHand(first, "H1", "H2");
    CheckHand(second, "H3");
    var decision = first.Decision ?? throw new InvalidOperationException("Missing retain decision.");
    CheckCandidates(decision,
        new FixtureAction.RetainOne(new("H1")), new FixtureAction.RetainOne(new("H2")), new FixtureAction.RetainNone());
    Console.WriteLine("Retain: Seat1 can retain H1, retain H2, or retain none. Seat2 sees its own hand and no choices.");
}

static void CheckPendingDefense(IFixtureHost host)
{
    var attacker = host.BindActor(FixtureSeat.Seat1);
    var defender = host.BindActor(FixtureSeat.Seat2);
    var first = Read(attacker);
    var second = Read(defender);
    CheckDecision(first, second, FixtureWindow.PendingDefense, FixtureSeat.Seat2);
    CheckHand(first, "H4");
    CheckHand(second, "H5");

    var attack = new FixturePendingAttack(new("X"), new("S2-1"));
    Require(first.PendingAttack == attack && second.PendingAttack == attack, "Both seats must see X target S2-1.");
    var offense = second.Seats.Single(seat => seat.Seat == FixtureSeat.Seat1);
    var defense = second.Seats.Single(seat => seat.Seat == FixtureSeat.Seat2);
    Require(offense.Resources.StandardAssaultsRemaining == 1 &&
        !offense.Battlefield.Single(being => being.Card.Id == attack.Attacker).IsReady &&
        defense.Shrines.Single(shrine => shrine.Id == attack.Shrine).Damage == 4,
        "The declared attack must show the spent slot, exhausted X and unchanged Shrine damage.");
    Require(!defense.Battlefield.Single(being => being.Card.Id == new FixtureInstanceId("C")).IsReady,
        "C must be on the public Battlefield and exhausted.");

    var decision = second.Decision ?? throw new InvalidOperationException("Missing defense decision.");
    Require(decision.Token == new FixtureDecisionToken("D"), "The defender must get the live decision token.");
    var block = new FixtureAction.Block(new("A"));
    CheckCandidates(decision, block, new FixtureAction.Block(new("B")), new FixtureAction.PassBlock());
    Require(first.OwnFeedback.SequenceEqual([new FixtureCommandFeedback.Committed(new("attack-X"))]) &&
        second.OwnFeedback.SequenceEqual(
            [new FixtureCommandFeedback.Rejected(new("old-reply"), FixtureRejection.StaleDecision)]),
        "Both seats must keep only their own prior feedback.");
    Require(defender.Poll(new("attack-X")) is null && attacker.Poll(new("old-reply")) is null &&
        defender.Poll(new("unknown")) is null, "Foreign and unknown keys must have the same observation.");

    var forge = new FixtureSubmission(new("block-C"), decision.Token, new FixtureAction.Block(new("C")));
    var rejected = new FixtureCommandFeedback.Rejected(forge.Key, FixtureRejection.IllegalChoice);
    Require(defender.Submit(forge) == rejected && defender.Poll(forge.Key) == rejected,
        "The authored ineligible reply must have a safe rejection under the same key.");

    var submission = new FixtureSubmission(new("block-A"), decision.Token, block);
    Require(defender.Submit(submission) == new FixtureCommandFeedback.Queued(submission.Key),
        "The authored eligible reply must return a queued status and its local key.");
    _ = host.Step(1);
    Require(defender.Poll(submission.Key) == new FixtureCommandFeedback.Committed(submission.Key),
        "The authored terminal feedback must retain the same local key.");
    Console.WriteLine("Pending defense: both seats see X target S2-1 and keep their own hand and feedback.");
    Console.WriteLine("Seat2 choices for D: block A, block B, pass. Seat1 has no choices.");
    Console.WriteLine("Authored feedback: block-C Rejected (IllegalChoice), block-A Queued then Committed.");
}

static FixtureView Read(IFixtureActor actor)
{
    var view = actor.Refresh();
    Require(view.Viewer == actor.Seat, "Refresh must report the bound seat.");
    return view;
}

static void CheckDecision(FixtureView first, FixtureView second, FixtureWindow window, FixtureSeat required)
{
    Require(first.ActiveSeat == FixtureSeat.Seat1 && second.ActiveSeat == FixtureSeat.Seat1 &&
        first.Window == window && second.Window == window &&
        first.RequiredActor == required && second.RequiredActor == required, "Public decision context must agree.");
    Require(first.Seats.SequenceEqual(second.Seats) && first.PublicFeedback.SequenceEqual(second.PublicFeedback),
        "The public position and feedback must agree.");
    Require((first.Decision is not null) == (required == FixtureSeat.Seat1) &&
        (second.Decision is not null) == (required == FixtureSeat.Seat2), "Only the required actor gets the decision.");
}

static void CheckHand(FixtureView view, params string[] instanceIds)
{
    Require(view.Hand.Select(card => card.Id.Value).SequenceEqual(instanceIds),
        $"Wrong visible hand for {view.Viewer}.");
    Require(view.Seats.Single(seat => seat.Seat == view.Viewer).HandCount == instanceIds.Length,
        $"Wrong public hand count for {view.Viewer}.");
}

static void CheckCandidates(FixtureDecision decision, params FixtureAction[] actions)
{
    Require(decision.Candidates.Select(candidate => candidate.Action).SequenceEqual(actions),
        $"Wrong candidates or order for {decision.Token.Value}.");
    Require(decision.Candidates.All(candidate => candidate.Cost == new FixtureCost(0, 0, 0)),
        $"Expected zero cost for every candidate in {decision.Token.Value}.");
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
