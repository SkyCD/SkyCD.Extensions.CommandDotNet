using System;
using System.Linq;
using CommandDotNet;
using CommandDotNet.Execution;
using CommandDotNet.Tokens;

namespace SkyCD.Extensions.CommandDotNet.Parsing;

public static class CommandMatchingExtensions
{
    /// <summary>Matches the leading command path without regard to case.</summary>
    public static AppRunner UseCaseInsensitiveCommandPaths(this AppRunner runner)
    {
        ArgumentNullException.ThrowIfNull(runner);

        return runner.Configure(config => config.UseMiddleware((context, next) =>
        {
            var command = context.RootCommand;
            context.Tokens = context.Tokens.Transform(token =>
            {
                if (command is null || token.Value.StartsWith("-", StringComparison.Ordinal))
                {
                    command = null;
                    return [token];
                }

                var exact = command.Find<Command>(token.Value);
                var matches = exact is null
                    ? command.Subcommands.Where(subcommand =>
                            subcommand.Aliases.Contains(token.Value, StringComparer.OrdinalIgnoreCase))
                        .Take(2)
                        .ToArray()
                    : [exact];

                command = matches.Length == 1 ? matches[0] : null;
                return command is null || exact is not null
                    ? [token]
                    : [new Token(command.Name, command.Name, TokenType.Argument)];
            }, skipDirectives: true, skipSeparated: true);
            return next(context);
        }, MiddlewareSteps.CreateRootCommand + 1));
    }
}
