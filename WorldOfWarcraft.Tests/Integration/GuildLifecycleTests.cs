using System.Text.Json;
using GamersCommunity.Core.AccountData;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Tests.Integration;

/// <summary>
/// Walks through the screens as two players would, so every query and write runs on SQL Server.
/// </summary>
[Collection(ConsumerCollection.Name)]
public class GuildLifecycleTests(ConsumerFixture consumer)
{
    private const int Human = 1;
    private const int Orc = 2;
    private const int WarriorArms = 1;
    private const int WarriorFury = 2;
    private static int _nextUser = 100;

    [IntegrationFact]
    public async Task Player_and_characters_are_saved_and_found()
    {
        var (caller, player) = await LoadPlayerAsync();
        var main = await CreateCharacterAsync(caller, "Thrall");
        var alt = await CreateCharacterAsync(caller, "Jaina");

        var sheet = await consumer.SendAsync("Players", "Update", new { presentationIg = "<p>Éowyn</p><script>x</script>", nbMount = 12 }, caller, player);
        Assert.Equal("<p>Éowyn</p>", sheet.GetProperty("presentationIg").GetString());
        await consumer.SendAsync("Characters", "Update", new { main = true, level = 60 }, caller, alt);

        var characters = await consumer.SendAsync("Characters", "List", new { playerPublicId = player });
        Assert.Equal(alt, Id(Assert.Single(characters.EnumerateArray(), c => c.GetProperty("main").GetBoolean())));
        Assert.Equal("warrior", (await consumer.SendAsync("Characters", "Get", publicId: main)).GetProperty("className").GetString());

        var cursor = new { query = "Thrall", idServer = 1, idAlignment = 1, idDirection = 1, idClass = 1, idRace = Human, minLevel = 10, minIlvl = 1, idSpecializationClass = WarriorArms, inGuild = false, beforeCreationDate = DateTime.UtcNow.AddMinutes(1), beforePublicId = Guid.NewGuid(), take = 5 };
        Assert.Equal([main], Ids((await consumer.SendAsync("Characters", "Search", cursor)).GetProperty("items")));
        await consumer.SendAsync("Players", "Search", cursor);
        Assert.Contains(player, Ids((await consumer.SendAsync("Players", "Search", new { idClass = 1 })).GetProperty("items")));

        Assert.Contains(player, Ids((await consumer.SendAsync("HomeFeed", "Get")).GetProperty("latestPlayers")));
        Assert.NotEqual(0, (await consumer.SendAsync("Characters", "Options")).GetProperty("raceClasses").GetArrayLength());
        Assert.NotEqual(0, (await consumer.SendAsync("Classes", "List")).GetArrayLength());
        await consumer.SendAsync("Characters", "Delete", null, caller, main);
        Assert.Equal([alt], Ids(await consumer.SendAsync("Characters", "List", new { playerPublicId = player })));
    }

    [IntegrationFact]
    public async Task Player_media_and_links_follow_their_lifecycle()
    {
        var (caller, player) = await LoadPlayerAsync();

        foreach (var resource in new[] { "PlayerPictures", "PlayerVideos", "PlayerStreams" })
        {
            var created = Id(await consumer.SendAsync(resource, "Create", new { url = "https://example.test/a", caption = "é", share = false }, caller));
            Assert.Empty(Ids(await consumer.SendAsync(resource, "List", new { playerPublicId = player })));
            await consumer.SendAsync(resource, "Update", new { share = true }, caller, created);
            Assert.Equal([created], Ids(await consumer.SendAsync(resource, "List", new { playerPublicId = player })));
            await consumer.SendAsync(resource, "Delete", null, caller, created);
            Assert.Empty(Ids(await consumer.SendAsync(resource, "List", new { playerPublicId = player }, caller)));
        }

        var first = Id(await consumer.SendAsync("PlayerLinks", "Create", new { url = "https://example.test/1", label = "One" }, caller));
        var second = Id(await consumer.SendAsync("PlayerLinks", "Create", new { url = "https://example.test/2", label = "Two" }, caller));
        await consumer.SendAsync("PlayerLinks", "Reorder", new { publicIds = new[] { second, first } }, caller);
        await consumer.SendAsync("PlayerLinks", "Update", new { label = "Deux" }, caller, second);
        Assert.Equal([second, first], Ids(await consumer.SendAsync("PlayerLinks", "List", new { playerPublicId = player })));
        await consumer.SendAsync("PlayerLinks", "Delete", null, caller, first);
    }

