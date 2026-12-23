using System.Linq.Expressions;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Links;
using GamersCommunity.Core.Players;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Consumer.Models;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Services.Data;

/// <summary>
/// The shortcuts a player pins on their profile: a label, an address and the social network
/// whose icon fronts the card. Unlike media there is nothing to hide, so visitors read the
/// same list as the owner.
/// </summary>
public sealed class PlayerLinksService(WorldOfWarcraftDbContext context)
    : LinksService<WorldOfWarcraftDbContext, PlayerLink, PlayerLinkDto>(context, "PlayerLinks")
{
    protected override async Task<LinkOwner> FindOwnerAsync(BusMessage message, CancellationToken ct)
    {
        var request = RequestPayload.Require<PlayerLinkListRequest>(message);
        if (request.PlayerPublicId == Guid.Empty)
            throw new BadRequestException("INVALID_PLAYER", "Player public id is required");

        var owner = await Context.Players.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PublicId == request.PlayerPublicId, ct)
            ?? throw new NotFoundException("NOT_FOUND", "Cannot find ressource");

        return new LinkOwner(owner.Id, owner.PublicId);
    }

    protected override async Task<LinkOwner> RequireEditableOwnerAsync(BusMessage message, PlayerLink? link, CancellationToken ct)
    {
        var caller = await CallerAuth.RequirePlayerAsync<Player>(Context, message, ct);
        if (link is not null && link.IdPlayer != caller.Id)
            throw new ForbiddenException("FORBIDDEN", "Cannot alter another player's links");

        return new LinkOwner(caller.Id, caller.PublicId);
    }

    protected override Expression<Func<PlayerLink, bool>> OwnedBy(int ownerId) => link => link.IdPlayer == ownerId;

    protected override PlayerLink NewLink(int ownerId) => new() { IdPlayer = ownerId };

    protected override PlayerLinkDto NewDto(Guid ownerPublicId) => new() { PlayerPublicId = ownerPublicId };
}
