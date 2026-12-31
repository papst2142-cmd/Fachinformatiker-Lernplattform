#!/usr/bin/env python3
"""Berechnet Musik 2 bis 7 und die Klaenge der Welten 3 bis 5 fuer das Automatenspiel "Neustart", ohne fremde Aufnahmen.

  python3 -I werkzeuge/arkade/neustart_toene.py <Zielordner> [Name ...]      (braucht numpy und ffmpeg; mit Namen nur diese Stuecke)

Musikstuecke sind nahtlose Schleifen: Jeder Ton, der ueber das Ende hinaus klingt, wird am Anfang weitergerechnet.
"""
import subprocess
import sys

import numpy as np

RATE = 44100
MUSIKRATE = 22050
MUSIK_DB, KLANG_SPITZE = -15.0, 0.8
wuerfel = np.random.default_rng(11)


# ---------- Bausteine ----------

def zeit(dauer, rate=RATE):
    return np.arange(int(rate * dauer)) / rate


def huelle(x, an, ab, rate=RATE):
    n = len(x)
    i = np.arange(n)
    return x * np.minimum(1, i / max(1, an * rate)) * np.exp(-i / (ab * rate)) * np.minimum(1, (n - i) / (0.02 * rate))


def band(x, von, bis, rate=RATE):
    f = np.fft.rfftfreq(len(x), 1 / rate)
    k = np.fft.rfft(x)
    oben = 1 / (1 + (f / bis) ** 4)
    unten = 1 / (1 + (f / von) ** 4) if von > 0 else 0
    return np.fft.irfft(k * (oben - unten), len(x))


def gleiten(dauer, von, bis):
    z = zeit(dauer)
    return np.sin(2 * np.pi * np.cumsum(von * (bis / von) ** (z / dauer)) / RATE)


def rauschen(dauer, von, bis, rate=RATE):
    x = band(wuerfel.normal(size=int(rate * dauer)), von, bis, rate)
    return x / np.abs(x).max()


def spaeter(x, um):
    return np.concatenate([np.zeros(int(RATE * um)), x])


def mischen(*teile):
    aus = np.zeros(max(len(x) for x in teile))
    for x in teile:
        aus[:len(x)] += x
    return aus


# ---------- Musik ----------

NAMEN = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 10, "H": 11}


def hoehe(name):
    """'C4', 'Es3', 'Fis2' -> Schwingungen je Sekunde."""
    stufe = NAMEN[name[0]] + (1 if "is" in name else -1 if name[1:-1] in ("s", "es") else 0)
    return 440 * 2 ** ((stufe + 12 * (int(name[-1]) + 1) - 69) / 12)


