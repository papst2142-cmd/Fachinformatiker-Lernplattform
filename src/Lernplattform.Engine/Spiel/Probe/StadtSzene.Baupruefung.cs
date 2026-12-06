using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

public sealed partial class StadtSzene
{
    /// <summary>
    /// A 1.52.0 (Weisungen P12-677, P12-682): <see cref="Baupruefung"/> fuer alle Haeuser (oder nur <paramref name="nur"/>), Sommer und Winter.
    /// Gleiche Funde beider Jahreszeiten (Art, Haus, Stelle) stehen nur einmal in der Liste.
    /// </summary>
    public List<BauFund> Baupruefen(IReadOnlyCollection<string>? nur = null)
    {
        var funde = new List<BauFund>();
        var schon = new HashSet<(char, string, int, int)>();
        var treffer = 0;
        var sommerSz = Jahreszeit == Jahreszeit.Sommer ? this : MitJahreszeit(Jahreszeit.Sommer);
        var winterSz = Jahreszeit == Jahreszeit.Winter ? this : MitJahreszeit(Jahreszeit.Winter);
        var haeuser = Haeuser.Where(h => nur is null || nur.Contains(h.Id) || nur.Contains(h.Id.Split('#')[0])).ToList();
        // je Haus Sommer und Winter (Netze bauen und pruefen) nebeneinander; die Funde kommen danach in fester Reihenfolge
        var ergebnis = new (List<BauFund> Sommer, List<BauFund> Winter)[haeuser.Count];
        // A 1.52.0 (Weisung P12-688, Werkzeug schneller): im Werkzeug (Bau mit Vorrat) bei gleichen Eingaben das gemerkte Ergebnis, ohne die
        // beiden Hausnetze neu zu bauen; Gegenprobe P688V (immer neu bauen und pruefen)
        var vorrat = _vorrat is { } vr && !Gegenprobe.Ohne("P688V") ? vr : null;
        var gegen = Gegenprobe.OhneFuerTests ?? "";
        var eingaenge = new (HausEingang Ein, StadtTuer[] Tueren)?[haeuser.Count];
        var aus = new bool[haeuser.Count];
        Parallel.For(0, haeuser.Count, i =>
        {
            var haus = haeuser[i];
            var tueren = Tueren.Where(t => StadtTueren.HausVon(this, t) == haus).ToList();
            if (vorrat is not null)
            {
                var ein = sommerSz.HausEingangFuer(haus);
                eingaenge[i] = (ein, [.. tueren]);
                lock (vorrat.Sperre)
                {
                    if (vorrat.Pruefung.TryGetValue(haus.Id, out var alt) && alt.Gegen == gegen && alt.Ein.GleichWie(ein) && alt.Tueren.AsSpan().SequenceEqual([.. tueren]))
                    {
                        ergebnis[i] = (alt.Sommer, alt.Winter);
                        aus[i] = true;
                        return;
                    }
                }
            }
            var sommer = sommerSz.HausNetz(haus);
            var winter = winterSz.HausNetz(haus);
            ergebnis[i] = (Gemerkt(haus, Jahreszeit.Sommer, sommer, null, tueren, ref treffer),
                Gemerkt(haus, Jahreszeit.Winter, winter, sommer, tueren, ref treffer));
        });
        if (vorrat is not null)
        {
            lock (vorrat.Sperre)
            {
                for (var i = 0; i < haeuser.Count; i++)
                {
                    if (eingaenge[i] is { } e)
                    {
                        vorrat.Pruefung[haeuser[i].Id] = (e.Ein, e.Tueren, gegen, ergebnis[i].Sommer, ergebnis[i].Winter);
                    }
                }
                vorrat.PruefungUebernommen = aus.Count(x => x);
                vorrat.PruefungNeu = haeuser.Count - vorrat.PruefungUebernommen;
            }
        }
        foreach (var jz in (Jahreszeit[])[Jahreszeit.Sommer, Jahreszeit.Winter])
        {
            foreach (var e in ergebnis)
            {
                foreach (var f in jz == Jahreszeit.Sommer ? e.Sommer : e.Winter)
                {
                    if (schon.Add((f.Art, f.Haus, (int)MathF.Round(f.Ort.X * 20), (int)MathF.Round(f.Ort.Z * 20))))
                    {
                        funde.Add(f with { Text = f.Text + (jz == Jahreszeit.Winter ? " (Winter)" : "") });
                    }
                }
            }
        }
        // Gegenprobe (nur Tests, P12-677): ein absichtlich kaputtes Probehaus an dieser Stelle (nur in der Pruefung, nicht in der
        // Stadt-Datei): Glas mit Wandtextur (g, rot) und ein schwebender Kasten (f)
        if (ProbehausFuerTests is { } probe)
        {
            var (x, z) = (probe.X, probe.Y);
            var wand = new Vector3(0.69f, 0.66f, 0.62f) + new Vector3(0, Texturen.Marke(Texturen.Schicht("acg_Plaster003")), 0);
            var glasAlsWand = new Vector3(0.4f, 0.55f, 0.9f) + new Vector3(0, Texturen.Marke(Texturen.Schicht("acg_Plaster003")), 0);
            var n = new Netz();
            n.Hinzu(new Teil(TeilArt.Quader, x, 0, z, x + 4, 3, z + 4, wand));
            n.Hinzu(new Teil(TeilArt.Quader, x + 4, 1, z + 1, x + 4.02f, 2, z + 2.2f, glasAlsWand));
            n.Hinzu(new Teil(TeilArt.Quader, x + 4.3f, 1.5f, z + 2.6f, x + 4.6f, 1.8f, z + 3.2f, wand));
            funde.AddRange(Baupruefung.Pruefen("Probehaus", n, Jahreszeit.Sommer));
        }
        return funde;
    }

