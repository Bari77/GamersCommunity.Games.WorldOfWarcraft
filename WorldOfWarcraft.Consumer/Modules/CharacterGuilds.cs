using GamersCommunity.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Consumer.Integration;
using WorldOfWarcraft.Database.Context;

namespace WorldOfWarcraft.Consumer.Modules;

public sealed class CharacterGuilds(WorldOfWarcraftDbContext context, IGuildWhispers whispers) : ICharacterGuilds
{
    public async Task<IReadOnlyList<LeftGuild>> StageRemovalAsync(int characterId, CancellationToken ct)
    {
        if (await context.Guilds.AnyAsync(g => g.IdLeader == characterId, ct))
            throw new ForbiddenException("CHARACTER_IS_GUILD_LEADER", "Transfer guild leadership before deleting this character");

        var left = await context.GuildMembers.AsNoTracking()
            .Where(m => m.IdCharacter == characterId)
            .Select(m => new LeftGuild(m.IdGuild, m.IdGuildNavigation.PublicId))
            .ToListAsync(ct);

        context.GuildMembers.RemoveRange(
            await context.GuildMembers.Where(m => m.IdCharacter == characterId).ToListAsync(ct));
        context.GuildApplications.RemoveRange(
            await context.GuildApplications.Where(a => a.IdCharacter == characterId).ToListAsync(ct));

        // What the character reviewed belongs to others: only the reviewer's name goes.
        foreach (var reviewed in await context.GuildApplications.Where(a => a.IdReviewer == characterId).ToListAsync(ct))
            reviewed.IdReviewer = null;
        foreach (var moderated in await context.GamePosts.Where(p => p.IdModerator == characterId).ToListAsync(ct))
            moderated.IdModerator = null;

        return left;
    }

    public async Task OnRemovedAsync(IReadOnlyList<LeftGuild> guilds, int playerId, CancellationToken ct)
    {
        foreach (var guild in guilds)
            await whispers.OnMemberLeftAsync(guild.Id, guild.PublicId, playerId, ct);
    }

    public async Task OnFactionChangedAsync(int characterId, CancellationToken ct)
    {
        foreach (var guild in await context.Guilds.AsNoTracking().Where(g => g.IdLeader == characterId).ToListAsync(ct))
            await whispers.OnUpdatedAsync(guild, ct);
    }
}
