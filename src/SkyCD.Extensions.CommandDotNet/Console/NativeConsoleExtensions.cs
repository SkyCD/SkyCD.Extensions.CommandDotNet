using System;
using System.Threading.Tasks;
using CommandDotNet;
using CommandDotNet.Execution;

namespace SkyCD.Extensions.CommandDotNet.Console;

public static class NativeConsoleExtensions
{
    /// <summary>Uses native process console I/O when Windows console attachment or redirection is available.</summary>
    public static AppRunner UseNativeConsole(this AppRunner runner)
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
