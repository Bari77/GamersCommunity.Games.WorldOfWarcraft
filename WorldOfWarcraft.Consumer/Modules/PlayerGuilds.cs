using GamersCommunity.Core.AccountData;
using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Consumer.Integration;
using WorldOfWarcraft.Consumer.Security;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Modules;

public sealed class PlayerGuilds(
    WorldOfWarcraftDbContext context,
    IGuildAds ads,
    IGuildWhispers whispers,
    IGuildNotifications notifications) : IPlayerGuilds
{
    public async Task<IReadOnlyList<AccountLeadership>> ListLeadershipsAsync(int playerId, CancellationToken ct)
    {
        var guilds = await context.Guilds.AsNoTracking()
            .Where(g => g.IdLeaderNavigation.IdPlayer == playerId)
            .OrderBy(g => g.Entitled)
            .Select(g => new { g.Id, g.Entitled })
            .ToListAsync(ct);

        var leaderships = new List<AccountLeadership>(guilds.Count);
        foreach (var guild in guilds)
        {
            var successor = await FindSuccessorAsync(guild.Id, playerId, ct);
            leaderships.Add(new AccountLeadership
            {
                Group = guild.Entitled,
                Successor = successor?.IdCharacterNavigation.Pseudo,
            });
        }

        return leaderships;
    }

    public async Task<PlayerGuildsRemoval> StageRemovalAsync(int playerId, CancellationToken ct)
    {
        var transferred = new List<Guild>();
        var disbanded = new List<Guid>();
        foreach (var guild in await context.Guilds.Where(g => g.IdLeaderNavigation.IdPlayer == playerId).ToListAsync(ct))
        {
            if (await FindSuccessorAsync(guild.Id, playerId, ct) is { } successor)
            {
                var now = DateTime.UtcNow;
                successor.IdGuildRank = await GuildAuth.RequireRankIdAsync(context, GuildRankCodes.Leader, ct);
                successor.ModificationDate = now;
                guild.IdLeader = successor.IdCharacter;
                guild.ModificationDate = now;
                transferred.Add(guild);
            }
            else
            {
                await GuildRemoval.StageAsync(context, ads, guild, ct);
                disbanded.Add(guild.PublicId);
            }
        }

        context.RosterMembers.RemoveRange(
            await context.RosterMembers.Where(m => m.IdCharacterNavigation.IdPlayer == playerId).ToListAsync(ct));
        context.GuildMembers.RemoveRange(
            await context.GuildMembers.Where(m => m.IdCharacterNavigation.IdPlayer == playerId).ToListAsync(ct));
        context.GuildApplications.RemoveRange(
            await context.GuildApplications.Where(a => a.IdCharacterNavigation.IdPlayer == playerId).ToListAsync(ct));
        context.GamePosts.RemoveRange(await context.GamePosts.Where(p => p.IdPlayer == playerId).ToListAsync(ct));

        // What their characters reviewed belongs to others: only the reviewer's name goes.
        foreach (var reviewed in await context.GuildApplications
                     .Where(a => a.IdReviewerNavigation!.IdPlayer == playerId).ToListAsync(ct))
            reviewed.IdReviewer = null;
        foreach (var moderated in await context.GamePosts
                     .Where(p => p.IdModeratorNavigation!.IdPlayer == playerId).ToListAsync(ct))
            moderated.IdModerator = null;

        return new PlayerGuildsRemoval(transferred, disbanded);
    }

    public async Task OnRemovedAsync(PlayerGuildsRemoval removal, CancellationToken ct)
    {
        foreach (var guild in removal.Transferred)
        {
            await whispers.OnUpdatedAsync(guild, ct);
            await notifications.OnLeadershipReceivedAsync(guild, ct);
        }

        foreach (var publicId in removal.Disbanded)
            await whispers.OnDisbandedAsync(publicId, ct);
    }

    private async Task<GuildMember?> FindSuccessorAsync(int guildId, int playerId, CancellationToken ct)
    {
        var members = await context.GuildMembers
            .Include(m => m.IdCharacterNavigation)
            .Include(m => m.IdGuildRankNavigation)
            .Where(m => m.IdGuild == guildId && m.IdCharacterNavigation.IdPlayer != playerId)
            .ToListAsync(ct);

        return members
            .OrderByDescending(m => GuildAuth.Weight(m.IdGuildRankNavigation.Entitled))
            .ThenBy(m => m.CreationDate)
            .ThenBy(m => m.Id)
            .FirstOrDefault();
    }
}
