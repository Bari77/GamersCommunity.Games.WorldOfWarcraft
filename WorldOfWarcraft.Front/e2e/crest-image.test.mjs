// The guild crest image other apps load (crest-image/crest-image.mjs), drawn from stand-in artwork.
import assert from "node:assert/strict";
import { mkdir, mkdtemp, rm, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { after, before, test } from "node:test";
import crestImage from "../crest-image/crest-image.mjs";

let parts;

before(async () => {
    parts = await mkdtemp(join(tmpdir(), "wow-crests-"));
    for (const file of ["frames/horde", "frames/flag", "frames/hooks", "borders/02", "emblems/195"]) {
        await mkdir(join(parts, file, ".."), { recursive: true });
        await writeFile(join(parts, `${file}.png`), file);
    }
});

after(() => rm(parts, { recursive: true }));

test("a crest holds its artwork and its colours", () => {
    const svg = crestImage.draw(parts, "horde-195-ff0000-02-00ff00-0000ff.svg");

    for (const file of ["frames/horde", "frames/flag", "frames/hooks", "borders/02", "emblems/195"]) {
        assert.ok(svg.includes(Buffer.from(file).toString("base64")), file);
    }
    for (const colour of ["#ff0000", "#00ff00", "#0000ff"]) {
        assert.ok(svg.includes(colour), colour);
    }
});

test("an unknown part or a malformed name has no image", () => {
    for (const name of [
        "horde-99-ff0000-02-00ff00-0000ff.svg",
        "alliance-195-ff0000-02-00ff00-0000ff.svg",
        "horde-195-red-02-00ff00-0000ff.svg",
        "..-195-ff0000-02-00ff00-0000ff.svg",
        "",
    ]) {
        assert.equal(crestImage.draw(parts, name), null, name);
    }
});
