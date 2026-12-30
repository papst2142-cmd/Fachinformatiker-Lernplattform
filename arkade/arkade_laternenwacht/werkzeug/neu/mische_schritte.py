# Schritte und Ruestung der Laternenwacht aus echten Aufnahmen mischen (Nico 28.12.2026: die gerechneten Toene klangen "wie auf Glas schlagen").
# Quellen, beide CC0 von Kenney (www.kenney.nl): "Impact Sounds" (Schritte auf Beton, Gras, Schnee; Stein) und "RPG Audio" (Stiefel, Stoff, Leder).
#   python3 -I mische_schritte.py <Audio von Impact Sounds> <Audio von RPG Audio> <Zielordner ton/wacht>
#   python3 -I mische_schritte.py messen <wav> ...     Klirrmass wie im Test, je Datei
# Kein Ton wird gerechnet ausser Rauschen fuer das Wasser in der Gruft: ein Sinus klingt nach Glocke oder Glas, egal wie kurz.
import subprocess, sys, wave
import numpy as np
RATE = 44100
R = np.random.default_rng(28)

def lesen(pfad):
    d = subprocess.run(["ffmpeg", "-v", "error", "-i", pfad, "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    x = np.frombuffer(d, "<f4").astype(float)
    los = np.argmax(np.abs(x) > .02 * np.abs(x).max())
    return x[max(0, los - 40):]

def band(x, von, bis, steil=2):
    f = np.fft.rfftfreq(len(x) * 2, 1 / RATE)
    g = 1 / np.sqrt(1 + (f / bis) ** (2 * steil))
    if von: g = g / np.sqrt(1 + (von / np.maximum(f, 1e-3)) ** (2 * steil))
    return np.fft.irfft(np.fft.rfft(x, len(x) * 2) * g)[:len(x)]

def tempo(x, v): return np.interp(np.arange(0, len(x) - 1, v), np.arange(len(x)), x)

def eff(x):
    """Lautheit eines kurzen Tons: staerkste 50 ms."""
    n = int(.05 * RATE); e = np.convolve(np.pad(x, (0, n)) ** 2, np.ones(n) / n, "valid")
    return np.sqrt(e.max())

def gleich(x, soll): return x * soll / eff(x)

def mischen(dauer, *teile):
    aus = np.zeros(int(dauer * RATE))
    for x, laut, ab in teile:
        i = int(ab * RATE); y = gleich(x, laut)[:len(aus) - i]; aus[i:i + len(y)] += y
    n = int(.03 * RATE); aus[-n:] *= np.linspace(1, 0, n)
    return aus

def klirr(x):
    """Anteil der Schallenergie, der oberhalb von 600 Hz in einzelnen, lange stehenden Linien steckt (Glas, Glocke). Rauschen und Stoesse zaehlen nicht."""
    n = 2048; fenster = np.hanning(n); f = np.fft.rfftfreq(n, 1 / RATE); hoch = f > 600
    x = np.pad(x, (0, n)); linien = 0.
    S = np.array([np.abs(np.fft.rfft(x[i:i + n] * fenster)) ** 2 for i in range(0, len(x) - n, n // 4)])
    for s in S:
        grund = np.array([np.median(s[max(0, k - 12):k + 13]) for k in range(len(s))])
        linien += np.where(hoch & (s > 12 * grund), s, 0).sum()
    return linien / S.sum()

def schreiben(ordner, name, x, laut):
    x = np.tanh(gleich(x, laut))
    with wave.open(f"{ordner}/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
    print(f"{name:20s} {len(x) / RATE:.2f} s  Klirr {klirr(x):.2f}  Spitze {np.abs(x).max():.2f}")

def wasser():
    """Platschen: Rauschen, dessen Hoehe faellt, mit ungleichmaessigen Spritzern, ohne einen einzigen Ton."""
    t = np.arange(int(.26 * RATE)) / RATE
    spritz = np.interp(t, np.linspace(0, .26, 40), R.uniform(.1, 1, 40) ** 2)
    tief = band(R.normal(size=len(t)), 300, 1100) * np.minimum(t / .006, 1) * np.exp(-t / .045)
    hell = band(R.normal(size=len(t)), 1200, 3600) * spritz * np.minimum(t / .015, 1) * np.exp(-t / .07)
    return gleich(tief, 1) + .45 * gleich(hell, 1)

def bauen(impact, rpg, ziel):
    I = lambda n, i: lesen(f"{impact}/{n}_{i:03d}.ogg"); P = lambda n: lesen(f"{rpg}/{n}.ogg")
    stiefel = [P(f"footstep{i:02d}") for i in range(10)]
    for i in range(5):
        beton = I("footstep_concrete", i); v = 1 + .03 * (i - 2)
        # harter Boden: Ferse, dann die Sohle; das Klicken oberhalb von 3 kHz ist weg
        schreiben(ziel, f"schritt_stein_{i + 1}", mischen(.30, (band(beton, 60, 2600), 1, 0), (band(tempo(stiefel[i], v), 120, 2800), .5, .004)), .17)
        schreiben(ziel, f"schritt_nass_{i + 1}", mischen(.32, (band(beton, 60, 1500), 1, 0), (wasser(), .5, .006)), .17)
        schreiben(ziel, f"schritt_asche_{i + 1}", mischen(.34, (band(I("footstep_snow", i), 50, 1700), 1, 0), (band(I("footstep_carpet", i), 60, 900), .6, 0)), .17)
        brocken = [(band(tempo(I("footstep_concrete", int(R.integers(5))), R.uniform(1.5, 2.3)), 300, 3500), R.uniform(.08, .22), b) for b in R.uniform(.05, .22, 4)]
        schreiben(ziel, f"schritt_geroell_{i + 1}", mischen(.40, (band(beton, 60, 2200), .7, 0), (band(tempo(stiefel[5 + i], v), 100, 3800), 1, .003), *brocken), .17)
        schreiben(ziel, f"schritt_gras_{i + 1}", mischen(.32, (band(I("footstep_grass", i), 50, 2600), 1, 0), (band(P(f"cloth{1 + i % 4}"), 400, 3000), .22, .01)), .17)
        stoff, leder = band(P(f"cloth{1 + i % 4}"), 150, 2200), band(P(["handleSmallLeather", "handleSmallLeather2", "dropLeather", "beltHandle2", "handleSmallLeather"][i]), 120, 2000)
        schreiben(ziel, f"ruestung_leicht_{i + 1}", mischen(.24, (tempo(stoff, 1 + .05 * i), 1, 0)), .15)
        schreiben(ziel, f"ruestung_mittel_{i + 1}", mischen(.26, (leder, 1, 0), (stoff, .4, 0)), .15)
        # Platten, die auf Leder liegen: ein dumpfer Stoss, kein Klingeln
        schreiben(ziel, f"ruestung_schwer_{i + 1}", mischen(.28, (leder, 1, 0), (band(I("impactPlate_light", i), 150, 900), .5, .01), (band(I("impactPlate_light", (i + 2) % 5), 150, 800), .25, .09)), .15)

if sys.argv[1] == "messen":
    for p in sys.argv[2:]: print(f"{p.split('/')[-1]:26s} Klirr {klirr(lesen(p)):.2f}")
else: bauen(*sys.argv[1:4])
