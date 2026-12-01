using System.Text;
using MythicDuel.App.FixtureControllers;
using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureCombat.Calculation;
using MythicDuel.Engine.FixtureCombat.Resolution;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.FixtureTurns;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Checkpoints;
using Raqia.Runtime.Contracts.Checkpoints;
using Raqia.Runtime.Contracts.Operations;

namespace MythicDuel.Support.MD007T;

internal sealed class FixtureWorkload(FixtureSessionApplication application, string package, string artifacts)
{
    public const int MaxSteps = 8192;
    public const string StepLimitDiagnostic = "Completed-step limit reached before a terminal result.";
    private const int MaxDecisions = 4096;
    private const int MaxTurns = 128;
    private const int MaxAutomatic = 64;

    public DuelRun Play(string name, ulong seed, int stepLimit)
    {
        var directory = Path.Combine(artifacts, name);
        Directory.CreateDirectory(directory);
        using var trace = new StreamWriter(Path.Combine(directory, "trace.jsonl")) { AutoFlush = true };
        Checkpoint? capture = null;
        DuelPosition? position = null;
        long steps = 0;
        var submitted = 0;
        var admitted = 0;
        var automatic = 0;
        var peakAutomatic = 0;
        var playable = false;
        var category = "fault";
        string? diagnostic = null;
        FixtureWin? win = null;
        string? finalBreak = null;

        try
        {
            using var host = application.Create(new(package, seed));
            var session = new FixtureLiveSession(host);
            capture = host.Capture();
            position = Decode(capture);
            var startStep = capture.Execution.Step.Value;
            WriteCheckpoint(directory, "opening.json", capture);
            Evidence.WriteLine(trace, new { Event = "opening", Seed = seed, State = Snapshot(capture, position) });
            VerifyOpening(position);
            Evidence.Require(session.Refresh(FixtureSeat.Seat1).Seats.All(seat =>
                seat.Resources is { Memory: 0, Presence: 0, MaximumPresence: 5 } &&
                seat.Shrines.All(shrine => shrine.Vitality == 10 && !shrine.IsBroken)),
                "The opening projection does not match the frozen Memory, Presence and Shrine values.");

            while (true)
            {
                var view = session.Refresh(FixtureSeat.Seat1);
                Evidence.Require(view.Turn == position.Turn && view.Window == position.Window &&
                    view.Result == position.Result && view.RequiredActor == position.Decision?.Actor,
                    "The stable actor view and the canonical position disagree.");

                if (view.Window == FixtureWindow.Terminal)
                {
                    (win, finalBreak) = VerifyWin(capture, position);
                    category = "third-shrine";
                    break;
                }

                diagnostic = steps >= stepLimit ? StepLimitDiagnostic
                    : submitted >= MaxDecisions ? "Submitted-decision limit reached before a terminal result."
                    : view is { Turn: MaxTurns, Window: FixtureWindow.Retain } ? "Player-turn limit reached before starting another turn."
                    : null;

                if (diagnostic is not null)
                {
                    category = "work-limit";
                    var required = view.RequiredActor ?? throw new InvalidOperationException("Missing actor at the work limit.");
                    playable = session.Refresh(required).Decision is { Candidates.Length: > 0 } &&
                        capture.PendingCommands.IsEmpty && view.Result is null;
                    break;
                }

                var actor = view.RequiredActor ?? throw new InvalidOperationException("Missing actor for a live fixture decision.");
                var attempt = session.SubmitRanked(actor)
                    ?? throw new InvalidOperationException("The ranked actor did not submit an offered decision.");
                submitted++;
                if (attempt.Feedback is FixtureCommandFeedback.Queued)
                    admitted++;
                Evidence.WriteLine(trace, new
                {
                    Event = "submission",
                    Turn = view.Turn,
                    view.Window,
                    attempt.Seat,
                    Token = attempt.Submission.Token.Value,
                    Key = attempt.Submission.Key.Value,
                    Feedback = Describe(attempt.Feedback),
                });
                Evidence.Require(attempt.Feedback is FixtureCommandFeedback.Queued && attempt.Seat == actor &&
                    session.Poll(actor, attempt.Submission.Key) == attempt.Feedback, "Expected a real queued admission.");

                var queued = host.Capture();
                var command = queued.PendingCommands.Single();
                Evidence.Require(queued.Execution.Step == capture.Execution.Step && queued.Execution.Revision == capture.Execution.Revision &&
                    queued.Ledger.Length == admitted && command.Key.Issuer == FixtureSessionHost.IssuerFor(actor) &&
                    command.Key.Command.Value == attempt.Submission.Key.Value, "Admission did not preserve the stable boundary and bound identity.");
                Evidence.WriteLine(trace, new
                {
                    Event = "admitted",
                    Issuer = command.Key.Issuer.Value,
                    Key = command.Key.Command.Value,
                    Action = command.Request.Action.Value,
                    Payload = Encoding.UTF8.GetString(command.Request.Payload.Span),
                });

                var next = session.Advance(MaxAutomatic)
                    ?? throw new InvalidOperationException("The queued command could not advance.");
                var previous = capture;
                var previousTurn = position.Turn;
                capture = host.Capture();
                steps = capture.Execution.Step.Value - startStep;
                position = Decode(capture);
                var facts = capture.UndeliveredFacts.Skip(previous.UndeliveredFacts.Length).ToArray();
                Evidence.WriteLine(trace, new
                {
                    Event = "step",
                    Step = steps,
                    next.Result,
                    next.Seat,
                    Key = next.Feedback.Key.Value,
                    Feedback = Describe(next.Feedback),
                    State = Snapshot(capture, position),
                    Facts = facts.Select(Evidence.FactEntry).ToArray(),
                });
                if (next.Result == FixtureStepResult.WorkLimitReached)
                {
                    category = "work-limit";
                    diagnostic = "The live host reported a work limit during advance.";
                    break;
                }

                Evidence.Require(capture.Execution.Step.Value == previous.Execution.Step.Value + 1 &&
                    next.Seat == actor && next.Feedback == new FixtureCommandFeedback.Committed(attempt.Submission.Key) &&
                    session.Poll(actor, attempt.Submission.Key) == next.Feedback && capture.Ledger.Length == admitted &&
                    capture.PendingCommands.IsEmpty && !session.HasPendingCommand &&
                    (next.Result == FixtureStepResult.DuelComplete) == (position.Window == FixtureWindow.Terminal),
                    "The live advance did not publish one completed step and the matching terminal receipt.");
                var phaseMoves = AutomaticTransitions(attempt.Submission.Action, previousTurn, position, facts);
                Evidence.Require(phaseMoves <= MaxAutomatic, "The automatic phase transition bound was exceeded.");
                automatic += phaseMoves;
                peakAutomatic = Math.Max(peakAutomatic, phaseMoves);
            }
        }
        catch (Exception error)
        {
            category = "fault";
            diagnostic = error.Message;
            File.WriteAllText(Path.Combine(directory, "fault.txt"), error.ToString());
        }

        string? checkpointHash = null;
        string? factsHash = null;
        if (capture is not null)
        {
            checkpointHash = WriteCheckpoint(directory, "end.json", capture);
            var factsPath = Path.Combine(directory, "facts.jsonl");
            using (var writer = new StreamWriter(factsPath))
            {
                foreach (var fact in capture.UndeliveredFacts)
                    Evidence.WriteLine(writer, Evidence.FactEntry(fact));
            }
            factsHash = Evidence.HashFile(factsPath);
        }

        var result = new DuelResult(seed, category, position?.Turn, position?.Window, submitted, admitted, steps, automatic,
            peakAutomatic, win?.Winner, win?.Loser, finalBreak, position?.Seats.SelectMany(side => side.Shrines).ToArray(),
            playable, diagnostic, capture?.UndeliveredFacts.Length, checkpointHash, factsHash);
        Evidence.WriteLine(trace, new { Event = "result", Result = result });
        Evidence.WriteJson(Path.Combine(directory, "result.json"), result);
        Console.WriteLine($"{name}: {category}; turn {result.Turn}, {submitted} submitted, {admitted} admitted, {steps} steps; " +
            $"{(win is null ? diagnostic : $"{win.Winner} broke {finalBreak}")}");
        return new(result, capture);
    }

