using System.Runtime.InteropServices;
using Godot;

namespace MythicDuel.GodotHost;

public partial class Probe : Node
{
    public override void _Ready()
    {
        try
        {
            var executable = OS.GetExecutablePath();
            var editor = OS.HasFeature("editor");
            var packageRoot = editor
                ? Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"),
                    "..", "Support", "MD-002", "ProbePackage"))
                : Path.Combine(Path.GetDirectoryName(executable)!, "content", "fixture");

            GD.Print($"MD-002 host={(editor ? "editor" : "export")} display={DisplayServer.GetName()} " +
                $"runtime={RuntimeInformation.FrameworkDescription} cwd={System.Environment.CurrentDirectory} " +
                $"executable={executable}");
            ProbeSession.Run(packageRoot, message => GD.Print($"MD-002 {message}"));
            GD.Print("MD-002 PASS");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError($"MD-002 FAIL: {error}");
            GetTree().Quit(1);
        }
    }
}
