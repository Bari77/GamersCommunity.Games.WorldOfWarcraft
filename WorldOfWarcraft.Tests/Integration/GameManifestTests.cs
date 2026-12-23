using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Tests;
using Microsoft.Extensions.Options;
using Serilog.Core;
using WorldOfWarcraft.Consumer;
using WorldOfWarcraft.Consumer.Integration;
using WorldOfWarcraft.Consumer.Realtime;

namespace WorldOfWarcraft.Tests.Integration;

public class GameManifestTests() : GamersCommunity.Core.Tests.GameManifestTests("WorldOfWarcraft.Front", "src/app/world-of-warcraft.routes.ts")
{
    protected override string MicroserviceId => PlatformEventsSubscriber.MicroserviceId;

    protected override string Queue => new WorldOfWarcraftServiceConsumer(
        Options.Create(new RabbitMQSettings { Hostname = "", Username = "", Password = "", Timeout = 1 }),
        null!,
        Logger.None).QUEUE;

    [Fact]
    public void Names_itself_the_same_way_in_its_realtime_feed()
    {
        var id = GameManifestFile.Load().Id;
        var environments = Path.Combine(FrontDirectory(), "src", "environments");

        Assert.Equal(RealtimeGames.WorldOfWarcraft, id);
        Assert.All(Directory.GetFiles(environments, "*.ts"), file =>
            Assert.Contains($"/hubs/lfg?game={id}\"", File.ReadAllText(file), StringComparison.Ordinal));
    }
}
