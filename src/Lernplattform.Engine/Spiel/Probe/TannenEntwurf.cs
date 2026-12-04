using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// ENTWURF (Weisung P12-638 mit Nachtrag), nur fuer die Bilder, nicht im Spiel: Tannen nach Nicos Vorbild (Korea-Tanne:
/// dichter, breiter, geschlossener Kegel, weicher Umriss aus vielen kleinen Lagen, kurze gerade Spitze, sattes Mittelgruen).
/// Ohne Schalter (<c>LERNPLATTFORM_TANNEN</c> leer) ist alles wie heute.
/// <list type="bullet">
/// <item>A1 bis A3: Zweige bis zum Boden, kein Stamm sichtbar. B1 bis B3: gleiche Krone, unten ein kurzes Stueck Stamm.</item>
/// <item>1 "fein": viele flache Lagen (12 Zacken), kleine Bueschel. 2 "Bueschel": weniger Lagen mit 16 tiefen Zacken.
/// 3 "Fransen": wie 1, dazu im Shader ein weicher Rand (Nadeln am Rand jeder Lage durchsichtig, kein Dreieck mehr).</item>
/// <item>Jede Tanne hat hoechstens so viele Dreiecke wie das heutige Modell (Nico "Nie mehr!"): die Zahl der Lagen folgt aus
/// den Dreiecken des Originals.</item>
/// </list>
/// Farbe: Marke <see cref="Nadel"/> mit u (0 tief innen, 1 Spitze des Bueschels) im Rot und Fransen-Schalter im Blau; den Ton
/// (sattes Mittelgruen, helle Spitzen, dunkle Tiefe) und die Jahreszeit macht der Shader. Gleiche Farbe fuer jede Tanne eines
/// Modells, damit das gemeinsame Zeichnen (Instancing) bleibt (Fund P12-377: ein Ton je Baum trennte die Saetze, +4 300).
/// </summary>
public static class TannenEntwurf
{
    /// <summary>Marke Nadelflaeche (Textur nach der Lage in der Welt).</summary>
    public const int Nadel = 44;

    /// <summary>0 = heute; 11..13 = A1..A3, 21..23 = B1..B3.</summary>
    public static int Variante { get; set; } = Lesen(Environment.GetEnvironmentVariable("LERNPLATTFORM_TANNEN"));

    /// <summary>Mischung der vier gewaehlten Arten in der Stadt (Weisung P12-642, Nico: A1, A2, B1, B2).</summary>
    public const int Mischung = 99;

    /// <summary>Die vier Arten der Mischung (Nico 04.12.2026 11:55 MEZ).</summary>
    public static readonly int[] Arten = [11, 12, 21, 22];

    /// <summary>"A1".."B3" -> 11..23, "MIX" -> <see cref="Mischung"/>, sonst 0.</summary>
    public static int Lesen(string? wert) =>
        wert == "MIX" ? Mischung : wert is { Length: 2 } v && (v[0] == 'A' || v[0] == 'B') && v[1] >= '1' && v[1] <= '3' ? ((v[0] == 'A' ? 10 : 20) + (v[1] - '0')) : 0;

    /// <summary>Name der Variante fuer Bilder und Meldung.</summary>
    public static string Name(int variante) => variante == 0 ? "heute" : variante == Mischung ? "Mischung" : (variante / 10 == 1 ? "A" : "B") + (variante % 10).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Nadelbaum-Modelle der Stadt 1 (Weisung P12-626 und P12-614).</summary>
    public static bool IstTanne(string name) => IstTanneOhneZusatz(Grundname(name));

    /// <summary>Name ohne Zusatz der Art ("gy-pine#12" -> "gy-pine").</summary>
    public static string Grundname(string name) => name.IndexOf('#', StringComparison.Ordinal) is >= 0 and var i ? name[..i] : name;

    /// <summary>Art aus dem Zusatz am Namen (0 = keiner).</summary>
    public static int ArtAmNamen(string name) =>
        name.IndexOf('#', StringComparison.Ordinal) is >= 0 and var i && name.Length >= i + 3 && int.TryParse(name.AsSpan(i + 1, 2), out var v) ? v : 0;

