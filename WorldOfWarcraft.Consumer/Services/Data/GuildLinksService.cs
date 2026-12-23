using System.Linq.Expressions;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Links;
using GamersCommunity.Core.Players;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Consumer.Models;
using WorldOfWarcraft.Consumer.Security;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Services.Data;

/// <summary>
/// The shortcuts a guild pins on its page: Discord, forum, streams. Read by anyone visiting the
/// sheet, curated by the officers who run the guild's settings.
/// </summary>
public sealed class GuildLinksService(WorldOfWarcraftDbContext context)
    : LinksService<WorldOfWarcraftDbContext, GuildLink, GuildLinkDto>(context, "GuildLinks")
{
    protected override async Task<LinkOwner> FindOwnerAsync(BusMessage message, CancellationToken ct)
    {
        var guildPublicId = RequestPayload.Require<GuildLinksRequest>(message).GuildPublicId;
        if (guildPublicId == Guid.Empty)
            throw new BadRequestException("VALIDATION", "Guild public id is required");

        var guild = await Context.Guilds.AsNoTracking()
            .FirstOrDefaultAsync(g => g.PublicId == guildPublicId, ct)
            ?? throw new NotFoundException("GUILD_NOT_FOUND", "Guild not found");

        return new LinkOwner(guild.Id, guild.PublicId);
    }

    protected override async Task<LinkOwner> RequireEditableOwnerAsync(BusMessage message, GuildLink? link, CancellationToken ct)
    {
        var owner = link is null
            ? await FindOwnerAsync(message, ct)
            : await Context.Guilds.AsNoTracking()
                .Where(g => g.Id == link.IdGuild)
                .Select(g => new LinkOwner(g.Id, g.PublicId))
                .FirstAsync(ct);

        var caller = await CallerAuth.RequirePlayerAsync<Player>(Context, message, ct);
        await GuildAuth.RequireStandingAsync(Context, owner.Id, caller.Id, GuildRankCodes.Officer, ct);

        return owner;
    }

    protected override Expression<Func<GuildLink, bool>> OwnedBy(int ownerId) => link => link.IdGuild == ownerId;

    protected override GuildLink NewLink(int ownerId) => new() { IdGuild = ownerId };

    protected override GuildLinkDto NewDto(Guid ownerPublicId) => new() { GuildPublicId = ownerPublicId };
}
