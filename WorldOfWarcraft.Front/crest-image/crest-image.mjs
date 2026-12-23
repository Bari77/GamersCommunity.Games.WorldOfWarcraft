// Draws a guild crest as one self-contained SVG, so another app shows it with a plain <img> and knows nothing of tabards.
// The address holds the whole crest: nothing is stored, and a changed crest gets another address.
//   /wow-crests/image/<faction>-<emblem>-<colour>-<border>-<colour>-<background>.svg
//
// Runs in nginx (njs, see nginx.conf) and in the dev server (proxy.conf.mjs). njs has no destructuring nor spread.
// The consumer writes the addresses (GuildCrestImage.cs); the layers match guild-crest.component.scss.
import fs from "fs";

const NAME = /^(alliance|horde)-(\d{2,3})-([0-9a-f]{6})-(\d{2})-([0-9a-f]{6})-([0-9a-f]{6})\.svg$/;

function image(parts, file, box, filter) {
    const data = fs.readFileSync(`${parts}/${file}.png`).toString("base64");
    const attributes = filter ? ` filter="url(#${filter})"` : "";
    return `<image ${box} preserveAspectRatio="none"${attributes} href="data:image/png;base64,${data}"/>`;
}

// Same steps as the CSS: multiply the grey artwork with the colour, clip to the artwork, then brighten.
function tint(id, colour, brightness) {
    const lift = ["R", "G", "B"].map((c) => `<feFunc${c} type="linear" slope="${brightness}"/>`).join("");
    return (
        `<filter id="${id}" x="0" y="0" width="1" height="1" color-interpolation-filters="sRGB">` +
        `<feFlood flood-color="#${colour}" result="colour"/>` +
        `<feBlend in="SourceGraphic" in2="colour" mode="multiply"/>` +
        `<feComposite in2="SourceAlpha" operator="in"/>` +
        `<feComponentTransfer>${lift}</feComponentTransfer>` +
        `</filter>`
    );
}

/** SVG of the crest named like the address, or null when there is no such crest. `parts` is the wow-crests folder. */
function draw(parts, name) {
    const crest = NAME.exec(name);
    if (!crest) return null;

    try {
        return (
            `<svg xmlns="http://www.w3.org/2000/svg" width="250" height="250" viewBox="0 0 250 250"><defs>` +
            tint("flag", crest[6], 1.5) +
            tint("border", crest[5], 2) +
            tint("emblem", crest[3], 1.75) +
            `</defs>` +
            image(parts, `frames/${crest[1]}`, `x="17" y="17" width="216" height="216"`) +
            image(parts, "frames/flag", `x="37" y="47" width="179" height="210"`, "flag") +
            image(parts, "frames/hooks", `x="37" y="49" width="179" height="32"`) +
            image(parts, `borders/${crest[4]}`, `x="50" y="60" width="147" height="159"`, "border") +
            image(parts, `emblems/${crest[2]}`, `x="55" y="75" width="125" height="125"`, "emblem") +
            `</svg>`
        );
    } catch (error) {
        if (error.code === "ENOENT") return null;
        throw error;
    }
}

/** nginx handler (js_content). */
function serve(request) {
    const svg = draw(request.variables.crest_parts, request.uri.split("/").pop());
    if (svg === null) {
        request.return(404);
        return;
    }
    request.headersOut["Content-Type"] = "image/svg+xml";
    request.return(200, svg);
}

export default { draw, serve };
