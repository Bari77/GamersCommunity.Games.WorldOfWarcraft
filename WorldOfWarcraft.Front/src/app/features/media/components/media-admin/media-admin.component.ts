import { Component, input } from "@angular/core";
import { PlayerMediaKind } from "@gamerscommunity-dev/gc-sdk";
import { PlayerMediaAdminComponent, PlayerMediaAdminLabels } from "@gamerscommunity-dev/gc-widgets";

@Component({
    standalone: true,
    selector: "wow-media-admin",
    imports: [PlayerMediaAdminComponent],
    templateUrl: "./media-admin.component.html",
    styleUrl: "./media-admin.component.scss",
})
export class MediaAdminComponent {
    public readonly playerPublicId = input.required<string>();
    public readonly kind = input.required<PlayerMediaKind>();

    protected readonly labels: PlayerMediaAdminLabels = {
        captionPlaceholder: $localize`:@@wow.media.caption:Caption`,
        share: $localize`:@@wow.media.share:Public`,
        add: $localize`:@@wow.media.add:Add`,
        remove: $localize`:@@wow.media.remove:Delete`,
        empty: $localize`:@@wow.media.admin.empty:Nothing here yet. Add your first entry above.`,
        errorUrl: $localize`:@@wow.media.error.url:Enter a full http(s) address.`,
        errorTooMany: $localize`:@@wow.media.error.tooMany:You reached the maximum number of entries.`,
        errorUnknown: $localize`:@@wow.media.error.unknown:This entry could not be saved.`,
        urlPlaceholderPhoto: "https://… image address",
        urlPlaceholderVideo: "https://… YouTube, Twitch or Vimeo address",
        urlPlaceholderStream: "https://twitch.tv/your-channel",
    };
}
