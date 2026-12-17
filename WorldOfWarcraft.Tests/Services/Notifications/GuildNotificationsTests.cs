using GamersCommunity.Core.Notifications;
using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Consumer.Integration;
using WorldOfWarcraft.Consumer.Models;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;
using WorldOfWarcraft.Tests.Integration;

namespace WorldOfWarcraft.Tests.Services.Notifications;

public sealed class GuildNotificationsTests : IGameNotifier, IDisposable
{
    private static readonly Guid Leader = Guid.NewGuid();
    private static readonly Guid Officer = Guid.NewGuid();
    private static readonly Guid Member = Guid.NewGuid();
    private static readonly Guid Applicant = Guid.NewGuid();

    private readonly WorldOfWarcraftDbContext _context = new(
        new DbContextOptionsBuilder<WorldOfWarcraftDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private readonly List<GameNotification> _sent = [];

    private readonly GuildApplicationDto _application = new()
    {
        GuildPublicId = Guid.NewGuid(),
        GuildName = "Les Insoumis",
        CharacterPseudo = "Thrall",
        PlatformUserPublicId = Applicant,
    };

    public GuildNotificationsTests()
    {
        var ranks = new[] { GuildRankCodes.Leader, GuildRankCodes.Officer, GuildRankCodes.Member }
            .Select((code, i) => new GuildRank { Id = i + 1, Entitled = code })
            .ToList();
        _context.GuildRanks.AddRange(ranks);
        _context.Guilds.Add(new Guild
        {
            Id = 1,
            Entitled = "Les Insoumis",
            Discriminator = "0001",
            CrestEmblemColor = "#000",
            CrestBorderColor = "#000",
            CrestBackgroundColor = "#000",
        });

        // The applicant is also an officer through an alt: they must not be told about their own application.
        AddMember(1, Leader, rank: 1);
        AddMember(2, Officer, rank: 2);
        AddMember(3, Member, rank: 3);
        AddMember(4, Applicant, rank: 2);
        _context.SaveChanges();
    }

    public void Dispose() => _context.Dispose();

    Task IGameNotifier.NotifyAsync(GameNotification notification, CancellationToken ct)
    {
        _sent.Add(notification);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Tells_the_reviewers_of_the_guild_but_not_the_applicant()
    {
        await new GuildNotifications(_context, this).OnApplicationCreatedAsync(_application, 1, default);

        var sent = Assert.Single(_sent);
        Assert.Equal(GuildNotifications.ApplicationReceived, sent.Kind);
        Assert.Equal(new HashSet<Guid> { Leader, Officer }, sent.Recipients.ToHashSet());
        Assert.Equal($"/guilds/{_application.GuildPublicId}", sent.Path);
        Assert.Contains("Thrall", sent.Body!["fr"], StringComparison.Ordinal);
        Assert.Empty(GameNotificationValidator.Validate(sent, GameManifestFile.Load()));
    }

    [Theory]
    [InlineData(true, "Welcome")]
    [InlineData(false, "declined")]
    public async Task Tells_the_applicant_the_answer(bool accepted, string expected)
    {
        await new GuildNotifications(_context, this).OnApplicationReviewedAsync(_application, accepted, default);

        var sent = Assert.Single(_sent);
        Assert.Equal([Applicant], sent.Recipients);
        Assert.Contains(expected, sent.Title["en"], StringComparison.Ordinal);
        Assert.Empty(GameNotificationValidator.Validate(sent, GameManifestFile.Load()));
    }

    private void AddMember(int id, Guid platformUser, int rank)
    {
        _context.Players.Add(new Player { Id = id, IdUser = id, PlatformUserPublicId = platformUser });
        _context.Characters.Add(new Character { Id = id, IdPlayer = id, Pseudo = $"C{id}" });
        _context.GuildMembers.Add(new GuildMember { Id = id, IdGuild = 1, IdCharacter = id, IdGuildRank = rank });
    }
}
