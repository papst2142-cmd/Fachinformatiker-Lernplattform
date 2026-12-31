#!/usr/bin/env python3
# A 1.68.4 (Weisungen EE-W56, EE-W56c, EE-W56d, EE-W56e): Belege aus der INSTALLIERTEN App, nur Belege (kein Tor).
# Bedient die App wie ein Mensch: Bild ansehen (Texterkennung tesseract, Knoepfe in Akzentfarbe), tippen bzw. klicken, Tasten.
#   arkade_belege.py android <geraet> <paket> <aus>     Emulator per adb (Geraet s24 = Handy hoch, lenovo = Tablet quer)
#   arkade_belege.py pc <programm> <aus>                Linux-Export unter Xvfb (xdotool, import, ffmpeg)
# Ablauf je Geraet:
#   X) Start, kleines X oben rechts auf der Startuebersicht: Zeile "knopf programm_beenden", danach kein Prozess mehr.
#   S) je Spiel der Arkade-Liste: Arkade -> Karte suchen (rollen) -> Spielen -> Ladehinweis -> 10 s -> verlassen -> wieder die
#      Liste. Video je Spiel. EE-W57: Handy und Tablet verlassen per Zurueck-Geste (App-Rueckweg, Zeile
#      "zurueck_taste im_spiel -> liste" je Spiel); PC per Esc (Pause) -> Verlassen, ohne Ausgang (Mangel des Spiels) das Fenster-X
#      (WM_DELETE_WINDOW): Zeile "fenster_x programm_ende", Prozess endet mit Code 0. Rollen: echtes Wischen (input swipe 900 ms),
#      jedes Ende eines Bildlaufs meldet die App (Zeile "arkade rollen wert="); bringt es die Karte nicht ins Bild, Rueckfall mit
#      Godots EnsureControlVisible (Neustart mit Schalter --arkade-karte <kennung>), der Grund steht im Protokoll.
#   N) Gegenprobe EE-W57 (nur Tablet): Schalter --arkade-geste-aus = Stand vor dem App-Rueckweg -> Laternenwacht bleibt stecken.
#   G) Gegenprobe Absturz-Marke: nach sauberem Ende Programm hart beenden, Neustart: KEIN Hinweis.
#   A) absichtlicher Absturz: Spiel laeuft, Programm hart beenden (am force-stop bzw. kill -9), Neustart: Hinweis, "Später".
#   F) Fehlerweg: Paket des Spiels Neustart nach dem Oeffnen der Liste veraendert -> Tafel mit dem neuen Satz; danach repariert.
# Ins Protokoll: Zeilen "BELEG ...", "LERNPROBE ..."-Zeilen der App, Bilder und kleine Videos als base64 ("BILD"/"VIDEO" in Stuecken),
# weil die Artefakte im Container nicht ladbar sind.
import base64, difflib, io, os, re, shutil, signal, subprocess, sys, time

ART = sys.argv[1]
SPIELE = [("arkade_neustart", "Neustart"), ("arkade_lichtleiter", "Lichtleiter"), ("arkade_laternenwacht", "Laternenwacht"),
          ("arkade_mechs", "Mechs"), ("arkade_aeterna_a", "Aeterna"), ("arkade_aeterna_b", "Drachen")]
if ART == "android":
    GERAET, PKG, AUS = sys.argv[2], sys.argv[3], sys.argv[4]
else:
    GERAET, PROGRAMM, AUS = "pc", sys.argv[2], sys.argv[3]
os.makedirs(AUS, exist_ok=True)
LOG = os.path.join(AUS, f"log_{GERAET}.txt")
_prozess = None
_lese = 0


def sh(*a, **k):
    return subprocess.run(list(a), capture_output=True, text=True, **k).stdout


FEHLER_ZAHL = 0


def beleg(*t):
    global FEHLER_ZAHL
    if any("FEHLER" in str(x) for x in t):
        FEHLER_ZAHL += 1   # Lauf 52846806654 war gruen trotz 8 FEHLER-Zeilen: jetzt wird der Job rot
    print("BELEG", GERAET, *t, flush=True)


def adb(*a):
    return sh("adb", "shell", *a)


# ---------- Geraet ----------
def log_start():
    global _prozess, _lese
    if ART == "android":
        if _prozess is not None:
            _prozess.kill()
        sh("adb", "logcat", "-c")
        time.sleep(0.5)
        _lese = len(zeilen())
        _prozess = subprocess.Popen(["adb", "logcat", "-v", "time", "-s", "godot:*"], stdout=open(LOG, "a"), stderr=subprocess.DEVNULL)


def app_start(zusatz=()):
    global _prozess, _lese
    log_start()
    if ART == "android" and zusatz:
        # Schalter am Handy im Start-Zusatz ee_args (ProbeArgumente; Godot 4.8 entfernt die Befehlszeile bei Start von aussen).
        # Lauf 52958347096: ohne --lernstart geht das Programm mit Schaltern gleich zur Stadt (StartSzene.LernStartBleibt), darum
        # wie handy_emulator.sh immer mit --lernstart vorn
        akt = adb("cmd", "package", "resolve-activity", "--brief", "-c", "android.intent.category.LAUNCHER", PKG).strip().splitlines()[-1].strip()
        aus = adb("am", "start", "-n", akt, "--es", "ee_args", ",".join(("--lernstart",) + tuple(zusatz)))
        beleg("start mit Schaltern", ",".join(zusatz), "->", aus.strip().replace("\n", " | ")[:160])
    elif ART == "android":
        adb("monkey", "-p", PKG, "-c", "android.intent.category.LAUNCHER", "1")
    else:
        daten = os.path.join(AUS, "daten_pc")
        os.makedirs(daten, exist_ok=True)
        _lese = len(zeilen())
        # stdbuf: der Export puffert GD.Print in eine Datei (flush_stdout_on_print im Release aus); ohne stdbuf kamen die
        # LERNPROBE-Zeilen erst beim Programmende an (Lauf 52857116126: "keine Zeile seite=arkade", obwohl die Liste offen war)
        env = dict(os.environ, XDG_DATA_HOME=daten, HOME=daten, LERNPLATTFORM_TON="aus")
        _prozess = subprocess.Popen(["stdbuf", "-oL", "-eL", PROGRAMM, "--resolution", "1280x800", "--position", "0,0", *zusatz], stdout=open(LOG, "a"),
                                    stderr=subprocess.STDOUT, env=env)
    return warte(r"LERNPROBE (bereit seite=start|seite=start|kopf start)", 90)