    [IntegrationFact]
    public async Task Guild_lives_from_creation_to_disband()
    {
        var (leader, _) = await LoadPlayerAsync();
        var (recruit, _) = await LoadPlayerAsync();
        var founder = await CreateCharacterAsync(leader, "Founder");
        var joiner = await CreateCharacterAsync(recruit, "Joiner");
        var created = await consumer.SendAsync("Guilds", "Create", new { entitled = "Fellowship", founderCharacterPublicId = founder, orientation = "pvp" }, leader);
        var guild = Id(created);
        Assert.Equal("leader", created.GetProperty("viewerRank").GetString());
        Assert.Equal([guild], Ids(await consumer.SendAsync("Guilds", "ListPostable", caller: leader)));

        // Application, then rank.
        var application = Id(await consumer.SendAsync("GuildApplications", "Create", new { guildPublicId = guild, characterPublicId = joiner, message = "Hi" }, recruit));
        Assert.Equal([application], Ids(await consumer.SendAsync("GuildApplications", "ListMine", caller: recruit)));
        Assert.Equal([application], Ids(await consumer.SendAsync("GuildApplications", "List", new { guildPublicId = guild }, leader)));
        await consumer.SendAsync("GuildApplications", "Review", new { publicId = application, accept = true }, leader);
        var sheet = await consumer.SendAsync("Guilds", "Get", publicId: guild);
        Assert.Equal(2, sheet.GetProperty("memberCount").GetInt32());
        var found = await consumer.SendAsync("Guilds", "Search", new
        {
            query = "Fellow",
            idServer = 1,
            idAlignment = 1,
            orientation = "pvp",
            minLevel = 1,
            minMembers = 2,
            beforeCreationDate = DateTime.UtcNow.AddMinutes(1),
            beforePublicId = Guid.NewGuid(),
        });
        Assert.Equal([guild], Ids(found.GetProperty("items")));

        // Wall: a member's post waits for an officer.
        var post = Id(await consumer.SendAsync("GamePosts", "Create", new { guildPublicId = guild, body = "<p>gg</p>", visibility = "public" }, recruit));
        Assert.Empty(Ids((await WallAsync(guild)).GetProperty("items")));
        Assert.Equal([post], Ids((await consumer.SendAsync("GamePosts", "ListPending", new { guildPublicId = guild }, leader)).GetProperty("items")));
        await consumer.SendAsync("GamePosts", "Moderate", new { publicId = post, approve = true }, leader);
        Assert.Equal([post], Ids((await WallAsync(guild)).GetProperty("items")));
        await consumer.SendAsync("GamePosts", "Update", new { publicId = post, body = "<p>wp</p>" }, recruit);
        await consumer.SendAsync("GamePosts", "Delete", new { publicId = post }, recruit);

        // A moderator has no sheet here, and still removes what a stranger cannot.
        var (stranger, _) = await LoadPlayerAsync();
        var insult = Id(await consumer.SendAsync("GamePosts", "Create", new { guildPublicId = guild, body = "<p>insult</p>" }, leader));
        var refused = await Assert.ThrowsAsync<RpcException>(() => consumer.SendAsync("GamePosts", "Delete", new { publicId = insult }, stranger));
        Assert.Equal("FORBIDDEN", refused.Code);
        await consumer.SendAsync("GamePosts", "Delete", new { publicId = insult, rule = "harassment", explanation = "Insults a player" }, PlatformStub.Moderator);
        Assert.Empty(Ids((await WallAsync(guild)).GetProperty("items")));

        // Links.
        var first = Id(await consumer.SendAsync("GuildLinks", "Create", new { guildPublicId = guild, url = "https://example.test/1", label = "One" }, leader));
        var second = Id(await consumer.SendAsync("GuildLinks", "Create", new { guildPublicId = guild, url = "https://example.test/2", label = "Two" }, leader));
        await consumer.SendAsync("GuildLinks", "Reorder", new { guildPublicId = guild, publicIds = new[] { second, first } }, leader);
        await consumer.SendAsync("GuildLinks", "Update", new { label = "Deux" }, leader, second);
        Assert.Equal([second, first], Ids(await consumer.SendAsync("GuildLinks", "List", new { guildPublicId = guild })));
        await consumer.SendAsync("GuildLinks", "Delete", null, leader, first);

        // Recruitment ad, published to the realtime queue.
        var ad = await consumer.SendAsync("LfgAds", "Create", new { body = "Need a healer", guildPublicId = guild }, leader);
        var kind = ad.GetProperty("kind").GetString();
        Assert.Contains(Id(ad), Ids(await consumer.SendAsync("LfgAds", "ListRecent", new { kind })));
        Assert.Contains(Id(ad), Ids(await consumer.SendAsync("LfgAds", "ListBefore", new { kind, beforeCreationDate = DateTime.UtcNow.AddMinutes(1), beforePublicId = Guid.NewGuid() })));
        Assert.Equal([Id(ad)], Ids((await consumer.SendAsync("LfgAds", "Search", new { kind, query = "healer", idServer = 1 })).GetProperty("items")));

        refused = await Assert.ThrowsAsync<RpcException>(() => consumer.SendAsync("LfgAds", "Delete", new { publicId = Id(ad) }, stranger));
        Assert.Equal("FORBIDDEN", refused.Code);
        await consumer.SendAsync("LfgAds", "Report", new { publicId = Id(ad) }, stranger);
        Assert.Contains("Reports.Create", await consumer.PlatformCallsAsync());
        await consumer.SendAsync("LfgAds", "Delete", new { publicId = Id(ad), rule = "harassment", explanation = "Insults a player" }, PlatformStub.Moderator);
        var deleted = Assert.Single((await consumer.SendAsync("LfgAds", "ListRecent", new { kind })).EnumerateArray(), a => Id(a) == Id(ad));
        Assert.True(deleted.GetProperty("isDeleted").GetBoolean());
        Assert.Equal("", deleted.GetProperty("body").GetString());
        Assert.Empty(Ids((await consumer.SendAsync("LfgAds", "Search", new { kind, query = "healer" })).GetProperty("items")));

        // Handover, departure, end.
        await consumer.SendAsync("Guilds", "Update", new { sentence = "Hello" }, leader, guild);
        await consumer.SendAsync("Guilds", "SetRank", new { guildPublicId = guild, characterPublicId = joiner, rank = "officer" }, leader);
        await consumer.SendAsync("Guilds", "TransferLeadership", new { guildPublicId = guild, characterPublicId = joiner }, leader);
        await consumer.SendAsync("Guilds", "Leave", new { guildPublicId = guild, characterPublicId = founder }, leader);
        await consumer.SendAsync("Guilds", "Disband", new { guildPublicId = guild, confirmation = $"Fellowship#{created.GetProperty("discriminator").GetString()}" }, recruit);
        var gone = await Assert.ThrowsAsync<RpcException>(() => consumer.SendAsync("Guilds", "Get", publicId: guild));
        Assert.Equal("GUILD_NOT_FOUND", gone.Code);
        Assert.Contains("Users.Sanctions", await consumer.PlatformCallsAsync());
        Assert.Contains("Conversations.DELETE_GUILD", await consumer.PlatformCallsAsync());
    }

