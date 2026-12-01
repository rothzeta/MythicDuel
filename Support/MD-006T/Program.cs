using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Support.MD006T;
using static MythicDuel.Engine.FixtureContracts.FixtureSeat;
using static MythicDuel.Support.MD006T.AuthoredObservations;

var opening = DefensePair(FixtureWindow.Combat);
var pending = DefensePair(FixtureWindow.PendingDefense);
DefenseOracle.CheckOpening(opening);
var pendingToken = DefenseOracle.CheckPending(pending);
var reversed = pending.Seat2.Decision!.Candidates.Reverse().ToImmutableArray();
var reordered = pending.Seat2 with { Decision = pending.Seat2.Decision with { Candidates = reversed } };
ActorComparison.EqualView("complete values ignore candidate storage order", pending.Seat2, reordered);
ActorComparison.RequireCandidates("membership ignores candidate storage order",
    DefenseOracle.Replies.Select(reply => (reply.Action, reply.Cost)), reversed);
ExpectMismatch("reordered public choices", "candidate order differs",
    () => ActorComparison.RequireCandidateOrder("public order", reordered.Decision));

var omitted = pending with { Seat2 = pending.Seat2 with
{
    Decision = pending.Seat2.Decision with { Candidates = pending.Seat2.Decision.Candidates.RemoveAt(1) }
} };
ExpectMismatch("omitted blocker", "candidate membership or cost differs",
    () => DefenseOracle.CheckPending(omitted));

var blockA = new FixtureAction.Block(DefenseOracle.A);
var blockB = new FixtureAction.Block(DefenseOracle.B);
var pass = new FixtureAction.PassBlock();
var afterA = DefensePair(FixtureWindow.Combat, blockA);
DefenseOracle.CheckResolved(blockA, afterA);
DefenseOracle.CheckResolved(blockB, DefensePair(FixtureWindow.Combat, blockB));
DefenseOracle.CheckResolved(pass, DefensePair(FixtureWindow.Combat, pass));
DefenseOracle.CheckOpening(DefensePair(FixtureWindow.Combat, zeroBlockers: true), exhaustBlockers: true);
DefenseOracle.CheckNoBlockers(DefensePair(FixtureWindow.Combat, pass, zeroBlockers: true));

var forged = new FixtureSubmission(new("forge-C"), pendingToken, DefenseOracle.ForgedBlock);
CheckDefenseRejection("forged C", pending, forged, FixtureRejection.IllegalChoice);
var newerPending = pending with
{
    Seat2 = pending.Seat2 with { Decision = pending.Seat2.Decision with { Token = new("D-next") } }
};
var stale = new FixtureSubmission(new("consumed-D"), pendingToken, blockA);
CheckDefenseRejection("stale D", newerPending, stale, FixtureRejection.StaleDecision);
var refusedKey = new FixtureCommandKey("closed-session");
CommandOracle.CheckAdmissionRefusal("closed admission", refusedKey, FixtureRejection.SessionClosed,
    null, new FixtureCommandFeedback.Rejected(refusedKey, FixtureRejection.SessionClosed), null);
Console.WriteLine("PASS defense opening, replies, no blockers, forged/stale and admission refusal");

var inputs = Inputs;
var left = History(inputs.LeftDraw, extraWork: false);
var right = History(inputs.RightDraw, extraWork: true);
HistoryOracle.CheckPair(inputs, left, right);
var trustedLeft = new TrustedHistory(inputs.LeftDraw.Id, 20, 20, 10, 10);
var trustedRight = new TrustedHistory(inputs.RightDraw.Id, 20, 21, 11, 12);
HistoryOracle.CheckTrustedDivergence(inputs, trustedLeft, trustedRight);
Console.WriteLine("PASS authored independent histories, receipts, trusted divergence and public reveal");

var fullView = ActorComparison.Capture(right.AfterIdle.Seat1);
var forbidden = JsonNode.Parse(fullView.GetRawText())!.AsObject();
forbidden["WorldRevision"] = 902;
var leakingView = JsonSerializer.SerializeToElement(forbidden);
ExpectMismatch("forbidden actor field", "$ field set differs",
    () => ActorComparison.EqualCapture("refresh", fullView, leakingView));

var fullReceipt = ActorComparison.CaptureReceipt(right.Advance.Submitted);
var forbiddenReceipt = JsonNode.Parse(fullReceipt.GetRawText())!.AsObject();
forbiddenReceipt["AdmissionSequence"] = 48;
ExpectMismatch("forbidden receipt field", "$ field set differs",
    () => ActorComparison.EqualCapture("submit", fullReceipt, JsonSerializer.SerializeToElement(forbiddenReceipt)));

ExpectMismatch("same hidden identity in both histories", "private identity or command key is visible",
    () => HistoryOracle.CheckPair(inputs, WithLeakedFeedback(left), WithLeakedFeedback(right)));
FixtureView HidePublicBeing(FixtureView view) => view with
{
    Seats = view.Seats.Select(seat => seat.Seat == Seat2 ? seat with { Battlefield = [] } : seat).ToImmutableArray()
};

var missingReveal = right with
{
    AfterReveal = new(HidePublicBeing(right.AfterReveal.Seat1), HidePublicBeing(right.AfterReveal.Seat2))
};
ExpectMismatch("lost public reveal", "expected drawn identity once on public Battlefield",
    () => HistoryOracle.CheckPair(inputs, left, missingReveal));

