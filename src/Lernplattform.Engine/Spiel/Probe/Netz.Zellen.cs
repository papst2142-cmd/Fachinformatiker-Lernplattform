using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle 327 (Weisung P12-244, Kurzplan P12-142 Weg a): ein Netz, das nur zum Teil im Bild ist, in Zellen des Bodens
/// geteilt. Die Dreiecke werden nach der Zelle ihrer Mitte geordnet (Reihe fuer Reihe, jede zweite Reihe rueckwaerts, damit
/// benachbarte Zellen auch in der Reihenfolge nebeneinander liegen); die Ecken bleiben, wie sie sind, nur die Indizes werden
/// umgestellt. Gezeichnet werden nur die Zellen, deren Kugel im Sichtkegel liegt (<see cref="FestUebergang.ImSichtkegel"/>,
/// wie bei den Haeusern seit D1), und aufeinanderfolgende sichtbare Zellen in EINEM Aufruf (<see cref="Laeufe"/>). Sind alle
/// Zellen im Bild, ist das ein Aufruf mit allen Dreiecken wie vorher. Das Aussehen bleibt gleich: ausserhalb des Bilds
/// faellt nur weg, was man ohnehin nicht sieht.
/// </summary>
public sealed partial class Netz
{
    /// <summary>
    /// Eine Zelle: Dreiecke ab Index <see cref="Start"/> (Anzahl Indizes <see cref="Anzahl"/>) mit ihrer Kugel. B-08 (1a):
    /// <see cref="Gruppe"/> = Gruppe der Dreiecke (0 = alles, 1 = nur Baeume, eigenes Shader-Programm); Laeufe gehen nie ueber
    /// eine Gruppengrenze.
    /// </summary>
    public readonly record struct Zelle(int Start, int Anzahl, Vector3 Mitte, float Halb, int Gruppe = 0);

    /// <summary>Die Zellen nach <see cref="NachZellenOrdnen"/> (in Reihenfolge der Indizes, keine leere); null = nicht geteilt.</summary>
    public IReadOnlyList<Zelle>? Zellen { get; private set; }

    /// <summary>
    /// Gegenprobe Welle 327 (nur Tests und Start-Test, je Ablauf): Zellen nicht beachten, das Netz ganz zeichnen und zaehlen wie
    /// bis A 0.73.0 (Stadt 1 in „Niedrig“ dann ueber der Grenze).
    /// </summary>
    public static bool OhneZellenFuerTests { get => OhneZellen.Value; set => OhneZellen.Value = value; }

    private static readonly AsyncLocal<bool> OhneZellen = new();

    /// <summary>
    /// Die Dreiecke nach Zellen von <paramref name="groesse"/> × <paramref name="groesse"/> (Boden, x und z) ordnen.
    /// Innerhalb einer Zelle bleibt die Reihenfolge der Dreiecke wie vorher (stabil).
    /// </summary>
    public void NachZellenOrdnen(float groesse) => NachZellenOrdnen(groesse, null);

    /// <summary>Gruppe eines Dreiecks (Ecken des Netzes und die drei Indizes): 0 oder 1.</summary>
    public delegate int Gruppenwahl(ReadOnlySpan<float> ecken, uint a, uint b, uint c);

