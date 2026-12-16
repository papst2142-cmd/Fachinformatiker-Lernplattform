// A 1.65.0 (Weisung P12-955, Funde R3 und R4): Pruefung der Rock-Ketten (FigurFeder) in allen Bewegungen, Bild fuer Bild wie im Spiel.
//  - "lappen" (R3): zwei Nachbarketten laufen auseinander, der Stoff dazwischen liegt als flaches Brett. Rot, wenn zwei Nachbar-Gelenke
//    derselben Hoehe (ab Glied 2) weiter als LappenGrenze mal ihr Abstand im ruhigen Stehen auseinander stehen (Vergleich je Paar
//    mit Idle_Loop Anfang, nicht mit der glb-Ruhelage: dort haengen die Ketten eng am Bund, im Stehen liegt der Stoff ueber
//    Huefte und Beinen schon bis 1,8-fach weiter, erster Lauf war deshalb auch im Stehen rot).
//    Gegenprobe: dieselben Bewegungen ohne den Zusammenhalt (FigurFederZusammen.Dehnung sehr gross) muessen rot werden.
//  - "spitz" (R4): eine Saum-Ecke steht spitz ab. Rot, wenn am Saum-Ring (letztes Gelenk jeder Kette) der Winkel zwischen den beiden
//    Nachbarn kleiner als SpitzGrenze ist (im Kreis 165 Grad). Gegenprobe: ein Saum-Gelenk 15 cm nach aussen geschoben muss rot werden.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurFederPruefung
{
    /// <summary>Lappen: groesster erlaubter Abstand zweier Nachbar-Gelenke (Vielfaches ihres Abstands im ruhigen Stehen).</summary>
    public const float LappenGrenze = 1.5f;

    /// <summary>Spitze Saum-Ecke: kleinster erlaubter Winkel (Grad) am Saum-Ring.</summary>
    public const float SpitzGrenze = 100f;

    /// <summary>Gegenprobe Lappen: Bewegungen, in denen die Ketten ohne Zusammenhalt auseinanderlaufen.</summary>
    public static readonly string[] ProbeBewegungen = ["GroundSit_Idle_Loop", "Crouch_Idle_Loop"];

    public sealed record Ergebnis(int Bilder, int Lappen, int Spitz, float MaxDehnung, float MinWinkel, string ErstesLappen, string ErstesSpitz);

    private static int[,] Knochen(Skeleton3D sk)
    {
        var k = new int[FigurFeder.Ketten, FigurFeder.Glieder];
        for (var c = 0; c < FigurFeder.Ketten; c++)
        {
            for (var g = 0; g < FigurFeder.Glieder; g++) { k[c, g] = sk.FindBone(FigurFeder.Name(c, g)); }
        }
        return k;
    }

    /// <summary>Groesste Dehnung zwischen Nachbarketten (ab Glied 2) und kleinster Saum-Winkel fuer die Gelenke <paramref name="p"/>.</summary>
    public static (float Dehnung, float Winkel) Werte(Vector3[,] p, float[,] ruhe)
    {
        const int K = FigurFeder.Ketten, G = FigurFeder.Glieder;
        var dehnung = 0f;
        for (var g = 2; g < G; g++)
        {
            for (var c = 0; c < K; c++) { dehnung = MathF.Max(dehnung, p[c, g].DistanceTo(p[(c + 1) % K, g]) / ruhe[c, g]); }
        }
        var winkel = 180f;
        for (var c = 0; c < K; c++)
        {
            var a = p[(c + K - 1) % K, G - 1] - p[c, G - 1];
            var b = p[(c + 1) % K, G - 1] - p[c, G - 1];
            if (a.LengthSquared() < 1e-10f || b.LengthSquared() < 1e-10f) { continue; }
            winkel = MathF.Min(winkel, Mathf.RadToDeg(a.AngleTo(b)));
        }
        return (dehnung, winkel);
    }

    private static Vector3[,] Gelenke(Skeleton3D sk, int[,] kn)
    {
        var p = new Vector3[FigurFeder.Ketten, FigurFeder.Glieder];
        for (var c = 0; c < FigurFeder.Ketten; c++)
        {
            for (var g = 0; g < FigurFeder.Glieder; g++) { p[c, g] = sk.GetBoneGlobalPose(kn[c, g]).Origin; }
        }
        return p;
    }

    /// <summary>Abstand jedes Nachbar-Paars (Kette c zu c+1, Hoehe g) fuer die Gelenke <paramref name="p"/>.</summary>
    public static float[,] Abstaende(Vector3[,] p)
    {
        var r = new float[FigurFeder.Ketten, FigurFeder.Glieder];
        for (var c = 0; c < FigurFeder.Ketten; c++)
        {
            for (var g = 0; g < FigurFeder.Glieder; g++) { r[c, g] = MathF.Max(1e-4f, p[c, g].DistanceTo(p[(c + 1) % FigurFeder.Ketten, g])); }
        }
        return r;
    }

    /// <summary>Vergleichs-Abstaende: ruhiges Stehen (Anfang Idle_Loop, eingeschwungen wie im Spiel).</summary>
    private static float[,] Ruhe(Skeleton3D sk, int[,] kn, AnimationPlayer ap)
    {
        FigurHaltung.Setzen(sk, ap.GetAnimation("Idle_Loop"), 0);
        return Abstaende(Gelenke(sk, kn));
    }

    public static Ergebnis Messen(Skeleton3D sk, AnimationPlayer ap, int bilderJeS, IEnumerable<string>? bewegungen = null, bool melden = false)
    {
        var kn = Knochen(sk);
        var ruhe = Ruhe(sk, kn, ap);
        int bilder = 0, lappen = 0, spitz = 0;
        float maxD = 0f, minW = 180f;
        string erstL = "", erstS = "";
        var jeBewegung = new SortedDictionary<string, (int L, int S)>(StringComparer.Ordinal);
        foreach (var bn in bewegungen ?? FigurTabelle.Bewegungen)
        {
            var a = ap.GetAnimation(bn);
            var zahl = Math.Max(1, (int)Math.Round(a.Length * bilderJeS));
            for (var i = 0; i <= zahl; i++)
            {
                var t = Math.Min(a.Length, i / (double)bilderJeS);
                FigurHaltung.Setzen(sk, a, t);
                var (d, w) = Werte(Gelenke(sk, kn), ruhe);
                bilder++;
                maxD = MathF.Max(maxD, d);
                minW = MathF.Min(minW, w);
                var l = d > LappenGrenze;
                var s = w < SpitzGrenze;
                if (l) { lappen++; if (erstL.Length == 0) { erstL = string.Create(CultureInfo.InvariantCulture, $"{bn} {t:0.00} s"); } }
                if (s) { spitz++; if (erstS.Length == 0) { erstS = string.Create(CultureInfo.InvariantCulture, $"{bn} {t:0.00} s"); } }
                if (l || s)
                {
                    var alt = jeBewegung.GetValueOrDefault(bn);
                    jeBewegung[bn] = (alt.L + (l ? 1 : 0), alt.S + (s ? 1 : 0));
                }
            }
        }
        if (melden) { GD.Print("FIGURPRUEFUNG   feder je bewegung (lappen/spitz): " + string.Join(", ", jeBewegung.Select(x => $"{x.Key} {x.Value.L}/{x.Value.S}"))); }
        return new Ergebnis(bilder, lappen, spitz, maxD, minW, erstL, erstS);
    }

    public static string Bericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var kl in FigurTabelle.KleidungenVon("frau"))
        {
            var m = FigurModell.Bauen("frau", kl, "kurz", false, false);
            if (!FigurFeder.HatKnochen(m.Skelett)) { m.Wurzel.Free(); continue; }
            wurzel.AddChild(m.Wurzel);
            try
            {
                var e = Messen(m.Skelett, ap, FigurTabelle.FussBilderJeS, melden: true);
                // Gegenprobe Lappen: ohne Zusammenhalt
                var alt = FigurFederZusammen.Dehnung;
                FigurFederZusammen.Dehnung = 1000f;
                Ergebnis ga;
                try { ga = Messen(m.Skelett, ap, 10, ProbeBewegungen); }
                finally { FigurFederZusammen.Dehnung = alt; }
                // Gegenprobe spitz: Ruhelage, ein Saum-Gelenk 15 cm nach aussen
                var kn = Knochen(m.Skelett);
                var p = new Vector3[FigurFeder.Ketten, FigurFeder.Glieder];
                for (var c = 0; c < FigurFeder.Ketten; c++)
                {
                    for (var g = 0; g < FigurFeder.Glieder; g++) { p[c, g] = m.Skelett.GetBoneGlobalRest(kn[c, g]).Origin; }
                }
                var (_, wRuhe) = Werte(p, Abstaende(p));
                var aussen = p[0, FigurFeder.Glieder - 1] - p[FigurFeder.Ketten / 2, FigurFeder.Glieder - 1];
                p[0, FigurFeder.Glieder - 1] += new Vector3(aussen.X, 0f, aussen.Z).Normalized() * 0.15f;
                var (_, wProbe) = Werte(p, Abstaende(p));
                if (e.Lappen > 0 || e.Spitz > 0)
                {
                    rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Rock-Ketten frau {kl}: Lappen in {e.Lappen} von {e.Bilder} Bildern (Dehnung bis {e.MaxDehnung:0.00}, Grenze {LappenGrenze:0.0}, zuerst {e.ErstesLappen}), spitze Saum-Ecke in {e.Spitz} Bildern (Winkel ab {e.MinWinkel:0} Grad, Grenze {SpitzGrenze:0}, zuerst {e.ErstesSpitz})"));
                }
                if (ga.Lappen == 0) { rotListe.Add($"Gegenprobe Rock-Ketten frau {kl}: ohne Zusammenhalt keine Lappen (Pruefung blind)"); }
                if (wRuhe < SpitzGrenze || wProbe >= SpitzGrenze) { rotListe.Add($"Gegenprobe Rock-Ketten frau {kl}: Saum-Winkel Ruhe {wRuhe:0} Grad, mit geschobener Ecke {wProbe:0} Grad (Pruefung blind)"); }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"frau\",\"kleidung\":\"{kl}\",\"bilder\":{e.Bilder},\"lappen\":{e.Lappen},\"max_dehnung\":{e.MaxDehnung:0.00},\"spitz\":{e.Spitz},\"min_winkel\":{e.MinWinkel:0.0},\"gegenprobe_lappen\":{ga.Lappen},\"gegenprobe_winkel\":{wProbe:0.0}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG feder frau {kl}: bilder {e.Bilder} lappen {e.Lappen} (dehnung bis {e.MaxDehnung:0.00}, zuerst {e.ErstesLappen}) spitz {e.Spitz} (winkel ab {e.MinWinkel:0}, zuerst {e.ErstesSpitz}); gegenprobe ohne zusammenhalt lappen {ga.Lappen} von {ga.Bilder} (dehnung bis {ga.MaxDehnung:0.00}), saum-winkel ruhe {wRuhe:0} geschoben {wProbe:0}"));
            }
            finally
            {
                wurzel.RemoveChild(m.Wurzel);
                m.Wurzel.Free();
            }
        }
        return string.Join(",\n", zeilen);
    }
}
