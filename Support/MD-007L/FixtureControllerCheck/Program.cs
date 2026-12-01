using MythicDuel.App.FixtureControllers;
using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureContracts;
using Raqia.Runtime.Checkpoints;

const string package = "content/fixture";
const FixtureSeat human = FixtureSeat.Seat1;
const FixtureSeat bot = FixtureSeat.Seat2;
using var application = new FixtureSessionApplication(package);
using var host = application.Create(new(package, 123));
var live = new FixtureLiveSession(host);
var opening = Observe(human, 1, FixtureWindow.Main1);
var start = CheckpointCodec.Encode(host.Capture());
Require(live.Advance(64) is null && live.SubmitRanked(bot) is null && live.Advance(64) is null,
    "Without human input, the binding must leave the decision pending.");
Require(start.AsSpan().SequenceEqual(CheckpointCodec.Encode(host.Capture())), "Idle calls changed the session.");
Console.WriteLine($"Idle opening unchanged at {opening.Decision!.Token.Value}, no command or step.");

var raider = new FixtureInstanceId("S1-C0001");
var smith = new FixtureInstanceId("S1-C0004");
var botRaider = new FixtureInstanceId("S2-C0001");
var botSmith = new FixtureInstanceId("S2-C0004");
var firstKey = new FixtureCommandKey("command-1");
Require(live.Poll(human, firstKey) is null && live.Poll(bot, firstKey) is null, "The first local key was already used.");
var play = new FixtureAction.Play(raider);
var first = Queue(opening, play, ranked: false);
Require(first.Submission.Key == firstKey && live.Poll(bot, firstKey) is null,
    "The human command must be absent from the bot's receipts.");
Require(live.SubmitChoice(human, opening.Decision.Token, play) is null && live.SubmitRanked(human) is null &&
    live.Poll(human, new("command-2")) is null, "An outstanding command allowed a duplicate submit.");

using (var restored = application.Restore(host.Capture()))
{
    var resumed = new FixtureLiveSession(restored);
    Require(resumed.HasPendingCommand && resumed.Poll(human, firstKey) == first.Feedback &&
        resumed.SubmitChoice(human, opening.Decision.Token, play) is null,
        "The binding replayed the restored pending choice.");
    Finish(resumed, first);
    Require(restored.NextCommandKey(human) == new FixtureCommandKey("command-2"), "Restore lost the next local key.");
    Console.WriteLine("Restored queued opening committed with its original key; next key command-2.");
}

Finish(live, first);
var afterPlay = Observe(human, 1, FixtureWindow.Main1);
Require(afterPlay.Hand.All(card => card.Id != raider) &&
    Side(afterPlay, human).Battlefield.Single().Card.Id == raider &&
    Side(afterPlay, human).Resources.Offerings == 0,
    "The submitted human play did not enter the Battlefield and pay its cost.");

var stale = live.SubmitChoice(human, opening.Decision.Token, new FixtureAction.Advance());
Require(stale?.Feedback is FixtureCommandFeedback.Queued && stale.Submission.Token == opening.Decision.Token,
    "Delayed input must keep the original token during admission.");
var refused = live.Advance(64);
Require(refused?.Feedback == new FixtureCommandFeedback.Rejected(stale!.Submission.Key, FixtureRejection.StaleDecision) &&
    !live.HasPendingCommand && Observe(human, 1, FixtureWindow.Main1).Decision!.Token == afterPlay.Decision!.Token,
    "Stale input must reject safely and leave the new decision pending.");
Console.WriteLine($"Delayed {opening.Decision.Token.Value} rejected as stale with {refused!.Feedback.Key.Value}.");

FinishWindow(human, 1, FixtureWindow.Main1);
FinishWindow(human, 1, FixtureWindow.Combat);
FinishWindow(human, 1, FixtureWindow.Main2);
Commit(human, 1, FixtureWindow.Retain, new FixtureAction.RetainOne(smith));
var retained = live.Refresh(human);
Require(retained.Hand.Select(card => card.Id).SequenceEqual([smith]) &&
    Side(retained, human).Discard.Select(card => card.Id).SequenceEqual(afterPlay.Hand.Where(card => card.Id != smith).Select(card => card.Id)),
    "Human Retain did not keep exactly the submitted card.");

var botFirst = Commit(bot, 2, FixtureWindow.Main1, new FixtureAction.Play(botRaider));
Require(botFirst.Submission.Key == firstKey && live.Poll(human, firstKey) == new FixtureCommandFeedback.Committed(firstKey),
    "The ranked actor did not begin its own command history.");
