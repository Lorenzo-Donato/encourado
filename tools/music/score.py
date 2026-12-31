"""A partitura. Tempo em semicolcheias (16 por compasso de 4/4). Ré é o centro de tudo.

Modo nordestino (Lídio b7), da sanfona: D E F# G# A B C
Ré Frígio, da guitarra:                D Eb F G A Bb C
Nos compassos 9-12 a mesma frase passa pelos dois modos: a guitarra pergunta em Frígio, a sanfona responde em Lídio b7.
"""

NORDESTINO = ["D", "E", "F#", "G#", "A", "B", "C"]
FRIGIO = ["D", "Eb", "F", "G", "A", "Bb", "C"]


def bars(first, *lines):
    """'0 A4 2 ; 2 B4 1' por compasso -> [(início, nota, duração)]."""
    out = []
    for i, line in enumerate(lines):
        for item in filter(str.strip, line.split(";")):
            at, note, length = item.split()
            out.append(((first - 1 + i) * 16 + float(at), note, float(length)))
    return out


# ---- Caatinga, dia. Guitarra: maiúscula com "!" soa aberta; "." é palm mute.

RIFF = "0 D2! 2;2 D2. 1;3 D2! 2;5 D2. 1;6 Eb2! 2;8 D2. 1;9 D2. 1;10 D2. 1;11 F2! 3;14 Eb2! 2"
WAIT = "0 D2! 2;3 D2. 1;4 D2. 1;6 D2. 1;8 D2. 1;11 D2. 1;12 D2. 1;14 D2. 1"


def pump(root):
    """Guitarra cravada na zabumba do baião enquanto a sanfona canta."""
    return f"0 {root}! 2;2 {root}. 1;3 {root}! 2;5 {root}. 1;6 {root}. 1;8 {root}. 1;10 {root}. 1;11 {root}! 2;13 {root}. 1;14 {root}. 1"


GUITARRA = bars(1,
    RIFF, WAIT, RIFF, "0 D2! 2;3 D2. 1;4 D2. 1;6 D2. 1;8 D2. 1;9 D2. 1;10 D2. 1;11 G2! 1;12 F2! 2;14 Eb2! 2",
    pump("D2"), pump("E2"), pump("C3"), pump("D2"),
    pump("D2"), "0 Bb2! 3;3 Bb2! 3;6 G2! 2;8 F2! 2;10 F2. 1;11 Eb2! 3;14 D2! 2",
    pump("D2"), "0 E2! 3;3 E2! 3;6 C3! 2;8 D2! 2;10 D2. 1;11 C3! 3;14 D2! 2",
    "0 D2! 3;3 D2! 3;6 D2. 1;7 D2. 1;8 D2! 3;11 D2! 3;14 D2. 1;15 D2. 1",
    "0 C3! 3;3 C3! 3;6 C3. 1;7 C3. 1;8 A2! 3;11 A2! 3;14 C3. 1;15 C3. 1",
    "0 Eb2! 3;3 Eb2! 3;6 Eb2. 1;7 Eb2. 1;8 Eb2! 3;11 F2! 3;14 Eb2! 2",
    "0 D2! 2;3 D2! 2;6 C3! 1;8 D2! 2;11 A2! 1;12 C3! 1;13 D2! 1;14 Eb2! 2")

SOLO = bars(9,
    "0 D5 6;6 Eb5 2;8 D5 2;10 C5 2;12 Bb4 2;14 A4 2",
    "0 Bb4 3;3 A4 3;6 G4 2;8 F4 2;10 G4 1;11 Eb4 3;14 D4 2")

SANFONA = bars(1,
    "", "4 A4 1;5 B4 1;6 C5 2;8 B4 1;9 A4 1;10 G#4 1;11 A4 3;14 F#4 2",
    "", "4 F#4 1;5 G#4 1;6 A4 2;8 C5 1;9 B4 1;10 A4 1;11 F#4 5",
    "0 D5 2;2 C5 1;3 D5 3;6 C5 2;8 A4 2;10 B4 1;11 C5 3;14 A4 2",
    "0 B4 2;2 A4 1;3 B4 3;6 G#4 2;8 E4 2;10 F#4 1;11 G#4 3;14 B4 2",
    "0 C5 2;2 B4 1;3 C5 3;6 E5 2;8 D5 1;9 C5 1;10 B4 1;11 C5 3;14 E5 2",
    "0 F#5 2;2 E5 1;3 F#5 3;6 D5 2;8 E5 1;9 D5 1;10 C5 1;11 D5 5",
    "", "",
    # Resfolego: a mesma nota rebatida no fole.
    "0 D5 1;1 D5 1;2 D5 1;3 D5 1;4 D5 1;5 D5 1;6 E5 2;8 D5 2;10 C5 2;12 B4 2;14 A4 2",
    "0 B4 3;3 A4 3;6 G#4 2;8 F#4 2;10 G#4 1;11 E4 3;14 D4 2",
    "0 D5 1;1 F#5 1;2 A5 1;3 G#5 1;4 A5 2;6 F#5 2;8 E5 1;9 F#5 1;10 E5 1;11 D5 3;14 C5 2",
    "0 E5 1;1 D5 1;2 C5 1;3 D5 1;4 E5 2;6 C5 2;8 B4 1;9 C5 1;10 B4 1;11 A4 3;14 B4 2",
    "0 C5 3;3 D5 3;6 C5 2;8 A4 8",
    "0 D5 2;3 D5 2;6 C5 1;8 D5 2;11 A4 1;12 C5 1;13 D5 1;14 F#4 2;14 C5 2")

