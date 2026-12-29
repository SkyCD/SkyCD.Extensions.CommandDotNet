using System;

namespace SkyCD.Extensions.CommandDotNet.Registration;

public sealed record RegisteredCommand(string OwnerId, string CommandPath, object Command)
{
    public Type CommandType => Command as Type ?? Command.GetType();
}
