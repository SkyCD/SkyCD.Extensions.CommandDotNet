using System;

namespace SkyCD.Extensions.CommandDotNet.Exceptions;

public sealed class CommandOutputNotEnabledException(string command)
    : InvalidOperationException($"Command '{command}' must opt in with [OutputFormats] to use CommandOutput.");
