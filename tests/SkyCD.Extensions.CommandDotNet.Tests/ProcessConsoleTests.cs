using System;
using System.IO;
using global::CommandDotNet;
using global::CommandDotNet.Rendering;
using SkyCD.Extensions.CommandDotNet.Console;
using SkyCD.Extensions.CommandDotNet.Execution;
using Xunit;

namespace SkyCD.Extensions.CommandDotNet.Tests;

public sealed class ProcessConsoleTests
{
    [Fact]
    public void Run_WritesThroughTheRunnerConsole()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var runner = new AppRunner<WriteCommand>()
            .Configure(config => config.Console = new CapturedConsole(output, error))
            .UseProcessConsole()
            .UseDependencyResolver(new CommandInstanceResolver(
                new WriteCommand(output, error)));

        Assert.Equal(0, runner.Run());
        Assert.Equal($"nežinomas{Environment.NewLine}", output.ToString());
        Assert.Equal($"命令{Environment.NewLine}", error.ToString());
    }

    private sealed class CapturedConsole(TextWriter output, TextWriter error) : SystemConsole
    {
        public override TextWriter Out => output;
        public override TextWriter Error => error;
    }

    public sealed class WriteCommand(TextWriter output, TextWriter error)
    {
        [DefaultCommand]
        public void Run(IConsole console)
        {
            if (OperatingSystem.IsWindows())
            {
                console.SetOut(output);
                console.SetError(error);
            }

            console.Out.WriteLine("nežinomas");
            console.Error.WriteLine("命令");
        }
    }
}
