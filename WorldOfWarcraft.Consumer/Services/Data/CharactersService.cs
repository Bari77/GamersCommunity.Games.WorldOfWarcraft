using System.Linq.Expressions;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Html;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorldOfWarcraft.Consumer.Configuration;
using WorldOfWarcraft.Consumer.Integration;
using WorldOfWarcraft.Consumer.Models;
using WorldOfWarcraft.Consumer.Security;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Services.Data;

public class CharactersService(
    WorldOfWarcraftDbContext context,
    IOptions<AppSettings> settings,
    IGuildWhispers whispers)
    : GenericDataService<WorldOfWarcraftDbContext, Character>(context, "Characters")
{
    private const int MaxCharactersPerPlayer = 50;
    private const int MaxSearchTake = 50;

    private int MaxLevel => settings.Value.MaxCharacterLevel;
    private int MaxIlvl => settings.Value.MaxItemLevel;

    private static readonly Expression<Func<Character, CharacterDto>> Projection = c => new CharacterDto
    {
        PublicId = c.PublicId,
        PlayerPublicId = c.IdPlayerNavigation.PublicId,
        Pseudo = c.Pseudo,
        Level = c.Level,
        Ilvl = c.Ilvl,
        Achievement = c.Achievement,
        Sentence = c.Sentence,
        Main = c.Main,
        CreationDate = c.CreationDate,
        IdRace = c.IdRace,
        RaceName = c.IdRaceNavigation.Entitled,
        IdServer = c.IdServer,
        ServerName = c.IdServerNavigation.Entitled,
        IdDirection = c.IdDirection,
        DirectionName = c.IdDirectionNavigation.Entitled,
        IdAlignment = c.IdAlignment,
        AlignmentName = c.IdAlignmentNavigation == null ? null : c.IdAlignmentNavigation.Entitled,
        IdClass = c.IdMainSpecializationClassNavigation == null ? null : c.IdMainSpecializationClassNavigation.IdClass,
        ClassName = c.IdMainSpecializationClassNavigation == null ? null : c.IdMainSpecializationClassNavigation.IdClassNavigation.Entitled,
        IdMainSpecializationClass = c.IdMainSpecializationClass,
        MainSpecializationName = c.IdMainSpecializationClassNavigation == null ? null : c.IdMainSpecializationClassNavigation.IdSpecializationNavigation.Entitled,
        IdSecondarySpecializationClass = c.IdSecondarySpecializationClass,
        SecondarySpecializationName = c.IdSecondarySpecializationClassNavigation == null ? null : c.IdSecondarySpecializationClassNavigation.IdSpecializationNavigation.Entitled,
        GuildPublicId = c.GuildMembers.Select(m => (Guid?)m.IdGuildNavigation.PublicId).FirstOrDefault(),
        GuildName = c.GuildMembers.Select(m => m.IdGuildNavigation.Entitled).FirstOrDefault(),
        GuildDiscriminator = c.GuildMembers.Select(m => m.IdGuildNavigation.Discriminator).FirstOrDefault(),
        GuildRank = c.GuildMembers.Select(m => m.IdGuildRankNavigation.Entitled).FirstOrDefault(),
        GuildCrest = c.GuildMembers
            .Select(m => new GuildCrestDto
            {
                Emblem = m.IdGuildNavigation.CrestEmblem,
                EmblemColor = m.IdGuildNavigation.CrestEmblemColor,
                Border = m.IdGuildNavigation.CrestBorder,
                BorderColor = m.IdGuildNavigation.CrestBorderColor,
                BackgroundColor = m.IdGuildNavigation.CrestBackgroundColor,
                Faction = m.IdGuildNavigation.IdLeaderNavigation.IdAlignmentNavigation != null
                    ? m.IdGuildNavigation.IdLeaderNavigation.IdAlignmentNavigation.Entitled
                    : null,
            })
            .FirstOrDefault(),
    };

    private static readonly Expression<Func<Character, CharacterSummaryDto>> SummaryProjection = c => new CharacterSummaryDto
    {
        PublicId = c.PublicId,
        Pseudo = c.Pseudo,
        Level = c.Level,
        Ilvl = c.Ilvl,
        Main = c.Main,
        CreationDate = c.CreationDate,
        PlayerPublicId = c.IdPlayerNavigation.PublicId,
        ServerName = c.IdServerNavigation.Entitled,
        RaceName = c.IdRaceNavigation.Entitled,
        ClassName = c.IdMainSpecializationClassNavigation == null
            ? null
            : c.IdMainSpecializationClassNavigation.IdClassNavigation.Entitled,
        MainSpecializationName = c.IdMainSpecializationClassNavigation == null
            ? null
            : c.IdMainSpecializationClassNavigation.IdSpecializationNavigation.Entitled,
        GuildPublicId = c.GuildMembers.Select(m => (Guid?)m.IdGuildNavigation.PublicId).FirstOrDefault(),
        GuildName = c.GuildMembers.Select(m => m.IdGuildNavigation.Entitled).FirstOrDefault(),
        GuildDiscriminator = c.GuildMembers.Select(m => m.IdGuildNavigation.Discriminator).FirstOrDefault(),
    };

    public override async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        switch (message.Action?.ToUpperInvariant())
        {
            case "LIST":
                return JsonSafe.Serialize(await ListAsync(message, ct));

            case "SEARCH":
                return JsonSafe.Serialize(await SearchAsync(message, ct));

            case "GET":
                return JsonSafe.Serialize(await GetAsync(message, ct));

            case "OPTIONS":
                return JsonSafe.Serialize(await OptionsAsync(ct));

            case "CREATE":
                return JsonSafe.Serialize(await CreateAsync(message, ct));

            case "UPDATE":
                return JsonSafe.Serialize(await UpdateAsync(message, ct));

            case "DELETE":
                return JsonSafe.Serialize(await DeleteAsync(message, ct));
        }

        return await base.HandleAsync(message, ct);
    }

    private async Task<List<CharacterDto>> ListAsync(BusMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var request = ConsumerParamParser.ToObject<CharacterListRequest>(message.Data);
        if (request.PlayerPublicId == Guid.Empty)
            throw new BadRequestException("INVALID_PLAYER", "Player public id is required");

        return await Context.Characters.AsNoTracking()
            .Where(c => c.IdPlayerNavigation.PublicId == request.PlayerPublicId)
            .OrderByDescending(c => c.Main)
            .ThenByDescending(c => c.Level)
            .ThenBy(c => c.Pseudo)
            .Select(Projection)
            .ToListAsync(ct);
    }

    private async Task<CharacterSearchResultDto> SearchAsync(BusMessage message, CancellationToken ct)
    {
        var request = string.IsNullOrWhiteSpace(message.Data)
            ? new CharacterSearchRequest()
            : ConsumerParamParser.ToObject<CharacterSearchRequest>(message.Data);

        var take = request.Take is > 0 and <= MaxSearchTake ? request.Take : 20;
        var query = Context.Characters.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var name = request.Query.Trim();
            query = query.Where(c => c.Pseudo.Contains(name));
        }

        if (request.IdServer is { } idServer)
            query = query.Where(c => c.IdServer == idServer);

        if (request.IdAlignment is { } idAlignment)
            query = query.Where(c => c.IdAlignment == idAlignment);

        if (request.IdDirection is { } idDirection)
            query = query.Where(c => c.IdDirection == idDirection);

        if (request.IdClass is { } idClass)
        {
            query = query.Where(c =>
                c.IdMainSpecializationClassNavigation != null
                && c.IdMainSpecializationClassNavigation.IdClass == idClass);
        }

        if (request.MinLevel is { } minLevel)
            query = query.Where(c => c.Level >= minLevel);

        if (request.IdRace is { } idRace)
            query = query.Where(c => c.IdRace == idRace);

        if (request.IdSpecializationClass is { } idSpecializationClass)
            query = query.Where(c => c.IdMainSpecializationClass == idSpecializationClass);

        if (request.MinIlvl is { } minIlvl)
            query = query.Where(c => c.Ilvl >= minIlvl);

        if (request.MainOnly is true)
            query = query.Where(c => c.Main);

        if (request.InGuild is true)
            query = query.Where(c => c.GuildMembers.Any());
        else if (request.InGuild is false)
            query = query.Where(c => !c.GuildMembers.Any());

        if (request.BeforePublicId is { } beforePublicId && request.BeforeCreationDate is { } beforeDate)
        {
            query = query.Where(c =>
                c.CreationDate < beforeDate
                || (c.CreationDate == beforeDate && c.PublicId.CompareTo(beforePublicId) < 0));
        }

        // One extra row tells the client whether another page exists, without a second count query.
        var rows = await query
            .OrderByDescending(c => c.CreationDate)
            .ThenByDescending(c => c.PublicId)
            .Take(take + 1)
            .Select(SummaryProjection)
            .ToListAsync(ct);

        var hasMore = rows.Count > take;
        if (hasMore)
            rows.RemoveAt(rows.Count - 1);

        return new CharacterSearchResultDto { Items = rows, HasMore = hasMore };
    }

    private async Task<CharacterDto> GetAsync(BusMessage message, CancellationToken ct)
    {
        if (message.PublicId is not Guid publicId)
            throw new BadRequestException("ID_MANDATORY", "Id mandatory");

        return await Context.Characters.AsNoTracking()
                   .Where(c => c.PublicId == publicId)
                   .Select(Projection)
                   .FirstOrDefaultAsync(ct)
               ?? throw new NotFoundException("NOT_FOUND", "Cannot find ressource");
    }

    private async Task<CharacterOptionsDto> OptionsAsync(CancellationToken ct)
    {
        return new CharacterOptionsDto
        {
            Races = await Context.Races.AsNoTracking()
                .OrderBy(r => r.Entitled)
                .Select(r => new ReferenceItemDto { Id = r.Id, Entitled = r.Entitled })
                .ToListAsync(ct),
            Servers = await Context.Servers.AsNoTracking()
                .OrderBy(s => s.Entitled)
                .Select(s => new ReferenceItemDto { Id = s.Id, Entitled = s.Entitled })
                .ToListAsync(ct),
            Directions = await Context.Directions.AsNoTracking()
                .OrderBy(d => d.Id)
                .Select(d => new ReferenceItemDto { Id = d.Id, Entitled = d.Entitled })
                .ToListAsync(ct),
            Alignments = await Context.Alignments.AsNoTracking()
                .OrderBy(a => a.Id)
                .Select(a => new ReferenceItemDto { Id = a.Id, Entitled = a.Entitled })
                .ToListAsync(ct),
            Classes = await Context.Classes.AsNoTracking()
                .OrderBy(c => c.Entitled)
                .Select(c => new ReferenceItemDto { Id = c.Id, Entitled = c.Entitled })
                .ToListAsync(ct),
            SpecializationClasses = await Context.SpecializationClasses.AsNoTracking()
                .OrderBy(sc => sc.IdClass)
                .ThenBy(sc => sc.Entitled)
                .Select(sc => new SpecializationClassOptionDto
                {
                    Id = sc.Id,
                    Entitled = sc.Entitled,
                    IdClass = sc.IdClass,
                    SpecializationEntitled = sc.IdSpecializationNavigation.Entitled,
                })
                .ToListAsync(ct),
            RaceClasses = await Context.RaceClasses.AsNoTracking()
                .OrderBy(rc => rc.IdRace)
                .ThenBy(rc => rc.IdClass)
                .Select(rc => new RaceClassOptionDto { IdRace = rc.IdRace, IdClass = rc.IdClass })
                .ToListAsync(ct),
            MaxLevel = MaxLevel,
            MaxIlvl = MaxIlvl,
        };
    }

    private async Task<CharacterDto> CreateAsync(BusMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var request = ConsumerParamParser.ToObject<CharacterCreateRequest>(message.Data);
        var caller = await CallerAuth.RequirePlayerAsync(Context, message, ct);

        var owned = await Context.Characters.CountAsync(c => c.IdPlayer == caller.Id, ct);
        if (owned >= MaxCharactersPerPlayer)
            throw new BadRequestException("TOO_MANY_CHARACTERS", $"A player cannot own more than {MaxCharactersPerPlayer} characters");

        var character = new Character
        {
            PublicId = Guid.NewGuid(),
            IdPlayer = caller.Id,
            Pseudo = request.Pseudo?.Trim() ?? "",
            Level = request.Level,
            Ilvl = request.Ilvl,
            Achievement = request.Achievement,
            Sentence = Normalize(request.Sentence),
            Main = request.Main || owned == 0,
            IdRace = request.IdRace,
            IdServer = request.IdServer,
            IdDirection = request.IdDirection,
            IdAlignment = request.IdAlignment,
            IdMainSpecializationClass = request.IdMainSpecializationClass,
            IdSecondarySpecializationClass = request.IdSecondarySpecializationClass,
            CreationDate = DateTime.UtcNow,
            ModificationDate = DateTime.UtcNow,
        };

        await ValidateAsync(character, ct);

        if (character.Main)
            await ClearMainAsync(caller.Id, currentCharacterId: null, ct);

        await Context.Characters.AddAsync(character, ct);
        await Context.SaveChangesAsync(ct);

        return await ToDtoAsync(character.Id, ct);
    }

    private async Task<CharacterDto> UpdateAsync(BusMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var request = ConsumerParamParser.ToObject<CharacterUpdateRequest>(message.Data);
        var sent = RequestPayload.SentFields(message.Data);
        var character = await RequireOwnedCharacterAsync(message, ct);
        var formerAlignment = character.IdAlignment;

        if (request.Pseudo is not null)
            character.Pseudo = request.Pseudo.Trim();
        if (request.Level is int level)
            character.Level = level;
        if (request.Ilvl is int ilvl)
            character.Ilvl = ilvl;
        if (request.Achievement is int achievement)
            character.Achievement = achievement;
        if (request.IdRace is int idRace)
            character.IdRace = idRace;
        if (request.IdServer is int idServer)
            character.IdServer = idServer;
        if (request.IdDirection is int idDirection)
            character.IdDirection = idDirection;

        // Optional columns the owner may want emptied: only their presence in the payload
        // tells "erase this" apart from "the client did not send it".
        if (sent.Contains(nameof(CharacterUpdateRequest.Sentence)))
            character.Sentence = Normalize(request.Sentence);
        if (sent.Contains(nameof(CharacterUpdateRequest.IdAlignment)))
            character.IdAlignment = request.IdAlignment;
        if (sent.Contains(nameof(CharacterUpdateRequest.IdMainSpecializationClass)))
            character.IdMainSpecializationClass = request.IdMainSpecializationClass;
        if (sent.Contains(nameof(CharacterUpdateRequest.IdSecondarySpecializationClass)))
            character.IdSecondarySpecializationClass = request.IdSecondarySpecializationClass;

        await ValidateAsync(character, ct);

        if (request.Main == true && !character.Main)
        {
            await ClearMainAsync(character.IdPlayer, character.Id, ct);
            character.Main = true;
        }

        character.ModificationDate = DateTime.UtcNow;
        await Context.SaveChangesAsync(ct);

        // The guild channel shows the faction of its leader.
        if (character.IdAlignment != formerAlignment)
        {
            var led = await Context.Guilds.AsNoTracking().Where(g => g.IdLeader == character.Id).ToListAsync(ct);
            foreach (var guild in led)
                await whispers.OnUpdatedAsync(guild, ct);
        }

        return await ToDtoAsync(character.Id, ct);
    }

    private async Task<CharacterDeleteResult> DeleteAsync(BusMessage message, CancellationToken ct)
    {
        var character = await RequireOwnedCharacterAsync(message, ct);

        if (await Context.Guilds.AnyAsync(g => g.IdLeader == character.Id, ct))
            throw new ForbiddenException("CHARACTER_IS_GUILD_LEADER", "Transfer guild leadership before deleting this character");

        var jobs = await Context.CharacterJobs.Where(j => j.IdCharacter == character.Id).ToListAsync(ct);
        Context.CharacterJobs.RemoveRange(jobs);

        var memberships = await Context.GuildMembers.Where(m => m.IdCharacter == character.Id).ToListAsync(ct);
        Context.GuildMembers.RemoveRange(memberships);

        var guildIds = memberships.Select(m => m.IdGuild).ToList();
        var leftGuilds = await Context.Guilds.AsNoTracking()
            .Where(g => guildIds.Contains(g.Id))
            .Select(g => new { g.Id, g.PublicId })
            .ToListAsync(ct);

        Context.GuildApplications.RemoveRange(
            await Context.GuildApplications.Where(a => a.IdCharacter == character.Id).ToListAsync(ct));

        // What the character reviewed belongs to others: only the reviewer's name goes.
        foreach (var reviewed in await Context.GuildApplications.Where(a => a.IdReviewer == character.Id).ToListAsync(ct))
            reviewed.IdReviewer = null;
        foreach (var moderated in await Context.GamePosts.Where(p => p.IdModerator == character.Id).ToListAsync(ct))
            moderated.IdModerator = null;

        Character? promoted = null;
        if (character.Main)
        {
            promoted = await Context.Characters
                .Where(c => c.IdPlayer == character.IdPlayer && c.Id != character.Id)
                .OrderByDescending(c => c.Level)
                .ThenBy(c => c.CreationDate)
                .FirstOrDefaultAsync(ct);

            if (promoted is not null)
                promoted.Main = true;
        }

        Context.Characters.Remove(character);
        await Context.SaveChangesAsync(ct);

        foreach (var guild in leftGuilds)
            await whispers.OnMemberLeftAsync(guild.Id, guild.PublicId, character.IdPlayer, ct);

        return new CharacterDeleteResult
        {
            PublicId = character.PublicId,
            NewMainPublicId = promoted?.PublicId,
        };
    }

    private async Task<Character> RequireOwnedCharacterAsync(BusMessage message, CancellationToken ct)
    {
        if (message.PublicId is not Guid publicId)
            throw new BadRequestException("ID_MANDATORY", "Id mandatory");

        var caller = await CallerAuth.RequirePlayerAsync(Context, message, ct);
        var character = await Context.Characters.FirstOrDefaultAsync(c => c.PublicId == publicId, ct)
            ?? throw new NotFoundException("NOT_FOUND", "Cannot find ressource");

        if (character.IdPlayer != caller.Id)
            throw new ForbiddenException("FORBIDDEN", "Cannot alter another player's character");

        return character;
    }

    private async Task ClearMainAsync(int playerId, int? currentCharacterId, CancellationToken ct)
    {
        var others = await Context.Characters
            .Where(c => c.IdPlayer == playerId && c.Main && (currentCharacterId == null || c.Id != currentCharacterId))
            .ToListAsync(ct);

        foreach (var other in others)
        {
            other.Main = false;
            other.ModificationDate = DateTime.UtcNow;
        }
    }

    private async Task ValidateAsync(Character character, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(character.Pseudo))
            throw new BadRequestException("PSEUDO_MANDATORY", "Character name is required");
        if (character.Pseudo.Length > 50)
            throw new BadRequestException("PSEUDO_TOO_LONG", "Character name cannot exceed 50 characters");
        if (character.Level < 1 || character.Level > MaxLevel)
            throw new BadRequestException("INVALID_LEVEL", $"Level must be between 1 and {MaxLevel}");
        if (character.Ilvl < 0 || character.Ilvl > MaxIlvl)
            throw new BadRequestException("INVALID_ILVL", $"Item level must be between 0 and {MaxIlvl}");
        if (character.Achievement < 0)
            throw new BadRequestException("INVALID_ACHIEVEMENT", "Achievement points cannot be negative");

        if (!await Context.Races.AnyAsync(r => r.Id == character.IdRace, ct))
            throw new BadRequestException("INVALID_RACE", "Unknown race");
        if (!await Context.Servers.AnyAsync(s => s.Id == character.IdServer, ct))
            throw new BadRequestException("INVALID_SERVER", "Unknown server");
        if (!await Context.Directions.AnyAsync(d => d.Id == character.IdDirection, ct))
            throw new BadRequestException("INVALID_DIRECTION", "Unknown role");
        if (character.IdAlignment is int alignmentId && !await Context.Alignments.AnyAsync(a => a.Id == alignmentId, ct))
            throw new BadRequestException("INVALID_ALIGNMENT", "Unknown faction");

        var duplicate = await Context.Characters.AnyAsync(
            c => c.Id != character.Id
                 && c.IdPlayer == character.IdPlayer
                 && c.IdServer == character.IdServer
                 && c.Pseudo == character.Pseudo,
            ct);
        if (duplicate)
            throw new BadRequestException("PSEUDO_TAKEN", "You already own a character with that name on this server");

        if (character.IdMainSpecializationClass is not int mainSpecId)
        {
            if (character.IdSecondarySpecializationClass is not null)
                throw new BadRequestException("MAIN_SPECIALIZATION_MANDATORY", "A secondary specialization requires a main one");
            return;
        }

        var mainSpec = await Context.SpecializationClasses.AsNoTracking()
                           .FirstOrDefaultAsync(sc => sc.Id == mainSpecId, ct)
                       ?? throw new BadRequestException("INVALID_SPECIALIZATION", "Unknown specialization");

        if (character.IdSecondarySpecializationClass is int secondarySpecId)
        {
            if (secondarySpecId == mainSpecId)
                throw new BadRequestException("DUPLICATE_SPECIALIZATION", "Main and secondary specializations must differ");

            var secondarySpec = await Context.SpecializationClasses.AsNoTracking()
                                    .FirstOrDefaultAsync(sc => sc.Id == secondarySpecId, ct)
                                ?? throw new BadRequestException("INVALID_SPECIALIZATION", "Unknown specialization");

            if (secondarySpec.IdClass != mainSpec.IdClass)
                throw new BadRequestException("SPECIALIZATION_CLASS_MISMATCH", "Both specializations must belong to the same class");
        }

        var allowed = await Context.RaceClasses.AnyAsync(
            rc => rc.IdRace == character.IdRace && rc.IdClass == mainSpec.IdClass,
            ct);
        if (!allowed)
            throw new BadRequestException("INVALID_RACE_CLASS", "This class is not available to that race");
    }

    private async Task<CharacterDto> ToDtoAsync(int characterId, CancellationToken ct) =>
        await Context.Characters.AsNoTracking()
            .Where(c => c.Id == characterId)
            .Select(Projection)
            .FirstAsync(ct);

    private const int MaxSentenceLength = 500;

    private static string? Normalize(string? value) => NormalizeSentence(value);

    private static string? NormalizeSentence(string? value)
    {
        var html = RichHtml.SanitizeOptional(value);
        if (html != null && html.Length > MaxSentenceLength)
            throw new BadRequestException("VALIDATION", $"Catchphrase must be at most {MaxSentenceLength} characters");

        return html;
    }
}
