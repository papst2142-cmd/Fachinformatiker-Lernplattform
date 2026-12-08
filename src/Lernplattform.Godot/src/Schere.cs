// Weisung GP-33 (Nico 08.12.2026 15:03-15:05 MEZ, Bilder GP-15: "Ja, so einbauen"): Boden "mit der Schere" im Godot-Teil.
// Uebernommen aus dem Entwurf der Probe (probe_godot/ausleser/Schere.cs, GP-25/GP-31), dort einmal je Fassung vorberechnet,
// hier beim Start der Stadt gerechnet (StadtRechnen):
// 1. Flache Schichten von oben nach unten: jede Flaeche verliert, was eine hoehere Schicht bedeckt (keine Ueberlappung mehr).
// 2. Danach liegen Strasse, Markierungen, Uebergaenge und Plaetze flach auf dem Boden (Hoehe des Bodens), der Gehweg eine
//    Bordsteinhoehe darueber; am Rand des Gehwegs eine senkrechte Bordsteinkante.
// 3. Tuerweg = b (Nico 15:05): Pflaster-Wege (Marke 10 wie der Gehweg) liegen auf Gehweghoehe, eben mit dem Gehweg; Kante nur
//    zur Strasse (Bordstein) und zu Schnee/Gras (im Entwurf Schalter GP_WEG_HOCH=1, hier immer an).
// 4. Der grosse Boden verliert alles, was eine flache Schicht bedeckt (auch Park, Ufer, Wasser, Gleisbett, die auf ihrer Hoehe
//    bleiben): unter Strassen und Wegen wird kein Boden mehr gezeichnet.
// 5. Neu gegenueber dem Entwurf (GP-15 F3): was auf einer abgesenkten Schicht steht (Laternen, Haltestelle, Ampeln, Baenke,
//    alle anderen Dinge), kommt mit herunter: Stellhoehe aus der Schicht unter dem Fuss (Stellen, Schichten.Versatz). Die Figur
//    nimmt ihre Hoehe aus den neuen Schichten (Schichten.Oben).
// Netze der Engine bleiben unveraendert (das Spiel der App zeichnet weiter wie heute); StadtRechnen ersetzt im Godot-Teil Boden
// und Stadtteile durch die Ergebnisse.
using System.Numerics;
using System.Runtime.InteropServices;
using LibTessDotNet;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotSpiel;

public static class Schere
{
    private const int Z = Netz.Zahlen;

    /// <summary>Unterkante und Oberkante der Schichten, die flach auf den Boden kommen (Weg 0,046 bis Uebergang 0,070).</summary>
    private const float AbsenkenVon = 0.0395f, AbsenkenBis = 0.0705f;

    /// <summary>Alles, was den Boden bedeckt (Park 0,012 bis Uebergang 0,070).</summary>
    private const float DeckeVon = 0.0095f, DeckeBis = 0.0705f;

    /// <summary>Bordsteinhoehe: 12 cm (0,058 Einheiten = 29 cm, also 0,002 je cm).</summary>
    public const float Bordstein = 0.024f;

    private static readonly float BodenY = StadtSzene.Hoehe.Boden;
    private static readonly float GehwegY = StadtSzene.Hoehe.Gehweg;

    /// <summary>Schichten, die auf ihrer Hoehe bleiben (Park, Ufer, Wasser/Gleisbett); alles andere Flache im Band kommt auf
    /// den Boden (Weg, Tuerweg mit Rampe, Gehweg + Bordstein, Strasse, Flaeche, Markierungen, Uebergang).</summary>
    /// GP-33 (Fund 08.12., Bahnuebergang-Foto): die Schwellen (Oberkante 0,05 auf dem Gleisbett) bleiben auch, sonst kamen
    /// sie unter das Gleisbett und schnitten Loecher hinein.
    private static bool Bleibt(float y) =>
        Math.Abs(y - StadtSzene.Hoehe.Park) < 0.0003f || Math.Abs(y - StadtSzene.Hoehe.Ufer) < 0.0003f || Math.Abs(y - StadtSzene.Hoehe.Wasser) < 0.0003f
        || Math.Abs(y - StadtSzene.Hoehe.Schwelle) < 0.0003f;

    /// <summary>GP-33 Tuerweg b (im Entwurf GP-31 F2 nur mit GP_WEG_HOCH=1): Pflaster-Wege (Marke 10 wie der Gehweg) liegen
    /// auf Gehweghoehe statt auf dem Boden, also eben mit dem Gehweg; Kante zum Boden wie ein Bordstein.</summary>
    private static bool WegHoch(float y, Vector3 farbe) =>
        !Bleibt(y) && y >= AbsenkenVon - 0.03f && farbe.Y > 15.5f && ((int)MathF.Floor(farbe.Y / 16f)) - 1 == 10;

    private static float Ziel(float y) => Bleibt(y) ? y : Math.Abs(y - GehwegY) < 0.0005f ? BodenY + Bordstein : BodenY;

    internal readonly record struct Dreieck(int A, int B, int C, float Y, Vector2 P0, Vector2 P1, Vector2 P2, Vector2 Min, Vector2 Max);

    /// <summary>Neue Ecken und Indizes des Netzes Nummer <paramref name="Nr"/> (Name und Art bleiben).</summary>
    public sealed record Ergebnis(int Nr, float[] Ecken, uint[] Indizes);

    /// <summary>Zaehlung fuer Protokoll und Pruefung: Dinge (zusammenhaengende Teile ausser den Schichten) und Fuesse der
    /// abgesenkten Dinge (Mitte des Fusses) je Fassung mit/ohne Kleingruen.</summary>
    public sealed class Zaehlung
    {
        public int Dinge, Abgesenkt;

        /// <summary>Je Fassung alle Dinge: Mitte des Fusses und Unterkante nach dem Absenken.</summary>
        public readonly Dictionary<int, List<(Vector2 Fuss, float Unten)>> Fuesse = new() { [12] = [], [13] = [] };
    }

