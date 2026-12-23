import { createGatewayListHandler, gatewayUrl } from "@gamerscommunity-dev/gc-msw";
import { CharacterDto } from "@features/characters/dto/character.dto";
import { CharacterListRequestDto } from "@features/characters/dto/character-list-request.dto";
import { CharacterCreateRequestDto } from "@features/characters/dto/character-create-request.dto";
import { GamePostDto } from "@features/guilds/dto/game-post.dto";
import { GuildWallRequestDto } from "@features/guilds/dto/guild-wall-request.dto";
import { GamePostUpdateRequestDto } from "@features/guilds/dto/game-post-update-request.dto";
import { GamePostCreateRequestDto } from "@features/guilds/dto/game-post-create-request.dto";
import { GuildApplicationDto } from "@features/guilds/dto/guild-application.dto";
import { GuildLinkDto, GuildLinkUpdateRequestDto } from "@features/guilds/dto/guild-link.dto";
import { GuildLinkReorderRequestDto } from "@features/guilds/dto/guild-link-reorder-request.dto";
import { GuildLinkCreateRequestDto } from "@features/guilds/dto/guild-link-create-request.dto";
import { GuildSheetDto } from "@features/guilds/dto/guild-sheet.dto";
import { PlayerLinkDto } from "@features/links/dto/player-link.dto";
import { PlayerLinkReorderRequestDto } from "@features/links/dto/player-link-reorder-request.dto";
import { PlayerLinkCreateRequestDto } from "@features/links/dto/player-link-create-request.dto";
import { PlayerMediaCreateRequestDto, PlayerMediaDto, PlayerMediaListRequestDto } from "@gamerscommunity-dev/gc-sdk";
import { PlayerUpdateRequestDto } from "@features/players/dto/player-update-request.dto";
import { http, HttpResponse } from "msw";
import { environment } from "../environments/environment";
import {
    allPlayerSheets,
    buildMockCharacter,
    mockCharacterOptions,
    mockCharacters,
    mockPlayerSheet,
    PLAYER_PUBLIC_ID,
    playerSheetByPublicId,
    toCharacterSummary,
    toPlayerSummary,
} from "./catalog/characters";
import { mockClasses } from "./catalog/classes";
import {
    guildSheetByPublicId,
    mockGuildApplications,
    mockGuildSheet,
    mockGuildSummaries,
    mockGuildWallPosts,
    mockPendingPosts,
} from "./catalog/orgs";
import { pageByCursor } from "./catalog/search-page";
import { mockGuildLinks } from "./catalog/guild-links";
import { mockHomeFeed, mockLfgMessages, mockPostableGuilds, mockRecruitmentMessages } from "./catalog/home-feed";
import { mockPlayerLinks } from "./catalog/links";
import { mockPlayerPictures, mockPlayerStreams, mockPlayerVideos } from "./catalog/media";
import { mockPortraitUrl, personaByPlatformId } from "./catalog/personas";
import { getSessionPersona } from "./catalog/session";

const charactersUrl = gatewayUrl(environment.apiUrl, "worldofwarcraft", "Characters");
const playersUrl = gatewayUrl(environment.apiUrl, "worldofwarcraft", "Players");
const linksUrl = gatewayUrl(environment.apiUrl, "worldofwarcraft", "PlayerLinks");

let characters: CharacterDto[] = [...mockCharacters];

interface CharacterSearchBody {
    query?: string;
    idServer?: number;
    idAlignment?: number;
    idDirection?: number;
    idClass?: number;
    idRace?: number;
    idSpecializationClass?: number;
    minLevel?: number;
    minIlvl?: number;
    mainOnly?: boolean;
    inGuild?: boolean;
    take?: number;
    beforeCreationDate?: string;
    beforePublicId?: string;
}

function hasCharacterFacet(body: CharacterSearchBody): boolean {
    return (
        body.idServer != null ||
        body.idAlignment != null ||
        body.idDirection != null ||
        body.idClass != null ||
        body.idRace != null ||
        body.idSpecializationClass != null ||
        body.minLevel != null ||
        body.minIlvl != null ||
        body.mainOnly === true
    );
}

