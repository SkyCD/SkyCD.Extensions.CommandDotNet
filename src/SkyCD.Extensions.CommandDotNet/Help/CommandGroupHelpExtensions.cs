using System;
using System.Threading.Tasks;
using CommandDotNet;
using CommandDotNet.Execution;

namespace SkyCD.Extensions.CommandDotNet.Help;

public static class CommandGroupHelpExtensions
{
    /// <summary>Shows help successfully when only the path to a command group is supplied.</summary>
    public static AppRunner UseCommandGroupHelp(this AppRunner runner)
    {
        ArgumentNullException.ThrowIfNull(runner);

        return runner.Configure(config => config.UseMiddleware(ShowGroupHelp, MiddlewareSteps.AssembleInvocationPipeline - 1));
    }

    private static Task<int> ShowGroupHelp(CommandContext context, ExecutionDelegate next)
    {
        if (context.ParseResult is not { ParseError: null, TargetCommand: { IsExecutable: false, Parent: not null } group } ||
            context.Tokens.Separated.Count != 0)
        {
            return next(context);
        }

        var command = context.RootCommand;
        foreach (var token in context.Tokens.Arguments)
        {
            command = command?.Find<Command>(token.Value);
            if (command is null)
            {
                return next(context);
            }
        }

        if (!ReferenceEquals(command, group))
        {
            return next(context);
        }

        context.ShowHelpOnExit = true;
        return ExitCodes.SuccessAsync;
    }
}
