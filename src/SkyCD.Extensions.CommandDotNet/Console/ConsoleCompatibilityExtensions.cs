using System;
using System.IO;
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

    /// <summary>Checks for a usable Windows console or redirected handle and tries to attach if needed.</summary>
    /// <returns>Whether a Windows console or redirected output handle is available.</returns>
    public static bool TryAttachWindowsConsole() => ProcessConsole.TryAttachWindowsConsole();

    /// <summary>Gets a Unicode-capable writer for standard output.</summary>
    /// <remarks>Dispose the returned writer on Windows. On other platforms it is the shared console writer.</remarks>
    public static TextWriter CreateOutputWriter() => ProcessConsole.CreateOutputWriter();

    /// <summary>Gets a Unicode-capable writer for standard error.</summary>
    /// <remarks>Dispose the returned writer on Windows. On other platforms it is the shared console writer.</remarks>
    public static TextWriter CreateErrorWriter() => ProcessConsole.CreateErrorWriter();

    private static async Task<int> RunWithProcessConsole(CommandContext context, ExecutionDelegate next)
    {
        if (context.Console is WriterConsole)
        {
            ProcessConsole.TryAttachWindowsConsole();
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
