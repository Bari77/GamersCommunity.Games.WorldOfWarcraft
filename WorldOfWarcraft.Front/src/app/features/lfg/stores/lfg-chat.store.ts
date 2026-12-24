import { inject, Injectable } from "@angular/core";
import { PlatformSession } from "@gamerscommunity-dev/gc-sdk";
import { LfgChatMessage, LfgChatPosterOption, LfgChatStore as GcLfgChatStore } from "@gamerscommunity-dev/gc-widgets";
import { WOW_GAME_URL } from "@core/constants/game.constants";
import { PlatformAvatarStore } from "@core/stores/platform-avatar.store";
import { CreateLfgMessageRequestDto } from "@features/lfg/dto/create-lfg-message-request.dto";
import { LFG_KIND_RECRUITMENT, LfgMessage } from "@features/lfg/models/lfg-message.model";
import { LfgChatService } from "@features/lfg/services/lfg-chat.service";
import { LfgRealtimeService } from "@features/lfg/services/lfg-realtime.service";
import { PostableGuildsService } from "@features/lfg/services/postable-guilds.service";
import { firstValueFrom } from "rxjs";

/** Public chat where players look for a group, and where guilds recruit. */
@Injectable()
export class LfgChatStore extends GcLfgChatStore<LfgMessage, CreateLfgMessageRequestDto> {
    protected readonly ads = inject(LfgChatService);
    protected readonly realtime = inject(LfgRealtimeService);
    protected readonly groupKind = LFG_KIND_RECRUITMENT;

    private readonly guilds = inject(PostableGuildsService);
    private readonly avatars = inject(PlatformAvatarStore);

    protected async listPosters(): Promise<LfgChatPosterOption[]> {
        const guilds = await firstValueFrom(this.guilds.listPostable());
        return guilds.map((guild) => ({ publicId: guild.publicId, handleLabel: guild.handleLabel() }));
    }

    protected createRequest(
        body: string,
        guildPublicId: string | null,
        session: PlatformSession,
    ): CreateLfgMessageRequestDto {
        return {
            body,
            platformUserId: session.id,
            platformUserPublicId: session.publicId,
            ...(guildPublicId ? { guildPublicId } : {}),
        };
    }

    protected present(ad: LfgMessage): Pick<LfgChatMessage, "avatarUrl" | "senderLink" | "context"> {
        return { avatarUrl: this.avatarOf(ad), senderLink: this.linkOf(ad), context: ad };
    }

    protected override onSession(session: PlatformSession): void {
        if (session.avatarUrl && session.publicId) {
            this.avatars.remember(session.publicId, session.avatarUrl);
        }
    }

    protected override async onPageLoaded(ads: LfgMessage[]): Promise<void> {
        await this.avatars.prefetchPublicIds(
            ads.filter((ad) => ad.hasPlatformProfile()).map((ad) => ad.platformUserPublicId),
        );
    }

    protected override onAdded(ad: LfgMessage): void {
        if (!ad.hasPlatformProfile()) {
            return;
        }
        if (ad.senderAvatarUrl) {
            this.avatars.remember(ad.platformUserPublicId, ad.senderAvatarUrl);
        } else {
            void this.avatars.ensure(ad.platformUserPublicId);
        }
    }

    private avatarOf(ad: LfgMessage): string | null {
        if (ad.isGuildAd()) {
            return null;
        }
        const session = this.session();
        const url = this.avatars.urlFor(ad.platformUserPublicId, {
            sessionPublicId: session?.publicId,
            sessionAvatarUrl: session?.avatarUrl,
            fallbackUrl: ad.senderAvatarUrl,
        });
        return url || null;
    }

    private linkOf(ad: LfgMessage): string[] | null {
        if (ad.isGuildAd() && ad.guildPublicId) {
            return [`${WOW_GAME_URL}/guilds`, ad.guildPublicId];
        }
        return ad.playerPublicId ? [`${WOW_GAME_URL}/players`, ad.playerPublicId] : null;
    }
}
