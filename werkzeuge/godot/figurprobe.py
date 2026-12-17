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
#   figurprobe.py tiefste <godot.log der Figurpruefung --teil selbst> <plan.json>   Plan der tiefsten Netz-Stellen (P12-954/956)
#   figurprobe.py tiefste-blaetter <ordner> <ziel>   je Stelle ein Blatt (nah/mittel, 4 Blicke, Tiefe Pruefung und im Spiel)
#   figurprobe.py stellen <pruefung.json> <plan.json>
#       Baustein 4: macht aus den roten Zeilen der Figurpruefung (FigurPruefung, figuren/pruefung.json) einen Plan der Pruefszene
#       (Koerper, Outfit, Frisur, Bewegung und Zeit, Blick und Teil aus der Zeile); "messen" legt dann je rote Zeile ein Pruefbild
#       ab: oben die Fotos im Spiel aus allen Blicken, unten die Messung (Maske, betroffenes Teil rot), beschriftet mit der Zeile.
#   figurprobe.py referenz <ordner> <referenzordner> <name> --bild <bild> --stand <sha> --nachweis <text> --fenster y1,y2,x1,x2
#       [--nur-art haar,kleidung]  legt aus einem Lauf ein Referenzbild eines abgenommenen Stands ab (Baustein 6).
#   figurprobe.py kurz <bericht.json> <ziel.json>   kurzer Bericht fuers Repo (figuren/figurprobe.json).
#   figurprobe.py schritt <bericht.json> <bericht der gegenprobe> <ziel.json> [--figuren <ordner>]   Schritt-Probe (P12-956)
#       zusammenfassen (figuren/figurprobe_schritt.json); jedes Bild der Gegenprobe (Chats Funde T1-T4) muss rot sein.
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
#  schritt   (P12-956): Schritt-Lappen/Zacken, Stoff im Schritt mehr als 3,5-fach gegen die modellierte Form gedehnt, ein Stueck ab
#            1 000 Bildpunkten (Plan "schritt": jedes Outfit mit Hose, jede Bewegung zu 4 Zeiten, Becken nah, vorn und beide Seiten).
#  bein      (P12-957 N2/N3): Bein durch Hose, ein Stueck Bein-Haut (Oberschenkel, Wade) oder Strumpf-Zone des Haut-Netzes, ringsum
#            (90 %) von der langen Hose umgeben (Hose, Jeans, Legs oder Innenseite), ab 4 Bildpunkten. Nur Outfits mit langer Hose.
#  bund      (P12-957 N1): fremder Stoff am Bund, Rueckseite eines Stoffs am Rumpf (Innenseite, Teil rumpf) ringsum nur von der Hose
#            umgeben (man sieht durch einen Spalt am Bund in die Hose auf den Pullover); zaehlt zusaetzlich zu "Innenseite im Stoff".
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
HOSE = ("_Hose", "_Jeans", "_Legs")   # lange Hose (P12-957): Netz endet so
BEIN_PX, BEIN_HOSE = 4, 0.9
BUND_ZUBEHOER = ("Belt", "Kneepad", "KneePad", "Feet", "Acc_", "Bracer", "Pauldron", "Schuhe", "Krawatte")
BUND_FARBE, BUND_ABSTAND = 1.0, 60   # fremder Stoff am Bund: Farbe im Foto naeher an einem Oberteil als an der Hose; Oberteil mindestens 60 (Summe RGB) anders als die Hose
BUND_SCHLIESS, BUND_PX, BUND_HINTERGRUND, BUND_RUMPF = 12, 100, 0.1, 0.5   # P12-974 a: Hose um 12 Bp. geschlossen; Oberteil darin ab 100 Bp. (kleiner: Kerben am Saum, Stichprobe 17.12. 35-58 Bp. alle unsichtbar) = Oberteil sticht durch den Bund (Rand hoechstens 10 % Hintergrund)
DURCHBLICK_PX, DURCHBLICK_RAND = 30, 0.85   # P12-974 a: Haut (Kopf, Hals, Rumpf) ab 30 Bp., Rand zu 85 % Stoff/Innenseite/Haar (mind. halb Stoff) = Blick ins hohle Oberteil
DURCHBLICK_HOSE = 0.1   # ... und mindestens 10 % des Rands Hose (Blick durch den Spalt zwischen Hose und Oberteil)
KAMERA_INNEN = 0.5   # Blaetter tiefste Stellen: Kachel mit mehr Innenseite als Figur-Anteil = Kamera in der Figur (P12-957 N4)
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
           ("Saeum", "Säum"), ("dicke", "dicke"), ("Ruecken", "Rücken"), ("Schluessel", "Schlüssel"), ("muess", "müss"), ("Muetze", "Mütze"),
           ("laeuft", "läuft"), ("Rueckseite", "Rückseite"), ("groesstes", "größtes"), ("Stuecke", "Stücke"), ("Stueck", "Stück")]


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
    # A 1.65.0 (P12-948 Koerperteil je Bildpunkt aus dem Knochen): nur die Innenseite des Arms ist ein Aermel (die Innenseite des
    # Pullover-Saums an der Huefte neben der Hand war "Aermel hohl"); Laeufe ohne Teil je Innenseite (vor A 1.65.0) zaehlen alles
    if any(a["klassen"][i].get("teil") for i in innen):
        innen = [i for i in innen if a["klassen"][i].get("teil") in ("arm_l", "arm_r")]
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


# A 1.65.0 (Weisung P12-949 W1-W3): fremde Einzelbildpunkte. Je Bildpunkt sagt die Maske, welcher Stoff (Netz), welche Innenseite
# oder welche Haut (Arm, Bein, Rumpf) dort liegt. Ein Stueck aus hoechstens FREMD_PX Bildpunkten (8er-Nachbarschaft) eines Stoffs,
# das ringsum von anderem umgeben ist, ist fremd: ein dunkler Punkt im Pullover (Innenseite oder Hose sticht durch), ein
# Aermel-Punkt in der Faust, ein Splitter neben dem Buendchen. Am Umriss zaehlt ein Stoff-Stueck nur, wenn es vom eigenen Stoff
# abgeloest ist (kein Bildpunkt desselben Stoffs in FREMD_ABSTAND). Rot, wenn das Stueck im Foto sichtbar anders ist als der Stoff
# ringsum (ein Kanal um mindestens FREMD_FARBE von 255): das Foto zeichnet Rueckseiten nicht, die Maske schon, und Grenzen zweier
# Koerperteile desselben Stoffs sind gleich gefaerbt. Kopf, Haar, Augen und Brauen bleiben aussen vor (feine Teile des Gesichts).
# Rock-Schnittkante (Zusatz Teil 7 zu P12-949, Nico 16.12.: das Bein darf nie aus dem Rock "durchglitschen"): die Maske gibt Bein-Haut
# naeher als 1 cm an der Schnittkante (Rand der Bein-Haut ueber dem Rocksaum) die Gruppe "schnittkante". Sieht die Kamera davon
# ROCK_PX Bildpunkte oder mehr, kommt das Bein am Rock vorbei oder durch ihn: rot. Gegenprobe: dieselben Bilder ohne Rock muessen rot sein.
ROCK_PX = 2


# P12-953 b (Nico 16.12. 13:01 MEZ zu den Rock-Bildern: "Bild 3 glitchen die Haende in den Rock auf die Beine. Bild 4 ist schlimm was
# das glitchen des Stoffes durch die Beine angeht"): zwei Fehlerarten aus einer zweiten Maske und Tiefe OHNE Kleidung (welche Haut liegt
# hinter dem Stoff). "Stoff durch Bein": Stoff vor Bein-Haut, und dasselbe Bein ist in derselben Bildspalte ober- UND unterhalb des
# Stoffs (bis ROCK_BAND Bp.) direkt zu sehen (der Stoff laeuft quer durch das Bein). "Hand durch Stoff": Hand hinter dem Stoff, die
# dort am Bein anliegt (Bein-Haut bis 5 Bp. daneben, Tiefe bis HAND_BEIN_MM gleich): die Hand liegt im Rock statt darauf.
ROCK_BAND, HAND_BEIN_MM = 40, 20.0
ROCK_NICO_ROT = [("rock_frau_bluse_rock_Sitting_Idle_Loop_mitte_b000", "Hand durch Stoff"),
                 ("rock_frau_kleid_GroundSit_Exit_mitte_b000", "Stoff durch Bein")]


def lade_maske(ordner, a, endung):
    m = np.asarray(Image.open(os.path.join(ordner, a["name"] + endung)).convert("RGB")).astype(int)
    return lade_ref_klassen(m, a["klassen"])


