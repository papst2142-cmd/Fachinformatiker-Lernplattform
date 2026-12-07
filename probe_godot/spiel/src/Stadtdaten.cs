using System.Security.Cryptography;
using System.Text;

namespace GodotProbe;

/// <summary>
/// Liest die Datei des Auslesers (stadt1.gpn, Format GPN1). Je Netz wird die SHA-256 der Ecken- und Indexbytes
/// nachgerechnet und mit der gespeicherten verglichen (Beleg: die Netze sind bytegleich zu unseren).
/// Ecke = 9 Zahlen: Lage (3), Normale (3), Farbe mit Marken (3) wie <c>Netz.Zahlen</c> der Engine.
/// </summary>
public sealed class Stadtdaten
{
    public sealed record NetzDaten(string Name, int Art, float[] Ecken, int[] Indizes, bool PruefsummeGleich);

    public sealed record Satz(int Netz, float TanneAn, float TanneSaat, float TanneB, float TanneH, float TanneFuss, float LaubH, float[] Lagen);

    /// <summary>Stadtteil wie Stadtteile.Kachel der Engine (GP-10): Rechteck, Kugel fuer den Sichtkegel, Bereich in den
    /// Fernkaesten, festes Netz mit/ohne Kleingruen und Hausnetze (Nummern in <see cref="Netze"/>).</summary>
    public sealed record Kachel(int Spalte, int Reihe, float MinX, float MinZ, float MaxX, float MaxZ, float KugelX, float KugelY, float KugelZ, float Halb,
        int FernStart, int FernAnzahl, int FestMit, int FestOhne, int[] HausMit, int[] HausOhne)
    {
        /// <summary>Abstand eines Punkts zum Rechteck (wie Stadtteile.Kachel.Abstand).</summary>
        public float Abstand(float x, float z)
        {
            var dx = MathF.Max(MathF.Max(MinX - x, 0f), x - MaxX);
            var dz = MathF.Max(MathF.Max(MinZ - z, 0f), z - MaxZ);
            return MathF.Sqrt((dx * dx) + (dz * dz));
        }
    }

    public int Format;
    public readonly List<Kachel> Kacheln = [];
    public readonly List<bool> SatzGruen = [];
    public float Nah = 24f, NahWeg = 28f;
    public string Titel = "";
    public float Breite, Tiefe, Meter;
    public readonly List<NetzDaten> Netze = [];
    public readonly List<Satz> Saetze = [];
    public readonly List<(float X, float Y, float Z)> Lampen = [];
    public byte[]? LichtRg;
    public int LichtBreite, LichtHoehe;
    public float LichtX, LichtZ, LichtZelle;
    public double Schritt;
    public int Spalten, Zeilen;
    public byte[] Frei = [];
    public float[] Boden = [];
    public float StartX, StartZ;
    public readonly List<float[]> Tageslicht = [];

    public int PruefsummenGleich => Netze.Count(n => n.PruefsummeGleich);