# Terças de sanfona só nos temas; nos uníssonos com a guitarra a linha fica sozinha.
SANFONA_TERCAS = set(range(5, 9)) | {2, 11, 12, 13, 14}

BAIXO = [(at, {"D": "D1", "E": "E1", "C": "C2", "B": "Bb1", "G": "G1", "F": "F1", "A": "A1"}[n[0]] if n[:2] != "Eb" else "Eb1", d)
         for at, n, d in GUITARRA]

# Mão esquerda dos 8 baixos: acorde no contratempo dos temas.
ACORDES = {5: ("F#3", "A3", "C4"), 6: ("E3", "G#3", "B3"), 7: ("E3", "G3", "C4"), 8: ("F#3", "A3", "C4"),
           11: ("F#3", "A3", "C4"), 13: ("F#3", "A3", "D4"), 14: ("E3", "G3", "C4")}

# ---- Caatinga, noite: entra por cima do dia. Onde a sanfona do dia canta em modo maior, a da noite só segura tônica e quinta.

NOITE_GUITARRA = bars(1, *[
    f"0 {a}! 16" if held else ";".join(f"{i} {a if i < 8 else b}t 1" for i in range(16))
    for a, b, held in [("D3", "D3", 0), ("D3", "D3", 0), ("D3", "Eb3", 0), ("D3", "D3", 0),
                       ("D3", "D3", 1), ("E3", "E3", 1), ("C3", "C3", 1), ("D3", "D3", 1),
                       ("D3", "D3", 0), ("Bb2", "F3", 0), ("D3", "D3", 0), ("E3", "C3", 0),
                       ("D3", "D3", 0), ("C3", "A2", 0), ("Eb3", "Eb3", 0), ("D3", "D3", 0)]])

NOITE_SOLO = bars(1, "8 A5 3;11 F5 3;14 Eb5 2", "", "8 A5 3;11 Bb5 3;14 A5 2", "", "", "", "", "",
                  "0 F5 6;6 G5 2;8 F5 2;10 Eb5 2;12 D5 2;14 C#5 2", "0 D5 3;3 C#5 3;6 Bb4 2;8 A4 2;10 Bb4 1;11 G4 3;14 F4 2",
                  "", "", "", "", "0 A5 8;8 Bb5 8", "")

# Menor harmônica (C#) e Frígio, uma oitava abaixo da sanfona do dia.
NOITE_SANFONA = bars(1, "0 D4 6;6 Eb4 2;8 D4 3;11 F4 3;14 Eb4 2", "0 D3 16;0 A3 16", "0 D4 6;6 Eb4 2;8 D4 3;11 F4 3;14 Eb4 2", "0 D3 8;0 A3 8;12 F4 2;14 Eb4 2",
                     "0 D3 16;0 A3 16", "0 E3 16;0 B3 16", "0 C3 16;0 G3 16", "0 D3 16;0 A3 16",
                     "0 D4 6;6 Eb4 2;8 D4 2;10 C4 2;12 Bb3 2;14 A3 2", "0 Bb3 3;3 A3 3;6 G3 2;8 F3 2;10 G3 1;11 Eb3 3;14 C#4 2",
                     "0 D3 16;0 A3 16", "0 E3 8;0 B3 8;8 D3 8;8 A3 8", "0 D3 16;0 A3 16", "0 C3 8;0 G3 8;8 A3 8;8 E4 8",
                     "0 Eb3 16;0 Bb3 16;0 G3 16", "0 D3 13;0 A3 13;14 C#4 2;14 G3 2")

# ---- Bodega: xote seco em Ré. A cifra é o mapa para gravar o violão por cima.

HUB_CIFRA = ["D5", "D5", "C", "D5", "D5", "Em", "C", "D5", "Bb", "Bb", "C", "D5", "Gm", "Eb", "A5", "D5"]
HUB_FOLE = {"D5": ("D3", "A3"), "C": ("C3", "G3"), "Em": ("E3", "B3"), "Bb": ("Bb2", "F3"), "Gm": ("G2", "D3"), "Eb": ("Eb3", "Bb3"), "A5": ("A2", "E3")}
# Duas perguntas curtas; o resto do espaço é do violão.
HUB_SANFONA = bars(8, "8 A4 2;10 G#4 1;11 A4 5") + bars(16, "4 F4 2;6 Eb4 2;8 D4 6")
