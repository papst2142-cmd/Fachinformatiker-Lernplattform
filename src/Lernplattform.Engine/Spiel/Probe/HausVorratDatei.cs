using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.54.0 (Weisung H-01 Punkt 1a): Datei mit fertigen Hausnetzen (Vorrat-Datei) fuer den <see cref="HausVorrat"/>. Aufbau:
/// "FIHV", Format (int), Anzahl (int), dann je Eintrag Schluessel (32 Bytes SHA-256), Laenge (int) und das Abbild des Netzes
/// (<see cref="Netz.Abbild"/>, Deflate). Die Eintraege stehen nach Schluessel sortiert. Erzeugt nur mit dem Test
/// <c>HausVorratDateiTests.Schreiben_NurMitSchalter</c> (werkzeuge/stadtbau/hausvorrat.sh), nie von Hand; der feste Test prueft
/// jeden Eintrag gegen den frischen Bau.
/// </summary>
public sealed class HausVorratDatei
{
    /// <summary>Name der Datei (Ordner der Fassungen, im Programm eingebettet).</summary>
    public const string Datei = "inhalte_csharp/spiel/hausvorrat/hausnetze.fihv";

    /// <summary>Formatnummer; eine neuere ist ein klarer Fehler.</summary>
    public const int Format = 2;

    private static ReadOnlySpan<byte> Kopf => "FIHV"u8;

    private readonly byte[] _daten;
    private readonly Dictionary<string, (int Von, int Laenge)> _eintraege = new(StringComparer.Ordinal);

    private HausVorratDatei(byte[] daten) => _daten = daten;

    /// <summary>Anzahl der Netze in der Datei.</summary>
    public int Anzahl => _eintraege.Count;

    /// <summary>Schluessel aller Netze (Text wie <see cref="HausVorrat"/>).</summary>
    public IEnumerable<string> Schluessel => _eintraege.Keys;

    /// <summary>Datei lesen (nur das Verzeichnis; die Netze werden erst beim Holen entpackt).</summary>
    public static HausVorratDatei Lesen(byte[] daten)
    {
        var d = new HausVorratDatei(daten);
        if (daten.Length < 12 || !daten.AsSpan(0, 4).SequenceEqual(Kopf))
        {
            throw new InvalidDataException("Hausnetz-Vorrat: kein FIHV-Kopf.");
        }
        var format = BitConverter.ToInt32(daten, 4);
        if (format != Format)
        {
            throw new InvalidDataException($"Hausnetz-Vorrat hat Format {format}, dieses Programm kennt nur Format {Format}.");
        }
        var anzahl = BitConverter.ToInt32(daten, 8);
        var o = 12;
        for (var i = 0; i < anzahl; i++)
        {
            var schluessel = Convert.ToHexString(daten, o, 32);
            var laenge = BitConverter.ToInt32(daten, o + 32);
            d._eintraege[schluessel] = (o + 36, laenge);
            o += 36 + laenge;
        }
        return o == daten.Length ? d : throw new InvalidDataException("Hausnetz-Vorrat: Laenge passt nicht.");
    }

    /// <summary>Abbild zu einem Schluessel entpacken (Bytes ohne Deflate), null wenn nicht in der Datei.</summary>
    public byte[]? Roh(string schluessel)
    {
        if (!_eintraege.TryGetValue(schluessel, out var e))
        {
            return null;
        }
        using var ein = new DeflateStream(new MemoryStream(_daten, e.Von, e.Laenge), CompressionMode.Decompress);
        using var aus = new MemoryStream();
        ein.CopyTo(aus);
        return aus.ToArray();
    }

    internal Netz.Abbild? Holen(string schluessel) => Roh(schluessel) is { } roh ? AbbildLesen(roh) : null;

    /// <summary>Datei schreiben (Eintraege nach Schluessel sortiert).</summary>
    internal static byte[] Schreiben(IReadOnlyDictionary<string, Netz.Abbild> netze)
    {
        using var aus = new MemoryStream();
        var w = new BinaryWriter(aus);
        w.Write(Kopf);
        w.Write(Format);
        w.Write(netze.Count);
        foreach (var (schluessel, a) in netze.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            w.Write(Convert.FromHexString(schluessel));
            using var gepackt = new MemoryStream();
            using (var z = new DeflateStream(gepackt, CompressionLevel.SmallestSize, leaveOpen: true))
            {
                z.Write(AbbildBytes(a));
            }
            w.Write((int)gepackt.Length);
            w.Write(gepackt.ToArray());
        }
        w.Flush();
        return aus.ToArray();
    }

