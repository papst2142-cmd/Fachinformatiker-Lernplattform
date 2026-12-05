using System.Diagnostics;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using Lernplattform.Core.Spiel.Probe;
using SkiaSharp;

namespace Lernplattform.Werkzeuge.Texturen;

/// <summary>
/// Welle G5a (A 1.50.0): packt die Texturen aus <c>inhalte_csharp/texturen/quelle/</c> (Farbe und Normal-Map je Textur, 2K JPG)
/// in eine Datei je Geraet. Aufruf: <c>Packer pc|handy|klein &lt;quelle&gt; &lt;aus&gt; [astcenc]</c>.
/// Format FLTX 1: "FLTX", Version, Art (1 = BC1+BC5, 2 = ASTC 6x6, 3 = RGBA8 ohne Normal-Map), Kantenlaenge, Schichten,
/// Stufen, mit Normal-Map (0/1), SHA-256 der Kennungsliste (32 Byte); dann je Stufe die Farbdaten aller Schichten und danach
/// die Normal-Daten aller Schichten.
/// </summary>
public static class Programm
{
    public static int Main(string[] a)
    {
        if (a.Length < 3)
        {
            Console.Error.WriteLine("Aufruf: Packer pc|handy|klein <quelle> <aus> [astcenc]");
            return 2;
        }
        try
        {
            return Packen(a);
        }
        catch (InvalidOperationException e) when (e.Message.StartsWith("FEHLER: astcenc", StringComparison.Ordinal))
        {
            Console.Error.WriteLine(e.Message);
            return 3;
        }
    }

    private static int Packen(string[] a)
    {
        var uhr = Stopwatch.StartNew();
        var (art, groesse, normal) = a[0] switch
        {
            "pc" => (1, 2048, true),
            "handy" => (2, 1024, true),
            "klein" => (3, 512, false),
            _ => throw new ArgumentException(a[0]),
        };
        var alle = Lernplattform.Core.Spiel.Probe.Texturen.Gepackt;
        var stufen = (int)Math.Log2(groesse) + 1;
        var farbe = new List<byte>[stufen];
        var tiefe = new List<byte>[stufen];
        for (var s = 0; s < stufen; s++) { farbe[s] = []; tiefe[s] = []; }
        var tmp = Path.Combine(Path.GetTempPath(), "fltx_" + Environment.ProcessId);
        Directory.CreateDirectory(tmp);
        foreach (var t in alle)
        {
            var faktor = Lernplattform.Core.Spiel.Probe.Texturen.Faktoren.GetValueOrDefault(t.Kennung, Vector3.One);
            var f = Laden(Path.Combine(a[1], t.Kennung + "_farbe.jpg"), groesse, faktor);
            for (var s = 0; s < stufen; s++)
            {
                var kante = Math.Max(1, groesse >> s);
                farbe[s].AddRange(Kodieren(art, f, kante, a.ElementAtOrDefault(3), tmp, false));
                f = s + 1 < stufen ? Halb(f, kante, false) : f;
            }
            if (normal)
            {
                var n = Laden(Path.Combine(a[1], t.Kennung + "_normal.jpg"), groesse, Vector3.One);
                for (var s = 0; s < stufen; s++)
                {
                    var kante = Math.Max(1, groesse >> s);
                    tiefe[s].AddRange(Kodieren(art, n, kante, a.ElementAtOrDefault(3), tmp, true));
                    n = s + 1 < stufen ? Halb(n, kante, true) : n;
                }
            }
            Console.WriteLine($"{t.Kennung} gepackt ({uhr.ElapsedMilliseconds} ms)");
        }
        Directory.Delete(tmp, true);
        using var aus = new BinaryWriter(File.Create(a[2]));
        aus.Write("FLTX"u8);
        aus.Write(1); aus.Write(art); aus.Write(groesse); aus.Write(alle.Count); aus.Write(stufen); aus.Write(normal ? 1 : 0);
        aus.Write(Lernplattform.Core.Spiel.Probe.Texturen.ListenPruefsumme());
        for (var s = 0; s < stufen; s++)
        {
            aus.Write(farbe[s].Count);
            aus.Write(farbe[s].ToArray());
            if (normal)
            {
                aus.Write(tiefe[s].Count);
                aus.Write(tiefe[s].ToArray());
            }
        }
        Console.WriteLine($"FERTIG {a[2]} {aus.BaseStream.Length} Byte, {uhr.ElapsedMilliseconds} ms");
        return 0;
    }

