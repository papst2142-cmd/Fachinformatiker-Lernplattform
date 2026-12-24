# Folgt die GEZEICHNETE Figur dem Mauszeiger? Bewegt den echten Zeiger (xdotool) um die Figur und vergleicht im Bild: Richtung Figur -> Zeiger (hier selbst
# gerechnet, aus dem Ort des Zeigers auf dem Bildschirm) mit der Richtung, in die Kopf und Brust der gezeichneten Figur zeigen (Protokoll des Spiels).
# Stehen: kein einziger Klick auf dem Feld. Laufen: ein Klick, dann wandert der Zeiger waehrend des Laufens weiter.
#   DISPLAY=:n python3 -I blickprobe.py <protokoll.csv> <fenstertitel> [bildordner]
# Ende 0 = alles folgt, 1 = nicht. Gegenprobe: Spiel mit --wacht-ohne-drehung starten, dann muss hier 1 herauskommen.
import math, subprocess, sys, time

LOG, TITEL = sys.argv[1:3]; BILDER = sys.argv[3] if len(sys.argv) > 3 else ""
X = lambda *a: subprocess.run(["xdotool", *map(str, a)], capture_output=True, text=True, check=True).stdout
fenster = X("search", "--name", TITEL).split()[-1]
# xdotool zaehlt bei Fenstern mit Rahmen die Titelleiste doppelt, xwininfo nicht
lage = dict(z.strip().split(":", 1) for z in subprocess.run(["xwininfo", "-id", fenster], capture_output=True, text=True, check=True).stdout.splitlines() if ": " in z); WX, WY = int(lage["Absolute upper-left X"]), int(lage["Absolute upper-left Y"])


def zeilen():
    with open(LOG) as d:
        kopf = d.readline().strip().split(";"); z = d.read().split("\n")[:-1]
    return kopf, z


def letzte():
    k, z = zeilen(); return dict(zip(k, z[-1].split(";")))


def warten(bilder):
    n = len(zeilen()[1]); ende = time.time() + 20
    while len(zeilen()[1]) < n + bilder and time.time() < ende: time.sleep(.02)


def maus(x, y): X("mousemove", int(WX + x), int(WY + y))


def ort():
    m = dict(z.split("=") for z in X("getmouselocation", "--shell").splitlines() if "=" in z); return int(m["X"]) - WX, int(m["Y"]) - WY


def abweichung(z, was):
    mx, my = ort(); a = math.atan2(my - float(z["fuss_y"]), mx - float(z["fuss_x"])); b = math.atan2(float(z[was + "_y"]), float(z[was + "_x"]))
    return abs(math.degrees(math.remainder(a - b, math.tau)))


z = letzte(); B, H = int(z["breite"]), int(z["hoehe"])
if float(z["los_x"]) >= 0: maus(float(z["los_x"]), float(z["los_y"])); warten(2); X("click", 1); warten(3)
warten(4); schlecht = 0; r = .26 * H
stehen, laufen, bilder = [], [], 0
for i in range(16):
    # Reihenfolge springt um mehr als eine halbe Drehung, damit kein Nachlaufen als Folgen durchgeht
    w = (i * 7 % 16) * math.tau / 16; z = letzte(); maus(float(z["fuss_x"]) + math.cos(w) * r, float(z["fuss_y"]) + math.sin(w) * r * .8); warten(12)
    z = letzte(); k, b = abweichung(z, "kopf"), abweichung(z, "brust"); stehen.append((round(math.degrees(w)), k, b, z["tun"]))
    if BILDER: subprocess.run(["import", "-window", "root", "-crop", f"{int(r*2.4)}x{int(r*2.4)}+{int(WX+float(z['fuss_x'])-r*1.2)}+{int(WY+float(z['fuss_y'])-r*1.5)}", "+repage", f"{BILDER}/steht_{round(math.degrees(w)):03d}.png"])
for i in range(16):
    w = i * math.tau / 16; z = letzte(); fx, fy = float(z["fuss_x"]), float(z["fuss_y"])
    # Ziel: abwechselnd vier Richtungen, damit die Figur in der Hallenmitte bleibt
    lx, ly = [(1, 0), (-1, 0), (0, -1), (0, 1)][i % 4]; maus(fx + lx * .62 * H, fy + ly * .40 * H); warten(1); X("click", 1)
    maus(fx + math.cos(w) * r, fy + math.sin(w) * r * .8)
    n0 = len(zeilen()[1]); ende = time.time() + 6; werte = []; bild = not BILDER
    # die Maus ruht, waehrend die Figur laeuft; gemessen wird JEDES gezeichnete Bild von 0,45 bis 1,2 Sekunden nach dem Klick, es zaehlt das schlechteste
    while time.time() < ende:
        warten(1); kopf, alle = zeilen(); neu = [dict(zip(kopf, q.split(";"))) for q in alle[n0:]]; anfang = next((int(q["zeit"]) for q in neu if q["tun"] == "Geht"), None)
        if anfang is None: continue
        werte = [q for q in neu if q["tun"] == "Geht" and int(q["zeit"]) - anfang >= 450]
        if werte and not bild:
            z = werte[-1]; bild = True
            subprocess.run(["import", "-window", "root", "-crop", f"{int(r*2.4)}x{int(r*2.4)}+{int(WX+float(z['fuss_x'])-r*1.2)}+{int(WY+float(z['fuss_y'])-r*1.5)}", "+repage", f"{BILDER}/laeuft_{round(math.degrees(w)):03d}.png"])
        if int(neu[-1]["zeit"]) - anfang > 1200 or (neu[-1]["tun"] != "Geht" and werte): break
    beste = (round(math.degrees(w)), max(abweichung(q, "kopf") for q in werte), max(abweichung(q, "brust") for q in werte), "Geht") if werte else None; bilder += len(werte)
    if beste: laufen.append(beste)
    else: print(f"  laeuft {round(math.degrees(w))} Grad: keine Messung im Laufen"); schlecht += 1
    warten(10)
# erlaubt: im Stehen 5 Grad; im Laufen schwingt der Oberkoerper dazu und die Brust folgt weich: 12 Grad
for name, werte, grenze in (("steht", stehen, 5), ("laeuft", laufen, 12)):
    for w, k, b, t in werte:
        if k > grenze or b > grenze or (name == "steht" and t != "Steht"): schlecht += 1; print(f"  {name} Zeiger {w} Grad: Kopf {k:.1f}, Brust {b:.1f} daneben, {t}")
    if werte: print(f"{name}: {len(werte)} Richtungen, groesste Abweichung Kopf {max(x[1] for x in werte):.1f} Grad, Brust {max(x[2] for x in werte):.1f} Grad, erlaubt {grenze}")
print(f"Bilder im Laufen gemessen: {bilder}")
print(f"Fenster {B}x{H}, {'FOLGT' if not schlecht else f'FOLGT NICHT ({schlecht} Funde)'}")
sys.exit(1 if schlecht else 0)
