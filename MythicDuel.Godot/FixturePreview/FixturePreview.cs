using Godot;
using MythicDuel.Engine.FixtureContracts;
using Screen = MythicDuel.Godot.FixtureScreen.FixtureScreen;

namespace MythicDuel.Godot.FixturePreview;

public partial class FixturePreview : Control
{
    private readonly Dictionary<FixtureSeat, PreviewCapture> captures = [];
    private Screen screen = null!;
    private Button workButton = null!;
    private FixtureSeat viewer;
    private int nextKey = 1;

    private PreviewCapture Current => captures[viewer];

    public override void _Ready()
    {
        GetWindow().Title = "MythicDuel — Fixture Preview";
        screen = GetNode<Screen>("%FixtureScreen");
        workButton = GetNode<Button>("%Work");
        GetNode<Button>("%Combat").Pressed += () => Open(FixtureWindow.Combat);
        GetNode<Button>("%Defense").Pressed += () => Open(FixtureWindow.PendingDefense);
        GetNode<Button>("%Retain").Pressed += () => Open(FixtureWindow.Retain);
        GetNode<Button>("%Seat1").Pressed += () => ShowSeat(FixtureSeat.Seat1);
        GetNode<Button>("%Seat2").Pressed += () => ShowSeat(FixtureSeat.Seat2);
        workButton.Pressed += RunWork;
        screen.ActionSelected += Capture;
        GD.Print($"MD008U runtime={System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
        Open(FixtureWindow.Combat);
    }

    private void Open(FixtureWindow window)
    {
        foreach (var seat in new[] { FixtureSeat.Seat1, FixtureSeat.Seat2 })
            captures[seat] = new PreviewCapture(PreviewPositions.Create(window, seat));
        ShowSeat(FixtureSeat.Seat1);
    }

    private void ShowSeat(FixtureSeat seat)
    {
        viewer = seat;
        GD.Print($"MD008U view={viewer} window={Current.Refresh().Window}");
        Render();
    }

    private void Capture(FixtureDecisionToken token, FixtureAction action)
    {
        var key = new FixtureCommandKey($"preview-{nextKey++}");
        var submission = new FixtureSubmission(key, token, action);
        GD.Print($"MD008U capture seat={viewer} key={key.Value} token={token.Value} action={action}");
        Record("before-submit", key, Current.Poll(key));
        Record("submit", key, Current.Submit(submission));
        Record("pre-work-poll", key, Current.Poll(key));
        Render();
    }

    private void RunWork()
    {
        var submission = Current.Work();
        Record("post-work-poll", submission.Key, Current.Poll(submission.Key));
        Record("identical-retry", submission.Key, Current.Submit(submission));
        Render();
    }

    private void Render()
    {
        workButton.Disabled = !Current.HasPending;
        screen.Render(Current.Refresh(), Current.HasPending);
    }

    private static void Record(string boundary, FixtureCommandKey key, FixtureCommandFeedback? feedback)
    {
        var status = feedback switch
        {
            FixtureCommandFeedback.Queued => "Queued",
            FixtureCommandFeedback.Committed => "Committed",
            FixtureCommandFeedback.Rejected rejected => $"Rejected({rejected.Reason})",
            null => "Absent",
            _ => throw new ArgumentOutOfRangeException(nameof(feedback)),
        };
        GD.Print($"MD008U {boundary} key={key.Value} status={status}");
    }
}