    /// <summary>Abbild als Bytes (ohne Deflate); gleiche Abbilder = gleiche Bytes.</summary>
    internal static byte[] AbbildBytes(Netz.Abbild a)
    {
        if (a.Faerbung is not null)
        {
            throw new InvalidOperationException("Hausnetz-Vorrat: ein Netz mit Faerbung laesst sich nicht speichern.");
        }
        using var aus = new MemoryStream();
        var w = new BinaryWriter(aus);
        w.Write(a.Ecken.Length);
        w.Write(MemoryMarshal.AsBytes(a.Ecken.AsSpan()));
        w.Write(a.Indizes.Length);
        w.Write(MemoryMarshal.AsBytes(a.Indizes.AsSpan()));
        Vektoren(w, a.LeuchtFenster);
        w.Write(a.FensterScheiben);
        w.Write(a.Geteilt);
        w.Write(a.StossEcken.Von);
        w.Write(a.StossEcken.Bis);
        w.Write(a.StossGanz?.Count ?? -1);
        foreach (var (k, (p, q, r)) in a.StossGanz ?? [])
        {
            w.Write(k);
            Vektor(w, p);
            Vektor(w, q);
            Vektor(w, r);
        }
        Zahlen(w, a.StossGeaendert);
        w.Write(a.Zellen?.Length ?? -1);
        foreach (var z in a.Zellen ?? [])
        {
            w.Write(z.Start);
            w.Write(z.Anzahl);
            Vektor(w, z.Mitte);
            w.Write(z.Halb);
        }
        w.Write(a.OhneSchneeSplitter);
        w.Write(a.UnterseiteBis.HasValue);
        w.Write(a.UnterseiteBis ?? 0f);
        w.Write(a.UnterseitenWeg);
        Bereiche(w, a.Raender);
        Zahlen(w, a.RandAussen);
        Vektoren(w, a.Sommer);
        Bereiche(w, a.Baeume);
        Bereiche(w, a.OhneStoss);
        Vektoren(w, a.Ur);
        Zahlen(w, a.PlattenOben);
        w.Write(a.EigeneEcken.HasValue);
        w.Write(a.EigeneEcken ?? 0);
        // Format 2 (A 1.54.0, H-05): Scheiben, die leuchten koennen, und Fenster mit Licht nach dem Bau
        Zahlen(w, a.Unteilbar);
        w.Write(a.FensterKandidaten.Length);
        foreach (var k in a.FensterKandidaten)
        {
            w.Write(k.Reihe);
            Vektor(w, k.WertOrt);
            Vektor(w, k.Mitte);
            w.Write(k.Von);
            w.Write(k.Bis);
        }
        w.Write(a.Kopien?.Length ?? -1);
        foreach (var (neu, quelle) in a.Kopien ?? [])
        {
            w.Write(neu);
            w.Write(quelle);
        }
        w.Flush();
        return aus.ToArray();
    }

