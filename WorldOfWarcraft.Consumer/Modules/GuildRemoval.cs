using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Modules;

/// <summary>
/// End of a guild, whether its leader disbands it or deletes their account.
/// </summary>
internal static class GuildRemoval
{
    /// <summary>
    /// Removes the guild and everything it owns, in the caller's unit of work: nothing is saved here.
    /// </summary>
    public static async Task StageAsync(WorldOfWarcraftDbContext context, IGuildAds ads, Guild guild, CancellationToken ct)
    {
        var rosters = await context.Rosters.Where(r => r.IdGuild == guild.Id).ToListAsync(ct);
        var rosterIds = rosters.Select(r => r.Id).ToList();

        context.RosterMembers.RemoveRange(await context.RosterMembers.Where(m => rosterIds.Contains(m.IdRoster)).ToListAsync(ct));
        context.Rosters.RemoveRange(rosters);
        context.GuildApplications.RemoveRange(await context.GuildApplications.Where(a => a.IdGuild == guild.Id).ToListAsync(ct));
        context.GamePosts.RemoveRange(await context.GamePosts.Where(p => p.IdGuild == guild.Id).ToListAsync(ct));
        await ads.StageRemovalAsync(guild.Id, ct);
        context.GuildLinks.RemoveRange(await context.GuildLinks.Where(l => l.IdGuild == guild.Id).ToListAsync(ct));
        context.GuildVips.RemoveRange(await context.GuildVips.Where(v => v.IdGuild == guild.Id).ToListAsync(ct));
        context.GuildMembers.RemoveRange(await context.GuildMembers.Where(m => m.IdGuild == guild.Id).ToListAsync(ct));
        context.Guilds.Remove(guild);
    }
}
