using WorldOfWarcraft.Consumer.Models;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Integration;

/// <summary>
/// Tells the players concerned about guild applications, through the platform notification center. Never throws.
/// </summary>
public interface IGuildNotifications
{
    /// <summary>
    /// Tells the guild's officers and leader that someone applied.
    /// </summary>
    Task OnApplicationCreatedAsync(GuildApplicationDto application, int guildId, CancellationToken ct);

    /// <summary>
    /// Tells the applicant how their application was answered.
    /// </summary>
    Task OnApplicationReviewedAsync(GuildApplicationDto application, bool accepted, CancellationToken ct);

    /// <summary>
    /// Tells the new leader that the guild is theirs, after the former one deleted their account.
    /// </summary>
    Task OnLeadershipReceivedAsync(Guild guild, CancellationToken ct);
}
