using MythicDuel.App.Session;
using Raqia.Runtime.Checkpoints;

namespace MythicDuel.App.FixtureCheckpointFiles;

/// <summary>Persists checkpoints for trusted fixture hosts at stable boundaries.</summary>
public static class FixtureCheckpointFile
{
    /// <summary>Captures the host and atomically publishes its canonical checkpoint at the given file path.</summary>
    public static void Save(string path, FixtureSessionHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        var destination = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(destination)
            ?? throw new ArgumentException("Expected a checkpoint file path.", nameof(path));
        var bytes = CheckpointCodec.Encode(host.Capture());

        // Keep the temporary file beside the destination so publication uses a single rename.
        var temporary = Path.Combine(directory, $".checkpoint-{Guid.NewGuid():N}.tmp");
        var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 1);
        try
        {
            using (stream)
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, destination, overwrite: true);
        }
        catch
        {
            // Keep the original write error if the temporary file cannot be removed.
            try
            {
                File.Delete(temporary);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }

            throw;
        }
    }

    /// <summary>Opens a validated candidate in the supplied composition. The caller owns its lifetime and selection.</summary>
    public static FixtureSessionHost Restore(string path, FixtureSessionApplication application)
    {
        ArgumentNullException.ThrowIfNull(application);
        return application.Restore(CheckpointCodec.Decode(File.ReadAllBytes(path)));
    }
}