    /// <summary>Hoehe einer flachen Schicht nach der Schere (Gehweg und Pflaster-Wege eine Bordsteinhoehe ueber dem Boden).</summary>
    private static float NeuY(float y, Vector3 farbe) =>
        Math.Abs(y - GehwegY) < 0.0005f || WegHoch(y, farbe) ? BodenY + Bordstein : Ziel(y);

    public static (List<Ergebnis> Netze, Schichten Schichten, Zaehlung Zaehlung) Bauen(IReadOnlyList<(string Name, int Art, float[] Ecken, int[] Indizes)> netze,
        bool stellen, Action<string>? zeile)
    {
        // Decken aller Stadtteile je Fassung (12 mit Kleingruen, 13 ohne), auch ueber Kachelgrenzen. Jeder Stadtteil wird nur
        // mit den Decken seiner Fassung geschnitten, der Boden (beiden gemeinsam) nur mit denen ohne Kleingruen: sonst fehlte
        // ohne Kleingruen der Boden unter den Kleingruen-Flaechen (Fund 08.12., 18 Loecher)
        var decken = new Dictionary<int, List<Dreieck>> { [12] = [], [13] = [] };
        var schichten = new Dictionary<int, List<(Dreieck D, float NeuY)>> { [12] = [], [13] = [] };
        var indizes = new uint[netze.Count][];
        for (var n = 0; n < netze.Count; n++)
        {
            var (_, art, e, ixInt) = netze[n];
            if (art is not (10 or 12 or 13))
            {
                continue;
            }
            var ix = indizes[n] = MemoryMarshal.Cast<int, uint>(ixInt.AsSpan()).ToArray();
            if (art is 12 or 13)
            {
                foreach (var d in Flache(e, ix, DeckeVon, DeckeBis))
                {
                    decken[art].Add(d);
                    schichten[art].Add((d, NeuY(d.Y, Farbe(e, d.A))));
                }
            }
        }
        var gitter = new Dictionary<int, Gitter> { [12] = new Gitter(decken[12]), [13] = new Gitter(decken[13]) };
        var stellHoehen = new Dictionary<int, Schichten> { [12] = new Schichten(schichten[12]), [13] = new Schichten(schichten[13]) };
        // je Netz unabhaengig (Decken und Schichten nur gelesen, jede Tesselierung mit eigenem Speicher): parallel
        var arbeit = Enumerable.Range(0, netze.Count).Where(n => netze[n].Art is 10 or 12 or 13).ToArray();
        var ergebnisse = new Ergebnis[arbeit.Length];
        var teilZaehlung = new Zaehlung[arbeit.Length];
        Parallel.For(0, arbeit.Length, new ParallelOptions { MaxDegreeOfParallelism = Environment.GetEnvironmentVariable("GP_SCHERE_EINZELN") == "1" ? 1 : -1 }, k =>
        {
            var n = arbeit[k];
            var (_, art, e, _) = netze[n];
            var ix = indizes[n];
            var z = teilZaehlung[k] = new Zaehlung();
            var r = art == 10 ? BodenSchneiden(e, ix, gitter[13])
                : StadtteilSchneiden(e, ix, gitter[art], stellen ? stellHoehen[art] : null, z, z.Fuesse[art]);
            ergebnisse[k] = new Ergebnis(n, r.Ecken, r.Indizes);
            if (DingeDatei is not null)
            {
                lock (DingeSperre)
                {
                    File.AppendAllText(DingeDatei + ".netze", $"SCHERE {netze[n].Name}: {ix.Length / 3} -> {r.Indizes.Length / 3} ecken {r.Ecken.Length / Z}\n");
                    File.WriteAllBytes(DingeDatei + "." + netze[n].Name.Replace(':', '_').Replace(',', '_') + ".bin",
                        [.. MemoryMarshal.AsBytes(r.Ecken.AsSpan()), .. MemoryMarshal.AsBytes(r.Indizes.AsSpan())]);
                }
            }
        });
        var zaehlung = new Zaehlung();
        foreach (var z in teilZaehlung)
        {
            zaehlung.Dinge += z.Dinge;
            zaehlung.Abgesenkt += z.Abgesenkt;
            zaehlung.Fuesse[12].AddRange(z.Fuesse[12]);
            zaehlung.Fuesse[13].AddRange(z.Fuesse[13]);
        }
        var aus = ergebnisse.ToList();
        long vorher = arbeit.Sum(n => (long)indizes[n].Length / 3), nachher = aus.Sum(r => (long)r.Indizes.Length / 3);
        zeile?.Invoke($"Schere: {aus.Count} Netze, Dreiecke vorher {vorher}, nachher {nachher}, Decken mit Kleingruen {decken[12].Count}, ohne {decken[13].Count}, Dinge {zaehlung.Dinge}, davon abgesenkt {zaehlung.Abgesenkt}");
        return (aus, stellHoehen[13], zaehlung);
    }

    /// <summary>Waagerechte Dreiecke (Normale nach oben) mit allen Ecken im Hoehenband.</summary>
    private static IEnumerable<Dreieck> Flache(float[] e, uint[] ix, float von, float bis)
    {
        for (var t = 0; t < ix.Length; t += 3)
        {
            int a = (int)ix[t], b = (int)ix[t + 1], c = (int)ix[t + 2];
            if (IstFlach(e, a, b, c, von, bis, out var y))
            {
                yield return Neu(e, a, b, c, y);
            }
        }
    }

    private static bool IstFlach(float[] e, int a, int b, int c, float von, float bis, out float y)
    {
        y = Math.Max(e[(a * Z) + 1], Math.Max(e[(b * Z) + 1], e[(c * Z) + 1]));
        var ymin = Math.Min(e[(a * Z) + 1], Math.Min(e[(b * Z) + 1], e[(c * Z) + 1]));
        return e[(a * Z) + 4] > 0.9f && ymin >= von && y <= bis;
    }

