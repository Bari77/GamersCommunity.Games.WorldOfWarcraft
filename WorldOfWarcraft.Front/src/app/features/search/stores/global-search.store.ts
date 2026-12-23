import { computed, inject, Injectable } from "@angular/core";
import { ScopedSearchStore } from "@gamerscommunity-dev/gc-sdk";
import { CharacterSearchRequestDto } from "@features/characters/dto/character-search-request.dto";
import { CharactersService } from "@features/characters/services/characters.service";
import { GuildSearchRequestDto } from "@features/guilds/dto/guild-search-request.dto";
import { GuildsService } from "@features/guilds/services/guilds.service";
import { SearchCriteria } from "../models/search-criteria.model";

export type SearchScope = "all" | "guilds" | "characters";
export const EMPTY_CRITERIA: SearchCriteria = {
    query: "",
    scope: "all",
    idServer: null,
    idAlignment: null,
    idClass: null,
    idRace: null,
    idDirection: null,
    idSpecializationClass: null,
    minLevel: null,
    minIlvl: null,
    orientation: null,
    minMembers: null,
    mainOnly: false,
    inGuild: null,
};

/** Search across guilds and characters, one tab per type. */
@Injectable()
export class GlobalSearchStore extends ScopedSearchStore<Exclude<SearchScope, "all">, SearchCriteria> {
    public readonly guilds = this.source("guilds", (criteria, page) =>
        this.guildsService.search({ ...this.guildRequest(criteria), ...page }),
    );

    public readonly characters = this.source("characters", (criteria, page) =>
        this.charactersService.search({ ...this.characterRequest(criteria), ...page }),
    );

    /**
     * The single guild answering a handle search, which is what typing `Name#1234` asks for.
     * Characters carry no discriminator, so they never shortcut.
     */
    public readonly handleMatch = computed<string | null>(() => {
        const criteria = this.criteria();
        if (criteria.scope !== "all" || !criteria.query.includes("#")) {
            return null;
        }

        const guilds = this.guilds();
        return guilds.length === 1 ? guilds[0].publicId : null;
    });

    private readonly charactersService = inject(CharactersService);
    private readonly guildsService = inject(GuildsService);

    public constructor() {
        super(EMPTY_CRITERIA);
    }

    private guildRequest(criteria: SearchCriteria): GuildSearchRequestDto {
        const query = criteria.query.trim();
        return {
            ...(query ? { query } : {}),
            ...(criteria.idServer !== null ? { idServer: criteria.idServer } : {}),
            ...(criteria.idAlignment !== null ? { idAlignment: criteria.idAlignment } : {}),
            ...(criteria.orientation ? { orientation: criteria.orientation } : {}),
            ...(criteria.minLevel !== null ? { minLevel: criteria.minLevel } : {}),
            ...(criteria.minMembers !== null ? { minMembers: criteria.minMembers } : {}),
        };
    }

    private characterRequest(criteria: SearchCriteria): CharacterSearchRequestDto {
        const query = criteria.query.trim();
        return {
            ...(query ? { query } : {}),
            ...(criteria.idServer !== null ? { idServer: criteria.idServer } : {}),
            ...(criteria.idAlignment !== null ? { idAlignment: criteria.idAlignment } : {}),
            ...(criteria.idClass !== null ? { idClass: criteria.idClass } : {}),
            ...(criteria.idRace !== null ? { idRace: criteria.idRace } : {}),
            ...(criteria.idDirection !== null ? { idDirection: criteria.idDirection } : {}),
            ...(criteria.idSpecializationClass !== null
                ? { idSpecializationClass: criteria.idSpecializationClass }
                : {}),
            ...(criteria.minLevel !== null ? { minLevel: criteria.minLevel } : {}),
            ...(criteria.minIlvl !== null ? { minIlvl: criteria.minIlvl } : {}),
            ...(criteria.mainOnly ? { mainOnly: true } : {}),
            ...(criteria.inGuild !== null ? { inGuild: criteria.inGuild } : {}),
        };
    }
}
