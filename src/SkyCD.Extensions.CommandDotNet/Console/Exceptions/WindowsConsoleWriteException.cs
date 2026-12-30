using System.IO;

namespace SkyCD.Extensions.CommandDotNet.Console.Exceptions;

public sealed class WindowsConsoleWriteException(int hresult)
    : IOException($"Unable to write to the Windows console (HRESULT 0x{hresult:X8}).", hresult);
