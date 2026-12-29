"""Phase 6 W1 (VE4, Sammelliste 12): Lizenzen aller ausgelieferten Bestandteile.

Drei Schritte:
  sammeln   je Plattform: ordnet jede ausgelieferte Datei einem Bestandteil zu (NuGet-Pakete aus
            Lernplattform.deps.json bzw. project.assets.json, der Rest aus bestandteile.json) und liest
            Lizenzangabe und Lizenzdateien aus dem Paket. Eine Datei ohne Bestandteil oder ein Bestandteil
            ohne Lizenztext ist ein FEHLER (Rueckgabe 1): "jede ausgelieferte Datei steht in der Liste".
  schreiben aus einer oder mehreren Sammlungen: Uebersicht (THIRD_PARTY_NOTICES.txt, im Programm unter
            "Ueber" gezeigt) und Volltexte (THIRD_PARTY_LICENSES.txt, neben dem Programm und im Release).
  pruefen   die Uebersicht im Repo muss gleich der neu geschriebenen sein (sonst Unterschied ausgeben).

Aufrufe (python3 -I):
  erzeuge_lizenzen.py sammeln desktop <rid> <publish-ordner> <aus.json> [paketdatei ...]
  erzeuge_lizenzen.py sammeln android <project.assets.json> <apk> <aus.json>
  erzeuge_lizenzen.py sammeln desktop-programm <rid> <publish-ordner> <aus.json> [paketdatei ...]
    (Plan EE-28 Punkt 2: Starter ohne Fenster, NativeAOT, mit dem Godot-Export daneben; die Programmdatei ist eigen und
     enthaelt die Pakete des Starters aus src/Lernplattform.Starter/obj/project.assets.json und die AOT-Laufzeit von .NET)
  erzeuge_lizenzen.py sammeln android-programm <project.assets.json des Godot-Teils> <apk> <aus.json>
    (Plan EE-28 Punkt 3: die eine Godot-APK; Zusaetze mit "ein_programm": true und ihren Pfadmustern "pfade" zaehlen nur hier,
     NuGet-Pakete ohne eine Datei in der APK, z. B. Godot.SourceGenerators beim Bau, sind nicht ausgeliefert)
  erzeuge_lizenzen.py schreiben <uebersicht.txt> <volltexte.txt> <sammlung.json> ...
  erzeuge_lizenzen.py pruefen <THIRD_PARTY_NOTICES.txt im Repo> <sammlung.json> ...
"""
import hashlib
import io
import json
import os
import re
import shutil
import subprocess
import sys
import tarfile
import zipfile

HIER = os.path.dirname(os.path.abspath(__file__))
TEXTE = os.path.join(HIER, "texte")
NUGET = os.environ.get("NUGET_PACKAGES") or os.path.join(os.path.expanduser("~"), ".nuget", "packages")
LIZENZDATEI = re.compile(r"(?i)^(licen[cs]e|copying|third[-_]?party[-_]?notices|thirdpartynotices|notice)(\.(txt|md))?$")
# APK: Signatur (vom Signieren) und Bauergebnis (aus App und allen Paketen zusammengesetzt, Werkzeug des Workloads)
ANDROID_SIGNATUR = re.compile(r"^META-INF/([^/]+\.(SF|RSA|EC|DSA)|MANIFEST\.MF)$")
ANDROID_BAU = re.compile(r"^(AndroidManifest\.xml|resources\.arsc|classes[0-9]*\.dex|res/.+)$")
# eigene Dateien mit allgemeinem Namen zaehlen nur in den von vpk erzeugten Paketen (Pfad "paket:innen")
NUR_IM_PAKET = {"AppRun", ".DirIcon", "Info.plist", "PkgInfo", "sq.version", "setup.ico"}
# Phase 13 Welle 2 (Weisung P12-17): dasselbe Werkzeug sammelt auch fuer das Stadtbau-Werkzeug (LIZENZ_PROGRAMM=Stadtbau:
# Stadtbau.deps.json, Programmdatei Stadtbau.exe, Titel der Texte); ohne Angabe wie bisher die Lernplattform
PROGRAMM = os.environ.get("LIZENZ_PROGRAMM", "Lernplattform")
TITEL = "Fachinformatiker Stadtbau" if PROGRAMM == "Stadtbau" else "Fachinformatiker Lernplattform"
PLATTFORMEN = "Windows und Android" if PROGRAMM == "Stadtbau" else "Windows, Linux, macOS und Android"


def fehler(text):
    print("FEHLER: " + text)


def lade_bestandteile():
    with open(os.path.join(HIER, "bestandteile.json"), encoding="utf-8") as d:
        return json.load(d)


def nuspec(ordner):
    for name in sorted(os.listdir(ordner)):
        if name.endswith(".nuspec"):
            with open(os.path.join(ordner, name), encoding="utf-8-sig") as d:
                return d.read()
    return ""


def feld(text, muster):
    m = re.search(muster, text, re.S)
    return m.group(1).strip() if m else ""


