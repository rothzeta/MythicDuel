using Godot;
using MythicDuel.App.FixtureControllers;
using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureContracts;
using Screen = MythicDuel.Godot.FixtureScreen.FixtureScreen;

namespace MythicDuel.Godot.FixtureLive;

public partial class FixtureLive : VBoxContainer
{
    private const FixtureSeat Human = FixtureSeat.Seat1;
    private const int WorkLimit = 64;
    private const ulong Seed = 123;

    [Export]
    private PackedScene ScreenScene { get; set; } = null!;

    private string packageDirectory = null!;
    private FixtureSessionApplication application = null!;
    private FixtureSessionHost? host;
    private FixtureLiveSession live = null!;
    private Screen screen = null!;
    private FixtureView view = null!;
    private Action<FixtureDecisionToken, FixtureAction>? screenListener;
    private FixtureCommandAttempt? outstanding;
    private FixtureCommandFeedback? latestHumanFeedback;
    private HumanChoice? input;
    private HumanChoice? lastHumanChoice;
    private FixtureLiveDiagnostics? diagnostics;
    private bool suppressLeftRelease;
    private bool restartRequested;
    private bool recreateRequested;

    private sealed record HumanChoice(FixtureDecisionToken Token, FixtureAction Action);

    private bool CanAcceptInput =>
        !restartRequested && input is null && outstanding is null && view.RequiredActor == Human;

    public override void _Ready()
    {
        SetProcess(false);
        GetWindow().Title = "MythicDuel — Fixture Duel";
        var args = OS.GetCmdlineUserArgs();
        if (args.Contains("--fixture-diagnostics") || args.Contains("--fixture-measure"))
            diagnostics = new(args.Contains("--fixture-measure"));

        var install = Path.GetDirectoryName(OS.GetExecutablePath())!;
        packageDirectory = Path.Combine(install, "content", "fixture");
        application = new FixtureSessionApplication(packageDirectory);
        diagnostics?.Identify(application, packageDirectory);

        screen = GetNode<Screen>("FixtureScreen");
        GetNode<Button>("%Restart").Pressed += RequestRestart;
        ReplaceSession();
        SetProcess(true);
    }

    public override void _ExitTree()
    {
        if (screenListener is not null)
            screen.ActionSelected -= screenListener;
        host?.Dispose();
        application?.Dispose();
    }

    public override void _Process(double delta)
    {
        diagnostics?.Frame();
        if (restartRequested)
        {
            ReplaceSession();
            return;
        }

        if (recreateRequested)
        {
            recreateRequested = false;
            ReplaceScreen();
            Render();
            diagnostics?.RecordView("recreated", view);
            return;
        }

        if (outstanding is { } attempt)
        {
            Resolve(attempt);
            return;
        }

        if (view.RequiredActor == Human)
        {
            if (input is { } choice)
            {
                input = null;
                Submit(live.SubmitChoice(Human, choice.Token, choice.Action));
            }
            else
            {
                // Keep the immutable prompt until input arrives.
                diagnostics?.Idle(live, view);
            }
        }
        else if (view.RequiredActor is { } bot)
        {
            Submit(live.SubmitRanked(bot));
        }
    }

    private void RequestRestart() => restartRequested = true;

    private void ReplaceSession()
    {
        // Replace the input surface before binding the new session.
        var oldScreen = host is null ? null : DetachScreen();
        host?.Dispose();
        host = application.Create(new FixtureHostOptions(packageDirectory, Seed));
        live = new FixtureLiveSession(host);
        input = null;
        lastHumanChoice = null;
        latestHumanFeedback = null;
        outstanding = null;
        restartRequested = false;
        recreateRequested = false;
        diagnostics?.Start(host, Seed);
        if (oldScreen is not null)
            AddScreen();
        BindScreen();
        Refresh();
        if (oldScreen is not null)
        {
            diagnostics?.ProbeDetached(oldScreen, () => input is not null);
            oldScreen.QueueFree();
        }
    }

    private Screen DetachScreen()
    {
        var oldScreen = screen;
        oldScreen.ActionSelected -= screenListener;
        screenListener = null;
        RemoveChild(oldScreen);
        return oldScreen;
    }

    private void ReplaceScreen()
    {
        DetachScreen().QueueFree();
        AddScreen();
        BindScreen();
    }

    private void AddScreen()
    {
        screen = ScreenScene.Instantiate<Screen>();
        AddChild(screen);
    }

    private void BindScreen()
    {
        var boundSession = live;
        var boundScreen = screen;
        screenListener = (token, action) =>
        {
            if (boundSession == live && boundScreen == screen)
                Admit(new(token, action));
        };
        screen.ActionSelected += screenListener;
    }

    private void Admit(HumanChoice choice)
    {
        if (CanAcceptInput)
        {
            input = choice;
            lastHumanChoice = choice;
        }
        else
        {
            diagnostics?.InputSuppressed(choice.Token);
        }
    }

    private void Submit(FixtureCommandAttempt? attempt)
    {
        if (attempt is null)
            throw new InvalidOperationException("The required fixture actor could not submit a choice.");

        var feedback = attempt.Feedback;
        if (feedback is FixtureCommandFeedback.Queued)
        {
            outstanding = attempt;
            feedback = live.Poll(attempt.Seat, attempt.Submission.Key)
                ?? throw new InvalidOperationException("The queued fixture command has no idle receipt.");
        }

        diagnostics?.Submitted(attempt, feedback);
        if (attempt.Seat == Human)
        {
            latestHumanFeedback = feedback;
            Render();
        }
        else if (outstanding is null)
        {
            throw new InvalidOperationException("The ranked fixture choice was refused at admission.");
        }
    }

    private void Resolve(FixtureCommandAttempt attempt)
    {
        var step = diagnostics is null ? live.Advance(WorkLimit) : diagnostics.Step(live, view, attempt, WorkLimit);
        if (step is null || step.Feedback.Key != attempt.Submission.Key)
            throw new InvalidOperationException("The step did not return the outstanding fixture receipt.");

        if (step.Feedback is not FixtureCommandFeedback.Queued)
            outstanding = null;
        if (attempt.Seat == Human)
            latestHumanFeedback = step.Feedback;
        diagnostics?.Resolved(attempt, step);
        Refresh();

        if (step.Result == FixtureStepResult.WorkLimitReached ||
            (attempt.Seat != Human && step.Feedback is FixtureCommandFeedback.Rejected))
            throw new InvalidOperationException("The ranked fixture loop could not reach its next decision.");
    }

    private void Refresh()
    {
        view = live.Refresh(Human);
        diagnostics?.RecordView("refresh", view);
        Render();
    }

    private void Render() => screen.Render(view, outstanding is not null, latestHumanFeedback);

    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
            return;

        // Controls can change between clicks. Consume the continuation before GUI dispatch.
        if (button.Pressed)
        {
            suppressLeftRelease = button.DoubleClick;
            if (suppressLeftRelease)
                GetViewport().SetInputAsHandled();
        }
        else if (suppressLeftRelease)
        {
            suppressLeftRelease = false;
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (diagnostics is null || @event is not InputEventKey { Pressed: true, Echo: false } key)
            return;

        switch (key.Keycode)
        {
            case Key.F5:
                diagnostics.RecordControls(this);
                break;
            case Key.F7:
                recreateRequested = true;
                break;
            case Key.F8 when lastHumanChoice is { } choice:
                Admit(choice);
                break;
            default:
                return;
        }
        GetViewport().SetInputAsHandled();
    }
}
