# Laternenwacht: eigene Kampftoene, gerechnet (keine fremden Aufnahmen).   python3 erzeuge_toene.py <zielordner ton/wacht>
# Nur numpy, feste Startzahlen: derselbe Lauf ergibt dieselben Dateien.
import sys, wave
import numpy as np

S = 22050; R = np.random.default_rng(11)
zeit = lambda d: np.arange(int(S * d)) / S
rauschen = lambda t: R.uniform(-1, 1, len(t))
huelle = lambda t, an, ab: np.minimum(t / an, 1) * np.exp(-t / ab)
ton = lambda t, f: np.sin(2 * np.pi * np.cumsum(np.broadcast_to(f, t.shape)) / S)


def tief(x, f):
    a = 1 - np.exp(-2 * np.pi * np.broadcast_to(np.asarray(f, float), x.shape) / S); y = np.empty_like(x); v = 0.0
    for i in range(len(x)): v += a[i] * (x[i] - v); y[i] = v
    return y


def schreiben(name, x, spitze):
    x = x / np.abs(x).max() * spitze; n = min(300, len(x) // 4); x[-n:] *= np.linspace(1, 0, n)
    with wave.open(f"{sys.argv[1]}/{name}.wav", "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(S); w.writeframes((x * 32767).astype("<i2").tobytes())


t = zeit(.26); g = np.exp(-((t - .09) / .045) ** 2); schreiben("schwung", (tief(rauschen(t), 700 + 4200 * g) - tief(rauschen(t), 300)) * g, .5)
t = zeit(.32); schreiben("klinge", 1.6 * tief(rauschen(t), 1800) * huelle(t, .001, .03) + ton(t, 120) * huelle(t, .002, .05) + sum(a * ton(t, f) * huelle(t, .001, d) for f, a, d in ((2130, .22, .07), (3470, .16, .05), (5210, .08, .03))), .6)
t = zeit(.8); schreiben("seelenhieb", tief(rauschen(t), 300 + 3000 * np.exp(-((t - .1) / .09) ** 2)) * np.exp(-((t - .12) / .11) ** 2) * 1.6 + ton(t, 520 * np.exp(-t * 2.5) + 130) * huelle(t, .03, .2) * .7 + ton(t, 784) * huelle(t, .05, .25) * .22, .75)
t = zeit(.9); schreiben("eisenhaut", sum(a * ton(t, f) * huelle(t, .004, d) for f, a, d in ((311, .8, .28), (467, .5, .24), (836, .35, .16), (1390, .2, .1))) + tief(rauschen(t), 900) * huelle(t, .002, .03), .5)
t = zeit(.55); schreiben("fauchen", tief(rauschen(t), 900 + 500 * np.sin(2 * np.pi * 23 * t)) * np.minimum(t / .08, 1) * np.exp(-t / .16) * (1 + .6 * np.sin(2 * np.pi * 31 * t)), .4)
t = zeit(1.6); schreiben("tor", tief(rauschen(t), 220) * np.minimum(t / .3, 1) * np.exp(-t / .5) * 3 + ton(t, 58) * np.minimum(t / .2, 1) * np.exp(-t / .5) * .8, .5)

# ---------- Stimmungen je Raumart, Schritte und Wucht (Weisung ARK-81 L5 bis L7) ----------
# Stimmungen: Schleifen ohne Naht. Alles wird im Kreis gerechnet (ganze Schwingungen je Schleife, Hall und Rauschen ueber die Fouriertransformation), stereo.
# Kein breites, an- und abschwellendes Rauschen: genau das klang wie Meer. Die Klaenge liegen zwischen 70 und 700 Hz, tiefer gibt kein Tablet wieder.
N = 24 * S; T = np.arange(N) / S; F = np.fft.rfftfreq(N, 1 / S); R = np.random.default_rng(81)
kreis = lambda f: round(f * 24) / 24


def band(tief_, hoch, weich=.25):
    """Gleichmaessiges Rauschen nur zwischen zwei Frequenzen, im Kreis."""
    g = np.exp(-(np.log2(np.maximum(F, 1) / np.sqrt(tief_ * hoch)) / (np.log2(hoch / tief_) / 2 + weich)) ** 4)
    x = np.fft.irfft(g * np.exp(2j * np.pi * R.random(len(F))), N); return x / np.sqrt(np.mean(x ** 2))


def liegt(f, a, zittern=1, weit=.3, obertoene=((1, .6), (2, .7), (3, .42), (4, .24), (6, .08))):
    """Liegender dunkler Klang: Grundton mit Obertoenen, schwebt langsam (ganze Zahl von Wellen je Schleife)."""
    x = sum(b * np.sin(2 * np.pi * kreis(f * n * v) * T + R.random() * 6) for n, b in obertoene for v in (1, 1.004))
    return a * x * (1 - weit + weit * np.sin(2 * np.pi * zittern * T / 24 + R.random() * 6))


def setzen(x, bei, klang, a=1):
    """Einen einzelnen Klang in die Schleife legen; was ueber das Ende ragt, kommt vorn wieder herein."""
    np.add.at(x, (int(bei * S) + np.arange(len(klang))) % N, a * klang)


def hall(x, laenge, anteil, hell=2500):
    """Raum: Nachklang als abklingendes Rauschen, links und rechts verschieden."""
    aus = []
    for _ in range(2):
        t = zeit(min(6, laenge * 2.5)); h = np.zeros(N); h[:len(t)] = R.normal(size=len(t)) * np.exp(-t / laenge * 3) * np.minimum(t / .015, 1)
        h /= np.sqrt(np.sum(h ** 2)); nass = np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(h) / (1 + (F / hell) ** 2), N); aus.append(x * (1 - anteil) + nass * anteil)
    return np.stack(aus)


def tropfen(f):
    t = zeit(.22); return ton(t, f * (1 + .5 * np.exp(-t * 60))) * huelle(t, .002, .035)


def kohle(k):
    t = zeit(.05); return rauschen(t) * huelle(t, .0005, .002 + .006 * k)


def lautheit(x):
    """Mittlere Lautheit in LUFS (Gewichtung nach ITU-R BS.1770, hier ueber das Spektrum)."""
    f = np.fft.rfftfreq(x.shape[-1], 1 / S); g = 10 ** (.4 / (1 + (1500 / np.maximum(f, 1)) ** 4)) * f ** 2 / (f ** 2 + 38.1 ** 2)
    return -.691 + 10 * np.log10(sum(np.mean(np.fft.irfft(np.fft.rfft(k) * np.sqrt(g), x.shape[-1]) ** 2) for k in np.atleast_2d(x)))


def stimmung(name, x, lufs):
    x = x * 10 ** ((lufs - lautheit(x)) / 20); assert np.abs(x).max() < .95, name
    with wave.open(f"{sys.argv[1]}/stimmung_{name}.wav", "wb") as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(S); w.writeframes((x.T * 32767).astype("<i2").tobytes())


# Halle der Klosterruine: leere Quinte, weit weg eine Totenglocke, einzelne Tropfen
x = liegt(73.4, .5) + liegt(110, .35, 2) + liegt(174.6, .10, 3, .6); t = zeit(7)
for bei, a in ((3, 1), (15, .6)): setzen(x, bei, sum(b * ton(t, f) * huelle(t, .01, d) for f, b, d in ((146.8, .5, 1.6), (174.1, .35, 1.2), (220.5, .3, .9), (294, .2, .6), (441, .1, .35))), 1.5 * a)
for bei in (7.3, 12.1, 21.4): setzen(x, bei, tropfen(1150 + 300 * R.random()), .35)
stimmung("halle", hall(x, 3.2, .5), -30)
# Gruft: enge Halbtonreibung, viele Tropfen mit langem Nachklang, zweimal ein ferner Atem aus den Saergen
x = liegt(77.8, .45) + liegt(82.4, .4, 2) + liegt(155.6, .14, 3, .7); t = zeit(3.4)
for bei in (1.2, 2.0, 5.9, 9.4, 10.1, 14.7, 18.3, 19.0, 22.6): setzen(x, bei, tropfen(700 + 900 * R.random()), .5)
for bei, f in ((6.5, 138), (17, 123)):
    b = np.sin(np.pi * t / t[-1]) ** 2; v = f * (1 - .12 * t / t[-1]) * (1 + .012 * np.sin(2 * np.pi * 4.1 * t))
    setzen(x, bei, b * sum(np.exp(-((f * n - 480) / 260) ** 2) * ton(t, v * n) for n in range(1, 8)), .55)
stimmung("gruft", hall(x, 4.2, .6, 1800), -30)
# Glutschlund: tiefes Grollen im Fels, knackende Glut, aechzendes Eisen
x = .16 * band(60, 130) * (1 + .3 * np.sin(2 * np.pi * 3 * T / 24)) + liegt(92.5, .4, 2) + liegt(130.8, .22, 1, .5); t = zeit(2.6)
for _ in range(150): setzen(x, 24 * R.random(), kohle(R.random()), .8 * R.random() ** 2 + .1)
for bei, f in ((4.5, 196), (13.2, 175), (20.3, 208)): setzen(x, bei, np.sin(np.pi * t / t[-1]) ** 2 * sum(a * ton(t, f * n * (1 + .03 * np.sin(2 * np.pi * .7 * t))) for n, a in ((1, .5), (2.76, .25), (5.4, .08))), .5)
stimmung("schlund", hall(x, 2.2, .4), -30)
# Nebenraum: eng und still, ein leiser Ton, etwas scharrt hinter der Mauer
x = liegt(98, .3) + liegt(146.8, .10, 2, .6)
for bei in (4.2, 4.4, 4.7, 13.5, 13.65, 13.9, 14.1): t = zeit(.12); setzen(x, bei, tief(rauschen(t), 1400) * np.sin(np.pi * t / t[-1]) ** 2, .5)
for bei in (9.1, 19.8): setzen(x, bei, tropfen(950), .3)
stimmung("nebenraum", hall(x, .7, .3), -35)
# Bossraum: Herzschlag, Reibung aus Halbton und Tritonus, ein dunkler Chor schwillt an
x = liegt(73.4, .35, 6, .25) + liegt(77.8, .3, 5, .3) + liegt(103.8, .28, 4, .5); t = zeit(.5)
for schlag in range(20):
    for ab, a in ((0, 1), (.27, .65)): setzen(x, schlag * 1.2 + ab, np.tanh(2.2 * ton(t, 62 + 70 * np.exp(-t * 30)) * huelle(t, .004, .09)), 1.1 * a)
chor = sum(np.exp(-((n * f - 560) / 300) ** 2) * np.sin(2 * np.pi * kreis(n * f * v) * T + R.random() * 6) for f in (146.8, 155.6, 207.7) for n in range(1, 7) for v in (.996, 1, 1.004))
x += .10 * chor * (.5 - .5 * np.cos(2 * np.pi * 2 * T / 24)) ** 2
stimmung("boss", hall(x, 2.8, .4), -27)
# Wachfeuer: Knistern und eine warme offene Quinte, der einzige freundliche Klang im Dungeon
x = liegt(110, .22, 1, .2) + liegt(164.8, .16, 2, .3) + liegt(220, .08, 3, .5) + .05 * band(120, 420) * (1 + .4 * np.sin(2 * np.pi * 29 * T / 24))
for _ in range(260): setzen(x, 24 * R.random(), kohle(R.random()), .9 * R.random() ** 3 + .06)
stimmung("wachfeuer", hall(x, .8, .2, 5000), -30)

# Schritte: der Boden (fuenf Arten) und dazu leise die Ruestung (drei Gewichte), je drei Fassungen, damit es nicht rattert
koerner = lambda t, dichte, f: tief(rauschen(t) * (R.random(len(t)) > 1 - dichte), f)
for nr in range(1, 4):
    v = 1 + .07 * (nr - 2); t = zeit(.24); stoss = ton(t, 95 * v + 70 * np.exp(-t * 70)) * huelle(t, .002, .032); ballen = np.where(t > .045, np.exp(-(t - .045) / .02), 0)
    schreiben(f"schritt_stein_{nr}", stoss + 1.3 * tief(rauschen(t), 2600 * v) * huelle(t, .001, .010) + .5 * tief(rauschen(t), 1500) * ballen, .5)
    schreiben(f"schritt_nass_{nr}", .9 * stoss + 1.1 * tief(rauschen(t), 1900 * v) * huelle(t, .002, .016) + sum(.25 * ton(t, f * v * (1 + 1.5 * t)) * np.where(t > b, np.exp(-(t - b) / .012), 0) for f, b in ((620, .03), (910, .055), (760, .085))), .5)
    schreiben(f"schritt_asche_{nr}", .8 * stoss + 5 * koerner(t, .06, 2300 * v) * huelle(t, .008, .045), .5)
    t = zeit(.34); schreiben(f"schritt_geroell_{nr}", ton(t, 110 * v) * huelle(t, .002, .03) + 7 * koerner(t, .02, 4200) * huelle(t, .004, .07) + sum(.4 * ton(t, f * v) * np.where(t > b, np.exp(-(t - b) / .006), 0) for f, b in ((1300, .05), (1750, .11), (1500, .17), (2100, .2))), .5)
    t = zeit(.24); schreiben(f"schritt_gras_{nr}", .8 * ton(t, 85 * v) * huelle(t, .004, .03) + 1.6 * (tief(rauschen(t), 3200 * v) - tief(rauschen(t), 700)) * huelle(t, .02, .035), .5)
    t = zeit(.3); schreiben(f"ruestung_leicht_{nr}", (tief(rauschen(t), 900 * v) - tief(rauschen(t), 250)) * np.sin(np.pi * np.minimum(t / .16, 1)) ** 2 * (1 + .7 * np.sin(2 * np.pi * 47 * v * t)), .5)
    schreiben(f"ruestung_mittel_{nr}", sum(R.uniform(.3, 1) * ton(t, R.uniform(2300, 5200)) * np.where(t > b, np.exp(-(t - b) / .014), 0) for b in R.uniform(0, .11, 14)), .5)
    schreiben(f"ruestung_schwer_{nr}", ton(t, 130 * v) * huelle(t, .002, .04) + sum(a * ton(t, f * v) * (huelle(t, .001, d) + .5 * np.where(t > .07, np.exp(-(t - .07) / d), 0)) for f, a, d in ((410, .6, .05), (690, .5, .04), (1130, .35, .03), (1870, .2, .02))), .5)

# Schwerttreffer: Schlag in den Leib (tief, gesaettigt, damit ihn auch ein Tablet wiedergibt), brechende Asche und Knochen, zuletzt die Klinge
for nr in range(1, 4):
    v = 1 + .06 * (nr - 2); t = zeit(.42)
    schreiben(f"schwert_treffer_{nr}", np.tanh(3 * ton(t, 70 * v + 210 * np.exp(-t * 38)) * huelle(t, .001, .085)) + .8 * ton(t, 235 * v) * huelle(t, .001, .05) + 2.2 * tief(rauschen(t), 1700 * v) * huelle(t, .001, .022) + 5 * koerner(t, .05, 2400) * huelle(t, .012, .06)
              + sum(a * ton(t, f * v) * huelle(t, .001, d) for f, a, d in ((1930, .15, .05), (3120, .11, .04), (4700, .06, .02))), .85)
    t = zeit(.30); g = np.exp(-((t - .10) / .045) ** 2); schreiben(f"schwert_schwung_{nr}", (tief(rauschen(t), (450 + 2600 * g) * v) - tief(rauschen(t), 180)) * g + .25 * ton(t, 150 * v + 90 * g) * g, .55)
