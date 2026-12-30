namespace SkyCD.Extensions.CommandDotNet.Execution;

/// <summary>Named shell and application exit status conventions.</summary>
public static class CliExitCodes
{
    // Common shell conventions and existing SkyCD statuses.
    public const int Success = 0;
    public const int GeneralError = 1;
    public const int InvalidArguments = 2;
    public const int CommandFailed = 3;
    public const int ConfigurationError = 4;

    // Legacy BSD sysexits statuses (EX_USAGE through EX_CONFIG).
    public const int UsageError = 64;
    public const int InvalidData = 65;
    public const int InputUnavailable = 66;
    public const int UnknownUser = 67;
    public const int UnknownHost = 68;
    public const int ServiceUnavailable = 69;
    public const int SoftwareError = 70;
    public const int OperatingSystemError = 71;
    public const int SystemFileError = 72;
    public const int CannotCreateOutput = 73;
    public const int IoError = 74;
    public const int TemporaryFailure = 75;
    public const int ProtocolError = 76;
    public const int PermissionDenied = 77;
    public const int SystemConfigurationError = 78;

    // Shell process launch and interrupt statuses.
    public const int CannotExecute = 126;
    public const int CommandNotFound = 127;
    public const int Cancelled = 130;
}
