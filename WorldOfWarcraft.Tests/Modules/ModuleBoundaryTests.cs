using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Database.Context;

namespace WorldOfWarcraft.Tests.Modules;

/// <summary>
/// Modules read each other's tables but never write them (<c>docs/MODULES.md</c>).
/// </summary>
public sealed partial class ModuleBoundaryTests
{
    private const string Player = "Player";
    private const string Guild = "Guild";
    private const string Ads = "Ads";
    private const string Home = "Home";

    private static readonly Dictionary<string, string> TableOwners = new()
    {
        ["Players"] = Player,
        ["PlayerRanks"] = Player,
        ["PlayerVips"] = Player,
        ["PlayerLinks"] = Player,
        ["PlayerPictures"] = Player,
        ["PlayerStreams"] = Player,
        ["PlayerVideos"] = Player,
        ["PlatformUserSnapshots"] = Player,
        ["Characters"] = Player,
        ["CharacterJobs"] = Player,
        ["Guilds"] = Guild,
        ["GuildMembers"] = Guild,
        ["GuildRanks"] = Guild,
        ["GuildVips"] = Guild,
        ["GuildLinks"] = Guild,
        ["GuildApplications"] = Guild,
        ["GuildApplicationStatuses"] = Guild,
        ["GuildOrientations"] = Guild,
        ["GamePosts"] = Guild,
        ["GamePostStatuses"] = Guild,
        ["Rosters"] = Guild,
        ["RosterMembers"] = Guild,
        ["LfgAds"] = Ads,
    };

    /// <summary>
    /// Tables no module owns yet: reference data, and events, which no service uses.
    /// </summary>
    private static readonly HashSet<string> SharedTables =
    [
        "Alignments", "Classes", "Directions", "Events", "EventParticipants", "EventParticipantStatuses", "Jobs", "Races",
        "RaceClasses", "Servers", "Specializations", "SpecializationClasses",
    ];

    private static readonly Dictionary<string, string> FileModules = new()
    {
        ["Services/Data/PlayersService.cs"] = Player,
        ["Services/Data/PlayerLinksService.cs"] = Player,
        ["Services/Data/PlayerMediaService.cs"] = Player,
        ["Services/Data/PlayerPicturesService.cs"] = Player,
        ["Services/Data/PlayerStreamsService.cs"] = Player,
        ["Services/Data/PlayerVideosService.cs"] = Player,
        ["Services/Data/CharactersService.cs"] = Player,
        ["Security/PlayerAccounts.cs"] = Player,
        ["Security/CallerAuth.cs"] = Player,
        ["Integration/PlatformEventsSubscriber.cs"] = Player,
        ["Modules/CharacterDirectory.cs"] = Player,
        ["Services/Data/GuildsService.cs"] = Guild,
        ["Services/Data/GuildApplicationsService.cs"] = Guild,
        ["Services/Data/GuildLinksService.cs"] = Guild,
        ["Services/Data/GamePostsService.cs"] = Guild,
        ["Security/GuildAuth.cs"] = Guild,
        ["Integration/GuildWhispers.cs"] = Guild,
        ["Integration/GuildNotifications.cs"] = Guild,
        ["Modules/CharacterGuilds.cs"] = Guild,
        ["Services/Data/LfgAdsService.cs"] = Ads,
        ["Modules/GuildAds.cs"] = Ads,
        ["Services/Data/HomeFeedService.cs"] = Home,
        ["Services/Infra/GameStatsProvider.cs"] = Home,
    };

    [Fact]
    public void Every_table_has_an_owner()
    {
        var tables = typeof(WorldOfWarcraftDbContext).GetProperties()
            .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
            .Select(p => p.Name);

        Assert.Equal(TableOwners.Keys.Concat(SharedTables).Order(), tables.Order());
    }

    [Fact]
    public void A_module_only_reads_the_tables_of_the_others()
    {
        var consumer = Path.Combine(RepositoryRoot(), "WorldOfWarcraft.Consumer");
        var problems = new List<string>();

        foreach (var path in Directory.EnumerateFiles(consumer, "*.cs", SearchOption.AllDirectories))
        {
            var file = Path.GetRelativePath(consumer, path).Replace('\\', '/');
            if (file.StartsWith("obj/", StringComparison.Ordinal) || file.StartsWith("bin/", StringComparison.Ordinal))
                continue;

            foreach (Match access in TableAccess().Matches(File.ReadAllText(path)))
            {
                var table = access.Groups["table"].Value;
                if (!TableOwners.TryGetValue(table, out var owner))
                    continue;

                if (!FileModules.TryGetValue(file, out var module))
                    problems.Add($"{file} uses {table} but has no module.");
                else if (module != owner && !access.Groups["read"].Success)
                    problems.Add($"{file} ({module}) may only read {table} ({owner}): use AsNoTracking or the interface of its module.");
            }
        }

        Assert.Empty(problems);
    }

    // PlatformUserSnapshots is read inside projections, which never track.
    [GeneratedRegex(@"\b_?[cC]ontext\s*\.(?<table>[A-Z]\w+)\b(?<read>\s*\.(AsNoTracking|AnyAsync|Any|CountAsync)\(|(?<=PlatformUserSnapshots)\s*\.Where\()?")]
    private static partial Regex TableAccess();

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && directory.GetFiles("*.sln").Length == 0)
            directory = directory.Parent;

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
