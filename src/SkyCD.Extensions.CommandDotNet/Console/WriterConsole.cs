using System;
using System.IO;
using CommandDotNet.Rendering;

namespace SkyCD.Extensions.CommandDotNet.Console;

internal sealed class WriterConsole(TextWriter output, TextWriter error) : SystemConsole, IStandardOut, IStandardError
{
    private TextWriter standardOutput = TextWriter.Synchronized(output);
    private TextWriter standardError = TextWriter.Synchronized(error);

    public override TextWriter Out => standardOutput;

    public override TextWriter Error => standardError;

    public override bool IsOutputRedirected => true;

    public override bool IsErrorRedirected => true;

    void IStandardOut.SetOut(TextWriter newOut)
    {
        ArgumentNullException.ThrowIfNull(newOut);
        standardOutput = TextWriter.Synchronized(newOut);
    }

    void IStandardError.SetError(TextWriter newError)
    {
        ArgumentNullException.ThrowIfNull(newError);
        standardError = TextWriter.Synchronized(newError);
    }
}
