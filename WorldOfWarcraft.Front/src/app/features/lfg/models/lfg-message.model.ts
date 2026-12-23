import { LfgMessageDto } from "@features/lfg/dto/lfg-message.dto";
import { GuildCrest } from "@shared/models/guild-crest";

const EMPTY_GUID = "00000000-0000-0000-0000-000000000000";

export type LfgKind = "lfg" | "recruit";

export const LFG_KIND_PLAYER: LfgKind = "lfg";
export const LFG_KIND_RECRUITMENT: LfgKind = "recruit";

export class LfgMessage {
    public constructor(
        public publicId: string,
        public kind: string,
        public body: string,
        public senderNickname: string,
        public senderDiscriminator: string,
        public creationDate: Date,
        public expiresAt: Date,
        public playerPublicId: string,
        public platformUserPublicId: string,
        public senderAvatarUrl: string,
        public guildPublicId: string | null,
        public guildName: string | null,
        public guildDiscriminator: string | null,
        public guildCrest: GuildCrest | null,
        public serverName: string | null,
        public directionName: string | null,
        public isDeleted = false,
    ) {}

    public static fromDto(dto: LfgMessageDto): LfgMessage {
        return new LfgMessage(
            dto.publicId,
            dto.kind,
            dto.body,
            dto.senderNickname,
            dto.senderDiscriminator,
            new Date(dto.creationDate),
            new Date(dto.expiresAt),
            dto.playerPublicId,
            dto.platformUserPublicId,
            dto.senderAvatarUrl ?? "",
            dto.guildPublicId ?? null,
            dto.guildName ?? null,
            dto.guildDiscriminator ?? null,
            dto.guildCrest ? GuildCrest.fromDto(dto.guildCrest) : null,
            dto.serverName ?? null,
            dto.directionName ?? null,
            dto.isDeleted ?? false,
        );
    }

    public isGuildAd(): boolean {
        return this.kind === LFG_KIND_RECRUITMENT && !!this.guildPublicId;
    }

    /**
     * Guild ads are displayed under the guild handle; the author stays reachable through
     * {@link playerPublicId} for moderation.
     */
    public handleLabel(): string {
        return this.isGuildAd()
            ? `${this.guildName}#${this.guildDiscriminator}`
            : `${this.senderNickname}#${this.senderDiscriminator}`;
    }

    /** The same place in the thread, with nothing left to read. Its author still waits for the cooldown. */
    public asDeleted(): LfgMessage {
        return Object.assign(Object.create(LfgMessage.prototype) as LfgMessage, this, { body: "", isDeleted: true });
    }

    public initial(): string {
        return this.handleLabel().charAt(0);
    }

    public hasPlatformProfile(): boolean {
        return !!this.platformUserPublicId && this.platformUserPublicId !== EMPTY_GUID;
    }

    public isMine(sessionPublicId: string | null | undefined, playerPublicId?: string | null): boolean {
        if (playerPublicId && this.playerPublicId === playerPublicId) {
            return true;
        }
        return !!sessionPublicId && this.hasPlatformProfile() && this.platformUserPublicId === sessionPublicId;
    }
}