def miss_rock(a, foto, kl, funde, werte, ordner=None, kl_haut=None, t=None, th=None):
    K = a["klassen"]
    ids = [i for i, k in enumerate(K) if k["art"] == "haut" and k.get("gruppe") == "schnittkante"]
    m = np.isin(kl, ids)
    n = int(m.sum())
    w = {"bild": a["name"], "art": "schnittkante", "bildpunkte": n, "klassen": len(ids)}
    if n >= ROCK_PX:
        ys, xs = np.nonzero(m)
        funde.append(stelle(a["name"], a, "Schnittkante sichtbar", f"Bein-Haut an der Schnittkante sichtbar ({n} Bildpunkte, Grenze {ROCK_PX}), um y {int(np.median(ys))} x {int(np.median(xs))}", m, n))
    if kl_haut is None and ordner and os.path.exists(os.path.join(ordner, a["name"] + "_maske_haut.png")):
        kl_haut = lade_maske(ordner, a, "_maske_haut.png")
        t, th = tiefe(os.path.join(ordner, a["name"] + "_tiefe.png")), tiefe(os.path.join(ordner, a["name"] + "_tiefe_haut.png"))
    if kl_haut is not None:
        # nur der Rock selbst (Netz endet auf _Rock, wie FigurRock.IstRock) und Innenseite bis 3 Bp. neben ihm; Radler und Schuhe
        # liegen absichtlich eng am Bein (Gegenprobe ohne Rock: sonst 157 Fehlalarme an der Radlerhose, 62 an Innenseiten der Schuhe)
        rockm = np.isin(kl, [i for i, k in enumerate(K) if k["art"] == "kleidung" and k["netz"].endswith("_Rock")])
        nah = rockm.copy()
        for _ in range(3):
            nah[1:] |= nah[:-1].copy(); nah[:-1] |= nah[1:].copy(); nah[:, 1:] |= nah[:, :-1].copy(); nah[:, :-1] |= nah[:, 1:].copy()
        stoff = rockm | (nah & np.isin(kl, [i for i, k in enumerate(K) if k["art"] == "innen"]))
        beingr = ("oberschenkel", "wade", "schnittkante")
        bein = np.isin(kl_haut, [i for i, k in enumerate(K) if k["art"] == "haut" and k.get("gruppe") in beingr])
        sdb = np.zeros(kl.shape, bool)
        for teil in ("bein_l", "bein_r"):
            tid = [i for i, k in enumerate(K) if k["art"] == "haut" and k.get("teil") == teil and k.get("gruppe") in beingr]
            hinten, sicht = np.isin(kl_haut, tid) & stoff, np.isin(kl, tid)
            # sichtbares Bein zaehlt erst ab 3 Bildpunkten am Stueck in der Spalte (ein Randpunkt am Umriss ist kein Bein)
            lauf = sicht.copy()
            lauf[2:] &= sicht[1:-1] & sicht[:-2]
            lauf[:2] = False
            c = np.vstack([np.zeros((1, kl.shape[1]), int), np.cumsum(lauf, 0)])
            y = np.arange(kl.shape[0])
            # oberhalb: ein Lauf endet in [y-BAND, y-1]; unterhalb: ein Lauf endet in [y+3, y+BAND+2] (beginnt also unter y)
            oben = (c[y] - c[np.maximum(0, y - ROCK_BAND)]) > 0
            unten = (c[np.minimum(kl.shape[0], y + ROCK_BAND + 3)] - c[np.minimum(kl.shape[0], y + 3)]) > 0
            sdb |= hinten & oben & unten
        hand = np.isin(kl_haut, [i for i, k in enumerate(K) if k["art"] == "haut" and k.get("gruppe") == "hand"])
        hds = np.zeros(kl.shape, bool)
        for y, x in np.argwhere(stoff & hand):
            y1, y2, x1, x2 = max(0, y - 5), y + 6, max(0, x - 5), x + 6
            nb = bein[y1:y2, x1:x2]
            if nb.any() and np.nanmin(np.abs(th[y1:y2, x1:x2][nb] - th[y, x])) <= HAND_BEIN_MM:
                hds[y, x] = True
        w.update({"stoff_durch_bein": int(sdb.sum()), "hand_durch_stoff": int(hds.sum())})
        for art, mm, text in (("Stoff durch Bein", sdb, "Stoff laeuft quer durch das Bein (Bein ober- und unterhalb sichtbar)"),
                              ("Hand durch Stoff", hds, "Hand liegt im Rock am Bein statt darauf")):
            if mm.sum() >= ROCK_PX:
                ys, xs = np.nonzero(mm)
                funde.append(stelle(a["name"], a, art, f"{text}: {int(mm.sum())} Bildpunkte (Grenze {ROCK_PX}), um y {int(np.median(ys))} x {int(np.median(xs))}", mm, int(mm.sum())))
    werte.append(w)


# A 1.65.0 (Weisung P12-956, Fehlerart Schritt-Lappen/Zacken T1-T4): Dehnungsbild der Schritt-Probe (Haupt.Figurprobe.cs DehnungAn):
# je Bildpunkt der Kleidung die Dehnung der Ecke gegen die modellierte Form (laengste Kante, x 10 in Rot/Gruen) und in Blau, ob die
# Ecke im Schritt liegt (Ruhehaltung: zwischen den Hueftgelenken, 3 cm darueber bis 25 cm darunter). Rot: im Schritt ein
# zusammenhaengendes Stueck von mindestens SCHRITT_PX Bildpunkten, dessen Stoff mehr als SCHRITT_DEHNUNG-fach gedehnt ist (Lappen =
# gespannte Flaeche zwischen den Beinen, Zacken = lang gezogene Kante). Geeicht an Chats Funden P12-956: T1 Mann Alltag Sprint/Joggen,
# T2 Frau Alltag Sprung-Landung, T3 Mann Anzug Joggen, T4 Mann Jacke Sprung-Start rot (3,5-fach: 1 800 bis 17 000 Bildpunkte);
# T6 Mann Hemd Ducken (nichts Auffaelliges) gruen (hoechstens 3,4-fach). Groesse: kleinster gesehener Fund (Mann Alltag Stehen, 1 250
# Bildpunkte, Stoff sichtbar verschmiert) rot; duenne Nadeln von 100 bis 700 Bildpunkten waren im Foto nicht zu sehen (Stichprobe 6
# Bilder: Hosenanzug und Peasant Stehen, Jacke Gehen, Peasant Sitzen, Mann Alltag Gehen von der Seite).
SCHRITT_DEHNUNG, SCHRITT_PX = 3.5, 1000


def dehnung(datei):
    """(Dehnung je Bildpunkt, Maske "im Schritt") aus dem Dehnungsbild; Hintergrund und Haut 0."""
    b = np.asarray(Image.open(datei).convert("RGB")).astype(int)
    st = np.abs(b[..., :2, None] - TIEFE_STUFEN).argmin(-1)
    return (st[..., 0] * 32 + st[..., 1]) / 10.0, b[..., 2] > 30


def miss_schritt(a, kl, funde, werte, ordner):
    v, im_schritt = dehnung(os.path.join(ordner, a["name"] + "_dehnung.png"))
    stoff = np.isin(kl, [i for i, k in enumerate(a["klassen"]) if k["art"] == "kleidung"])
    gedehnt = stoff & im_schritt & (v > SCHRITT_DEHNUNG)
    lab, k = komponenten(gedehnt)
    groesse = np.bincount(lab.ravel(), minlength=k + 1)
    groesse[0] = 0
    m = lab == int(groesse.argmax()) if k else gedehnt
    n = int(m.sum())
    werte.append({"bild": a["name"], "art": "schritt", "bildpunkte": n, "gedehnt": int(gedehnt.sum()), "schritt_bildpunkte": int((stoff & im_schritt).sum()),
                  "dehnung_max": float(v[stoff & im_schritt].max()) if (stoff & im_schritt).any() else 0.0})
    if n >= SCHRITT_PX:
        ys, xs = np.nonzero(m)
        funde.append(stelle(a["name"], a, "Schritt-Lappen", f"Stoff im Schritt mehr als {SCHRITT_DEHNUNG:g}-fach gedehnt (Lappen/Zacken zwischen den Beinen): {n} Bildpunkte am Stueck (Grenze {SCHRITT_PX}, gedehnt insgesamt {int(gedehnt.sum())}), hoechstens {float(v[m].max()):.1f}-fach, um y {int(np.median(ys))} x {int(np.median(xs))}", m, n))


FREMD_PX, FREMD_ABSTAND, FREMD_FARBE = 3, 2, 40


def material(k):
    if k["art"] == "innen":
        return "innen"
    if k["art"] == "kleidung":
        return "stoff:" + k["netz"]
    if k["art"] == "haut" and k["netz"].startswith("Haut") and k.get("gruppe") not in ("kopf", "hals"):
        return "haut"
    if k["art"] == "haut" and k["netz"].startswith("Haut"):
        return "hals"   # Haut an Kopf und Hals: kein fremdes Stueck darin gesucht, zaehlt aber als Haut fuer die Grenzlinie
    return "kopf"


def stoffig(m):
    return m == "innen" or m.startswith("stoff:")