function matchesCharacter(character: CharacterDto, body: CharacterSearchBody): boolean {
    const needle = body.query?.trim().toLowerCase();
    return (
        (!needle || character.pseudo.toLowerCase().includes(needle)) &&
        (body.idServer == null || character.idServer === body.idServer) &&
        (body.idAlignment == null || character.idAlignment === body.idAlignment) &&
        (body.idDirection == null || character.idDirection === body.idDirection) &&
        (body.idClass == null || character.idClass === body.idClass) &&
        (body.idRace == null || character.idRace === body.idRace) &&
        (body.idSpecializationClass == null || character.idMainSpecializationClass === body.idSpecializationClass) &&
        (body.minLevel == null || character.level >= body.minLevel) &&
        (body.minIlvl == null || character.ilvl >= body.minIlvl) &&
        (body.mainOnly !== true || character.main) &&
        (body.inGuild == null || (body.inGuild ? !!character.guildPublicId : !character.guildPublicId))
    );
}
let player = { ...mockPlayerSheet };

/** `?noSheet` in the URL browses as a logged-in visitor who has no player sheet yet. */
let hasPlayerSheet = !new URLSearchParams(location.search).has("noSheet");

const mediaStore: Record<string, PlayerMediaDto[]> = {
    PlayerPictures: [...mockPlayerPictures],
    PlayerVideos: [...mockPlayerVideos],
    PlayerStreams: [...mockPlayerStreams],
};

const mediaHandlers = Object.keys(mediaStore).flatMap((resource) => {
    const base = gatewayUrl(environment.apiUrl, "worldofwarcraft", resource);
    return [
        http.post(`${base}/actions/List`, async ({ request }) => {
            const body = (await request.json()) as PlayerMediaListRequestDto;
            return HttpResponse.json(
                mediaStore[resource].filter((item) => item.playerPublicId === body.playerPublicId),
            );
        }),
        http.post(`${base}/actions/Create`, async ({ request }) => {
            const body = (await request.json()) as PlayerMediaCreateRequestDto;
            const created: PlayerMediaDto = {
                publicId: crypto.randomUUID(),
                playerPublicId: PLAYER_PUBLIC_ID,
                url: body.url,
                caption: body.caption,
                share: body.share,
                creationDate: new Date().toISOString(),
            };
            mediaStore[resource] = [created, ...mediaStore[resource]];
            return HttpResponse.json(created);
        }),
        http.put(`${base}/:publicId`, async ({ request, params }) => {
            const publicId = params["publicId"] as string;
            const body = (await request.json()) as Partial<PlayerMediaCreateRequestDto>;
            mediaStore[resource] = mediaStore[resource].map((item) =>
                item.publicId === publicId ? { ...item, ...body } : item,
            );
            return HttpResponse.json(mediaStore[resource].find((item) => item.publicId === publicId));
        }),
        http.delete(`${base}/:publicId`, ({ params }) => {
            const publicId = params["publicId"] as string;
            mediaStore[resource] = mediaStore[resource].filter((item) => item.publicId !== publicId);
            return new HttpResponse(null, { status: 204 });
        }),
    ];
});

const guildsUrl = gatewayUrl(environment.apiUrl, "worldofwarcraft", "Guilds");
const guildApplicationsUrl = gatewayUrl(environment.apiUrl, "worldofwarcraft", "GuildApplications");
const gamePostsUrl = gatewayUrl(environment.apiUrl, "worldofwarcraft", "GamePosts");

let guildSheet: GuildSheetDto = { ...mockGuildSheet };
let guildApplications: GuildApplicationDto[] = [...mockGuildApplications];
let wallPosts: GamePostDto[] = [...mockGuildWallPosts];
let pendingPosts: GamePostDto[] = [...mockPendingPosts];