    private static byte[] Laden(string pfad, int groesse, Vector3 faktor)
    {
        using var roh = SKBitmap.Decode(pfad) ?? throw new FileNotFoundException(pfad);
        using var quadrat = roh.Resize(new SKImageInfo(groesse, groesse, SKColorType.Rgba8888, SKAlphaType.Unpremul), new SKSamplingOptions(SKCubicResampler.Mitchell))
            ?? throw new InvalidDataException(pfad);
        var px = quadrat.Bytes;
        if (faktor != Vector3.One)
        {
            for (var i = 0; i < px.Length; i += 4)
            {
                px[i] = (byte)Math.Clamp(MathF.Round(px[i] * faktor.X), 0, 255);
                px[i + 1] = (byte)Math.Clamp(MathF.Round(px[i + 1] * faktor.Y), 0, 255);
                px[i + 2] = (byte)Math.Clamp(MathF.Round(px[i + 2] * faktor.Z), 0, 255);
            }
        }
        for (var i = 3; i < px.Length; i += 4) { px[i] = 255; }
        return px;
    }

    /// <summary>Naechste Stufe: Mittel aus 2x2; Normal-Map danach wieder auf Laenge 1 gebracht.</summary>
    private static byte[] Halb(byte[] px, int kante, bool normal)
    {
        var k = Math.Max(1, kante / 2);
        var aus = new byte[k * k * 4];
        for (var y = 0; y < k; y++)
        {
            for (var x = 0; x < k; x++)
            {
                var sum = new int[4];
                for (var d = 0; d < 4; d++)
                {
                    var sx = Math.Min(kante - 1, (2 * x) + (d % 2)); var sy = Math.Min(kante - 1, (2 * y) + (d / 2));
                    for (var c = 0; c < 4; c++) { sum[c] += px[(((sy * kante) + sx) * 4) + c]; }
                }
                var o = ((y * k) + x) * 4;
                if (normal)
                {
                    var v = new Vector3((sum[0] / 4f / 127.5f) - 1, (sum[1] / 4f / 127.5f) - 1, (sum[2] / 4f / 127.5f) - 1);
                    v = v.LengthSquared() > 1e-8f ? Vector3.Normalize(v) : Vector3.UnitZ;
                    aus[o] = (byte)Math.Clamp(MathF.Round((v.X + 1) * 127.5f), 0, 255);
                    aus[o + 1] = (byte)Math.Clamp(MathF.Round((v.Y + 1) * 127.5f), 0, 255);
                    aus[o + 2] = (byte)Math.Clamp(MathF.Round((v.Z + 1) * 127.5f), 0, 255);
                    aus[o + 3] = 255;
                }
                else
                {
                    for (var c = 0; c < 4; c++) { aus[o + c] = (byte)((sum[c] + 2) / 4); }
                }
            }
        }
        return aus;
    }

    /// <summary>Bild auf mindestens 4x4 erweitern (Rand wiederholt), fuer Bloecke kleiner Stufen.</summary>
    private static (byte[] Px, int B) Vier(byte[] px, int kante)
    {
        if (kante >= 4) { return (px, kante); }
        var aus = new byte[4 * 4 * 4];
        for (var y = 0; y < 4; y++)
        {
            for (var x = 0; x < 4; x++)
            {
                Array.Copy(px, ((Math.Min(y, kante - 1) * kante) + Math.Min(x, kante - 1)) * 4, aus, ((y * 4) + x) * 4, 4);
            }
        }
        return (aus, 4);
    }

    private static byte[] Kodieren(int art, byte[] px, int kante, string? astcenc, string tmp, bool normal)
    {
        switch (art)
        {
            case 1:
            {
                var (p, b) = Vier(px, kante);
                return normal ? Bc.Bc5(p, b, b) : Bc.Bc1(p, b, b);
            }
            case 3:
                return px;
            default:
            {
                var ein = Path.Combine(tmp, "ein.png"); var aus = Path.Combine(tmp, "aus.astc");
                using (var bild = new SKBitmap(new SKImageInfo(kante, kante, SKColorType.Rgba8888, SKAlphaType.Unpremul)))
                {
                    System.Runtime.InteropServices.Marshal.Copy(px, 0, bild.GetPixels(), px.Length);
                    using var datei = File.Create(ein);
                    bild.Encode(datei, SKEncodedImageFormat.Png, 100);
                }
                Process p;
                try
                {
                    p = Process.Start(new ProcessStartInfo(astcenc ?? "astcenc", ["-cl", ein, aus, "6x6", "-medium", "-silent"]) { RedirectStandardOutput = true })!;
                }
                catch (System.ComponentModel.Win32Exception e)
                {
                    // Weisung P12-621: ohne astcenc klar abbrechen, nie still ohne Handy-Texturen weiterbauen
                    throw new InvalidOperationException("FEHLER: astcenc nicht gefunden (\"" + (astcenc ?? "astcenc")
                        + "\"): der Android-Bau packt die Texturen damit (z. B. sudo apt-get install astcenc). " + e.Message, e);
                }
                using var _ = p;
                p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0) { throw new InvalidOperationException("astcenc " + p.ExitCode); }
                var alles = File.ReadAllBytes(aus);
                return alles[16..];
            }
        }
    }
}
