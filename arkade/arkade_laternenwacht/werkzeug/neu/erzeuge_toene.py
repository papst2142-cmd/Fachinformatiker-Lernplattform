# Laternenwacht: eigene Kampftoene, gerechnet (keine fremden Aufnahmen).   python3 erzeuge_toene.py <zielordner ton/wacht>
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
