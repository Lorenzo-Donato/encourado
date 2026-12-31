#!/usr/bin/env python3
"""Confere os PNG da demo com o toolkit do Lorenzo (só leitura) e com a paleta cordel-16.

Uso: python3 tools/check_art.py CAMINHO/aseprite-pixellab-toolkit
O toolkit aponta semitransparência, pixels soltos e excesso de cores. Aqui se soma a paleta do Encourado:
as 16 cores do dia mais #180E12, o contorno oficial. Os bustos são pintura e só passam pela conferência do toolkit.
"""
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
FOLDERS = ["map", "items", "sprites/player", "sprites/npcs", "vfx", "portraits"]
OUTLINE = (0x18, 0x0E, 0x12)


def palette(path):
    rows = [line.split() for line in path.read_text(encoding="utf-8").splitlines()]
    return {tuple(map(int, r[:3])) for r in rows if len(r) >= 3 and all(v.isdigit() for v in r[:3])}


def main():
    kit = Path(sys.argv[1]).resolve()
    sys.path.insert(0, str(kit / "tools"))
    from art_toolkit import palette_engine, png_io

    profile = json.loads((kit / "tools/art_toolkit/profiles/alikhann.json").read_text(encoding="utf-8"))
    allowed = palette(ROOT / "assets/palettes/cordel-16-dia.gpl") | {OUTLINE}
    bad = 0
    for folder in FOLDERS:
        for png in sorted((ROOT / "assets" / folder).rglob("*.png")):
            painted = folder == "portraits"
            r = palette_engine.inspect_sprite(png, profile)
            notes = [f for f in r["findings"] if not (painted and f.startswith("high_colors"))]
            if not painted:
                _, _, px = png_io.read_png(png)
                stray = {tuple(px[i:i + 3]) for i in range(0, len(px), 4) if px[i + 3]} - allowed
                if stray:
                    notes.append(f"fora_da_paleta:{len(stray)}")
            bad += bool(notes)
            print(f"{'AVISO' if notes else 'ok':6}{png.relative_to(ROOT)}  {r['size'][0]}x{r['size'][1]}  {r['colors']} cores  {' '.join(notes)}")
    print(f"{bad} com aviso")


if __name__ == "__main__":
    main()
