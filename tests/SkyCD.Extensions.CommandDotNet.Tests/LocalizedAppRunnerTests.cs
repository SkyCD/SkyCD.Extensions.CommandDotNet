using System.IO;
using global::CommandDotNet;
using global::CommandDotNet.Rendering;
using SkyCD.Extensions.CommandDotNet.Localization;
using Xunit;

namespace SkyCD.Extensions.CommandDotNet.Tests;

[Collection(nameof(CommandDotNetResourcesCollection))]
public sealed class LocalizedAppRunnerTests
{
    [Fact]
    public void Help_LocalizesAttributeDescriptionsAndFrameworkHeadings()
    {
        using var output = new StringWriter();
        var previousResources = Resources.A;
        try
        {
            var runner = LocalizedAppRunner.Create(
                    typeof(RootCommand),
                    key => key == "commands.open.description" ? "Atverti katalogą" : null,
                    key => key == "Help_Usage" ? "Naudojimas" : null)
                .Configure(config => config.Console = new CapturedConsole(output));

            Assert.Equal(0, runner.Run("open", "--help"));
            Assert.Contains("Atverti katalogą", output.ToString());
            Assert.Contains("Naudojimas", output.ToString());
        }
        finally
        {
            Resources.A = previousResources;
        }
    }

    private sealed class CapturedConsole(TextWriter output) : SystemConsole
    {
        public override TextWriter Out => output;
    }

    public sealed class RootCommand
    {
        [Command("open", Description = "commands.open.description")]
        public void Open(string path)
        {
        }
    }
}

[CollectionDefinition(nameof(CommandDotNetResourcesCollection), DisableParallelization = true)]
public sealed class CommandDotNetResourcesCollection;
