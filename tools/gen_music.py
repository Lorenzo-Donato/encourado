#!/usr/bin/env python3
"""Gera a trilha da Demo v1.1 (forró pé-de-serra com heavy metal), por síntese, em loops exatos.

Uso:
  pip install -r tools/music/requirements.txt      (e ffmpeg com libvorbis no PATH)
  python3 tools/gen_music.py                       gera as três faixas em assets/audio
  python3 tools/gen_music.py --only dia --out /tmp/x --stems
  python3 tools/gen_music.py --set distorcao=1.4 --set dia.sanfona=0 --set bpm_caatinga=150
  python3 tools/gen_music.py --check               só confere os .ogg que já existem

Volumes (dB), BPM e distorção ficam em tools/music/mix.json; notas e ritmo em tools/music/score.py.
O loop não estala porque tudo é somado num anel: a cauda do último compasso soa sobre o primeiro.
"""
import argparse, json, subprocess, sys
from pathlib import Path

import numpy as np
import pyloudnorm
from scipy.ndimage import maximum_filter1d, uniform_filter1d
from scipy.signal import butter, resample, sosfreqz

sys.path.insert(0, str(Path(__file__).resolve().parent / "music"))
import instruments as ins
import score
from instruments import SR

AUDIO = Path(__file__).resolve().parent.parent / "assets" / "audio"
NAMES = {"hub": "hub_bodega_base", "dia": "caatinga_dia_forro_metal", "noite": "caatinga_noite_zumbi_layer"}
BARS = 16


def db(x):
    return 10 ** (x / 20)


# ---- Processos circulares: a entrada é um período do loop, a saída também.

def response(x, h):
    return np.fft.irfft(np.fft.rfft(x, axis=-1) * h, x.shape[-1], axis=-1)


def cut(x, freq, kind, order=4):
    w = np.fft.rfftfreq(x.shape[-1], 1 / SR)
    return response(x, sosfreqz(butter(order, freq, kind, fs=SR, output="sos"), w, fs=SR)[1])


