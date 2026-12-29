namespace SkyCD.Extensions.CommandDotNet;

public sealed record RegisteredCommand<TCommand>(string OwnerId, string CommandPath, TCommand CommandInstance)
    where TCommand : class;
