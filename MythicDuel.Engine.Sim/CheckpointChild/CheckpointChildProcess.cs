using System.Diagnostics;

namespace MythicDuel.Engine.Sim.CheckpointChild;

public static class CheckpointChildProcess
{
    /// <summary>Starts a fresh process with the specified working directory and argument boundaries.</summary>
    public static Process Start(string executable, string workingDirectory, IReadOnlyList<string> arguments)
    {
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            WorkingDirectory = workingDirectory,
        };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);

        return Process.Start(start) ?? throw new InvalidOperationException("The checkpoint child did not start.");
    }
}