def eq(x, points):
    """Curva em dB por frequência, em fase mínima (sem pré-eco nos ataques)."""
    n = x.shape[-1]
    f = np.fft.rfftfreq(n, 1 / SR)
    gain = np.interp(np.log2(np.maximum(f, 10)), np.log2([p[0] for p in points]), [p[1] for p in points]) * np.log(10) / 20
    cepstrum = np.fft.irfft(gain, n)
    cepstrum[1: (n + 1) // 2] *= 2
    cepstrum[n // 2 + 1:] = 0
    return response(x, np.exp(np.fft.rfft(cepstrum, n)))


def follow(level, attack, release):
    """Envoltória circular simples: máximo local suavizado."""
    peak = maximum_filter1d(level, int(attack * SR) * 2 + 1, axis=-1, mode="wrap")
    return uniform_filter1d(peak, int(release * SR), axis=-1, mode="wrap")


def compress(x, threshold, ratio, release=0.12):
    level = follow(np.max(np.abs(np.atleast_2d(x)), axis=0), 0.004, release)
    over = np.maximum(0, 20 * np.log10(level + 1e-9) - threshold)
    return x * db(-over * (1 - 1 / ratio))


def limit(x, ceiling):
    """Limitador com antecipação, medindo o pico entre amostras."""
    up = resample(x, x.shape[-1] * 4, axis=-1)
    peak = np.abs(up).max(axis=0).reshape(-1, 4).max(axis=1)
    need = np.minimum(1, ceiling / np.maximum(peak, 1e-9))
    size = int(0.003 * SR) | 1
    gain = -maximum_filter1d(-need, size, mode="wrap")
    return x * uniform_filter1d(gain, size, mode="wrap")


def reverb(x, life, seed, low=250, high=5200):
    n = x.shape[-1]
    t = np.arange(min(n, int(life * 1.4 * SR))) / SR
    rng = np.random.default_rng(seed)
    out = np.zeros((2, n))
    for ch in range(2):
        ir = np.zeros(n)
        ir[: len(t)] = rng.standard_normal(len(t)) * 10 ** (-3 * t / life) * np.clip((t - 0.012) / 0.01, 0, 1)
        ir /= np.sqrt(np.sum(ir ** 2))
        out[ch] = response(x[ch], np.fft.rfft(ir))
    return cut(cut(out, low, "high", 2), high, "low", 2)


def amp(x, drive, tone=0.0):
    """Ampli de metal: aperta o grave, empurra o médio, duas válvulas a 4x e caixa de 4 falantes."""
    x = x / (np.sqrt(np.mean(x[np.abs(x) > 1e-4] ** 2)) + 1e-9) * 0.2
    x = eq(x, [(20, -40), (70, -10), (110, -3), (300, 0), (750, 6), (1600, 4), (5000, 0), (12000, -12)])
    up = resample(x, len(x) * 4)
    up = np.tanh(9 * drive * up + 0.12) - np.tanh(0.12)
    up = np.tanh(2.2 * up - 0.25 * np.abs(up))
    y = resample(up, len(x))
    return eq(y - y.mean(), [(20, -40), (55, -4), (80, 10), (125, 13), (220, 8), (450, 0), (800, -5), (1500, -4 + tone), (2700, 1 + tone),
                  (4200, 0 + tone), (5400, -10), (7500, -28), (12000, -60)]) * 0.5


# ---- Faixa

class Track:
    def __init__(self, bpm):
        self.n = round(BARS * 4 * 60 / bpm * SR)
        self.step = self.n / (BARS * 16)   # semicolcheia, em amostras
        self.buses = {}

    def dur(self, steps):
        return steps * self.step / SR

    def ring(self, steps, sound, into, gain=1.0, late=0.0):
        """Soma no anel: o que passa do fim cai no começo."""
        start = int(round(steps * self.step + late * SR))
        np.add.at(into, np.arange(start, start + len(sound)) % self.n, sound * gain)

    def mono(self):
        return np.zeros(self.n)

    def put(self, name, left, right=None):
        self.buses[name] = np.stack([left, left if right is None else right])


def pan(x, p):
    return x * np.cos((p + 1) * np.pi / 4) * 1.414, x * np.sin((p + 1) * np.pi / 4) * 1.414


def scale_step(note, scale, steps):
    """Sobe ou desce "steps" graus dentro do modo."""
    ladder = sorted(ins.midi(f"{n}{o}") for n in scale for o in range(1, 8))
    return ladder[ladder.index(ins.midi(note)) + steps]


def guitars(tr, notes, drive, seed, tone=0.0):
    """Mesma parte gravada duas vezes, uma em cada lado, com erro humano de tempo."""
    sides = []
    for side in range(2):
        rng = np.random.default_rng(seed + side)
        di = tr.mono()
        for i, (at, name, length) in enumerate(notes):
            how, root = name[-1], name[:-1]
            take = seed + side * 37 + i % 4
            if how == "t":
                # Palhetada alternada: para cima um pouco mais fraca.
                s, g = ins.fade(ins.corda(ins.hz(root), tr.dur(length) * 0.98, 1.2, 0.4, 4000, take), 0.0004, 0.006), 0.8 if at % 2 else 1.0
            else:
                s, g = ins.acorde(root, tr.dur(length) * (0.8 if how == "." else 0.95), how == ".", take), 0.85 if how == "." else 1.0
            tr.ring(at, s, di, g * rng.uniform(0.94, 1.04), rng.uniform(0, 0.005) + side * 0.004)
        sides.append(amp(di, drive * (1 + 0.08 * side), tone + 0.6 * side))
    return sides


def lead(tr, notes, drive, seed):
    di = tr.mono()
    for i, (at, note, length) in enumerate(notes):
        tr.ring(at, ins.solo(note, tr.dur(length) * 0.98, seed + i, bend=1.0 if length >= 3 else 0), di)
    if not di.any():
        return di
    y = amp(di, drive * 0.8, -1)
    # Eco de colcheia pontuada.
    d = int(round(3 * tr.step))
    return y + 0.28 * np.roll(y, d) + 0.10 * np.roll(y, 2 * d)


def bass(tr, notes, soft=False):
    di = tr.mono()
    for i, (at, note, length) in enumerate(notes):
        tr.ring(at, ins.baixo(note, tr.dur(length) * 0.92, i % 5, soft), di)
    x = cut(di, 45, "high", 2)
    if soft:
        return cut(np.tanh(3 * x), 900, "low", 2) * 0.6
    # Grave limpo mais médio sujo: no celular é o sujo que conta a nota.
    dirt = cut(cut(np.tanh(14 * x), 180, "high", 2), 2600, "low", 2)
    return 0.8 * np.tanh(4 * cut(x, 220, "low", 2)) + 0.14 * dirt


def accordion(tr, notes, cfg, harmony=(), seed=0, **reed):
    left, right = tr.mono(), tr.mono()
    rng = np.random.default_rng(seed)
    for at, note, length in notes:
        bar = int(at // 16) + 1
        voices = [(ins.midi(note), 1.0, 0.12)]
        if bar in harmony:
            voices.append((scale_step(note, score.NORDESTINO, -2), 0.6, -0.25))
        accent = 1.0 if at % 16 in (0, 3, 6, 11) else 0.86
        for pitch, level, side in voices:
            s = ins.palheta(pitch, tr.dur(length) * 0.93, level * accent, cfg["sanfona_musette_cents"], swell=0.25 if length >= 3 else 0, **reed)
            l, r = pan(s, side)
            late = rng.uniform(0, 0.006)
            tr.ring(at, l, left, late=late)
            tr.ring(at, r, right, late=late)
    x = np.stack([left, right])
    return eq(x, [(20, -40), (150, -12), (260, 0), (900, 1), (1900, 4), (3200, 3), (5500, -3), (11000, -16)])


def drums(tr, hits, sound, seed=0):
    """hits: [(semicolcheia, volume, argumento do som)]."""
    out, rng = tr.mono(), np.random.default_rng(seed)
    for i, (at, level, arg) in enumerate(hits):
        tr.ring(at, sound(arg, i % 4), out, level * rng.uniform(0.95, 1.03), rng.uniform(0, 0.0025))
    return out


# ---- As três faixas

def day(cfg):
    tr = Track(cfg["bpm_caatinga"])
    kick, stick, bell, crash = [], [], [], []
    for b in range(BARS):
        o = b * 16
        fill, half = b in (7, 15), b in (12, 13, 14)
        # Baião: colcheia pontuada e semicolcheia presa, duas vezes por compasso.
        kick += [(o, 1, "fechada"), (o + 3, 1, "aberta"), (o + 8, .95, "fechada"), (o + 11, 1, "aberta")]
        if b % 2: kick += [(o + 10, .7, "fechada")]
        if half: kick += [(o + 6, .8, "fechada"), (o + 7, .8, "fechada"), (o + 14, .8, "fechada"), (o + 15, .8, "fechada")]
        stick += [(o + 4, 1, True), (o + 12, 1, True)]
        stick += [(o + k, .34, False) for k in (2, 6, 7, 10, 14)]
        if fill: stick += [(o + 13, .6, True), (o + 14, .8, True), (o + 15, .95, True)]
        for k in range(16):
            bell.append((o + k, 1.0, True) if k % 4 == 2 else (o + k, .62 if k % 4 == 0 else .42, False))
        if b in (0, 4, 8, 12): crash.append((o, 1, .75))
        if b in (10, 14): crash.append((o, .6, .5))
    tr.put("zabumba", drums(tr, kick, ins.zabumba, 1))
    tr.put("bacalhau", *pan(drums(tr, stick, ins.bacalhau, 2), 0.08))
    tr.put("triangulo", *pan(drums(tr, bell, ins.triangulo, 3), 0.4))
    tr.put("prato", *pan(drums(tr, crash, ins.prato, 4), -0.35))
    tr.put("baixo", bass(tr, [(a, n.rstrip("!."), d) for a, n, d in score.BAIXO]))
    tr.put("guitarra", *guitars(tr, score.GUITARRA, cfg["distorcao"], 10))
    tr.put("solo", *pan(lead(tr, score.SOLO, cfg["distorcao"], 500), -0.12))
    tr.buses["sanfona"] = accordion(tr, score.SANFONA, cfg, score.SANFONA_TERCAS, 5)
    chords = [((b - 1) * 16 + k, n, d) for b, notes in score.ACORDES.items() for n in notes for k, d in ((2, 1), (6, 1.5), (10, 1), (14, 1.5))]
    tr.buses["sanfona_baixos"] = accordion(tr, chords, cfg, seed=6, low=0.1, dark=0.35)
    return tr, {"zabumba": .04, "bacalhau": .16, "triangulo": .12, "prato": .2, "guitarra": .07, "solo": .3, "sanfona": .2, "sanfona_baixos": .15}, 1.1


def night(cfg):
    tr = Track(cfg["bpm_caatinga"])
    kick, stick, crash = [], [], []
    for b in range(BARS):
        o = b * 16
        # Bumbo duplo em semicolcheias; nos temas da sanfona respira em galope.
        steps = [k for k in range(16) if k % 4 != 1] if 4 <= b < 8 else range(16)
        kick += [(o + k, 1.0 if k % 4 == 0 else .82, "dupla") for k in steps]
        stick += [(o + 4, 1, True), (o + 12, 1, True)]
        if b % 4 == 3: stick += [(o + k, .5 + .1 * (k - 10), True) for k in (10, 11, 13, 14, 15)]
        crash += [(o + k, .75 if k else 1, .22 if k else .6) for k in (0, 4, 8, 12)]
    tr.put("bumbo_duplo", drums(tr, kick, ins.zabumba, 11))
    tr.put("bacalhau", *pan(drums(tr, stick, ins.bacalhau, 12), -0.08))
    tr.put("prato", *pan(drums(tr, crash, ins.prato, 13), 0.45))
    tr.put("guitarra", *guitars(tr, score.NOITE_GUITARRA, cfg["distorcao"] * 1.6, 60, 1.0))
    tr.put("solo", *pan(lead(tr, score.NOITE_SOLO, cfg["distorcao"] * 1.2, 700), 0.3))
    tr.buses["sanfona"] = accordion(tr, score.NOITE_SANFONA, cfg, seed=15, low=0.6, dark=0.2)
    return tr, {"bumbo_duplo": .03, "bacalhau": .2, "prato": .2, "guitarra": .1, "solo": .4, "sanfona": .35}, 1.8


def wind(tr, seed):
    """Vento em anel: ruído filtrado cuja rajada dá voltas inteiras no loop."""
    t = np.arange(tr.n) / tr.n * 2 * np.pi
    rng = np.random.default_rng(seed)
    sides = []
    for side in range(2):
        noise = rng.standard_normal(tr.n)
        out = np.zeros(tr.n)
        for f, turns, phase in [(320, 3, 0), (560, 4, 1.3), (900, 5, 2.9), (1500, 7, 4.1)]:
            gust = 0.35 + 0.65 * (0.5 + 0.5 * np.sin(turns * t + phase + side * 0.7)) ** 2
            layer = cut(cut(noise, f * 0.75, "high", 2), f * 1.3, "low", 2)
            out += layer / layer.std() * gust * (320 / f) ** 0.6
        sides.append(out * 0.18)
    return sides


def hub(cfg):
    tr = Track(cfg["bpm_hub"])
    kick, stick, bell, low, pad = [], [], [], [], []
    roots = {"D5": "D2", "C": "C2", "Em": "E2", "Bb": "Bb1", "Gm": "G1", "Eb": "Eb2", "A5": "A1"}
    for b, chord in enumerate(score.HUB_CIFRA):
        o = b * 16
        # Xote: tempo forte abafado, resposta no contratempo.
        kick += [(o, 1, "abafada"), (o + 6, .7, "abafada"), (o + 8, .85, "abafada")] + ([(o + 14, .55, "abafada")] if b % 2 else [])
        stick += [(o + 4, .8, False), (o + 12, .9, False), (o + 15, .35, False)]
        bell += [(o + k, 1 if k % 8 == 4 else .5, k % 8 == 4) for k in range(0, 16, 2)]
        low += [(o, roots[chord], 5), (o + 6, roots[chord], 2), (o + 8, roots[chord], 6)]
        pad += [(o, n, 16) for n in score.HUB_FOLE[chord]]
    tr.put("zabumba", drums(tr, kick, ins.zabumba, 21))
    tr.put("bacalhau", *pan(drums(tr, stick, ins.bacalhau, 22), 0.15))
    tr.put("triangulo", *pan(drums(tr, bell, ins.triangulo, 23), 0.4))
    tr.put("baixo", bass(tr, low, True))
    x = accordion(tr, pad, cfg, seed=25, low=0.2, attack=0.35, dark=0.55) * 0.55 + accordion(tr, score.HUB_SANFONA, cfg, seed=26, attack=0.05, dark=0.3)
    # Lugar do violão: a sanfona sai da frente entre 250 Hz e 3 kHz.
    hole = cfg["hub"]["espaco_violao_db"]
    tr.buses["sanfona"] = eq(x, [(20, 0), (200, 0), (320, hole), (2600, hole), (4000, 0), (12000, 0)])
    tr.put("vento", *wind(tr, 27))
    return tr, {"zabumba": .1, "bacalhau": .3, "triangulo": .25, "sanfona": .3}, 1.4


def mix(kind, cfg):
    tr, sends, life = {"hub": hub, "dia": day, "noite": night}[kind](cfg)
    levels = cfg[kind]
    # Cada canal é igualado por volume percebido (LUFS) antes do dB do mix.json: dois canais em 0 soam com a mesma força.
    meter = pyloudnorm.Meter(SR)
    stems = {}
    for name, x in tr.buses.items():
        stems[name] = x * db(levels[name] - 20 - meter.integrated_loudness(x.T))
    if kind == "dia" or kind == "noite":
        # O bumbo abre espaço nos graves da guitarra e do baixo.
        drum = stems.get("zabumba", stems.get("bumbo_duplo"))
        duck = np.clip(follow(np.abs(drum[0]), 0.002, 0.03), 0, 0.5) * (0.7 if kind == "dia" else 0.4)
        for name in ("guitarra", "baixo"):
            if name in stems: stems[name] = stems[name] * (1 - duck)
    dry = sum(stems.values())
    wet = reverb(sum(stems[n] * s for n, s in sends.items()), life, 77)
    master = cut(dry + wet, cfg["corte_grave_hz"], "high", 8)
    # Grave em mono: soma inteiro no alto-falante único do celular.
    side = cut((master[0] - master[1]) / 2, 150, "high", 2)
    mid = (master[0] + master[1]) / 2
    master = np.stack([mid + side, mid - side])
    master *= db(-16 - meter.integrated_loudness(master.T))
    master = compress(master, -14, 2.0)
    for _ in range(6):
        master = limit(master * db(cfg["lufs"] - loudness(master)), db(cfg["pico_db"]))
    return tr, stems, master


def loudness(x):
    """LUFS integrado do loop tocando sem parar (duas voltas)."""
    return pyloudnorm.Meter(SR).integrated_loudness(np.concatenate([x, x], axis=-1).T)


def encode(x, path, quality):
    pcm = np.ascontiguousarray(x.T.astype("<f4")).tobytes()
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-", "-c:a", "libvorbis", "-q:a", str(quality),
                    "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", str(path)], input=pcm, check=True)


def decode(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-f", "f32le", "-ar", str(SR), "-ac", "2", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, "<f4").reshape(-1, 2).T.astype(float)


def check(kind, path, cfg, master=None):
    """Decodifica o .ogg e compara a emenda do loop com o resto da música."""
    x = decode(path)
    want = Track(cfg["bpm_hub" if kind == "hub" else "bpm_caatinga"]).n
    # Um estalo é uma quebra brusca: aparece na segunda diferença e nos agudos em volta da emenda.
    looped = np.concatenate([x[:, -SR:], x[:, :SR]], axis=1)
    jump = np.abs(np.diff(looped, 2, axis=1)).max(axis=0)
    everywhere = np.abs(np.diff(np.concatenate([x, x[:, :2]], axis=1), 2, axis=1)).max(axis=0)
    seam, typical = jump[SR - 3: SR + 2].max(), np.percentile(everywhere, 99.9)
    codec = ""
    if master is not None and master.shape == x.shape:
        # O que a compressão mudou nos 10 ms em volta da emenda, contra o pior trecho igual no resto do arquivo.
        size = SR // 100
        error = np.roll(np.abs(x - master).max(axis=0), size // 2)
        blocks = np.sqrt(np.mean(error[: len(error) // size * size].reshape(-1, size) ** 2, axis=1))
        codec = f" | erro do OGG na emenda {blocks[0]:.4f}, máximo da faixa {blocks[1:].max():.4f}"
        seam = seam if blocks[0] <= blocks[1:].max() else np.inf
    lufs = loudness(x)
    peak = 20 * np.log10(np.abs(resample(x, x.shape[1] * 4, axis=1)).max())
    power = np.abs(np.fft.rfft(x.mean(axis=0))) ** 2
    f = np.fft.rfftfreq(x.shape[1], 1 / SR)
    sub = 10 * np.log10(power[f < cfg["corte_grave_hz"]].sum() / power.sum())
    mono = loudness(np.stack([x.mean(axis=0)] * 2)) - lufs
    small = loudness(np.stack([cut(x.mean(axis=0), 250, "high", 4)] * 2)) - lufs
    ok = x.shape[1] == want and seam <= typical and abs(lufs - cfg["lufs"]) <= 0.5 and peak <= -0.5 and sub < -20
    print(f"{path.name}: {x.shape[1]} amostras (esperado {want}), {x.shape[1] / SR:.3f} s, {path.stat().st_size / 1024:.0f} KB\n"
          f"  emenda {seam:.4f} contra {typical:.4f} no percentil 99,9 da música{codec} | {lufs:.1f} LUFS | pico real {peak:.1f} dB\n"
          f"  abaixo de {cfg['corte_grave_hz']} Hz: {sub:.1f} dB do total | em mono {mono:+.1f} LU | alto-falante pequeno {small:+.1f} LU | {'OK' if ok else 'FALHOU'}")
    return ok


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--only", choices=NAMES, action="append")
    p.add_argument("--out", type=Path, default=AUDIO)
    p.add_argument("--set", action="append", default=[], metavar="CHAVE=NÚMERO")
    p.add_argument("--stems", action="store_true", help="grava também cada instrumento separado")
    p.add_argument("--check", action="store_true")
    a = p.parse_args()
    cfg = json.loads((Path(__file__).resolve().parent / "music" / "mix.json").read_text(encoding="utf-8"))
    for item in a.set:
        key, value = item.split("=")
        *parents, leaf = key.split(".")
        target = cfg
        for k in parents:
            target = target[k]
        if leaf not in target:
            p.error(f"chave desconhecida: {key}")
        target[leaf] = float(value)
    a.out.mkdir(parents=True, exist_ok=True)
    good = True
    for kind in a.only or NAMES:
        path, master = a.out / f"{NAMES[kind]}.ogg", None
        if not a.check:
            _, stems, master = mix(kind, cfg)
            encode(master, path, cfg["qualidade_ogg"])
            if a.stems:
                for name, x in stems.items():
                    encode(x * 0.7, a.out / f"{kind}_{name}.ogg", 5)
        good &= check(kind, path, cfg, master)
    sys.exit(0 if good else 1)


if __name__ == "__main__":
    main()
