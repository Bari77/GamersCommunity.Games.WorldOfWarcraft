using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Consumer.Services.Infra;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Tests.Services.Infra;

public class GameStatsProviderTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Recent = Now.AddDays(-3);
    private static readonly DateTime Old = Now.AddDays(-90);

    [Fact]
    public async Task Counts_what_exists_and_what_was_created_over_thirty_days()
    {
        await using var context = CreateContext();
        context.Players.AddRange(Player(1, Old), Player(2, Recent));
        context.Characters.AddRange(Character(1, 1, Old), Character(2, 2, Recent), Character(3, 2, Recent));
        await context.SaveChangesAsync();

        var stats = (await new GameStatsProvider(context).CollectAsync(Now)).ToDictionary(s => s.Key);

        Assert.Equal(2, stats["players"].Value);
        Assert.Equal(1, stats["players"].Last30Days);
        Assert.Equal(3, stats["characters"].Value);
        Assert.Equal(2, stats["characters"].Last30Days);
        Assert.Equal("Fiches", stats["players"].Label["fr"]);
        Assert.Equal("Profiles", stats["players"].Label["en"]);
    }

    [Fact]
    public async Task Counts_a_guild_as_active_only_when_something_happened_in_it_lately()
    {
        await using var context = CreateContext();
        context.Guilds.AddRange(Guild(1, Old), Guild(2, Old), Guild(3, Recent));
        context.GuildMembers.Add(new GuildMember { Id = 1, IdGuild = 2, IdCharacter = 1, CreationDate = Recent, ModificationDate = Recent });
        await context.SaveChangesAsync();

        var stats = (await new GameStatsProvider(context).CollectAsync(Now)).ToDictionary(s => s.Key);

        Assert.Equal(3, stats["guilds"].Value);
        Assert.Equal(2, stats["guilds.active"].Value);
    }

    [Fact]
    public async Task Rates_recruitment_ads_by_the_applications_received_while_they_were_up()
    {
        await using var context = CreateContext();
        context.GuildApplicationStatuses.AddRange(
            new GuildApplicationStatus { Id = 1, Entitled = GuildApplicationStatusCodes.Pending },
            new GuildApplicationStatus { Id = 2, Entitled = GuildApplicationStatusCodes.Accepted });
        context.Guilds.AddRange(Guild(1, Old), Guild(2, Old));
        context.LfgAds.AddRange(
            Ad(1, LfgAdKinds.Recruitment, guild: 1, created: Now.AddDays(-5), active: false),
            Ad(2, LfgAdKinds.Recruitment, guild: 2, created: Now.AddDays(-5), active: true),
            Ad(3, LfgAdKinds.LookingForGroup, guild: null, created: Now.AddDays(-1), active: true));
        context.GuildApplications.AddRange(
            Application(1, guild: 1, status: 2, created: Now.AddDays(-4), reviewed: Now.AddDays(-2)),
            Application(2, guild: 2, status: 1, created: Now.AddDays(-10), reviewed: null));
        await context.SaveChangesAsync();

        var stats = (await new GameStatsProvider(context).CollectAsync(Now)).ToDictionary(s => s.Key);

        Assert.Equal(50, stats["recruit.answered"].Value);
        Assert.Equal(GamersCommunity.Core.Stats.GameStatUnit.Percent, stats["recruit.answered"].Unit);
        Assert.Equal(2, stats["lfg.active"].Value);
        Assert.Equal(3, stats["lfg.active"].Last30Days);
        Assert.Equal(1, stats["applications.accepted"].Value);
        Assert.Equal(1, stats["applications.accepted"].Last30Days);
    }

    [Fact]
    public async Task Reports_zero_rather_than_dividing_by_zero_on_an_empty_game()
    {
        await using var context = CreateContext();

        var stats = await new GameStatsProvider(context).CollectAsync(Now);

        Assert.All(stats, s => Assert.Equal(0, s.Value));
    }

    private static WorldOfWarcraftDbContext CreateContext() => new(
        new DbContextOptionsBuilder<WorldOfWarcraftDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static Player Player(int id, DateTime created) => new() { Id = id, IdUser = id, CreationDate = created, ModificationDate = created };

    private static Character Character(int id, int player, DateTime created) => new()
    {
        Id = id, IdPlayer = player, Pseudo = $"C{id}", CreationDate = created, ModificationDate = created,
    };

    private static Guild Guild(int id, DateTime modified) => new()
    {
        Id = id, Entitled = $"G{id}", Discriminator = "0001", CrestEmblemColor = "#000", CrestBorderColor = "#000",
        CrestBackgroundColor = "#000", CreationDate = Old, ModificationDate = modified,
    };

    private static LfgAd Ad(int id, string kind, int? guild, DateTime created, bool active) => new()
    {
        Id = id, Kind = kind, IdGuild = guild, IdPlayer = 1, Title = "t", Body = "b", CreationDate = created,
        ModificationDate = created, ExpiresAt = active ? Now.AddDays(1) : created.AddDays(2), IsActive = active,
    };

    private static GuildApplication Application(int id, int guild, int status, DateTime created, DateTime? reviewed) => new()
    {
        Id = id, IdGuild = guild, IdCharacter = 1, Message = "m", IdStatus = status, CreationDate = created,
        ModificationDate = created, ReviewedAt = reviewed,
    };
}
