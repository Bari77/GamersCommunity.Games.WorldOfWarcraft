using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Modules;

/// <param name="Transferred">Guilds with a new leader.</param>
/// <param name="Disbanded">Guilds nobody was left in.</param>
public sealed record PlayerGuildsRemoval(IReadOnlyList<Guild> Transferred, IReadOnlyList<Guid> Disbanded);
