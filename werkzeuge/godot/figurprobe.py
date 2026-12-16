#!/usr/bin/env python3
# A 1.65.0 (Weisung P12-931 Bausteine 4, 5, 6; P12-932 Grenzen Hautton): Auswertung der Pruefszene im echten Spiel
# (Haupt.Figurprobe.cs schreibt je Bild ein Foto und ein deckungsgleiches Maskenbild plus aufnahmen.json).
#
#   figurprobe.py messen <ordner> <bericht.json> [--referenz <ordner>] [--figuren <ordner>] [--gegenprobe <name>=<ordner> ...]
#       misst alle Bilder, legt bei Rot Pruefbilder ab (<ordner>/pruefbilder/, Foto und Messung nebeneinander, beschriftet) und
#       schreibt den Bericht. Rueckgabe 0 = gruen, 1 = rot, 2 = Fehler (Bild fehlt, Maske passt nicht, ...).
#       --figuren: Pruefsummen der Figurteile (*.glb) in den Bericht (der Test FigurprobeTests vergleicht sie mit den Dateien:
#       jeder neue Figurbau braucht einen neuen Lauf). --gegenprobe: ein Lauf eines alten Stands, der rot sein muss (z. B.
#       buendchen_369fdd6=<ordner>); sein Ergebnis steht im Bericht, ist er gruen, ist die Probe blind (rot).
#   figurprobe.py selbsttest   Messregeln an gemachten Bildern (gruen bleibt gruen, jeder Fehler wird rot).
#   figurprobe.py stellen <pruefung.json> <plan.json>
#       Baustein 4: macht aus den roten Zeilen der Figurpruefung (FigurPruefung, figuren/pruefung.json) einen Plan der Pruefszene
#       (Koerper, Outfit, Frisur, Bewegung und Zeit, Blick und Teil aus der Zeile); "messen" legt dann je rote Zeile ein Pruefbild
#       ab: oben die Fotos im Spiel aus allen Blicken, unten die Messung (Maske, betroffenes Teil rot), beschriftet mit der Zeile.
#   figurprobe.py referenz <ordner> <referenzordner> <name> --bild <bild> --stand <sha> --nachweis <text> --fenster y1,y2,x1,x2
#       [--nur-art haar,kleidung]  legt aus einem Lauf ein Referenzbild eines abgenommenen Stands ab (Baustein 6).
#   figurprobe.py kurz <bericht.json> <ziel.json>   kurzer Bericht fuers Repo (figuren/figurprobe.json).
#   Gegenproben (--gegenprobe name=ordner): Ordner mit Bildern eines alten, falschen Stands und erwartet.json
#       ({"arten": [...], "stand": sha, "nachweis": text}); fehlt eine erwartete Art, ist die Probe blind (rot).
#
# Messungen (je Bild nur in den Flaechen der Maske, Rand 2 Bildpunkte weg, damit Kanten nicht mitzaehlen):
#  hautbild  (P12-932): Gesicht, Hals und Hand je Hautstufe: Farbton Gruen/Rot und Blau/Rot des Medians gegen die gewaehlte Farbe
#            hoechstens +-0,04; Anschlag (ein Kanal >= 254) hoechstens 1 % der Haut-Bildpunkte. Nie lockern.
#  farbe     (P12-929/925): gewaehlte = gezeigte Farbe je Stoff (und Haar): Median der Flaeche von vorn je Kanal mindestens 0,85 x Soll - 0,02 und hoechstens Soll + 0,02 (Grenze wie FigurFarbPruefung).
#  loch      (P12-931): (a) Durchstich: Haut einer Koerpergruppe, die unter diesem Outfit nicht sichtbar sein darf
#            (FigurSoll.Sichtbar plus Kopf und Hals), mehr als 6 Bildpunkte; (b) Loch: Hintergrund ganz von der Figur
#            umschlossen, 3 Bildpunkte bis 0,4 % der Figur, Rand zu mindestens 90 % Stoff und nur EIN Koerperteil (arm_l, arm_r,
#            bein_l, bein_r, rumpf, je mindestens 15 % des Rands; Arm am Koerper oder zwischen den Beinen = natuerliche Luecke);
#            (c) Unterkleidung (Radler, Futter) ganz von EINEM anderen Stoff umschlossen und kleiner als 0,4 % der Figur;
#            (d) Haut durch Stoff: ein Stueck Haut ringsum (90 %) von Stoff umschlossen, 3 Bildpunkte bis 0,4 % der Figur (ohne
#            Kopf, Hals und Fuss: Kragen- und Schuhoeffnungen); (e) Durchstich in der Tiefe: Haut an Arm, Rumpf oder Oberschenkel,
#            die unter diesem Outfit verdeckt sein muss (wie (a); Nico P12-940 Punkt 2: der Oberarm am aermellosen Kleid ist erlaubt),
#            liegt 0,6 bis 10 mm VOR dem Stoff (Tiefenbilder der Szene), mehr als 6 Bildpunkte; (f) Aermel hohl: Innenseite des
#            Stoffs (Rueckseite, eigene Klasse der Maske) neben der Hand, mehr als 30 mm hinter der Hand, mindestens 10 % so gross
#            wie die Hand (man sieht in einen leeren Aermel; Nico P12-940 Punkt 1, bis dahin 20 %).
#  referenz  (Baustein 6): Flaeche der Referenz (Haar, Buendchen, ...) im Fenster gleich (Klassen je Bildpunkt hoechstens 2 %
#            anders) und Farbe im Fenster gleich (Median je Kanal hoechstens 6/255 anders); sonst rot mit Bild vorher/jetzt.
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

STUFEN = np.array([0, 64, 128, 191, 255])
RAND = 2
HAUT_TON = 0.04
HAUT_ANSCHLAG = 0.01
FARBE_ANTEIL, FARBE_ZUGABE = 0.85, 0.02
DURCHSTICH_PX = 6
LOCH_ANTEIL, LOCH_STOFF, LOCH_MIN, LOCH_TEIL = 0.004, 0.9, 3, 0.15   # Luecke Arm/Koerper hat Haut am Rand (< 90 % Stoff); unter 3 Bildpunkten Kantenrauschen
REF_KLASSEN, REF_FARBE = 0.02, 6
UNTER = ("radler", "futter")
SCHRIFT = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
# A 1.65.0 (Weisung P12-945 Frage 2 = a): feste Liste gewollter Oeffnungen des Quellmodells (keine Rot-Liste). Je Eintrag Koerper,
# Outfit, Stoff am Rand (Netz), Koerperteil am Rand, Hoehe in der Figur (0 = Scheitel, 1 = Sohle) und Hoechstgroesse in Bildpunkten;
# ein Loch passt nur, wenn alles stimmt. Neue, groessere oder anders liegende Loecher bleiben rot.
OEFFNUNGEN_DATEI = os.path.join(os.path.dirname(os.path.abspath(__file__)), "figurprobe_daten", "oeffnungen.json")


def oeffnungen_laden(datei=OEFFNUNGEN_DATEI):
    if not os.path.exists(datei):
        return []
    liste = json.load(open(datei, encoding="utf-8"))["oeffnungen"]
    for e in liste:
        for f in ("name", "koerper", "kleidung", "netz", "teil", "hoehe", "max_bildpunkte", "beleg_quelle", "beleg_unser"):
            if f not in e:
                raise ValueError(f"oeffnungen.json: Eintrag {e.get('name')} ohne {f}")
    return liste


OEFFNUNGEN = oeffnungen_laden()


def hexf(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])


def hexs(c):
    c = np.clip(np.round(np.asarray(c) * 255), 0, 255).astype(int)
    return "#%02X%02X%02X" % tuple(c)


