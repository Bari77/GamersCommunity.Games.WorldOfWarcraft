import { EmbedLabels } from "@gamerscommunity-dev/gc-widgets";

/** Texts shown before a video of another site loads. */
export function embedLabels(): EmbedLabels {
    return {
        heading: $localize`:@@wow.embed.heading:{provider} video`,
        notice: $localize`:@@wow.embed.notice:Playing it sends your IP address to {provider}, which may set trackers.`,
        policy: $localize`:@@wow.embed.policy:Its rules`,
        play: $localize`:@@wow.embed.play:Play the video`,
        always: $localize`:@@wow.embed.always:Always load {provider} on this device`,
        askAgain: $localize`:@@wow.embed.askAgain:Ask again before loading {provider}`,
    };
}
