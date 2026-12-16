// A 1.64.0 (Weisung P12-929 Nachtrag, Nico 14.12.2026 13:44: "jede Hautfarbe, Haarfarbe, Kleidungsfarbe soll so aussehen wie gewaehlt";
// Chat: "Gilt fuer Spielfigur und Leute in der Stadt"): Farbpruefung der Leute. Die Leute zeichnen nicht mit den Materialien der
// Spielfigur, sondern mit einem zusammengelegten Netz (FigurZusammen: Atlas 512er-Kacheln, Farbe durch EckTeiler in der Eckfarbe) bzw. die
// Wartenden mit einem gebackenen Ruhe-Netz und der Farbe der Wahl je Stueck (FigurLicht.WartendMaterial, uHaut/uHaar/uOben). Gemessen
// wird an den echten Netzen: je Flaeche (Herkunft = Material, FigurZusammen.HerkunftNamen) Eckfarbe mal EckTeiler mal Mittel der Atlas-Kachel
// (bei Wartenden dazu die Farbe der Wahl) mal Licht der Figur von vorn am Tag (FigurLicht.Faktor) - so wie der Shader rechnet.
//  - Soll: Haut (Material "Superhero") = gewaehlte Hautfarbe, Haar und Bart ("Hair") = gewaehlte Haarfarbe, Alltags-Oberteil = Farbe
//    des Oberteils; jede andere Flaeche (Hose, Schuhe, Augen, Bauer, Waldlaeufer) = dieselbe Flaeche an der Spielfigur mit diesem
//    Aussehen (Farbe des Materials mal Mittel seiner Textur mal Licht), die FigurFarbPruefung schon prueft.
//  - Grenze wie FigurFarbPruefung.Gut (Anteil 0,85, Zugabe 0,02).
//  - Proben je Koerper: jede Hautstufe, jede Haarfarbe (Leute nur natuerliche, LeuteWahl), jedes Oberteil, Bauer und Waldlaeufer,
//    beim Mann Vollbart und Schnurrbart; Leute nah und fern (beide Fassungen im Netz); Wartende je Koerper jede Wahl von Haut,
//    Haarfarbe und Oberteil.
//  - Gegenproben: dieselbe Rechnung mit dem Licht bis A 1.64.0 (FigurLicht.FaktorAlt) muss rot sein; ebenso mit der Eckfarbe bis
//    A 1.64.0 (Teiler 2, also hoechstens Faktor 2: helle Haut der Leute gelblich #DAB88A statt #F5D0B5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurLeuteFarbPruefung
{
    /// <summary>Ergebnis je Flaeche: wer (leute/wartend), Probe, Material, gezeigte Farbe (neu, Licht bis A 1.64.0), Soll.</summary>
    public readonly record struct Stelle(string Art, string Koerper, string Probe, string Material, Vector3 Ist, Vector3 IstAlt, Vector3 IstTeiler2, Vector3 Soll);

    private static readonly Dictionary<(ulong, Rect2), Vector3> KachelCache = [];

    /// <summary>Mittlere Farbe einer Kachel des Atlas (0..1), Rechteck in Anteilen des Bilds (wie CUSTOM0).</summary>
    public static Vector3 KachelMittel(Texture2D atlas, Rect2 r)
    {
        var schl = (atlas.GetRid().Id, r);
        if (KachelCache.TryGetValue(schl, out var m)) { return m; }
        // Kopie: ohne Grafikchip (--headless) gibt GetImage das gespeicherte Bild selbst zurueck, Aendern veraenderte die Textur (A 1.65.0)
        var bild = (Image)atlas.GetImage().Duplicate();
        if (bild.IsCompressed()) { bild.Decompress(); }
        var (w, h) = (bild.GetWidth(), bild.GetHeight());
        var x0 = (int)Math.Round(r.Position.X * w);
        var y0 = (int)Math.Round(r.Position.Y * h);
        var x1 = (int)Math.Round((r.Position.X + r.Size.X) * w);
        var y1 = (int)Math.Round((r.Position.Y + r.Size.Y) * h);
        var schritt = Math.Max(1, Math.Min(x1 - x0, y1 - y0) / 256);
        double sr = 0, sg = 0, sb = 0;
        long n = 0;
        for (var y = y0; y < y1; y += schritt)
        {
            for (var x = x0; x < x1; x += schritt)
            {
                var c = bild.GetPixel(x, y);
                (sr, sg, sb, n) = (sr + c.R, sg + c.G, sb + c.B, n + 1);
            }
        }
        m = n == 0 ? Vector3.Zero : new Vector3((float)(sr / n), (float)(sg / n), (float)(sb / n));
        KachelCache[schl] = m;
        return m;
    }

    /// <summary>Flaechen eines zusammengelegten Netzes: Material, Eckfarbe (mit Bereich im Alpha), Kachel.</summary>
    public static List<(string Material, Color Eck, Rect2 Kachel)> Flaechen(ArrayMesh netz)
    {
        var liste = new List<(string, Color, Rect2)>();
        if (!netz.HasMeta(FigurZusammen.HerkunftNamen)) { return liste; }
        var namen = netz.GetMeta(FigurZusammen.HerkunftNamen).AsStringArray();
        var ab = netz.GetMeta(FigurZusammen.HerkunftAb).AsInt32Array();
        var ar = netz.SurfaceGetArrays(0);
        var farben = (Color[])ar[(int)Mesh.ArrayType.Color];
        var kacheln = (float[])ar[(int)Mesh.ArrayType.Custom0];
        for (var i = 0; i < namen.Length; i++)
        {
            if (ab[i + 1] <= ab[i]) { continue; }
            var e = ab[i];
            liste.Add((namen[i], farben[e], new Rect2(kacheln[4 * e], kacheln[(4 * e) + 1], kacheln[(4 * e) + 2], kacheln[(4 * e) + 3])));
        }
        return liste;
    }

    private static Vector3 V(Color c) => new(c.R, c.G, c.B);

    /// <summary>Gegenprobe Eckfarbe bis A 1.64.0: Teiler 2, also jeder Kanal hoechstens 2 (bei den Wartenden auch die Farbe der Wahl).</summary>
    private static Vector3 Teiler2(Vector3 roh) => new(Math.Min(roh.X, 2f), Math.Min(roh.Y, 2f), Math.Min(roh.Z, 2f));

    /// <summary>Gezeigte Farbe je Material an der Spielfigur mit diesem Aussehen (ohne Licht): Farbe mal Mittel der Textur.</summary>
    private static Dictionary<string, Vector3> Bezug(PyObjekt a)
    {
        var d = new Dictionary<string, Vector3>(StringComparer.Ordinal);
        var sf = new Spielfigur(a);
        try
        {
            foreach (var mat in sf.Materialien)
            {
                var f = mat.GetShaderParameter("uFarbe").AsVector4();
                var farbe = new Vector3(f.X, f.Y, f.Z);
                if (mat.GetShaderParameter("uMitBild").AsSingle() > 0.5f && mat.GetShaderParameter("uBild").As<Texture2D>() is { } tex)
                {
                    farbe *= FigurFarbPruefung.TexturBezug(mat, tex);
                }
                d[mat.ResourceName] = farbe;
            }
        }
        finally { sf.Knoten.Free(); }
        return d;
    }

    /// <summary>Soll (ohne Licht) einer Flaeche: Haut, Haar/Bart, Alltags-Oberteil aus der Wahl, sonst die Flaeche der Spielfigur.</summary>
    private static Vector3? Soll(string material, PyObjekt a, Dictionary<string, Vector3> bezug)
    {
        var (oben, haut, _) = FigurAnlageFarben.Kapsel(a);
        return FigurZusammen.Bereich(material) switch
        {
            FigurZusammen.BereichHaut => V(Color.FromHtml(haut)),
            FigurZusammen.BereichHaar => V(Color.FromHtml(Haarfarben.Von(a))),
            FigurZusammen.BereichOberteil when Lernplattform.Core.Spiel.Aussehen.Wert(a, "kleidung") == "alltag" => V(Color.FromHtml(oben)),
            _ => bezug.TryGetValue(material, out var b) ? b : null,
        };
    }

    private static PyObjekt Person(string k, string kleidung, string haut, string haarfarbe, string oberteil, string bart, string frisur) =>
        Lernplattform.Core.Spiel.Aussehen.Normalisieren(new PyObjekt
        {
            { "koerper", k }, { "kleidung", kleidung }, { "frisur", frisur }, { "haarfarbe", haarfarbe }, { "haut", haut }, { "bart", bart }, { "oberteil", oberteil },
        });

    /// <summary>Proben der Leute je Koerper (eine Wahl je Probe geaendert, der Rest wie die erste Probe).</summary>
    public static IEnumerable<(string Koerper, string Probe, PyObjekt Aussehen)> Proben()
    {
        foreach (var k in new[] { "mann", "frau" })
        {
            var frisur = k == "frau" ? "lang" : "kurz";
            foreach (var (haut, _) in Lernplattform.Core.Spiel.Aussehen.WahlFuer("haut"))
            {
                yield return (k, "haut " + haut, Person(k, "alltag", haut, "braun", "cyan", "keiner", frisur));
            }
            foreach (var (haar, _) in Lernplattform.Core.Spiel.Aussehen.WahlFuer("haarfarbe"))
            {
                yield return (k, "haar " + haar, Person(k, "alltag", "mittel", haar, "gruen", k == "mann" ? "vollbart" : "keiner", frisur));
            }
            foreach (var (oben, _) in Lernplattform.Core.Spiel.Aussehen.WahlFuer("oberteil"))
            {
                yield return (k, "oberteil " + oben, Person(k, "alltag", "oliv", "schwarz", oben, "keiner", frisur));
            }
            foreach (var kl in new[] { "peasant", "ranger" })
            {
                yield return (k, "kleidung " + kl, Person(k, kl, "dunkel", "blond", "pink", "keiner", frisur));
            }
            if (k == "mann")
            {
                yield return (k, "bart schnurrbart", Person(k, "alltag", "hell", "rot", "orange", "schnurrbart", "zopf"));
            }
        }
    }

    /// <summary>Alle Stellen der Leute (nah und fern) und der Wartenden.</summary>
    public static List<Stelle> Messen()
    {
        var liste = new List<Stelle>();
        var hell = FigurLicht.Dunkel * Tageslicht.Tag.Hell;
        var licht = FigurLicht.Faktor(FigurFarbPruefung.VornLicht, hell);
        var lichtAlt = FigurLicht.FaktorAlt(FigurFarbPruefung.VornLicht, hell);
        foreach (var (k, probe, a) in Proben())
        {
            var bezug = Bezug(a);
            var sf = new Spielfigur(a, zusammen: true, nahBis: Haupt.LeuteNahBisM * StadtSzene.Meter);
            try
            {
                var atlas = sf.AtlasBild ?? throw new InvalidOperationException("Leute ohne Atlas");
                foreach (var mi in sf.Modell.Haut)
                {
                    var fass = FigurModell.IstFern(mi.Name) || mi.Name.ToString().EndsWith("_fern", StringComparison.Ordinal) ? "fern" : "nah";
                    foreach (var (mat, eck, kachel) in Flaechen((ArrayMesh)mi.Mesh))
                    {
                        if (Soll(mat, a, bezug) is not { } soll) { continue; }
                        var roh = V(eck) * FigurZusammen.EckTeiler;
                        var farbe = roh * KachelMittel(atlas, kachel);
                        var teiler2 = Teiler2(roh) * KachelMittel(atlas, kachel);
                        liste.Add(new Stelle("leute", k, probe + " " + fass, mat, farbe * licht, farbe * lichtAlt, teiler2 * licht, soll));
                    }
                }
            }
            finally { sf.Knoten.Free(); }
        }
        // Wartende: ein Ruhe-Netz je Koerper, die Farbe der Wahl je Stueck (uHaut/uHaar/uOben)
        foreach (var k in new[] { "mann", "frau" })
        {
            var (hautW, haarW, obenW) = Spielfigur.WartendFarben(k);
            var (netz, atlas) = Haupt.WartendNetz(k);
            var grund = Person(k, "alltag", "mittel", "braun", "gruen", "keiner", k == "frau" ? "zopf" : "kurz");
            var bezug = Bezug(grund);
            var flaechen = Flaechen(netz);
            if (flaechen.Count == 0) { continue; }
            var wahlen = new List<(string Probe, PyObjekt A, int Haut, int Haar, int Oben)>();
            var hautW0 = Lernplattform.Core.Spiel.Aussehen.WahlFuer("haut").ToList();
            var haarW0 = Lernplattform.Core.Spiel.Aussehen.WahlFuer("haarfarbe").ToList();
            var obenW0 = Lernplattform.Core.Spiel.Aussehen.WahlFuer("oberteil").ToList();
            for (var i = 0; i < hautW0.Count; i++) { wahlen.Add(("haut " + hautW0[i].Kennung, Person(k, "alltag", hautW0[i].Kennung, "braun", "gruen", "keiner", "kurz"), i, 1, 3)); }
            for (var i = 0; i < haarW0.Count; i++) { wahlen.Add(("haar " + haarW0[i].Kennung, Person(k, "alltag", "mittel", haarW0[i].Kennung, "gruen", "keiner", "kurz"), 1, i, 3)); }
            for (var i = 0; i < obenW0.Count; i++) { wahlen.Add(("oberteil " + obenW0[i].Kennung, Person(k, "alltag", "mittel", "braun", obenW0[i].Kennung, "keiner", "kurz"), 1, 1, i)); }
            foreach (var (probe, a, ih, ia, io) in wahlen)
            {
                foreach (var (mat, eck, kachel) in flaechen)
                {
                    var roh = V(eck) * FigurZusammen.EckTeiler;
                    var farbe = roh * KachelMittel(atlas, kachel);
                    var teiler2 = Teiler2(roh) * KachelMittel(atlas, kachel);
                    if (eck.A < 0.9f)
                    {
                        var w = eck.A > 0.6f ? hautW[ih] : eck.A > 0.4f ? haarW[ia] : obenW[io];
                        farbe *= w;
                        teiler2 *= Teiler2(w);
                    }
                    // feste Flaechen (Hose, Schuhe, Augen) gegen die Spielfigur mit dem Aussehen des Netzes, Wahl-Flaechen gegen die Wahl
                    if ((eck.A < 0.9f ? Soll(mat, a, bezug) : Soll(mat, grund, bezug)) is not { } soll) { continue; }
                    liste.Add(new Stelle("wartend", k, probe, mat, farbe * licht, farbe * lichtAlt, teiler2 * licht, soll));
                }
            }
        }
        return liste;
    }

    /// <summary>Pruefung mit Bericht (JSON-Zeilen) und Gegenprobe.</summary>
    public static string Bericht(List<string> rotListe)
    {
        var stellen = Messen();
        var zeilen = new List<string>();
        var rot = stellen.Where(s => !FigurFarbPruefung.Gut(s.Ist, s.Soll)).ToList();
        var rotAlt = stellen.Count(s => !FigurFarbPruefung.Gut(s.IstAlt, s.Soll));
        foreach (var art in new[] { "leute", "wartend" })
        {
            foreach (var k in new[] { "mann", "frau" })
            {
                if (!stellen.Any(s => s.Art == art && s.Koerper == k)) { rotListe.Add($"Farbe der Leute {art} {k}: keine Stelle gemessen (Pruefung blind)"); }
            }
        }
        foreach (var s in rot.Take(20))
        {
            rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Farbe der Leute {s.Art} {s.Koerper} {s.Probe} {s.Material}: von vorn {Hex(s.Ist)} statt {Hex(s.Soll)}"));
        }
        if (rotAlt == 0) { rotListe.Add("Gegenprobe Farbe der Leute: Licht bis A 1.64.0 nicht rot (Pruefung blind)"); }
        var rotTeiler2 = stellen.Count(s => !FigurFarbPruefung.Gut(s.IstTeiler2, s.Soll));
        if (rotTeiler2 == 0) { rotListe.Add("Gegenprobe Farbe der Leute: Eckfarbe bis A 1.64.0 (Teiler 2) nicht rot (Pruefung blind)"); }
        foreach (var g in stellen.GroupBy(s => (s.Art, s.Koerper, Bereich: Teil(s.Material))))
        {
            var knapp = g.MinBy(s => Enumerable.Range(0, 3).Min(i => s.Soll[i] > 0.05f ? s.Ist[i] / s.Soll[i] : 1f));
            zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                $" {{\"art\":\"{g.Key.Art}\",\"koerper\":\"{g.Key.Koerper}\",\"teil\":\"{g.Key.Bereich}\",\"stellen\":{g.Count()},\"rot\":{g.Count(s => !FigurFarbPruefung.Gut(s.Ist, s.Soll))},\"rot_alt\":{g.Count(s => !FigurFarbPruefung.Gut(s.IstAlt, s.Soll))},\"knappste\":\"{knapp.Probe} {Hex(knapp.Ist)} soll {Hex(knapp.Soll)}\"}}"));
            GD.Print(string.Create(CultureInfo.InvariantCulture,
                $"FIGURPRUEFUNG leute_farbe {g.Key.Art} {g.Key.Koerper} {g.Key.Bereich}: {g.Count()} stellen, rot {g.Count(s => !FigurFarbPruefung.Gut(s.Ist, s.Soll))}, alt rot {g.Count(s => !FigurFarbPruefung.Gut(s.IstAlt, s.Soll))}, knappste {knapp.Probe} {knapp.Material} {Hex(knapp.Ist)} soll {Hex(knapp.Soll)}"));
        }
        foreach (var s in rot.Take(40))
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG leute_farbe rot {s.Art} {s.Koerper} {s.Probe} {s.Material}: {Hex(s.Ist)} soll {Hex(s.Soll)}"));
        }
        GD.Print($"FIGURPRUEFUNG leute_farbe gegenprobe: licht bis A 1.64.0 rot {rotAlt} von {stellen.Count}, eckfarbe teiler 2 rot {rotTeiler2}");
        foreach (var s in stellen.Where(s => !FigurFarbPruefung.Gut(s.IstTeiler2, s.Soll)).Take(6))
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG leute_farbe gegenprobe teiler 2 {s.Art} {s.Koerper} {s.Probe} {s.Material}: {Hex(s.IstTeiler2)} soll {Hex(s.Soll)}"));
        }
        zeilen.Add($" {{\"gegenprobe\":true,\"rot_alt\":{rotAlt},\"rot_teiler2\":{rotTeiler2},\"stellen\":{stellen.Count}}}");
        return string.Join(",\n", zeilen);
    }

    private static string Teil(string material) => FigurZusammen.Bereich(material) switch
    {
        FigurZusammen.BereichHaut => "haut",
        FigurZusammen.BereichHaar => "haar",
        FigurZusammen.BereichOberteil => "oberteil",
        _ => "fest",
    };

    private static string Hex(Vector3 c) => string.Create(CultureInfo.InvariantCulture,
        $"#{(int)Math.Round(Math.Clamp(c.X, 0f, 1f) * 255):X2}{(int)Math.Round(Math.Clamp(c.Y, 0f, 1f) * 255):X2}{(int)Math.Round(Math.Clamp(c.Z, 0f, 1f) * 255):X2}");
}
