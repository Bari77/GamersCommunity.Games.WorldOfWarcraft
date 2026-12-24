using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Database.Context;

namespace WorldOfWarcraft.Consumer.Modules;

public sealed class PlayerAds(WorldOfWarcraftDbContext context) : IPlayerAds
{
    public async Task StageRemovalAsync(int playerId, CancellationToken ct) =>
        context.LfgAds.RemoveRange(await context.LfgAds.Where(a => a.IdPlayer == playerId).ToListAsync(ct));
}
