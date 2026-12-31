# Rechnet die Aufnahmen aus erzeuge_kulisse.py auf ihre Ebene zurueck: Farbe (Lichtwerte), Deckung, Richtung (u, v, t) und Glut.
import json, numpy as np, OpenEXR

def ebenen(datei):
    aus = {}
    with OpenEXR.File(datei, separate_channels=True) as f:
        for teil in f.parts:
            for n, k in teil.channels.items(): aus[n.split('.', 1)[-1] if n.startswith('ViewLayer.') else n] = np.asarray(k.pixels, dtype=np.float32)
    return aus

def bilinear(a, x, y):
    h, b = a.shape[:2]; x = np.clip(x, 0, b - 1.001); y = np.clip(y, 0, h - 1.001); i, j = x.astype(int), y.astype(int); fx, fy = (x - i)[..., None], (y - j)[..., None]
    return (a[j, i] * (1 - fx) + a[j, i + 1] * fx) * (1 - fy) + (a[j + 1, i] * (1 - fx) + a[j + 1, i + 1] * fx) * fy

def stueck(ordner, name):
    k = json.load(open(f'{ordner}/{name}.json')); e = ebenen(f'{ordner}/{name}.exr')
    st = lambda n, c: np.stack([e[f'{n}.{q}'] for q in c], -1)
    farbe, nor, ort, emit = st('Combined', 'RGBA'), st('Normal', 'XYZ'), st('Position', 'XYZ'), st('Emission', 'RGB') if 'Emission.R' in e else st('Emit', 'RGB')
    a = farbe[..., 3:4]
    if k['tief']:
        # im Gang: die Tiefe verschluckt das Licht, davor bleibt ein Schimmer in der Farbe des Abschnitts
        weit, r, g, b = k['tief']; t = np.maximum(0, ort[..., 1:2]); dunkel = np.exp(-t / weit * 1.6)
        farbe[..., :3] = farbe[..., :3] * dunkel * .9 + np.array([r, g, b]) * a * (1 - dunkel) * np.exp(-np.maximum(0, t - 1.2) / 2.2) * .35
    # Normale: Blender x, y, z -> u = x, v = z, t = -y; mit der Deckung gewichtet (Kanten)
    n = np.stack([nor[..., 0], nor[..., 2], -nor[..., 1]], -1) * a
    alles = np.concatenate([farbe, n, emit], -1)
    B, H = round(k['breit'] * k['fein']), round(k['hoch'] * k['fein']); FACH = 2
    u, v = np.meshgrid((np.arange(B * FACH) + .5) / FACH / k['fein'], k['hoch'] - (np.arange(H * FACH) + .5) / FACH / k['fein'])
    P = np.stack([u - k['breit'] / 2, v - k['hoch'] / 2, np.zeros_like(u)], -1); m = k['px'] / (2 * k['halb'])
    p = bilinear(alles, k['px'] / 2 + P @ np.array(k['rechts']) * m - .5, k['px'] / 2 - P @ np.array(k['auf']) * m - .5)
    p = p.reshape(H, FACH, B, FACH, -1).mean((1, 3)); a = p[..., 3:4]; s = np.maximum(a, 1e-4)
    f = p[..., :3] / s; n = p[..., 4:7]; n = n / np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-4); glut = np.clip(p[..., 7:10].max(-1, keepdims=True) / s / np.maximum(f.max(-1, keepdims=True), 1e-3), 0, 1)
    return f, a, n, glut

def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
