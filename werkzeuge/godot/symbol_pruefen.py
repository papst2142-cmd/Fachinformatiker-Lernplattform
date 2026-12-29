"""A 1.68.2 (Weisung EE-W46 a): Waechter gegen Godots Standard-Symbol (Roboterkopf) in den Paketen der Lernplattform.

Seit A 1.68.0 ist das Programm der Godot-Export. Ohne eigenes Symbol im Godot-Projekt (application/config/icon leer) und mit
application/modify_resources=false behielt er Godots Roboter: Spiel.exe (Windows-Ressource, Fenster und Taskleiste), die
Android-Startsymbole und das Startbild (Bibliothek godot-lib), das Dock-Symbol am Mac. Dieser Waechter ist rot, sobald irgendein
Bild aus Godots Vorlagen in einem Paket steckt.

Sperrliste: werkzeuge/godot/symbol_sperrliste.txt, je Zeile "sha256 Herkunft"; erzeugt aus den Export-Vorlagen von Godot 4.8
(geprueft per SHA-512 in holen.sh/export.sh): alle Bilder unter res/ der Android-Bibliothek godot-lib (Release und Debug, auch in
android_release.apk und android_debug.apk), die Symbol-Bilder (RT_ICON) aller Windows-Vorlagen und icon.icns der macOS-Vorlage.

Pruefen (Pakete, Ordner, .apk/.aar/.zip/.nupkg werden auch verschachtelt geoeffnet; .exe/.dll: Symbol-Bilder der PE-Ressourcen):
  python3 -I werkzeuge/godot/symbol_pruefen.py pruefen [--symbol <icon.ico>] <pfad> ...
    rot (Rueckgabe 1), wenn ein Bild der Sperrliste vorkommt; mit --symbol zusaetzlich rot, wenn ein Symbol-Traeger unser Symbol
    nicht traegt: APK ohne res/mipmap*/icon*, Lernplattform.exe/Spiel.exe ohne RT_ICON oder mit einem Bild, das nicht aus unserer
    icon.ico stammt, Godot-Paket .pck ohne Projekt-Symbol res://bilder/symbol.png; ebenso rot ganz ohne Traeger.
  python3 -I werkzeuge/godot/symbol_pruefen.py zeigen <pfad> ...   (Zeilen "SYMBOLBILD <name> <base64>" fuer den Bildbeleg)
  python3 -I werkzeuge/godot/symbol_pruefen.py sperrliste <vorlagen-ordner>   (schreibt die Sperrliste neu)
  python3 -I werkzeuge/godot/symbol_pruefen.py selbsttest <vorlagen-ordner>   (Gegenproben: Vorlagen-APK und -EXE muessen rot sein)
Nur Standardbibliothek (laeuft auf allen Runnern).
"""
import hashlib
import io
import os
import struct
import sys
import zipfile

HIER = os.path.dirname(os.path.abspath(__file__))
SPERRLISTE = os.path.join(HIER, "symbol_sperrliste.txt")
BILD = (".png", ".webp", ".icns", ".ico", ".svg", ".jpg")
KISTEN = (".apk", ".aar", ".zip", ".nupkg", ".jar")
PROGRAMME = (".exe", ".dll")


def sha(daten: bytes) -> str:
    return hashlib.sha256(daten).hexdigest()