def miss_fremd(a, foto, kl, funde, werte):
    mk = np.array([material(k) for k in a["klassen"]] + ["grund"])
    M = mk[np.where(kl < 0, len(a["klassen"]), kl)]
    h, w = M.shape
    P = np.pad(M, 1, constant_values="grund")
    gleich = sum((P[1 + dy:1 + dy + h, 1 + dx:1 + dx + w] == M).astype(int) for dy in (-1, 0, 1) for dx in (-1, 0, 1))
    gesehen = np.zeros(M.shape, bool)
    alle = {"mitten": np.zeros(M.shape, bool), "umriss": np.zeros(M.shape, bool), "grenze": np.zeros(M.shape, bool)}
    liste = {"mitten": [], "umriss": [], "grenze": []}
    zahl = {"mitten": 0, "umriss": 0, "grenze": 0}
    for y0, x0 in np.argwhere((gleich <= FREMD_PX) & (M != "grund") & (M != "kopf") & (M != "hals")):
        if gesehen[y0, x0]:
            continue
        m = M[y0, x0]
        st, teil = [(y0, x0)], [(y0, x0)]
        gesehen[y0, x0] = True
        while st and len(teil) <= FREMD_PX:
            y, x = st.pop()
            for yy in range(max(0, y - 1), min(h, y + 2)):
                for xx in range(max(0, x - 1), min(w, x + 2)):
                    if M[yy, xx] == m and not gesehen[yy, xx]:
                        gesehen[yy, xx] = True
                        st.append((yy, xx))
                        teil.append((yy, xx))
        if len(teil) > FREMD_PX:
            continue
        ys, xs = np.array([t[0] for t in teil]), np.array([t[1] for t in teil])
        y1, y2, x1, x2 = max(0, ys.min() - 1), ys.max() + 2, max(0, xs.min() - 1), xs.max() + 2
        ring = M[y1:y2, x1:x2]
        andere = ring[ring != m]
        if andere.size == 0:
            continue
        if (andere == "grund").any():
            if m == "haut":
                continue
            r = FREMD_ABSTAND + 1
            fern = M[max(0, ys.min() - r):ys.max() + r + 1, max(0, xs.min() - r):xs.max() + r + 1]
            if int((fern == m).sum()) > len(teil):
                continue
        werte_ = [v for v in andere if v != "grund"] or ["grund"]
        dom = max(sorted(set(werte_)), key=werte_.count)
        sel = ring == dom
        f = foto[y1:y2, x1:x2, :3].astype(float)
        d = float(np.abs(foto[ys, xs, :3].astype(float).mean(0) - np.median(f[sel], 0)).max()) if foto is not None else 255.0
        if d < FREMD_FARBE:
            continue
        # mitten: ringsum nur EIN anderer Stoff (Punkt im Pullover); am Umriss: das Stueck liegt auf der Grenze zweier Flaechen und
        # beruehrt beide (Linie von 1 Bildpunkt am Rand von Buendchen, Kragen, Bund, die ohne Kantenglaettung in Punkte zerfaellt)
        wo = "mitten" if len(set(andere.tolist())) == 1 else "umriss"
        # P12-952 (Nico 16.12. 12:49 MEZ): ein Stueck genau auf der Grenzlinie zwischen Stoff und Haut, das beide Flaechen beruehrt,
        # ist kein Fehler (Kante ohne Kantenglaettung); mitten im Stoff oder in der Haut bleibt rot
        ums = set(andere.tolist()) - {"grund"}
        if wo == "umriss" and any(stoffig(x) for x in ums) and {"haut", "hals"} & ums:
            wo = "grenze"
        zahl[wo] += 1
        alle[wo][ys, xs] = True
        liste[wo].append(f"{m.split(':', 1)[-1]} in {dom.split(':', 1)[-1]} ({len(teil)} Bp., y {int(ys[0])} x {int(xs[0])}, Farbe {d:.0f})")
    werte.append({"bild": a["name"], "art": "fremd", "mitten": zahl["mitten"], "umriss": zahl["umriss"], "grenze": zahl["grenze"],
                  "liste": liste["mitten"] + liste["umriss"], "grenze_liste": liste["grenze"]})
    for wo, art in (("mitten", "Fremder Bildpunkt"), ("umriss", "Fremder Bildpunkt am Umriss")):
        if zahl[wo]:
            # ein Fund je Bild und Art (alle Stuecke markiert), sonst wird jedes Stueck ein eigenes Pruefbild
            funde.append(stelle(a["name"], a, art, f"{zahl[wo]} fremde Stuecke: " + "; ".join(liste[wo][:4]) + (" ..." if zahl[wo] > 4 else ""), alle[wo], zahl[wo]))


# A 1.65.0 (Weisung P12-954 Punkt 1, Selbstueberlappung): rot entscheidet die Maske, nicht das Licht. Ein Stueck Innenseite
# (Rueckseite eines Stoffs, eigene Klasse je Koerperteil), das ringsum NUR von einem Stoff umgeben ist (kein Grund, keine Haut, kein
# Haar, kein zweiter Stoff), liegt mitten in der Vorderseite: der Stoff legt sich ueber sich selbst. Grenze wie bei Fund B (Punkt aus 1 bis 2
# Bildpunkten im Pullover): ab INNEN_PX Bildpunkten rot, jede Groesse. Die Farbe im Foto zaehlt nicht (Rueckseiten sind seit
# FigurLicht uStoff hell). Gegenprobe: --figurprobe-gegenprobe umgedreht (Dreiecke vorn in jedem Kleidungsnetz umgedreht) muss rot sein.
INNEN_PX = 1


def innen_im_stoff(a, kl):
    """Stuecke der Innenseite (8er-Nachbarschaft), ringsum nur Stoff: Liste (Bildpunkte, ys, xs, Stoffe ringsum)."""
    mk = np.array([material(k) for k in a["klassen"]] + ["grund"])
    M = mk[np.where(kl < 0, len(a["klassen"]), kl)]
    h, w = M.shape
    inn = M == "innen"
    ges = np.zeros(inn.shape, bool)
    r = []
    for y0, x0 in np.argwhere(inn):
        if ges[y0, x0]:
            continue
        st, teil = [(y0, x0)], [(y0, x0)]
        ges[y0, x0] = True
        while st:
            y, x = st.pop()
            for yy in range(max(0, y - 1), min(h, y + 2)):
                for xx in range(max(0, x - 1), min(w, x + 2)):
                    if inn[yy, xx] and not ges[yy, xx]:
                        ges[yy, xx] = True
                        st.append((yy, xx))
                        teil.append((yy, xx))
        ys, xs = np.array([t[0] for t in teil]), np.array([t[1] for t in teil])
        y1, y2, x1, x2 = ys.min() - 1, ys.max() + 2, xs.min() - 1, xs.max() + 2
        P = np.pad(M, 1, constant_values="grund")[y1 + 1:y2 + 1, x1 + 1:x2 + 1]
        c = np.zeros(P.shape, bool)
        c[ys - y1, xs - x1] = True
        d = np.zeros(P.shape, bool)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                d |= np.roll(np.roll(c, dy, 0), dx, 1)
        ring = P[d & ~c]
        # ringsum nur EIN Stoff (seine Vorderseite); zwei Stoffe ringsum = Blick zwischen zwei Lagen (Innenseite des Saums ueber der
        # Hose, Futter zwischen Revers und Hemd): so gebaut, kein Fehler
        if ring.size and all(v.startswith("stoff:") for v in ring.tolist()) and len(set(ring.tolist())) == 1:
            r.append((len(teil), ys, xs, sorted(set(v.split(":", 1)[1] for v in ring.tolist()))))
    return r


def hose_idx(a):
    return [i for i, k in enumerate(a["klassen"]) if k["art"] == "kleidung" and k["netz"].endswith(HOSE)]


def miss_bein(a, kl, funde, werte):
    """P12-957 N2/N3: Bein durch Hose. Bein-Haut (Oberschenkel, Wade) und die Strumpf-Zone des Haut-Netzes (Klasse "kleidung") liegen
    unter einer langen Hose immer verdeckt; ein Stueck davon, das ringsum (BEIN_HOSE) nur Hose oder Innenseite als Nachbarn hat, sticht
    durch die Hose (Frau Hosenanzug/Jacke Kriechen). Am Knoechel grenzt der Strumpf an Schuh und Grund, dort nie rot."""
    hose = hose_idx(a)
    if not hose:
        return
    innen = [i for i, k in enumerate(a["klassen"]) if k["art"] == "innen"]
    bein = [i for i, k in enumerate(a["klassen"]) if k["netz"].startswith("Haut_")
            and ((k["art"] == "haut" and k["gruppe"] in ("oberschenkel", "wade")) or k["art"] == "kleidung")]
    lab, n = komponenten(maske_von(kl, bein))
    m = np.zeros(kl.shape, bool)
    stuecke = []
    for i in range(1, n + 1):
        mi = lab == i
        gr = int(mi.sum())
        if gr < BEIN_PX:
            continue
        r = rand_von(lab, i, kl)
        anteil = float(np.isin(r, hose + innen).mean()) if r.size else 0
        if anteil >= BEIN_HOSE:
            m |= mi
            g = sorted({(a["klassen"][int(k)]["gruppe"] or "strumpf") for k in np.unique(kl[mi])})
            stuecke.append((gr, anteil, g))
    werte.append({"bild": a["name"], "art": "bein_durch_hose", "stuecke": len(stuecke), "bildpunkte": int(m.sum())})
    if stuecke:
        gr0, an0, g0 = max(stuecke)
        netz = a["klassen"][hose[0]]["netz"]
        funde.append(stelle(a["name"], a, "Bein durch Hose", f"Bein ({', '.join(g0)}) sticht durch {netz}: {len(stuecke)} Stuecke, {int(m.sum())} "
                            f"Bildpunkte, groesstes {gr0} Bp. (Rand {an0 * 100:.0f} % Hose; Grenze {BEIN_PX} Bp.)", m, int(m.sum())))


