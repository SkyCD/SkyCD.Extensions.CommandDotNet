using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommandDotNet;
using CommandDotNet.Execution;
using SkyCD.Extensions.CommandDotNet.Output.Exceptions;
using ExitCodes = SkyCD.Extensions.CommandDotNet.Execution.ExitCodes;

namespace SkyCD.Extensions.CommandDotNet.Output;

public static class OutputFormatExtensions
{
    private const string OptionName = "output";

    /// <summary>Registers output formats for commands marked with <see cref="OutputFormatsAttribute"/>.</summary>
    public static AppRunner UseOutputFormats(this AppRunner runner, string defaultFormat, params OutputFormat[] formats)
    {
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultFormat);
        ArgumentNullException.ThrowIfNull(formats);

        var formatsByName = new Dictionary<string, OutputFormat>(StringComparer.OrdinalIgnoreCase);
        foreach (var format in formats)
        {
            ArgumentNullException.ThrowIfNull(format);
            ArgumentException.ThrowIfNullOrWhiteSpace(format.Name);
            ArgumentNullException.ThrowIfNull(format.WriteAsync);

            if (!formatsByName.TryAdd(format.Name, format))
            {
                throw new DuplicateOutputFormatException(format.Name);
            }
        }

        if (!formatsByName.ContainsKey(defaultFormat))
        {
            throw new DefaultOutputFormatNotRegisteredException(defaultFormat);
        }

        return runner.Configure(config =>
        {
            config.BuildEvents.OnCommandCreated += args =>
            {
                var command = args.CommandBuilder.Command;
                if (!command.IsExecutable || !command.CustomAttributes.IsDefined(typeof(OutputFormatsAttribute), true))
                {
                    return;
                }

                var option = new Option(OptionName, 'o', TypeInfo.Single<string>("format"), ArgumentArity.ZeroOrOne)
                {
                    Description = $"Output format ({string.Join(", ", formatsByName.Keys)}). Default: {defaultFormat}.",
                    IsMiddlewareOption = true
                };
                args.CommandBuilder.AddArgument(option);
                command.Services.Add(option);
            };
            config.UseParameterResolver(context => context.Services.GetOrDefault<CommandOutput>()
                ?? throw new CommandOutputNotEnabledException(context.ParseResult!.TargetCommand.Name));
            config.UseMiddleware((context, next) => SelectFormat(context, next, defaultFormat, formatsByName),
                MiddlewareSteps.AssembleInvocationPipeline - 1);
        });
    }

    private static async Task<int> SelectFormat(
        CommandContext context,
        ExecutionDelegate next,
        string defaultFormat,
        IReadOnlyDictionary<string, OutputFormat> formats)
    {
        if (context.ParseResult is not { ParseError: null } result ||
            result.TargetCommand.Services.GetOrDefault<Option>() is not { } option)
        {
            return await next(context);
        }

        var requested = option.InputValues.SelectMany(input => input.Values ?? []).FirstOrDefault();
        if (!formats.TryGetValue(requested ?? defaultFormat, out var format))
        {
            await context.Console.Error.WriteLineAsync($"Unknown output format '{requested}'. Available formats: {string.Join(", ", formats.Keys)}.");
            return ExitCodes.InvalidArguments;
        }

        context.Services.Add(new CommandOutput(context.Console.Out, format));
        return await next(context);
    }
}
