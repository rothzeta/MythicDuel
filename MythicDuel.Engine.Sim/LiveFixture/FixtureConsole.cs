using System.Globalization;
using MythicDuel.App.FixtureControllers;
using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureContracts;

namespace MythicDuel.Engine.Sim.LiveFixture;

internal static class FixtureConsole
{
    private const FixtureSeat HumanSeat = FixtureSeat.Seat1;
    private const int WorkPerStep = 64;
    private const int StepLimit = 8192;

    public static async Task<int> RunAsync(string[] args)
    {
        if (args is not ["--package", var package, "--seed", var seedText, .. var flags] ||
            !ulong.TryParse(seedText, NumberStyles.None, CultureInfo.InvariantCulture, out var seed) ||
            flags is not ([] or ["--bots"]))
        {
            Console.Error.WriteLine("Usage: --mode fixture --package <directory> --seed <unsigned integer> [--bots]");
            return 2;
        }

        var botsOnly = flags.Length != 0;
        using var application = new FixtureSessionApplication(package);
        using var host = application.Create(new(package, seed));
        var session = new FixtureLiveSession(host);
        if (botsOnly)
            Console.WriteLine($"Fixture seed {seed}, composition {application.Identity.AuthoritativeHash}");

        for (var steps = 0; ;)
        {
            var view = session.Refresh(HumanSeat);
            if (view.Result is { } result)
            {
                Console.WriteLine($"{result.Winner} defeated {result.Loser} on turn {view.Turn}.");
                return 0;
            }
            if (steps == StepLimit)
                return WorkLimit(steps);

            var required = view.RequiredActor ?? throw new InvalidOperationException("The fixture needs a decision actor.");
            var human = !botsOnly && required == HumanSeat;
            FixtureCommandAttempt? attempt;
            if (human)
            {
                var choice = await ReadChoiceAsync(view);
                if (choice is null)
                {
                    Console.WriteLine("Fixture closed by input.");
                    return 0;
                }

                attempt = session.SubmitChoice(HumanSeat, view.Decision!.Token, choice.Action);
            }
            else
            {
                attempt = session.SubmitRanked(required);
            }

            if (attempt is null)
                throw new InvalidOperationException("The fixture decision could not be submitted.");

            if (human)
                WriteFeedback(attempt.Feedback);
            else if (attempt.Feedback is not FixtureCommandFeedback.Queued)
                throw new InvalidOperationException("The ranked fixture command was refused.");

            while (session.HasPendingCommand)
            {
                var next = session.Advance(WorkPerStep)!;
                steps++;
                if (human)
                    WriteFeedback(next.Feedback);
                if (next.Result == FixtureStepResult.WorkLimitReached || (steps == StepLimit && session.HasPendingCommand))
                    return WorkLimit(steps);
                if (!human && next.Feedback is FixtureCommandFeedback.Rejected)
                    throw new InvalidOperationException("The ranked fixture command was rejected.");
            }
        }
    }

    private static async Task<FixtureCandidate?> ReadChoiceAsync(FixtureView view)
    {
        var decision = view.Decision ?? throw new InvalidOperationException("The human fixture decision is missing.");
        Console.WriteLine($"Turn {view.Turn} | active {view.ActiveSeat} | {view.Window}");
        foreach (var seat in view.Seats)
        {
            var shrines = string.Join(", ", seat.Shrines.Select(shrine => $"{shrine.Id.Value} {shrine.RemainingVitality}/{shrine.Vitality}"));
            var beings = string.Join(", ", seat.Battlefield.Select(being =>
                $"{being.Card.Name} {being.Card.Id.Value} {being.Card.Attack}/{being.Card.Vitality - being.Damage} {(being.IsReady ? "ready" : "exhausted")}"));
            Console.WriteLine($"{seat.Seat} | Shrines {shrines} | Beings [{beings}]");
        }

        Console.WriteLine($"Hand [{string.Join(", ", view.Hand.Select(card => $"{card.Name} {card.Id.Value}"))}]");
        if (view.PendingAttack is { } attack)
            Console.WriteLine($"Pending attack {attack.Attacker.Value} → {attack.Shrine.Value}");

        for (var index = 0; index < decision.Candidates.Length; index++)
        {
            var candidate = decision.Candidates[index];
            Console.WriteLine($"  {index + 1}) {Describe(candidate.Action)}");
        }

        while (true)
        {
            Console.WriteLine($"Choose {decision.Token.Value} <number> or q");
            // Console's synchronized reader can block. Only the input worker reads it.
            var line = await Task.Run(Console.ReadLine);
            if (line is null || line.Trim() == "q")
                return null;

            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts is [var token, var selection] && token == decision.Token.Value &&
                int.TryParse(selection, NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
                number > 0 && number <= decision.Candidates.Length)
            {
                var candidate = decision.Candidates[number - 1];
                Console.WriteLine($"Selected {decision.Token.Value} {Describe(candidate.Action)}.");
                return candidate;
            }

            Console.WriteLine("Input did not match the current decision and choice number.");
        }
    }

    private static string Describe(FixtureAction action) => action switch
    {
        FixtureAction.Play play => $"Play {play.Card.Value}",
        FixtureAction.Advance => "Finish window",
        FixtureAction.DeclareAttack { Target: FixtureAttackTarget.Being target } attack =>
            $"Attack {target.Id.Value} with {attack.Attacker.Value}",
        FixtureAction.DeclareAttack { Target: FixtureAttackTarget.Shrine target } attack =>
            $"Attack {target.Id.Value} with {attack.Attacker.Value}",
        FixtureAction.Block block => $"Block with {block.Blocker.Value}",
        FixtureAction.PassBlock => "Pass block",
        FixtureAction.RetainOne retain => $"Retain {retain.Card.Value}",
        FixtureAction.RetainNone => "Retain none",
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    private static void WriteFeedback(FixtureCommandFeedback feedback) => Console.WriteLine(feedback switch
    {
        FixtureCommandFeedback.Queued => $"{feedback.Key.Value} Queued",
        FixtureCommandFeedback.Committed => $"{feedback.Key.Value} Committed",
        FixtureCommandFeedback.Rejected rejected => $"{feedback.Key.Value} Rejected ({rejected.Reason})",
        _ => throw new ArgumentOutOfRangeException(nameof(feedback)),
    });

    private static int WorkLimit(int steps)
    {
        Console.Error.WriteLine($"Fixture work limit reached after {steps} steps.");
        return 3;
    }
}
