using System;
using System.IO;
using CommandDotNet;

namespace SkyCD.Extensions.CommandDotNet.Console;

public static class ConsoleWriterExtensions
{
    /// <summary>Routes this runner's output and diagnostics to caller-owned writers.</summary>
    public static AppRunner UseConsoleWriters(this AppRunner runner, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        return runner.Configure(config => config.Console = new WriterConsole(output, error));
    }
}