    /// <summary>
    /// B-08 (1a, Kacheln teilen): wie <see cref="NachZellenOrdnen(float)"/>, dazu je Dreieck eine Gruppe aus
    /// <paramref name="gruppe"/> (0 oder 1, aus den Indizes des Dreiecks). Erst alle Zellen der Gruppe 0, dann die der Gruppe 1;
    /// ein Lauf geht nie ueber die Grenze (so kann jede Gruppe ihr eigenes Shader-Programm nehmen). null = eine Gruppe wie bisher.
    /// </summary>
    public void NachZellenOrdnen(float groesse, Gruppenwahl? gruppe)
    {
        var dreiecke = _indizes.Count / 3;
        if (dreiecke == 0)
        {
            Zellen = [];
            return;
        }
        var spalte = new int[dreiecke];
        var reihe = new int[dreiecke];
        int minS = int.MaxValue, maxS = int.MinValue, minR = int.MaxValue;
        for (var d = 0; d < dreiecke; d++)
        {
            var m = (Ort((int)_indizes[3 * d]) + Ort((int)_indizes[(3 * d) + 1]) + Ort((int)_indizes[(3 * d) + 2])) / 3f;
            spalte[d] = (int)MathF.Floor(m.X / groesse);
            reihe[d] = (int)MathF.Floor(m.Z / groesse);
            minS = Math.Min(minS, spalte[d]);
            maxS = Math.Max(maxS, spalte[d]);
            minR = Math.Min(minR, reihe[d]);
        }
        var breite = (long)maxS - minS + 1;
        var schluessel = new long[dreiecke];
        long maxSchluessel = 0;
        for (var d = 0; d < dreiecke; d++)
        {
            long r = reihe[d] - minR, s = spalte[d] - minS;
            schluessel[d] = (r * breite) + (r % 2 == 0 ? s : breite - 1 - s);
            maxSchluessel = Math.Max(maxSchluessel, schluessel[d]);
        }
        var gruppen = gruppe is null ? null : new int[dreiecke];
        if (gruppen is not null)
        {
            for (var d = 0; d < dreiecke; d++)
            {
                gruppen[d] = gruppe!(EckenFeld, _indizes[3 * d], _indizes[(3 * d) + 1], _indizes[(3 * d) + 2]) == 1 ? 1 : 0;
                schluessel[d] += gruppen[d] * (maxSchluessel + 1);
            }
        }
        var folge = StabilNachSchluessel(schluessel);
        var alt = _indizes.ToArray();
        var zellen = new List<Zelle>();
        var start = 0;
        for (var i = 0; i < dreiecke; i++)
        {
            var d = folge[i];
            _indizes[3 * i] = alt[3 * d];
            _indizes[(3 * i) + 1] = alt[(3 * d) + 1];
            _indizes[(3 * i) + 2] = alt[(3 * d) + 2];
            if (i + 1 == dreiecke || schluessel[folge[i + 1]] != schluessel[d])
            {
                zellen.Add(ZelleAus(start, i + 1) with { Gruppe = gruppen?[d] ?? 0 });
                start = i + 1;
            }
        }
        Zellen = zellen;
    }

    /// <summary>
    /// Die Dreiecke stabil nach Schluessel (Zaehlsortierung, linear: das Werkzeug baut das Paket-Netz nach jeder Aenderung neu,
    /// Messpunkt „3D nach Aenderung“ 400 ms). Bei sehr weit gestreuten Schluesseln stabil ueber Schluessel und Stelle.
    /// </summary>
    private static int[] StabilNachSchluessel(long[] schluessel)
    {
        var n = schluessel.Length;
        var folge = new int[n];
        long min = long.MaxValue, max = long.MinValue;
        foreach (var k in schluessel)
        {
            min = Math.Min(min, k);
            max = Math.Max(max, k);
        }
        var spanne = max - min + 1;
        if (spanne > (4L * n) + 4096)
        {
            for (var d = 0; d < n; d++)
            {
                folge[d] = d;
            }
            Array.Sort(folge, (a, b) => schluessel[a] != schluessel[b] ? schluessel[a].CompareTo(schluessel[b]) : a.CompareTo(b));
            return folge;
        }
        var anfang = new int[spanne + 1];
        foreach (var k in schluessel)
        {
            anfang[k - min + 1]++;
        }
        for (var i = 1; i < anfang.Length; i++)
        {
            anfang[i] += anfang[i - 1];
        }
        for (var d = 0; d < n; d++)
        {
            folge[anfang[schluessel[d] - min]++] = d;
        }
        return folge;
    }

    /// <summary>Zelle aus den Dreiecken <paramref name="von"/> bis vor <paramref name="bis"/> (Kugel wie <see cref="Kugel"/>).</summary>
    private Zelle ZelleAus(int von, int bis)
    {
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        for (var i = 3 * von; i < 3 * bis; i++)
        {
            var p = Ort((int)_indizes[i]);
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }
        return new Zelle(3 * von, 3 * (bis - von), (min + max) / 2, (max - min).Length() / 2);
    }

    /// <summary>
    /// Die Aufrufe fuer ein Bild: aufeinanderfolgende Zellen im Sichtkegel als ein Lauf (Start, Anzahl Indizes) in
    /// <paramref name="laeufe"/> (vorher geleert). <paramref name="alle"/> = ohne Sichtkegel (Gegenprobe der Tests);
    /// ein ungeteiltes Netz ist ein Lauf mit allem. Dieselbe Rechnung nutzen das Zeichnen und die Zaehlung ohne Grafikkarte.
    /// </summary>
    public void Laeufe(Matrix4x4 sichtProj, bool alle, List<(int Start, int Anzahl)> laeufe) =>
        Laeufe(Zellen, _indizes.Count, sichtProj, alle, laeufe);