const guildHandlers = [
    http.post(`${guildsUrl}/actions/Search`, async ({ request }) => {
        const body = (await request.json()) as {
            query?: string;
            idServer?: number;
            idAlignment?: number;
            orientation?: string;
            minLevel?: number;
            minMembers?: number;
            take?: number;
            beforeCreationDate?: string;
            beforePublicId?: string;
        };
        const needle = body.query?.trim().toLowerCase();
        const server = mockCharacterOptions.servers.find((item) => item.id === body.idServer)?.entitled;
        const faction = mockCharacterOptions.alignments.find((item) => item.id === body.idAlignment)?.entitled;
        const items = mockGuildSummaries.filter((guild) => {
            const handle = `${guild.entitled}#${guild.discriminator}`.toLowerCase();
            const matchesQuery = !needle || guild.entitled.toLowerCase().includes(needle) || handle.includes(needle);
            return (
                matchesQuery &&
                (!server || guild.serverName === server) &&
                (!faction || guild.alignmentName === faction) &&
                (!body.orientation || guild.orientationName === body.orientation) &&
                (body.minLevel == null || guild.level >= body.minLevel) &&
                (body.minMembers == null || guild.memberCount >= body.minMembers)
            );
        });
        return HttpResponse.json(pageByCursor(items, body));
    }),
    http.post(`${guildsUrl}/actions/ListPostable`, () => HttpResponse.json(mockPostableGuilds)),
    http.get(`${guildsUrl}/:publicId`, ({ params }) => {
        const sheet = guildSheetByPublicId(params["publicId"] as string, guildSheet);
        return sheet ? HttpResponse.json(sheet) : new HttpResponse(null, { status: 404 });
    }),
    http.post(guildsUrl, async ({ request }) => {
        const body = (await request.json()) as { entitled: string };
        guildSheet = { ...guildSheet, entitled: body.entitled, viewerRank: "leader" };
        return HttpResponse.json(guildSheet);
    }),
    http.put(`${guildsUrl}/:publicId`, async ({ request }) => {
        const { orientation, idServer, ...body } = (await request.json()) as Partial<GuildSheetDto> & {
            orientation?: string;
            idServer?: number;
        };
        const serverName =
            idServer != null
                ? (mockCharacterOptions.servers.find((server) => server.id === idServer)?.entitled ??
                  guildSheet.serverName)
                : guildSheet.serverName;
        guildSheet = {
            ...guildSheet,
            ...body,
            ...(idServer != null ? { idServer, serverName } : {}),
            orientationName: orientation ?? guildSheet.orientationName,
        };
        return HttpResponse.json(guildSheet);
    }),
    http.post(`${guildsUrl}/actions/SetRank`, async ({ request }) => {
        const { characterPublicId, rank } = (await request.json()) as { characterPublicId: string; rank: string };
        guildSheet = {
            ...guildSheet,
            members: guildSheet.members.map((member) =>
                member.characterPublicId === characterPublicId ? { ...member, rank } : member,
            ),
        };
        return HttpResponse.json(guildSheet);
    }),
    http.post(`${guildsUrl}/actions/Kick`, async ({ request }) => {
        const { characterPublicId } = (await request.json()) as { characterPublicId: string };
        const members = guildSheet.members.filter((member) => member.characterPublicId !== characterPublicId);
        guildSheet = { ...guildSheet, members, memberCount: members.length };
        return HttpResponse.json(guildSheet);
    }),
    http.post(`${guildsUrl}/actions/TransferLeadership`, async ({ request }) => {
        const { characterPublicId } = (await request.json()) as { characterPublicId: string };
        guildSheet = {
            ...guildSheet,
            viewerRank: "officer",
            members: guildSheet.members.map((member) => ({
                ...member,
                rank:
                    member.characterPublicId === characterPublicId
                        ? "leader"
                        : member.rank === "leader"
                          ? "officer"
                          : member.rank,
            })),
        };
        return HttpResponse.json(guildSheet);
    }),
    http.post(`${guildsUrl}/actions/Leave`, async ({ request }) => {
        const body = (await request.json()) as { guildPublicId: string; characterPublicId: string };
        const members = guildSheet.members.filter((member) => member.characterPublicId !== body.characterPublicId);
        guildSheet = { ...guildSheet, members, memberCount: members.length, viewerRank: null };
        return HttpResponse.json(body);
    }),
    http.post(`${guildsUrl}/actions/Disband`, async ({ request }) => {
        const { guildPublicId } = (await request.json()) as { guildPublicId: string };
        return HttpResponse.json({ publicId: guildPublicId, handle: guildSheet.entitled });
    }),
];

