// A 1.65.0 (Weisung P12-953, Nico 16.12.2026 13:02 MEZ: Rock-Weg A "Rock-Knochen + Federknochen in Godot"): Rock und Kleid bekommen
// eigene Knochen-Ketten rund um den Rock, die Godot mit SpringBoneSimulator3D (Federknochen) schwingen laesst. Kapseln an Oberschenkeln
// und Waden schieben die Ketten weg; eine Vorgabe aus den Oberschenkeln kippt die Ketten vor einem gehobenen Bein nach aussen: der Rock
// legt sich beim Sitzen ueber die Oberschenkel, statt wie ein steifer Reifen an der Huefte zu stehen (Bilder 3 und 4 der Rock-Probe,
// Nico 13:01 MEZ). Keine Kapseln an Haenden und Unterarmen: sie schoben den Stoff ueber die Haende, die dann im Rock verschwanden
// (Bild 3); ohne sie liegt der Rock unter den Haenden auf den Oberschenkeln.
//  - Bau (FigurBau, Anlegen): Ketten * Glieder Knochen "rock_<kette>_<glied>" am Becken, im Kreis um die Mitte der Hueftgelenke, vom
//    Bund (mindestens BundUeberHuefte ueber dem Hueftgelenk) bis zum Saum; jede Rock-Ecke unter dem Bund bekommt die Gewichte der zwei
//    naechsten Ketten (nach Winkel) und der zwei naechsten Glieder (nach Hoehe), darueber bleiben die Gewichte der Quelle (weicher
//    Uebergang ueber ein halbes Glied). Dreiecke und Ecken bleiben gleich (nur Knochen und Gewichte).
//  - Spiel (FigurModell, Einrichten): haengt die Knochen der Kleidung an das Skelett des Koerpers und setzt den Simulator mit den Kapseln.
//  - Pruefung und Bau (FigurHaltung.Setzen -> Folgen): wie im Spiel, aber Bild fuer Bild von Hand (Skeleton3D.Advance) und vor dem
//    Messen eingeschwungen: 0,5 s Ruhehaltung, 0,5 s Uebergang in das erste Bild der Bewegung, dann die Bewegung bis zur Messzeit
//    (bei Schleifen vorher ein ganzer Umlauf).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurFeder
{
    /// <summary>Ketten rund um den Rock.</summary>
    public const int Ketten = 24;

    /// <summary>Knochen je Kette (der letzte sitzt am Saum und dreht nichts, er ist das Ende fuer den Simulator).</summary>
    public const int Glieder = 6;

    /// <summary>Federn im Bau an (Schalter B2VFEDER=aus nur fuer Vergleichsbilder: dann der alte Weg FigurRock).</summary>
    public static readonly bool An = System.Environment.GetEnvironmentVariable("B2VFEDER") != "aus";

    /// <summary>Ruhehaltung zum Einschwingen (Bau: aus der Quelle, sonst aus bewegungen.glb).</summary>
    public static Animation? Ruhe;

    /// <summary>Zahl der Rock-Knochen je Figur mit Rock.</summary>
    public const int Knochen = Ketten * Glieder;

    /// <summary>Radius der Gelenke (m, Dateimass): so weit bleibt der Stoff von den Kapseln weg. 4 mm statt 3 cm (Nico 16.12.2026 15:12 MEZ
    /// und P12-955 R2: die Haende sanken beim Sitzen in den Stoff, der Stoff lag zu hoch ueber dem Oberschenkel; die Kapseln haben jetzt
    /// die gemessene Dicke des Beins, ein Zuschlag ist nicht mehr noetig).</summary>
    public static float GelenkRadius = Wert("B2FEDERGELENK", 0.004f);

    /// <summary>Rock 7 Schritt 2 (Nico 18.12.2026 12:35 MEZ, Rennen: Knie und Wade des hinteren Beins durch den Stoff am Saum): Radius
    /// der Gelenke ab Glied <see cref="GelenkUntenAb"/> (Saum). 1,2 cm fuer alle Gelenke machte den Saum sauber, liess aber beim Sitzen
    /// die Finger tiefer in den Stoff sinken; darum nur unten. Rock 13 (Nico 19.12.2026 11:11 MEZ OK): 4 cm, zusammen mit
    /// FigurFederZusammen.Zwischen (Sitzen und Hocke sehen gleich aus, Rock12_Sitzen_Hocke_unveraendert).</summary>
    public static float GelenkUnten = Wert("B2FEDERGELENKU", 0.04f);

    /// <summary>Erstes Glied mit <see cref="GelenkUnten"/>.</summary>
    public static int GelenkUntenAb = (int)Wert("B2FEDERGELENKAB", 4f);

    /// <summary>Bund (m): so weit unter der hoechsten Rock-Ecke beginnen die Ketten; mindestens BundUeberHuefte ueber dem Hueftgelenk.</summary>
    public static float Bund = Wert("B2FEDERBUND", 0.03f), BundUeberHuefte = 0.1f;

    /// <summary>Versatz der inneren Oberschenkel-Kapsel zur Mitte (m, Dateimass).</summary>
    public static float Innen = Wert("B2FEDERINNEN", 0.06f);

    /// <summary>Federwerte (Godot-Einheiten): Steifheit (Zug zur Vorgabe-Lage), Bremse, Schwerkraft (konstante Geschwindigkeit nach unten).
    /// Erstes Gelenk steif (es folgt der Vorgabe), die Glieder bis OberGlieder steif und leicht (der Rock behaelt im Stehen seine Form ueber
    /// der Huefte, sonst kaeme die Radlerhose durch), darunter weicher und schwerer (der Saum faellt ueber Knie und Oberschenkel). Unten
    /// 0,8/0,3 statt 0,3/0,6 (P12-955 R1): seit die Pruefbilder wie im Spiel rechnen, rutschte der Stoff in der Hocke langsam vom Knie.</summary>
    public static float Steifheit = Wert("B2FEDERSTEIF", 2.0f), SteifheitMitte = Wert("B2FEDERSTEIFM", 0.6f), SteifheitUnten = Wert("B2FEDERSTEIFU", 0.8f),
        Bremse = Wert("B2FEDERBREMSE", 0.6f), SchwereMitte = Wert("B2FEDERSCHWEREM", 0.2f), Schwere = Wert("B2FEDERSCHWERE", 0.3f);

    /// <summary>Glieder ab dem Bund, die als Mitte (steif, leicht) zaehlen.</summary>
    public static int OberGlieder = (int)Wert("B2FEDEROBEN", 2f);

    /// <summary>Takt der Simulation in Bau und Pruefung (s), wie das Spiel bei 30 Bildern je s.</summary>
    public const double Takt = 1.0 / 30.0;

    /// <summary>Wert aus der Umgebung (Probe) oder Vorgabe.</summary>
    public static float WertVon(string n, float vorgabe) => Wert(n, vorgabe);

    private static float Wert(string n, float vorgabe) =>
        float.TryParse(System.Environment.GetEnvironmentVariable(n), NumberStyles.Float, CultureInfo.InvariantCulture, out var w) ? w : vorgabe;

    public static string Name(int kette, int glied) => $"rock_{kette}_{glied}";

    public static bool IstRockKnochen(string n) => n.StartsWith("rock_", StringComparison.Ordinal);

    public static bool HatKnochen(Skeleton3D sk) => sk.FindBone(Name(0, 0)) >= 0;

    /// <summary>So weit (m, Dateimass) wird die Radlerhose unter einem Rock mit Federknochen nach innen gezogen (Rock 2: die schwarze
    /// Radlerhose stach an der Huefte als dunkles Loch durch den Stoff, Nico Bild v5 Gehen 0:05 und Aufstehen; mit 2 cm keine mehr).</summary>
    public static readonly float RadlerEin = Wert("B2FEDERRADLER", 0.02f);

    private static readonly Dictionary<Mesh, ArrayMesh> Eingezogen = [];

    /// <summary>Radlerhose eines Rocks mit Federknochen um <see cref="RadlerEin"/> entlang der Normalen nach innen ziehen (Netz einmal je
    /// Quelle neu, Gewichte und Flaechen bleiben).</summary>
    public static int RadlerEinziehen(Skeleton3D sk, IEnumerable<MeshInstance3D> kleidung)
    {
        if (!HatKnochen(sk) || RadlerEin <= 0f) { return 0; }
        var n = 0;
        foreach (var x in kleidung.Where(x => x.Name.ToString().Contains("Radler", StringComparison.OrdinalIgnoreCase) && x.Mesh is ArrayMesh))
        {
            var q = (ArrayMesh)x.Mesh;
            if (!Eingezogen.TryGetValue(q, out var am))
            {
                am = new ArrayMesh();
                for (var i = 0; i < q.GetSurfaceCount(); i++)
                {
                    var arr = q.SurfaceGetArrays(i);
                    var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var nn = arr[(int)Mesh.ArrayType.Normal].AsVector3Array();
                    for (var j = 0; j < v.Length; j++) { v[j] -= nn[j] * RadlerEin; }
                    arr[(int)Mesh.ArrayType.Vertex] = v;
                    am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, flags: q.SurfaceGetFormat(i));
                    am.SurfaceSetMaterial(i, q.SurfaceGetMaterial(i));
                    am.SurfaceSetName(i, q.SurfaceGetName(i));
                }
                am.ResourceName = q.ResourceName;
                Eingezogen[q] = am;
            }
            x.Mesh = am;
            n++;
        }
        return n;
    }

    /// <summary>Radius der Knie-Kapsel (m), 0 = keine.</summary>
    public static readonly float KnieRadius = Wert("B2FEDERKNIE", 0.12f);

    /// <summary>Radius der Hand-Kapsel (m), 0 = keine. Vorgabe 0 (P12-955 R2 geprueft): eine Kapsel um die Hand schiebt die Gelenke
    /// darueber nach oben, der Stoff legt sich ueber die Hand (Nico Bild 3, 13:01 MEZ; Probe 16.12. mit 2,5 und 6 cm wieder so).</summary>
    /// <summary>Oberschenkel-Kapseln (Rock 2, Nico 17.12.2026 06:45 MEZ: zurueck auf v3 und dessen Funde beheben): 1 cm dicker als gemessen
    /// (der Oberschenkel stach beim Laufen vorn kurz durch den Stoff, zwischen zwei Gelenken spannt der Stoff gerade) und erst ab 30 % der
    /// Strecke Huefte -> Knie (die Kugel am Hueftgelenk reichte bis zum Bund und drueckte die oberen Gelenke nach aussen, der Stoff knickte
    /// an der Huefte ein). Lochzaehler Rundum-Video Kleid: 87 -> 31 Bilder mit Haut im Stoff.</summary>
    public static readonly float OberZu = Wert("B2FEDEROBERZU", 0.01f), OberVon = Wert("B2FEDEROBERVON", 0.3f);

    /// <summary>Rock 7 Schritt 2 (Nico 18.12.2026 12:35 MEZ, Kleid Rennen: hinteres Bein an Knie und Wade durch den Stoff, auch v7):
    /// Zuschlag (m) auf die obere Waden-Kapsel (<see cref="WadeZu"/>) und auf den Oberschenkel kurz vor dem Knie (<see cref="KnieZu"/>
    /// ab <see cref="KnieVon"/>). 0 = wie bisher. Probe laeuft.</summary>
    public static readonly float WadeZu = Wert("B2FEDERWADEZU", 0f), KnieZu = Wert("B2FEDERKNIEZU", 0f), KnieVon = Wert("B2FEDERKNIEVON", 0.75f);

    public static readonly float HandRadius = Wert("B2FEDERHAND", 0f);

    /// <summary>Kapseln: (Knochen, Ziel-Knochen fuer die Laenge, Radius, Von, Bis (Anteil der Strecke Knochen -> Ziel), Hinten (m zur
    /// Ruhe-Rueckseite versetzt), Innen (zur Mitte der Hueftgelenke um <see cref="Innen"/> versetzt)) in m Dateimass. Radien am Netz
    /// gemessen (Weisung P12-955 R1, Koerper frau in Ruhe, Abstand der Haut-Ecken von der Achse, 95-%-Wert): Oberschenkel 9,2-9,9 cm,
    /// Knie 7,7-8,1 cm, Wade oben 8,1-11,1 cm um die Achse (Mitte 1,5-2,8 cm hinter der Achse, darum 9,1 cm), Wade unten 4,8-6,4 cm.
    /// Vorher Oberschenkel 8,5 cm und Wade 6 cm: das Knie stand in der Hocke 2-5 cm durch die Kapsel und damit durch den Stoff.</summary>
    public static readonly (string Knochen, string Bis, float Radius, float Von, float BisT, float Hinten, bool InnenSeite)[] Kapseln =
    [
        ("thigh_l", "calf_l", 0.099f + OberZu, OberVon, 1f, 0f, false), ("thigh_r", "calf_r", 0.099f + OberZu, OberVon, 1f, 0f, false),
        ("thigh_l", "calf_l", 0.099f + OberZu + KnieZu, KnieVon, 1f, 0f, false), ("thigh_r", "calf_r", 0.099f + OberZu + KnieZu, KnieVon, 1f, 0f, false),
        // innen am Oberschenkel um Innen (m) zur Mitte versetzt: der Stoff spannt zwischen den Beinen, faellt nicht in die Luecke
        ("thigh_l", "calf_l", 0.085f + OberZu, OberVon, 1f, 0f, true), ("thigh_r", "calf_r", 0.085f + OberZu, OberVon, 1f, 0f, true),
        // Wade oben mit Knie: Mitte 1,5 cm hinter der Achse, Radius 9,6 cm (deckt vorn das Knie mit 8,1 cm, hinten die Wade mit 11,1 cm)
        ("calf_l", "foot_l", 0.096f + WadeZu, 0f, 0.6f, 0.015f, false), ("calf_r", "foot_r", 0.096f + WadeZu, 0f, 0.6f, 0.015f, false),
        ("calf_l", "foot_l", 0.065f, 0.6f, 1f, 0.01f, false), ("calf_r", "foot_r", 0.065f, 0.6f, 1f, 0.01f, false),
        // Knie mit Zuschlag: zwischen zwei Gelenken und zwei Ketten spannt der Stoff gerade (Sehne), am runden Knie stuende er sonst durch
        ("calf_l", "foot_l", KnieRadius, 0f, 0.12f, 0f, false), ("calf_r", "foot_r", KnieRadius, 0f, 0.12f, 0f, false),
        ("hand_l", "middle_04_leaf_l", HandRadius, 0f, 1f, 0f, false), ("hand_r", "middle_04_leaf_r", HandRadius, 0f, 1f, 0f, false),
    ];

    // ---------- Bau ----------

    /// <summary>
    /// Legt die Rock-Knochen an <paramref name="sk"/> an (Ruhelage aus dem Rock-Netz) und gibt den Rock-Netzen in <paramref name="roecke"/>
    /// die Ketten-Gewichte. Rueckgabe: (Knochen, Ecken mit neuen Gewichten, Bericht).
    /// </summary>
    public static (int Knochen, int Ecken, string Bericht) Anlegen(Skeleton3D sk, IList<MeshInstance3D> roecke)
    {
        if (HatKnochen(sk)) { throw new InvalidOperationException("Rock-Knochen schon angelegt"); }
        var becken = sk.FindBone("pelvis");
        var tl = sk.GetBoneGlobalRest(sk.FindBone("thigh_l")).Origin;
        var tr = sk.GetBoneGlobalRest(sk.FindBone("thigh_r")).Origin;
        var mitte = (tl + tr) * 0.5f;
        var lagen = new List<(MeshInstance3D M, List<FigurHaut> H, List<Vector3[]> P)>();
        foreach (var m in roecke)
        {
            var hs = FigurNetz.HautVon(sk, m, null);
            lagen.Add((m, hs, hs.Select(h => FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest)).ToList()));
        }
        var alle = lagen.SelectMany(l => l.H.Zip(l.P).SelectMany(x => x.First.Punkte.Select(v => x.Second[v]))).ToList();
        // oben: Bund des Rocks (hoechste Rock-Ecke minus Bund); die Ketten muessen ueber dem Oberschenkel im Sitzen beginnen
        var oben = Math.Max(mitte.Y + BundUeberHuefte, alle.Max(p => p.Y) - Bund);
        var unten = alle.Min(p => p.Y);
        var glied = (oben - unten) / (Glieder - 1);
        // Lage der Gelenke: je Kette und Glied mittlerer Abstand der Rock-Ecken von der Mitte in diesem Winkel und dieser Hoehe
        var stueck = Mathf.Tau / Ketten;
        var gelenk = new Vector3[Ketten, Glieder];
        for (var c = 0; c < Ketten; c++)
        {
            var w = KettenWinkel(c);
            for (var g = 0; g < Glieder; g++)
            {
                var y = oben - (g * glied);
                var nah = alle.Where(p => MathF.Abs(WinkelAbstand(Winkel(p, mitte), w)) < stueck * 0.5f && MathF.Abs(p.Y - y) < glied * 0.5f).ToList();
                if (nah.Count == 0) { nah = alle.OrderBy(p => MathF.Abs(WinkelAbstand(Winkel(p, mitte), w)) + MathF.Abs(p.Y - y)).Take(8).ToList(); }
                var r = nah.Average(p => new Vector2(p.X - mitte.X, p.Z - mitte.Z).Length());
                gelenk[c, g] = new Vector3(mitte.X + (r * MathF.Sin(w)), y, mitte.Z + (r * MathF.Cos(w)));
            }
        }
        // Knochen: Glied 0 am Becken, jedes weitere am vorigen; Ruhelage ohne Drehung im Skelettraum
        var neu = new int[Ketten, Glieder];
        for (var c = 0; c < Ketten; c++)
        {
            for (var g = 0; g < Glieder; g++)
            {
                var eltern = g == 0 ? becken : neu[c, g - 1];
                sk.AddBone(Name(c, g));
                var b = sk.GetBoneCount() - 1;
                neu[c, g] = b;
                sk.SetBoneParent(b, eltern);
                var global = new Transform3D(Basis.Identity, gelenk[c, g]);
                var rest = sk.GetBoneGlobalRest(eltern).AffineInverse() * global;
                sk.SetBoneRest(b, rest);
                sk.SetBonePosePosition(b, rest.Origin);
                sk.SetBonePoseRotation(b, rest.Basis.GetRotationQuaternion());
                sk.SetBonePoseScale(b, rest.Basis.Scale);
            }
        }
        // Gewichte
        var ecken = 0;
        foreach (var (m, hs, ps) in lagen)
        {
            var skin = (Skin)m.Skin.Duplicate();
            var bind = new int[Ketten, Glieder];
            for (var c = 0; c < Ketten; c++)
            {
                for (var g = 0; g < Glieder; g++)
                {
                    bind[c, g] = skin.GetBindCount();
                    skin.AddNamedBind(Name(c, g), sk.GetBoneGlobalRest(neu[c, g]).AffineInverse());
                }
            }
            var quelle = m.Mesh;
            var mesh = new ArrayMesh();
            for (var k = 0; k < quelle.GetSurfaceCount(); k++)
            {
                var ar = quelle.SurfaceGetArrays(k);
                var p = ps[k];
                var bo = (int[])((int[])ar[(int)Mesh.ArrayType.Bones]).Clone();
                var we = (float[])((float[])ar[(int)Mesh.ArrayType.Weights]).Clone();
                var st = bo.Length / p.Length;
                foreach (var v in hs[k].Punkte)
                {
                    var q = p[v];
                    var tau = (oben - q.Y) / glied;
                    if (tau <= 0f) { continue; }
                    var f = Mathf.SmoothStep(0f, 1f, Math.Min(1f, tau / 0.5f));
                    var d = new Dictionary<int, float>();
                    for (var s = 0; s < st; s++)
                    {
                        if (we[(v * st) + s] > 0f) { d[bo[(v * st) + s]] = d.GetValueOrDefault(bo[(v * st) + s]) + (we[(v * st) + s] * (1f - f)); }
                    }
                    var wv = (Winkel(q, mitte) / stueck) - 0.5f;
                    var c1 = (int)MathF.Floor(wv);
                    var a = wv - c1;
                    c1 = ((c1 % Ketten) + Ketten) % Ketten;
                    var c2 = (c1 + 1) % Ketten;
                    // Glieder: Zelt um die Mitte jedes Abschnitts (Abschnitt g reicht von Gelenk g bis g+1, dreht um Gelenk g)
                    var t = Math.Clamp(tau - 0.5f, 0f, Glieder - 2f);
                    var g1 = Math.Min((int)MathF.Floor(t), Glieder - 2);
                    var u = t - g1;
                    var g2 = Math.Min(g1 + 1, Glieder - 2);
                    void Dazu(int b, float x) { if (x > 0f) { d[b] = d.GetValueOrDefault(b) + x; } }
                    Dazu(bind[c1, g1], f * (1f - a) * (1f - u));
                    Dazu(bind[c1, g2], f * (1f - a) * u);
                    Dazu(bind[c2, g1], f * a * (1f - u));
                    Dazu(bind[c2, g2], f * a * u);
                    var best = d.Where(x => x.Value > 1e-4f).OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(st).ToArray();
                    var sum = best.Sum(x => x.Value);
                    for (var s = 0; s < st; s++)
                    {
                        bo[(v * st) + s] = s < best.Length ? best[s].Key : 0;
                        we[(v * st) + s] = s < best.Length ? best[s].Value / sum : 0f;
                    }
                    ecken++;
                }
                ar[(int)Mesh.ArrayType.Bones] = bo;
                ar[(int)Mesh.ArrayType.Weights] = we;
                mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(quelle, k, st));
                mesh.SurfaceSetMaterial(k, quelle.SurfaceGetMaterial(k));
            }
            mesh.ResourceName = quelle.ResourceName;
            m.Mesh = mesh;
            m.Skin = skin;
        }
        var bericht = string.Create(CultureInfo.InvariantCulture,
            $"knochen {Ketten * Glieder} (ketten {Ketten} glieder {Glieder}), huefte y {oben:0.000} saum y {unten:0.000} glied {glied * 100:0.0} cm, radius oben {Enumerable.Range(0, Ketten).Average(c => new Vector2(gelenk[c, 0].X - mitte.X, gelenk[c, 0].Z - mitte.Z).Length()) * 100:0.0} cm unten {Enumerable.Range(0, Ketten).Average(c => new Vector2(gelenk[c, Glieder - 1].X - mitte.X, gelenk[c, Glieder - 1].Z - mitte.Z).Length()) * 100:0.0} cm");
        return (Ketten * Glieder, ecken, bericht);
    }

    /// <summary>Winkel der Kette um die Mitte (0 = vorn): je ein halbes Stueck versetzt, damit vorn und hinten keine Kette in der Luecke
    /// zwischen den Beinen haengt (der Stoff spannt dort zwischen den Ketten links und rechts wie ein echter Rock).</summary>
    public static float KettenWinkel(int c) => (c + 0.5f) * Mathf.Tau / Ketten;

    private static float Winkel(Vector3 p, Vector3 mitte) => MathF.Atan2(p.X - mitte.X, p.Z - mitte.Z) is var w && w < 0f ? w + Mathf.Tau : MathF.Atan2(p.X - mitte.X, p.Z - mitte.Z);

    private static float WinkelAbstand(float a, float b)
    {
        var d = a - b;
        while (d > MathF.PI) { d -= Mathf.Tau; }
        while (d < -MathF.PI) { d += Mathf.Tau; }
        return d;
    }

    /// <summary>Knochen der Kleidung (Skelett <paramref name="teil"/>), die <paramref name="sk"/> noch nicht hat, mit Ruhelage anhaengen.</summary>
    public static int KnochenUebernehmen(Skeleton3D sk, Skeleton3D teil)
    {
        var n = 0;
        for (var b = 0; b < teil.GetBoneCount(); b++)
        {
            var name = teil.GetBoneName(b);
            if (!IstRockKnochen(name) || sk.FindBone(name) >= 0) { continue; }
            var eltern = sk.FindBone(teil.GetBoneName(teil.GetBoneParent(b)));
            if (eltern < 0) { throw new InvalidOperationException("Rock-Knochen ohne Eltern: " + name); }
            sk.AddBone(name);
            var nb = sk.GetBoneCount() - 1;
            sk.SetBoneParent(nb, eltern);
            var rest = teil.GetBoneRest(b);
            sk.SetBoneRest(nb, rest);
            sk.SetBonePosePosition(nb, rest.Origin);
            sk.SetBonePoseRotation(nb, rest.Basis.GetRotationQuaternion());
            sk.SetBonePoseScale(nb, rest.Basis.Scale);
            n++;
        }
        return n;
    }

    // ---------- Vorgabe aus den Oberschenkeln ----------

    /// <summary>Hochzahl der Naehe: Kette im Winkel d zum Bein folgt seiner Hebung mit cos(d)^Naehe (0,5: auch die Ketten neben dem Bein
    /// heben sich fast ganz mit, sonst geht das Bein seitlich zwischen ihnen durch).</summary>
    public static float Naehe = Wert("B2FEDERNAEHE", 0.5f);

    /// <summary>Anteil (0..1), um den eine Kette beim Kippen zur Richtung des Beins mitgezogen wird (0 = genau nach aussen).</summary>
    public static float Mitziehen = Wert("B2FEDERMIT", 0.8f);

    /// <summary>Hoechstens so weit (Grad) kippt die Vorgabe eine Kette nach aussen.</summary>
    public static float VorgabeMax = Wert("B2FEDERMAX", 130f);

    /// <summary>
    /// Vorgabe der Rock-Ketten (vor den Federn, wie eine Bewegung): hebt sich ein Oberschenkel nach vorn (Sitzen, Hocke), kippt das erste
    /// Glied der vorderen Ketten um denselben Winkel nach aussen, beim Bein nach hinten die hinteren Ketten, beim Bein zur Seite die
    /// seitlichen. Links folgt dem linken, rechts dem rechten Oberschenkel, vorn und hinten in der Mitte beiden je nach Winkel. Die Federn
    /// ziehen zu dieser Lage, die Kapseln halten den Stoff vom Bein weg. Ohne die Vorgabe laege das erste Gelenk vorn beim Sitzen in Hoehe
    /// der Oberschenkel zwischen den Beinen (Lage zum Becken wie im Stehen) und der Stoff hinge zwischen den Knien.
    /// </summary>
    /// <summary>Glaettung der Vorgabe je Bild (0 = keine): Anteil der letzten Kipp-Lage, der bleibt (Rock 2: 0,5; der Uebergang Sitzen ->
    /// Stehen dauert im Spiel nur wenige Bilder, ohne Glaettung schlug der Stoff in einem Bild um). Rock 13: 0,2 - bei 0,5 lief die
    /// Vorgabe beim Gang in die Hocke dem Knie nach und der Stoff riss am Knie auf.</summary>
    public static float Glatt = Wert("B2FEDERGLATT", 0.2f);

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Skeleton3D, Quaternion[]> Letzte = new();

    public static void Vorgabe(Skeleton3D sk)
    {
        var r0 = sk.FindBone(Name(0, 0));
        if (r0 < 0) { return; }
        var becken = sk.FindBone("pelvis");
        // Richtung der Oberschenkel im Ruheraum des Beckens (vorn +z, links +x, unten -y)
        var bp = sk.GetBoneGlobalPose(becken).Basis;
        var br = sk.GetBoneGlobalRest(becken).Basis;
        // je Oberschenkel: Richtung um die Mitte (0 = vorn) und Hebung aus der Senkrechten, beides gegen die Ruhelage
        (float Richtung, float Hebung) Bein(string oben, string unten)
        {
            var d = (sk.GetBoneGlobalPose(sk.FindBone(unten)).Origin - sk.GetBoneGlobalPose(sk.FindBone(oben)).Origin).Normalized();
            d = (br * (bp.Inverse() * d)).Normalized();
            var ruhe = (sk.GetBoneGlobalRest(sk.FindBone(unten)).Origin - sk.GetBoneGlobalRest(sk.FindBone(oben)).Origin).Normalized();
            var hebung = MathF.Max(0f, MathF.Acos(Math.Clamp(-d.Y, -1f, 1f)) - MathF.Acos(Math.Clamp(-ruhe.Y, -1f, 1f)));
            return (MathF.Atan2(d.X, d.Z), hebung);
        }
        var beine = new[] { Bein("thigh_l", "calf_l"), Bein("thigh_r", "calf_r") };
        var alt = Glatt > 0f ? Letzte.GetValue(sk, _ => new Quaternion[Ketten]) : null;
        var max = Mathf.DegToRad(VorgabeMax);
        for (var c = 0; c < Ketten; c++)
        {
            // Nico 16.12.2026 15:12-15:16 MEZ: in der Hocke und beim Aufstehen aus Hocke und Sitzen ging das linke Knie durch den Stoff. Die
            // Ketten neben einem zur Seite gestellten Bein kippten genau nach aussen (zur Seite, wie ein Fluegel), die Ketten ueber dem Bein
            // nach vorn: dazwischen klaffte der Stoff am Knie. Jetzt kippt jede Kette in eine Richtung zwischen ihrer eigenen und der des
            // Beins (Anteil Mitziehen): der Stoff bleibt ueber dem Bein zusammen.
            var w = KettenWinkel(c);
            var alpha = 0f;
            var kipp = w;
            foreach (var (richtung, hebung) in beine)
            {
                var k = MathF.Max(0f, MathF.Cos(WinkelAbstand(w, richtung)));
                var a = hebung * MathF.Pow(k, Naehe);
                if (a <= alpha) { continue; }
                alpha = a;
                kipp = w - (Mitziehen * WinkelAbstand(w, richtung));
            }
            alpha = MathF.Min(max, alpha);
            var b = sk.FindBone(Name(c, 0));
            var achse = new Vector3(MathF.Cos(kipp), 0f, -MathF.Sin(kipp));
            var ziel = new Quaternion(achse, -alpha);
            if (Glatt > 0f && alt is not null && alt[c] is var q0 && q0 != default) { ziel = q0.Slerp(ziel, 1f - Glatt); }
            if (alt is not null) { alt[c] = ziel; }
            sk.SetBonePoseRotation(b, sk.GetBoneRest(b).Basis.GetRotationQuaternion() * ziel);
        }
    }

    private static float Quadrat(float x) => x * x;

    // ---------- Simulator ----------

    public static SpringBoneSimulator3D? Von(Skeleton3D sk) => sk.GetNodeOrNull<SpringBoneSimulator3D>("RockFeder");

    /// <summary>Simulator mit Kapseln an <paramref name="sk"/> (nur, wenn das Skelett Rock-Knochen hat). Rueckgabe null ohne Rock.</summary>
    public static SpringBoneSimulator3D? Einrichten(Skeleton3D sk)
    {
        if (!HatKnochen(sk)) { return null; }
        if (Von(sk) is { } da) { return da; }
        if (FigurFederSchwung.Ziel > 0f || FigurFederSchwung.Log) { sk.AddChild(new FigurFederSchwung { Name = "RockSchwung" }); }
        var sim = new SpringBoneSimulator3D { Name = "RockFeder" };
        sk.AddChild(sim);
        foreach (var (kn, bis, r, von, bisT, hinten, innenSeite) in Kapseln)
        {
            var b = sk.FindBone(kn);
            var z = sk.FindBone(bis);
            if (b < 0 || z < 0 || r <= 0f) { continue; }
            var t = sk.GetBoneGlobalRest(b);
            var o = t.Origin;
            var ziel = sk.GetBoneGlobalRest(z).Origin;
            var a = o + ((ziel - o) * von);
            var e = o + ((ziel - o) * bisT);
            var richtung = (e - a).Normalized();
            var mittel = (a + e) * 0.5f;
            // hinten: Ruhe-Rueckseite (-z), senkrecht zur Achse
            var zurueck = new Vector3(0f, 0f, -1f);
            zurueck = (zurueck - (richtung * zurueck.Dot(richtung))).Normalized();
            mittel += zurueck * hinten;
            if (innenSeite)
            {
                // innere Kapsel: zur Mitte der Hueftgelenke, senkrecht zum Oberschenkel
                var mitteH = (sk.GetBoneGlobalRest(sk.FindBone("thigh_l")).Origin + sk.GetBoneGlobalRest(sk.FindBone("thigh_r")).Origin) * 0.5f;
                var zur = mitteH - a;
                zur = (zur - (richtung * zur.Dot(richtung))).Normalized();
                mittel += zur * Innen;
            }
            var lokal = t.Basis.Inverse() * richtung;
            var k = new SpringBoneCollisionCapsule3D
            {
                Name = "Kapsel_" + kn + (innenSeite ? "_innen" : von >= KnieVon && kn.StartsWith("thigh", StringComparison.Ordinal) ? "_knie" : von > 0f ? "_unten" : ""), BoneName = kn, Radius = r, Height = (e - a).Length() + (2f * r),
                PositionOffset = t.AffineInverse() * mittel, RotationOffset = new Quaternion(Vector3.Up, lokal.Normalized()),
            };
            sim.AddChild(k);
        }
        // Rock 8: Sitzflaeche (beim Sitzen unter den Oberschenkeln, sonst weit weg), siehe Sitzflaeche
        for (var i = 0; i < SitzRollen; i++)
        {
            sim.AddChild(new SpringBoneCollisionCapsule3D { Name = "Sitz_" + i, Radius = SitzRadius, Height = 1f, Position = new Vector3(0f, -100f, 0f) });
        }
        // direkt nach dem Simulator: Nachbarketten zusammenhalten (P12-955 R3)
        sk.AddChild(new FigurFederZusammen { Name = "RockZusammen" });
        // Godot kennt das Skelett erst im Baum: dort die Ketten einrichten (Spiel: beim Eintritt; Bau und Pruefung: in Folgen)
        if (sim.IsInsideTree()) { Konfigurieren(sim); }
        else { sim.Ready += () => Konfigurieren(sim); }
        return sim;
    }

    /// <summary>Rock 8 (Nico 18.12.2026 16:00 und 16:17 MEZ: auf Kiste und Sessel glitschte das Kleid durch den Sitz; es soll mit den
    /// Beinen die L-Form bilden): der Stoff kannte bis dahin nur die Kapseln an den Beinen, keine Moebel. Beim Sitzen liegt jetzt eine
    /// Sitzflaeche aus waagerechten Rollen (quer, Radius <see cref="SitzRadius"/>) unter den Oberschenkeln: Oberkante
    /// <see cref="SitzUnter"/> unter den Oberschenkel-Achsen, vorn bis <see cref="SitzVorKnie"/> vor dem Knie (runde Polsterkante, dort
    /// faellt der Stoff), hinten bis <see cref="SitzHinter"/> hinter die Hueftgelenke, <see cref="SitzBreiteZu"/> breiter als die Huefte.
    /// Nur beim Sitzen und nur, wenn die Oberschenkel fast waagerecht liegen (Hinsetzen: erst wenn das Gesaess unten ist); sonst liegen
    /// die Rollen weit unter der Figur. B2SITZFLAECHE=aus fuer Vergleiche (spaeter: Drehhocker ohne Flaeche).</summary>
    public static readonly bool SitzAn = System.Environment.GetEnvironmentVariable("B2SITZFLAECHE") != "aus";

    public const int SitzRollen = 8;
    public static readonly float SitzRadius = Wert("B2SITZR", 0.06f), SitzUnter = Wert("B2SITZUNTER", 0.115f), SitzVorKnie = Wert("B2SITZVOR", -0.03f),
        SitzHinter = Wert("B2SITZHINTER", 0.2f), SitzBreiteZu = Wert("B2SITZBREITE", 0.3f), SitzNeigung = Wert("B2SITZNEIG", 0.5f);

    /// <summary>Sitzflaeche je Bild setzen (siehe <see cref="SitzAn"/>); <paramref name="sitzt"/>: die Figur sitzt (FigurTun.Sitzen).
    /// Rueckgabe: Flaeche liegt unter der Figur.</summary>
    public static bool Sitzflaeche(Skeleton3D sk, bool sitzt)
    {
        if (Von(sk) is not { } sim) { return false; }
        Vector3 P(string n) => sk.GetBoneGlobalPose(sk.FindBone(n)).Origin;
        var (hl, hr, kl, kr) = (P("thigh_l"), P("thigh_r"), P("calf_l"), P("calf_r"));
        var huefte = (hl + hr) * 0.5f;
        var knie = (kl + kr) * 0.5f;
        var bein = knie - huefte;
        var vorn = new Vector3(bein.X, 0f, bein.Z);
        var an = SitzAn && sitzt && vorn.Length() > 1e-3f && bein.Y / bein.Length() > -SitzNeigung;
        var seite = (hl - hr) with { Y = 0f };
        if (an && seite.Length() < 1e-3f) { an = false; }
        float vornLaenge = 0f, breite = 0f, oben = 0f;
        if (an)
        {
            vorn = vorn.Normalized();
            seite = (seite - (vorn * seite.Dot(vorn))).Normalized();
            vornLaenge = (knie - huefte).Dot(vorn);
            breite = (hl - hr).Length() + SitzBreiteZu;
            oben = MathF.Min(huefte.Y, knie.Y) - SitzUnter;
        }
        var laenge = vornLaenge + SitzHinter + SitzVorKnie - SitzRadius;
        for (var i = 0; i < SitzRollen; i++)
        {
            if (sim.GetNodeOrNull<SpringBoneCollisionCapsule3D>("Sitz_" + i) is not { } k) { continue; }
            if (!an) { k.Position = new Vector3(0f, -100f, 0f); continue; }
            // von vorn (Polsterkante) nach hinten, gleichmaessig ueber die Tiefe
            var weg = (vornLaenge + SitzVorKnie - SitzRadius) - (laenge * i / (SitzRollen - 1));
            var mitte = huefte + (vorn * weg);
            k.Radius = SitzRadius;
            k.Height = breite + (2f * SitzRadius);
            k.Transform = new Transform3D(new Basis(seite.Cross(vorn), seite, vorn), new Vector3(mitte.X, oben - SitzRadius, mitte.Z));
        }
        return an;
    }

    private static bool Konfiguriert(SpringBoneSimulator3D sim) =>
        sim.SettingCount == Ketten && sim.GetJointCount(0) == Glieder && sim.IsConfigIndividual(0) && MathF.Abs(sim.GetJointRadius(0, 0) - GelenkRadius) < 1e-6f;

    /// <summary>Ketten und Werte je Gelenk (nur im Baum, siehe Einrichten).</summary>
    public static void Konfigurieren(SpringBoneSimulator3D sim)
    {
        if (Konfiguriert(sim)) { return; }
        sim.SettingCount = Ketten;
        for (var c = 0; c < Ketten; c++)
        {
            sim.SetRootBoneName(c, Name(c, 0));
            sim.SetEndBoneName(c, Name(c, Glieder - 1));
            sim.SetExtendEndBone(c, false);
            sim.SetCenterFrom(c, SpringBoneSimulator3D.CenterFrom.Node);
            sim.SetCenterNode(c, new NodePath(".."));
            sim.SetEnableAllChildCollisions(c, true);
            // Werte je Gelenk sofort setzen (Godot uebernimmt die Werte der Kette sonst erst im naechsten Bild; Bau und Pruefung
            // laufen ohne Bild). Scharnier: jede Kette schwingt nur in ihrer Ebene (Mitte -> aussen), sie rutscht nicht seitlich unter
            // ein Bein.
            sim.SetIndividualConfig(c, true);
            var w = KettenWinkel(c);
            var achse = new Vector3(MathF.Cos(w), 0f, -MathF.Sin(w));
            for (var j = 0; j < sim.GetJointCount(c); j++)
            {
                sim.SetJointRadius(c, j, j >= GelenkUntenAb ? GelenkUnten : GelenkRadius);
                sim.SetJointStiffness(c, j, j == 0 ? Steifheit : j <= OberGlieder ? SteifheitMitte : SteifheitUnten);
                sim.SetJointDrag(c, j, Bremse);
                sim.SetJointGravity(c, j, j <= OberGlieder ? SchwereMitte : Schwere);
                sim.SetJointGravityDirection(c, j, Vector3.Down);
                sim.SetJointRotationAxis(c, j, SkeletonModifier3D.RotationAxis.Custom);
                sim.SetJointRotationAxisVector(c, j, achse);
            }
        }
        if (!Konfiguriert(sim)) { throw new InvalidOperationException($"Rock-Federn nicht eingerichtet (Gelenke {sim.GetJointCount(0)})"); }
    }

    // ---------- Pruefung und Bau: Bild fuer Bild ----------

    private sealed class Stand
    {
        public Animation? A;
        public double T;
        public readonly Dictionary<int, Transform3D> Ergebnis = [];
    }

    private static readonly Dictionary<ulong, Stand> Staende = [];

    /// <summary>Bilder (je Takt) des Uebergangs aus der Ruhehaltung in die Bewegung beim Einschwingen: 0,25 s wie Spielfigur.Takt.</summary>
    public const int Wechsel = 8;

    /// <summary>Ein Schritt der Federn mit der gesetzten Haltung; danach stehen die Rock-Knochen in der Haltung des Simulators.</summary>
    private static void Schritt(Skeleton3D sk, SpringBoneSimulator3D sim, Stand st, double dt)
    {
        st.Ergebnis.Clear();
        void Fertig()
        {
            for (var b = 0; b < sk.GetBoneCount(); b++)
            {
                if (IstRockKnochen(sk.GetBoneName(b))) { st.Ergebnis[b] = sk.GetBonePose(b); }
            }
        }
        // wie im Spiel: dort stellt Godot die Knochen nach jedem Bild auf die Haltung vor den Modifiern zurueck (Glieder ab 1 in Ruhe, nur
        // Glied 0 von der Vorgabe); stuenden hier noch die Ergebnisse des letzten Schritts, naehme der Simulator sie als Ziel
        for (var c = 0; c < Ketten; c++)
        {
            for (var g = 1; g < Glieder; g++)
            {
                var b = sk.FindBone(Name(c, g));
                var r = sk.GetBoneRest(b);
                sk.SetBonePosePosition(b, r.Origin);
                sk.SetBonePoseRotation(b, r.Basis.GetRotationQuaternion());
            }
        }
        sim.ModificationProcessed += Fertig;
        var alt = sk.ModifierCallbackModeProcess;
        sk.ModifierCallbackModeProcess = Skeleton3D.ModifierCallbackModeProcessEnum.Manual;
        sk.Advance(dt);
        sk.Notification((int)Skeleton3D.NotificationUpdateSkeleton);
        sk.ModifierCallbackModeProcess = alt;
        sim.ModificationProcessed -= Fertig;
        foreach (var (b, p) in st.Ergebnis)
        {
            sk.SetBonePosePosition(b, p.Origin);
            sk.SetBonePoseRotation(b, p.Basis.GetRotationQuaternion());
        }
        // Nachbarketten zusammenhalten wie im Spiel (dort laeuft der Schritt im Skelett nach dem Simulator)
        FigurFederZusammen.Von(sk)?.Jetzt(sk);
    }

    /// <summary>
    /// Aus FigurHaltung.Setzen (Haltung von <paramref name="a"/> zur Zeit <paramref name="t"/> ist schon gesetzt): Federn wie im Spiel
    /// nachziehen. Folgt der Aufruf derselben Bewegung mit spaeterer Zeit (hoechstens 1 s), laufen die Federn Bild fuer Bild weiter,
    /// sonst wird neu eingeschwungen (siehe Kopf).
    /// </summary>
    public static void Folgen(Skeleton3D sk, Animation a, double t, Func<Animation, double, int> setzen)
    {
        if (Von(sk) is not { } sim) { return; }
        if (!sk.IsInsideTree()) { throw new InvalidOperationException("Rock-Federn: Skelett nicht im Baum (Federn brauchen den Baum)"); }
        Konfigurieren(sim);
        if (!Staende.TryGetValue(sk.GetInstanceId(), out var st)) { Staende[sk.GetInstanceId()] = st = new Stand(); }
        var ziel = Haltung(sk);
        if (st.A == a && t >= st.T && t - st.T <= 1.0)
        {
            var von = st.T;
            var n = Math.Max(1, (int)Math.Ceiling(((t - von) / Takt) - 1e-6));
            for (var i = 1; i <= n; i++)
            {
                var ti = von + ((t - von) * i / n);
                setzen(a, ti);
                Schritt(sk, sim, st, (t - von) / n);
            }
            if (n == 0) { Anwenden(sk, ziel); Vorgabe(sk); }
        }
        else
        {
            // neu anfangen: Godot legt die Federn beim naechsten Schritt aus der dann gesetzten Haltung neu an
            sim.MutableBoneAxes = sim.MutableBoneAxes;
            var ruhe = Ruhe ?? FigurBewegungen.Hole("Idle_Loop");
            setzen(ruhe, 0);
            var r = Haltung(sk);
            for (var i = 0; i < 15; i++) { Anwenden(sk, r); Vorgabe(sk); Schritt(sk, sim, st, Takt); }
            setzen(a, 0);
            var z0 = Haltung(sk);
            for (var i = 1; i <= Wechsel; i++) { Anwenden(sk, Mischen(r, z0, Mathf.SmoothStep(0f, 1f, i / (float)Wechsel))); Vorgabe(sk); Schritt(sk, sim, st, Takt); }
            var start = a.LoopMode != Animation.LoopModeEnum.None ? -a.Length : 0.0;
            var n = (int)Math.Ceiling((t - start) / Takt);
            for (var i = 1; i <= n; i++)
            {
                var ti = start + ((t - start) * i / n);
                setzen(a, ti < 0 ? ti + a.Length : ti);
                Schritt(sk, sim, st, (t - start) / n);
            }
            if (n == 0) { Anwenden(sk, z0); Vorgabe(sk); Schritt(sk, sim, st, Takt); }
        }
        st.A = a;
        st.T = t;
    }

    private static (Vector3[] P, Quaternion[] R, Vector3[] S) Haltung(Skeleton3D sk)
    {
        var n = sk.GetBoneCount();
        var h = (new Vector3[n], new Quaternion[n], new Vector3[n]);
        for (var b = 0; b < n; b++) { h.Item1[b] = sk.GetBonePosePosition(b); h.Item2[b] = sk.GetBonePoseRotation(b); h.Item3[b] = sk.GetBonePoseScale(b); }
        return h;
    }

    private static void Anwenden(Skeleton3D sk, (Vector3[] P, Quaternion[] R, Vector3[] S) h)
    {
        for (var b = 0; b < h.P.Length; b++)
        {
            sk.SetBonePosePosition(b, h.P[b]);
            sk.SetBonePoseRotation(b, h.R[b]);
            sk.SetBonePoseScale(b, h.S[b]);
        }
    }

    private static (Vector3[] P, Quaternion[] R, Vector3[] S) Mischen((Vector3[] P, Quaternion[] R, Vector3[] S) x, (Vector3[] P, Quaternion[] R, Vector3[] S) y, float f)
    {
        var n = x.P.Length;
        var h = (new Vector3[n], new Quaternion[n], new Vector3[n]);
        for (var b = 0; b < n; b++)
        {
            h.Item1[b] = x.P[b].Lerp(y.P[b], f);
            h.Item2[b] = x.R[b].Normalized().Slerp(y.R[b].Normalized(), f);
            h.Item3[b] = x.S[b].Lerp(y.S[b], f);
        }
        return h;
    }
}
