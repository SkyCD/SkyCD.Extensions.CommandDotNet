using System.IO;
using System.Threading.Tasks;

namespace SkyCD.Extensions.CommandDotNet.Output;

/// <summary>Writes results to stdout using the format selected for this command.</summary>
public sealed class CommandOutput
{
    private readonly TextWriter writer;
    private readonly OutputFormat format;

    internal CommandOutput(TextWriter writer, OutputFormat format)
    {
        this.writer = writer;
        this.format = format;
    }

    public string Format => format.Name;

    public Task WriteAsync(object? result) => format.WriteAsync(writer, result);
}
