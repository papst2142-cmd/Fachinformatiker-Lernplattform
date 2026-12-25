#!/usr/bin/env python3
"""A 1.58.3 Rueckschritt-Bilderprobe (Kurzplan Meldung P3-15, Chat P12-842 Frage 4 = a): vergleicht die Bilder zweier Laeufe von
werkzeuge/godot/bilderprobe.sh Bildpunkt fuer Bildpunkt (ohne Fremdbibliothek: PNG lesen und schreiben mit zlib).

  python3 -I werkzeuge/godot/bilderprobe.py vergleich <alt> <neu> <ziel>     Bericht ziel/bericht.txt, je Abweichung ziel/<lauf>/<bild>.png
                                                                              (alt | neu | Unterschied rot); Rueckgabe 0 (Hinweis, kein Tor)
  python3 -I werkzeuge/godot/bilderprobe.py gegenprobe <ordner>               Satz "gegenprobe": zwei gleiche Laeufe bildgleich, die Gegenprobe
                                                                              (ohne Autos und Festgestalten) weicht ab; sonst Rueckgabe 1
  python3 -I werkzeuge/godot/bilderprobe.py werkzeug <spiel> <werkzeug> <gegenprobe> <ziel>
                                                                              S 0.82.0 (Weisung P12-959): Ansicht des Werkzeugs gleich dem Spiel
                                                                              (--nur-stadt): jedes Bild 0 Bildpunkte verschieden, die Gegenprobe
                                                                              (Kamera 1 cm versetzt) weicht in jedem Bild ab; sonst Rueckgabe 1 (Tor)
  python3 -I werkzeuge/godot/bilderprobe.py durchsicht <neu> <discard> <ohne> <ziel>
                                                                              A 1.67.9 (Weisung GU-45br): Durchsicht ohne discard bildgleich zum
                                                                              Weg bis A 1.67.8 (--durch-discard): jedes Bild 0 Bildpunkte verschieden;
                                                                              Gegenprobe ohne Durchsicht: genau die Bilder mit durchsichtigem Haus
                                                                              ("durch <n>" im Protokoll, n > 0) weichen ab; sonst Rueckgabe 1 (Tor)
  python3 -I werkzeuge/godot/bilderprobe.py liste <bilderprobe.txt>           Uhr in Spielminuten: Name _tag 7:00-19:59, _nacht ab 20:00
  python3 -I werkzeuge/godot/bilderprobe.py selbsttest                        feste Faelle mit Gegenprobe (auch die echte Liste)
"""
import os
import struct
import sys
import tempfile
import zlib


