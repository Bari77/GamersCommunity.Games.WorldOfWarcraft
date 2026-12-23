namespace WorldOfWarcraft.Consumer.Models;

/// <summary>
/// The guild whose links are read, added or reordered.
/// </summary>
public sealed class GuildLinksRequest
{
    public Guid GuildPublicId { get; init; }
}
