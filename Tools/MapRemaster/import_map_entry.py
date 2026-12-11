"""Register an authored 320 px entrance area as three aligned Unity sprites."""

import argparse
import json
from pathlib import Path
from uuid import NAMESPACE_URL, uuid5

from PIL import Image, ImageChops, ImageFilter

from import_south_stonework import save_sprite


AREA = 320
FADING = 20


def edge_mask(density, left, top, width, height):
    side = AREA * density
    horizontal = Image.new("L", (side, 1), 255)
    vertical = Image.new("L", (1, side), 255)
    for pixel in range(FADING * density):
        fraction = pixel / (FADING * density)
        level = round(255 * fraction * fraction * (3 - 2 * fraction))
        if left > 0:
            horizontal.putpixel((pixel, 0), level)
        if left + AREA < width:
            horizontal.putpixel((side - 1 - pixel, 0), level)
        if top > 0:
            vertical.putpixel((0, pixel), level)
        if top + AREA < height:
            vertical.putpixel((0, side - 1 - pixel), level)
    return ImageChops.multiply(horizontal.resize((side, side)), vertical.resize((side, side)))


def import_entry(source, folder, output, left, top, layers, replace_floor):
    data = json.loads((folder / "MapData.json").read_text(encoding="utf-8-sig"))
    if not (0 <= left <= data["width"] - AREA and 0 <= top <= data["height"] - AREA):
        raise ValueError("A posição da área HD fica fora da planta.")
    texture = Image.open(source).convert("RGBA")
    density = min(4, texture.width // AREA)
    if texture.width != texture.height or density < 3:
        raise ValueError("A arte precisa ser quadrada, com ao menos 960 pixels nativos.")
    side = AREA * density
    texture = texture.resize((side, side), Image.Resampling.NEAREST)
    mask = edge_mask(density, left, top, data["width"], data["height"])
    floor = texture.copy()
    floor.putalpha(mask)
    template = (folder / "Map.png.meta").read_text(encoding="utf-8-sig")
    guid_prefix = f"darklight:approved-map:{folder.name}:entry"
    output.mkdir(parents=True, exist_ok=True)
    if not (folder / "GroundDetail.meta").exists():
        guid = uuid5(NAMESPACE_URL, f"{guid_prefix}:GroundDetail").hex
        (output / "GroundDetail.meta").write_text(
            f"fileFormatVersion: 2\nguid: {guid}\nfolderAsset: yes\nDefaultImporter:\n"
            "  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n",
            encoding="utf-8",
        )
    ppu = int(data["pixelsPerUnit"]) * density
    records = []
    boundaries = (0, 112, 224, AREA)
    for index, (start, end) in enumerate(zip(boundaries, boundaries[1:]), start=1):
        name = f"EntradaSulDetalhe{index:02d}"
        sprite = floor.crop((0, start * density, side, end * density))
        save_sprite(sprite, output / "GroundDetail", name, template, ppu, guid_prefix)
        records.append(dict(asset=name, x=left, y=top + start, width=AREA, height=end - start))
        print(f"{name}: {sprite.width}x{sprite.height} em {left},{top+start}")

    for item in data.get("foreground", []):
        name = item["asset"].removesuffix("HD")
        if name not in layers:
            continue
        x, y, width, height = (item[k] for k in ("x", "y", "width", "height"))
        if x < left or y < top or x + width > left + AREA or y + height > top + AREA:
            raise ValueError(f"{name} precisa estar inteiramente dentro da área HD.")
        box = tuple(density * edge for edge in (x-left, y-top, x+width-left, y+height-top))
        original = Image.open(folder / "Foregrounds" / f"{name}.png").convert("RGBA")
        original = original.resize((width*density, height*density), Image.Resampling.NEAREST)
        alpha = original.getchannel("A")
        feather = alpha.filter(ImageFilter.MinFilter(13)).filter(ImageFilter.GaussianBlur(6))
        overlay = original.convert("RGB")
        overlay.paste(texture.crop(box).convert("RGB"), (0, 0), ImageChops.multiply(feather, mask.crop(box)))
        overlay.putalpha(alpha)
        item["asset"] = name + "HD"
        save_sprite(overlay, output / "Foregrounds", item["asset"], template, ppu, guid_prefix)
        print(f'{item["asset"]}: {overlay.width}x{overlay.height} em {x},{y}')

    imported = {item["asset"] for item in records}
    previous = [] if replace_floor else data.get("floorDetails", [])
    data["floorDetails"] = [
        item for item in previous if item["asset"] not in imported
    ] + records
    (output / "MapData.json").write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n",
                                         encoding="utf-8")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("map", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("left", type=int)
    parser.add_argument("top", type=int)
    parser.add_argument("--foreground", nargs="*", default=[])
    parser.add_argument("--replace-floor", action="store_true")
    args = parser.parse_args()
    import_entry(args.source, args.map, args.output, args.left, args.top, set(args.foreground), args.replace_floor)
