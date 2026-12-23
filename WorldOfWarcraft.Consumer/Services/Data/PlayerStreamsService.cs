using GamersCommunity.Core.Players;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Services.Data;

public sealed class PlayerStreamsService(WorldOfWarcraftDbContext context)
    : PlayerMediaService<WorldOfWarcraftDbContext, Player, PlayerStream>(context, "PlayerStreams");