    private static Dreieck Neu(float[] e, int a, int b, int c, float y)
    {
        Vector2 P(int i) => new(e[i * Z], e[(i * Z) + 2]);
        var p0 = P(a);
        var p1 = P(b);
        var p2 = P(c);
        return new Dreieck(a, b, c, y, p0, p1, p2, Vector2.Min(p0, Vector2.Min(p1, p2)), Vector2.Max(p0, Vector2.Max(p1, p2)));
    }

    private static Vector3 Farbe(float[] e, int i) => new(e[(i * Z) + 6], e[(i * Z) + 7], e[(i * Z) + 8]);

    private static ContourVertex[] Umlauf(Vector2 a, Vector2 b, Vector2 c) =>
        Flaeche(a, b, c) >= 0
            ? [new(new Vec3(a.X, a.Y, 0)), new(new Vec3(b.X, b.Y, 0)), new(new Vec3(c.X, c.Y, 0))]
            : [new(new Vec3(a.X, a.Y, 0)), new(new Vec3(c.X, c.Y, 0)), new(new Vec3(b.X, b.Y, 0))];

    /// <summary>Vereinigung von Dreiecken als Umrisse (aussen gegen, Loecher mit dem Uhrzeigersinn).</summary>
    private static List<ContourVertex[]> Vereinigung(IEnumerable<Dreieck> dreiecke, Vector2 o)
    {
        var tess = new Tess { NoEmptyPolygons = true };
        foreach (var d in dreiecke)
        {
            if (Math.Abs(Flaeche(d.P0, d.P1, d.P2)) < 1e-6f)
            {
                continue;
            }
            tess.AddContour(Umlauf(d.P0 - o, d.P1 - o, d.P2 - o), ContourOrientation.Original);
        }
        tess.Tessellate(WindingRule.Positive, ElementType.BoundaryContours, 3, null, new Vec3(0, 0, 1));
        var aus = new List<ContourVertex[]>();
        for (var k = 0; k < tess.ElementCount; k++)
        {
            int start = tess.Elements[k * 2], anzahl = tess.Elements[(k * 2) + 1];
            aus.Add([.. Enumerable.Range(start, anzahl).Select(i => tess.Vertices[i])]);
        }
        return aus;
    }

    private static bool Innen(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Flaeche(a, b, p), d2 = Flaeche(b, c, p), d3 = Flaeche(c, a, p);
        const float rand = 1e-5f;
        return !((d1 < -rand || d2 < -rand || d3 < -rand) && (d1 > rand || d2 > rand || d3 > rand));
    }

    private static float Flaeche(Vector2 a, Vector2 b, Vector2 c) => ((b.X - a.X) * (c.Y - a.Y)) - ((c.X - a.X) * (b.Y - a.Y));

    /// <summary>Der grosse Boden: jedes Dreieck (auf Bodenhoehe oder der zweiten Bodenplatte bei 0, nach oben) minus alle Decken;
    /// der Rest (Unterseiten, Huegel) bleibt.</summary>
    private static (float[] Ecken, uint[] Indizes) BodenSchneiden(float[] e, uint[] ix, Gitter decken)
    {
        var o = new Ausgabe();
        var gruppen = new Dictionary<(int Y, Vector3 F), List<Dreieck>>();
        for (var t = 0; t < ix.Length; t += 3)
        {
            int a = (int)ix[t], b = (int)ix[t + 1], c = (int)ix[t + 2];
            if (IstFlach(e, a, b, c, -0.0005f, BodenY + 0.0005f, out var y))
            {
                var d = Neu(e, a, b, c, y);
                var fa = Farbe(e, a);
                if (fa == Farbe(e, b) && fa == Farbe(e, c))
                {
                    var schluessel = ((int)MathF.Round(y * 2000f), fa);
                    if (!gruppen.TryGetValue(schluessel, out var l))
                    {
                        gruppen[schluessel] = l = [];
                    }
                    l.Add(d);
                }
                else
                {
                    o.Minus(e, d, decken.Ueber(d, _ => true), y);
                }
            }
            else
            {
                o.Kopie(e, a, b, c);
            }
        }
        foreach (var ((_, farbe), liste) in gruppen)
        {
            var ueber = new HashSet<Dreieck>();
            foreach (var d in liste)
            {
                ueber.UnionWith(decken.Ueber(d, _ => true));
            }
            // die zweite Bodenplatte (y = 0, gross) liegt in der Stadt ganz unter der ersten (y = 0,001): dort entfaellt sie,
            // statt jede Strasse noch einmal auszuschneiden (halb so viele Schnittkanten)
            var y = liste[0].Y;
            foreach (var ((_, _), hoeher) in gruppen)
            {
                if (hoeher[0].Y > y + 0.0005f)
                {
                    ueber.UnionWith(hoeher);
                }
            }
            o.MinusGruppe(liste, [.. ueber], y, farbe);
        }
        return o.Fertig();
    }