# Bildbeschriftungen mit echten Umlauten (Dauerregel Nico 07.12.2026); die Texte im Bericht bleiben ASCII wie FigurPruefung
UMLAUTE = [("Pruef", "Prüf"), ("pruef", "prüf"), ("Flaeche", "Fläche"), ("flaeche", "fläche"), ("Aermel", "Ärmel"), ("aermel", "ärmel"),
           ("Knoechel", "Knöchel"), ("groess", "größ"), ("Groess", "Größ"), ("hoechst", "höchst"), ("Fuesse", "Füße"), ("Fuss", "Fuß"),
           ("fuer ", "für "), ("ueber", "über"), ("Haende", "Hände"), ("aussen", "außen"), ("Luecke", "Lücke"), ("natuerlich", "natürlich"),
           ("gruen", "grün"), ("Gruen", "Grün"), ("Rueck", "Rück"), ("rueck", "rück"), ("Zoepfe", "Zöpfe"), ("zoepfe", "zöpfe"),
           ("Buendchen", "Bündchen"), ("buendchen", "bündchen"), ("Abnahme-Nachweis", "Abnahme-Nachweis"), ("Staende", "Stände"),
           ("Stoff", "Stoff"), ("waehl", "wähl"), ("Waehl", "Wähl"), ("Hoehe", "Höhe"), ("Oeffnung", "Öffnung"), ("oeffnung", "öffnung"),
           ("Saeum", "Säum"), ("dicke", "dicke"), ("Ruecken", "Rücken"), ("Schluessel", "Schlüssel"), ("muess", "müss"), ("Muetze", "Mütze")]


def umlaute(t):
    for a, b in UMLAUTE:
        t = t.replace(a, b)
    return t


def schreib(d, ort, text, **k):
    d.text(ort, umlaute(text), **k)


def lade(ordner, a):
    foto = np.asarray(Image.open(os.path.join(ordner, a["name"] + ".png")).convert("RGB"))
    maske = np.asarray(Image.open(os.path.join(ordner, a["name"] + "_maske.png")).convert("RGB")).astype(int)
    if foto.shape != maske.shape:
        raise ValueError(f"{a['name']}: Foto und Maske ungleich gross")
    # Klasse je Bildpunkt: naechste Stufe je Kanal, nur wenn hoechstens 12 entfernt (Kanten mischen = keine Klasse)
    idx = np.abs(maske[..., None] - STUFEN).argmin(-1)
    nah = (np.abs(maske - STUFEN[idx]) <= 12).all(-1)
    code = idx[..., 0] * 25 + idx[..., 1] * 5 + idx[..., 2]
    tab = np.full(125, -1)
    for i, k in enumerate(a["klassen"]):
        r, g, b = (int(np.abs(STUFEN - v).argmin()) for v in k["farbe"])
        tab[r * 25 + g * 5 + b] = i
    kl = np.where(nah, tab[code], -1)
    leer = (maske.sum(-1) == 0)
    kl[leer] = -2  # Hintergrund
    return foto, kl


def schrumpf(m, n=RAND):
    m = m.copy()
    for _ in range(n):
        m[1:, :] &= m[:-1, :]
        m[:-1, :] &= m[1:, :]
        m[:, 1:] &= m[:, :-1]
        m[:, :-1] &= m[:, 1:]
    return m


def komponenten(m):
    """Zusammenhaengende Stuecke (4er-Nachbarschaft), ohne scipy."""
    lab = np.zeros(m.shape, int)
    h, w = m.shape
    n = 0
    ys, xs = np.nonzero(m)
    for y0, x0 in zip(ys, xs):
        if lab[y0, x0]:
            continue
        n += 1
        st = [(y0, x0)]
        lab[y0, x0] = n
        while st:
            y, x = st.pop()
            for yy, xx in ((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)):
                if 0 <= yy < h and 0 <= xx < w and m[yy, xx] and not lab[yy, xx]:
                    lab[yy, xx] = n
                    st.append((yy, xx))
    return lab, n


def rand_von(lab, i, kl):
    m = lab == i
    d = np.zeros_like(m)
    d[1:, :] |= m[:-1, :]
    d[:-1, :] |= m[1:, :]
    d[:, 1:] |= m[:, :-1]
    d[:, :-1] |= m[:, 1:]
    return kl[d & ~m]


def haut_idx(a, gruppe=None):
    # A 1.65.0 (P12-945): der Strumpf liegt im Haut-Netz, ist aber Stoff (Klasse "kleidung"), nie Haut
    return [i for i, k in enumerate(a["klassen"]) if k["netz"].startswith("Haut_") and k.get("art", "haut") == "haut" and (gruppe is None or k["gruppe"] == gruppe)]


def maske_von(kl, idx):
    return np.isin(kl, idx) if idx else np.zeros(kl.shape, bool)


def stelle(name, a, art, text, maske, wert=None):
    return {"bild": a["name"], "art": art, "text": text, "maske": maske, "wert": wert, "aufnahme": a}


def miss_haut(a, foto, kl, funde, werte):
    ziel = hexf(a["haut"])
    alle = maske_von(kl, haut_idx(a))
    if alle.sum() > 0:
        anschlag = float((foto[alle] >= 254).any(-1).mean())
        werte.append({"bild": a["name"], "art": "anschlag", "anteil": round(anschlag, 4)})
        if anschlag > HAUT_ANSCHLAG:
            funde.append(stelle(a["name"], a, "Hautton Anschlag", f"Haut am Anschlag {anschlag * 100:.1f} % der Haut-Bildpunkte (Grenze {HAUT_ANSCHLAG * 100:.0f} %), Haut {a['haut']}", alle & (foto >= 254).any(-1), anschlag))
    for g, name in (("kopf", "Gesicht"), ("hals", "Hals"), ("hand", "Hand")):
        m = schrumpf(maske_von(kl, haut_idx(a, g)))
        if m.sum() < 150:
            continue
        med = np.median(foto[m].astype(float), axis=0) / 255
        if med[0] <= 0:
            continue
        dg, db = med[1] / med[0] - ziel[1] / ziel[0], med[2] / med[0] - ziel[2] / ziel[0]
        werte.append({"bild": a["name"], "art": "hautton", "stelle": name, "median": hexs(med), "soll": a["haut"], "gr": round(float(dg), 4), "br": round(float(db), 4), "punkte": int(m.sum())})
        if abs(dg) > HAUT_TON or abs(db) > HAUT_TON:
            funde.append(stelle(a["name"], a, "Hautton", f"{name} {hexs(med)} statt Farbton von {a['haut']}: Gruen/Rot {dg:+.3f}, Blau/Rot {db:+.3f} (Grenze +-{HAUT_TON})", m, [round(float(dg), 4), round(float(db), 4)]))


def miss_farbe(a, foto, kl, funde, werte):
    # eine Flaeche kann in mehreren Klassen stehen (je Koerperteil): fuer die Farbe zusammen messen
    flaechen = {}
    for i, k in enumerate(a["klassen"]):
        flaechen.setdefault((k["art"], k["netz"], k["flaeche"]), []).append(i)
    for idx in flaechen.values():
        k = a["klassen"][idx[0]]
        soll = k.get("soll")
        if k["art"] == "haar" and a.get("haar"):
            soll = list(hexf(a["haar"]))
        if soll is None:
            continue
        m = schrumpf(np.isin(kl, idx))
        if m.sum() < 200:
            continue
        med = np.median(foto[m].astype(float) / 255, axis=0)
        soll = np.asarray(soll)
        gut = all(FARBE_ANTEIL * soll[c] - FARBE_ZUGABE <= med[c] <= soll[c] + FARBE_ZUGABE for c in range(3))
        werte.append({"bild": a["name"], "art": "farbe", "material": k["material"], "gezeigt": hexs(med), "soll": hexs(soll), "gut": gut})
        if not gut:
            funde.append(stelle(a["name"], a, "Farbe", f"{k['netz']} ({k['material']}): gezeigt {hexs(med)} statt {hexs(soll)} (je Kanal 0,85 x Soll - 0,02 bis Soll + 0,02)", m))


