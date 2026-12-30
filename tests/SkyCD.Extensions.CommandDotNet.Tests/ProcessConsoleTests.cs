using System;
using System.IO;
using global::CommandDotNet;
using global::CommandDotNet.Rendering;
using SkyCD.Extensions.CommandDotNet.Console;
using Xunit;

namespace SkyCD.Extensions.CommandDotNet.Tests;

public sealed class ProcessConsoleTests
{
    [Fact]
    public void StartupConsole_UsesTheSharedStreamsOnNonWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        Assert.False(ConsoleCompatibilityExtensions.TryAttachWindowsConsole());
        Assert.Same(System.Console.Out, ConsoleCompatibilityExtensions.CreateOutputWriter());
        Assert.Same(System.Console.Error, ConsoleCompatibilityExtensions.CreateErrorWriter());
    }

    [Fact]
    public void Run_WritesThroughTheRunnerConsole()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var runner = new AppRunner<WriteCommand>()
            .Configure(config =>
            {
                config.Console = new CapturedConsole(output, error);
                config.UseParameterResolver(_ => new TestWriters(output, error));
            })
            .ApplyConsoleFixes();

        Assert.Equal(0, runner.Run());
        Assert.Equal($"nežinomas{Environment.NewLine}", output.ToString());
        Assert.Equal($"命令{Environment.NewLine}", error.ToString());
    }

    private sealed class CapturedConsole(TextWriter output, TextWriter error) : SystemConsole
    {
        public override TextWriter Out => output;
        public override TextWriter Error => error;
    }

    public sealed record TestWriters(TextWriter Output, TextWriter Error);

    public sealed class WriteCommand
    {
        [DefaultCommand]
        public void Run(IConsole console, TestWriters writers)
        {
            if (OperatingSystem.IsWindows())
            {
                console.SetOut(writers.Output);
                console.SetError(writers.Error);
            }

            console.Out.WriteLine("nežinomas");
            console.Error.WriteLine("命令");
        }
    }
}
