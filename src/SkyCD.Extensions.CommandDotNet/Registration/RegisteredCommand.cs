using System;

namespace SkyCD.Extensions.CommandDotNet.Registration;

public sealed record RegisteredCommand<TCommand>(string OwnerId, string CommandPath, TCommand Command)
    where TCommand : class
{
    public Type CommandType => Command as Type ?? Command.GetType();
}