    private static void VerifyOpening(DuelPosition position)
    {
        string[] order = ["raider", "warden", "lookout", "smith", "lookout", "warden", "raider", "lookout", "smith", "raider", "warden", "smith"];
        Evidence.Require(position is
        {
            Turn: 1, ActiveSeat: FixtureSeat.Seat1, Window: FixtureWindow.Main1,
            Decision: { Actor: FixtureSeat.Seat1 }, PendingAttack: null, Result: null
        } && position.Seats.Length == 2,
            "The opening did not match the frozen Seat1 fixture.");
        foreach (var seat in position.Seats)
        {
            var openingOfferings = seat.Seat == FixtureSeat.Seat1 ? 1 : 0;
            Evidence.Require(seat.PersonalTurn == openingOfferings && seat.Offerings == openingOfferings &&
                seat.MaximumOfferings == openingOfferings && seat.StandardAssaultsRemaining == 0 &&
                seat.Battlefield.IsEmpty && seat.Discard.IsEmpty && seat.Forgotten.IsEmpty && seat.Hand.Length == 5 &&
                seat.Shrines.Length == 3 && seat.Shrines.All(shrine => shrine.Damage == 0) &&
                seat.Hand.Concat(seat.Deck).Select(card => card.Definition.Value).SequenceEqual(order.Select(name => $"fixture.{name}")),
                $"The {seat.Seat} opening zones, deck order, Shrines or resources differ from the frozen workload.");
        }
    }