def paket_info(paket_id, version, bestand, ordner=None):
    """Lizenz, Quelle und Lizenztexte eines NuGet-Pakets aus dem lokalen Paketordner (oder einem Workload-Paket)."""
    if ordner is None:
        # NuGet-Ordner, sonst Workload-/Laufzeitpakete unter packs/ (z. B. Microsoft.NETCore.App.Host.<rid>)
        kandidaten = [os.path.join(NUGET, paket_id.lower(), version.lower())]
        for wurzel in paketwurzeln()[1:]:
            kandidaten += [os.path.join(wurzel, e, version) for e in os.listdir(wurzel) if e.lower() == paket_id.lower()]
        ordner = next((k for k in kandidaten if os.path.isdir(k)), kandidaten[0])
    if not os.path.isdir(ordner):
        return None
    spec = nuspec(ordner)
    lizenz = feld(spec, r'<license type="expression">([^<]+)<')
    if not lizenz and feld(spec, r'<license type="file">([^<]+)<'):
        lizenz = "Datei " + feld(spec, r'<license type="file">([^<]+)<') + " im Paket"
    lizenz = lizenz or feld(spec, r"<licenseUrl>([^<]+)<")
    quelle = feld(spec, r'<repository [^>]*url="([^"]+)"') or feld(spec, r"<projectUrl>([^<]+)<")
    if not spec:
        for anfang, angabe in sorted(bestand.get("ohne_nuspec", {}).items()):
            if paket_id.startswith(anfang + "."):
                lizenz, quelle = angabe["lizenz"], angabe["quelle"]
                break
    texte = []
    for name in sorted(os.listdir(ordner)):
        if LIZENZDATEI.match(name) and os.path.isfile(os.path.join(ordner, name)):
            texte.append(("Paket " + paket_id + " " + version + ": " + name, lies(os.path.join(ordner, name))))
    if not any(not t[0].lower().endswith(("third-party-notices.txt", "thirdpartynotices.txt")) for t in texte):
        for anfang, datei in sorted(bestand["texte_fuer_pakete"].items()):
            if paket_id == anfang or paket_id.startswith(anfang + "."):
                texte.insert(0, (datei, lies(os.path.join(TEXTE, datei))))
                break
    return {"id": paket_id, "version": version, "lizenz": lizenz, "quelle": quelle,
            "copyright": feld(spec, r"<copyright>([^<]+)<"), "texte": texte}


def lies(pfad):
    with open(pfad, encoding="utf-8-sig", errors="replace") as d:
        return d.read().replace("\r\n", "\n").strip() + "\n"


EIN_PROGRAMM = False


def zusaetze(bestand, rid):
    # Plan EE-28 Punkt 3: Zusaetze der einen Godot-APK nur im Aufruf sammeln android-programm
    # Phase 13 Welle 3b (Weisung P12-19 Abschnitt 2.6): Feld "programme" (ohne = beide Programme) ordnet einen Zusatz nur
    # einem Programm zu; die Pakete des vollen Katalogs liefert nur das Stadtbau-Werkzeug aus
    for z in bestand["zusaetze"]:
        if z.get("ein_programm", False) != EIN_PROGRAMM and z.get("ein_programm", False):
            continue
        if rid in z.get("plattformen", [rid]) and PROGRAMM in z.get("programme", [PROGRAMM]):
            yield z


def ergebnis(art, rid, dateien, pakete, bestand, ohne):
    eintraege = {}
    for p in pakete.values():
        eintraege[p["id"]] = p
    for z in zusaetze(bestand, rid):
        eintraege[z["id"]] = {"id": z["id"], "version": z["version"], "lizenz": z["lizenz"], "quelle": z["quelle"],
                              "copyright": "", "beschreibung": z["beschreibung"],
                              "texte": [(t, lies(os.path.join(TEXTE, t))) for t in z["texte"]]}
    leer = [e["id"] for e in eintraege.values() if not e["texte"]]
    for i in leer:
        fehler("kein Lizenztext fuer " + i)
    for d in ohne:
        fehler("Datei ohne Bestandteil: " + d)
    return {"art": art, "rid": rid, "dateien": dateien, "bestandteile": eintraege}, bool(leer or ohne)


def zuordnung_deps(ordner, rid, datei=None):
    """Datei (Name) -> (Paket, Version) aus <Programm>.deps.json (Lernplattform oder Stadtbau). Mit datei: eine andere
    deps.json (Godot-Teil, Phase 1), dann ohne Programmdatei des .NET-Starters (der Godot-Teil startet ueber Spiel.exe)."""
    with open(datei or os.path.join(ordner, PROGRAMM + ".deps.json"), encoding="utf-8") as d:
        deps = json.load(d)
    ziel = deps["targets"][deps["runtimeTarget"]["name"]]
    karte, laufzeit = {}, None
    for schluessel, eintrag in ziel.items():
        name, version = schluessel.split("/")
        art = deps["libraries"][schluessel]["type"]
        if art == "project":
            continue
        if art == "runtimepack":
            name = name.replace("runtimepack.", "")
            laufzeit = version
        for gruppe in ("runtime", "native", "resources"):
            for pfad in eintrag.get(gruppe, {}):
                karte[os.path.basename(pfad)] = (name, version)
    if laufzeit is None and datei is None:
        raise SystemExit("FEHLER: keine Laufzeit in deps.json (nicht self-contained?)")
    if datei is None:
        host = ("Microsoft.NETCore.App.Host." + rid, laufzeit)
        karte[PROGRAMM] = host
        karte[PROGRAMM + ".exe"] = host
    # native Symboldateien (z. B. libSkiaSharp.pdb) gehoeren zum Paket der gleichnamigen Bibliothek
    for name, wert in list(karte.items()):
        stamm, endung = os.path.splitext(name)
        if endung in (".dll", ".so", ".dylib"):
            karte.setdefault(stamm + ".pdb", wert)
    return karte


