"""Instrumentos da trilha: síntese pura, sem samples. Tudo devolve mono em float, a 44,1 kHz."""
from functools import lru_cache

import numpy as np
from scipy.signal import butter, lfilter, sosfilt

SR = 44100
SEMITONES = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def midi(name):
    """'F#4' -> 66, 'Eb2' -> 39."""
    shift = name.count("#") - name[1:].count("b")
    return 12 * (int(name[-1]) + 1) + SEMITONES[name[0]] + shift


def hz(note):
    return 440 * 2 ** (((midi(note) if isinstance(note, str) else note) - 69) / 12)


def seconds(t):
    return np.arange(int(t * SR)) / SR


def band(x, low=None, high=None, order=2):
    if low:
        x = sosfilt(butter(order, low, "high", fs=SR, output="sos"), x)
    if high:
        x = sosfilt(butter(order, high, "low", fs=SR, output="sos"), x)
    return x


def fade(x, attack=0.0005, release=0.008):
    a, r = max(1, int(attack * SR)), min(len(x), max(1, int(release * SR)))
    x = x.copy()
    x[:a] *= np.linspace(0, 1, a)[: len(x)]
    x[-r:] *= np.cos(np.linspace(0, np.pi / 2, r)) ** 2
    return x


# ---- Percussão

def zabumba(kind, seed=0):
    """aberta, fechada, abafada (hub) ou dupla (pedal de metal). A nota termina acima de 60 Hz para o grave caber no celular."""
    end, sweep, fall, ring, click, drive = {
        "aberta": (62, 120, 0.022, 0.30, 0.55, 1.9),
        "fechada": (66, 130, 0.018, 0.13, 0.60, 1.9),
        "abafada": (64, 55, 0.030, 0.24, 0.06, 1.3),
        "dupla": (68, 150, 0.012, 0.075, 0.95, 2.4),
    }[kind]
    t = seconds(ring * 2.6)
    rng = np.random.default_rng(seed)
    phase = 2 * np.pi * np.cumsum(end + sweep * np.exp(-t / fall)) / SR
    body = np.sin(phase) * np.exp(-t / ring * 2.2)
    # Segundo modo da pele: é o que o alto-falante pequeno mostra do bumbo.
    body += 0.45 * np.sin(phase * 2.14) * np.exp(-t / ring * 4.5)
    beater = band(rng.standard_normal(len(t)), 1800, 7000) * np.exp(-t / 0.0035)
    beater += 0.7 * np.sin(2 * np.pi * 3200 * t) * np.exp(-t / 0.004)
    skin = band(rng.standard_normal(len(t)), 180, 900) * np.exp(-t / 0.03) * 0.35
    return fade(np.tanh(drive * (body + click * beater + skin)) / np.tanh(drive), release=0.03)


def bacalhau(strong=True, seed=0):
    """Vareta na pele de baixo. No forte ganha corpo e chiado de caixa."""
    t = seconds(0.26 if strong else 0.09)
    rng = np.random.default_rng(100 + seed)
    noise = rng.standard_normal(len(t))
    slap = band(noise, 1500, 9000) * np.exp(-t / 0.016)
    wood = np.sin(2 * np.pi * 455 * t) * np.exp(-t / 0.012) + 0.6 * np.sin(2 * np.pi * 1130 * t) * np.exp(-t / 0.007)
    out = 0.9 * slap + 0.5 * wood
    if strong:
        body = np.sin(2 * np.pi * np.cumsum(185 + 90 * np.exp(-t / 0.012)) / SR) * np.exp(-t / 0.055)
        out = out + 0.9 * body + 0.55 * band(noise, 900, 8000) * np.exp(-t / 0.065)
    return fade(np.tanh(1.5 * out), release=0.02)


def triangulo(is_open, seed=0):
    """Barra de aço: parciais inarmônicas. Aberto canta, fechado é a mão abafando."""
    t = seconds(0.55 if is_open else 0.06)
    rng = np.random.default_rng(200 + seed)
    out = np.zeros(len(t))
    for ratio, amp, life in [(1, .5, 1), (1.72, .35, .9), (2.41, 1, .8), (3.37, .8, .65), (4.63, .7, .5), (5.9, .5, .4), (7.1, .3, .3)]:
        decay = 0.24 * life if is_open else 0.012
        out += amp * np.sin(2 * np.pi * 1740 * ratio * t * (1 + rng.uniform(-.0006, .0006)) + rng.uniform(0, 6.28)) * np.exp(-t / decay)
    tick = band(rng.standard_normal(len(t)), 5000) * np.exp(-t / 0.004)
    return fade((out / 3 + 0.5 * tick) * (1 if is_open else 0.8), release=0.02)


