using System;
using CommandDotNet;
using CommandDotNet.Tokens;

namespace SkyCD.Extensions.CommandDotNet.Help;

public static class HelpAliasExtensions
{
    /// <summary>Recognizes /? and /h as aliases for CommandDotNet help.</summary>
    public static AppRunner UseSlashHelpAliases(this AppRunner runner)
    {
        ArgumentNullException.ThrowIfNull(runner);

        return runner.Configure(config => config.UseTokenTransformation(
            nameof(UseSlashHelpAliases), 1000, (_, tokens) => tokens.Transform(token =>
                token.Value == "/?" || token.Value.Equals("/h", StringComparison.OrdinalIgnoreCase)
                    ? [new Token("-h", "-h", TokenType.Argument)]
                    : [token],
                skipDirectives: true,
                skipSeparated: true)));
    }
}
