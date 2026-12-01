using System.Collections.Immutable;
using MythicDuel.Engine.FixtureContracts;

namespace MythicDuel.Godot.FixturePreview;

internal sealed class PreviewCapture
{
    private readonly ImmutableArray<FixtureCommandFeedback> initialFeedback;
    private readonly List<(FixtureSubmission Submission, FixtureCommandFeedback Feedback)> captures = [];
    private FixtureView view;
    private FixtureSubmission? pending;

    public PreviewCapture(FixtureView initialView)
    {
        initialFeedback = initialView.OwnFeedback;
        view = initialView;
    }

    public bool HasPending => pending is not null;

    public FixtureView Refresh() => view with
    {
        OwnFeedback = [.. initialFeedback, .. captures.Select(capture => capture.Feedback)],
    };

    public FixtureCommandFeedback? Poll(FixtureCommandKey key) =>
        captures.FirstOrDefault(capture => capture.Submission.Key == key).Feedback
            ?? initialFeedback.FirstOrDefault(feedback => feedback.Key == key);

    public FixtureCommandFeedback Submit(FixtureSubmission submission)
    {
        var index = captures.FindIndex(capture => capture.Submission.Key == submission.Key);
        if (index >= 0)
        {
            var capture = captures[index];
            if (capture.Submission != submission)
                throw new InvalidOperationException("A preview retry must repeat the original submission.");
            return capture.Feedback;
        }

        if (pending is not null)
            throw new InvalidOperationException("Run preview work before capturing another choice.");

        var queued = new FixtureCommandFeedback.Queued(submission.Key);
        captures.Add((submission, queued));
        pending = submission;
        view = view with { Revision = new(view.Revision.Value + 1) };
        return queued;
    }

    public FixtureSubmission Work()
    {
        var submission = pending ?? throw new InvalidOperationException("No preview choice is queued.");

        // The first Combat capture illustrates a token invalidated before work.
        if (view.Window == FixtureWindow.Combat && captures.Count == 1)
        {
            var decision = view.Decision ?? throw new InvalidOperationException("Missing Combat decision.");
            captures[^1] = (submission,
                new FixtureCommandFeedback.Rejected(submission.Key, FixtureRejection.StaleDecision));
            view = view with { Decision = decision with { Token = new("preview-combat-2") } };
        }
        else
        {
            captures[^1] = (submission, new FixtureCommandFeedback.Committed(submission.Key));
            view = view with { RequiredActor = null, Decision = null };
        }

        pending = null;
        view = view with { Revision = new(view.Revision.Value + 1) };
        return submission;
    }
}
