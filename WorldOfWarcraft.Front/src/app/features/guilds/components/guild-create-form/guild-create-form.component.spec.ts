import { importProvidersFrom } from "@angular/core";
import { ComponentFixture, TestBed } from "@angular/core/testing";
import { Character } from "@features/characters/models/character.model";
import { GuildCreateRequestDto } from "@features/guilds/dto/guild-create-request.dto";
import { NbThemeModule } from "@nebular/theme";
import { GuildCreateFormComponent } from "./guild-create-form.component";

function character(publicId: string, main = false): Character {
    return Character.fromDto({ publicId, pseudo: publicId, serverName: "hyjal", main } as Parameters<
        typeof Character.fromDto
    >[0]);
}

describe("GuildCreateFormComponent", () => {
    let fixture: ComponentFixture<GuildCreateFormComponent>;
    let created: GuildCreateRequestDto[];

    function render(founder: string | null = null): HTMLElement {
        TestBed.configureTestingModule({ providers: [importProvidersFrom(NbThemeModule.forRoot())] });
        fixture = TestBed.createComponent(GuildCreateFormComponent);
        fixture.componentRef.setInput("candidates", [character("alt"), character("main", true), character("third")]);
        fixture.componentRef.setInput("founder", founder);
        created = [];
        fixture.componentInstance.create.subscribe((request) => created.push(request));
        fixture.detectChanges();
        return fixture.nativeElement;
    }

    function nameGuild(element: HTMLElement, name: string): HTMLButtonElement {
        const input = element.querySelector<HTMLInputElement>("#guild-entitled")!;
        input.value = name;
        input.dispatchEvent(new Event("input"));
        fixture.detectChanges();
        return element.querySelector<HTMLButtonElement>("button[type=submit]")!;
    }

    it("only needs a name: the main character is already picked", () => {
        const submit = nameGuild(render(), "  Nightfall ");
        submit.click();

        expect(created).toEqual([
            { entitled: "Nightfall", founderCharacterPublicId: "main", sentence: null, orientation: "pve" },
        ]);
    });

    it("founds with the character the visitor came from, unless another one is picked", () => {
        const element = render("third");
        const submit = nameGuild(element, "Nightfall");
        submit.click();
        element.querySelector<HTMLInputElement>("input[name=guild-founder]")!.click();
        submit.click();

        expect(created.map((request) => request.founderCharacterPublicId)).toEqual(["third", "alt"]);
    });

    it("refuses the names the server would refuse", () => {
        const element = render();

        expect(nameGuild(element, " ab ").disabled).toBeTrue();
        expect(nameGuild(element, "abc").disabled).toBeFalse();
    });
});
