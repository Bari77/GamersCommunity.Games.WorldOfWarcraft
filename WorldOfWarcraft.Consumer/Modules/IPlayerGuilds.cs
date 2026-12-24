using GamersCommunity.Core.AccountData;

namespace WorldOfWarcraft.Consumer.Modules;

/// <summary>
/// What the guild module does when a player deletes their account.
/// </summary>
public interface IPlayerGuilds
{
    /// <summary>
    /// Guilds the player leads, with the leader <see cref="StageRemovalAsync"/> would give them now.
    /// </summary>
    Task<IReadOnlyList<AccountLeadership>> ListLeadershipsAsync(int playerId, CancellationToken ct);

    /// <summary>
    /// Takes the player and their characters out of the guild data, in the caller's unit of work: nothing is saved
    /// here. A guild they lead goes to its highest-ranked member, the oldest one on a tie. It is disbanded when only
    /// their own characters are left.
    /// </summary>
    Task<PlayerGuildsRemoval> StageRemovalAsync(int playerId, CancellationToken ct);

    /// <summary>
    /// To call once the removal is saved: updates the Whispers channels and tells the new leaders.
    /// </summary>
    Task OnRemovedAsync(PlayerGuildsRemoval removal, CancellationToken ct);
}
