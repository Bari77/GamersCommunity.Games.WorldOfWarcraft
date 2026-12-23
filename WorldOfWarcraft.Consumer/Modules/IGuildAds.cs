namespace WorldOfWarcraft.Consumer.Modules;

/// <summary>
/// What the ads module does when a guild goes away.
/// </summary>
public interface IGuildAds
{
    /// <summary>
    /// Removes the guild's recruitment ads in the caller's unit of work: nothing is saved here.
    /// </summary>
    Task StageRemovalAsync(int guildId, CancellationToken ct);
}
