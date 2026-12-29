using System;
using System.Runtime.CompilerServices;
using CommandDotNet;

namespace SkyCD.Extensions.CommandDotNet.Discovery;

public static class AppRunnerCommandExtensions
{
    private static readonly ConditionalWeakTable<AppRunner, CommandCollection> Collections = new();

    extension(AppRunner runner)
    {
        /// <summary>Exposes the runner's built commands. Access before running to observe its first command model.</summary>
        public CommandCollection Commands
        {
            get
            {
                ArgumentNullException.ThrowIfNull(runner);
                return Collections.GetValue(runner, ObserveCommands);
            }
        }
    }

    private static CommandCollection ObserveCommands(AppRunner runner)
    {
        var commands = new CommandCollection();
        runner.Configure(config => config.BuildEvents.OnCommandCreated += args =>
        {
            var command = args.CommandBuilder.Command;
            if (command.Parent is null)
            {
                commands.Update(command);
            }
        });
        return commands;
    }
}
