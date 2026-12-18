// A 1.63.0 (Weisung P12-902 Punkt 2b, P12-904/905: Joggen 6,0 m/s, "Die Beine muessen zum Tempo passen, kein Rutschen der Fuesse,
// Schrittlaenge/-takt passend"): Pruefung der Beine mit der echten Spielfigur (Spielfigur.Takt wie das Spiel, 60 Bilder je Sekunde,
// 8 s geradeaus) bei Gehen, ruhigem Laufschritt und Hoechsttempo (FigurGang.HoechstMs, folgt dem Wert):
//  a) Rutschen: ein stehender Ballen (hoechstens 2 cm ueber dem Boden in zwei Bildern hintereinander) wandert waagrecht je Stand
//     hoechstens RutschenCm;
//  b) Takt: die Bewegung laeuft hoechstens TaktBis und mindestens TaktAb mal so schnell wie ihr eigener Takt (gemischte Laenge der
//     zwei Bewegungen der Mischung); sonst wirkt das Laufen wie Zeitlupe (Nicos Fund A 1.62.0) oder wie Trippeln.
// A 1.68.0 Teil 22 (Nico 18.12.2026 11:03 MEZ "das normale Gehen ruckelt wie ein Stottern"): zusaetzlich c) Aufsetzen rutscht: der Punkt
// der Schuhsohle, der nach dem Schwung zuerst den Boden beruehrt, wandert in den ersten AufsetzenS hoechstens RutschenCm (der Ballen allein
// sah die zuerst aufsetzende Ferse nicht); Gegenprobe Aufsetzen wie Teil 21 (FersenHaltAusFuerPruefung) muss rot sein.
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

    public readonly record struct Ergebnis(float Ms, float Mischung, float Takt, float MaxRutschenCm, float SchritteJeS, float SohleCm = 0f, string SohleWo = "-", float RuckCm = 0f, string RuckWo = "-");

    /// <summary>Teil 22 (Nico 18.12.2026 10:49 MEZ "die Beine glitschen jetzt schon beim normalen Gehen"): Aufsetzen: nach dem Schwung (Sohle
    /// hoeher als LuftCm) beruehrt der erste Punkt der Sohle den Boden (hoechstens SohleBodenCm) und bleibt die ersten AufsetzenS an seiner
    /// Stelle. Der Ballen-Knochen allein sah die zuerst aufsetzende Ferse nicht (sie rutschte 10-15 cm).</summary>
    public const float SohleBodenCm = 1f, LuftCm = 3f, AufsetzenS = 0.15f;

    /// <summary>Teil 22 (Nico 18.12.2026 11:56 MEZ, Rock-Szene: "da ruckelt es wieder", Referenz Rock-Version 7 e409cfc): Fuss ruckt: die
    /// waagrechte Bewegung eines Ballens in der Welt aendert sich von einem Bild zum naechsten (zweite Differenz, 60 Bilder/s) um hoechstens
    /// RuckCm (wie FigurUebergangPruefung.SprungCm). Bisher hielt das Nachsetzen den Fuss mitten im Schritt in der Luft fest, er blieb stehen
    /// und sprang dann 26-45 cm (Version 7 hatte das nicht). Gegenprobe: Landestelle wie bis Teil 21 (Spielfigur.NachsetzenLandungAltFuerPruefung)
    /// im Gehen bei mindestens einem Koerper rot.</summary>
    public const float RuckCm = FigurUebergangPruefung.SprungCm;

    public static Ergebnis Pruefen(Node wurzel, PyObjekt aussehen, float ms, bool alt, bool ferseAus = false, bool landungAlt = false)
    {
        AlteMischungFuerPruefung.Value = alt;
        Spielfigur.FersenHaltAusFuerPruefung.Value = ferseAus;
        Spielfigur.NachsetzenLandungAltFuerPruefung.Value = landungAlt;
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
            // Teil 22: Aufsetzen: der Punkt der Sohle, der nach dem Schwung (alle Punkte hoeher als LuftCm) zuerst den Boden beruehrt
            // (hoechstens SohleBodenCm), bleibt in den ersten AufsetzenS an seiner Stelle (waagrechter Abstand zur Stelle der Beruehrung)
            var inLuft = new bool[2];
            var auf = new (int Idx, Vector3 Stelle, int Bild)?[2];
            var (sohleMax, sohleWo) = (0f, "-");
            var (ruckMax, ruckWo) = (0f, "-");
            var ballAlt = new Vector3?[2];
            var ballAlt2 = new Vector3?[2];
            for (var i = 0; i < Bilder; i++)
            {
                ort += new Vector3(0f, 0f, ms * dt);
                sf.Takt(dt, ort, 0f, 1f, ms, FigurTun.Gehen);
                if (i >= 120 && sf.Stand.Art == "gang")
                {
                    var (sl, sr) = sf.SohleWelt();
                    for (var s = 0; s < 2; s++)
                    {
                        var pk = s == 0 ? sl : sr;
                        if (pk.Length == 0) { continue; }
                        var qi = 0;
                        for (var q = 1; q < pk.Length; q++) { if (pk[q].Y < pk[qi].Y) { qi = q; } }
                        var hoch = (pk[qi].Y - ort.Y) * 100f;
                        if (hoch > LuftCm) { inLuft[s] = true; auf[s] = null; }
                        else if (inLuft[s] && hoch <= SohleBodenCm) { inLuft[s] = false; auf[s] = (qi, pk[qi], i); }
                        if (auf[s] is { } a)
                        {
                            if (i - a.Bild > (int)MathF.Round(AufsetzenS / dt) || (pk[a.Idx].Y - ort.Y) * 100f > LuftCm) { auf[s] = null; }
                            else
                            {
                                var d = pk[a.Idx] - a.Stelle;
                                d.Y = 0f;
                                if (d.Length() * 100f > sohleMax) { (sohleMax, sohleWo) = (d.Length() * 100f, string.Create(CultureInfo.InvariantCulture, $"{(i * dt):0.00} s {(s == 0 ? "links" : "rechts")}")); }
                            }
                        }
                    }
                }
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
                    if (ballAlt[s] is { } b1 && ballAlt2[s] is { } b2)
                    {
                        var r = p - (2f * b1) + b2;
                        r.Y = 0f;
                        if (r.Length() * 100f > ruckMax) { (ruckMax, ruckWo) = (r.Length() * 100f, string.Create(CultureInfo.InvariantCulture, $"{(i * dt):0.00} s {(s == 0 ? "links" : "rechts")} {(p.Y - ort.Y) * 100f:0} cm hoch")); }
                    }
                    ballAlt2[s] = ballAlt[s];
                    ballAlt[s] = p;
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
            return new Ergebnis(ms, zaehler > 0 ? mSumme / zaehler : 0f, takt, maxR, zaehler > 0 ? 2f * phasenWeg / (zaehler * dt) : 0f, sohleMax, sohleWo, ruckMax, ruckWo);
        }
        finally
        {
            AlteMischungFuerPruefung.Value = false;
            Spielfigur.FersenHaltAusFuerPruefung.Value = false;
            Spielfigur.NachsetzenLandungAltFuerPruefung.Value = false;
        }
    }

    /// <summary>Teil des Berichts (pruefung.json) und rote Funde: je Koerper drei Tempi und die Gegenprobe.</summary>
    public static string Bericht(Node wurzel, List<string> rotListe)
    {
        var zeilen = new List<string>();
        var ruckGegen = false;
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            var aus = new PyObjekt { { "koerper", k }, { "kleidung", "alltag" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
            foreach (var (art, ms, alt) in new[] { ("gehen", 0.98f, false), ("gehen_rock", 1.3f, false), ("ruhig", FigurGang.RuhigMs, false), ("hoechst", FigurGang.HoechstMs, false), ("gegenprobe_alt", FigurGang.HoechstMs, true) })
            {
                var e = Pruefen(wurzel, aus, ms, alt);
                var taktRot = e.Takt < TaktAb || e.Takt > TaktBis;
                if (!alt && (taktRot || e.MaxRutschenCm > RutschenCm || (art.StartsWith("gehen", StringComparison.Ordinal) && (e.SohleCm > RutschenCm || e.RuckCm > RuckCm))))
                {
                    rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Gang {k} {art} {ms:0.00} m/s: Takt {e.Takt:0.00} (erlaubt {TaktAb}-{TaktBis}), Rutschen bis {e.MaxRutschenCm:0.0} cm, Aufsetzen rutscht {e.SohleCm:0.0} cm ({e.SohleWo}) (erlaubt {RutschenCm}), Fuss ruckt {e.RuckCm:0.0} cm ({e.RuckWo}) (erlaubt {RuckCm})"));
                }
                if (alt && !taktRot) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Gegenprobe Gang {k}: alte Mischung im Hoechsttempo Takt {e.Takt:0.00} nicht rot (Pruefung blind)")); }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"bewegung\":\"{art}\",\"ms\":{ms:0.00},\"mischung\":{e.Mischung:0.000},\"takt\":{e.Takt:0.000},\"schritte_je_s\":{e.SchritteJeS:0.00},\"rutschen_cm\":{e.MaxRutschenCm:0.00}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG gang {k} {art} {ms:0.00} m/s: mischung {e.Mischung:0.000} takt {e.Takt:0.000} schritte/s {e.SchritteJeS:0.00} rutschen {e.MaxRutschenCm:0.00} cm aufsetzen {e.SohleCm:0.00} cm ({e.SohleWo}) ruck {e.RuckCm:0.0} cm ({e.RuckWo})"));
            }
            // Teil 22: Gegenprobe Sohle rutscht: Aufsetzen wie bis Teil 21 (Spielfigur.FersenHaltAusFuerPruefung) muss im Gehen rot sein
            var gf = Pruefen(wurzel, aus, 0.98f, false, ferseAus: true);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG gang {k} gegenprobe_ferse 0.98 m/s: aufsetzen {gf.SohleCm:0.00} cm ({gf.SohleWo}) {(gf.SohleCm > RutschenCm ? "ROT" : "ok")}"));
            // Teil 22: Gegenprobe Fuss ruckt: Landestelle wie bis Teil 21 (haelt den Fuss in der Luft), Gehen wie in der Rock-Szene (1,3 m/s)
            var gr = Pruefen(wurzel, aus, 1.3f, false, landungAlt: true);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG gang {k} gegenprobe_ruck 1.30 m/s: ruck {gr.RuckCm:0.0} cm ({gr.RuckWo}) {(gr.RuckCm > RuckCm ? "ROT" : "ok")}"));
            ruckGegen |= gr.RuckCm > RuckCm;
            if (gf.SohleCm <= RutschenCm) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Gegenprobe Gang {k}: Aufsetzen wie Teil 21, Ferse rutscht nur {gf.SohleCm:0.0} cm, nicht rot (Pruefung blind)")); }
        }
        if (!ruckGegen) { rotListe.Add("Gegenprobe Gang Fuss ruckt: Landestelle wie Teil 21 bei keinem Koerper rot (Pruefung blind)"); }
        return string.Join(",\n", zeilen);
    }
}
