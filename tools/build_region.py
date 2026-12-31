"""Gera data/world/demo_regiao.json: o mapa contínuo da Demo v1.

Uso: python3 tools/build_region.py. O JSON também pode ser editado à mão; rodar de novo sobrescreve.
"""
import json
import random
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
W, H = 1760, 1280
YARD = (160, 96, 672, 512)  # x, y, w, h
GATE_X, GATE_Y = 496, 608
BODEGA = (272, 120)

NAMES = json.loads((ROOT / "assets/map/props/props_hub_e_caatinga.json").read_text())["props"]
sheet = Image.open(ROOT / "assets/map/props/props_hub_e_caatinga.png").convert("RGBA")


def foot(cell):
    box = sheet.crop((cell % 6 * 64, cell // 6 * 64, cell % 6 * 64 + 64, cell // 6 * 64 + 64)).getbbox()
    return box[3]


def prop(name, w=0, h=0, shots=True, sight=True):
    cell = NAMES.index(name)
    return {"cell": cell, "foot": foot(cell), "w": w, "h": h, "blocksShots": shots, "blocksSight": sight}


props = {
    "ponto_riscado": prop("ponto_riscado"),
    "cruzeiro_encruzilhada": prop("cruzeiro_encruzilhada", 40, 14, False, False),
    "cerca_horizontal": prop("cerca_horizontal"),
    "cerca_vertical": prop("cerca_vertical"),
    "lajedo_grande": prop("lajedo_grande", 46, 20),
    "pilha_pedras": prop("pilha_pedras", 36, 14),
    "jurema_seca": prop("jurema_seca", 14, 10),
    "moita_espinhosa": prop("moita_espinhosa", 26, 9, False, False),
    "ossada_cranio": prop("ossada_cranio"),
    "placa_encruzilhada": prop("placa_encruzilhada", 10, 6, False, False),
    "mandacaru": {"tile": "cactus", "foot": Image.open(ROOT / "assets/tiles/cactus.png").height - 3, "w": 20, "h": 14},
}

places, solids = [], []
put = lambda kind, x, y: places.append({"kind": kind, "x": x, "y": y})

# Terreiro: cerca em volta, porteira embaixo.
x0, y0, w, h = YARD
x1, y1 = x0 + w, y0 + h
for x in range(x0 + 30, x1, 61):
    put("cerca_horizontal", x, y0 + 4)
    if abs(x - GATE_X) > 56:
        put("cerca_horizontal", x, y1 + 4)
for y in range(y0 + 58, y1 + 8, 56):
    put("cerca_vertical", x0, y)
    put("cerca_vertical", x1, y)
gap = 27
solids += [[x0 - 4, y0 - 4, w + 8, 8], [x0 - 4, y0, 8, h], [x1 - 4, y0, 8, h],
           [x0 - 4, y1 - 4, GATE_X - gap - x0 + 4, 8], [GATE_X + gap, y1 - 4, x1 - GATE_X - gap + 4, 8]]

bodega = json.loads((ROOT / "assets/map/bodega/bodega_encruzilhada.json").read_text())
for b in bodega["collision_boxes_px"]:
    solids.append([BODEGA[0] + b["x"], BODEGA[1] + b["y"], b["w"], b["h"]])
# O JSON da Bodega deixa livre o canto direito do fundo, atrás do banco: aqui ele fecha.
solids.append([BODEGA[0] + 196, BODEGA[1] + 42, 36, 74])
chair = bodega["anchor_points_px"]["compadre_fulo_rocking_chair"]
fulo = (BODEGA[0] + chair[0] + 26, BODEGA[1] + chair[1] + 12)
solids.append([fulo[0] - 17, fulo[1] - 10, 48, 12])
counter = bodega["anchor_points_px"]["counter_interact_zone"]
ponto = (fulo[0] - 14, fulo[1] + 78)
put("ponto_riscado", ponto[0], ponto[1] + 12)
put("cruzeiro_encruzilhada", 716, 372)
put("placa_encruzilhada", GATE_X + 58, GATE_Y + 52)
put("jurema_seca", 208, 200)
put("mandacaru", 786, 164)
put("pilha_pedras", 214, 560)
put("ossada_cranio", 770, 560)

camps = [
    (496, 850, dict(caititu=4), dict(caititu=1)),
    (190, 960, dict(caititu=3, peba=1), dict(caititu=1)),
    (850, 880, dict(caititu=3, xiquexique=2), dict(carcara=1)),
    (1060, 620, dict(carcara=3, caititu=2), dict(caititu=2)),
    (1080, 1110, dict(peba=2, caititu=4), dict(caititu=2)),
    (1400, 880, dict(boi=1, caititu=4), dict(caititu=2)),
    (1450, 430, dict(xiquexique=2, carcara=2, peba=1), dict(caititu=2)),
    (1080, 220, dict(caititu=6), dict(caititu=2)),
    (430, 1150, dict(xiquexique=1, carcara=2), dict(caititu=2)),
    (1580, 1130, dict(boi=1, xiquexique=2, peba=1), dict(caititu=2)),
    (1610, 180, dict(boi=1, carcara=2), dict(caititu=2)),
]

# Trilha: da porteira para o sul, depois leste, com um ramal ao norte.
trail = [[448, 576, 96, 192], [464, 704, 704, 64], [1120, 320, 64, 448], [1120, 320, 448, 64], [1120, 704, 64, 320], [1120, 960, 512, 64],
         [288, 704, 240, 64], [288, 704, 64, 352]]

rng = random.Random(1631)
taken = []


def clear(x, y, room):
    if x < 40 or y < 60 or x > W - 40 or y > H - 24:
        return False
    if x0 - 60 < x < x1 + 60 and y0 - 60 < y < y1 + 70:
        return False
    if any(t[0] - 34 < x < t[0] + t[2] + 34 and t[1] - 8 < y < t[1] + t[3] + 34 for t in trail):
        return False
    return all((x - a) ** 2 + ((y - b) * 1.3) ** 2 > (room + r) ** 2 for a, b, r in taken)


# Um lajedo ao alcance de cada bando: cobertura contra espinho e parede para o boi.
for cx, cy, *_ in camps:
    taken.append((cx, cy, 34))
for cx, cy, *_ in camps:
    for _ in range(60):
        x, y = cx + rng.choice([-1, 1]) * rng.randint(88, 150), cy + rng.randint(-90, 90)
        if clear(x, y, 34):
            put("lajedo_grande", x, y)
            taken.append((x, y, 34))
            break
for kind, count, room in [("lajedo_grande", 9, 36), ("mandacaru", 13, 30), ("jurema_seca", 22, 30), ("pilha_pedras", 16, 26),
                          ("moita_espinhosa", 26, 24), ("ossada_cranio", 11, 26)]:
    done = 0
    for _ in range(900):
        if done == count:
            break
        x, y = rng.randint(40, W - 40), rng.randint(70, H - 24)
        if clear(x, y, room):
            put(kind, x, y)
            taken.append((x, y, room))
            done += 1

box = lambda b: dict(zip("xywh", b))
region = {
    "width": W, "height": H, "safeZone": box(YARD),
    "pontoRiscado": {"x": ponto[0], "y": ponto[1]}, "bodega": {"x": BODEGA[0], "y": BODEGA[1]},
    "fulo": {"x": fulo[0], "y": fulo[1]}, "balcao": {"x": BODEGA[0] + counter[0], "y": BODEGA[1] + counter[1]},
    "boneco": {"x": 300, "y": 470}, "porteira": {"x": GATE_X, "y": GATE_Y},
    "porteiraBox": box([GATE_X - gap, GATE_Y - 4, gap * 2, 8]), "talkRange": 54,
    "solids": [box(b) for b in solids], "props": props, "trail": [box(t) for t in trail],
    "camps": [{"x": x, "y": y, "enemies": e, "night": n} for x, y, e, n in camps],
    "places": places,
}
lines = ["{", '  // Gerado por tools/build_region.py. Pode ser editado à mão.']
for i, (key, value) in enumerate(region.items()):
    comma = "," if i < len(region) - 1 else ""
    if isinstance(value, list):
        lines.append(f'  "{key}": [')
        lines += [f"    {json.dumps(v)}{',' if j < len(value) - 1 else ''}" for j, v in enumerate(value)]
        lines.append(f"  ]{comma}")
    else:
        lines.append(f'  "{key}": {json.dumps(value)}{comma}')
(ROOT / "data/world/demo_regiao.json").write_text("\n".join(lines + ["}"]) + "\n", encoding="utf-8")
print(len(places), "peças,", len(camps), "bandos")
