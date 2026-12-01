using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MythicDuel.App.FixtureCheckpointFiles;
using MythicDuel.App.Session;
using MythicDuel.Engine.Session;
using MythicDuel.Engine.Sim.CheckpointChild;
using MythicDuel.Support.MD006T;
using Raqia.Kernel;
using Raqia.Runtime.Checkpoints;
using Raqia.Runtime.Contracts.Checkpoints;
using Raqia.Runtime.Scheduling;

namespace MythicDuel.Support.MD007D;

internal static partial class Program
{
    private static async Task<int> Main(string[] args)
    {
        switch (args)
        {
            case ["verify", var dotnet, var parentPackage, var childPackage, var work, var saves]:
                await Verify(dotnet, parentPackage, childPackage, work, saves);
                return 0;
            case ["resume", var split, var answer, var package, var input, var output]:
                Resume(split, answer, package, input, output);
                return 0;
            default:
                Console.Error.WriteLine("Use verify DOTNET PARENT_PACKAGE CHILD_PACKAGE WORK SAVES or " +
                    "resume pending|queued block-a|block-b|pass PACKAGE INPUT OUTPUT.");
                return 2;
        }
    }

    private static async Task Verify(string dotnet, string package, string childPackage, string work, string saves)
    {
        Require(Directory.Exists(work) && Directory.Exists(saves) && !Directory.EnumerateFileSystemEntries(saves).Any(),
            "Use a private work directory and an empty private save directory.");
        using var app = new FixtureSessionApplication(package);
        var identity = Identify(app, package);
        Require(PackageHashes(package) == PackageHashes(childPackage), "Package copies must match physically.");
        var pending = Path.Combine(saves, "pending.json");
        var children = new HashSet<int> { Environment.ProcessId };

        foreach (var (answer, action) in Replies)
        {
            Console.WriteLine($"control {answer}");
            using var host = Declare(app, package);
            var pendingView = CheckPending(host, queued: false);
            if (!File.Exists(pending))
                Save(pending, host);
            else
                Require(File.ReadAllBytes(pending).AsSpan().SequenceEqual(Capture(host)),
                    "Every independent control must reach the same published pending save.");

            var request = Prepare(host, Second, ReplyNumber, action);
            Queue(host, Second, request);
            var queuedView = CheckPending(host, queued: true);
            var queued = Path.Combine(saves, $"{answer}-queued.json");
            Save(queued, host);
            var boundary = host.Capture();
            var future = Continue(host, request, boundary);
            var successor = Path.Combine(saves, $"{answer}-future.json");
            Save(successor, host);
            var expected = File.ReadAllBytes(successor);

            foreach (var (split, input, view) in new[] { ("pending", pending, pendingView), ("queued", queued, queuedView) })
            {
                var childWork = Directory.CreateDirectory(Path.Combine(work, $"{answer}-{split}")).FullName;
                var childOutput = Path.Combine(saves, $"{answer}-{split}-resumed.json");
                var childArgs = new[] { typeof(Program).Assembly.Location, "resume", split, answer, childPackage, input, childOutput };
                var inputBefore = File.ReadAllBytes(input);
                Console.WriteLine($"child cwd={childWork} argv={JsonSerializer.Serialize(new[] { dotnet }.Concat(childArgs))}");
                using var child = CheckpointChildProcess.Start(dotnet, childWork, childArgs);
                Require(children.Add(child.Id), "Expected a distinct process PID for each restore.");
                using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                try
                {
                    await child.WaitForExitAsync(limit.Token);
                }
                catch (OperationCanceledException) when (limit.IsCancellationRequested)
                {
                    child.Kill(entireProcessTree: true);
                    await child.WaitForExitAsync();
                    throw new TimeoutException($"Fresh {answer}/{split} process {child.Id} exceeded 30 seconds.");
                }
                Console.WriteLine($"child {answer}/{split} pid={child.Id} exit={child.ExitCode}");
                Require(child.ExitCode == 0, $"Fresh {answer}/{split} restore failed.");
                Require(File.ReadAllText(Path.Combine(childWork, "identity.txt")) == identity,
                    "Parent and child must load identical authoritative artifacts, package bytes and runtime.");
                Require(File.ReadAllText(Path.Combine(childWork, "boundary-view.json")) == view,
                    "The restored actor views must match the parent, including order, token and feedback.");
                Require(File.ReadAllText(Path.Combine(childWork, "continuation.txt")) == future,
                    "The queued defense, resolution, recycle and next-command checkpoints must match the control.");
                Require(File.ReadAllBytes(childOutput).AsSpan().SequenceEqual(expected) &&
                    File.ReadAllBytes(input).AsSpan().SequenceEqual(inputBefore),
                    "The complete canonical future must match and the child must preserve its source save.");
            }
        }
        CheckRefusal(app, package, pending, saves);
        Require(PackageHashes(package) == PackageHashes(childPackage) && Identify(app, package) == identity,
            "Both package copies and the running build must remain unchanged.");
        Console.WriteLine("Both disk boundaries matched uninterrupted control for all three replies.");
    }

