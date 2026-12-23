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
// 6. GP-72/GP-76: Stuecke auf Gehweghoehe je Kachel vereint, Bordsteinkante nur am echten Rand, Fuge unter Naehten; kleine
//    Sockel ohne Pflaster ganz auf dem Gehweg (Laternenfuss) auf Gehweghoehe statt auf den Boden.
// 7. A 1.57.1 (Sammelliste 561, Weisung P12-746): Herkunft statt Hoehe. Dreiecke eines Modells (CC0-Stuecke und eigene
//    Formen, z. B. Fest-Geschenke, Schneeballhaufen, Fuesse von Fest-Laterne und Schneemann) sind nie Schicht oder Schicht-Kante,
//    auch wenn sie im Hoehenband liegen; sie bleiben ganz und kommen als Ding mit der Schicht darunter herunter. Vorher
//    entfielen ihre niedrigen Seiten, ihre niedrigen Oberseiten kamen flach auf den Boden (Geschenk schwebt, GP-86).
// Netze der Engine bleiben unveraendert (das Spiel der App zeichnet weiter wie heute); StadtRechnen ersetzt im Godot-Teil Boden
// und Stadtteile durch die Ergebnisse.
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using LibTessDotNet.Double;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.GodotEngine;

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

    /// <summary>Farbe des Gleisbetts (StadtSzene.Farben.Gleisbett "#8E8AA3", in der Engine nicht oeffentlich).</summary>
    private static readonly Vector3 GleisbettFarbe = Netz.Farbe("#8E8AA3");

    /// <summary>Schichten, die auf ihrer Hoehe bleiben (Park, Ufer, Wasser/Gleisbett); alles andere Flache im Band kommt auf
    /// den Boden (Weg, Tuerweg mit Rampe, Gehweg + Bordstein, Strasse, Flaeche, Markierungen, Uebergang).</summary>
    /// GP-33 (Fund 08.12., Bahnuebergang-Foto): die Schwellen (Oberkante 0,05 auf dem Gleisbett) bleiben auch, sonst kamen
    /// sie unter das Gleisbett und schnitten Loecher hinein.
    private static bool Bleibt(float y) =>
        Math.Abs(y - StadtSzene.Hoehe.Park) < 0.0003f || Math.Abs(y - StadtSzene.Hoehe.Ufer) < 0.0003f || Math.Abs(y - StadtSzene.Hoehe.Wasser) < 0.0003f
        || Math.Abs(y - StadtSzene.Hoehe.Schwelle) < 0.0003f;

    /// <summary>GP-33 Tuerweg b (im Entwurf GP-31 F2 nur mit GP_WEG_HOCH=1): Pflaster-Wege (Marke 10 wie der Gehweg) liegen
    /// auf Gehweghoehe statt auf dem Boden, also eben mit dem Gehweg; Kante zum Boden wie ein Bordstein.
    /// GP-56 Fund 2 (Nico, Kaufhaus): ein Stueck eines ansteigenden Tuerwegs (<paramref name="schraeg"/>) ist nie eine Schicht,
    /// die auf ihrer Hoehe bleibt. Vorher fiel jedes Stueck, dessen hoechste Ecke zufaellig auf Hoehe Ufer (0,022) oder Wasser
    /// (0,034) lag, auf den Boden: eine schraege Rinne quer durch jeden Tuerweg, mit Bordsteinkanten rundherum.</summary>
    private static bool WegHoch(float y, Vector3 farbe, bool schraeg = false) =>
        ((schraeg && !WegAltFuerProbe) || !Bleibt(y)) && y >= AbsenkenVon - 0.03f && farbe.Y > 15.5f && ((int)MathF.Floor(farbe.Y / 16f)) - 1 == 10;

    /// <summary>P12-1042 Gegenprobe der Pruefzeile "Hang": der Boden bleibt unter dem Gelaende wie bis S 0.83.0 (Zeile zeigt dann
    /// Bodendreiecke unter inneren Zellen).</summary>
    public static bool HangAltFuerProbe { get; set; } = Environment.GetEnvironmentVariable("GP_HANG_ALT") == "1";

    /// <summary>A 1.58.3 Gegenprobe der Pruefzeile "Parks" (Sammelliste 580): Park bleibt auf seiner Hoehe wie bis A 1.58.2.</summary>
    public static bool ParkAltFuerProbe { get; set; }

    /// <summary>A 1.58.3: Marke der Wiese (Boden, Park; im Winter Schnee auf der Wiese) in der Farbe.</summary>
    private static readonly int WieseMarke = Texturen.Schicht("acg_Grass004");

    /// <summary>A 1.58.3: Wiese (Park auf Bodenhoehe ist keine Strasse, auch ohne Pflaster).</summary>
    internal static bool Wiese(Vector3 farbe) => farbe.Y > 15.5f && ((int)MathF.Floor(farbe.Y / 16f)) - 1 == WieseMarke;

    /// <summary>Pflaster (Marke 10 in der Farbe: Gehweg, Fusswege, Tuerwege).</summary>
    internal static bool Pflaster(Vector3 farbe) => farbe.Y > 15.5f && ((int)MathF.Floor(farbe.Y / 16f)) - 1 == 10;

    /// <summary>GP-56 Gegenprobe der Pruefung "Tuerwege": Stuecke ansteigender Tuerwege wie bis A 1.55.2 (fallen auf Hoehe
    /// Ufer/Wasser auf den Boden). Nur fuer die Gegenprobe (Zeile "Tuerwege" muss dann Fehler zeigen).</summary>
    public static bool WegAltFuerProbe;

    /// <summary>Ein Dreieck steigt an (Ecken nicht auf einer Hoehe): Stueck eines Tuerwegs, nie eine bleibende Schicht.</summary>
    private static bool Schraeg(float[] e, int a, int b, int c)
    {
        float ya = e[(a * Z) + 1], yb = e[(b * Z) + 1], yc = e[(c * Z) + 1];
        return Math.Max(ya, Math.Max(yb, yc)) - Math.Min(ya, Math.Min(yb, yc)) > 1e-5f;
    }

    /// <summary>Neue Hoehe einer flachen Schicht. A 1.58.3 (Sammelliste 580, Nico: Parks exakt auf Hoehe des normalen Bodens):
    /// der Park (Hoehe Park mit Marke der Wiese) kommt genau auf den Boden (der Boden darunter ist schon weggeschnitten); andere
    /// Flaechen auf derselben Hoehe (z. B. graue Stuecke an den Tueren) sowie Ufer und Wasser bleiben.</summary>
    private static float Ziel(float y, Vector3 farbe) => !ParkAltFuerProbe && Math.Abs(y - StadtSzene.Hoehe.Park) < 0.0003f && Wiese(farbe) ? BodenY : Bleibt(y) ? y : Math.Abs(y - GehwegY) < 0.0005f ? BodenY + Bordstein : BodenY;

    internal readonly record struct Dreieck(int A, int B, int C, float Y, Vector2 P0, Vector2 P1, Vector2 P2, Vector2 Min, Vector2 Max)
    {
        /// <summary>Streuwert nur aus den Nummern der Ecken (S 0.84.0, GU-45j): die Mengen der Schere fragen ihn sehr oft; gleich sind
        /// zwei Dreiecke weiter nur mit allen Werten, die Reihenfolge der Mengen haengt nicht vom Streuwert ab.</summary>
        public override int GetHashCode() => (((A * 397) ^ B) * 397) ^ C;
    }

    /// <summary>Neue Ecken und Indizes des Netzes Nummer <paramref name="Nr"/> (Name und Art bleiben).</summary>
    public sealed record Ergebnis(int Nr, float[] Ecken, uint[] Indizes);

    /// <summary>Zaehlung fuer Protokoll und Pruefung: Dinge (zusammenhaengende Teile ausser den Schichten) und Fuesse der
    /// abgesenkten Dinge (Mitte des Fusses) je Fassung mit/ohne Kleingruen.</summary>
    public sealed class Zaehlung
    {
        public int Dinge, Abgesenkt;

        /// <summary>P12-1015 (Boden je Stadtteil): Stuecke des Bodens, Ecken auf den Naehten, davon offen (eine Kante des Nachbarstuecks
        /// laeuft ueber die Ecke hinweg ohne eigene Ecke dort: T-Stoss, dort kann ein Bildpunkt durchscheinen; soll 0) und die Flaeche
        /// der obersten Bodenplatte nach dem Schneiden (Summe der Stuecke; soll gleich der Platte geschnitten als ein Stueck).</summary>
        public int BodenStuecke, NahtEcken, NahtOffen;

        public double BodenStueckFlaeche = double.NaN, BodenGanzFlaeche = double.NaN;

        /// <summary>A 1.57.1: Dreiecke von Modellen im Hoehenband der Schichten (gefunden in den Stadtteilen) und davon die, die
        /// als Schicht oder Schicht-Kante behandelt wurden (geschnitten, flach gelegt oder weggelassen; soll 0).</summary>
        public long ModellBand, ModellGeschnitten;

        /// <summary>A 1.67.1 (Sammelliste 617): die Farben, mit denen Gehwege gezeichnet werden (Pruefzeile: keine Farbe der Fest-Deko).</summary>
        public readonly HashSet<Vector3> GehwegFarben = [];

        /// <summary>P12-1042 (Nico: Boden unter dem Hang wegschneiden): Zellen des Gelaendes im Boden-Netz, davon innen (alle acht
        /// Nachbarn auch Gelaende; nur unter ihnen faellt der Boden weg) und Bodendreiecke, die nach dem Schneiden noch unter einer
        /// inneren Zelle liegen (soll 0; Gegenprobe <see cref="HangAltFuerProbe"/>), dazu unter irgendeiner Zelle des Gelaendes
        /// (nur Auskunft: der Rand des Gelaendes behaelt den Boden).</summary>
        public int HangZellen = -1, HangInnen, HangBodenInnen, HangBodenGanz;

        /// <summary>A 1.57.1: je Modell (Name) die geschnittenen Dreiecke (nur fuer die Pruefzeile und die Meldung).</summary>
        public readonly Dictionary<string, long> GeschnittenJeModell = new(StringComparer.Ordinal);

        /// <summary>Je Fassung alle Dinge: Mitte des Fusses und Unterkante nach dem Absenken.</summary>
        public readonly Dictionary<int, List<(Vector2 Fuss, float Unten)>> Fuesse = new() { [12] = [], [13] = [] };

        /// <summary>A 1.58.2 (Sammelliste 567): je Stadtteil (Nummer seines Netzes ohne Kleingruen) das Stueck Boden, das die
        /// Schere unter seinen Schichten weggenommen hat (<see cref="BodenFlicken"/>).</summary>
        public readonly List<Ergebnis> Flicken = [];

        /// <summary>A 1.58.2: Flaeche des weggenommenen Bodens (oberste flache Bodenplatte) und Flaeche aller Flicken.</summary>
        public double LochFlaeche, FlickenFlaeche;

        /// <summary>GU-15 Schritt 2 (Nachladen): im Teilbau (<see cref="Teilbau"/>) je Stadtteil sein Stueck jeder ebenen
        /// Bodenplatte (in der Reihenfolge der Platten wie im ganzen Boden; ohne Boden-Netz leer). Der ganze Boden enthaelt genau
        /// diese Stuecke (<see cref="BodenSchneiden"/>).</summary>
        public readonly List<(Stadtteile.Kachel Kachel, List<(float[] Ecken, uint[] Indizes)> JePlatte)> BodenTeile = [];
    }

    /// <summary>
    /// GU-15 Schritt 2 (Nachladen, Weisung GU-23): Schere fuer einzelne Stadtteile. <see cref="Bauen"/> bekommt dann nur die Netze
    /// einiger Stadtteile (jeder geschnittene mit seinen 8 Nachbarn, in der Reihenfolge des ganzen Satzes, dazu das Boden-Netz) und
    /// schneidet nur die Netze in <paramref name="Nur"/>; Decken, Sockel und Rampe kommen aus allen uebergebenen Netzen (sie wirken
    /// nur in der Naehe). <paramref name="GleisDa"/> = gibt es in der ganzen Stadt einen Gleisbereich (davon haengen Hoehen der
    /// Mittellinie und des Belags ab, auch fern vom Gleis). Ergebnis je Netz bitgleich mit dem Bau der ganzen Stadt
    /// (Probe <c>--stadtteile-pruefen</c>). Das Boden-Netz selbst wird nicht ersetzt, nur seine Stuecke je Stadtteil
    /// (<see cref="Zaehlung.BodenTeile"/>) gerechnet; Flicken nur fuer die Stadtteile in <paramref name="Nur"/>.
    /// </summary>
    /// <remarks>GU-15 Schritt 3: <paramref name="PruefwerteSpaeter"/> = die Pruefwerte der ganzen Bodenplatte (Loch und Platte als
    /// ein Stueck, Pruefzeile "Bodenflicken"; ueber 10 s bei der Testkarte) nicht hier, sondern spaeter mit <see cref="BodenPruefwerte"/>.</remarks>
    public sealed record Teilbau(IReadOnlySet<int> Nur, bool GleisDa, bool PruefwerteSpaeter = false);

    /// <summary>GU-15 Schritt 3: die Pruefwerte der ganzen Bodenplatte (<see cref="Zaehlung.LochFlaeche"/>, <see cref="Zaehlung.BodenGanzFlaeche"/>)
    /// nachtraeglich, wie <see cref="Bauen"/> sie ohne <see cref="Teilbau.PruefwerteSpaeter"/> rechnet (gleiche Decken, gleiche Rechnung).</summary>
    public static void BodenPruefwerte(IReadOnlyList<(string Name, int Art, float[] Ecken, int[] Indizes)> netze, Modelle? modelle, Zaehlung zaehlung)
    {
        var herkunft = HerkunftAltFuerProbe ? null : modelle;
        var deckenJeNetz = new Dictionary<int, List<Dreieck>>();
        for (var n = 0; n < netze.Count; n++)
        {
            var (_, art, e, ixInt) = netze[n];
            if (art != 13)
            {
                continue;
            }
            var ix = MemoryMarshal.Cast<int, uint>(ixInt.AsSpan()).ToArray();
            // wie Bauen (Beitrag des Netzes)
            var b = BeitragRechnen(art, e, ix, herkunft);
            if (b.Decken.Count > 0)
            {
                deckenJeNetz[n] = [.. b.Decken];
            }
        }
        for (var n = 0; n < netze.Count; n++)
        {
            if (netze[n].Art == 10)
            {
                BodenFlicken(netze[n].Ecken, MemoryMarshal.Cast<int, uint>(netze[n].Indizes.AsSpan()).ToArray(), deckenJeNetz, zaehlung, flicken: false);
            }
        }
    }

    /// <summary>GU-15 Schritt 2: Gibt es im Satz einen Gleisbereich (wie <see cref="Bauen"/> ihn findet)? Fuer <see cref="Teilbau.GleisDa"/>.</summary>
    public static bool GleisDa(IReadOnlyList<(string Name, int Art, float[] Ecken, int[] Indizes)> netze, Modelle? modelle = null)
    {
        var herkunft = HerkunftAltFuerProbe ? null : modelle;
        foreach (var (_, art, e, ixInt) in netze)
        {
            if (art is not (12 or 13))
            {
                continue;
            }
            var ix = MemoryMarshal.Cast<int, uint>(ixInt.AsSpan()).ToArray();
            foreach (var d in Flache(e, ix, DeckeVon, DeckeBis))
            {
                if (herkunft?.Enthaelt(e, d.A, d.B, d.C) == true)
                {
                    continue;
                }
                if ((Math.Abs(d.Y - StadtSzene.Hoehe.Gleisbett) < 0.0003f && Vector3.Distance(Farbe(e, d.A), GleisbettFarbe) < 0.01f)
                    || Math.Abs(d.Y - StadtSzene.Hoehe.Uebergang) < 0.0003f)
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>A 1.58.2 Gegenprobe der Pruefzeile "Bodenflicken": keine Flicken (wie bis A 1.58.1; nicht geladene Stadtteile
    /// zeigen dann das Loch im Boden, Sammelliste 567).</summary>
    public static bool FlickenAltFuerProbe { get; set; }

    /// <summary>P12-1015 Gegenprobe: der Boden wie bis S 0.83.0 als ein Stueck geschnitten (nicht je Stadtteil).</summary>
    public static bool BodenGanzFuerProbe { get; set; }

    /// <summary>P12-1026 Gegenprobe: ohne Vorrat der Schnitte (jeder Schnitt eines neu geschnittenen Stadtteils wird gerechnet).</summary>
    public static bool SchnitteAusFuerProbe { get; set; }


    /// <summary>Hoehe einer flachen Schicht nach der Schere (Gehweg und Pflaster-Wege eine Bordsteinhoehe ueber dem Boden).</summary>
    private static float NeuY(float y, Vector3 farbe, bool schraeg) =>
        Math.Abs(y - GehwegY) < 0.0005f || WegHoch(y, farbe, schraeg) ? BodenY + Bordstein : Ziel(y, farbe);

    public static (List<Ergebnis> Netze, Schichten Schichten, Zaehlung Zaehlung) Bauen(IReadOnlyList<(string Name, int Art, float[] Ecken, int[] Indizes)> netze,
        bool stellen, Action<string>? zeile, Modelle? modelle = null, Vorrat? vorrat = null, Teilbau? teil = null)
    {
        // A 1.57.1: ohne Modell-Liste (Gegenprobe HerkunftAltFuerProbe) wie bis A 1.57.0 nur nach Hoehe
        var herkunft = HerkunftAltFuerProbe ? null : modelle;
        // S 0.83.0 (P12-1012 Teilbau): mit Vorrat nur, was sich geaendert hat (siehe Vorrat); Gegenproben-Schalter schalten ihn ab
        // GU-15: Teilbau des Nachladens (Spiel) und Vorrat des Werkzeugs schliessen sich aus
        if (vorrat is not null && teil is not null)
        {
            throw new ArgumentException("Schere: Vorrat und Teilbau zugleich");
        }
        if (vorrat is not null && (HangAltFuerProbe || HerkunftAltFuerProbe || SockelAltFuerProbe || FlickenAltFuerProbe || ParkAltFuerProbe || WegAltFuerProbe || DingeDatei is not null))
        {
            vorrat = null;
        }
        // Decken aller Stadtteile je Fassung (12 mit Kleingruen, 13 ohne), auch ueber Kachelgrenzen. Jeder Stadtteil wird nur
        // mit den Decken seiner Fassung geschnitten, der Boden (beiden gemeinsam) nur mit denen ohne Kleingruen: sonst fehlte
        // ohne Kleingruen der Boden unter den Kleingruen-Flaechen (Fund 08.12., 18 Loecher)
        var decken = new Dictionary<int, List<Dreieck>> { [12] = [], [13] = [] };
        var schichten = new Dictionary<int, List<(Dreieck D, float NeuY)>> { [12] = [], [13] = [] };
        var sockelAnwaerter = new Dictionary<int, List<(Dreieck D, Vector3 Farbe)>> { [12] = [], [13] = [] };
        var gleisbett = new List<(Vector2, Vector2, Vector2)>();
        // A 1.58.2 (Sammelliste 567): Decken je Stadtteil (Netz ohne Kleingruen) fuer die Bodenflicken
        var deckenJeNetz = new Dictionary<int, List<Dreieck>>();
        var indizes = new uint[netze.Count][];
        // P12-1012: je Netz, ob es genau wie im letzten Bau ist (gleicher Name, gleiche Art, gleiche Bytes), und sein Beitrag zu den Decken
        var gleich = new bool[netze.Count];
        var beitraege = new Beitrag?[netze.Count];
        var reihenfolgeGleich = vorrat is not null && vorrat.Namen.Length == netze.Count
            && Enumerable.Range(0, netze.Count).All(n => vorrat.Namen[n] == netze[n].Name && vorrat.Arten[n] == netze[n].Art);
        for (var n = 0; n < netze.Count; n++)
        {
            var (name, art, e, ixInt) = netze[n];
            if (art is not (10 or 12 or 13))
            {
                continue;
            }
            var ix = indizes[n] = MemoryMarshal.Cast<int, uint>(ixInt.AsSpan()).ToArray();
            if (reihenfolgeGleich && vorrat!.Netze.TryGetValue(name, out var alt) && alt.Ecken.AsSpan().SequenceEqual(e) && alt.Indizes.AsSpan().SequenceEqual(ixInt))
            {
                gleich[n] = true;
                beitraege[n] = alt.Beitrag;
            }
            if (art is 12 or 13)
            {
                var b = beitraege[n] ??= BeitragRechnen(art, e, ix, herkunft);
                decken[art].AddRange(b.Decken);
                if (art == 13 && b.Decken.Count > 0)
                {
                    deckenJeNetz[n] = [.. b.Decken];
                }
                sockelAnwaerter[art].AddRange(b.Anwaerter);
                schichten[art].AddRange(b.Schichten);
                gleisbett.AddRange(b.Gleis);
            }
        }
        // P12-1012: geaenderter Bereich = Rahmen aller Decken, die anders sind als im letzten Bau (alt und neu); leer = die Decken,
        // Schichten und Sockel sind dieselben wie zuletzt (dann gelten Gitter, Schichten und Sockel des letzten Baus)
        var bereich = (Min: new Vector2(float.MaxValue), Max: new Vector2(float.MinValue));
        var deckenGleich = reihenfolgeGleich;
        if (reihenfolgeGleich)
        {
            for (var n = 0; n < netze.Count; n++)
            {
                if (netze[n].Art is not (12 or 13) || gleich[n])
                {
                    continue;
                }
                var alt = vorrat!.Netze.GetValueOrDefault(netze[n].Name)?.Beitrag;
                if (alt is not null && alt.GleichWie(beitraege[n]!))
                {
                    continue;
                }
                deckenGleich = false;
                // nur Decken, deren Lage, Hoehe, Farbe oder neue Hoehe sich aenderte (neue Ecken eines Baums verschieben nur die Nummern)
                foreach (var d in Beitrag.Unterschied(alt ?? Beitrag.Leer, beitraege[n]!))
                {
                    bereich = (Vector2.Min(bereich.Min, d.Min), Vector2.Max(bereich.Max, d.Max));
                }
                if (alt is null || !alt.Gleis.SequenceEqual(beitraege[n]!.Gleis))
                {
                    // die Rampe haengt am ganzen Gleisbereich: alles neu
                    reihenfolgeGleich = false;
                }
            }
        }
        var ganzNeu = !reihenfolgeGleich;
        // Decken eines Netzes wie im letzten Bau (fuer die Bodenflicken). S 0.83.0 (P12-1049): der Flicken liest von den Decken nur
        // Lage und Hoehe in ihrer Reihenfolge (Ausgabe.Schnitt), nicht die Nummern der Ecken; ein Stadtteil, in dem nur Dinge dazukamen
        // oder wegfielen (Baeume aus dem Instanz-Satz), behaelt so seinen Flicken
        bool NetzDeckenGleich(int n) => gleich[n] || (vorrat!.Netze.GetValueOrDefault(netze[n].Name)?.Beitrag is { } a
            && a.DeckenLageGleich(beitraege[n]!));
        // Rand um den Bereich: zwei Zellen der Gitter (Abfragen nehmen ganze Zellen, Sockel-Inseln und Kanten reichen ueber den Rahmen)
        const float VorratRand = 4f;
        bool Betroffen(int n)
        {
            if (ganzNeu || !gleich[n])
            {
                return true;
            }
            if (deckenGleich)
            {
                return false;
            }
            if (bereich.Min.X > bereich.Max.X)
            {
                // nur Nummern der Ecken anders: Gitter und Schichten neu, geschnitten nur die geaenderten Netze
                return false;
            }
            if (netze[n].Art == 10)
            {
                return true;
            }
            var (min, max) = vorrat!.Netze[netze[n].Name].Rahmen;
            return max.X >= bereich.Min.X - VorratRand && min.X <= bereich.Max.X + VorratRand && max.Y >= bereich.Min.Y - VorratRand && min.Y <= bereich.Max.Y + VorratRand;
        }
        // P12-1049: Flaechen-Teil eines neu zu schneidenden Stadtteils aus dem Vorrat nur, wenn seine Decken nach Lage gleich sind und
        // keine geaenderte Decke in der Naehe liegt (Rahmen alt und neu, wie Betroffen fuer einen gleichen Stadtteil)
        bool UmfeldGleich(int n)
        {
            if (vorrat is null || ganzNeu || SchnitteAusFuerProbe || netze[n].Art is not (12 or 13) || !vorrat.Netze.TryGetValue(netze[n].Name, out var alt)
                || !alt.Beitrag.DeckenLageGleich(beitraege[n]!))
            {
                return false;
            }
            if (deckenGleich || bereich.Min.X > bereich.Max.X)
            {
                return true;
            }
            bool Nah((Vector2 Min, Vector2 Max) r) => r.Max.X >= bereich.Min.X - VorratRand && r.Min.X <= bereich.Max.X + VorratRand
                && r.Max.Y >= bereich.Min.Y - VorratRand && r.Min.Y <= bereich.Max.Y + VorratRand;
            return !Nah(alt.Rahmen) && !Nah(Rahmen(netze[n].Ecken));
        }
        // P12-1012: gleiche Decken wie im letzten Bau = gleiche Gitter, Sockel, Rampe und Schichten (aus dem Vorrat)
        Dictionary<int, Gitter> gitter;
        Dictionary<int, Schichten> stellHoehen;
        if (vorrat is not null && !ganzNeu && deckenGleich && vorrat.Gemeinsam is { } schon)
        {
            (gitter, stellHoehen) = schon;
        }
        else
        {
            (gitter, stellHoehen) = Gemeinsames(decken, schichten, sockelAnwaerter, gleisbett, teil?.GleisDa, teil is null ? -1 : 1);
        }
        // je Netz unabhaengig (Decken und Schichten nur gelesen, jede Tesselierung mit eigenem Speicher): parallel
        // GU-15 Schritt 2: im Teilbau nur die Stadtteile in teil.Nur (das Boden-Netz nur fuer seine Stuecke, unten)
        var arbeit = Enumerable.Range(0, netze.Count).Where(n => netze[n].Art is 10 or 12 or 13 && (teil is null || teil.Nur.Contains(n))).ToArray();
        var ergebnisse = new Ergebnis[arbeit.Length];
        var teilZaehlung = new Zaehlung[arbeit.Length];
        var neuGeschnitten = new bool[arbeit.Length];
        // P12-1015: die Stadtteile (Raster des Nachladens, 16 x 16) aus den Namen ihrer Netze, in deren Reihenfolge
        var kacheln = BodenGanzFuerProbe ? [] : StadtteileAus(netze);
        var teilZaehlungBoden = new Zaehlung();
        if (teil is not null && !arbeit.Any(n => netze[n].Art == 10))
        {
            // GU-15 Schritt 2: je Stadtteil in teil.Nur sein Stueck jeder Bodenplatte (haengt nur von Decken an seinem Rechteck ab)
            var nurKacheln = StadtteileAus([.. teil.Nur.Order().Select(n => netze[n])]);
            for (var n = 0; n < netze.Count; n++)
            {
                if (netze[n].Art == 10)
                {
                    BodenTeileSchneiden(netze[n].Ecken, indizes[n], gitter[13], kacheln, nurKacheln, teilZaehlungBoden);
                }
            }
        }
        var bodenVorrat = vorrat is null ? null : new BodenVorrat(vorrat.Boden, vorrat.Pruefen);
        // P12-1026: Vorrat der Schnitte je Stadtteil (Name des Netzes); nur die neu geschnittenen Stadtteile bekommen einen neuen
        var schnittVorraete = new SchnittVorrat?[arbeit.Length];
        var flaechenVorraete = new FlaechenVorrat?[arbeit.Length];
        var zuSchneiden = new List<int>();
        for (var k = 0; k < arbeit.Length; k++)
        {
            if (vorrat is not null && !Betroffen(arbeit[k]))
            {
                var alt = vorrat.Netze[netze[arbeit[k]].Name];
                ergebnisse[k] = alt.Ergebnis;
                teilZaehlung[k] = alt.Zaehlung;
            }
            else
            {
                zuSchneiden.Add(k);
                neuGeschnitten[k] = true;
            }
        }
        // S 0.84.0 (GU-45j): die Bodenflicken brauchen nur Boden und Decken, nicht die geschnittenen Netze: sie laufen neben dem Schneiden
        var zaehlung = new Zaehlung();
        // (im Teilbau des Nachladens nacheinander wie bisher: im Spiel sollen dafuer nicht mehr Kerne arbeiten)
        void FlickenRechnen()
        {
            for (var n = 0; n < netze.Count && !FlickenAltFuerProbe; n++)
            {
                if (netze[n].Art == 10)
                {
                    // GU-15 Schritt 2: im Teilbau nur die Flicken der Stadtteile in teil.Nur, ohne die Pruefwerte der ganzen Platte
                    // (Grundlage des Nachladens: Teilbau mit dem Boden-Netz in teil.Nur = Boden und alle Flicken wie im ganzen Bau)
                    var alleFlicken = teil is null || teil.Nur.Contains(n);
                    BodenFlicken(netze[n].Ecken, indizes[n], alleFlicken ? deckenJeNetz : deckenJeNetz.Where(x => teil!.Nur.Contains(x.Key)).ToDictionary(), zaehlung,
                        vorrat, gleich[n] && reihenfolgeGleich ? NetzDeckenGleich : null, ganz: alleFlicken && teil?.PruefwerteSpaeter != true, faeden: teil is null ? -1 : 1);
                }
            }
        }
        var flickenLauf = teil is null ? Task.Run(FlickenRechnen) : null;
        Parallel.For(0, zuSchneiden.Count, new ParallelOptions { MaxDegreeOfParallelism = Environment.GetEnvironmentVariable("GP_SCHERE_EINZELN") == "1" ? 1 : -1 }, j =>
        {
            var k = zuSchneiden[j];
            var n = arbeit[k];
            var (_, art, e, _) = netze[n];
            var ix = indizes[n];
            var z = teilZaehlung[k] = new Zaehlung();
            var r = art == 10 ? BodenSchneiden(e, ix, gitter[13], kacheln, z, bodenVorrat)
                : StadtteilSchneiden(e, ix, gitter[art], stellen ? stellHoehen[art] : null, z, z.Fuesse[art], herkunft, modelle,
                    schnittVorraete[k] = vorrat is null || SchnitteAusFuerProbe ? null
                        : new SchnittVorrat(vorrat.Schnitte.GetValueOrDefault(netze[n].Name) ?? new(StringComparer.Ordinal)),
                    flaechenVorraete[k] = vorrat is null ? null : new FlaechenVorrat(FlaechenVorrat.FalschFuerProbe
                        // Gegenprobe: Flaechen-Teil eines anderen Stadtteils, ohne Blick auf die Umgebung (Bytes muessen ungleich werden)
                        ? vorrat.Flaechen.Where(x => x.Key != netze[n].Name).Select(x => x.Value).FirstOrDefault()
                        : UmfeldGleich(n) ? vorrat.Flaechen.GetValueOrDefault(netze[n].Name) : null));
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
        zaehlung.BodenTeile.AddRange(teilZaehlungBoden.BodenTeile);
        foreach (var z in teilZaehlung)
        {
            zaehlung.BodenTeile.AddRange(z.BodenTeile);
            zaehlung.Dinge += z.Dinge;
            zaehlung.Abgesenkt += z.Abgesenkt;
            zaehlung.ModellBand += z.ModellBand;
            zaehlung.ModellGeschnitten += z.ModellGeschnitten;
            zaehlung.GehwegFarben.UnionWith(z.GehwegFarben);
            foreach (var (name, zahl) in z.GeschnittenJeModell)
            {
                zaehlung.GeschnittenJeModell[name] = zaehlung.GeschnittenJeModell.GetValueOrDefault(name) + zahl;
            }
            zaehlung.Fuesse[12].AddRange(z.Fuesse[12]);
            zaehlung.Fuesse[13].AddRange(z.Fuesse[13]);
            zaehlung.BodenStuecke += z.BodenStuecke;
            zaehlung.NahtEcken += z.NahtEcken;
            zaehlung.NahtOffen += z.NahtOffen;
            if (z.HangZellen >= 0)
            {
                (zaehlung.HangZellen, zaehlung.HangInnen, zaehlung.HangBodenInnen, zaehlung.HangBodenGanz) = (z.HangZellen, z.HangInnen, z.HangBodenInnen, z.HangBodenGanz);
            }
            if (!double.IsNaN(z.BodenStueckFlaeche))
            {
                zaehlung.BodenStueckFlaeche = z.BodenStueckFlaeche;
            }
        }
        if (flickenLauf is null)
        {
            FlickenRechnen();
        }
        else
        {
            flickenLauf.GetAwaiter().GetResult();
        }
        var aus = ergebnisse.ToList();
        long vorher = arbeit.Sum(n => (long)indizes[n].Length / 3), nachher = aus.Sum(r => (long)r.Indizes.Length / 3);
        zeile?.Invoke($"Schere: {aus.Count} Netze, Dreiecke vorher {vorher}, nachher {nachher}, Decken mit Kleingruen {decken[12].Count}, ohne {decken[13].Count}, Dinge {zaehlung.Dinge}, davon abgesenkt {zaehlung.Abgesenkt}, Modell-Dreiecke im Band {zaehlung.ModellBand}, davon geschnitten {zaehlung.ModellGeschnitten}");
        if (vorrat is not null)
        {
            var neu = new Dictionary<string, NetzStand>(StringComparer.Ordinal);
            for (var k = 0; k < arbeit.Length; k++)
            {
                var n = arbeit[k];
                var (name, art, e, ixInt) = netze[n];
                var rahmen = gleich[n] && vorrat.Netze.TryGetValue(name, out var alt) ? alt.Rahmen : Rahmen(e);
                neu[name] = new NetzStand(e, ixInt, beitraege[n] ?? Beitrag.Leer, ergebnisse[k], teilZaehlung[k], rahmen);
            }
            vorrat.Netze = neu;
            vorrat.Namen = [.. netze.Select(x => x.Name)];
            vorrat.Arten = [.. netze.Select(x => x.Art)];
            vorrat.Gemeinsam = (gitter, stellHoehen);
            vorrat.Neu = zuSchneiden.Count;
            if (bodenVorrat is not null && arbeit.Any(n => netze[n].Art == 10 && neuGeschnitten[Array.IndexOf(arbeit, n)]))
            {
                vorrat.Boden = new Dictionary<string, (float[] Ein, (float[], uint[]) Stueck)>(bodenVorrat.Neu, StringComparer.Ordinal);
                (vorrat.BodenNeu, vorrat.BodenUebernommen) = (bodenVorrat.Geschnitten, bodenVorrat.Uebernommen);
            }
            else
            {
                (vorrat.BodenNeu, vorrat.BodenUebernommen) = (0, vorrat.Boden.Count);
            }
            vorrat.Uebernommen = arbeit.Length - zuSchneiden.Count;
            // P12-1026: neu geschnittene Stadtteile behalten nur die Schnitte dieses Baus, uebernommene ihre alten; weggefallene Netze entfallen
            var schnitte = new Dictionary<string, Dictionary<string, SchnittStueck>>(StringComparer.Ordinal);
            (vorrat.SchnitteNeu, vorrat.SchnitteUebernommen) = (0, 0);
            for (var k = 0; k < arbeit.Length; k++)
            {
                var name = netze[arbeit[k]].Name;
                if (schnittVorraete[k] is { } sv)
                {
                    schnitte[name] = new Dictionary<string, SchnittStueck>(sv.Neu, StringComparer.Ordinal);
                    vorrat.SchnitteNeu += sv.Geschnitten;
                    vorrat.SchnitteUebernommen += sv.Uebernommen;
                }
                else if (!neuGeschnitten[k] && vorrat.Schnitte.TryGetValue(name, out var alteSchnitte))
                {
                    schnitte[name] = alteSchnitte;
                }
            }
            vorrat.Schnitte = schnitte;
            // P12-1049: Flaechen-Teile: neu geschnittene Stadtteile mit dem Stueck dieses Baus, uebernommene behalten ihres
            var flaechenNeu = new Dictionary<string, FlaechenStueck>(StringComparer.Ordinal);
            vorrat.FlaechenUebernommen = 0;
            for (var k = 0; k < arbeit.Length; k++)
            {
                var name = netze[arbeit[k]].Name;
                if (flaechenVorraete[k] is { } fv)
                {
                    if (fv.Neu is { } st)
                    {
                        flaechenNeu[name] = st;
                    }
                    vorrat.FlaechenUebernommen += fv.Uebernommen ? 1 : 0;
                }
                else if (!neuGeschnitten[k] && vorrat.Flaechen.TryGetValue(name, out var altSt))
                {
                    flaechenNeu[name] = altSt;
                }
            }
            vorrat.Flaechen = flaechenNeu;
        }
        return (aus, stellHoehen[13], zaehlung);
    }


    /// <summary>Gitter der Decken, Sockel (GP-76), Rampe (GP-34) und Schichten je Fassung aus allen Beitraegen.</summary>
    private static (Dictionary<int, Gitter> Gitter, Dictionary<int, Schichten> Stell) Gemeinsames(Dictionary<int, List<Dreieck>> decken,
        Dictionary<int, List<(Dreieck D, float NeuY)>> schichten, Dictionary<int, List<(Dreieck D, Vector3 Farbe)>> sockelAnwaerter, List<(Vector2, Vector2, Vector2)> gleisbett,
        bool? gleisDa = null, int faeden = 1)
    {
        var zugleich = new ParallelOptions { MaxDegreeOfParallelism = faeden };
        // S 0.84.0 (GU-45j, Aenderung unter 0,4 s): beide Fassungen (mit und ohne Kleingruen) haengen nicht voneinander ab, daher gleichzeitig
        Gitter? g12 = null, g13 = null;
        Parallel.Invoke(zugleich, () => g12 = new Gitter(decken[12]), () => g13 = new Gitter(decken[13]));
        var gitter = new Dictionary<int, Gitter> { [12] = g12!, [13] = g13! };
        // GP-76: Sockel (flache Teile ohne Pflaster, die ganz auf dem Gehweg liegen, z. B. der Fuss jeder Laterne) kommen auf
        // Gehweghoehe statt auf den Boden; vorher lag jeder Laternenfuss 12 cm tief in einem Loch im Gehweg
        var sockel = new Dictionary<int, HashSet<Dreieck>> { [12] = [], [13] = [] };
        if (!SockelAltFuerProbe)
        {
            Parallel.ForEach((int[])[12, 13], zugleich, art =>
            {
                foreach (var insel in Inseln(sockelAnwaerter[art]))
                {
                    // nur kleine Inseln (ein Fuss, keine Strasse), die ganz auf dem Gehweg liegen
                    if (insel.Sum(d => MathF.Abs(Flaeche(d.P0, d.P1, d.P2)) / 2f) > SockelBis)
                    {
                        continue;
                    }
                    // direkt darunter (hoechste Schicht unter dem Sockel) an jeder Ecke und in der Mitte der Gehweg, keine Strasse
                    // (Markierungen liegen auch ueber Gehweg-Decken, aber auf der Strasse)
                    var ganz = insel.All(d =>
                    {
                        var unter = gitter[art].Ueber(d, g => g.Y < d.Y - 0.0005f && g.Y > StadtSzene.Hoehe.Boden + 0.0005f);
                        var mitte = (d.P0 + d.P1 + d.P2) / 3f;
                        return ((Vector2[])[d.P0, d.P1, d.P2, mitte]).All(q =>
                        {
                            var p = Vector2.Lerp(q, mitte, 0.02f);
                            var oben = unter.Where(g => ImDreieck(g, p)).Select(g => g.Y).DefaultIfEmpty(float.NaN).Max();
                            return Math.Abs(oben - GehwegY) < 0.0005f;
                        });
                    });
                    if (ganz)
                    {
                        sockel[art].UnionWith(insel);
                    }
                }
                for (var i = 0; i < schichten[art].Count; i++)
                {
                    if (sockel[art].Contains(schichten[art][i].D))
                    {
                        schichten[art][i] = (schichten[art][i].D, BodenY + Bordstein);
                    }
                }
            });
        }
        // GP-34 Frage 1a: Gleisbereich (Gleisbett) bleibt wie heute, Strasse und Gehweg steigen davor mit einer Rampe an
        var rampe = new Rampe([.. gleisbett.Distinct()], gleisDa);
        Schichten? s12 = null, s13 = null;
        Parallel.Invoke(zugleich, () => s12 = new Schichten(schichten[12], rampe, sockel[12]), () => s13 = new Schichten(schichten[13], rampe, sockel[13]));
        var stellHoehen = new Dictionary<int, Schichten> { [12] = s12!, [13] = s13! };
        return (gitter, stellHoehen);
    }

    /// <summary>
    /// S 0.83.0 (Weisung P12-1012, Teilbau des Godot-Werkzeugs): Vorrat des letzten Schnitts. Ein Netz (Boden, Stadtteil) wird nur neu
    /// geschnitten, wenn es sich geaendert hat oder eine Decke in seiner Naehe (Rahmen aller geaenderten Decken plus
    /// <c>VorratRand</c>); sonst gilt sein Ergebnis aus dem letzten Bau. Gleiche Decken = gleiche Gitter, Sockel und Schichten. Die
    /// Bodenflicken je Stadtteil ebenso. Gleiche Eingaben geben so dieselben Bytes wie ohne Vorrat (Teilbauprobe des Werkzeugs gegen einen
    /// frischen Bau). Das Spiel schneidet ohne Vorrat.
    /// </summary>
    public sealed class Vorrat
    {
        internal string[] Namen = [];
        internal int[] Arten = [];
        internal Dictionary<string, NetzStand> Netze = new(StringComparer.Ordinal);
        internal (Dictionary<int, Gitter>, Dictionary<int, Schichten>)? Gemeinsam;
        internal Dictionary<((int, Vector3), int), (Ergebnis? Flicken, double Flaeche)> Flicken = [];

        /// <summary>P12-1015: Stuecke des Bodens (siehe <see cref="BodenVorrat"/>) und ihre Zaehlung im letzten Schnitt.</summary>
        internal Dictionary<string, (float[] Ein, (float[], uint[]) Stueck)> Boden = new(StringComparer.Ordinal);

        public int BodenNeu { get; internal set; }

        public int BodenUebernommen { get; internal set; }

        /// <summary>Pruefzeilen rechnen (Flaeche des Lochs fuer "Bodenflicken"); aus im Teilbau nach einer Aenderung.</summary>
        public bool Pruefen { get; set; } = true;

        /// <summary>P12-1026: Schnitte (Schicht-Gruppe oder Dreieck minus Decken) des letzten Baus, je Eingabe (Bit fuer Bit).</summary>
        internal Dictionary<string, Dictionary<string, SchnittStueck>> Schnitte = new(StringComparer.Ordinal);

        /// <summary>P12-1049: Flaechen-Teil je Stadtteil (Name des Netzes) aus dem letzten Schnitt.</summary>
        internal Dictionary<string, FlaechenStueck> Flaechen = new(StringComparer.Ordinal);

        /// <summary>P12-1049: Stadtteile, deren Flaechen-Teil im letzten Bau aus dem Vorrat kam (nur die Dinge neu).</summary>
        public int FlaechenUebernommen { get; internal set; }

        /// <summary>P12-1026: Schnitte im letzten Bau neu gerechnet und aus dem Vorrat uebernommen.</summary>
        public int SchnitteNeu { get; internal set; }

        public int SchnitteUebernommen { get; internal set; }

        /// <summary>Zaehlung des letzten Schnitts: neu geschnittene und uebernommene Netze.</summary>
        public int Neu { get; internal set; }

        public int Uebernommen { get; internal set; }
    }

    /// <summary>P12-1026: ein Schnitt mit seiner Eingabe (Schluessel) und genau den Ecken, Schicht-Hoehen und Indizes (ab 0), die er
    /// an die Ausgabe gehaengt hat, dazu die Stuecke, die er zurueckgab.</summary>
    internal sealed record SchnittStueck(byte[] Eingabe, float[] Ecken, float[] Alt, uint[] Indizes, List<(Vector2 A, Vector2 B, Vector2 C)> Stuecke);

    /// <summary>
    /// P12-1026 (Teilbau, Schere nur fuer Neues, Bit fuer Bit gleich): Vorrat der Schnitte eines Stadtteils. Ein Schnitt (Schicht-Gruppe
    /// minus Decken, Gehweg-Flaeche, einzelnes Dreieck minus Decken) haengt nur von seiner Eingabe ab (Lage der Dreiecke und Decken in
    /// derselben Reihenfolge, Zielhoehe, Farbe, Schicht-Hoehe, Mitte, Umlauf) und schreibt nur angehaengte Ecken. Ist die Eingabe Bit fuer
    /// Bit dieselbe wie im letzten Bau, werden genau dieselben Ecken wieder angehaengt; sonst wird neu geschnitten.
    /// </summary>
    internal sealed class SchnittVorrat(Dictionary<string, SchnittStueck> alt)
    {
        public readonly System.Collections.Concurrent.ConcurrentDictionary<string, SchnittStueck> Neu = new(StringComparer.Ordinal);

        public int Uebernommen, Geschnitten;

        /// <summary>Gegenprobe P12-1026: jeder Schnitt aus dem Vorrat bekommt die Ecken des ERSTEN Eintrags (falsche Wiederverwendung).</summary>
        public static bool FalschFuerProbe { get; set; }

        public bool Suchen(byte[] eingabe, out string schluessel, out SchnittStueck? stueck)
        {
            schluessel = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(eingabe));
            if (alt.TryGetValue(schluessel, out var a) && a.Eingabe.AsSpan().SequenceEqual(eingabe))
            {
                Interlocked.Increment(ref Uebernommen);
                Neu[schluessel] = a;
                stueck = FalschFuerProbe ? alt.Values.First() : a;
                return true;
            }
            stueck = null;
            return false;
        }

        /// <summary>P12-1049: der Flaechen-Teil kam aus dem Vorrat (kein Schnitt gerechnet): die Schnitte des letzten Baus bleiben.</summary>
        public void AlleBehalten()
        {
            foreach (var (k, v) in alt)
            {
                Neu.TryAdd(k, v);
            }
        }

        public void Merken(string schluessel, SchnittStueck stueck)
        {
            Interlocked.Increment(ref Geschnitten);
            Neu[schluessel] = stueck;
        }
    }

    /// <summary>
    /// P12-1012 (Teilbau, P12-1015 Boden je Stadtteil): Vorrat der Bodenstuecke. Jedes Stueck (je Stadtteil und Platte, das Stueck
    /// ausserhalb, jedes einzeln geschnittene Dreieck) kommt aus dem letzten Bau, wenn seine Eingaben Bit fuer Bit gleich sind (Lage
    /// der Bodendreiecke und Decken in derselben Reihenfolge, Mitte, Umlauf, Rechteck); sonst wird es neu geschnitten. Gleiche
    /// Eingaben geben dasselbe Stueck, also dieselben Bytes wie ohne Vorrat.
    /// </summary>
    internal sealed class BodenVorrat(Dictionary<string, (float[] Ein, (float[], uint[]) Stueck)> alt, bool pruefen)
    {
        public readonly System.Collections.Concurrent.ConcurrentDictionary<string, (float[] Ein, (float[], uint[]) Stueck)> Neu = new(StringComparer.Ordinal);

        public bool Pruefen => pruefen;

        public int Uebernommen, Geschnitten;

        public (float[] Ecken, uint[] Indizes) Stueck(string name, float[] ein, Func<(float[], uint[])> schneiden)
        {
            if (alt.TryGetValue(name, out var a) && MemoryMarshal.AsBytes(a.Ein.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(ein.AsSpan())))
            {
                Interlocked.Increment(ref Uebernommen);
                Neu[name] = a;
                return a.Stueck;
            }
            var s = schneiden();
            Interlocked.Increment(ref Geschnitten);
            Neu[name] = (ein, s);
            return s;
        }

        public static void Lage(List<float> ein, Dreieck d) => ein.AddRange([d.Y, d.P0.X, d.P0.Y, d.P1.X, d.P1.Y, d.P2.X, d.P2.Y]);

        public static void Lagen(List<float> ein, IEnumerable<Dreieck> dreiecke)
        {
            foreach (var d in dreiecke)
            {
                Lage(ein, d);
            }
        }
    }

    /// <summary>P12-1049: angehaengte Ecken, alte Hoehen und Indizes (ab 0) eines Abschnitts der Ausgabe.</summary>
    internal sealed record FlaechenBlock(float[] Ecken, float[] Alt, uint[] Indizes);

    /// <summary>
    /// P12-1049 (Teilbau unter 400 ms): der Flaechen-Teil eines Stadtteils aus dem letzten Schnitt. <see cref="StadtteilSchneiden"/>
    /// haengt erst die einzeln geschnittenen Flaechen an (A), dann die Dinge (Stellen), dann Gruppen, Gehweg-Flaeche und
    /// Bordsteinkanten (C). A und C lesen von den Dreiecken des Stadtteils nur die Flaechen (alle Dreiecke ausser den Dingen, mit allen
    /// Werten ihrer Ecken in ihrer Reihenfolge: <c>Eingabe</c>), dazu Decken, Schichten, Sockel und Rampe der Umgebung. Sind die Flaechen
    /// Bit fuer Bit gleich und hat sich in der Umgebung nichts geaendert (dieselbe Bedingung, unter der ein ganzer Stadtteil aus dem Vorrat
    /// kommt), werden A und C wie im letzten Bau angehaengt; neu gerechnet werden nur die Dinge (ein Baum kam in den Stadtteil oder fiel
    /// heraus). Gleiche Eingaben, gleiche Bytes (Teilbauprobe gegen einen frischen Bau).
    /// </summary>
    internal sealed record FlaechenStueck(byte[] Eingabe, FlaechenBlock A, FlaechenBlock C);

    /// <summary>P12-1049: Flaechen-Vorrat eines Stadtteils fuer einen Schnitt: <c>Alt</c> nur, wenn die Umgebung gleich ist.</summary>
    internal sealed class FlaechenVorrat(FlaechenStueck? alt)
    {
        public FlaechenStueck? Alt => alt;

        public FlaechenStueck? Neu;

        public bool Uebernommen;

        /// <summary>Gegenprobe P12-1049: der Flaechen-Teil kommt auch bei anderen Flaechen aus dem Vorrat (Bytes muessen ungleich werden).</summary>
        public static bool FalschFuerProbe { get; set; }
    }

    internal sealed record NetzStand(float[] Ecken, int[] Indizes, Beitrag Beitrag, Ergebnis Ergebnis, Zaehlung Zaehlung, (Vector2 Min, Vector2 Max) Rahmen);

    /// <summary>Beitrag eines Stadtteil-Netzes zu Decken, Sockel-Anwaertern, Schichten und Gleisbereich (Reihenfolge wie im Netz).</summary>
    internal sealed record Beitrag(List<Dreieck> Decken, List<(Dreieck D, Vector3 Farbe)> Anwaerter, List<(Dreieck D, float NeuY)> Schichten, List<(Vector2, Vector2, Vector2)> Gleis)
    {
        public static readonly Beitrag Leer = new([], [], [], []);

        /// <summary>Decken aus <paramref name="a"/> und <paramref name="b"/>, die es im anderen nicht gibt (Lage, Hoehe, Farbe, neue Hoehe;
        /// ohne die Nummern der Ecken).</summary>
        public static IEnumerable<Dreieck> Unterschied(Beitrag a, Beitrag b)
        {
            static Dictionary<(float, Vector2, Vector2, Vector2), int> Zaehlen(Beitrag x)
            {
                var z = new Dictionary<(float, Vector2, Vector2, Vector2), int>();
                foreach (var d in x.Decken)
                {
                    var k = (d.Y, d.P0, d.P1, d.P2);
                    z[k] = z.GetValueOrDefault(k) + 1;
                }
                return z;
            }
            var anw = (HashSet<(float, Vector2, Vector2, Vector2, Vector3)> x, Beitrag y) => { foreach (var (d, f) in y.Anwaerter) { x.Add((d.Y, d.P0, d.P1, d.P2, f)); } return x; };
            var sch = (HashSet<(float, Vector2, Vector2, Vector2, float)> x, Beitrag y) => { foreach (var (d, ny) in y.Schichten) { x.Add((d.Y, d.P0, d.P1, d.P2, ny)); } return x; };
            var (za, zb) = (Zaehlen(a), Zaehlen(b));
            var (aa, ab) = (anw([], a), anw([], b));
            var (sa, sb) = (sch([], a), sch([], b));
            bool Anders(Dreieck d, Beitrag eigen, Dictionary<(float, Vector2, Vector2, Vector2), int> zEigen, Dictionary<(float, Vector2, Vector2, Vector2), int> zAnder,
                HashSet<(float, Vector2, Vector2, Vector2, Vector3)> anwAnder, HashSet<(float, Vector2, Vector2, Vector2, float)> schAnder)
            {
                var k = (d.Y, d.P0, d.P1, d.P2);
                return zEigen.GetValueOrDefault(k) != zAnder.GetValueOrDefault(k);
            }
            foreach (var d in a.Decken.Where(d => Anders(d, a, za, zb, ab, sb)))
            {
                yield return d;
            }
            foreach (var d in b.Decken.Where(d => Anders(d, b, zb, za, aa, sa)))
            {
                yield return d;
            }
            foreach (var (d, f) in a.Anwaerter.Where(x => !ab.Contains((x.D.Y, x.D.P0, x.D.P1, x.D.P2, x.Farbe))))
            {
                yield return d;
            }
            foreach (var (d, f) in b.Anwaerter.Where(x => !aa.Contains((x.D.Y, x.D.P0, x.D.P1, x.D.P2, x.Farbe))))
            {
                yield return d;
            }
            foreach (var (d, ny) in a.Schichten.Where(x => !sb.Contains((x.D.Y, x.D.P0, x.D.P1, x.D.P2, x.NeuY))))
            {
                yield return d;
            }
            foreach (var (d, ny) in b.Schichten.Where(x => !sa.Contains((x.D.Y, x.D.P0, x.D.P1, x.D.P2, x.NeuY))))
            {
                yield return d;
            }
        }

        /// <summary>P12-1049: gleiche Decken nach Lage und Hoehe in derselben Reihenfolge (ohne die Nummern der Ecken).</summary>
        public bool DeckenLageGleich(Beitrag b)
        {
            if (Decken.Count != b.Decken.Count)
            {
                return false;
            }
            for (var i = 0; i < Decken.Count; i++)
            {
                var (x, y) = (Decken[i], b.Decken[i]);
                if (BitConverter.SingleToInt32Bits(x.Y) != BitConverter.SingleToInt32Bits(y.Y) || !Bits(x.P0, y.P0) || !Bits(x.P1, y.P1) || !Bits(x.P2, y.P2))
                {
                    return false;
                }
            }
            return true;
            static bool Bits(Vector2 p, Vector2 q) => BitConverter.SingleToInt32Bits(p.X) == BitConverter.SingleToInt32Bits(q.X) && BitConverter.SingleToInt32Bits(p.Y) == BitConverter.SingleToInt32Bits(q.Y);
        }

        public bool GleichWie(Beitrag b) => Decken.SequenceEqual(b.Decken) && Anwaerter.SequenceEqual(b.Anwaerter) && Schichten.SequenceEqual(b.Schichten) && Gleis.SequenceEqual(b.Gleis);
    }

    private static Beitrag BeitragRechnen(int art, float[] e, uint[] ix, Modelle? herkunft)
    {
        var b = new Beitrag([], [], [], []);
        foreach (var d in Flache(e, ix, DeckeVon, DeckeBis))
        {
            if (herkunft?.Enthaelt(e, d.A, d.B, d.C) == true)
            {
                // A 1.57.1: Oberseite eines Modells ist keine Decke (schnitte sonst ein Loch in die Schicht darunter)
                continue;
            }
            b.Decken.Add(d);
            if (!Pflaster(Farbe(e, d.A)) && d.Y > GehwegY + 0.0005f && !Bleibt(d.Y) && !Schraeg(e, d.A, d.B, d.C))
            {
                b.Anwaerter.Add((d, Farbe(e, d.A)));
            }
            b.Schichten.Add((d, NeuY(d.Y, Farbe(e, d.A), Schraeg(e, d.A, d.B, d.C))));
            // Gleisbereich G = Gleisbett und Belag der Bahnuebergaenge (Hoehe.Uebergang gibt es nur dort, StadtSzene.Uebergang;
            // der Belag ragt 0,12 ueber das Gleisbett hinaus und bleibt so ganz wie heute)
            if ((Math.Abs(d.Y - StadtSzene.Hoehe.Gleisbett) < 0.0003f && Vector3.Distance(Farbe(e, d.A), GleisbettFarbe) < 0.01f)
                || Math.Abs(d.Y - StadtSzene.Hoehe.Uebergang) < 0.0003f)
            {
                b.Gleis.Add((d.P0, d.P1, d.P2));
            }
        }
        return b;
    }

    /// <summary>Rahmen (x, z) aller Ecken eines Netzes.</summary>
    private static (Vector2 Min, Vector2 Max) Rahmen(float[] e)
    {
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        for (var i = 0; i + Z - 1 < e.Length; i += Z)
        {
            var p = new Vector2(e[i], e[i + 2]);
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
        return (min, max);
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

    private static Vector2 Mitte(float[] e, int a, int b, int c) =>
        new((e[a * Z] + e[b * Z] + e[c * Z]) / 3f, (e[(a * Z) + 2] + e[(b * Z) + 2] + e[(c * Z) + 2]) / 3f);

    private static bool ImDreieck(Dreieck g, Vector2 p)
    {
        float d1 = Flaeche(g.P0, g.P1, p), d2 = Flaeche(g.P1, g.P2, p), d3 = Flaeche(g.P2, g.P0, p);
        return (d1 >= 0 && d2 >= 0 && d3 >= 0) || (d1 <= 0 && d2 <= 0 && d3 <= 0);
    }

    /// <summary>GP-76: groesste Flaeche einer Sockel-Insel (Laternenfuss rund 0,02; eine Strasse ist viel groesser).</summary>
    private const float SockelBis = 0.05f;

    /// <summary>GP-76: Anwaerter gleicher Hoehe und Farbe, die Ecken teilen, als Inseln.</summary>
    private static List<List<Dreieck>> Inseln(List<(Dreieck D, Vector3 Farbe)> alle)
    {
        var eltern = Enumerable.Range(0, alle.Count).ToArray();
        int Wurzel(int i)
        {
            while (eltern[i] != i)
            {
                i = eltern[i] = eltern[eltern[i]];
            }
            return i;
        }
        var ecke = new Dictionary<(long, long, int, Vector3), int>();
        for (var i = 0; i < alle.Count; i++)
        {
            var (d, f) = alle[i];
            foreach (var p in (Vector2[])[d.P0, d.P1, d.P2])
            {
                var k = ((long)MathF.Round(p.X * 10000f), (long)MathF.Round(p.Y * 10000f), (int)MathF.Round(d.Y * 10000f), f);
                if (ecke.TryGetValue(k, out var j))
                {
                    eltern[Wurzel(i)] = Wurzel(j);
                }
                else
                {
                    ecke[k] = i;
                }
            }
        }
        return [.. Enumerable.Range(0, alle.Count).GroupBy(Wurzel).Select(g => g.Select(i => alle[i].D).ToList())];
    }

    /// <summary>Gegenprobe GP-76: Sockel wie bis A 1.55.4 auf den Boden (Laternenfuss im Loch).</summary>
    public static bool SockelAltFuerProbe;

    private static Vector3 Farbe(float[] e, int i) => new(e[(i * Z) + 6], e[(i * Z) + 7], e[(i * Z) + 8]);

    private static ContourVertex[] Umlauf(Vector2 a, Vector2 b, Vector2 c) =>
        Flaeche(a, b, c) >= 0
            ? [new(new Vec3(a.X, a.Y, 0)), new(new Vec3(b.X, b.Y, 0)), new(new Vec3(c.X, c.Y, 0))]
            : [new(new Vec3(a.X, a.Y, 0)), new(new Vec3(c.X, c.Y, 0)), new(new Vec3(b.X, b.Y, 0))];

    /// <summary>P12-1015: Rechteck als Umriss, gegen den Uhrzeigersinn (oder mit ihm, <paramref name="mitUhr"/>).</summary>
    private static ContourVertex[] Rechteck(Vector2 min, Vector2 max, bool mitUhr)
    {
        ContourVertex[] r = [new(new Vec3(min.X, min.Y, 0)), new(new Vec3(max.X, min.Y, 0)), new(new Vec3(max.X, max.Y, 0)), new(new Vec3(min.X, max.Y, 0))];
        return mitUhr ? [.. r.Reverse()] : r;
    }

    /// <summary>Vereinigung von Dreiecken als Umrisse (aussen gegen, Loecher mit dem Uhrzeigersinn).</summary>
    private static List<ContourVertex[]> Vereinigung(IEnumerable<Dreieck> dreiecke, Vector2 o)
    {
        var tess = new Tess(TessVorrat.Einer) { NoEmptyPolygons = true };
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

    /// <summary>GU-15 Schritt 2: Stadtteil (Spalte, Reihe) eines Netzes aus seinem Namen "kachel:Spalte,Reihe:..." (sonst null).</summary>
    public static (int Spalte, int Reihe)? StadtteilVon(string name)
    {
        if (!name.StartsWith("kachel:", StringComparison.Ordinal))
        {
            return null;
        }
        var teile = name.Split(':');
        var zahlen = teile.Length > 1 ? teile[1].Split(',') : [];
        return zahlen.Length == 2 && int.TryParse(zahlen[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var spalte)
            && int.TryParse(zahlen[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var reihe) ? (spalte, reihe) : null;
    }

    /// <summary>
    /// GU-15 Schritt 2: Satz fuer den Teilbau eines Stadtteils: seine Netze (Art 12/13) und die seiner 8 Nachbarn in der Reihenfolge
    /// des ganzen Satzes, dazu das Boden-Netz (Art 10). <c>Index</c> = Nummer im ganzen Satz, <c>Nur</c> = Nummern (im Teilsatz) der
    /// Netze dieses Stadtteils.
    /// </summary>
    public static (List<(string Name, int Art, float[] Ecken, int[] Indizes)> Netze, List<int> Index, HashSet<int> Nur) TeilSatz(
        IReadOnlyList<(string Name, int Art, float[] Ecken, int[] Indizes)> netze, int spalte, int reihe)
    {
        var aus = new List<(string, int, float[], int[])>();
        var index = new List<int>();
        var nur = new HashSet<int>();
        for (var n = 0; n < netze.Count; n++)
        {
            var (name, art, _, _) = netze[n];
            if (art == 10)
            {
                aus.Add(netze[n]);
                index.Add(n);
                continue;
            }
            var weit = TeilbauOhneNachbarnFuerProbe ? 0 : 1;
            if (art is not (12 or 13) || StadtteilVon(name) is not { } k || Math.Abs(k.Spalte - spalte) > weit || Math.Abs(k.Reihe - reihe) > weit)
            {
                continue;
            }
            if (k.Spalte == spalte && k.Reihe == reihe)
            {
                nur.Add(aus.Count);
            }
            aus.Add(netze[n]);
            index.Add(n);
        }
        return (aus, index, nur);
    }

    /// <summary>GU-15 Schritt 2, Gegenprobe der Probe "Teilbau": ohne die 8 Nachbarn (dann muss die Probe Fehler zeigen).</summary>
    public static bool TeilbauOhneNachbarnFuerProbe { get; set; }

    /// <summary>
    /// GU-15 Schritt 2, Probe: jeden Stadtteil einzeln (mit Nachbarn, <see cref="Teilbau"/>) schneiden und mit dem Bau der ganzen
    /// Stadt (<paramref name="ganz"/>, <paramref name="ganzZaehlung"/> aus <see cref="Bauen"/> ohne Teilbau) vergleichen: Netze der
    /// Stadtteile, Bodenstuecke je Stadtteil und Flicken muessen bitgleich sein. Ergebnis als Pruefzeile (rot: "FEHLER").
    /// </summary>
    public static string TeilbauPruefen(IReadOnlyList<(string Name, int Art, float[] Ecken, int[] Indizes)> netze, bool stellen, Modelle? modelle,
        IReadOnlyList<Ergebnis> ganz, Zaehlung ganzZaehlung)
    {
        static bool Gleich(float[] e1, uint[] i1, float[] e2, uint[] i2) => e1.AsSpan().SequenceEqual(e2) && i1.AsSpan().SequenceEqual(i2);
        var gleisDa = GleisDa(netze, modelle);
        var ganzNach = ganz.ToDictionary(r => r.Nr);
        var stadtteile = netze.Select(n => n.Art is 12 or 13 ? StadtteilVon(n.Name) : null).OfType<(int Spalte, int Reihe)>().Distinct().ToList();
        int netzeGleich = 0, netzeAlle = 0, bodenGleich = 0, bodenAlle = 0, flickenGleich = 0, flickenAlle = 0;
        var fehler = new List<string>();
        var sperre = new object();
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        long hoechstMs = 0;
        Parallel.ForEach(stadtteile, k =>
        {
            var t0 = uhr.ElapsedMilliseconds;
            var (satz, index, nur) = TeilSatz(netze, k.Spalte, k.Reihe);
            var (neu, _, z) = Bauen(satz, stellen, null, modelle, teil: new Teilbau(nur, gleisDa));
            var ms = uhr.ElapsedMilliseconds - t0;
            int ng = 0, na = 0, bg = 0, ba = 0, fg = 0, fa = 0;
            var f = new List<string>();
            foreach (var r in neu)
            {
                na++;
                var g = ganzNach[index[r.Nr]];
                if (Gleich(r.Ecken, r.Indizes, g.Ecken, g.Indizes))
                {
                    ng++;
                }
                else
                {
                    f.Add(satz[r.Nr].Name);
                }
            }
            var kachel = new Stadtteile.Kachel(k.Spalte, k.Reihe);
            foreach (var (kk, jePlatte) in z.BodenTeile)
            {
                ba++;
                var g = ganzZaehlung.BodenTeile.FirstOrDefault(x => x.Kachel == kk);
                if (g.JePlatte is not null && g.JePlatte.Count == jePlatte.Count
                    && jePlatte.Zip(g.JePlatte).All(p => Gleich(p.First.Ecken, p.First.Indizes, p.Second.Ecken, p.Second.Indizes)))
                {
                    bg++;
                }
                else
                {
                    f.Add($"boden {kk.Spalte},{kk.Reihe}");
                }
            }
            foreach (var fl in z.Flicken)
            {
                fa++;
                var g = ganzZaehlung.Flicken.FirstOrDefault(x => x.Nr == index[fl.Nr]);
                if (g is not null && Gleich(fl.Ecken, fl.Indizes, g.Ecken, g.Indizes))
                {
                    fg++;
                }
                else
                {
                    f.Add($"flicken {k.Spalte},{k.Reihe}");
                }
            }
            lock (sperre)
            {
                netzeGleich += ng;
                netzeAlle += na;
                bodenGleich += bg;
                bodenAlle += ba;
                flickenGleich += fg;
                flickenAlle += fa;
                fehler.AddRange(f);
                hoechstMs = Math.Max(hoechstMs, ms);
            }
        });
        // Gegenrechnung: jeder Stadtteil des ganzen Baus kam im Teilbau vor
        var ganzNetze = ganz.Count(r => netze[r.Nr].Art is 12 or 13);
        var ganzFlicken = ganzZaehlung.Flicken.Count;
        var ok = fehler.Count == 0 && netzeAlle == ganzNetze && bodenAlle == ganzZaehlung.BodenTeile.Count && flickenAlle == ganzFlicken && netzeAlle > 0;
        return $"{(ok ? "gleich" : "FEHLER")}: {stadtteile.Count} Stadtteile einzeln mit Nachbarn, Netze {netzeGleich}/{netzeAlle} (ganz {ganzNetze}), "
            + $"Bodenstuecke {bodenGleich}/{bodenAlle} (ganz {ganzZaehlung.BodenTeile.Count}), Flicken {flickenGleich}/{flickenAlle} (ganz {ganzFlicken}), "
            + $"Gleis {(gleisDa ? "ja" : "nein")}, laengster Stadtteil {hoechstMs} ms"
            + (fehler.Count > 0 ? ", abweichend: " + string.Join(" ", fehler.Order(StringComparer.Ordinal).Take(12)) : "");
    }

    /// <summary>
    /// P12-1015 (Nico WG-14 Frage 1 = a): die Stadtteile, je Stadtteil sein Rechteck (Raster <see cref="Stadtteile.Groesse"/>), in der
    /// Reihenfolge ihrer Netze (Name "kachel:Spalte,Reihe:...", Art 12/13); ohne solche Netze leer (dann der Boden als ein Stueck).
    /// </summary>
    internal static List<Stadtteile.Kachel> StadtteileAus(IReadOnlyList<(string Name, int Art, float[] Ecken, int[] Indizes)> netze)
    {
        var aus = new List<Stadtteile.Kachel>();
        foreach (var (name, art, _, _) in netze)
        {
            if (art is not (12 or 13) || !name.StartsWith("kachel:", StringComparison.Ordinal))
            {
                continue;
            }
            var teile = name.Split(':');
            var zahlen = teile.Length > 1 ? teile[1].Split(',') : [];
            if (zahlen.Length == 2 && int.TryParse(zahlen[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var spalte)
                && int.TryParse(zahlen[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var reihe)
                && !aus.Contains(new Stadtteile.Kachel(spalte, reihe)))
            {
                aus.Add(new Stadtteile.Kachel(spalte, reihe));
            }
        }
        return aus;
    }

    /// <summary>Der grosse Boden: jedes Dreieck (auf Bodenhoehe oder der zweiten Bodenplatte bei 0, nach oben) minus alle Decken;
    /// der Rest (Unterseiten, Huegel) bleibt. P12-1015: jede ebene Bodenplatte wird je Stadtteil (sein Rechteck) geschnitten, dazu
    /// ein Stueck fuer alles ausserhalb der Stadtteile; gleiche Flaeche wie vorher, nur andere Dreiecke und Naehte an den
    /// Stadtteilgrenzen. So kann der Teilbau des Werkzeugs (und das Nachladen) nur die Stadtteile neu schneiden, in denen sich
    /// eine Decke aenderte. Alle Stuecke einer Platte rechnen um dieselbe Mitte (gleiche Zahlen an der Naht).</summary>
    private static (float[] Ecken, uint[] Indizes) BodenSchneiden(float[] e, uint[] ix, Gitter decken, IReadOnlyList<Stadtteile.Kachel> kacheln, Zaehlung z,
        BodenVorrat? bv = null)
    {
        var o = new Ausgabe();
        var gruppen = new Dictionary<(int Y, Vector3 F), List<Dreieck>>();
        // P12-1042: die Flaechen des Gelaendes (Huegel, Hang) im Boden-Netz decken den Boden wie eine Schicht; nur die inneren Zellen
        // (Rand des Gelaendes behaelt den Boden, sonst sieht man flach am Hangfuss unter das Gelaende)
        var (hang, _) = HangDecken(e, ix);
        if (HangAltFuerProbe)
        {
            hang = [];
        }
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
                else if (bv is null)
                {
                    o.Minus(e, d, decken.Ueber(d, _ => true), y);
                }
                else
                {
                    // P12-1012 Teilbau: das Stueck dieses Dreiecks aus dem Vorrat, wenn seine Eingaben (Lage, Farben, Decken) gleich sind
                    var dk = decken.Ueber(d, _ => true);
                    var ein = new List<float>();
                    BodenVorrat.Lage(ein, d);
                    foreach (var k in (int[])[a, b, c])
                    {
                        ein.AddRange(e.AsSpan((k * Z) + 6, 3));
                    }
                    BodenVorrat.Lagen(ein, dk);
                    o.Anhaengen(bv.Stueck("m" + t.ToString(CultureInfo.InvariantCulture), [.. ein], () =>
                    {
                        var eigen = new Ausgabe();
                        eigen.Minus(e, d, dk, y);
                        return eigen.Fertig();
                    }));
                }
            }
            else
            {
                o.Kopie(e, a, b, c);
            }
        }
        foreach (var ((_, farbe), liste) in gruppen)
        {
            // die zweite Bodenplatte (y = 0, gross) liegt in der Stadt ganz unter der ersten (y = 0,001): dort entfaellt sie,
            // statt jede Strasse noch einmal auszuschneiden (halb so viele Schnittkanten)
            var y = liste[0].Y;
            var hoeherAlle = gruppen.Values.Where(h => h[0].Y > y + 0.0005f).SelectMany(h => h).ToList();
            hoeherAlle.AddRange(hang);
            if (kacheln.Count == 0)
            {
                var ueber = new HashSet<Dreieck>();
                foreach (var d in liste)
                {
                    ueber.UnionWith(decken.Ueber(d, _ => true));
                }
                ueber.UnionWith(hoeherAlle);
                o.MinusGruppe(liste, [.. ueber], y, farbe);
                continue;
            }
            // je Stueck nehmen die Stuecke aus den Decken (in ihrer Reihenfolge) und den hoeheren Platten nur, was an ihrem Rechteck liegt
            var stuecke = BodenStuecke(liste, [.. decken.Alle, .. hoeherAlle], y, farbe, kacheln, hoeherAlle, bv);
            for (var k = 0; k < stuecke.Length; k++)
            {
                o.Anhaengen(stuecke[k]);
                // GU-15 Schritt 2: die Stuecke je Stadtteil auch einzeln (Vergleich mit dem Teilbau, spaeter Nachladen)
                if (k < kacheln.Count)
                {
                    if (z.BodenTeile.Count <= k)
                    {
                        z.BodenTeile.Add((kacheln[k], []));
                    }
                    z.BodenTeile[k].JePlatte.Add(stuecke[k]);
                }
            }
            if (bv is { Pruefen: false })
            {
                // P12-1012: Naht und Flaeche dienen nur der Pruefzeile (das Oeffnen rechnet sie)
                continue;
            }
            NahtPruefen(stuecke, z);
            if (liste[0].Y >= gruppen.Values.Max(g => g[0].Y) - 0.0001f)
            {
                z.BodenStueckFlaeche = (double.IsNaN(z.BodenStueckFlaeche) ? 0 : z.BodenStueckFlaeche) + stuecke.Sum(StueckFlaeche);
            }
        }
        var fertig = o.Fertig();
        if (bv is not { Pruefen: false })
        {
            HangPruefen(e, ix, fertig.Ecken, fertig.Indizes, z);
        }
        return fertig;
    }

    /// <summary>
    /// GU-15 Schritt 2 (Teilbau): je Stadtteil aus <paramref name="nurKacheln"/> sein Stueck jeder ebenen Bodenplatte, genau wie
    /// <see cref="BodenSchneiden"/> es fuer den ganzen Boden rechnet (gleiche Platten, Reihenfolge, Mitte und Decken an seinem Rechteck).
    /// </summary>
    private static void BodenTeileSchneiden(float[] e, uint[] ix, Gitter decken, IReadOnlyList<Stadtteile.Kachel> kacheln,
        IReadOnlyList<Stadtteile.Kachel> nurKacheln, Zaehlung z)
    {
        var gruppen = new Dictionary<(int Y, Vector3 F), List<Dreieck>>();
        for (var t = 0; t < ix.Length; t += 3)
        {
            int a = (int)ix[t], b = (int)ix[t + 1], c = (int)ix[t + 2];
            if (IstFlach(e, a, b, c, -0.0005f, BodenY + 0.0005f, out var y))
            {
                var fa = Farbe(e, a);
                if (fa == Farbe(e, b) && fa == Farbe(e, c))
                {
                    var schluessel = ((int)MathF.Round(y * 2000f), fa);
                    if (!gruppen.TryGetValue(schluessel, out var l))
                    {
                        gruppen[schluessel] = l = [];
                    }
                    l.Add(Neu(e, a, b, c, y));
                }
            }
        }
        // P12-1042: wie BodenSchneiden ohne den Boden unter den inneren Zellen des Gelaendes
        var (hang, _) = HangDecken(e, ix);
        if (HangAltFuerProbe)
        {
            hang = [];
        }
        var nurIndex = nurKacheln.Select(k => kacheln.ToList().IndexOf(k)).ToList();
        var teile = nurKacheln.Select(k => (k, new List<(float[] Ecken, uint[] Indizes)>())).ToList();
        foreach (var ((_, farbe), liste) in gruppen)
        {
            var y = liste[0].Y;
            var hoeherAlle = gruppen.Values.Where(h => h[0].Y > y + 0.0005f).SelectMany(h => h).ToList();
            hoeherAlle.AddRange(hang);
            var stuecke = BodenStuecke(liste, [.. decken.Alle, .. hoeherAlle], y, farbe, kacheln, hoeherAlle, nur: nurIndex.Contains);
            for (var i = 0; i < nurIndex.Count; i++)
            {
                teile[i].Item2.Add(stuecke[nurIndex[i]]);
            }
        }
        z.BodenTeile.AddRange(teile);
    }

    /// <summary>Raster der Zellen des Gelaendes im Boden-Netz (wie Gelaende.Raster in der Naehe).</summary>
    private const float HangRaster = 0.5f;

    /// <summary>
    /// P12-1042: die Dreiecke des Gelaendes im Boden-Netz (je Zelle des Rasters 0,5 zwei, Normale nach oben, nicht auf der Hoehe
    /// einer Bodenplatte) und davon die der inneren Zellen (alle acht Nachbarzellen auch Gelaende). Nur unter den inneren Zellen
    /// faellt der Boden weg: der Rand des Gelaendes liegt 1,2 cm ueber dem Boden (Gelaende.Ueber), dort sah man sonst flach unter
    /// das Gelaende (Spalt am Hangfuss).
    /// </summary>
    internal static (List<Dreieck> Innen, HashSet<(int, int)> Zellen) HangDecken(float[] e, uint[] ix)
    {
        var jeZelle = new Dictionary<(int, int), List<Dreieck>>();
        for (var t = 0; t + 2 < ix.Length; t += 3)
        {
            int a = (int)ix[t], b = (int)ix[t + 1], c = (int)ix[t + 2];
            if (IstFlach(e, a, b, c, -0.0005f, BodenY + 0.0005f, out _) || e[(a * Z) + 4] <= 0f || e[(b * Z) + 4] <= 0f || e[(c * Z) + 4] <= 0f)
            {
                continue;
            }
            var y = Math.Max(e[(a * Z) + 1], Math.Max(e[(b * Z) + 1], e[(c * Z) + 1]));
            var d = Neu(e, a, b, c, y);
            var groesse = d.Max - d.Min;
            var i = MathF.Round(d.Min.X / HangRaster);
            var j = MathF.Round(d.Min.Y / HangRaster);
            // nur Dreiecke einer Zelle (halbe Zelle, Ecken auf dem Raster; am Kartenrand schmaler)
            if (groesse.X < 0.01f || groesse.Y < 0.01f || groesse.X > HangRaster + 0.001f || groesse.Y > HangRaster + 0.001f
                || MathF.Abs(d.Min.X - (i * HangRaster)) > 0.001f || MathF.Abs(d.Min.Y - (j * HangRaster)) > 0.001f
                || MathF.Abs(Flaeche(d.P0, d.P1, d.P2)) < 1e-6f)
            {
                continue;
            }
            var k = ((int)i, (int)j);
            if (!jeZelle.TryGetValue(k, out var l))
            {
                jeZelle[k] = l = [];
            }
            l.Add(d);
        }
        var zellen = new HashSet<(int, int)>(jeZelle.Where(x => x.Value.Count == 2).Select(x => x.Key));
        var innen = new List<Dreieck>();
        foreach (var ((i, j), l) in jeZelle.OrderBy(x => x.Key.Item2).ThenBy(x => x.Key.Item1))
        {
            var ganz = true;
            for (var di = -1; di <= 1 && ganz; di++)
            {
                for (var dj = -1; dj <= 1 && ganz; dj++)
                {
                    ganz = zellen.Contains((i + di, j + dj));
                }
            }
            if (ganz)
            {
                innen.AddRange(l);
            }
        }
        return (innen, zellen);
    }

    /// <summary>P12-1042 Pruefzeile "Hang": Bodendreiecke (Hoehe einer Bodenplatte) nach dem Schneiden, die noch unter einer inneren
    /// Zelle des Gelaendes liegen (soll 0), und unter irgendeiner Zelle (Auskunft). Stichproben je Dreieck (Raster 1/8 der Kanten),
    /// eine Stichprobe zaehlt nur echt im Innern einer Zelle (1 mm Abstand zum Rand).</summary>
    private static void HangPruefen(float[] e0, uint[] ix0, float[] e, uint[] ix, Zaehlung z)
    {
        var (innen, zellen) = HangDecken(e0, ix0);
        var innenZellen = new HashSet<(int, int)>(innen.Select(d => ((int)MathF.Round(d.Min.X / HangRaster), (int)MathF.Round(d.Min.Y / HangRaster))));
        z.HangZellen = zellen.Count;
        z.HangInnen = innenZellen.Count;
        z.HangBodenInnen = 0;
        z.HangBodenGanz = 0;
        if (zellen.Count == 0)
        {
            return;
        }
        const int S = 8;
        for (var t = 0; t + 2 < ix.Length; t += 3)
        {
            int a = (int)ix[t], b = (int)ix[t + 1], c = (int)ix[t + 2];
            if (!IstFlach(e, a, b, c, -0.0005f, BodenY + 0.0005f, out _))
            {
                continue;
            }
            bool imInnern = false, imGanzen = false;
            for (var p = 0; p <= S && !imInnern; p++)
            {
                for (var q = 0; q <= S - p && !imInnern; q++)
                {
                    var r = S - p - q;
                    var x = ((e[a * Z] * p) + (e[b * Z] * q) + (e[c * Z] * r)) / S;
                    var y = ((e[(a * Z) + 2] * p) + (e[(b * Z) + 2] * q) + (e[(c * Z) + 2] * r)) / S;
                    var i = (int)MathF.Floor(x / HangRaster);
                    var j = (int)MathF.Floor(y / HangRaster);
                    var fx = x - (i * HangRaster);
                    var fy = y - (j * HangRaster);
                    if (fx < 0.001f || fx > HangRaster - 0.001f || fy < 0.001f || fy > HangRaster - 0.001f)
                    {
                        continue;
                    }
                    imGanzen |= zellen.Contains((i, j));
                    imInnern |= innenZellen.Contains((i, j));
                }
            }
            if (imInnern)
            {
                z.HangBodenInnen++;
            }
            if (imGanzen || imInnern)
            {
                z.HangBodenGanz++;
            }
        }
    }

    /// <summary>Flaeche eines Stuecks (von oben).</summary>
    private static double StueckFlaeche((float[] Ecken, uint[] Indizes) s)
    {
        double summe = 0;
        for (var t = 0; t + 2 < s.Indizes.Length; t += 3)
        {
            Vector2 P(uint i) => new(s.Ecken[(int)i * Z], s.Ecken[((int)i * Z) + 2]);
            summe += Math.Abs((double)Flaeche(P(s.Indizes[t]), P(s.Indizes[t + 1]), P(s.Indizes[t + 2]))) / 2;
        }
        return summe;
    }

    /// <summary>
    /// P12-1015: Naehte zwischen den Stuecken einer Bodenplatte pruefen. Jede Ecke eines Stuecks auf einer Linie des Rasters
    /// (Vielfaches von <see cref="Stadtteile.Groesse"/>) zaehlt; offen ist sie, wenn eine Kante eines anderen Stuecks auf derselben
    /// Linie ueber sie hinweg laeuft (T-Stoss). Gleiche Zahlen an beiden Seiten der Naht: 0 offen.
    /// </summary>
    private static void NahtPruefen((float[] Ecken, uint[] Indizes)[] stuecke, Zaehlung z)
    {
        const float Toleranz = 1e-4f;
        static (bool Auf, float Wert) Linie(float v)
        {
            var r = MathF.Round(v / Stadtteile.Groesse) * Stadtteile.Groesse;
            return (MathF.Abs(v - r) < Toleranz, r);
        }
        // je Stueck: Ecken auf Linien (Achse 0 = senkrecht x fest, 1 = waagerecht z fest; Lage entlang der Linie) und Kanten darauf
        var ecken = new List<(int Stueck, int Achse, float Linie, float Lage)>();
        var kanten = new Dictionary<(int Achse, float Linie), List<(int Stueck, float Von, float Bis)>>();
        for (var k = 0; k < stuecke.Length; k++)
        {
            var (e, ix) = stuecke[k];
            var gesehen = new HashSet<(int, float, float)>();
            for (var t = 0; t + 2 < ix.Length; t += 3)
            {
                for (var j = 0; j < 3; j++)
                {
                    int a = (int)ix[t + j], b = (int)ix[t + ((j + 1) % 3)];
                    float ax = e[a * Z], az = e[(a * Z) + 2], bx = e[b * Z], bz = e[(b * Z) + 2];
                    var (lax, wax) = Linie(ax);
                    var (laz, waz) = Linie(az);
                    if (lax && gesehen.Add((0, wax, az)))
                    {
                        ecken.Add((k, 0, wax, az));
                    }
                    if (laz && gesehen.Add((1, waz, ax)))
                    {
                        ecken.Add((k, 1, waz, ax));
                    }
                    var (lbx, wbx) = Linie(bx);
                    var (lbz, wbz) = Linie(bz);
                    if (lax && lbx && wax == wbx)
                    {
                        Kante(0, wax, az, bz);
                    }
                    if (laz && lbz && waz == wbz)
                    {
                        Kante(1, waz, ax, bx);
                    }
                    void Kante(int achse, float linie, float p, float q)
                    {
                        if (!kanten.TryGetValue((achse, linie), out var l))
                        {
                            kanten[(achse, linie)] = l = [];
                        }
                        l.Add((k, Math.Min(p, q), Math.Max(p, q)));
                    }
                }
            }
        }
        z.BodenStuecke += stuecke.Length;
        z.NahtEcken += ecken.Count;
        foreach (var (stueck, achse, linie, lage) in ecken)
        {
            if (kanten.TryGetValue((achse, linie), out var l) && l.Any(x => x.Stueck != stueck && lage > x.Von + Toleranz && lage < x.Bis - Toleranz))
            {
                z.NahtOffen++;
            }
        }
    }

    /// <summary>Rand um ein Rechteck, in dem Decken und Bodendreiecke noch zum Stueck zaehlen (auch eine Decke, die die Naht nur
    /// beruehrt, setzt ihre Ecke auf beiden Seiten der Naht).</summary>
    private const float StueckRand = 0.01f;

    /// <summary>
    /// P12-1015: eine ebene Bodenplatte (<paramref name="liste"/>, gleiche Hoehe und Farbe) minus <paramref name="ueber"/>, je
    /// Stadtteil ein Stueck (Index wie <paramref name="kacheln"/>) und als letztes das Stueck ausserhalb aller Stadtteile. Die Stuecke
    /// sind voneinander unabhaengig (parallel) und haengen nur von den Bodendreiecken und Decken an ihrem Rechteck ab.
    /// </summary>
    private static (float[] Ecken, uint[] Indizes)[] BodenStuecke(List<Dreieck> liste, List<Dreieck> ueber, float y, Vector3 farbe,
        IReadOnlyList<Stadtteile.Kachel> kacheln, List<Dreieck> hoehere, BodenVorrat? bv = null, Func<int, bool>? nur = null)
    {
        var positiv = liste.Count(d => Flaeche(d.P0, d.P1, d.P2) > 0);
        var vorzeichen = positiv * 2 >= liste.Count ? 1 : -1;
        var min = liste.Aggregate(new Vector2(float.MaxValue), (m, d) => Vector2.Min(m, d.Min));
        var max = liste.Aggregate(new Vector2(float.MinValue), (m, d) => Vector2.Max(m, d.Max));
        var mitte = (min + max) / 2f;
        var stuecke = new (float[] Ecken, uint[] Indizes)[kacheln.Count + 1];
        // A 1.67.1 (GU-45j): die untere Bodenplatte liegt fast ueberall ganz unter der oberen. Bleibt schon ohne die hoehere Platte
        // allein nichts uebrig, bleibt mit allen Decken erst recht nichts (Schneiden nimmt nur weg): dann nicht mit tausenden Decken
        // rechnen (das war das teuerste Stueck jeder Aenderung im Werkzeug)
        bool Verdeckt(List<Dreieck> teil, Func<Dreieck, bool> hier, Vector2[]? nurIn, List<Vector2[]>? ausser)
        {
            var h = hoehere.Where(hier).ToList();
            return h.Count > 0 && new Ausgabe().MinusGruppe(teil, h, y, farbe, mitte, vorzeichen, nurIn, ausser).Count == 0;
        }
        // P12-1012 Teilbau: Name und Eingaben eines Stuecks (Platte, Mitte, Umlauf, Rechtecke, Bodendreiecke und Decken in ihrer Reihenfolge)
        string GruppenName(int k) => string.Create(CultureInfo.InvariantCulture, $"g{BitConverter.SingleToInt32Bits(y)},{BitConverter.SingleToInt32Bits(farbe.X)},{BitConverter.SingleToInt32Bits(farbe.Y)},{BitConverter.SingleToInt32Bits(farbe.Z)}:{k}");
        float[] Eingabe(List<Dreieck> teil, List<Dreieck> dk, Vector2[] rechtecke)
        {
            var ein = new List<float> { mitte.X, mitte.Y, vorzeichen, teil.Count, dk.Count };
            foreach (var r in rechtecke)
            {
                ein.Add(r.X);
                ein.Add(r.Y);
            }
            BodenVorrat.Lagen(ein, teil);
            BodenVorrat.Lagen(ein, dk);
            return [.. ein];
        }
        Parallel.For(0, kacheln.Count + 1, new ParallelOptions { MaxDegreeOfParallelism = Environment.GetEnvironmentVariable("GP_SCHERE_EINZELN") == "1" ? 1 : -1 }, k =>
        {
            var aus = new Ausgabe();
            if (nur is not null && !nur(k))
            {
                // GU-15 Schritt 2 (Teilbau): dieses Stueck wird nicht gebraucht
            }
            else if (k < kacheln.Count)
            {
                var (rmin, rmax) = (kacheln[k].Min, kacheln[k].Max);
                bool Nah(Dreieck d) => d.Max.X >= rmin.X - StueckRand && d.Min.X <= rmax.X + StueckRand && d.Max.Y >= rmin.Y - StueckRand && d.Min.Y <= rmax.Y + StueckRand;
                var teil = liste.Where(Nah).ToList();
                if (teil.Count > 0)
                {
                    var dk = ueber.Where(Nah).ToList();
                    if (bv is not null)
                    {
                        stuecke[k] = bv.Stueck(GruppenName(k), Eingabe(teil, dk, [rmin, rmax]), () =>
                        {
                            var eigen = new Ausgabe();
                            if (!Verdeckt(teil, Nah, [rmin, rmax], null))
                            {
                                eigen.MinusGruppe(teil, dk, y, farbe, mitte, vorzeichen, [rmin, rmax], null);
                            }
                            return eigen.Fertig();
                        });
                        return;
                    }
                    if (!Verdeckt(teil, Nah, [rmin, rmax], null))
                    {
                        aus.MinusGruppe(teil, dk, y, farbe, mitte, vorzeichen, [rmin, rmax], null);
                    }
                }
            }
            else
            {
                // ausserhalb der Stadtteile zaehlt nur, was nicht ganz in einem Stadtteil liegt (so haengt auch dieses Stueck nur von
                // den Decken am Rand ab)
                bool Draussen(Dreieck d) => !kacheln.Any(x => d.Min.X >= x.Min.X + StueckRand && d.Max.X <= x.Max.X - StueckRand
                    && d.Min.Y >= x.Min.Y + StueckRand && d.Max.Y <= x.Max.Y - StueckRand);
                var teil = liste.Where(Draussen).ToList();
                if (teil.Count > 0)
                {
                    var dk = ueber.Where(Draussen).ToList();
                    List<Vector2[]> rechtecke = [.. kacheln.Select(x => new[] { x.Min, x.Max })];
                    if (bv is not null)
                    {
                        stuecke[k] = bv.Stueck(GruppenName(k), Eingabe(teil, dk, [.. rechtecke.SelectMany(r => r)]), () =>
                        {
                            var eigen = new Ausgabe();
                            if (!Verdeckt(teil, Draussen, null, rechtecke))
                            {
                                eigen.MinusGruppe(teil, dk, y, farbe, mitte, vorzeichen, null, rechtecke);
                            }
                            return eigen.Fertig();
                        });
                        return;
                    }
                    if (!Verdeckt(teil, Draussen, null, rechtecke))
                    {
                        aus.MinusGruppe(teil, dk, y, farbe, mitte, vorzeichen, null, rechtecke);
                    }
                }
            }
            stuecke[k] = aus.Fertig();
        });
        return stuecke;
    }

    /// <summary>
    /// A 1.58.2 (Sammelliste 567, Weisung P12-822): der Boden verliert unter jeder flachen Schicht sein Stueck (BodenSchneiden).
    /// Ist ein Stadtteil nicht geladen (weiter als <c>Ladeplan.NahWeg</c> von der Figur, die Kamera kann dorthin schauen), fehlen
    /// seine Schichten, der Boden darunter aber auch: man sah durch das Loch (graue Flaeche am Park der Weihnachtsbahn). Die App
    /// schneidet nie und zeigt dort den Boden. Darum je Stadtteil der Flicken = oberste flache Bodenplatte geschnitten mit den
    /// Decken dieses Stadtteils, gleiche Hoehe und Farbe wie der Boden; der Godot-Teil zeigt ihn nur, solange der Stadtteil
    /// nicht geladen ist (Haupt.Kacheln). Untere Platten liegen ganz unter der obersten (BodenSchneiden), die oberste ist ohne
    /// Luecke: so deckt der Flicken genau das Loch (Pruefzeile "Bodenflicken": Loch = Flicken).
    /// </summary>
    private static void BodenFlicken(float[] e, uint[] ix, Dictionary<int, List<Dreieck>> deckenJeNetz, Zaehlung zaehlung, Vorrat? vorrat = null,
        Func<int, bool>? netzGleich = null, bool ganz = true, bool flicken = true, int faeden = 1)
    {
        // P12-1012: mit Vorrat je (Platte, Stadtteil) der Flicken des letzten Baus, wenn Boden und Decken des Stadtteils gleich sind
        var altFlicken = netzGleich is null ? null : vorrat?.Flicken;
        var neuFlicken = new Dictionary<((int, Vector3), int), (Ergebnis? Flicken, double Flaeche)>();
        if (vorrat is not null)
        {
            vorrat.Flicken = neuFlicken;
        }
        var gruppen = new Dictionary<(int Y, Vector3 F), List<Dreieck>>();
        for (var t = 0; t < ix.Length; t += 3)
        {
            int a = (int)ix[t], b = (int)ix[t + 1], c = (int)ix[t + 2];
            if (IstFlach(e, a, b, c, -0.0005f, BodenY + 0.0005f, out var y) && Farbe(e, a) == Farbe(e, b) && Farbe(e, a) == Farbe(e, c))
            {
                var schluessel = ((int)MathF.Round(y * 2000f), Farbe(e, a));
                if (!gruppen.TryGetValue(schluessel, out var l))
                {
                    gruppen[schluessel] = l = [];
                }
                l.Add(Neu(e, a, b, c, y));
            }
        }
        if (gruppen.Count == 0)
        {
            return;
        }
        // nur die oberste Platte (die untere liegt in der Stadt ganz darunter und entfaellt dort, BodenSchneiden)
        var oben = gruppen.Keys.Max(k => k.Y);
        foreach (var ((_, farbe), liste) in gruppen.Where(g => g.Key.Y == oben))
        {
            var y = liste[0].Y;
            var gitter = new Gitter(liste);
            // S 0.84.0 (GU-45j, Aenderung unter 0,4 s): jeder Stadtteil fuer sich, daher gleichzeitig; zusammengesetzt in ihrer Reihenfolge
            var jeNetz = flicken ? deckenJeNetz.OrderBy(x => x.Key).ToArray() : [];
            var stuecke = new (Ergebnis? Flicken, double Flaeche)[jeNetz.Length];
            Parallel.For(0, jeNetz.Length, new ParallelOptions { MaxDegreeOfParallelism = faeden }, i =>
            {
                var (netz, decken) = jeNetz[i];
                if (altFlicken is not null && netzGleich!(netz) && altFlicken.TryGetValue(((oben, farbe), netz), out var schon))
                {
                    stuecke[i] = schon;
                    return;
                }
                var unter = new HashSet<Dreieck>();
                foreach (var d in decken)
                {
                    unter.UnionWith(gitter.Ueber(d, _ => true));
                }
                if (unter.Count == 0)
                {
                    return;
                }
                var o = new Ausgabe();
                var neu = o.Schnitt([.. unter], decken, y, farbe);
                if (neu.Count == 0)
                {
                    return;
                }
                var (fe, fi) = o.Fertig();
                stuecke[i] = (new Ergebnis(netz, fe, fi), neu.Sum(q => Math.Abs((double)Flaeche(q.A, q.B, q.C)) / 2));
            });
            for (var i = 0; i < jeNetz.Length; i++)
            {
                neuFlicken[((oben, farbe), jeNetz[i].Key)] = stuecke[i];
                if (stuecke[i].Flicken is { } flick)
                {
                    zaehlung.Flicken.Add(flick);
                    zaehlung.FlickenFlaeche += stuecke[i].Flaeche;
                }
            }
            if (vorrat is { Pruefen: false })
            {
                // P12-1012: die Flaeche des Lochs dient nur der Pruefzeile "Bodenflicken" (Oeffnen rechnet sie)
                zaehlung.LochFlaeche = double.NaN;
                continue;
            }
            if (!ganz)
            {
                // GU-15 Schritt 3: Pruefwerte spaeter (BodenPruefwerte)
                continue;
            }
            // Loch = Flaeche der Platte minus Flaeche der Platte nach dem Schneiden mit allen Decken (gleiche Rechnung wie
            // BodenSchneiden, ohne die untere Platte)
            // P12-1015: dieselbe Platte ueber die Naehte der Stadtteile hinweg geschnitten (Vergleich mit der Summe der Stuecke je Stadtteil)
            // P12-1042: wie BodenSchneiden auch ohne die inneren Zellen des Gelaendes (das Loch unter dem Hang braucht keinen Flicken,
            // das Gelaende liegt im Boden-Netz und ist immer geladen)
            // A 1.67.1 (GU-45j Teil 2b): in Bloecken statt als ein Stueck, siehe PruefBlock
            var alle = new Gitter([.. deckenJeNetz.Values.SelectMany(x => x)]);
            var (hang, _) = HangDecken(e, ix);
            var (restFlaeche, ganzFlaeche) = PlatteInBloecken(liste, alle, HangAltFuerProbe ? [] : hang);
            zaehlung.LochFlaeche += liste.Sum(d => Math.Abs((double)Flaeche(d.P0, d.P1, d.P2)) / 2) - restFlaeche;
            zaehlung.BodenGanzFlaeche = (double.IsNaN(zaehlung.BodenGanzFlaeche) ? 0 : zaehlung.BodenGanzFlaeche) + ganzFlaeche;
        }
    }

    /// <summary>
    /// Kantenlaenge eines Blocks der Pruefwerte (Felder). A 1.67.1 (Weisung GU-45j Teil 2b): die ganze Platte in einem Stueck zu
    /// schneiden hielt bei der Testkarte (256 x 256) sehr viele kleine verkettete Objekte gleichzeitig am Leben; jede
    /// Speicherbereinigung musste sie umkopieren und hielt dabei das Bild an (gemessen bis 377 ms Pause, Einzelbild 533 ms). Je Block
    /// lebt nur, was der Block braucht. Die Grenzen der Bloecke liegen immer mitten in einem Stadtteil (halbe Stadtteil-Breite
    /// versetzt): jede Naht zwischen Stadtteilen liegt innen in einem Block und wird dort am Stueck gerechnet.
    /// </summary>
    private const float PruefBlock = Stadtteile.Groesse;

    /// <summary>Flaeche der Platte <paramref name="liste"/> minus aller Decken und minus Decken und <paramref name="hang"/>, Block
    /// fuer Block (<see cref="PruefBlock"/>): Platte ohne Decken = Vereinigung beider minus Vereinigung der Decken.</summary>
    private static (double OhneDecken, double OhneHang) PlatteInBloecken(List<Dreieck> liste, Gitter alle, List<Dreieck> hang)
    {
        var min = liste.Aggregate(new Vector2(float.MaxValue), (m, d) => Vector2.Min(m, d.Min));
        var max = liste.Aggregate(new Vector2(float.MinValue), (m, d) => Vector2.Max(m, d.Max));
        const float versatz = Stadtteile.Groesse / 2;
        double ohneDecken = 0, ohneHang = 0;
        for (var bz = MathF.Floor((min.Y - versatz) / PruefBlock); (bz * PruefBlock) + versatz < max.Y; bz++)
        {
            for (var bx = MathF.Floor((min.X - versatz) / PruefBlock); (bx * PruefBlock) + versatz < max.X; bx++)
            {
                var von = new Vector2((bx * PruefBlock) + versatz, (bz * PruefBlock) + versatz);
                var bis = von + new Vector2(PruefBlock);
                bool Hier(Dreieck d) => d.Max.X > von.X && d.Min.X < bis.X && d.Max.Y > von.Y && d.Min.Y < bis.Y;
                var platte = liste.Where(Hier).ToList();
                if (platte.Count == 0)
                {
                    continue;
                }
                var decken = alle.Ueber(new Dreieck(0, 0, 0, 0, von, bis, bis, von, bis), _ => true);
                var ohne = FlaecheVereint([.. platte, .. decken], von, bis) - FlaecheVereint(decken, von, bis);
                ohneDecken += ohne;
                var hangHier = hang.Where(Hier).ToList();
                ohneHang += hangHier.Count == 0 ? ohne
                    : FlaecheVereint([.. platte, .. decken, .. hangHier], von, bis) - FlaecheVereint([.. decken, .. hangHier], von, bis);
            }
        }
        return (ohneDecken, ohneHang);
    }

    /// <summary>
    /// Flaeche der Vereinigung von Dreiecken im Rechteck, genau gerechnet und ohne Zerlegung in neue Dreiecke: senkrechte Streifen
    /// zwischen allen Ecken und Kreuzungen der Kanten; in einem Streifen kreuzt sich nichts, die belegte Laenge ist dort linear und
    /// ihr Wert in der Mitte mal der Breite die Flaeche.
    /// </summary>
    internal static double FlaecheVereint(List<Dreieck> dreiecke, Vector2 von, Vector2 bis)
    {
        var n = dreiecke.Count;
        if (n == 0)
        {
            return 0;
        }
        // Kanten (links nach rechts); senkrechte Kanten braucht die Laenge in der Mitte eines Streifens nicht
        var kanten = new List<(double X0, double Y0, double X1, double Y1)>(n * 3);
        var schnitte = new List<double> { von.X, bis.X };
        void Stelle(double x)
        {
            if (x > von.X && x < bis.X)
            {
                schnitte.Add(x);
            }
        }
        foreach (var d in dreiecke)
        {
            foreach (var (a, b) in ((Vector2, Vector2)[])[(d.P0, d.P1), (d.P1, d.P2), (d.P2, d.P0)])
            {
                Stelle(a.X);
                if (a.X != b.X)
                {
                    kanten.Add(a.X < b.X ? (a.X, a.Y, b.X, b.Y) : (b.X, b.Y, a.X, a.Y));
                }
            }
        }
        // Rand oben und unten: dort knickt die auf das Rechteck begrenzte Laenge
        kanten.Add((von.X, von.Y, bis.X, von.Y));
        kanten.Add((von.X, bis.Y, bis.X, bis.Y));
        kanten.Sort((a, b) => a.X0.CompareTo(b.X0));
        for (var i = 0; i < kanten.Count; i++)
        {
            var a = kanten[i];
            var sa = (a.Y1 - a.Y0) / (a.X1 - a.X0);
            for (var k = i + 1; k < kanten.Count && kanten[k].X0 < a.X1; k++)
            {
                var b = kanten[k];
                var sb = (b.Y1 - b.Y0) / (b.X1 - b.X0);
                double l = b.X0, r = Math.Min(a.X1, b.X1);
                var dl = a.Y0 + (sa * (l - a.X0)) - b.Y0;
                var dr = a.Y0 + (sa * (r - a.X0)) - (b.Y0 + (sb * (r - b.X0)));
                if ((dl > 0 && dr < 0) || (dl < 0 && dr > 0))
                {
                    Stelle(l + ((r - l) * dl / (dl - dr)));
                }
            }
        }
        schnitte.Sort();
        var sortiert = dreiecke.OrderBy(d => d.Min.X).ToArray();
        var aktiv = new List<Dreieck>();
        var spannen = new List<(double Von, double Bis)>();
        var naechstes = 0;
        double summe = 0;
        for (var s = 0; s + 1 < schnitte.Count; s++)
        {
            double x0 = schnitte[s], x1 = schnitte[s + 1];
            if (x1 <= x0)
            {
                continue;
            }
            var x = (x0 + x1) / 2;
            while (naechstes < sortiert.Length && sortiert[naechstes].Min.X < x)
            {
                aktiv.Add(sortiert[naechstes++]);
            }
            aktiv.RemoveAll(d => d.Max.X <= x);
            spannen.Clear();
            foreach (var d in aktiv)
            {
                double u = double.MaxValue, o = double.MinValue;
                void Kante(Vector2 a, Vector2 b)
                {
                    if ((a.X < x) != (b.X < x))
                    {
                        var y = a.Y + (((double)b.Y - a.Y) * (x - a.X) / ((double)b.X - a.X));
                        u = Math.Min(u, y);
                        o = Math.Max(o, y);
                    }
                }
                Kante(d.P0, d.P1);
                Kante(d.P1, d.P2);
                Kante(d.P2, d.P0);
                u = Math.Max(u, von.Y);
                o = Math.Min(o, bis.Y);
                if (o > u)
                {
                    spannen.Add((u, o));
                }
            }
            spannen.Sort();
            double laenge = 0, ende = double.MinValue;
            foreach (var (u, o) in spannen)
            {
                if (o > ende)
                {
                    laenge += o - Math.Max(u, ende);
                    ende = o;
                }
            }
            summe += laenge * (x1 - x0);
        }
        return summe;
    }

    /// <summary>Ein Stadtteil: Schichten im Absenk-Band verlieren, was hoehere Schichten bedecken, und kommen auf den Boden
    /// (Gehweg eine Bordsteinhoehe hoeher, mit Kante); Rand- und Seitenflaechen der Schichten fallen weg; alles andere bleibt.</summary>
    private static (float[] Ecken, uint[] Indizes) StadtteilSchneiden(float[] e, uint[] ix, Gitter decken, Schichten? stellen, Zaehlung zaehlung,
        List<(Vector2 Fuss, float Unten)> fuesse, Modelle? herkunft, Modelle? modelle, SchnittVorrat? schnitte = null, FlaechenVorrat? flaechen = null)
    {
        var o = new Ausgabe(stellen?.Rampe) { Vorrat = schnitte };
        // P12-1049: was die Schleife an Flaechen anhaengt (A), erst nach der Schleife in derselben Reihenfolge (die Schleife selbst haengt
        // nichts an); so kann A mit gleichen Flaechen und gleicher Umgebung aus dem Vorrat kommen
        var flaechenSchritte = new List<Action>();
        var rest = new List<int>();
        var gehweg = new List<(Vector2 A, Vector2 B, Vector2 C, Vector3 Farbe)>();
        var belag = stellen is { Rampe.Da: true } ? BelagHoehen(e, ix, decken) : [];
        float RampenAlt(Dreieck d, float y) => stellen is { Rampe.Da: true } ? Rampenhoehe(y, Mitte2(d), belag) : y;
        // Gruppen gleicher Schicht (Hoehe) und gleicher Farbe werden als Ganzes geschnitten (weniger Dreiecke als je Dreieck)
        var gruppen = new Dictionary<(int Y, Vector3 F, bool Schraeg), List<Dreieck>>();
        // GP-72: alle Stuecke, die auf Gehweghoehe kommen (Gehweg, Fusswege, Tuerwege; abseits der Rampe), als eine Flaeche
        // geschnitten: an Stoessen keine eigene Schnittkante je Schicht mehr (dort lag vorher ein feiner Spalt mit Kante darin)
        var vereint = stellen is not null && !StossAltFuerProbe ? new List<Dreieck>() : null;
        var vereintFarbe = Vector3.Zero;
        bool Vereinen(Dreieck d, Vector3 farbe)
        {
            if (vereint is null || stellen!.Rampe.Nahe(d.Min, d.Max))
            {
                return false;
            }
            vereint.Add(d);
            vereintFarbe = farbe;
            return true;
        }
        for (var t = 0; t < ix.Length; t += 3)
        {
            int a = (int)ix[t], b = (int)ix[t + 1], c = (int)ix[t + 2];
            var ya = e[(a * Z) + 1];
            var yb = e[(b * Z) + 1];
            var yc = e[(c * Z) + 1];
            var ymax = Math.Max(ya, Math.Max(yb, yc));
            var ymin = Math.Min(ya, Math.Min(yb, yc));
            var oben = e[(a * Z) + 4] > 0.9f;
            // A 1.57.1: Dreieck eines Modells im Band (Zaehlung auch in der Gegenprobe, dort mit "geschnitten")
            var imBand = ymax <= AbsenkenBis && ymin >= -0.0025f;
            var modell = imBand && modelle is not null && stellen is not null ? modelle.Name(e, a, b, c) : null;
            if (modell is not null)
            {
                zaehlung.ModellBand++;
                if (herkunft is not null)
                {
                    rest.Add(t);
                    continue;
                }
                if ((oben && ymin >= DeckeVon && ymax - ymin < 0.0005f) || (oben && ymin >= StadtSzene.Hoehe.Park - 0.0005f && ymax - ymin >= 0.0005f)
                    || (!oben && ymax > StadtSzene.Hoehe.Park + 0.0005f && !Bleibt(ymax) && !(stellen?.Rampe.Abstand(Mitte(e, a, b, c)) < 0.01f)))
                {
                    zaehlung.ModellGeschnitten++;
                    zaehlung.GeschnittenJeModell[modell] = zaehlung.GeschnittenJeModell.GetValueOrDefault(modell) + 1;
                }
            }
            if (oben && ymin >= DeckeVon && ymax <= AbsenkenBis && ymax - ymin < 0.0005f)
            {
                // flache Schichten: im Absenk-Band (Weg bis Uebergang) auf den Boden, darunter (Park, Ufer, Wasser, Gleisbett)
                // auf ihrer Hoehe; beide verlieren, was hoehere Schichten bedecken (sonst laege z. B. ein Park ueber dem
                // abgesenkten Weg)
                var d = Neu(e, a, b, c, ymax);
                var fa = Farbe(e, a);
                if (fa == Farbe(e, b) && fa == Farbe(e, c))
                {
                    var schluessel = ((int)MathF.Round(ymax * 2000f), fa, ymax - ymin > 1e-5f);
                    if (!gruppen.TryGetValue(schluessel, out var l))
                    {
                        gruppen[schluessel] = l = [];
                    }
                    l.Add(d);
                    continue;
                }
                var istGehweg = Math.Abs(ymax - GehwegY) < 0.0005f || WegHoch(ymax, fa, ymax - ymin > 1e-5f);
                if (istGehweg && Vereinen(d, fa))
                {
                    continue;
                }
                flaechenSchritte.Add(() =>
                {
                    o.Alt = RampenAlt(d, ymax);
                    var stuecke = o.Minus(e, d, decken.Ueber(d, h => h.Y > ymax + 0.0005f), istGehweg || stellen?.Sockel(d) == true ? BodenY + Bordstein : Ziel(ymax, fa));
                    if (istGehweg)
                    {
                        gehweg.AddRange(stuecke.Select(s => (s.A, s.B, s.C, fa)));
                    }
                });
            }
            else if (oben && ymin >= StadtSzene.Hoehe.Park - 0.0005f && ymax <= AbsenkenBis && ymax - ymin >= 0.0005f)
            {
                // Tuerweg (steigt von der Tuer zum Gehweg an): eben auf den Boden
                var d = Neu(e, a, b, c, ymax);
                var hoch = WegHoch(ymax, Farbe(e, a), true);
                if (hoch && Vereinen(d, Farbe(e, a)))
                {
                    continue;
                }
                var fa = Farbe(e, a);
                flaechenSchritte.Add(() =>
                {
                    o.Alt = RampenAlt(d, ymax);
                    var stuecke = o.Minus(e, d, decken.Ueber(d, h => h.Y > ymax + 0.0005f), hoch ? BodenY + Bordstein : BodenY);
                    if (hoch)
                    {
                        gehweg.AddRange(stuecke.Select(s => (s.A, s.B, s.C, fa)));
                    }
                });
            }
            else if (!oben && ymax <= AbsenkenBis && ymin >= -0.0025f && ymax > StadtSzene.Hoehe.Park + 0.0005f && !Bleibt(ymax)
                && !(stellen?.Rampe.Abstand(Mitte(e, a, b, c)) < 0.01f))
            {
                // Seiten- und Randflaechen der Schichten (Kanten zwischen Boden und Schicht): entfallen, die Schichten liegen jetzt flach
            }
            else if (stellen is { Rampe.Da: true } && !oben && ymin >= StadtSzene.Hoehe.Gleisbett - 0.0005f
                && Math.Abs(ymax - StadtSzene.Hoehe.Uebergang) < 0.0005f && stellen.Rampe.Abstand(Mitte(e, a, b, c)) < 0.01f)
            {
                // GP-36 R1/R2: Seitenflaechen des Belags eines Bahnuebergangs: Oberkante auf die neue Hoehe des Belags (wie die
                // Strasse bzw. der Weg, die ueber ihn fuehren), sonst stuende die Kante ueber Strasse und Gehweg
                var neu = Rampenhoehe(ymax, Mitte(e, a, b, c), belag);
                flaechenSchritte.Add(() => o.KopieOben(e, a, b, c, ymax, neu));
            }
            else if (stellen is null)
            {
                // Gegenprobe ohne Absenken: gleiche Reihenfolge wie der Entwurf (Netze bytegleich mit dem Ausleser)
                flaechenSchritte.Add(() => o.Kopie(e, a, b, c));
            }
            else
            {
                rest.Add(t);
            }
        }
        // P12-1049: Eingabe des Flaechen-Teils = alle Werte der Ecken jedes Dreiecks, das kein Ding ist, in ihrer Reihenfolge
        FlaechenStueck? ausVorrat = null;
        byte[]? flaechenEingabe = null;
        if (flaechen is not null)
        {
            var ein = new List<float>();
            var r = 0;
            for (var t = 0; t < ix.Length; t += 3)
            {
                if (r < rest.Count && rest[r] == t)
                {
                    r++;
                    continue;
                }
                for (var k = 0; k < 3; k++)
                {
                    ein.AddRange(e.AsSpan((int)ix[t + k] * Z, Z));
                }
            }
            flaechenEingabe = [.. MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(ein))];
            if (flaechen.Alt is { } alt && (FlaechenVorrat.FalschFuerProbe || alt.Eingabe.AsSpan().SequenceEqual(flaechenEingabe)))
            {
                ausVorrat = alt;
            }
        }
        var markeA = o.Marke;
        if (ausVorrat is not null)
        {
            o.Anhaengen(ausVorrat.A);
            schnitte?.AlleBehalten();
        }
        else
        {
            foreach (var schritt in flaechenSchritte)
            {
                schritt();
            }
        }
        var blockA = ausVorrat?.A ?? (flaechen is null ? null : o.Block(markeA));
        // GP-33: alles andere (Dinge) kommt unveraendert dazu, was auf einer abgesenkten Schicht steht mit ihr herunter
        Stellen(o, e, ix, rest, stellen, zaehlung, fuesse);
        if (ausVorrat is not null)
        {
            o.Anhaengen(ausVorrat.C);
            flaechen!.Neu = ausVorrat;
            flaechen.Uebernommen = true;
            return o.Fertig();
        }
        var markeC = o.Marke;
        foreach (var ((_, farbe, schraeg), gruppe) in gruppen)
        {
            var liste = gruppe;
            var y = liste[0].Y;
            var istGehweg = Math.Abs(y - GehwegY) < 0.0005f || WegHoch(y, farbe, schraeg);
            var ziel = istGehweg ? BodenY + Bordstein : Ziel(y, farbe);
            if (istGehweg && vereint is not null)
            {
                liste = [.. liste.Where(d => !Vereinen(d, farbe))];
                if (liste.Count == 0)
                {
                    continue;
                }
            }
            // GP-76: Sockel einer Gruppe kommen auf Gehweghoehe, der Rest wie bisher
            var teile = !istGehweg && stellen is not null && liste.Any(stellen.Sockel)
                ? [([.. liste.Where(stellen.Sockel)], BodenY + Bordstein), ([.. liste.Where(d => !stellen.Sockel(d))], ziel)]
                : new List<(List<Dreieck> Liste, float Ziel)> { (liste, ziel) };
            foreach (var (teil, teilZiel) in teile)
            {
                if (teil.Count == 0)
                {
                    continue;
                }
                var ueber = new HashSet<Dreieck>();
                foreach (var d in teil)
                {
                    ueber.UnionWith(decken.Ueber(d, h => h.Y > y + 0.0005f));
                }
                o.Alt = RampenAlt(teil[0], y);
                var stuecke = o.MinusGruppe(teil, [.. ueber], teilZiel, farbe);
                if (istGehweg)
                {
                    gehweg.AddRange(stuecke.Select(s => (s.A, s.B, s.C, farbe)));
                }
            }
        }
        if (vereint is { Count: > 0 })
        {
            // jedes Stueck verliert, was hoehere Schichten bedecken, ausser den anderen Stuecken auf Gehweghoehe (die gehoeren
            // jetzt zur selben Flaeche)
            var ueber = new HashSet<Dreieck>();
            foreach (var d in vereint)
            {
                ueber.UnionWith(decken.Ueber(d, h => h.Y > d.Y + 0.0005f && !stellen!.AufGehweghoehe(h)));
            }
            o.Alt = float.NaN;
            var stuecke = o.MinusGruppe(vereint, [.. ueber], BodenY + Bordstein, vereintFarbe);
            gehweg.AddRange(stuecke.Select(s => (s.A, s.B, s.C, vereintFarbe)));
        }
        o.Alt = float.NaN;
        zaehlung.GehwegFarben.UnionWith(gehweg.Select(g => g.Farbe));
        BordsteinKanten(o, gehweg, stellen?.Rampe, stellen);
        if (flaechen is not null)
        {
            flaechen.Neu = new FlaechenStueck(flaechenEingabe!, blockA!, o.Block(markeC));
        }
        return o.Fertig();
    }

    private static Vector2 Mitte2(Dreieck d) => (d.P0 + d.P1 + d.P2) / 3f;

    /// <summary>
    /// GP-36 (R1, R3): Hoehe, auf die eine Schicht an der Rampe vor dem Bahnuebergang zurueckkehrt. Markierungen (Mittellinie,
    /// Zebra, Haltelinien; alle auf Hoehe.Mittellinie) liegen auf der Strasse und folgen ihrer Rampe (vorher stiegen sie steiler als
    /// die Strasse: schief/versetzt); der Belag des Bahnuebergangs liegt auf der Hoehe der Strasse bzw. des Wegs, der ueber ihn
    /// fuehrt (vorher 0,012 bzw. 0,024 hoeher: Kante an den Ecken und dunkle Seitenflaeche). Alles andere: alte Hoehe.
    /// </summary>
    private static float Rampenhoehe(float y, Vector2 mitte, List<(Vector2 Min, Vector2 Max, float Hoehe)> belag)
    {
        if (Math.Abs(y - StadtSzene.Hoehe.Mittellinie) < 0.0005f)
        {
            return StadtSzene.Hoehe.Strasse;
        }
        if (Math.Abs(y - StadtSzene.Hoehe.Uebergang) >= 0.0005f)
        {
            return y;
        }
        foreach (var (min, max, hoehe) in belag)
        {
            if (mitte.X >= min.X - 0.002f && mitte.X <= max.X + 0.002f && mitte.Y >= min.Y - 0.002f && mitte.Y <= max.Y + 0.002f)
            {
                return hoehe;
            }
        }
        return StadtSzene.Hoehe.Strasse;
    }

    /// <summary>Belag-Dreiecke der Bahnuebergaenge eines Stadtteils mit der Hoehe des Wegs darunter: Strasse, wenn eine Strasse
    /// unter dem Belag weiterlaeuft, sonst Fussweg.</summary>
    private static List<(Vector2 Min, Vector2 Max, float Hoehe)> BelagHoehen(float[] e, uint[] ix, Gitter decken)
    {
        var aus = new List<(Vector2, Vector2, float)>();
        foreach (var d in Flache(e, ix, StadtSzene.Hoehe.Uebergang - 0.0005f, StadtSzene.Hoehe.Uebergang + 0.0005f))
        {
            var strasse = decken.Ueber(d, h => Math.Abs(h.Y - StadtSzene.Hoehe.Strasse) < 0.0005f).Count > 0;
            aus.Add((d.Min, d.Max, strasse ? StadtSzene.Hoehe.Strasse : StadtSzene.Hoehe.Weg));
        }
        return aus;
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
        var eckeZu = new int[e.Length / Z];
        Array.Fill(eckeZu, -1);
        for (var i = 0; i < n; i++)
        {
            for (var k = 0; k < 3; k++)
            {
                var ecke = ix[rest[i] + k];
                if (eckeZu[ecke] >= 0)
                {
                    Verbinde(i, eckeZu[ecke]);
                }
                else
                {
                    eckeZu[ecke] = i;
                }
            }
        }
        // 2. Teile, deren Huellquader sich beruehren (Mast und Leuchtenkopf, Haeuschen und Dach), gehoeren zusammen: einmal
        //    nach Min.X sortiert durchgehen (jedes Teil nur mit denen, die in X ueberlappen)
        // S 0.84.0 (GU-45j): Felder je Wurzel und die Reihenfolge, in der die Wurzeln zuerst vorkommen (statt Mengen mit Streuwert)
        var (kastenMin, kastenMax, folge) = Kaesten(e, ix, rest, Wurzel);
        var nachX = folge.OrderBy(w => kastenMin[w].X).ToArray();
        var minX = new float[nachX.Length];
        for (var i = 0; i < nachX.Length; i++)
        {
            minX[i] = kastenMin[nachX[i]].X;
        }
        const float rand = 0.0005f;
        for (var i = 0; i < nachX.Length; i++)
        {
            var wa = nachX[i];
            var (ami, ama) = (kastenMin[wa], kastenMax[wa]);
            for (var j = i + 1; j < nachX.Length && minX[j] <= ama.X + rand; j++)
            {
                var wb = nachX[j];
                ref readonly var bmi = ref kastenMin[wb];
                ref readonly var bma = ref kastenMax[wb];
                // nur ein schwebendes Teil (Unterkante ueber allen Schichten) haengt sich an das, was es beruehrt; zwei Teile mit
                // eigenem Fuss bleiben getrennt (sonst zoege z. B. ein Gleis die Laterne daneben mit, Fund 08.12.)
                if (ami.Z <= bma.Z + rand && ama.Z >= bmi.Z - rand && ami.Y <= bma.Y + rand && ama.Y >= bmi.Y - rand
                    && (ami.Y > DeckeBis + 0.0015f || bmi.Y > DeckeBis + 0.0015f))
                {
                    Verbinde(wa, wb);
                }
            }
        }
        // Huellquader der verbundenen Gruppen
        foreach (var w in folge)
        {
            var g = Wurzel(w);
            if (g != w)
            {
                kastenMin[g] = Vector3.Min(kastenMin[g], kastenMin[w]);
                kastenMax[g] = Vector3.Max(kastenMax[g], kastenMax[w]);
            }
        }
        // 3. Fuss je Gruppe (Mitte der Ecken in den untersten 3 mm), Versatz aus der Schicht darunter
        var fussSumme = new Dictionary<int, (Vector2 Summe, int Zahl)>();
        for (var i = 0; i < n; i++)
        {
            var w = Wurzel(i);
            var unten = kastenMin[w].Y;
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
            var dy = stellen.Versatz(fuss, kastenMin[w].Y);
            if (dy == 0f && kastenMin[w].Y < DeckeVon && stellen.Oben(fuss, kastenMax[w].Y + 0.003f) is { } deckel
                && deckel.Alt >= kastenMax[w].Y - 0.0005f && deckel.Neu < deckel.Alt)
            {
                // GP-34: Ding auf dem Boden, das heute ganz unter einer Schicht verschwindet (Sockel des Andreaskreuzes unter dem
                // Gehweg): sinkt mit der Schicht, damit es auch nach dem Absenken und an der Rampe darunter bleibt
                dy = deckel.Neu - deckel.Alt;
            }
            var schichtAlt = liste is null ? 0f : stellen.Oben(fuss)?.Alt ?? -1f;
            liste?.Append(System.FormattableString.Invariant($"{fuss.X:0.###} {fuss.Y:0.###} {kastenMin[w].Y:0.####} {kastenMax[w].Y:0.###} {kastenMin[w].X:0.##} {kastenMin[w].Z:0.##} {kastenMax[w].X:0.##} {kastenMax[w].Z:0.##} {dy:0.####} {schichtAlt:0.####}\n"));
            fuesse.Add((fuss, kastenMin[w].Y + dy));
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

    /// <summary>A 1.57.1 Gegenprobe (Sammelliste 561): Schere wie bis A 1.57.0 nur nach Hoehe (Modellteile im Band werden
    /// geschnitten); die Pruefzeile "Modelle" muss dann geschnittene Dreiecke zeigen. Nur fuer die Gegenprobe.</summary>
    public static bool HerkunftAltFuerProbe;

    /// <summary>
    /// A 1.57.1 (Sammelliste 561): Herkunft der Dreiecke. Alle Dreiecke der Modelle der Stadt (Stuecke draussen, gesetzt wie
    /// StadtSzene sie ins feste Netz legt: <see cref="StadtSzene.ZeichenAn"/> an <c>Stuecke[i].Lage</c>, gleiche Rechnung der
    /// Ecken wie <c>Netz.Hinzu</c>), soweit sie im Hoehenband der Schichten liegen. Ein Dreieck eines Stadtteils gehoert zu einem
    /// Modell, wenn seine drei Ecken genau (bitgleich, Reihenfolge egal) einem solchen Dreieck gleichen.
    /// </summary>
    public sealed class Modelle
    {
        private readonly Dictionary<(Vector3, Vector3, Vector3), int> _dreiecke = [];
        private readonly List<string> _namen = [];

        /// <summary>So viele Dreiecke im Band (fuer das Protokoll).</summary>
        public int Anzahl => _dreiecke.Count;

        public static Modelle Aus(StadtSzene szene)
        {
            var m = new Modelle();
            var nummer = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < szene.Stuecke.Count; i++)
            {
                if (szene.ZeichenAn(i) is not { } modell)
                {
                    continue;
                }
                var lage = szene.Stuecke[i].Lage;
                var ecken = modell.Ecken;
                for (var d = 0; d < modell.Dreiecke; d++)
                {
                    var a = Vector3.Transform(new Vector3(ecken[d * 9], ecken[(d * 9) + 1], ecken[(d * 9) + 2]), lage);
                    var b = Vector3.Transform(new Vector3(ecken[(d * 9) + 3], ecken[(d * 9) + 4], ecken[(d * 9) + 5]), lage);
                    var c = Vector3.Transform(new Vector3(ecken[(d * 9) + 6], ecken[(d * 9) + 7], ecken[(d * 9) + 8]), lage);
                    if (MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) > AbsenkenBis + 0.001f || MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) < -0.01f)
                    {
                        continue;
                    }
                    if (!nummer.TryGetValue(modell.Name, out var nr))
                    {
                        nummer[modell.Name] = nr = m._namen.Count;
                        m._namen.Add(modell.Name);
                    }
                    m._dreiecke.TryAdd(Schluessel(a, b, c), nr);
                }
            }
            m.FestDazu(szene);
            return m;
        }

        /// <summary>
        /// A 1.67.1 (Sammelliste 617): auch die Fest-Deko aus Kaesten (Ostereier, Blumen, Raketen, Konfetti; <see cref="StadtSzene.Teile"/>
        /// ab <see cref="StadtSzene.FestTeileVon"/>) ist ein Ding, nie eine Schicht. Vorher lag die Oberseite eines Eier-Kastens zufaellig
        /// auf Gehweghoehe: sie galt als Gehweg und faerbte alle Gehwege ihres Stadtteils rosa oder orange.
        /// </summary>
        private void FestDazu(StadtSzene szene)
        {
            if (szene.FestTeileVon >= szene.Teile.Count)
            {
                return;
            }
            // dieselben Ecken wie im Netz der Stadt (Netz.Hinzu), nur ohne Farben
            var netz = Netz.Aus(szene.Teile.Skip(szene.FestTeileVon));
            var nr = _namen.Count;
            _namen.Add("fest-kasten");
            Vector3 P(uint i) => new(netz.Ecken[(int)i * Netz.Zahlen], netz.Ecken[((int)i * Netz.Zahlen) + 1], netz.Ecken[((int)i * Netz.Zahlen) + 2]);
            for (var t = 0; t < netz.Indizes.Count; t += 3)
            {
                var (a, b, c) = (P(netz.Indizes[t]), P(netz.Indizes[t + 1]), P(netz.Indizes[t + 2]));
                if (MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) <= AbsenkenBis + 0.001f && MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) >= -0.01f)
                {
                    _dreiecke.TryAdd(Schluessel(a, b, c), nr);
                }
            }
        }

        private static (Vector3, Vector3, Vector3) Schluessel(Vector3 a, Vector3 b, Vector3 c)
        {
            static bool Vor(Vector3 p, Vector3 q) => p.X < q.X || (p.X == q.X && (p.Y < q.Y || (p.Y == q.Y && p.Z < q.Z)));
            if (Vor(b, a))
            {
                (a, b) = (b, a);
            }
            if (Vor(c, b))
            {
                (b, c) = (c, b);
                if (Vor(b, a))
                {
                    (a, b) = (b, a);
                }
            }
            return (a, b, c);
        }

        private static Vector3 Punkt(float[] e, int i) => new(e[i * Z], e[(i * Z) + 1], e[(i * Z) + 2]);

        /// <summary>Name des Modells, zu dem das Dreieck (Ecken a, b, c des Netzes) gehoert, sonst null.</summary>
        public string? Name(float[] e, int a, int b, int c) =>
            _dreiecke.TryGetValue(Schluessel(Punkt(e, a), Punkt(e, b), Punkt(e, c)), out var nr) ? _namen[nr] : null;

        public bool Enthaelt(float[] e, int a, int b, int c) => _dreiecke.ContainsKey(Schluessel(Punkt(e, a), Punkt(e, b), Punkt(e, c)));
    }

    /// <summary>Nur zur Pruefung: Liste aller Dinge (Fuss, Hoehen, Kasten, Versatz) in diese Datei (GP_SCHERE_DINGE).</summary>
    private static readonly string? DingeDatei = Environment.GetEnvironmentVariable("GP_SCHERE_DINGE");
    private static readonly object DingeSperre = new();

    /// <summary>Huellquader je Wurzel (Feld an der Stelle der Wurzel) und die Wurzeln in der Reihenfolge ihres ersten Dreiecks.</summary>
    private static (Vector3[] Min, Vector3[] Max, List<int> Folge) Kaesten(float[] e, uint[] ix, List<int> rest, Func<int, int> wurzel)
    {
        var min = new Vector3[rest.Count];
        var max = new Vector3[rest.Count];
        var da = new bool[rest.Count];
        var folge = new List<int>();
        for (var i = 0; i < rest.Count; i++)
        {
            var w = wurzel(i);
            var (mi, ma) = Kasten(e, ix, rest[i]);
            if (da[w])
            {
                (min[w], max[w]) = (Vector3.Min(min[w], mi), Vector3.Max(max[w], ma));
            }
            else
            {
                (da[w], min[w], max[w]) = (true, mi, ma);
                folge.Add(w);
            }
        }
        return (min, max, folge);
    }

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
        // S 0.84.0 (GU-45j): 1 statt 2 Felder; gefragt wird immer an einem Punkt, das Ergebnis haengt nicht an der Groesse der Zelle
        private const float Zelle = 1f;
        // S 0.84.0 (GU-45j): die Zellen halten nur die Nummern in _alle (vorher je Zelle eine Kopie jedes Dreiecks)
        private readonly Dictionary<(int, int), List<int>> _zellen = [];
        private readonly (Dreieck D, float NeuY)[] _alle;

        public Rampe Rampe { get; }

        /// <summary>GP-72: Decken, die nach der Schere auf Gehweghoehe liegen (Gehweg, Pflaster-Wege).</summary>
        private readonly HashSet<Dreieck> _gehweghoehe = [];

        internal Schichten(List<(Dreieck D, float NeuY)> alle, Rampe rampe, HashSet<Dreieck>? sockel = null)
        {
            Rampe = rampe;
            _sockel = sockel ?? [];
            _alle = [.. alle];
            for (var nr = 0; nr < _alle.Length; nr++)
            {
                ref readonly var s = ref _alle[nr];
                if (Math.Abs(s.NeuY - (BodenY + Bordstein)) < 0.0005f && !_sockel.Contains(s.D))
                {
                    _gehweghoehe.Add(s.D);
                }
                for (var x = Zahl(s.D.Min.X); x <= Zahl(s.D.Max.X); x++)
                {
                    for (var y = Zahl(s.D.Min.Y); y <= Zahl(s.D.Max.Y); y++)
                    {
                        if (!_zellen.TryGetValue((x, y), out var l))
                        {
                            _zellen[(x, y)] = l = [];
                        }
                        l.Add(nr);
                    }
                }
            }
        }

        private static int Zahl(float v) => (int)MathF.Floor(v / Zelle);

        private readonly HashSet<Dreieck> _sockel;

        /// <summary>GP-76: ist diese Decke ein Sockel auf dem Gehweg (kommt auf Gehweghoehe, wird aus dem Gehweg ausgeschnitten)?</summary>
        internal bool Sockel(Dreieck d) => _sockel.Contains(d);

        /// <summary>GP-72: liegt diese Decke nach der Schere auf Gehweghoehe?</summary>
        internal bool AufGehweghoehe(Dreieck d) => _gehweghoehe.Contains(d);

        /// <summary>Oberste Schicht am Punkt (alte Hoehe hoechstens <paramref name="grenze"/>): alte und neue Hoehe (mit
        /// <paramref name="ohneRampe"/> die neue Hoehe ohne die Rampe vor dem Bahnuebergang).</summary>
        public (float Alt, float Neu)? Oben(Vector2 p, float grenze = float.MaxValue, bool ohneRampe = false)
        {
            if (!_zellen.TryGetValue((Zahl(p.X), Zahl(p.Y)), out var l))
            {
                return null;
            }
            (float, float)? beste = null;
            foreach (var nr in l)
            {
                ref readonly var e = ref _alle[nr];
                ref readonly var d = ref e.D;
                if (d.Y <= grenze && (beste is null || d.Y > beste.Value.Item1) && p.X >= d.Min.X && p.X <= d.Max.X && p.Y >= d.Min.Y && p.Y <= d.Max.Y
                    && Innen(p, d.P0, d.P1, d.P2))
                {
                    beste = (d.Y, ohneRampe ? e.NeuY : Rampe.Hoehe(p, e.NeuY, d.Y));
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

    /// <summary>GP-72 (Nico: Wege nicht sauber aneinander, weisser Strich wie eine Rinne am Bahnhof Talheim und am Weg vom
    /// Steg): Gegenprobe der Pruefung "Wege-Stoss", Bordsteinkanten wie bis A 1.55.4 (auch dort, wo daneben eine gleich hohe
    /// Flaeche weitergeht). Nur fuer die Gegenprobe.</summary>
    public static bool StossAltFuerProbe;

    /// <summary>Laenge der Stuecke, in denen eine Bordsteinkante auf eine gleich hohe Flaeche daneben geprueft wird.</summary>
    internal const float KantenStueck = 0.01f;

    /// <summary>So weit neben der Kante (nach aussen) wird nach der Flaeche daneben gesucht.</summary>
    internal const float KantenBlick = 0.01f;

    /// <summary>Senkrechte Kante entlang des Umrisses aller Gehweg-Stuecke (von der Bodenhoehe bis zur Gehweg-Oberkante).
    /// GP-72: nur dort, wo daneben keine gleich hohe Schicht weitergeht. Vorher stand die Kante auch an jedem Stoss zweier
    /// Wege (Fussweg an Gehweg, Tuerweg an Gehweg, Stadtteil-Grenze quer durch einen Weg): der Umriss je Stadtteil schliesst an
    /// Stoessen nicht ganz (Schnittkanten zweier Schichten treffen sich nicht genau) und hoert an der Stadtteil-Grenze auf; die
    /// Kante stand dann senkrecht mitten in der Flaeche und schien als Strich durch den Spalt der Naht. Statt der Kante liegt
    /// unter der Naht eine Fuge (Streifen eine Schicht tiefer), damit durch einen Riss nie der Himmel scheint.</summary>
    private static void BordsteinKanten(Ausgabe o, List<(Vector2 A, Vector2 B, Vector2 C, Vector3 Farbe)> gehweg, Rampe? rampe = null, Schichten? schichten = null)
    {
        if (gehweg.Count == 0)
        {
            return;
        }
        var tess = new Tess(TessVorrat.Einer);
        foreach (var (a, b, c, _) in gehweg)
        {
            var umlauf = Flaeche(a, b, c) > 0 ? new[] { a, b, c } : new[] { a, c, b };
            tess.AddContour([.. umlauf.Select(p => new ContourVertex(new Vec3(p.X, p.Y, 0)))], ContourOrientation.Original);
        }
        tess.Tessellate(WindingRule.Positive, ElementType.BoundaryContours);
        var farbe = gehweg[0].Farbe;
        var oben = BodenY + Bordstein;
        // Umlauf der Oberseiten (wie die Gehweg-Stuecke ausgegeben wurden), fuer die Fuge
        var oberseite = Math.Sign(Flaeche(gehweg[0].A, gehweg[0].B, gehweg[0].C));
        for (var k = 0; k < tess.ElementCount; k++)
        {
            int start = tess.Elements[k * 2], anzahl = tess.Elements[(k * 2) + 1];
            for (var i = 0; i < anzahl; i++)
            {
                var p = tess.Vertices[start + i].Position;
                var q = tess.Vertices[start + ((i + 1) % anzahl)].Position;
                var pa = new Vector2((float)p.X, (float)p.Y);
                var pb = new Vector2((float)q.X, (float)q.Y);
                var richtung = pb - pa;
                if (richtung.LengthSquared() < 1e-10f)
                {
                    continue;
                }
                // Umriss gegen den Uhrzeigersinn (Positive): aussen liegt rechts der Laufrichtung
                var n = Vector2.Normalize(new Vector2(richtung.Y, -richtung.X));
                if (schichten is not null && !StossAltFuerProbe)
                {
                    // GP-72: in kurzen Stuecken pruefen, ob aussen eine gleich hohe Schicht weitergeht (Stoss); dort statt der
                    // Kante eine Fuge. Zusammenhaengende Stuecke gleicher Art werden ein Viereck.
                    var zahl = Math.Max(1, (int)MathF.Ceiling(richtung.Length() / KantenStueck));
                    var lauf = 0;
                    var laufStoss = StossAussen(schichten, gehweg, pa + (richtung * (0.5f / zahl)), n, oben);
                    for (var s = 1; s <= zahl; s++)
                    {
                        var stoss = s < zahl && StossAussen(schichten, gehweg, pa + (richtung * ((s + 0.5f) / zahl)), n, oben);
                        if (s < zahl && stoss == laufStoss)
                        {
                            continue;
                        }
                        var qa = pa + (richtung * (lauf / (float)zahl));
                        var qb = pa + (richtung * (s / (float)zahl));
                        if (laufStoss)
                        {
                            Fuge(o, qa, qb, n, oben - StadtSzene.Hoehe.Schicht, farbe, oberseite, schichten, oben);
                        }
                        else
                        {
                            Kante(o, qa, qb, oben, n, farbe, rampe);
                        }
                        (lauf, laufStoss) = (s, stoss);
                    }
                    continue;
                }
                Kante(o, pa, pb, oben, n, farbe, rampe);
            }
        }
    }

    /// <summary>GP-72: geht aussen neben der Kante (Punkt <paramref name="m"/>, Richtung <paramref name="n"/>) eine Schicht auf
    /// derselben neuen Hoehe weiter (Gehweg, Pflaster-Weg)? Ohne Rampe gerechnet (die Kante folgt ihr erst in Ausgabe.Fertig).
    /// Zwei Abstaende: ein Splitter-Dreieck einer hoeheren Schicht (ohne Flaeche, beim Schneiden ausgelassen) liegt sonst genau
    /// auf dem ersten Punkt.</summary>
    internal static bool Stoss(Schichten schichten, Vector2 m, Vector2 n, float oben) =>
        (schichten.Oben(m + (n * KantenBlick), ohneRampe: true) is { } s && Math.Abs(s.Neu - oben) < 0.0005f)
        || (schichten.Oben(m + (n * KantenBlick * 2f), ohneRampe: true) is { } t && Math.Abs(t.Neu - oben) < 0.0005f);

    /// <summary>GP-72: <see cref="Stoss"/>, aber in einer spitzen Ecke (Schnee-Zwickel zwischen zwei Wegen) nicht: dort liegt der
    /// Punkt neben der Kante schon wieder auf dem eigenen Weg jenseits der Ecke, waehrend gleich neben der Kante Schnee liegt;
    /// ohne diese Pruefung fehlte dort ein Stueck Bordsteinkante (Loch in der Ecke, Fund bei der Bildpruefung). In einer Naht
    /// liegt gleich neben der Kante noch die gleich hohe Schicht.</summary>
    private static bool StossAussen(Schichten schichten, List<(Vector2 A, Vector2 B, Vector2 C, Vector3 Farbe)> gehweg, Vector2 m, Vector2 n, float oben) =>
        Stoss(schichten, m, n, oben)
        && (EckeAltFuerProbe || schichten.Oben(m + (n * EckBlick), ohneRampe: true) is { } s && Math.Abs(s.Neu - oben) < 0.0005f
            || (!InFlaeche(gehweg, m + (n * KantenBlick)) && !InFlaeche(gehweg, m + (n * KantenBlick * 2f))))
        && GleichMitRampe(schichten, m, n);

    /// <summary>GP-72: an einer Rampe (abgesenkter Gehweg an der Querung) bleibt die Kante, sobald die Schicht daneben mit der
    /// Rampe anders hoch liegt als die eigene (sonst Loch an der Stadtteil-Grenze neben einer Rampe, Fund der Pruefung "Luecke").</summary>
    private static bool GleichMitRampe(Schichten schichten, Vector2 m, Vector2 n)
    {
        if (!schichten.Rampe.Nahe(m - new Vector2(0.05f), m + new Vector2(0.05f)))
        {
            return true;
        }
        return schichten.Oben(m - (n * KantenBlick)) is { } innen
            && ((schichten.Oben(m + (n * KantenBlick)) is { } a && Math.Abs(a.Neu - innen.Neu) < 0.0005f)
                || (schichten.Oben(m + (n * KantenBlick * 2f)) is { } b && Math.Abs(b.Neu - innen.Neu) < 0.0005f));
    }

    /// <summary>Gegenprobe GP-76 (Pruefung "Luecke"): spitze Ecken wie im ersten Stand von GP-72 (ein Stueck Kante fehlt).</summary>
    public static bool EckeAltFuerProbe;

    /// <summary>GP-72: so dicht neben der Kante liegt in einer Naht (schmaler Riss zwischen zwei Stuecken) noch die gleich hohe
    /// Schicht, in einer spitzen Ecke dagegen schon Schnee oder Gras.</summary>
    private const float EckBlick = 0.002f;

    private static bool InFlaeche(List<(Vector2 A, Vector2 B, Vector2 C, Vector3 Farbe)> stuecke, Vector2 p)
    {
        foreach (var (a, b, c, _) in stuecke)
        {
            float d1 = Flaeche(a, b, p), d2 = Flaeche(b, c, p), d3 = Flaeche(c, a, p);
            const float e = 1e-9f;
            if ((d1 > e && d2 > e && d3 > e) || (d1 < -e && d2 < -e && d3 < -e))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Gegenprobe GP-76: Fuge wie im Stand 624fc0c (breiter, bis an die Enden; ragt an Ecken heraus).</summary>
    public static bool FugeAltFuerProbe;

    /// <summary>GP-76: halbe Breite der Fuge (der Riss einer Naht ist viel schmaler).</summary>
    private const float FugeBreite = 0.003f;

    /// <summary>GP-76: so weit endet die Fuge vor jedem Ende ihres Laufs (vor einer Ecke oder einer Kante).</summary>
    private const float FugeEnde = 0.006f;

    /// <summary>GP-72: Fuge unter einer Naht (Streifen <see cref="FugeBreite"/> zu beiden Seiten, eine Schicht unter der
    /// Oberkante), Umlauf wie die Oberseiten (<paramref name="umlauf"/>).</summary>
    private static void Fuge(Ausgabe o, Vector2 qa, Vector2 qb, Vector2 n, float y, Vector3 farbe, int umlauf, Schichten schichten, float oben)
    {
        // GP-76 (Fund W1): schmal und an den Enden eingerueckt, sonst ragt die Fuge an einer Ecke (Kachelgrenze trifft die
        // schraege Bordsteinkante) als heller Keil aus der Kante heraus
        var (breite, ende) = FugeAltFuerProbe ? (KantenBlick, 0f) : (FugeBreite, FugeEnde);
        var r = qb - qa;
        if (r.Length() <= 2f * ende)
        {
            return;
        }
        r = Vector2.Normalize(r);
        qa += r * ende;
        qb -= r * ende;
        if (!FugeAltFuerProbe)
        {
            // jede Ecke muss unter einer Gehweg-Flaeche liegen; sonst das Ende weiter einruecken (spitzer Winkel zur Kante)
            bool Gedeckt(Vector2 p) => schichten.Oben(p, ohneRampe: true) is { } h && Math.Abs(h.Neu - oben) < 0.0005f;
            while (Vector2.Dot(qb - qa, r) > ende && !(Gedeckt(qa - (n * breite)) && Gedeckt(qa + (n * breite))))
            {
                qa += r * ende;
            }
            while (Vector2.Dot(qb - qa, r) > ende && !(Gedeckt(qb - (n * breite)) && Gedeckt(qb + (n * breite))))
            {
                qb -= r * ende;
            }
            if (Vector2.Dot(qb - qa, r) <= ende)
            {
                return;
            }
        }
        Vector2 a = qa - (n * breite), b = qa + (n * breite), c = qb + (n * breite), d = qb - (n * breite);
        if (Math.Sign(Flaeche(a, b, c)) != umlauf)
        {
            (b, d) = (d, b);
        }
        o.Viereck(new Vector3(a.X, y, a.Y), new Vector3(b.X, y, b.Y), new Vector3(c.X, y, c.Y), new Vector3(d.X, y, d.Y), Vector3.UnitY, farbe);
    }

    /// <summary>Ein Stueck Bordsteinkante von <paramref name="pa"/> nach <paramref name="pb"/> (aussen in Richtung <paramref name="n"/>).</summary>
    private static void Kante(Ausgabe o, Vector2 pa, Vector2 pb, float oben, Vector2 n, Vector3 farbe, Rampe? rampe)
    {
        var richtung = pb - pa;
        if (richtung.LengthSquared() < 1e-10f)
        {
            return;
        }
        if (rampe is not null && rampe.Nahe(Vector2.Min(pa, pb), Vector2.Max(pa, pb)))
        {
            // GP-34: an der Rampe und im Gleisbereich in kurzen Stuecken, damit die
            // Oberkante der Rampe folgt (Ausgabe.Fertig hebt die Oberkante an)
            var stuecke = Math.Max(1, (int)MathF.Ceiling(richtung.Length() / Rampe.Raster));
            for (var s = 0; s < stuecke; s++)
            {
                var qa = pa + (richtung * (s / (float)stuecke));
                var qb = pa + (richtung * ((s + 1) / (float)stuecke));
                o.Kante(qa, qb, oben, new Vector3(n.X, 0, n.Y), farbe);
            }
            return;
        }
        o.Viereck(new Vector3(pa.X, BodenY, pa.Y), new Vector3(pb.X, BodenY, pb.Y), new Vector3(pb.X, oben, pb.Y), new Vector3(pa.X, oben, pa.Y),
            new Vector3(n.X, 0, n.Y), farbe);
    }

    /// <summary>Raster ueber die Decken (schnelle Suche der Decken ueber einem Dreieck).</summary>
    internal sealed class Gitter
    {
        private const float Zelle = 2f;
        // S 0.84.0 (GU-45j): die Zellen halten nur Nummern in Alle; gleiche Dreiecke haben dieselbe Nummer (die erste)
        private readonly Dictionary<(int, int), List<int>> _zellen = [];

        /// <summary>P12-1015: alle Dreiecke in ihrer Reihenfolge (Boden je Stadtteil nimmt je Stueck die in der Naehe seines Rechtecks).</summary>
        public readonly List<Dreieck> Alle;

        public Gitter(List<Dreieck> alle)
        {
            Alle = alle;
            var erste = new Dictionary<Dreieck, int>(alle.Count);
            for (var nr = 0; nr < alle.Count; nr++)
            {
                var d = alle[nr];
                if (!erste.TryAdd(d, nr))
                {
                    // schon da: jede Abfrage nimmt ein Dreieck nur einmal
                    continue;
                }
                for (var x = Zahl(d.Min.X); x <= Zahl(d.Max.X); x++)
                {
                    for (var y = Zahl(d.Min.Y); y <= Zahl(d.Max.Y); y++)
                    {
                        if (!_zellen.TryGetValue((x, y), out var l))
                        {
                            _zellen[(x, y)] = l = [];
                        }
                        l.Add(nr);
                    }
                }
            }
        }

        // je Faden: bei welcher Abfrage eine Nummer zuletzt genommen wurde (statt einer neuen Menge je Abfrage)
        [ThreadStatic]
        private static int[]? _genommen;

        [ThreadStatic]
        private static int _abfrage;

        private static int Zahl(float v) => (int)MathF.Floor(v / Zelle);

        public List<Dreieck> Ueber(Dreieck d, Func<Dreieck, bool> nimmt)
        {
            var treffer = new List<Dreieck>();
            if (_genommen is null || _genommen.Length < Alle.Count || _abfrage == int.MaxValue)
            {
                _genommen = new int[Math.Max(Alle.Count, 1024)];
                _abfrage = 0;
            }
            var (genommen, abfrage) = (_genommen, ++_abfrage);
            var alle = CollectionsMarshal.AsSpan(Alle);
            for (var x = Zahl(d.Min.X); x <= Zahl(d.Max.X); x++)
            {
                for (var y = Zahl(d.Min.Y); y <= Zahl(d.Max.Y); y++)
                {
                    if (!_zellen.TryGetValue((x, y), out var l))
                    {
                        continue;
                    }
                    foreach (var nr in l)
                    {
                        ref readonly var h = ref alle[nr];
                        if (genommen[nr] != abfrage && h.Max.X > d.Min.X && h.Min.X < d.Max.X && h.Max.Y > d.Min.Y && h.Min.Y < d.Max.Y && nimmt(h))
                        {
                            genommen[nr] = abfrage;
                            treffer.Add(h);
                        }
                    }
                }
            }
            return treffer;
        }
    }

    /// <summary>Neue Ecken und Dreiecke (9 Zahlen je Ecke wie Netz: Lage, Normale, Farbe).</summary>
    private sealed class Ausgabe(Rampe? rampe = null)
    {
        private readonly List<float> _e = [];
        private readonly List<uint> _i = [];

        /// <summary>GP-34: alte Hoehe der Schicht je Ecke (NaN: keine Schicht, z. B. Dinge, Unterkante der Bordsteinkante).</summary>
        private readonly List<float> _alt = [];

        /// <summary>Alte Hoehe der Schicht, die gerade ausgegeben wird.</summary>
        public float Alt = float.NaN;

        /// <summary>P12-1026: Vorrat der Schnitte (nur im Teilbau des Werkzeugs, sonst null).</summary>
        public SchnittVorrat? Vorrat;

        private sealed class Schluessel
        {
            private readonly MemoryStream _m = new();
            private readonly BinaryWriter _w;

            public Schluessel(char art) { _w = new BinaryWriter(_m); _w.Write(art); }

            public Schluessel F(float f) { _w.Write(f); return this; }

            public Schluessel V(Vector2 v) { _w.Write(v.X); _w.Write(v.Y); return this; }

            public Schluessel V3(Vector3 v) { _w.Write(v.X); _w.Write(v.Y); _w.Write(v.Z); return this; }

            public Schluessel I(int i) { _w.Write(i); return this; }

            public Schluessel D(IReadOnlyCollection<Dreieck> l)
            {
                _w.Write(l.Count);
                foreach (var d in l)
                {
                    V(d.P0).V(d.P1).V(d.P2);
                }
                return this;
            }

            public byte[] Bytes() { _w.Flush(); return _m.ToArray(); }
        }

        /// <summary>P12-1026: Schnitt aus dem Vorrat (gleiche Eingabe = dieselben angehaengten Ecken) oder neu rechnen und merken.</summary>
        private List<(Vector2 A, Vector2 B, Vector2 C)> Gemerkt(Schluessel? k, Func<List<(Vector2 A, Vector2 B, Vector2 C)>> rechnen)
        {
            if (Vorrat is null || k is null)
            {
                return rechnen();
            }
            var eingabe = k.F(Alt).Bytes();
            if (Vorrat.Suchen(eingabe, out var name, out var s))
            {
                var basis = (uint)(_e.Count / Z);
                _e.AddRange(s!.Ecken);
                _alt.AddRange(s.Alt);
                foreach (var i in s.Indizes)
                {
                    _i.Add(basis + i);
                }
                return [.. s.Stuecke];
            }
            int e0 = _e.Count, a0 = _alt.Count, i0 = _i.Count;
            var b0 = (uint)(e0 / Z);
            var r = rechnen();
            Vorrat.Merken(name, new SchnittStueck(eingabe, [.. _e.Skip(e0)], [.. _alt.Skip(a0)], [.. _i.Skip(i0).Select(i => i - b0)], [.. r]));
            return r;
        }

        private uint Ecke(Vector3 p, Vector3 n, Vector3 f)
        {
            var nr = (uint)(_e.Count / Z);
            _e.AddRange([p.X, p.Y, p.Z, n.X, n.Y, n.Z, f.X, f.Y, f.Z]);
            _alt.Add(Alt);
            return nr;
        }

        /// <summary>Bordsteinkante an der Rampe: Unterkante bleibt am Boden, Oberkante ist Gehweg (folgt der Rampe).</summary>
        public void Kante(Vector2 a, Vector2 b, float oben, Vector3 n, Vector3 f)
        {
            Alt = float.NaN;
            var ia = Ecke(new Vector3(a.X, BodenY, a.Y), n, f);
            var ib = Ecke(new Vector3(b.X, BodenY, b.Y), n, f);
            Alt = GehwegY;
            var ic = Ecke(new Vector3(b.X, oben, b.Y), n, f);
            var id = Ecke(new Vector3(a.X, oben, a.Y), n, f);
            Alt = float.NaN;
            _i.AddRange([ia, ib, ic, ia, ic, id]);
        }

        /// <summary>P12-1015: ein fertiges Stueck (Ecken, Indizes ohne Schicht-Hoehe) anhaengen.</summary>
        /// <summary>P12-1049: Stand der Ausgabe (Ecken, alte Hoehen, Indizes) fuer <see cref="Block"/>.</summary>
        public (int E, int A, int I) Marke => (_e.Count, _alt.Count, _i.Count);

        /// <summary>P12-1049: alles, was seit <paramref name="m"/> angehaengt wurde (Indizes ab 0; ein Block nimmt nur eigene Ecken).</summary>
        public FlaechenBlock Block((int E, int A, int I) m)
        {
            var b0 = (uint)(m.E / Z);
            return new FlaechenBlock([.. _e.Skip(m.E)], [.. _alt.Skip(m.A)], [.. _i.Skip(m.I).Select(i => i - b0)]);
        }

        /// <summary>P12-1049: einen Block wieder anhaengen (dieselben Ecken, alten Hoehen und Indizes wie beim Merken).</summary>
        public void Anhaengen(FlaechenBlock b)
        {
            var basis = (uint)(_e.Count / Z);
            _e.AddRange(b.Ecken);
            _alt.AddRange(b.Alt);
            foreach (var i in b.Indizes)
            {
                _i.Add(basis + i);
            }
        }

        public void Anhaengen((float[] Ecken, uint[] Indizes) stueck)
        {
            var basis = (uint)(_e.Count / Z);
            _e.AddRange(stueck.Ecken);
            for (var k = 0; k < stueck.Ecken.Length / Z; k++)
            {
                _alt.Add(float.NaN);
            }
            foreach (var i in stueck.Indizes)
            {
                _i.Add(basis + i);
            }
        }

        public void Kopie(float[] e, int a, int b, int c, float dy = 0f)
        {
            foreach (var k in (ReadOnlySpan<int>)[a, b, c])
            {
                _i.Add((uint)(_e.Count / Z));
                _alt.Add(float.NaN);
                _e.AddRange(e.AsSpan(k * Z, Z));
                // nur die Hoehe verschieben (x + 0 machte aus -0 eine +0: Bytes ungleich dem Entwurf, Fund 08.12.)
                if (dy != 0f)
                {
                    CollectionsMarshal.AsSpan(_e)[^(Z - 1)] += dy;
                }
            }
        }

        /// <summary>Wie <see cref="Kopie"/>, aber Ecken auf Hoehe <paramref name="von"/> kommen auf <paramref name="nach"/>.</summary>
        public void KopieOben(float[] e, int a, int b, int c, float von, float nach)
        {
            foreach (var k in new[] { a, b, c })
            {
                _i.Add((uint)(_e.Count / Z));
                _alt.Add(float.NaN);
                for (var j = 0; j < Z; j++)
                {
                    _e.Add(j == 1 && Math.Abs(e[(k * Z) + 1] - von) < 0.0005f ? nach : e[(k * Z) + j]);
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
        public List<(Vector2 A, Vector2 B, Vector2 C)> Minus(float[] e, Dreieck d, List<Dreieck> decken, float y) =>
            Gemerkt(Vorrat is null ? null : new Schluessel('M').V(d.P0).V(d.P1).V(d.P2)
                .V3(new(e[(d.A * Z) + 6], e[(d.A * Z) + 7], e[(d.A * Z) + 8])).V3(new(e[(d.B * Z) + 6], e[(d.B * Z) + 7], e[(d.B * Z) + 8]))
                .V3(new(e[(d.C * Z) + 6], e[(d.C * Z) + 7], e[(d.C * Z) + 8])).D(decken).F(y), () => MinusRechnen(e, d, decken, y));

        private List<(Vector2 A, Vector2 B, Vector2 C)> MinusRechnen(float[] e, Dreieck d, List<Dreieck> decken, float y)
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
            var tess = new Tess(TessVorrat.Einer) { NoEmptyPolygons = true };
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
        public List<(Vector2 A, Vector2 B, Vector2 C)> MinusGruppe(List<Dreieck> gruppe, List<Dreieck> decken, float y, Vector3 farbe) =>
            MinusGruppe(gruppe, decken, y, farbe, null, null, null, null);

        /// <summary>
        /// Wie <see cref="MinusGruppe(List{Dreieck}, List{Dreieck}, float, Vector3)"/>; P12-1015 (Boden je Stadtteil): mit
        /// <paramref name="nurIn"/> (Rechteck Min, Max) nur der Teil darin, mit <paramref name="ausser"/> nur der Teil ausserhalb aller
        /// dieser Rechtecke; <paramref name="mitte"/> und <paramref name="vorzeichen"/> von der ganzen Platte (gleiche Zahlen an jeder Naht).
        /// </summary>
        public List<(Vector2 A, Vector2 B, Vector2 C)> MinusGruppe(List<Dreieck> gruppe, List<Dreieck> decken, float y, Vector3 farbe,
            Vector2? mitte, int? vorzeichen, Vector2[]? nurIn, List<Vector2[]>? ausser)
        {
            Schluessel? k = null;
            if (Vorrat is not null)
            {
                k = new Schluessel('G').D(gruppe).D(decken).F(y).V3(farbe).I(mitte is null ? 0 : 1).V(mitte ?? default).I(vorzeichen ?? 0)
                    .I(nurIn?.Length ?? -1);
                foreach (var v in nurIn ?? [])
                {
                    k.V(v);
                }
                k.I(ausser?.Count ?? -1);
                foreach (var r in ausser ?? [])
                {
                    k.I(r.Length);
                    foreach (var v in r)
                    {
                        k.V(v);
                    }
                }
            }
            return Gemerkt(k, () => MinusGruppeRechnen(gruppe, decken, y, farbe, mitte, vorzeichen, nurIn, ausser));
        }

        private List<(Vector2 A, Vector2 B, Vector2 C)> MinusGruppeRechnen(List<Dreieck> gruppe, List<Dreieck> decken, float y, Vector3 farbe,
            Vector2? mitte, int? vorzeichen, Vector2[]? nurIn, List<Vector2[]>? ausser)
        {
            var neu = new List<(Vector2, Vector2, Vector2)>();
            if (vorzeichen is null)
            {
                var positiv = gruppe.Count(d => Flaeche(d.P0, d.P1, d.P2) > 0);
                vorzeichen = positiv * 2 >= gruppe.Count ? 1 : -1;
            }
            // Rechnen um die Mitte der Gruppe (float-Genauigkeit der Bibliothek, siehe Minus)
            var o = mitte ?? ((gruppe.Aggregate(new Vector2(float.MaxValue), (m, d) => Vector2.Min(m, d.Min))
                + gruppe.Aggregate(new Vector2(float.MinValue), (m, d) => Vector2.Max(m, d.Max))) / 2f);
            var tess = new Tess(TessVorrat.Einer) { NoEmptyPolygons = true };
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
            // Rechteck gegen den Uhrzeigersinn: Gruppe (1) + Rechteck (1) - Decken (1), behalten wird Umlaufzahl 2
            if (nurIn is { } r)
            {
                tess.AddContour(Rechteck(r[0] - o, r[1] - o, false), ContourOrientation.Original);
            }
            // ausserhalb: jedes Rechteck mit dem Uhrzeigersinn (-1), behalten wird Umlaufzahl > 0 wie ohne Rechtecke
            foreach (var r2 in ausser ?? [])
            {
                tess.AddContour(Rechteck(r2[0] - o, r2[1] - o, true), ContourOrientation.Original);
            }
            tess.Tessellate(nurIn is null ? WindingRule.Positive : WindingRule.AbsGeqTwo, ElementType.Polygons, 3, null, new Vec3(0, 0, 1));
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

        /// <summary>A 1.58.2: Gruppe (gleiche Schicht, gleiche Farbe) geschnitten mit der Vereinigung der Decken (nur was beide
        /// bedecken; Umlaeufe beider Vereinigungen gegen den Uhrzeigersinn, Regel "Betrag mindestens 2"). Umlauf wie die Quelle.</summary>
        public List<(Vector2 A, Vector2 B, Vector2 C)> Schnitt(List<Dreieck> gruppe, List<Dreieck> decken, float y, Vector3 farbe)
        {
            var neu = new List<(Vector2, Vector2, Vector2)>();
            var positiv = gruppe.Count(d => Flaeche(d.P0, d.P1, d.P2) > 0);
            var vorzeichen = positiv * 2 >= gruppe.Count ? 1 : -1;
            var min = gruppe.Aggregate(new Vector2(float.MaxValue), (m, d) => Vector2.Min(m, d.Min));
            var max = gruppe.Aggregate(new Vector2(float.MinValue), (m, d) => Vector2.Max(m, d.Max));
            var o = (min + max) / 2f;
            var tess = new Tess(TessVorrat.Einer) { NoEmptyPolygons = true };
            foreach (var u in Vereinigung(gruppe, o).Concat(Vereinigung(decken, o)))
            {
                tess.AddContour(u, ContourOrientation.Original);
            }
            tess.Tessellate(WindingRule.AbsGeqTwo, ElementType.Polygons, 3, null, new Vec3(0, 0, 1));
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

        public (float[] Ecken, uint[] Indizes) Fertig()
        {
            if (rampe is null || !rampe.Da)
            {
                return ([.. _e], [.. _i]);
            }
            // GP-34: Schichten nahe dem Gleisbereich in ein festes Raster schneiden (gleiche Schnittpunkte auf gemeinsamen
            // Kanten, keine Risse), dann jede Ecke einer Schicht auf die Hoehe der Rampe heben
            var e = new List<float>(_e.Count);
            var ix = new List<uint>(_i.Count);
            float[] Lesen(uint k)
            {
                var v = new float[Z + 1];
                for (var j = 0; j < Z; j++)
                {
                    v[j] = _e[((int)k * Z) + j];
                }
                v[Z] = _alt[(int)k];
                return v;
            }
            uint Schreiben(float[] v)
            {
                var nr = (uint)(e.Count / Z);
                var x = new Vector2(v[0], v[2]);
                var y = v[1];
                if (!float.IsNaN(v[Z]))
                {
                    y = rampe.Hoehe(x, y, v[Z]);
                }
                for (var j = 0; j < Z; j++)
                {
                    e.Add(j == 1 ? y : v[j]);
                }
                return nr;
            }
            for (var t = 0; t < _i.Count; t += 3)
            {
                if (float.IsNaN(_alt[(int)_i[t]]) && float.IsNaN(_alt[(int)_i[t + 1]]) && float.IsNaN(_alt[(int)_i[t + 2]]))
                {
                    // unveraenderte Ecken (Dinge, Boden): Bytes wie ohne Rampe
                    for (var k = 0; k < 3; k++)
                    {
                        ix.Add((uint)(e.Count / Z));
                        e.AddRange(CollectionsMarshal.AsSpan(_e).Slice((int)_i[t + k] * Z, Z));
                    }
                    continue;
                }
                var a = Lesen(_i[t]);
                var b = Lesen(_i[t + 1]);
                var c = Lesen(_i[t + 2]);
                var min = Vector2.Min(new(a[0], a[2]), Vector2.Min(new(b[0], b[2]), new(c[0], c[2])));
                var max = Vector2.Max(new(a[0], a[2]), Vector2.Max(new(b[0], b[2]), new(c[0], c[2])));
                // nur abgesenkte Schichten (Park, Ufer, Gleisbett usw. liegen schon auf ihrer alten Hoehe und bleiben ungeschnitten)
                var schicht = !float.IsNaN(a[Z]) && !float.IsNaN(b[Z]) && !float.IsNaN(c[Z]) && a[4] > 0.9f
                    && (a[1] != a[Z] || b[1] != b[Z] || c[1] != c[Z]);
                if (!schicht || !rampe.Nahe(min, max))
                {
                    ix.AddRange([Schreiben(a), Schreiben(b), Schreiben(c)]);
                    continue;
                }
                foreach (var stueck in Rampe.InsRaster([a, b, c], min, max))
                {
                    for (var k = 1; k + 1 < stueck.Count; k++)
                    {
                        ix.AddRange([Schreiben(stueck[0]), Schreiben(stueck[k]), Schreiben(stueck[k + 1])]);
                    }
                }
            }
            return ([.. e], [.. ix]);
        }

        /// <summary>Ergebnis der Bibliothek mit Kantentausch (Lawson) zur eingeschraenkten Delaunay-Zerlegung: gleiche Flaeche und
        /// gleicher Umriss, aber moeglichst keine langen duennen Splitter (die kosten die GPU Rechenzeit an jeder Kante).</summary>
        private static List<(Vector2, Vector2, Vector2)> Delaunay(Tess tess)
        {
            var p = new Vector2[tess.VertexCount];
            for (var v = 0; v < p.Length; v++)
            {
                p[v] = new Vector2((float)tess.Vertices[v].Position.X, (float)tess.Vertices[v].Position.Y);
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

    /// <summary>GP-34 Frage 1a: Rampe vor dem Bahnuebergang. Im Gleisbereich G (Gleisbett-Decken) liegt alles wie heute (alte
    /// Hoehe); ausserhalb steigt jede Schicht im Abstand Laenge zu G gleichmaessig von der neuen (abgesenkten) Hoehe auf die alte
    /// Hoehe an (am Rand von G stetig, keine Stufe). Hoehen in Einheiten, Laenge 1 Einheit (etwa 5 m).</summary>
    public sealed class Rampe
    {
        /// <summary>Laenge der Rampe (Einheiten).</summary>
        public const float Laenge = 1f;

        /// <summary>Raster, in das Schichten nahe G geschnitten werden (damit die Rampe nicht nur an den Ecken grosser Dreiecke
        /// wirkt); fest an den Ursprung gebunden, so schneiden Nachbarn ihre gemeinsamen Kanten an denselben Stellen.</summary>
        public const float Raster = 0.25f;

        private const float Zelle = 2f;
        private readonly (Vector2 A, Vector2 B, Vector2 C)[] _d;
        private readonly Dictionary<(int, int), List<int>> _zellen = [];

        /// <summary>GU-15 Schritt 2: im Teilbau sagt der Aufrufer, ob die ganze Stadt einen Gleisbereich hat (sonst: diese Dreiecke).</summary>
        private readonly bool _da;

        public Rampe((Vector2 A, Vector2 B, Vector2 C)[] dreiecke, bool? da = null)
        {
            _d = dreiecke;
            _da = da ?? dreiecke.Length > 0;
            for (var i = 0; i < _d.Length; i++)
            {
                var (a, b, c) = _d[i];
                var min = Vector2.Min(a, Vector2.Min(b, c)) - new Vector2(Laenge);
                var max = Vector2.Max(a, Vector2.Max(b, c)) + new Vector2(Laenge);
                for (var x = (int)MathF.Floor(min.X / Zelle); x <= (int)MathF.Floor(max.X / Zelle); x++)
                {
                    for (var z = (int)MathF.Floor(min.Y / Zelle); z <= (int)MathF.Floor(max.Y / Zelle); z++)
                    {
                        if (!_zellen.TryGetValue((x, z), out var l))
                        {
                            _zellen[(x, z)] = l = [];
                        }
                        l.Add(i);
                    }
                }
            }
        }

        /// <summary>Gibt es einen Gleisbereich?</summary>
        public bool Da => _da;

        public bool Innen(Vector2 p) => Abstand(p) <= 0f;

        /// <summary>Beruehrt der Kasten [min, max] die Rampe oder G (Abstand unter Laenge)?</summary>
        public bool Nahe(Vector2 min, Vector2 max)
        {
            for (var x = (int)MathF.Floor(min.X / Zelle); x <= (int)MathF.Floor(max.X / Zelle); x++)
            {
                for (var z = (int)MathF.Floor(min.Y / Zelle); z <= (int)MathF.Floor(max.Y / Zelle); z++)
                {
                    if (!_zellen.TryGetValue((x, z), out var l))
                    {
                        continue;
                    }
                    foreach (var i in l)
                    {
                        var (a, b, c) = _d[i];
                        var dmin = Vector2.Min(a, Vector2.Min(b, c)) - new Vector2(Laenge);
                        var dmax = Vector2.Max(a, Vector2.Max(b, c)) + new Vector2(Laenge);
                        if (dmin.X <= max.X && dmax.X >= min.X && dmin.Y <= max.Y && dmax.Y >= min.Y)
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>Abstand zu G (0 innen, Laenge oder mehr: weit weg).</summary>
        public float Abstand(Vector2 p)
        {
            if (!_zellen.TryGetValue(((int)MathF.Floor(p.X / Zelle), (int)MathF.Floor(p.Y / Zelle)), out var l))
            {
                return Laenge;
            }
            var best = Laenge;
            foreach (var i in l)
            {
                var (a, b, c) = _d[i];
                var f1 = Flaeche(a, b, p);
                var f2 = Flaeche(b, c, p);
                var f3 = Flaeche(c, a, p);
                if ((f1 >= 0 && f2 >= 0 && f3 >= 0) || (f1 <= 0 && f2 <= 0 && f3 <= 0))
                {
                    return 0f;
                }
                best = MathF.Min(best, MathF.Min(Strecke(p, a, b), MathF.Min(Strecke(p, b, c), Strecke(p, c, a))));
            }
            return best;
        }

        private static float Strecke(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var t = ab.LengthSquared() < 1e-12f ? 0f : Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0f, 1f);
            return Vector2.Distance(p, a + (ab * t));
        }

        /// <summary>Hoehe einer Schicht an p: neu = abgesenkte Hoehe, alt = Hoehe von heute.</summary>
        public float Hoehe(Vector2 p, float neu, float alt)
        {
            if (!Da || float.IsNaN(alt) || neu == alt)
            {
                return neu;
            }
            var w = 1f - (Abstand(p) / Laenge);
            return w <= 0f ? neu : neu + ((alt - neu) * w);
        }

        /// <summary>Vieleck (Ecken mit allen Zahlen, Index 0 = x, 2 = z) in die Rasterzellen schneiden (Sutherland-Hodgman),
        /// alle Zahlen linear mitgenommen.</summary>
        public static IEnumerable<List<float[]>> InsRaster(float[][] ecken, Vector2 min, Vector2 max)
        {
            var x0 = (int)MathF.Floor(min.X / Raster);
            var x1 = (int)MathF.Floor(max.X / Raster);
            var z0 = (int)MathF.Floor(min.Y / Raster);
            var z1 = (int)MathF.Floor(max.Y / Raster);
            for (var x = x0; x <= x1; x++)
            {
                var spalte = Schneiden(Schneiden([.. ecken], 0, x * Raster, true), 0, (x + 1) * Raster, false);
                if (spalte.Count < 3)
                {
                    continue;
                }
                for (var z = z0; z <= z1; z++)
                {
                    var zelle = Schneiden(Schneiden(spalte, 2, z * Raster, true), 2, (z + 1) * Raster, false);
                    if (zelle.Count >= 3)
                    {
                        yield return zelle;
                    }
                }
            }
        }

        /// <summary>Halbebene: achse &gt;= grenze (ab) oder achse &lt;= grenze.</summary>
        private static List<float[]> Schneiden(List<float[]> poly, int achse, float grenze, bool ab)
        {
            var aus = new List<float[]>(poly.Count + 2);
            for (var i = 0; i < poly.Count; i++)
            {
                var p = poly[i];
                var q = poly[(i + 1) % poly.Count];
                var pin = ab ? p[achse] >= grenze : p[achse] <= grenze;
                var qin = ab ? q[achse] >= grenze : q[achse] <= grenze;
                if (pin)
                {
                    aus.Add(p);
                }
                if (pin != qin)
                {
                    var t = (grenze - p[achse]) / (q[achse] - p[achse]);
                    var m = new float[p.Length];
                    for (var j = 0; j < p.Length; j++)
                    {
                        m[j] = float.IsNaN(p[j]) ? float.NaN : p[j] + ((q[j] - p[j]) * t);
                    }
                    m[achse] = grenze;
                    aus.Add(m);
                }
            }
            return aus;
        }
    }
}
