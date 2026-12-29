using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CommandDotNet;

namespace SkyCD.Extensions.CommandDotNet.Registration;

/// <summary>Indexes CommandDotNet types or objects by command path.</summary>
public sealed class CommandRegistrationCollection<TCommand> : IReadOnlyCollection<RegisteredCommand<TCommand>>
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

    /// <summary>Replaces all registrations. Register types as roots or include parent and child instances to index nested paths.</summary>
    public void Register(IEnumerable<TCommand> commands, Func<TCommand, string> getOwnerId)
    {
        commandHandlers.Clear();
        collisions.Clear();
        invalidCommands.Clear();

        var commandSet = commands.Where(static command => command is not null).ToArray();
        var parentMap = BuildParentMap(commandSet);
        foreach (var command in commandSet)
        {
            var path = NormalizePath(command is Type commandType
                ? GetDeclaredCommandName(commandType) ?? commandType.Name
                : BuildCommandPath(command, parentMap));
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

    private static IReadOnlyDictionary<TCommand, (TCommand Parent, string Name)> BuildParentMap(
        IReadOnlyCollection<TCommand> commands)
    {
        var parentByChild = new Dictionary<TCommand, (TCommand Parent, string Name)>(ReferenceEqualityComparer.Instance);
        var commandSet = commands.ToHashSet(ReferenceEqualityComparer.Instance);

        foreach (var parent in commands)
        {
            if (parent is Type)
            {
                continue;
            }

            foreach (var property in parent.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public |
                                                                    BindingFlags.NonPublic))
            {
                if (property.GetIndexParameters().Length != 0 ||
                    property.GetCustomAttribute<SubcommandAttribute>() is not { } subcommand ||
                    property.GetValue(parent) is not TCommand child ||
                    !commandSet.Contains(child))
                {
                    continue;
                }

                var name = subcommand.RenameAs ?? GetDeclaredCommandName(property.PropertyType) ?? property.PropertyType.Name;
                parentByChild.TryAdd(child, (parent, name));
            }
        }

        return parentByChild;
    }

    private static string BuildCommandPath(
        TCommand command,
        IReadOnlyDictionary<TCommand, (TCommand Parent, string Name)> parentMap)
    {
        var segments = new Stack<string>();
        var cursor = command;
        var visited = new HashSet<TCommand>(ReferenceEqualityComparer.Instance);
        while (visited.Add(cursor))
        {
            if (!parentMap.TryGetValue(cursor, out var entry))
            {
                if (GetDeclaredCommandName(cursor.GetType()) is { } rootName)
                {
                    segments.Push(rootName);
                }

                return string.Join(' ', segments);
            }

            segments.Push(entry.Name);
            cursor = entry.Parent;
        }

        return string.Empty;
    }

    private static string? GetDeclaredCommandName(Type commandType) =>
        commandType.GetCustomAttribute<CommandAttribute>() is { } command
            ? command.Name ?? commandType.Name
            : null;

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