    private static int AutomaticTransitions(FixtureAction action, int previousTurn, DuelPosition position, Fact[] facts)
    {
        var started = facts.Where(fact => fact.Kind == FixtureTurnActions.TurnStartedSchema).ToArray();
        if (action is FixtureAction.RetainOne or FixtureAction.RetainNone)
        {
            var active = position.For(position.ActiveSeat);
            Evidence.Require(position.Turn == previousTurn + 1 && position.Window == FixtureWindow.Main1 &&
                started.Length == 1 && FixtureTurnActions.DecodeTurnStarted(started[0]) ==
                new FixtureTurnStarted(position.Turn, position.ActiveSeat, active.Offerings, active.Hand.Length),
                "Retain did not witness the fixed automatic turn-transition path.");
            return 4;
        }

        Evidence.Require(position.Turn == previousTurn && started.Length == 0, "Unexpected automatic turn movement.");
        return 0;
    }

    private static (FixtureWin Win, string FinalBreak) VerifyWin(Checkpoint capture, DuelPosition position)
    {
        var win = position.Result ?? throw new InvalidOperationException("Terminal position has no fixture winner.");
        var last = position.LastCombat;
        var published = capture.UndeliveredFacts.Where(fact => fact.Kind == FixtureCombatFacts.Schema)
            .Select(FixtureCombatFacts.Decode).ToArray();
        var loser = position.For(win.Loser);
        var breaks = published.OfType<FixtureCombatFact.ShrineBroken>()
            .Where(fact => loser.Shrines.Any(shrine => shrine.Id == fact.Shrine)).ToArray();
        if (last.IsDefaultOrEmpty || last.Length < 3 || last[^1] is not FixtureCombatFact.DuelWon won || won.Result != win ||
            last[^2] is not FixtureCombatFact.ShrineBroken broken ||
            last[^3] is not FixtureCombatFact.ShrineDamaged damaged || damaged.Shrine != broken.Shrine ||
            damaged.TotalDamage < FixtureSetup.ShrineVitality || loser.Shrines.Length != 3 ||
            loser.Shrines.Any(shrine => shrine.Damage < FixtureSetup.ShrineVitality) ||
            breaks.Length != 3 || breaks.Select(fact => fact.Shrine).Distinct().Count() != 3 ||
            breaks[^1] != broken || !published.TakeLast(last.Length).SequenceEqual(last) ||
            win.Winner != DuelPosition.Opponent(win.Loser) || position.PendingAttack is not null || position.Decision is not null)
        {
            throw new InvalidOperationException("Terminal result lacks the ordered facts and board for a third opposing Shrine break.");
        }

        return (win, broken.Shrine.Value);
    }

    private static DuelPosition Decode(Checkpoint capture) => DuelPositionCodec.Decode(capture.Owners.Single().Data);

    private static object Snapshot(Checkpoint capture, DuelPosition position) => new
    {
        position.Turn,
        position.ActiveSeat,
        position.Window,
        position.Decision,
        position.PendingAttack,
        position.Result,
        Board = position.Seats.Select(seat => new { seat.Seat, seat.Offerings, seat.Battlefield, seat.Shrines }).ToArray(),
        capture.RandomStreams,
    };

    private static string Describe(FixtureCommandFeedback feedback) => feedback switch
    {
        FixtureCommandFeedback.Queued => "queued",
        FixtureCommandFeedback.Committed => "committed",
        FixtureCommandFeedback.Rejected rejected => $"rejected:{rejected.Reason}",
        _ => throw new InvalidOperationException("Unknown fixture feedback."),
    };

    private static string WriteCheckpoint(string directory, string name, Checkpoint capture)
    {
        var bytes = CheckpointCodec.Encode(capture);
        File.WriteAllBytes(Path.Combine(directory, name), bytes);
        return Evidence.Hash(bytes);
    }
}

internal sealed record DuelResult(
    ulong Seed, string Category, int? Turn, FixtureWindow? Window, int Submitted, int Admitted, long CompletedSteps,
    int AutomaticTransitions, int MaxAutomaticTransitions, FixtureSeat? Winner, FixtureSeat? Loser, string? ThirdShrine,
    DuelShrine[]? Shrines, bool Playable, string? Diagnostic, int? FactCount, string? CheckpointSha256, string? FactsSha256);

internal sealed record DuelRun(DuelResult Result, Checkpoint? End);