def miss_innen(a, kl, funde, werte, foto=None):
    st = innen_im_stoff(a, kl)
    m = np.zeros(kl.shape, bool)
    n = 0
    for gr, ys, xs, _ in st:
        if gr >= INNEN_PX:
            m[ys, xs] = True
            n += gr
    werte.append({"bild": a["name"], "art": "innen_im_stoff", "stuecke": len(st), "bildpunkte": n,
                  "liste": [f"{gr} Bp. in {'/'.join(s)} (y {int(ys.mean())} x {int(xs.mean())})" for gr, ys, xs, s in sorted(st, key=lambda t: -t[0])[:6]]})
    if n:
        ys, xs = np.nonzero(m)
        gr0, _, _, s0 = max(st, key=lambda t: t[0])
        funde.append(stelle(a["name"], a, "Innenseite im Stoff", f"Rueckseite des Stoffs mitten in der Vorderseite sichtbar: {len(st)} Stuecke, "
                            f"{n} Bildpunkte (Grenze {INNEN_PX}), groesstes {gr0} Bp. in {'/'.join(s0)}, um y {int(np.median(ys))} x {int(np.median(xs))}", m, n))
    # P12-957 N1: fremder Stoff am Bund, Rueckseite am Rumpf ringsum nur Hose (Spalt am Bund, Pullover in der Hose zu sehen)
    # Seit dem Schritt-Fix (Teil 10: Schritt-Mitte mit Gewichten der Koerper-Mitte) hat auch die Rueckseite der Hose im Schritt den Teil
    # rumpf; ob das Stueck die Hose selbst oder fremder Stoff ist, sagt die Farbe im Foto: naeher am Oberteil als an der Hose = fremd
    hosen = {a["klassen"][i]["netz"] for i in hose_idx(a)}
    mb = np.zeros(kl.shape, bool)
    if foto is not None:
        hm = maske_von(kl, hose_idx(a))
        ober = {}
        for i, k in enumerate(a["klassen"]):
            if k["art"] == "kleidung" and not k["netz"].endswith(HOSE) and not k["netz"].startswith("Haut_") and k["netz"] not in hosen:
                ober.setdefault(k["netz"], []).append(i)
        if hm.any():
            hf = foto[hm].mean(0)
            # nur Oberteile, deren Farbe sich deutlich von der Hose unterscheidet (Blazer und Hose gleich dunkelblau: nicht pruefbar)
            farben = {n: foto[maske_von(kl, ix)].mean(0) for n, ix in ober.items() if maske_von(kl, ix).sum() >= 50}
            farben = {n: f for n, f in farben.items() if np.abs(f - hf).sum() >= BUND_ABSTAND}

            def fremd(ys, xs):
                pf = foto[ys, xs].astype(float).mean(0)
                return any(np.abs(pf - f).sum() < BUND_FARBE * np.abs(pf - hf).sum() for f in farben.values())
            for gr, ys, xs, s in st:
                if gr >= INNEN_PX and set(s) <= hosen and any(a["klassen"][int(k)]["teil"] == "rumpf" for k in np.unique(kl[ys, xs])) and fremd(ys, xs):
                    mb[ys, xs] = True
            # dazu Vorderseite eines Oberteils als Insel in der Hose (ringsum Hose oder Innenseite, W5 Hosen-Spitze umgekehrt)
            innen = [i for i, k in enumerate(a["klassen"]) if k["art"] == "innen"]
            flaeche = int((kl != -2).sum())
            for n, ix in ober.items():
                # Guertel, Knieschoner, Stiefel und Zubehoer liegen absichtlich auf der Hose
                if n not in farben or any(w in n for w in BUND_ZUBEHOER):
                    continue
                ix = [i for i in ix if a["klassen"][i]["teil"] == "rumpf"]
                lab, k_ = komponenten(maske_von(kl, ix))
                for i in range(1, k_ + 1):
                    mi = lab == i
                    if not BEIN_PX <= mi.sum() < LOCH_ANTEIL * flaeche:
                        continue
                    r = rand_von(lab, i, kl)
                    if r.size and np.isin(r, hose_idx(a)).mean() > 0.5 and np.isin(r, hose_idx(a) + innen).mean() >= BEIN_HOSE:
                        mb |= mi
    if mb.any():
        ys, xs = np.nonzero(mb)
        funde.append(stelle(a["name"], a, "Fremder Stoff am Bund", f"Rueckseite am Rumpf mitten in der Hose ({', '.join(sorted(hosen))}): "
                            f"{int(mb.sum())} Bildpunkte, um y {int(np.median(ys))} x {int(np.median(xs))}", mb, int(mb.sum())))


def _schieb(m, dy, dx):
    o = np.zeros_like(m)
    h, w = m.shape
    o[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)] = m[max(0, -dy):h + min(0, -dy), max(0, -dx):w + min(0, -dx)]
    return o


def _dehnen(m, r):
    o = m.copy()
    for k in range(1, r + 1):
        o |= _schieb(m, 0, k) | _schieb(m, 0, -k)
    p = o.copy()
    for k in range(1, r + 1):
        p |= _schieb(o, k, 0) | _schieb(o, -k, 0)
    return p


def oberteile(a, kl, foto, hf):
    """Oberteil-Netze am Rumpf (ohne Hose, Haut, Zubehoer, Koerper-/Arm-Netze), deren Farbe im Foto deutlich von der Hose abweicht."""
    hosen = {a["klassen"][i]["netz"] for i in hose_idx(a)}
    ober = {}
    for i, k in enumerate(a["klassen"]):
        n = k["netz"]
        if k["art"] == "kleidung" and k.get("teil") == "rumpf" and n not in hosen and not n.endswith(HOSE) and not n.startswith("Haut_") \
                and not any(w in n for w in BUND_ZUBEHOER + ("_Body", "_Arms")):
            ober.setdefault(n, []).append(i)
    farben = {n: foto[maske_von(kl, ix)].mean(0) for n, ix in ober.items() if maske_von(kl, ix).sum() >= 50}
    return {n: f for n, f in farben.items() if np.abs(f - hf).sum() >= BUND_ABSTAND}, ober


def miss_oberteil_bund(a, foto, kl, funde, werte):
    """P12-974 a (Nicos Fund 17.12.): Oberteil sticht durch den Bund. Die Hose (Vorder- und Rueckseite, Rueckseite nach Farbe) wird um
    BUND_SCHLIESS Bildpunkte geschlossen; was darin vom Oberteil zu sehen ist (Pullover-Zacken unter dem Bund, Streifen in der Hose von
    unten), ist rot. Ein Oberteil, das ueber der Hose haengt, liegt am Rand der Hose und nicht in ihrer geschlossenen Flaeche."""
    hi = hose_idx(a)
    hm = maske_von(kl, hi)
    if not hi or not hm.any():
        return
    hf = foto[hm].mean(0)
    farben, ober = oberteile(a, kl, foto, hf)
    if not farben:
        werte.append({"bild": a["name"], "art": "oberteil_bund", "pruefbar": False})
        return
    om = maske_von(kl, [i for n in farben for i in ober[n]])
    inn = maske_von(kl, [i for i, k in enumerate(a["klassen"]) if k["art"] == "innen" and k.get("teil") == "rumpf"])
    F = foto.astype(float)
    dh = np.abs(F - hf).sum(-1)
    do = np.min([np.abs(F - f).sum(-1) for f in farben.values()], 0)
    om2, hm2 = om | (inn & (do < dh)), hm | (inn & (dh <= do))
    r = BUND_SCHLIESS   # Rand: ausserhalb des Bilds ist keine Hose (sonst schliesst sich die Hose gegen den Bildrand)
    zu = ~_dehnen(~_dehnen(np.pad(hm2, r), r), r)[r:-r, r:-r]
    lab, n = komponenten(om2 & zu & ~hm2)
    m = np.zeros(kl.shape, bool)
    st = []
    for i in range(1, n + 1):
        mi = lab == i
        if mi.sum() < BUND_PX:
            continue
        # am Umriss (Rand ueber BUND_HINTERGRUND Hintergrund) schliesst sich die Hose ueber eine Kerbe zwischen Saum und Hintergrund:
        # dort haengt das Oberteil sichtbar AUSSEN, kein Durchstich
        r = rand_von(lab, i, kl)
        if not r.size or (r == -2).mean() > BUND_HINTERGRUND:
            continue
        # zwischen den Beinen (Hose ringsum Hosenbein, Stichprobe 17.12.: Hemd/Shirt haengt von unten gesehen zwischen den Oberschenkeln)
        # ist das Oberteil sichtbar, aber nicht durch den Bund gestochen; rot nur, wenn die Hose daneben zur Haelfte Bund/Gesaess ist
        hr = r[np.isin(r, hi)]
        if hr.size and np.mean([a["klassen"][int(v)].get("teil") == "rumpf" for v in hr]) >= BUND_RUMPF:
            m |= mi
            st.append(int(mi.sum()))
    werte.append({"bild": a["name"], "art": "oberteil_bund", "stuecke": len(st), "bildpunkte": int(m.sum())})
    if st:
        ys, xs = np.nonzero(m)
        funde.append(stelle(a["name"], a, "Oberteil sticht durch Bund", f"{'/'.join(sorted(farben))} in der Hose sichtbar: {len(st)} Stuecke, "
                            f"{int(m.sum())} Bildpunkte, groesstes {max(st)} Bp. (Grenze {BUND_PX}), um y {int(np.median(ys))} x {int(np.median(xs))}",
                            m, int(m.sum())))


