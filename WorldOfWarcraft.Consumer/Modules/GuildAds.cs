using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Database.Context;

namespace WorldOfWarcraft.Consumer.Modules;

public sealed class GuildAds(WorldOfWarcraftDbContext context) : IGuildAds
{
    public async Task StageRemovalAsync(int guildId, CancellationToken ct) =>
        context.LfgAds.RemoveRange(await context.LfgAds.Where(a => a.IdGuild == guildId).ToListAsync(ct));
}
