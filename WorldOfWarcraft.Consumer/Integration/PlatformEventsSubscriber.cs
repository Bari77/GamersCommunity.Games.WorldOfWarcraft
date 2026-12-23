using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Rabbit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Serilog;
using WorldOfWarcraft.Database.Context;

namespace WorldOfWarcraft.Consumer.Integration;

/// <summary>
/// Keeps the names and avatars of the Platform users up to date in the game's database.
/// </summary>
public sealed class PlatformEventsSubscriber(IOptions<RabbitMQSettings> opts, IServiceScopeFactory scopeFactory, ILogger logger)
    : PlatformUserSnapshotSubscriber<WorldOfWarcraftDbContext>(MicroserviceId, opts, scopeFactory, logger)
{
    public const string MicroserviceId = "worldofwarcraft";
}