    /// <summary>Ein Stadtteil: Schichten im Absenk-Band verlieren, was hoehere Schichten bedecken, und kommen auf den Boden
    /// (Gehweg eine Bordsteinhoehe hoeher, mit Kante); Rand- und Seitenflaechen der Schichten fallen weg; alles andere bleibt.</summary>
    private static (float[] Ecken, uint[] Indizes) StadtteilSchneiden(float[] e, uint[] ix, Gitter decken, Schichten? stellen, Zaehlung zaehlung,
        List<(Vector2 Fuss, float Unten)> fuesse)
    {
        var o = new Ausgabe();
        var rest = new List<int>();
        var gehweg = new List<(Vector2 A, Vector2 B, Vector2 C, Vector3 Farbe)>();
        // Gruppen gleicher Schicht (Hoehe) und gleicher Farbe werden als Ganzes geschnitten (weniger Dreiecke als je Dreieck)
        var gruppen = new Dictionary<(int Y, Vector3 F), List<Dreieck>>();
        for (var t = 0; t < ix.Length; t += 3)
        {
            int a = (int)ix[t], b = (int)ix[t + 1], c = (int)ix[t + 2];
            var ya = e[(a * Z) + 1];
            var yb = e[(b * Z) + 1];
            var yc = e[(c * Z) + 1];
            var ymax = Math.Max(ya, Math.Max(yb, yc));
            var ymin = Math.Min(ya, Math.Min(yb, yc));
            var oben = e[(a * Z) + 4] > 0.9f;
            if (oben && ymin >= DeckeVon && ymax <= AbsenkenBis && ymax - ymin < 0.0005f)
            {
                // flache Schichten: im Absenk-Band (Weg bis Uebergang) auf den Boden, darunter (Park, Ufer, Wasser, Gleisbett)
                // auf ihrer Hoehe; beide verlieren, was hoehere Schichten bedecken (sonst laege z. B. ein Park ueber dem
                // abgesenkten Weg)
                var d = Neu(e, a, b, c, ymax);
                var fa = Farbe(e, a);
                if (fa == Farbe(e, b) && fa == Farbe(e, c))
                {
                    var schluessel = ((int)MathF.Round(ymax * 2000f), fa);
                    if (!gruppen.TryGetValue(schluessel, out var l))
                    {
                        gruppen[schluessel] = l = [];
                    }
                    l.Add(d);
                    continue;
                }
                var istGehweg = Math.Abs(ymax - GehwegY) < 0.0005f || WegHoch(ymax, fa);
                var stuecke = o.Minus(e, d, decken.Ueber(d, h => h.Y > ymax + 0.0005f), istGehweg ? BodenY + Bordstein : Ziel(ymax));
                if (istGehweg)
                {
                    gehweg.AddRange(stuecke.Select(s => (s.A, s.B, s.C, fa)));
                }
            }
            else if (oben && ymin >= StadtSzene.Hoehe.Park - 0.0005f && ymax <= AbsenkenBis && ymax - ymin >= 0.0005f)
            {
                // Tuerweg (steigt von der Tuer zum Gehweg an): eben auf den Boden
                var d = Neu(e, a, b, c, ymax);
                var hoch = WegHoch(ymax, Farbe(e, a));
                var stuecke = o.Minus(e, d, decken.Ueber(d, h => h.Y > ymax + 0.0005f), hoch ? BodenY + Bordstein : BodenY);
                if (hoch)
                {
                    var fa = Farbe(e, a);
                    gehweg.AddRange(stuecke.Select(s => (s.A, s.B, s.C, fa)));
                }
            }
            else if (!oben && ymax <= AbsenkenBis && ymin >= -0.0025f && ymax > StadtSzene.Hoehe.Park + 0.0005f && !Bleibt(ymax))
            {
                // Seiten- und Randflaechen der Schichten (Kanten zwischen Boden und Schicht): entfallen, die Schichten liegen jetzt flach
            }
            else if (stellen is null)
            {
                // Gegenprobe ohne Absenken: gleiche Reihenfolge wie der Entwurf (Netze bytegleich mit dem Ausleser)
                o.Kopie(e, a, b, c);
            }
            else
            {
                rest.Add(t);
            }
        }
        // GP-33: alles andere (Dinge) kommt unveraendert dazu, was auf einer abgesenkten Schicht steht mit ihr herunter
        Stellen(o, e, ix, rest, stellen, zaehlung, fuesse);
        foreach (var ((_, farbe), liste) in gruppen)
        {
            var y = liste[0].Y;
            var istGehweg = Math.Abs(y - GehwegY) < 0.0005f || WegHoch(y, farbe);
            var ziel = istGehweg ? BodenY + Bordstein : Ziel(y);
            var ueber = new HashSet<Dreieck>();
            foreach (var d in liste)
            {
                ueber.UnionWith(decken.Ueber(d, h => h.Y > y + 0.0005f));
            }
            var stuecke = o.MinusGruppe(liste, [.. ueber], ziel, farbe);
            if (istGehweg)
            {
                gehweg.AddRange(stuecke.Select(s => (s.A, s.B, s.C, farbe)));
            }
        }
        BordsteinKanten(o, gehweg);
        return o.Fertig();
    }

