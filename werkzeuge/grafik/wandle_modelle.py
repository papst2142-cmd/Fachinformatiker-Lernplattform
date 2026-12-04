"""Phase 7 W4 (Weisung P7-9 Nachtrag 3/4, Plan Phase 7 Abschnitt 3 und 6): CC0-Grafiken fuer das Spiel.

Liest die genutzten Modelle aus den Original-ZIPs (OBJ + MTL, Farbatlas als PNG) und schreibt sie in ein
kleines eigenes Format, damit das Programm keine Grafik-Bibliothek braucht:

  inhalte_csharp/grafik/modelle.bin   alle Modelle hintereinander (Aufbau unten)
  inhalte_csharp/grafik/modelle.json  Liste: Name, Paket, Datei im ZIP, Dreiecke, Kasten, SHA-256 von modelle.bin

Die Original-ZIPs kommen nie ins Repo (liegen auf Fi-Austausch anlagen/grafik_cc0/, Lizenz CC0). Welche Modelle
gewandelt werden, steht in auswahl.json (neben diesem Werkzeug); "atlas" waehlt dort eine Farbvariante des
Pakets (z. B. variation-a.png der Commercial-Haeuser). Farbe je Dreieck: Kd des Materials; hat das
Material einen Farbatlas (map_Kd), die Farbe des Atlas an der Mitte der UV-Koordinaten des Dreiecks (zum Erkennen
von Glas, Tueren, Licht, Pflanzen im Programm). Farbe je Ecke (A 0.43.6, Weisung P12-50): dieselbe Abtastung an der
UV-Stelle jeder Ecke (Kenney und KayKit malen Waende mit einem Farbverlauf im Atlas; mit nur einer Farbe je Dreieck
entstanden Flecken in X-Form). Ohne Atlas oder ohne UV einer Ecke: die Farbe des Dreiecks. Die Figur (FBX) behaelt eine
Farbe je Dreieck auch an den Ecken (Haut, Haare und Kleidung faerbt das Programm je Dreieck um).
Nur Python-Standardbibliothek.

Aufbau modelle.bin (Little Endian): "FLGM", uint32 Version 2, uint32 Anzahl Modelle; je Modell: uint16 Laenge
+ Name (UTF-8), uint32 Dreiecke, je Dreieck 9 x float32 (drei Ecken x, y, z), 4 Byte Farbe (R, G, B, 0) und
12 Byte Eckfarben (je Ecke R, G, B, 0). Version 1 (bis A 0.43.5) hatte keine Eckfarben.
Koordinaten wie im Paket (Y nach oben, Vorderseite +Z); "drehen": 180 in auswahl.json dreht ein Modell um die
Hochachse, wenn das Paket die Vorderseite nach -Z legt (Furniture Kit: Lehnen liegen bei +Z).

Figur (Phase 7 W5, Weisung P7-10 Frage 1a): Animated Characters 3 gibt es nur als binaeres FBX. fbx_lesen liest
es selbst (Knoten, Eigenschaften, mit zlib gepackte Felder), fbx_figur nimmt das Netz (Vertices,
PolygonVertexIndex, UV), die Farbe je Dreieck aus der Haut-PNG ("haut") an der UV-Mitte und senkt die Arme aus
der T-Haltung ("arme": Winkel in Grad) ueber die Gewichte der Knochen (Cluster) um das Schultergelenk
(TransformLink des Arm-Knochens). Danach Y nach oben, Vorderseite +Z wie die anderen Modelle. Bewegungen spaeter.

Gesparte Autos (A 0.62.0, Weisung P12-174, Sammelliste 285): ein Eintrag mit "sparen": "raeder12" in auswahl.json
liest dieselbe Original-Datei wie das alte Auto und legt es als NEUES Modell (Name mit Zusatz "-12") hinten an;
die alten Autos bleiben bytegleich. Regel (sparen_raeder12): (1) jede Ecke einer Gruppe "wheel..." liegt auf jeder
zweiten Stelle ihres 15-Grad-Rasters um die Radmitte (Rad mit 12 statt 24 Ecken im Umfang, gleicher Halbmesser,
gleiche Ringe, gleiche Farben), (2) Flaechen nach unten (Normale y < -0,9) ganz unter UNTEN_SPAREN (unter dem
Wagenboden) fallen weg, (3) Dreiecke ohne Flaeche (zwei gleiche Ecken oder Kreuzprodukt unter 2e-7, mit Abstand ueber der Grenze 1e-7,
unter der das Spiel beim Zeichnen ein Dreieck ohnehin weglaesst, Netz.Hinzu) fallen weg.

Reparierte Tannen (A 1.50.0, Weisung P12-606 Punkt 4, Sollwert-Aenderung Nr. 36): ein Eintrag mit "sparen":
"tanne" liest dieselbe Original-Datei und legt sie als NEUES Modell (Name mit Zusatz "-r") hinten an; die alten Tannen
bleiben bytegleich. Regel (reparieren_tanne): (1) Dreiecke, die schon einmal gleich in der Datei stehen (die OBJ-Dateien
pine*.obj des Graveyard Kit enthalten das ganze Netz zweimal), fallen weg; (2) jede Flaeche, die genau auf einer
anderen Flaeche mit Gegen-Normale liegt (Unterseite einer Nadelschicht: oben gruen, unten braun in derselben Ebene,
flackert im Bild als Gittermuster; im Herbst-Modell auch bei gleicher Farbe, das Licht ist oben und unten verschieden), wandert um TANNE_ABSTAND entlang ihrer eigenen Normale nach aussen,
wenn ihre Normale nach unten zeigt. Farben und Umriss bleiben.

Eigene Formen der Fest-Deko (A 1.38.0): ein Eintrag mit "erzeugt": "fest" und "paket": "eigen" baut das Modell aus
fest_formen.py (kein ZIP, eigenes Werk, keine Fremdlizenz) und haengt es hinten an.

Aufruf: python3 -I werkzeuge/grafik/wandle_modelle.py <ordner mit den ZIPs> [<ausgabeordner>]
"""

import copy
import hashlib
import json
import math
import os
import struct
import sys
import zipfile
import zlib

HIER = os.path.dirname(os.path.abspath(__file__))
VERSION = 2  # Aufbau von modelle.bin (2 = mit Eckfarben, Weisung P12-50); der Leser im Programm prueft sie
REPO = os.path.dirname(os.path.dirname(HIER))


