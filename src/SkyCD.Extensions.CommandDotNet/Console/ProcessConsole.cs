using System;
using System.IO;
using CommandDotNet.Rendering;

namespace SkyCD.Extensions.CommandDotNet.Console;

/// <summary>Provides writers for the current process console and redirected output streams.</summary>
internal sealed class ProcessConsole : SystemConsole, IStandardOut, IStandardError, IDisposable
{
    private readonly Lazy<TextWriter> output = new(ConsoleCompatibility.CreateOutputWriter);
    private readonly Lazy<TextWriter> error = new(ConsoleCompatibility.CreateErrorWriter);
    private TextWriter? outputOverride;
    private TextWriter? errorOverride;

    internal ProcessConsole() => ConsoleCompatibility.TryAttachWindowsConsole();

    public override TextWriter Out => outputOverride ?? output.Value;

    public override TextWriter Error => errorOverride ?? error.Value;

    void IStandardOut.SetOut(TextWriter newOut) => outputOverride = newOut;

    void IStandardError.SetError(TextWriter newError) => errorOverride = newError;

    public void Dispose()
    {
        if (output.IsValueCreated)
        {
            output.Value.Dispose();
        }

        if (error.IsValueCreated)
        {
            error.Value.Dispose();
        }
    }
}
