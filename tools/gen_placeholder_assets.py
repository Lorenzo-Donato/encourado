#!/usr/bin/env python3
"""Gera o mandacaru e os sons PROVISÓRIOS de ENCOURADO. Só biblioteca padrão, saída determinística.

Uso: python3 tools/gen_placeholder_assets.py
"""
import math, random, struct, wave, zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent / "assets"
INK = (24, 14, 18)
BLOOD, EMBER = (150, 22, 34), (255, 74, 48)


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


def mandacaru():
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
    tone("denied", 0.12, lambda t, p: math.copysign(1, math.sin(2 * math.pi * 96 * t)) * math.exp(-t * 26), 0.3)
    n8 = noise(8, 0.8)
    tone("block", 0.2, lambda t, p: (math.sin(2 * math.pi * 1240 * t) + 0.7 * math.sin(2 * math.pi * 1873 * t)) * math.exp(-t * 26) + n8() * math.exp(-t * 70), 0.55)
    tone("spit", 0.22, lambda t, p: math.sin(2 * math.pi * (300 - 700 * t) * t) * math.exp(-t * 14) + 0.5 * n8() * math.exp(-t * 30), 0.5)
    tone("devour", 0.65, lambda t, p: (n5() * (0.5 + 0.5 * math.sin(t * 60)) + 0.7 * math.sin(2 * math.pi * 52 * t)) * math.sin(math.pi * p) ** 0.6, 0.85)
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
    mandacaru(); sounds()
    print("Assets provisórios gerados em", ROOT)