    /// <summary>
    /// Zusatz am Namen (P12-642 mit Nachtrag "Alles auch abwechselnd"): "#" + Art, dann L/M (Schnee leicht/mehr) und V/H (Form
    /// wie Vorbild / Hoehe wie heute), oder W (Schnee und Form waehlt der Shader je Baum nach der Lage, fuer grosse Gruppen mit
    /// Instancing: gleiches Netz fuer alle, sonst zerfiele der Satz).
    /// </summary>
    public static string Zusatz(int art, bool mehr, bool schlank) =>
        "#" + art.ToString(System.Globalization.CultureInfo.InvariantCulture) + (mehr ? "M" : "L") + (schlank ? "H" : "V");

    private static string ZusatzAm(string name) => name.IndexOf('#', StringComparison.Ordinal) is >= 0 and var i ? name[(i + 1)..] : "";

    /// <summary>Mehr Schnee laut Zusatz.</summary>
    public static bool MehrAmNamen(string name) => ZusatzAm(name).Contains('M', StringComparison.Ordinal);

    /// <summary>Hoehe wie heute (schlanker) laut Zusatz.</summary>
    public static bool SchlankAmNamen(string name) => ZusatzAm(name).Contains('H', StringComparison.Ordinal);

    /// <summary>Schnee und Form waehlt der Shader je Baum (Zusatz W).</summary>
    public static bool WahlImShader(string name) => ZusatzAm(name).Contains('W', StringComparison.Ordinal);

    /// <summary>
    /// Wahl je Baum nach der Lage, gleich im Shader (<c>StadtFlaeche.Instanzen</c>, uTanneWahl/uTanneSaat): ganze Achtel der
    /// Lage, Bit 12 = mehr Schnee, Bit 13 = Hoehe wie heute. Ganzzahlig, damit Rechner und Grafikkarte gleich rechnen.
    /// </summary>
    public static uint LageHash(float x, float z, uint saat)
    {
        var qx = (int)MathF.Floor((x * 8f) + 0.5f);
        var qz = (int)MathF.Floor((z * 8f) + 0.5f);
        var h = unchecked(((uint)qx * 73856093u) ^ ((uint)qz * 19349663u));
        return unchecked((h + saat) * 2654435761u);
    }

    /// <summary>Saat der Wahl im Shader (fest aus der Lage der Baeume gesucht, <see cref="Verteilen"/>).</summary>
    public static uint Saat { get; private set; }

    /// <summary>Streckung (Breite, Hoehe, Fuss) eines W-Modells fuer "Hoehe wie heute"; null fuer alle anderen Modelle.</summary>
    public static Vector3? Streckung(string modell)
    {
        lock (Vorrat)
        {
            return StreckungVon.TryGetValue(modell, out var s) ? s : null;
        }
    }

    private static bool IstTanneOhneZusatz(string name) =>
        name.StartsWith("gy-pine", StringComparison.Ordinal) || name.StartsWith("wd-tree_4_a", StringComparison.Ordinal)
        || name == "tree_large" || name == "tree_small";

    /// <summary>Wird das Modell im Entwurf ersetzt?</summary>
    public static bool Ersetzt(string name) => Variante > 0 && IstTanne(name);

    private static readonly Dictionary<(string, int), GrafikModell> Vorrat = [];
    private static readonly HashSet<GrafikModell> Eigen = [];
    private static readonly Dictionary<GrafikModell, GrafikModell> Original = [];
    private static readonly Dictionary<GrafikModell, int> ArtVon = [];
    private static readonly HashSet<GrafikModell> MehrVon = [];
    private static readonly Dictionary<string, Vector3> StreckungVon = [];

