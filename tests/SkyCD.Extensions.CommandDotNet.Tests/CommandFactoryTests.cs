using System;
using System.Collections.Generic;
using global::CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Execution;
using Xunit;

namespace SkyCD.Extensions.CommandDotNet.Tests;

public sealed class CommandFactoryTests
{
    [Fact]
    public void Run_ResolvesAttributedNestedCommandOnlyWhenInvoked()
    {
        var requests = new List<Type>();
        var runner = new AppRunner<RootCommand>().UseCommandFactory(type =>
        {
            requests.Add(type);
            return type == typeof(RootCommand.PingCommand) ? new RootCommand.PingCommand(17) : null;
        });

        Assert.Empty(requests);
        Assert.Equal(17, runner.Run(["network", "ping"]));
        Assert.Contains(typeof(RootCommand.PingCommand), requests);
    }

    [Fact]
    public void Run_UsesDefaultActivationWhenTheFactoryReturnsNull()
    {
        var runner = new AppRunner<RootCommand>().UseCommandFactory(_ => null);

        Assert.Equal(19, runner.Run(["fallback"]));
    }

    public sealed class RootCommand
    {
        [Command("fallback")]
        public int Fallback() => 19;

        [Subcommand(RenameAs = "network")]
        public sealed class PingCommand(int exitCode)
        {
            [Command("ping")]
            public int Ping() => exitCode;
        }
    }
}
