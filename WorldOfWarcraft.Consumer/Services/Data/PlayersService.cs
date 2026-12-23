using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Html;
using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Players;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using GamersCommunity.Core.Workspaces;
using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Consumer.Models;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Services.Data;

public class PlayersService(
    WorldOfWarcraftDbContext context,
    IPlatformFriendsClient friendsClient,
    IPlatformIdentityClient identities)
    : GenericDataService<WorldOfWarcraftDbContext, Player>(context, "Players")
{
    private const int MaxSearchTake = 50;

    /// <summary>Ceilings loose enough for any expansion, tight enough to reject a typo.</summary>
    private const int MaxMounts = 2000;

    private const int MaxSuccessPoints = 200000;

    /// <summary>Presentation fields are free text, capped so a sheet stays readable.</summary>
    private const int MaxPresentationLength = 4000;

    public override async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        switch (message.Action?.ToUpperInvariant())
        {
            case "LOAD":
                return JsonSafe.Serialize(await LoadAsync(message, ct));

            case "RESOLVE":
                return JsonSafe.Serialize(await ResolveByPlatformUserAsync(message, ct));

            case "SEARCH":
                return JsonSafe.Serialize(await SearchAsync(message, ct));

            case "GET":
                return JsonSafe.Serialize(await GetSheetAsync(message, ct));

            case "UPDATE":
                return JsonSafe.Serialize(await UpdateSheetAsync(message, ct));
        }

        return await base.HandleAsync(message, ct);
    }

    private async Task<PlayerSheetDto> LoadAsync(BusMessage message, CancellationToken ct)
    {
        var player = await PlayerAccounts.GetOrCreateAsync<Player>(Context, identities, message, ct);
        return await ToSheetDtoAsync(player.Id, ct);
    }

    private async Task<PlayerResolveResult> ResolveByPlatformUserAsync(BusMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var request = ConsumerParamParser.ToObject<PlayerResolveRequest>(message.Data);
        if (request.PlatformUserPublicId == Guid.Empty)
            throw new BadRequestException("INVALID_PLATFORM_USER", "Platform user public id is required");

        var player = await Context.Players.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PlatformUserPublicId == request.PlatformUserPublicId, ct);

        return new PlayerResolveResult
        {
            PlayerPublicId = player?.PublicId,
        };
    }

    /// <summary>
    /// Searches players by their Platform nickname. The nickname lives in the local snapshot table,
    /// so the query never leaves the microservice.
    /// </summary>
    private async Task<PlayerSearchResultDto> SearchAsync(BusMessage message, CancellationToken ct)
    {
        var request = string.IsNullOrWhiteSpace(message.Data)
            ? new PlayerSearchRequest()
            : ConsumerParamParser.ToObject<PlayerSearchRequest>(message.Data);

        var take = request.Take is > 0 and <= MaxSearchTake ? request.Take : 20;

        // A player without a Platform identity has no name to match and no sheet worth linking to.
        var query = Context.Players.AsNoTracking().Where(p => p.PlatformUserPublicId != null);

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var (name, discriminator) = SearchHandle.Split(request.Query);

            query = discriminator is null
                ? query.Where(p => Context.PlatformUserSnapshots.Any(s =>
                    s.PlatformUserPublicId == p.PlatformUserPublicId && s.Nickname.Contains(name)))
                : query.Where(p => Context.PlatformUserSnapshots.Any(s =>
                    s.PlatformUserPublicId == p.PlatformUserPublicId
                    && s.Nickname.Contains(name)
                    && s.Discriminator == discriminator));
        }

        if (request.IdServer is { } idServer)
            query = query.Where(p => p.Characters.Any(c => c.IdServer == idServer));

        if (request.IdAlignment is { } idAlignment)
            query = query.Where(p => p.Characters.Any(c => c.IdAlignment == idAlignment));

        if (request.IdClass is { } idClass)
        {
            query = query.Where(p => p.Characters.Any(c =>
                c.IdMainSpecializationClassNavigation != null
                && c.IdMainSpecializationClassNavigation.IdClass == idClass));
        }

        if (request.IdRace is { } idRace)
            query = query.Where(p => p.Characters.Any(c => c.IdRace == idRace));

        if (request.IdDirection is { } idDirection)
            query = query.Where(p => p.Characters.Any(c => c.IdDirection == idDirection));

        if (request.IdSpecializationClass is { } idSpecializationClass)
            query = query.Where(p => p.Characters.Any(c => c.IdMainSpecializationClass == idSpecializationClass));

        if (request.MinLevel is { } minLevel)
            query = query.Where(p => p.Characters.Any(c => c.Level >= minLevel));

        if (request.MinIlvl is { } minIlvl)
            query = query.Where(p => p.Characters.Any(c => c.Ilvl >= minIlvl));

        if (request.InGuild is true)
            query = query.Where(p => p.Characters.Any(c => c.GuildMembers.Any()));
        else if (request.InGuild is false)
            query = query.Where(p => p.Characters.Any() && !p.Characters.Any(c => c.GuildMembers.Any()));

        if (request.BeforePublicId is { } beforePublicId && request.BeforeCreationDate is { } beforeDate)
        {
            query = query.Where(p =>
                p.CreationDate < beforeDate
                || (p.CreationDate == beforeDate && p.PublicId.CompareTo(beforePublicId) < 0));
        }

        // One extra row tells the client whether another page exists, without a second count query.
        var rows = await query
            .OrderByDescending(p => p.CreationDate)
            .ThenByDescending(p => p.PublicId)
            .Take(take + 1)
            .Select(p => new PlayerSummaryDto
            {
                PublicId = p.PublicId,
                PlatformUserPublicId = p.PlatformUserPublicId ?? Guid.Empty,
                Nickname = Context.PlatformUserSnapshots
                    .Where(s => s.PlatformUserPublicId == p.PlatformUserPublicId)
                    .Select(s => s.Nickname)
                    .FirstOrDefault() ?? "Player",
                Discriminator = Context.PlatformUserSnapshots
                    .Where(s => s.PlatformUserPublicId == p.PlatformUserPublicId)
                    .Select(s => s.Discriminator)
                    .FirstOrDefault() ?? "0000",
                AvatarUrl = Context.PlatformUserSnapshots
                    .Where(s => s.PlatformUserPublicId == p.PlatformUserPublicId)
                    .Select(s => s.AvatarUrl)
                    .FirstOrDefault() ?? "",
                PresentationIrl = p.PresentationIrl,
                CreationDate = p.CreationDate,
                CharacterCount = p.Characters.Count,
            })
            .ToListAsync(ct);

        var hasMore = rows.Count > take;
        if (hasMore)
            rows.RemoveAt(rows.Count - 1);

        return new PlayerSearchResultDto { Items = rows, HasMore = hasMore };
    }

    private async Task<PlayerSheetDto> GetSheetAsync(BusMessage message, CancellationToken ct)
    {
        var player = await ResolvePlayerAsync(message, ct);
        var sheet = await ToSheetDtoAsync(player.Id, ct);

        var callerId = await CallerAuth.FindPlayerIdAsync<Player>(Context, message, ct);
        if (callerId == player.Id)
            return sheet;

        // The owner keeps every page, a friend the friends-only ones, and everybody else the public ones.
        var visitor = await CallerAuth.FindPlatformUserPublicIdAsync<Player>(Context, message, ct);
        return sheet with
        {
            LayoutJson = await PlayerPages.ForVisitorAsync(sheet.LayoutJson, friendsClient, visitor, sheet.PlatformUserPublicId, ct),
        };
    }

    private async Task<PlayerSheetDto> UpdateSheetAsync(BusMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var request = ConsumerParamParser.ToObject<PlayerUpdateRequest>(message.Data);
        var sent = RequestPayload.SentFields(message.Data);
        var caller = await CallerAuth.RequirePlayerAsync<Player>(Context, message, ct);
        var target = await Context.Players
            .FirstOrDefaultAsync(p => message.PublicId != null && p.PublicId == message.PublicId, ct)
            ?? throw new NotFoundException("NOT_FOUND", "Cannot find ressource");

        if (caller.Id != target.Id)
            throw new ForbiddenException("FORBIDDEN", "Cannot update another player's sheet");

        // Widgets edit one field at a time, and an empty value sent on purpose clears it.
        if (sent.Contains(nameof(PlayerUpdateRequest.PresentationIrl)))
            target.PresentationIrl = NormalizePresentation(request.PresentationIrl);
        if (sent.Contains(nameof(PlayerUpdateRequest.PresentationIg)))
            target.PresentationIg = NormalizePresentation(request.PresentationIg);
        if (sent.Contains(nameof(PlayerUpdateRequest.NbMount)))
            target.NbMount = ValidateCount(request.NbMount, MaxMounts, "Mount count");
        if (sent.Contains(nameof(PlayerUpdateRequest.SuccessPoints)))
        {
            target.SuccessPoints = request.SuccessPoints is null
                ? null
                : ValidateCount(request.SuccessPoints, MaxSuccessPoints, "Achievement points");
        }

        if (sent.Contains(nameof(PlayerUpdateRequest.LayoutJson)))
            target.LayoutJson = WorkspaceLayout.Normalize(request.LayoutJson);

        target.ModificationDate = DateTime.UtcNow;
        await Context.SaveChangesAsync(ct);

        return await ToSheetDtoAsync(target.Id, ct);
    }

    private static string? NormalizePresentation(string? value)
    {
        var html = RichHtml.SanitizeOptional(value);
        if (html != null && html.Length > MaxPresentationLength)
            throw new BadRequestException("VALIDATION", $"Text must be at most {MaxPresentationLength} characters");

        return html;
    }

    private static int ValidateCount(int? value, int max, string label)
    {
        if (value is not { } count || count < 0 || count > max)
            throw new BadRequestException("VALIDATION", $"{label} must be between 0 and {max}");

        return count;
    }

    private async Task<Player> ResolvePlayerAsync(BusMessage message, CancellationToken ct)
    {
        if (message.PublicId is Guid publicId)
        {
            return await Context.Players.AsNoTracking()
                       .FirstOrDefaultAsync(p => p.PublicId == publicId, ct)
                   ?? throw new NotFoundException("NOT_FOUND", "Cannot find ressource");
        }

        if (message.Id is int id)
        {
            return await Context.Players.AsNoTracking()
                       .FirstOrDefaultAsync(p => p.Id == id, ct)
                   ?? throw new NotFoundException("NOT_FOUND", "Cannot find ressource");
        }

        throw new BadRequestException("ID_MANDATORY", "Id mandatory");
    }

    private async Task<PlayerSheetDto> ToSheetDtoAsync(int playerId, CancellationToken ct)
    {
        var player = await Context.Players.AsNoTracking()
            .Where(p => p.Id == playerId)
            .Select(p => new
            {
                p.PublicId,
                p.PlatformUserPublicId,
                p.PresentationIrl,
                p.PresentationIg,
                p.NbMount,
                p.SuccessPoints,
                p.CreationDate,
                p.LayoutJson,
                CharacterCount = p.Characters.Count,
                // The sheet wears the crest of the guild the player mains in.
                Guild = p.Characters
                    .OrderByDescending(c => c.Main)
                    .ThenByDescending(c => c.Level)
                    .SelectMany(c => c.GuildMembers)
                    .Select(m => new PlayerGuildDto
                    {
                        PublicId = m.IdGuildNavigation.PublicId,
                        Entitled = m.IdGuildNavigation.Entitled,
                        Discriminator = m.IdGuildNavigation.Discriminator,
                        Rank = m.IdGuildRankNavigation.Entitled,
                        Crest = new GuildCrestDto
                        {
                            Emblem = m.IdGuildNavigation.CrestEmblem,
                            EmblemColor = m.IdGuildNavigation.CrestEmblemColor,
                            Border = m.IdGuildNavigation.CrestBorder,
                            BorderColor = m.IdGuildNavigation.CrestBorderColor,
                            BackgroundColor = m.IdGuildNavigation.CrestBackgroundColor,
                            Faction = m.IdGuildNavigation.IdLeaderNavigation.IdAlignmentNavigation != null
                                ? m.IdGuildNavigation.IdLeaderNavigation.IdAlignmentNavigation.Entitled
                                : null,
                        },
                    })
                    .FirstOrDefault(),
                Snapshot = Context.PlatformUserSnapshots
                    .Where(s => s.PlatformUserPublicId == p.PlatformUserPublicId)
                    .Select(s => new { s.Nickname, s.Discriminator, s.AvatarUrl })
                    .FirstOrDefault(),
            })
            .FirstAsync(ct);

        return new PlayerSheetDto
        {
            PublicId = player.PublicId,
            PlatformUserPublicId = player.PlatformUserPublicId ?? Guid.Empty,
            Nickname = player.Snapshot?.Nickname ?? "",
            Discriminator = player.Snapshot?.Discriminator ?? "",
            AvatarUrl = player.Snapshot?.AvatarUrl ?? "",
            PresentationIrl = player.PresentationIrl,
            PresentationIg = player.PresentationIg,
            NbMount = player.NbMount,
            SuccessPoints = player.SuccessPoints,
            CreationDate = player.CreationDate,
            CharacterCount = player.CharacterCount,
            LayoutJson = player.LayoutJson,
            Guild = player.Guild,
        };
    }
}
