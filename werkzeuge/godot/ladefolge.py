#!/usr/bin/env python3
"""A 1.58.4 (Weisung P12-863 Punkt 2): Bildfolge des Ladens pruefen.

Nico am Lenovo: "Er soll zuerst komplett fertig laden, bis zu dem Menue, wo ich meinen Spielstand auswaehle, und dann erst das
Spiel anzeigen." Die Bilder (ladefolge_<nr>.png, Zeiten in zeiten.txt: "<datei> <uhr vor der Aufnahme> <uhr danach>", UTC
HH:MM:SS.mmm) werden gegen die Zeilen "LADEFOLGE ..." des Godot-Protokolls gelegt. Gruen, wenn jedes Bild, das ganz vor
"menue_gezeichnet" (ohne Spielstand: "fertig") aufgenommen wurde, nur das Startbild zeigt (Rand des Bilds in der Farbe des
Startbilds; schwarz = kein Fenster zwischen zwei Prozessen zaehlt nicht als Spiel), es mindestens zwei solche Bilder gibt und bis dahin keine Zeile "eingabe=ja" steht. Gegenprobe (--ladefolge-alt)
muss rot sein (die Stadt ist vor dem Menue zu sehen).
A 1.59.1 (P12-875): gezaehlt werden nur Bilder ab dem Start des Spielprozesses der Runde (Zeile "LPSPIEL : spiel_start" im
Protokoll; im einen Programm, GU-45cp Frage 2 a: Zeile "LADEFOLGE spiel_start ... uhr=" der Stadt im selben Prozess); Bilder, deren Aufnahme davor begann, zeigen noch die App ("App (vor dem Spielstart)" bzw. "am Spielstart",
wie Bilder "an der Grenze" zum Menue nicht gezaehlt; godot_spiel 54: Bild 20 hochkant = App, Aufnahme -11,76..-10,82 s,
Start -11,23 s). Fehlt die Zeile, ist das Ergebnis rot.
A 1.69.0 (EE-W60 B): mit den Zeilen "LADEZEICHNUNG" (je gezeichnetem Bild der App, Godot frame_post_draw) steht bei jedem Bild, was die
App waehrend der Aufnahme gezeichnet hat, und bei einem roten Bild die Zeile "URSACHE <bild>: App|Aufnahme" (nur Beleg, Urteil gleich).
    ladefolge.py <bildordner> <protokoll> [--gegenprobe]
"""
import re
import struct
import sys
import zlib
from pathlib import Path

GRUND = (18, 9, 36)   # application/boot_splash/bg_color = Color(0.0706, 0.0353, 0.1412)
NAH = 8
STARTBILD_ANTEIL = 0.98   # das Menue der Spielstand-Wahl hat fast dieselbe Grundfarbe (Rand dort 0,86)


