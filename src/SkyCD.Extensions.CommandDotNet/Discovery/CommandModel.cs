using System;
using System.IO;
using System.Threading.Tasks;
using CommandDotNet;
using CommandDotNet.Execution;
using SkyCD.Extensions.CommandDotNet.Console;
using SkyCD.Extensions.CommandDotNet.Discovery.Exceptions;

namespace SkyCD.Extensions.CommandDotNet.Discovery;

/// <summary>Builds a command tree for inspection without parsing or executing a command.</summary>
public static class CommandModel
{
    public static Command Build(Type rootCommandType)
    {
        ArgumentNullException.ThrowIfNull(rootCommandType);

        using var errors = new StringWriter();
        Command? root = null;
        var runner = new AppRunner(rootCommandType)
            .UseConsoleWriters(TextWriter.Null, errors)
            .Configure(config => config.UseMiddleware((context, _) =>
            {
                root = context.RootCommand;
                return Task.FromResult(0);
            }, MiddlewareSteps.CreateRootCommand + 1));

        runner.Run();
        return root ?? throw new CommandModelException(rootCommandType, errors.ToString().Trim());
    }
}
