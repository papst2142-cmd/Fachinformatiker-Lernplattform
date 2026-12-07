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
        if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "GPN1" || r.ReadInt32() != 1)
        {
            throw new InvalidDataException("stadt1.gpn: falsches Format");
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
