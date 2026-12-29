namespace SkyCD.Extensions.CommandDotNet;

public sealed record CommandCollision(string CommandPath, string ExistingOwnerId, string ConflictingOwnerId);
