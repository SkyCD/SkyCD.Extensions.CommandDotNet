using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using SkyCD.Extensions.CommandDotNet.Console.Exceptions;

namespace SkyCD.Extensions.CommandDotNet.Console;

internal sealed class WindowsConsoleWriter(SafeFileHandle handle) : TextWriter
{
    public override Encoding Encoding => Encoding.Unicode;

    public override void Write(char value) => Write(value.ToString());

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            handle.Dispose();
        }

        base.Dispose(disposing);
    }

    public override void Write(string? value)
    {
        while (!string.IsNullOrEmpty(value))
        {
            var chunk = value.Length > 8192 ? value[..8192] : value;
            if (!WriteConsole(handle, chunk, chunk.Length, out var written, IntPtr.Zero) || written == 0)
            {
                throw new WindowsConsoleWriteException(Marshal.GetHRForLastWin32Error());
            }

            value = value[written..];
        }
    }

    [DllImport("kernel32.dll", EntryPoint = "WriteConsoleW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool WriteConsole(SafeFileHandle handle, string buffer, int length, out int charsWritten, IntPtr reserved);
}