    public static Stadtdaten Lesen(byte[] alles)
    {
        var d = new Stadtdaten();
        using var r = new BinaryReader(new MemoryStream(alles));
        if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "GPN1")
        {
            throw new InvalidDataException("stadt1.gpn: falsches Format");
        }
        d.Format = r.ReadInt32();
        if (d.Format != 2)
        {
            throw new InvalidDataException("stadt1.gpn: Format " + d.Format + " (erwartet 2, Ausleser neu laufen lassen)");
        }
        d.Titel = Text(r);
        d.Breite = r.ReadSingle();
        d.Tiefe = r.ReadSingle();
        d.Meter = r.ReadSingle();
        var anzahl = r.ReadInt32();
        for (var i = 0; i < anzahl; i++)
        {
            var name = Text(r);
            var art = r.ReadInt32();
            var ecken = r.ReadInt32();
            var eb = r.ReadBytes(ecken * 9 * 4);
            var ix = r.ReadInt32();
            var ib = r.ReadBytes(ix * 4);
            var soll = r.ReadBytes(32);
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            sha.AppendData(eb);
            sha.AppendData(ib);
            var gleich = sha.GetHashAndReset().AsSpan().SequenceEqual(soll);
            var ef = new float[ecken * 9];
            Buffer.BlockCopy(eb, 0, ef, 0, eb.Length);
            var xf = new int[ix];
            Buffer.BlockCopy(ib, 0, xf, 0, ib.Length);
            d.Netze.Add(new NetzDaten(name, art, ef, xf, gleich));
        }
        var saetze = r.ReadInt32();
        for (var i = 0; i < saetze; i++)
        {
            var netz = r.ReadInt32();
            var w = new float[6];
            for (var k = 0; k < 6; k++)
            {
                w[k] = r.ReadSingle();
            }
            var lagen = r.ReadInt32();
            var lf = new float[lagen * 16];
            Buffer.BlockCopy(r.ReadBytes(lagen * 64), 0, lf, 0, lagen * 64);
            d.Saetze.Add(new Satz(netz, w[0], w[1], w[2], w[3], w[4], w[5], lf));
        }
        var lampen = r.ReadInt32();
        for (var i = 0; i < lampen; i++)
        {
            d.Lampen.Add((r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
        }
        if (r.ReadInt32() == 1)
        {
            d.LichtBreite = r.ReadInt32();
            d.LichtHoehe = r.ReadInt32();
            d.LichtX = r.ReadSingle();
            d.LichtZ = r.ReadSingle();
            d.LichtZelle = r.ReadSingle();
            d.LichtRg = r.ReadBytes(r.ReadInt32());
        }
        d.Schritt = r.ReadDouble();
        d.Spalten = r.ReadInt32();
        d.Zeilen = r.ReadInt32();
        d.Frei = r.ReadBytes(((d.Spalten * d.Zeilen) + 7) / 8);
        d.Boden = new float[d.Spalten * d.Zeilen];
        Buffer.BlockCopy(r.ReadBytes(d.Boden.Length * 4), 0, d.Boden, 0, d.Boden.Length * 4);
        d.StartX = r.ReadSingle();
        d.StartZ = r.ReadSingle();
        var tl = r.ReadInt32();
        for (var i = 0; i < tl; i++)
        {
            var w = new float[8];
            for (var k = 0; k < 8; k++)
            {
                w[k] = r.ReadSingle();
            }
            d.Tageslicht.Add(w);
        }
        var kacheln = r.ReadInt32();
        for (var i = 0; i < kacheln; i++)
        {
            var sp = r.ReadInt32();
            var re = r.ReadInt32();
            var f = new float[8];
            for (var k = 0; k < 8; k++)
            {
                f[k] = r.ReadSingle();
            }
            var fs = r.ReadInt32();
            var fa = r.ReadInt32();
            var mit = r.ReadInt32();
            var ohne = r.ReadInt32();
            var hm = new int[r.ReadInt32()];
            for (var k = 0; k < hm.Length; k++) { hm[k] = r.ReadInt32(); }
            var ho = new int[r.ReadInt32()];
            for (var k = 0; k < ho.Length; k++) { ho[k] = r.ReadInt32(); }
            d.Kacheln.Add(new Kachel(sp, re, f[0], f[1], f[2], f[3], f[4], f[5], f[6], f[7], fs, fa, mit, ohne, hm, ho));
        }
        var sg = r.ReadInt32();
        for (var i = 0; i < sg; i++)
        {
            d.SatzGruen.Add(r.ReadInt32() == 1);
        }
        d.Nah = r.ReadSingle();
        d.NahWeg = r.ReadSingle();
        return d;
    }

    private static string Text(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));

    /// <summary>Darf die Figur hier stehen (Laufraster der Engine, Zelle frei)?</summary>
    public bool KannStehen(float x, float z)
    {
        if (x < 0 || z < 0)
        {
            return false;
        }
        var sx = (int)(x / Schritt);
        var sz = (int)(z / Schritt);
        if (sx >= Spalten || sz >= Zeilen)
        {
            return false;
        }
        var i = (sz * Spalten) + sx;
        return (Frei[i / 8] & (1 << (i % 8))) != 0;
    }

    /// <summary>Naechste Stelle, an der die Figur stehen darf (Mitte einer freien Zelle), Suche in Ringen.</summary>
    public (float X, float Z) NaechsteFrei(float x, float z)
    {
        for (var r = 0; r < 200; r++)
        {
            (float X, float Z)? best = null;
            var bestD = float.MaxValue;
            for (var dz = -r; dz <= r; dz++)
            {
                for (var dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r)
                    {
                        continue;
                    }
                    var px = (float)((((int)(x / Schritt)) + dx + 0.5) * Schritt);
                    var pz = (float)((((int)(z / Schritt)) + dz + 0.5) * Schritt);
                    var d = ((px - x) * (px - x)) + ((pz - z) * (pz - z));
                    if (KannStehen(px, pz) && d < bestD)
                    {
                        (best, bestD) = ((px, pz), d);
                    }
                }
            }
            if (best is { } b)
            {
                return b;
            }
        }
        return (x, z);
    }

    /// <summary>Bodenhoehe (Gelaende) an der Zelle.</summary>
    public float BodenAn(float x, float z)
    {
        var sx = Math.Clamp((int)(x / Schritt), 0, Spalten - 1);
        var sz = Math.Clamp((int)(z / Schritt), 0, Zeilen - 1);
        return Boden[(sz * Spalten) + sx];
    }

    /// <summary>Licht der Engine (Tageslicht.Fuer, Winter) zur Spielminute, je 10 Minuten.</summary>
    public float[] LichtUm(int minute) => Tageslicht[Math.Clamp(minute / 10, 0, Tageslicht.Count - 1)];
}
