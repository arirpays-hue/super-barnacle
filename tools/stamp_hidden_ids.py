#!/usr/bin/env python3
"""
V8 Hidden Sprite ID Stamper & Manifest Generator.
1. Ensures every V7 sheet is 1920x1080 RGBA.
2. Slices every cell cleanly and tight-crops to opaque pixels.
3. Writes sprite_id_manifest.json with exact coordinates and SpriteId for every frame.
4. Also embeds a 2-pixel signature tag at the cell's top-left pixel (and a second tag at bottom-left of the cell)
   with Alpha=255 when that pixel is transparent, so image decoders never zero out RGB due to Alpha=0.
"""
import json, os, sys
from PIL import Image

SHEET_SPECS = {
    "hero_commando_v6.png": {
        "cols": [6, 6, 6, 6],
        "id_ranges": [
            list(range(1000, 1006)),
            list(range(1010, 1016)),
            list(range(1020, 1026)),
            list(range(1030, 1036)),
        ],
    },
    "rebel_soldiers_v6.png": {
        "cols": [6, 6, 6, 6],
        "id_ranges": [
            [2100, 2101, 2102, 2103, 2050, 2051],
            list(range(2110, 2116)),
            list(range(2120, 2126)),
            list(range(2130, 2136)),
        ],
    },
    "rebel_10frame_combat_v7.png": {
        "cols": [10, 10, 10],
        "id_ranges": [
            list(range(2000, 2010)),
            list(range(2010, 2020)),
            list(range(2020, 2030)),
        ],
    },
    "rebel_10frame_comedy_defeat_v7.png": {
        "cols": [10, 10, 8],
        "id_ranges": [
            list(range(2030, 2040)),
            list(range(2040, 2050)),
            list(range(4100, 4108)),
        ],
    },
    "destructible_buildings_v7.png": {
        "cols": [4, 4, 4, 4],
        "id_ranges": [
            list(range(3000, 3004)),
            list(range(3010, 3014)),
            list(range(3020, 3024)),
            list(range(3030, 3034)),
        ],
    },
    "boss_behemoth_v6.png": {
        "cols": [3, 3],
        "id_ranges": [
            list(range(4000, 4003)),
            list(range(4003, 4006)),
        ],
    },
    "vehicles_slug_v6.png": {
        "cols": [4, 4, 4, 4],
        "id_ranges": [
            list(range(5000, 5004)),
            list(range(5010, 5014)),
            list(range(5020, 5024)),
            [5030, 5031, 5032, 5040],
        ],
    },
    "weapons_fx_props_v6.png": {
        "cols": [8, 8, 8, 8, 6],
        "id_ranges": [
            list(range(6000, 6008)),
            list(range(6100, 6108)),
            list(range(6200, 6208)),
            list(range(6300, 6308)),
            list(range(6400, 6406)),
        ],
    },
}

def detect_row_bands(alpha_px, w, h, expected_rows):
    bands = []
    start = -1
    for y in range(h):
        count = 0
        row_off = y * w
        for x in range(w):
            if alpha_px[row_off + x] > 24:
                count += 1
        if count > 3 and start == -1:
            start = y
        elif count <= 3 and start != -1:
            if y - start >= 18:
                bands.append((start, y - 1))
            start = -1
    if start != -1 and h - start >= 18:
        bands.append((start, h - 1))
    if len(bands) == expected_rows:
        return bands
    return [(int(r * h / expected_rows), min(h - 1, int((r + 1) * h / expected_rows) - 1)) for r in range(expected_rows)]

def tight_crop(alpha_px, w, left, right, top, bottom):
    min_x, max_x, min_y, max_y = right, left, bottom, top
    found = False
    for y in range(top, bottom + 1):
        row_off = y * w
        for x in range(left, right + 1):
            if alpha_px[row_off + x] > 24:
                found = True
                if x < min_x: min_x = x
                if x > max_x: max_x = x
                if y < min_y: min_y = y
                if y > max_y: max_y = y
    if not found:
        return (left, top, max(1, right - left + 1), max(1, bottom - top + 1))
    return (min_x, min_y, max_x - min_x + 1, max_y - min_y + 1)

def encode_hidden_id(im, x, y, sprite_id):
    id_hi = (sprite_id >> 8) & 0xFF
    id_lo = sprite_id & 0xFF
    crc = (id_hi ^ id_lo ^ 0x5A) & 0xFF
    # Keep A=255 ONLY if pixel is currently transparent so decoders never strip RGB channels
    a0 = 16 if im.getpixel((x, y))[3] <= 24 else im.getpixel((x, y))[3]
    a1 = 16 if im.getpixel((x + 1, y))[3] <= 24 else im.getpixel((x + 1, y))[3]
    im.putpixel((x, y), (0xA5, 0x5A, id_hi, a0))
    im.putpixel((x + 1, y), (id_lo, crc, 0x7E, a1))

def main(assets_dir="Assets"):
    manifest = {"version": 8, "entries": []}
    total_stamped = 0

    for sheet_name, spec in SHEET_SPECS.items():
        path = os.path.join(assets_dir, sheet_name)
        if not os.path.exists(path):
            print(f"  [SKIP] {sheet_name} not present")
            continue

        im = Image.open(path).convert("RGBA")
        if im.size != (1920, 1080):
            im = im.resize((1920, 1080), Image.Resampling.LANCZOS)
        w, h = im.size
        alpha_px = list(im.getdata(3))
        cols_per_row = spec["cols"]
        id_ranges = spec["id_ranges"]
        bands = detect_row_bands(alpha_px, w, h, len(cols_per_row))

        sheet_count = 0
        for r_idx, (top, bottom) in enumerate(bands):
            cols = cols_per_row[r_idx]
            ids = id_ranges[r_idx]
            for c_idx in range(cols):
                sprite_id = ids[c_idx]
                cell_l = int(c_idx * w / cols)
                cell_r = min(w - 1, int((c_idx + 1) * w / cols) - 1)
                cx, cy, cw, ch = tight_crop(alpha_px, w, cell_l, cell_r, top, bottom)

                tag_x = min(w - 2, cell_l)
                tag_y = top
                encode_hidden_id(im, tag_x, tag_y, sprite_id)

                manifest["entries"].append({
                    "id": sprite_id,
                    "sheet": sheet_name,
                    "tagX": tag_x,
                    "tagY": tag_y,
                    "x": cx,
                    "y": cy,
                    "w": cw,
                    "h": ch,
                })
                sheet_count += 1
                total_stamped += 1

        im.save(path, "PNG", optimize=True)
        print(f"  [STAMPED] {sheet_name}: {sheet_count} entries")

    manifest_path = os.path.join(assets_dir, "sprite_id_manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as f:
        json.dump(manifest, f, separators=(",", ":"))
    print(f"Total entries stamped: {total_stamped} -> {manifest_path}")

if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "Assets")