var earlyTerminal = right.Advance with { QueuedPoll = right.Advance.TerminalPoll };
ExpectMismatch("terminal receipt before host step", "pre-step poll",
    () => CommandOracle.CheckAdmitted("advance", inputs.AdvanceKey, earlyTerminal,
        new FixtureCommandFeedback.Committed(inputs.AdvanceKey)));
Console.WriteLine("MD-006T authored checks passed.");

HistoryTrace WithLeakedFeedback(HistoryTrace history)
{
    var pair = history.AfterIdle;
    var leak = pair.Seat1.PublicFeedback.Add($"Drew {inputs.RightDraw.Id.Value}.");
    return history with { AfterIdle = pair with
    {
        Seat1 = pair.Seat1 with { PublicFeedback = leak },
        Seat2 = pair.Seat2 with { PublicFeedback = leak }
    } };
}

static void CheckDefenseRejection(string label, ActorPair before, FixtureSubmission command, FixtureRejection reason)
{
    var receipt = new FixtureCommandFeedback.Rejected(command.Key, reason);
    var actor = before.Seat2 with { Revision = new(2), OwnFeedback = [receipt] };
    DefenseOracle.CheckRefusal(label, before, before with { Seat2 = actor }, Seat2, command.Key, reason,
        Admitted(receipt));
}

static void ExpectMismatch(string control, string diagnostic, Action check)
{
    try
    {
        check();
    }
    catch (ObservationMismatch exception) when (exception.Message.Contains(diagnostic, StringComparison.Ordinal))
    {
        Console.WriteLine($"DETECTED {control} - {exception.Message}");
        return;
    }

    throw new InvalidOperationException($"Negative control passed unexpectedly: {control}");
}

static ActorPair DefensePair(FixtureWindow window, FixtureAction? reply = null, bool zeroBlockers = false)
{
    var pending = window == FixtureWindow.PendingDefense;
    var required = pending ? Seat2 : Seat1;
    var blockA = reply == new FixtureAction.Block(DefenseOracle.A);
    var blockB = reply == new FixtureAction.Block(DefenseOracle.B);
    var spent = pending || reply is not null;

    FixtureView View(FixtureSeat viewer)
    {
        var seats = new[] { Seat1, Seat2 }.Select(SeatView).ToImmutableArray();
        var decision = viewer == required
            ? new FixtureDecision(new(pending ? "D" : spent ? "New combat" : "Opening combat"), Choices())
            : null;
        return new(viewer, new(1), 6, Seat1, window, required, seats, [], pending ? new(new("X"), new("S2-1")) : null,
            decision, null, pending ? ["Seat1 declared an attack on S2-1."] : [], []);
    }

    FixtureSeatView SeatView(FixtureSeat seat)
    {
        var allUnits = DefenseOracle.Beings.Where(unit => unit.Seat == seat);
        var units = allUnits.Select(unit => new FixtureBeingView(
            Card(unit.Id.Value, unit.Id.Value, 1, unit.Attack, unit.Vitality),
            blockA && unit.Id.Value == "A" ? 3 : blockA && unit.Id.Value == "X" ? 1 : 0,
            unit.Ready && !(spent && unit.Id.Value == "X") &&
            !(zeroBlockers && unit.Id.Value is "A" or "B"))).ToArray();
        var discard = blockB ? units.Where(unit => unit.Card.Id.Value is "X" or "B")
            .Select(unit => unit.Card).ToImmutableArray() : [];
        var shrines = DefenseOracle.Shrines.Where(shrine => shrine.Seat == seat).Select(shrine =>
            new FixtureShrineView(shrine.Id, shrine.Id.Value, 10,
                shrine.Id.Value == "S2-1" ? reply is FixtureAction.PassBlock ? 7 : 4 : 0)).ToImmutableArray();
        return new(seat, Deck(), 0, 1, new(seat == Seat1 ? 2 : 1, 3, 0, units.Length - discard.Length, 5,
            seat == Seat1 ? spent ? 1 : 2 : 0),
            units.Where(unit => !discard.Contains(unit.Card)).ToImmutableArray(), shrines, discard);
    }

    ImmutableArray<FixtureCandidate> Choices()
    {
        if (pending)
            return [new(new FixtureAction.Block(new("A")), default),
                new(new FixtureAction.Block(new("B")), default), new(new FixtureAction.PassBlock(), default)];

        var choices = ImmutableArray.CreateBuilder<FixtureCandidate>();
        foreach (var attacker in spent ? new[] { "Y" } : ["X", "Y"])
        {
            foreach (var unit in blockB ? new[] { "A", "C" } : ["A", "B", "C"])
                choices.Add(new(new FixtureAction.DeclareAttack(new(attacker), new FixtureAttackTarget.Being(new(unit))),
                    new(0, 0, 1)));
            foreach (var shrine in new[] { "S2-1", "S2-2", "S2-3" })
                choices.Add(new(new FixtureAction.DeclareAttack(new(attacker), new FixtureAttackTarget.Shrine(new(shrine))),
                    new(0, 0, 1)));
        }
        choices.Add(new(new FixtureAction.Advance(), default));
        return choices.ToImmutable();
    }

    return new(View(Seat1), View(Seat2));
}
