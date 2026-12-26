#!/usr/bin/env python3
"""Monta as spritesheets a partir dos quadros crus do PixelLab. Requer ImageMagick (magick).
Uso: python3 assets/pixellab/_src/build_sheets.py
Linhas: S, SE, E, NE, N, NW, W, SW. Célula 80x80, pivô no centro."""
import json, subprocess
from pathlib import Path
SRC = Path(__file__).resolve().parent; OUT = SRC.parent; C = 80
DIRS = ["south","south-east","east","north-east","north","north-west","west","south-west"]
MIRROR = {"west":"east","south-west":"south-east","north-west":"north-east"}

def load(p):
    w, h = map(int, subprocess.check_output(["magick","identify","-format","%w %h",str(p)]).split())
    return w, h, subprocess.check_output(["magick",str(p),"-depth","8","rgba:-"])

def clean(w, h, d):
    """Mantém só a maior ilha de pixels opacos (8-vizinhança)."""
    left = {i for i in range(w*h) if d[i*4+3] > 0}; best = set()
    while left:
        q = [left.pop()]; isl = set(q)
        while q:
            i = q.pop(); x, y = i % w, i // w
            for b in range(max(0,y-1), min(h,y+2)):
                for a in range(max(0,x-1), min(w,x+2)):
                    j = b*w+a
                    if j in left: left.remove(j); isl.add(j); q.append(j)
        if len(isl) > len(best): best = isl
    return best

def cell(p, flip=False):
    w, h, d = load(p); keep = clean(w, h, d); out = {}
    for i in keep:
        x, y = i % w, i // w
        if flip: x = w-1-x
        out[x+(C-w)//2, y+(C-h)//2] = d[i*4:i*4+4]
    return out, max(y for _, y in out)

def sheet(name, rows):
    cols = max(map(len, rows)); W, H = cols*C, len(rows)*C; buf = bytearray(W*H*4); feet = []
    for r, row in enumerate(rows):
        f = []
        for c, (px, foot) in enumerate(row):
            f.append(foot)
            for (x, y), v in px.items():
                k = ((r*C+y)*W + c*C+x)*4; buf[k:k+4] = v
        feet.append(f)
    subprocess.run(["magick","-size",f"{W}x{H}","-depth","8","rgba:-","-define","png:exclude-chunks=date,time",str(OUT/f"{name}.png")], input=bytes(buf), check=True)
    print(name, f"{W}x{H}")
    for d, f in zip(DIRS, feet): print("  pés", d, f)

def attack(h, d):
    s = MIRROR.get(d, d); g = "claw_light_back" if s in ("north","north-east") else "claw_light_clean"
    return [cell(p, s != d) for p in sorted((h/"animations"/g/s).glob("*.png"))]

h = SRC/"encourado_v3b"
sheet("encourado", [[cell(h/"rotations"/f"{d}.png")] + [cell(p) for p in sorted((h/"animations/walk"/d).glob("*.png"))] + attack(h, d) for d in DIRS])
sheet("esfomeado", [[cell(SRC/"esfomeado_v1/rotations"/f"{d}.png")] for d in DIRS])
(OUT/"sheets.json").write_text(json.dumps({"cell":[C,C],"pivot":"center","rows":DIRS,"encourado":{"idle":[0,0],"walk":[1,6],"claw_light":[7,12]},"esfomeado":{"idle":[0,0]}}, indent=2)+"\n")
