#!/usr/bin/env python3
"""Lautstaerke eines Automatenspiels messen (Nico 24.12.2026: Geraeusche beim Start zu laut).

  ArkadeWirt --headless --audio-driver Dummy -- --kennung <spiel> --paket <paket> --pegel aufnahme.wav --dauer 35 <Angaben, mit denen es von selbst spielt>
  python3 -I werkzeuge/arkade/pegel.py pruefen aufnahme.wav [weitere.wav]   Start nie lauter als das Spiel, sonst Ende mit 1
  python3 -I werkzeuge/arkade/pegel.py selbsttest

Lautheit = lautestes Stueck von 0,4 s (dB unter Vollaussteuerung), Start = die ersten 5 s ab dem ersten Ton. Verglichen wird mit den lauten
Stellen des Spiels danach (die lautesten 10 von 100 Stuecken). Gegenprobe am echten Spiel: dieselbe Aufnahme mit --pegel-alt (Laternenwacht faellt durch).
"""
import array
import math
import os
import sys
import tempfile
import wave

START, FENSTER, STUECK = 5.0, 0.4, 0.1


def db(wert):
    return 20 * math.log10(max(wert, 1e-6))


def lesen(pfad):
    with wave.open(pfad, "rb") as w:
        if w.getsampwidth() != 2:
            raise SystemExit(f"{pfad}: nur 16 Bit")
        werte = array.array("h", w.readframes(w.getnframes()))
        return werte, w.getframerate() * w.getnchannels()


def messen(pfad):
    werte, je_sekunde = lesen(pfad)
    schritt = int(je_sekunde * STUECK)
    teile = [werte[i:i + schritt] for i in range(0, len(werte) - schritt + 1, schritt)]
    quadrat = [sum(v * v for v in t) / schritt / 32768 ** 2 for t in teile]
    spitze = [max(abs(v) for v in t) / 32768 for t in teile]
    anfang = next((i for i, s in enumerate(spitze) if s > 1e-4), None)
    if anfang is None:
        raise SystemExit(f"{pfad}: kein Ton")
    n = round(FENSTER / STUECK)
    laut = [math.sqrt(sum(quadrat[i:i + n]) / n) for i in range(anfang, len(quadrat) - n + 1)]
    grenze = round(START / STUECK)
    start, spiel = laut[:grenze], sorted(laut[grenze:])
    if len(spiel) < 100:
        raise SystemExit(f"{pfad}: zu kurz, nach dem Start fehlen 10 s Spiel")
    return {"start": db(max(start)), "start_spitze": db(max(spitze[anfang:anfang + grenze])), "spiel_mitte": db(spiel[len(spiel) // 2]),
            "spiel_laut": db(spiel[int(len(spiel) * 0.9)]), "spiel_spitze": db(max(spitze[anfang + grenze:]))}


def pruefen(pfade):
    gut = True
    for pfad in pfade:
        m = messen(pfad)
        ok = m["start"] <= m["spiel_laut"]
        gut &= ok
        print(f"PEGEL {'gut' if ok else 'FEHLER: Start lauter als das Spiel'}: {os.path.basename(pfad)}, Start {m['start']:.1f} dB (Spitze {m['start_spitze']:.1f}), "
              f"Spiel laute Stellen {m['spiel_laut']:.1f} dB, Mitte {m['spiel_mitte']:.1f} dB (Spitze {m['spiel_spitze']:.1f})")
    return gut


def selbsttest():
    with tempfile.TemporaryDirectory() as ordner:
        def ton(name, start, spiel):
            pfad = os.path.join(ordner, name)
            with wave.open(pfad, "wb") as w:
                w.setnchannels(1), w.setsampwidth(2), w.setframerate(8000)
                w.writeframes(array.array("h", (int(32767 * (start if i < 48000 else spiel) * math.sin(i / 5)) for i in range(8000 * 20))).tobytes())
            return pfad
        assert pruefen([ton("leise.wav", 0.05, 0.1)])
        assert not pruefen([ton("laut.wav", 0.3, 0.1)]), "Gegenprobe: ein lauter Start muss auffallen"
    print("Selbsttest gut")


if __name__ == "__main__":
    if sys.argv[1:] == ["selbsttest"]:
        selbsttest()
    elif len(sys.argv) > 2 and sys.argv[1] == "pruefen":
        sys.exit(0 if pruefen(sys.argv[2:]) else 1)
    else:
        sys.exit(__doc__)
