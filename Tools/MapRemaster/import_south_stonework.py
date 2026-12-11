"""Place the approved entrance's redrawn stonework in three co-registered floor sprites."""

import argparse
import json
import re
from pathlib import Path
from uuid import NAMESPACE_URL, uuid5

from PIL import Image, ImageChops, ImageDraw, ImageFilter


SOURCE_X, SOURCE_Y = 650, 784
SOURCE_SIZE = 240
DENSITY = 4
OUTLINE = [
    (739, 785), (810, 785), (815, 806), (825, 826), (830, 848),
    (823, 867), (817, 887), (817, 908), (820, 916), (833, 917),
    (834, 957), (826, 960), (830, 978), (838, 997), (851, 1024),
    (684, 1024), (705, 998), (718, 976), (723, 959), (718, 957),
    (719, 920), (727, 917), (729, 894), (724, 879), (718, 864),
    (713, 850), (720, 836), (729, 822), (736, 807),
]
PIECES = [
    ("PatioSulPedraria", (708, 784, 836, 917)),
    ("EscadariaSulPedraria", (711, 917, 842, 959)),
    ("AcessoSulPedraria", (676, 959, 859, 1024)),
]


def local(x, y):
    return (x - SOURCE_X) * DENSITY, (y - SOURCE_Y) * DENSITY


def save_sprite(sprite, output, name, template, ppu=24 * DENSITY,
                guid_prefix="darklight:rua-das-cinzas:stonework"):
    output.mkdir(parents=True, exist_ok=True)
    sprite.save(output / f"{name}.png", optimize=True)
    guid = uuid5(NAMESPACE_URL, f"{guid_prefix}:{name}").hex
    meta = re.sub(r"(?m)^guid: [0-9a-f]{32}$", f"guid: {guid}", template)
    meta = re.sub(r"(?m)^  spritePixelsToUnits: \d+$", f"  spritePixelsToUnits: {ppu}", meta)
    meta = re.sub(r"(?m)^    secondaryTextures:.*(?:\n    -.*\n      name:.*)*",
                  "    secondaryTextures: []", meta)
    (output / f"{name}.png.meta").write_text(
        "\n".join(line.rstrip() for line in meta.splitlines()) + "\n", encoding="utf-8"
    )


def import_pillar(texture, reference, output, layer, template):
    original_name = layer["asset"].removesuffix("HD")
    path = reference / "Foregrounds" / f"{original_name}.png"
    x, y, width, height = (layer[k] for k in ("x", "y", "width", "height"))
    left, top = local(x, y)
    right, bottom = local(x + width, y + height)
    original = Image.open(path).convert("RGBA").resize((width * DENSITY, height * DENSITY),
                                                        Image.Resampling.NEAREST)
    available = min(right, texture.width) - left
    patch = texture.crop((left, top, left + available, bottom)).convert("RGB")
    updated = original.convert("RGB")
    silhouette = original.getchannel("A")
    opacity = silhouette.filter(ImageFilter.MinFilter(13)).filter(ImageFilter.GaussianBlur(6))
    opacity = opacity.crop((0, 0, available, original.height))
    if available < original.width:
        fade = min(16, available)
        edge = Image.new("L", patch.size, 255)
        draw = ImageDraw.Draw(edge)
        for column in range(fade):
            x_edge = available - fade + column
            draw.line((x_edge, 0, x_edge, patch.height), fill=255 - 255 * (column + 1) // fade)
        opacity = ImageChops.multiply(opacity, edge)
    updated.paste(patch, (0, 0), opacity)
    updated.putalpha(silhouette)
    layer["asset"] = f"{original_name}HD"
    save_sprite(updated, output / "Foregrounds", layer["asset"], template)
    print(f'{layer["asset"]}: {updated.width}x{updated.height} at {x},{y}')


def import_stonework(source, reference, output):
    texture = Image.open(source).convert("RGBA")
    if texture.width != texture.height or texture.width < SOURCE_SIZE * DENSITY:
        raise ValueError("Entrada sul: a arte nativa precisa ter proporção 1:1 e ao menos 960 pixels.")
    side = SOURCE_SIZE * DENSITY
    texture = texture.resize((side, side), Image.Resampling.NEAREST)
    mask = Image.new("L", (side, side))
    ImageDraw.Draw(mask).polygon([local(*point) for point in OUTLINE], fill=255)
    # Feather once before cutting so an internal edge has the same coverage in both pieces.
    feathered = mask.filter(ImageFilter.MinFilter(19)).filter(ImageFilter.GaussianBlur(9))
    top_fade = Image.new("L", (1, side), 255)
    for row in range(64):
        top_fade.putpixel((0, row), row * 255 // 64)
    floor = texture.copy()
    floor.putalpha(ImageChops.multiply(feathered, top_fade.resize(mask.size)))

    details = output / "GroundDetail"
    template = (reference / "GroundDetail/PatioSul.png.meta").read_text(encoding="utf-8-sig")
    records = []
    for name, (left, top, right, bottom) in PIECES:
        sprite = floor.crop((*local(left, top), *local(right, bottom)))
        save_sprite(sprite, details, name, template)
        records.append(dict(asset=name, x=left, y=top, width=right-left, height=bottom-top))
        print(f"{name}: {sprite.width}x{sprite.height} at {left},{top}")

    data = json.loads((reference / "MapData.json").read_text(encoding="utf-8-sig"))
    superseded = {"PatioSul", "AcessoSul", *(item["asset"] for item in records)}
    data["floorDetails"] = [
        item for item in data.get("floorDetails", []) if item["asset"] not in superseded
    ] + records
    for layer in data["foreground"]:
        if layer["asset"].removesuffix("HD") in {"Layer09", "Layer10"}:
            import_pillar(texture, reference, output, layer, template)
    (output / "MapData.json").write_text(
        json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help="Redrawn square source corresponding to map [650,784:890,1024]")
    parser.add_argument("reference", type=Path, help="ApprovedMaps/01 folder")
    parser.add_argument("output", type=Path, help="Destination for the sprites and the updated MapData.json")
    args = parser.parse_args()
    import_stonework(args.source, args.reference, args.output)
