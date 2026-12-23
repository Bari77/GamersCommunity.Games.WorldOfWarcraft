using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Realtime;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using Microsoft.EntityFrameworkCore;
using Serilog.Core;
using WorldOfWarcraft.Consumer.Realtime;
using WorldOfWarcraft.Consumer.Services.Data;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Tests.Services.Data;

/// <summary>
/// Who may take a message off the guild walls and the public chats.
/// </summary>
public sealed class MessageModerationTests : IPlatformModeratorsClient, IRealtimeEventPublisher, IDisposable
{
    private const int Author = 1;
    private const int Staff = 2;
    private const int Member = 3;
    private const int Stranger = 4;

    private static readonly Guid Moderator = Guid.NewGuid();
    private static readonly Guid Post = Guid.NewGuid();
    private static readonly Guid Ad = Guid.NewGuid();

    private readonly WorldOfWarcraftDbContext _context = new(
        new DbContextOptionsBuilder<WorldOfWarcraftDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private readonly List<object> _published = [];
    private string? _askedGame;

    public MessageModerationTests()
    {
        _context.GuildRanks.AddRange(GuildRankCodes.All.Select((code, i) => new GuildRank { Id = i + 1, Entitled = code }));
        _context.Guilds.Add(new Guild
        {
            Id = 1,
            Entitled = "Les Insoumis",
            Discriminator = "0001",
            CrestEmblemColor = "#000",
            CrestBorderColor = "#000",
            CrestBackgroundColor = "#000",
        });
        AddMember(Author, GuildRankCodes.Member);
        AddMember(Staff, GuildRankCodes.Officer);
        AddMember(Member, GuildRankCodes.Member);
        _context.Players.Add(new Player { Id = Stranger, IdKeycloak = KeycloakOf(Stranger) });
        _context.GamePosts.Add(new GamePost { Id = 1, PublicId = Post, IdPlayer = Author, IdGuild = 1, Body = "insult" });
        _context.LfgAds.Add(new LfgAd
        {
            Id = 1,
            PublicId = Ad,
            IdPlayer = Author,
            Kind = LfgAdKinds.LookingForGroup,
            Title = "",
            Body = "insult",
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            IsActive = true,
        });
        _context.SaveChanges();
    }

    public void Dispose() => _context.Dispose();

    Task IPlatformModeratorsClient.EnsureGameModeratorAsync(BusMessage message, string gameId, CancellationToken ct)
    {
        _askedGame = gameId;
        return message.Caller?.Subject == Moderator.ToString()
            ? Task.CompletedTask
            : throw new ForbiddenException("FORBIDDEN", "Moderator role required");
    }

    Task IRealtimeEventPublisher.PublishAsync<T>(T payload, CancellationToken ct)
    {
        _published.Add(payload!);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task A_moderator_without_a_sheet_deletes_any_post()
    {
        await DeletePostAsync(Moderator);

        Assert.Empty(_context.GamePosts);
        Assert.Equal(RealtimeGames.WorldOfWarcraft, _askedGame);
    }

    [Theory]
    [InlineData(Author)]
    [InlineData(Staff)]
    public async Task Author_and_guild_staff_delete_a_post_without_asking_the_platform(int player)
    {
        await DeletePostAsync(KeycloakOf(player));

        Assert.Empty(_context.GamePosts);
        Assert.Null(_askedGame);
    }

    [Theory]
    [InlineData(Member)]
    [InlineData(Stranger)]
    public async Task Other_players_cannot_delete_a_post(int player)
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => DeletePostAsync(KeycloakOf(player)));

        Assert.Single(_context.GamePosts);
    }

    [Fact]
    public async Task A_moderator_takes_a_chat_message_off_for_everyone()
    {
        await DeleteAdAsync(Moderator);

        // Kept, so that deleting it does not reset its author's cooldown.
        Assert.False(Assert.Single(_context.LfgAds).IsActive);
        var deleted = Assert.IsType<LfgMessageDeletedRealtimeEvent>(Assert.Single(_published));
        Assert.Equal((Ad, LfgAdKinds.LookingForGroup), (deleted.Message.PublicId, deleted.Message.Kind));
        await Assert.ThrowsAsync<NotFoundException>(() => DeleteAdAsync(Moderator));
    }

    [Theory]
    [InlineData(Staff)]
    [InlineData(Stranger)]
    public async Task Players_cannot_delete_a_chat_message(int player)
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => DeleteAdAsync(KeycloakOf(player)));

        Assert.True(Assert.Single(_context.LfgAds).IsActive);
        Assert.Empty(_published);
    }

    private static Guid KeycloakOf(int player) => new(player, 0, 0, new byte[8]);

    private Task DeletePostAsync(Guid caller) => SendAsync(new GamePostsService(_context, null!, this, Logger.None), Post, caller);

    private Task DeleteAdAsync(Guid caller) => SendAsync(new LfgAdsService(_context, this, null!, null!, this, Logger.None), Ad, caller);

    private static Task<string> SendAsync(IBusService service, Guid publicId, Guid caller) => service.HandleAsync(new BusMessage
    {
        Type = BusServiceTypeEnum.DATA,
        Resource = service.Resource,
        Action = "Delete",
        Data = JsonSafe.Serialize(new { publicId }),
        Caller = new CallerIdentity { Subject = caller.ToString() },
    });

    private void AddMember(int id, string rank)
    {
        _context.Players.Add(new Player { Id = id, IdKeycloak = KeycloakOf(id) });
        _context.Characters.Add(new Character { Id = id, IdPlayer = id, Pseudo = $"C{id}" });
        _context.GuildMembers.Add(new GuildMember
        {
            Id = id,
            IdGuild = 1,
            IdCharacter = id,
            IdGuildRank = Array.IndexOf([.. GuildRankCodes.All], rank) + 1,
        });
    }
}
