using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CommandDotNet;

namespace SkyCD.Extensions.CommandDotNet.Registration;

/// <summary>Indexes supplied CommandDotNet objects by their declared command and subcommand paths.</summary>
public sealed class DynamicCommandCollection<TCommand> : IReadOnlyCollection<RegisteredCommand<TCommand>>
    where TCommand : class
{
    private readonly Dictionary<string, RegisteredCommand<TCommand>> commandHandlers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<CommandCollision>> collisions = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<TCommand> invalidCommands = [];

    public int Count => commandHandlers.Count;
    public IReadOnlyCollection<string> CommandPaths => commandHandlers.Keys;
    public IEnumerable<RegisteredCommand<TCommand>> Commands => commandHandlers.Values;
    public IEnumerable<CommandCollision> Collisions => collisions.Values.SelectMany(static entries => entries);
    public IReadOnlyList<TCommand> InvalidCommands => invalidCommands;

    public IEnumerator<RegisteredCommand<TCommand>> GetEnumerator() => commandHandlers.Values.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Replaces all registrations. Include both parent and child instances to index nested paths.</summary>
    public void Register(IEnumerable<TCommand> commands, Func<TCommand, string> getOwnerId)
    {
        commandHandlers.Clear();
        collisions.Clear();
        invalidCommands.Clear();

        var commandSet = commands.Where(static command => command is not null).ToArray();
        var parentMap = BuildParentMap(commandSet);
        foreach (var command in commandSet)
        {
            var path = NormalizePath(BuildCommandPath(command, parentMap));
            if (path.Length == 0)
            {
                invalidCommands.Add(command);
                continue;
            }

            var ownerId = getOwnerId(command);
            if (commandHandlers.TryGetValue(path, out var existing))
            {
                if (!collisions.TryGetValue(path, out var entries))
                {
                    collisions.Add(path, entries = []);
                }

                entries.Add(new CommandCollision(path, existing.OwnerId, ownerId));
                continue;
            }

            commandHandlers.Add(path, new RegisteredCommand<TCommand>(ownerId, path, command));
        }
    }

    public IReadOnlyList<CommandCollision> GetCollisions(string commandPath) =>
        collisions.TryGetValue(NormalizePath(commandPath), out var entries) ? entries : [];

    /// <summary>Finds the longest command prefix. Check its collisions before dispatching it.</summary>
    public RegisteredCommand<TCommand>? ResolveCommand(IReadOnlyList<string> args, out int consumedTokens)
    {
        consumedTokens = 0;

        for (var index = args.Count; index >= 1; index--)
        {
            var path = NormalizePath(args.Take(index));
            if (!commandHandlers.TryGetValue(path, out var contribution))
            {
                continue;
            }

            consumedTokens = index;
            return contribution;
        }

        return null;
    }

    private static IReadOnlyDictionary<TCommand, TCommand> BuildParentMap(
        IReadOnlyCollection<TCommand> commands)
    {
        var parentByChild = new Dictionary<TCommand, TCommand>(ReferenceEqualityComparer.Instance);
        var commandSet = commands.ToHashSet(ReferenceEqualityComparer.Instance);

        foreach (var parent in commands)
        {
            foreach (var property in parent.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public |
                                                                    BindingFlags.NonPublic))
            {
                if (property.GetIndexParameters().Length != 0 || property.GetCustomAttribute<SubcommandAttribute>() is null)
                {
                    continue;
                }

                if (property.GetValue(parent) is not TCommand child)
                {
                    continue;
                }

                if (!commandSet.Contains(child))
                {
                    continue;
                }

                parentByChild.TryAdd(child, parent);
            }
        }

        return parentByChild;
    }

    private static string BuildCommandPath(
        TCommand command,
        IReadOnlyDictionary<TCommand, TCommand> parentMap)
    {
        var segments = new Stack<string>();
        var cursor = command;
        var visited = new HashSet<TCommand>(ReferenceEqualityComparer.Instance);
        while (visited.Add(cursor))
        {
            var segment = GetDeclaredCommandName(cursor.GetType());
            if (!string.IsNullOrWhiteSpace(segment))
            {
                segments.Push(segment.Trim());
            }

            if (!parentMap.TryGetValue(cursor, out var parent))
            {
                return string.Join(' ', segments);
            }

            cursor = parent;
        }

        return string.Empty;
    }

    private static string GetDeclaredCommandName(Type commandType)
    {
        var commandAttributeData =
            commandType.CustomAttributes.FirstOrDefault(attribute =>
                attribute.AttributeType == typeof(CommandAttribute));
        if (commandAttributeData is null)
        {
            return string.Empty;
        }

        if (commandAttributeData.ConstructorArguments.Count > 0
            && commandAttributeData.ConstructorArguments[0].ArgumentType == typeof(string)
            && commandAttributeData.ConstructorArguments[0].Value is string ctorValue
            && !string.IsNullOrWhiteSpace(ctorValue))
        {
            return ctorValue.Trim();
        }

        return string.Empty;
    }

    private static string NormalizePath(IEnumerable<string> tokens)
    {
        return string.Join(' ', tokens)
            .Trim()
            .ToLowerInvariant();
    }

    private static string NormalizePath(string path)
    {
        return NormalizePath(path.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
}
