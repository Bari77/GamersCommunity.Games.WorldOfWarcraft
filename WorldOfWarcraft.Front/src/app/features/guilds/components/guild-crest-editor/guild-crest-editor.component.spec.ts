import { TestBed } from "@angular/core/testing";
import { CREST_BORDER_COUNT, CREST_EMBLEM_COUNT, GuildCrest } from "@shared/models/guild-crest";
import { GuildCrestEditorComponent } from "./guild-crest-editor.component";

const PIXEL = "data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7";

describe("GuildCrestEditorComponent", () => {
    async function render(response: Response): Promise<{ element: HTMLElement; request: jasmine.Spy }> {
        const request = spyOn(window, "fetch").and.resolveTo(response);
        const fixture = TestBed.createComponent(GuildCrestEditorComponent);
        fixture.componentRef.setInput("crest", GuildCrest.fromDto(null));
        fixture.detectChanges();
        const element: HTMLElement = fixture.nativeElement;
        expect(element.querySelectorAll("gc-skeleton").length).toBe(CREST_EMBLEM_COUNT + CREST_BORDER_COUNT);
        await fixture.whenStable();
        fixture.detectChanges();
        return { element, request };
    }

    it("loads every shape in one request", async () => {
        const body = JSON.stringify({ emblems: [PIXEL, PIXEL], borders: [PIXEL] });
        const { element, request } = await render(new Response(body));

        expect(request).toHaveBeenCalledTimes(1);
        const art = element.querySelectorAll<HTMLElement>(".crest-editor__grid .crest-editor__art");
        expect(art.length).toBe(CREST_EMBLEM_COUNT);
        expect(getComputedStyle(art[1]).maskImage).toContain(PIXEL);
        expect(getComputedStyle(art[2]).maskImage).toBe("none");
    });

    it("keeps the choices when the shapes cannot be loaded", async () => {
        const { element } = await render(new Response(null, { status: 429 }));

        expect(element.querySelectorAll(".crest-editor__choice").length).toBe(CREST_EMBLEM_COUNT + CREST_BORDER_COUNT);
        expect(element.querySelector("gc-skeleton")).toBeNull();
    });
});