    /// <summary>
    /// Mischung (P12-642 Punkt 2): jeder Tanne der Stadt fest eine der vier Arten zuteilen, als Zusatz am Namen ("#12").
    /// Fest nach der Lage (gleicher Baum = immer gleiche Art, Spiel und Werkzeug gleich, nie zufaellig je Start): der Reihe nach
    /// (nach x, dann z) bekommt jeder Baum die Art, die unter seinen schon zugeteilten Nachbarn (Abstand bis 4) am seltensten und
    /// am weitesten weg ist; bei Gleichstand entscheidet ein fester Wert aus der Lage. Grosse Gruppen gleicher Modelle (Instancing)
    /// behalten eine gemeinsame Art.
    /// </summary>
    public static void Verteilen(List<ModellStueck> stuecke, List<ModellStueck>? baeume)
    {
        var alle = new List<(List<ModellStueck> Liste, int Nr, Vector2 Ort)>();
        foreach (var liste in new[] { stuecke, baeume })
        {
            for (var i = 0; liste is not null && i < liste.Count; i++)
            {
                if (IstTanne(liste[i].Name) && ArtAmNamen(liste[i].Name) == 0)
                {
                    alle.Add((liste, i, new Vector2(liste[i].Lage.M41, liste[i].Lage.M43)));
                }
            }
        }
        alle.Sort((a, b) => a.Ort.X != b.Ort.X ? a.Ort.X.CompareTo(b.Ort.X) : a.Ort.Y.CompareTo(b.Ort.Y));
        // Gruppen, die heute gemeinsam gezeichnet werden (ab Instanzen.MindestLagen gleiche Modelle), bleiben EINE Art: sonst
        // zerfallen sie in kleine Gruppen ohne Instancing (Messung P12-642: +3 750 Dreiecke im Nahbild). Feste Art der Reihe
        // nach (Name sortiert) A1, B2, A2, B1; alle anderen Tannen je Baum verschieden von ihren Nachbarn
        var gross = alle.GroupBy(x => Grundname(x.Liste[x.Nr].Name)).Where(g => g.Count() >= Instanzen.MindestLagen)
            .Select(g => g.Key).OrderBy(n => n, StringComparer.Ordinal).ToList();
        int[] reihe = [11, 22, 12, 21];
        // Saat der Wahl im Shader: unter 256 festen Werten die, bei der in den grossen Gruppen die meisten naechsten Nachbarn
        // in Schnee und Form verschieden sind (gleich viele beider Arten bevorzugt); fest aus der Lage, Spiel und Werkzeug gleich
        var grossOrte = alle.Where(x => gross.Contains(Grundname(x.Liste[x.Nr].Name))).Select(x => x.Ort).ToList();
        var besteSaat = 0u;
        var besteGuete = int.MinValue;
        for (var saat = 0u; saat < 256u && grossOrte.Count > 1; saat++)
        {
            var guete = 0;
            var mehrZahl = 0;
            var schlankZahl = 0;
            foreach (var o in grossOrte)
            {
                var h = LageHash(o.X, o.Y, saat);
                mehrZahl += (int)((h >> 12) & 1);
                schlankZahl += (int)((h >> 13) & 1);
                var n = grossOrte.Where(p => p != o).MinBy(p => Vector2.DistanceSquared(p, o));
                var hn = LageHash(n.X, n.Y, saat);
                guete += (int)((((h ^ hn) >> 12) & 1) + (((h ^ hn) >> 13) & 1));
            }
            guete -= Math.Abs((2 * mehrZahl) - grossOrte.Count) + Math.Abs((2 * schlankZahl) - grossOrte.Count);
            if (guete > besteGuete)
            {
                besteGuete = guete;
                besteSaat = saat;
            }
        }
        Saat = besteSaat;
        var gesetzt = new List<(Vector2 Ort, int Art, bool Mehr, bool Schlank)>();
        var frei = new List<(List<ModellStueck> Liste, int Nr, Vector2 Ort)>();
        foreach (var (liste, nr, ort) in alle)
        {
            var g = gross.IndexOf(Grundname(liste[nr].Name));
            if (g < 0)
            {
                frei.Add((liste, nr, ort));
                continue;
            }
            var fest = reihe[g % reihe.Length];
            var h = LageHash(ort.X, ort.Y, Saat);
            gesetzt.Add((ort, fest, ((h >> 12) & 1) == 1, ((h >> 13) & 1) == 1));
            liste[nr] = liste[nr] with { Name = liste[nr].Name + "#" + fest.ToString(System.Globalization.CultureInfo.InvariantCulture) + "W" };
        }
        foreach (var (liste, nr, ort) in frei)
        {
            // Art, Schnee und Form je Baum: am wenigsten gleich mit den schon zugeteilten Nachbarn (Abstand bis 4, naeher
            // zaehlt mehr; gleiche Art 1, gleicher Schnee und gleiche Form je 0,5)
            (int Art, bool Mehr, bool Schlank) beste = (Arten[0], false, false);
            var besteWert = float.MaxValue;
            for (var k = 0; k < Arten.Length * 4; k++)
            {
                var wahl = (Art: Arten[k / 4], Mehr: (k & 1) == 1, Schlank: (k & 2) == 2);
                var wert = 0f;
                foreach (var (o2, a2, m2, s2) in gesetzt)
                {
                    var d = Vector2.Distance(ort, o2);
                    if (d < 4f)
                    {
                        wert += (4f - d) * ((a2 == wahl.Art ? 1f : 0f) + (m2 == wahl.Mehr ? 0.5f : 0f) + (s2 == wahl.Schlank ? 0.5f : 0f));
                    }
                }
                wert += 0.01f * Hash((int)MathF.Round(ort.X * 100), ((int)MathF.Round(ort.Y * 100) * 16) + k);
                if (wert < besteWert)
                {
                    besteWert = wert;
                    beste = wahl;
                }
            }
            gesetzt.Add((ort, beste.Art, beste.Mehr, beste.Schlank));
            liste[nr] = liste[nr] with { Name = liste[nr].Name + Zusatz(beste.Art, beste.Mehr, beste.Schlank) };
        }
    }

