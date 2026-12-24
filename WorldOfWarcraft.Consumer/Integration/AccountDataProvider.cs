using GamersCommunity.Core.AccountData;
using Microsoft.EntityFrameworkCore;
using WorldOfWarcraft.Consumer.Modules;
using WorldOfWarcraft.Database.Context;

namespace WorldOfWarcraft.Consumer.Integration;

/// <summary>
/// Everything the game holds about a player: what they download, and what goes with their account.
/// </summary>
public sealed class AccountDataProvider(WorldOfWarcraftDbContext context, IPlayerGuilds guilds, IPlayerAds ads) : IAccountDataProvider
{
    public async Task<object?> ExportAsync(Guid accountId, CancellationToken ct = default)
    {
        var player = await context.Players.AsNoTracking().FirstOrDefaultAsync(p => p.IdKeycloak == accountId, ct);
        if (player is null)
            return null;

        var id = player.Id;
        return new
        {
            Profile = new
            {
                player.PublicId,
                player.CreationDate,
                player.PresentationIrl,
                player.PresentationIg,
                player.SuccessPoints,
                player.NbMount,
                player.LayoutJson,
            },
            Characters = await context.Characters.AsNoTracking().Where(c => c.IdPlayer == id).Select(c => new
            {
                c.PublicId,
                c.CreationDate,
                c.Pseudo,
                c.Level,
                c.Ilvl,
                c.Achievement,
                c.Sentence,
                c.Main,
                Race = c.IdRaceNavigation.Entitled,
                Server = c.IdServerNavigation.Entitled,
                Orientation = c.IdDirectionNavigation.Entitled,
                Faction = c.IdAlignmentNavigation != null ? c.IdAlignmentNavigation.Entitled : null,
                MainSpecialization = c.IdMainSpecializationClassNavigation != null ? c.IdMainSpecializationClassNavigation.Entitled : null,
                SecondarySpecialization = c.IdSecondarySpecializationClassNavigation != null
                    ? c.IdSecondarySpecializationClassNavigation.Entitled
                    : null,
                Jobs = c.CharacterJobs.Select(j => new { Job = j.IdJobNavigation.Entitled, j.Level }).ToList(),
                Guilds = c.GuildMembers.Select(m => new
                {
                    Guild = m.IdGuildNavigation.Entitled,
                    Rank = m.IdGuildRankNavigation.Entitled,
                    JoinedAt = m.CreationDate,
                }).ToList(),
                Applications = c.GuildApplications.Select(a => new
                {
                    Guild = a.IdGuildNavigation.Entitled,
                    a.Message,
                    Status = a.IdStatusNavigation.Entitled,
                    a.CreationDate,
                }).ToList(),
                Events = c.EventParticipants.Select(e => e.IdEventNavigation.Entitled).ToList(),
            }).ToListAsync(ct),
            Links = await context.PlayerLinks.AsNoTracking().Where(l => l.IdPlayer == id)
                .Select(l => new { l.CreationDate, l.Label, l.Url }).ToListAsync(ct),
            Pictures = await context.PlayerPictures.AsNoTracking().Where(p => p.IdPlayer == id)
                .Select(p => new { p.CreationDate, p.Title, p.Url, p.Share }).ToListAsync(ct),
            Videos = await context.PlayerVideos.AsNoTracking().Where(v => v.IdPlayer == id)
                .Select(v => new { v.CreationDate, v.Title, v.Url, v.Share }).ToListAsync(ct),
            Streams = await context.PlayerStreams.AsNoTracking().Where(s => s.IdPlayer == id)
                .Select(s => new { s.CreationDate, s.Description, s.Url, s.Share }).ToListAsync(ct),
            Ads = await context.LfgAds.AsNoTracking().Where(a => a.IdPlayer == id)
                .Select(a => new { a.CreationDate, a.Kind, a.Title, a.Body, a.ExpiresAt }).ToListAsync(ct),
            Posts = await context.GamePosts.AsNoTracking().Where(p => p.IdPlayer == id).Select(p => new
            {
                p.CreationDate,
                Guild = p.IdGuildNavigation != null ? p.IdGuildNavigation.Entitled : null,
                p.Body,
                p.MediaUrl,
                Status = p.IdStatusNavigation.Entitled,
                p.ModerationReason,
            }).ToListAsync(ct),
        };
    }

    public async Task<IReadOnlyList<AccountLeadership>> ListLeadershipsAsync(Guid accountId, CancellationToken ct = default)
    {
        var playerId = await context.Players.AsNoTracking()
            .Where(p => p.IdKeycloak == accountId).Select(p => p.Id).FirstOrDefaultAsync(ct);
        return playerId == 0 ? [] : await guilds.ListLeadershipsAsync(playerId, ct);
    }

    public async Task EraseAsync(Guid accountId, Guid userPublicId, CancellationToken ct = default)
    {
        foreach (var player in await context.Players
                     .Where(p => p.IdKeycloak == accountId || p.PlatformUserPublicId == userPublicId).ToListAsync(ct))
        {
            var id = player.Id;
            var removal = await guilds.StageRemovalAsync(id, ct);
            await ads.StageRemovalAsync(id, ct);

            foreach (var organized in await context.Events.Where(e => e.IdOrganizerNavigation!.IdPlayer == id).ToListAsync(ct))
                organized.IdOrganizer = null;
            context.EventParticipants.RemoveRange(
                await context.EventParticipants.Where(e => e.IdCharactersNavigation.IdPlayer == id).ToListAsync(ct));
            context.CharacterJobs.RemoveRange(
                await context.CharacterJobs.Where(j => j.IdCharacterNavigation.IdPlayer == id).ToListAsync(ct));
            context.Characters.RemoveRange(await context.Characters.Where(c => c.IdPlayer == id).ToListAsync(ct));
            context.PlayerLinks.RemoveRange(await context.PlayerLinks.Where(l => l.IdPlayer == id).ToListAsync(ct));
            context.PlayerPictures.RemoveRange(await context.PlayerPictures.Where(p => p.IdPlayer == id).ToListAsync(ct));
            context.PlayerVideos.RemoveRange(await context.PlayerVideos.Where(v => v.IdPlayer == id).ToListAsync(ct));
            context.PlayerStreams.RemoveRange(await context.PlayerStreams.Where(s => s.IdPlayer == id).ToListAsync(ct));
            context.PlayerRanks.RemoveRange(await context.PlayerRanks.Where(r => r.IdPlayer == id).ToListAsync(ct));
            context.PlayerVips.RemoveRange(await context.PlayerVips.Where(v => v.IdPlayer == id).ToListAsync(ct));
            context.Players.Remove(player);
            await context.SaveChangesAsync(ct);

            await guilds.OnRemovedAsync(removal, ct);
        }
    }
}