def png_lesen(pfad):
    """Kleiner PNG-Leser (8 Bit, RGB oder RGBA, ohne Zeilensprung), ohne Fremdbibliothek."""
    d = Path(pfad).read_bytes()
    if d[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError("kein PNG: " + str(pfad))
    i, roh, kopf = 8, b"", None
    while i < len(d):
        n, art = struct.unpack(">I4s", d[i:i + 8])
        teil = d[i + 8:i + 8 + n]
        if art == b"IHDR":
            kopf = struct.unpack(">IIBBBBB", teil)
        elif art == b"IDAT":
            roh += teil
        i += 12 + n
    b, h, tiefe, farbe, _, _, sprung = kopf
    if tiefe != 8 or farbe not in (2, 6) or sprung:
        raise ValueError(f"PNG-Art nicht unterstuetzt: Tiefe {tiefe}, Farbe {farbe}, Sprung {sprung}")
    k = 3 if farbe == 2 else 4
    daten = zlib.decompress(roh)
    zeile = b * k
    bild, vorher, p = [], bytearray(zeile), 0
    for _ in range(h):
        f = daten[p]
        z = bytearray(daten[p + 1:p + 1 + zeile])
        p += 1 + zeile
        for x in range(zeile):
            a = z[x - k] if x >= k else 0
            o = vorher[x]
            c = vorher[x - k] if x >= k else 0
            if f == 1:
                z[x] = (z[x] + a) & 255
            elif f == 2:
                z[x] = (z[x] + o) & 255
            elif f == 3:
                z[x] = (z[x] + ((a + o) >> 1)) & 255
            elif f == 4:
                pa, pb, pc = abs(o - c), abs(a - c), abs(a + o - 2 * c)
                z[x] = (z[x] + (a if pa <= pb and pa <= pc else o if pb <= pc else c)) & 255
        bild.append(bytes(z))
        vorher = z
    return b, h, k, bild


def rand_anteile(pfad):
    """Anteile der Randpunkte (aeusseres Zehntel, jeder 4. Punkt) in der Farbe des Startbilds und schwarz (kein Fenster, z. B.
    zwischen zwei Prozessen der Grafikweg-Messung)."""
    b, h, k, bild = png_lesen(pfad)
    rand_x, rand_y = max(1, b // 10), max(1, h // 10)
    gleich = schwarz = alle = 0
    haeufig = {}
    for y in range(0, h, 4):
        z = bild[y]
        for x in range(0, b, 4):
            if rand_x <= x < b - rand_x and rand_y <= y < h - rand_y:
                continue
            r, g, bl = z[x * k], z[x * k + 1], z[x * k + 2]
            alle += 1
            haeufig[(r, g, bl)] = haeufig.get((r, g, bl), 0) + 1
            if abs(r - GRUND[0]) <= NAH and abs(g - GRUND[1]) <= NAH and abs(bl - GRUND[2]) <= NAH:
                gleich += 1
            elif r <= NAH and g <= NAH and bl <= NAH:
                schwarz += 1
    # A 1.59.1: haeufigste Randfarbe und Bildgroesse fuer die Ursache, wenn ein Bild weder Startbild noch schwarz ist
    farbe, zahl = max(haeufig.items(), key=lambda x: x[1]) if haeufig else ((0, 0, 0), 0)
    return gleich / max(1, alle), schwarz / max(1, alle), f"{b}x{h} Rand meist {farbe} {zahl / max(1, alle):.3f}"


def vorschau(pfad, breite=160):
    """A 1.59.1 (P12-874): verkleinertes Bild (PNG, base64) fuer das Protokoll des CI-Jobs, damit die Bilder ohne Artefakt
    ansehbar sind (Beleg, was vor dem Menue zu sehen ist)."""
    import base64
    b, h, k, bild = png_lesen(pfad)
    hoch = max(1, h * breite // b)
    roh = bytearray()
    for y in range(hoch):
        z = bild[y * h // hoch]
        roh.append(0)
        for x in range(breite):
            q = (x * b // breite) * k
            roh += z[q:q + 3]

    def stueck(art, inhalt):
        return struct.pack(">I", len(inhalt)) + art + inhalt + struct.pack(">I", zlib.crc32(art + inhalt) & 0xFFFFFFFF)

    d = (b"\x89PNG\r\n\x1a\n" + stueck(b"IHDR", struct.pack(">IIBBBBB", breite, hoch, 8, 2, 0, 0, 0))
         + stueck(b"IDAT", zlib.compress(bytes(roh), 9)) + stueck(b"IEND", b""))
    return base64.b64encode(d).decode("ascii")


def roh_zu_png(roh, ziel):
    """A 1.59.1 (P12-875): Rohbild von "adb exec-out screencap" (Kopf Breite, Hoehe, Format[, Farbraum] je 4 Byte, dann RGBA)
    als PNG (RGB) speichern."""
    d = Path(roh).read_bytes()
    b, h = struct.unpack("<II", d[:8])
    kopf = len(d) - b * h * 4
    if b <= 0 or h <= 0 or kopf not in (12, 16):
        raise ValueError(f"Rohbild unbekannt: {roh} ({len(d)} Byte, {b}x{h})")
    roh_daten = d[kopf:]
    zeilen = bytearray()
    for y in range(h):
        z = roh_daten[y * b * 4:(y + 1) * b * 4]
        zeilen.append(0)
        rgb = bytearray(b * 3)
        rgb[0::3], rgb[1::3], rgb[2::3] = z[0::4], z[1::4], z[2::4]
        zeilen += rgb

    def stueck(art, inhalt):
        return struct.pack(">I", len(inhalt)) + art + inhalt + struct.pack(">I", zlib.crc32(art + inhalt) & 0xFFFFFFFF)

    Path(ziel).write_bytes(b"\x89PNG\r\n\x1a\n" + stueck(b"IHDR", struct.pack(">IIBBBBB", b, h, 8, 2, 0, 0, 0))
                           + stueck(b"IDAT", zlib.compress(bytes(zeilen), 6)) + stueck(b"IEND", b""))


def sekunden(uhr):
    hh, mm, ss = uhr.split(":")
    return int(hh) * 3600 + int(mm) * 60 + float(ss)


def main(argv):
    if len(argv) < 3:
        print(__doc__)
        return 2
    if argv[1] == "--roh":
        for roh in sorted(Path(argv[2]).glob("ladefolge_*.roh")):
            roh_zu_png(roh, roh.with_suffix(".png"))
            roh.unlink()
        return 0
    if argv[1] == "--vorschau":
        for datei in sorted(Path(argv[2]).glob("ladefolge_*.png")):
            print(f"VORSCHAU {datei.name} {vorschau(datei)}")
        return 0
    ordner, protokoll = Path(argv[1]), Path(argv[2])
    gegenprobe = "--gegenprobe" in argv
    text = protokoll.read_text(encoding="utf-8", errors="replace")
    ereignisse = []
    for zeile in re.findall(r"LADEFOLGE ([^\r\n]*)", text):
        erstes = zeile.split()[0] if zeile.split() else "?"
        werte = dict(re.findall(r"(\S+?)=(\S+)", zeile))
        ereignisse.append((werte["zustand"] if erstes.startswith("zustand=") else erstes, werte))
    if any(e == "menue_gezeichnet" for e, _ in ereignisse):
        grenze = [w for e, w in ereignisse if e == "menue_gezeichnet"][-1]
    else:
        fertig = [w for e, w in ereignisse if e == "fertig"]
        if not fertig:
            print("ERGEBNIS: rot (keine Zeile LADEFOLGE fertig oder menue_gezeichnet)")
            return 1
        grenze = fertig[-1]
    g = sekunden(grenze["uhr"])
    start = re.findall(r"(\d\d:\d\d:\d\d\.\d+)\s+\d+\s+\d+\s+I\s+LPSPIEL\s*:\s*spiel_start pid=", text)
    # Weisung GU-45cp Frage 2 a (ein Programm, Stadt im selben Prozess): Beginn der Stadt aus der Zeile "LADEFOLGE spiel_start"
    # (Uhr des Godot-Teils, UTC wie die anderen LADEFOLGE-Zeilen)
    start += [w["uhr"] for e, w in ereignisse if e == "spiel_start" and "uhr" in w]
    start.sort(key=sekunden)
    start = [u for u in start if sekunden(u) < g]   # der Spielprozess, der das Menue gezeichnet hat: letzter Start davor
    if not start:
        print(f"ERGEBNIS: rot (keine Zeile LPSPIEL spiel_start vor dem Menue {grenze['uhr']} im Protokoll)")
        return 1
    s0 = sekunden(start[-1])
    vor_grenze_eingabe = [w for e, w in ereignisse if w.get("eingabe") == "ja" and sekunden(w.get("uhr", "99:00:00")) < g]
    print("Ladefolge: " + ", ".join(f"{e} {w.get('uhr', '?')} eingabe={w.get('eingabe', '-')}" for e, w in ereignisse))
    print(f"Spielprozess gestartet: {start[-1]} UTC ({s0 - g:+.2f} s zur Grenze)")
    print(f"Grenze (Menue gezeichnet): {grenze['uhr']} UTC; gesperrte Eingaben bis fertig: "
          + ", ".join(w.get("gesperrt", "?") for e, w in ereignisse if e == "fertig"))
    zeiten = {}
    for z in (ordner / "zeiten.txt").read_text(encoding="utf-8").splitlines():
        teile = z.split()
        if len(teile) == 3:
            zeiten[teile[0]] = (sekunden(teile[1]), sekunden(teile[2]))
    # A 1.69.0 (EE-W60 B): je gezeichnetem Bild der App eine Zeile LADEZEICHNUNG (Godot frame_post_draw); jede Aufnahme bekommt die
    # Bilder, die die App waehrend der Aufnahme fertig hatte, und das letzte davor. Nur Beleg der Ursache, aendert das Urteil nicht.
    zeichnungen = []
    for zeile in re.findall(r"LADEZEICHNUNG ([^\r\n]*)", text):
        w = dict(re.findall(r"(\S+?)=(\S+)", zeile))
        if "uhr" in w:
            zeichnungen.append((sekunden(w["uhr"]), w))
    zeichnungen.sort(key=lambda x: x[0])
    ursache = []

    def zeichnung_text(w):
        return (f"nr {w.get('nr', '?')} {w.get('uhr', '?')} startbild={w.get('startbild', '?')} deckkraft={w.get('deckkraft', '?')}"
                f" fenster={w.get('fenster', '?')} vorn={w.get('vorn', '?')}")

    vor = falsch = app = 0
    for datei in sorted(zeiten):
        a, e = zeiten[datei]
        anteil, schwarz, farbe = rand_anteile(ordner / datei)
        lage = ("App (vor dem Spielstart)" if e < s0 else "am Spielstart" if a < s0 else "vor dem Menue" if e < g
                else "nach dem Menue" if a > g else "an der Grenze")
        if a < s0:
            app += 1
        art = ("Startbild" if anteil >= STARTBILD_ANTEIL else "leer (kein Fenster)" if schwarz >= STARTBILD_ANTEIL
               else "Spiel/Menue")
        if a < s0:
            art = "nicht gezaehlt"
        if lage == "vor dem Menue":
            vor += 1
            if art == "Spiel/Menue":
                falsch += 1
        print(f"  {datei}: {a - g:+7.2f} s .. {e - g:+7.2f} s zur Grenze, Rand Startbild {anteil:.3f} schwarz {schwarz:.3f}"
              f" -> {art} ({lage}); {farbe}")
        if zeichnungen and a >= s0:
            davor = [w for t, w in zeichnungen if t < a]
            waehrend = [w for t, w in zeichnungen if a <= t <= e]
            ohne = [w for w in davor[-1:] + waehrend if w.get("startbild") != "ja" or w.get("deckkraft") not in ("1.00", "-1")]
            print(f"    App zeichnete: letztes Bild davor {zeichnung_text(davor[-1]) if davor else '-'}; waehrend der Aufnahme {len(waehrend)}"
                  f" Bilder, davon ohne volles Startbild {len(ohne)}")
            for w in ohne[:3]:
                print(f"      ohne Startbild: {zeichnung_text(w)}")
            gedeckt = any(t >= e for t, _ in zeichnungen)   # die Zeilen reichen ueber das Ende der Aufnahme hinaus
            if lage == "vor dem Menue" and art == "Spiel/Menue":
                ursache.append((datei, "App" if ohne else "Aufnahme" if gedeckt else "unbekannt"))
    ok = vor >= 2 and falsch == 0 and not vor_grenze_eingabe
    if zeichnungen:
        print(f"Zeilen LADEZEICHNUNG: {len(zeichnungen)}")
        for datei, wer in ursache:
            print(f"URSACHE {datei}: " + ("die App hat im Aufnahmefenster selbst ein Bild ohne volles Startbild gezeichnet" if wer == "App"
                                         else "jedes Bild der App im Aufnahmefenster zeigte das volle Startbild (Aufnahme mitten im Bildwechsel)"
                                         if wer == "Aufnahme" else "unbekannt (keine Zeile LADEZEICHNUNG nach dem Ende der Aufnahme)"))
    elif any(w for w in ereignisse):
        print("Zeilen LADEZEICHNUNG: keine (Programm ohne Zeichnungs-Zeilen)")
    print(f"Bilder vor oder am Spielstart (nicht gezaehlt): {app}")
    print(f"Bilder vor dem Menue: {vor}, davon nicht Startbild: {falsch}; Eingabe vor dem Menue frei: {len(vor_grenze_eingabe)}")
    if gegenprobe:
        # GU-45cp: die Gegenprobe zaehlt nur, wenn sie wirklich den alten Weg lief (Zeilen gegenprobe=ja) und die Stadt vor dem
        # Menue im Bild war; rot nur aus Mangel an Bildern (vor < 2) waere ein falsches Gruen der Gegenprobe
        alt_weg = any(w.get("gegenprobe") == "ja" for _, w in ereignisse)
        gegen_ok = alt_weg and falsch > 0
        # A 1.69.0 (EE-W60 B): im alten Weg zeichnet die App die Stadt selbst vor dem Menue; mit Zeilen LADEZEICHNUNG muss die
        # Ursache darum "App" heissen, sonst saehe die Auswertung den Unterschied App/Aufnahme nicht
        if zeichnungen:
            app_erkannt = any(wer == "App" for _, wer in ursache)
            print("GEGENPROBE URSACHE: " + ("App erkannt (die Auswertung unterscheidet App und Aufnahme)" if app_erkannt
                                            else "FEHLER, Ursache App nicht erkannt"))
            gegen_ok = gegen_ok and app_erkannt
        print("GEGENPROBE: " + ("rot wie erwartet (Stadt vor dem Menue im Bild)" if gegen_ok
                                else f"FEHLER, Gegenprobe zeigt nichts (alter Weg {'ja' if alt_weg else 'nein'}, Bilder mit Stadt vor dem Menue {falsch})"))
        return 0 if gegen_ok else 1
    print("ERGEBNIS: " + ("gruen" if ok else "rot"))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv))