const guildApplicationHandlers = [
    http.post(`${guildApplicationsUrl}/actions/List`, () => HttpResponse.json(guildApplications)),
    http.post(`${guildApplicationsUrl}/actions/ListMine`, () => HttpResponse.json([])),
    http.post(`${guildApplicationsUrl}/actions/Create`, async ({ request }) => {
        const body = (await request.json()) as { characterPublicId: string; message: string };
        const created: GuildApplicationDto = {
            ...mockGuildApplications[0],
            publicId: crypto.randomUUID(),
            characterPublicId: body.characterPublicId,
            message: body.message,
            creationDate: new Date().toISOString(),
        };
        guildSheet = {
            ...guildSheet,
            viewerApplicationStatus: "pending",
            viewerApplicationPublicId: created.publicId,
        };
        return HttpResponse.json(created);
    }),
    http.post(`${guildApplicationsUrl}/actions/Review`, async ({ request }) => {
        const { publicId, accept } = (await request.json()) as { publicId: string; accept: boolean };
        const reviewed = guildApplications.find((item) => item.publicId === publicId) ?? mockGuildApplications[0];
        guildApplications = guildApplications.filter((item) => item.publicId !== publicId);
        return HttpResponse.json({
            ...reviewed,
            status: accept ? "accepted" : "rejected",
            reviewedAt: new Date().toISOString(),
        });
    }),
    http.post(`${guildApplicationsUrl}/actions/Withdraw`, async ({ request }) => {
        const { publicId } = (await request.json()) as { publicId: string };
        guildSheet = { ...guildSheet, viewerApplicationStatus: null, viewerApplicationPublicId: null };
        return HttpResponse.json({ ...mockGuildApplications[0], publicId, status: "withdrawn" });
    }),
];

const gamePostHandlers = [
    http.post(`${gamePostsUrl}/actions/ListGuildWall`, async ({ request }) => {
        const { guildPublicId } = (await request.json()) as GuildWallRequestDto;
        const items = wallPosts.filter((post) => post.guildPublicId === guildPublicId);
        return HttpResponse.json({ items, hasMore: false });
    }),
    http.post(`${gamePostsUrl}/actions/ListPending`, async ({ request }) => {
        const { guildPublicId } = (await request.json()) as GuildWallRequestDto;
        const items = pendingPosts.filter((post) => post.guildPublicId === guildPublicId);
        return HttpResponse.json({ items, hasMore: false });
    }),
    http.post(`${gamePostsUrl}/actions/Create`, async ({ request }) => {
        const body = (await request.json()) as GamePostCreateRequestDto;
        // The mocked visitor leads Guardians, so those posts are published without review.
        const created: GamePostDto = {
            ...mockGuildWallPosts[0],
            publicId: crypto.randomUUID(),
            guildPublicId: body.guildPublicId,
            body: body.body,
            mediaUrl: body.mediaUrl ?? null,
            visibility: body.visibility ?? "member",
            status: "approved",
            creationDate: new Date().toISOString(),
        };
        wallPosts = [created, ...wallPosts];
        return HttpResponse.json(created);
    }),
    http.post(`${gamePostsUrl}/actions/Update`, async ({ request }) => {
        const body = (await request.json()) as GamePostUpdateRequestDto;
        const rewrite = (post: GamePostDto): GamePostDto => ({
            ...post,
            body: body.body,
            mediaUrl: body.mediaUrl ?? null,
            visibility: body.visibility ?? post.visibility,
        });
        const target = [...wallPosts, ...pendingPosts].find((item) => item.publicId === body.publicId);
        if (!target) {
            return new HttpResponse(null, { status: 404 });
        }

        const updated = rewrite(target);
        wallPosts = wallPosts.map((item) => (item.publicId === body.publicId ? updated : item));
        pendingPosts = pendingPosts.map((item) => (item.publicId === body.publicId ? updated : item));
        return HttpResponse.json(updated);
    }),
    http.post(`${gamePostsUrl}/actions/Moderate`, async ({ request }) => {
        const { publicId, approve } = (await request.json()) as { publicId: string; approve: boolean };
        const target = pendingPosts.find((item) => item.publicId === publicId) ?? mockPendingPosts[0];
        pendingPosts = pendingPosts.filter((item) => item.publicId !== publicId);
        const moderated: GamePostDto = {
            ...target,
            status: approve ? "approved" : "rejected",
            moderatedAt: new Date().toISOString(),
        };
        if (approve) {
            wallPosts = [moderated, ...wallPosts];
        }
        return HttpResponse.json(moderated);
    }),
    http.post(`${gamePostsUrl}/actions/Delete`, async ({ request }) => {
        const { publicId } = (await request.json()) as { publicId: string };
        wallPosts = wallPosts.filter((item) => item.publicId !== publicId);
        pendingPosts = pendingPosts.filter((item) => item.publicId !== publicId);
        return HttpResponse.json({ publicId });
    }),
];

