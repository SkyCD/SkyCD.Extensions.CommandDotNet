namespace SkyCD.Extensions.CommandDotNet.Registration;

public sealed record RegisteredCommand<TCommand>(string OwnerId, string CommandPath, TCommand CommandInstance)
    where TCommand : class;
