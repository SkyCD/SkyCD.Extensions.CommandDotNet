using System.IO;
using System.Threading.Tasks;
using global::CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Console;
using Xunit;

namespace SkyCD.Extensions.CommandDotNet.Tests;

public sealed class ConsoleWriterTests
{
    [Fact]
    public async Task Run_RoutesConcurrentOutputWithoutChangingProcessWriters()
    {
        var processOut = System.Console.Out;
        var processError = System.Console.Error;
        using var firstOut = new StringWriter();
        using var firstError = new StringWriter();
        using var secondOut = new StringWriter();
        using var secondError = new StringWriter();
        var first = new AppRunner<WriteCommand>().UseConsoleWriters(firstOut, firstError).ApplyConsoleFixes();
        var second = new AppRunner<WriteCommand>().ApplyConsoleFixes().UseConsoleWriters(secondOut, secondError);

        var results = await Task.WhenAll(first.RunAsync("first"), second.RunAsync("second"));

        Assert.Equal([0, 0], results);
        Assert.Equal("first", firstOut.ToString().Trim());
        Assert.Equal("first diagnostic", firstError.ToString().Trim());
        Assert.Equal("second", secondOut.ToString().Trim());
        Assert.Equal("second diagnostic", secondError.ToString().Trim());
        Assert.Same(processOut, System.Console.Out);
        Assert.Same(processError, System.Console.Error);
    }

    public sealed class WriteCommand
    {
        [DefaultCommand]
        public async Task Run(IConsole console, string name)
        {
            await Task.Yield();
            await console.Out.WriteLineAsync(name);
            await console.Error.WriteLineAsync($"{name} diagnostic");
        }
    }
}
