using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MythicDuel.App.FixtureCheckpointFiles;
using MythicDuel.App.Session;
using MythicDuel.Engine.FixtureCombat.Calculation;
using MythicDuel.Engine.FixtureCombat.Resolution;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Session;
using MythicDuel.Support.MD006T;
using Raqia.Kernel;
using Raqia.Runtime.Checkpoints;
using Raqia.Runtime.Contracts.Checkpoints;
using Raqia.Runtime.Scheduling;

namespace MythicDuel.Support.MD007D;

internal static partial class Program
{
    public static int RunExchange(string host, string executable, string[] args)
    {
        try
        {
            Require(args is ["identify", _] or ["control", _, _] or ["restore", _, _, _, _] or ["refuse", _, _],
                "Use identify OUT, control ANSWER OUT, restore pending|queued ANSWER INPUT OUT, or refuse INPUT OUT.");
            var output = args[^1];
            Require(Path.IsPathFullyQualified(output) && Directory.Exists(output) &&
                !Directory.EnumerateFileSystemEntries(output).Any(), "Use an empty private absolute output directory.");
            var package = Path.Combine(Path.GetDirectoryName(executable)!, "content", "fixture");
            using var app = new FixtureSessionApplication(package);
            Identify(host, executable, app, package, output);

            switch (args)
            {
                case ["control", var answer, _]:
                    Control(app, package, answer, output);
                    break;
                case ["restore", var split, var answer, var input, _]:
                    RestoreExchange(app, split, answer, input, output);
                    break;
                case ["refuse", var input, _]:
                    RefuseChangedPackage(app, package, input, output);
                    break;
            }

            Console.WriteLine($"MD-008X PASS {host} {args[0]}");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"MD-008X FAIL {error}");
            return 1;
        }
    }

    private static void Control(FixtureSessionApplication app, string package, string answer, string output)
    {
        using var host = Declare(app, package);
        ObservePending(host, false, output);
        Save(Path.Combine(output, "pending.json"), host);
        var request = Prepare(host, Second, ReplyNumber, Answer(answer));
        Queue(host, Second, request);
        ObservePending(host, true, output);
        Save(Path.Combine(output, "queued.json"), host);
        ContinueExchange(host, request, output);
    }

    private static void RestoreExchange(FixtureSessionApplication app, string split, string answer, string input, string output)
    {
        Require(split is "pending" or "queued", "Expected a pending or queued idle split.");
        Require(Path.IsPathFullyQualified(input), "Use an absolute input path.");
        var bytes = File.ReadAllBytes(input);
        using var host = FixtureCheckpointFile.Restore(input, app);
        Require(Capture(host).AsSpan().SequenceEqual(bytes), "Restore must preserve the canonical file at the idle boundary.");
        Console.WriteLine($"opened at idle input={input} sha256={Hash(bytes)} session={host.InstanceId.Value}");
        ObservePending(host, split == "queued", output);

        var request = Reply(host, Answer(answer));
        if (split == "pending")
        {
            Require(Prepare(host, Second, ReplyNumber, request.Action) == request,
                "Restore must recover the original typed decision and unused reply key.");
            Queue(host, Second, request);
            ObservePending(host, true, output);
        }

        ContinueExchange(host, request, output);
        Require(File.ReadAllBytes(input).AsSpan().SequenceEqual(bytes), "Restore must preserve the exchanged input file.");
    }

    private static FixtureAction Answer(string name) => Replies.Single(reply => reply.Name == name).Action;

    private static void ObservePending(FixtureSessionHost host, bool queued, string output)
    {
        var views = CheckPending(host, queued);
        var filename = queued ? "queued-views.json" : "pending-views.json";
        File.WriteAllText(Path.Combine(output, filename), views);
    }

    private static void ContinueExchange(FixtureSessionHost host, FixtureSubmission request, string output)
    {
        var trace = Continue(host, request, host.Capture());
        File.WriteAllText(Path.Combine(output, "continuation.txt"), trace);
        Save(Path.Combine(output, "future.json"), host);
    }

    private static void RefuseChangedPackage(FixtureSessionApplication app, string package, string input, string output)
    {
        Require(Path.IsPathFullyQualified(input), "Use an absolute input path.");
        var bytes = File.ReadAllBytes(input);
        var previous = CheckpointCodec.Decode(bytes);
        Require(previous.Composition != app.Identity && RaiderAttack(app) == 4,
            "Expected the original save with a different identity and the edited Raider Attack in the compiled package.");
        using var incumbent = Declare(app, package);
        var selected = incumbent;
        var actor = selected.BindActor(Second);
        var id = selected.InstanceId;
        var views = CheckPending(selected, false);
        var pass = Prepare(selected, Second, ReplyNumber, new FixtureAction.PassBlock());
        var before = Path.Combine(output, "before-refusal.json");
        var after = Path.Combine(output, "after-refusal.json");
        Save(before, selected);
        try
        {
            using var candidate = FixtureCheckpointFile.Restore(input, app);
            selected = candidate;
            throw new InvalidOperationException("Restore accepted the old composition.");
        }
        catch (InvalidOperationException error) when (error.Message ==
            "session.composition-mismatch: Checkpoint composition differs from the fixed composition.")
        {
            Console.WriteLine($"compatibility refusal input={input} sha256={Hash(bytes)} " +
                $"old={previous.Composition.AuthoritativeHash} current={app.Identity.AuthoritativeHash} {error.Message}");
        }

        Save(after, selected);
        Require(ReferenceEquals(selected, incumbent) && selected.InstanceId == id &&
            ReferenceEquals(actor, selected.BindActor(Second)) && Views(selected) == views &&
            Prepare(selected, Second, ReplyNumber, pass.Action) == pass &&
            File.ReadAllBytes(before).AsSpan().SequenceEqual(File.ReadAllBytes(after)),
            "Compatibility refusal must preserve the selected session, actor, decision and canonical checkpoint.");
        Console.WriteLine($"selection before={id.Value} after={selected.InstanceId.Value} samePort=true sameViews=true");
        var pending = selected.Capture();
        Queue(selected, Second, pass);
        Finish(selected, Second, pass);
        var resolved = selected.Capture();
        var position = selected.ReadPosition();
        Require(position is { Window: FixtureWindow.Combat, PendingAttack: null, Result: null } &&
            position.For(First).StandardAssaultsRemaining == 1 &&
            position.For(Second).Shrines.Single(shrine => shrine.Id == Shrine).Damage == 4 &&
            resolved.RandomStreams.SequenceEqual(pending.RandomStreams) &&
            resolved.UndeliveredFacts.Take(pending.UndeliveredFacts.Length).SequenceEqual(pending.UndeliveredFacts) &&
            resolved.UndeliveredFacts.Length == pending.UndeliveredFacts.Length + 1 &&
            FixtureCombatFacts.Decode(resolved.UndeliveredFacts[^1]) == new FixtureCombatFact.ShrineDamaged(Shrine, 4, 4) &&
            File.ReadAllBytes(input).AsSpan().SequenceEqual(bytes),
            "The incumbent's original Pass must resolve once using the edited Attack and preserve the input.");
        Save(Path.Combine(output, "after-pass.json"), selected);
    }

    private static int RaiderAttack(FixtureSessionApplication app) => app.Setup.Definition(new("fixture.raider")).Attack;

    private static void Identify(string host, string executable, FixtureSessionApplication app, string package, string output)
    {
        var assemblies = new[]
        {
            typeof(FixtureSessionApplication).Assembly, typeof(DuelOwner).Assembly,
            typeof(RuntimeComposition).Assembly, typeof(Checkpoint).Assembly, typeof(LifetimeScope).Assembly,
        };
        var identity = new
        {
            app.Identity,
            Runtime = RuntimeInformation.FrameworkDescription,
            Architecture = RuntimeInformation.ProcessArchitecture.ToString(),
            Phase = "fixture",
            Systems = Array.Empty<string>(),
            Plugin = DuelOwner.PluginId,
            Owner = DuelOwner.OwnerId.Value,
            Policy = "MD-007D scripted typed actors, seed 123, no ranked bot",
            Assemblies = assemblies.ToDictionary(assembly => Path.GetFileName(assembly.Location),
                assembly => Hash(File.ReadAllBytes(assembly.Location))),
            PackageFiles = Directory.EnumerateFiles(package, "*", SearchOption.AllDirectories)
                .Order(StringComparer.Ordinal)
                .ToDictionary(path => Path.GetRelativePath(package, path), path => Hash(File.ReadAllBytes(path))),
            CompiledSetup = Hash(app.Setup.Encode().Span),
            RaiderAttack = RaiderAttack(app),
        };
        File.WriteAllText(Path.Combine(output, "identity.json"), JsonSerializer.Serialize(identity));

        Console.WriteLine($"host={host} pid={Environment.ProcessId} cwd={Environment.CurrentDirectory} " +
            $"process={Environment.ProcessPath} executable={executable} sha256={Hash(File.ReadAllBytes(executable))} package={package}");
        Console.WriteLine($"os={RuntimeInformation.OSDescription}");
        foreach (var assembly in assemblies.Concat([typeof(Program).Assembly, typeof(object).Assembly]))
            Console.WriteLine($"loaded {assembly.GetName().Version} {Hash(File.ReadAllBytes(assembly.Location))} {assembly.Location}");
        Console.WriteLine(JsonSerializer.Serialize(identity));
    }

    private static byte[] Capture(FixtureSessionHost host) => CheckpointCodec.Encode(host.Capture());

    private static void Save(string path, FixtureSessionHost host)
    {
        Require(!File.Exists(path), "Use a fresh save path.");
        FixtureCheckpointFile.Save(path, host);
        Require(File.ReadAllBytes(path).AsSpan().SequenceEqual(Capture(host)), "The file must contain the canonical checkpoint.");
        Describe(Path.GetFileName(path), host.Capture());
    }

    private static string Describe(string label, Checkpoint checkpoint)
    {
        var rng = checkpoint.RandomStreams.Single();
        var line = $"{label} step={checkpoint.Execution.Step.Value} revision={checkpoint.Execution.Revision.Value} " +
            $"queued={checkpoint.PendingCommands.Length} sha256={Hash(CheckpointCodec.Encode(checkpoint))} " +
            $"owner={Hash(checkpoint.Owners.Single().Data.Span)} " +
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

    private static string PackageHashes(string package) =>
        string.Join('\n', Directory.EnumerateFiles(package, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(path => $"{Path.GetRelativePath(package, path)} {Hash(File.ReadAllBytes(path))}"));

    private static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
