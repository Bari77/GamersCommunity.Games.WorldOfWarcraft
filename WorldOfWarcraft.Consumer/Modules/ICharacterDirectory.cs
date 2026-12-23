using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Modules;

/// <summary>
/// What the player module tells the others about characters.
/// </summary>
public interface ICharacterDirectory
{
    /// <summary>
    /// The character, read-only, once checked that it belongs to the player.
    /// </summary>
    Task<Character> RequireOwnedAsync(Guid characterPublicId, int playerId, CancellationToken ct);

    /// <summary>
    /// Id of the player who owns the character.
    /// </summary>
    Task<int> OwnerOfAsync(int characterId, CancellationToken ct);
}
