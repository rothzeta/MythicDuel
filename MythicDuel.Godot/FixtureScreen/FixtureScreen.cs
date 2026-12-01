using Godot;
using MythicDuel.Engine.FixtureContracts;

namespace MythicDuel.Godot.FixtureScreen;

public partial class FixtureScreen : ScrollContainer
{
    private Label position = null!;
    private Label context = null!;
    private HBoxContainer seats = null!;
    private VBoxContainer feedback = null!;
    private VBoxContainer hand = null!;
    private VBoxContainer choices = null!;
    private FixtureView? currentView;
    private FixtureInstanceId? selectedAttacker;
    private bool submissionPending;

    public event Action<FixtureDecisionToken, FixtureAction>? ActionSelected;

    public override void _Ready()
    {
        position = GetNode<Label>("%Position");
        context = GetNode<Label>("%Context");
        seats = GetNode<HBoxContainer>("%Seats");
        feedback = GetNode<VBoxContainer>("%Feedback");
        hand = GetNode<VBoxContainer>("%Hand");
        choices = GetNode<VBoxContainer>("%Choices");
    }

    public void Render(FixtureView view, bool submissionPending = false,
        FixtureCommandFeedback? latestFeedback = null)
    {
        if (currentView?.Viewer != view.Viewer || currentView.Decision?.Token != view.Decision?.Token)
            selectedAttacker = null;

        currentView = view;
        this.submissionPending = submissionPending;
        position.Text = $"Turn {view.Turn}  ·  {WindowName(view.Window)}";
        context.Text = $"Viewing {SeatName(view.Viewer)}  ·  Active {SeatName(view.ActiveSeat)}";
        if (view.RequiredActor is { } actor)
            context.Text += $"  ·  Decision for {SeatName(actor)}";
        if (view.PendingAttack is { } attack)
            context.Text += $"\n{BeingName(view, attack.Attacker)} attacks {ShrineName(view, attack.Shrine)}";
        if (view.Result is { } result)
            context.Text += $"\n{SeatName(result.Winner)} wins  ·  {SeatName(result.Loser)} loses";

        RenderBoard(view);
        RenderFeedback(view, latestFeedback);
        RenderHand(view);
        RenderChoices(view);
    }

    private void RenderBoard(FixtureView view)
    {
        Clear(seats);
        foreach (var seat in view.Seats)
        {
            var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            seats.AddChild(column);

            var resources = seat.Resources;
            AddHeading(column, SeatName(seat.Seat));
            AddText(column, $"Offerings {resources.Offerings}/{resources.MaximumOfferings}  ·  Memory {resources.Memory}");
            AddText(column, $"Presence {resources.Presence}/{resources.MaximumPresence}  ·  Assaults {resources.StandardAssaultsRemaining}");
            AddText(column, $"Hand {seat.HandCount}  ·  Deck {seat.DeckCount}");

            AddHeading(column, "Battlefield");
            if (seat.Battlefield.IsEmpty)
                AddText(column, "Empty");
            foreach (var being in seat.Battlefield)
            {
                var readiness = being.IsReady ? "Ready" : "Exhausted";
                var damage = being.Damage == 0 ? "" : $"  ·  {being.Damage} damage";
                AddText(column, $"{CardName(being.Card)}  {being.Card.Attack}/{being.Card.Vitality}  ·  {readiness}{damage}");
            }

            AddHeading(column, "Shrines");
            foreach (var shrine in seat.Shrines)
            {
                var vitality = shrine.IsBroken ? "Broken" : $"{shrine.RemainingVitality}/{shrine.Vitality} Vitality";
                AddText(column, $"{shrine.Name} [{shrine.Id.Value}]  ·  {vitality}");
            }
        }
    }

    private void RenderFeedback(FixtureView view, FixtureCommandFeedback? latestFeedback)
    {
        Clear(feedback);
        AddHeading(feedback, "Feedback");
        foreach (var line in view.PublicFeedback)
            AddText(feedback, line);
        var receipts = latestFeedback is null ? view.OwnFeedback : [latestFeedback];
        foreach (var receipt in receipts)
        {
            var status = receipt switch
            {
                FixtureCommandFeedback.Queued => "Queued",
                FixtureCommandFeedback.Committed => "Committed",
                FixtureCommandFeedback.Rejected rejected => $"Rejected ({RejectionName(rejected.Reason)})",
                _ => throw new ArgumentOutOfRangeException(nameof(view)),
            };
            AddText(feedback, $"{receipt.Key.Value}  ·  {status}");
        }
        if (view.PublicFeedback.IsEmpty && receipts.IsEmpty)
            AddText(feedback, "No feedback yet.");
    }

    private void RenderHand(FixtureView view)
    {
        Clear(hand);
        AddHeading(hand, $"{SeatName(view.Viewer)} hand");
        if (view.Hand.IsEmpty)
            AddText(hand, "Empty");
        foreach (var card in view.Hand)
            AddText(hand, $"{CardName(card)}  {card.Attack}/{card.Vitality}  ·  {card.OfferingCost} Offerings");
    }

