namespace WorldOfWarcraft.Consumer.Modules;

/// <summary>
/// What the guild module does when a character changes or goes away.
/// </summary>
public interface ICharacterGuilds
{
    /// <summary>
    /// Takes the character out of the guild data, in the caller's unit of work: nothing is saved here. Refused for a
    /// guild leader.
    /// </summary>
    /// <returns>The guilds it was a member of, for <see cref="OnRemovedAsync"/>.</returns>
    Task<IReadOnlyList<LeftGuild>> StageRemovalAsync(int characterId, CancellationToken ct);

    /// <summary>
    /// To call once the removal is saved: the player leaves the guilds' Whispers channels.
    /// </summary>
    Task OnRemovedAsync(IReadOnlyList<LeftGuild> guilds, int playerId, CancellationToken ct);

    /// <summary>
    /// To call once the new faction is saved: the guild channel shows the faction of its leader.
    /// </summary>
    Task OnFactionChangedAsync(int characterId, CancellationToken ct);
}