# Phase 1 Godot (Plan GP-14 Schritt 7): der Godot-Teil liegt im Paket unter spiel/ (Windows) bzw. in den Assets der APK
# (.godot/mono/publish/<abi>/). Seine .NET-Pakete ordnet die deps.json des Godot-Teils zu, eigene Baugruppen sind "eigen",
# das Godot-Programm (Spiel.exe, Projektdaten) der Bestandteil "Godot Engine" aus bestandteile.json.
# S 0.82.0 (Weisung P12-959): ebenso die 3D-Ansicht des Werkzeugs in Godot unter ansicht/ (deps.json Stadtbau.Godot).
SPIEL_DESKTOP = re.compile(r"(^|/)(spiel|ansicht)/")
GODOT_DEPS = "Lernplattform.Godot.deps.json"
GODOT_DEPS_WERKZEUG = "Stadtbau.Godot.deps.json"
GODOT_EIGEN = re.compile(r"^Lernplattform\.(Godot|Core|Engine|Grundlagen)\.(dll|pdb)$|^Lernplattform\.Godot\.(deps|runtimeconfig)\.json$"
                         r"|^Stadtbau\.(Godot|Core|Flaeche)\.(dll|pdb)$|^Stadtbau\.Godot\.(deps|runtimeconfig)\.json$")
# Weisung EE-W14/EE-W21 Punkt 2: Arkade-Pakete der Arkade-Liste (werkzeuge/godot/arkade_pakete.sh). PC unter spiel/arkade/<kennung>/,
# Mac unter Spiel.app/Contents/Resources/arkade/<kennung>/, Android unter assets/arkade_apk/<kennung>/. Kopf (arkade.json) und
# Projektdaten (spiel.pck) sind eigene Arbeit; die enthaltene Fremdgrafik steht als eigener Bestandteil (ohne Dateien) in
# bestandteile.json (Quaternius, Herkunft arkade/<kennung>/LIZENZ.md bzw. modelle/HERKUNFT.md).
ARKADE_PAKET = re.compile(r"(^|/)arkade(_apk)?/arkade_[a-z0-9_]+/(arkade\.json|spiel\.pck)$")


# S 0.84.0 (Weisung P12-1008): die Werkzeug-APK traegt die 3D-Ansicht des Werkzeugs in Godot (Projekt src/Stadtbau.Godot)
GODOT_PROJEKT = os.path.join(HIER, "..", "..", "src", "Stadtbau.Godot" if PROGRAMM == "Stadtbau" else "Lernplattform.Godot")
GODOT_ASSETS_DEPS = "assets/.godot/mono/publish/arm64/" + (GODOT_DEPS_WERKZEUG if PROGRAMM == "Stadtbau" else GODOT_DEPS)


def godot_assets_wurzeln():
    """Oberste Namen des Godot-Projekts, wie der Godot-Export sie unter assets/ ablegt (dazu Godots eigene Dateien)."""
    namen = {".godot", "project.binary", "_cl_", "assets.sparsepck"}
    if os.path.isdir(GODOT_PROJEKT):
        namen |= set(os.listdir(GODOT_PROJEKT))
    return namen


def zuordnung_godot_apk(z):
    """Android: Karte des Godot-Teils aus seiner deps.json in der APK (leer ohne Godot-Teil)."""
    if GODOT_ASSETS_DEPS not in z.namelist():
        return {}
    import tempfile
    with tempfile.TemporaryDirectory() as ordner:
        arbeit = os.path.join(ordner, os.path.basename(GODOT_ASSETS_DEPS))
        with open(arbeit, "wb") as d:
            d.write(z.read(GODOT_ASSETS_DEPS))
        return zuordnung_deps(None, "android-arm64", arbeit)


def zuordnung_godot(ordner, rid):
    """Karte des Godot-Teils (leer, wenn das Paket keinen hat)."""
    for wurzel, _, dateien in os.walk(ordner):
        for deps in (GODOT_DEPS, GODOT_DEPS_WERKZEUG):
            if deps in dateien:
                return zuordnung_deps(ordner, rid, os.path.join(wurzel, deps))
    return {}


def godot_bestandteil(name, karte, pakete, bestand, ohne, pfad):
    """Bestandteil einer Datei des Godot-Teils, None = ohne Zuordnung (dann in ohne)."""
    if GODOT_EIGEN.match(name):
        return "eigen"
    if name in karte:
        paket_id, version = karte[name]
        if paket_id not in pakete:
            info = paket_info(paket_id, version, bestand)
            if info is None:
                fehler("Paket nicht im NuGet-Ordner: %s %s" % (paket_id, version))
                ohne.append(pfad)
                return None
            pakete[paket_id] = info
        return paket_id
    ohne.append(pfad)
    return None


def paketinhalt(pfad):
    """Dateinamen in einer Paketdatei (nupkg/zip, AppImage) oder die Datei selbst."""
    if pfad.endswith((".nupkg", ".zip")):
        with zipfile.ZipFile(pfad) as z:
            return [n for n in z.namelist() if not n.endswith("/") and not n.startswith(("_rels/", "package/"))
                    and n not in ("[Content_Types].xml",) and not n.endswith(".nuspec")]
    if pfad.endswith(".tar.gz"):
        with tarfile.open(pfad) as t:
            return [m.name for m in t.getmembers() if m.isfile()] + [os.path.basename(pfad)]
    if pfad.endswith(".AppImage"):
        versatz = subprocess.run([pfad, "--appimage-offset"], check=True, capture_output=True, text=True).stdout.strip()
        liste = subprocess.run(["unsquashfs", "-o", versatz, "-lc", pfad], check=True, capture_output=True, text=True).stdout
        return [z.split("squashfs-root/", 1)[1] for z in liste.splitlines() if z.startswith("squashfs-root/")] + [os.path.basename(pfad)]
    return [os.path.basename(pfad)]