    /// <summary>
    /// The player leaves something in every table of the game, so that every foreign key is met on SQL Server.
    /// </summary>
    [IntegrationFact]
    public async Task Deleted_account_takes_everything_but_the_guild()
    {
        var (leader, leaderPlayer) = await LoadPlayerAsync();
        var (member, _) = await LoadPlayerAsync();
        var (officer, _) = await LoadPlayerAsync();
        var founder = await CreateCharacterAsync(leader, "Founder");
        var alt = await CreateCharacterAsync(leader, "Alt");
        var loner = await CreateCharacterAsync(leader, "Loner");
        var older = await CreateCharacterAsync(member, "Older");
        var ranked = await CreateCharacterAsync(officer, "Ranked");
        var guild = Id(await consumer.SendAsync("Guilds", "Create", new { entitled = "Orphans", founderCharacterPublicId = founder, orientation = "pvp" }, leader));
        var empty = Id(await consumer.SendAsync("Guilds", "Create", new { entitled = "Emptied", founderCharacterPublicId = loner, orientation = "pvp" }, leader));
        await JoinAsync(guild, older, member, leader);
        await JoinAsync(guild, alt, leader, leader);
        await JoinAsync(guild, ranked, officer, leader);
        await consumer.SendAsync("Guilds", "SetRank", new { guildPublicId = guild, characterPublicId = alt, rank = "officer" }, leader);
        await consumer.SendAsync("Guilds", "SetRank", new { guildPublicId = guild, characterPublicId = ranked, rank = "officer" }, leader);
        var kept = Id(await consumer.SendAsync("GamePosts", "Create", new { guildPublicId = guild, body = "<p>kept</p>", visibility = "public" }, member));
        await consumer.SendAsync("GamePosts", "Moderate", new { publicId = kept, approve = true }, leader);
        await consumer.SendAsync("GamePosts", "Create", new { guildPublicId = guild, body = "<p>gone</p>", visibility = "public" }, leader);
        await consumer.SendAsync("GuildLinks", "Create", new { guildPublicId = empty, url = "https://example.test/1", label = "One" }, leader);
        await consumer.SendAsync("LfgAds", "Create", new { body = "Orphans need a healer", guildPublicId = guild }, leader);
        await consumer.SendAsync("PlayerLinks", "Create", new { url = "https://example.test/1", label = "One" }, leader);
        foreach (var resource in new[] { "PlayerPictures", "PlayerVideos", "PlayerStreams" })
            await consumer.SendAsync(resource, "Create", new { url = "https://example.test/a", caption = "é", share = true }, leader);

        await using (var scope = consumer.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<WorldOfWarcraftDbContext>();
            var player = await context.Players.SingleAsync(p => p.PublicId == leaderPlayer);
            var character = await context.Characters.SingleAsync(c => c.PublicId == founder);
            var roster = new Roster { PublicId = Guid.NewGuid(), IdGuild = (await context.Guilds.SingleAsync(g => g.PublicId == guild)).Id, IdDirection = 1 };
            context.AddRange(
                new RosterMember { PublicId = Guid.NewGuid(), IdRosterNavigation = roster, IdCharacter = character.Id, IdSpecialization = await context.Specializations.Select(s => s.Id).FirstAsync() },
                new CharacterJob { PublicId = Guid.NewGuid(), IdCharacter = character.Id, IdJob = await context.Jobs.Select(j => j.Id).FirstAsync() },
                new PlayerRank { PublicId = Guid.NewGuid(), IdPlayer = player.Id, IdRank = 1 },
                new PlayerVip { PublicId = Guid.NewGuid(), IdPlayer = player.Id, Messages = "" },
                new EventParticipant
                {
                    PublicId = Guid.NewGuid(),
                    IdCharacters = character.Id,
                    IdEventNavigation = new Event
                    {
                        PublicId = Guid.NewGuid(),
                        Entitled = "Raid",
                        Description = "",
                        Location = "",
                        Picture = "",
                        IdOrganizer = character.Id,
                        DateHourBegin = DateTime.UtcNow,
                        DateHourEnd = DateTime.UtcNow,
                    },
                });
            await context.SaveChangesAsync();
        }

        var export = (await AccountDataAsync(AccountDataBus.ExportAction, leader)).GetRawText();
        foreach (var expected in new[] { "Founder", "Alt", "Orphans", "gone", "need a healer", "example.test", "Raid" })
            Assert.Contains(expected, export, StringComparison.Ordinal);
        Assert.DoesNotContain("kept", export, StringComparison.Ordinal);
        var led = (await AccountDataAsync(AccountDataBus.LeadershipsAction, leader)).EnumerateArray()
            .ToDictionary(l => l.GetProperty("group").GetString()!, l => l.TryGetProperty("successor", out var next) ? next.GetString() : null);
        Assert.Equal("Ranked", led["Orphans"]);
        Assert.Null(led["Emptied"]);

        var refreshed = await CallsToAsync("Conversations.ENSURE_GUILD");
        await consumer.PublishUserDeletedAsync(leader, PlatformStub.UserOf(leader));

        var sheet = await WaitForAsync(
            () => consumer.SendAsync("Guilds", "Get", publicId: guild), s => s.GetProperty("memberCount").GetInt32() == 2);
        Assert.DoesNotContain("Founder", sheet.GetRawText(), StringComparison.Ordinal);
        Assert.Equal("leader", (await consumer.SendAsync("Guilds", "Get", null, officer, guild)).GetProperty("viewerRank").GetString());
        Assert.Equal([kept], Ids((await WallAsync(guild)).GetProperty("items")));
        var gone = await Assert.ThrowsAsync<RpcException>(() => consumer.SendAsync("Guilds", "Get", publicId: empty));
        Assert.Equal("GUILD_NOT_FOUND", gone.Code);
        Assert.Equal(JsonValueKind.Null, (await AccountDataAsync(AccountDataBus.ExportAction, leader)).ValueKind);
        await WaitForAsync(() => CallsToAsync("Conversations.ENSURE_GUILD"), calls => calls > refreshed);
    }

