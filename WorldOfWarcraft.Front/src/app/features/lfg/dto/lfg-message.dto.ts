export interface LfgMessageDto {
    publicId: string;
    kind: string;
    body: string;
    senderNickname: string;
    senderDiscriminator: string;
    creationDate: string;
    expiresAt: string;
    /** Such a message comes without its text or its author. */
    isDeleted?: boolean;
    playerPublicId: string;
    platformUserPublicId: string;
    senderAvatarUrl?: string;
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