# im Ordner oben, im Velopack-Paket (.nupkg) und AppImage unter einem Vorsatz-Ordner
# Mac-Fix A 1.68.1: Inhalt des einen Programms am Mac (Buendel Lernplattform.app, im Paket unter einem Vorsatz-Ordner)
MAC_BUENDEL = re.compile(r"(^|/)Contents/")
GODOT_OBEN = re.compile(r"(^|/)(data_(Lernplattform|Stadtbau)\.Godot_[^/]+/|arkade/|Spiel(\.exe|\.pck)?$)")
STARTER_ASSETS = os.path.join(HIER, "..", "..", "src", "Lernplattform.Starter", "obj", "project.assets.json")


def starter_pakete(rid, bestand):
    """Plan EE-28 Punkt 2: NuGet-Pakete, die in die NativeAOT-Programmdatei des Starters uebersetzt sind (alle Pakete seines
    Ziels in project.assets.json, dazu Laufzeit und ILCompiler von .NET fuer diesen rid aus dem NuGet-Ordner)."""
    with open(STARTER_ASSETS, encoding="utf-8") as d:
        daten = json.load(d)
    ziel = next((v for k, v in daten["targets"].items() if k.endswith("/" + rid)), None)
    if ziel is None:
        raise SystemExit("FEHLER: kein Ziel %s in %s" % (rid, STARTER_ASSETS))
    pakete, fehlend, karte = {}, [], {}
    namen = [tuple(k.split("/")) for k, e in sorted(ziel.items()) if e.get("type") == "package"]
    # native Bibliotheken der Pakete, die dotnet publish neben die Programmdatei legt (z. B. libe_sqlite3.so)
    for k, e in ziel.items():
        if e.get("type") == "package":
            for gruppe in ("native", "runtimeTargets"):
                for pfad in e.get(gruppe, {}):
                    karte[os.path.basename(pfad)] = k.split("/")[0]
    for kennung in ("runtime.%s.microsoft.dotnet.ilcompiler" % rid, "microsoft.netcore.app.runtime.%s" % rid):
        ordner = os.path.join(NUGET, kennung)
        versionen = sorted((v for v in os.listdir(ordner) if v.startswith("10.")), key=versionsschluessel) if os.path.isdir(ordner) else []
        if not versionen:
            fehlend.append(kennung)
            continue
        namen.append((kennung, versionen[-1]))
    for name, version in namen:
        info = paket_info(name, version, bestand)
        if info is None:
            fehlend.append(name)
            continue
        pakete[info["id"]] = info
    for name in fehlend:
        fehler("Paket des Starters nicht im NuGet-Ordner: " + name)
    return pakete, fehlend, karte