def pe_symbole(daten: bytes) -> list[bytes]:
    """Alle RT_ICON-Bilder (Typ 3) aus den Ressourcen einer PE-Datei, leer ohne Ressourcen."""
    if daten[:2] != b"MZ":
        return []
    pe = struct.unpack_from("<I", daten, 0x3C)[0]
    if daten[pe:pe + 4] != b"PE\0\0":
        return []
    abschnitte, = struct.unpack_from("<H", daten, pe + 6)
    opt_groesse, = struct.unpack_from("<H", daten, pe + 20)
    opt = pe + 24
    magic, = struct.unpack_from("<H", daten, opt)
    verz = opt + (96 if magic == 0x10B else 112)
    res_rva, res_groesse = struct.unpack_from("<II", daten, verz + 2 * 8)
    if res_rva == 0:
        return []
    tabelle = opt + opt_groesse
    teile = []
    for i in range(abschnitte):
        o = tabelle + 40 * i
        vgroesse, va, rgroesse, rzeiger = struct.unpack_from("<IIII", daten, o + 8)
        teile.append((va, max(vgroesse, rgroesse), rzeiger))

    def datei(rva: int) -> int:
        for va, groesse, zeiger in teile:
            if va <= rva < va + groesse:
                return rva - va + zeiger
        raise ValueError("RVA ausserhalb der Abschnitte")

    basis = datei(res_rva)

    def eintraege(o: int):
        namen, ids = struct.unpack_from("<HH", daten, o + 12)
        for k in range(namen + ids):
            name, ziel = struct.unpack_from("<II", daten, o + 16 + 8 * k)
            yield name, ziel

    bilder = []
    for name, ziel in eintraege(basis):
        if name != 3 or not ziel & 0x80000000:
            continue
        for _, ziel2 in eintraege(basis + (ziel & 0x7FFFFFFF)):
            for _, ziel3 in eintraege(basis + (ziel2 & 0x7FFFFFFF)):
                rva, groesse = struct.unpack_from("<II", daten, basis + (ziel3 & 0x7FFFFFFF))
                o = datei(rva)
                bilder.append(daten[o:o + groesse])
    return bilder


def ico_bilder(daten: bytes) -> list[bytes]:
    _, art, anzahl = struct.unpack_from("<HHH", daten, 0)
    if art != 1:
        raise ValueError("keine .ico")
    bilder = []
    for k in range(anzahl):
        groesse, versatz = struct.unpack_from("<II", daten, 6 + 16 * k + 8)
        bilder.append(daten[versatz:versatz + groesse])
    return bilder


EIGENE_PROGRAMME = ("lernplattform.exe", "spiel.exe")


class Pruefung:
    """Sperrliste fuer alle Bilder; mit eigenem Symbol zusaetzlich je Traeger: APK (res/mipmap*/icon*), unsere .exe (RT_ICON nur aus
    icon.ico), Godot-Paket .pck (Projekt-Symbol application/config/icon = res://bilder/symbol.png, Fenster und Dock)."""

    def __init__(self, gesperrt: dict[str, str], eigene: set[str] | None):
        self.gesperrt, self.eigene = gesperrt, eigene
        self.funde: list[str] = []
        self.traeger: list[str] = []

    def datei(self, name: str, daten: bytes) -> None:
        klein = name.lower()
        teil = klein.split("!")[-1]
        if klein.endswith(KISTEN):
            try:
                with zipfile.ZipFile(io.BytesIO(daten)) as z:
                    symbole = 0
                    for e in z.infolist():
                        if e.is_dir():
                            continue
                        n = e.filename.lower()
                        if n.startswith("res/mipmap") and os.path.basename(n).startswith("icon") and n.endswith((".png", ".webp")):
                            symbole += 1
                        self.datei(name + "!" + e.filename, z.read(e))
                    if self.eigene is not None and klein.endswith(".apk"):
                        self.traeger.append(f"{name} ({symbole} Startsymbole)")
                        if symbole == 0:
                            self.funde.append(f"{name}: kein Startsymbol (res/mipmap*/icon*)")
            except zipfile.BadZipFile:
                self.funde.append(f"{name}: keine lesbare Zip-Datei")
            return
        if klein.endswith(PROGRAMME):
            bilder = pe_symbole(daten)
            eigen = os.path.basename(teil) in EIGENE_PROGRAMME
            for nr, bild in enumerate(bilder):
                h = sha(bild)
                if h in self.gesperrt:
                    self.funde.append(f"{name}: Symbol-Bild {nr} ist Godots Standard-Symbol ({self.gesperrt[h]})")
                elif self.eigene is not None and eigen and h not in self.eigene:
                    self.funde.append(f"{name}: Symbol-Bild {nr} stammt nicht aus unserer icon.ico (sha256 {h[:16]})")
            if self.eigene is not None and eigen:
                self.traeger.append(f"{name} ({len(bilder)} Symbol-Bilder)")
                if not bilder:
                    self.funde.append(f"{name}: kein Symbol in der Programmdatei")
            return
        if klein.endswith(".pck"):
            if self.eigene is not None:
                self.traeger.append(f"{name} (Projekt-Symbol)")
                if b"application/config/icon" not in daten or b"res://bilder/symbol.png" not in daten:
                    self.funde.append(f"{name}: Projekt-Symbol res://bilder/symbol.png fehlt im Godot-Paket")
            return
        if klein.endswith(BILD):
            h = sha(daten)
            if h in self.gesperrt:
                self.funde.append(f"{name}: Godots Standard-Symbol ({self.gesperrt[h]})")

    def pfad(self, pfad: str) -> None:
        if os.path.isdir(pfad):
            for wurzel, _, dateien in os.walk(pfad):
                for d in sorted(dateien):
                    voll = os.path.join(wurzel, d)
                    if d.lower().endswith(BILD + KISTEN + PROGRAMME + (".pck",)):
                        with open(voll, "rb") as f:
                            self.datei(voll, f.read())
        else:
            with open(pfad, "rb") as f:
                self.datei(pfad, f.read())


