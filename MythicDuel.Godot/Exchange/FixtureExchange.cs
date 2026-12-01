using Godot;
using GodotEngine = global::Godot.Engine;

namespace MythicDuel.GodotHost;

public partial class FixtureExchange : Node
{
    public override void _Ready()
    {
#if FIXTURE_EXCHANGE
        if (!OS.HasFeature("editor") && OS.GetCmdlineUserArgs() is ["--fixture-exchange", .. var args])
        {
            Console.WriteLine($"godot={GodotEngine.GetVersionInfo()["string"]} display={DisplayServer.GetName()}");
            GetTree().Quit(Support.MD007D.Program.RunExchange("godot", OS.GetExecutablePath(), args));
            return;
        }
#endif
        GetTree().Quit(2);
    }
}