def miss_durchblick(a, foto, kl, funde, werte):
    """P12-974 a (Nicos Fund 17.12.): Durchblick ins Oberteil von unten. Haut (Kopf, Hals, Rumpf), die ringsum zu DURCHBLICK_RAND nur
    Oberteil oder Innenseite als Nachbarn hat, ist durch das hohle Oberteil zu sehen (Kopf von unten durch den Pullover)."""
    hm = maske_von(kl, hose_idx(a))
    hf = foto[hm].mean(0) if hm.any() else np.array([-999.0, -999, -999])
    farben, ober = oberteile(a, kl, foto, hf)
    if not ober:
        return
    # Rand: Stoff (Hose, Oberteil) oder Innenseite, dazu Haar (der Kopf von unten grenzt an sein Haar); Hintergrund kaum
    stoff = [i for i, k in enumerate(a["klassen"]) if (k["art"] == "kleidung" and not k["netz"].startswith("Haut_")) or k["art"] == "innen"]
    rand_ok = stoff + [i for i, k in enumerate(a["klassen"]) if k["art"] == "haar"]
    haut = [i for i, k in enumerate(a["klassen"]) if k["netz"].startswith("Haut_") and k["art"] == "haut" and k.get("gruppe") in ("kopf", "hals", "rumpf")]
    lab, n = komponenten(maske_von(kl, haut))
    m = np.zeros(kl.shape, bool)
    st = []
    for i in range(1, n + 1):
        mi = lab == i
        if mi.sum() < DURCHBLICK_PX:
            continue
        r = rand_von(lab, i, kl)
        # dazu grenzt die Haut an die Hose: Hals im Kragen und Brust im Ausschnitt grenzen nur an das Oberteil (so gebaut, kein Fehler)
        if r.size and np.isin(r, rand_ok).mean() >= DURCHBLICK_RAND and np.isin(r, stoff).mean() >= 0.5 \
                and np.isin(r, hose_idx(a)).mean() >= DURCHBLICK_HOSE:
            m |= mi
            st.append(int(mi.sum()))
    werte.append({"bild": a["name"], "art": "durchblick", "stuecke": len(st), "bildpunkte": int(m.sum())})
    if st:
        ys, xs = np.nonzero(m)
        funde.append(stelle(a["name"], a, "Durchblick ins Oberteil", f"Haut durch das hohle Oberteil zu sehen: {len(st)} Stuecke, {int(m.sum())} "
                            f"Bildpunkte, groesstes {max(st)} Bp. (Grenze {DURCHBLICK_PX}, Rand {DURCHBLICK_RAND * 100:.0f} % Stoff/Haar), "
                            f"um y {int(np.median(ys))} x {int(np.median(xs))}", m, int(m.sum())))


# Tiefenbild der Pruefszene: 3 Kanaele je 32 Stufen (0,5 mm); dunkle Stufen kommen durch sRGB verschoben an, daher feste Tabelle
TIEFE_STUFEN = np.array([0, 6, 18, 25, 36, 42, 51, 60, 67, 76, 84, 91, 100, 108] + [8 * k + 4 for k in range(14, 32)])
TIEFE_VON, TIEFE_BIS = 0.6, 10.0
HOHL_ANTEIL, HOHL_TIEFE = 0.1, 30.0   # Nico P12-940 Punkt 1: 10 % der Hand (bis dahin 20 %)
OFFEN = {"hals", "fuss", "kopf"}
TIEFE_GRUPPEN = {"unterarm", "oberarm", "rumpf", "oberschenkel"}   # Waden und Fuesse stehen in Schuhoeffnungen knapp vor dem Schuh


# A 1.66.0 (Weisung P12-992, Nicos Dauerregel 17.12.: jeder Fund wird Fehlerart): "Zacke am Saum". Funde B2P-50n: Kerbe der Jeans im
# Schritt (Frau Alltag, Hinsetzen), zackiger Saum Pullover/Hose (Mann Alltag), Zacken Hosenanzug in der Hocke; Gegenprobe Saegezahn
# (jede zweite Saum-Ecke 40 mm tiefer). An der Grenze Oberteil/Unterteil (Netz-Endung) wird jede schmale Spitze gezaehlt, die beim
# Oeffnen der Flaeche (ZACKE_R Bildpunkte schrumpfen, dann wachsen) wegfaellt: mindestens ZACKE_PX Bildpunkte, ZACKE_LANG lang und zu
# mindestens 60 % von anderer Figur umgeben (nicht Himmel). Ein glatter Saum hat 0 bis 3 solcher Spitzen (Falten, Kanten ohne
# Glaettung); ab ZACKE_ANZAHL je Bild ist der Saum zackig -> rot. Modellierte schmale Teile (Kragen, Leisten, Guertel) zaehlen nicht,
# nur die Paare Oberteil/Unterteil.
ZACKE_R, ZACKE_PX, ZACKE_LANG, ZACKE_ANZAHL = 3, 12, 8, 5
ZACKE_UNTEN = {"Hose", "Jeans", "Legs"}
ZACKE_OBEN = {"Pullover", "Oberteil", "Blazer", "Hemd", "Body", "Jacke", "Bluse", "Top", "Sakko"}


def _wachs(m, n):
    m = m.copy()
    for _ in range(n):
        d = m.copy()
        d[1:] |= m[:-1]
        d[:-1] |= m[1:]
        d[:, 1:] |= m[:, :-1]
        d[:, :-1] |= m[:, 1:]
        m = d
    return m


def zacken_am_saum(a, kl):
    """Spitzen an der Grenze Oberteil/Unterteil: Liste (Stoff, Nachbar, Bildpunkte, Laenge, y, x) und Maske aller Spitzen."""
    mk = np.array([material(k) for k in a["klassen"]] + ["grund"])
    M = mk[np.where(kl < 0, len(a["klassen"]), kl)]
    teil = lambda m: m.rsplit("_", 1)[-1]
    liste, alle = [], np.zeros(M.shape, bool)
    for m in sorted(set(M.ravel().tolist())):
        if not m.startswith("stoff:") or teil(m) not in ZACKE_UNTEN | ZACKE_OBEN:
            continue
        A = M == m
        if A.sum() < 50:
            continue
        sp = A & ~_wachs(schrumpf(A, ZACKE_R), ZACKE_R + 1)
        if not sp.any():
            continue
        lab, n = komponenten(sp)
        for i in range(1, n + 1):
            t = lab == i
            px = int(t.sum())
            if px < ZACKE_PX:
                continue
            ys, xs = np.nonzero(t)
            lang = int(max(np.ptp(ys), np.ptp(xs))) + 1
            if lang < ZACKE_LANG:
                continue
            ring = M[_wachs(t, 1) & ~A]
            frei = ring[ring != "grund"]
            if ring.size == 0 or frei.size < 0.6 * ring.size:
                continue
            w = frei.tolist()
            dom = max(sorted(set(w)), key=w.count)
            if not ((teil(m) in ZACKE_UNTEN and teil(dom) in ZACKE_OBEN) or (teil(m) in ZACKE_OBEN and teil(dom) in ZACKE_UNTEN)):
                continue
            if not dom.startswith("stoff:"):
                continue
            liste.append((m.split(":", 1)[-1], dom.split(":", 1)[-1], px, lang, int(np.median(ys)), int(np.median(xs))))
            alle |= t
    return liste, alle


