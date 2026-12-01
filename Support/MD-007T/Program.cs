using System.Runtime.InteropServices;
using MythicDuel.App.Session;
using MythicDuel.Engine.Session;
using Raqia.Kernel;
using Raqia.Runtime.Checkpoints;
using Raqia.Runtime.Contracts.Checkpoints;
using Raqia.Runtime.Scheduling;

namespace MythicDuel.Support.MD007T;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args is not ["batch" or "forced" or "compare", var packagePath, var artifactPath])
        {
            Console.Error.WriteLine("Usage: FixtureWorkload <batch|forced|compare> <package directory> <new artifact directory>");
            return 2;
        }

        var package = Path.GetFullPath(packagePath);
        var artifacts = Path.GetFullPath(artifactPath);
        if (Directory.Exists(artifacts))
        {
            Console.Error.WriteLine($"Artifact directory already exists: {artifacts}");
            return 2;
        }

        Directory.CreateDirectory(artifacts);
        try
        {
            var files = new Dictionary<string, string>
            {
                ["package.json"] = "1db3facd334234e0725b9a3a5125ccd009d85d642ded4068051273aee40fd4d5",
                ["duel.json"] = "d3b3b96ddd4451873590055570cdcbcbab760dc2bbcc70bdd483601a6e9175cb",
            };
            var packageDigests = files.Keys.ToDictionary(name => name, name => Evidence.HashFile(Path.Combine(package, name)));
            Evidence.Require(packageDigests.OrderBy(entry => entry.Key).SequenceEqual(files.OrderBy(entry => entry.Key)),
                "The physical fixture package differs from the frozen workload.");

            using var application = new FixtureSessionApplication(package);
            var assemblies = new[]
            {
                typeof(FixtureSessionApplication).Assembly,
                typeof(DuelOwner).Assembly,
                typeof(RuntimeComposition).Assembly,
                typeof(Checkpoint).Assembly,
                typeof(LifetimeScope).Assembly,
            };
            Evidence.WriteJson(Path.Combine(artifacts, "inputs.json"), new
            {
                Mode = args[0],
                RuntimeInformation.FrameworkDescription,
                Composition = application.Identity,
                PackageFiles = packageDigests,
                LoadedDlls = assemblies.ToDictionary(assembly => Path.GetFileName(assembly.Location),
                    assembly => Evidence.HashFile(assembly.Location)),
                RunnerDll = Evidence.HashFile(typeof(Program).Assembly.Location),
            });

            var workload = new FixtureWorkload(application, package, artifacts);
            return args[0] switch
            {
                "batch" => RunBatch(workload, artifacts),
                "forced" => RunForced(workload, artifacts),
                "compare" => RunComparison(workload, artifacts),
                _ => throw new InvalidOperationException("Unrecognized workload mode."),
            };
        }
        catch (Exception error)
        {
            File.WriteAllText(Path.Combine(artifacts, "fault.txt"), error.ToString());
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static int RunBatch(FixtureWorkload workload, string artifacts)
    {
        var results = Enumerable.Range(1, 10)
            .Select(seed => workload.Play($"seed-{seed:00}", (ulong)seed, FixtureWorkload.MaxSteps).Result)
            .ToArray();
        Evidence.WriteJson(Path.Combine(artifacts, "results.json"), results);
        return results.All(result => result.Category == "third-shrine") ? 0 : 1;
    }

    private static int RunForced(FixtureWorkload workload, string artifacts)
    {
        var result = workload.Play("seed-01-step-limit-1", 1, 1).Result;
        Evidence.WriteJson(Path.Combine(artifacts, "results.json"), new[] { result });
        return result is
        {
            Category: "work-limit", Diagnostic: FixtureWorkload.StepLimitDiagnostic,
            Submitted: 1, Admitted: 1, CompletedSteps: 1, Winner: null, Playable: true,
        } ? 0 : 1;
    }

    private static int RunComparison(FixtureWorkload workload, string artifacts)
    {
        var reference = workload.Play("reference-seed-01", 1, FixtureWorkload.MaxSteps);
        var repeated = workload.Play("repeat-seed-01", 1, FixtureWorkload.MaxSteps);
        var changed = workload.Play("changed-seed-02", 2, FixtureWorkload.MaxSteps);
        if (reference.End is not { } first || repeated.End is not { } second || changed.End is not { } variant)
            return 1;

        var comparison = new
        {
            Reference = reference.Result,
            Repeated = repeated.Result,
            Changed = changed.Result,
            SameComposition = first.Composition == second.Composition && first.Composition == variant.Composition,
            RepeatedCheckpointEqual = CheckpointCodec.Encode(first).AsSpan().SequenceEqual(CheckpointCodec.Encode(second)),
            RepeatedFactsEqual = first.UndeliveredFacts.SequenceEqual(second.UndeliveredFacts),
            ChangedCheckpointEqual = CheckpointCodec.Encode(first).AsSpan().SequenceEqual(CheckpointCodec.Encode(variant)),
            ChangedFactsEqual = first.UndeliveredFacts.SequenceEqual(variant.UndeliveredFacts),
            ChangedOwnerEqual = first.Owners.SequenceEqual(variant.Owners),
            ChangedRandomEqual = first.RandomStreams.SequenceEqual(variant.RandomStreams),
        };
        Evidence.WriteJson(Path.Combine(artifacts, "comparison.json"), comparison);
        return comparison is
        {
            SameComposition: true, RepeatedCheckpointEqual: true, RepeatedFactsEqual: true,
            ChangedCheckpointEqual: false, ChangedRandomEqual: false,
        } && new[] { reference, repeated, changed }.All(run => run.Result.Category == "third-shrine") ? 0 : 1;
    }
}
