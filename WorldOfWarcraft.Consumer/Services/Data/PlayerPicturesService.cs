using GamersCommunity.Core.Players;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Services.Data;

public sealed class PlayerPicturesService(WorldOfWarcraftDbContext context)
    : PlayerMediaService<WorldOfWarcraftDbContext, Player, PlayerPicture>(context, "PlayerPictures");