def miss_zacke(a, kl, funde, werte):
    liste, alle = zacken_am_saum(a, kl)
    werte.append({"bild": a["name"], "art": "zacke", "anzahl": len(liste), "bildpunkte": int(alle.sum()),
                  "liste": [f"{s} in {d} ({p} Bp., {l} lang, y {y} x {x})" for s, d, p, l, y, x in liste]})
    if len(liste) >= ZACKE_ANZAHL:
        funde.append(stelle(a["name"], a, "Zacke am Saum", f"Saum Oberteil/Unterteil zackig: {len(liste)} Spitzen (Grenze {ZACKE_ANZAHL}), "
                            f"{int(alle.sum())} Bildpunkte, z. B. " + "; ".join(f"{s} in {d} ({p} Bp., y {y} x {x})" for s, d, p, l, y, x in liste[:3]), alle, len(liste)))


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
            miss_fremd(a, foto, kl, funde, werte)
            miss_innen(a, kl, funde, werte, foto)
            miss_bein(a, kl, funde, werte)
            miss_oberteil_bund(a, foto, kl, funde, werte)
            miss_durchblick(a, foto, kl, funde, werte)
            miss_zacke(a, kl, funde, werte)
        elif a["zweck"] == "rock":
            miss_rock(a, foto, kl, funde, werte, ordner)
        elif a["zweck"] == "schritt":
            miss_schritt(a, kl, funde, werte, ordner)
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
                       "durchstich_px": DURCHSTICH_PX, "loch_anteil": LOCH_ANTEIL, "loch_stoff": LOCH_STOFF, "loch_min": LOCH_MIN, "loch_teil": LOCH_TEIL, "tiefe_mm": [TIEFE_VON, TIEFE_BIS], "hohl_anteil": HOHL_ANTEIL, "fremd_px": FREMD_PX, "fremd_abstand": FREMD_ABSTAND, "fremd_farbe": FREMD_FARBE, "hohl_tiefe_mm": HOHL_TIEFE, "referenz_klassen": REF_KLASSEN, "referenz_farbe": REF_FARBE, "schritt_dehnung": SCHRITT_DEHNUNG, "schritt_px": SCHRITT_PX, "bein_px": BEIN_PX, "bein_hose": BEIN_HOSE, "zacke": [ZACKE_R, ZACKE_PX, ZACKE_LANG, ZACKE_ANZAHL]},
           "rot": rot, "werte": werte, "ergebnis": "gruen" if not rot else "rot"}
    with open(bericht, "w", encoding="utf-8") as fh:
        json.dump(out, fh, ensure_ascii=False, indent=1)
    arten = {}
    for r in rot:
        arten[r["art"]] = arten.get(r["art"], 0) + 1
    print(f"FIGURPROBE {len(d['aufnahmen'])} Bilder, rot {len(rot)} {arten}")
    return 0 if not rot else 1


def rock(bericht, gegen, ziel, figuren=None):
    """Rock-Probe zusammenfassen: je Outfit und Bewegung rote Bilder (Schnittkante sichtbar) von allen, dazu die Gegenprobe ohne Rock
    (je Outfit muss sie rot sein, sonst ist die Probe blind)."""
    def je(b):
        r = {}
        for w in b["werte"]:
            if w.get("art") != "schnittkante":
                continue
            kl = "bluse_rock" if w["bild"].startswith("rock_frau_bluse_rock_") else "kleid"
            rest = w["bild"][len(f"rock_frau_{kl}_"):]
            bn = rest.rsplit("_", 2)[0]
            z = r.setdefault(kl, {}).setdefault(bn, [0, 0, 0])
            z[0] += 1
            z[1] += w["bildpunkte"] >= ROCK_PX
            z[2] = max(z[2], w["bildpunkte"])
        return r
    b, g = json.load(open(bericht, encoding="utf-8")), json.load(open(gegen, encoding="utf-8"))
    jb, jg = je(b), je(g)
    blind = [kl for kl in jb if sum(x[1] for x in jg.get(kl, {}).values()) == 0]
    out = {"format": 1, "renderer": b.get("renderer"), "stufe": b.get("stufe"), "fertig": b.get("fertig", True) and g.get("fertig", True),
           "figuren": figuren_summen(figuren) if figuren else {}, "grenze_bildpunkte": ROCK_PX, "abstand_cm": 1.0,
           "outfits": {kl: {bn: {"bilder": z[0], "rot": z[1], "max_bildpunkte": z[2], "gegenprobe_rot": jg.get(kl, {}).get(bn, [0, 0, 0])[1]} for bn, z in sorted(v.items())} for kl, v in sorted(jb.items())},
           "rot": sum(z[1] for v in jb.values() for z in v.values()), "bilder": sum(z[0] for v in jb.values() for z in v.values()),
           "gegenprobe_rot": sum(z[1] for v in jg.values() for z in v.values()), "gegenprobe_blind": blind,
           "rot_liste": [{"bild": r["bild"], "text": r["text"], "pruefbild": os.path.basename(r["pruefbild"]) if r.get("pruefbild") else None} for r in b["rot"]]}
    # P12-953 b: die neuen Fehlerarten brauchen den Rock (ohne Rock sind sie leer); Gegenprobe sind Nicos rote Bilder vom 16.12.
    # (Bild 3 Haende im Rock, Bild 4 Stoff durch die Beine): diese muessen ihre Art rot zeigen, sonst ist die Messung blind
    arten = {}
    for r in b["rot"]:
        arten.setdefault(r["art"], set()).add(r["bild"])
    out["rot_je_art"] = {k: len(v) for k, v in sorted(arten.items())}
    out["nico_bilder"] = {n: {"soll": art, "rot": n in arten.get(art, set())} for n, art in ROCK_NICO_ROT}
    blind += [f"{n}: {art}" for n, art in ROCK_NICO_ROT if n not in arten.get(art, set()) and any(w.get("bild") == n for w in b["werte"])]
    out["gegenprobe_blind"] = blind
    out["ergebnis"] = "gruen" if not out["rot"] and not blind else "rot"
    with open(ziel, "w", encoding="utf-8") as fh:
        json.dump(out, fh, ensure_ascii=False, indent=1)
    for kl, v in out["outfits"].items():
        print(f"ROCK {kl}: " + ", ".join(f"{bn} {z['rot']}/{z['bilder']} (max {z['max_bildpunkte']}, ohne Rock {z['gegenprobe_rot']})" for bn, z in v.items()))
    print(f"ROCK gesamt rot {out['rot']} von {out['bilder']} Bildern, Gegenprobe ohne Rock rot {out['gegenprobe_rot']}" + (f", BLIND {blind}" if blind else ""))
    print("ROCK rote Bilder je Art: " + ", ".join(f"{k} {v}" for k, v in out["rot_je_art"].items()) + "; Nicos Bilder: "
          + ", ".join(f"{n} {v['soll']} {'rot' if v['rot'] else 'BLIND'}" for n, v in out["nico_bilder"].items()))
    return 1 if blind or not out["bilder"] else 0


