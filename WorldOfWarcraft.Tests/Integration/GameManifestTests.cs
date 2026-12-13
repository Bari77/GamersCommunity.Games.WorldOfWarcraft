using GamersCommunity.Core.Rabbit;
using Microsoft.Extensions.Options;
using Serilog.Core;
using WorldOfWarcraft.Consumer;
using WorldOfWarcraft.Consumer.Integration;
using WorldOfWarcraft.Consumer.Realtime;

namespace WorldOfWarcraft.Tests.Integration;

/// <summary>
/// The platform only knows what <c>game.json</c> says: it must match the code it describes.
/// </summary>
public class GameManifestTests
{
    [Fact]
    public void Announces_the_identity_the_microservice_uses()
    {
        var game = GameManifestFile.Load();

        Assert.Equal(PlatformEventsSubscriber.MicroserviceId, game.Id);
        var broker = new RabbitMQSettings { Hostname = "", Username = "", Password = "", Timeout = 1 };
        var consumer = new WorldOfWarcraftServiceConsumer(Options.Create(broker), null!, Logger.None);
        Assert.Equal(consumer.QUEUE, game.Queue);
    }

    [Fact]
    public void Announces_what_the_front_really_exposes()
    {
        var front = GameManifestFile.Load().Front;
        var root = FrontDirectory();
        var federation = File.ReadAllText(Path.Combine(root, "federation.config.mjs"));
        var routes = File.ReadAllText(Path.Combine(root, "src", "app", "world-of-warcraft.routes.ts"));

        Assert.Contains($"name: \"{front.Remote}\"", federation, StringComparison.Ordinal);
        Assert.Contains($"\"{front.Module}\": \"./src/app/world-of-warcraft.routes.ts\"", federation, StringComparison.Ordinal);
        Assert.Contains($"export const {front.Export}: Routes", routes, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(root, "public", front.Logo)), $"public/{front.Logo} is missing.");
    }

    [Fact]
    public void Names_itself_the_same_way_in_its_realtime_feed()
    {
        var id = GameManifestFile.Load().Id;
        var environments = Path.Combine(FrontDirectory(), "src", "environments");

        Assert.Equal(RealtimeGames.WorldOfWarcraft, id);
        Assert.All(Directory.GetFiles(environments, "*.ts"), file =>
            Assert.Contains($"/hubs/lfg?game={id}\"", File.ReadAllText(file), StringComparison.Ordinal));
    }

    private static string FrontDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "WorldOfWarcraft.Front")))
            directory = directory.Parent;

        return Path.Combine(directory?.FullName ?? throw new DirectoryNotFoundException("WorldOfWarcraft.Front"), "WorldOfWarcraft.Front");
    }
}