def teile_am_rand(a, r):
    """Koerperteile (arm_l, bein_r, rumpf ...) mit mindestens LOCH_TEIL Anteil am Rand: zwei Teile = natuerliche Luecke (Arm am Koerper, Beine)."""
    if r.size == 0:
        return set()
    zahl = {}
    for k in r[r >= 0]:
        t = a["klassen"][int(k)].get("teil", "")
        zahl[t] = zahl.get(t, 0) + 1
    return {t for t, z in zahl.items() if t and z >= LOCH_TEIL * r.size}


def loch_info(a, m, r, fig):
    """Lage eines Lochs: Stoff am Rand (haeufigstes Netz), Koerperteil am Rand, Hoehe der Mitte in der Figur (0 Scheitel, 1 Sohle)."""
    zahl = {}
    for k in r[r >= 0]:
        n = a["klassen"][int(k)]["netz"]
        zahl[n] = zahl.get(n, 0) + 1
    netz = max(sorted(zahl), key=lambda x: zahl[x]) if zahl else ""
    teile = sorted(teile_am_rand(a, r))
    ys = np.nonzero(fig.any(1))[0]
    y0, y1 = (int(ys[0]), int(ys[-1])) if ys.size else (0, 1)
    my = float(np.nonzero(m)[0].mean())
    return {"netz": netz, "teil": teile[0] if teile else "", "hoehe": round((my - y0) / max(1, y1 - y0), 3)}


def oeffnung_passt(a, info, gr, liste=None):
    for e in OEFFNUNGEN if liste is None else liste:
        if (e["koerper"] == a.get("koerper") and e["kleidung"] == a.get("kleidung") and info["netz"] in e["netz"] and info["teil"] in e["teil"]
                and e["hoehe"][0] <= info["hoehe"] <= e["hoehe"][1] and gr <= e["max_bildpunkte"]):
            return e
    return None


def gegenprobe_oeffnung(a, kl, m, e):
    """Gegenprobe P12-945: das erlaubte Loch kuenstlich groesser machen (in den Stoff hinein), bis es ueber dem Eintrag liegt; es muss rot werden."""
    kl2 = kl.copy()
    g = m.copy()
    for _ in range(40):
        if int(g.sum()) > e["max_bildpunkte"]:
            break
        d = g.copy()
        d[1:, :] |= g[:-1, :]
        d[:-1, :] |= g[1:, :]
        d[:, 1:] |= g[:, :-1]
        d[:, :-1] |= g[:, 1:]
        ring = np.argwhere(d & ~g & (kl2 >= 0))
        need = e["max_bildpunkte"] + 1 - int(g.sum())
        # nur so viele Randpunkte dazu, wie noetig (knapp ueber dem Eintrag, nicht ueber der Loch-Grenze der Figur)
        for y, x in ring[:max(0, need)]:
            g[y, x] = True
    kl2[g] = -2
    f, w = [], []
    miss_loch(a, None, kl2, f, w, None, gegen=True)
    return any(x["art"] == "Loch" for x in f), int(g.sum())


erlaubt_gesehen = []


def miss_loch(a, foto, kl, funde, werte, ordner=None, gegen=False):
    fig = kl != -2
    flaeche = int(fig.sum())
    erlaubt = set(a["sichtbar_soll"]) | {"kopf", "hals"}
    for g in sorted({a["klassen"][i]["gruppe"] for i in haut_idx(a)} - erlaubt):
        m = schrumpf(maske_von(kl, haut_idx(a, g)), 1)
        if m.sum() > DURCHSTICH_PX:
            funde.append(stelle(a["name"], a, "Durchstich", f"Haut {g} sichtbar ({int(m.sum())} Bildpunkte), unter {a['kleidung']} nicht erlaubt", m, int(m.sum())))
    stoff = {i for i, k in enumerate(a["klassen"]) if k["art"] in ("kleidung", "innen")}
    # (b) Loch: Hintergrund ganz von der Figur umschlossen
    lab, n = komponenten(kl == -2)
    aussen = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    for i in range(1, n + 1):
        if i in aussen:
            continue
        m = lab == i
        gr = int(m.sum())
        r = rand_von(lab, i, kl)
        anteil = float(np.isin(r, list(stoff)).mean()) if r.size else 0
        if LOCH_MIN <= gr < LOCH_ANTEIL * flaeche and anteil >= LOCH_STOFF and len(teile_am_rand(a, r)) < 2:
            info = loch_info(a, m, r, fig)
            e = oeffnung_passt(a, info, gr)
            if e is not None:
                werte.append({"bild": a["name"], "art": "loch_erlaubt", "oeffnung": e["name"], "bildpunkte": gr, "max": e["max_bildpunkte"], **info,
                               "mitte": [int(np.nonzero(m)[1].mean()), int(np.nonzero(m)[0].mean())]})
                if not gegen:
                    erlaubt_gesehen.append((a, kl, m, e))
                continue
            funde.append(stelle(a["name"], a, "Loch", f"Hintergrund durch die Kleidung sichtbar ({gr} Bildpunkte, Rand {anteil * 100:.0f} % Stoff, "
                                f"{info['netz']} {info['teil'] or '-'} Hoehe {info['hoehe']:.2f})", m, gr))
    # (c) Unterkleidung ganz von EINEM anderen Stoff umschlossen
    unter = [i for i in stoff if any(w in a["klassen"][i]["material"].lower() for w in UNTER)]
    for u in unter:
        lab, n = komponenten(kl == u)
        for i in range(1, n + 1):
            m = lab == i
            gr = int(m.sum())
            r = rand_von(lab, i, kl)
            if r.size == 0 or gr >= LOCH_ANTEIL * flaeche or gr < 4:
                continue
            werte_r, zahl = np.unique(r, return_counts=True)
            if len(werte_r) == 1 and werte_r[0] in stoff:
                funde.append(stelle(a["name"], a, "Unterkleidung", f"{a['klassen'][u]['netz']} durch {a['klassen'][int(werte_r[0])]['netz']} sichtbar ({gr} Bildpunkte)", m, gr))
    # (d) Haut-Insel: ein Stueck Haut ringsum von Stoff umschlossen (Haut schaut durch einen Riss im Stoff)
    # Hals und Fuss ausgenommen: Kragen- und Schuhoeffnungen zeigen dort Haut ringsum im Stoff (Knoechel prueft FigurPruefung)
    haut = maske_von(kl, [i for i in haut_idx(a) if a["klassen"][i]["gruppe"] not in OFFEN])
    lab, n = komponenten(haut)
    for i in range(1, n + 1):
        m = lab == i
        gr = int(m.sum())
        if not LOCH_MIN <= gr < LOCH_ANTEIL * flaeche:
            continue
        r = rand_von(lab, i, kl)
        anteil = float(np.isin(r, list(stoff)).mean()) if r.size else 0
        if anteil >= LOCH_STOFF:
            g = sorted({a["klassen"][int(k)]["gruppe"] for k in np.unique(kl[m])})
            funde.append(stelle(a["name"], a, "Haut durch Stoff", f"Haut ({', '.join(g)}) ringsum von Stoff umschlossen ({gr} Bildpunkte, Rand {anteil * 100:.0f} % Stoff)", m, gr))
    # (f) hohl: Innenseite des Stoffs neben der Hand mindestens HOHL_ANTEIL so gross wie die Hand (man sieht in einen leeren Aermel)
    innen = [i for i, k in enumerate(a["klassen"]) if k["art"] == "innen"]
    hand = maske_von(kl, [i for i in haut_idx(a) if a["klassen"][i]["gruppe"] == "hand"])
    tf0 = os.path.join(ordner or "", a["name"] + "_tiefe.png")
    if innen and hand.any() and ordner and os.path.exists(tf0):
        # nur Innenseite TIEF im Aermel zaehlt (mehr als HOHL_TIEFE hinter der Hand): der Rand eines weiten Buendchens neben dem
        # Handgelenk ist natuerlich, der leere Schlauch dahinter nicht
        t0 = tiefe(tf0)
        hand_t = float(np.nanmedian(t0[hand])) if np.isfinite(t0[hand]).any() else np.nan
        with np.errstate(invalid="ignore"):
            tief = maske_von(kl, innen) & (t0 > hand_t + HOHL_TIEFE)
        lab, n = komponenten(tief)
        hl, hn = komponenten(hand)
        for i in range(1, n + 1):
            m = lab == i
            nb = np.zeros_like(m)
            nb[1:, :] |= m[:-1, :]
            nb[:-1, :] |= m[1:, :]
            nb[:, 1:] |= m[:, :-1]
            nb[:, :-1] |= m[:, 1:]
            an = set(np.unique(hl[nb & hand])) - {0}
            if not an:
                continue
            hgr = max(int((hl == j).sum()) for j in an)
            gr = int(m.sum())
            if gr >= HOHL_ANTEIL * hgr and gr >= LOCH_MIN:
                funde.append(stelle(a["name"], a, "Aermel hohl", f"Innenseite des Stoffs tiefer als {HOHL_TIEFE:.0f} mm hinter der Hand sichtbar ({gr} Bildpunkte, Hand {hgr}; Grenze {HOHL_ANTEIL * 100:.0f} % der Hand): man sieht in einen leeren Aermel", m, gr))
    # (e) Tiefe: Haut liegt knapp VOR dem Stoff (0,6 bis 10 mm), also durch ihn hindurch (Hand und Kopf ausgenommen: duerfen auf Stoff liegen)
    tf = os.path.join(ordner or "", a["name"] + "_tiefe.png")
    if ordner and os.path.exists(tf):
        t, st_ = tiefe(tf), tiefe(os.path.join(ordner, a["name"] + "_tiefe_stoff.png"))
        diff = st_ - t
        nah = np.zeros(kl.shape, bool)
        verdeckt = TIEFE_GRUPPEN - set(a["sichtbar_soll"])
        idx = [i for i in haut_idx(a) if a["klassen"][i]["gruppe"] in verdeckt]
        with np.errstate(invalid="ignore"):
            nah = maske_von(kl, idx) & (diff > TIEFE_VON) & (diff <= TIEFE_BIS)
        nah = schrumpf(nah, 1)
        werte.append({"bild": a["name"], "art": "haut_vor_stoff", "bildpunkte": int(nah.sum())})
        if nah.sum() > DURCHSTICH_PX:
            funde.append(stelle(a["name"], a, "Durchstich", f"Haut liegt {TIEFE_VON}-{TIEFE_BIS:.0f} mm vor dem Stoff, sticht durch ({int(nah.sum())} Bildpunkte)", nah, int(nah.sum())))
    werte.append({"bild": a["name"], "art": "figur", "bildpunkte": flaeche})


