using System;
using System.IO;
using System.Threading.Tasks;
using global::CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Console;
using SkyCD.Extensions.CommandDotNet.Discovery;
using SkyCD.Extensions.CommandDotNet.Help;
using SkyCD.Extensions.CommandDotNet.Parsing;
using Xunit;

namespace SkyCD.Extensions.CommandDotNet.Tests;

public sealed class CommandModelTests
{
    [Fact]
    public void Build_IncludesAttributedMethodsAndRenamedNestedCommands()
    {
        var root = CommandModel.Build(typeof(Commands));

        var network = Assert.Single(root.Subcommands, command => command.Name == "network");
        var ping = Assert.Single(network.Subcommands);
        Assert.Equal("ping", ping.Name);
        Assert.Equal("Send a ping.", ping.Description);
    }

    [Fact]
    public void Run_MatchesCommandPathsWithoutRewritingOperandValues()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var runner = new AppRunner<Commands>()
            .UseCaseInsensitiveCommandPaths()
            .UseConsoleWriters(output, error);

        Assert.Equal(0, runner.Run("NETWORK", "PING", "Example.COM"));
        Assert.Equal("Example.COM", output.ToString().Trim());
        Assert.Empty(error.ToString());
    }

    [Fact]
    public void Run_ShowsHelpForABareCommandGroup()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var runner = new AppRunner<Commands>()
            .UseCaseInsensitiveCommandPaths()
            .UseCommandGroupHelp()
            .UseConsoleWriters(output, error);

        Assert.Equal(0, runner.Run("NETWORK"));
        Assert.Contains("ping", output.ToString());
        Assert.Empty(error.ToString());
    }

    public sealed class Commands
    {
        [Command("status")]
        public void Status() => throw new InvalidOperationException("The command should not run during discovery.");

        [Subcommand(RenameAs = "network")]
        public sealed class NetworkCommands
        {
            [Command("ping", Description = "Send a ping.")]
            public Task Ping(IConsole console, string host) => console.Out.WriteLineAsync(host);
        }
    }
}
