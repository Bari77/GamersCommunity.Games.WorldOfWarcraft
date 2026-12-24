import { Component, inject, input } from "@angular/core";
import {
    PlayerSheetComponent as GcPlayerSheetComponent,
    PlayerSheetWidgetsDirective,
    WidgetWorkspace,
} from "@gamerscommunity-dev/gc-widgets";
import defaultLayout from "../../../../../../config/player/workspace.default.json";
import { PlayerLinkStore } from "@features/links/stores/player-link.store";
import { PlayerMediaStores } from "@features/media/stores/player-media-stores";
import { PlayersService } from "@features/players/services/players.service";
import {
    PLAYER_PAGE_VISIBILITY_OPTIONS,
    PLAYER_WIDGET_CATALOG,
    PLAYER_WORKSPACE_COLUMNS,
    PLAYER_WORKSPACE_ROW_HEIGHT,
} from "@features/players/workspace/widget-catalog";
import { WowWidgetTemplateHostComponent } from "@features/players/workspace/widget-template-host.component";
import { PLAYER_SHEET_LABELS } from "./player-sheet-labels";

/** The sheet itself comes from gc-widgets; this page brings the widgets, texts and colors of the game. */
@Component({
    standalone: true,
    selector: "wow-player-sheet",
    imports: [GcPlayerSheetComponent, PlayerSheetWidgetsDirective, WowWidgetTemplateHostComponent],
    providers: [PlayerMediaStores, PlayerLinkStore],
    templateUrl: "./player-sheet.component.html",
    styleUrl: "./player-sheet.component.scss",
})
export class PlayerSheetComponent {
    public readonly publicId = input.required<string>();

    protected readonly labels = PLAYER_SHEET_LABELS;
    protected readonly catalog = PLAYER_WIDGET_CATALOG;
    protected readonly columns = PLAYER_WORKSPACE_COLUMNS;
    protected readonly rowHeight = PLAYER_WORKSPACE_ROW_HEIGHT;
    protected readonly pageVisibilityOptions = PLAYER_PAGE_VISIBILITY_OPTIONS;
    protected readonly defaultLayout = defaultLayout as WidgetWorkspace;

    protected readonly players = inject(PlayersService);
}
