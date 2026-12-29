using System.Collections;
using System.Collections.Generic;
using CommandDotNet;

namespace SkyCD.Extensions.CommandDotNet.Discovery;

/// <summary>The root-level commands from the runner's most recently built command model.</summary>
public sealed class CommandCollection : IReadOnlyCollection<Command>
{
    private IReadOnlyCollection<Command> commands = [];

    public int Count => commands.Count;

    public IEnumerator<Command> GetEnumerator() => commands.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    internal void Update(Command root) => commands = root.Subcommands;
}
