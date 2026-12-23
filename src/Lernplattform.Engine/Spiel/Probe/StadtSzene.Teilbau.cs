using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Lernplattform.Core.Daten;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Phase 13 Welle 3 (Weisung P12-21, Frage 1 = a): Teilbau der Stadt fuer das Stadtbau-Werkzeug. Das Werkzeug baut die
/// Szene nach jeder Aenderung neu und gibt dabei einen <see cref="Vorrat"/> mit: was sich nicht geaendert hat (die Orte
/// mit Haus, Tuer und Fussweg, die Netze der Haeuser und das Paket-Netz), wird aus dem letzten Bau uebernommen, nur
/// Geaendertes neu gebaut. Uebernommen wird nur bei genau gleichen Eingaben (Inhalt als Text, Gleitkommazahlen als
/// Bitmuster, Modelle als dieselben Objekte); das Ergebnis ist so dasselbe wie beim vollen Bau (Test
/// <c>TeilbauTests</c> mit Gegenprobe). Das Spiel baut ohne Vorrat und damit genau wie vorher.
/// </summary>
public sealed partial class StadtSzene
{
    /// <summary>Vorrat des letzten Baus (nur Werkzeug). Ein Vorrat gehoert zu einer Grafik; Zugriff nur nacheinander (Sperre).</summary>
    public sealed class Vorrat
    {
        internal readonly object Sperre = new();

        internal GrafikBibliothek? Grafik;

        internal Dictionary<string, OrtBau> Orte = [];

        internal Dictionary<string, (HausEingang Ein, Netz Netz, Netz Fern)> Haeuser = [];

        internal (PaketEingang Ein, Netz Nah, Netz Fern)? Paket;

        /// <summary>V3b: je Kachel Abdruck und feste Netze (mit, ohne Kleingruen) aus dem letzten Grenzen live (<see cref="KachelnPacken"/>).</summary>
        internal Dictionary<Lernplattform.Core.Stadtbau.Stadtteile.Kachel, (KachelAbdruck Ein, Netz Mit, Netz Ohne)> Kacheln = [];

        /// <summary>P12-1049: Rahmen, Netz und Kachel-Antworten je Laterne (siehe <see cref="LaterneRahmenMitVorrat"/>).</summary>
        internal Dictionary<(Vector2 Ort, bool Doppelt, Vector2 Richtung, float Breite, float Tiefe, bool Grosszuegig), LaterneVorrat> Laternen = [];

        internal readonly HashSet<(Vector2 Ort, bool Doppelt, Vector2 Richtung, float Breite, float Tiefe, bool Grosszuegig)> LaternenGenutzt = [];

        /// <summary>V3b: Hausnetze der Kacheln aus dem letzten Grenzen live (nach Kennung, mit ihren Eingaben).</summary>
        internal Dictionary<string, (HausEingang Ein, Netz Netz)> KachelHaeuser = [];

        /// <summary>V3b: Zaehlung des letzten Packens aller Kacheln (aus dem Vorrat, neu gebaut).</summary>
        public int KachelnUebernommen { get; internal set; }

        public int KachelnNeu { get; internal set; }

        /// <summary>P12-1022: Hausnetze, die das letzte Packen neu gebaut hat (die anderen kamen aus dem Vorrat).</summary>
        public int KachelHaeuserNeu { get; internal set; }

        /// <summary>Zaehlung des letzten Baus: uebernommene und neu gebaute Teile (Orte, Hausnetze, Paket-Netz).</summary>
        public int Uebernommen { get; internal set; }

        public int NeuGebaut { get; internal set; }

        /// <summary>P12-1020 B3: weitere Tueren in Wandfarbe je Haus aus dem letzten Bau (<see cref="WeitereTuerenMitVorrat"/>).</summary>
        internal Dictionary<WeitereEingang, WeitereErgebnis> Weitere = [];

        /// <summary>Zaehlung des letzten Baus: weitere Tueren uebernommen und neu gerechnet (je Haus mit Tuer).</summary>
        public int WeitereUebernommen { get; internal set; }

        public int WeitereNeu { get; internal set; }

        /// <summary>Nur fuer die Gegenprobe der Tests: jedes Haus bekommt das erste gemerkte Ergebnis, auch bei anderen Eingaben.</summary>
        internal bool WeitereFalschFuerTests { get; set; }

        /// <summary>Nur fuer die Gegenprobe der Tests: der erste Ort wird auch bei geaenderten Eingaben uebernommen.</summary>
        internal bool FalschUebernehmenFuerTests { get; set; }