def sammeln_desktop(rid, ordner, aus, paketdateien):
    bestand = lade_bestandteile()
    # Mac-Fix A 1.68.1 (EE-W41): am Mac gibt es keinen Starter, das Programm ist das Godot-Buendel (mac_programm.sh)
    mac_programm = EIN_PROGRAMM and rid.startswith("osx-")
    if mac_programm:
        karte, starter, starter_fehlend, starter_karte = {}, {}, [], {}
    elif EIN_PROGRAMM:
        karte = {}
        starter, starter_fehlend, starter_karte = starter_pakete(rid, bestand)
    else:
        karte = zuordnung_deps(ordner, rid)
    eigen = set(bestand["eigen"]["dateien"])
    fremd = {d: z["id"] for z in zusaetze(bestand, rid) for d in z["dateien"]}
    namen = []
    for wurzel, _, dateien in os.walk(ordner):
        for name in dateien:
            namen.append(os.path.relpath(os.path.join(wurzel, name), ordner).replace(os.sep, "/"))
    for paketdatei in paketdateien:
        namen += [os.path.basename(paketdatei) + ":" + n for n in paketinhalt(paketdatei)]
    godot = zuordnung_godot(ordner, rid)
    fremd_godot = {d: z["id"] for z in zusaetze(bestand, rid) if z.get("godot") for d in z["dateien"]}
    dateien, pakete, ohne = {}, {}, []
    for pfad in sorted(set(namen)):
        name = pfad.rsplit("/", 1)[-1].rsplit(":", 1)[-1]
        innen = pfad.rsplit(":", 1)[-1]
        if mac_programm and MAC_BUENDEL.search(innen):
            # Godot-Buendel Lernplattform.app: Programm und Projektdaten tragen den Namen des Programms statt "Spiel"
            # (mac_programm.sh benennt sie um), es sind dieselben Godot-Dateien; Symbol, Lizenz und Velopack wie bisher
            if ":" in pfad and name.endswith(".__symlink"):
                # vpk legt Verknuepfungen im Paket als <Name>.__symlink ab (Vorprobe 52430409642: sq.version)
                name = name[:-len(".__symlink")]
            godot_name = {PROGRAMM: "Spiel", PROGRAMM + ".pck": "Spiel.pck"}.get(name, name)
            if ARKADE_PAKET.search(innen) or name in eigen:
                dateien[pfad] = "eigen"
            elif name in fremd and name not in fremd_godot:
                dateien[pfad] = fremd[name]
            else:
                art = fremd_godot.get(godot_name) or godot_bestandteil(godot_name, godot, pakete, bestand, ohne, pfad)
                if art:
                    dateien[pfad] = art
            continue
        if EIN_PROGRAMM and name in (PROGRAMM, PROGRAMM + ".exe") and (":" in pfad or "/" not in pfad):
            # Starter (NativeAOT): eigene Programmdatei, die uebersetzten Pakete stehen als Bestandteile daneben
            dateien[pfad] = "eigen"
            continue
        if EIN_PROGRAMM and name in starter_karte and (":" in pfad or "/" not in pfad) and not GODOT_OBEN.search(innen):
            dateien[pfad] = starter_karte[name]
            continue
        if SPIEL_DESKTOP.search(innen) or (EIN_PROGRAMM and GODOT_OBEN.search(innen)):
            if ARKADE_PAKET.search(pfad.rsplit(":", 1)[-1]):
                dateien[pfad] = "eigen"
                continue
            art = fremd_godot.get(name) or godot_bestandteil(name, godot, pakete, bestand, ohne, pfad)
            if art:
                dateien[pfad] = art
            continue
        if ":" in pfad and name.endswith(".__symlink"):
            # vpk (macOS) legt Verknuepfungen im Paket als <Name>.__symlink ab; sie zaehlt wie die Datei selbst
            name = name[:-len(".__symlink")]
        im_paket = ":" in pfad
        if (name in eigen and (im_paket or ("/" not in pfad and name not in NUR_IM_PAKET))) or (
                "/" not in pfad and name.endswith("-AppImage.tar.gz")):
            # das tar.gz ist nur eine Huelle um das AppImage (dessen Inhalt wird mitgezaehlt)
            dateien[pfad] = "eigen"
        elif name.endswith(".pkg") and rid.startswith("osx-"):
            # Installer-Huelle von vpk; ihr Inhalt ist der des Pakets (.nupkg), das mit uebergeben wird
            dateien[pfad] = "Velopack-Programme"
        elif name in fremd:
            dateien[pfad] = fremd[name]
        elif name in karte:
            paket_id, version = karte[name]
            if paket_id not in pakete:
                info = paket_info(paket_id, version, bestand)
                if info is None:
                    fehler("Paket nicht im NuGet-Ordner: %s %s" % (paket_id, version))
                    ohne.append(pfad)
                    continue
                pakete[paket_id] = info
            dateien[pfad] = paket_id
        else:
            ohne.append(pfad)
    if EIN_PROGRAMM:
        pakete.update(starter)
        ohne += ["Paket des Starters fehlt: " + n for n in starter_fehlend]
    daten, rot = ergebnis("desktop", rid, dateien, pakete, bestand, ohne)
    schreibe_json(aus, daten)
    print("%s: %d Dateien, %d Bestandteile, %d ohne Zuordnung" % (rid, len(namen), len(daten["bestandteile"]), len(ohne)))
    return 1 if rot else 0


