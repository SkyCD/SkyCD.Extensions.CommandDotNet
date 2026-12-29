using System;
using CommandDotNet;

namespace SkyCD.Extensions.CommandDotNet.Execution;

public static class AppRunnerExtensions
{
    /// <summary>Registers an existing command instance and its subcommands as the runner's dependency resolver.</summary>
    public static AppRunner UseCommandInstance(this AppRunner runner, object commandInstance, Action<object>? onResolved = null)
    {
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(commandInstance);

        return runner.UseDependencyResolver(new CommandInstanceResolver(commandInstance, onResolved));
    }
}