const guildLinksUrl = gatewayUrl(environment.apiUrl, "worldofwarcraft", "GuildLinks");

let guildLinks: GuildLinkDto[] = [...mockGuildLinks];

const guildLinkHandlers = [
    http.post(`${guildLinksUrl}/actions/List`, () => HttpResponse.json(guildLinks)),
    http.post(`${guildLinksUrl}/actions/Create`, async ({ request }) => {
        const body = (await request.json()) as GuildLinkCreateRequestDto;
        const created: GuildLinkDto = {
            publicId: crypto.randomUUID(),
            guildPublicId: body.guildPublicId,
            url: body.url,
            label: body.label,
            icon: body.icon,
            position: guildLinks.length,
        };
        guildLinks = [...guildLinks, created];
        return HttpResponse.json(created);
    }),
    http.post(`${guildLinksUrl}/actions/Reorder`, async ({ request }) => {
        const { publicIds } = (await request.json()) as GuildLinkReorderRequestDto;
        guildLinks = guildLinks
            .map((item) => ({ ...item, position: publicIds.indexOf(item.publicId) }))
            .sort((a, b) => a.position - b.position);
        return HttpResponse.json(guildLinks);
    }),
    http.put(`${guildLinksUrl}/:publicId`, async ({ request, params }) => {
        const publicId = params["publicId"] as string;
        const body = (await request.json()) as GuildLinkUpdateRequestDto;
        guildLinks = guildLinks.map((item) => (item.publicId === publicId ? { ...item, ...body } : item));
        return HttpResponse.json(guildLinks.find((item) => item.publicId === publicId));
    }),
    http.delete(`${guildLinksUrl}/:publicId`, ({ params }) => {
        const publicId = params["publicId"] as string;
        guildLinks = guildLinks.filter((item) => item.publicId !== publicId);
        return new HttpResponse(null, { status: 204 });
    }),
];

let links: PlayerLinkDto[] = [...mockPlayerLinks];

const linkHandlers = [
    http.post(`${linksUrl}/actions/List`, () => HttpResponse.json(links)),
    http.post(`${linksUrl}/actions/Create`, async ({ request }) => {
        const body = (await request.json()) as PlayerLinkCreateRequestDto;
        const created: PlayerLinkDto = {
            publicId: crypto.randomUUID(),
            playerPublicId: PLAYER_PUBLIC_ID,
            url: body.url,
            label: body.label,
            icon: body.icon,
            position: links.length,
        };
        links = [...links, created];
        return HttpResponse.json(created);
    }),
    http.post(`${linksUrl}/actions/Reorder`, async ({ request }) => {
        const { publicIds } = (await request.json()) as PlayerLinkReorderRequestDto;
        links = links
            .map((item) => ({ ...item, position: publicIds.indexOf(item.publicId) }))
            .sort((a, b) => a.position - b.position);
        return HttpResponse.json(links);
    }),
    http.put(`${linksUrl}/:publicId`, async ({ request, params }) => {
        const publicId = params["publicId"] as string;
        const body = (await request.json()) as Partial<PlayerLinkCreateRequestDto>;
        links = links.map((item) => (item.publicId === publicId ? { ...item, ...body } : item));
        return HttpResponse.json(links.find((item) => item.publicId === publicId));
    }),
    http.delete(`${linksUrl}/:publicId`, ({ params }) => {
        const publicId = params["publicId"] as string;
        links = links.filter((item) => item.publicId !== publicId);
        return new HttpResponse(null, { status: 204 });
    }),
];