# Tiefenbild der Pruefszene: 3 Kanaele je 32 Stufen (0,5 mm); dunkle Stufen kommen durch sRGB verschoben an, daher feste Tabelle
TIEFE_STUFEN = np.array([0, 6, 18, 25, 36, 42, 51, 60, 67, 76, 84, 91, 100, 108] + [8 * k + 4 for k in range(14, 32)])
TIEFE_VON, TIEFE_BIS = 0.6, 10.0
HOHL_ANTEIL, HOHL_TIEFE = 0.1, 30.0   # Nico P12-940 Punkt 1: 10 % der Hand (bis dahin 20 %)
OFFEN = {"hals", "fuss", "kopf"}
TIEFE_GRUPPEN = {"unterarm", "oberarm", "rumpf", "oberschenkel"}   # Waden und Fuesse stehen in Schuhoeffnungen knapp vor dem Schuh


def tiefe(datei):
    b = np.asarray(Image.open(datei).convert("RGB")).astype(int)
    st = np.abs(b[..., None] - TIEFE_STUFEN).argmin(-1)
    v = st[..., 0] * 1024 + st[..., 1] * 32 + st[..., 2]
    return np.where(v == 0, np.nan, v / 2.0)


def pruefbild(ordner, f, nr):
    """Foto (Ausschnitt um die Stelle, vergroessert) und Messung (Maske, Stelle rot) nebeneinander, beschriftet."""
    a = f["aufnahme"]
    foto = np.asarray(Image.open(os.path.join(ordner, a["name"] + ".png")).convert("RGB"))
    maske = np.asarray(Image.open(os.path.join(ordner, a["name"] + "_maske.png")).convert("RGB")).copy()
    m = f["maske"]
    ys, xs = np.nonzero(m) if m is not None and m.any() else (np.array([foto.shape[0] // 2]), np.array([foto.shape[1] // 2]))
    cy, cx = int(ys.mean()), int(xs.mean())
    halb = max(60, int(max(ys.max() - ys.min(), xs.max() - xs.min()) * 1.5))
    y1, y2 = max(0, cy - halb), min(foto.shape[0], cy + halb)
    x1, x2 = max(0, cx - halb), min(foto.shape[1], cx + halb)
    mess = maske.copy()
    if m is not None:
        mess[m] = [255, 0, 0]
    teile = [foto[y1:y2, x1:x2], mess[y1:y2, x1:x2], foto]
    hoehe = 480
    bilder = [Image.fromarray(t).resize((max(1, int(t.shape[1] * hoehe / t.shape[0])), hoehe), Image.NEAREST if i == 1 else Image.LANCZOS) for i, t in enumerate(teile)]
    breite = sum(b.width for b in bilder) + 20
    ziel = Image.new("RGB", (breite, hoehe + 70), (255, 255, 255))
    x = 0
    for b in bilder:
        ziel.paste(b, (x, 70))
        x += b.width + 10
    d = ImageDraw.Draw(ziel)
    s = ImageFont.truetype(SCHRIFT, 16)
    schreib(d, (6, 4), f"ROT {f['art']}: {a['name']} ({a['koerper']} {a['kleidung']}, {a['tun']} {a['zeit']:.2f} s, Blick {a['blick']} Grad)", fill=(0, 0, 0), font=s)
    schreib(d, (6, 26), f["text"][:150], fill=(180, 0, 0), font=s)
    schreib(d, (6, 48), "links Foto im Spiel (Ausschnitt), Mitte Messung (Maske, Stelle rot), rechts ganzes Foto", fill=(80, 80, 80), font=s)
    os.makedirs(os.path.join(ordner, "pruefbilder"), exist_ok=True)
    datei = os.path.join("pruefbilder", f"{nr:03d}_{f['art'].replace(' ', '_')}_{a['name']}.png")
    ziel.save(os.path.join(ordner, datei))
    return datei


def referenzen_vergleichen(ordner, refordner, aufnahmen, funde, werte, fehlend_rot=True):
    p = os.path.join(refordner, "referenz.json")
    if not os.path.exists(p):
        return
    ref = json.load(open(p, encoding="utf-8"))
    for r in ref["referenzen"]:
        if r.get("ersetzt_durch"):
            werte.append({"art": "referenz", "name": r["name"], "ergebnis": "ersetzt durch " + r["ersetzt_durch"]})
            continue
        a = next((x for x in aufnahmen if x["name"] == r["bild"]), None)
        if a is None:
            if not fehlend_rot:
                continue
            funde.append({"bild": r["bild"], "art": "Referenz fehlt", "text": f"Referenz {r['name']}: Bild {r['bild']} nicht aufgenommen", "maske": None, "aufnahme": None})
            continue
        foto, kl = lade(ordner, a)
        rfoto = np.asarray(Image.open(os.path.join(refordner, r["bild"] + ".png")).convert("RGB"))
        rmaske = np.asarray(Image.open(os.path.join(refordner, r["bild"] + "_maske.png")).convert("RGB")).astype(int)
        y1, y2, x1, x2 = r["fenster"]
        # Klassen der Referenz nach Art/Netz/Gruppe (nicht nach Farbe: die Nummern koennen sich verschieben)
        def schluessel(k):
            return (k["art"], k["netz"], k["flaeche"], k["gruppe"])
        rk = r["klassen"]
        rkl = lade_ref_klassen(rmaske, rk)
        def namen(klf, ks):
            tab = {i: schluessel(k) for i, k in enumerate(ks)}
            tab[-1] = ("-", "", 0, "")
            tab[-2] = ("leer", "", 0, "")
            return np.vectorize(lambda v: "|".join(map(str, tab[v])), otypes=[object])(klf)
        a_n = namen(kl[y1:y2, x1:x2], a["klassen"])
        r_n = namen(rkl[y1:y2, x1:x2], rk)
        nur = r.get("nur_art")
        if nur:
            sel = np.vectorize(lambda s: s.split("|")[0] in nur)(a_n) | np.vectorize(lambda s: s.split("|")[0] in nur)(r_n)
        else:
            sel = np.ones(a_n.shape, bool)
        anders = (a_n != r_n) & sel & (a_n != "-|||") & (r_n != "-|||")
        anteil = float(anders.sum() / max(1, sel.sum()))
        fa = np.median(foto[y1:y2, x1:x2][sel].astype(float), axis=0) if sel.any() else np.zeros(3)
        fr = np.median(rfoto[y1:y2, x1:x2][sel].astype(float), axis=0) if sel.any() else np.zeros(3)
        dfarbe = float(np.abs(fa - fr).max())
        gut = anteil <= REF_KLASSEN and dfarbe <= REF_FARBE
        werte.append({"art": "referenz", "name": r["name"], "anders": round(anteil, 4), "farbe": round(dfarbe, 1), "gut": gut})
        if not gut:
            m = np.zeros(kl.shape, bool)
            m[y1:y2, x1:x2] = anders
            f = {"bild": a["name"], "art": "Referenz", "text": f"{r['name']} weicht ab: {anteil * 100:.1f} % der Flaeche anders (Grenze {REF_KLASSEN * 100:.0f} %), Farbe {dfarbe:.0f}/255 (Grenze {REF_FARBE}); abgenommen: {r['nachweis']}", "maske": m, "aufnahme": a, "referenz": r, "refordner": refordner}
            funde.append(f)


def lade_ref_klassen(rmaske, ks):
    idx = np.abs(rmaske[..., None] - STUFEN).argmin(-1)
    nah = (np.abs(rmaske - STUFEN[idx]) <= 12).all(-1)
    code = idx[..., 0] * 25 + idx[..., 1] * 5 + idx[..., 2]
    tab = np.full(125, -1)
    for i, k in enumerate(ks):
        r, g, b = (int(np.abs(STUFEN - v).argmin()) for v in k["farbe"])
        tab[r * 25 + g * 5 + b] = i
    kl = np.where(nah, tab[code], -1)
    kl[rmaske.sum(-1) == 0] = -2
    return kl


def vorher_jetzt(ordner, f, nr):
    """Baustein 6: Bild vorher (Referenz) / jetzt / Unterschied, beschriftet."""
    r, a = f["referenz"], f["aufnahme"]
    y1, y2, x1, x2 = r["fenster"]
    vor = np.asarray(Image.open(os.path.join(f["refordner"], r["bild"] + ".png")).convert("RGB"))[y1:y2, x1:x2]
    jetzt = np.asarray(Image.open(os.path.join(ordner, a["name"] + ".png")).convert("RGB"))[y1:y2, x1:x2]
    diff = jetzt.copy()
    diff[f["maske"][y1:y2, x1:x2]] = [255, 0, 0]
    hoehe = 480
    bilder = [Image.fromarray(t).resize((int(t.shape[1] * hoehe / t.shape[0]), hoehe), Image.LANCZOS) for t in (vor, jetzt, diff)]
    ziel = Image.new("RGB", (sum(b.width for b in bilder) + 20, hoehe + 70), (255, 255, 255))
    x = 0
    for b in bilder:
        ziel.paste(b, (x, 70))
        x += b.width + 10
    d = ImageDraw.Draw(ziel)
    s = ImageFont.truetype(SCHRIFT, 16)
    schreib(d, (6, 4), f"ROT Referenz {r['name']} (Stand {r['stand']})", fill=(0, 0, 0), font=s)
    schreib(d, (6, 26), f["text"][:150], fill=(180, 0, 0), font=s)
    schreib(d, (6, 48), "links vorher (abgenommen), Mitte jetzt, rechts jetzt mit Abweichung rot", fill=(80, 80, 80), font=s)
    os.makedirs(os.path.join(ordner, "pruefbilder"), exist_ok=True)
    datei = os.path.join("pruefbilder", f"{nr:03d}_Referenz_{r['name']}.png")
    ziel.save(os.path.join(ordner, datei))
    return datei


def figuren_summen(ordner):
    import hashlib
    return {f: hashlib.sha256(open(os.path.join(ordner, f), "rb").read()).hexdigest() for f in sorted(os.listdir(ordner)) if f.endswith(".glb")}


def messen(ordner, bericht, refordner=None, figuren=None, gegenproben=(), gegenprobe=None):
    d = json.load(open(os.path.join(ordner, "aufnahmen.json"), encoding="utf-8"))
    funde, werte = [], []
    erlaubt_gesehen.clear()
    for a in d["aufnahmen"]:
        foto, kl = lade(ordner, a)
        if (kl == -1).mean() > 0.05:
            raise ValueError(f"{a['name']}: {(kl == -1).mean() * 100:.1f} % der Maske ohne Klasse (Maske passt nicht)")
        innen = np.isin(kl, [i for i, k in enumerate(a["klassen"]) if k["art"] == "innen"])
        if innen.sum() > 0.5 * max(1, (kl >= 0).sum()) and a["zweck"] != "stelle":
            raise ValueError(f"{a['name']}: Kamera steht in der Figur (mehr als die Haelfte Innenseite), Blick im Plan aendern")
        if a["zweck"] == "hautbild":
            miss_haut(a, foto, kl, funde, werte)
        elif a["zweck"] == "farbe" and a["blick"] == 0:
            miss_farbe(a, foto, kl, funde, werte)
        elif a["zweck"] == "loch":
            miss_loch(a, foto, kl, funde, werte, ordner)
    # Gegenprobe der Liste gewollter Oeffnungen (P12-945): je Eintrag das erste gesehene Loch kuenstlich vergroessert -> muss rot sein
    gp_oeffnung = []
    for name in sorted({e["name"] for _, _, _, e in erlaubt_gesehen}):
        a0, kl0, m0, e0 = next(x for x in erlaubt_gesehen if x[3]["name"] == name)
        rot0, gr0 = gegenprobe_oeffnung(a0, kl0, m0, e0)
        gp_oeffnung.append({"oeffnung": name, "bild": a0["name"], "groesser_bildpunkte": gr0, "max": e0["max_bildpunkte"], "rot": rot0})
        if not rot0:
            funde.append({"bild": a0["name"], "art": "Gegenprobe", "text": f"Gegenprobe Oeffnung {name}: vergroessertes Loch ({gr0} Bildpunkte) nicht rot (Liste blind)"})
    erlaubt_gesehen.clear()
    werte.extend({"art": "gegenprobe_oeffnung", **x} for x in gp_oeffnung)
    if refordner:
        referenzen_vergleichen(ordner, refordner, d["aufnahmen"], funde, werte, fehlend_rot=gegenprobe is None)
    rot = []
    gruppen = {}
    for a in d["aufnahmen"]:
        if a["zweck"] == "stelle":
            gruppen.setdefault(a["aufnahme"], []).append(a)
    for nr, (name, g) in enumerate(sorted(gruppen.items()), 1):
        datei, text = pruefbild_stelle(ordner, g, 500 + nr)
        rot.append({"art": "Figurpruefung", "bild": name, "text": text, "pruefbild": datei})
    for nr, f in enumerate(funde, 1):
        datei = None if gegenprobe else vorher_jetzt(ordner, f, nr) if f.get("referenz") else pruefbild(ordner, f, nr) if f.get("aufnahme") else None
        rot.append({"art": f["art"], "bild": f["bild"], "text": f["text"], "pruefbild": datei})
    gp = []
    for name, go in gegenproben:
        # Gegenprobe: Bilder eines alten (falschen) Stands; erwartet.json nennt, welche Arten rot sein muessen
        import tempfile
        erw = json.load(open(os.path.join(go, "erwartet.json"), encoding="utf-8"))
        with tempfile.TemporaryDirectory() as tmp:
            gb = os.path.join(tmp, "bericht.json")
            messen(go, gb, refordner, gegenprobe=tmp)
            g = json.load(open(gb, encoding="utf-8"))
        arten = sorted({r["art"] for r in g["rot"]})
        fehlt = [x for x in erw["arten"] if x not in arten]
        gp.append({"name": name, "stand": erw.get("stand"), "nachweis": erw.get("nachweis"), "erwartet": erw["arten"], "arten": arten,
                   "rot": len(g["rot"]), "beispiel": g["rot"][0]["text"] if g["rot"] else "", "ergebnis": "rot wie erwartet" if not fehlt else "BLIND"})
        if fehlt:
            rot.append({"art": "Gegenprobe", "bild": "-", "text": f"Gegenprobe {name} nicht rot fuer {', '.join(fehlt)} (Probe blind)", "pruefbild": None})
    out = {"format": 1, "renderer": d.get("renderer"), "stufe": d.get("stufe"), "bilder": len(d["aufnahmen"]), "fertig": d.get("fertig", True),
           "figuren": figuren_summen(figuren) if figuren else {}, "gegenproben": gp,
           "grenzen": {"hautton": HAUT_TON, "anschlag": HAUT_ANSCHLAG, "farbe_anteil": FARBE_ANTEIL, "farbe_zugabe": FARBE_ZUGABE,
                       "durchstich_px": DURCHSTICH_PX, "loch_anteil": LOCH_ANTEIL, "loch_stoff": LOCH_STOFF, "loch_min": LOCH_MIN, "loch_teil": LOCH_TEIL, "tiefe_mm": [TIEFE_VON, TIEFE_BIS], "hohl_anteil": HOHL_ANTEIL, "hohl_tiefe_mm": HOHL_TIEFE, "referenz_klassen": REF_KLASSEN, "referenz_farbe": REF_FARBE},
           "rot": rot, "werte": werte, "ergebnis": "gruen" if not rot else "rot"}
    with open(bericht, "w", encoding="utf-8") as fh:
        json.dump(out, fh, ensure_ascii=False, indent=1)
    arten = {}
    for r in rot:
        arten[r["art"]] = arten.get(r["art"], 0) + 1
    print(f"FIGURPROBE {len(d['aufnahmen'])} Bilder, rot {len(rot)} {arten}")
    return 0 if not rot else 1


def referenz(ordner, refordner, name, stand, nachweis, bild, fenster, nur_art):
    d = json.load(open(os.path.join(ordner, "aufnahmen.json"), encoding="utf-8"))
    a = next(x for x in d["aufnahmen"] if x["name"] == bild)
    os.makedirs(refordner, exist_ok=True)
    for s in ("", "_maske"):
        Image.open(os.path.join(ordner, bild + s + ".png")).save(os.path.join(refordner, bild + s + ".png"), optimize=True)
    p = os.path.join(refordner, "referenz.json")
    ref = json.load(open(p, encoding="utf-8")) if os.path.exists(p) else {"zweck": "Referenzbilder abgenommener Staende (P12-931 Baustein 6)", "referenzen": []}
    ref["referenzen"] = [r for r in ref["referenzen"] if r["name"] != name]
    ref["referenzen"].append({"name": name, "bild": bild, "aufnahme": {k: a[k] for k in ("aufnahme", "tun", "zeit", "rahmen", "groesse", "blick", "aussehen") if k in a},
                              "fenster": fenster, "nur_art": nur_art, "stand": stand, "nachweis": nachweis, "klassen": a["klassen"]})
    with open(p, "w", encoding="utf-8") as fh:
        json.dump(ref, fh, ensure_ascii=False, indent=1)
    print("REFERENZ", name, bild)


KLEIDUNGEN = ("bluse_rock", "hosenanzug", "alltag", "anzug", "hemd", "jacke", "peasant", "ranger", "kleid")
KNOCHEN_ZU_GRUPPE = {"foot": "fuss", "hand": "hand", "lowerarm": "unterarm", "upperarm": "oberarm", "calf": "wade", "thigh": "oberschenkel"}


def teil_knochen(teil, zeile):
    """Knochen fuer die Nahaufnahme einer roten Zeile (Teil der Kleidung oder genannter Knochen)."""
    import re
    m = re.search(r"\b((?:foot|hand|lowerarm|upperarm|calf|thigh)_[lr])\b", zeile)
    if m:
        return m.group(1)
    t = (teil or "").lower()
    for wort, kn in (("feet", "foot_l"), ("schuh", "foot_l"), ("legs", "calf_l"), ("hose", "calf_l"), ("jeans", "calf_l"), ("rock", "pelvis"),
                     ("radler", "thigh_l"), ("arms", "lowerarm_r"), ("aermel", "lowerarm_r"), ("pullover", "spine_01"), ("hemd", "spine_01"),
                     ("top", "spine_02"), ("reissverschluss", "spine_02"), ("oberteil", "spine_02"), ("bluse", "spine_02")):
        if wort in t:
            return kn
    if "haaransatz" in zeile.lower():
        return "Head"
    if "knoechel" in zeile.lower():
        return "foot_l"
    if "radler" in zeile.lower():
        return "thigh_l"
    if "arm" in zeile.lower():
        return "lowerarm_r"
    if "oberteil" in zeile.lower():
        return "spine_02"
    return None


def stellen(pruefung, plan):
    import re
    d = json.load(open(pruefung, encoding="utf-8"))
    auf = []
    for nr, zeile in enumerate(d.get("rot", []), 1):
        k = re.search(r"\b(mann|frau)\b", zeile)
        koerper = k.group(1) if k else "mann"
        kl = next((x for x in KLEIDUNGEN if re.search(r"\b" + x + r"\b", zeile)), None)
        frisur = "lang" if koerper == "frau" else "kurz"
        fr = re.search(r"Haaransatz (?:mann|frau) (\w+)", zeile)
        if fr:
            frisur, kl = fr.group(1), "ranger"
        an = re.search(r"\b([A-Z][A-Za-z]+(?:_[A-Za-z]+)*) (\d+\.\d+) s\b", zeile)
        tun = f"anim:{an.group(1)}@{an.group(2)}" if an else "stehen"
        bl = re.search(r"blick (\d+)", zeile)
        blick = int(bl.group(1)) if bl else 0
        teil = re.search(r"\b((?:Male|Female)_[A-Za-z_]+)\b", zeile)
        teil = teil.group(1) if teil else None
        a = {"koerper": koerper, "kleidung": kl or "alltag", "haut": "mittel", "frisur": frisur, "haarfarbe": "braun", "bart": "keiner", "oberteil": "cyan"}
        blicke = sorted({(blick + w) % 360 for w in (0, 90, 180, 270)})
        auf.append({"name": f"stelle_{nr:03d}_ganz", "zweck": "stelle", "aussehen": a, "tun": tun, "blicke": blicke, "rahmen": "ganz", "stelle": zeile + (" |teil " + teil if teil else "")})
        kn = teil_knochen(teil, zeile)
        if kn:
            auf.append({"name": f"stelle_{nr:03d}_nah", "zweck": "stelle", "aussehen": a, "tun": tun, "blicke": blicke, "rahmen": "nah:" + kn, "groesse": 0.8, "stelle": zeile + (" |teil " + teil if teil else "")})
    with open(plan, "w", encoding="utf-8") as fh:
        json.dump({"aufnahmen": auf}, fh, ensure_ascii=False, indent=1)
    print(f"STELLEN {len(d.get('rot', []))} rote Zeilen, {len(auf)} Aufnahmen")
    return 0 if auf else 1


def stelle_klassen(klassen, text, teil, gr_knochen):
    """Welche Klassen der Maske gehoeren zur roten Zeile (rot markiert) und wie das unter dem Bild heisst."""
    def wo(bed):
        return [i for i, k in enumerate(klassen) if bed(k)]
    if "Haaransatz" in text:
        return wo(lambda k: k["art"] == "haar" or (k["netz"].startswith("Haut_") and k["gruppe"] == "kopf")), "Haar und Kopf rot"
    if "Radlerhose" in text:
        return wo(lambda k: "radler" in k["material"].lower()), "Radlerhose rot"
    if "Oberteil" in text:
        return wo(lambda k: k["art"] == "kleidung" and any(w in k["netz"] for w in ("Oberteil", "Pullover", "Bluse", "Top", "Hemd"))), "Oberteil rot"
    if "Knoechel" in text:
        return wo(lambda k: k["netz"].startswith("Haut_") and k["gruppe"] in ("fuss", "wade")), "Haut an Fuss und Wade rot"
    if "Arm" in text and "Durchstich" in text:
        return wo(lambda k: k["netz"].startswith("Haut_") and k["gruppe"] in ("unterarm", "oberarm")), "Haut an Ober- und Unterarm rot"
    if teil:
        return wo(lambda k: k["netz"] == teil), teil + " rot"
    if gr_knochen:
        return wo(lambda k: k["netz"].startswith("Haut_") and k["gruppe"] == gr_knochen), "Haut " + gr_knochen + " rot"
    return [], "kein Teil benannt"


def pruefbild_stelle(ordner, gruppe, nr):
    """Baustein 4: eine rote Zeile der Figurpruefung: oben Fotos im Spiel (alle Blicke), unten Messung (Teil rot)."""
    zeile = gruppe[0]["stelle"]
    teil = zeile.split(" |teil ")[1] if " |teil " in zeile else None
    text = zeile.split(" |teil ")[0]
    gr_knochen = next((g for kn, g in KNOCHEN_ZU_GRUPPE.items() if kn + "_" in text), None)
    oben, unten = [], []
    for a in gruppe:
        foto, kl = lade(ordner, a)
        maske = np.asarray(Image.open(os.path.join(ordner, a["name"] + "_maske.png")).convert("RGB")).copy()
        idx, was = stelle_klassen(a["klassen"], text, teil, gr_knochen)
        mess = (maske // 3 + 40).astype(np.uint8)
        hl = np.isin(kl, idx)
        mess[hl] = [255, 0, 0]
        oben.append(foto)
        unten.append(mess)
    h = 300
    def zeile_bild(teile):
        b = [Image.fromarray(t).resize((int(t.shape[1] * h / t.shape[0]), h), Image.LANCZOS) for t in teile]
        z = Image.new("RGB", (sum(x.width for x in b) + 6 * len(b), h), (255, 255, 255))
        x = 0
        for t in b:
            z.paste(t, (x, 0))
            x += t.width + 6
        return z
    o, u = zeile_bild(oben), zeile_bild(unten)
    ziel = Image.new("RGB", (max(o.width, u.width, 900), 2 * h + 80), (255, 255, 255))
    ziel.paste(o, (0, 74))
    ziel.paste(u, (0, 80 + h))
    d = ImageDraw.Draw(ziel)
    s = ImageFont.truetype(SCHRIFT, 15)
    a = gruppe[0]
    schreib(d, (6, 4), f"ROT Figurpruefung: {a['koerper']} {a['kleidung']}, {a['tun'].replace('anim:', '')}, Blicke {', '.join(str(x['blick']) for x in gruppe)} Grad, {a['rahmen']}", fill=(0, 0, 0), font=s)
    schreib(d, (6, 24), text[:140], fill=(180, 0, 0), font=s)
    schreib(d, (6, 44), text[140:280] or ("oben Foto im Spiel, unten Messung: " + was), fill=(180, 0, 0) if text[140:] else (80, 80, 80), font=s)
    os.makedirs(os.path.join(ordner, "pruefbilder"), exist_ok=True)
    datei = os.path.join("pruefbilder", f"{nr:03d}_Figurpruefung_{a['aufnahme']}.png")
    ziel.save(os.path.join(ordner, datei))
    return datei, text


def selbsttest():
    """Messregeln an gemachten Bildern: ein gutes Bild bleibt gruen, jeder eingebaute Fehler wird rot."""
    import tempfile
    klassen = [
        {"farbe": [191, 0, 0], "art": "haut", "netz": "Haut_alltag", "flaeche": 0, "material": "x_MI_Superhero", "gruppe": "kopf", "soll": None},
        {"farbe": [0, 191, 0], "art": "haut", "netz": "Haut_alltag", "flaeche": 0, "material": "x_MI_Superhero", "gruppe": "hand", "soll": None},
        {"farbe": [128, 191, 0], "art": "haut", "netz": "Haut_alltag", "flaeche": 0, "material": "x_MI_Superhero", "gruppe": "rumpf", "soll": None},
        {"farbe": [0, 64, 0], "art": "kleidung", "netz": "Male_Alltag_Pullover", "flaeche": 0, "material": "x_M_Pullover_0", "gruppe": "", "soll": [0.5, 0.25, 0.25]},
        {"farbe": [255, 64, 0], "art": "kleidung", "netz": "Female_Bluse_Rock_Radler", "flaeche": 0, "material": "x_KW_radler__Radler", "gruppe": "", "soll": None},
        {"farbe": [64, 191, 0], "art": "haut", "netz": "Haut_alltag", "flaeche": 0, "material": "x_MI_Superhero", "gruppe": "oberarm", "soll": None},
    ]
    haut = "#D9A47E"
    ht = (hexf(haut) * 255).astype(np.uint8)

    def bild(fehler):
        foto = np.full((200, 200, 3), 200, np.uint8)
        maske = np.zeros((200, 200, 3), np.uint8)
        def setz(y1, y2, x1, x2, k, farbe):
            maske[y1:y2, x1:x2] = klassen[k]["farbe"]
            foto[y1:y2, x1:x2] = farbe
        setz(10, 50, 80, 120, 0, ht)          # Kopf
        setz(50, 150, 50, 150, 3, [120, 60, 60])   # Pullover (Soll 128/64/64, 0,85-Grenze)
        setz(100, 120, 30, 50, 1, ht)         # Hand
        if fehler == "hautton":
            foto[100:120, 30:50] = [240, 220, 190]
        if fehler == "anschlag":
            foto[10:50, 80:120] = [round(int(c) * 255 / int(max(ht))) for c in ht]   # gleicher Farbton, Rot am Anschlag
        if fehler == "durchstich":
            setz(80, 90, 90, 100, 2, ht)
        if fehler == "loch":
            maske[90:96, 120:126] = 0
        if fehler == "unter":
            setz(130, 136, 70, 76, 4, [30, 30, 30])
        if fehler == "farbe":
            foto[50:150, 50:150] = [60, 60, 200]
        if fehler == "tiefe":
            setz(60, 70, 60, 70, 5, ht)       # Oberarm-Haut 3 mm vor dem Stoff (Tiefenbilder in lauf)
        return foto, maske

    def tiefe_bild(mm):
        v = np.where(np.isnan(mm), 0, np.round(mm * 2)).astype(int)
        st = np.stack([v // 1024, (v // 32) % 32, v % 32], -1)
        return TIEFE_STUFEN[st].astype(np.uint8)

    def lauf(fehler, zweck, kleidung="alltag", sichtbar=("hand", "unterarm")):
        with tempfile.TemporaryDirectory() as t:
            foto, maske = bild(fehler)
            Image.fromarray(foto).save(os.path.join(t, "b.png"))
            Image.fromarray(maske).save(os.path.join(t, "b_maske.png"))
            if fehler == "tiefe":
                fig = maske.sum(-1) > 0
                vor = np.zeros(fig.shape, bool)
                vor[60:70, 60:70] = True
                Image.fromarray(tiefe_bild(np.where(fig, 500.0, np.nan))).save(os.path.join(t, "b_tiefe.png"))
                Image.fromarray(tiefe_bild(np.where(fig, np.where(vor, 503.0, 500.0), np.nan))).save(os.path.join(t, "b_tiefe_stoff.png"))
            a = {"name": "b", "aufnahme": "b", "zweck": zweck, "blick": 0, "tun": "stehen", "zeit": 1.0, "rahmen": "ganz", "koerper": "mann",
                 "kleidung": kleidung, "haut": haut, "haar": "#6B4226", "sichtbar_soll": list(sichtbar), "klassen": klassen}
            json.dump({"aufnahmen": [a]}, open(os.path.join(t, "aufnahmen.json"), "w"))
            alt = sys.stdout
            sys.stdout = open(os.devnull, "w")
            try:
                messen(t, os.path.join(t, "b.json"))
            finally:
                sys.stdout = alt
            return [r["art"] for r in json.load(open(os.path.join(t, "b.json")))["rot"]]

    faelle = [("", "hautbild", []), ("", "loch", []), ("", "farbe", []), ("hautton", "hautbild", ["Hautton"]), ("anschlag", "hautbild", ["Hautton Anschlag"]),
              ("durchstich", "loch", ["Durchstich"]), ("loch", "loch", ["Loch"]), ("unter", "loch", ["Unterkleidung"]), ("farbe", "farbe", ["Farbe"]),
              # P12-940 Punkt 2: Oberarm 3 mm vor dem Stoff: am aermellosen Kleid erlaubt (gruen), unter dem Alltag verdeckt (rot)
              ("tiefe", "loch", [], "kleid", ("hand", "unterarm", "oberarm", "rumpf")), ("tiefe", "loch", ["Durchstich"])]
    # P12-945: Liste gewollter Oeffnungen: das Loch im Pullover (36 Bildpunkte) als Eintrag bis 40 erlaubt (gruen, Gegenprobe
    # vergroessert rot), als Eintrag bis 20 zu gross (rot); anderes Outfit im Eintrag passt nicht (rot)
    # P12-945: der Strumpf (Klasse "kleidung" im Haut-Netz) zaehlt nie als Haut
    if haut_idx({"klassen": [{"art": "kleidung", "netz": "Haut_hosenanzug", "material": "frau_KW_strumpf__Strumpf", "gruppe": "fuss"}]}):
        print("SELBSTTEST FEHLER strumpf als haut")
        return 1
    print("SELBSTTEST strumpf nicht haut OK")
    global OEFFNUNGEN
    alt_liste = OEFFNUNGEN
    eintrag = {"name": "probe", "koerper": "mann", "kleidung": "alltag", "netz": ["Male_Alltag_Pullover"], "teil": [""], "hoehe": [0.0, 1.0],
               "max_bildpunkte": 40, "beleg_quelle": "-", "beleg_unser": "-"}
    for liste, soll in (([eintrag], []), ([dict(eintrag, max_bildpunkte=20)], ["Loch"]), ([dict(eintrag, kleidung="jacke")], ["Loch"])):
        OEFFNUNGEN = liste
        try:
            faelle_liste = lauf("loch", "loch")
        finally:
            OEFFNUNGEN = alt_liste
        ok = sorted(set(faelle_liste)) == sorted(soll)
        print(f"SELBSTTEST oeffnung max {liste[0]['max_bildpunkte']} {liste[0]['kleidung']}: rot {faelle_liste} {'OK' if ok else 'FALSCH, soll ' + str(soll)}")
        if not ok:
            print("SELBSTTEST FEHLER oeffnung")
            return 1
    schlecht = 0
    for fehler, zweck, soll, *wie in faelle:
        ist = lauf(fehler, zweck, *wie)
        ok = sorted(set(ist)) == sorted(soll) if soll else not ist
        schlecht += 0 if ok else 1
        print(f"SELBSTTEST {fehler or 'gut'} {zweck} {wie[0] if wie else 'alltag'}: rot {ist} {'OK' if ok else 'FALSCH, soll ' + str(soll)}")
    print("SELBSTTEST OK" if not schlecht else f"SELBSTTEST FEHLER {schlecht}")
    return 0 if not schlecht else 1


def kurz(bericht, ziel):
    """Kurzer Bericht fuer das Repo (figuren/figurprobe.json): ohne Einzelwerte, Pruefbilder nur als Name."""
    b = json.load(open(bericht, encoding="utf-8"))
    arten = {}
    for r in b["rot"]:
        arten[r["art"]] = arten.get(r["art"], 0) + 1
    out = {k: b[k] for k in ("format", "renderer", "stufe", "bilder", "fertig", "figuren", "gegenproben", "grenzen", "ergebnis")}
    out["rot_je_art"] = arten
    out["rot"] = [{"art": r["art"], "bild": r["bild"], "text": r["text"], "pruefbild": os.path.basename(r["pruefbild"]) if r.get("pruefbild") else None} for r in b["rot"]]
    out["referenzen"] = [w for w in b["werte"] if w.get("art") == "referenz"]
    with open(ziel, "w", encoding="utf-8") as fh:
        json.dump(out, fh, ensure_ascii=False, indent=1)
        fh.write("\n")
    print(f"KURZ {ziel}: {b['bilder']} Bilder, ergebnis {b['ergebnis']}, rot {arten}")
    return 0


def main(argv):
    if argv[:1] == ["selbsttest"]:
        return selbsttest()
    if len(argv) >= 3 and argv[0] == "stellen":
        return stellen(argv[1], argv[2])
    if len(argv) >= 3 and argv[0] == "kurz":
        return kurz(argv[1], argv[2])
    if len(argv) >= 3 and argv[0] == "messen":
        ref = argv[argv.index("--referenz") + 1] if "--referenz" in argv else None
        fig = argv[argv.index("--figuren") + 1] if "--figuren" in argv else None
        gp = [tuple(argv[i + 1].split("=", 1)) for i, x in enumerate(argv) if x == "--gegenprobe"]
        try:
            return messen(argv[1], argv[2], ref, fig, gp)
        except (ValueError, OSError, KeyError) as e:
            print("FIGURPROBE FEHLER", e)
            return 2
    if len(argv) >= 4 and argv[0] == "referenz":
        def w(s, vor=None):
            return argv[argv.index(s) + 1] if s in argv else vor
        referenz(argv[1], argv[2], argv[3], w("--stand"), w("--nachweis"), w("--bild"), [int(x) for x in w("--fenster").split(",")],
                 w("--nur-art", "").split(",") if w("--nur-art") else None)
        return 0
    print(__doc__ or "figurprobe.py messen|referenz ...")
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