    /// <summary>Ersatz fuer <paramref name="original"/> in der Variante (gleiche Grenzen wie das Original, damit Lage und Groesse bleiben).</summary>
    public static GrafikModell Ersatz(GrafikModell original) => Ersatz(original, Variante == Mischung ? Arten[0] : Variante);

    /// <summary>Ersatz in einer bestimmten Art (Mischung: je Baum fest zugeteilt, <see cref="Verteilen"/>).</summary>
    public static GrafikModell Ersatz(GrafikModell original, int art) => Ersatz(original, art, false, false, false);

    /// <summary>Ersatz mit Schnee (leicht/mehr) und Form (Vorbild/Hoehe wie heute); <paramref name="wahl"/> = W-Modell.</summary>
    public static GrafikModell Ersatz(GrafikModell original, int art, bool mehr, bool schlank, bool wahl)
    {
        var code = (art * 8) + (mehr ? 1 : 0) + (schlank ? 2 : 0) + (wahl ? 4 : 0);
        lock (Vorrat)
        {
            if (!Vorrat.TryGetValue((original.Name, code), out var m))
            {
                m = Bauen(original, art, schlank && !wahl, wahl ? "#W" : "");
                if (m.Dreiecke > original.Dreiecke)
                {
                    throw new InvalidOperationException($"Tannen-Entwurf {Name(art)} {original.Name}: {m.Dreiecke} > {original.Dreiecke} Dreiecke");
                }
                Vorrat[(original.Name, code)] = m;
                if (mehr && !wahl)
                {
                    MehrVon.Add(m);
                }
                if (wahl)
                {
                    var schlankM = Bauen(original, art, true, "");
                    var w = (m.Max.X - m.Min.X) > 1e-6f ? (schlankM.Max.X - schlankM.Min.X) / (m.Max.X - m.Min.X) : 1f;
                    StreckungVon[m.Name] = new Vector3(w, (schlankM.Max.Y - schlankM.Min.Y) / (m.Max.Y - m.Min.Y), m.Min.Y);
                }
                Eigen.Add(m);
                ArtVon[m] = art;
                Original[m] = original;
            }
            return m;
        }
    }

    /// <summary>Fernform-Quelle: fuer ein Ersatzmodell das Original (gleiche Grenzen, Fernform wie heute), sonst das Modell selbst.</summary>
    public static GrafikModell FuerFernform(GrafikModell m)
    {
        lock (Vorrat)
        {
            return Original.GetValueOrDefault(m, m);
        }
    }

