using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace SkyCD.Extensions.CommandDotNet.Output;

/// <summary>A name shown in the CLI and the formatter that writes its payload.</summary>
public sealed record OutputFormat(string Name, Func<TextWriter, object?, Task> WriteAsync)
{
    public static OutputFormat Json(JsonSerializerOptions? options = null) =>
        new("json", (writer, result) => writer.WriteLineAsync(JsonSerializer.Serialize(result, options)));
}