class Stueck:
    def __init__(self, tempo, takte, schlaege=4):
        self.schlag = 60 / tempo
        self.spur = np.zeros(int(round(MUSIKRATE * self.schlag * takte * schlaege)))

    def legen(self, bei, x, laut):
        """bei = Schlag ab Anfang; was uebersteht, klingt am Anfang der Schleife weiter."""
        i = (int(round(bei * self.schlag * MUSIKRATE)) + np.arange(len(x))) % len(self.spur)
        np.add.at(self.spur, i, x * laut)

    def ton(self, bei, dauer, name, art, laut):
        f = hoehe(name)
        d = dauer * self.schlag
        r = MUSIKRATE
        if art == "zupf":
            z = zeit(1.2, r)
            x = sum(np.sin(2 * np.pi * f * k * z) * np.exp(-z * (3 + 2.6 * k)) / k for k in range(1, 7) if f * k < r / 2.2)
            x = huelle(x, 0.003, 9, r)
        elif art == "glocke":
            z = zeit(1.8, r)
            x = sum(a * np.sin(2 * np.pi * f * k * z) * np.exp(-z * s) for k, a, s in ((1, 1, 2.2), (2.0, 0.35, 3.5), (3.01, 0.18, 6), (5.4, 0.06, 11)) if f * k < r / 2.2)
            x = huelle(x, 0.002, 9, r)
        elif art == "flaeche":
            z = zeit(d + 0.5, r)
            x = sum(np.sin(2 * np.pi * f * v * k * z + v * 40) / k ** 1.7 for v in (0.997, 1, 1.0035) for k in range(1, 6) if f * k < r / 2.2)
            x = x * np.minimum(1, z / 0.35) * np.minimum(1, (z[-1] - z) / 0.5)
        elif art == "bass":
            z = zeit(max(d * 0.95, 0.12), r)
            x = sum(np.sin(2 * np.pi * f * k * z) / k * np.exp(-z * k * 1.6) for k in range(1, 9))
            x = x * np.minimum(1, z / 0.006) * np.minimum(1, (z[-1] - z) / 0.03)
        else:  # "blech": Rechteck, das sich oeffnet
            z = zeit(d + 0.12, r)
            x = sum(np.sin(2 * np.pi * f * k * (z + 0.0025 * np.sin(2 * np.pi * 5 * z) / k)) / k * np.minimum(1, (0.2 + 5 * z) / k) for k in (1, 2, 3, 5, 7) if f * k < r / 2.2)
            x = x * np.minimum(1, z / 0.03) * np.minimum(1, (z[-1] - z) / 0.12)
        self.legen(bei, x, laut)

    def schlagzeug(self, bei, was, laut):
        r = MUSIKRATE
        if was == "tief":
            z = zeit(0.28, r)
            x = np.sin(2 * np.pi * np.cumsum(46 + 90 * np.exp(-z * 34)) / r) * np.exp(-z * 13)
        elif was == "schnarr":
            z = zeit(0.2, r)
            x = rauschen(0.2, 900, 7000, r) * np.exp(-z * 22) + 0.5 * np.sin(2 * np.pi * 190 * z) * np.exp(-z * 28)
        elif was == "metall":
            z = zeit(0.45, r)
            x = sum(np.sin(2 * np.pi * f * z) for f in (587, 846, 1367, 2210)) / 4 * np.exp(-z * 12) + 0.4 * rauschen(0.45, 2000, 8000, r) * np.exp(-z * 50)
        elif was == "holz":
            z = zeit(0.09, r)
            x = np.sin(2 * np.pi * 760 * z) * np.exp(-z * 55)
        else:  # "zisch"
            z = zeit(0.07, r)
            x = rauschen(0.07, 5000, 10000, r) * np.exp(-z * 60)
        self.legen(bei, x, laut)


def gewaechshaus():
    """Welt 2: warm und wachsam, D-dorisch, gezupft mit Holz."""
    s = Stueck(100, 12)
    folge = [("D2", "D3 F3 A3 C4"), ("G2", "D3 G3 H3 E4"), ("D2", "D3 F3 A3 C4"), ("C2", "E3 G3 C4 D4"), ("A1", "E3 A3 C4 G4"), ("G2", "D3 G3 H3 D4")]
    weise = {0: "A4", 1.5: "C5", 2: "D5", 5: "H4", 6.5: "G4", 8: "A4", 9.5: "F4", 10: "E4", 13: "G4", 14: "E4", 16: "C5", 17.5: "H4", 18: "A4", 21: "G4", 22: "D5",
             24: "A4", 25.5: "C5", 26: "E5", 29: "D5", 30: "H4", 32: "F5", 33.5: "E5", 34: "C5", 37: "D5", 38: "C5", 40: "A4", 41.5: "G4", 42: "E4", 45: "G4", 46: "A4"}
    for takt in range(12):
        bass, klang = folge[takt % 6]
        klang = klang.split()
        for bei in (0, 1.5, 3):
            s.ton(takt * 4 + bei, 1, bass, "bass", 0.34)
        for i, j in enumerate((0, 2, 1, 3, 2, 1, 3, 2)):
            s.ton(takt * 4 + i / 2, 0.5, klang[j], "zupf", 0.2 if i % 2 else 0.27)
        for name in klang[:3]:
            s.ton(takt * 4, 4, name, "flaeche", 0.035)
        for bei in (0, 2.5):
            s.schlagzeug(takt * 4 + bei, "tief", 0.5)
        for bei in (1, 1.75, 3):
            s.schlagzeug(takt * 4 + bei, "holz", 0.16)
        for i in range(8):
            s.schlagzeug(takt * 4 + i / 2, "zisch", 0.05 if i % 2 else 0.03)
    for bei, name in weise.items():
        s.ton(bei, 1, name, "glocke", 0.2)
    return s.spur