    internal static Netz.Abbild AbbildLesen(byte[] roh)
    {
        var r = new BinaryReader(new MemoryStream(roh));
        var ecken = new float[r.ReadInt32()];
        r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(ecken.AsSpan()));
        var indizes = new uint[r.ReadInt32()];
        r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(indizes.AsSpan()));
        var leucht = VektorenLesen(r) ?? [];
        var fensterScheiben = r.ReadInt32();
        var geteilt = r.ReadInt32();
        var stossEcken = (r.ReadInt32(), r.ReadInt32());
        var n = r.ReadInt32();
        Dictionary<int, (Vector3, Vector3, Vector3)>? ganz = n < 0 ? null : new(n);
        for (var i = 0; i < n; i++)
        {
            ganz![r.ReadInt32()] = (VektorLesen(r), VektorLesen(r), VektorLesen(r));
        }
        var geaendert = ZahlenLesen(r);
        n = r.ReadInt32();
        Netz.Zelle[]? zellen = n < 0 ? null : new Netz.Zelle[n];
        for (var i = 0; i < n; i++)
        {
            zellen![i] = new Netz.Zelle(r.ReadInt32(), r.ReadInt32(), VektorLesen(r), r.ReadSingle());
        }
        var ohneSplitter = r.ReadBoolean();
        var mitUnterseite = r.ReadBoolean();
        var unterseite = r.ReadSingle();
        var a = new Netz.Abbild
        {
            Ecken = ecken,
            Indizes = indizes,
            LeuchtFenster = leucht,
            FensterScheiben = fensterScheiben,
            Geteilt = geteilt,
            StossEcken = stossEcken,
            StossGanz = ganz,
            StossGeaendert = geaendert,
            Zellen = zellen,
            OhneSchneeSplitter = ohneSplitter,
            UnterseiteBis = mitUnterseite ? unterseite : null,
            UnterseitenWeg = r.ReadInt32(),
            Raender = BereicheLesen(r) ?? [],
            RandAussen = ZahlenLesen(r) ?? [],
            Sommer = VektorenLesen(r),
            Baeume = BereicheLesen(r),
            OhneStoss = BereicheLesen(r),
            Ur = VektorenLesen(r),
            PlattenOben = ZahlenLesen(r),
        };
        var mitEigene = r.ReadBoolean();
        var eigene = r.ReadInt32();
        a.EigeneEcken = mitEigene ? eigene : null;
        a.Unteilbar = ZahlenLesen(r);
        var nk = r.ReadInt32();
        a.FensterKandidaten = new Netz.FensterKandidat[nk];
        for (var i = 0; i < nk; i++)
        {
            a.FensterKandidaten[i] = new Netz.FensterKandidat(r.ReadInt32(), VektorLesen(r), VektorLesen(r), r.ReadInt32(), r.ReadInt32());
        }
        var nkop = r.ReadInt32();
        if (nkop >= 0)
        {
            a.Kopien = new (int, int)[nkop];
            for (var i = 0; i < nkop; i++)
            {
                a.Kopien[i] = (r.ReadInt32(), r.ReadInt32());
            }
        }
        return r.BaseStream.Position == roh.Length ? a : throw new InvalidDataException("Hausnetz-Vorrat: Eintrag zu lang.");
    }

    private static void Vektor(BinaryWriter w, Vector3 v)
    {
        w.Write(v.X);
        w.Write(v.Y);
        w.Write(v.Z);
    }

    private static Vector3 VektorLesen(BinaryReader r) => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    private static void Vektoren(BinaryWriter w, Vector3[]? v)
    {
        w.Write(v?.Length ?? -1);
        foreach (var x in v ?? [])
        {
            Vektor(w, x);
        }
    }

    private static Vector3[]? VektorenLesen(BinaryReader r)
    {
        var n = r.ReadInt32();
        if (n < 0)
        {
            return null;
        }
        var v = new Vector3[n];
        for (var i = 0; i < n; i++)
        {
            v[i] = VektorLesen(r);
        }
        return v;
    }

    private static void Zahlen(BinaryWriter w, int[]? z)
    {
        w.Write(z?.Length ?? -1);
        foreach (var x in z ?? [])
        {
            w.Write(x);
        }
    }

    private static int[]? ZahlenLesen(BinaryReader r)
    {
        var n = r.ReadInt32();
        if (n < 0)
        {
            return null;
        }
        var z = new int[n];
        for (var i = 0; i < n; i++)
        {
            z[i] = r.ReadInt32();
        }
        return z;
    }

    private static void Bereiche(BinaryWriter w, (int Von, int Bis)[]? b)
    {
        w.Write(b?.Length ?? -1);
        foreach (var (von, bis) in b ?? [])
        {
            w.Write(von);
            w.Write(bis);
        }
    }

    private static (int Von, int Bis)[]? BereicheLesen(BinaryReader r)
    {
        var n = r.ReadInt32();
        if (n < 0)
        {
            return null;
        }
        var b = new (int, int)[n];
        for (var i = 0; i < n; i++)
        {
            b[i] = (r.ReadInt32(), r.ReadInt32());
        }
        return b;
    }
}
