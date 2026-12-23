namespace WorldOfWarcraft.Consumer.Modules;

/// <summary>
/// Guild a deleted character was a member of.
/// </summary>
public sealed record LeftGuild(int Id, Guid PublicId);
