using MythicDuel.Engine.FixtureContracts;

namespace MythicDuel.App.FixtureHostContract;

public sealed record FixtureHostOptions(string PackageDirectory, ulong Seed);

public interface IFixtureHostFactory
{
    IFixtureHost Create(FixtureHostOptions options);
}

public enum FixtureStepResult
{
    AwaitingInput,
    DuelComplete,
    WorkLimitReached,
}

public interface IFixtureHost
{
    IFixtureActor BindActor(FixtureSeat seat);

    // Supply a positive work limit. Stop at a stable boundary.
    // A work-limit result leaves the duel without a new winner.
    FixtureStepResult Step(int workLimit);

    void Close();
}
