// A 1.63.0 (Weisung P12-902 Punkt 2b, P12-904/905: Joggen 6,0 m/s, "Die Beine muessen zum Tempo passen, kein Rutschen der Fuesse,
// Schrittlaenge/-takt passend"): Pruefung der Beine mit der echten Spielfigur (Spielfigur.Takt wie das Spiel, 60 Bilder je Sekunde,
// 8 s geradeaus) bei Gehen, ruhigem Laufschritt und Hoechsttempo (FigurGang.HoechstMs, folgt dem Wert):
//  a) Rutschen: ein stehender Ballen (hoechstens 2 cm ueber dem Boden in zwei Bildern hintereinander) wandert waagrecht je Stand
//     hoechstens RutschenCm;
//  b) Takt: die Bewegung laeuft hoechstens TaktBis und mindestens TaktAb mal so schnell wie ihr eigener Takt (gemischte Laenge der
//     zwei Bewegungen der Mischung); sonst wirkt das Laufen wie Zeitlupe (Nicos Fund A 1.62.0) oder wie Trippeln.
// Gegenprobe: die Mischung bis A 1.62.0 (hoechstens 60 % Joggen, nie Rennen) im Hoechsttempo muss im Takt rot sein.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurGangPruefung
{
    public const float RutschenCm = 2f;
    public const float TaktAb = 0.7f, TaktBis = 1.35f;
    public const int Bilder = 480;

    /// <summary>Nur die Gegenprobe: Mischung wie bis A 1.62.0 (AsyncLocal, Sammelliste 307).</summary>
    public static readonly AsyncLocal<bool> AlteMischungFuerPruefung = new();

    /// <summary>Mischung bis A 1.62.0: Gehtempo 0, ab 3,0 m/s 60 % Joggen.</summary>
    public static float AlteMischung(float ms, float gehMs) => Math.Clamp((ms - gehMs) / (FigurGang.RuhigMs - gehMs), 0f, 1f) * FigurGang.RuhigMischung;

    public readonly record struct Ergebnis(float Ms, float Mischung, float Takt, float MaxRutschenCm, float SchritteJeS);

    public static Ergebnis Pruefen(Node wurzel, PyObjekt aussehen, float ms, bool alt)
    {
        AlteMischungFuerPruefung.Value = alt;
        try
        {
            var sf = new Spielfigur(aussehen);
            wurzel.AddChild(sf.Knoten);
            var sk = sf.Modell.Skelett;
            var bl = sk.FindBone("ball_l");
            var br = sk.FindBone("ball_r");
            var g = sf.Gang;
            const float dt = 1f / 60f;
            var ort = Vector3.Zero;
            var vorher = new Vector3?[2];
            var stand = new float[2];
            float maxR = 0f, taktSumme = 0f, mSumme = 0f;
            var zaehler = 0;
            var phaseAlt = 0f;
            float phasenWeg = 0f;
            for (var i = 0; i < Bilder; i++)
            {
                ort += new Vector3(0f, 0f, ms * dt);
                sf.Takt(dt, ort, 0f, 1f, ms, FigurTun.Gehen);
                var (m, phase, art) = sf.Stand;
                if (i < 120 || art != "gang") { phaseAlt = phase; continue; } // 2 s Anlauf (Mischung folgt dem Tempo)
                var dp = ((phase - phaseAlt) % 1f + 1f) % 1f;
                phaseAlt = phase;
                phasenWeg += dp;
                var (ai, af) = FigurGangDaten.Abschnitt(m);
                var eigen = ((float)g.Folge[ai].Length * (1f - af)) + ((float)g.Folge[ai + 1].Length * af);
                taktSumme += dp / dt * eigen;
                mSumme += m;
                zaehler++;
                for (var s = 0; s < 2; s++)
                {
                    var p = sk.GlobalTransform * sk.GetBoneGlobalPose(s == 0 ? bl : br).Origin;
                    var steht = p.Y <= 0.02f;
                    if (steht && vorher[s] is { } v)
                    {
                        var d = p - v;
                        d.Y = 0f;
                        stand[s] += d.Length();
                        maxR = Math.Max(maxR, stand[s] * 100f);
                    }
                    else if (!steht) { stand[s] = 0f; }
                    vorher[s] = steht ? p : null;
                }
            }
            sf.Knoten.QueueFree();
            var takt = zaehler > 0 ? taktSumme / zaehler : 0f;
            return new Ergebnis(ms, zaehler > 0 ? mSumme / zaehler : 0f, takt, maxR, zaehler > 0 ? 2f * phasenWeg / (zaehler * dt) : 0f);
        }
        finally
        {
            AlteMischungFuerPruefung.Value = false;
        }
    }

    /// <summary>Teil des Berichts (pruefung.json) und rote Funde: je Koerper drei Tempi und die Gegenprobe.</summary>
    public static string Bericht(Node wurzel, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            var aus = new PyObjekt { { "koerper", k }, { "kleidung", "alltag" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
            foreach (var (art, ms, alt) in new[] { ("gehen", 0.98f, false), ("ruhig", FigurGang.RuhigMs, false), ("hoechst", FigurGang.HoechstMs, false), ("gegenprobe_alt", FigurGang.HoechstMs, true) })
            {
                var e = Pruefen(wurzel, aus, ms, alt);
                var taktRot = e.Takt < TaktAb || e.Takt > TaktBis;
                if (!alt && (taktRot || e.MaxRutschenCm > RutschenCm))
                {
                    rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Gang {k} {art} {ms:0.00} m/s: Takt {e.Takt:0.00} (erlaubt {TaktAb}-{TaktBis}), Rutschen bis {e.MaxRutschenCm:0.0} cm (erlaubt {RutschenCm})"));
                }
                if (alt && !taktRot) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Gegenprobe Gang {k}: alte Mischung im Hoechsttempo Takt {e.Takt:0.00} nicht rot (Pruefung blind)")); }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"bewegung\":\"{art}\",\"ms\":{ms:0.00},\"mischung\":{e.Mischung:0.000},\"takt\":{e.Takt:0.000},\"schritte_je_s\":{e.SchritteJeS:0.00},\"rutschen_cm\":{e.MaxRutschenCm:0.00}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG gang {k} {art} {ms:0.00} m/s: mischung {e.Mischung:0.000} takt {e.Takt:0.000} schritte/s {e.SchritteJeS:0.00} rutschen {e.MaxRutschenCm:0.00} cm"));
            }
        }
        return string.Join(",\n", zeilen);
    }
}
