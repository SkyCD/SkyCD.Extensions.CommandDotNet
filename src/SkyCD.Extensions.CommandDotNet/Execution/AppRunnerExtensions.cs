using System;
using CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Registration;

namespace SkyCD.Extensions.CommandDotNet.Execution;

public static class AppRunnerExtensions
{
    /// <summary>Uses the registered object when one exists. Type registrations use the runner's configured activation.</summary>
    public static AppRunner UseRegisteredCommand<TCommand>(
        this AppRunner runner,
        RegisteredCommand<TCommand> command,
        Action<object>? onResolved = null)
        where TCommand : class
    {
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(command);

        return command.Command is Type
            ? runner
            : runner.UseDependencyResolver(new CommandInstanceResolver(command.Command, onResolved));
    }
}
