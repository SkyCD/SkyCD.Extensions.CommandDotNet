using System;

namespace SkyCD.Extensions.CommandDotNet.Discovery;

public sealed class CommandModelException(Type rootCommandType, string detail)
    : InvalidOperationException($"Could not build the command model for '{rootCommandType.FullName}'. {detail}");
