import { Component, computed, input, linkedSignal, output, signal } from "@angular/core";
import { FormsModule } from "@angular/forms";
import { Character } from "@features/characters/models/character.model";
import { GuildCreateRequestDto } from "@features/guilds/dto/guild-create-request.dto";
import {
    GUILD_ORIENTATION_OPTIONS,
    GUILD_ORIENTATION_PVE,
    guildOrientationLabel,
} from "@features/guilds/models/guild-orientation";
import { isRichHtmlBlank, RichEditorComponent } from "@gamerscommunity-dev/gc-ui";
import { NbButtonModule, NbInputModule } from "@nebular/theme";
import { GuildCrestComponent } from "@shared/components/guild-crest/guild-crest.component";
import { WowIconComponent } from "@shared/components/wow-icon/wow-icon.component";
import { GuildCrest } from "@shared/models/guild-crest";
import { GameTermPipe } from "@shared/pipes/game-term.pipe";

/** Same bounds as the microservice. */
const NAME_MIN_LENGTH = 3;
const NAME_MAX_LENGTH = 50;

@Component({
    standalone: true,
    selector: "wow-guild-create-form",
    imports: [
        FormsModule,
        GameTermPipe,
        GuildCrestComponent,
        RichEditorComponent,
        NbButtonModule,
        NbInputModule,
        WowIconComponent,
    ],
    templateUrl: "./guild-create-form.component.html",
    styleUrl: "./guild-create-form.component.scss",
})
export class GuildCreateFormComponent {
    /** Characters free to found a guild, i.e. the caller's own characters without a membership. */
    public readonly candidates = input.required<Character[]>();

    /** Character the visitor came here to found with, arriving from its card. */
    public readonly founder = input<string | null>(null);

    public readonly saving = input(false);
    public readonly errorCode = input<string | null>(null);

    public readonly create = output<GuildCreateRequestDto>();

    protected readonly nameMinLength = NAME_MIN_LENGTH;
    protected readonly nameMaxLength = NAME_MAX_LENGTH;
    protected readonly namePlaceholder = $localize`:@@wow.guild.form.name:Guild name`;
    protected readonly sentencePlaceholder = $localize`:@@wow.guild.form.sentencePlaceholder:Guild catchphrase…`;
    protected readonly orientationOptions = GUILD_ORIENTATION_OPTIONS;

    protected readonly entitled = signal("");
    protected readonly sentence = signal("");
    protected readonly orientation = signal(GUILD_ORIENTATION_PVE);

    /** Starts on the requested character, else on the main one, so the form is ready to submit. */
    protected readonly founderPublicId = linkedSignal(() => {
        const candidates = this.candidates();
        const preferred =
            candidates.find((character) => character.publicId === this.founder()) ??
            candidates.find((character) => character.main) ??
            candidates[0];
        return preferred?.publicId ?? null;
    });

    protected readonly founderCharacter = computed(() =>
        this.candidates().find((character) => character.publicId === this.founderPublicId()),
    );

    protected readonly orientationLabel = computed(() => guildOrientationLabel(this.orientation()));

    /** The tabard every new guild starts with, in the colours of the founder's faction. */
    protected readonly crest = computed(() =>
        GuildCrest.fromDto(null).with({ faction: this.founderCharacter()?.alignmentName ?? null }),
    );

    protected readonly canSave = computed(
        () => !this.saving() && this.entitled().trim().length >= NAME_MIN_LENGTH && this.founderPublicId() !== null,
    );

    protected submit(): void {
        const founderCharacterPublicId = this.founderPublicId();
        if (!this.canSave() || founderCharacterPublicId === null) {
            return;
        }

        this.create.emit({
            entitled: this.entitled().trim(),
            founderCharacterPublicId,
            sentence: isRichHtmlBlank(this.sentence()) ? null : this.sentence(),
            orientation: this.orientation(),
        });
    }
}
