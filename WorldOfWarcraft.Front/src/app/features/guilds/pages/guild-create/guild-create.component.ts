import { Component, computed, inject, input, resource, signal } from "@angular/core";
import { Router, RouterLink } from "@angular/router";
import { SkeletonTextComponent } from "@gamerscommunity-dev/gc-ui";
import { WOW_GAME_URL } from "@core/constants/game.constants";
import { GameMembershipStore } from "@core/stores/game-membership.store";
import { CharactersService } from "@features/characters/services/characters.service";
import { GuildCreateFormComponent } from "@features/guilds/components/guild-create-form/guild-create-form.component";
import { GuildCreateRequestDto } from "@features/guilds/dto/guild-create-request.dto";
import { GuildsService } from "@features/guilds/services/guilds.service";
import { NbButtonModule, NbCardModule, NbToastrService } from "@nebular/theme";
import { CreateSheetWallComponent } from "@shared/components/create-sheet-wall/create-sheet-wall.component";
import { ResourceUtils } from "@shared/utils/resource.utils";
import { firstValueFrom } from "rxjs";

/** Founding a guild has its own address, so every entry point leads to the same place. */
@Component({
    standalone: true,
    selector: "wow-guild-create",
    imports: [
        RouterLink,
        NbButtonModule,
        NbCardModule,
        SkeletonTextComponent,
        CreateSheetWallComponent,
        GuildCreateFormComponent,
    ],
    templateUrl: "./guild-create.component.html",
    styleUrl: "./guild-create.component.scss",
})
export class GuildCreateComponent {
    /** `?character=` of the card the visitor came from. */
    public readonly character = input<string>();

    protected readonly membership = inject(GameMembershipStore);

    protected readonly sheetLink = `${WOW_GAME_URL}/sheet`;
    protected readonly sheetWallMessage = $localize`:@@wow.guild.directory.sheetWall:Create your player profile to found a guild or apply to one.`;

    protected readonly saving = signal(false);
    protected readonly errorCode = signal<string | null>(null);

    protected readonly myCharacters = resource({
        params: () => this.membership.playerPublicId() ?? undefined,
        loader: ({ params }) => firstValueFrom(this.characters.listByPlayer(params)),
    });

    protected readonly loading = computed(
        () => this.membership.loading() || ResourceUtils.isPending(this.myCharacters),
    );

    protected readonly charactersFailed = computed(() => this.myCharacters.status() === "error");
    protected readonly noCharacter = computed(() => this.ownCharacters().length === 0);
    protected readonly candidates = computed(() =>
        this.ownCharacters().filter((character) => character.guildPublicId === null),
    );

    private readonly ownCharacters = computed(() => (this.myCharacters.hasValue() ? this.myCharacters.value() : []));

    private readonly characters = inject(CharactersService);
    private readonly guilds = inject(GuildsService);
    private readonly router = inject(Router);
    private readonly toastr = inject(NbToastrService);

    protected async onCreate(request: GuildCreateRequestDto): Promise<void> {
        this.saving.set(true);
        this.errorCode.set(null);
        try {
            const sheet = await firstValueFrom(this.guilds.create(request));
            this.toastr.success(
                $localize`:@@wow.guild.create.doneHint:Use the Edit button to design its crest.`,
                $localize`:@@wow.guild.create.done:Your guild is founded`,
            );
            // The form is done with: going back must not offer to found the same guild again.
            await this.router.navigate([`${WOW_GAME_URL}/guilds`, sheet.publicId], { replaceUrl: true });
        } catch (err: unknown) {
            this.errorCode.set((err as { error?: { Code?: string } })?.error?.Code ?? "UNKNOWN");
        } finally {
            this.saving.set(false);
        }
    }
}
