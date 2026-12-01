using MythicDuel.Support.FixtureCheckpointCheck;

switch (args)
{
    case ["verify", var dotnet, var package, var scratch]:
        await SimpleContinuation.VerifyAsync(dotnet, package, scratch);
        return 0;
    case ["resume", var package, var save, var successor,
        var retryKey, var retryToken, var retryCard, var nextKey, var nextToken, var nextCard]:
        SimpleContinuation.Resume(package, save, successor,
            SimpleContinuation.Play(retryKey, retryToken, retryCard),
            SimpleContinuation.Play(nextKey, nextToken, nextCard));
        return 0;
    default:
        Console.Error.WriteLine("Usage: FixtureCheckpointCheck verify <dotnet> <package> <scratch>");
        Console.Error.WriteLine("       FixtureCheckpointCheck resume <package> <save> <successor> " +
            "<retry-key> <retry-token> <retry-card> <next-key> <next-token> <next-card>");
        return 2;
}
