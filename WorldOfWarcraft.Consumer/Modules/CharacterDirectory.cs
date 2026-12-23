using GamersCommunity.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Modules;

public sealed class CharacterDirectory(WorldOfWarcraftDbContext context) : ICharacterDirectory
{
    public async Task<Character> RequireOwnedAsync(Guid characterPublicId, int playerId, CancellationToken ct)
    {
        var character = await context.Characters.AsNoTracking()
            .FirstOrDefaultAsync(c => c.PublicId == characterPublicId, ct)
            ?? throw new NotFoundException("CHARACTER_NOT_FOUND", "Character not found");

        if (character.IdPlayer != playerId)
            throw new ForbiddenException("FORBIDDEN", "Cannot act with another player's character");

        return character;
    }

    public Task<int> OwnerOfAsync(int characterId, CancellationToken ct) =>
        context.Characters.AsNoTracking()
            .Where(c => c.Id == characterId)
            .Select(c => c.IdPlayer)
            .FirstAsync(ct);
}
