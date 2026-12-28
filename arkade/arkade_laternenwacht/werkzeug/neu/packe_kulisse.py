# Setzt die Stuecke aus erzeuge_kulisse.py zu den Bildstapeln der Laternenwacht zusammen:  packe_kulisse.py <ordner der Aufnahmen> <ordner grafik/wacht> <daten/wacht_kulisse.json>
# Je Abschnitt zwei Ebenen (a: Bauten, Gang, Bruch; b: Ranken und Dinge) zu 1024 Bildpunkten: kulisse_<Abschnitt>_<a|b>.png (Farbe, Deckung) und
# ..._richtung.png (rot, gruen = Richtung der Oberflaeche, blau = wie stark die Stelle selbst leuchtet).
import sys, json, numpy as np
from PIL import Image
from kulisse_bild import stueck, srgb
QUELLE, GRAFIK, DATEN = sys.argv[1:4]; N, RAND = 1024, 6
DINGE = ['d_regal', 'd_sargdeckel', 'd_altartuch', 'd_altarseite', 'd_sargseite', 'd_truhe_vorn', 'd_truhe_oben', 'd_truhe_seite', 'd_grabstein', 'd_grabplatte']
EBENEN = {
    '0_a': ['k_nische', 'k_fenster', 'k_gang', 'k_haufen', 'k_schutt'], '0_b': ['k_efeu_a', 'k_efeu_b', 'k_gras_a', 'k_gras_b', 'k_farn'] + DINGE,
    '1_a': ['g_grabnische', 'g_loewe', 'g_gang', 'g_haufen', 'g_schutt'], '1_b': ['g_wurzel_a', 'g_wurzel_b'] + DINGE,
    '2_a': ['s_nische', 's_gitter', 's_gang', 's_haufen', 's_schutt'], '2_b': ['s_dorn_a', 's_dorn_b'] + DINGE,
}
GEWICHT = {'d_': .80}

def setzen(masse):
    """Rechtecke von gross nach klein an die tiefste freie Stelle; None = passt nicht."""
    frei, aus = [(0, 0, N, N)], {}
    for n, (b, h) in sorted(masse.items(), key=lambda q: -max(q[1])):
        ok = [(y + h, x, x, y) for x, y, w, t in frei if w >= b and t >= h]
        if not ok: return None
        _, _, x, y = min(ok); aus[n] = (x, y); neu = []
        for a, c, w, t in frei:
            if x >= a + w or x + b <= a or y >= c + t or y + h <= c: neu.append((a, c, w, t)); continue
            if x > a: neu.append((a, c, x - a, t))
            if x + b < a + w: neu.append((x + b, c, a + w - x - b, t))
            if y > c: neu.append((a, c, w, y - c))
            if y + h < c + t: neu.append((a, y + h, w, c + t - y - h))
        frei = [r for i, r in enumerate(neu) if not any(i != j and r != s and s[0] <= r[0] and s[1] <= r[1] and s[0] + s[2] >= r[0] + r[2] and s[1] + s[3] >= r[1] + r[3] for j, s in enumerate(neu))]; frei = list(dict.fromkeys(frei))
    return aus

def kleiner(a, b, h):
    return np.stack([np.asarray(Image.fromarray(a[..., k].astype(np.float32)).resize((b, h), Image.LANCZOS)) for k in range(a.shape[-1])], -1)

def ausfuellen(rgb, a):
    """Farbe ueber den Umriss hinaus weiterziehen, sonst saeumen die Verkleinerungsstufen jedes Blatt dunkel."""
    fest = a > .5; f = np.where(fest, rgb, 0); g = fest.astype(np.float32)
    for r in (1, 2, 4, 8, 16, 32):
        s, w = np.zeros_like(f), np.zeros_like(g)
        for dy in (-r, 0, r):
            for dx in (-r, 0, r): s += np.roll(f, (dy, dx), (0, 1)); w += np.roll(g, (dy, dx), (0, 1))
        neu = (g < .5) & (w > .5); f = np.where(neu, s / np.maximum(w, 1), f); g = np.maximum(g, neu)
    return f

vorrat, daten = {}, {}
for e, namen in EBENEN.items():
    for n in namen:
        if n not in vorrat: vorrat[n] = (stueck(QUELLE, n), json.load(open(f'{QUELLE}/{n}.json')))
    mass = 1.0
    while True:
        masse = {}
        for n in namen:
            k = vorrat[n][1]; m = mass * k['fein'] * GEWICHT.get(n[:2], 1); masse[n] = (round(k['breit'] * m) + RAND, round(k['hoch'] * m) + RAND)
        if (ort := setzen(masse)): break
        mass *= .985
    farbe, richt = np.zeros((N, N, 4), np.float32), np.zeros((N, N, 3), np.float32); richt[..., :2] = .5
    for n, (x, y) in ort.items():
        (f, a, nn, g), k = vorrat[n]; b, h = masse[n][0] - RAND, masse[n][1] - RAND; x, y = x + RAND // 2, y + RAND // 2
        q = kleiner(np.concatenate([f * a, a, nn * a, g * a], -1), b, h); a = np.clip(q[..., 3:4], 0, 1); s = np.maximum(a, 1e-3); s_ = (slice(y, y + h), slice(x, x + b))
        nn = q[..., 4:7]; nn = nn / np.maximum(np.linalg.norm(nn, axis=-1, keepdims=True), 1e-3)
        farbe[s_] = np.concatenate([ausfuellen(srgb(q[..., :3] / s), a), a], -1); richt[s_] = np.concatenate([ausfuellen(nn[..., :2] * .5 + .5, a), np.clip(q[..., 7:8] / s, 0, 1) * (a > .5)], -1)
        daten.setdefault(n, {})
        daten[n][e[0]] = [3 if e[2] == 'a' else 4, round(x / N, 5), round(y / N, 5), round(b / N, 5), round(h / N, 5)]; daten[n]['masse'] = [k['breit'], k['hoch']]
    acht = lambda z: (np.clip(z, 0, 1) * 255 + .5).astype(np.uint8)
    Image.fromarray(acht(farbe)).save(f'{GRAFIK}/kulisse_{e}.png'); Image.fromarray(acht(richt)).save(f'{GRAFIK}/kulisse_{e}_richtung.png')
    print(e, f'{mass * 256:.0f} Bildpunkte je Meter, belegt {sum(b * h for b, h in masse.values()) / N / N:.0%}')
with open(DATEN, 'w') as z: z.write('{\n' + ',\n'.join(f' "{n}": {json.dumps(v)}' for n, v in sorted(daten.items())) + '\n}\n')
