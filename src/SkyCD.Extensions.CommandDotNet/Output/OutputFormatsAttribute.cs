using System;

namespace SkyCD.Extensions.CommandDotNet.Output;

/// <summary>Enables the output format option on a command.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class OutputFormatsAttribute : Attribute;