def reaktor():
    """Welt 3 und Finale: treibend, C-Moll, Metall und Blech."""
    s = Stueck(128, 16)
    folge = [("C2", "C3 Es3 G3"), ("C2", "C3 Es3 G3"), ("As1", "C3 Es3 As3"), ("B1", "D3 F3 B3"), ("C2", "C3 Es3 G3"), ("F2", "C3 F3 As3"), ("G1", "D3 G3 H3"), ("G1", "D3 F3 H3")]
    weise = [(0, 1.5, "G4"), (1.5, 1.5, "C5"), (3, 1, "D5"), (4, 3, "Es5"), (7, 1, "D5"), (8, 1.5, "C5"), (9.5, 1.5, "As4"), (11, 1, "C5"), (12, 3, "B4"), (15, 1, "G4"),
             (16, 1.5, "G4"), (17.5, 1.5, "C5"), (19, 1, "Es5"), (20, 3, "F5"), (23, 1, "Es5"), (24, 1.5, "D5"), (25.5, 1.5, "H4"), (27, 1, "G4"), (28, 3.5, "D5")]
    for takt in range(16):
        bass, klang = folge[takt % 8]
        klang = klang.split()
        for i in range(8):
            s.ton(takt * 4 + i / 2, 0.45, bass if i % 4 != 3 else bass[:-1] + str(int(bass[-1]) + 1), "bass", 0.36)
        for i in range(16):
            s.ton(takt * 4 + i / 4, 0.25, klang[(i * 2) % 3][:-1] + ("4" if i % 4 else "5"), "zupf", 0.075)
        for name in klang:
            s.ton(takt * 4, 4, name, "flaeche", 0.045)
        for bei in (0, 1, 2, 3):
            s.schlagzeug(takt * 4 + bei, "tief", 0.62)
        for bei in (1, 3):
            s.schlagzeug(takt * 4 + bei, "schnarr", 0.24)
        for bei in (0.75, 2.5):
            s.schlagzeug(takt * 4 + bei, "metall", 0.11)
        for i in range(8):
            s.schlagzeug(takt * 4 + i / 2 + 0.25, "zisch", 0.05)
    for bei, dauer, name in weise:
        s.ton(32 + bei, dauer, name, "blech", 0.13)
    return s.spur


