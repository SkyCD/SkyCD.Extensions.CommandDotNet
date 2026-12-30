using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using CommandDotNet.Rendering;
using Microsoft.Win32.SafeHandles;

namespace SkyCD.Extensions.CommandDotNet.Console;

/// <summary>Provides writers for the current process console and redirected output streams.</summary>
internal sealed class ProcessConsole : SystemConsole, IStandardOut, IStandardError, IDisposable
{
    private const uint AttachParentProcess = 0xFFFFFFFF;

    private readonly Lazy<TextWriter> output = new(CreateOutputWriter);
    private readonly Lazy<TextWriter> error = new(CreateErrorWriter);
    private TextWriter? outputOverride;
    private TextWriter? errorOverride;

    internal ProcessConsole() => TryAttachWindowsConsole();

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

    internal static bool TryAttachWindowsConsole()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        return GetConsoleOutputCP() != 0
            || GetFileType(GetStdHandle((int)StandardHandle.Output)) != 0
            || GetFileType(GetStdHandle((int)StandardHandle.Error)) != 0
            || AttachConsole(AttachParentProcess)
            || TryAttachConEmuConsole();
    }

    internal static TextWriter CreateOutputWriter() => OperatingSystem.IsWindows()
        ? CreateWriter(StandardHandle.Output, System.Console.OpenStandardOutput)
        : System.Console.Out;

    internal static TextWriter CreateErrorWriter() => OperatingSystem.IsWindows()
        ? CreateWriter(StandardHandle.Error, System.Console.OpenStandardError)
        : System.Console.Error;

    private static bool TryAttachConEmuConsole()
    {
        // ConEmu supplies the console server PID even when the immediate parent cannot be attached.
        if (!int.TryParse(Environment.GetEnvironmentVariable("ConEmuServerPID"), out var serverPid) || serverPid <= 0)
        {
            return false;
        }

        try
        {
            using var server = Process.GetProcessById(serverPid);
            return (server.ProcessName.Equals("ConEmuC", StringComparison.OrdinalIgnoreCase)
                    || server.ProcessName.Equals("ConEmuC64", StringComparison.OrdinalIgnoreCase))
                && AttachConsole((uint)serverPid);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }

    private static TextWriter CreateWriter(StandardHandle handle, Func<Stream> openRedirectedStream)
    {
        var standardHandle = GetStdHandle((int)handle);
        if (GetConsoleMode(standardHandle, out _))
        {
            return TextWriter.Synchronized(new WindowsConsoleWriter(new SafeFileHandle(standardHandle, ownsHandle: false)));
        }

        var stream = openRedirectedStream();
        if (stream == Stream.Null)
        {
            var consoleHandle = OpenConsoleOutput("CONOUT$", 0xc0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (consoleHandle.IsInvalid)
            {
                consoleHandle.Dispose();
                return TextWriter.Null;
            }

            return TextWriter.Synchronized(new WindowsConsoleWriter(consoleHandle));
        }

        return TextWriter.Synchronized(new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
        {
            AutoFlush = true
        });
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int nStdHandle);

    [DllImport("kernel32.dll")]
    private static extern uint GetFileType(IntPtr handle);

    [DllImport("kernel32.dll")]
    private static extern bool GetConsoleMode(IntPtr handle, out uint mode);

    [DllImport("kernel32.dll")]
    private static extern uint GetConsoleOutputCP();

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle OpenConsoleOutput(string fileName, uint access, uint shareMode,
        IntPtr securityAttributes, uint creationDisposition, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(uint dwProcessId);
}
