"""Split an approved map into reference plates and stitch its redrawn plates for Unity."""

import argparse
import json
from pathlib import Path

import numpy as np
from PIL import Image

from import_south_stonework import save_sprite


PLATE = 608
DENSITY = 2
OVERLAP = 24


def prepare(reference, directory):
    directory.mkdir(parents=True, exist_ok=True)
    with Image.open(reference / "Map.png") as original:
        width, height = original.size
        if min(width, height) < PLATE:
            raise ValueError("A planta é menor que a janela dos recortes.")
        records = []
        for row in range(2):
            for col in range(3):
                x0, x1 = width * col // 3, width * (col + 1) // 3
                y0, y1 = height * row // 2, height * (row + 1) // 2
                x = min(max(0, (x0 + x1 - PLATE) // 2), width - PLATE)
                y = min(max(0, (y0 + y1 - PLATE) // 2), height - PLATE)
                label = f"L{row + 1}C{col + 1}"
                window = [x, y, x + PLATE, y + PLATE]
                tile = dict(label=label, window=window, core=[x0, y0, x1, y1])
                records.append(tile)
                original.crop(tuple(window)).resize((PLATE*DENSITY, PLATE*DENSITY),
                                                     Image.Resampling.NEAREST).save(directory / f"Ref-{label}.png")
    (directory / "layout.json").write_text(
        json.dumps(dict(width=width, height=height, tiles=records), indent=2) + "\n", encoding="utf-8"
    )
    print(f"Referências: {len(records)} recortes, cobrindo {width}x{height} pixels da planta.")


def fade(coordinates, lower, upper, extent):
    weights = np.ones(coordinates.size, dtype=np.float32)
    if lower > 0:
        u = np.clip((coordinates - lower + OVERLAP) / (2 * OVERLAP), 0, 1)
        weights *= u*u*(3 - 2*u)
    if upper < extent:
        u = np.clip((upper + OVERLAP - coordinates) / (2 * OVERLAP), 0, 1)
        weights *= u*u*(3 - 2*u)
    return weights


def stitch_tile(core, plates, width, height):
    x0, y0, x1, y1 = (value * DENSITY for value in core)
    pixels = np.zeros((y1-y0, x1-x0, 3), dtype=np.float32)
    count = np.zeros((y1-y0, x1-x0), dtype=np.float32)
    for tile, plate in plates:
        wx, wy, xx, yy = (value * DENSITY for value in tile["window"])
        x, y, right, bottom = max(wx, x0), max(wy, y0), min(xx, x1), min(yy, y1)
        if right <= x or bottom <= y:
            continue
        left, top, end, low = tile["core"]
        xs = fade((np.arange(x, right) + .5)/DENSITY, left, end, width)
        ys = fade((np.arange(y, bottom) + .5)/DENSITY, top, low, height)
        weights = ys[:, None] * xs[None, :]
        index = (slice(y-y0, bottom-y0), slice(x-x0, right-x0))
        pixels[index] += (plate[y-wy:bottom-wy, x-wx:right-wx] * weights[:, :, None])
        count[index] += weights
    if np.any(count < .99) or np.any(count > 1.01):
        raise ValueError("As margens dos recortes deixam lacunas ou sobreposição excessiva.")
    image = np.clip(np.rint(pixels / count[:, :, None]), 0, 255).astype(np.uint8)
    return Image.fromarray(image)


def build(reference, directory, output):
    plan = json.loads((directory / "layout.json").read_text(encoding="utf-8"))
    data = json.loads((reference / "MapData.json").read_text(encoding="utf-8-sig"))
    if (plan["width"], plan["height"]) != (data["width"], data["height"]):
        raise ValueError("As referências e a planta Unity têm dimensões diferentes.")
    size = PLATE * DENSITY
    plates = []
    for tile in plan["tiles"]:
        path = directory / f'HD-{tile["label"]}.png'
        with Image.open(path) as bitmap:
            if bitmap.width != bitmap.height or bitmap.width < size:
                raise ValueError(f"Resolução nativa insuficiente em {path.name}.")
            plate = bitmap.convert("RGB").resize((size, size), Image.Resampling.NEAREST)
        plates.append((tile, np.asarray(plate)))

    sprite_folder = output / "GroundDetail"
    meta = (reference / "Map.png.meta").read_text(encoding="utf-8-sig")
    base_layers = []
    for tile in plan["tiles"]:
        x0, y0, x1, y1 = tile["core"]
        image = stitch_tile(tile["core"], plates, plan["width"], plan["height"])
        name = f'MapaHD{tile["label"]}'
        save_sprite(image, sprite_folder, name, meta, int(data["pixelsPerUnit"])*DENSITY,
                    f"darklight:approved-map:{reference.name}:full-map")
        base_layers.append(dict(asset=name, x=x0, y=y0, width=x1-x0, height=y1-y0, baseLayer=True))
    existing = [item for item in data.get("floorDetails", []) if not item.get("baseLayer")]
    data["floorDetails"] = base_layers + existing
    for layer in data.get("foreground", []):
        asset = layer["asset"]
        if asset.endswith("HD") and not asset.endswith("FullHD"):
            continue
        original_name = asset.removesuffix("FullHD")
        x, y, width, height = (layer[key] for key in ("x", "y", "width", "height"))
        art = stitch_tile((x, y, x + width, y + height), plates, plan["width"], plan["height"])
        with Image.open(reference / "Foregrounds" / f"{original_name}.png") as original:
            alpha = original.convert("RGBA").getchannel("A").resize(art.size, Image.Resampling.NEAREST)
        art.putalpha(alpha)
        layer["asset"] = original_name + "FullHD"
        save_sprite(art, output / "Foregrounds", layer["asset"], meta,
                    int(data["pixelsPerUnit"])*DENSITY,
                    f"darklight:approved-map:{reference.name}:full-map")
    (output / "MapData.json").write_text(
        json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )
    print(f'Mosaico: {len(base_layers)} sprites para {plan["width"]*DENSITY}x{plan["height"]*DENSITY} pixels.')


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=("prepare", "build"))
    parser.add_argument("map", type=Path)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--output", type=Path)
    arguments = parser.parse_args()
    if arguments.mode == "prepare":
        prepare(arguments.map, arguments.directory)
    else:
        if arguments.output is None:
            parser.error("--output é obrigatório no modo build")
        build(arguments.map, arguments.directory, arguments.output)
