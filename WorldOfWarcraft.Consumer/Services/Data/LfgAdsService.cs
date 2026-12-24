using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Moderation;
using GamersCommunity.Core.Outbox;
using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Players;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Realtime;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;
using WorldOfWarcraft.Consumer.Integration;
using WorldOfWarcraft.Consumer.Models;
using WorldOfWarcraft.Consumer.Realtime;
using WorldOfWarcraft.Database.Context;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Services.Data;

public class LfgAdsService(
    WorldOfWarcraftDbContext context,
    IRealtimeEventPublisher realtimePublisher,
    IPlatformSanctionsClient sanctions,
    IPlatformIdentityClient identities,
    IPlatformModeratorsClient moderators,
    IPlatformReportsClient reports,
    IMessageRules rules,
    IOutbox outbox,
    ILogger logger) : IBusService
{
    private const int RecentTake = 50;
    private static readonly TimeSpan PostCooldown = TimeSpan.FromMinutes(3);
    private readonly WorldOfWarcraftDbContext _context = context;

    BusServiceTypeEnum IBusService.Type => BusServiceTypeEnum.DATA;
    public string Resource => "LfgAds";

    public async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        switch (message.Action?.ToUpperInvariant())
        {
            case "LISTRECENT":
                return JsonSafe.Serialize(await ListRecentAsync(message, ct));

            case "LISTBEFORE":
                return JsonSafe.Serialize(await ListBeforeAsync(message, ct));

            case "SEARCH":
                return JsonSafe.Serialize(await SearchAsync(message, ct));

            case "CREATE":
                return JsonSafe.Serialize(await CreateAsync(message, ct));

            case "DELETE":
                return JsonSafe.Serialize(await DeleteAsync(message, ct));

            case "REPORT":
                return JsonSafe.Serialize(await ReportAsync(message, ct));
        }

        throw new InternalServerErrorException("ACTION_NOT_IMPLEMENTED", $"Action {message.Action} not implemented");
    }

    private async Task<List<LfgAdSummaryDto>> ListRecentAsync(BusMessage message, CancellationToken ct)
    {
        var kind = ResolveKind(string.IsNullOrWhiteSpace(message.Data)
            ? null
            : ConsumerParamParser.ToObject<ListLfgRecentRequest>(message.Data).Kind);

        var now = DateTime.UtcNow;
        var messages = await ToSummaries(_context.LfgAds.AsNoTracking()
            .Where(ad => ad.ExpiresAt > now && ad.Kind == kind)
            .OrderByDescending(ad => ad.CreationDate)
            .ThenByDescending(ad => ad.PublicId)
            .Take(RecentTake))
            .ToListAsync(ct);

        messages.Reverse();
        return HideDeleted(messages);
    }

    /// <summary>
    /// Player ads and guild recruitment live in the same table but feed two separate threads, so
    /// every listing is scoped to one kind.
    /// </summary>
    private static string ResolveKind(string? requested)
    {
        if (string.IsNullOrWhiteSpace(requested))
            return LfgAdKinds.LookingForGroup;

        var kind = requested.Trim().ToLowerInvariant();
        if (!LfgAdKinds.IsKnown(kind))
            throw new BadRequestException("VALIDATION", $"Unknown LFG kind '{requested}'");

        return kind;
    }

    private async Task<List<LfgAdSummaryDto>> ListBeforeAsync(BusMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var request = ConsumerParamParser.ToObject<ListLfgBeforeRequest>(message.Data);
        if (request.BeforePublicId == Guid.Empty)
            throw new BadRequestException("VALIDATION", "Cursor is required");

        var kind = ResolveKind(request.Kind);
        var take = request.Take is > 0 and <= RecentTake ? request.Take : RecentTake;
        var now = DateTime.UtcNow;
        var messages = await ToSummaries(_context.LfgAds.AsNoTracking()
            .Where(ad => ad.ExpiresAt > now && ad.Kind == kind)
            .Where(ad =>
                ad.CreationDate < request.BeforeCreationDate
                || (ad.CreationDate == request.BeforeCreationDate && ad.PublicId.CompareTo(request.BeforePublicId) < 0))
            .OrderByDescending(ad => ad.CreationDate)
            .ThenByDescending(ad => ad.PublicId)
            .Take(take))
            .ToListAsync(ct);

        messages.Reverse();
        return HideDeleted(messages);
    }

    /// <summary>
    /// Resolves the author identity from the local Platform snapshot rather than trusting the
    /// caller, and attaches the guild handle when the ad was published on its behalf.
    /// </summary>
    private IQueryable<LfgAdSummaryDto> ToSummaries(IQueryable<LfgAd> ads) =>
        ads.Select(ad => new LfgAdSummaryDto
        {
            PublicId = ad.PublicId,
            Kind = ad.Kind,
            Body = ad.Body,
            CreationDate = ad.CreationDate,
            ExpiresAt = ad.ExpiresAt,
            IsDeleted = !ad.IsActive,
            PlayerPublicId = ad.IdPlayerNavigation.PublicId,
            PlatformUserPublicId = ad.IdPlayerNavigation.PlatformUserPublicId ?? Guid.Empty,
            SenderNickname = _context.PlatformUserSnapshots
                .Where(s => (Guid?)s.PlatformUserPublicId == ad.IdPlayerNavigation.PlatformUserPublicId)
                .Select(s => s.Nickname)
                .FirstOrDefault() ?? "Player",
            SenderDiscriminator = _context.PlatformUserSnapshots
                .Where(s => (Guid?)s.PlatformUserPublicId == ad.IdPlayerNavigation.PlatformUserPublicId)
                .Select(s => s.Discriminator)
                .FirstOrDefault() ?? "0000",
            SenderAvatarUrl = _context.PlatformUserSnapshots
                .Where(s => (Guid?)s.PlatformUserPublicId == ad.IdPlayerNavigation.PlatformUserPublicId)
                .Select(s => s.AvatarUrl)
                .FirstOrDefault() ?? "",
            GuildPublicId = ad.IdGuildNavigation != null ? ad.IdGuildNavigation.PublicId : null,
            GuildName = ad.IdGuildNavigation != null ? ad.IdGuildNavigation.Entitled : null,
            GuildDiscriminator = ad.IdGuildNavigation != null ? ad.IdGuildNavigation.Discriminator : null,
            GuildCrest = ad.IdGuildNavigation != null ? new GuildCrestDto
            {
                Emblem = ad.IdGuildNavigation.CrestEmblem,
                EmblemColor = ad.IdGuildNavigation.CrestEmblemColor,
                Border = ad.IdGuildNavigation.CrestBorder,
                BorderColor = ad.IdGuildNavigation.CrestBorderColor,
                BackgroundColor = ad.IdGuildNavigation.CrestBackgroundColor,
                Faction = null
            } : null,
            ServerName = ad.IdServerNavigation != null ? ad.IdServerNavigation.Entitled : null,
            DirectionName = ad.IdDirectionNavigation != null ? ad.IdDirectionNavigation.Entitled : null,
        });

    /// <summary>
    /// The chats show where a message was deleted, but nobody may read it, nor who wrote it, in the answer.
    /// </summary>
    private static List<LfgAdSummaryDto> HideDeleted(List<LfgAdSummaryDto> messages) =>
        messages.ConvertAll(message => message.IsDeleted
            ? new LfgAdSummaryDto
            {
                PublicId = message.PublicId,
                Kind = message.Kind,
                CreationDate = message.CreationDate,
                ExpiresAt = message.ExpiresAt,
                IsDeleted = true,
            }
            : message);

    /// <summary>
    /// Board listing: same rows as the live rails, but filterable and paged oldest-page-last instead
    /// of being replayed as a chat thread.
    /// </summary>
    private async Task<LfgAdPageDto> SearchAsync(BusMessage message, CancellationToken ct)
    {
        var request = string.IsNullOrWhiteSpace(message.Data)
            ? new SearchLfgRequest()
            : ConsumerParamParser.ToObject<SearchLfgRequest>(message.Data);

        var kind = ResolveKind(request.Kind);
        var take = request.Take is > 0 and <= RecentTake ? request.Take : 20;
        var now = DateTime.UtcNow;

        var query = _context.LfgAds.AsNoTracking()
            .Where(ad => ad.IsActive && ad.ExpiresAt > now && ad.Kind == kind);

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var text = request.Query.Trim();
            query = query.Where(ad => ad.Body.Contains(text));
        }

        if (request.IdServer is { } idServer)
            query = query.Where(ad => ad.IdServer == idServer);

        if (request.IdDirection is { } idDirection)
            query = query.Where(ad => ad.IdDirection == idDirection);

        if (request.BeforePublicId is { } beforePublicId && request.BeforeCreationDate is { } beforeDate)
        {
            query = query.Where(ad =>
                ad.CreationDate < beforeDate
                || (ad.CreationDate == beforeDate && ad.PublicId.CompareTo(beforePublicId) < 0));
        }

        // One extra row tells the client whether another page exists, without a second count query.
        var rows = await ToSummaries(query
                .OrderByDescending(ad => ad.CreationDate)
                .ThenByDescending(ad => ad.PublicId)
                .Take(take + 1))
            .ToListAsync(ct);

        var hasMore = rows.Count > take;
        if (hasMore)
            rows.RemoveAt(rows.Count - 1);

        return new LfgAdPageDto { Items = rows, HasMore = hasMore };
    }

    /// <summary>
    /// Takes an ad off the public chats, for its author and for the moderators of the site or of the game. The row stays,
    /// inactive: the chats show that a message was deleted, its author still waits for the cooldown, and the ad
    /// can be looked up in the database.
    /// </summary>
    private async Task<LfgAdTargetRequest> DeleteAsync(BusMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var request = ConsumerParamParser.ToObject<LfgAdDeleteRequest>(message.Data);
        Guid? caller = CallerAuth.RequireKeycloakId(message);

        var ad = await _context.LfgAds.Include(a => a.IdPlayerNavigation)
                .FirstOrDefaultAsync(a => a.PublicId == request.PublicId && a.IsActive, ct)
            ?? throw new NotFoundException("LFG_AD_NOT_FOUND", "Message not found");

        var byAuthor = ad.IdPlayerNavigation.IdKeycloak == caller;
        if (!byAuthor)
        {
            await moderators.EnsureGameModeratorAsync(message, PlatformEventsSubscriber.MicroserviceId, ct);
            StageRemovalNotice(ad, RemovalReason.Require(request.Rule, request.Explanation));
        }

        ad.IsActive = false;
        ad.ModificationDate = DateTime.UtcNow;
        // Withdrawn by its author, an ad leaves the chats at once: only the work of a moderator stays visible.
        if (byAuthor)
            ad.ExpiresAt = ad.ModificationDate;
        await _context.SaveChangesAsync(ct);
        logger.Information("{Role} {Caller} deleted LFG message {Message}.", byAuthor ? "Author" : "Moderator", caller, ad.PublicId);

        await realtimePublisher.PublishAsync(
            new LfgMessageDeletedRealtimeEvent
            {
                Message = new LfgMessageDeletedRealtimePayload { PublicId = ad.PublicId, Kind = ad.Kind, ByAuthor = byAuthor },
            },
            ct);

        return new LfgAdTargetRequest { PublicId = ad.PublicId };
    }

    /// <summary>
    /// The Platform tells the author which rule the message broke. Saved with the removal.
    /// </summary>
    private void StageRemovalNotice(LfgAd ad, RemovalReason reason)
    {
        if (ad.IdPlayerNavigation.PlatformUserPublicId is not { } author)
            return;

        outbox.Add(IntegrationExchanges.GameNotifications, new GameContentRemovedEvent
        {
            Game = PlatformEventsSubscriber.GameSlug,
            AuthorPlatformUserPublicId = author,
            Excerpt = GameContentRemovedEvent.ExcerptOf(ad.Body),
            Rule = reason.Rule,
            Explanation = reason.Explanation,
        });
    }

    /// <summary>
    /// Sends a message to the moderators of the site. Any account may report, with or without a player sheet.
    /// </summary>
    private async Task<LfgAdTargetRequest> ReportAsync(BusMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var request = ConsumerParamParser.ToObject<LfgAdReportRequest>(message.Data);
        var ad = await _context.LfgAds.AsNoTracking()
            .Where(a => a.PublicId == request.PublicId && a.IsActive)
            .Select(a => new { a.PublicId, a.Body, a.IdPlayerNavigation.PlatformUserPublicId })
            .FirstOrDefaultAsync(ct);
        if (ad?.PlatformUserPublicId is not { } author)
            throw new NotFoundException("LFG_AD_NOT_FOUND", "Message not found");

        await reports.ReportContentAsync(
            message,
            new ReportedContent
            {
                AuthorPlatformUserPublicId = author,
                Source = "World of Warcraft chat",
                Body = ad.Body,
                LinkUrl = $"/{PlatformEventsSubscriber.GameSlug}",
                Rule = request.Rule,
                Details = request.Details,
            },
            ct);
        return new LfgAdTargetRequest { PublicId = ad.PublicId };
    }

    private async Task<LfgAdSummaryDto> CreateAsync(BusMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var request = ConsumerParamParser.ToObject<CreateLfgAdRequest>(message.Data);
        if (string.IsNullOrWhiteSpace(request.Body))
            throw new BadRequestException("VALIDATION", "Message is required");

        await sanctions.EnsureCanPublishAsync(message, ct);

        var player = await PlayerAccounts.GetOrCreateAsync<Player>(_context, identities, message, ct);
        var guild = request.GuildPublicId is { } guildPublicId
            ? await RequirePostableGuildAsync(player.Id, guildPublicId, ct)
            : null;

        var postedAt = DateTime.UtcNow;
        await EnsureNotInCooldownAsync(player.Id, guild?.Id, postedAt, ct);
        await EnsureFollowsRulesAsync(player.Id, request.Body, postedAt, ct);

        var (idServer, idDirection) = await ResolveScopeAsync(player.Id, guild, ct);

        var ad = new LfgAd
        {
            PublicId = Guid.NewGuid(),
            IdPlayer = player.Id,
            IdGuild = guild?.Id,
            IdServer = idServer,
            IdDirection = idDirection,
            Kind = guild is null ? LfgAdKinds.LookingForGroup : LfgAdKinds.Recruitment,
            Title = string.Empty,
            Body = request.Body.Trim(),
            CreationDate = postedAt,
            ModificationDate = postedAt,
            ExpiresAt = request.ExpiresAt is { } custom && custom > postedAt ? custom : postedAt.AddDays(7),
            IsActive = true,
        };

        await _context.LfgAds.AddAsync(ad, ct);
        await _context.SaveChangesAsync(ct);

        var dto = await ToSummaries(_context.LfgAds.AsNoTracking().Where(a => a.Id == ad.Id))
            .FirstAsync(ct);

        await realtimePublisher.PublishAsync(
            new LfgMessageCreatedRealtimeEvent
            {
                Message = new LfgMessageRealtimePayload
                {
                    PublicId = dto.PublicId,
                    Kind = dto.Kind,
                    Body = dto.Body,
                    SenderNickname = dto.SenderNickname,
                    SenderDiscriminator = dto.SenderDiscriminator,
                    PlayerPublicId = dto.PlayerPublicId,
                    PlatformUserPublicId = dto.PlatformUserPublicId,
                    SenderAvatarUrl = dto.SenderAvatarUrl,
                    GuildPublicId = dto.GuildPublicId,
                    GuildName = dto.GuildName,
                    GuildDiscriminator = dto.GuildDiscriminator,
                    GuildCrest = dto.GuildCrest,
                    CreationDate = dto.CreationDate,
                },
            },
            ct);

        return dto;
    }

    /// <summary>
    /// Server and role stamped on the ad so the board can filter without walking back to the author:
    /// taken from the guild leader for a recruitment ad, from the author's main character otherwise.
    /// Both stay null when the author has no character yet, which only hides the ad from filtered
    /// searches. A recruitment ad carries no role: a guild recruits every role at once.
    /// </summary>
    private async Task<(int? IdServer, int? IdDirection)> ResolveScopeAsync(
        int idPlayer,
        Guild? guild,
        CancellationToken ct)
    {
        if (guild is not null)
        {
            var leader = await _context.Characters.AsNoTracking()
                .Where(c => c.Id == guild.IdLeader)
                .Select(c => new { c.IdServer })
                .FirstOrDefaultAsync(ct);

            return (leader?.IdServer, null);
        }

        var character = await _context.Characters.AsNoTracking()
            .Where(c => c.IdPlayer == idPlayer)
            .OrderByDescending(c => c.Main)
            .ThenByDescending(c => c.Level)
            .Select(c => new { c.IdServer, c.IdDirection })
            .FirstOrDefaultAsync(ct);

        return (character?.IdServer, character?.IdDirection);
    }

    /// <summary>
    /// Membership is held per character, so a player may post for a guild as soon as one of their
    /// characters holds a rank allowed to do so there.
    /// </summary>
    private async Task<Guild> RequirePostableGuildAsync(int idPlayer, Guid guildPublicId, CancellationToken ct)
    {
        var guild = await _context.Guilds.AsNoTracking().FirstOrDefaultAsync(g => g.PublicId == guildPublicId, ct)
            ?? throw new NotFoundException("GUILD_NOT_FOUND", "Guild not found");

        var allowed = await _context.GuildMembers.AsNoTracking()
            .AnyAsync(
                m => m.IdGuild == guild.Id
                     && m.IdCharacterNavigation.IdPlayer == idPlayer
                     && GuildRankCodes.CanPostAsGuild.Contains(m.IdGuildRankNavigation.Entitled),
                ct);

        if (!allowed)
            throw new ForbiddenException("GUILD_RANK_REQUIRED", "Officer rank required to post for this guild");

        return guild;
    }

    /// <summary>
    /// Guild ads share a single cooldown so two officers cannot alternate to bypass it, while
    /// personal ads stay throttled per author.
    /// </summary>
    private async Task EnsureNotInCooldownAsync(int idPlayer, int? idGuild, DateTime postedAt, CancellationToken ct)
    {
        var scope = _context.LfgAds.AsNoTracking();
        scope = idGuild is { } guildId
            ? scope.Where(ad => ad.IdGuild == guildId)
            : scope.Where(ad => ad.IdPlayer == idPlayer && ad.IdGuild == null);

        var lastPostAt = await scope
            .OrderByDescending(ad => ad.CreationDate)
            .Select(ad => ad.CreationDate)
            .FirstOrDefaultAsync(ct);

        if (lastPostAt != default && postedAt - lastPostAt < PostCooldown)
            throw new BadRequestException("COOLDOWN", "Please wait before posting another LFG message");
    }

    private async Task EnsureFollowsRulesAsync(int idPlayer, string body, DateTime postedAt, CancellationToken ct)
    {
        var since = postedAt - rules.RepeatWindow;
        var recent = await _context.LfgAds.AsNoTracking()
            .Where(ad => ad.IdPlayer == idPlayer && ad.CreationDate > since)
            .Select(ad => ad.Body)
            .ToListAsync(ct);

        rules.EnsureAllowed(body, recent);
    }
}
