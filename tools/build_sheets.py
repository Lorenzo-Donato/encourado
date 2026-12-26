#!/usr/bin/env python3
"""Monta spritesheets do jogo a partir dos ZIPs de personagem do PixelLab. Requer ImageMagick.

Uso: tools/build_sheets.py RECEITAS.json PASTA_BRUTA
Receita: {"id": {"zip": "P1", "anims": {"walk": {"dir": "walk", "count": 8}, "light": {"dir": "claw", "peak": [2, 2, 1, 3, 2, 2, 4, 2]}}}}
swap: {"north": "walk"} usa outra animação só naquela direção, quando a original saiu virada.
peak: quadro de impacto em cada direção, na ordem das linhas.
Saída: assets/sprites/<id>.png (8 linhas: S SE E NE N NW W SW) e <id>.json. Os quadros nunca são redimensionados.
"""
import json, subprocess, sys
from pathlib import Path

DIRS = ["south", "south-east", "east", "north-east", "north", "north-west", "west", "south-west"]
OUT = Path(__file__).resolve().parent.parent / "assets" / "sprites"


def load(path):
    w, h = map(int, subprocess.check_output(["magick", "identify", "-format", "%w %h", str(path)]).split())
    return w, h, subprocess.check_output(["magick", str(path), "-depth", "8", "rgba:-"])


def centered(path):
    """Pixels com origem no centro do quadro, para juntar telas de tamanhos diferentes."""
    w, h, d = load(path)
    return {(i % w - w // 2, i // w - h // 2): d[i * 4:i * 4 + 4] for i in range(w * h) if d[i * 4 + 3] > 127}


def build(name, recipe, raw):
    root = next((raw / recipe["zip"]).rglob("rotations")).parent
    columns, anims = [[centered(root / "rotations" / f"{d}.png") for d in DIRS]], {"idle": {"start": 0, "count": 1, "peak": [0] * 8}}
    for anim, spec in recipe.get("anims", {}).items():
        base = root / "animations" / spec["dir"]
        frames = {d: sorted((root / "animations" / spec.get("swap", {}).get(d, spec["dir"]) / d).glob("*.png"))[spec.get("skip", 0):] for d in DIRS}
        count = min(map(len, frames.values()))
        if count == 0:
            sys.exit(f"{name}/{anim}: faltam direções em {base}")
        anims[anim] = {"start": len(columns), "count": count, "peak": spec.get("peak", [count // 2] * 8)}
        columns += [[centered(frames[d][i]) for d in DIRS] for i in range(count)]
    reach = max(max(abs(x), abs(y)) for col in columns for px in col for x, y in px) + 2
    cell = (reach * 2 + 7) // 8 * 8
    feet = max(y for x, y in columns[0][0]) + cell // 2
    w, h = cell * len(columns), cell * 8
    buf = bytearray(w * h * 4)
    for c, col in enumerate(columns):
        for r, px in enumerate(col):
            for (x, y), v in px.items():
                k = ((r * cell + cell // 2 + y) * w + c * cell + cell // 2 + x) * 4
                buf[k:k + 4] = v
    subprocess.run(["magick", "-size", f"{w}x{h}", "-depth", "8", "rgba:-", "-define", "png:exclude-chunks=date,time",
                    str(OUT / f"{name}.png")], input=bytes(buf), check=True)
    top = min(y for x, y in columns[0][0]) + cell // 2
    (OUT / f"{name}.json").write_text(json.dumps({"cell": cell, "feet": feet, "height": feet - top + 1, "anims": anims}, indent=2) + "\n")
    print(f"{name}: {w}x{h}, célula {cell}, altura {feet - top + 1}, " + ", ".join(f"{k} {v['count']}" for k, v in anims.items()))


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    for name, recipe in json.loads(Path(sys.argv[1]).read_text()).items():
        build(name, recipe, Path(sys.argv[2]))
