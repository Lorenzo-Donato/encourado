#!/usr/bin/env python3
"""Talha o letreiro do jogo como xilogravura de cordel. Desenho próprio, sem fonte. Requer ImageMagick.

Uso: python3 tools/gen_logo.py
"""
import random, subprocess
from pathlib import Path

OUT = Path(__file__).resolve().parent.parent / "assets" / "ui"
# Cada letra: (cheios, vazados) numa grade de 20 x 32. As serifas em cunha imitam o corte do formão.
G = {
    "E": ([[(0, 0), (19, 0), (20, 10), (14, 7), (8, 7), (8, 12), (14, 11), (15, 21), (8, 19), (8, 25), (14, 25), (20, 21), (19, 32), (0, 32), (2, 28), (2, 4)]], []),
    "N": ([[(0, 0), (8, 0), (14, 15), (14, 4), (12, 0), (21, 0), (20, 4), (20, 32), (13, 32), (7, 17), (7, 28), (9, 32), (0, 32), (1, 28), (1, 4)]], []),
    "C": ([[(6, 0), (15, 0), (18, 3), (20, 0), (20, 12), (14, 10), (12, 7), (9, 7), (8, 10), (8, 22), (9, 25), (12, 25), (14, 22), (20, 20), (19, 28), (14, 32), (6, 32), (0, 25), (0, 7)]], []),
    "O": ([[(6, 0), (14, 0), (20, 7), (20, 25), (14, 32), (6, 32), (0, 25), (0, 7)]], [[(9, 7), (11, 7), (13, 10), (13, 22), (11, 25), (9, 25), (7, 22), (7, 10)]]),
    "U": ([[(0, 0), (9, 0), (8, 4), (8, 22), (10, 25), (12, 22), (12, 4), (11, 0), (20, 0), (19, 4), (19, 25), (13, 32), (7, 32), (1, 25), (1, 4)]], []),
    "R": ([[(0, 0), (14, 0), (19, 5), (19, 14), (15, 18), (21, 32), (12, 32), (8, 20), (8, 28), (10, 32), (0, 32), (1, 28), (1, 4)]], [[(8, 6), (11, 6), (13, 8), (13, 12), (11, 14), (8, 14)]]),
    "A": ([[(6, 0), (14, 0), (20, 28), (21, 32), (12, 32), (13, 28), (12, 24), (8, 24), (7, 28), (8, 32), (-1, 32), (0, 28)]], [[(10, 8), (11, 18), (9, 18)]]),
    "D": ([[(0, 0), (13, 0), (20, 7), (20, 25), (13, 32), (0, 32), (1, 28), (1, 4)]], [[(8, 7), (11, 7), (13, 10), (13, 22), (11, 25), (8, 25)]]),
    "S": ([[(6, 0), (15, 0), (18, 2), (19, 0), (19, 11), (13, 9), (11, 6), (8, 7), (8, 10), (18, 16), (20, 20), (20, 26), (14, 32), (5, 32), (2, 30), (0, 32), (0, 20), (6, 22), (9, 26), (12, 25), (12, 22), (2, 16), (0, 12), (0, 6)]], []),
    "T": ([[(0, 0), (20, 0), (21, 11), (15, 7), (14, 7), (14, 28), (16, 32), (4, 32), (6, 28), (6, 7), (5, 7), (-1, 11)]], []),
}


def carve(text, scale, name, gouges, seed=3):
    rng = random.Random(seed)
    solid, holes, x, pad = [], [], 4, 4
    for ch in text:
        if ch == " ":
            x += 11 * scale
            continue
        lift = rng.uniform(-0.8, 0.8) * scale
        place = lambda poly: " ".join(f"{x + a * scale + rng.uniform(-.25, .25) * scale:.1f},{pad + lift + b * scale:.1f}" for a, b in poly)
        fill, cut = G[ch]
        solid += [f"polygon {place(p)}" for p in fill]
        holes += [f"polygon {place(p)}" for p in cut]
        for _ in range(gouges):
            # Riscos finos onde a goiva escapou da madeira.
            gx, gy, n = x + rng.uniform(1, 19) * scale, pad + rng.uniform(2, 30) * scale, rng.uniform(1.5, 4) * scale
            holes.append(f"line {gx:.1f},{gy:.1f} {gx + n * .35:.1f},{gy + n:.1f}")
        x += 23 * scale
    w, h = int(x + 2), int(32 * scale + pad * 2 + 3)
    mask = ["-size", f"{w}x{h}", "xc:black", "+antialias", "-fill", "white", "-stroke", "none", "-draw", " ".join(solid), "-fill", "black"]
    mask += ["-draw", " ".join(holes)] if holes else []
    subprocess.run(["magick", *mask, "-threshold", "49%", str(OUT / "_m.png")], check=True)
    ink, bone = "#1a0a10", "#f2dfb8"
    subprocess.run(["magick", "-size", f"{w}x{h}", "xc:none",
        "(", str(OUT / "_m.png"), "-morphology", "Dilate", "Square:1", "-background", ink, "-alpha", "shape", ")", "-geometry", "+0+0", "-composite",
        "(", str(OUT / "_m.png"), "-morphology", "Dilate", "Square:1", "-background", ink, "-alpha", "shape", ")", "-geometry", "+1+2", "-composite",
        "(", str(OUT / "_m.png"), "-background", bone, "-alpha", "shape", ")", "-geometry", "+0+0", "-composite",
        "-define", "png:exclude-chunks=date,time", str(OUT / f"{name}.png")], check=True)
    (OUT / "_m.png").unlink()
    print(name, w, h)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    carve("ENCOURADO", 1, "logo", 3)
    carve("A SEDE E O SANTO", 0.5, "logo_sub", 0)
