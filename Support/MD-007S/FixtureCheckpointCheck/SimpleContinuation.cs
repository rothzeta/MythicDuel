using System.Security.Cryptography;
using MythicDuel.App.FixtureCheckpointFiles;
using MythicDuel.App.FixtureHostContract;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using MythicDuel.Engine.Sim.CheckpointChild;
using Raqia.Runtime.Checkpoints;
using Raqia.Runtime.Contracts.Checkpoints;
using Raqia.Runtime.Contracts.Commands;

namespace MythicDuel.Support.FixtureCheckpointCheck;

internal static class SimpleContinuation
{
    private const FixtureSeat Seat = FixtureSeat.Seat1;
    private const ulong Seed = 123;

    internal static async Task VerifyAsync(string dotnet, string package, string scratch)
    {
        dotnet = Path.GetFullPath(dotnet);
        package = Path.GetFullPath(package);
        var parentDirectory = Path.GetFullPath(scratch);
        var childDirectory = Path.Combine(parentDirectory, "child process");
        Directory.CreateDirectory(childDirectory);
        var save = Path.Combine(parentDirectory, "fixture.json");
        var successor = Path.Combine(childDirectory, "successor.json");
        Require(!File.Exists(save) && !File.Exists(successor), "Use fresh private scratch for the process check.");
        DescribeProcess("parent", package, save);

        var first = Play("command-1", "d-1", "S1-C0001");
        var next = Play("command-2", "d-2", "S1-C0003");
        using var application = new FixtureSessionApplication(package);
        using var control = application.Create(new(package, Seed));
        Commit(control, first);
        var boundary = control.Capture();
        var boundaryBytes = CheckpointCodec.Encode(boundary);
        var seat = control.ReadPosition().For(Seat);
        Require(boundary.Execution is { Step.Value: 1, Revision.Value: 1 } && boundary.PendingCommands.IsEmpty &&
            seat is { Offerings: 0, Hand.Length: 4 } &&
            seat.Battlefield.Single() is { IsReady: false, EnteredOnTurn: 1, Card.Id.Value: "S1-C0001" },
            "The saved owner must contain exactly the exhausted Hunter after the first Play.");
        FixtureCheckpointFile.Save(save, control);
        Require(File.ReadAllBytes(save).AsSpan().SequenceEqual(boundaryBytes), "Save must publish the exact captured bytes.");
        Console.WriteLine($"seed={Seed} composition={boundary.Composition.AuthoritativeHash} target={boundary.Composition.RuntimeTarget}");
        DescribeBoundary("saved", boundary, boundaryBytes);

        Retry(control, first, boundaryBytes);
        Commit(control, next);
        var expected = control.Capture();
        var expectedBytes = CheckpointCodec.Encode(expected);
        CheckAtomicPublication(parentDirectory, boundaryBytes, expectedBytes, control);

        string[] childArguments =
        [
            typeof(SimpleContinuation).Assembly.Location, "resume", package, save, successor,
            first.Key.Value, first.Token.Value, Card(first).Value,
            next.Key.Value, next.Token.Value, Card(next).Value,
        ];
        using var child = CheckpointChildProcess.Start(dotnet, childDirectory, childArguments);
        Require(child.Id != Environment.ProcessId, "Resume must run in a separate process.");
        await child.WaitForExitAsync();
        Console.WriteLine($"child process pid={child.Id} exit={child.ExitCode}");
        Require(child.ExitCode == 0, "The fresh child failed to restore or continue the fixture.");

        var actualBytes = File.ReadAllBytes(successor);
        var actual = CheckpointCodec.Decode(actualBytes);
        Require(actual.Owners.SequenceEqual(expected.Owners), "The successor owner values differ.");
        Require(actual.UndeliveredFacts.SequenceEqual(expected.UndeliveredFacts) &&
            actual.UndeliveredFacts.Select(FixturePlay.DecodeFact).SequenceEqual(
                [new(1, Seat, new("S1-C0001"), new("hunter")), new(2, Seat, new("S1-C0003"), new("scout"))]),
            "Both branches must retain the ordered Hunter and Scout facts exactly once.");
        Require(actual.RandomStreams.Length == 1 && actual.RandomStreams.SequenceEqual(expected.RandomStreams) &&
            actual.RandomStreams.SequenceEqual(boundary.RandomStreams), "Both Plays must preserve the same owned RNG stream.");
        Require(actualBytes.AsSpan().SequenceEqual(expectedBytes), "The complete canonical successors differ.");
        Require(File.ReadAllBytes(save).AsSpan().SequenceEqual(boundaryBytes), "The child changed the source checkpoint.");
        DescribeBoundary("matched successor", actual, actualBytes);
        Console.WriteLine("Fresh-process fixture checkpoint checks passed.");
    }

