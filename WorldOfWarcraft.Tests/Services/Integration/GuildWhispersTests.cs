using GamersCommunity.Core.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;
using WorldOfWarcraft.Consumer.Configuration;
using WorldOfWarcraft.Consumer.Integration;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Tests.Services.Integration;

public sealed class GuildWhispersTests : IPlatformConversationsClient, IDisposable
{
    private readonly WorldOfWarcraftDbContext _context = new(
        new DbContextOptionsBuilder<WorldOfWarcraftDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private string? _picture;

    [Theory]
    [InlineData("Horde", 195, "https://front.test/wow/wow-crests/image/horde-195-c41e3a-02-ffd100-1e2a4a.svg")]
    [InlineData("Alliance", 3, "https://front.test/wow/wow-crests/image/alliance-03-c41e3a-02-ffd100-1e2a4a.svg")]
    [InlineData(null, 0, "https://front.test/wow/wow-crests/image/alliance-00-c41e3a-02-ffd100-1e2a4a.svg")]
    public async Task The_channel_picture_is_the_address_of_the_crest_image(string? faction, int emblem, string expected)
    {
        _context.Players.Add(new Player { Id = 1, IdUser = 1, PlatformUserPublicId = Guid.NewGuid() });
        _context.Characters.Add(new Character
        {
            Id = 1,
            IdPlayer = 1,
            Pseudo = "Thrall",
            IdAlignmentNavigation = faction is null ? null : new Alignment { Id = 1, Entitled = faction },
        });
        await _context.SaveChangesAsync();
        var guild = new Guild
        {
            Id = 1,
            PublicId = Guid.NewGuid(),
            Entitled = "Les Insoumis",
            Discriminator = "0001",
            IdLeader = 1,
            CrestEmblem = emblem,
            CrestEmblemColor = "#c41e3a",
            CrestBorder = 2,
            CrestBorderColor = "#FFD100",
            CrestBackgroundColor = "#1e2a4a",
        };
        var settings = Options.Create(new AppSettings { PublicAssetsUrl = "https://front.test/wow/" });

        await new GuildWhispers(_context, this, settings, Log.Logger).OnUpdatedAsync(guild, default);

        Assert.Equal(expected, _picture);
    }

    public void Dispose() => _context.Dispose();

    Task IPlatformConversationsClient.EnsureManagedChannelAsync(string managedKey, string title, string? pictureUrl, Guid ownerUserPublicId, CancellationToken ct)
    {
        _picture = pictureUrl;
        return Task.CompletedTask;
    }

    Task IPlatformConversationsClient.AddManagedChannelMemberAsync(string managedKey, Guid userPublicId, CancellationToken ct) => Task.CompletedTask;

    Task IPlatformConversationsClient.RemoveManagedChannelMemberAsync(string managedKey, Guid userPublicId, CancellationToken ct) => Task.CompletedTask;

    Task IPlatformConversationsClient.DeleteManagedChannelAsync(string managedKey, CancellationToken ct) => Task.CompletedTask;
}
