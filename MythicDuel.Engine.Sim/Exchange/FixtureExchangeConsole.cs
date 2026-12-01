#if FIXTURE_EXCHANGE
namespace MythicDuel.Engine.Sim.Exchange;

internal static class FixtureExchangeConsole
{
    public static int Run(string[] args) =>
        Support.MD007D.Program.RunExchange("sim", Environment.ProcessPath!, args);
}
#endif