def schritt(bericht, gegen, ziel, figuren=None):
    """Schritt-Probe zusammenfassen (P12-956): je Outfit und Bewegung rote Bilder (Schritt-Lappen) von allen; Gegenprobe = Bilder
    eines Stands mit Chats Funden T1-T4 (figurprobe_daten/gegenproben/schritt_*): jedes muss rot sein, sonst ist die Messung blind."""
    b, g = json.load(open(bericht, encoding="utf-8")), json.load(open(gegen, encoding="utf-8"))
    r = {}
    for w in b["werte"]:
        if w.get("art") != "schritt":
            continue
        teile = w["bild"].split("_")
        k, kl = teile[1], next(x for x in KLEIDUNGEN if w["bild"].startswith(f"schritt_{teile[1]}_{x}_"))
        bn = w["bild"][len(f"schritt_{k}_{kl}_"):].rsplit("_", 2)[0]
        z = r.setdefault(f"{k}_{kl}", {}).setdefault(bn, [0, 0, 0])
        z[0] += 1
        z[1] += w["bildpunkte"] >= SCHRITT_PX
        z[2] = max(z[2], w["bildpunkte"])
    gw = [w for w in g["werte"] if w.get("art") == "schritt"]
    blind = [w["bild"] for w in gw if w["bildpunkte"] < SCHRITT_PX] + ([] if gw else ["keine Bilder"])
    out = {"format": 1, "renderer": b.get("renderer"), "stufe": b.get("stufe"), "fertig": b.get("fertig", True),
           "figuren": figuren_summen(figuren) if figuren else {}, "grenze_dehnung": SCHRITT_DEHNUNG, "grenze_bildpunkte": SCHRITT_PX,
           "outfits": {o: {bn: {"bilder": z[0], "rot": z[1], "max_bildpunkte": z[2]} for bn, z in sorted(v.items())} for o, v in sorted(r.items())},
           "rot": sum(z[1] for v in r.values() for z in v.values()), "bilder": sum(z[0] for v in r.values() for z in v.values()),
           "gegenprobe": {w["bild"]: w["bildpunkte"] for w in gw}, "gegenprobe_blind": blind,
           "rot_liste": [{"bild": x["bild"], "text": x["text"], "pruefbild": os.path.basename(x["pruefbild"]) if x.get("pruefbild") else None}
                         for x in b["rot"] if x["art"] == "Schritt-Lappen"]}
    out["ergebnis"] = "gruen" if not out["rot"] and not blind else "rot"
    with open(ziel, "w", encoding="utf-8") as fh:
        json.dump(out, fh, ensure_ascii=False, indent=1)
        fh.write("\n")
    for o, v in out["outfits"].items():
        rot = {bn: z for bn, z in v.items() if z["rot"]}
        print(f"SCHRITT {o}: rot {sum(z['rot'] for z in v.values())} von {sum(z['bilder'] for z in v.values())}" + (": " + ", ".join(f"{bn} {z['rot']} (max {z['max_bildpunkte']})" for bn, z in rot.items()) if rot else ""))
    print(f"SCHRITT gesamt rot {out['rot']} von {out['bilder']} Bildern; Gegenprobe " + ", ".join(f"{n} {p}" for n, p in out["gegenprobe"].items())
          + (f", BLIND {blind}" if blind else ", rot wie erwartet"))
    return 1 if blind or not out["bilder"] else 0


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
        # P12-948: Innenseite je Koerperteil (nur die des Arms ist ein Aermel)
        {"farbe": [64, 0, 191], "art": "innen", "netz": "Innenseite", "flaeche": 0, "material": "", "gruppe": "", "teil": "arm_r", "soll": None},
        {"farbe": [191, 0, 64], "art": "innen", "netz": "Innenseite", "flaeche": 0, "material": "", "gruppe": "", "teil": "rumpf", "soll": None},
        # Rock-Probe: Bein-Haut naeher als 1 cm an der Schnittkante
        {"farbe": [255, 191, 64], "art": "haut", "netz": "Haut_bluse_rock", "flaeche": 0, "material": "x_MI_Superhero", "gruppe": "schnittkante", "teil": "bein_l", "soll": None},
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
        if fehler == "fremd":
            setz(70, 71, 70, 71, 2, ht)       # P12-949 W2: ein hautfarbener Einzelpunkt mitten im Pullover
        if fehler in ("grenze", "grenze_2"):
            # P12-952: Punkt der Innenseite genau auf der Grenze Pullover/Hand (beruehrt beide) bzw. 2 Bildpunkte in den Pullover
            x = 50 if fehler == "grenze" else 52
            setz(108, 109, x, x + 1, 7, [40, 20, 20])
        if fehler == "innen":
            setz(80, 82, 100, 102, 7, [120, 60, 60])   # P12-954: Rueckseite mitten im Pullover, im Foto gleich hell wie der Stoff
        if fehler == "innen_rand":
            setz(80, 82, 148, 150, 7, [120, 60, 60])   # Rueckseite am Umriss (Grund daneben): Blick in eine Oeffnung, kein Fehler
        if fehler in ("kante_1", "kante_2"):
            setz(150, 151, 60, 60 + int(fehler[-1]), 8, ht)   # unter dem Pullover 1 bzw. 2 Bildpunkte Schnittkante
        if fehler in ("hohl_arm", "hohl_rumpf"):
            # Innenseite neben der Hand, 100 mm dahinter, 90 Bildpunkte (22 % der Hand): am Arm ein leerer Aermel (rot), am Rumpf
            # die Innenseite des Pullover-Saums an der Huefte (gruen)
            setz(100, 115, 50, 56, 6 if fehler == "hohl_arm" else 7, [40, 20, 20])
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
            if fehler.startswith("hohl"):
                fig = maske.sum(-1) > 0
                hinten = np.zeros(fig.shape, bool)
                hinten[100:115, 50:56] = True
                Image.fromarray(tiefe_bild(np.where(fig, np.where(hinten, 600.0, 500.0), np.nan))).save(os.path.join(t, "b_tiefe.png"))
                Image.fromarray(tiefe_bild(np.where(fig, 500.0, np.nan))).save(os.path.join(t, "b_tiefe_stoff.png"))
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
              ("tiefe", "loch", [], "kleid", ("hand", "unterarm", "oberarm", "rumpf")), ("tiefe", "loch", ["Durchstich"]),
              # P12-948: Innenseite des Arms neben der Hand = Aermel hohl (rot), Innenseite des Rumpfs (Saum an der Huefte) nicht
              ("hohl_arm", "loch", ["Aermel hohl"]), ("hohl_rumpf", "loch", []),
              # P12-949 W1-W3: fremder Einzelbildpunkt mitten im Stoff
              ("fremd", "loch", ["Fremder Bildpunkt"]),
              # Rock-Probe: Schnittkante ab 2 Bildpunkten rot, 1 Bildpunkt gruen
              ("kante_1", "rock", []), ("kante_2", "rock", ["Schnittkante sichtbar"]),
              # P12-952 Grenzlinie: auf der Grenze Stoff/Haut kein Fehler, Gegenprobe 2 Bildpunkte in den Stoff rot
              ("grenze", "loch", []), ("grenze_2", "loch", ["Fremder Bildpunkt", "Innenseite im Stoff"]),
              # P12-954 Punkt 1: Rueckseite ringsum nur Stoff rot, auch bei gleicher Farbe im Foto; am Umriss gruen
              ("innen", "loch", ["Innenseite im Stoff"]), ("innen_rand", "loch", [])]
    # P12-945: Liste gewollter Oeffnungen: das Loch im Pullover (36 Bildpunkte) als Eintrag bis 40 erlaubt (gruen, Gegenprobe
    # vergroessert rot), als Eintrag bis 20 zu gross (rot); anderes Outfit im Eintrag passt nicht (rot)
    # P12-945: der Strumpf (Klasse "kleidung" im Haut-Netz) zaehlt nie als Haut
    if haut_idx({"klassen": [{"art": "kleidung", "netz": "Haut_hosenanzug", "material": "frau_KW_strumpf__Strumpf", "gruppe": "fuss"}]}):
        print("SELBSTTEST FEHLER strumpf als haut")
        return 1
    print("SELBSTTEST strumpf nicht haut OK")
    # P12-953 b: Stoff durch Bein / Hand durch Stoff (Masken direkt): Stoffband quer durch das Bein rot, Rocksaum ueber dem Bein gruen;
    # Hand im Rock am Bein rot, Hand 10 cm hinter dem Bein gruen
    rk = [{"farbe": [0, 0, 64], "art": "haut", "netz": "Haut_kleid", "gruppe": "oberschenkel", "teil": "bein_l"},
          {"farbe": [0, 64, 0], "art": "kleidung", "netz": "Female_Kleid_Kleid_Rock", "gruppe": "", "teil": "bein_l"},
          {"farbe": [64, 0, 0], "art": "haut", "netz": "Haut_kleid", "gruppe": "hand", "teil": "arm_l"}]
    ar = {"name": "r", "klassen": rk}
    for fall, soll in (("band", ["Stoff durch Bein"]), ("saum", []), ("hand", ["Hand durch Stoff"]), ("hand_fern", [])):
        kl, kh = np.zeros((30, 20), int), np.zeros((30, 20), int)
        t, th = np.full((30, 20), 500.0), np.full((30, 20), 510.0)
        if fall == "band":
            kl[10:15, :] = 1
        elif fall == "saum":
            kl[10:, :] = 1
        else:
            kl[10:, :] = 1
            kh[12:18, 5:10] = 2
            if fall == "hand_fern":
                th[12:18, 5:10] = 610.0
        f = []
        miss_rock(ar, None, kl, f, [], kl_haut=kh, t=t, th=th)
        ist = sorted({x["art"] for x in f} - {"Schnittkante sichtbar"})
        print(f"SELBSTTEST rock {fall}: rot {ist} {'OK' if ist == soll else 'FALSCH, soll ' + str(soll)}")
        if ist != soll:
            print("SELBSTTEST FEHLER rock")
            return 1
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


def innen_je_outfit(b, nur_stehen=False):
    """Innenseite im Stoff je Outfit (koerper_kleidung): Bilder, rote Bilder, Bildpunkte."""
    r = {}
    for w in b["werte"]:
        if w.get("art") != "innen_im_stoff" or not w["bild"].startswith("loch_") or (nur_stehen and "_stehen_" not in w["bild"]):
            continue
        z = r.setdefault("_".join(w["bild"].split("_")[1:3]), [0, 0, 0])
        z[0] += 1
        z[1] += 1 if w["bildpunkte"] >= INNEN_PX else 0
        z[2] += w["bildpunkte"]
    return r