    internal static void Resume(string package, string save, string successor, FixtureSubmission first, FixtureSubmission next)
    {
        package = Path.GetFullPath(package);
        save = Path.GetFullPath(save);
        successor = Path.GetFullPath(successor);
        Require(!File.Exists(successor), "The successor must be a new file separate from the input checkpoint.");
        DescribeProcess("child", package, save);

        var boundaryBytes = File.ReadAllBytes(save);
        var boundary = CheckpointCodec.Decode(boundaryBytes);
        using var application = new FixtureSessionApplication(package);
        using var restored = FixtureCheckpointFile.Restore(save, application);
        Require(application.Identity == boundary.Composition &&
            DuelPositionCodec.Encode(restored.ReadPosition()).Equals(boundary.Owners.Single().Data),
            "Restore changed the composition or the saved owner value.");
        var retained = boundary.Ledger.Single(entry =>
            entry.Receipt.Key == new CommandKey(FixtureSessionHost.IssuerFor(Seat), new(first.Key.Value)));
        Require(restored.BindRawCommands(Seat).ReadReceipt(new(first.Key.Value)) == retained.Receipt,
            "Restore changed the stored receipt.");
        var restoredBoundary = restored.Capture();
        DescribeBoundary("restored", restoredBoundary, CheckpointCodec.Encode(restoredBoundary));

        Retry(restored, first, boundaryBytes);
        Commit(restored, next);
        FixtureCheckpointFile.Save(successor, restored);
        Console.WriteLine($"child successor={successor}");
    }

    internal static FixtureSubmission Play(string key, string token, string card) =>
        new(new(key), new(token), new FixtureAction.Play(new(card)));

    private static FixtureInstanceId Card(FixtureSubmission play) => ((FixtureAction.Play)play.Action).Card;

    private static void Retry(FixtureSessionHost host, FixtureSubmission play, byte[] boundaryBytes)
    {
        var actor = host.BindActor(Seat);
        var commands = host.BindRawCommands(Seat);
        var receipt = commands.ReadReceipt(new(play.Key.Value));
        var committed = new FixtureCommandFeedback.Committed(play.Key);
        Require(receipt is { Status: CommandStatus.Committed } && receipt.Key.Issuer == FixtureSessionHost.IssuerFor(Seat) &&
            actor.Poll(play.Key) == committed && actor.Submit(play) == committed &&
            commands.ReadReceipt(new(play.Key.Value)) == receipt &&
            CheckpointCodec.Encode(host.Capture()).AsSpan().SequenceEqual(boundaryBytes),
            "An identical retry must return the stored actor-local receipt and preserve the entire boundary.");
        DescribeReceipt("retry", play, receipt!);
    }

