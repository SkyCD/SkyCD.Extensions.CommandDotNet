using System.IO;
using System.Threading.Tasks;
using global::CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Console;
using SkyCD.Extensions.CommandDotNet.Help;
using Xunit;

namespace SkyCD.Extensions.CommandDotNet.Tests;

public sealed class HelpAliasTests
{
    [Theory]
    [InlineData("/?")]
    [InlineData("/H")]
    public void SlashAliases_DisplayCommandHelp(string alias)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var runner = new AppRunner<Commands>().UseSlashHelpAliases().UseConsoleWriters(output, error);

        Assert.Equal(0, runner.Run("echo", alias));
        Assert.Contains("Usage", output.ToString());
        Assert.Empty(error.ToString());
    }

    [Fact]
    public void SlashAliasAfterSeparator_RemainsAnArgument()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var runner = new AppRunner<Commands>().UseSlashHelpAliases().UseConsoleWriters(output, error);

        Assert.Equal(0, runner.Run("echo", "--", "/h"));
        Assert.Equal("/h", output.ToString().Trim());
        Assert.Empty(error.ToString());
    }

    public sealed class Commands
    {
        [Command("echo", ArgumentSeparatorStrategy = ArgumentSeparatorStrategy.PassThru)]
        public Task Echo(CommandContext context) =>
            context.Console.Out.WriteLineAsync(string.Join(" ", context.ParseResult!.SeparatedArguments));
    }
}
