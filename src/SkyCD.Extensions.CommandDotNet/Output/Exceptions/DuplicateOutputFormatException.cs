using System;

namespace SkyCD.Extensions.CommandDotNet.Output.Exceptions;

public sealed class DuplicateOutputFormatException(string format)
    : ArgumentException($"The output format '{format}' is registered more than once.", "formats");
