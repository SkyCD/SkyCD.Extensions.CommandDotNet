using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace SkyCD.Extensions.CommandDotNet.Console;

/// <summary>Provides console compatibility for hosts that need standard I/O before running commands.</summary>
public static class ConsoleCompatibility
{
    private const uint AttachParentProcess = 0xFFFFFFFF;

    /// <summary>Checks for a usable Windows console or redirected handle and tries to attach if needed.</summary>
    /// <returns>Whether a Windows console or redirected output handle is available.</returns>
    public static bool TryAttachWindowsConsole()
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

    /// <summary>Gets a Unicode-capable writer for standard output.</summary>
    /// <remarks>Dispose the returned writer on Windows. On other platforms it is the shared console writer.</remarks>
    public static TextWriter CreateOutputWriter() => OperatingSystem.IsWindows()
        ? CreateWriter(StandardHandle.Output, System.Console.OpenStandardOutput)
        : System.Console.Out;

    /// <summary>Gets a Unicode-capable writer for standard error.</summary>
    /// <remarks>Dispose the returned writer on Windows. On other platforms it is the shared console writer.</remarks>
    public static TextWriter CreateErrorWriter() => OperatingSystem.IsWindows()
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
