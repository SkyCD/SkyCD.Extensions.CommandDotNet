using global::CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Discovery;
using Xunit;

namespace SkyCD.Extensions.CommandDotNet.Tests;

public sealed class RunnerCommandCollectionTests
{
    [Fact]
    public void Commands_ExposeTheAttributeBasedModelForEachRunner()
    {
        var runner = new AppRunner<RootCommand>();
        var otherRunner = new AppRunner<RootCommand>();
        var commands = runner.Commands;

        Assert.Same(commands, runner.Commands);
        Assert.NotSame(commands, otherRunner.Commands);
        Assert.Empty(commands);

        Assert.Equal(0, runner.Run(["network", "ping"]));

        Assert.Contains(commands, command => command.Name == "status");
        var network = Assert.Single(commands, command => command.Name == "network");
        Assert.Equal("ping", Assert.Single(network.Subcommands).Name);
        Assert.Empty(otherRunner.Commands);
    }

    public sealed class RootCommand
    {
        [Command("status")]
        public void Status()
        {
        }

        [Subcommand(RenameAs = "network")]
        public sealed class NetworkCommand
        {
            [Command("ping")]
            public void Ping()
            {
            }
        }
    }
}