def erinnerung():
    """Anfangsbilder und Bonuslevel: eine Spieluhr, F-Dur im Dreier."""
    s = Stueck(126, 16, 3)
    folge = ["F2 F3 A3 C4", "C2 E3 G3 C4", "D2 F3 A3 D4", "A1 E3 A3 C4", "B1 D3 F3 B3", "F2 F3 A3 C4", "G2 D3 G3 B3", "C2 E3 G3 B3"]
    weise = ["A4 C5 F5", "E5 - C5", "D5 F5 A5", "G5 - E5", "F5 D5 B4", "C5 - A4", "B4 D5 G5", "E5 - -", "A4 C5 F5", "G5 - E5", "F5 A5 D5", "C5 - A4", "B4 F5 D5", "C5 A4 F4", "G4 B4 E5", "F5 - -"]
    for takt in range(16):
        bass, *klang = folge[takt % 8].split()
        if takt == 15:
            bass, klang = "F2", ["F3", "A3", "C4"]
        s.ton(takt * 3, 2.8, bass, "bass", 0.2)
        for i, j in enumerate((0, 1, 2, 1, 2, 1)):
            s.ton(takt * 3 + i / 2, 0.5, klang[j], "zupf", 0.17)
        for name in klang:
            s.ton(takt * 3, 3, name, "flaeche", 0.04)
        for i, name in enumerate(weise[takt].split()):
            if name != "-":
                s.ton(takt * 3 + i, 1, name, "glocke", 0.3)
                s.ton(takt * 3 + i, 1, name[:-1] + str(int(name[-1]) + 1), "glocke", 0.06)
        for bei in (1, 2):
            s.schlagzeug(takt * 3 + bei, "zisch", 0.05)
    return s.spur


def neustart():
    """Nach dem Neustart: hell und weit, C-Dur."""
    s = Stueck(96, 8)
    folge = ["C2 C3 E3 G3", "G1 D3 G3 H3", "A1 C3 E3 A3", "F1 C3 F3 A3", "C2 E3 G3 C4", "G1 D3 G3 H3", "F1 C3 F3 A3", "G1 D3 G3 H3"]
    weise = [(0, 1, "G4"), (1, 1, "C5"), (2, 2, "E5"), (4, 1.5, "D5"), (5.5, 0.5, "E5"), (6, 2, "H4"), (8, 1, "C5"), (9, 1, "E5"), (10, 2, "A5"), (12, 2, "G5"), (14, 2, "F5"),
             (16, 1, "E5"), (17, 1, "G5"), (18, 2, "C6"), (20, 1.5, "H5"), (21.5, 0.5, "A5"), (22, 2, "G5"), (24, 1, "A5"), (25, 1, "G5"), (26, 2, "F5"), (28, 2, "D5"), (30, 2, "H4")]
    for takt in range(8):
        bass, *klang = folge[takt].split()
        for bei in (0, 2, 3.5):
            s.ton(takt * 4 + bei, 1.4 if bei < 3 else 0.5, bass, "bass", 0.3)
        for i, j in enumerate((0, 1, 2, 1, 2, 1, 0, 1)):
            s.ton(takt * 4 + i / 2, 0.5, klang[j][:-1] + str(int(klang[j][-1]) + 1), "zupf", 0.15)
        for name in klang:
            s.ton(takt * 4, 4, name, "flaeche", 0.07)
        for bei in (0, 2):
            s.schlagzeug(takt * 4 + bei, "tief", 0.45)
        for bei in (1, 3):
            s.schlagzeug(takt * 4 + bei, "schnarr", 0.13)
        for i in range(8):
            s.schlagzeug(takt * 4 + i / 2, "zisch", 0.04)
    for bei, dauer, name in weise:
        s.ton(bei, dauer, name, "glocke", 0.24)
        s.ton(bei, dauer, name[:-1] + str(int(name[-1]) - 1), "blech", 0.07)
    return s.spur