    /// <summary>GP-33 (GP-15 F3): die Dinge eines Stadtteils (Laternen, Masten, Haeuschen, Baenke, Baeume ...) als Gruppen
    /// zusammenhaengender Dreiecke (gemeinsame Ecke oder sich beruehrende Huellquader); steht der Fuss einer Gruppe auf einer
    /// Schicht im Absenk-Band, kommt die ganze Gruppe um so viel herunter wie diese Schicht. Ohne <paramref name="stellen"/>
    /// (Gegenprobe) bleibt alles auf alter Hoehe wie im Entwurf.</summary>
    private static void Stellen(Ausgabe o, float[] e, uint[] ix, List<int> rest, Schichten? stellen, Zaehlung zaehlung, List<(Vector2 Fuss, float Unten)> fuesse)
    {
        if (stellen is null || rest.Count == 0)
        {
            foreach (var t in rest)
            {
                o.Kopie(e, (int)ix[t], (int)ix[t + 1], (int)ix[t + 2]);
            }
            return;
        }
        var n = rest.Count;
        var vater = new int[n];
        for (var i = 0; i < n; i++)
        {
            vater[i] = i;
        }
        int Wurzel(int i)
        {
            while (vater[i] != i)
            {
                vater[i] = vater[vater[i]];
                i = vater[i];
            }
            return i;
        }
        void Verbinde(int a, int b)
        {
            a = Wurzel(a);
            b = Wurzel(b);
            if (a != b)
            {
                vater[Math.Max(a, b)] = Math.Min(a, b);
            }
        }
        // 1. gemeinsame Ecken
        var eckeZu = new Dictionary<uint, int>();
        for (var i = 0; i < n; i++)
        {
            for (var k = 0; k < 3; k++)
            {
                var ecke = ix[rest[i] + k];
                if (eckeZu.TryGetValue(ecke, out var j))
                {
                    Verbinde(i, j);
                }
                else
                {
                    eckeZu[ecke] = i;
                }
            }
        }
        // 2. Teile, deren Huellquader sich beruehren (Mast und Leuchtenkopf, Haeuschen und Dach), gehoeren zusammen: einmal
        //    nach Min.X sortiert durchgehen (jedes Teil nur mit denen, die in X ueberlappen)
        var kastenTeil = new Dictionary<int, (Vector3 Min, Vector3 Max)>();
        for (var i = 0; i < n; i++)
        {
            var w = Wurzel(i);
            var (mi, ma) = Kasten(e, ix, rest[i]);
            kastenTeil[w] = kastenTeil.TryGetValue(w, out var k) ? (Vector3.Min(k.Min, mi), Vector3.Max(k.Max, ma)) : (mi, ma);
        }
        var nachX = kastenTeil.OrderBy(k => k.Value.Min.X).ToArray();
        const float rand = 0.0005f;
        for (var i = 0; i < nachX.Length; i++)
        {
            var (wa, (ami, ama)) = nachX[i];
            for (var j = i + 1; j < nachX.Length && nachX[j].Value.Min.X <= ama.X + rand; j++)
            {
                var (wb, (bmi, bma)) = nachX[j];
                // nur ein schwebendes Teil (Unterkante ueber allen Schichten) haengt sich an das, was es beruehrt; zwei Teile mit
                // eigenem Fuss bleiben getrennt (sonst zoege z. B. ein Gleis die Laterne daneben mit, Fund 08.12.)
                if ((ami.Y > DeckeBis + 0.0015f || bmi.Y > DeckeBis + 0.0015f)
                    && ami.Y <= bma.Y + rand && ama.Y >= bmi.Y - rand && ami.Z <= bma.Z + rand && ama.Z >= bmi.Z - rand)
                {
                    Verbinde(wa, wb);
                }
            }
        }
        var kasten = new Dictionary<int, (Vector3 Min, Vector3 Max)>();
        foreach (var (w, (mi, ma)) in kastenTeil)
        {
            var r = Wurzel(w);
            kasten[r] = kasten.TryGetValue(r, out var k) ? (Vector3.Min(k.Min, mi), Vector3.Max(k.Max, ma)) : (mi, ma);
        }
        // 3. Fuss je Gruppe (Mitte der Ecken in den untersten 3 mm), Versatz aus der Schicht darunter
        var fussSumme = new Dictionary<int, (Vector2 Summe, int Zahl)>();
        for (var i = 0; i < n; i++)
        {
            var w = Wurzel(i);
            var unten = kasten[w].Min.Y;
            for (var k = 0; k < 3; k++)
            {
                var ecke = (int)ix[rest[i] + k];
                if (e[(ecke * Z) + 1] < unten + 0.0015f)
                {
                    var (summe, zahl) = fussSumme.TryGetValue(w, out var f) ? f : (Vector2.Zero, 0);
                    fussSumme[w] = (summe + new Vector2(e[ecke * Z], e[(ecke * Z) + 2]), zahl + 1);
                }
            }
        }
        var versatz = new Dictionary<int, float>();
        var liste = DingeDatei is null ? null : new System.Text.StringBuilder();
        foreach (var (w, (summe, zahl)) in fussSumme)
        {
            zaehlung.Dinge++;
            var fuss = summe / zahl;
            var dy = stellen.Versatz(fuss, kasten[w].Min.Y);
            var schichtAlt = liste is null ? 0f : stellen.Oben(fuss)?.Alt ?? -1f;
            liste?.Append(System.FormattableString.Invariant($"{fuss.X:0.###} {fuss.Y:0.###} {kasten[w].Min.Y:0.####} {kasten[w].Max.Y:0.###} {kasten[w].Min.X:0.##} {kasten[w].Min.Z:0.##} {kasten[w].Max.X:0.##} {kasten[w].Max.Z:0.##} {dy:0.####} {schichtAlt:0.####}\n"));
            fuesse.Add((fuss, kasten[w].Min.Y + dy));
            if (dy != 0f)
            {
                versatz[w] = dy;
                zaehlung.Abgesenkt++;
            }
        }
        if (liste is not null)
        {
            lock (DingeSperre)
            {
                File.AppendAllText(DingeDatei!, liste.ToString());
            }
        }
        for (var i = 0; i < n; i++)
        {
            int t = rest[i], a = (int)ix[t], b = (int)ix[t + 1], c = (int)ix[t + 2];
            if (versatz.TryGetValue(Wurzel(i), out var dy))
            {
                o.Kopie(e, a, b, c, dy);
            }
            else
            {
                o.Kopie(e, a, b, c);
            }
        }
    }

    /// <summary>Nur zur Pruefung: Liste aller Dinge (Fuss, Hoehen, Kasten, Versatz) in diese Datei (GP_SCHERE_DINGE).</summary>
    private static readonly string? DingeDatei = Environment.GetEnvironmentVariable("GP_SCHERE_DINGE");
    private static readonly object DingeSperre = new();

