using System;
using System.Collections.Generic;
using System.Linq;
using CommandDotNet;
using CommandDotNet.Builders;
using CommandDotNet.Execution;
using SkyCD.Extensions.CommandDotNet.Registration;

namespace SkyCD.Extensions.CommandDotNet.Execution;

public static class AppRunnerExtensions
{
    /// <summary>Resolves command classes discovered by CommandDotNet when they are needed.</summary>
    public static AppRunner UseCommandFactory(this AppRunner runner, Func<Type, object?> factory)
    {
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(factory);

        var commandTypes = runner.GetCommandClassTypes().Select(command => command.type).ToHashSet();
        return runner.UseDependencyResolver(
            new CommandFactoryResolver(commandTypes, factory),
            commandClassResolveStrategy: ResolveStrategy.TryResolve);
    }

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

    private sealed class CommandFactoryResolver(IReadOnlySet<Type> commandTypes, Func<Type, object?> factory)
        : IDependencyResolver
    {
        public object Resolve(Type type) => TryResolve(type, out var instance) ? instance : null!;

        public bool TryResolve(Type type, out object instance)
        {
            instance = (commandTypes.Contains(type) ? factory(type) : null)!;
            return instance is not null;
        }
    }
}