    /// <summary>Gegenprobe der Bauprüfung (nur Tests, AsyncLocal): Ort (x, z) eines kaputten Probehauses, null = keins.</summary>
    public static Vector2? ProbehausFuerTests { get => Probehaus.Value; set => Probehaus.Value = value; }
    private static readonly AsyncLocal<Vector2?> Probehaus = new();

    /// <summary>Werkzeug: unveraenderte Haeuser (gleiches Netz, gleiche Tueren) nicht noch einmal pruefen.</summary>
    private static List<BauFund> Gemerkt(StadtHaus haus, Jahreszeit jz, Netz netz, Netz? sommer, List<StadtTuer> tueren, ref int treffer)
    {
        // P12-684 (selbst gefunden): die Gegenproben gehoeren zum Schluessel; eine Gegenprobe, die nur die Pruefung aendert (nicht das
        // Netz), bekam sonst das gemerkte Ergebnis ohne sie (falsches Ergebnis im Test; im Programm immer leer)
        var schluessel = (haus.Id + "|" + Gegenprobe.OhneFuerTests, jz, Fingerabdruck(netz, sommer, tueren));
        lock (BauVorrat)
        {
            if (BauVorrat.TryGetValue(schluessel, out var alt))
            {
                treffer++;
                return alt;
            }
        }
        var neu = Baupruefung.Pruefen(haus.Id, netz, jz, tueren, null, sommer);
        lock (BauVorrat)
        {
            if (BauVorrat.Count > 4000)
            {
                BauVorrat.Clear();
            }
            BauVorrat[schluessel] = neu;
        }
        return neu;
    }

    private static readonly Dictionary<(string, Jahreszeit, ulong), List<BauFund>> BauVorrat = [];

    /// <summary>Fingerabdruck (FNV-1a) ueber Ecken, Indizes und Tueren: gleich = Pruefung gleich.</summary>
    private static ulong Fingerabdruck(Netz netz, Netz? sommer, List<StadtTuer> tueren)
    {
        var h = 14695981039346656037UL;
        void Mischen(ulong w) => h = (h ^ w) * 1099511628211UL;
        foreach (var n in sommer is null ? [netz] : (Netz[])[netz, sommer])
        {
            foreach (var f in n.EckenFeld)
            {
                Mischen(BitConverter.SingleToUInt32Bits(f));
            }
            foreach (var i in n.IndizesFeld)
            {
                Mischen(i);
            }
            Mischen(0xFFFFFFFFUL);
        }
        foreach (var t in tueren)
        {
            Mischen((ulong)t.GetHashCode());
        }
        return h;
    }

    /// <summary>Dieselbe Szene in einer anderen Jahreszeit (flache Kopie; die Netze faerbt erst HausNetz).</summary>
    private StadtSzene MitJahreszeit(Jahreszeit jahreszeit)
    {
        var k = (StadtSzene)MemberwiseClone();
        k.Jahreszeit = jahreszeit;
        return k;
    }
}
