import { LfgAdDto } from "@gamerscommunity-dev/gc-widgets";

export interface LfgMessageDto extends LfgAdDto {
    guildPublicId?: string | null;
    guildName?: string | null;
    guildDiscriminator?: string | null;
    guildCrest?: {
        emblem: number;
        emblemColor: string;
        border: number;
        borderColor: string;
        backgroundColor: string;
        faction?: string | null;
    } | null;
    serverName?: string | null;
    directionName?: string | null;
}