def prato(life=0.75, seed=0):
    t = seconds(life * 3)
    rng = np.random.default_rng(300 + seed)
    metal = sum(np.sin(2 * np.pi * f * t + rng.uniform(0, 6.28)) for f in rng.uniform(2200, 9500, 40)) / 9
    noise = band(rng.standard_normal(len(t)), 3000, 13000)
    return fade((0.6 * noise + metal * 0.6) * (np.exp(-t / life) + 0.8 * np.exp(-t / 0.05)) / 1.8, 0.001, 0.2)


# ---- Cordas

@lru_cache(maxsize=None)
def corda(freq, length, life, soft, pick, seed):
    """Karplus-Strong. "life" é o tempo até -60 dB, "soft" abafa os agudos a cada volta, "pick" é o brilho da palhetada."""
    period = SR / freq
    rng = np.random.default_rng(seed)
    burst = rng.uniform(-1, 1, int(period))
    burst = band(np.concatenate([burst, np.zeros(200)]), high=pick, order=1)
    comb = max(1, int(period * 0.14))
    burst = np.concatenate([burst, np.zeros(comb)]) - np.concatenate([np.zeros(comb), burst])
    whole = int(period - soft)
    part = period - soft - whole
    taps = np.convolve([1 - soft, soft], [1 - part, part]) * 10 ** (-3 * period / SR / life)
    n = int(length * SR)
    x = np.zeros(n)
    x[: min(n, len(burst))] = burst[:n]
    a = np.zeros(whole + 3)
    a[0] = 1
    a[whole: whole + 3] -= taps
    y = lfilter([1.0], a, x)
    return y / (np.sqrt(np.mean(y[: int(0.05 * SR)] ** 2)) + 1e-9) * 0.25


def acorde(root, length, muted, seed):
    """Power chord em Drop-D: tônica, quinta e oitava com um dedo só. As cordas soam juntas antes da distorção."""
    base = midi(root)
    out = 0
    for i, (step, level) in enumerate([(0, 1.0), (7, 0.8), (12, 0.55)]):
        f = hz(base + step) * (1 + 0.0008 * ((seed * 7 + i * 3) % 5 - 2))
        s = corda(f, length + 0.03, 0.30 if muted else 4.5, 0.5 if muted else 0.32, 1500 if muted else 4500, seed * 10 + i)
        lag = int(i * 0.0018 * SR)
        out = out + level * np.concatenate([np.zeros(lag), s[: len(s) - lag]])
    return fade(out, 0.0004, 0.015)


def solo(note, length, seed, bend=0.0, vibrato=0.35):
    """Corda única com bend de entrada e vibrato no fim, por leitura em velocidade variável."""
    n = int(length * SR)
    t = np.arange(n) / SR
    cents = -bend * np.exp(-t / 0.045) + vibrato * np.sin(2 * np.pi * 5.8 * t) * np.clip((t - 0.14) / 0.15, 0, 1)
    pos = np.cumsum(2 ** (cents / 12))
    raw = corda(hz(note), length * 1.2 + 0.05, 7.0, 0.3, 5000, seed)
    return fade(np.interp(pos, np.arange(len(raw)), raw), 0.0006, 0.012)


def baixo(note, length, seed, soft=False):
    raw = corda(hz(note), length + 0.03, 2.2, 0.5, 700 if soft else 2600, 900 + seed)
    return fade(raw, 0.001, 0.02)


# ---- Sanfona

def palheta(note, length, level=1.0, musette=11, swell=0.0, low=0.35, attack=0.018, dark=0.0):
    """Três palhetas por nota (abaixo, no tom, acima) mais uma na oitava grave. O fole muda volume e brilho juntos."""
    n = int((length + 0.05) * SR)
    t = np.arange(n) / SR
    f = hz(note)
    air = np.clip(t / attack, 0, 1) * (0.80 + 0.20 * np.exp(-t / 0.09)) * (1 + swell * np.clip(t / length, 0, 1))
    air *= 1 + 0.03 * np.sin(2 * np.pi * 5.1 * t)
    air *= np.where(t > length, np.exp(-(t - length) / 0.012), 1)
    out = np.zeros(n)
    for detune, amp, octave in [(-musette, .8, 1), (0, 1, 1), (musette * 1.1, .8, 1), (2, low, .5)]:
        g = f * octave * 2 ** (detune / 1200)
        phase = 2 * np.pi * g * t + detune
        for k in range(1, min(26, int(11000 / g)) + 1):
            tone = k ** -(0.75 + dark) * (1 if k % 2 else 0.75)
            out += amp * tone * np.sin(k * phase) * air ** (1 + 0.05 * k)
    click = band(np.random.default_rng(int(f)).standard_normal(n), 1500, 5000) * np.exp(-t / 0.003) * 0.12
    return fade((out / 5 + click) * level, 0.001, 0.02)