def app_hart_beenden():
    if ART == "android":
        adb("am", "force-stop", PKG)
    elif _prozess and _prozess.poll() is None:
        _prozess.send_signal(signal.SIGKILL)
        _prozess.wait()
    time.sleep(2)


def laeuft():
    if ART == "android":
        return bool(adb("pidof", PKG).strip())
    return _prozess is not None and _prozess.poll() is None


def bild_holen(name):
    pfad = os.path.join(AUS, f"{GERAET}_{name}.png")
    if ART == "android":
        with open(pfad, "wb") as d:
            d.write(subprocess.run(["adb", "exec-out", "screencap", "-p"], capture_output=True).stdout)
    else:
        sh("import", "-window", "root", pfad)
    return pfad


def tippen(x, y):
    if ART == "android":
        adb("input", "tap", str(int(x)), str(int(y)))
    else:
        sh("xdotool", "mousemove", str(int(x)), str(int(y)))
        time.sleep(0.2)
        sh("xdotool", "click", "1")


def zurueck():   # Zurueck-Taste des Handys bzw. Esc am PC
    if ART == "android":
        adb("input", "keyevent", "4")
    else:
        sh("xdotool", "key", "Escape")


def rollen(hoch=True):
    from PIL import Image
    w, h = Image.open(bild_holen("rollen")).size
    a, b = (int(h * 0.72), int(h * 0.38)) if hoch else (int(h * 0.38), int(h * 0.72))
    if ART == "android":
        adb("input", "swipe", str(w // 2), str(a), str(w // 2), str(b), "900")
    else:
        sh("xdotool", "mousemove", str(w // 2), str(a))
        sh("xdotool", "mousedown", "1")
        for i in range(1, 21):
            sh("xdotool", "mousemove", str(w // 2), str(a + (b - a) * i // 20))
            time.sleep(0.04)
        sh("xdotool", "mouseup", "1")
    time.sleep(1.5)


class Video:
    def __init__(self, name):
        self.name = f"{GERAET}_{name}"
        self.ziel = os.path.join(AUS, self.name + ".mp4")
        if ART == "android":
            self.p = subprocess.Popen(["adb", "shell", "screenrecord", "--time-limit", "120", "--bit-rate", "2000000", f"/sdcard/{self.name}.mp4"])
        else:
            self.p = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "x11grab", "-framerate", "15", "-video_size", "1280x800",
                                       "-i", os.environ.get("DISPLAY", ":99"), "-pix_fmt", "yuv420p", self.ziel], stdin=subprocess.PIPE)

    def ende(self):
        if ART == "android":
            adb("pkill", "-INT", "screenrecord")
            self.p.wait(timeout=30)
            time.sleep(2)
            sh("adb", "pull", f"/sdcard/{self.name}.mp4", self.ziel)
        else:
            try:
                self.p.communicate(b"q", timeout=20)
            except Exception:
                self.p.kill()
        klein = self.ziel.replace(".mp4", "_klein.mp4")
        sh("ffmpeg", "-y", "-loglevel", "error", "-i", self.ziel, "-vf", "scale='if(gt(iw,ih),480,-2)':'if(gt(iw,ih),-2,480)',fps=10",
           "-c:v", "libx264", "-crf", "34", "-preset", "veryslow", "-an", "-movflags", "+faststart", klein)
        ausgeben("VIDEO", klein)


def ausgeben(art, pfad):
    if not os.path.exists(pfad):
        print(art, os.path.basename(pfad), "fehlt", flush=True)
        return
    if art == "BILD":
        from PIL import Image
        b = Image.open(pfad).convert("RGB")
        k = b.resize((max(1, b.width // 3), max(1, b.height // 3)))
        f = io.BytesIO()
        k.save(f, "PNG", optimize=True)
        daten = f.getvalue()
    else:
        daten = open(pfad, "rb").read()
    t = base64.b64encode(daten).decode()
    stuecke = [t[i:i + 60000] for i in range(0, len(t), 60000)]
    for i, s in enumerate(stuecke):
        print(art, os.path.basename(pfad), f"{i + 1}/{len(stuecke)}", s, flush=True)


# ---------- Protokoll der App ----------
def zeilen():
    if ART == "android":
        return open(LOG, errors="replace").read().splitlines() if os.path.exists(LOG) else []
    return open(LOG, errors="replace").read().splitlines() if os.path.exists(LOG) else []


def merken():
    global _lese
    _lese = len(zeilen())


def warte(muster, sek):
    ende = time.time() + sek
    while time.time() < ende:
        for z in zeilen()[_lese:]:
            if re.search(muster, z):
                return z
        time.sleep(0.5)
    return None


def neue_probezeilen():
    return [z[z.index("LERNPROBE"):] for z in zeilen()[_lese:] if "LERNPROBE" in z]


# ---------- Sehen ----------
def woerter(pfad):
    # zweimal lesen: das Bild und dasselbe in Grau umgekehrt. Helle Schrift auf dunklen Knoepfen ("Zurück zur Halle", "Später")
    # liest tesseract nur umgekehrt (Lauf 52868144895: beide nie erkannt; lokal mit Umkehrung erkannt)
    from PIL import Image, ImageOps
    umg = pfad[:-4] + "_umgekehrt.png"
    ImageOps.invert(Image.open(pfad).convert("L")).save(umg)
    aus = []
    for q in (pfad, umg):
        tsv = sh("tesseract", q, "stdout", "-l", "deu", "--psm", "11", "tsv")
        for z in tsv.splitlines()[1:]:
            t = z.split("\t")
            if len(t) == 12 and t[11].strip() and float(t[10]) > 30:
                x, y, w, h = map(int, t[6:10])
                aus.append((re.sub(r"[^\wÄÖÜäöüß]", "", t[11]), x + w // 2, y + h // 2))
    os.remove(umg)
    return aus


def woerter_lage(pfad):
    # Artefakte sind im Container der Auswertung nicht ladbar und die Bilder im Protokoll klein: darum die gelesenen Woerter mit
    # Lage (volle Aufloesung) ins Protokoll, wenn ein Schritt scheitert
    from PIL import Image
    ws = woerter(pfad)
    beleg("woerter", os.path.basename(pfad), Image.open(pfad).size, " ".join(f"{w}@{x},{y}" for w, x, y in ws)[:1500])


def finde(ws, wort, schwelle=0.8):
    treffer = [(x, y) for t, x, y in ws if t and difflib.SequenceMatcher(None, t.lower(), wort.lower()).ratio() >= schwelle]
    return treffer


def knoepfe(pfad):   # Mitten der Knoepfe in Akzentfarbe (wie arkade_android_ursache.sh)
    from PIL import Image
    b = Image.open(pfad).convert("RGB")
    w, h = b.size
    p = b.load()
    treffer = set((x, y) for y in range(0, h, 3) for x in range(0, w, 3) if p[x, y][0] > 120 and p[x, y][1] < 90 and p[x, y][2] > 150)
    gesehen, teile = set(), []
    for s in sorted(treffer, key=lambda t: (t[1], t[0])):
        if s in gesehen:
            continue
        stapel, pkt = [s], []
        gesehen.add(s)
        while stapel:
            x, y = stapel.pop()
            pkt.append((x, y))
            for n in ((x + 3, y), (x - 3, y), (x, y + 3), (x, y - 3)):
                if n in treffer and n not in gesehen:
                    gesehen.add(n)
                    stapel.append(n)
        if len(pkt) >= 40:
            xs = [q[0] for q in pkt]
            ys = [q[1] for q in pkt]
            teile.append(((min(xs) + max(xs)) // 2, (min(ys) + max(ys)) // 2))
    return teile


def x_oben_rechts(pfad):   # das kleine X: dunkle bzw. abweichende Bildpunkte im Feld oben rechts (rechts 12 %, oben 9 %)
    from PIL import Image
    b = Image.open(pfad).convert("RGB")
    w, h = b.size
    # Android: oben liegt die Statusleiste (Akku, Netz); ohne den Abstand traf Lauf 52857116126 das Akku-Symbol (1058, 33)
    x0, y0, y1 = int(w * 0.88), (int(h * 0.045) if ART == "android" else 0), int(h * 0.095 if ART == "android" else h * 0.09)
    feld = b.crop((x0, y0, w, y1))
    grund = max(feld.getcolors(feld.width * feld.height), key=lambda c: c[0])[1]
    pkt = [(x, y) for y in range(feld.height) for x in range(feld.width)
           if sum(abs(a - c) for a, c in zip(feld.getpixel((x, y)), grund)) > 60]
    if not pkt:
        return None
    xs = [q[0] for q in pkt]
    ys = [q[1] for q in pkt]
    # das X ist der rechteste Haufen: nur Punkte im rechten Drittel des Felds
    rechts = [q for q in pkt if q[0] > max(xs) - feld.width // 3]
    xs = [q[0] for q in rechts]
    ys = [q[1] for q in rechts]
    return x0 + (min(xs) + max(xs)) // 2, y0 + (min(ys) + max(ys)) // 2


# ---------- Schritte ----------
def spaeter_tippen(p, ws, anlass):
    # Absturz-Hinweis: "Später" (nie "Senden"; Lauf 52868144895 tippte sonst Senden). Liest tesseract "Später" nicht, liegt der
    # umrandete Knopf rechts neben dem Akzent-Knopf "Senden" (Bild Lauf 52868144895); ohne beides Esc/Zurueck.
    sp = finde(ws, "Später", 0.8)
    se = finde(ws, "Senden", 0.8)
    k = knoepfe(p)
    if sp:
        beleg(anlass, "tippe Später")
        tippen(*sp[0])
    elif k and (se or len(k) == 1):
        from PIL import Image
        w = Image.open(p).size[0]
        kx, ky = min(k, key=lambda q: abs(q[0] - se[0][0]) + abs(q[1] - se[0][1])) if se else k[0]
        beleg(anlass, "Wort Später nicht erkannt, tippe rechts neben Senden")
        tippen(kx + w * (0.085 if w > 1000 and ART != "android" else 0.25), ky)
    else:
        beleg(anlass, "Esc/Zurueck (Escape = letzter Knopf = Später)")
        zurueck()


def zur_arkade():
    p = bild_holen("start")
    ws = woerter(p)
    for _ in range(3):
        # Absturz-Hinweis vom letzten harten Ende steht noch (Lauf 52902068228, Handy: zaehlte drei Knoepfe nicht, Esc/Zurueck
        # schloss den Hinweis nicht -> alle weiteren Spiele "Karte nicht gefunden"): erst den Hinweis an seinen Woertern erkennen
        if len(knoepfe(p)) == 3 and not finde(ws, "Später", 0.8) and not finde(ws, "Senden", 0.8):
            break
        spaeter_tippen(p, ws, "startseite ohne drei Knoepfe (Absturz-Hinweis?),")
        time.sleep(2)
        p = bild_holen("start")
        ws = woerter(p)
    t = finde(ws, "Arkade")
    k = knoepfe(p)
    # Das Wort "Arkade" steht dreimal auf der Karte (Kopfzeile, Titel, Knopf); nur der Knopf wirkt (Lauf 52846806654: PC tippte
    # auf den Titel, die Seite blieb). Darum der Akzent-Knopf, der einem Wort "Arkade" am naechsten liegt.
    # Handy hoch (Lauf 52857116126) traf so den Knopf "Spielen": die Startseite hat genau drei Knoepfe Lernen, Spielen, Arkade;
    # Arkade ist in jeder Anordnung (nebeneinander oder untereinander) der letzte in Lesereihenfolge.
    lese = sorted(k, key=lambda q: (q[1] // 60, q[0]))
    paare = sorted(((abs(kx - tx) + abs(ky - ty), (kx, ky)) for tx, ty in t for kx, ky in k))
    if len(lese) != 3:
        beleg("FEHLER Startseite ohne drei Knoepfe, nicht getippt")
        return False
    ziel = lese[-1] if len(lese) == 3 else (paare[0][1] if paare else (max(t, key=lambda q: q[1]) if t else None))
    beleg("startseite knoepfe", len(lese))
    if not ziel:
        beleg("FEHLER Knopf Arkade nicht gefunden")
        return False
    merken()
    tippen(*ziel)
    ok = warte(r"LERNPROBE seite=arkade", 60)
    beleg("arkade getippt", ziel, "seite=" + ("arkade" if ok else "FEHLER keine Zeile seite=arkade"))
    time.sleep(3)
    return bool(ok)


ROLLEN = {}   # je Spiel: Zahl der Wischzuege und der Zeilen "arkade rollen wert=" (Ursache, wenn das Rollen nicht wirkt)


def karte_suchen(wort, kennung=None, rueckfall=True):
    kennung = kennung or next(k for k, w in SPIELE if w == wort)
    zuege, enden = 0, []
    for richtung in (True, False):
        for _ in range(9):
            p = bild_holen("liste")
            ws = woerter(p)
            t = finde(ws, wort, 0.75)
            if t:
                tx, ty = t[0]
                # nur der Knopf derselben Karte: darunter UND in derselben Spalte (Tablet quer, Lauf 52868144895: "Lichtleiter"
                # traf den Knopf der Karte links daneben = Neustart)
                from PIL import Image
                breite = Image.open(p).size[0]
                unten = [k for k in knoepfe(p) if k[1] > ty - 20 and abs(k[0] - tx) < breite * 0.22]
                sp = [q for q in finde(ws, "Spielen") if q[1] > ty - 20 and abs(q[0] - tx) < breite * 0.22]
                # Tablet quer (Lauf 52902068228): "Mechs" startete Aeterna A (der eigene Knopf lag unter dem Bildrand). Darum gilt ein
                # Knopf nur, wenn zwischen dem eigenen Titel und ihm in derselben Spalte kein anderer Titel steht (sonst gehoert er zu
                # einer anderen Karte; dann weiter rollen). Lauf 52909394708 (PC): "naechster Titel ueber dem Knopf" war zu streng.
                titel = [(x, y) for _, w2 in SPIELE if w2 != wort for x, y in finde(ws, w2, 0.75)]

                def eigener(q):
                    return not any(ty + 15 < y < q[1] - 5 and abs(x - q[0]) < breite * 0.22 for x, y in titel)
                kand = sorted([q for q in unten + sp if eigener(q)], key=lambda q: (q[1] - ty) + abs(q[0] - tx))
                if kand:
                    if zuege:
                        beleg("rollen", kennung, "wischzuege", zuege, "bildlauf_enden", len(enden), "werte", ",".join(enden))
                    return kand[0]
            merken_rollen = len(zeilen())
            rollen(hoch=richtung)
            zuege += 1
            enden += [z.split("wert=")[-1].strip() for z in zeilen()[merken_rollen:] if "LERNPROBE arkade rollen wert=" in z]
    ROLLEN[kennung] = (zuege, enden)
    gerollt = any(not e.startswith("0 ") for e in enden)
    beleg("rollen", kennung, "Karte nach", zuege, "Wischzuegen nicht im Bild; bildlauf_enden", len(enden), "werte", ",".join(enden),
          "-> Ursache:", "das Wischen rollt die Liste nicht (keine Zeile der App)" if not enden else
          ("die Liste rollt (Werte ueber 0), die Texterkennung findet Titel oder Knopf nicht" if gerollt else "Bildlauf endet immer bei 0"))
    woerter_lage(bild_holen(f"{kennung}_liste_ohne_karte"))
    if not rueckfall:
        return None
    return karte_per_fokus(kennung)


def karte_per_fokus(kennung):
    # Rueckfall mit Godots eigenem Mittel: Neustart, Arkade, die App rollt selbst bis zur Karte (EnsureControlVisible) und gibt ihrem
    # Knopf "Spielen" den Fokus; die Probe drueckt ihn mit der Eingabetaste (ui_accept, wie Tastatur oder Controller)
    app_hart_beenden()
    app_start(("--arkade-karte", kennung))
    time.sleep(2)
    zur_arkade()
    z = warte(r"LERNPROBE arkade karte_gezeigt kennung=" + kennung, 20)
    time.sleep(1.5)
    ok = bool(z) and "fokus=ja" in z
    beleg("rollen", kennung, "rueckfall EnsureControlVisible + Fokus:", z[z.index("LERNPROBE"):].strip() if z else "keine Zeile",
          "" if ok else "FEHLER Karte nicht gezeigt")
    return "ENTER" if ok else None


def druecken(ziel):
    if ziel == "ENTER":
        if ART == "android":
            adb("input", "keyevent", "66")
        else:
            sh("xdotool", "key", "Return")
    else:
        tippen(*ziel)


def verlassen_geste(kennung):
    # EE-W57 Punkt 1/3: am Handy und Tablet verlaesst die Zurueck-Geste jedes Spiel ueber den App-Rueckweg (ohne Spielcode)
    merken()
    zurueck()
    z = warte(r"LERNPROBE arkade zurueck_taste im_spiel", 10)
    ende = warte(r"LERNPROBE arkade ende=" + kennung, 10)
    zeile = z[z.index("LERNPROBE"):].strip() if z else "keine Zeile"
    ok = bool(z) and "-> liste" in z and bool(ende)
    beleg("verlassen", kennung, "zurueck_taste im_spiel -> liste" if ok else "FEHLER Zurueck-Geste ohne Rueckweg:", zeile)
    return bild_holen(f"{kennung}_nach_geste"), ("Zurueck-Geste" if ok else None)


def atomname(d, a):
    try:
        return d.get_atom_name(a)
    except Exception as e:   # Lauf 52989406702: WM_PROTOCOLS = [None] auf frischem Xvfb -> BadAtom; Wert statt Abbruch zeigen
        return f"{a}({type(e).__name__})"


def fensterliste():
    # Lauf 52978112727 (Laternenwacht): das einzige Fenster (pid stimmt) hatte KEIN WM_DELETE_WINDOW in WM_PROTOCOLS, Drachen
    # im neuen Prozess schon. Godot setzt WM_PROTOCOLS nur einmal beim Anlegen des Fensters (display_server_x11.cpp
    # XSetWMProtocols). Wann es fehlt, zeigt diese Liste an mehreren Stellen (Start, je Spiel vor dem Tippen, nach 10 s):
    # je Fenster Prozessnummer, Sichtbarkeit, alle Atome von WM_PROTOCOLS und der Name.
    from Xlib import X, display
    d = display.Display()
    wm_del, pid_atom, prot_atom = d.intern_atom("WM_DELETE_WINDOW"), d.intern_atom("_NET_WM_PID"), d.intern_atom("WM_PROTOCOLS")
    liste, ziel = [], []
    try:
        kinder = d.screen().root.query_tree().children
    except Exception as e:
        return ["wurzel_fehler=" + type(e).__name__], []
    for w in kinder:
        try:
            p = w.get_full_property(pid_atom, X.AnyPropertyType)
            roh = w.get_full_property(prot_atom, X.AnyPropertyType)
            atome = ",".join(atomname(d, a) for a in roh.value) if roh else "fehlt"
            prot = w.get_wm_protocols() or ()
            name = w.get_wm_name() or ""
            sicht = w.get_attributes().map_state
            liste.append(f"{w.id:#x}:pid={int(p.value[0]) if p else '-'}:sicht={sicht}:del={'ja' if wm_del in prot else 'nein'}"
                         f":prot={atome}:{str(name)[:30]}")
            if wm_del in prot:
                ziel.append(w)
        except Exception as e:
            liste.append(f"{w.id:#x}:fehler={type(e).__name__}")
    return liste, ziel


def fenster_zeigen(anlass):
    if ART != "android":
        liste, _ = fensterliste()
        beleg("fensterliste", anlass, " ".join(liste) or "keine")


def fenster_x(anlass):
    # EE-W57 Punkt 2: am PC das Fenster-X (WM_DELETE_WINDOW an das Fenster des Programms, wie der Knopf in der Titelleiste)
    from Xlib import X, display, protocol
    d = display.Display()
    wm_del, wm_prot, pid_atom = d.intern_atom("WM_DELETE_WINDOW"), d.intern_atom("WM_PROTOCOLS"), d.intern_atom("_NET_WM_PID")
    ziel = []

    def suche(w):
        # Lauf 52958347096 (Laternenwacht): fenster=0, weil ein Fehler an EINEM Fenster (BadWindow) die Suche aller weiteren
        # abbrach; jetzt je Fenster einzeln, dazu die Fenster, die xdotool zum Prozess kennt
        try:
            p = w.get_full_property(pid_atom, X.AnyPropertyType)
            if p and _prozess and int(p.value[0]) == _prozess.pid and wm_del in (w.get_wm_protocols() or ()):
                ziel.append(w)
        except Exception:
            pass
        try:
            kinder = w.query_tree().children
        except Exception:
            kinder = []
        for k in kinder:
            suche(k)
    suche(d.screen().root)
    if not ziel and _prozess:
        for wid in sh("xdotool", "search", "--pid", str(_prozess.pid)).split():
            try:
                w = d.create_resource_object("window", int(wid))
                if wm_del in (w.get_wm_protocols() or ()):
                    ziel.append(w)
            except Exception:
                pass
    if not ziel:
        # Lauf 52967024902 (Laternenwacht): wieder fenster=0. Ursache sichtbar machen: alle Fenster der Wurzel mit
        # Prozessnummer, Name und WM_DELETE ins Protokoll; unter Xvfb laeuft nur unser Programm, darum dann das einzige
        # Fenster mit WM_DELETE nehmen (wie der Knopf der Titelleiste, der auch nur das Fenster kennt)
        liste, ziel = fensterliste()
        beleg("fenster_x", anlass, "ohne_pid prozess=" + str(_prozess.pid if _prozess else None), "lebt=" + ("ja" if laeuft() else "nein"),
              "fenster:", " ".join(liste) or "keine")
        if len(ziel) > 1:
            ziel = []
    merken()
    for w in ziel[:1]:
        w.send_event(protocol.event.ClientMessage(window=w, client_type=wm_prot, data=(32, [wm_del, X.CurrentTime, 0, 0, 0])))
        w.display.flush()   # Fenster aus fensterliste() haengen an einer eigenen Verbindung
    z = warte(r"LERNPROBE fenster_x programm_ende", 15)
    code = None
    try:
        code = _prozess.wait(timeout=30)
    except Exception:
        pass
    ok = bool(ziel) and bool(z) and code == 0
    beleg("fenster_x", anlass, "fenster=" + str(len(ziel)), (z[z.index("LERNPROBE"):].strip() if z else "keine Zeile"),
          "code=" + str(code), "sauber" if ok else "FEHLER nicht sauber")
    return ok


def verlassen(kennung):
    # Lichtleiter am Handy (Lauf 52902068228): "Grafik wird vorbereitet" stand nach 10 s noch (Software-Grafik des Emulators);
    # die Zurueck-Geste davor wirkt nicht. Darum die Vorbereitung des Spiels selbst abwarten (hoechstens 90 s).
    for _ in range(30):
        if not finde(woerter(bild_holen(f"{kennung}_vorbereitung")), "vorbereitet", 0.85):
            break
        time.sleep(3)
    else:
        beleg("verlassen", kennung, "nach 90 s noch 'Grafik wird vorbereitet'")
    zurueck()
    time.sleep(2)
    for versuch in range(4):
        p = bild_holen(f"{kennung}_pause{versuch}")
        ws = woerter(p)
        for wort in ("Verlassen", "Beenden", "Hauptmenü", "Aufgeben", "Halle", "Ja"):   # Neustart: "Zurück zur Halle"
            t = finde(ws, wort, 0.85)
            if t:
                beleg("verlassen", kennung, "tippe", wort)
                tippen(*t[0])
                if warte(r"LERNPROBE arkade ende=" + kennung, 10):
                    return p, wort
                woerter_lage(bild_holen(f"{kennung}_nach_{wort}{versuch}"))
                break
        else:
            # Erstes Fenster mancher Spiele hat keinen Ausgang (Lauf 52880208540: Laternenwacht Figurenwahl, Mechs Steuerungs-
            # Fenster): wie ein Mensch erst weiter ins Spiel, dann Pause/Zurueck. Steht als Mangel des Spiels in der Meldung.
            vor = [w for w in VORSTUFE.get(kennung, ()) if finde(ws, w, 0.85)]
            beide, waechter = finde(ws, "Beide", 0.85), finde(ws, "Wächter", 0.85)
            if not vor and kennung == "arkade_laternenwacht" and beide and waechter:
                # goldener Knopf "Weiter" (dunkle Schrift auf Gold) wird nicht gelesen (Lauf 52891410467): er steht mittig zwischen
                # dem Namen "Wächter" und der Zeile "Beide spielen sich gleich" (Bild Lauf 52880208540)
                bx, by = beide[0]
                # waagrecht die Mitte zwischen "Wächter" und "Wächterin" (Lauf 52902068228: x von "Beide" lag links neben dem Knopf)
                xs = [x for x, _ in waechter]
                ziel = ((min(xs) + max(xs)) / 2 if max(xs) - min(xs) > 50 else bx, by - (by - min(y for _, y in waechter)) * 0.45)
                beleg("verlassen", kennung, "erstes Fenster ohne Ausgang, tippe Weiter (Lage)", ziel, "dann Zurueck")
                tippen(*ziel)
                time.sleep(3)
            elif vor:
                beleg("verlassen", kennung, "erstes Fenster ohne Ausgang, tippe", vor[0], "dann Zurueck")
                tippen(*finde(ws, vor[0], 0.85)[0])
                time.sleep(3)
            elif finde(ws, "Pause", 0.85):
                # Aeterna am Tablet (Lauf 52902068228): die Zurueck-Geste wirkt im Spiel nicht (Mangel des Spiels), der Knopf
                # "Pause" oeffnet das Menue mit "Verlassen"
                beleg("verlassen", kennung, "Zurueck wirkt nicht, tippe Pause")
                tippen(*finde(ws, "Pause", 0.85)[0])
                time.sleep(2)
                continue
            else:
                beleg("verlassen", kennung, "kein Knopf erkannt, Woerter:", " ".join(w for w, _, _ in ws)[:300])
            zurueck()
        time.sleep(2)
    return p, None


VORSTUFE = {"arkade_laternenwacht": ("Weiter",), "arkade_mechs": ("Werkstatt",)}


def laeuft_spiel():
    return any("LERNPROBE arkade start=" in z for z in neue_probezeilen()) and not any("LERNPROBE arkade ende=" in z for z in neue_probezeilen())


def spiel_probe(kennung, wort):
    fenster_zeigen(kennung + " vor_start")
    v = Video(kennung)
    time.sleep(1)
    ziel = karte_suchen(wort)
    if not ziel:
        beleg("spiel", kennung, "FEHLER Karte nicht gefunden")
        woerter_lage(bild_holen(f"{kennung}_liste_ohne_karte"))
        v.ende()
        return
    merken()
    druecken(ziel)
    time.sleep(0.4)
    lade = bild_holen(f"{kennung}_1_ladehinweis")
    start = warte(r"LERNPROBE arkade start=", 20)
    if start and not start.strip().endswith("start=" + kennung):
        # Lauf 52958347096 (Tablet): die Texterkennung ordnete den Knopf einer anderen Karte zu (Titel "Schweiss, Stahl und Mechs"
        # reicht in die Nachbarspalte). Das falsche Spiel per Zurueck-Geste bzw. Fenster-X verlassen, dann der Weg ueber den Fokus.
        anders = start.split("start=")[-1].strip()
        beleg("spiel", kennung, "Hinweis: Texterkennung traf die Karte", anders, "-> verlassen, Weg ueber den Fokus")
        warte(r"lade_hinweis=weg kennung=" + anders, 90)
        time.sleep(3)
        if ART == "android":
            verlassen_geste(anders)
        ziel = karte_per_fokus(kennung)
        if not ziel:
            beleg("spiel", kennung, "FEHLER Karte nicht gefunden")
            v.ende()
            return
        merken()
        druecken(ziel)
        time.sleep(0.4)
        lade = bild_holen(f"{kennung}_1_ladehinweis")
        start = warte(r"LERNPROBE arkade start=", 20)
    weg = warte(r"lade_hinweis=weg kennung=" + kennung, 90)
    time.sleep(10)
    zehn = bild_holen(f"{kennung}_2_nach_10s")
    fenster_zeigen(kennung + " nach_10s")
    pause, wort_v = verlassen_geste(kennung) if ART == "android" else verlassen(kennung)
    time.sleep(3)
    liste = bild_holen(f"{kennung}_3_liste")
    v.ende()
    for z in neue_probezeilen():
        if "arkade" in z:
            print(GERAET, "probe:", z[:220], flush=True)
    if ART == "android" and not laeuft():
        # Lauf 52880208540: am Handy und Tablet war die App nach dem Verlassen-Versuch weg (prozess=nein); Grund ins Protokoll
        # (Artefakte sind hier nicht ladbar): Absturz-Puffer und die letzten Zeilen von ActivityManager/AndroidRuntime/godot
        for z in adb("logcat", "-d", "-b", "crash").splitlines()[-25:]:
            print(GERAET, "absturzpuffer:", z[:220], flush=True)
        for z in [z for z in adb("logcat", "-d", "-v", "time").splitlines()
                  if re.search(r"AndroidRuntime|ActivityManager|ActivityTaskManager|libc|DEBUG|godot|lernplattform|Process", z)][-40:]:
            print(GERAET, "logcat:", z[:220], flush=True)
    beleg("spiel", kennung, "start=" + (start.split("start=")[-1].strip() if start else "nein"),
          "ladehinweis_weg=" + ("ja" if weg else "nein"), "verlassen=" + (wort_v or "nein"), "prozess=" + ("ja" if laeuft() else "nein"))
    for b in (lade, zehn, pause, liste):
        ausgeben("BILD", b)
    if ART != "android" and (not wort_v or laeuft_spiel()) and start:
        # EE-W57 Punkt 2: PC-Spiel ohne funktionierenden Ausgang = Mangel des Spiels (Liste in der Meldung); das Fenster-X beendet
        # die App sauber, dann Neustart bis zur Liste
        beleg("spiel", kennung, "MANGEL des Spiels: kein Ausgang am PC, Fenster-X")
        woerter_lage(pause)
        if not fenster_x(kennung):
            app_hart_beenden()
        app_start()
        time.sleep(2)
        zur_arkade()
    elif not wort_v or laeuft_spiel():
        # Spiel nicht verlassen: als FEHLER zaehlen, Programm hart beenden und neu bis zur Liste, damit die naechsten Spiele
        # trotzdem geprueft werden (kein Wiederholen desselben Schritts)
        beleg("spiel", kennung, "FEHLER nicht verlassen, Programm neu bis zur Liste")
        woerter_lage(pause)
        app_hart_beenden()
        app_start()
        time.sleep(2)
        zur_arkade()


def bildschirm_wie_desktop():
    # URSACHE Laternenwacht fenster=0 (Lauf 52989406702): nicht das Spiel, sondern der frische Xvfb. Godot holt das Atom mit
    # XInternAtom(x11_display, "WM_DELETE_WINDOW", True) (display_server_x11.cpp, nur wenn es schon existiert). Auf einem frischen
    # Xvfb ohne Fenstermanager gibt es das Atom noch nicht: das ERSTE Programm bekommt None und setzt WM_PROTOCOLS = [None]
    # (Fensterliste: BadAtom von App-Start an, fuer Neustart, Lichtleiter und Laternenwacht gleich). Erst unsere Fenster-X-Suche
    # legte das Atom an, darum hatte jedes spaetere Programm (Mechs bis Drachen) WM_DELETE_WINDOW. Auf jedem echten Desktop hat
    # der Fenstermanager das Atom laengst angelegt. Darum hier wie ein Fenstermanager die Atome anlegen, BEVOR das Programm startet
    # (Xvfb laeuft mit -noreset, die Atome bleiben).
    if ART == "android":
        return
    from Xlib import display
    d = display.Display()
    atome = {n: d.intern_atom(n) for n in ("WM_PROTOCOLS", "WM_DELETE_WINDOW", "_NET_WM_PID", "_NET_WM_PING")}
    d.sync()
    d.close()
    beleg("bildschirm atome angelegt wie ein Fenstermanager", " ".join(f"{n}={v}" for n, v in atome.items()))


def main():
    bildschirm_wie_desktop()
    # X) kleines X oben rechts
    if not app_start():
        beleg("FEHLER App nicht bereit")
        for z in [z for z in zeilen() if "LERNPROBE" in z][-12:]:
            print(GERAET, "probe:", z[z.index("LERNPROBE"):][:220], flush=True)
    time.sleep(3)
    p = bild_holen("x_vorher")
    ausgeben("BILD", p)
    x = x_oben_rechts(p)
    beleg("x gefunden", x)
    if x:
        merken()
        tippen(*x)
        z = warte(r"LERNPROBE knopf programm_beenden seite=start", 10)
        time.sleep(6)
        beleg("x zeile=" + ("ja" if z else "nein"), "prozess_danach=" + ("laeuft" if laeuft() else "weg"))
    app_hart_beenden()
    # S) je Spiel
    app_start()
    fenster_zeigen("nach_app_start")
    time.sleep(2)
    zur_arkade()
    for kennung, wort in SPIELE:
        spiel_probe(kennung, wort)
    # G) Gegenprobe: sauberes Ende vorher, jetzt hart beenden ausserhalb eines Spiels -> kein Hinweis
    app_hart_beenden()
    app_start()
    z = warte(r"absturz_erkannt", 15)
    beleg("gegenprobe absturz_hinweis=" + ("JA (falsch)" if z else "nein"))
    # A) absichtlicher Absturz waehrend ein Spiel laeuft
    zur_arkade()
    ziel = karte_suchen("Lichtleiter")
    merken()
    if ziel:
        druecken(ziel)
    warte(r"lade_hinweis=weg kennung=arkade_lichtleiter", 90)
    time.sleep(5)
    beleg("absturz: Spiel laeuft, Programm wird hart beendet")
    app_hart_beenden()
    app_start()
    z = warte(r"absturz_erkannt=", 30)
    time.sleep(2)
    p = bild_holen("absturz_hinweis")
    ausgeben("BILD", p)
    beleg("absturz hinweis=" + (z.split("absturz_erkannt=")[-1].strip() if z else "nein"))
    if z:
        merken()
        spaeter_tippen(p, woerter(p), "absturz:")
        w = warte(r"absturz_hinweis wahl=", 10)
        beleg("absturz wahl=" + (w.split("wahl=")[-1].strip() if w else "nein"))
    # F) Fehlerweg: Paket nach dem Oeffnen der Liste veraendert -> Tafel
    zur_arkade()
    if ART == "android":
        pfad = f"/data/data/{PKG}/files/arkade_pakete/arkade_neustart/spiel.pck"
        # Lauf 52902068228: danach paket=Bereit; ob das Byte geschrieben war, stand nicht im Protokoll -> Pruefsumme vorher/nachher
        # SELBSTFUND Lauf 52909394708: adb shell setzt alle Teile zu EINER Zeile zusammen; "sh -c printf ..." fuehrte nur "printf"
        # aus (ls zeigte "/"), das Byte wurde in keinem Lauf geschrieben -> paket=Bereit war richtig. Jetzt die Zeile als Ganzes.
        vor = adb(f"ls -l {pfad}; sha256sum {pfad}").strip()
        aus = adb(f"printf Z | dd of={pfad} bs=1 seek=4096 count=1 conv=notrunc 2>&1; sha256sum {pfad}").strip()
        beleg("fehlerweg: ein Byte von spiel.pck (Neustart) im Datenordner veraendert; vorher:", vor.replace("\n", " | "),
              "nachher:", aus.replace("\n", " | "))
    else:
        pfad = os.path.join(os.path.dirname(PROGRAMM), "arkade", "arkade_neustart", "spiel.pck")
        shutil.copy(pfad, pfad + ".sicher")
        with open(pfad, "r+b") as d:
            d.seek(4096)
            d.write(b"Z")
        beleg("fehlerweg: ein Byte von spiel.pck (Neustart) im Programmordner veraendert")
    ziel = karte_suchen("Neustart")
    merken()
    if ziel:
        druecken(ziel)
    z = warte(r"LERNPROBE arkade tafel kennung=arkade_neustart", 30)
    time.sleep(2)
    p = bild_holen("fehlerweg_tafel")
    ausgeben("BILD", p)
    beleg("fehlerweg tafel=" + ("ja " + z.split("grund=")[-1].strip() if z else "nein"))
    beleg("fehlerweg text:", " ".join(w for w, _, _ in woerter(p))[:400])
    for z in neue_probezeilen():
        if "arkade" in z:
            print(GERAET, "probe:", z[:220], flush=True)
    app_hart_beenden()
    if ART != "android":
        shutil.move(pfad + ".sicher", pfad)
    else:
        # Reparatur: die Tafel verwirft die kaputte Kopie (Zeile "apk arkade_neustart verworfen"), beim naechsten Oeffnen der Liste
        # wird neu aus der APK kopiert (Zeile "apk arkade_neustart kopiert=Ok")
        app_start()
        zur_arkade()
        r = [z for z in neue_probezeilen() if "apk arkade_neustart" in z]
        ok = bool(r) and "kopiert=Ok" in r[-1]
        beleg("fehlerweg reparatur:", ("" if ok else "FEHLER ") + (r[-1] if r else "keine Zeile"))
        app_hart_beenden()
    # N) Gegenprobe EE-W57 (Tablet): ohne App-Rueckweg bleibt Laternenwacht stecken (rot)
    if GERAET == "lenovo":
        # am Ende, weil das steckende Spiel hart beendet wird (Absturz-Marke bliebe sonst fuer die Gegenprobe G liegen)
        app_hart_beenden()
        app_start(("--arkade-geste-aus",))
        time.sleep(2)
        zur_arkade()
        ziel = karte_suchen("Laternenwacht", rueckfall=False)
        if ziel:
            merken()
            druecken(ziel)
            warte(r"lade_hinweis=weg kennung=arkade_laternenwacht", 90)
            time.sleep(10)
            merken()
            zurueck()
            g = warte(r"zurueck_taste im_spiel app_bleibt gegenprobe", 10)
            e = warte(r"LERNPROBE arkade ende=arkade_laternenwacht", 15)
            beleg("gegenprobe ohne App-Rueckweg: laternenwacht", "zeile=" + ("ja" if g else "nein"),
                  "steckt=" + ("nein (FEHLER: Gegenprobe greift nicht)" if e or not g else "ja (rot wie erwartet)"))
            if e or not g:
                beleg("FEHLER Gegenprobe")
            ausgeben("BILD", bild_holen("gegenprobe_laternenwacht_steckt"))
        else:
            beleg("FEHLER Gegenprobe: Karte Laternenwacht nicht gefunden")
        app_hart_beenden()
    if _prozess is not None and ART == "android":
        _prozess.kill()
    beleg("fertig", "fehler=" + str(FEHLER_ZAHL))


main()
sys.exit(1 if FEHLER_ZAHL else 0)
