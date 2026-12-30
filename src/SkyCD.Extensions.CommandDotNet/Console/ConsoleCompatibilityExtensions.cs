using System;
using System.Threading.Tasks;
using CommandDotNet;
using CommandDotNet.Execution;

namespace SkyCD.Extensions.CommandDotNet.Console;

public static class ConsoleCompatibilityExtensions
{
    /// <summary>Enables compatibility handling for console attachment and redirected output.</summary>
    public static AppRunner ApplyConsoleFixes(this AppRunner runner)
    {
        ArgumentNullException.ThrowIfNull(runner);

        return OperatingSystem.IsWindows()
            ? runner.Configure(config => config.UseMiddleware(RunWithProcessConsole, MiddlewareSteps.OnRunCompleted - 1))
            : runner;
    }

    private static async Task<int> RunWithProcessConsole(CommandContext context, ExecutionDelegate next)
    {
        if (context.Console is WriterConsole)
        {
            ConsoleCompatibility.TryAttachWindowsConsole();
            return await next(context);
        }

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
