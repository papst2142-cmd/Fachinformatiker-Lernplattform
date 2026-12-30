# Arkade-Prototyp Laternenwacht: eigene Toene, gerechnet (keine fremden Aufnahmen).   python3 erzeuge_toene.py <zielordner>
import sys, wave
import numpy as np

S = 22050; R = np.random.default_rng(7)
zeit = lambda d: np.arange(int(S * d)) / S
huelle = lambda t, an, ab: np.minimum(t / an, 1) * np.exp(-t / ab)
rauschen = lambda t: R.uniform(-1, 1, len(t))


def tief(x, f):
    f = np.broadcast_to(np.asarray(f, float), x.shape); a = 1 - np.exp(-2 * np.pi * f / S); y = np.empty_like(x); v = 0.0
    for i in range(len(x)): v += a[i] * (x[i] - v); y[i] = v
    return y


def glocke(f, d, ab, teile=((1, 1), (2.01, .5), (2.99, .28), (4.2, .16))):
    t = zeit(d); return sum(g * np.sin(2 * np.pi * f * k * t) * np.exp(-t / (ab / k ** .5)) for k, g in teile) * np.minimum(t / .004, 1)


def ab(x, y, bei):
    i = int(bei * S); z = np.zeros(max(len(x), i + len(y))); z[:len(x)] += x; z[i:i + len(y)] += y; return z


def schreiben(name, x, spitze=0.7):
    x = x / max(1e-9, np.abs(x).max()) * spitze; n = min(200, len(x) // 4); x[-n:] *= np.linspace(1, 0, n)
    with wave.open(f"{sys.argv[1]}/{name}.wav", "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(S); w.writeframes((x * 32767).astype("<i2").tobytes())


t = zeit(.22); schreiben("funke", np.sin(2 * np.pi * np.cumsum(900 * np.exp(-t * 9) + 260) / S) * huelle(t, .004, .06) + .5 * tief(rauschen(t), 3000) * huelle(t, .002, .04), .45)
t = zeit(.18); schreiben("treffer", tief(rauschen(t), 1400) * huelle(t, .001, .035) * 2 + np.sin(2 * np.pi * 150 * t) * huelle(t, .002, .05), .55)
t = zeit(.4); schreiben("held_getroffen", np.sin(2 * np.pi * np.cumsum(190 * np.exp(-t * 4) + 60) / S) * huelle(t, .003, .11) + 1.2 * tief(rauschen(t), 700) * huelle(t, .002, .07), .8)
t = zeit(.7); schreiben("zerfallen", tief(rauschen(t), 2600 * np.exp(-t * 4) + 200) * huelle(t, .01, .2) + .3 * tief(rauschen(t) * (R.random(len(t)) > .985), 5000) * 6 * huelle(t, .05, .25), .5)
schreiben("seele", ab(glocke(880, .5, .16), glocke(1318.5, .5, .2), .06), .4)
t = zeit(.7); schreiben("seele_gefressen", np.sin(2 * np.pi * np.cumsum(420 * np.exp(-t * 3) + 70 + 25 * np.sin(2 * np.pi * 17 * t)) / S) * huelle(t, .02, .22) + .4 * tief(rauschen(t), 900) * huelle(t, .05, .15), .6)
t = zeit(1.1); schreiben("krieger", ab(tief(rauschen(t), 500) * np.minimum(t / .25, 1) * np.exp(-t / .3) * 2.2, glocke(220, .9, .35) * .6 + glocke(329.6, .9, .35) * .5, .3), .6)
schreiben("laterne", ab(ab(glocke(523.3, 1.2, .4), glocke(659.3, 1.1, .4), .09), glocke(784, 1.1, .45), .18), .5)
t = zeit(.18); schreiben("geht_nicht", np.sign(np.sin(2 * np.pi * 130 * t)) * huelle(t, .003, .07) * .5 + np.sin(2 * np.pi * 98 * t) * huelle(t, .003, .08), .3)
t = zeit(.35); schreiben("ausweichen", tief(rauschen(t), 500 + 2600 * np.exp(-((t - .1) / .07) ** 2)) * np.exp(-((t - .12) / .08) ** 2), .4)
schreiben("welle", ab(glocke(98, 3.0, 1.1), tief(rauschen(zeit(.1)), 500) * huelle(zeit(.1), .001, .02) * 2, 0), .75)
schreiben("gewonnen", ab(ab(ab(glocke(392, 2, .6), glocke(493.9, 2, .6), .18), glocke(587.3, 2, .6), .36), glocke(784, 2.2, .8), .54), .55)
schreiben("verloren", ab(ab(glocke(196, 2.6, .9), glocke(155.6, 2.6, .9), .45), glocke(130.8, 2.8, 1.1), .9), .65)
# Hintergrund: 16 s Schleife, Wind und tiefe Klaenge; alle Schwingungen gehen ganzzahlig auf, Rauschen ueberblendet
d = 16; t = zeit(d); u = int(S * 2); r = tief(rauschen(zeit(d + 2)), 260); r[:u] = r[:u] * np.linspace(0, 1, u) ** .5 + r[-u:] * np.linspace(1, 0, u) ** .5; r = r[:len(t)]
g = lambda f: round(f * d) / d
x = r * 5 * (.55 + .45 * np.sin(2 * np.pi * t * 2 / d))
for f, a, w in ((55, .5, 1), (82.4, .32, 2), (110, .2, 3), (164.8, .10, 1), (130.8, .09, 2)): x += a * np.sin(2 * np.pi * g(f) * t) * (.6 + .4 * np.sin(2 * np.pi * w * t / d + f))
x = x / np.abs(x).max() * .35
with wave.open(f"{sys.argv[1]}/hintergrund.wav", "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(S); w.writeframes((x * 32767).astype("<i2").tobytes())
