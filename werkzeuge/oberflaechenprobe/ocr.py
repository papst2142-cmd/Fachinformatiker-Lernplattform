"""Weisung EE-W5 Punkt 1 (Emulator-Bildpaare): Texterkennung (tesseract) im Bild der heutigen App, damit emulator.sh die App
ohne eigenen Probe-Code bedienen kann (Tippen auf ein Wort) und die Godot-Probe dieselbe Frage zeigt.

  ocr.py zeilen <bild.png>          Zeilen "x y b h text" von oben nach unten
  ocr.py finde <bild.png> <text> [rechts|oben]  (rechts: oberster der am weitesten rechts stehenden Treffer; oben: oberster Treffer)
                                    Mitte "x y" des am weitesten links stehenden Worts (genau so geschrieben), sonst der Zeile, die
                                    den Text enthaelt; Rueckgabe 1 ohne Fund
  ocr.py aehnlich <bild.png> <text> Mitte "x y" der aehnlichsten Zeile (Zeichenpaare wie TippProbe.Aehnlichkeit der Godot-Probe)
"""
import os
import subprocess
import sys
import tempfile


def woerter(bild):
    """Woerter im Bild, im Negativ (Graustufen) und nur in heller Schrift: weisse Schrift auf Verlauf liest tesseract nur dort."""
    negativ = os.path.join(tempfile.gettempdir(), "ocr_negativ.png")  # nicht neben dem Bild: kaeme sonst ins Protokoll (BILD)
    subprocess.run(["convert", bild, "-colorspace", "gray", "-negate", negativ], check=True)
    # Lauf 51519757667: "Antwort einreichen" (weiss auf lila Verlauf) liest tesseract auch im Negativ nicht; nur helle Schrift
    # behalten (Schwelle 80 %, dann schwarz auf weiss) liest es
    hell = os.path.join(tempfile.gettempdir(), "ocr_hell.png")
    subprocess.run(["convert", bild, "-colorspace", "gray", "-threshold", "80%", "-negate", hell], check=True)
    # Lauf 51524579925: im vollen Bildschirmbild (2560 breit) liest es "Antwort einreichen" auch so nicht, im halb so grossen Bild
    # schon (Schrift naeher an der Groesse, fuer die tesseract gebaut ist); Lage dort mal 2
    halb = os.path.join(tempfile.gettempdir(), "ocr_hell_halb.png")
    subprocess.run(["convert", hell, "-resize", "50%", halb], check=True)
    out = []
    for teil, quelle in enumerate((bild, negativ, hell, halb)):
        f = 2 if quelle == halb else 1
        tsv = subprocess.run(["tesseract", quelle, "-", "-l", "deu", "--psm", "11", "tsv"], capture_output=True, text=True, check=True).stdout
        for z in tsv.splitlines()[1:]:
            t = z.split("\t")
            if len(t) == 12 and t[0] == "5" and t[11].strip():
                out.append((teil * 1000 + int(t[2]), int(t[3]), int(t[4]), f * int(t[6]), f * int(t[7]), f * int(t[8]), f * int(t[9]), t[11].strip()))
    return out


def zeilen(bild):
    gruppen = {}
    for b, p, l, x, y, w, h, text in woerter(bild):
        gruppen.setdefault((b, p, l), []).append((x, y, w, h, text))
    out = []
    for ws in gruppen.values():
        x0 = min(w[0] for w in ws); y0 = min(w[1] for w in ws)
        x1 = max(w[0] + w[2] for w in ws); y1 = max(w[1] + w[3] for w in ws)
        out.append((y0, x0, x1 - x0, y1 - y0, " ".join(w[4] for w in sorted(ws))))
    return sorted(out)


def aehnlichkeit(a, b):
    def paare(t):
        t = "".join(c for c in t.lower() if c.isalnum())
        return [t[i:i + 2] for i in range(len(t) - 1)]
    pa, pb = paare(a), paare(b)
    if not pa or not pb:
        return 0.0
    rest = {}
    for p in pb:
        rest[p] = rest.get(p, 0) + 1
    gleich = 0
    for p in pa:
        if rest.get(p, 0) > 0:
            rest[p] -= 1
            gleich += 1
    return 2.0 * gleich / (len(pa) + len(pb))


def main():
    art, bild = sys.argv[1], sys.argv[2]
    if art == "zeilen":
        for y, x, w, h, text in zeilen(bild):
            print(x, y, w, h, text)
        return 0
    if art == "finde":
        treffer = sorted((x, y, w, h) for _, _, _, x, y, w, h, t in woerter(bild) if t.strip(".,:;!?") == sys.argv[3])
        if not treffer:
            # sonst eine Zeile, die den Text enthaelt (Gross/klein egal), am weitesten links
            treffer = sorted((x, y, w, h) for y, x, w, h, t in zeilen(bild) if sys.argv[3].casefold() in t.casefold())
        if not treffer:
            return 1
        if len(sys.argv) > 4 and sys.argv[4] == "rechts":
            # Knoepfe am rechten Rand (z. B. "Üben" je Zeile): der oberste unter denen, die am weitesten rechts stehen
            rechts = max(x for x, _, _, _ in treffer)
            treffer = sorted(((x, y, w, h) for x, y, w, h in treffer if x >= rechts - 50), key=lambda t: t[1])
        if len(sys.argv) > 4 and sys.argv[4] == "oben":
            # Lauf 51515433046: "Prüfungsfragen" steht auch in "DEIN STAND" weiter unten und weiter links; gemeint ist die Kopfzeile
            treffer = sorted(treffer, key=lambda t: t[1])
        x, y, w, h = treffer[0]
        print(x + w // 2, y + h // 2)
        return 0
    if art == "aehnlich":
        y, x, w, h, _ = max(zeilen(bild), key=lambda z: aehnlichkeit(z[4], sys.argv[3]))
        print(x + w // 2, y + h // 2)
        return 0
    return 2


if __name__ == "__main__":
    sys.exit(main())
