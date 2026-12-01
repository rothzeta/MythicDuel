using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Godot;
using MythicDuel.App.FixtureControllers;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using Raqia.Kernel;
using Raqia.Runtime.Contracts.Checkpoints;
using Raqia.Runtime.Scheduling;

namespace MythicDuel.Godot.FixtureLive;

internal sealed class FixtureLiveDiagnostics(bool measure)
{
    private const int LateTurn = 12;
    private const int IdleWarmups = 4;
    private const int IdleSamples = 16;
    private const int StepSamples = 8;

    private readonly int[] idleReads = new int[2];
    private readonly int[] steps = new int[4];
    private int frame;
    private int refreshes;
    private int attempts;
    private int advances;
    private int? idleStartFrame;
    private long idleStartTime;

    public void Identify(FixtureSessionApplication application, string package)
    {
        Log($"runtime={RuntimeInformation.FrameworkDescription} cwd={Directory.GetCurrentDirectory()} " +
            $"exe={OS.GetExecutablePath()} user={OS.GetUserDataDir()}");
        Log($"composition={application.Identity.AuthoritativeHash} package={package} measure={measure}");
        foreach (var name in new[] { "package.json", "duel.json" })
        {
            Log($"definition {DescribeFile(Path.Combine(package, name))}");
        }

        foreach (var assembly in new[]
        {
            typeof(FixtureSessionApplication).Assembly,
            typeof(DuelOwner).Assembly,
            typeof(RuntimeComposition).Assembly,
            typeof(Checkpoint).Assembly,
            typeof(LifetimeScope).Assembly,
        })
        {
            Log($"authority {DescribeFile(assembly.Location)}");
        }
    }

    public void Frame() => frame++;

    public void Start(FixtureSessionHost host, ulong seed)
    {
        Log($"start session={host.InstanceId} seed={seed} frame={frame}");
        refreshes = attempts = advances = 0;
        idleStartFrame = null;
        Array.Clear(idleReads);
        Array.Clear(steps);
    }

    public void Submitted(FixtureCommandAttempt attempt, FixtureCommandFeedback polled)
    {
        attempts++;
        if (attempt.Seat == FixtureSeat.Seat1)
        {
            if (idleStartFrame is { } start)
            {
                Log($"idle frames={frame - start} us={Stopwatch.GetElapsedTime(idleStartTime).TotalMicroseconds:F1}" +
                    $" refreshes={refreshes} attempts={attempts - 1} steps={advances}");
                idleStartFrame = null;
            }

            var submission = attempt.Submission;
            Log($"submit frame={frame} seat={attempt.Seat} key={submission.Key.Value} " +
                $"token={submission.Token.Value} action={submission.Action} initial={Status(attempt.Feedback)} " +
                $"poll={Status(polled)}");
        }
        else
        {
            Log($"bot submit frame={frame} initial={Status(attempt.Feedback)} poll={Status(polled)}");
        }
    }

    public void Resolved(FixtureCommandAttempt attempt, FixtureCommandStep step)
    {
        advances++;
        var key = attempt.Seat == FixtureSeat.Seat1 ? $" key={step.Feedback.Key.Value}" : "";
        Log($"resolve frame={frame} seat={step.Seat}{key} status={Status(step.Feedback)} result={step.Result}");
    }

    public void InputSuppressed(FixtureDecisionToken token) => Log($"input suppressed token={token.Value}");

    public void RecordView(string transition, FixtureView view)
    {
        if (transition == "refresh")
            refreshes++;
        var id = view.Decision?.Token.Value ?? "-";
        var board = string.Join(" | ", view.Seats.Select(seat =>
            $"{seat.Seat} deck={seat.Deck.Deck.Value} hand={seat.HandCount} " +
            $"beings={string.Join(',', seat.Battlefield.Select(being => being.Card.Id.Value))} " +
            $"shrines={string.Join(',', seat.Shrines.Select(shrine => shrine.RemainingVitality))}"));
        Log($"{transition} frame={frame} turn={view.Turn} window={view.Window} active={view.ActiveSeat} " +
            $"actor={view.RequiredActor} token={id} revision={view.Revision.Value} winner={view.Result?.Winner} " +
            $"{board} public={string.Join(" ", view.PublicFeedback)}");
    }

