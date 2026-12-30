namespace SkyCD.Extensions.CommandDotNet.Registration;

public sealed record CommandCollision(string CommandPath, string ExistingOwnerId, string ConflictingOwnerId);