def sammeln_android(assets, apk, aus):
    """APK: .NET-Bibliotheken stecken gebuendelt in lib/arm64-v8a; jedes Paket aus project.assets.json zaehlt."""
    bestand = lade_bestandteile()
    with open(assets, encoding="utf-8") as d:
        daten = json.load(d)
    ziel = next(v for k, v in daten["targets"].items() if "android" in k and "/" in k)
    karte, pakete, fehlend, pfade = {}, {}, [], {}
    for schluessel, eintrag in sorted(ziel.items()):
        if eintrag.get("type") != "package":
            continue
        name, version = schluessel.split("/")
        info = paket_info(name, version, bestand)
        if info is None:
            fehler("Paket nicht im NuGet-Ordner: %s %s" % (name, version))
            fehlend.append(name)
            continue
        pakete[name] = info
        for gruppe in ("runtime", "native", "runtimeTargets"):
            for pfad in eintrag.get(gruppe, {}):
                karte[os.path.basename(pfad)] = name
        # Java-/Kotlin-Teile (.aar/.jar im Paket, auch ein classes.jar darin) landen mit ihrem Pfad in der APK
        # Bei gleichem Pfad in mehreren Paketen (Kotlin-Metadaten, R.txt) gilt das erste nach Namen.
        for innen in archivinhalt(os.path.join(NUGET, name.lower(), version.lower())):
            pfade.setdefault(innen, name)
            # native Bibliothek eines .aar (jni/<abi>/lib.so) liegt in der APK unter lib/<abi>/
            if innen.startswith("jni/") and innen.endswith(".so"):
                karte.setdefault(os.path.basename(innen), name)
    # Laufzeit und Android-Teile von .NET (Workload-Pakete, nicht in project.assets.json)
    laufzeit = []
    for name, version, ordner in laufzeit_android():
        info = paket_info(name, version, bestand, ordner)
        if info is None:
            continue
        pakete[name] = info
        laufzeit.append(name)
        for wurzel, _, namen in os.walk(ordner):
            for datei in namen:
                if datei.endswith((".so", ".dll", ".jar", ".dex")):
                    karte.setdefault(datei, name)
    sdk = next((n for n in laufzeit if n.lower() == "microsoft.android.sdk.linux"), None)
    dateien, ohne = {}, ["Paket fehlt: " + n for n in fehlend]
    # Welle G5a (A 1.50.0): Zusaetze mit eigenen Dateien in den Assets der APK (Texturen)
    fremd = {d: z["id"] for z in zusaetze(bestand, "android-arm64") for d in z["dateien"]}
    with zipfile.ZipFile(apk) as z:
        namen = [n for n in z.namelist() if not n.endswith("/")]
        godot = zuordnung_godot_apk(z)
    # Phase 1 Godot: Projekt des Godot-Teils unter assets/ (eigen, ausser .NET-Paketen) und seine Bibliotheken
    godot_wurzeln = godot_assets_wurzeln() if godot else set()
    fremd_godot = {d: z["id"] for z in zusaetze(bestand, "android-arm64") if z.get("godot") for d in z["dateien"]}
    # Plan EE-28 Punkt 3: Pfadmuster der Zusaetze der einen Godot-APK (Gradle-Bau: Godot-Bauvorlage, AndroidX, Kotlin)
    muster = [(re.compile(m), z["id"]) for z in zusaetze(bestand, "android-arm64") if z.get("ein_programm") for m in z.get("pfade", [])]
    for pfad in sorted(namen):
        name = pfad.rsplit("/", 1)[-1]
        treffer = next((i for m, i in muster if m.match(pfad)), None)
        if ANDROID_SIGNATUR.match(pfad):
            dateien[pfad] = "eigen"
        elif treffer:
            dateien[pfad] = treffer
        elif sdk and ANDROID_BAU.match(pfad):
            dateien[pfad] = sdk
        elif ARKADE_PAKET.match(pfad[len("assets/"):] if pfad.startswith("assets/") else ""):
            dateien[pfad] = "eigen"
        elif pfad.startswith("assets/") and name in fremd:
            dateien[pfad] = fremd[name]
        elif godot and pfad.startswith("assets/") and (pfad.split("/")[1] in godot_wurzeln or pfad.endswith(".remap")):
            art = godot_bestandteil(name, godot, pakete, bestand, [], pfad) or "eigen"
            dateien[pfad] = art
        elif godot and pfad.startswith("lib/arm64-v8a/") and name in fremd_godot:
            dateien[pfad] = fremd_godot[name]
        elif kotlin_paket(pfad, pakete):
            dateien[pfad] = kotlin_paket(pfad, pakete)
        elif pfad in pfade:
            dateien[pfad] = pfade[pfad]
        elif pfad.startswith("lib/arm64-v8a/libaot-") and name.endswith(".so"):
            # vorab uebersetzte .NET-Bibliothek (AOT): gehoert zum Bestandteil der Bibliothek
            bibliothek = name[len("libaot-"):-len(".so")]
            if bibliothek.startswith(("Lernplattform.", "Stadtbau.")):
                dateien[pfad] = "eigen"
            elif bibliothek in karte:
                dateien[pfad] = karte[bibliothek]
            elif sdk and bibliothek == "_Microsoft.Android.Resource.Designer.dll":
                dateien[pfad] = sdk
            else:
                ohne.append(pfad)
                # Hinweis fuer die Zuordnung: wo liegt die Bibliothek unter den Paketwurzeln?
                for wurzel in paketwurzeln():
                    for ort, _, liste in os.walk(wurzel):
                        if bibliothek in liste:
                            print("Hinweis: %s liegt in %s" % (bibliothek, ort))
        elif name in karte:
            dateien[pfad] = karte[name]
        elif sdk and pfad.startswith("lib/arm64-v8a/") and (
                name.startswith(("libassembl", "libxa", "libarchive-dso-stub")) or name in ("libmonodroid.so", "libarc.bin.so")):
            # beim Bau erzeugt (gebuendelte .NET-Bibliotheken, App-Tabelle): Werkzeug des Android-Workloads
            dateien[pfad] = sdk
        else:
            ohne.append(pfad)
    # ein Workload-Paket zaehlt nur, wenn eine Datei der APK daraus stammt
    for name in laufzeit:
        if name not in dateien.values():
            pakete.pop(name)
    if EIN_PROGRAMM:
        # nur Pakete, aus denen eine Datei der APK stammt (Bau-Werkzeuge wie Godot.SourceGenerators liefern nichts aus)
        for name in [n for n in pakete if n not in dateien.values()]:
            print("android-programm: Paket %s liefert keine Datei in der APK (nicht ausgeliefert)" % name)
            pakete.pop(name)
    daten2, rot = ergebnis("android", "android-arm64", dateien, pakete, bestand, ohne)
    schreibe_json(aus, daten2)
    print("android: %d Dateien, %d Bestandteile, %d ohne Zuordnung" % (len(namen), len(daten2["bestandteile"]), len(ohne)))
    return 1 if rot else 0


def paketwurzeln():
    """Wo Workload-Pakete liegen: NuGet-Ordner und packs/ neben dotnet (DOTNET_ROOT, ~/.dotnet)."""
    wurzeln = [NUGET]
    for basis in (os.environ.get("DOTNET_ROOT"), os.path.join(os.path.expanduser("~"), ".dotnet"),
                  os.path.dirname(os.path.realpath(shutil.which("dotnet") or "/"))):
        if basis and os.path.isdir(os.path.join(basis, "packs")):
            wurzeln.append(os.path.join(basis, "packs"))
    return wurzeln


