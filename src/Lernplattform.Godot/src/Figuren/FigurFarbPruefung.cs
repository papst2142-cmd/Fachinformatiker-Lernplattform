// A 1.64.0 (Weisung P12-925 K1, Chat 14.12.2026: "Weiss muss weiss aussehen, gelb gelb ... Pruefung: gemessene Farbe im Licht gegen
// Sollfarbe (Grenze begruenden), Gegenprobe heutiger Stand: rot. Gilt auch fuer die freie Farbwahl im Kaufhaus"): je Koerper, je Outfit
// mit waehlbaren Farben und je Farbe der Vorwahl (dazu Weiss #FFFFFF und Gelb #FACC15 aus dem Fund) wird die echte Spielfigur gebaut
// und eingefaerbt. Fuer jedes Material mit Farbgruppe wird die Farbe gerechnet, die der Shader von vorn zeigt (Farbe des Materials mal
// mittlere Farbe seiner Textur mal Licht der Figur von vorn am Tag, FigurLicht.Faktor) und mit der Sollfarbe verglichen (gewaehlte
// Farbe mal Faktor des Stoffs, z. B. Revers 0,85).
//  - Grenze: jeder Farbkanal mindestens Anteil * Soll - Zugabe und hoechstens Soll + Zugabe. Anteil 0,85: Weiss erscheint dann
//    mindestens als #D9D9D9 (noch weiss, heller als jedes Grau der Vorwahl #8A8F96), Gelb #FACC15 mindestens #D5AD12 (gelb, nicht
//    Senf #C9A227 der Vorwahl); Zugabe 0,02 fuer dunkle Kanaele (Rundung der Textur).
//  - Weisung P12-929 (Nico 13:44/13:45): ebenso Haut (jede Hautstufe) sowie Haar und Bart (alle natuerlichen Haarfarben und die freien
//    Proben Weiss, Schwarz, Gelb, Rot, Blau): gewaehlte Farbe = gezeigte Farbe, gleiche Grenze (MessenHautHaar).
//  - Gegenprobe: dieselbe Rechnung mit dem Licht bis A 1.64.0 (FigurLicht.FaktorAlt, uHell 0,72) muss rot sein (Weiss von vorn 0,49).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurFarbPruefung
{
    /// <summary>Kleinster Anteil der Sollfarbe je Kanal (siehe Kopf).</summary>
    public const float Anteil = 0.85f;

    /// <summary>Zugabe je Kanal (0..1) fuer dunkle Kanaele.</summary>
    public const float Zugabe = 0.02f;

    /// <summary>Licht von vorn auf die Brust (Normale +Z gegen die Lichtrichtung der Figur).</summary>
    public static float VornLicht => Math.Max(FigurLicht.Richtung.Dot(new Vector3(0f, 0f, 1f)), 0f);

    /// <summary>Farben der Pruefung: die Vorwahl des Kaufhauses und die beiden Farben aus dem Fund.</summary>
    public static IEnumerable<string> Farben => Outfits.Vorwahl.Select(v => v.Hex).Append("#FFFFFF").Append("#FACC15");

    private static readonly Dictionary<ulong, Vector3> MittelCache = [];

    /// <summary>Mittlere Farbe einer Textur (0..1).</summary>
    public static Vector3 Mittel(Texture2D tex)
    {
        var id = tex.GetRid().Id;
        if (MittelCache.TryGetValue(id, out var m)) { return m; }
        // Kopie: ohne Grafikchip (--headless) gibt GetImage das gespeicherte Bild selbst zurueck, Aendern veraenderte die Textur (A 1.65.0)
        var bild = (Image)tex.GetImage().Duplicate();
        if (bild.IsCompressed()) { bild.Decompress(); }
        var (w, h) = (bild.GetWidth(), bild.GetHeight());
        var schritt = Math.Max(1, Math.Min(w, h) / 256);
        double r = 0, g = 0, b = 0;
        long n = 0;
        for (var y = 0; y < h; y += schritt)
        {
            for (var x = 0; x < w; x += schritt)
            {
                var c = bild.GetPixel(x, y);
                (r, g, b, n) = (r + c.R, g + c.G, b + c.B, n + 1);
            }
        }
        m = new Vector3((float)(r / n), (float)(g / n), (float)(b / n));
        MittelCache[id] = m;
        return m;
    }

    /// <summary>
    /// Farbe der Textur, auf die sich die Farbe des Materials bezieht: bei Haut und Haar der Bezug aus dem Einfaerben (Median der
    /// benutzten Bildpunkte, <see cref="Spielfigur.Bezug"/>, A 1.65.0), sonst das Mittel der Textur.
    /// </summary>
    public static Vector3 TexturBezug(Material mat, Texture2D tex) =>
        mat.HasMeta(Spielfigur.Bezug) ? mat.GetMeta(Spielfigur.Bezug).AsVector3() : Mittel(tex);

    /// <summary>Ergebnis je Material: gezeigte Farbe, Sollfarbe.</summary>
    public readonly record struct Stelle(string Koerper, string Modell, string Farbe, string Material, Vector3 Ist, Vector3 IstAlt, Vector3 Soll);

    public static bool Gut(Vector3 ist, Vector3 soll) =>
        Enumerable.Range(0, 3).All(i => ist[i] >= (Anteil * soll[i]) - Zugabe && ist[i] <= soll[i] + Zugabe);

    /// <summary>Alle Stellen (je Koerper, Outfit mit Farbgruppen, Farbe und Material mit Farbgruppe).</summary>
    public static List<Stelle> Messen()
    {
        var liste = new List<Stelle>();
        var hell = FigurLicht.Dunkel * Tageslicht.Tag.Hell;
        foreach (var k in new[] { "mann", "frau" })
        {
            foreach (var om in Outfits.Modelle(k).Where(x => x.Gruppen.Count > 0))
            {
                foreach (var hex in Farben)
                {
                    var farben = new PyObjekt();
                    foreach (var (gruppe, _, _) in om.Gruppen) { farben.Add(gruppe, hex.ToLowerInvariant()); }
                    var aus = new PyObjekt { { "koerper", k }, { "kleidung", om.Id }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", hex.ToLowerInvariant() }, { Outfits.FarbenTeil, farben } };
                    var sf = new Spielfigur(aus);
                    try
                    {
                        var wahl = Color.FromHtml(hex);
                        foreach (var mat in sf.Materialien)
                        {
                            if (Soll(k, om.Id, mat.ResourceName, wahl) is not { } soll) { continue; }
                            var f = mat.GetShaderParameter("uFarbe").AsVector4();
                            var farbe = new Vector3(f.X, f.Y, f.Z);
                            if (mat.GetShaderParameter("uMitBild").AsSingle() > 0.5f && mat.GetShaderParameter("uBild").As<Texture2D>() is { } tex)
                            {
                                farbe *= TexturBezug(mat, tex);
                            }
                            var ist = FigurLicht.Kappen(farbe * FigurLicht.Faktor(VornLicht, hell));
                            var istAlt = farbe * FigurLicht.FaktorAlt(VornLicht, hell);
                            liste.Add(new Stelle(k, om.Id, hex, mat.ResourceName, ist, istAlt, soll));
                        }
                    }
                    finally { sf.Knoten.Free(); }
                }
            }
        }
        liste.AddRange(MessenHautHaar(hell));
        return liste;
    }

    /// <summary>Freie Haarfarben der Pruefung (Weisung P12-929 Nachtrag: Weiss, Schwarz, Gelb, Rot, Blau).</summary>
    public static readonly string[] FreieHaarfarben = ["#ffffff", "#000000", "#facc15", "#e02020", "#2050e0"];

    /// <summary>
    /// Weisung P12-929 (Nico 14.12.2026 13:44: "jede Hautfarbe, Haarfarbe, Kleidungsfarbe soll so aussehen wie gewaehlt"): je Koerper
    /// jede Hautstufe und jede Haarfarbe (natuerliche Vorwahl und freie Proben, beim Mann mit Vollbart) an der echten Spielfigur; Haut
    /// (Material "Superhero") soll die gewaehlte Hautfarbe zeigen, Haar und Bart (Material "Hair") die gewaehlte Haarfarbe.
    /// </summary>
    private static List<Stelle> MessenHautHaar(float hell)
    {
        var liste = new List<Stelle>();
        var proben = new List<(string Koerper, string Art, PyObjekt Aussehen)>();
        foreach (var k in new[] { "mann", "frau" })
        {
            foreach (var (haut, _) in Aussehen.WahlFuer("haut"))
            {
                proben.Add((k, "haut", new PyObjekt { { "koerper", k }, { "kleidung", "alltag" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", haut }, { "bart", "keiner" }, { "oberteil", "cyan" } }));
            }
            var haare = Haarfarben.Natuerlich.Select(n => (n.Hex, n.Wahl)).Concat(FreieHaarfarben.Select(h => (h, Haarfarben.NaechsteWahl(h))));
            foreach (var (hex, wahl) in haare)
            {
                var a = new PyObjekt { { "koerper", k }, { "kleidung", "alltag" }, { "frisur", "kurz" }, { "haut", "hell" }, { "bart", k == "mann" ? "vollbart" : "keiner" }, { "oberteil", "cyan" } };
                Haarfarben.Setzen(a, hex, wahl);
                proben.Add((k, "haar", a));
            }
        }
        foreach (var (k, art, a) in proben)
        {
            var (_, hautHex, _) = FigurAnlageFarben.Kapsel(a);
            var sollHex = art == "haut" ? hautHex : Haarfarben.Von(a);
            var wahl = Color.FromHtml(sollHex);
            var sf = new Spielfigur(a);
            try
            {
                foreach (var mat in sf.Materialien)
                {
                    var name = mat.ResourceName;
                    var passt = art == "haut" ? name.Contains("Superhero", StringComparison.Ordinal) : name.Contains("Hair", StringComparison.Ordinal);
                    if (!passt) { continue; }
                    var f = mat.GetShaderParameter("uFarbe").AsVector4();
                    var farbe = new Vector3(f.X, f.Y, f.Z);
                    if (mat.GetShaderParameter("uMitBild").AsSingle() > 0.5f && mat.GetShaderParameter("uBild").As<Texture2D>() is { } tex)
                    {
                        farbe *= TexturBezug(mat, tex);
                    }
                    var soll = new Vector3(wahl.R, wahl.G, wahl.B);
                    liste.Add(new Stelle(k, art, sollHex, name, FigurLicht.Kappen(farbe * FigurLicht.Faktor(VornLicht, hell)), farbe * FigurLicht.FaktorAlt(VornLicht, hell), soll));
                }
            }
            finally { sf.Knoten.Free(); }
        }
        return liste;
    }

    /// <summary>Sollfarbe eines Materials der Kleidungswelle mit Farbgruppe (null = feste Farbe oder kein solches Material).</summary>
    public static Vector3? Soll(string koerper, string modell, string name, Color wahl)
    {
        var i = name.IndexOf("_KW_", StringComparison.Ordinal);
        if (i < 0)
        {
            // Alltag: Pullover-Oberteil in der Farbe "oberteil" (Textur als Grauwerte mit Mittel 1)
            return modell == "alltag" && (name.Contains("_M_Pullover_", StringComparison.Ordinal) || name.Contains("_M_Oberteil_", StringComparison.Ordinal))
                ? new Vector3(wahl.R, wahl.G, wahl.B) : null;
        }
        var rest = name[(i + 4)..];
        var ende = rest.IndexOf("__", StringComparison.Ordinal);
        var schluessel = ende >= 0 ? rest[..ende] : rest;
        var faktor = 1f;
        var x = schluessel.LastIndexOf("_x", StringComparison.Ordinal);
        if (x > 0 && int.TryParse(schluessel[(x + 2)..], NumberStyles.None, CultureInfo.InvariantCulture, out var nnn))
        {
            faktor = nnn / 100f;
            schluessel = schluessel[..x];
        }
        if (Outfits.Stoff(koerper, modell, schluessel, ende >= 0 ? rest[(ende + 2)..] : null) is not { } st || st.Gruppe == "fest") { return null; }
        var s = st.Faktor * faktor;
        return new Vector3(wahl.R * s, wahl.G * s, wahl.B * s);
    }

    /// <summary>Pruefung mit Bericht (JSON-Zeilen) und Gegenprobe.</summary>
    public static string Bericht(List<string> rotListe)
    {
        var stellen = Messen();
        var zeilen = new List<string>();
        var rot = stellen.Where(s => !Gut(s.Ist, s.Soll)).ToList();
        var rotAlt = stellen.Count(s => !Gut(s.IstAlt, s.Soll));
        if (stellen.Count == 0) { rotListe.Add("Farbe der Kleidung: keine Stelle gemessen (Pruefung blind)"); }
        foreach (var s in rot.Take(20))
        {
            rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Farbe der Kleidung {s.Koerper} {s.Modell} {s.Farbe} {s.Material}: von vorn {Hex(s.Ist)} statt {Hex(s.Soll)}"));
        }
        if (rotAlt == 0) { rotListe.Add("Gegenprobe Farbe der Kleidung: Licht bis A 1.64.0 nicht rot (Pruefung blind)"); }
        foreach (var g in stellen.GroupBy(s => (s.Koerper, s.Modell)))
        {
            var weiss = g.Where(s => s.Farbe == "#FFFFFF").ToList();
            var schlecht = g.MinBy(s => Enumerable.Range(0, 3).Min(i => s.Soll[i] > 0.05f ? s.Ist[i] / s.Soll[i] : 1f));
            zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                $" {{\"koerper\":\"{g.Key.Koerper}\",\"modell\":\"{g.Key.Modell}\",\"stellen\":{g.Count()},\"rot\":{g.Count(s => !Gut(s.Ist, s.Soll))},\"rot_alt\":{g.Count(s => !Gut(s.IstAlt, s.Soll))},\"weiss_vorn\":\"{(weiss.Count == 0 ? "" : Hex(weiss.MinBy(s => s.Ist.X).Ist))}\",\"weiss_vorn_alt\":\"{(weiss.Count == 0 ? "" : Hex(weiss.MinBy(s => s.IstAlt.X).IstAlt))}\"}}"));
            GD.Print(string.Create(CultureInfo.InvariantCulture,
                $"FIGURPRUEFUNG farbe {g.Key.Koerper} {g.Key.Modell}: {g.Count()} stellen, rot {g.Count(s => !Gut(s.Ist, s.Soll))}, alt rot {g.Count(s => !Gut(s.IstAlt, s.Soll))}, weiss vorn {(weiss.Count == 0 ? "-" : Hex(weiss.MinBy(s => s.Ist.X).Ist))} (alt {(weiss.Count == 0 ? "-" : Hex(weiss.MinBy(s => s.IstAlt.X).IstAlt))}), knappste {schlecht.Material} {schlecht.Farbe} {Hex(schlecht.Ist)} soll {Hex(schlecht.Soll)}"));
        }
        GD.Print($"FIGURPRUEFUNG farbe gegenprobe: licht bis A 1.64.0 rot {rotAlt} von {stellen.Count}");
        zeilen.Add($" {{\"gegenprobe\":true,\"rot_alt\":{rotAlt},\"stellen\":{stellen.Count}}}");
        return string.Join(",\n", zeilen);
    }

    private static string Hex(Vector3 c) => string.Create(CultureInfo.InvariantCulture,
        $"#{(int)Math.Round(Math.Clamp(c.X, 0f, 1f) * 255):X2}{(int)Math.Round(Math.Clamp(c.Y, 0f, 1f) * 255):X2}{(int)Math.Round(Math.Clamp(c.Z, 0f, 1f) * 255):X2}");
}
