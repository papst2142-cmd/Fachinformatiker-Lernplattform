using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.54.0 (Weisung P12-693 Abschnitt 3, Hausbau schneller): ein Abbild eines fertigen Netzes mit allem, was es traegt (Ecken,
/// Indizes, jedes weitere Feld und die Merklisten der Baupruefung). Aus dem Abbild entsteht jederzeit ein neues Netz, das dem
/// gemerkten gleich ist (Grundlage des Hausnetz-Vorrats, <see cref="HausVorrat"/>). <see cref="Felder"/> nennt alle Felder des
/// Netzes; kommt ein neues dazu, ist der Test <c>HausVorratTests</c> rot, bis es hier mitkopiert wird.
/// </summary>
public sealed partial class Netz
{
    /// <summary>Alle Felder eines Netzes, die das Abbild kopiert (Name wie im Code; Pruefung per Reflection im Test).</summary>
    public static readonly IReadOnlyList<string> Felder =
    [
        "<LeuchtFenster>k__BackingField", "<FensterScheiben>k__BackingField", "<Geteilt>k__BackingField", "<StossEcken>k__BackingField",
        "<StossGanz>k__BackingField", "<StossGeaendert>k__BackingField", "<Zellen>k__BackingField", "_ecken", "_indizes",
        "<Faerbung>k__BackingField", "<OhneSchneeSplitter>k__BackingField", "<UnterseiteBis>k__BackingField",
        "<UnterseitenWeg>k__BackingField", "_raender", "_randAussen", "_sommer", "<FensterKandidaten>k__BackingField", "_kopien",
    ];

    /// <summary>Gemerkter Stand eines Netzes (alle Felder kopiert, nie geaendert).</summary>
    internal sealed class Abbild
    {
        public required float[] Ecken;
        public required uint[] Indizes;
        public required Vector3[] LeuchtFenster;
        public int FensterScheiben;
        public int Geteilt;
        public (int Von, int Bis) StossEcken;
        public Dictionary<int, (Vector3 A, Vector3 B, Vector3 C)>? StossGanz;
        public int[]? StossGeaendert;
        public Zelle[]? Zellen;
        public Func<Vector3, float, float, Vector3>? Faerbung;
        public bool OhneSchneeSplitter;
        public float? UnterseiteBis;
        public int UnterseitenWeg;
        public required (int Von, int Bis)[] Raender;
        public required int[] RandAussen;
        public Vector3[]? Sommer;
        // Merklisten der Baupruefung (nur Werkzeug und Tests lesen sie; ein Netz aus dem Vorrat traegt sie wie ein frisch gebautes)
        public (int Von, int Bis)[]? Baeume;
        public (int Von, int Bis)[]? OhneStoss;
        public Vector3[]? Ur;
        public int[]? PlattenOben;
        public int? EigeneEcken;
        // A 1.54.0 (H-05): Scheiben, die leuchten koennen (Glas der Modelle, Ecken), und Fenster mit Licht nach dem Bau
        public int[]? Unteilbar;
        public FensterKandidat[] FensterKandidaten = [];
        public (int Neu, int Quelle)[]? Kopien;

        /// <summary>Speicher des Abbilds in Bytes (ungefaehr, fuer die Obergrenze des Vorrats).</summary>
        public long Bytes => (Ecken.Length * 4L) + (Indizes.Length * 4L) + ((Ur?.Length ?? 0) * 12L) + ((Sommer?.Length ?? 0) * 12L) + 512;
    }

    /// <summary>Abbild dieses Netzes (alle Felder kopiert; das Netz bleibt, wie es ist).</summary>
    internal Abbild AbbildNehmen() => new()
    {
        Ecken = [.. _ecken],
        Indizes = [.. _indizes],
        LeuchtFenster = [.. LeuchtFenster],
        FensterScheiben = FensterScheiben,
        Geteilt = Geteilt,
        StossEcken = StossEcken,
        StossGanz = StossGanz is null ? null : new(StossGanz),
        StossGeaendert = StossGeaendert is null ? null : [.. StossGeaendert],
        Zellen = Zellen is null ? null : [.. Zellen],
        Faerbung = Faerbung,
        OhneSchneeSplitter = OhneSchneeSplitter,
        UnterseiteBis = UnterseiteBis,
        UnterseitenWeg = UnterseitenWeg,
        Raender = [.. _raender],
        RandAussen = [.. _randAussen],
        Sommer = _sommer is null ? null : [.. _sommer],
        Baeume = Baupruefung.Baeume.TryGetValue(this, out var b) ? [.. b] : null,
        OhneStoss = Baupruefung.OhneStoss.TryGetValue(this, out var o) ? [.. o] : null,
        Ur = Baupruefung.Ur.TryGetValue(this, out var u) ? [.. u] : null,
        PlattenOben = Baupruefung.PlattenOben.TryGetValue(this, out var p) ? [.. p] : null,
        EigeneEcken = Baupruefung.EigeneEcken.TryGetValue(this, out var ee) ? ee.Value : null,
        Unteilbar = Baupruefung.Unteilbar.TryGetValue(this, out var ut) ? [.. ut.Order()] : null,
        FensterKandidaten = [.. FensterKandidaten],
        Kopien = _kopien is null ? null : [.. _kopien],
    };

    /// <summary>Neues Netz aus einem Abbild (alle Felder neu kopiert, das Abbild bleibt unberuehrt).</summary>
    internal static Netz AusAbbild(Abbild a)
    {
        var n = new Netz { OhneSchneeSplitter = a.OhneSchneeSplitter, UnterseiteBis = a.UnterseiteBis, Faerbung = a.Faerbung };
        n._ecken.AddRange(a.Ecken);
        n._indizes.AddRange(a.Indizes);
        n.LeuchtFenster = [.. a.LeuchtFenster];
        n.FensterScheiben = a.FensterScheiben;
        n.Geteilt = a.Geteilt;
        n.StossEcken = a.StossEcken;
        n.StossGanz = a.StossGanz is null ? null : new(a.StossGanz);
        n.StossGeaendert = a.StossGeaendert is null ? null : [.. a.StossGeaendert];
        n.Zellen = a.Zellen is null ? null : [.. a.Zellen];
        n.UnterseitenWeg = a.UnterseitenWeg;
        n._raender.AddRange(a.Raender);
        n._randAussen.UnionWith(a.RandAussen);
        n._sommer = a.Sommer is null ? null : [.. a.Sommer];
        if (a.Baeume is not null) { Baupruefung.Baeume.AddOrUpdate(n, [.. a.Baeume]); }
        if (a.OhneStoss is not null) { Baupruefung.OhneStoss.AddOrUpdate(n, [.. a.OhneStoss]); }
        if (a.Ur is not null) { Baupruefung.Ur.AddOrUpdate(n, [.. a.Ur]); }
        if (a.PlattenOben is not null) { Baupruefung.PlattenOben.AddOrUpdate(n, [.. a.PlattenOben]); }
        if (a.EigeneEcken is { } e) { Baupruefung.EigeneEcken.AddOrUpdate(n, new(e)); }
        if (a.Unteilbar is not null) { Baupruefung.Unteilbar.AddOrUpdate(n, [.. a.Unteilbar]); }
        n.FensterKandidaten = [.. a.FensterKandidaten];
        n._kopien = a.Kopien is null ? null : [.. a.Kopien];
        return n;
    }

    /// <summary>
    /// Den ganzen Stand dieses Netzes in den Schluessel schreiben (Ecken bitgenau, Indizes, alle Felder ausser der Faerbung, die
    /// der Aufrufer ueber die Jahreszeit traegt, und die Merklisten der Baupruefung). Gleicher Stand = gleiche Bytes.
    /// </summary>
    internal void InSchluessel(IncrementalHash h)
    {
        Zahl(h, _ecken.Count);
        h.AppendData(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(_ecken)));
        Zahl(h, _indizes.Count);
        h.AppendData(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(_indizes)));
        Zahl(h, LeuchtFenster.Count);
        foreach (var v in LeuchtFenster) { Vektor(h, v); }
        Zahl(h, FensterScheiben);
        Zahl(h, Geteilt);
        Zahl(h, StossEcken.Von);
        Zahl(h, StossEcken.Bis);
        Zahl(h, StossGanz?.Count ?? -1);
        foreach (var (k, (a, b, c)) in StossGanz ?? [])
        {
            Zahl(h, k);
            Vektor(h, a);
            Vektor(h, b);
            Vektor(h, c);
        }
        Zahl(h, StossGeaendert?.Count ?? -1);
        foreach (var d in StossGeaendert ?? []) { Zahl(h, d); }
        Zahl(h, Zellen?.Count ?? -1);
        foreach (var z in Zellen ?? [])
        {
            Zahl(h, z.Start);
            Zahl(h, z.Anzahl);
            Vektor(h, z.Mitte);
            Zahl(h, BitConverter.SingleToInt32Bits(z.Halb));
        }
        Zahl(h, Faerbung is null ? 0 : 1);
        Zahl(h, OhneSchneeSplitter ? 1 : 0);
        Zahl(h, UnterseiteBis is { } ub ? BitConverter.SingleToInt32Bits(ub) : -1);
        Zahl(h, UnterseiteBis is null ? 0 : 1);
        Zahl(h, UnterseitenWeg);
        Bereiche(h, _raender);
        Zahl(h, _randAussen.Count);
        foreach (var r in _randAussen.Order()) { Zahl(h, r); }
        Zahl(h, _sommer?.Count ?? -1);
        foreach (var v in _sommer ?? []) { Vektor(h, v); }
        Bereiche(h, Baupruefung.Baeume.TryGetValue(this, out var b0) ? b0 : null);
        Bereiche(h, Baupruefung.OhneStoss.TryGetValue(this, out var o0) ? o0 : null);
        Zahl(h, Baupruefung.Ur.TryGetValue(this, out var u0) ? u0.Length : -1);
        foreach (var v in u0 ?? []) { Vektor(h, v); }
        Zahl(h, Baupruefung.PlattenOben.TryGetValue(this, out var p0) ? p0.Count : -1);
        foreach (var d in (p0 ?? []).Order()) { Zahl(h, d); }
        Zahl(h, Baupruefung.EigeneEcken.TryGetValue(this, out var e0) ? e0.Value : -1);
        Zahl(h, Baupruefung.Unteilbar.TryGetValue(this, out var ut0) ? ut0.Count : -1);
        foreach (var d in (ut0 ?? []).Order()) { Zahl(h, d); }
        Zahl(h, FensterKandidaten.Count);
        foreach (var k in FensterKandidaten)
        {
            Zahl(h, k.Reihe);
            Vektor(h, k.WertOrt);
            Vektor(h, k.Mitte);
            Zahl(h, k.Von);
            Zahl(h, k.Bis);
        }
        Zahl(h, _kopien?.Count ?? -1);
        foreach (var (neu, quelle) in _kopien ?? [])
        {
            Zahl(h, neu);
            Zahl(h, quelle);
        }
    }

    internal static void Zahl(IncrementalHash h, int x)
    {
        Span<byte> b = stackalloc byte[4];
        BitConverter.TryWriteBytes(b, x);
        h.AppendData(b);
    }

    internal static void Vektor(IncrementalHash h, Vector3 v)
    {
        Zahl(h, BitConverter.SingleToInt32Bits(v.X));
        Zahl(h, BitConverter.SingleToInt32Bits(v.Y));
        Zahl(h, BitConverter.SingleToInt32Bits(v.Z));
    }

    internal static void Bereiche(IncrementalHash h, IReadOnlyList<(int Von, int Bis)>? liste)
    {
        Zahl(h, liste?.Count ?? -1);
        foreach (var (von, bis) in liste ?? [])
        {
            Zahl(h, von);
            Zahl(h, bis);
        }
    }
}