    [IntegrationFact]
    public async Task A_player_cannot_take_the_account_of_another()
    {
        var (victim, attacker) = (Guid.NewGuid(), Guid.NewGuid());
        var claim = new { platformUserId = 1, platformUserPublicId = PlatformStub.UserOf(victim) };

        var stolen = await consumer.SendAsync("Players", "Load", claim, attacker);
        Assert.Equal(PlatformStub.UserOf(attacker), PlatformUser(stolen));

        // A sheet linked to the wrong account before the check existed gives it back to its owner, sheet or not.
        await LinkAsync(attacker, PlatformStub.UserOf(victim));
        Assert.Equal(PlatformStub.UserOf(victim), PlatformUser(await consumer.SendAsync("Players", "Load", claim, victim)));
        Assert.Equal(PlatformStub.UserOf(attacker), PlatformUser(await consumer.SendAsync("Players", "Load", claim, attacker)));

        await LinkAsync(victim, null);
        await LinkAsync(attacker, PlatformStub.UserOf(victim));
        Assert.Equal(PlatformStub.UserOf(victim), PlatformUser(await consumer.SendAsync("Players", "Load", claim, victim)));
    }

    [IntegrationFact]
    public async Task Reading_a_guild_changes_nothing_in_platform()
    {
        var (leader, _) = await LoadPlayerAsync();
        var founder = await CreateCharacterAsync(leader, "Reader");
        var guild = Id(await consumer.SendAsync("Guilds", "Create", new { entitled = "Readers", founderCharacterPublicId = founder, orientation = "pvp" }, leader));

        var before = await CallsToAsync("Conversations.ENSURE_GUILD");
        await consumer.SendAsync("Guilds", "Get", null, leader, guild);
        Assert.Equal(before, await CallsToAsync("Conversations.ENSURE_GUILD"));

        // The channel picture carries the leader's faction, so it follows it.
        await consumer.SendAsync("Characters", "Update", new { idAlignment = 2, idRace = Orc }, leader, founder);
        Assert.Equal(before + 1, await CallsToAsync("Conversations.ENSURE_GUILD"));
    }

