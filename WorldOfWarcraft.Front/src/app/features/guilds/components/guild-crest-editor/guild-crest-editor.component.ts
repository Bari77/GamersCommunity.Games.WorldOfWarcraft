import { Component, computed, input, output, resource } from "@angular/core";
import { SkeletonComponent } from "@gamerscommunity-dev/gc-ui";
import { CREST_BORDER_COUNT, CREST_EMBLEM_COUNT, GuildCrest } from "@shared/models/guild-crest";
import { GuildCrestComponent } from "@shared/components/guild-crest/guild-crest.component";
import { ResourceUtils } from "@shared/utils/resource.utils";
import { environment } from "environments/environment";
import { CrestArt } from "./crest-art.model";
import { CrestPart } from "./crest-part.model";

/** Every shape in one file (scripts/fetch-wow-crests.mjs): one request each would hit the rate limit of the server. */
const ART_URL = `${environment.assetsUrl}/wow-crests/parts.json`;

const parts = (images: string[] | undefined, count: number): CrestPart[] =>
    Array.from({ length: count }, (_, index) => ({ index, art: images?.[index] ? `url(${images[index]})` : "none" }));

/** Tabard designer: picks the two shapes and the three colours the crest is made of. */
@Component({
    standalone: true,
    selector: "wow-guild-crest-editor",
    imports: [GuildCrestComponent, SkeletonComponent],
    templateUrl: "./guild-crest-editor.component.html",
    styleUrl: "./guild-crest-editor.component.scss",
})
export class GuildCrestEditorComponent {
    public readonly crest = input.required<GuildCrest>();

    public readonly changed = output<GuildCrest>();

    protected readonly loading = computed(() => ResourceUtils.isPending(this.art));
    protected readonly emblems = computed(() => parts(this.images()?.emblems, CREST_EMBLEM_COUNT));
    protected readonly borders = computed(() => parts(this.images()?.borders, CREST_BORDER_COUNT));

    protected readonly emblemLabel = $localize`:@@wow.guild.crest.emblemOption:Emblem`;
    protected readonly borderLabel = $localize`:@@wow.guild.crest.borderOption:Border`;

    private readonly art = resource({
        loader: async ({ abortSignal }): Promise<CrestArt> => {
            const response = await fetch(ART_URL, { signal: abortSignal });
            if (!response.ok) {
                throw new Error(`${response.status} ${ART_URL}`);
            }
            return (await response.json()) as CrestArt;
        },
    });

    private readonly images = computed(() => (this.art.hasValue() ? this.art.value() : undefined));

    protected pick(changes: Partial<{ emblem: number; border: number }>): void {
        this.changed.emit(this.crest().with(changes));
    }

    protected recolor(part: "emblemColor" | "borderColor" | "backgroundColor", value: string): void {
        this.changed.emit(this.crest().with({ [part]: value }));
    }
}