def aussenhuelle():
    """Welt 4: weit und schwebend ueber der Stadt, lydisch, Glocken und viel Luft; der Bass geht langsam weiter."""
    s = Stueck(84, 16)
    folge = ["F2 C3 G3 A3", "G2 D3 G3 H3", "E2 H2 E3 G3", "A2 C3 E3 A3", "F2 C3 F3 A3", "G2 D3 F3 H3", "C2 E3 G3 D4", "C2 E3 G3 C4"]
    weise = [(0, 2, "E5"), (2, 1, "C5"), (3, 1, "D5"), (4, 3, "H4"), (8, 2, "G4"), (10, 1, "H4"), (11, 1, "D5"), (12, 3.5, "C5"), (16, 1.5, "A4"), (17.5, 0.5, "C5"), (18, 2, "F5"),
             (20, 1.5, "E5"), (21.5, 0.5, "D5"), (22, 2, "H4"), (24, 4, "D5"), (28, 3.5, "G5")]
    for takt in range(16):
        bass, *klang = folge[takt % 8].split()
        for bei, dauer in ((0, 1.6), (2.5, 1.2)):
            s.ton(takt * 4 + bei, dauer, bass, "bass", 0.24)
        for name in klang:
            s.ton(takt * 4, 4, name, "flaeche", 0.085)
        for i, j in enumerate((0, 2, 1, 2, 0, 1, 2, 1)):
            s.ton(takt * 4 + i / 2, 0.5, klang[j][:-1] + str(int(klang[j][-1]) + (2 if i % 4 == 1 else 1)), "zupf", 0.10)
        s.schlagzeug(takt * 4, "tief", 0.34)
        if takt >= 8:
            s.schlagzeug(takt * 4 + 2.5, "tief", 0.24)
            for bei in (1, 3):
                s.schlagzeug(takt * 4 + bei, "holz", 0.07)
        for i in range(4):
            s.schlagzeug(takt * 4 + i + 0.5, "zisch", 0.04)
    for bei, dauer, name in weise:
        s.ton(bei, dauer, name, "glocke", 0.24)
        s.ton(32 + bei, dauer, name, "glocke", 0.22)
        s.ton(32 + bei, dauer, name[:-1] + str(int(name[-1]) - 1), "blech", 0.055)
    return s.spur


def gedanken():
    """Welt 5: in den Gedanken von NULL, a-Moll, ein zaehlendes Muster aus zwei Toenen, das nie ganz aufhoert."""
    s = Stueck(112, 16)
    folge = ["A1 A3 C4 E4", "A1 A3 C4 E4", "F1 A3 C4 F4", "F1 A3 C4 F4", "D2 A3 D4 F4", "D2 A3 D4 F4", "E2 H3 E4 Gis4", "E2 H3 D4 Gis4"]
    # die Null ist der tiefe, die Eins der hohe Ton: Takt fuer Takt zaehlt er binaer weiter
    weise = [(0, 1.5, "E5"), (1.5, 0.5, "D5"), (2, 2, "C5"), (4, 1.5, "A4"), (6, 1.5, "C5"), (8, 1.5, "F5"), (9.5, 0.5, "E5"), (10, 2, "D5"), (12, 3, "C5"),
             (16, 1.5, "D5"), (17.5, 0.5, "E5"), (18, 2, "F5"), (20, 1.5, "A5"), (22, 1.5, "F5"), (24, 1.5, "E5"), (26, 1.5, "H4"), (28, 3, "Gis4")]
    for takt in range(16):
        bass, *klang = folge[takt % 8].split()
        for bei in (0, 1.5, 3):
            s.ton(takt * 4 + bei, 0.8, bass, "bass", 0.32)
        for i in range(16):
            eins = (takt >> (3 - i % 4)) & 1
            s.ton(takt * 4 + i / 4, 0.25, klang[2 if eins else 0][:-1] + str(int(klang[2 if eins else 0][-1]) + (1 if eins else 0)), "zupf", 0.13 if i % 4 == 0 else 0.085)
        for name in klang:
            s.ton(takt * 4, 4, name[:-1] + str(int(name[-1]) - 1), "flaeche", 0.055)
        for bei in (0, 2):
            s.schlagzeug(takt * 4 + bei, "tief", 0.46)
        for bei in (1, 3):
            s.schlagzeug(takt * 4 + bei, "holz", 0.16)
        s.schlagzeug(takt * 4 + 3.5, "metall", 0.06)
        for i in range(4):
            s.schlagzeug(takt * 4 + i + 0.5, "zisch", 0.05)
    for bei, dauer, name in weise:
        s.ton(32 + bei, dauer, name, "glocke", 0.2)
        s.ton(32 + bei, dauer, name[:-1] + str(int(name[-1]) - 1), "blech", 0.07)
    return s.spur