def gesperrt_lesen() -> dict[str, str]:
    liste = {}
    with open(SPERRLISTE, encoding="utf-8") as f:
        for zeile in f:
            if zeile.strip() and not zeile.startswith("#"):
                h, herkunft = zeile.rstrip("\n").split(" ", 1)
                liste[h] = herkunft
    return liste


def pruefen(pfade: list[str], symbol: str | None) -> int:
    eigene = None
    if symbol:
        with open(symbol, "rb") as f:
            eigene = {sha(b) for b in ico_bilder(f.read())}
    p = Pruefung(gesperrt_lesen(), eigene)
    for pfad in pfade:
        p.pfad(pfad)
    if eigene is not None and not p.traeger:
        p.funde.append("kein Symbol-Traeger gefunden (APK, Lernplattform.exe/Spiel.exe, Godot-Paket .pck)")
    for t in p.traeger:
        print("SYMBOL traeger " + t)
    for f in p.funde:
        print("FEHLER: " + f)
    print(f"SYMBOL ergebnis {'rot' if p.funde else 'gruen'} ({len(p.funde)} Funde, Sperrliste {len(p.gesperrt)} Bilder)")
    return 1 if p.funde else 0


def vorlagen_bilder(ordner: str) -> dict[str, str]:
    liste: dict[str, str] = {}

    def zip_bilder(name: str, daten: bytes) -> None:
        with zipfile.ZipFile(io.BytesIO(daten)) as z:
            for e in z.infolist():
                n = e.filename
                if n.lower().endswith((".aar", ".apk")):
                    zip_bilder(name + "!" + n, z.read(e))
                elif n.startswith("res/") and n.lower().endswith(BILD) and ("mipmap" in n or "splash_icon" in n):
                    # splash_branding_image.webp ist ein leeres Platzhalterbild (102 Bytes, durchsichtig), kein Symbol
                    liste.setdefault(sha(z.read(e)), name.split("/")[-1] + "!" + n)
                elif n.lower().endswith("icon.icns"):
                    liste.setdefault(sha(z.read(e)), name.split("/")[-1] + "!" + n)

    for d in sorted(os.listdir(ordner)):
        voll = os.path.join(ordner, d)
        with open(voll, "rb") as f:
            daten = f.read()
        if d.endswith((".zip", ".apk")):
            zip_bilder(d, daten)
        elif d.startswith("windows_") and d.endswith(".exe"):
            for nr, bild in enumerate(pe_symbole(daten)):
                liste.setdefault(sha(bild), f"{d}!RT_ICON {nr}")
    return liste


