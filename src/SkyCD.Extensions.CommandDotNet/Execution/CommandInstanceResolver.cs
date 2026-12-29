using System;
using System.Collections.Generic;
using System.Reflection;
using CommandDotNet;
using CommandDotNet.Builders;

namespace SkyCD.Extensions.CommandDotNet.Execution;

/// <summary>Resolves existing command objects and their subcommands for an AppRunner.</summary>
public sealed class CommandInstanceResolver(object commandInstance, Action<object>? onResolved = null) : IDependencyResolver
{
    public object Resolve(Type type)
    {
        if (TryResolve(type, out var existing))
        {
            return existing;
        }

        var instance = Activator.CreateInstance(type)!;
        onResolved?.Invoke(instance);
        return instance;
    }

    public bool TryResolve(Type type, out object instance)
    {
        var existing = FindCommand(type, commandInstance, new HashSet<object>(ReferenceEqualityComparer.Instance));
        if (existing is not null)
        {
            instance = existing;
            onResolved?.Invoke(instance);
            return true;
        }

        instance = null!;
        return false;
    }

    private static object? FindCommand(Type type, object command, HashSet<object> visited)
    {
        if (!visited.Add(command))
        {
            return null;
        }

        if (type.IsInstanceOfType(command))
        {
            return command;
        }

        foreach (var property in command.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public |
                                                                 BindingFlags.NonPublic))
        {
            if (property.GetIndexParameters().Length == 0 &&
                property.GetCustomAttribute<SubcommandAttribute>() is not null &&
                property.GetValue(command) is { } child &&
                FindCommand(type, child, visited) is { } match)
            {
                return match;
            }
        }

        return null;
    }
}