    private static (Vector3 Min, Vector3 Max) Kasten(float[] e, uint[] ix, int t)
    {
        Vector3 P(int k) => new(e[(int)ix[t + k] * Z], e[((int)ix[t + k] * Z) + 1], e[((int)ix[t + k] * Z) + 2]);
        var (a, b, c) = (P(0), P(1), P(2));
        return (Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c)));
    }

    /// <summary>GP-33: flache Schichten einer Fassung mit alter und neuer Hoehe, zum Nachschlagen an einem Punkt (Stellhoehe der
    /// Dinge, Instanzen, Ampel-Lichter, Laternenlicht, Hoehe der Figur).</summary>
    public sealed class Schichten
    {
        private const float Zelle = 2f;
        private readonly Dictionary<(int, int), List<(Dreieck D, float NeuY)>> _zellen = [];

        internal Schichten(List<(Dreieck D, float NeuY)> alle)
        {
            foreach (var s in alle)
            {
                for (var x = Zahl(s.D.Min.X); x <= Zahl(s.D.Max.X); x++)
                {
                    for (var y = Zahl(s.D.Min.Y); y <= Zahl(s.D.Max.Y); y++)
                    {
                        if (!_zellen.TryGetValue((x, y), out var l))
                        {
                            _zellen[(x, y)] = l = [];
                        }
                        l.Add(s);
                    }
                }
            }
        }

        private static int Zahl(float v) => (int)MathF.Floor(v / Zelle);

        /// <summary>Oberste Schicht am Punkt (alte Hoehe hoechstens <paramref name="grenze"/>): alte und neue Hoehe.</summary>
        public (float Alt, float Neu)? Oben(Vector2 p, float grenze = float.MaxValue)
        {
            if (!_zellen.TryGetValue((Zahl(p.X), Zahl(p.Y)), out var l))
            {
                return null;
            }
            (float, float)? beste = null;
            foreach (var (d, neuY) in l)
            {
                if (d.Y <= grenze && (beste is null || d.Y > beste.Value.Item1) && p.X >= d.Min.X && p.X <= d.Max.X && p.Y >= d.Min.Y && p.Y <= d.Max.Y
                    && Innen(p, d.P0, d.P1, d.P2))
                {
                    beste = (d.Y, neuY);
                }
            }
            return beste;
        }

        /// <summary>Versatz fuer ein Ding mit Fuss bei <paramref name="p"/> auf Hoehe <paramref name="fussY"/> (im Band der
        /// Schichten): so viel, wie die oberste Schicht unter dem Fuss absinkt (der Abstand darueber bleibt, z. B. Schmuck mit
        /// eigenem Sockel); ohne Schicht darunter oder mit dem Fuss im Boden 0.</summary>
        public float Versatz(Vector2 p, float fussY)
        {
            if (fussY < DeckeVon - 0.0005f || fussY > DeckeBis + 0.0015f)
            {
                return 0f;
            }
            // bis 4 mm in die Schicht hinein gilt noch als "steht darauf" (Fuss etwas eingesenkt, Fund 08.12.)
            return Oben(p, fussY + 0.008f) is { } s ? s.Neu - s.Alt : 0f;
        }
    }

    /// <summary>Senkrechte Kante entlang des Umrisses aller Gehweg-Stuecke (von der Bodenhoehe bis zur Gehweg-Oberkante).</summary>
    private static void BordsteinKanten(Ausgabe o, List<(Vector2 A, Vector2 B, Vector2 C, Vector3 Farbe)> gehweg)
    {
        if (gehweg.Count == 0)
        {
            return;
        }
        var tess = new Tess();
        foreach (var (a, b, c, _) in gehweg)
        {
            var umlauf = Flaeche(a, b, c) > 0 ? new[] { a, b, c } : new[] { a, c, b };
            tess.AddContour([.. umlauf.Select(p => new ContourVertex(new Vec3(p.X, p.Y, 0)))], ContourOrientation.Original);
        }
        tess.Tessellate(WindingRule.Positive, ElementType.BoundaryContours);
        var farbe = gehweg[0].Farbe;
        var oben = BodenY + Bordstein;
        for (var k = 0; k < tess.ElementCount; k++)
        {
            int start = tess.Elements[k * 2], anzahl = tess.Elements[(k * 2) + 1];
            for (var i = 0; i < anzahl; i++)
            {
                var p = tess.Vertices[start + i].Position;
                var q = tess.Vertices[start + ((i + 1) % anzahl)].Position;
                var pa = new Vector2(p.X, p.Y);
                var pb = new Vector2(q.X, q.Y);
                var richtung = pb - pa;
                if (richtung.LengthSquared() < 1e-10f)
                {
                    continue;
                }
                // Umriss gegen den Uhrzeigersinn (Positive): aussen liegt rechts der Laufrichtung
                var n = Vector2.Normalize(new Vector2(richtung.Y, -richtung.X));
                o.Viereck(new Vector3(pa.X, BodenY, pa.Y), new Vector3(pb.X, BodenY, pb.Y), new Vector3(pb.X, oben, pb.Y), new Vector3(pa.X, oben, pa.Y),
                    new Vector3(n.X, 0, n.Y), farbe);
            }
        }
    }

    /// <summary>Raster ueber die Decken (schnelle Suche der Decken ueber einem Dreieck).</summary>
    private sealed class Gitter
    {
        private const float Zelle = 2f;
        private readonly Dictionary<(int, int), List<Dreieck>> _zellen = [];

        public Gitter(List<Dreieck> alle)
        {
            foreach (var d in alle)
            {
                for (var x = Zahl(d.Min.X); x <= Zahl(d.Max.X); x++)
                {
                    for (var y = Zahl(d.Min.Y); y <= Zahl(d.Max.Y); y++)
                    {
                        if (!_zellen.TryGetValue((x, y), out var l))
                        {
                            _zellen[(x, y)] = l = [];
                        }
                        l.Add(d);
                    }
                }
            }
        }

        private static int Zahl(float v) => (int)MathF.Floor(v / Zelle);

        public List<Dreieck> Ueber(Dreieck d, Func<Dreieck, bool> nimmt)
        {
            var treffer = new HashSet<Dreieck>();
            for (var x = Zahl(d.Min.X); x <= Zahl(d.Max.X); x++)
            {
                for (var y = Zahl(d.Min.Y); y <= Zahl(d.Max.Y); y++)
                {
                    if (_zellen.TryGetValue((x, y), out var l))
                    {
                        foreach (var h in l)
                        {
                            if (h.Max.X > d.Min.X && h.Min.X < d.Max.X && h.Max.Y > d.Min.Y && h.Min.Y < d.Max.Y && nimmt(h))
                            {
                                treffer.Add(h);
                            }
                        }
                    }
                }
            }
            return [.. treffer];
        }
    }

    /// <summary>Neue Ecken und Dreiecke (9 Zahlen je Ecke wie Netz: Lage, Normale, Farbe).</summary>
    private sealed class Ausgabe
    {
        private readonly List<float> _e = [];
        private readonly List<uint> _i = [];

        private uint Ecke(Vector3 p, Vector3 n, Vector3 f)
        {
            var nr = (uint)(_e.Count / Z);
            _e.AddRange([p.X, p.Y, p.Z, n.X, n.Y, n.Z, f.X, f.Y, f.Z]);
            return nr;
        }

        public void Kopie(float[] e, int a, int b, int c, float dy = 0f)
        {
            foreach (var k in new[] { a, b, c })
            {
                _i.Add((uint)(_e.Count / Z));
                for (var j = 0; j < Z; j++)
                {
                    // nur die Hoehe verschieben (x + 0 machte aus -0 eine +0: Bytes ungleich dem Entwurf, Fund 08.12.)
                    _e.Add(j == 1 && dy != 0f ? e[(k * Z) + j] + dy : e[(k * Z) + j]);
                }
            }
        }

        public void Viereck(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector3 f)
        {
            var ia = Ecke(a, n, f);
            var ib = Ecke(b, n, f);
            var ic = Ecke(c, n, f);
            var id = Ecke(d, n, f);
            _i.AddRange([ia, ib, ic, ia, ic, id]);
        }

        /// <summary>Dreieck d minus alle Decken (Tesselierung mit Umlaufzahl &gt; 0), Ecken auf Hoehe y, Farbe aus d (baryzentrisch).
        /// Rueckgabe: die neuen Dreiecke (fuer den Bordstein-Umriss).</summary>
        public List<(Vector2 A, Vector2 B, Vector2 C)> Minus(float[] e, Dreieck d, List<Dreieck> decken, float y)
        {
            var neu = new List<(Vector2, Vector2, Vector2)>();
            var flaeche = Flaeche(d.P0, d.P1, d.P2);
            if (Math.Abs(flaeche) < 1e-9f)
            {
                return neu;
            }
            Vector3 Farbe(Vector2 p)
            {
                var w1 = Flaeche(p, d.P1, d.P2) / flaeche;
                var w2 = Flaeche(d.P0, p, d.P2) / flaeche;
                var w3 = 1 - w1 - w2;
                Vector3 F(int i) => new(e[(i * Z) + 6], e[(i * Z) + 7], e[(i * Z) + 8]);
                return (F(d.A) * w1) + (F(d.B) * w2) + (F(d.C) * w3);
            }
            if (decken.Count == 0)
            {
                Dreieck3(d.P0, d.P1, d.P2);
                return neu;
            }
            // Umlauf ausdruecklich (Dreieck gegen, Decken mit dem Uhrzeigersinn) und feste Normale: ohne sie bestimmt die
            // Bibliothek die Ebene aus allen Umrissen selbst und kann sie umdrehen (dann fiel das Dreieck ganz weg)
            var tess = new Tess { NoEmptyPolygons = true };
            // Rechnen um den Schwerpunkt (die Bibliothek rechnet mit float: bei Koordinaten um 60 gingen an langen
            // duennen Dreiecken Teile verloren, Fund 08.12. Ufer x 60-64)
            var o = (d.P0 + d.P1 + d.P2) / 3f;
            tess.AddContour(Umlauf(d.P0 - o, d.P1 - o, d.P2 - o), ContourOrientation.Original);
            foreach (var h in decken)
            {
                // Splitter-Decken ohne Flaeche auslassen: ihr Umlauf ist zufaellig und konnte Flaeche ausserhalb des Dreiecks
                // erzeugen (Fund 08.12.: Ufer-Dreieck ragte ueber seinen Rand, daneben ein Loch)
                if (Math.Abs(Flaeche(h.P0, h.P1, h.P2)) < 1e-6f)
                {
                    continue;
                }
                tess.AddContour([.. Umlauf(h.P0 - o, h.P1 - o, h.P2 - o).Reverse()], ContourOrientation.Original);
            }
            tess.Tessellate(WindingRule.Positive, ElementType.Polygons, 3, null, new Vec3(0, 0, 1));
            foreach (var (r0, r1, r2) in Delaunay(tess))
            {
                Vector2 q0 = r0 + o, q1 = r1 + o, q2 = r2 + o;
                // nie etwas ausserhalb des Quell-Dreiecks (Schwerpunkt muss drin liegen)
                if (!Innen((q0 + q1 + q2) / 3f, d.P0, d.P1, d.P2))
                {
                    continue;
                }
                Dreieck3(q0, q1, q2);
            }
            return neu;

            void Dreieck3(Vector2 p0, Vector2 p1, Vector2 p2)
            {
                if (Math.Abs(Flaeche(p0, p1, p2)) < 1e-10f)
                {
                    return;
                }
                // Umlauf wie die Quelle (Netz zeigt die Oberseite gegen den Uhrzeigersinn von oben gesehen wie das Original)
                if (Math.Sign(Flaeche(p0, p1, p2)) != Math.Sign(flaeche))
                {
                    (p1, p2) = (p2, p1);
                }
                var nach = Vector3.UnitY;
                _i.Add(Ecke(new Vector3(p0.X, y, p0.Y), nach, Farbe(p0)));
                _i.Add(Ecke(new Vector3(p1.X, y, p1.Y), nach, Farbe(p1)));
                _i.Add(Ecke(new Vector3(p2.X, y, p2.Y), nach, Farbe(p2)));
                neu.Add((p0, p1, p2));
            }
        }

        /// <summary>Gruppe (gleiche Schicht, gleiche Farbe) minus Decken: Vereinigung der Gruppe minus Vereinigung der Decken,
        /// einmal tesseliert. Umlauf wie die Quelle (Mehrheit der Gruppe).</summary>
        public List<(Vector2 A, Vector2 B, Vector2 C)> MinusGruppe(List<Dreieck> gruppe, List<Dreieck> decken, float y, Vector3 farbe)
        {
            var neu = new List<(Vector2, Vector2, Vector2)>();
            var positiv = gruppe.Count(d => Flaeche(d.P0, d.P1, d.P2) > 0);
            var vorzeichen = positiv * 2 >= gruppe.Count ? 1 : -1;
            // Rechnen um die Mitte der Gruppe (float-Genauigkeit der Bibliothek, siehe Minus)
            var min = gruppe.Aggregate(new Vector2(float.MaxValue), (m, d) => Vector2.Min(m, d.Min));
            var max = gruppe.Aggregate(new Vector2(float.MinValue), (m, d) => Vector2.Max(m, d.Max));
            var o = (min + max) / 2f;
            var tess = new Tess { NoEmptyPolygons = true };
            foreach (var u in Vereinigung(gruppe, o))
            {
                tess.AddContour(u, ContourOrientation.Original);
            }
            if (decken.Count > 0)
            {
                foreach (var u in Vereinigung(decken, o))
                {
                    tess.AddContour([.. u.Reverse()], ContourOrientation.Original);
                }
            }
            tess.Tessellate(WindingRule.Positive, ElementType.Polygons, 3, null, new Vec3(0, 0, 1));
            foreach (var (q0, q1, q2) in Delaunay(tess))
            {
                Vector2 p0 = q0 + o, p1 = q1 + o, p2 = q2 + o;
                var fl = Flaeche(p0, p1, p2);
                if (Math.Abs(fl) < 1e-10f)
                {
                    continue;
                }
                if (Math.Sign(fl) != vorzeichen)
                {
                    (p1, p2) = (p2, p1);
                }
                _i.Add(Ecke(new Vector3(p0.X, y, p0.Y), Vector3.UnitY, farbe));
                _i.Add(Ecke(new Vector3(p1.X, y, p1.Y), Vector3.UnitY, farbe));
                _i.Add(Ecke(new Vector3(p2.X, y, p2.Y), Vector3.UnitY, farbe));
                neu.Add((p0, p1, p2));
            }
            return neu;
        }

        public (float[] Ecken, uint[] Indizes) Fertig() => ([.. _e], [.. _i]);

        /// <summary>Ergebnis der Bibliothek mit Kantentausch (Lawson) zur eingeschraenkten Delaunay-Zerlegung: gleiche Flaeche und
        /// gleicher Umriss, aber moeglichst keine langen duennen Splitter (die kosten die GPU Rechenzeit an jeder Kante).</summary>
        private static List<(Vector2, Vector2, Vector2)> Delaunay(Tess tess)
        {
            var p = new Vector2[tess.VertexCount];
            for (var v = 0; v < p.Length; v++)
            {
                p[v] = new Vector2(tess.Vertices[v].Position.X, tess.Vertices[v].Position.Y);
            }
            var d = new List<int[]>();
            for (var k = 0; k < tess.ElementCount; k++)
            {
                int a = tess.Elements[k * 3], b = tess.Elements[(k * 3) + 1], c = tess.Elements[(k * 3) + 2];
                if (a < 0 || b < 0 || c < 0)
                {
                    continue;
                }
                d.Add(Flaeche(p[a], p[b], p[c]) >= 0 ? [a, b, c] : [a, c, b]);
            }
            // Kante (von, nach) gegen den Uhrzeigersinn -> Dreieck; innere Kanten haben beide Richtungen
            var kanten = new Dictionary<(int, int), int>();
            for (var t = 0; t < d.Count; t++)
            {
                for (var j = 0; j < 3; j++)
                {
                    kanten[(d[t][j], d[t][(j + 1) % 3])] = t;
                }
            }
            for (var runde = 0; runde < 50; runde++)
            {
                var getauscht = 0;
                for (var t = 0; t < d.Count; t++)
                {
                    for (var j = 0; j < 3; j++)
                    {
                        int a = d[t][j], b = d[t][(j + 1) % 3], c = d[t][(j + 2) % 3];
                        if (!kanten.TryGetValue((b, a), out var u) || u == t)
                        {
                            continue;
                        }
                        var x = d[u][0] != a && d[u][0] != b ? d[u][0] : d[u][1] != a && d[u][1] != b ? d[u][1] : d[u][2];
                        // nur in einem echt konvexen Viereck a-x-b-c tauschen, und nur wenn x im Umkreis von a,b,c liegt
                        if (!ImUmkreis(p[a], p[b], p[c], p[x]) || Flaeche(p[c], p[a], p[x]) <= 1e-9f || Flaeche(p[x], p[b], p[c]) <= 1e-9f)
                        {
                            continue;
                        }
                        foreach (var (q, r) in new[] { (a, b), (b, c), (c, a) })
                        {
                            kanten.Remove((q, r));
                        }
                        foreach (var (q, r) in new[] { (b, a), (a, x), (x, b) })
                        {
                            kanten.Remove((q, r));
                        }
                        d[t] = [c, a, x];
                        d[u] = [x, b, c];
                        kanten[(c, a)] = t; kanten[(a, x)] = t; kanten[(x, c)] = t;
                        kanten[(x, b)] = u; kanten[(b, c)] = u; kanten[(c, x)] = u;
                        getauscht++;
                        break;
                    }
                }
                if (getauscht == 0)
                {
                    break;
                }
            }
            return [.. d.Select(t => (p[t[0]], p[t[1]], p[t[2]]))];
        }

        private static bool ImUmkreis(Vector2 a, Vector2 b, Vector2 c, Vector2 x)
        {
            double ax = a.X - x.X, ay = a.Y - x.Y, bx = b.X - x.X, by = b.Y - x.Y, cx = c.X - x.X, cy = c.Y - x.Y;
            var det = (((ax * ax) + (ay * ay)) * ((bx * cy) - (cx * by))) - (((bx * bx) + (by * by)) * ((ax * cy) - (cx * ay)))
                + (((cx * cx) + (cy * cy)) * ((ax * by) - (bx * ay)));
            return det > 1e-12;
        }
    }
}
