using System;

namespace SkyCD.Extensions.CommandDotNet.Exceptions;

public sealed class CommandModelException(Type rootCommandType, string detail)
    : InvalidOperationException($"Could not build the command model for '{rootCommandType.FullName}'. {detail}");