FinishWindow(bot, 2, FixtureWindow.Main1);
FinishWindow(bot, 2, FixtureWindow.Combat);
FinishWindow(bot, 2, FixtureWindow.Main2);
Commit(bot, 2, FixtureWindow.Retain, new FixtureAction.RetainOne(botSmith));
Require(live.Refresh(bot).Hand.Select(card => card.Id).SequenceEqual([botSmith]), "Ranked Retain did not keep Smith.");

FinishWindow(human, 3, FixtureWindow.Main1);
Commit(human, 3, FixtureWindow.Combat,
    new FixtureAction.DeclareAttack(raider, new FixtureAttackTarget.Shrine(new("S2-1"))));
Require(Side(Observe(human, 3, FixtureWindow.Combat), bot).Shrines[0].Damage == 3,
    "The Shrine attack should resolve immediately against an exhausted Battlefield.");
FinishWindow(human, 3, FixtureWindow.Combat);
FinishWindow(human, 3, FixtureWindow.Main2);
Commit(human, 3, FixtureWindow.Retain, new FixtureAction.RetainNone());

Commit(bot, 4, FixtureWindow.Main1, new FixtureAction.Play(new("S2-C0007")));
Commit(bot, 4, FixtureWindow.Main1, new FixtureAction.Play(new("S2-C0008")));
FinishWindow(bot, 4, FixtureWindow.Main1);
Commit(bot, 4, FixtureWindow.Combat,
    new FixtureAction.DeclareAttack(botRaider, new FixtureAttackTarget.Shrine(new("S1-1"))));
var afterAttack = Observe(bot, 4, FixtureWindow.Combat);
Require(Side(afterAttack, human).Shrines[0].Damage == 3 && afterAttack.PendingAttack is null &&
    afterAttack.PublicFeedback.Contains("S1-1 took 3 damage."), "The ranked attack did not damage the chosen Shrine.");
Console.WriteLine($"Resumed {afterAttack.RequiredActor} Combat at {afterAttack.Decision!.Token.Value}; S1-1 took 3 damage.");
Console.WriteLine($"Live fixture controllers passed. Composition {application.Identity.AuthoritativeHash}.");

FixtureView Observe(FixtureSeat seat, int turn, FixtureWindow window)
{
    var view = live.Refresh(seat);
    Require(view.RequiredActor == seat && view.Turn == turn && view.Window == window && view.Decision is not null,
        $"Expected turn {turn} {window} for {seat}, observed turn {view.Turn} {view.Window} for {view.RequiredActor}.");
    return view;
}

FixtureCommandAttempt Commit(FixtureSeat seat, int turn, FixtureWindow window, FixtureAction action)
{
    var attempt = Queue(Observe(seat, turn, window), action, ranked: seat == bot);
    Finish(live, attempt);
    return attempt;
}

void FinishWindow(FixtureSeat seat, int turn, FixtureWindow window) =>
    Commit(seat, turn, window, new FixtureAction.Advance());

FixtureCommandAttempt Queue(FixtureView view, FixtureAction expected, bool ranked)
{
    var decision = view.Decision!;
    Require(decision.Candidates.Any(candidate => candidate.Action == expected), $"Missing expected offer {expected}.");
    var key = host.NextCommandKey(view.Viewer);
    Require(live.Poll(view.Viewer, key) is null, "A fresh key already had feedback.");
    var attempt = ranked
        ? live.SubmitRanked(view.Viewer)
        : live.SubmitChoice(view.Viewer, decision.Token, expected);
    Require(attempt?.Submission == new FixtureSubmission(key, decision.Token, expected) && attempt.Seat == view.Viewer &&
        attempt.Feedback == new FixtureCommandFeedback.Queued(key) && live.Poll(view.Viewer, key) == attempt.Feedback &&
        live.Refresh(view.Viewer).Decision?.Token == decision.Token && live.HasPendingCommand,
        $"Expected queued {expected} for {view.Viewer} at {decision.Token.Value}, observed {attempt}.");
    Console.WriteLine($"{view.Turn} {view.Window} {view.Viewer} {decision.Token.Value} {key.Value} {expected} Queued.");
    return attempt!;
}

static void Finish(FixtureLiveSession session, FixtureCommandAttempt attempt)
{
    var key = attempt.Submission.Key;
    var expected = new FixtureCommandFeedback.Committed(key);
    var step = session.Advance(64);
    Require(step == new FixtureCommandStep(attempt.Seat, FixtureStepResult.AwaitingInput, expected) &&
        session.Poll(attempt.Seat, key) == expected && !session.HasPendingCommand,
        $"Expected {key.Value} to commit and release the pending input.");
    Console.WriteLine($"{attempt.Seat} {key.Value} Committed.");
}

static FixtureSeatView Side(FixtureView view, FixtureSeat seat) => view.Seats.Single(side => side.Seat == seat);

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