def versionsschluessel(v):
    return [(0, int(x), "") if x.isdigit() else (1, 0, x) for x in re.split(r"[.-]", v)]


def archivinhalt(ordner):
    """Pfade in den .aar/.jar/.zip eines Paketordners, auch in einem darin liegenden .jar oder .zip (classes.jar)."""
    gefunden = []
    if not os.path.isdir(ordner):
        return gefunden
    for wurzel, _, namen in os.walk(ordner):
        for datei in sorted(namen):
            if not datei.endswith((".aar", ".jar", ".zip")):
                continue
            try:
                with zipfile.ZipFile(os.path.join(wurzel, datei)) as z:
                    for innen in z.namelist():
                        if innen.endswith("/"):
                            continue
                        gefunden.append(innen)
                        if innen.endswith((".jar", ".zip")):
                            with zipfile.ZipFile(io.BytesIO(z.read(innen))) as j:
                                gefunden += [n for n in j.namelist() if not n.endswith("/")]
            except zipfile.BadZipFile:
                fehler("kein Archiv: " + os.path.join(wurzel, datei))
    return gefunden


def flach(text):
    return re.sub(r"[^a-z0-9]", "", text.lower())


def kotlin_paket(pfad, pakete):
    """Java-/Kotlin-Beigaben in der APK dem Paket zuordnen, aus dem sie stammen (sonst None = ohne Zuordnung).
    META-INF/<gruppe>_<artefakt>.version und <name>.properties -> Paket mit gleichem Namen (ohne "Xamarin.");
    kotlin/..., *.kotlin_builtins, META-INF/*.kotlin_module -> Kotlin-Standardbibliothek;
    DebugProbesKt.bin -> KotlinX Coroutines."""
    name = pfad.rsplit("/", 1)[-1]
    ids = sorted(pakete)
    def erstes(anfang):
        return next((i for i in ids if i.lower().startswith(anfang)), None)
    if pfad.startswith("kotlin/") or name.endswith((".kotlin_builtins", ".kotlin_module")):
        return erstes("xamarin.kotlin.stdlib")
    if name == "DebugProbesKt.bin":
        return erstes("xamarin.kotlinx.coroutines.core")
    if name.endswith((".version", ".properties")):
        stamm = name.rsplit(".", 1)[0].split("_", 1)[-1] if name.endswith(".version") else name.rsplit(".", 1)[0]
        gruppe = name.split("_", 1)[0] if name.endswith(".version") and "_" in name else ""
        for i in ids:
            ohne_x = flach(i[len("xamarin."):] if i.lower().startswith("xamarin.") else i)
            if ohne_x in (flach(gruppe.split(".")[0] + stamm), flach(stamm), flach(gruppe + stamm)):
                return i
    return None


def laufzeit_android():
    """Pakete der .NET-Android-Laufzeit (Workload oder NuGet), je Name die neueste Version zu .NET 10 bzw. API 36."""
    gefunden = {}
    for wurzel in paketwurzeln():
        for eintrag in sorted(os.listdir(wurzel)):
            klein = eintrag.lower()
            # CoreCLR und NativeAOT sind andere Laufzeiten, die dieser Bau nicht nutzt (Mono, libmonosgen)
            if not (klein.startswith(("microsoft.netcore.app.runtime.", "microsoft.android.runtime."))
                    and klein.endswith(("android-arm64", ".android")) and ".cross." not in klein
                    and ".coreclr." not in klein and ".nativeaot." not in klein) and klein != "microsoft.android.sdk.linux":
                continue
            for version in os.listdir(os.path.join(wurzel, eintrag)):
                if not version.startswith(("10.", "36.")):
                    continue
                alt = gefunden.get(klein)
                if alt is None or versionsschluessel(version) > versionsschluessel(alt[1]):
                    gefunden[klein] = (eintrag, version, os.path.join(wurzel, eintrag, version))
    for name, version, ordner in sorted(gefunden.values()):
        print("Android-Laufzeit: %s %s (%s)" % (name, version, ordner))
    return sorted(gefunden.values())


def schreibe_json(aus, daten):
    with open(aus, "w", encoding="utf-8", newline="\n") as d:
        json.dump(daten, d, ensure_ascii=False, indent=1, sort_keys=True)


def vereinigen(sammlungen):
    alle, wo = {}, {}
    for pfad in sammlungen:
        with open(pfad, encoding="utf-8") as d:
            s = json.load(d)
        for i, e in s["bestandteile"].items():
            alle[i] = e
            wo.setdefault(i, set()).add(s["rid"])
    return alle, wo


def uebersicht(alle, wo):
    z = [TITEL + " - Hinweise zu Fremdbestandteilen",
         "================================================================",
         "",
         "Diese Liste entsteht beim Bau (werkzeuge/lizenzen/erzeuge_lizenzen.py) aus den Dateien, die mit dem",
         "Programm ausgeliefert werden: " + PLATTFORMEN + ". Jede ausgelieferte Datei gehoert zu",
         "genau einem der Bestandteile unten. Lizenz und Quelle stammen aus der Paketbeschreibung (.nuspec) bzw.",
         "aus werkzeuge/lizenzen/bestandteile.json. Die vollstaendigen Lizenztexte stehen in der Datei",
         "THIRD_PARTY_LICENSES.txt neben dem Programm und auf der Release-Seite",
         "(github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases).",
         "",
         "Bestandteil (Version) | Lizenz | Quelle | Plattformen", ""]
    for i in sorted(alle, key=str.lower):
        e = alle[i]
        z.append("- %s (%s) | %s | %s | %s" % (e["id"], e["version"], e["lizenz"] or "(keine Angabe)",
                                               e["quelle"] or "-", ", ".join(sorted(wo[i]))))
        if e.get("beschreibung"):
            z.append("  " + e["beschreibung"])
    z += ["", "Nicht ausgeliefert (nur Tests und Bau): xunit.v3, Microsoft.Testing.Platform, vpk, Python-Werkzeuge."]
    return "\n".join(z) + "\n"