export const handlers = [
    ...mediaHandlers,
    ...linkHandlers,
    ...guildLinkHandlers,
    ...guildHandlers,
    ...guildApplicationHandlers,
    ...gamePostHandlers,
    createGatewayListHandler({
        apiUrl: environment.apiUrl,
        microservice: "worldofwarcraft",
        resource: "Classes",
        data: mockClasses,
    }),
    http.post(gatewayUrl(environment.apiUrl, "worldofwarcraft", "HomeFeed", "actions", "Get"), () =>
        HttpResponse.json(mockHomeFeed),
    ),
    http.post(
        gatewayUrl(environment.apiUrl, "worldofwarcraft", "LfgAds", "actions", "ListRecent"),
        async ({ request }) => {
            const { kind } = (await request.json()) as { kind?: string };
            return HttpResponse.json(kind === "recruit" ? mockRecruitmentMessages : mockLfgMessages);
        },
    ),
    http.post(gatewayUrl(environment.apiUrl, "worldofwarcraft", "LfgAds", "actions", "ListBefore"), () =>
        HttpResponse.json([]),
    ),
    http.post(gatewayUrl(environment.apiUrl, "worldofwarcraft", "LfgAds", "actions", "Delete"), async ({ request }) =>
        HttpResponse.json(await request.json()),
    ),
    http.post(gatewayUrl(environment.apiUrl, "worldofwarcraft", "LfgAds", "actions", "Report"), async ({ request }) =>
        HttpResponse.json(await request.json()),
    ),
    http.post(gatewayUrl(environment.apiUrl, "worldofwarcraft", "LfgAds", "actions", "Create"), async ({ request }) => {
        const body = (await request.json()) as { body: string; guildPublicId?: string };
        if (body.body.includes("://")) {
            return HttpResponse.json({ Code: "MESSAGE_LINK" }, { status: 500 });
        }
        const template = body.guildPublicId ? mockRecruitmentMessages[0] : mockLfgMessages[0];
        const summary = mockGuildSummaries.find((guild) => guild.publicId === body.guildPublicId);
        return HttpResponse.json({
            ...template,
            publicId: crypto.randomUUID(),
            body: body.body,
            creationDate: new Date().toISOString(),
            guildPublicId: body.guildPublicId ?? template.guildPublicId,
            guildName: summary?.entitled ?? template.guildName,
            guildDiscriminator: summary?.discriminator ?? template.guildDiscriminator,
            guildCrest: summary?.crest ?? template.guildCrest,
        });
    }),
    http.get(`${environment.apiUrl}/gateway/availability`, () =>
        HttpResponse.json({
            items: [
                { id: "platform", available: true },
                { id: "worldofwarcraft", available: true },
                { id: "othergame", available: true },
            ],
        }),
    ),
    http.get(`${environment.apiUrl}/platform/games`, () =>
        HttpResponse.json([
            {
                id: 1,
                title: "World Of Warcraft",
                urlValue: "/world-of-warcraft",
                logoUrl: `${location.origin}/favicon.png`,
                front: { url: location.origin },
            },
            {
                id: 2,
                title: "Other Game",
                urlValue: "/other-game",
                logoUrl: `${location.origin}/favicon.png`,
                front: { url: location.origin },
            },
        ]),
    ),
    http.post(gatewayUrl(environment.apiUrl, "othergame", "Players", "actions", "Resolve"), () =>
        HttpResponse.json({
            hasSheet: true,
            playerPublicId: mockPlayerSheet.publicId,
        }),
    ),
    http.post(gatewayUrl(environment.apiUrl, "worldofwarcraft", "Players", "actions", "Resolve"), () =>
        HttpResponse.json({
            playerPublicId: hasPlayerSheet ? mockPlayerSheet.publicId : null,
            hasSheet: hasPlayerSheet,
        }),
    ),
    http.post(gatewayUrl(environment.apiUrl, "worldofwarcraft", "Players", "actions", "Load"), () => {
        hasPlayerSheet = true;
        return HttpResponse.json(mockPlayerSheet);
    }),
    http.get(`${playersUrl}/:publicId`, ({ params }) => {
        const sheet = playerSheetByPublicId(params["publicId"] as string, {
            ...player,
            characterCount: characters.length,
        });
        return sheet ? HttpResponse.json(sheet) : new HttpResponse(null, { status: 404 });
    }),
    http.put(`${playersUrl}/:publicId`, async ({ request }) => {
        const body = (await request.json()) as PlayerUpdateRequestDto;
        player = { ...player, ...body };
        return HttpResponse.json({ ...player, characterCount: characters.length });
    }),
    http.post(
        gatewayUrl(environment.apiUrl, "worldofwarcraft", "Characters", "actions", "List"),
        async ({ request }) => {
            const { playerPublicId } = (await request.json()) as CharacterListRequestDto;
            return HttpResponse.json(characters.filter((item) => item.playerPublicId === playerPublicId));
        },
    ),
    http.post(gatewayUrl(environment.apiUrl, "worldofwarcraft", "Characters", "actions", "Options"), () =>
        HttpResponse.json(mockCharacterOptions),
    ),
    http.post(
        gatewayUrl(environment.apiUrl, "worldofwarcraft", "Characters", "actions", "Search"),
        async ({ request }) => {
            const body = (await request.json()) as CharacterSearchBody;
            const items = characters.filter((character) => matchesCharacter(character, body)).map(toCharacterSummary);
            return HttpResponse.json(pageByCursor(items, body));
        },
    ),
    http.post(
        gatewayUrl(environment.apiUrl, "worldofwarcraft", "Players", "actions", "Search"),
        async ({ request }) => {
            const body = (await request.json()) as CharacterSearchBody;
            const needle = body.query?.trim().toLowerCase().split("#")[0];
            const narrowed = hasCharacterFacet(body);
            const items = allPlayerSheets(player)
                .map(toPlayerSummary)
                .filter((item) => {
                    const matchesQuery = !needle || item.nickname.toLowerCase().includes(needle);
                    if (!matchesQuery) {
                        return false;
                    }
                    const owned = characters.filter((character) => character.playerPublicId === item.publicId);
                    if (!narrowed && body.inGuild == null) {
                        return true;
                    }
                    if (body.inGuild === false) {
                        const guildless = owned.filter((character) => !character.guildPublicId);
                        return guildless.some((character) =>
                            matchesCharacter(character, { ...body, inGuild: undefined, query: undefined }),
                        );
                    }
                    return owned.some((character) => matchesCharacter(character, { ...body, query: undefined }));
                });
            return HttpResponse.json(pageByCursor(items, body));
        },
    ),
    http.post(
        gatewayUrl(environment.apiUrl, "worldofwarcraft", "Characters", "actions", "Create"),
        async ({ request }) => {
            const body = (await request.json()) as CharacterCreateRequestDto;
            const created = buildMockCharacter(body, crypto.randomUUID());
            characters = created.main ? characters.map((item) => ({ ...item, main: false })) : characters;
            characters = [...characters, created];
            return HttpResponse.json(created);
        },
    ),
    http.put(`${charactersUrl}/:publicId`, async ({ request, params }) => {
        const publicId = params["publicId"] as string;
        const body = (await request.json()) as CharacterCreateRequestDto;
        const updated = { ...buildMockCharacter(body, publicId) };
        characters = characters.map((item) => (item.publicId === publicId ? updated : item));
        if (updated.main) {
            characters = characters.map((item) => (item.publicId === publicId ? item : { ...item, main: false }));
        }
        return HttpResponse.json(updated);
    }),
    http.delete(`${charactersUrl}/:publicId`, ({ params }) => {
        const publicId = params["publicId"] as string;
        characters = characters.filter((item) => item.publicId !== publicId);
        return new HttpResponse(null, { status: 204 });
    }),
    http.post(gatewayUrl(environment.apiUrl, "platform", "users", "actions", "Touch"), () => {
        const session = getSessionPersona();
        return HttpResponse.json({
            id: 1,
            publicId: session.platformUserPublicId,
            nickname: session.nickname,
            discriminator: session.discriminator,
            avatarUrl: mockPortraitUrl(session.nickname),
            siteRoles: new URLSearchParams(location.search).has("moderator") ? ["moderator"] : [],
            activeMute: null,
        });
    }),
    http.get(`${gatewayUrl(environment.apiUrl, "platform", "users")}/:publicId`, ({ params }) => {
        const publicId = params["publicId"] as string;
        const persona = personaByPlatformId(publicId);
        return HttpResponse.json({
            publicId,
            nickname: persona?.nickname ?? "Player",
            discriminator: persona?.discriminator ?? "0000",
            avatarUrl: mockPortraitUrl(persona?.nickname ?? publicId),
        });
    }),
];