    private void RenderChoices(FixtureView view)
    {
        Clear(choices);
        AddHeading(choices, "Actions");
        if (view.RequiredActor != view.Viewer || view.Decision is not { } decision)
        {
            var message = view.RequiredActor is { } actor
                ? $"Waiting for {SeatName(actor)}."
                : "No decision available.";
            AddText(choices, message);
            return;
        }

        if (submissionPending)
            AddText(choices, "Waiting for the submitted action.");
        if (decision.Candidates.IsEmpty)
            AddText(choices, "No actions available.");

        var attackers = decision.Candidates
            .Select(candidate => candidate.Action)
            .OfType<FixtureAction.DeclareAttack>()
            .Select(attack => attack.Attacker)
            .Distinct()
            .ToArray();

        if (attackers.Length > 0)
        {
            if (selectedAttacker is { } selected && !attackers.Contains(selected))
                selectedAttacker = null;

            AddText(choices, "Choose an attacking Being");
            var sources = new HFlowContainer();
            choices.AddChild(sources);

            var targets = new VBoxContainer();
            var group = new ButtonGroup();
            foreach (var attacker in attackers)
            {
                var button = new Button
                {
                    Text = BeingName(view, attacker),
                    ToggleMode = true,
                    ButtonGroup = group,
                    ButtonPressed = selectedAttacker == attacker,
                    Disabled = submissionPending,
                };
                button.Pressed += () =>
                {
                    selectedAttacker = attacker;
                    RenderTargets(targets, view, decision);
                };
                sources.AddChild(button);
            }
            choices.AddChild(targets);
            RenderTargets(targets, view, decision);
        }

        foreach (var candidate in decision.Candidates)
        {
            if (candidate.Action is not FixtureAction.DeclareAttack)
                AddChoice(choices, view, decision.Token, candidate);
        }
    }

    private void RenderTargets(VBoxContainer targets, FixtureView view, FixtureDecision decision)
    {
        Clear(targets);
        if (selectedAttacker is not { } attacker)
            return;

        AddText(targets, "Choose a target");
        foreach (var candidate in decision.Candidates)
        {
            if (candidate.Action is FixtureAction.DeclareAttack attack && attack.Attacker == attacker)
                AddChoice(targets, view, decision.Token, candidate);
        }
    }

    private void AddChoice(VBoxContainer parent, FixtureView view, FixtureDecisionToken token, FixtureCandidate candidate)
    {
        var label = ActionName(view, candidate.Action);
        label += CostLabel(candidate.Cost);
        var button = new Button
        {
            Text = label,
            TooltipText = candidate.Explanation ?? "",
            Disabled = submissionPending,
        };
        button.Pressed += () =>
        {
            if (!submissionPending && currentView?.Viewer == view.Viewer && currentView.Decision?.Token == token)
                ActionSelected?.Invoke(token, candidate.Action);
        };
        parent.AddChild(button);
    }

    private static string ActionName(FixtureView view, FixtureAction action) => action switch
    {
        FixtureAction.Play play => $"Play {HandName(view, play.Card)}",
        FixtureAction.Advance => $"Finish {WindowName(view.Window)}",
        FixtureAction.DeclareAttack { Target: FixtureAttackTarget.Being target } => $"Attack Being {BeingName(view, target.Id)}",
        FixtureAction.DeclareAttack { Target: FixtureAttackTarget.Shrine target } => $"Attack Shrine {ShrineName(view, target.Id)}",
        FixtureAction.Block block => $"Block with {BeingName(view, block.Blocker)}",
        FixtureAction.PassBlock => "Pass block",
        FixtureAction.RetainOne retain => $"Retain {HandName(view, retain.Card)}",
        FixtureAction.RetainNone => "Retain none",
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    private static string CostLabel(FixtureCost cost)
    {
        var parts = new List<string>();
        if (cost.Offerings != 0)
            parts.Add($"Offerings {cost.Offerings}");
        if (cost.Memory != 0)
            parts.Add($"Memory {cost.Memory}");
        if (cost.StandardAssaults != 0)
            parts.Add($"Assaults {cost.StandardAssaults}");
        return parts.Count == 0 ? "" : $"  ·  {string.Join(", ", parts)}";
    }

    private static string HandName(FixtureView view, FixtureInstanceId id) =>
        view.Hand.FirstOrDefault(card => card.Id == id) is { } card ? CardName(card) : id.Value;

    private static string BeingName(FixtureView view, FixtureInstanceId id) =>
        view.Seats.SelectMany(seat => seat.Battlefield).FirstOrDefault(being => being.Card.Id == id) is { } being
            ? CardName(being.Card)
            : id.Value;

    private static string ShrineName(FixtureView view, FixtureShrineId id) =>
        view.Seats.SelectMany(seat => seat.Shrines).FirstOrDefault(shrine => shrine.Id == id) is { } shrine
            ? $"{shrine.Name} [{id.Value}]"
            : id.Value;

    private static string CardName(FixtureCardView card) => $"{card.Name} [{card.Id.Value}]";

    private static string SeatName(FixtureSeat seat) => seat == FixtureSeat.Seat1 ? "Seat 1" : "Seat 2";

    private static string WindowName(FixtureWindow window) => window switch
    {
        FixtureWindow.Main1 => "Main 1",
        FixtureWindow.Combat => "Combat",
        FixtureWindow.PendingDefense => "Pending defense",
        FixtureWindow.Main2 => "Main 2",
        FixtureWindow.Retain => "Retain",
        FixtureWindow.Terminal => "Duel complete",
        _ => throw new ArgumentOutOfRangeException(nameof(window)),
    };

    private static string RejectionName(FixtureRejection rejection) => rejection switch
    {
        FixtureRejection.InvalidSubmission => "invalid submission",
        FixtureRejection.WrongActor => "wrong Seat",
        FixtureRejection.StaleDecision => "stale decision",
        FixtureRejection.IllegalChoice => "illegal choice",
        FixtureRejection.CostUnavailable => "cost unavailable",
        FixtureRejection.SessionClosed => "session closed",
        _ => throw new ArgumentOutOfRangeException(nameof(rejection)),
    };

    private static void Clear(Container parent)
    {
        foreach (var child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    private static void AddText(Container parent, string text) =>
        parent.AddChild(new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart });

    private static void AddHeading(Container parent, string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 19);
        parent.AddChild(label);
    }
}
