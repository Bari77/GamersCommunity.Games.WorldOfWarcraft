import { Component, computed, input, output } from "@angular/core";
import { PresentationComponent, PresentationLabels } from "@gamerscommunity-dev/gc-widgets";

@Component({
    standalone: true,
    selector: "wow-player-presentation",
    imports: [PresentationComponent],
    templateUrl: "./player-presentation.component.html",
})
export class PlayerPresentationComponent {
    public readonly text = input<string | null>(null);
    public readonly editing = input(false);
    public readonly saving = input(false);
    public readonly emptyLabel = input(
        $localize`:@@wow.player.noPresentation:This player has not written a presentation yet.`,
    );

    public readonly save = output<string | null>();
    public readonly cancel = output<void>();

    protected readonly labels = computed<PresentationLabels>(() => ({
        empty: this.emptyLabel(),
        placeholder: $localize`:@@wow.player.presentation.placeholder:Tell others about yourself…`,
        cancel: $localize`:@@wow.player.presentation.cancel:Cancel`,
        save: $localize`:@@wow.player.presentation.save:Save`,
    }));
}
