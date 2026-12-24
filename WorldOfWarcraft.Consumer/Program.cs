using GamersCommunity.Core.AccountData;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Hosting;
using GamersCommunity.Core.Logging;
using GamersCommunity.Core.Moderation;
using GamersCommunity.Core.Outbox;
using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Services;
using GamersCommunity.Core.Stats;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using WorldOfWarcraft.Consumer.Configuration;
using WorldOfWarcraft.Consumer.Integration;
using WorldOfWarcraft.Consumer.Modules;
using WorldOfWarcraft.Consumer.Services.Infra;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Seed;

namespace WorldOfWarcraft.Consumer;

public class Program
{
    public static Task Main(string[] args) =>
        GamersCommunityConsumerHost.RunAsync<WorldOfWarcraftDbContext, WorldOfWarcraftServiceConsumer>(
            args,
            consoleTitle: "WorldOfWarcraft MicroService",
            configureLogging: (context, logging) =>
            {
                var loggerSettings = context.Configuration.GetSection("LoggerSettings").Get<LoggerSettings>() ?? new LoggerSettings();
                Logger.Initialize(loggerSettings, "WorldOfWarcraft MS", context.HostingEnvironment, context.Configuration);
                logging.ClearProviders();
                Log.Information("Starting ...");
            },
            configureServices: (context, services) =>
            {
                services.AddOptions<AppSettings>().Bind(context.Configuration.GetSection("AppSettings")).ValidateOnStart();
                services.AddRealtimeEventPublisher();
                services.AddPlatformRpcClients();
                services.AddMessageRules(
                    context.Configuration,
                    "worldofwarcraft.com", "battle.net", "blizzard.com", "wowhead.com", "raider.io", "warcraftlogs.com", "raidbots.com");
                services.AddScoped<ICharacterDirectory, CharacterDirectory>();
                services.AddScoped<ICharacterGuilds, CharacterGuilds>();
                services.AddScoped<IGuildAds, GuildAds>();
                services.AddScoped<IPlayerAds, PlayerAds>();
                services.AddScoped<IPlayerGuilds, PlayerGuilds>();
                services.AddScoped<IGuildWhispers, GuildWhispers>();
                services.AddScoped<IGuildNotifications, GuildNotifications>();
                services.Scan(scan => scan
                    .FromAssembliesOf(typeof(AppSettings))
                    .AddClasses(c => c.AssignableTo<IBusService>())
                    .AsImplementedInterfaces()
                    .WithScopedLifetime());
                services.AddScoped<HealthService>();
                services.AddGameStats<GameStatsProvider>();
                services.AddAccountData<AccountDataProvider>();
                services.AddHostedService<PlatformEventsSubscriber>();
                services.AddGameRegistration(context.Configuration);
                services.AddOutbox<WorldOfWarcraftDbContext>();
            },
            afterMigrate: async (db, sp, _) =>
            {
                var seedLogger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("ReferenceDataSeed");
                await ReferenceDataSeed.EnsureAsync(db, seedLogger);
            });
}
