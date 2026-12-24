namespace WorldOfWarcraft.Consumer.Modules;

/// <summary>
/// What the ads module does when a player deletes their account.
/// </summary>
public interface IPlayerAds
{
    /// <summary>
    /// Removes the player's ads in the caller's unit of work: nothing is saved here.
    /// </summary>
    Task StageRemovalAsync(int playerId, CancellationToken ct);
}
