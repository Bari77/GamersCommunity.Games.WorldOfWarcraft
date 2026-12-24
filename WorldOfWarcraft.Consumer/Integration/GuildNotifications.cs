using GamersCommunity.Core.Notifications;
using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Consumer.Models;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Integration;

/// <summary>
/// Guild events sent to the platform notification center. Kinds are declared in <c>game.json</c>.
/// </summary>
public sealed class GuildNotifications(WorldOfWarcraftDbContext context, IGameNotifier notifier) : IGuildNotifications
{
    public const string ApplicationReceived = "guild_application";
    public const string ApplicationReviewed = "guild_application_reviewed";
    public const string LeadershipReceived = "guild_leadership";

    public async Task OnApplicationCreatedAsync(GuildApplicationDto application, int guildId, CancellationToken ct)
    {
        // Every officer or leader who can review it, except the applicant (an officer may apply with an alt).
        var reviewers = await context.GuildMembers.AsNoTracking()
            .Where(m => m.IdGuild == guildId
                        && (m.IdGuildRankNavigation.Entitled == GuildRankCodes.Leader
                            || m.IdGuildRankNavigation.Entitled == GuildRankCodes.Officer)
                        && m.IdCharacterNavigation.IdPlayerNavigation.PlatformUserPublicId != null
                        && m.IdCharacterNavigation.IdPlayerNavigation.PlatformUserPublicId != application.PlatformUserPublicId)
            .Select(m => m.IdCharacterNavigation.IdPlayerNavigation.PlatformUserPublicId!.Value)
            .Distinct()
            .ToListAsync(ct);

        await notifier.NotifyAsync(
            new GameNotification
            {
                Kind = ApplicationReceived,
                Recipients = reviewers,
                Title = new Dictionary<string, string>
                {
                    ["en"] = $"New application to {application.GuildName}",
                    ["fr"] = $"Nouvelle candidature pour {application.GuildName}",
                },
                Body = new Dictionary<string, string>
                {
                    ["en"] = $"{application.CharacterPseudo} wants to join the guild.",
                    ["fr"] = $"{application.CharacterPseudo} souhaite rejoindre la guilde.",
                },
                Path = $"/guilds/{application.GuildPublicId}",
            },
            ct);
    }

    public Task OnApplicationReviewedAsync(GuildApplicationDto application, bool accepted, CancellationToken ct) =>
        notifier.NotifyAsync(
            new GameNotification
            {
                Kind = ApplicationReviewed,
                Recipients = [application.PlatformUserPublicId],
                Title = accepted
                    ? new Dictionary<string, string>
                    {
                        ["en"] = $"Welcome to {application.GuildName}",
                        ["fr"] = $"Bienvenue dans {application.GuildName}",
                    }
                    : new Dictionary<string, string>
                    {
                        ["en"] = $"Application to {application.GuildName} declined",
                        ["fr"] = $"Candidature pour {application.GuildName} refusée",
                    },
                Body = accepted
                    ? new Dictionary<string, string>
                    {
                        ["en"] = $"{application.CharacterPseudo} joined the guild.",
                        ["fr"] = $"{application.CharacterPseudo} a rejoint la guilde.",
                    }
                    : new Dictionary<string, string>
                    {
                        ["en"] = $"The officers did not accept {application.CharacterPseudo}.",
                        ["fr"] = $"Les officiers n'ont pas accepté {application.CharacterPseudo}.",
                    },
                Path = $"/guilds/{application.GuildPublicId}",
            },
            ct);

    public async Task OnLeadershipReceivedAsync(Guild guild, CancellationToken ct)
    {
        var leader = await context.Characters.AsNoTracking()
            .Where(c => c.Id == guild.IdLeader)
            .Select(c => new { c.Pseudo, c.IdPlayerNavigation.PlatformUserPublicId })
            .FirstOrDefaultAsync(ct);
        if (leader?.PlatformUserPublicId is not { } recipient)
            return;

        await notifier.NotifyAsync(
            new GameNotification
            {
                Kind = LeadershipReceived,
                Recipients = [recipient],
                Title = new Dictionary<string, string>
                {
                    ["en"] = $"You now lead {guild.Entitled}",
                    ["fr"] = $"Vous dirigez maintenant {guild.Entitled}",
                },
                Body = new Dictionary<string, string>
                {
                    ["en"] = $"The former leader deleted their account. {leader.Pseudo} takes over.",
                    ["fr"] = $"L'ancien chef a supprimé son compte. {leader.Pseudo} prend la relève.",
                },
                Path = $"/guilds/{guild.PublicId}",
            },
            ct);
    }
}