    private static void Commit(FixtureSessionHost host, FixtureSubmission play)
    {
        var actor = host.BindActor(Seat);
        var commands = host.BindRawCommands(Seat);
        var previous = host.Capture();
        var decision = actor.Refresh().Decision;
        Require(decision?.Token == play.Token && decision.Candidates.Any(candidate => candidate.Action == play.Action),
            "Expected the exact legal Play and decision token.");
        Require(host.NextCommandKey(Seat) == play.Key && commands.Issuer == FixtureSessionHost.IssuerFor(Seat) &&
            actor.Poll(play.Key) is null && commands.ReadReceipt(new(play.Key.Value)) is null,
            "Expected a fresh key in the persistent issuer's ledger.");
        var queued = new FixtureCommandFeedback.Queued(play.Key);
        Require(actor.Submit(play) == queued && actor.Poll(play.Key) == queued,
            "The fresh command must be admitted before it commits.");
        Require(host.Step(1) == FixtureStepResult.AwaitingInput &&
            actor.Poll(play.Key) == new FixtureCommandFeedback.Committed(play.Key), "The Play must reach a committed receipt.");
        var receipt = commands.ReadReceipt(new(play.Key.Value));
        Require(receipt is { Status: CommandStatus.Committed } && receipt.Sequence == previous.Execution.NextAdmission &&
            receipt.Revision?.Value == previous.Execution.Revision.Value + 1,
            "The fresh command must commit once at the next sequence and world revision.");
        DescribeReceipt("new", play, receipt!);
    }

    private static void CheckAtomicPublication(string directory, byte[] boundary, byte[] successor, FixtureSessionHost host)
    {
        var replacement = Path.Combine(directory, "replacement.json");
        File.WriteAllBytes(replacement, boundary);
        using (var reader = File.Open(replacement, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            FixtureCheckpointFile.Save(replacement, host);
            using var previous = new MemoryStream();
            reader.CopyTo(previous);
            Require(previous.ToArray().AsSpan().SequenceEqual(boundary) &&
                File.ReadAllBytes(replacement).AsSpan().SequenceEqual(successor),
                "Publication must replace the file while a retained reader keeps the prior bytes.");
        }

        var blocked = Directory.CreateDirectory(Path.Combine(directory, "occupied.json")).FullName;
        var sentinel = Path.Combine(blocked, "previous.json");
        File.WriteAllBytes(sentinel, boundary);
        try
        {
            FixtureCheckpointFile.Save(blocked, host);
            throw new InvalidOperationException("Publication over a nonempty directory must fail.");
        }
        catch (IOException)
        {
            Require(File.ReadAllBytes(sentinel).AsSpan().SequenceEqual(boundary) &&
                !Directory.EnumerateFiles(directory, ".checkpoint-*.tmp").Any(),
                "A failed publication must retain existing data and remove its temporary file.");
        }

        Console.WriteLine("Atomic replacement preserved a retained reader. Failed publication preserved existing data and left no temporary file.");
    }

    private static void DescribeProcess(string role, string package, string save) =>
        Console.WriteLine($"{role} pid={Environment.ProcessId} cwd={Environment.CurrentDirectory} " +
            $"runtime={Environment.Version} package={package} save={save}");

    private static void DescribeBoundary(string label, Checkpoint checkpoint, byte[] bytes)
    {
        var random = checkpoint.RandomStreams.Single();
        var facts = string.Join(", ", checkpoint.UndeliveredFacts.Select(FixturePlay.DecodeFact)
            .Select(fact => $"{fact.Id}/{fact.Card.Value}/{fact.Definition.Value}"));
        Console.WriteLine($"{label} step={checkpoint.Execution.Step.Value} revision={checkpoint.Execution.Revision.Value} " +
            $"bytes={bytes.Length} sha256={Convert.ToHexString(SHA256.HashData(bytes))}");
        Console.WriteLine($"{label} facts=[{facts}] rng={random.Stream.Value}/{random.Algorithm} " +
            $"state={random.State} increment={random.Increment}");
    }

    private static void DescribeReceipt(string label, FixtureSubmission play, CommandReceipt receipt) =>
        Console.WriteLine($"{label} {receipt.Key.Issuer.Value}/{play.Key.Value} {play.Token.Value}/{Card(play).Value} " +
            $"status={receipt.Status} sequence={receipt.Sequence?.Value} revision={receipt.Revision?.Value}");

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