# ---------- Klaenge ----------

def klaenge():
    wabern = lambda d, f: 1 + 0.5 * np.sign(np.sin(2 * np.pi * f * zeit(d)))
    stufen = lambda *f: mischen(*[spaeter(huelle(gleiten(0.4, x, x) + 0.4 * gleiten(0.4, 2 * x, 2 * x), 0.005, 0.13), 0.1 * i) for i, x in enumerate(f)])
    schlag = lambda d, von, bis, ab: huelle(gleiten(d, von, bis), 0.002, ab)
    return {
        "dampf": huelle(rauschen(1.3, 1200, 7500), 0.05, 0.55) * 0.42,
        "pinggestoert": mischen(huelle(gleiten(0.5, 1500, 420) * wabern(0.5, 31), 0.004, 0.2) * 0.35, huelle(rauschen(0.4, 2500, 8000) * wabern(0.4, 19), 0.004, 0.16) * 0.2),
        "pingfrei": stufen(880, 1175, 1568) * 0.3,
        "kolosshebt": mischen(huelle(gleiten(0.9, 70, 150) + 0.5 * gleiten(0.9, 141, 303), 0.12, 0.7) * 0.4, huelle(rauschen(0.9, 300, 1600) * np.abs(np.sin(2 * np.pi * 9 * zeit(0.9))), 0.1, 0.6) * 0.25),
        "kolossstampft": mischen(schlag(0.9, 120, 26, 0.24), huelle(rauschen(0.7, 60, 900), 0.002, 0.14) * 0.8, spaeter(huelle(rauschen(0.7, 700, 3500), 0.03, 0.2) * 0.25, 0.05)),
        "beintreffer": mischen(schlag(0.3, 420, 180, 0.07) * 0.5, huelle(gleiten(0.3, 1720, 1650) + 0.6 * gleiten(0.3, 2610, 2540), 0.001, 0.05) * 0.3, huelle(rauschen(0.1, 1500, 7000), 0.001, 0.02) * 0.4),
        "kolosskniet": mischen(huelle(gleiten(1.2, 210, 48) + 0.4 * gleiten(1.2, 424, 97), 0.02, 0.6) * 0.5, spaeter(schlag(0.6, 95, 30, 0.16), 0.62), spaeter(huelle(rauschen(0.8, 1800, 7000), 0.05, 0.4) * 0.25, 0.7)),
        "armzielt": huelle((gleiten(0.55, 330, 660) + 0.5 * gleiten(0.55, 662, 1324)) * wabern(0.55, 15), 0.02, 0.6) * 0.27,
        "armschlaegt": mischen(huelle(rauschen(0.3, 500, 3000), 0.05, 0.12) * 0.4, spaeter(schlag(0.6, 140, 34, 0.15), 0.06), spaeter(huelle(gleiten(0.5, 990, 960) + 0.6 * gleiten(0.5, 1490, 1440), 0.001, 0.12) * 0.22, 0.06)),
        "sicherungaus": mischen(huelle(rauschen(0.35, 1500, 8000), 0.001, 0.06) * 0.5, huelle(gleiten(1.2, 440, 55) + 0.5 * gleiten(1.2, 884, 110), 0.003, 0.5) * 0.45),
        "sonnensturm": mischen(huelle(rauschen(1.6, 500, 6000) * np.minimum(1, zeit(1.6) / 0.9), 0.3, 0.9) * 0.75, huelle(gleiten(1.6, 180, 620) + 0.4 * gleiten(1.6, 364, 1246), 0.5, 0.8) * 0.34),
        "meteor": mischen(schlag(0.8, 150, 30, 0.18), huelle(rauschen(0.7, 90, 1800), 0.001, 0.12) * 0.8, spaeter(huelle(rauschen(0.6, 1500, 6000), 0.02, 0.18) * 0.22, 0.06)),
        "bitwechsel": mischen(huelle(gleiten(0.12, 520, 520), 0.002, 0.03) * 0.3, spaeter(huelle(gleiten(0.14, 1040, 1040), 0.002, 0.04) * 0.24, 0.05)),
        "knopf": mischen(schlag(0.12, 300, 160, 0.03) * 0.5, spaeter(huelle(gleiten(0.3, 784, 784) + 0.4 * gleiten(0.3, 1568, 1568), 0.004, 0.1) * 0.28, 0.05)),
        "farbe": stufen(660, 990) * 0.26,
        "umkehr": mischen(huelle(gleiten(0.55, 240, 900) + 0.4 * gleiten(0.55, 900, 240), 0.03, 0.3) * 0.3, huelle(rauschen(0.5, 600, 3500), 0.1, 0.2) * 0.16),
        "schleife": mischen(huelle(gleiten(0.35, 440, 330), 0.01, 0.14) * 0.38, spaeter(huelle(gleiten(0.35, 440, 330), 0.01, 0.14) * 0.25, 0.2), spaeter(huelle(gleiten(0.35, 440, 330), 0.01, 0.14) * 0.14, 0.4)),
        "blume": stufen(784, 988, 1175, 1568) * 0.26,
        "paketzerfaellt": mischen(huelle(rauschen(0.4, 1200, 7000) * wabern(0.4, 27), 0.002, 0.12) * 0.36, huelle(gleiten(0.4, 700, 160) * wabern(0.4, 22), 0.002, 0.14) * 0.26),
        "wagenab": mischen(schlag(0.4, 160, 70, 0.09) * 0.6, spaeter(huelle(gleiten(0.9, 90, 260) + 0.5 * gleiten(0.9, 182, 524), 0.15, 0.6) * 0.3, 0.08), spaeter(huelle(rauschen(0.8, 1500, 5000), 0.2, 0.4) * 0.12, 0.1)),
        "greifertreffer": mischen(schlag(0.3, 520, 240, 0.06) * 0.5, huelle(gleiten(0.4, 1320, 1240) + 0.5 * gleiten(0.4, 1985, 1900), 0.001, 0.08) * 0.28, huelle(rauschen(0.12, 1500, 7000), 0.001, 0.03) * 0.4),
        "nullaus": mischen(huelle(gleiten(2.4, 260, 24) + 0.6 * gleiten(2.4, 390, 36) + 0.3 * gleiten(2.4, 780, 72), 0.01, 1.3) * 0.5, huelle(rauschen(2.2, 80, 700), 0.05, 0.9) * 0.3),
    }


def schreiben(ziel, name, x, rate, guete):
    roh = (np.clip(x, -1, 1) * 32767).astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "s16le", "-ar", str(rate), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", str(guete), "-map_metadata", "-1", f"{ziel}/{name}.ogg"], input=roh, check=True)


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    nur = sys.argv[2:]
    for nr, stueck in ((2, gewaechshaus), (3, reaktor), (4, erinnerung), (5, neustart), (6, aussenhuelle), (7, gedanken)):
        if nur and f"musik{nr}" not in nur:
            continue
        x = stueck()
        x = x / np.sqrt(np.mean(x ** 2)) * 10 ** (MUSIK_DB / 20)
        x = np.tanh(x * 1.1) / 1.1  # Spitzen weich begrenzen
        schreiben(sys.argv[1], f"musik{nr}", x, MUSIKRATE, 2)
        print(f"musik{nr}: {len(x) / MUSIKRATE:.1f} s, Spitze {np.abs(x).max():.2f}")
    for name, x in klaenge().items():
        if nur and name not in nur:
            continue
        schreiben(sys.argv[1], name, x / max(1, np.abs(x).max()) * KLANG_SPITZE, RATE, 3)


if __name__ == "__main__":
    main()
