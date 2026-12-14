using GamersCommunity.Core.Stats;
using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Services.Infra;

/// <summary>
/// Figures of World of Warcraft for the Platform's administration dashboard (Core <c>docs/GAME_STATS.md</c>).
/// </summary>
public sealed class GameStatsProvider(WorldOfWarcraftDbContext context) : IGameStatsProvider
{
    private static readonly TimeSpan Window = TimeSpan.FromDays(30);

    public async Task<IReadOnlyList<GameStat>> CollectAsync(DateTime now, CancellationToken ct = default)
    {
        var since = now - Window;

        var players = context.Players.AsNoTracking();
        var characters = context.Characters.AsNoTracking();
        var guilds = context.Guilds.AsNoTracking();
        var ads = context.LfgAds.AsNoTracking();
        var applications = context.GuildApplications.AsNoTracking();

        // A guild is active when something happened in it over the window: a change of its page, a new member,
        // an application, an ad or a wall post.
        var activeGuilds = await guilds.CountAsync(
            g => g.ModificationDate >= since
                 || g.GuildMembers.Any(m => m.CreationDate >= since)
                 || g.GuildApplications.Any(a => a.CreationDate >= since)
                 || g.LfgAds.Any(a => a.CreationDate >= since)
                 || g.GamePosts.Any(p => p.CreationDate >= since),
            ct);

        // A recruitment ad is answered when its guild received an application while the ad was up.
        var recruitAds = ads.Where(a => a.Kind == LfgAdKinds.Recruitment && a.IdGuild != null && a.CreationDate >= since);
        var recruitAdCount = await recruitAds.CountAsync(ct);
        var answeredRecruitAds = await recruitAds.CountAsync(
            a => applications.Any(app => app.IdGuild == a.IdGuild
                                         && app.CreationDate >= a.CreationDate
                                         && app.CreationDate <= a.ExpiresAt),
            ct);

        var accepted = applications.Where(a => a.IdStatusNavigation.Entitled == GuildApplicationStatusCodes.Accepted);

        return
        [
            Count("players", "Profiles", "Fiches", await players.CountAsync(ct), await players.CountAsync(p => p.CreationDate >= since, ct)),
            Count("characters", "Characters", "Personnages", await characters.CountAsync(ct), await characters.CountAsync(c => c.CreationDate >= since, ct)),
            Count("guilds", "Guilds", "Guildes", await guilds.CountAsync(ct), await guilds.CountAsync(g => g.CreationDate >= since, ct)),
            Count("guilds.active", "Active guilds (30 days)", "Guildes actives (30 jours)", activeGuilds),
            Count("lfg.active", "Ads online", "Annonces en ligne", await ads.CountAsync(a => a.IsActive && a.ExpiresAt > now, ct), await ads.CountAsync(a => a.CreationDate >= since, ct)),
            Percent("recruit.answered", "Recruitment ads with an application (30 days)", "Annonces de recrutement ayant reçu une candidature (30 jours)", answeredRecruitAds, recruitAdCount),
            Count("applications.accepted", "Accepted applications", "Candidatures acceptées", await accepted.CountAsync(ct), await accepted.CountAsync(a => a.ReviewedAt >= since, ct)),
        ];
    }

    private static GameStat Count(string key, string en, string fr, int value, int? last30Days = null) => new()
    {
        Key = key,
        Label = new Dictionary<string, string> { ["en"] = en, ["fr"] = fr },
        Value = value,
        Last30Days = last30Days,
    };

    private static GameStat Percent(string key, string en, string fr, int part, int total) => new()
    {
        Key = key,
        Label = new Dictionary<string, string> { ["en"] = en, ["fr"] = fr },
        Value = total == 0 ? 0 : Math.Round(100.0 * part / total, 1),
        Unit = GameStatUnit.Percent,
    };
}
