using System;

namespace SkyCD.Extensions.CommandDotNet.Output.Exceptions;

public sealed class DefaultOutputFormatNotRegisteredException(string format)
    : ArgumentException($"The default output format '{format}' must be registered.", "defaultFormat");