def volltexte(alle):
    z = [TITEL + " - Lizenztexte der Fremdbestandteile", "=" * (len(TITEL) + 36), "",
         "Uebersicht: THIRD_PARTY_NOTICES.txt. Gleiche Texte stehen nur einmal, spaeter mit Verweis.", ""]
    bekannt = {}
    for i in sorted(alle, key=str.lower):
        e = alle[i]
        z += ["#" * 78, "%s (%s), Lizenz %s" % (e["id"], e["version"], e["lizenz"] or "(keine Angabe)")]
        if e.get("copyright"):
            z.append("Copyright laut Paket: " + e["copyright"])
        z.append("")
        for name, text in e["texte"]:
            summe = hashlib.sha256(text.encode("utf-8")).hexdigest()
            if summe in bekannt:
                z += ["[%s: gleicher Text wie bei %s]" % (name, bekannt[summe]), ""]
            else:
                bekannt[summe] = e["id"] + ", " + name
                z += ["--- " + name + " ---", text]
    return "\n".join(z).rstrip("\n") + "\n"


def main_pruefen(repo_datei, sammlungen, repo_volltexte=None):
    """Die Uebersicht im Repo (im Programm eingebettet) muss gleich der aus den Sammlungen erzeugten sein,
    ebenso die Volltexte im Repo (repo_volltexte, ebenfalls eingebettet)."""
    alle, wo = vereinigen(sammlungen)
    neu = uebersicht(alle, wo)
    with open(repo_datei, encoding="utf-8") as d:
        alt = d.read().replace("\r\n", "\n")
    if alt != neu:
        import difflib
        print("FEHLER: THIRD_PARTY_NOTICES.txt im Repo weicht von der neu erzeugten Liste ab:")
        sys.stdout.writelines(difflib.unified_diff(alt.splitlines(True), neu.splitlines(True), "Repo", "neu"))
        # ganze neue Liste zum Uebernehmen (nach Pruefung von Hand ins Repo)
        print("===== ANFANG neue THIRD_PARTY_NOTICES.txt =====")
        sys.stdout.write(neu)
        print("===== ENDE neue THIRD_PARTY_NOTICES.txt =====")
        return 1
    print("THIRD_PARTY_NOTICES.txt gleich der neu erzeugten Liste (%d Bestandteile)" % len(alle))
    if repo_volltexte is None:
        return 0
    # Phase 8 W2 (Weisung P8-3, Sammelliste 74): die Volltexte sind im Programm eingebettet (Knopf
    # "Lizenzen" in den Optionen, auch in der APK) und muessen gleich den neu erzeugten sein
    neu = volltexte(alle)
    with open(repo_volltexte, encoding="utf-8") as d:
        alt = d.read().replace("\r\n", "\n")
    if alt != neu:
        import difflib
        print("FEHLER: THIRD_PARTY_LICENSES.txt im Repo weicht von den neu erzeugten Lizenztexten ab "
              "(neue Datei im Artefakt release-entwurf):")
        sys.stdout.writelines(difflib.unified_diff(alt.splitlines(True), neu.splitlines(True), "Repo", "neu"))
        return 1
    print("THIRD_PARTY_LICENSES.txt gleich den neu erzeugten Lizenztexten (%d Zeichen)" % len(neu))
    return 0


def main():
    befehl = sys.argv[1]
    if befehl == "sammeln" and sys.argv[2] == "desktop":
        return sammeln_desktop(sys.argv[3], sys.argv[4], sys.argv[5], sys.argv[6:])
    global EIN_PROGRAMM
    if befehl == "sammeln" and sys.argv[2] == "desktop-programm":
        EIN_PROGRAMM = True
        return sammeln_desktop(sys.argv[3], sys.argv[4], sys.argv[5], sys.argv[6:])
    if befehl == "sammeln" and sys.argv[2] == "android-programm":
        EIN_PROGRAMM = True
        return sammeln_android(sys.argv[3], sys.argv[4], sys.argv[5])
    if befehl == "sammeln" and sys.argv[2] == "android":
        return sammeln_android(sys.argv[3], sys.argv[4], sys.argv[5])
    if befehl == "schreiben":
        alle, wo = vereinigen(sys.argv[4:])
        for pfad, text in ((sys.argv[2], uebersicht(alle, wo)), (sys.argv[3], volltexte(alle))):
            with open(pfad, "w", encoding="utf-8", newline="\n") as d:
                d.write(text)
        print("geschrieben: %d Bestandteile" % len(alle))
        return 0
    if befehl == "pruefen":
        return main_pruefen(sys.argv[2], sys.argv[3:])
    raise SystemExit("unbekannter Aufruf")


if __name__ == "__main__":
    sys.exit(main())