        internal void Beginnen(GrafikBibliothek? grafik)
        {
            if (!ReferenceEquals(Grafik, grafik))
            {
                Orte = [];
                Haeuser = [];
                Paket = null;
                Kacheln = [];
                KachelHaeuser = [];
                Laternen = [];
                Weitere = [];
                Grafik = grafik;
            }
            Uebernommen = 0;
            WeitereUebernommen = 0;
            WeitereNeu = 0;
            NeuGebaut = 0;
        }
    }

    /// <summary>P12-1049: Rahmen und Netz einer Laterne (wie <see cref="LaterneRahmen"/>) und die Antwort je Kachel, ob nach
    /// <see cref="Netz.NurKachel"/> ein Dreieck bleibt.</summary>
    internal sealed record LaterneVorrat(float MinX, float MaxX, float MinZ, float MaxZ, Netz? Netz, Dictionary<Lernplattform.Core.Stadtbau.Stadtteile.Kachel, bool> Kacheln);

    /// <summary>Ein Ort aus einem Bau: alles, was die Schleife der Orte anhaengt, mit Stellen relativ zum Anfang des Orts.</summary>
    internal sealed record OrtBau(string Schluessel, Teil[] Teile, ModellStueck[] Stuecke, (double, double, double, double)[] Hindernisse,
        (Vector2 Mitte, float R)[] Baeume, (int Teil, Vector3 Wand)[] Fenster, (int Stueck, GrafikModell Modell)[] Umgefaerbt, StadtTuer[] Tueren,
        StadtHaus? Haus, StadtOrt Ort, string Signatur)
    {
        /// <summary>A 1.56.1 (GP-74 T1): Teile der Tuerplatte (<see cref="PlattenTeile"/>), relativ zum Anfang des Orts.</summary>
        public int[] Platten { get; init; } = [];

        /// <summary>P12-1012: jedes Setzen eines Baums beim Bau des Orts (Eingabe und Ergebnis), siehe <c>BaumPlaner.GleichGesetzt</c>.</summary>
        public (float X, float Z, float R, Vector2 P)[] Setzungen { get; init; } = [];
    }

    /// <summary>Eingaben eines Hausnetzes (siehe <see cref="HausNetz"/>).</summary>
    internal sealed record HausEingang(string Id, int StueckeVon, Jahreszeit Jahreszeit, Teil[] Teile, bool[] Licht, ModellStueck[] Stuecke, GrafikModell?[] Modelle, string Questgeber,
        (int Wand, int Ziegel) Textur)
    {
        /// <summary>A 1.56.1 (GP-74 T1): je Teil des Hauses, ob es zu einer Tuerplatte gehoert (ohne Schnee, Wand-Textur auch oben).</summary>
        public bool[] Platten { get; init; } = [];

        /// <summary>Weisung GU-45q Punkt 1: gewaehlte Fassadenfarbe (auch wenn sie zufaellig der Farbe des Modells gleicht).</summary>
        public Vector3? FassadeGewaehlt { get; init; }

        // P12-1022 (B1): die Saat des Fensterlichts zaehlt die Stuecke im Haus; die Stelle des Hauses in der Liste der Stadt aendert
        // das Netz dann nicht mehr (nur mit der Gegenprobe GlasWieBisherFuerTests wie bisher)
        public bool GleichWie(HausEingang b) => Id == b.Id && (StueckeVon == b.StueckeVon || !GlasWieBisher.Value) && Jahreszeit == b.Jahreszeit && Questgeber == b.Questgeber && Textur == b.Textur
            && TeileGleich(Teile, b.Teile) && Licht.AsSpan().SequenceEqual(b.Licht) && Platten.AsSpan().SequenceEqual(b.Platten) && FassadeGewaehlt == b.FassadeGewaehlt
            && StueckeGleich(Stuecke, b.Stuecke) && ModelleGleich(Modelle, b.Modelle);
    }

    /// <summary>Eingaben der Paket-Netze (siehe <see cref="PaketNetzBauen"/>).</summary>
    internal sealed record PaketEingang(Jahreszeit Jahreszeit, string Kreuze, ModellStueck[] Stuecke, bool[] VorFest, string Laternen)
    {
        public bool GleichWie(PaketEingang b) => Jahreszeit == b.Jahreszeit && Kreuze == b.Kreuze && StueckeGleich(Stuecke, b.Stuecke)
            && VorFest.AsSpan().SequenceEqual(b.VorFest) && Laternen == b.Laternen;
    }

    private Vorrat? _vorrat;

    internal static bool TeileGleich(Teil[] a, Teil[] b) =>
        MemoryMarshal.AsBytes(a.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(b.AsSpan()));

