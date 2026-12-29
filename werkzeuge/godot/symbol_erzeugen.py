"""A 1.68.2 (Weisung EE-W46 a): das App-Symbol der Lernplattform fuer das EINE Godot-Programm.

Quelle ist immer das bisherige Symbol der App (src/Lernplattform.App/Assets/icon.png und icon.ico, bis A 1.67.x auf allen
Systemen). Daraus entstehen im Godot-Projekt (src/Lernplattform.Godot/bilder/):
  symbol.png             bytegleich icon.png (Projekt-Symbol application/config/icon: Fenster, Taskleiste, Dock, macOS-Buendel)
  symbol.ico             bytegleich icon.ico (Windows: Symbol in Spiel.exe, application/icon des Presets)
  symbol_vordergrund.png Android, adaptives Symbol 432 x 432: das Symbol auf 350 x 350 mittig, damit der runde Ring ganz im
                         sichtbaren Teil der Maske liegt (Android zeigt nur die mittleren 72 von 108 dp = 288 Bildpunkte)
  symbol_hintergrund.png Android, adaptives Symbol 432 x 432: der Verlauf des Symbol-Grunds (oben 39,20,73 unten 19,10,39)
  symbol_einfarbig.png   Android 13+, Symbol in Themenfarbe: Ring und Punkt weiss, Rest durchsichtig (gleiche Lage wie vorn)

Pruefen: python3 -I werkzeuge/godot/symbol_erzeugen.py pruefen   (rot, wenn eine Datei nicht dem Erzeugten gleicht)
Schreiben: python3 -I werkzeuge/godot/symbol_erzeugen.py schreiben
"""
import io
import os
import sys

from PIL import Image

WURZEL = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
QUELLE = os.path.join(WURZEL, "src", "Lernplattform.App", "Assets")
ZIEL = os.path.join(WURZEL, "src", "Lernplattform.Godot", "bilder")
LAGE = 432
GROESSE = 350
OBEN = (39, 20, 73)
UNTEN = (19, 10, 39)


def _png(bild: Image.Image) -> bytes:
    puffer = io.BytesIO()
    bild.save(puffer, format="PNG", optimize=False, compress_level=9)
    return puffer.getvalue()


def _vorn(quelle: Image.Image) -> Image.Image:
    # nur der runde Innenteil (Halbmesser 200 von 256, Ring endet bei 168): die Ecken und der Rand des Quadrats kaemen sonst bei
    # eckigen Masken in die Ecken; ausserhalb zeigt der Hintergrund denselben Verlauf wie der Grund des Symbols
    innen = quelle.copy()
    mitte = quelle.width / 2
    for y in range(quelle.height):
        for x in range(quelle.width):
            abstand = ((x + 0.5 - mitte) ** 2 + (y + 0.5 - mitte) ** 2) ** 0.5
            if abstand > 196:
                r, g, b, a = innen.getpixel((x, y))
                deckung = 0 if abstand >= 204 else round((204 - abstand) * 255 / 8)
                innen.putpixel((x, y), (r, g, b, a * deckung // 255))
    lage = Image.new("RGBA", (LAGE, LAGE), (0, 0, 0, 0))
    klein = innen.resize((GROESSE, GROESSE), Image.Resampling.LANCZOS)
    lage.alpha_composite(klein, ((LAGE - GROESSE) // 2, (LAGE - GROESSE) // 2))
    return lage


def _hinten() -> Image.Image:
    bild = Image.new("RGBA", (LAGE, LAGE))
    for y in range(LAGE):
        t = y / (LAGE - 1)
        farbe = tuple(round(o + (u - o) * t) for o, u in zip(OBEN, UNTEN)) + (255,)
        for x in range(LAGE):
            bild.putpixel((x, y), farbe)
    return bild


def _einfarbig(vorn: Image.Image) -> Image.Image:
    bild = Image.new("RGBA", (LAGE, LAGE), (0, 0, 0, 0))
    for y in range(LAGE):
        for x in range(LAGE):
            r, g, b, a = vorn.getpixel((x, y))
            hell = max(r, g, b)
            # Ring und Punkt sind hell (>= 180), Grund, Rand und Schein dunkel (<= 140); dazwischen weicher Rand
            deckung = 0 if hell <= 140 else 255 if hell >= 180 else round((hell - 140) * 255 / 40)
            bild.putpixel((x, y), (255, 255, 255, deckung * a // 255))
    return bild


def erzeugen() -> dict[str, bytes]:
    with open(os.path.join(QUELLE, "icon.png"), "rb") as f:
        png = f.read()
    with open(os.path.join(QUELLE, "icon.ico"), "rb") as f:
        ico = f.read()
    quelle = Image.open(io.BytesIO(png)).convert("RGBA")
    vorn = _vorn(quelle)
    return {
        "symbol.png": png,
        "symbol.ico": ico,
        "symbol_vordergrund.png": _png(vorn),
        "symbol_hintergrund.png": _png(_hinten()),
        "symbol_einfarbig.png": _png(_einfarbig(vorn)),
    }


def main(argv: list[str]) -> int:
    if len(argv) != 2 or argv[1] not in ("pruefen", "schreiben"):
        print(__doc__)
        return 2
    fehler = 0
    for name, daten in erzeugen().items():
        pfad = os.path.join(ZIEL, name)
        if argv[1] == "schreiben":
            with open(pfad, "wb") as f:
                f.write(daten)
            print(f"SYMBOL geschrieben {name} ({len(daten)} Bytes)")
            continue
        ist = open(pfad, "rb").read() if os.path.exists(pfad) else None
        if ist != daten:
            print(f"FEHLER: {name} weicht vom Erzeugten ab (oder fehlt)")
            fehler += 1
        else:
            print(f"SYMBOL gleich {name}")
    return 1 if fehler else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