def png_lesen(daten):
    """Liest ein PNG (8 Bit, Graustufe/RGB/RGBA/Palette, ohne Zeilensprung) -> (breite, hoehe, pixel(x, y))."""
    if daten[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError("kein PNG")
    pos, idat, palette = 8, b"", None
    breite = hoehe = tiefe = art = sprung = 0
    while pos < len(daten):
        laenge, typ = struct.unpack(">I4s", daten[pos:pos + 8])
        inhalt = daten[pos + 8:pos + 8 + laenge]
        pos += 12 + laenge
        if typ == b"IHDR":
            breite, hoehe, tiefe, art, _, _, sprung = struct.unpack(">IIBBBBB", inhalt)
        elif typ == b"PLTE":
            palette = [tuple(inhalt[i:i + 3]) for i in range(0, len(inhalt), 3)]
        elif typ == b"IDAT":
            idat += inhalt
        elif typ == b"IEND":
            break
    if tiefe != 8 or sprung != 0 or art not in (0, 2, 3, 6):
        raise ValueError("PNG-Art nicht unterstuetzt: Tiefe %d, Art %d, Zeilensprung %d" % (tiefe, art, sprung))
    kanaele = {0: 1, 2: 3, 3: 1, 6: 4}[art]
    roh = zlib.decompress(idat)
    zeile = breite * kanaele
    bild, vorher, p = [], bytearray(zeile), 0
    for _ in range(hoehe):
        filt = roh[p]
        z = bytearray(roh[p + 1:p + 1 + zeile])
        p += 1 + zeile
        for i in range(zeile):
            a = z[i - kanaele] if i >= kanaele else 0
            b = vorher[i]
            c = vorher[i - kanaele] if i >= kanaele else 0
            if filt == 1:
                z[i] = (z[i] + a) & 255
            elif filt == 2:
                z[i] = (z[i] + b) & 255
            elif filt == 3:
                z[i] = (z[i] + ((a + b) >> 1)) & 255
            elif filt == 4:
                pa, pb, pc = abs(b - c), abs(a - c), abs(a + b - 2 * c)
                z[i] = (z[i] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        bild.append(bytes(z))
        vorher = z

    def pixel(x, y):
        x = min(max(x, 0), breite - 1)
        y = min(max(y, 0), hoehe - 1)
        werte = bild[y][x * kanaele:(x + 1) * kanaele]
        if art == 3:
            return palette[werte[0]]
        if art == 0:
            return (werte[0],) * 3
        return tuple(werte[:3])

    return breite, hoehe, pixel


def mtl_lesen(text):
    materialien, aktuell = {}, None
    for zeile in text.splitlines():
        teile = zeile.split()
        if not teile:
            continue
        if teile[0] == "newmtl":
            aktuell = " ".join(teile[1:])
            materialien[aktuell] = {"kd": (1.0, 1.0, 1.0), "map": None}
        elif aktuell and teile[0] == "Kd":
            materialien[aktuell]["kd"] = tuple(float(v) for v in teile[1:4])
        elif aktuell and teile[0] == "map_Kd":
            materialien[aktuell]["map"] = " ".join(teile[1:])
    return materialien


def obj_wandeln(z, pfad, atlas=None):
    """Ein OBJ aus dem ZIP -> Liste von Dreiecken ((x, y, z) * 3, (r, g, b), ((r, g, b) * 3 je Ecke)); atlas ersetzt den
    Farbatlas (Pfad im ZIP)."""
    ordner = os.path.dirname(pfad)
    text = z.read(pfad).decode("utf-8", "replace")
    ecken, uvs, materialien, material, dreiecke, atlanten = [], [], {}, None, [], {}
    for zeile in text.splitlines():
        teile = zeile.split()
        if not teile:
            continue
        if teile[0] == "mtllib":
            name = " ".join(teile[1:])
            mtl = os.path.normpath(os.path.join(ordner, name)).replace(os.sep, "/")
            materialien.update(mtl_lesen(z.read(mtl).decode("utf-8", "replace")))
        elif teile[0] == "v":
            ecken.append(tuple(float(v) for v in teile[1:4]))
        elif teile[0] == "vt":
            uvs.append((float(teile[1]), float(teile[2]) if len(teile) > 2 else 0.0))
        elif teile[0] == "usemtl":
            material = " ".join(teile[1:])
        elif teile[0] == "f":
            punkte = []
            for ecke in teile[1:]:
                nummern = ecke.split("/")
                v = int(nummern[0])
                t = int(nummern[1]) if len(nummern) > 1 and nummern[1] else None
                punkte.append((ecken[v - 1 if v > 0 else v], uvs[t - 1 if t > 0 else t] if t else None))
            farbe = farbe_fuer(z, ordner, materialien.get(material), punkte, atlanten, atlas)
            je_ecke = eckfarben_fuer(z, ordner, materialien.get(material), punkte, atlanten, farbe, atlas)
            for i in range(1, len(punkte) - 1):
                dreiecke.append(((punkte[0][0], punkte[i][0], punkte[i + 1][0]), farbe, (je_ecke[0], je_ecke[i], je_ecke[i + 1])))
    return dreiecke


def farbe_fuer(z, ordner, mat, punkte, atlanten, ersatz=None):
    if mat is None:
        return (200, 200, 200)
    kd = mat["kd"]
    if mat["map"]:
        atlas = ersatz or os.path.normpath(os.path.join(ordner, mat["map"])).replace(os.sep, "/")
        if atlas not in atlanten:
            atlanten[atlas] = png_lesen(z.read(atlas))
        breite, hoehe, pixel = atlanten[atlas]
        uv = [p[1] for p in punkte if p[1] is not None]
        if uv:
            u = sum(t[0] for t in uv) / len(uv)
            v = sum(t[1] for t in uv) / len(uv)
            u -= int(u // 1)
            v -= int(v // 1)
            r, g, b = pixel(int(u * breite), int((1 - v) * hoehe))
            return (round(r * kd[0]), round(g * kd[1]), round(b * kd[2]))
    return tuple(min(255, max(0, round(c * 255))) for c in kd)


def eckfarben_fuer(z, ordner, mat, punkte, atlanten, farbe, ersatz=None):
    """Weisung P12-50: Farbe je Ecke mit derselben Abtastung wie farbe_fuer, nur an der UV-Stelle der Ecke statt an der
    Mitte; ohne Atlas oder ohne UV der Ecke die Farbe der Flaeche (farbe)."""
    if mat is None or not mat["map"]:
        return [farbe] * len(punkte)
    kd = mat["kd"]
    atlas = ersatz or os.path.normpath(os.path.join(ordner, mat["map"])).replace(os.sep, "/")
    if atlas not in atlanten:
        atlanten[atlas] = png_lesen(z.read(atlas))
    breite, hoehe, pixel = atlanten[atlas]
    erg = []
    for _, uv in punkte:
        if uv is None:
            erg.append(farbe)
            continue
        u, v = uv
        u -= int(u // 1)
        v -= int(v // 1)
        r, g, b = pixel(int(u * breite), int((1 - v) * hoehe))
        erg.append((round(r * kd[0]), round(g * kd[1]), round(b * kd[2])))
    return erg


def dreieck_bytes(dreieck):
    """Ein Dreieck (ecken, farbe[, eckfarben]) im Aufbau Version 2; ohne Eckfarben (Figur) jede Ecke in der Farbe."""
    ecken, farbe = dreieck[0], dreieck[1]
    je_ecke = dreieck[2] if len(dreieck) > 2 else (farbe, farbe, farbe)
    return (struct.pack("<9f", *[w for p in ecken for w in p]) + bytes((farbe[0], farbe[1], farbe[2], 0))
            + b"".join(bytes((f[0], f[1], f[2], 0)) for f in je_ecke))


def fbx_lesen(daten):
    """Binaeres FBX (Version 7.x) -> Liste der obersten Knoten (name, werte, kinder)."""
    if daten[:21] != b"Kaydara FBX Binary  \x00":
        raise ValueError("kein binaeres FBX")
    breit = struct.unpack_from("<I", daten, 23)[0] >= 7500
    knoten, pos = [], 27
    while True:
        k, pos = _fbx_knoten(daten, pos, breit)
        if k is None:
            return knoten
        knoten.append(k)


def _fbx_knoten(d, pos, breit):
    if breit:
        ende, anzahl, _ = struct.unpack_from("<QQQ", d, pos)
        pos += 24
    else:
        ende, anzahl, _ = struct.unpack_from("<III", d, pos)
        pos += 12
    laenge = d[pos]
    pos += 1
    if ende == 0:
        return None, pos
    name = d[pos:pos + laenge].decode("ascii")
    pos += laenge
    werte = []
    for _ in range(anzahl):
        art = chr(d[pos])
        pos += 1
        if art in "YCIFDL":
            fmt = {"Y": "<h", "C": "<B", "I": "<i", "F": "<f", "D": "<d", "L": "<q"}[art]
            werte.append(struct.unpack_from(fmt, d, pos)[0])
            pos += struct.calcsize(fmt)
        elif art in "SR":
            n = struct.unpack_from("<I", d, pos)[0]
            werte.append(d[pos + 4:pos + 4 + n])
            pos += 4 + n
        elif art in "fdlib":
            n, packung, groesse = struct.unpack_from("<III", d, pos)
            roh = d[pos + 12:pos + 12 + groesse]
            pos += 12 + groesse
            if packung == 1:
                roh = zlib.decompress(roh)
            werte.append(list(struct.unpack("<%d%s" % (n, {"f": "f", "d": "d", "l": "q", "i": "i", "b": "B"}[art]), roh)))
        else:
            raise ValueError("FBX: unbekannter Werttyp %r" % art)
    kinder = []
    while pos < ende:
        k, pos = _fbx_knoten(d, pos, breit)
        if k is None:
            break
        kinder.append(k)
    return (name, werte, kinder), ende


def _fbx_kind(knoten, name):
    return next((k for k in knoten[2] if k[0] == name), None)


def _fbx_feld(knoten, name):
    k = _fbx_kind(knoten, name)
    return k[1][0] if k else None


def fbx_figur(z, pfad, haut, arme):
    """Figur aus einem FBX im ZIP -> Dreiecke wie obj_wandeln (Y oben, Vorderseite +Z)."""
    wurzel = fbx_lesen(z.read(pfad))
    objekte = next(k for k in wurzel if k[0] == "Objects")
    netz = next(k for k in objekte[2] if k[0] == "Geometry" and k[1][2] == b"Mesh")
    ecken = _fbx_feld(netz, "Vertices")
    vielecke = _fbx_feld(netz, "PolygonVertexIndex")
    uv_knoten = _fbx_kind(netz, "LayerElementUV")
    uvs, uv_index = _fbx_feld(uv_knoten, "UV"), _fbx_feld(uv_knoten, "UVIndex")
    punkte = [tuple(ecken[i * 3:i * 3 + 3]) for i in range(len(ecken) // 3)]
    # Arme senken: je Ecke das gewichtete Mittel aus "bleibt" und "um die Schulter gedreht"
    drehung = {}
    gewichte = [0.0] * len(punkte)
    for k in objekte[2]:
        if k[0] != "Deformer" or k[1][2] != b"Cluster":
            continue
        knochen = k[1][1].split(b"\x00")[0].decode("ascii")
        seite = "Left" if knochen.startswith(("LeftArm", "LeftForeArm", "LeftHand")) else \
            "Right" if knochen.startswith(("RightArm", "RightForeArm", "RightHand")) else None
        indizes, werte = _fbx_feld(k, "Indexes"), _fbx_feld(k, "Weights")
        if not indizes:
            continue
        for i, g in zip(indizes, werte):
            gewichte[i] += g
            if seite:
                drehung.setdefault(i, {}).setdefault(seite, 0.0)
                drehung[i][seite] += g
    gelenke = {}
    for k in objekte[2]:
        if k[0] == "Deformer" and k[1][2] == b"Cluster":
            knochen = k[1][1].split(b"\x00")[0].decode("ascii")
            if knochen in ("LeftArm", "RightArm"):
                m = _fbx_feld(k, "TransformLink")
                # Welt (Y oben, x100) -> Netz (Z oben): x = X/100, y = -Z/100, z = Y/100
                gelenke[knochen[:-3]] = (m[12] / 100.0, -m[14] / 100.0, m[13] / 100.0)
    winkel = {"Left": -math.radians(arme), "Right": math.radians(arme)}
    gesenkt = []
    for i, (x, y, zz) in enumerate(punkte):
        anteile = drehung.get(i, {})
        summe = gewichte[i] or 1.0
        nx, nz = x, zz
        for seite, g in anteile.items():
            gx, _, gz = gelenke[seite]
            c, s = math.cos(winkel[seite]), math.sin(winkel[seite])
            dx, dz = x - gx, zz - gz
            rx, rz = gx + dx * c - dz * s, gz + dx * s + dz * c
            nx += (rx - x) * g / summe
            nz += (rz - zz) * g / summe
        gesenkt.append((nx, nz, -y))
    breite, hoehe, pixel = png_lesen(z.read(haut))
    dreiecke, vieleck = [], []
    for nummer, wert in enumerate(vielecke):
        vieleck.append((wert if wert >= 0 else ~wert, nummer))
        if wert >= 0:
            continue
        u = sum(uvs[uv_index[n] * 2] for _, n in vieleck) / len(vieleck)
        v = sum(uvs[uv_index[n] * 2 + 1] for _, n in vieleck) / len(vieleck)
        u -= int(u // 1)
        v -= int(v // 1)
        farbe = pixel(int(u * breite), int((1 - v) * hoehe))
        for i in range(1, len(vieleck) - 1):
            dreiecke.append(((gesenkt[vieleck[0][0]], gesenkt[vieleck[i][0]], gesenkt[vieleck[i + 1][0]]), farbe))
        vieleck = []
    return dreiecke

def mul(a, b):  # 4x4, Zeilen-Listen, Spaltenvektoren
    return [[sum(a[i][k] * b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]

def ident():
    return [[1.0 if i == j else 0.0 for j in range(4)] for i in range(4)]

def trans(t):
    m = ident(); m[0][3], m[1][3], m[2][3] = t; return m

def skal(s):
    m = ident(); m[0][0], m[1][1], m[2][2] = s; return m

def rot(achse, grad):
    c, s = math.cos(math.radians(grad)), math.sin(math.radians(grad))
    m = ident()
    if achse == 0: m[1][1], m[1][2], m[2][1], m[2][2] = c, -s, s, c
    elif achse == 1: m[0][0], m[0][2], m[2][0], m[2][2] = c, s, -s, c
    else: m[0][0], m[0][1], m[1][0], m[1][1] = c, -s, s, c
    return m

def euler(r):  # FBX eEulerXYZ: erst X, dann Y, dann Z
    return mul(rot(2, r[2]), mul(rot(1, r[1]), rot(0, r[0])))

def aus_fbx(f):  # 16 Werte spaltenweise
    return [[f[j * 4 + i] for j in range(4)] for i in range(4)]

def invers(m):
    # allgemeine 4x4-Inverse (Gauss)
    a = [row[:] + [1.0 if i == j else 0.0 for j in range(4)] for i, row in enumerate(m)]
    for c in range(4):
        p = max(range(c, 4), key=lambda r: abs(a[r][c])); a[c], a[p] = a[p], a[c]
        d = a[c][c]; a[c] = [x / d for x in a[c]]
        for r in range(4):
            if r != c:
                f = a[r][c]; a[r] = [x - f * y for x, y in zip(a[r], a[c])]
    return [row[4:] for row in a]

def anwenden(m, p):
    return tuple(m[i][0] * p[0] + m[i][1] * p[1] + m[i][2] * p[2] + m[i][3] for i in range(3))

def name(k):
    return k[1][1].split(b'\x00')[0].decode()

class Skelett:
    def __init__(self, wurzel):
        obj = next(k for k in wurzel if k[0] == 'Objects')
        con = next(k for k in wurzel if k[0] == 'Connections')
        self.modelle = {}
        ids = {}
        for k in obj[2]:
            if k[0] == 'Model':
                p = {q[1][0].decode(): q[1][4:] for q in _fbx_kind(k, 'Properties70')[2]}
                self.modelle[name(k)] = {'T': p.get('Lcl Translation', [0, 0, 0]), 'R': p.get('Lcl Rotation', [0, 0, 0]),
                                         'S': p.get('Lcl Scaling', [1, 1, 1]), 'id': k[1][0]}
                ids[k[1][0]] = name(k)
        self.eltern = {}
        alle = {k[1][0]: k for k in obj[2]}
        knoten = {}  # curvenode id -> (modell, eigenschaft)
        kurven = {}  # curve id -> (curvenode, achse)
        for c in con[2]:
            v = c[1]
            if v[0] == b'OO' and v[1] in ids and v[2] in ids:
                self.eltern[ids[v[1]]] = ids[v[2]]
            if v[0] == b'OP' and v[2] in ids and v[1] in alle and alle[v[1]][0] == 'AnimationCurveNode':
                knoten[v[1]] = (ids[v[2]], v[3].decode())
            if v[0] == b'OP' and v[2] in alle and alle[v[2]][0] == 'AnimationCurveNode' and alle[v[1]][0] == 'AnimationCurve':
                kurven[v[1]] = (v[2], v[3].decode())
        self.anim = {}  # (modell, eig) -> [kx, ky, kz] je (zeiten, werte)
        for kid, (cn, achse) in kurven.items():
            if cn not in knoten: continue
            k = alle[kid]
            zeiten, werte = _fbx_feld(k, 'KeyTime'), _fbx_feld(k, 'KeyValueFloat')
            self.anim.setdefault(knoten[cn], {})['XYZ'.index(achse[-1])] = (zeiten, werte)

    def wert(self, modell, eig, t):
        basis = list(self.modelle[modell]['T' if eig == 'Lcl Translation' else 'R' if eig == 'Lcl Rotation' else 'S'])
        for i, (zeiten, werte) in self.anim.get((modell, eig), {}).items():
            if t <= zeiten[0]: basis[i] = werte[0]; continue
            if t >= zeiten[-1]: basis[i] = werte[-1]; continue
            for j in range(1, len(zeiten)):
                if zeiten[j] >= t:
                    a = (t - zeiten[j - 1]) / (zeiten[j] - zeiten[j - 1]); basis[i] = werte[j - 1] + (werte[j] - werte[j - 1]) * a; break
        return basis

    def global_(self, t=None, extra=None):
        erg = {}
        def g(n):
            if n in erg: return erg[n]
            m = self.modelle[n]
            T = self.wert(n, 'Lcl Translation', t) if t is not None else m['T']
            R = self.wert(n, 'Lcl Rotation', t) if t is not None else m['R']
            S = self.wert(n, 'Lcl Scaling', t) if t is not None else m['S']
            lokal = mul(trans(T), mul(euler(R), skal(S)))
            if extra and n in extra:
                lokal = mul(lokal, extra[n])
            erg[n] = mul(g(self.eltern[n]), lokal) if n in self.eltern else lokal
            return erg[n]
        for n in self.modelle: g(n)
        return erg



def fbx_haut(wurzel):
    """Haut des Netzes: je Knochen (Name) die Ecken-Gewichte, Transform und TransformLink (Bindehaltung)."""
    obj = next(k for k in wurzel if k[0] == 'Objects')
    con = next(k for k in wurzel if k[0] == 'Connections')
    namen = {k[1][0]: name(k) for k in obj[2] if k[0] == 'Model'}
    knochen_von = {c[1][2]: namen[c[1][1]] for c in con[2] if c[1][0] == b'OO' and c[1][1] in namen}
    haut = []
    for k in obj[2]:
        if k[0] == 'Deformer' and k[1][2] == b'Cluster' and _fbx_feld(k, 'Indexes'):
            haut.append((knochen_von[k[1][0]], _fbx_feld(k, 'Indexes'), _fbx_feld(k, 'Weights'),
                         aus_fbx(_fbx_feld(k, 'Transform')), aus_fbx(_fbx_feld(k, 'TransformLink'))))
    return haut


def welt_drehen(G, eltern, knochen, achse, grad):
    """Dreht einen Knochen samt allen Kindern in Weltlage um sein Gelenk (eigene Bewegung)."""
    p = (G[knochen][0][3], G[knochen][1][3], G[knochen][2][3])
    m = mul(trans(p), mul(rot(achse, grad), trans((-p[0], -p[1], -p[2]))))
    def unter(n):
        while n is not None:
            if n == knochen:
                return True
            n = eltern.get(n)
        return False
    for n in list(G):
        if unter(n):
            G[n] = mul(m, G[n])


def gehen_haltung(sk, phase, arme):
    """Eigene Gehbewegung (Entwurf): Ruhehaltung des Modells, Arme gesenkt, Beine und Arme schwingen."""
    G = sk.global_()
    s, c = math.sin(2 * math.pi * phase), math.cos(2 * math.pi * phase)
    welt_drehen(G, sk.eltern, 'LeftArm', 2, -arme)
    welt_drehen(G, sk.eltern, 'RightArm', 2, arme)
    welt_drehen(G, sk.eltern, 'LeftArm', 0, 22 * s)
    welt_drehen(G, sk.eltern, 'RightArm', 0, -22 * s)
    welt_drehen(G, sk.eltern, 'LeftForeArm', 0, -18 - 8 * max(0, -s))
    welt_drehen(G, sk.eltern, 'RightForeArm', 0, -18 - 8 * max(0, s))
    welt_drehen(G, sk.eltern, 'LeftUpLeg', 0, -26 * s)
    welt_drehen(G, sk.eltern, 'RightUpLeg', 0, 26 * s)
    welt_drehen(G, sk.eltern, 'LeftLeg', 0, 4 + 40 * max(0, c) ** 1.5)
    welt_drehen(G, sk.eltern, 'RightLeg', 0, 4 + 40 * max(0, -c) ** 1.5)
    welt_drehen(G, sk.eltern, 'LeftFoot', 0, -10 * max(0, c))
    welt_drehen(G, sk.eltern, 'RightFoot', 0, -10 * max(0, -c))
    # Huefte: leicht auf und ab (tiefster Punkt, wenn die Beine gespreizt sind)
    hub = trans((0, -2.2 * abs(s), 0))
    for n in G:
        G[n] = mul(hub, G[n])
    return G


def sitzen_haltung(sk, arme):
    """Phase 9 W1 (Weisung P9-3): sitzend am Schreibtisch. Oberschenkel fast waagrecht nach vorn (80 Grad), Unterschenkel
    fast senkrecht (85 Grad zurueck), Arme gesenkt und nach vorn, Haende ueber der Tischplatte (Werte so gewaehlt, dass
    Stuhl, Tisch und Figur sich nicht durchdringen, Test SpielSitzenTests; Hoehe stellt bewegung_bilder ein)."""
    G = sk.global_()
    welt_drehen(G, sk.eltern, 'LeftArm', 2, -arme)
    welt_drehen(G, sk.eltern, 'RightArm', 2, arme)
    welt_drehen(G, sk.eltern, 'LeftArm', 0, -40)
    welt_drehen(G, sk.eltern, 'RightArm', 0, -40)
    welt_drehen(G, sk.eltern, 'LeftForeArm', 0, -60)
    welt_drehen(G, sk.eltern, 'RightForeArm', 0, -60)
    welt_drehen(G, sk.eltern, 'LeftUpLeg', 0, -80)
    welt_drehen(G, sk.eltern, 'RightUpLeg', 0, -80)
    welt_drehen(G, sk.eltern, 'LeftLeg', 0, 85)
    welt_drehen(G, sk.eltern, 'RightLeg', 0, 85)
    return G


def sitzen_frei_haltung(sk, arme):
    """Welle A 0.81.0 (Sammelliste 351, Weisung P12-276, Nico: „Haende auf den Beinen ablegen“): sitzend ohne Tisch (Sofa,
    Sessel, Bank). Oberschenkel waagrecht (92 Grad, die Kniekehle liegt nicht tiefer als das Gesaess, so kann die Figur bis
    an die Lehne rutschen), Unterschenkel schraeg nach vorn unten (70 Grad zurueck), Oberarme fast senkrecht am Koerper, Unterarme schraeg nach
    vorn unten und etwas nach innen, die Haende liegen auf den Knien (Werte nach Bildern gewaehlt; keine Durchdringung mit
    Sitz und Lehne, Test SpielHaltungTests)."""
    G = sk.global_()
    welt_drehen(G, sk.eltern, 'LeftArm', 2, -arme)
    welt_drehen(G, sk.eltern, 'RightArm', 2, arme)
    welt_drehen(G, sk.eltern, 'LeftArm', 0, -5)
    welt_drehen(G, sk.eltern, 'RightArm', 0, -5)
    welt_drehen(G, sk.eltern, 'LeftForeArm', 0, -50)
    welt_drehen(G, sk.eltern, 'RightForeArm', 0, -50)
    welt_drehen(G, sk.eltern, 'LeftForeArm', 1, -8)
    welt_drehen(G, sk.eltern, 'RightForeArm', 1, 8)
    welt_drehen(G, sk.eltern, 'LeftHand', 0, 20)
    welt_drehen(G, sk.eltern, 'RightHand', 0, 20)
    welt_drehen(G, sk.eltern, 'LeftUpLeg', 0, -92)
    welt_drehen(G, sk.eltern, 'RightUpLeg', 0, -92)
    welt_drehen(G, sk.eltern, 'LeftLeg', 0, 70)
    welt_drehen(G, sk.eltern, 'RightLeg', 0, 70)
    return G


def springen_haltung(sk, arme):
    """Welle A 0.93.0 (Weisung P12-303, Sammelliste 352): in der Luft beim Springen. Knie angezogen (Oberschenkel 40 Grad nach
    vorn, Unterschenkel 70 Grad zurueck), Arme gesenkt und etwas nach hinten (nie ueber Kopfhoehe: in der Ich-Sicht steht nichts
    vor dem Auge), waagrecht nie weiter als die stehende Figur (Test SpielHaltungenTests). Die Hoehe des Sprungs rechnet das Spiel."""
    G = sk.global_()
    welt_drehen(G, sk.eltern, 'LeftArm', 2, -74)
    welt_drehen(G, sk.eltern, 'RightArm', 2, 74)
    welt_drehen(G, sk.eltern, 'LeftArm', 0, 25)
    welt_drehen(G, sk.eltern, 'RightArm', 0, 25)
    welt_drehen(G, sk.eltern, 'LeftForeArm', 0, -20)
    welt_drehen(G, sk.eltern, 'RightForeArm', 0, -20)
    welt_drehen(G, sk.eltern, 'LeftUpLeg', 0, -40)
    welt_drehen(G, sk.eltern, 'RightUpLeg', 0, -40)
    welt_drehen(G, sk.eltern, 'LeftLeg', 0, 70)
    welt_drehen(G, sk.eltern, 'RightLeg', 0, 70)
    welt_drehen(G, sk.eltern, 'LeftFoot', 0, -15)
    welt_drehen(G, sk.eltern, 'RightFoot', 0, -15)
    return G


def ducken_haltung(sk, arme):
    """Welle A 0.93.0 (Sammelliste 352): geduckt in der Hocke. Oberschenkel 110 Grad nach vorn und etwas auseinander,
    Unterschenkel 135 Grad zurueck, Fuesse flach; Oberkoerper 25 Grad vorgebeugt, der Kopf bleibt aufrecht (Hals 25 Grad
    zurueck: Gesicht, Haar und Kopfbedeckung sitzen wie im Stehen); Arme nach vorn ueber den Knien."""
    G = sk.global_()
    welt_drehen(G, sk.eltern, 'LeftArm', 2, -arme)
    welt_drehen(G, sk.eltern, 'RightArm', 2, arme)
    welt_drehen(G, sk.eltern, 'LeftUpLeg', 0, -110)
    welt_drehen(G, sk.eltern, 'RightUpLeg', 0, -110)
    welt_drehen(G, sk.eltern, 'LeftLeg', 0, 135)
    welt_drehen(G, sk.eltern, 'RightLeg', 0, 135)
    welt_drehen(G, sk.eltern, 'LeftFoot', 0, -25)
    welt_drehen(G, sk.eltern, 'RightFoot', 0, -25)
    welt_drehen(G, sk.eltern, 'LeftUpLeg', 2, -12)
    welt_drehen(G, sk.eltern, 'RightUpLeg', 2, 12)
    welt_drehen(G, sk.eltern, 'Spine', 0, 25)
    welt_drehen(G, sk.eltern, 'Neck', 0, -25)
    welt_drehen(G, sk.eltern, 'LeftArm', 0, -45)
    welt_drehen(G, sk.eltern, 'RightArm', 0, -45)
    welt_drehen(G, sk.eltern, 'LeftForeArm', 0, -35)
    welt_drehen(G, sk.eltern, 'RightForeArm', 0, -35)
    return G


def kriechen_haltung(sk, arme):
    """Welle A 0.93.0 (Sammelliste 352): auf Haenden und Knien. Oberschenkel senkrecht, Unterschenkel waagrecht nach hinten,
    Fussruecken unten; Oberkoerper 60 Grad vorgebeugt, Arme senkrecht zum Boden, der Kopf bleibt aufrecht (Hals 60 Grad zurueck)."""
    G = sk.global_()
    welt_drehen(G, sk.eltern, 'LeftArm', 2, -arme)
    welt_drehen(G, sk.eltern, 'RightArm', 2, arme)
    welt_drehen(G, sk.eltern, 'LeftLeg', 0, 90)
    welt_drehen(G, sk.eltern, 'RightLeg', 0, 90)
    welt_drehen(G, sk.eltern, 'LeftFoot', 0, 60)
    welt_drehen(G, sk.eltern, 'RightFoot', 0, 60)
    welt_drehen(G, sk.eltern, 'Spine', 0, 60)
    welt_drehen(G, sk.eltern, 'Neck', 0, -60)
    welt_drehen(G, sk.eltern, 'LeftArm', 0, -60)
    welt_drehen(G, sk.eltern, 'RightArm', 0, -60)
    return G


# --- Welle A 1.7.0 (Sammelliste 447, Weisungen P12-364/365/367): Kriechen = flach auf dem Bauch robben ---
# Abnahmebilder Fi-Austausch bilder/A1.7.0_Entwurf_447/12_Kriechen_nachgebessert (Meldung P12-233). Der Rumpf (Brust, Bauch,
# Becken) liegt auf dem Boden, nichts ragt darunter; rechter Arm geht mit linkem Bein vor und umgekehrt, die greifende Hand hebt
# sich nur kurz. Die Bilder der alten Haltungen bleiben unveraendert (neue Modelle hinten angehaengt).

ROBBEN_BRUST = ("Chest", "UpperChest")
ROBBEN_BAUCH = ("Spine",)
ROBBEN_BECKEN = ("Hips",)
ROBBEN_RUMPF = ROBBEN_BRUST + ROBBEN_BAUCH + ROBBEN_BECKEN


def achse_drehen(G, eltern, knochen, achse, grad):
    """Wie welt_drehen, aber um eine beliebige Achse (Einheitsvektor) durch das Gelenk."""
    x, y, zz = achse
    c, s = math.cos(math.radians(grad)), math.sin(math.radians(grad))
    C = 1 - c
    R = [[c + x * x * C, x * y * C - zz * s, x * zz * C + y * s, 0], [y * x * C + zz * s, c + y * y * C, y * zz * C - x * s, 0],
         [zz * x * C - y * s, zz * y * C + x * s, c + zz * zz * C, 0], [0, 0, 0, 1]]
    p = (G[knochen][0][3], G[knochen][1][3], G[knochen][2][3])
    m = mul(trans(p), mul(R, trans((-p[0], -p[1], -p[2]))))
    def unter(n):
        while n is not None:
            if n == knochen:
                return True
            n = eltern.get(n)
        return False
    for n in list(G):
        if unter(n):
            G[n] = mul(m, G[n])


def senken(G, eltern, knochen, kind, ziel_y):
    """Knochen um die waagrechte Achse quer zu seiner Richtung kippen, bis das Gelenk <kind> auf Hoehe ziel_y liegt (Halbierung)."""
    a = [G[knochen][i][3] for i in range(3)]
    b = [G[kind][i][3] for i in range(3)]
    d = (b[0] - a[0], b[2] - a[2])
    n = math.hypot(*d) or 1
    achse = (-d[1] / n, 0.0, d[0] / n)
    def suchen(lo, hi):
        for _ in range(40):
            mid = (lo + hi) / 2
            H = copy.deepcopy(G)
            achse_drehen(H, eltern, knochen, achse, mid)
            if H[kind][1][3] > ziel_y:
                lo = mid
            else:
                hi = mid
        return (lo + hi) / 2
    grad = suchen(-80.0, 80.0)
    H = copy.deepcopy(G)
    achse_drehen(H, eltern, knochen, achse, grad)
    if abs(H[kind][1][3] - ziel_y) > 1:
        grad = suchen(80.0, -80.0)
    achse_drehen(G, eltern, knochen, achse, grad)


class FigurNetz:
    """Netz der FBX-Figur mit dem staerksten Knochen je Dreieck (gleiche Reihenfolge wie fbx_figur_haltung)."""

    def __init__(self, z, pfad, haut_png):
        self.z, self.pfad, self.haut_png = z, pfad, haut_png
        wurzel = fbx_lesen(z.read(pfad))
        self.haut = fbx_haut(wurzel)
        self.netz_lage = Skelett(wurzel).global_()[eintrag_netz(wurzel)]
        objekte = next(k for k in wurzel if k[0] == "Objects")
        netz = next(k for k in objekte[2] if k[0] == "Geometry" and k[1][2] == b"Mesh")
        ecken = _fbx_feld(netz, "Vertices")
        self.punkte = [tuple(ecken[i * 3:i * 3 + 3]) for i in range(len(ecken) // 3)]
        stark, staerke = [None] * len(self.punkte), [0.0] * len(self.punkte)
        for knochen, indizes, werte, _, _ in self.haut:
            for i, g in zip(indizes, werte):
                if g > staerke[i]:
                    staerke[i], stark[i] = g, knochen
        self.stark = stark
        self.knochen = []
        vieleck = []
        for wert in _fbx_feld(netz, "PolygonVertexIndex"):
            vieleck.append(wert if wert >= 0 else ~wert)
            if wert >= 0:
                continue
            ks = [stark[e] for e in vieleck]
            kn = max(sorted(set(ks), key=str), key=ks.count)
            self.knochen.extend([kn] * (len(vieleck) - 2))
            vieleck = []

    def dreiecke(self, G):
        return fbx_figur_haltung(self.z, self.pfad, self.haut_png, G)

    def ecken_y(self, G, praefix):
        """Hoehen (Einheiten wie fbx_figur_haltung) aller Ecken, deren staerkster Knochen mit <praefix> beginnt."""
        idx = {i for i, k in enumerate(self.stark) if (k or "").startswith(praefix)}
        summe, gewicht = dict.fromkeys(idx, 0.0), dict.fromkeys(idx, 0.0)
        for knochen, indizes, werte, _, TL in self.haut:
            m = None
            for i, g in zip(indizes, werte):
                if i in idx:
                    if m is None:
                        m = mul(G[knochen], mul(invers(TL), self.netz_lage))
                    summe[i] += anwenden(m, self.punkte[i])[1] * g
                    gewicht[i] += g
        # wie fbx_figur_haltung: Teilung durch 100 und durch das Gewicht
        return [summe[i] / 100.0 / (gewicht[i] or 1.0) for i in idx]

    def tief(self, dreiecke, knochen=None, praefix=None):
        ys = [p[1] for (e, _), k in zip(dreiecke, self.knochen)
              if (knochen is None or k in knochen) and (praefix is None or (k or "").startswith(praefix)) for p in e]
        return min(ys)


def robben_haltung(sk, figur, phase, arme, heben=True, arm_ziel=None, bein_heb=None):
    """Eine Stelle (phase 0..1) der Robben-Bewegung: Huefte 90 Grad nach vorn gekippt (flach auf dem Bauch, Kopf nach +Z), Arme
    auf dem Boden (rechts weit vorn bei phase 0, links bei 0,5), Beine gegengleich angezogen, Fussruecken flach, Kopf leicht
    angehoben (Hals 40 Grad zurueck). Die Haende werden flach gedreht (kleinste Hoehenspanne der Handecken). -> (G, hub je Seite)"""
    G = sk.global_()
    E = sk.eltern
    s = math.cos(2 * math.pi * phase)
    r, l = (1 + s) / 2, (1 - s) / 2
    welt_drehen(G, E, "LeftArm", 2, -arme)
    welt_drehen(G, E, "RightArm", 2, arme)
    welt_drehen(G, E, "Hips", 0, 90)
    for seite, a, sz in (("Right", r, 1), ("Left", l, -1)):
        welt_drehen(G, E, seite + "Arm", 1, sz * (50 + 110 * a))
        welt_drehen(G, E, seite + "ForeArm", 1, sz * (70 * (1 - a) ** 2))
    for seite, a, sz in (("Left", r, -1), ("Right", l, 1)):
        welt_drehen(G, E, seite + "UpLeg", 1, sz * (6 + 54 * a))
        welt_drehen(G, E, seite + "Leg", 1, -sz * (80 * a))
        welt_drehen(G, E, seite + "Foot", 0, 75)
    welt_drehen(G, E, "Neck", 0, -40)
    sn = math.sin(2 * math.pi * phase) if heben else 0.0
    hub = {"Right": max(0.0, -sn), "Left": max(0.0, sn)}
    az = arm_ziel or {"Right": 100.0, "Left": 100.0}
    for seite in ("Right", "Left"):
        senken(G, E, seite + "Arm", seite + "ForeArm", az[seite] + 2 + 3 * hub[seite])
        senken(G, E, seite + "ForeArm", seite + "Hand", az[seite] + 6 * hub[seite])
    for seite in ("Right", "Left"):
        h = [G[seite + "Hand"][i][3] for i in range(3)]
        u = [G[seite + "ForeArm"][i][3] for i in range(3)]
        ax = [h[i] - u[i] for i in range(3)]
        n = math.sqrt(sum(v * v for v in ax)) or 1
        ax = [v / n for v in ax]
        beste = None
        for grad in range(-180, 180, 10):
            H = copy.deepcopy(G)
            achse_drehen(H, E, seite + "Hand", ax, grad)
            ys = figur.ecken_y(H, seite + "Hand")
            wert = max(ys) - min(ys)
            if beste is None or wert < beste[0]:
                beste = (wert, grad)
        achse_drehen(G, E, seite + "Hand", ax, beste[1])
    for seite, grad in (bein_heb or {}).items():
        welt_drehen(G, E, seite + "UpLeg", 0, grad)
    return G, hub


def robben_bild(sk, figur, phase, arme, heben=True):
    """Haltung so gesucht, dass der Rumpf auf dem Boden liegt und nichts darunter ragt: Arme so weit gesenkt, dass sie 0,004 ueber
    dem tiefsten Rumpfpunkt aufliegen (gehobene Hand nur leicht hoeher), Beine gehoben, falls sie unter den Rumpf ragen.
    -> Dreiecke (Rumpf unten auf Hoehe 0)."""
    az = {"Right": 100.0, "Left": 100.0}
    bh = {"Right": 0.0, "Left": 0.0}
    for _ in range(6):
        G, hub = robben_haltung(sk, figur, phase, arme, heben, az, bh)
        dr = figur.dreiecke(G)
        boden = figur.tief(dr, ROBBEN_RUMPF)
        fertig = True
        for seite in ("Right", "Left"):
            ta = min(figur.tief(dr, praefix=seite + k) for k in ("Arm", "ForeArm", "Hand"))
            d = ta - boden
            if hub[seite] == 0 and abs(d - 0.004) > 0.003 or d < -0.002:
                az[seite] += -(d - 0.004) * 100 * 0.9
                fertig = False
            tb = min(figur.tief(dr, praefix=seite + k) for k in ("UpLeg", "Leg", "Foot", "Toes"))
            if tb - boden < 0:
                bh[seite] += 2.0
                fertig = False
        if fertig:
            break
    return [(tuple((p[0], p[1] - boden, p[2]) for p in e), f) for e, f in dr]


def sitzen_zurueck_haltung(sk, arme):
    """Welle A 0.93.0 (Sammelliste 352): zurueckgelehnt sitzen (Sofa, Sessel, Liegestuhl). Beine wie ohne Tisch (92/70 Grad),
    Oberkoerper 25 Grad nach hinten, der Kopf bleibt aufrecht (Hals 25 Grad vor: Gesicht, Haar und Kopfbedeckung sitzen wie im
    Stehen), die Haende liegen im Schoss."""
    G = sk.global_()
    welt_drehen(G, sk.eltern, 'LeftArm', 2, -arme)
    welt_drehen(G, sk.eltern, 'RightArm', 2, arme)
    welt_drehen(G, sk.eltern, 'LeftArm', 0, -25)
    welt_drehen(G, sk.eltern, 'RightArm', 0, -25)
    welt_drehen(G, sk.eltern, 'LeftForeArm', 0, -40)
    welt_drehen(G, sk.eltern, 'RightForeArm', 0, -40)
    welt_drehen(G, sk.eltern, 'LeftForeArm', 1, -12)
    welt_drehen(G, sk.eltern, 'RightForeArm', 1, 12)
    welt_drehen(G, sk.eltern, 'LeftUpLeg', 0, -92)
    welt_drehen(G, sk.eltern, 'RightUpLeg', 0, -92)
    welt_drehen(G, sk.eltern, 'LeftLeg', 0, 70)
    welt_drehen(G, sk.eltern, 'RightLeg', 0, 70)
    welt_drehen(G, sk.eltern, 'Spine', 0, -25)
    welt_drehen(G, sk.eltern, 'Neck', 0, 25)
    return G


def sitzen_zurueck2_haltung(sk, arme):
    """Welle A 0.98.0 (Weisung P12-315, Sammelliste 395): zurueckgelehnt sitzen wie sitzen_zurueck, aber die Unterarme ragen
    nicht mehr waagrecht nach vorn: Oberarme liegen am zurueckgelehnten Koerper (15 Grad vor), Unterarme 25 Grad weiter vor und
    12 Grad nach innen, Haende 15 Grad abgeknickt; so ruhen die Haende auf den Oberschenkeln (Werte gesucht: tiefste Ecke der Hand
    hoechstens 0,05 Figurhoehe ueber dem Oberschenkel darunter, Test SpielHaltungenTests). Das alte Modell bleibt (nur angehaengt)."""
    G = sk.global_()
    welt_drehen(G, sk.eltern, 'LeftArm', 2, -arme)
    welt_drehen(G, sk.eltern, 'RightArm', 2, arme)
    welt_drehen(G, sk.eltern, 'LeftArm', 0, -15)
    welt_drehen(G, sk.eltern, 'RightArm', 0, -15)
    welt_drehen(G, sk.eltern, 'LeftForeArm', 0, -25)
    welt_drehen(G, sk.eltern, 'RightForeArm', 0, -25)
    welt_drehen(G, sk.eltern, 'LeftForeArm', 1, -12)
    welt_drehen(G, sk.eltern, 'RightForeArm', 1, 12)
    welt_drehen(G, sk.eltern, 'LeftUpLeg', 0, -92)
    welt_drehen(G, sk.eltern, 'RightUpLeg', 0, -92)
    welt_drehen(G, sk.eltern, 'LeftLeg', 0, 70)
    welt_drehen(G, sk.eltern, 'RightLeg', 0, 70)
    welt_drehen(G, sk.eltern, 'Spine', 0, -25)
    welt_drehen(G, sk.eltern, 'Neck', 0, 25)
    welt_drehen(G, sk.eltern, 'LeftHand', 0, 15)
    welt_drehen(G, sk.eltern, 'RightHand', 0, 15)
    return G


def sitzen_lang_haltung(sk, arme, zurueck=False):
    """A 1.3.1 (Sammelliste 431, Weisung P12-348, Nico 1a): sitzend auf Sofa, Sessel und Liegestuhl mit den Beinen lang
    auf dem Polster (Ober- und Unterschenkel waagrecht und gerade), der Ruecken an der Lehne; zurueckgelehnt
    neigt sich der Oberkoerper 18 Grad nach hinten (mit Spitzhut 0,278 der Figurhoehe hinter der Huefte, damit der Liegestuhl
    an der Wand der Wohnung zuruecklehnen kann), der Kopf bleibt gerade. Die Haende liegen auf den Oberschenkeln."""
    G = sk.global_()
    welt_drehen(G, sk.eltern, 'LeftArm', 2, -arme)
    welt_drehen(G, sk.eltern, 'RightArm', 2, arme)
    welt_drehen(G, sk.eltern, 'LeftArm', 0, -15 if zurueck else -5)
    welt_drehen(G, sk.eltern, 'RightArm', 0, -15 if zurueck else -5)
    welt_drehen(G, sk.eltern, 'LeftForeArm', 0, -25 if zurueck else -50)
    welt_drehen(G, sk.eltern, 'RightForeArm', 0, -25 if zurueck else -50)
    welt_drehen(G, sk.eltern, 'LeftForeArm', 1, -12)
    welt_drehen(G, sk.eltern, 'RightForeArm', 1, 12)
    welt_drehen(G, sk.eltern, 'LeftHand', 0, 15)
    welt_drehen(G, sk.eltern, 'RightHand', 0, 15)
    welt_drehen(G, sk.eltern, 'LeftUpLeg', 0, -97)
    welt_drehen(G, sk.eltern, 'RightUpLeg', 0, -97)
    welt_drehen(G, sk.eltern, 'LeftLeg', 0, 0)
    welt_drehen(G, sk.eltern, 'RightLeg', 0, 0)
    if zurueck:
        welt_drehen(G, sk.eltern, 'Spine', 0, -18)
        welt_drehen(G, sk.eltern, 'Neck', 0, 18)
    return G


def auf_polster(dreiecke, G, sitz):
    """A 1.3.1 (Sammelliste 431): Haltung mit langen Beinen senken: die tiefste Ecke des Gesaesses (bis 0,3 vor und hinter
    der Huefte) liegt auf Hoehe <sitz> (Einheiten des Modells, die Figur steht 3,77 hoch; 1,063 = 0,282 der Figurhoehe wie
    Figur.SitzUnten: das Gesaess liegt auf der Sitzflaeche des Spiels). Die Beine steigen leicht an und liegen darauf."""
    huefte = G['LeftUpLeg'][2][3] / 100.0
    d = sitz - min(p[1] for e, _ in dreiecke for p in e if abs(p[2] - huefte) < 0.3)
    return [(tuple((p[0], p[1] + d, p[2]) for p in e), f) for e, f in dreiecke]


def am_boden_kopf_fest(dreiecke, ruhe):
    """Welle A 0.93.0: Haltung auf den Boden stellen (tiefste Ecke wie die stehende Figur) und waagrecht so schieben, dass der
    Kopf (Dreiecke der Ruhehaltung ganz ueber 75 % der Hoehe) ueber derselben Stelle steht wie im Stehen. So bleibt die Figur
    logisch an ihrer Stelle, das Auge der Ich-Sicht sinkt nur senkrecht, und der Rest liegt hinter dem Kopf."""
    ys = [p[1] for e, _ in ruhe for p in e]
    unten, oben = min(ys), max(ys)
    grenze = unten + 0.75 * (oben - unten)
    kopf = [i for i, (e, _) in enumerate(ruhe) if all(p[1] > grenze for p in e)]
    def mitte(liste):
        pts = [p for i in kopf for p in liste[i][0]]
        return sum(p[0] for p in pts) / len(pts), sum(p[2] for p in pts) / len(pts)
    (rx, rz), (hx, hz) = mitte(ruhe), mitte(dreiecke)
    dy = unten - min(p[1] for e, _ in dreiecke for p in e)
    return [(tuple((p[0] + rx - hx, p[1] + dy, p[2] + rz - hz) for p in e), f) for e, f in dreiecke]


def auf_sitz(dreiecke, G, sitz):
    """Sitzende Figur senken: die Unterseite der Oberschenkel (Ecken zwischen Huefte und Knie) liegt auf
    Hoehe <sitz> (Einheiten des Modells, die Figur steht 3,77 hoch)."""
    huefte, hoehe = G['LeftUpLeg'][2][3] / 100.0, G['LeftUpLeg'][1][3] / 100.0
    knie = G['LeftLeg'][2][3] / 100.0
    # nur die Oberschenkel: zwischen Huefte und Knie und hoeher als die Fuesse (die haengen darunter)
    unten = min(p[1] for e, _ in dreiecke for p in e if huefte + 0.1 < p[2] < knie - 0.1 and p[1] > hoehe - 0.35)
    d = sitz - unten
    return [(tuple((p[0], p[1] + d, p[2]) for p in e), f) for e, f in dreiecke]


def eintrag_netz(wurzel):
    """Name des Modells, unter dem das Netz haengt."""
    obj = next(k for k in wurzel if k[0] == 'Objects')
    con = next(k for k in wurzel if k[0] == 'Connections')
    netz = next(k for k in obj[2] if k[0] == "Geometry" and k[1][2] == b"Mesh")
    namen = {k[1][0]: name(k) for k in obj[2] if k[0] == 'Model'}
    return next(namen[c[1][2]] for c in con[2] if c[1][0] == b'OO' and c[1][1] == netz[1][0])


def fbx_figur_haltung(z, pfad, haut_png, G):
    """Figur mit Haut nach Haltung G (Knochen -> Weltmatrix) -> Dreiecke (Y oben, Vorderseite +Z)."""
    wurzel = fbx_lesen(z.read(pfad))
    objekte = next(k for k in wurzel if k[0] == "Objects")
    netz = next(k for k in objekte[2] if k[0] == "Geometry" and k[1][2] == b"Mesh")
    ecken = _fbx_feld(netz, "Vertices")
    vielecke = _fbx_feld(netz, "PolygonVertexIndex")
    uv_knoten = _fbx_kind(netz, "LayerElementUV")
    uvs, uv_index = _fbx_feld(uv_knoten, "UV"), _fbx_feld(uv_knoten, "UVIndex")
    punkte = [tuple(ecken[i * 3:i * 3 + 3]) for i in range(len(ecken) // 3)]
    summe = [[0.0, 0.0, 0.0] for _ in punkte]
    gewicht = [0.0] * len(punkte)
    # Transform der Cluster ist in diesem Paket die Einheitsmatrix; das Netz liegt unter dem Modell
    # "characterMedium" (gedreht und x100), dessen Weltlage gilt
    netz_lage = Skelett(wurzel).global_()[eintrag_netz(wurzel)]
    for knochen, indizes, werte, _, TL in fbx_haut(wurzel):
        m = mul(G[knochen], mul(invers(TL), netz_lage))
        for i, g in zip(indizes, werte):
            q = anwenden(m, punkte[i])
            for a in range(3):
                summe[i][a] += q[a] * g
            gewicht[i] += g
    welt = [tuple(v / 100.0 / (gewicht[i] or 1.0) for v in summe[i]) for i in range(len(punkte))]
    breite, hoehe, pixel = png_lesen(z.read(haut_png))
    dreiecke, vieleck = [], []
    for nummer, wert in enumerate(vielecke):
        vieleck.append((wert if wert >= 0 else ~wert, nummer))
        if wert >= 0:
            continue
        u = sum(uvs[uv_index[n] * 2] for _, n in vieleck) / len(vieleck)
        v = sum(uvs[uv_index[n] * 2 + 1] for _, n in vieleck) / len(vieleck)
        u -= int(u // 1)
        v -= int(v // 1)
        farbe = pixel(int(u * breite), int((1 - v) * hoehe))
        for i in range(1, len(vieleck) - 1):
            dreiecke.append(((welt[vieleck[0][0]], welt[vieleck[i][0]], welt[vieleck[i + 1][0]]), farbe))
        vieleck = []
    return dreiecke


def bewegung_bilder(z, eintrag):
    """Bilder einer Bewegung: "lauf" aus Animations/run.fbx (Paket), "gehen" (eigene Gelenk-Bewegung), "sitzen"
    (ein Bild, Phase 9 W1), "sitzen_frei" (ein Bild, Sammelliste 351) oder seit A 0.93.0 (Sammelliste 352) "springen", "ducken",
    "kriechen", "sitzen_zurueck" (je ein Bild), seit A 0.98.0 (Sammelliste 395) "sitzen_zurueck2"."""
    bilder = eintrag["bilder"]
    modell = Skelett(fbx_lesen(z.read(eintrag["datei"])))
    erg = []
    if eintrag["bewegung"] in ("sitzen", "sitzen_frei"):
        G = (sitzen_haltung if eintrag["bewegung"] == "sitzen" else sitzen_frei_haltung)(modell, eintrag.get("arme", 72))
        return [auf_sitz(fbx_figur_haltung(z, eintrag["datei"], eintrag["haut"], G), G, eintrag["sitz"])]
    if eintrag["bewegung"] in ("robben", "robben_still"):
        # Welle A 1.7.0 (Sammelliste 447): Kriechen flach auf dem Bauch; "robben" = <bilder> Bilder einer ganzen Bewegung (rechter
        # Arm mit linkem Bein vor, dann umgekehrt), "robben_still" = ein Bild im Stand (beide Haende vorn auf dem Boden). Kopf
        # ueber der Stelle wie im Stehen (am_boden_kopf_fest), der Koerper liegt dahinter.
        figur = FigurNetz(z, eintrag["datei"], eintrag["haut"])
        ruhe = fbx_figur_haltung(z, eintrag["datei"], eintrag["haut"], modell.global_())
        phasen = [0.25] if eintrag["bewegung"] == "robben_still" else [b / bilder for b in range(bilder)]
        return [am_boden_kopf_fest(robben_bild(modell, figur, ph, eintrag.get("arme", 72), eintrag["bewegung"] == "robben"), ruhe)
                for ph in phasen]
    haltungen = {"springen": springen_haltung, "ducken": ducken_haltung, "kriechen": kriechen_haltung}
    if eintrag["bewegung"] in haltungen:
        # Welle A 0.93.0 (Sammelliste 352): je ein Bild, auf dem Boden, der Kopf ueber der Stelle wie im Stehen
        G = haltungen[eintrag["bewegung"]](modell, eintrag.get("arme", 72))
        ruhe = fbx_figur_haltung(z, eintrag["datei"], eintrag["haut"], modell.global_())
        return [am_boden_kopf_fest(fbx_figur_haltung(z, eintrag["datei"], eintrag["haut"], G), ruhe)]
    if eintrag["bewegung"] in ("sitzen_lang", "sitzen_lang_zurueck"):
        # A 1.3.1 (Sammelliste 431): Beine lang auf dem Polster, neue Modelle hinten angehaengt
        G = sitzen_lang_haltung(modell, eintrag.get("arme", 72), eintrag["bewegung"] == "sitzen_lang_zurueck")
        return [auf_polster(fbx_figur_haltung(z, eintrag["datei"], eintrag["haut"], G), G, eintrag["sitz"])]
    if eintrag["bewegung"] in ("sitzen_zurueck", "sitzen_zurueck2"):
        # A 0.98.0 (Sammelliste 395): "sitzen_zurueck2" = Haende auf den Oberschenkeln, neues Modell hinten angehaengt
        G = (sitzen_zurueck_haltung if eintrag["bewegung"] == "sitzen_zurueck" else sitzen_zurueck2_haltung)(modell, eintrag.get("arme", 72))
        return [auf_sitz(fbx_figur_haltung(z, eintrag["datei"], eintrag["haut"], G), G, eintrag["sitz"])]
    if eintrag["bewegung"] == "gehen":
        for b in range(bilder):
            erg.append(fbx_figur_haltung(z, eintrag["datei"], eintrag["haut"], gehen_haltung(modell, b / bilder, eintrag.get("arme", 72))))
        return erg
    anim = Skelett(fbx_lesen(z.read(eintrag["animation"])))
    ende = eintrag["ende"]
    for b in range(bilder):
        G = anim.global_(t=ende * b // bilder)
        erg.append(fbx_figur_haltung(z, eintrag["datei"], eintrag["haut"], G))
    return erg


UNTEN_SPAREN = 0.16  # Hoehe im Modell, bis zu der Flaechen nach unten wegfallen (Wagenboden der Autos 0,15 bis 0,2)
RAD_RASTER = 15.0    # Grad zwischen den Ecken der Raeder im Car Kit (24 Ecken)


class _ZipMitErsatz:
    """Liest aus dem ZIP, nur die Datei pfad mit dem Inhalt text (fuer sparen_raeder12)."""

    def __init__(self, z, pfad, text):
        self.z, self.pfad, self.text = z, pfad, text

    def read(self, name):
        return self.text.encode("utf-8") if name == self.pfad else self.z.read(name)


def _raeder_auf_12(text):
    """Ecken der Gruppen "wheel..." auf jede zweite Stelle des 15-Grad-Rasters um ihre Radmitte (Y/Z-Ebene)."""
    zeilen = text.splitlines()
    ecken, gruppe, rad = [], None, {}
    for zeile in zeilen:
        teile = zeile.split()
        if not teile:
            continue
        if teile[0] == "v":
            ecken.append([float(w) for w in teile[1:4]])
        elif teile[0] in ("g", "o"):
            gruppe = " ".join(teile[1:])
        elif teile[0] == "f" and gruppe and gruppe.startswith("wheel"):
            rad.setdefault(gruppe, set()).update(int(e.split("/")[0]) - 1 for e in teile[1:])
    neu = [list(e) for e in ecken]
    for name in sorted(rad):
        nummern = sorted(rad[name])
        ys = [ecken[i][1] for i in nummern]
        zs = [ecken[i][2] for i in nummern]
        my, mz = (max(ys) + min(ys)) / 2, (max(zs) + min(zs)) / 2
        for i in nummern:
            y, z = ecken[i][1] - my, ecken[i][2] - mz
            r = math.hypot(y, z)
            if r < 1e-6:
                continue
            k = math.floor(math.degrees(math.atan2(y, z)) / RAD_RASTER + 0.5 + 1e-9)
            if k % 2:
                k -= 1
            w = math.radians(k * RAD_RASTER)
            neu[i][1], neu[i][2] = my + r * math.sin(w), mz + r * math.cos(w)
    aus, nr = [], 0
    for zeile in zeilen:
        teile = zeile.split()
        if teile and teile[0] == "v":
            aus.append("v %.6f %.6f %.6f" % tuple(neu[nr]))
            nr += 1
        else:
            aus.append(zeile)
    return "\n".join(aus)


def sparen_raeder12(z, pfad):
    """Gespartes Auto (Regel oben im Kopf): Raeder mit 12 Ecken, keine Flaechen nach unten unter dem Boden, keine
    Dreiecke ohne Flaeche."""
    dreiecke = obj_wandeln(_ZipMitErsatz(z, pfad, _raeder_auf_12(z.read(pfad).decode("utf-8", "replace"))), pfad)
    aus = []
    for d in dreiecke:
        # mit den Werten, die in modelle.bin stehen (float32)
        a, b, c = (struct.unpack("<3f", struct.pack("<3f", *p)) for p in d[0])
        u = [b[i] - a[i] for i in range(3)]
        w = [c[i] - a[i] for i in range(3)]
        n = (u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0])
        laenge = math.sqrt(sum(x * x for x in n))
        if len({tuple(round(k, 6) for k in p) for p in d[0]}) < 3 or laenge < 2e-7:
            continue
        if n[1] / laenge < -0.9 and max(p[1] for p in d[0]) <= UNTEN_SPAREN:
            continue
        aus.append(d)
    return aus


TANNE_ABSTAND = 0.02  # Modell-Einheiten (Tanne 2,3 hoch): Unterseite so weit unter die gruene Flaeche


def _normale(ecken):
    a, b, c = ecken
    u = [b[i] - a[i] for i in range(3)]
    w = [c[i] - a[i] for i in range(3)]
    n = (u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0])
    laenge = math.sqrt(sum(x * x for x in n))
    return tuple(x / laenge for x in n) if laenge > 0 else (0.0, 0.0, 0.0)


def reparieren_tanne(z, pfad):
    """Reparierte Tanne (Regel oben im Kopf): doppelte Dreiecke weg, Unterseiten unter die Oberseite schieben."""
    gesehen, dreiecke = set(), []
    for d in obj_wandeln(z, pfad):
        if d in gesehen:
            continue
        gesehen.add(d)
        dreiecke.append(d)
    ebene = {}
    for i, d in enumerate(dreiecke):
        ebene.setdefault(frozenset(tuple(round(k, 5) for k in p) for p in d[0]), []).append(i)
    aus = []
    for i, d in enumerate(dreiecke):
        n = _normale(d[0])
        gegen = [j for j in ebene[frozenset(tuple(round(k, 5) for k in p) for p in d[0])]
                 if j != i and sum(a * b for a, b in zip(n, _normale(dreiecke[j][0]))) < -0.99]
        if gegen and n[1] < 0:
            d = (tuple(tuple(p[k] + n[k] * TANNE_ABSTAND for k in range(3)) for p in d[0]),) + tuple(d[1:])
        aus.append(d)
    return aus


def gedreht(dreiecke, grad):
    """Um die Hochachse drehen (nur 180: x und z spiegeln, Umlaufsinn bleibt)."""
    if grad % 360 == 0:
        return dreiecke
    if grad % 360 != 180:
        raise ValueError("drehen: nur 180 Grad")
    return [(tuple((-p[0], p[1], -p[2]) for p in d[0]),) + tuple(d[1:]) for d in dreiecke]


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        return 2
    quelle = sys.argv[1]
    aus = sys.argv[2] if len(sys.argv) > 2 else os.path.join(REPO, "inhalte_csharp", "grafik")
    with open(os.path.join(HIER, "auswahl.json"), encoding="utf-8") as f:
        auswahl = json.load(f)
    bin_teile = [b"FLGM", struct.pack("<II", VERSION, len(auswahl["modelle"]))]
    liste = []
    ausgabe = []
    zips = {}
    for eintrag in auswahl["modelle"]:
        if eintrag.get("erzeugt") == "bus":
            # A 0.61.0 (Weisung P12-171): Bus aus Kaesten und den Raedern des Lieferwagens (bus_modell.py)
            sys.path.insert(0, HIER)
            import bus_modell
            van = next(d for e, n, d in ausgabe if n == "car-van")
            ausgabe.append((eintrag, eintrag["name"], bus_modell.bus(van)))
            continue
        if eintrag.get("erzeugt") == "fest":
            # A 1.38.0 (Weisungen P12-528/530/531): eigene Formen der Fest-Deko (fest_formen.py), kein Paket
            sys.path.insert(0, HIER)
            import fest_formen
            ausgabe.append((eintrag, eintrag["name"], fest_formen.form(eintrag["name"])))
            continue
        paket = auswahl["pakete"][eintrag["paket"]]
        if paket["zip"] not in zips:
            zips[paket["zip"]] = zipfile.ZipFile(os.path.join(quelle, paket["zip"]))
        z = zips[paket["zip"]]
        if "teile" in eintrag:
            # Phase 8 W5 (Kaufhaus, Weisung P8-8c): aus Bauteilen zusammengesetzt (Modular Buildings), je Teil Versatz x, y, z
            dreiecke = []
            for teil in eintrag["teile"]:
                dx, dy, dz = teil["v"]
                for d in gedreht(obj_wandeln(z, teil["datei"], eintrag.get("atlas")), teil.get("drehen", 0)):
                    dreiecke.append((tuple((q[0] + dx, q[1] + dy, q[2] + dz) for q in d[0]),) + tuple(d[1:]))
        elif "bewegung" in eintrag:
            # Phase 8 W7: je Bild ein eigenes Modell name00, name01, ...
            for nr, dreiecke in enumerate(bewegung_bilder(z, eintrag)):
                ausgabe.append((eintrag, "%s%02d" % (eintrag["name"], nr), dreiecke))
            continue
        elif eintrag.get("sparen") == "raeder12":
            dreiecke = sparen_raeder12(z, eintrag["datei"])
        elif eintrag.get("sparen") == "tanne":
            dreiecke = reparieren_tanne(z, eintrag["datei"])
        elif eintrag["datei"].endswith(".fbx"):
            dreiecke = fbx_figur(z, eintrag["datei"], eintrag["haut"], eintrag.get("arme", 0))
        else:
            dreiecke = obj_wandeln(z, eintrag["datei"], eintrag.get("atlas"))
        ausgabe.append((eintrag, eintrag["name"], gedreht(dreiecke, eintrag.get("drehen", 0))))
    bin_teile[1] = struct.pack("<II", VERSION, len(ausgabe))
    for eintrag, modellname, dreiecke in ausgabe:
        name = modellname.encode("utf-8")
        bin_teile.append(struct.pack("<H", len(name)) + name + struct.pack("<I", len(dreiecke)))
        alle = [p for d in dreiecke for p in d[0]]
        for dreieck in dreiecke:
            bin_teile.append(dreieck_bytes(dreieck))
        liste.append({
            "name": modellname, "paket": eintrag["paket"], "datei": eintrag["datei"], "atlas": eintrag.get("atlas") or eintrag.get("haut"), "dreiecke": len(dreiecke),
            "min": [round(min(p[i] for p in alle), 4) for i in range(3)],
            "max": [round(max(p[i] for p in alle), 4) for i in range(3)],
        })
    daten = b"".join(bin_teile)
    os.makedirs(aus, exist_ok=True)
    with open(os.path.join(aus, "modelle.bin"), "wb") as f:
        f.write(daten)
    index = {
        "_hinweis": "Erzeugt von werkzeuge/grafik/wandle_modelle.py aus den CC0-Paketen (Fi-Austausch anlagen/grafik_cc0). Nicht von Hand aendern.",
        "pakete": {k: {"zip": v["zip"], "sha256": v["sha256"], "quelle": v["quelle"], "lizenz": "CC0 1.0"} for k, v in auswahl["pakete"].items()},
        "sha256": hashlib.sha256(daten).hexdigest(),
        "bytes": len(daten),
        "modelle": liste,
    }
    with open(os.path.join(aus, "modelle.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(index, f, ensure_ascii=False, indent=1)
        f.write("\n")
    for zip_ in zips.values():
        zip_.close()
    print("modelle.bin: %d Modelle, %d Bytes, SHA-256 %s" % (len(liste), len(daten), index["sha256"]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
