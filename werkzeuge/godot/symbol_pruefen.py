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
    APK-Startsymbole ueber resources.arsc (Gradle kuerzt im Release-Bau die Pfade unter res/). Arkade-Pakete
    (arkade[_apk]/arkade_*/spiel.pck) sind Ressourcen-Pakete der App ohne eigenes Symbol: rot nur mit eigenem project.binary.
  python3 -I werkzeuge/godot/symbol_pruefen.py zeigen <pfad> ...   (Zeilen "SYMBOLBILD <name> <base64>" fuer den Bildbeleg)
  python3 -I werkzeuge/godot/symbol_pruefen.py sperrliste <vorlagen-ordner>   (schreibt die Sperrliste neu)
  python3 -I werkzeuge/godot/symbol_pruefen.py selbsttest <vorlagen-ordner>   (Gegenproben: Vorlagen-APK und -EXE muessen rot sein)
Nur Standardbibliothek (laeuft auf allen Runnern).
"""
import hashlib
import io
import os
import re
import struct
import sys
import zipfile

HIER = os.path.dirname(os.path.abspath(__file__))
SPERRLISTE = os.path.join(HIER, "symbol_sperrliste.txt")
BILD = (".png", ".webp", ".icns", ".ico", ".svg", ".jpg")
KISTEN = (".apk", ".aar", ".zip", ".nupkg", ".jar")
PROGRAMME = (".exe", ".dll")
# Arkade-Pakete der Auslieferung: arkade/<kennung>/spiel.pck (PC, Mac) und assets/arkade_apk/<kennung>/spiel.pck (APK)
ARKADE_PAKET = re.compile(r"(^|[/!])arkade(_apk)?/arkade_[a-z0-9_]+/spiel\.pck$")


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


# A 1.68.2 (Lauf 1803): Gradle kuerzt im Release-Bau die Pfade unter res/ (res/mipmap-xxxhdpi-v4/icon.webp -> res/p9.webp,
# belegt an der echten APK vA1.68.1: 70 Dateien flach unter res/). Welche Datei ein Startsymbol ist, steht dann nur noch in der
# Ressourcen-Tabelle resources.arsc. Dieser kleine Leser (nur Standardbibliothek) liefert je "typ/name" die Dateipfade
# (Eintraege mit Zeichenketten-Wert, auch "sparse", "offset16" und "compact"); ein kaputter Aufbau wirft eine Ausnahme.
def _zeichenketten(d: bytes, o: int):
    typ, hs, size, n, ns, flags, start, _ = struct.unpack_from("<HHIIIIII", d, o)
    assert typ == 1
    utf8 = flags & 0x100
    offs = struct.unpack_from(f"<{n}I", d, o + hs)
    out = []
    for so in offs:
        p = o + start + so
        if utf8:
            def ln(p):
                v = d[p]
                return ((v & 0x7F) << 8 | d[p + 1], p + 2) if v & 0x80 else (v, p + 1)
            _, p = ln(p); m, p = ln(p)
            out.append(d[p:p + m].decode("utf-8", "replace"))
        else:
            v = struct.unpack_from("<H", d, p)[0]; p += 2
            if v & 0x8000:
                v = ((v & 0x7FFF) << 16) | struct.unpack_from("<H", d, p)[0]; p += 2
            out.append(d[p:p + 2 * v].decode("utf-16-le", "replace"))
    return out, o + size

def arsc_dateien(arsc: bytes) -> dict[str, set[str]]:
    d = arsc
    typ, hs, size, npkg = struct.unpack_from("<HHII", d, 0)
    assert typ == 2
    o = hs
    werte = None
    res = {}
    while o < len(d):
        ct, chs, cs = struct.unpack_from("<HHI", d, o)
        if ct == 1 and werte is None:
            werte, _ = _zeichenketten(d, o)
        elif ct == 0x200:
            typoff, _, keyoff = struct.unpack_from("<III", d, o + 8 + 4 + 256)
            typen, _ = _zeichenketten(d, o + typoff)
            keys, _ = _zeichenketten(d, o + keyoff)
            p = o + chs
            while p < o + cs:
                t, ths, ts = struct.unpack_from("<HHI", d, p)
                if t == 0x201:
                    tid, tflags, _, cnt, estart = struct.unpack_from("<BBHII", d, p + 8)
                    tname = typen[tid - 1]
                    ix = p + ths
                    if tflags & 1:  # sparse
                        liste = [struct.unpack_from("<HH", d, ix + 4 * i) for i in range(cnt)]
                        liste = [(i, off * 4) for i, off in liste]
                    elif tflags & 2:  # offset16
                        liste = [(i, v * 4) for i, v in enumerate(struct.unpack_from(f"<{cnt}H", d, ix)) if v != 0xFFFF]
                    else:
                        liste = [(i, v) for i, v in enumerate(struct.unpack_from(f"<{cnt}I", d, ix)) if v != 0xFFFFFFFF]
                    for i, off in liste:
                        e = p + estart + off
                        esize, eflags = struct.unpack_from("<HH", d, e)
                        if eflags & 0x8:  # compact
                            key = esize; dtype = eflags >> 8; data = struct.unpack_from("<I", d, e + 4)[0]
                        else:
                            key = struct.unpack_from("<I", d, e + 4)[0]
                            if eflags & 1:
                                continue
                            _, _, dtype, data = struct.unpack_from("<HBBI", d, e + esize)
                        if dtype == 3:
                            res.setdefault(f"{tname}/{keys[key]}", set()).add(werte[data])
                p += ts
        o += cs
    return res


def apk_startsymbole(z: zipfile.ZipFile) -> list[str]:
    """Bild-Dateien der Startsymbole (mipmap/icon*) einer APK; mit resources.arsc ueber die Tabelle (gekuerzte Pfade), sonst ueber den Pfad."""
    namen = {e.filename for e in z.infolist() if not e.is_dir()}
    if "resources.arsc" in namen:
        tabelle = arsc_dateien(z.read("resources.arsc"))
        pfade = {d for k, v in tabelle.items() if k.startswith("mipmap/icon") for d in v}
    else:
        pfade = {n for n in namen if n.lower().startswith("res/mipmap") and os.path.basename(n.lower()).startswith("icon")}
    return sorted(d for d in pfade if d in namen and d.lower().endswith((".png", ".webp")))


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
                    for e in z.infolist():
                        if not e.is_dir():
                            self.datei(name + "!" + e.filename, z.read(e))
                    if self.eigene is not None and klein.endswith(".apk"):
                        try:
                            symbole = len(apk_startsymbole(z))
                        except (struct.error, IndexError, AssertionError, UnicodeDecodeError) as fehler:
                            self.funde.append(f"{name}: Ressourcen-Tabelle resources.arsc nicht lesbar ({fehler!r})")
                            return
                        self.traeger.append(f"{name} ({symbole} Startsymbole)")
                        if symbole == 0:
                            self.funde.append(f"{name}: kein Startsymbol (mipmap/icon* in resources.arsc bzw. res/mipmap*/icon*)")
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
            if self.eigene is not None and ARKADE_PAKET.search(klein.replace("\\", "/")):
                # Arkade-Pakete sind keine Programme: die App laedt sie per LoadResourcePack(replaceFiles: false) in ihren eigenen
                # Prozess (ArkadeLader.cs), es gilt das Symbol der App. paket.py nimmt project.binary heraus; traegt ein Arkade-Paket
                # doch eigene Projekt-Einstellungen, ist das ein Fund (Lauf 1803: Waechter verlangte dort faelschlich ein Projekt-Symbol).
                self.traeger.append(f"{name} (Arkade-Paket, Symbol der App)")
                if b"project.binary" in daten:
                    self.funde.append(f"{name}: Arkade-Paket mit eigenen Projekt-Einstellungen (project.binary)")
                return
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
                            if "resources.arsc" in z.namelist():
                                # gekuerzte Pfade (Release-Bau): je Startsymbol und Startbild die groesste Datei
                                tabelle = arsc_dateien(z.read("resources.arsc"))
                                for k in sorted(tabelle):
                                    if k.startswith("mipmap/icon") or k == "drawable/splash_icon":
                                        bilder = [n for n in tabelle[k] if n in z.namelist() and n.lower().endswith((".png", ".webp"))]
                                        if bilder:
                                            n = max(bilder, key=lambda b: z.getinfo(b).file_size)
                                            zeige(f"{d}!{k}={n}", z.read(n))
                            else:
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
            # Arkade-Paket (Ressourcen-Paket ohne project.binary) gruen, mit eigenen Projekt-Einstellungen rot (Lauf 1803)
            symbol = os.path.join(HIER, "..", "..", "src", "Lernplattform.App", "Assets", "icon.ico")
            for name, inhalt, soll in (("arkade_ohne", b"GDPC res://arkade/arkade_x/szene.scn", 0),
                                       ("arkade_mit", b"GDPC project.binary application/config/name", 1)):
                pfad = os.path.join(ordner, name, "arkade", "arkade_x", "spiel.pck")
                os.makedirs(os.path.dirname(pfad))
                with open(pfad, "wb") as f:
                    f.write(inhalt)
                rc = pruefen([pfad], symbol)
                print(f"SELBSTTEST {name}: {'wie erwartet' if rc == soll else 'FEHLER'} ({'rot' if rc else 'gruen'})")
                fehler += rc != soll
            # Startsymbole ueber resources.arsc: Godots Vorlagen-APK hat Startsymbole laut Tabelle; ohne die Bild-Dateien rot
            with zipfile.ZipFile(os.path.join(argv[2], "android_release.apk")) as z:
                n = len(apk_startsymbole(z))
                print(f"SELBSTTEST resources.arsc der Vorlage: {n} Startsymbole ({'wie erwartet' if n > 0 else 'FEHLER'})")
                fehler += n == 0
                ohne = os.path.join(ordner, "ohne_symbol.apk")
                with zipfile.ZipFile(ohne, "w") as aus:
                    for e in z.infolist():
                        if not e.filename.startswith("res/mipmap"):
                            aus.writestr(e, z.read(e))
            with zipfile.ZipFile(ohne) as z:
                n = len(apk_startsymbole(z))
            print(f"SELBSTTEST APK ohne Symbol-Dateien: {n} Startsymbole ({'wie erwartet' if n == 0 else 'FEHLER'})")
            fehler += n != 0
        return 1 if fehler else 0
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv))