def main(argv: list[str]) -> int:
    if len(argv) >= 3 and argv[1] == "pruefen":
        rest, symbol = argv[2:], None
        if rest[0] == "--symbol":
            symbol, rest = rest[1], rest[2:]
        return pruefen(rest, symbol)
    if len(argv) >= 3 and argv[1] == "zeigen":
        # Bildbeleg aus der CI (Artefakte sind von aussen nicht immer ladbar): die Symbol-Dateien roh als Base64 ins Protokoll
        import base64

        def zeige(name: str, daten: bytes) -> None:
            print(f"SYMBOLBILD {name} {base64.b64encode(daten).decode()}")

        for pfad in argv[2:]:
            for wurzel, _, dateien in os.walk(pfad) if os.path.isdir(pfad) else [(os.path.dirname(pfad), [], [os.path.basename(pfad)])]:
                for d in sorted(dateien):
                    voll = os.path.join(wurzel, d)
                    if d.lower().endswith(".apk"):
                        with zipfile.ZipFile(voll) as z:
                            for n in z.namelist():
                                if n.startswith("res/mipmap-xxxhdpi") or n.startswith("res/drawable/splash_icon"):
                                    zeige(d + "!" + n, z.read(n))
                    elif d.lower().endswith(".icns"):
                        with open(voll, "rb") as f:
                            zeige(voll, f.read())
                    elif d.lower() in EIGENE_PROGRAMME:
                        with open(voll, "rb") as f:
                            bilder = pe_symbole(f.read())
                        if bilder:
                            zeige(voll + "!RT_ICON", max(bilder, key=len))
        return 0
    if len(argv) == 3 and argv[1] == "sperrliste":
        liste = vorlagen_bilder(argv[2])
        with open(SPERRLISTE, "w", encoding="utf-8", newline="\n") as f:
            f.write("# Godots Standard-Symbol (Roboter) in den Export-Vorlagen 4.8: sha256 Herkunft (symbol_pruefen.py sperrliste)\n")
            for h, herkunft in sorted(liste.items(), key=lambda t: t[1]):
                f.write(f"{h} {herkunft}\n")
        print(f"SYMBOL sperrliste {len(liste)} Bilder")
        return 0 if liste else 1
    if len(argv) == 3 and argv[1] == "selbsttest":
        # Gegenproben: echte Godot-Pakete ohne eigenes Symbol muessen rot sein
        fehler = 0
        for name in ("android_release.apk", "windows_release_x86_64.exe"):
            rc = pruefen([os.path.join(argv[2], name)], None)
            print(f"SELBSTTEST {name}: {'rot wie erwartet' if rc == 1 else 'FEHLER: gruen'}")
            fehler += rc != 1
        # Godot-Paket ohne Projekt-Symbol (wie bis A 1.68.1) rot, mit Projekt-Symbol gruen
        import tempfile
        with tempfile.TemporaryDirectory() as ordner:
            for name, inhalt, soll in (("ohne.pck", b"GDPC application/config/name", 1),
                                       ("mit.pck", b"GDPC application/config/icon res://bilder/symbol.png", 0)):
                with open(os.path.join(ordner, name), "wb") as f:
                    f.write(inhalt)
                rc = pruefen([os.path.join(ordner, name)], os.path.join(HIER, "..", "..", "src", "Lernplattform.App", "Assets", "icon.ico"))
                print(f"SELBSTTEST {name}: {'wie erwartet' if rc == soll else 'FEHLER'} ({'rot' if rc else 'gruen'})")
                fehler += rc != soll
        return 1 if fehler else 0
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv))