def kurz(bericht, ziel, umgedreht=None):
    """Kurzer Bericht fuer das Repo (figuren/figurprobe.json): ohne Einzelwerte, Pruefbilder nur als Name. umgedreht: Bericht der
    Gegenprobe Innenseite (P12-954); je Outfit muss sie im Stehen mehr Bildpunkte "Innenseite im Stoff" zeigen als der volle Lauf."""
    b = json.load(open(bericht, encoding="utf-8"))
    arten = {}
    for r in b["rot"]:
        arten[r["art"]] = arten.get(r["art"], 0) + 1
    out = {k: b[k] for k in ("format", "renderer", "stufe", "bilder", "fertig", "figuren", "gegenproben", "grenzen", "ergebnis")}
    out["rot_je_art"] = arten
    out["rot"] = [{"art": r["art"], "bild": r["bild"], "text": r["text"], "pruefbild": os.path.basename(r["pruefbild"]) if r.get("pruefbild") else None} for r in b["rot"]]
    out["referenzen"] = [w for w in b["werte"] if w.get("art") == "referenz"]
    voll = innen_je_outfit(b)
    out["innen_im_stoff"] = {k: {"bilder": z[0], "rot": z[1], "bildpunkte": z[2]} for k, z in sorted(voll.items())}
    blind = []
    if umgedreht:
        st, gg = innen_je_outfit(b, True), innen_je_outfit(json.load(open(umgedreht, encoding="utf-8")))
        out["gegenprobe_umgedreht"] = {k: {"stehen_bildpunkte": st.get(k, [0, 0, 0])[2], "umgedreht_bildpunkte": gg.get(k, [0, 0, 0])[2],
                                           "umgedreht_rot": gg.get(k, [0, 0, 0])[1]} for k in sorted(set(st) | set(gg))}
        blind = [k for k, v in out["gegenprobe_umgedreht"].items() if v["umgedreht_bildpunkte"] <= v["stehen_bildpunkte"] or not v["umgedreht_rot"]]
        out["gegenprobe_umgedreht_blind"] = blind
        if blind and out["ergebnis"] == "gruen":
            out["ergebnis"] = "rot"
    with open(ziel, "w", encoding="utf-8") as fh:
        json.dump(out, fh, ensure_ascii=False, indent=1)
        fh.write("\n")
    print(f"KURZ {ziel}: {b['bilder']} Bilder, ergebnis {out['ergebnis']}, rot {arten}")
    print("INNENSEITE IM STOFF je Outfit (Bilder rot/alle, Bildpunkte): " + ", ".join(f"{k} {v['rot']}/{v['bilder']} {v['bildpunkte']}" for k, v in out["innen_im_stoff"].items()))
    if umgedreht:
        print("GEGENPROBE UMGEDREHT (Stehen vorher -> umgedreht): " + ", ".join(f"{k} {v['stehen_bildpunkte']}->{v['umgedreht_bildpunkte']}" for k, v in out["gegenprobe_umgedreht"].items())
              + (f", BLIND {blind}" if blind else ", nicht blind"))
    return 1 if blind else 0


def tiefste(log, plan):
    """P12-954/956: aus den Zeilen "FIGURPRUEFUNG selbst tiefste ohne gelenk" der Figurpruefung (--teil selbst) einen Plan der
    Pruefszene: je Stelle nah (35 cm) und mittel (90 cm), Blick vorn/links/hinten/rechts. Rahmen = die Ecke der Kleidung
    (ecke:Netz:Flaeche:Nummer), ihr Ort wird im Spiel in der echten Haltung gerechnet (T5: ein fester Punkt lag beim Kriechen neben der Figur)."""
    import re
    muster = re.compile(r"FIGURPRUEFUNG selbst tiefste ohne gelenk (\w+) (\w+): ([\d.]+) mm (\w+) ([\d.]+) s (\S+) ort \(([^)]*)\) ecke (\S+)")
    auf, nr = [], {}
    for z in open(log, encoding="utf-8", errors="replace"):
        m = muster.search(z)
        if not m:
            continue
        k, kl, mm, bn, t, netz, ort, ecke = m.groups()
        n = nr[(k, kl)] = nr.get((k, kl), 0) + 1
        a = {"koerper": k, "kleidung": kl, "haut": "mittel", "frisur": "lang" if k == "frau" else "kurz", "haarfarbe": "braun", "bart": "keiner", "oberteil": "cyan"}
        # nah und mittel waagerecht; "unten": 35 Grad von unten ohne Boden (beim Kriechen liegt der Schritt am Boden, waagerecht
        # sieht man ihn nicht, P12-956 T5)
        for wort, gr, ng, ob in (("nah", 0.35, 0.0, False), ("mittel", 0.9, 0.0, False), ("unten", 0.6, -35.0, True)):
            auf.append({"name": f"tief_{k}_{kl}_{n}_{bn}_{wort}", "zweck": "stelle", "aussehen": a, "tun": f"anim:{bn}@{t}", "zeit": 1.0,
                        "blicke": [0, 90, 180, 270], "rahmen": "ecke:" + ecke, "groesse": gr, "neigung": ng, "ohne_boden": ob,
                        "stelle": f"{mm} mm {bn} {t} s {netz} (Pruefung, Ort {ort})"})
    with open(plan, "w", encoding="utf-8") as fh:
        json.dump({"aufnahmen": auf}, fh, ensure_ascii=False, indent=1)
    print(f"TIEFSTE {len(auf) // 3} Stellen, {len(auf)} Aufnahmen")
    return 0 if auf else 1


def tiefste_blaetter(ordner, ziel):
    """Je Stelle ein Blatt: nah, mittel und von unten ohne Boden, je 4 Blicke (halbe Groesse), roter Kreis = Ecke in der Bildmitte; Kopf mit der
    Tiefe aus der Pruefung und der Tiefe im Spiel (gleiche Ecke, Haltung des Spiels; Zeile "FIGURPROBE ecke" im godot.log)."""
    import re
    d = json.load(open(os.path.join(ordner, "aufnahmen.json"), encoding="utf-8"))
    im_spiel = {}
    for z in open(os.path.join(ordner, "godot.log"), encoding="utf-8", errors="replace"):
        m = re.search(r"FIGURPROBE ecke (\S+) \S+: tiefe im spiel ([\d.]+) mm", z)
        if m:
            im_spiel[m.group(1)] = float(m.group(2))
    gruppen = {}
    for a in d["aufnahmen"]:
        if a["aufnahme"].startswith("tief_"):
            gruppen.setdefault(a["aufnahme"].rsplit("_", 1)[0], {}).setdefault(a["aufnahme"].rsplit("_", 1)[1], []).append(a)
    os.makedirs(ziel, exist_ok=True)
    s = ImageFont.truetype(SCHRIFT, 15)
    for g, zeilen in sorted(gruppen.items()):
        bl = Image.new("RGB", (1280, 50 + 360 * 3), (255, 255, 255))
        dr = ImageDraw.Draw(bl)
        for r, wort in enumerate(("nah", "mittel", "unten")):
            for c, a in enumerate(sorted(zeilen.get(wort, []), key=lambda x: x["blick"])):
                b = Image.open(os.path.join(ordner, a["name"] + ".png")).convert("RGB").resize((320, 360), Image.LANCZOS)
                bl.paste(b, (c * 320, 50 + r * 360))
                dr.ellipse((c * 320 + 150, 50 + r * 360 + 170, c * 320 + 170, 50 + r * 360 + 190), outline=(220, 0, 0), width=1)
                # P12-957 N4: mehr als die Haelfte der Figur Innenseite = die Kamera steht in der Figur (Nahbild beim Kriechen im
                # Oberkoerper); was man dann sieht, ist kein Bild aus dem Spiel. Unter Rock und Kleid ist viel Innenseite von unten gewollt.
                _, kl = lade(ordner, a)
                inn = float(np.isin(kl, [i for i, k in enumerate(a["klassen"]) if k["art"] == "innen"]).sum()) / max(1, int((kl >= 0).sum()))
                if inn > KAMERA_INNEN and not any(k["netz"].endswith(("_Rock", "Kleid_Rock")) for k in a["klassen"]):
                    dr.rectangle((c * 320 + 2, 50 + r * 360 + 2, c * 320 + 318, 50 + r * 360 + 22), fill=(255, 255, 200))
                    schreib(dr, (c * 320 + 6, 50 + r * 360 + 4), f"Kamera in der Figur ({inn * 100:.0f} % Innenseite)", fill=(160, 0, 0), font=s)
        a0 = zeilen["nah"][0]
        sp = im_spiel.get(g + "_nah")
        schreib(dr, (6, 4), f"{g}: {a0['stelle'].split(' (')[0]}, Tiefe im Spiel {sp if sp is not None else '?'} mm", fill=(0, 0, 0), font=s)
        schreib(dr, (6, 26), "Reihen: nah (35 cm), mittel (90 cm), von unten ohne Boden; Spalten: vorn, links, hinten, rechts; roter Kreis = Stelle",
                fill=(80, 80, 80), font=s)
        bl.save(os.path.join(ziel, g + ".png"))
    print(f"BLAETTER {len(gruppen)} nach {ziel}")
    return 0


def main(argv):
    if argv[:1] == ["selbsttest"]:
        return selbsttest()
    if len(argv) >= 3 and argv[0] == "tiefste":
        return tiefste(argv[1], argv[2])
    if len(argv) >= 3 and argv[0] == "tiefste-blaetter":
        return tiefste_blaetter(argv[1], argv[2])
    if len(argv) >= 3 and argv[0] == "stellen":
        return stellen(argv[1], argv[2])
    if len(argv) >= 4 and argv[0] == "rock":
        return rock(argv[1], argv[2], argv[3], argv[argv.index("--figuren") + 1] if "--figuren" in argv else None)
    if len(argv) >= 4 and argv[0] == "schritt":
        return schritt(argv[1], argv[2], argv[3], argv[argv.index("--figuren") + 1] if "--figuren" in argv else None)
    if len(argv) >= 3 and argv[0] == "kurz":
        return kurz(argv[1], argv[2], argv[argv.index("--umgedreht") + 1] if "--umgedreht" in argv else None)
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
