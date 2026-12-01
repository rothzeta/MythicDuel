using System.Text;
using System.Text.Json;
using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Commands;

namespace MythicDuel.Support.MD007D;

internal static partial class Program
{
    private static string Commit(FixtureSessionHost host, FixtureSeat seat, int number, string token, FixtureAction action)
    {
        var request = Prepare(host, seat, number, token, action);
        Queue(host, seat, request);
        return Finish(host, seat, request);
    }

    private static FixtureSubmission Prepare(FixtureSessionHost host, FixtureSeat seat, int number, string token, FixtureAction action)
    {
        var actor = host.BindActor(seat);
        var raw = host.BindRawCommands(seat);
        var key = host.NextCommandKey(seat);
        var decision = actor.Refresh().Decision;
        Require(actor.Seat == seat && raw.Actor == FixturePlay.ActorFor(seat) &&
            raw.Issuer.Value == (seat == First ? "mythicduel.seat1" : "mythicduel.seat2") &&
            key.Value == $"command-{number}" && actor.Poll(key) is null && raw.ReadReceipt(new(key.Value)) is null &&
            decision?.Token.Value == token && decision.Candidates.Any(candidate => candidate.Action == action),
            $"Expected {seat}'s persistent issuer, unused command-{number} and exact legal {token} input {action}.");
        return new(key, decision!.Token, action);
    }

    private static void Queue(FixtureSessionHost host, FixtureSeat seat, FixtureSubmission request)
    {
        var before = host.Capture();
        var actor = host.BindActor(seat);
        var queued = new FixtureCommandFeedback.Queued(request.Key);
        Require(actor.Submit(request) == queued && actor.Poll(request.Key) == queued,
            "Submit and Poll must both report the new command as Queued.");
        var after = host.Capture();
        var pending = after.PendingCommands.Single();
        Require(after.Execution.Step == before.Execution.Step && after.Execution.Revision == before.Execution.Revision &&
            after.Header.Boundary.AdmittedThrough == before.Execution.NextAdmission &&
            before.Owners.SequenceEqual(after.Owners) && before.RandomStreams.SequenceEqual(after.RandomStreams) &&
            before.UndeliveredFacts.SequenceEqual(after.UndeliveredFacts) &&
            pending.Request.Id.Value == request.Key.Value && pending.Actor == FixturePlay.ActorFor(seat) &&
            pending.Key.Issuer == FixtureSessionHost.IssuerFor(seat),
            "Admission must persist only the queued command and ledger metadata at the idle boundary.");
    }

    private static string Finish(FixtureSessionHost host, FixtureSeat seat, FixtureSubmission request)
    {
        var actor = host.BindActor(seat);
        var queuedCapture = host.Capture();
        var before = Capture(host);
        var queued = new FixtureCommandFeedback.Queued(request.Key);
        var commit = new FixtureCommandFeedback.Committed(request.Key);
        var commandId = new CommandId(request.Key.Value);
        var key = new CommandKey(FixtureSessionHost.IssuerFor(seat), commandId);
        var raw = host.BindRawCommands(seat);
        var pending = queuedCapture.PendingCommands.Single();
        var ledger = queuedCapture.Ledger.Single(entry => entry.Receipt.Key == key);
        var receipt = raw.ReadReceipt(commandId);
        Require(actor.Poll(request.Key) == queued && actor.Submit(request with { }) == queued &&
            Capture(host).AsSpan().SequenceEqual(before) &&
            receipt is { Status: CommandStatus.Queued, Revision: null, Reason: null } &&
            receipt.Key == key && receipt == ledger.Receipt &&
            ledger.Actor == raw.Actor && ledger.Fingerprint == pending.Request.Fingerprint &&
            queuedCapture.PendingCommandMetadata.Single().Sequence == receipt.Sequence,
            "Poll and identical retry must return the same outstanding receipt without a second admission.");

        var payload = Encoding.UTF8.GetString(ledger.Fingerprint.Payload.Span);
        var (action, expected) = ExpectedPayload(request);
        Require(ledger.Fingerprint.Action.Value == action && ledger.Fingerprint.SchemaVersion == 1 &&
            payload == expected, $"Expected the canonical {action} payload {expected}, got {payload}.");
        Require(host.Step(1) == FixtureStepResult.AwaitingInput && actor.Poll(request.Key) == commit,
            "The single bounded step must commit the queued command.");
        var after = host.Capture();
        var committed = raw.ReadReceipt(commandId);
        Require(after.PendingCommands.IsEmpty &&
            after.Execution.Step.Value == queuedCapture.Execution.Step.Value + 1 &&
            after.Execution.Revision.Value == queuedCapture.Execution.Revision.Value + 1 &&
            after.Execution.NextAdmission == queuedCapture.Execution.NextAdmission &&
            committed is { Status: CommandStatus.Committed, Reason: null } && committed.Key == key &&
            committed.Sequence == receipt!.Sequence && committed.Revision == after.Execution.Revision,
            "The same raw key and admission sequence must reach exactly one committed revision.");
        var terminal = Capture(host);
        Require(actor.Submit(request with { }) == commit && Capture(host).AsSpan().SequenceEqual(terminal),
            "Identical terminal retry must preserve the full committed checkpoint.");
        var line = $"{raw.Actor.Value} {key.Issuer.Value}/{commandId.Value} {action} {payload} " +
            $"Queued->Committed seq={committed!.Sequence?.Value} rev={committed.Revision?.Value} " +
            $"queued={Hash(before)} terminal={Hash(terminal)}";
        Console.WriteLine(line);
        return line;
    }

    private static (string Action, string Payload) ExpectedPayload(FixtureSubmission request)
    {
        var token = request.Token.Value;
        return request.Action switch
        {
            FixtureAction.Advance => ("mythicduel.fixture-advance", JsonSerializer.Serialize(new { token })),
            FixtureAction.RetainOne retain => ("mythicduel.fixture-retain", JsonSerializer.Serialize(new { token, card = retain.Card.Value })),
            FixtureAction.Play play => ("mythicduel.fixture-play", JsonSerializer.Serialize(new { token, card = play.Card.Value })),
            FixtureAction.DeclareAttack { Attacker: var attacker, Target: FixtureAttackTarget.Shrine target } =>
                ("mythicduel.fixture-attack", JsonSerializer.Serialize(new
                {
                    token,
                    attacker = attacker.Value,
                    target = new { kind = "shrine", id = new { value = target.Id.Value } },
                })),
            FixtureAction.Block block => ("mythicduel.fixture-defend", JsonSerializer.Serialize(new { token, blocker = block.Blocker.Value })),
            FixtureAction.PassBlock => ("mythicduel.fixture-defend", JsonSerializer.Serialize(new { token, blocker = (string?)null })),
            _ => throw new InvalidOperationException("Action is outside this scenario."),
        };
    }
}