    /// <summary>Winter: mehr Schnee (Baum ueberwiegend weiss) statt leicht (Weisung P12-641 Punkt 3, zwei Stufen).</summary>
    public static bool SchneeMehr { get; set; } = Environment.GetEnvironmentVariable("LERNPLATTFORM_TANNEN_SCHNEE") == "mehr";

    /// <summary>
    /// Faerbung einer Tanne (alle Jahreszeiten). Nadeln: Marke <see cref="Nadel"/> (+1 Fransen, +2 mehr Schnee), im Gruen nach
    /// der Marke 0,5 + 12 u (u = 0 tief innen .. 1 Spitze des Bueschels), Rot/Blau = Richtung vom Stamm nach aussen (cos/sin,
    /// fuer eine glatte Normale im Shader). Stamm: seine Farbe. Nie je Baum verschieden (Instancing).
    /// </summary>
    public static Modellfaerbung Faerbung(GrafikModell m, Modellfaerbung? heute)
    {
        bool eigen;
        lock (Vorrat)
        {
            eigen = Eigen.Contains(m);
        }
        var art = new byte[m.Dreiecke];
        for (var d = 0; d < m.Dreiecke; d++)
        {
            var f = m.Farben.AsSpan(d * 3, 3);
            var stamm = eigen ? f[1] < 100 : m.Name.StartsWith("gy-pine", StringComparison.Ordinal) ? f[0] == 234 && f[1] == 145 : f[1] <= f[0];
            art[d] = (byte)(stamm ? 0 : 1);
        }
        int artM;
        bool mehrM;
        lock (Vorrat)
        {
            artM = ArtVon.GetValueOrDefault(m, Variante);
            mehrM = MehrVon.Contains(m);
        }
        var marke = Texturen.Marke(Nadel + (artM % 10 == 3 ? 1 : 0) + (SchneeMehr || mehrM ? 2 : 0)) + 0.5f;
        return (d, grund, oben, hoehe) => art[d] switch
        {
            1 => eigen ? new Vector3(grund.X, marke + (12f * Math.Clamp(((grund.Y * 255f) - 100f) / 100f, 0f, 1f)), grund.Z) : new Vector3(0.5f, marke + 7f, 0.5f),
            _ => eigen || heute is null ? grund : heute(d, grund, oben, hoehe),
        };
    }

    // ---------------- Netz ----------------

    private sealed class Bau
    {
        public readonly List<float> Ecken = [];
        public readonly List<byte> Farben = [];
        public readonly List<byte> EckFarben = [];

        public void Dreieck(Vector3 a, Vector3 b, Vector3 c, (byte R, byte G, byte B) fa, (byte R, byte G, byte B) fb, (byte R, byte G, byte B) fc)
        {
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                Ecken.Add(p.X);
                Ecken.Add(p.Y);
                Ecken.Add(p.Z);
            }
            Farben.AddRange([fa.R, fa.G, fa.B]);
            EckFarben.AddRange([fa.R, fa.G, fa.B, fb.R, fb.G, fb.B, fc.R, fc.G, fc.B]);
        }

