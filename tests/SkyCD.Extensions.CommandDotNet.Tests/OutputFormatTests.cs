using System.IO;
using System.Threading.Tasks;
using global::CommandDotNet;
using global::CommandDotNet.Rendering;
using SkyCD.Extensions.CommandDotNet.Output;
using Xunit;
using ExitCodes = SkyCD.Extensions.CommandDotNet.Execution.ExitCodes;

namespace SkyCD.Extensions.CommandDotNet.Tests;

public sealed class OutputFormatTests
{
    [Theory]
    [InlineData("--output")]
    [InlineData("-o")]
    public void Run_UsesTheRequestedFormat(string option)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var runner = CreateRunner(output, error);

        Assert.Equal(ExitCodes.Success, runner.Run("show", option, "json"));
        Assert.Equal("""["catalog"]""", output.ToString().Trim());
        Assert.Empty(error.ToString());
    }

    [Fact]
    public void Run_UsesTheDefaultFormat()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var runner = CreateRunner(output, error);

        Assert.Equal(ExitCodes.Success, runner.Run("show"));
        Assert.Equal("catalog", output.ToString().Trim());
    }

    [Fact]
    public void Run_DoesNotInvokeTheCommandForAnUnknownFormat()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var runner = CreateRunner(output, error);

        Assert.Equal(ExitCodes.InvalidArguments, runner.Run("show", "--output", "unknown"));
        Assert.Empty(output.ToString());
        Assert.Contains("Unknown output format 'unknown'", error.ToString());
    }

    [Theory]
    [InlineData("show", "--output")]
    [InlineData("ping", "--output", "json")]
    public void Run_RejectsMissingFormatValuesAndOptionsOnOtherCommands(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var runner = CreateRunner(output, error);

        Assert.NotEqual(ExitCodes.Success, runner.Run(args));
        Assert.DoesNotContain("catalog", output.ToString());
    }

    [Theory]
    [InlineData("show", true)]
    [InlineData("ping", false)]
    public void Help_ShowsTheOptionOnlyOnOptedInCommands(string command, bool hasOutputOption)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var runner = CreateRunner(output, error);

        Assert.Equal(ExitCodes.Success, runner.Run(command, "--help"));
        Assert.Equal(hasOutputOption, output.ToString().Contains("--output"));
    }

    private static AppRunner CreateRunner(TextWriter output, TextWriter error) =>
        new AppRunner<Commands>()
            .Configure(config => config.Console = new CapturedConsole(output, error))
            .UseOutputFormats("text",
                new OutputFormat("text", (writer, result) => writer.WriteLineAsync(string.Join(", ", (string[])result!))),
                OutputFormat.Json());

    private sealed class CapturedConsole(TextWriter output, TextWriter error) : SystemConsole
    {
        public override TextWriter Out => output;
        public override TextWriter Error => error;
    }

    public sealed class Commands
    {
        [Command("show"), OutputFormats]
        public Task Show(CommandOutput output) => output.WriteAsync(new[] { "catalog" });

        [Command("ping")]
        public void Ping()
        {
        }
    }
}
