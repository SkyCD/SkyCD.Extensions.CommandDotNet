using System;
using System.Threading.Tasks;
using CommandDotNet;
using CommandDotNet.Execution;

namespace SkyCD.Extensions.CommandDotNet.Console;

public static class ProcessConsoleExtensions
{
    /// <summary>Routes the runner's console I/O through the current Windows process handles.</summary>
    public static AppRunner UseProcessConsole(this AppRunner runner)
    {
        ArgumentNullException.ThrowIfNull(runner);

        return OperatingSystem.IsWindows()
            ? runner.Configure(config => config.UseMiddleware(RunWithProcessConsole, MiddlewareSteps.OnRunCompleted - 1))
            : runner;
    }

    private static async Task<int> RunWithProcessConsole(CommandContext context, ExecutionDelegate next)
    {
        using var console = new ProcessConsole();
        var previousConsole = context.Console;
        context.Console = console;

        try
        {
            return await next(context);
        }
        finally
        {
            context.Console = previousConsole;
        }
    }
}
