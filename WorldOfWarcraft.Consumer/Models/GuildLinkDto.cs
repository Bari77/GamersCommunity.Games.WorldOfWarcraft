using GamersCommunity.Core.Links;

namespace WorldOfWarcraft.Consumer.Models;

public sealed class GuildLinkDto : LinkDto
{
    public Guid GuildPublicId { get; init; }
}
