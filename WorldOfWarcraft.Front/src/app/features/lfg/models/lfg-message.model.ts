import { LfgAd } from "@gamerscommunity-dev/gc-widgets";
import { LfgMessageDto } from "@features/lfg/dto/lfg-message.dto";
import { GuildCrest } from "@shared/models/guild-crest";

export type LfgKind = "lfg" | "recruit";

export const LFG_KIND_PLAYER: LfgKind = "lfg";
export const LFG_KIND_RECRUITMENT: LfgKind = "recruit";

export class LfgMessage extends LfgAd {
    public readonly guildPublicId: string | null;
    public readonly guildName: string | null;
    public readonly guildDiscriminator: string | null;
    public readonly guildCrest: GuildCrest | null;
    public readonly serverName: string | null;
    public readonly directionName: string | null;

    private constructor(dto: LfgMessageDto) {
        super(dto);
        this.guildPublicId = dto.guildPublicId ?? null;
        this.guildName = dto.guildName ?? null;
        this.guildDiscriminator = dto.guildDiscriminator ?? null;
        this.guildCrest = dto.guildCrest ? GuildCrest.fromDto(dto.guildCrest) : null;
        this.serverName = dto.serverName ?? null;
        this.directionName = dto.directionName ?? null;
    }

    public static fromDto(dto: LfgMessageDto): LfgMessage {
        return new LfgMessage(dto);
    }

    public isGuildAd(): boolean {
        return this.kind === LFG_KIND_RECRUITMENT && !!this.guildPublicId;
    }

    protected groupHandle(): string | null {
        return this.isGuildAd() ? `${this.guildName}#${this.guildDiscriminator}` : null;
    }
}
