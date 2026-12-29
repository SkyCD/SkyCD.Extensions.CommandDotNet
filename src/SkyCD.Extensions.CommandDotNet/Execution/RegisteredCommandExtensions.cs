using System;
using CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Registration;

namespace SkyCD.Extensions.CommandDotNet.Execution;

public static class RegisteredCommandExtensions
{
    /// <summary>Creates a runner for a type or instance registration.</summary>
    public static AppRunner CreateRunner<TCommand>(
        this RegisteredCommand<TCommand> command,
        AppSettings? settings = null,
        Resources? resourcesOverride = null,
        Action<object>? onResolved = null)
        where TCommand : class
    {
        ArgumentNullException.ThrowIfNull(command);

        return new AppRunner(command.CommandType, settings, resourcesOverride)
            .UseRegisteredCommand(command, onResolved);
    }
}
