using GamersCommunity.Core.Players;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Services.Data;

public sealed class PlayerVideosService(WorldOfWarcraftDbContext context)
    : PlayerMediaService<WorldOfWarcraftDbContext, Player, PlayerVideo>(context, "PlayerVideos");