    public FixtureCommandStep? Step(FixtureLiveSession live, FixtureView view, FixtureCommandAttempt attempt, int limit)
    {
        var band = Band(view);
        var slot = band * 2 + (attempt.Seat == FixtureSeat.Seat1 ? 0 : 1);
        if (!measure || steps[slot] >= StepSamples)
            return live.Advance(limit);

        var beforeTime = Stopwatch.GetTimestamp();
        var beforeBytes = GC.GetAllocatedBytesForCurrentThread();
        var step = live.Advance(limit);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - beforeBytes;
        var elapsed = Stopwatch.GetElapsedTime(beforeTime);
        Log($"sample Step {BandName(band)} seat={attempt.Seat} n={++steps[slot]} frame={frame} turn={view.Turn}" +
            $" us={elapsed.TotalMicroseconds:F1} bytes={bytes} attempts={attempts} steps={advances + 1}" +
            $" clock_us={Time.GetTicksUsec()}");
        return step;
    }

    public void Idle(FixtureLiveSession live, FixtureView view)
    {
        if (idleStartFrame is null)
        {
            idleStartFrame = frame;
            idleStartTime = Stopwatch.GetTimestamp();
            Log($"idle begin frame={frame} turn={view.Turn} token={view.Decision?.Token.Value}" +
                $" refreshes={refreshes} attempts={attempts} steps={advances}");
        }

        var band = Band(view);
        if (!measure || idleReads[band] >= IdleWarmups + IdleSamples)
            return;

        var beforeTime = Stopwatch.GetTimestamp();
        var beforeBytes = GC.GetAllocatedBytesForCurrentThread();
        var unchanged = live.Refresh(view.Viewer);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - beforeBytes;
        var elapsed = Stopwatch.GetElapsedTime(beforeTime);

        if (unchanged.Revision != view.Revision || unchanged.Decision?.Token != view.Decision?.Token)
            throw new InvalidOperationException("The idle measurement changed the held fixture prompt.");
        if (++idleReads[band] > IdleWarmups)
        {
            Log($"sample Refresh {BandName(band)} n={idleReads[band] - IdleWarmups} frame={frame} turn={view.Turn}" +
                $" us={elapsed.TotalMicroseconds:F1} bytes={bytes} attempts={attempts} steps={advances}");
        }
    }

    public void ProbeDetached(Control oldScreen, Func<bool> hasInput)
    {
        var button = Buttons(oldScreen).FirstOrDefault(candidate => !candidate.Disabled);
        if (button is null)
            return;

        bool pressed = false;
        button.Pressed += () => pressed = true;
        button.EmitSignal(BaseButton.SignalName.Pressed);
        Log($"detached pressed={pressed} reachedNewSession={hasInput()}");
    }

    public void RecordControls(Control root)
    {
        Log($"controls frame={frame}");
        foreach (var button in Buttons(root))
        {
            var rect = button.GetGlobalRect();
            var center = rect.GetCenter();
            Log($"control {(button.Disabled ? "disabled" : "enabled")} {(int)center.X} {(int)center.Y} {button.Text}");
        }
        Log("controls end");
    }

    private static IEnumerable<Button> Buttons(Node parent)
    {
        foreach (var child in parent.GetChildren())
        {
            if (child is Button button)
                yield return button;
            foreach (var descendant in Buttons(child))
                yield return descendant;
        }
    }

    private static string Status(FixtureCommandFeedback feedback) => feedback switch
    {
        FixtureCommandFeedback.Queued => "Queued",
        FixtureCommandFeedback.Committed => "Committed",
        FixtureCommandFeedback.Rejected rejected => $"Rejected({rejected.Reason})",
        _ => throw new ArgumentOutOfRangeException(nameof(feedback)),
    };

    private static int Band(FixtureView view) => view.Turn >= LateTurn ? 1 : 0;

    private static string BandName(int band) => band == 0 ? "early" : "late";

    private static string DescribeFile(string path)
    {
        using var stream = File.OpenRead(path);
        return $"{Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant()} {path}";
    }

    private static void Log(string message) => GD.Print($"MD008P {message}");
}