    /// <summary>
    /// Wie <see cref="Laeufe(Matrix4x4, bool, List{ValueTuple{int, int}})"/> fuer ein hochgeladenes Netz mit
    /// <paramref name="indizes"/> Indizes, das nur seine <paramref name="zellen"/> behalten hat.
    /// </summary>
    public static void Laeufe(IReadOnlyList<Zelle>? zellen, int indizes, Matrix4x4 sichtProj, bool alle, List<(int Start, int Anzahl)> laeufe) =>
        Laeufe(zellen, indizes, new Sichtkegel(sichtProj), alle, laeufe);

    /// <summary>Wie oben mit dem einmal je Bild vorbereiteten Sichtkegel (V3b).</summary>
    public static void Laeufe(IReadOnlyList<Zelle>? zellen, int indizes, in Sichtkegel kegel, bool alle, List<(int Start, int Anzahl)> laeufe)
    {
        laeufe.Clear();
        if (zellen is null || OhneZellen.Value || (zellen.Count > 0 ? zellen[^1].Start + zellen[^1].Anzahl : 0) != indizes)
        {
            // ungeteilt, oder nach dem Ordnen noch etwas angehaengt: alles in einem Aufruf (nie etwas weglassen)
            if (indizes > 0)
            {
                laeufe.Add((0, indizes));
            }
            return;
        }
        var gruppeLetzter = -1;
        foreach (var z in zellen)
        {
            if (!alle && !kegel.Enthaelt(z.Mitte, z.Halb))
            {
                continue;
            }
            var gleich = gruppeLetzter == z.Gruppe;
            gruppeLetzter = z.Gruppe;
            if (gleich && laeufe.Count > 0 && laeufe[^1] is var (s, a) && s + a == z.Start)
            {
                laeufe[^1] = (s, a + z.Anzahl);
            }
            else
            {
                laeufe.Add((z.Start, z.Anzahl));
            }
        }
    }

    /// <summary>
    /// Welle Grafik G3a (Weisung P12-578): wie <see cref="Laeufe(IReadOnlyList{Zelle}, int, in Sichtkegel, bool, List{ValueTuple{int, int}})"/>,
    /// dazu faellt am Anfang und am Ende jedes Laufs jede Zelle weg, die im Tiefenbild <paramref name="tiefe"/> sicher verdeckt ist
    /// (nur an den Enden: ein Lauf zerfaellt nie, es werden nie mehr Aufrufe als ohne Verdeckung). Gibt die gesparten Dreiecke und
    /// Aufrufe zurueck (Lauf ganz verdeckt = ein Aufruf weniger). <paramref name="tiefe"/> = null: genau wie ohne Verdeckung.
    /// </summary>
    public static (long Dreiecke, int Aufrufe) LaeufeVerdeckt(IReadOnlyList<Zelle>? zellen, int indizes, in Sichtkegel kegel, bool alle,
        Tiefenbild? tiefe, List<(int Start, int Anzahl)> laeufe)
    {
        Laeufe(zellen, indizes, kegel, alle, laeufe);
        if (tiefe is null || alle || zellen is null || laeufe.Count == 0 || OhneZellen.Value
            || (zellen.Count > 0 ? zellen[^1].Start + zellen[^1].Anzahl : 0) != indizes)
        {
            return (0, 0);
        }
        long dreiecke = 0;
        var aufrufe = 0;
        var ziel = 0;
        var z = 0;
        for (var i = 0; i < laeufe.Count; i++)
        {
            var (start, anzahl) = laeufe[i];
            var ende = start + anzahl;
            // erste Zelle des Laufs suchen (Zellen liegen der Reihe nach)
            while (zellen[z].Start < start)
            {
                z++;
            }
            var a = z;
            while (a < zellen.Count && zellen[a].Start < ende && tiefe.Verdeckt(zellen[a].Mitte, zellen[a].Halb))
            {
                dreiecke += zellen[a].Anzahl / 3;
                a++;
            }
            var b = a;
            while (b < zellen.Count && zellen[b].Start < ende)
            {
                b++;
            }
            // b = erste Zelle nach dem Lauf; von hinten verdeckte wegnehmen
            var e = b - 1;
            while (e >= a && tiefe.Verdeckt(zellen[e].Mitte, zellen[e].Halb))
            {
                dreiecke += zellen[e].Anzahl / 3;
                e--;
            }
            z = b;
            if (e < a)
            {
                aufrufe++;
                continue;
            }
            laeufe[ziel++] = (zellen[a].Start, zellen[e].Start + zellen[e].Anzahl - zellen[a].Start);
        }
        laeufe.RemoveRange(ziel, laeufe.Count - ziel);
        return (dreiecke, aufrufe);
    }
}
