using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Integration;

public interface IGuildWhispers
{
    Task OnCreatedAsync(Guild guild, int founderCharacterId, CancellationToken ct);

    Task OnUpdatedAsync(Guild guild, CancellationToken ct);

    Task OnMemberJoinedAsync(Guild guild, int characterId, CancellationToken ct);

    /// <summary>
    /// To call once the membership is gone: the player keeps the channel while another of their characters is a member.
    /// </summary>
    Task OnMemberLeftAsync(int guildId, Guid guildPublicId, int playerId, CancellationToken ct);

    Task OnDisbandedAsync(Guid guildPublicId, CancellationToken ct);
}