    [IntegrationFact]
    public async Task A_character_with_a_guild_history_can_be_deleted()
    {
        var (leader, _) = await LoadPlayerAsync();
        var (officer, _) = await LoadPlayerAsync();
        var (recruit, recruitPlayer) = await LoadPlayerAsync();
        var founder = await CreateCharacterAsync(leader, "Founder");
        var reviewer = await CreateCharacterAsync(officer, "Reviewer");
        var joiner = await CreateCharacterAsync(recruit, "Joiner");
        var guild = Id(await consumer.SendAsync("Guilds", "Create", new { entitled = "Leavers", founderCharacterPublicId = founder, orientation = "pvp" }, leader));

        await JoinAsync(guild, reviewer, officer, leader);
        await consumer.SendAsync("Guilds", "SetRank", new { guildPublicId = guild, characterPublicId = reviewer, rank = "officer" }, leader);
        await JoinAsync(guild, joiner, recruit, officer);
        var post = Id(await consumer.SendAsync("GamePosts", "Create", new { guildPublicId = guild, body = "<p>gg</p>", visibility = "public" }, recruit));
        await consumer.SendAsync("GamePosts", "Moderate", new { publicId = post, approve = true }, officer);

        // The officer reviewed an application and a post: both outlive the character.
        var removed = await CallsToAsync("Conversations.REMOVE_GUILD_MEMBER");
        await consumer.SendAsync("Characters", "Delete", null, officer, reviewer);
        Assert.Equal(removed + 1, await CallsToAsync("Conversations.REMOVE_GUILD_MEMBER"));
        Assert.Equal([post], Ids((await WallAsync(guild)).GetProperty("items")));

        await consumer.SendAsync("Characters", "Delete", null, recruit, joiner);
        Assert.Equal(removed + 2, await CallsToAsync("Conversations.REMOVE_GUILD_MEMBER"));
        Assert.Empty(Ids(await consumer.SendAsync("Characters", "List", new { playerPublicId = recruitPlayer })));
        Assert.Equal(1, (await consumer.SendAsync("Guilds", "Get", publicId: guild)).GetProperty("memberCount").GetInt32());
    }