    private static void Resume(string split, string answer, string package, string input, string output)
    {
        Require(split is "pending" or "queued", "Unknown restore boundary.");
        Require(!File.Exists(output) && !File.Exists("identity.txt") &&
            !File.Exists("boundary-view.json") && !File.Exists("continuation.txt"),
            "Use a new successor file and a fresh private resume directory.");
        var action = Replies.Single(reply => reply.Name == answer).Action;
        using var app = new FixtureSessionApplication(package);
        File.WriteAllText("identity.txt", Identify(app, package));
        var bytes = File.ReadAllBytes(input);
        using var host = FixtureCheckpointFile.Restore(input, app);
        Require(Capture(host).AsSpan().SequenceEqual(bytes), "Restore must retain the complete canonical checkpoint.");
        Describe("restored", host.Capture());
        File.WriteAllText("boundary-view.json", CheckPending(host, queued: split == "queued"));

        var request = Reply(host, action);
        if (split == "pending")
        {
            Require(Prepare(host, Second, ReplyNumber, action) == request,
                "Restore must recover the exact unused reply key and token.");
            Queue(host, Second, request);
            CheckPending(host, queued: true);
        }

        File.WriteAllText("continuation.txt", Continue(host, request, host.Capture()));
        Save(output, host);
    }

    private static string Identify(FixtureSessionApplication app, string package)
    {
        var authoritative = new[]
        {
            typeof(FixtureSessionApplication).Assembly, typeof(DuelOwner).Assembly,
            typeof(RuntimeComposition).Assembly, typeof(Checkpoint).Assembly, typeof(LifetimeScope).Assembly,
        };
        var assemblies = authoritative.Concat([typeof(Program).Assembly, typeof(object).Assembly]);
        var hashes = string.Join('\n', assemblies.Select(assembly =>
            $"{Path.GetFileName(assembly.Location)} {Hash(File.ReadAllBytes(assembly.Location))}"));
        var identity = $"composition={app.Identity.AuthoritativeHash} target={app.Identity.RuntimeTarget}\n" +
            $"runtime={RuntimeInformation.FrameworkDescription} arch={RuntimeInformation.ProcessArchitecture} os={RuntimeInformation.OSDescription}\n" +
            $"dotnet={Hash(File.ReadAllBytes(Environment.ProcessPath!))}\n{hashes}\n{PackageHashes(package)}";
        Console.WriteLine($"process pid={Environment.ProcessId} cwd={Environment.CurrentDirectory} package={package} " +
            $"dotnet={Environment.ProcessPath} assembly={typeof(Program).Assembly.Location}\n{identity}");
        return identity;
    }

    private static string PackageHashes(string package) =>
        string.Join('\n', Directory.EnumerateFiles(package, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(path => $"{Path.GetRelativePath(package, path)} {Hash(File.ReadAllBytes(path))}"));

    private static byte[] Capture(FixtureSessionHost host) => CheckpointCodec.Encode(host.Capture());

    private static void Save(string path, FixtureSessionHost host)
    {
        Require(!File.Exists(path), "The save path must be fresh.");
        FixtureCheckpointFile.Save(path, host);
        Require(File.ReadAllBytes(path).AsSpan().SequenceEqual(Capture(host)), "Save must contain exactly the captured bytes.");
        Describe(Path.GetFileName(path), host.Capture());
    }

    private static string Describe(string label, Checkpoint checkpoint)
    {
        var rng = checkpoint.RandomStreams.Single();
        var bytes = CheckpointCodec.Encode(checkpoint);
        var owner = checkpoint.Owners.Single().Data;
        var line = $"{label} step={checkpoint.Execution.Step.Value} revision={checkpoint.Execution.Revision.Value} " +
            $"queued={checkpoint.PendingCommands.Length} bytes={bytes.Length} save={Hash(bytes)} owner={Hash(owner.Span)} " +
            $"rng={rng.Stream.Value}/{rng.Algorithm} state={rng.State} increment={rng.Increment}";
        Console.WriteLine(line);
        foreach (var fact in checkpoint.UndeliveredFacts)
            Console.WriteLine($"  fact {fact.Kind.Value} {Encoding.UTF8.GetString(fact.Payload.Span)}");
        return line;
    }

    private static string Views(FixtureSessionHost host) => JsonSerializer.Serialize(new[]
    {
        ActorComparison.Capture(host.BindActor(First).Refresh()),
        ActorComparison.Capture(host.BindActor(Second).Refresh()),
    });

    private static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
