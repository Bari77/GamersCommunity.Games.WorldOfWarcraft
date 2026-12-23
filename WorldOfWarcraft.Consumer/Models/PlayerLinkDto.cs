using GamersCommunity.Core.Links;

namespace WorldOfWarcraft.Consumer.Models;

public sealed class PlayerLinkDto : LinkDto
{
    public Guid PlayerPublicId { get; init; }
}