    [IntegrationFact]
    public async Task A_player_with_another_character_in_the_guild_keeps_the_channel()
    {
        var (leader, _) = await LoadPlayerAsync();
        var (recruit, _) = await LoadPlayerAsync();
        var founder = await CreateCharacterAsync(leader, "Founder");
        var main = await CreateCharacterAsync(recruit, "Main");
        var alt = await CreateCharacterAsync(recruit, "Alt");
        var guild = Id(await consumer.SendAsync("Guilds", "Create", new { entitled = "Alts", founderCharacterPublicId = founder, orientation = "pvp" }, leader));
        await JoinAsync(guild, main, recruit, leader);
        await JoinAsync(guild, alt, recruit, leader);

        var removed = await CallsToAsync("Conversations.REMOVE_GUILD_MEMBER");
        await consumer.SendAsync("Characters", "Delete", null, recruit, alt);
        Assert.Equal(removed, await CallsToAsync("Conversations.REMOVE_GUILD_MEMBER"));
        await consumer.SendAsync("Guilds", "Kick", new { guildPublicId = guild, characterPublicId = main }, leader);
        Assert.Equal(removed + 1, await CallsToAsync("Conversations.REMOVE_GUILD_MEMBER"));
    }

    [IntegrationFact]
    public async Task The_database_refuses_a_character_in_two_guilds()
    {
        var (first, _) = await LoadPlayerAsync();
        var (second, _) = await LoadPlayerAsync();
        var founder = await CreateCharacterAsync(first, "Loyal");
        await consumer.SendAsync("Guilds", "Create", new { entitled = "One", founderCharacterPublicId = founder, orientation = "pvp" }, first);
        var other = Id(await consumer.SendAsync(
            "Guilds",
            "Create",
            new { entitled = "Two", founderCharacterPublicId = await CreateCharacterAsync(second, "Other"), orientation = "pvp" },
            second));

        await using var scope = consumer.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<WorldOfWarcraftDbContext>();
        var membership = await context.GuildMembers.AsNoTracking().FirstAsync(m => m.IdCharacterNavigation.PublicId == founder);
        context.GuildMembers.Add(new GuildMember
        {
            PublicId = Guid.NewGuid(),
            IdGuild = await context.Guilds.Where(g => g.PublicId == other).Select(g => g.Id).FirstAsync(),
            IdCharacter = membership.IdCharacter,
            IdGuildRank = membership.IdGuildRank,
            CreationDate = DateTime.UtcNow,
            ModificationDate = DateTime.UtcNow,
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    private Task<JsonElement> AccountDataAsync(string action, Guid caller) =>
        consumer.SendAsync(AccountDataBus.Resource, action, caller: caller, type: BusServiceTypeEnum.INFRA);

    /// <summary>
    /// The deletion travels as an event, handled some time after it is published.
    /// </summary>
    private static async Task<T> WaitForAsync<T>(Func<Task<T>> read, Func<T, bool> done)
    {
        for (var attempt = 0; ; attempt++)
        {
            var value = await read();
            if (done(value) || attempt == 50)
            {
                Assert.True(done(value), $"Still {value}");
                return value;
            }

            await Task.Delay(200);
        }
    }

    private async Task<(Guid Caller, Guid Player)> LoadPlayerAsync()
    {
        var caller = Guid.NewGuid();
        var sheet = await consumer.SendAsync(
            "Players",
            "Load",
            new { platformUserId = Interlocked.Increment(ref _nextUser), platformUserPublicId = Guid.NewGuid() },
            caller);
        return (caller, Id(sheet));
    }

    private async Task<Guid> CreateCharacterAsync(Guid caller, string pseudo) => Id(await consumer.SendAsync("Characters", "Create", new
    {
        pseudo,
        level = 80,
        ilvl = 600,
        achievement = 1,
        idRace = Human,
        idServer = 1,
        idDirection = 1,
        idAlignment = 1,
        idMainSpecializationClass = WarriorArms,
        idSecondarySpecializationClass = WarriorFury,
    }, caller));

    private Task<JsonElement> WallAsync(Guid guild) => consumer.SendAsync("GamePosts", "ListGuildWall", new
    {
        guildPublicId = guild,
        beforeCreationDate = DateTime.UtcNow.AddMinutes(1),
        beforePublicId = Guid.NewGuid(),
    });

    private async Task LinkAsync(Guid caller, Guid? platformUser)
    {
        await using var scope = consumer.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<WorldOfWarcraftDbContext>().Players
            .Where(p => p.IdKeycloak == caller)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.PlatformUserPublicId, platformUser));
    }

    private static Guid PlatformUser(JsonElement sheet) => sheet.GetProperty("platformUserPublicId").GetGuid();

    private async Task<int> CallsToAsync(string action) => (await consumer.PlatformCallsAsync()).Count(c => c == action);

    private async Task JoinAsync(Guid guild, Guid character, Guid candidate, Guid reviewer)
    {
        var application = Id(await consumer.SendAsync("GuildApplications", "Create", new { guildPublicId = guild, characterPublicId = character, message = "Hi" }, candidate));
        await consumer.SendAsync("GuildApplications", "Review", new { publicId = application, accept = true }, reviewer);
    }

    private static Guid Id(JsonElement item) => item.GetProperty("publicId").GetGuid();

    private static Guid[] Ids(JsonElement items) => [.. items.EnumerateArray().Select(Id)];
}
