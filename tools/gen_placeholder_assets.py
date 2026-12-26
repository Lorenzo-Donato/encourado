#!/usr/bin/env python3
"""Gera sprites, tiles e sons PROVISÓRIOS de ENCOURADO. Só biblioteca padrão, saída determinística.

Uso: python3 tools/gen_placeholder_assets.py
Sprites: quadros de 48x48, pés em (24, 43), luz de cima à esquerda.
Colunas: 0 parado, 1 passo A, 2 passo B, 3 preparação, 4 golpe, 5 ferido. Linhas: baixo, direita, cima.
"""
import math, random, struct, wave, zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent / "assets"
F = 48
INK = (24, 14, 18)
LEATHER, LEATHER_D, LEATHER_L = (142, 78, 42), (94, 48, 32), (188, 116, 62)
BLOOD, EMBER = (150, 22, 34), (255, 74, 48)
SKIN = (74, 52, 58)
BONE, BONE_D, BONE_L = (212, 196, 160), (150, 128, 104), (240, 230, 200)
ASH, ASH_D, ASH_L = (124, 106, 104), (84, 66, 72), (164, 144, 134)
STEEL = (206, 208, 204)


class Canvas:
    def __init__(self, w, h):
        self.w, self.h, self.p = w, h, {}

    def dot(self, x, y, c):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < self.w and 0 <= y < self.h:
            self.p[x, y] = c

    def rect(self, x, y, w, h, c):
        for j in range(h):
            for i in range(w):
                self.dot(x + i, y + j, c)

    def oval(self, cx, cy, rx, ry, c, light=None, dark=None):
        for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
                u, v = (x - cx) / rx, (y - cy) / ry
                if u * u + v * v <= 1:
                    s = u * 0.6 + v
                    self.dot(x, y, light if light and s < -0.6 else dark if dark and s > 0.5 else c)

    def line(self, x0, y0, x1, y1, c, t=1):
        n = int(max(abs(x1 - x0), abs(y1 - y0))) * 2 + 1
        for i in range(n + 1):
            x, y = x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n
            for a in range(t):
                for b in range(t):
                    self.dot(x + a - (t - 1) / 2, y + b - (t - 1) / 2, c)

    def outline(self, c=INK):
        edge = {(x + a, y + b) for x, y in self.p for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))} - set(self.p)
        for x, y in edge:
            self.dot(x, y, c)

    def paste(self, other, ox, oy):
        for (x, y), c in other.p.items():
            self.dot(x + ox, y + oy, c)

    def save(self, path):
        path.parent.mkdir(parents=True, exist_ok=True)
        raw = bytearray()
        for y in range(self.h):
            raw.append(0)
            for x in range(self.w):
                c = self.p.get((x, y))
                raw += bytes((*c, 255)) if c else b"\0\0\0\0"
        chunk = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
        path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", self.w, self.h, 8, 6, 0, 0, 0))
                         + chunk(b"IDAT", zlib.compress(bytes(raw), 9)) + chunk(b"IEND", b""))