        public GrafikModell Fertig(string name) => new(name, [.. Ecken], [.. Farben], [.. EckFarben]);
    }

    private static readonly (byte, byte, byte) Stammfarbe = (122, 82, 52);

    /// <summary>Eckfarbe einer Nadel-Ecke: Gruen 100 + 100 u, Rot/Blau Richtung nach aussen (0,5 = keine).</summary>
    private static (byte, byte, byte) N(float u, Vector2 aussen) =>
        ((byte)Math.Clamp(MathF.Round((aussen.X * 0.5f + 0.5f) * 255), 0, 255), (byte)(100 + Math.Clamp(MathF.Round(u * 100), 0, 100)),
         (byte)Math.Clamp(MathF.Round((aussen.Y * 0.5f + 0.5f) * 255), 0, 255));

    private static GrafikModell Bauen(GrafikModell o, int variante, bool schlank, string namenszusatz)
    {
        var art = variante % 10;
        var stamm = variante / 10 == 2;
        var mitte = new Vector3((o.Min.X + o.Max.X) / 2, o.Min.Y, (o.Min.Z + o.Max.Z) / 2);
        var budget = o.Dreiecke;
        // schlanke Saeulenbaeume (tree_large, tree_small): schmale, buschige Saeule in Groesse des Originals (P12-641 Punkt 4)
        var saeule = o.Name is "tree_large" or "tree_small";
        float radius, hoehe;
        if (saeule)
        {
            radius = MathF.Max(o.Max.X - o.Min.X, o.Max.Z - o.Min.Z) / 2;
            hoehe = o.Max.Y - o.Min.Y;
        }
        else
        {
            // Vorbild: Breite unten etwa 0,62 der Hoehe. Breite bis 15 % ueber das heutige Modell, sonst die Hoehe kuerzen
            radius = MathF.Max(o.Max.X - o.Min.X, o.Max.Z - o.Min.Z) / 2 * (schlank ? 1f : 1.15f);
            hoehe = schlank ? o.Max.Y - o.Min.Y : MathF.Min(o.Max.Y - o.Min.Y, 2 * radius / 0.62f);
        }
        var krumm = o.Name.Contains("crooked", StringComparison.Ordinal);
        var klein = budget < 100;
        // Zacken am Rand jeder Lage (innen halb so viele Ecken): je Lage 1,5 x Zacken Dreiecke
        var zacken = klein ? 8 : art == 2 ? 16 : 12;
        var tief = art == 2 ? 0.70f : 0.86f;
        var jeLage = zacken + (zacken / 2);
        var stammSeiten = klein ? 3 : 5;
        var stammDreiecke = stamm ? stammSeiten * 2 : 0;
        var spitzeDreiecke = zacken / 2;
        var lagen = Math.Max(2, (budget - stammDreiecke - spitzeDreiecke) / jeLage);
        if (stamm)
        {
            // Gesamtansicht mit Stamm sonst etwas ueber heute (P12-638 Messungen 1 und 2): eine Lage weniger
            lagen--;
        }
        if (saeule)
        {
            // Saeule in Originalgroesse: hoechstens 2 Lagen, sonst Gesamtansicht ueber heute (P12-641 Messung 1: A1 +102)
            lagen = Math.Min(lagen, 2);
        }
        if (art == 2 && !klein)
        {
            lagen = Math.Min(lagen, 11);
        }
        var b = new Bau();
        // B: freier Stamm unten etwa 14 % der Hoehe (P12-641 Punkt 2), die unterste Lage haengt nicht darueber
        var kroneUnten = stamm ? hoehe * (saeule ? 0.12f : 0.15f) : hoehe * 0.015f;
        var kroneOben = hoehe * (saeule ? 0.86f : 0.90f);
        Vector3 Achse(float y) => mitte + new Vector3(krumm ? radius * 0.16f * MathF.Pow(y / hoehe, 2) : 0, y, 0);
        // Umriss: Tanne breit unten mit geraden Kegelseiten; Saeule fast gleich breit, oben rund
        float R(float y)
        {
            var t = Math.Clamp((y - kroneUnten) / (hoehe - kroneUnten), 0, 1);
            if (saeule)
            {
                return radius * (t < 0.6f ? 1f - (0.12f * t) : 0.93f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((t - 0.6f) / 0.4f, 2))));
            }
            return radius * MathF.Pow(1 - t, 0.78f);
        }
        Vector2 Aussen(Vector3 p, float y)
        {
            var d = new Vector2(p.X - Achse(y).X, p.Z - Achse(y).Z);
            return d.LengthSquared() < 1e-10f ? Vector2.Zero : Vector2.Normalize(d);
        }
        if (stamm)
        {
            var sr = radius * (saeule ? 0.16f : 0.11f);
            var top = kroneUnten + (hoehe * 0.10f);
            for (var s = 0; s < stammSeiten; s++)
            {
                var a0 = s * MathF.Tau / stammSeiten;
                var a1 = (s + 1) * MathF.Tau / stammSeiten;
                Vector3 P(float a, float r, float y) => mitte + new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r);
                var u0 = P(a0, sr, -0.05f);
                var u1 = P(a1, sr, -0.05f);
                var o0 = P(a0, sr * 0.75f, top);
                var o1 = P(a1, sr * 0.75f, top);
                b.Dreieck(u0, u1, o1, Stammfarbe, Stammfarbe, Stammfarbe);
                b.Dreieck(u0, o1, o0, Stammfarbe, Stammfarbe, Stammfarbe);
            }
        }
        var abstand = (kroneOben - kroneUnten) / lagen;
        var gold = 2.39996f;
        for (var i = 0; i < lagen; i++)
        {
            var yRand = kroneUnten + (abstand * (i + (stamm ? 0.35f : 0f)));
            // Lage reicht weit nach oben in die naechste hinein (geschlossen, keine Luecken)
            var yOben = MathF.Min(kroneOben + (abstand * 0.6f), yRand + (abstand * (art == 2 ? 2.4f : 2.8f)));
            var rRand = R(yRand) * 1.04f;
            var rOben = R(yOben) * (saeule ? 0.7f : 0.45f);
            var drehen = i * gold;
            var rand = new Vector3[zacken];
            var u = new float[zacken];
            for (var k = 0; k < zacken; k++)
            {
                var spitz = k % 2 == 0;
                var h1 = Hash(i, k);
                var h2 = Hash(k + 17, i + 5);
                var a = drehen + ((k + ((h1 - 0.5f) * 0.35f)) * MathF.Tau / zacken);
                var r = rRand * (spitz ? 1.0f : tief) * (0.92f + (0.14f * h2));
                // Bueschel haengen etwas: Spitzen tiefer, Kerben hoeher; ohne Stamm unterste Lage bis zum Boden
                var y = yRand + (abstand * (spitz ? -0.35f - (0.25f * h1) : 0.15f));
                y = MathF.Max(y, i == 0 && !stamm ? -0.02f : kroneUnten);
                rand[k] = Achse(y) + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r);
                u[k] = spitz ? 1.0f : 0.7f;
            }
            var innen = zacken / 2;
            var oben = new Vector3[innen];
            for (var j = 0; j < innen; j++)
            {
                var a = drehen + (((2 * j) + 0.5f) * MathF.Tau / zacken);
                oben[j] = Achse(yOben) + new Vector3(MathF.Cos(a) * rOben, 0, MathF.Sin(a) * rOben);
            }
            (byte, byte, byte) Rf(int k) => N(u[k], Aussen(rand[k], rand[k].Y));
            (byte, byte, byte) Of(int j) => N(0, Aussen(oben[j], yOben));
            for (var j = 0; j < innen; j++)
            {
                var k0 = 2 * j;
                var k1 = k0 + 1;
                var k2 = (k0 + 2) % zacken;
                var j1 = (j + 1) % innen;
                b.Dreieck(rand[k0], rand[k1], oben[j], Rf(k0), Rf(k1), Of(j));
                b.Dreieck(rand[k1], rand[k2], oben[j1], Rf(k1), Rf(k2), Of(j1));
                b.Dreieck(rand[k1], oben[j1], oben[j], Rf(k1), Of(j1), Of(j));
            }
        }
        // Spitze: schlank, gerade, kurz (Saeule: flache runde Kappe)
        {
            var seiten = zacken / 2;
            var y0 = kroneOben - (abstand * 0.4f);
            var r0 = R(y0) * (saeule ? 0.9f : 0.75f);
            var spitze = Achse(hoehe);
            for (var s = 0; s < seiten; s++)
            {
                var a0 = s * MathF.Tau / seiten;
                var a1 = (s + 1) * MathF.Tau / seiten;
                var p0 = Achse(y0) + new Vector3(MathF.Cos(a0) * r0, 0, MathF.Sin(a0) * r0);
                var p1 = Achse(y0) + new Vector3(MathF.Cos(a1) * r0, 0, MathF.Sin(a1) * r0);
                b.Dreieck(p0, p1, spitze, N(0.6f, Aussen(p0, y0)), N(0.6f, Aussen(p1, y0)), N(1, Vector2.Zero));
            }
        }
        return b.Fertig(o.Name + namenszusatz);
    }

    private static float Hash(int a, int b)
    {
        var h = (uint)((a * 73856093) ^ (b * 19349663)) * 2654435761u;
        return ((h >> 8) & 0xFFFF) / 65535f;
    }
}