def png_lesen(pfad):
    """(breite, hoehe, zeilen) mit zeilen = Liste von bytes je Zeile als RGB (8 Bit, RGB oder RGBA, ohne Zeilensprung)."""
    with open(pfad, "rb") as f:
        daten = f.read()
    if daten[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError("kein PNG: " + pfad)
    pos, idat, kopf = 8, [], None
    while pos < len(daten):
        laenge, art = struct.unpack(">I4s", daten[pos:pos + 8])
        inhalt = daten[pos + 8:pos + 8 + laenge]
        if art == b"IHDR":
            kopf = struct.unpack(">IIBBBBB", inhalt)
        elif art == b"IDAT":
            idat.append(inhalt)
        elif art == b"IEND":
            break
        pos += 12 + laenge
    breite, hoehe, tiefe, farbe, _, _, sprung = kopf
    if tiefe != 8 or farbe not in (2, 6) or sprung != 0:
        raise ValueError("PNG-Art nicht unterstuetzt (%d Bit, Farbe %d, Sprung %d): %s" % (tiefe, farbe, sprung, pfad))
    bpp = 3 if farbe == 2 else 4
    roh = zlib.decompress(b"".join(idat))
    stride = breite * bpp
    zeilen, vorher, i = [], bytearray(stride), 0
    for _ in range(hoehe):
        filt = roh[i]
        z = bytearray(roh[i + 1:i + 1 + stride])
        i += 1 + stride
        if filt == 1:
            for x in range(bpp, stride):
                z[x] = (z[x] + z[x - bpp]) & 255
        elif filt == 2:
            for x in range(stride):
                z[x] = (z[x] + vorher[x]) & 255
        elif filt == 3:
            for x in range(stride):
                z[x] = (z[x] + ((z[x - bpp] if x >= bpp else 0) + vorher[x]) // 2) & 255
        elif filt == 4:
            for x in range(stride):
                a = z[x - bpp] if x >= bpp else 0
                b = vorher[x]
                c = vorher[x - bpp] if x >= bpp else 0
                p = a + b - c
                pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                z[x] = (z[x] + (a if pa <= pb and pa <= pc else (b if pb <= pc else c))) & 255
        elif filt != 0:
            raise ValueError("PNG-Filter %d unbekannt: %s" % (filt, pfad))
        vorher = z
        if bpp == 4:
            z = bytearray(b for k in range(0, stride, 4) for b in z[k:k + 3])
        zeilen.append(bytes(z))
    return breite, hoehe, zeilen


def png_schreiben(pfad, breite, hoehe, zeilen):
    def stueck(art, inhalt):
        return struct.pack(">I", len(inhalt)) + art + inhalt + struct.pack(">I", zlib.crc32(art + inhalt) & 0xFFFFFFFF)
    roh = b"".join(b"\x00" + z for z in zeilen)
    with open(pfad, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + stueck(b"IHDR", struct.pack(">IIBBBBB", breite, hoehe, 8, 2, 0, 0, 0))
                + stueck(b"IDAT", zlib.compress(roh, 6)) + stueck(b"IEND", b""))


def unterschied(a, b):
    """Zahl der verschiedenen Bildpunkte (verschiedene Groesse = alle)."""
    if a[0] != b[0] or a[1] != b[1]:
        return max(a[0] * a[1], b[0] * b[1])
    n = 0
    for za, zb in zip(a[2], b[2]):
        if za != zb:
            for x in range(0, len(za), 3):
                if za[x:x + 3] != zb[x:x + 3]:
                    n += 1
    return n


def vergleichsbild(pfad, a, b):
    """alt | neu | Unterschied (rot, sonst abgedunkeltes neues Bild), auf halbe Groesse."""
    w, h = a[0] // 2, a[1] // 2
    zeilen = []
    for y in range(h):
        za, zb = a[2][y * 2], b[2][y * 2]
        links = bytearray(za[k] for x in range(w) for k in range(x * 6, x * 6 + 3))
        mitte = bytearray(zb[k] for x in range(w) for k in range(x * 6, x * 6 + 3))
        rechts = bytearray()
        for x in range(w):
            pa, pb = za[x * 6:x * 6 + 3], zb[x * 6:x * 6 + 3]
            rechts += b"\xff\x00\x00" if pa != pb else bytes(v // 3 for v in pb)
        zeilen.append(bytes(links + mitte + rechts))
    png_schreiben(pfad, w * 3, h, zeilen)


def laeufe(ordner):
    return sorted(d for d in os.listdir(ordner) if os.path.isfile(os.path.join(ordner, d, "bilder.txt")))


def bilder(ordner, lauf):
    with open(os.path.join(ordner, lauf, "bilder.txt"), encoding="utf-8") as f:
        return [z.strip() for z in f if z.strip()]


def vergleich(alt, neu, ziel):
    os.makedirs(ziel, exist_ok=True)
    zeilen, abweichend, gleich, fehlen = [], 0, 0, 0
    alle_alt = set(laeufe(alt)) if os.path.isdir(alt) else set()
    for lauf in laeufe(neu):
        for bild in bilder(neu, lauf):
            pn = os.path.join(neu, lauf, bild)
            pa = os.path.join(alt, lauf, bild)
            if lauf not in alle_alt or not os.path.exists(pa):
                fehlen += 1
                zeilen.append("NEU (keine Vorversion) %s/%s" % (lauf, bild))
                continue
            a, b = png_lesen(pa), png_lesen(pn)
            n = unterschied(a, b)
            if n == 0:
                gleich += 1
                continue
            abweichend += 1
            os.makedirs(os.path.join(ziel, lauf), exist_ok=True)
            if a[0] == b[0] and a[1] == b[1]:
                vergleichsbild(os.path.join(ziel, lauf, bild), a, b)
            zeilen.append("ABWEICHUNG %s/%s: %d Bildpunkte (%.2f %%)" % (lauf, bild, n, 100.0 * n / (b[0] * b[1])))
    for lauf in sorted(alle_alt - set(laeufe(neu))):
        zeilen.append("FEHLT im neuen Lauf: %s" % lauf)
    kopf = "Bilderprobe: %d gleich, %d abweichend, %d ohne Vorversion" % (gleich, abweichend, fehlen)
    with open(os.path.join(ziel, "bericht.txt"), "w", encoding="utf-8") as f:
        f.write(kopf + "\n" + "\n".join(zeilen) + "\n")
    print(kopf)
    for z in zeilen:
        print("  " + z)
    return gleich, abweichend, fehlen


def werkzeug(spiel, werkzeug_, gegen, ziel):
    """S 0.82.0 (Weisung P12-959, Abnahmesatz "Bildflaeche: 0 Bildpunkte verschieden"): Tor des Bildvergleichs Werkzeug = Spiel."""
    n = sum(len(bilder(spiel, lauf)) for lauf in laeufe(spiel)) if os.path.isdir(spiel) else 0
    print("== Werkzeug gegen Spiel")
    gleich, abweichend, fehlen = vergleich(spiel, werkzeug_, os.path.join(ziel, "vergleich"))
    print("== Gegenprobe (Werkzeug-Kamera 1 cm versetzt)")
    g_gleich, g_abweichend, g_fehlen = vergleich(spiel, gegen, os.path.join(ziel, "gegenprobe"))
    funde = []
    if n == 0:
        funde.append("keine Bilder des Spiels")
    if gleich != n or abweichend or fehlen:
        funde.append("Werkzeug: %d von %d Bildern gleich, %d abweichend, %d ohne Spielbild" % (gleich, n, abweichend, fehlen))
    if g_abweichend != n or g_gleich or g_fehlen:
        funde.append("Gegenprobe nicht erkannt: %d von %d Bildern abweichend" % (g_abweichend, n))
    for f in funde:
        print("FEHLER: " + f)
    if not funde:
        print("WERKZEUG GLEICH SPIEL: %d Bilder, 0 Bildpunkte verschieden; Gegenprobe %d abweichend" % (n, g_abweichend))
    return 1 if funde else 0


def durch_bilder(ordner):
    """Bilder mit durchsichtigem Haus je Lauf (Zeilen "BILDERPROBE <bild> durch <n>" mit n > 0 im godot.log des Laufs)."""
    mit = set()
    for lauf in laeufe(ordner):
        with open(os.path.join(ordner, lauf, "godot.log"), encoding="utf-8", errors="replace") as f:
            for z in f:
                t = z.split()
                if len(t) >= 4 and t[0] == "BILDERPROBE" and t[2] == "durch" and t[3].isdigit() and int(t[3]) > 0:
                    mit.add((lauf, t[1]))
    return mit


def durchsicht(neu, discard, ohne, ziel):
    """A 1.67.9 (Weisung GU-45br, Abnahmesatz "Durchsicht sieht gleich aus"): Tor des Bildvergleichs ohne discard = mit discard."""
    n = sum(len(bilder(neu, lauf)) for lauf in laeufe(neu)) if os.path.isdir(neu) else 0
    mit = durch_bilder(neu) if n else set()
    print("== Durchsicht ohne discard gegen den Weg bis A 1.67.8 (discard)")
    gleich, abweichend, fehlen = vergleich(discard, neu, os.path.join(ziel, "vergleich"))
    print("== Gegenprobe (ohne Durchsicht)")
    _, g_abweichend, g_fehlen = vergleich(ohne, neu, os.path.join(ziel, "gegenprobe"))
    funde = []
    if n == 0 or not mit:
        funde.append("keine Bilder (%d) oder kein Bild mit durchsichtigem Haus (%d)" % (n, len(mit)))
    if gleich != n or abweichend or fehlen:
        funde.append("ohne discard: %d von %d Bildern gleich, %d abweichend, %d ohne Vergleichsbild" % (gleich, n, abweichend, fehlen))
    if g_abweichend != len(mit) or g_fehlen:
        funde.append("Gegenprobe: %d Bilder abweichend, aber %d Bilder mit durchsichtigem Haus" % (g_abweichend, len(mit)))
    for f in funde:
        print("FEHLER: " + f)
    if not funde:
        print("DURCHSICHT GLEICH: %d Bilder, 0 Bildpunkte verschieden (%d mit durchsichtigem Haus); Gegenprobe %d abweichend" % (n, len(mit), g_abweichend))
    return 1 if funde else 0


def liste_funde(pfad):
    """Uhr (Feld 8) in Spielminuten wie Tageslicht.FesteUhr: Name _tag 420..1199, _nacht 1200..1439 (Lehre A 1.58.3: 12 war 00:12)."""
    funde = []
    with open(pfad, encoding="utf-8") as f:
        for nr, z in enumerate(f, 1):
            z = z.strip()
            if not z or z.startswith("#"):
                continue
            t = z.split()
            if len(t) < 8 or not t[7].isdigit():
                funde.append("Zeile %d: keine Uhr in Feld 8" % nr)
                continue
            uhr = int(t[7])
            if t[0].endswith("_tag") and not 420 <= uhr < 1200:
                funde.append("Zeile %d: %s ist Tag, Uhr %d ist nicht 7:00-19:59 (Spielminuten)" % (nr, t[0], uhr))
            elif t[0].endswith("_nacht") and not 1200 <= uhr < 1440:
                funde.append("Zeile %d: %s ist Nacht, Uhr %d ist nicht 20:00-23:59 (Spielminuten)" % (nr, t[0], uhr))
    return funde


def gegenprobe(ordner):
    basis = "weihnachten_winter_mittel"
    funde = []
    if not os.path.isdir(os.path.join(ordner, basis)):
        print("FEHLER: Lauf %s fehlt" % basis)
        return 1
    soll = len(bilder(ordner, basis))
    namen = bilder(ordner, basis)
    gleich_tn = [b for b in namen if b.endswith("_tag.png") and b.replace("_tag.png", "_nacht.png") in namen
                 and unterschied(png_lesen(os.path.join(ordner, basis, b)),
                                 png_lesen(os.path.join(ordner, basis, b.replace("_tag.png", "_nacht.png")))) == 0]
    if gleich_tn:
        funde.append("Tag und Nacht bildgleich (Uhr wirkt nicht): %s" % ", ".join(gleich_tn))
    for lauf, muss_gleich in ((basis + "_nochmal", True), (basis + "_gegenprobe", False)):
        if not os.path.isfile(os.path.join(ordner, lauf, "bilder.txt")) or len(bilder(ordner, lauf)) != soll:
            funde.append("Lauf %s fehlt oder hat nicht %d Bilder" % (lauf, soll))
            continue
        anders = [b for b in bilder(ordner, basis)
                  if unterschied(png_lesen(os.path.join(ordner, basis, b)), png_lesen(os.path.join(ordner, lauf, b))) > 0]
        if muss_gleich and anders:
            funde.append("zweiter Lauf nicht bildgleich (nicht wiederholbar): %s" % ", ".join(anders))
        if not muss_gleich and not anders:
            funde.append("Gegenprobe ohne Autos und Festgestalten zeigt keine Abweichung")
        print("%s: %d von %d Bildern abweichend%s" % (lauf, len(anders), soll, "" if muss_gleich else " (" + ", ".join(anders) + ")"))
    # GU-45v: das Einfaerben gewaehlter Fassaden darf ohne gefaerbtes Haus kein Bild aendern (vorher aenderte es Laub und Tannen)
    basis = "kein_sommer_mittel"
    namen = bilder(ordner, basis) if os.path.isdir(os.path.join(ordner, basis)) else []
    ohne = basis + "_ohne_fassade"
    if len(namen) != soll or not os.path.isdir(os.path.join(ordner, ohne)) or bilder(ordner, ohne) != namen:
        funde.append("Laeufe %s und %s fehlen oder haben nicht %d Bilder" % (basis, ohne, soll))
    else:
        anders = [b for b in namen if unterschied(png_lesen(os.path.join(ordner, basis, b)), png_lesen(os.path.join(ordner, ohne, b))) > 0]
        print("%s: %d von %d Bildern abweichend" % (ohne, len(anders), soll))
        if anders:
            funde.append("Fassadenfarbe aendert Bilder ohne gefaerbtes Haus (Baeume?): %s" % ", ".join(anders))
    for z in funde:
        print("FEHLER: " + z)
    if not funde:
        print("Gegenprobe Bilderprobe: wiederholbar (%d Bilder gleich), Gegenprobe erkannt" % soll)
    return 1 if funde else 0


def selbsttest():
    funde = []
    with tempfile.TemporaryDirectory() as t:
        def bild(pfad, farbe, punkt=None):
            zeilen = []
            for y in range(4):
                z = bytearray(farbe * 4)
                if punkt == y:
                    z[0:3] = b"\x00\xff\x00"
                zeilen.append(bytes(z))
            os.makedirs(os.path.dirname(pfad), exist_ok=True)
            png_schreiben(pfad, 4, 4, zeilen)
        for wurzel, punkt in (("alt", None), ("neu", 2)):
            bild(os.path.join(t, wurzel, "l", "a.png"), b"\x10\x20\x30")
            bild(os.path.join(t, wurzel, "l", "b.png"), b"\x10\x20\x30", punkt)
            with open(os.path.join(t, wurzel, "l", "bilder.txt"), "w") as f:
                f.write("a.png\nb.png\n")
        if png_lesen(os.path.join(t, "alt", "l", "a.png"))[2][0] != b"\x10\x20\x30" * 4:
            funde.append("PNG lesen/schreiben nicht gleich")
        gleich, anders, fehlen = vergleich(os.path.join(t, "alt"), os.path.join(t, "neu"), os.path.join(t, "z"))
        if (gleich, anders, fehlen) != (1, 1, 0):
            funde.append("Vergleich %s statt (1, 1, 0)" % ((gleich, anders, fehlen),))
        # Gegenprobe: gleiche Ordner = keine Abweichung; leere Vorversion = alles neu
        if vergleich(os.path.join(t, "alt"), os.path.join(t, "alt"), os.path.join(t, "z2")) != (2, 0, 0):
            funde.append("gleiche Ordner zeigen eine Abweichung")
        if vergleich(os.path.join(t, "fehlt"), os.path.join(t, "neu"), os.path.join(t, "z3")) != (0, 0, 2):
            funde.append("ohne Vorversion nicht alles neu")
        # Filter 1-4 (Godot speichert gefiltert): Zeile mit Filter 2 (oben) muss gleich gelesen werden
        roh = b"\x00" + bytes([1, 2, 3, 4, 5, 6]) + b"\x02" + bytes([1, 1, 1, 1, 1, 1])
        p = os.path.join(t, "f.png")
        with open(p, "wb") as f:
            def stueck(art, inhalt):
                return struct.pack(">I", len(inhalt)) + art + inhalt + struct.pack(">I", zlib.crc32(art + inhalt) & 0xFFFFFFFF)
            f.write(b"\x89PNG\r\n\x1a\n" + stueck(b"IHDR", struct.pack(">IIBBBBB", 2, 2, 8, 2, 0, 0, 0)) + stueck(b"IDAT", zlib.compress(roh)) + stueck(b"IEND", b""))
        if png_lesen(p)[2][1] != bytes([2, 3, 4, 5, 6, 7]):
            funde.append("Filter 2 falsch gelesen")
    # Listenpruefung: Gegenprobe mit Stunden statt Minuten, dann die echte Liste
    with tempfile.TemporaryDirectory() as t:
        p = os.path.join(t, "l.txt")
        with open(p, "w", encoding="utf-8") as f:
            f.write("# k\na_tag xz 0 0 0 8 20 12\na_nacht xz 0 0 0 8 20 22\nb_tag xz 0 0 0 8 20 720\nb_nacht xz 0 0 0 8 20 1320\n")
        if len(liste_funde(p)) != 2:
            funde.append("Liste mit Stunden statt Minuten nicht erkannt")
    echt = os.path.join(os.path.dirname(os.path.abspath(__file__)), "bilderprobe.txt")
    funde += ["echte Liste: " + z for z in liste_funde(echt)]
    for z in funde:
        print("FEHLER: Selbsttest Bilderprobe: " + z)
    if not funde:
        print("Selbsttest Bilderprobe: PNG, Vergleich, Gegenproben, Uhr der Liste gruen")
    return 1 if funde else 0


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[:1] == ["vergleich"] and len(a) == 4:
        vergleich(a[1], a[2], a[3])
        sys.exit(0)
    if a[:1] == ["gegenprobe"] and len(a) == 2:
        sys.exit(gegenprobe(a[1]))
    if a[:1] == ["werkzeug"] and len(a) == 5:
        sys.exit(werkzeug(a[1], a[2], a[3], a[4]))
    if a[:1] == ["durchsicht"] and len(a) == 5:
        sys.exit(durchsicht(a[1], a[2], a[3], a[4]))
    if a[:1] == ["liste"] and len(a) == 2:
        f = liste_funde(a[1])
        for z in f:
            print("FEHLER: " + z)
        sys.exit(1 if f else 0)
    if a[:1] == ["selbsttest"]:
        sys.exit(selbsttest())
    print(__doc__)
    sys.exit(2)