    internal static bool StueckeGleich(ModellStueck[] a, ModellStueck[] b)
    {
        if (a.Length != b.Length)
        {
            return false;
        }
        for (var i = 0; i < a.Length; i++)
        {
            if (a[i].Name != b[i].Name || !LageGleich(a[i].Lage, b[i].Lage))
            {
                return false;
            }
        }
        return true;
    }

    private static bool LageGleich(Matrix4x4 a, Matrix4x4 b) =>
        MemoryMarshal.AsBytes(new ReadOnlySpan<Matrix4x4>(in a)).SequenceEqual(MemoryMarshal.AsBytes(new ReadOnlySpan<Matrix4x4>(in b)));

    private static bool ModelleGleich(GrafikModell?[] a, GrafikModell?[] b)
    {
        if (a.Length != b.Length)
        {
            return false;
        }
        for (var i = 0; i < a.Length; i++)
        {
            if (!ReferenceEquals(a[i], b[i]))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Gleitkommazahl als Bitmuster (fuer die Schluessel: 0 und -0 sind verschieden).</summary>
    private static string Bits(float f) => BitConverter.SingleToInt32Bits(f).ToString("x8", CultureInfo.InvariantCulture);

    private static string Bits(Vector2 v) => Bits(v.X) + "," + Bits(v.Y);

    /// <summary>Alle Eingaben eines Orts als Text (Inhalt des Orts, sichtbare Teile seines Modells, Fussweg, Tuer); die Sperren der Baeume
    /// prueft seit P12-1012 das Nachrechnen der Setzungen (<see cref="OrtBau.Setzungen"/>).</summary>
    private static string OrtSchluessel(IStadtSicht stadt, PyObjekt ort, string id, List<(int Nr, PyObjekt Teil)> sichtbar, float? modellTuer, bool sichtbarerWeg)
    {
        var sb = new StringBuilder();
        sb.Append(PythonJson.Standard(ort)).Append('\n');
        foreach (var (nr, teil) in sichtbar)
        {
            sb.Append(nr.ToString(CultureInfo.InvariantCulture)).Append('=').Append(PythonJson.Standard(teil)).Append('\n');
        }
        sb.Append(SpielDaten.Get(stadt.Zugaenge, id) is PyObjekt zugang ? PythonJson.Standard(zugang) : "-").Append('\n');
        sb.Append(stadt.Tuer(id) is { } zelle ? zelle.Item1.ToString(CultureInfo.InvariantCulture) + "," + zelle.Item2.ToString(CultureInfo.InvariantCulture) : "-");
        sb.Append('|').Append(BitConverter.DoubleToInt64Bits(stadt.Zelle).ToString(CultureInfo.InvariantCulture));
        sb.Append('|').Append(modellTuer is { } v ? Bits(v) : "-").Append('|').Append(sichtbarerWeg);
        // Welle E: die Drehung steht nicht am Ort, sondern in stadtdaten.darstellung.hausdreh
        sb.Append("|dreh").Append(Hausdrehung.VonOrt(stadt.Daten, id).ToString(CultureInfo.InvariantCulture));
        // S 0.31.0: Farbe der Tuer (die Farben von Fassade, Dach, Rahmen kommen erst nach dem Teilbau dazu)
        sb.Append("|tuer").Append(Gebaeudefarben.Tuer(stadt.Daten, id)?.ToString() ?? "-");
        return sb.ToString();
    }

    /// <summary>Den Ort aus dem Vorrat anhaengen (Stellen auf den heutigen Anfang verschoben).</summary>
    private static void OrtEinsetzen(OrtBau alt, List<Teil> teile, List<ModellStueck> stuecke, List<(double, double, double, double)> hindernisse,
        BaumPlaner baeume, List<(int Teil, Vector3 Wand)> alleFenster, Dictionary<int, GrafikModell> umgefaerbt, List<StadtTuer> tueren,
        List<StadtHaus> haeuser, List<StadtOrt> orte, List<string> signatur, HashSet<int> plattenTeile)
    {
        var (tv, sv) = (teile.Count, stuecke.Count);
        plattenTeile.UnionWith(alt.Platten.Select(p => p + tv));
        teile.AddRange(alt.Teile);
        stuecke.AddRange(alt.Stuecke);
        hindernisse.AddRange(alt.Hindernisse);
        baeume.Gesetzt.AddRange(alt.Baeume);
        alleFenster.AddRange(alt.Fenster.Select(f => (f.Teil + tv, f.Wand)));
        foreach (var (i, m) in alt.Umgefaerbt)
        {
            umgefaerbt[i + sv] = m;
        }
        tueren.AddRange(alt.Tueren);
        if (alt.Haus is { } h)
        {
            haeuser.Add(h with { TeileVon = h.TeileVon + tv, TeileBis = h.TeileBis + tv, StueckeVon = h.StueckeVon + sv, StueckeBis = h.StueckeBis + sv });
        }
        orte.Add(alt.Ort);
        signatur.Add(alt.Signatur);
    }

    /// <summary>Was die Schleife fuer einen Ort angehaengt hat, als <see cref="OrtBau"/> festhalten.</summary>
    private static OrtBau OrtFesthalten(string schluessel, int tv, int sv, int hv, int bv, int fv, int tuerVon, int hausVon,
        List<Teil> teile, List<ModellStueck> stuecke, List<(double, double, double, double)> hindernisse, BaumPlaner baeume,
        List<(int Teil, Vector3 Wand)> alleFenster, Dictionary<int, GrafikModell> umgefaerbt, List<StadtTuer> tueren, List<StadtHaus> haeuser,
        List<StadtOrt> orte, List<string> signatur, HashSet<int> plattenTeile)
    {
        var haus = haeuser.Count > hausVon ? haeuser[^1] : null;
        return new OrtBau(schluessel, [.. teile.Skip(tv)], [.. stuecke.Skip(sv)], [.. hindernisse.Skip(hv)], [.. baeume.Gesetzt.Skip(bv)],
            [.. alleFenster.Skip(fv).Select(f => (f.Teil - tv, f.Wand))],
            [.. umgefaerbt.Where(u => u.Key >= sv).OrderBy(u => u.Key).Select(u => (u.Key - sv, u.Value))],
            [.. tueren.Skip(tuerVon)],
            haus is null ? null : haus with { TeileVon = haus.TeileVon - tv, TeileBis = haus.TeileBis - tv, StueckeVon = haus.StueckeVon - sv, StueckeBis = haus.StueckeBis - sv },
            orte[^1], signatur[^1])
        {
            Platten = [.. plattenTeile.Where(p => p >= tv).Order().Select(p => p - tv)],
        };
    }

    private HausEingang HausEingangFuer(StadtHaus haus)
    {
        var n = haus.StueckeBis - haus.StueckeVon;
        var modelle = new GrafikModell?[n];
        for (var i = 0; i < n; i++)
        {
            modelle[i] = ImPaket(Stuecke[haus.StueckeVon + i].Name) ? null : ModellAn(haus.StueckeVon + i);
        }
        return new HausEingang(haus.Id, haus.StueckeVon, Jahreszeit,
            [.. Teile.Skip(haus.TeileVon).Take(haus.TeileBis - haus.TeileVon)],
            [.. Enumerable.Range(haus.TeileVon, haus.TeileBis - haus.TeileVon).Select(LichtTeile.Contains)],
            [.. Stuecke.Skip(haus.StueckeVon).Take(n)], modelle,
            QuestgeberJeHaus.TryGetValue(haus.Id, out var qs) ? QuestgeberSchluessel(qs) : "", TexturFuer(haus.Id))
        {
            Platten = [.. Enumerable.Range(haus.TeileVon, haus.TeileBis - haus.TeileVon).Select(i => !PlattenSchnee.Value && PlattenTeile.Contains(i))],
            FassadeGewaehlt = GewaehlteFassaden.TryGetValue(FarbKennung(haus.Id), out var fassade) ? fassade : null,
        };
    }

    /// <summary>Welle Q2: Eingabe der Questgeber draussen (Kennung, Aussehen, Platz, Blick) fuer den Vergleich im Vorrat.</summary>
    private static string QuestgeberSchluessel(IEnumerable<Stadtbau.Questebene.Draussen> questgeber)
    {
        var text = new StringBuilder();
        foreach (var q in questgeber)
        {
            text.Append("Q").Append(q.Id).Append(';').Append(PythonJson.Standard(q.Aussehen)).Append(';')
                .Append(Bits((float)q.X)).Append(';').Append(Bits((float)q.Z)).Append(';').Append(q.Blick.ToString(CultureInfo.InvariantCulture)).Append('|');
        }
        return text.ToString();
    }

    /// <summary>Hausnetz aus dem Vorrat, wenn alle Eingaben gleich sind, sonst neu gebaut und gemerkt.</summary>
    private (Netz Nah, Netz Fern) HausNetzMitVorrat(StadtHaus haus, Dictionary<string, (HausEingang, Netz, Netz)> neu)
    {
        if (_vorrat is not { } v)
        {
            return (HausNetz(haus), HausNetz(haus, fern: true));
        }
        var ein = HausEingangFuer(haus);
        Netz netz, fern;
        if (v.Haeuser.TryGetValue(haus.Id, out var alt) && alt.Ein.GleichWie(ein))
        {
            (netz, fern) = (alt.Netz, alt.Fern);
            v.Uebernommen++;
        }
        else
        {
            (netz, fern) = (HausNetz(haus), HausNetz(haus, fern: true));
            v.NeuGebaut++;
        }
        neu[haus.Id] = (ein, netz, fern);
        return (netz, fern);
    }

    private PaketEingang PaketEingangFuer()
    {
        var kreuze = new StringBuilder();
        foreach (var k in Andreaskreuze)
        {
            kreuze.Append(Bits(k.Fuss)).Append(';').Append(Bits(k.Blick)).Append(';').Append(Bits(k.ZurStrasse));
            // Welle A 1.58.0: Laenge des Baums nur, wenn sie von der bisherigen abweicht (Schluessel bisheriger Staedte gleich)
            if (k.Baum != Bahnuebergang.SchrankeLaenge)
            {
                kreuze.Append(";B").Append(Bits(k.Baum));
            }
            // Welle A 1.58.0: Baum und Lichter beweglich (nicht im Paket-Netz)
            if (k.Beweglich)
            {
                kreuze.Append(";M");
            }
            kreuze.Append('|');
        }
        // Welle A 0.60.0: die Masten der Ampeln stehen im Paket-Netz
        foreach (var (fuss, blick, _) in Ampeln.SelectMany(a => a.Masten))
        {
            kreuze.Append("A").Append(Bits(fuss)).Append(';').Append(Bits(blick)).Append('|');
        }
        // Welle A 0.61.0: Haeuschen und Mast der Haltestellen stehen im Paket-Netz
        foreach (var h in Haltestellen)
        {
            kreuze.Append("H").Append(Bits(h.Haeuschen)).Append(';').Append(Bits(h.Schild)).Append(';').Append(Bits(h.Fahrt)).Append('|');
        }
        // Welle Q2: Questgeber draussen, deren Ort kein Haus hat, stehen im Paket-Netz
        kreuze.Append(QuestgeberSchluessel(QuestgeberImPaket));
        var laternen = new StringBuilder();
        foreach (var l in Laternen)
        {
            laternen.Append(l.Nr.ToString(CultureInfo.InvariantCulture)).Append(';').Append(Bits(l.Ort)).Append(';').Append(l.Doppelt)
                .Append(';').Append(Bits(l.Richtung)).Append(';').Append(Bits(l.Ziel)).Append('|');
        }
        var stellen = Enumerable.Range(0, Stuecke.Count).Where(i => ImPaket(Stuecke[i].Name)).ToList();
        // A 1.51.0 (P12-644): die Wahl der Tannen haengt von den Nachbarn ab (auch ausserhalb des Pakets), darum gehoert sie zur Eingabe
        kreuze.Append(Tannenersatz.An ? 'T' : 't');
        foreach (var i in stellen)
        {
            if (Tannenersatz.An && Tannenersatz.IstTanne(Stuecke[i].Name) && TannenWahl.TryGetValue(Tannenersatz.Platz(Stuecke[i].Lage), out var w))
            {
                kreuze.Append(w.Art.ToString(CultureInfo.InvariantCulture)).Append(w.Mehr ? 'M' : 'm').Append(w.Schlank ? 'S' : 's');
            }
            kreuze.Append('|');
        }
        return new PaketEingang(Jahreszeit, kreuze.ToString(), [.. stellen.Select(i => Stuecke[i])], [.. stellen.Select(i => i < FestStueckeVon)], laternen.ToString());
    }

    /// <summary>Paket-Netze (nah, fern) aus dem Vorrat, wenn alle Eingaben gleich sind.</summary>
    private (Netz? Nah, Netz? Fern) PaketMitVorrat()
    {
        if (Grafik is null)
        {
            return (null, null);
        }
        if (_vorrat is not { } v)
        {
            return (PaketNetzBauen(false), PaketNetzBauen(true));
        }
        var ein = PaketEingangFuer();
        if (v.Paket is { } alt && alt.Ein.GleichWie(ein))
        {
            v.Uebernommen++;
            return (alt.Nah, alt.Fern);
        }
        var (nah, fern) = (PaketNetzBauen(false), PaketNetzBauen(true));
        v.NeuGebaut++;
        v.Paket = (ein, nah, fern);
        return (nah, fern);
    }
}