def encourado(row, col):
    """Manifestação provisória: chapéu de couro de copa redonda e aba curta, gibão, peitoral e perneiras."""
    c = Canvas(F, F)
    bob = -1 if col in (1, 2) else 0
    crouch = 2 if col == 3 else 0
    lean = {3: -2, 4: 3}.get(col, 0) if row == 1 else 0
    la, lb = {1: (-3, 0), 2: (0, -3)}.get(col, (0, 0))
    # perneiras
    if row == 1:
        sw = {1: 4, 2: -4, 3: 2, 4: 5}.get(col, 1)
        c.line(23, 32, 23 - sw, 41, LEATHER_D, 4)
        c.line(25, 32, 25 + sw, 41, LEATHER, 4)
        c.rect(23 + sw, 42, 6, 2, INK); c.rect(21 - sw, 42, 6, 2, INK)
    else:
        c.rect(18, 31, 5, 11 + la, LEATHER); c.rect(25, 31, 5, 11 + lb, LEATHER_D)
        c.rect(17, 41 + la, 6, 3, INK); c.rect(25, 41 + lb, 6, 3, INK)
    y = bob + crouch
    # gibão, mais largo na barra
    for j in range(15):
        half = 7 + (j > 9) + (j < 4)
        c.rect(24 - half + lean * (14 - j) // 14, 19 + y + j, half * 2, 1, LEATHER)
    c.rect(17 + lean, 20 + y, 3, 12, LEATHER_L); c.rect(29, 21 + y, 2, 13, LEATHER_D)
    if row == 0:
        c.rect(21, 20 + y, 6, 10, BLOOD); c.rect(23, 20 + y, 1, 10, (96, 14, 28))      # peitoral
        for j in (22, 25, 28):
            c.dot(20, j + y, BONE); c.dot(27, j + y, BONE)                              # pespontos
    elif row == 2:
        c.line(18, 21 + y, 29, 30 + y, LEATHER_D); c.line(29, 21 + y, 18, 30 + y, LEATHER_D)
    else:
        c.rect(27 + lean, 21 + y, 3, 9, BLOOD)
    # braços e luvas
    arms = {3: ((14, 16), (33, 20)), 4: ((12, 28), (36, 24)), 5: ((11, 20), (36, 19))}.get(col, ((13, 32), (34, 32)))
    if row == 1:
        hand = {3: (13, 20), 4: (38, 25), 1: (29, 31), 2: (20, 31), 5: (17, 19)}.get(col, (25, 32))
        c.line(23 + lean, 22 + y, hand[0], hand[1] + y, LEATHER_D, 4)
        c.rect(hand[0] - 1, hand[1] + y - 1, 4, 4, SKIN)
    else:
        for (hx, hy), sx in zip(arms, (17, 30)):
            c.line(sx, 22 + y, hx, hy + y, LEATHER_D if sx == 30 else LEATHER, 4)
            c.rect(hx - 1, hy + y - 1, 4, 4, SKIN)
    # cabeça
    hx, hy = 24 + lean, 14 + y
    c.oval(hx, hy, 5.5, 5.5, SKIN)
    if row == 0:
        c.rect(hx - 3, hy + 1, 2, 2, EMBER); c.rect(hx + 2, hy + 1, 2, 2, EMBER)
        c.rect(hx - 2, hy + 5, 5, 1, LEATHER_D)                                         # barbicacho
    elif row == 1:
        c.rect(hx + 3, hy + 1, 2, 2, EMBER)
    c.oval(hx, hy - 2, 10, 3, LEATHER_D)
    c.oval(hx, hy - 3, 9.5, 2.4, LEATHER)
    c.oval(hx, hy - 6, 6, 4.6, LEATHER, LEATHER_L, LEATHER_D)
    c.rect(hx - 5, hy - 4, 11, 1, BONE_D)
    c.outline()
    return c


def esfomeado(row, col):
    """Bicho seco e corcunda, só costela, boca e garras."""
    c = Canvas(F, F)
    y = (-1 if col in (1, 2) else 0) + (3 if col == 3 else 0)
    a, b = {1: (-3, 1), 2: (1, -3)}.get(col, (0, 0))
    side = row == 1
    c.line(21, 34, 18 + a, 42, ASH_D, 2); c.line(27, 34, 30 + b, 42, ASH_D, 2)
    c.rect(16 + a, 42, 4, 2, ASH_D); c.rect(29 + b, 42, 4, 2, ASH_D)
    c.oval(24, 30 + y, 6.5, 7, ASH, ASH_L, ASH_D)
    for j in (27, 30, 33):
        c.line(20, j + y, 27, j + y, ASH_D)
    reach = {3: ((13, 22), (36, 22)), 4: ((17, 40), (33, 40)), 5: ((11, 25), (37, 24))}.get(col, ((14, 36), (33, 36)))
    if side:
        reach = {3: ((16, 22), (22, 18)), 4: ((36, 29), (38, 34))}.get(col, ((27 + a, 38), (32 + b, 36)))
    for (hx, hy), sx in zip(reach, (19, 28)):
        c.line(sx, 27 + y, hx, hy + y, ASH, 2)
        for k in (-1, 1):
            c.line(hx + k, hy + y, hx + k * 2, hy + y + 3, BONE)
    hx = 24 + (4 if side else 0)
    c.oval(hx, 20 + y, 6, 5.5, ASH, ASH_L, ASH_D)
    c.line(hx - 5, 17 + y, hx - 8, 12 + y, ASH_D, 2); c.line(hx + 4, 17 + y, hx + 7, 12 + y, ASH_D, 2)
    if row != 2:
        off = 2 if side else 0
        c.rect(hx - 3 + off, 19 + y, 2, 2, (250, 214, 90)); c.rect(hx + 2 + off, 19 + y, 2, 2, (250, 214, 90))
        gap = 3 if col in (3, 4) else 2
        c.rect(hx - 3 + off, 22 + y, 7, gap, (60, 14, 22))
        for k in (-3, 0, 3):
            c.dot(hx + k + off, 22 + y, BONE_L)
    c.outline()
    return c


def ossada(row, col):
    """Carcaça de boi que se levantou da seca. Grande, lenta, chifres largos."""
    c = Canvas(F, F)
    y = (-1 if col in (1, 2) else 0) + (2 if col == 3 else 0)
    a, b = {1: (-2, 0), 2: (0, -2)}.get(col, (0, 0))
    c.rect(15, 33, 6, 9 + a, BONE_D); c.rect(27, 33, 6, 9 + b, BONE_D)
    c.rect(14, 41 + a, 8, 3, LEATHER_D); c.rect(26, 41 + b, 8, 3, LEATHER_D)
    c.oval(24, 26 + y, 12.5, 10.5, LEATHER_D)
    c.oval(24, 24 + y, 11.5, 8.5, (112, 70, 50), LEATHER)
    for k in range(-2, 3):
        c.line(24 + k * 4, 19 + y + abs(k), 24 + k * 5, 32 + y - abs(k), BONE, 2)
    up = {3: -13, 4: 9, 5: -4}.get(col, 6)
    for sx, s in ((12, -1), (35, 1)):
        c.line(sx, 22 + y, sx + s * 4, 26 + y + up, BONE_D, 5)
        c.oval(sx + s * 4, 27 + y + up, 4, 3.6, BONE, BONE_L, BONE_D)
    hx = 24 + (6 if row == 1 else 0)
    hy = 13 + y + (3 if col == 4 else 0)
    for s in (-1, 1):
        c.line(hx + s * 4, hy - 2, hx + s * 11, hy - 4, BONE_L, 3); c.line(hx + s * 11, hy - 4, hx + s * 13, hy - 10, BONE_L, 2)
    c.oval(hx, hy, 6.5, 6, BONE, BONE_L, BONE_D)
    if row != 2:
        c.oval(hx + (2 if row == 1 else 0), hy + 6, 4.2, 4.5, BONE, BONE_L, BONE_D)
        c.rect(hx - 4, hy, 3, 3, INK); c.rect(hx + 2, hy, 3, 3, INK)
        c.dot(hx - 3, hy + 1, EMBER); c.dot(hx + 3, hy + 1, EMBER)
        c.dot(hx - 1, hy + 8, INK); c.dot(hx + 2, hy + 8, INK)
    c.outline()
    return c


def sheet(name, fn):
    s = Canvas(F * 6, F * 3)
    for r in range(3):
        for k in range(6):
            s.paste(fn(r, k), k * F, r * F)
    s.save(ROOT / "sprites" / f"{name}.png")


def ground():
    s = Canvas(32 * 6, 32)
    for t in range(6):
        rnd = random.Random(100 + t)
        base = [(184, 150, 112), (188, 155, 117), (179, 145, 108)]
        for y in range(32):
            for x in range(32):
                s.dot(t * 32 + x, y, base[0] if rnd.random() < 0.94 else rnd.choice(base[1:]))
        for _ in range([1, 2, 0, 3, 1, 1][t]):  # rachaduras
            x, y = rnd.randint(5, 26), rnd.randint(4, 12)
            for _ in range(rnd.randint(8, 16)):
                if 0 < x < 31 and 0 < y < 31:
                    s.dot(t * 32 + x, y, (142, 106, 80)); s.dot(t * 32 + x, y + 1, (202, 170, 130))
                x += rnd.choice((-1, 0, 1)); y += rnd.choice((0, 1, 1))
        if t == 4:
            for _ in range(5):
                x, y = rnd.randint(4, 26), rnd.randint(6, 26)
                s.rect(t * 32 + x, y, 3, 2, (150, 122, 100)); s.dot(t * 32 + x, y, (208, 182, 146))
        if t == 5:
            for k in range(-3, 4):
                s.line(t * 32 + 16, 22, t * 32 + 16 + k * 2, 13 + abs(k), (156, 142, 84))
    s.save(ROOT / "tiles" / "ground.png")


def props():
    rock = Canvas(72, 56)
    rock.oval(36, 36, 33, 18, (118, 100, 96), (160, 140, 128), (78, 62, 68))
    rock.oval(26, 24, 18, 13, (130, 112, 104), (174, 154, 138), (92, 76, 78))
    rock.line(40, 24, 48, 40, (78, 62, 68)); rock.line(48, 40, 45, 48, (78, 62, 68))
    rock.outline(); rock.save(ROOT / "tiles" / "rock.png")
    g, gd, gl = (74, 104, 62), (46, 70, 52), (114, 142, 78)
    cactus = Canvas(48, 72)
    cactus.rect(20, 10, 9, 60, g)
    for x, top, join in ((8, 24, 42), (34, 16, 36)):
        cactus.rect(x, top, 7, join - top + 5, g); cactus.rect(min(x, 20), join, abs(20 - x) + 7, 6, g)
        cactus.rect(x, top, 2, join - top, gl); cactus.rect(x + 5, top, 2, join - top, gd)
    cactus.rect(20, 10, 2, 60, gl); cactus.rect(24, 10, 1, 60, gd); cactus.rect(27, 10, 2, 60, gd)
    cactus.oval(24, 9, 3, 2.5, BLOOD, EMBER)
    cactus.outline(); cactus.save(ROOT / "tiles" / "cactus.png")


SR = 22050


def tone(path, dur, fn, gain=0.8):
    n = int(SR * dur)
    s = [fn(i / SR, i / n) for i in range(n)]
    write_wav(path, s, gain)


def write_wav(name, s, gain=0.8):
    peak = max(1e-6, max(abs(v) for v in s))
    path = ROOT / "audio" / f"{name}.wav"
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(b"".join(struct.pack("<h", int(v / peak * gain * 32000)) for v in s))


def noise(seed, smooth):
    rnd, state = random.Random(seed), [0.0]
    def f():
        state[0] += (rnd.uniform(-1, 1) - state[0]) * smooth
        return state[0]
    return f


def sounds():
    n = noise(1, 0.35)
    tone("swing", 0.13, lambda t, p: n() * math.sin(math.pi * p) ** 2, 0.35)
    n2 = noise(2, 0.16)
    tone("swing_heavy", 0.24, lambda t, p: n2() * math.sin(math.pi * p) ** 2, 0.5)
    n3 = noise(3, 0.6)
    tone("hit", 0.14, lambda t, p: n3() * math.exp(-t * 60) + 0.8 * math.sin(2 * math.pi * (170 - 380 * t) * t) * math.exp(-t * 28), 0.7)
    n4 = noise(4, 0.4)
    tone("hit_heavy", 0.32, lambda t, p: n4() * math.exp(-t * 32) + math.sin(2 * math.pi * (105 - 90 * t) * t) * math.exp(-t * 12), 0.95)
    n5 = noise(5, 0.5)
    tone("kill", 0.3, lambda t, p: n5() * math.exp(-t * 14) * (0.6 + 0.4 * math.sin(t * 190)) + 0.5 * math.sin(2 * math.pi * 80 * t) * math.exp(-t * 16), 0.7)
    tone("hurt", 0.3, lambda t, p: math.copysign(1, math.sin(2 * math.pi * (150 - 190 * t) * t)) * math.exp(-t * 11) * 0.5 + n5() * math.exp(-t * 24), 0.6)
    n6 = noise(6, 0.1)
    tone("dodge", 0.17, lambda t, p: n6() * math.sin(math.pi * p), 0.35)
    tone("dash", 0.26, lambda t, p: n2() * math.sin(math.pi * p ** 0.5) + 0.2 * math.sin(2 * math.pi * 70 * t) * (1 - p), 0.5)
    n7 = noise(7, 0.25)
    tone("slam", 0.4, lambda t, p: n7() * math.exp(-t * 18) + math.sin(2 * math.pi * 58 * t) * math.exp(-t * 9), 0.9)
    tone("wave", 1.1, lambda t, p: sum(math.sin(2 * math.pi * f * t) / (k + 1) for k, f in enumerate((98, 147, 196.5, 233))) * min(1, t * 18) * math.exp(-t * 3), 0.55)
    tone("death", 1.4, lambda t, p: math.sin(2 * math.pi * (92 - 34 * p) * t) * math.exp(-t * 2.2) + n6() * math.exp(-t * 3), 0.8)
    percussion()


def percussion():
    """Laço de zabumba, bacalhau e triângulo sobre a célula rítmica do baião. Sem melodia citada."""
    step, bars = 60 / 126 / 4, 4
    total = int(SR * step * 16 * bars)
    out = [0.0] * total
    rnd = random.Random(9)
    def add(at, dur, fn, g):
        i0 = int(at * step * SR)
        for i in range(int(dur * SR)):
            out[(i0 + i) % total] += g * fn(i / SR)
    boom = lambda t: math.sin(2 * math.pi * (62 * t + 1.6 * (1 - math.exp(-t * 32)))) * math.exp(-t * 9)
    slap = lambda t: rnd.uniform(-1, 1) * math.exp(-t * 55)
    ting = lambda d: lambda t: (math.sin(2 * math.pi * 4100 * t) + 0.6 * math.sin(2 * math.pi * 6230 * t)) * math.exp(-t * d)
    for bar in range(bars):
        o = bar * 16
        for s in (0, 3, 8, 11): add(o + s, 0.35, boom, 1.0 if s % 8 == 0 else 0.8)
        for s in (6, 14) + ((13, 15) if bar == bars - 1 else ()): add(o + s, 0.09, slap, 0.33)
        for s in range(16): add(o + s, 0.12, ting(14 if s % 4 == 2 else 60), 0.11 if s % 4 == 2 else 0.055)
        for s, f in ((0, 49), (8, 49 if bar % 2 == 0 else 58.27)):
            add(o + s, step * 7, lambda t, f=f: math.tanh(2.5 * math.sin(2 * math.pi * f * t)) * math.exp(-t * 1.6), 0.28)
    write_wav("combat_loop", out, 0.6)


if __name__ == "__main__":
    for n, fn in (("encourado", encourado), ("esfomeado", esfomeado), ("ossada", ossada)):
        sheet(n, fn)
    ground(); props(); sounds()
    print("Assets provisórios gerados em", ROOT)
