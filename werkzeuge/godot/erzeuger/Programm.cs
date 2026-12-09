// Phase 1 (Weisungen GP-31 B, GP-32): Erzeuger fuer den Godot-Teil (Plan GP-14 Schritt 2). Schreibt aus dem Spiel der App
// 1:1 die Shader (StadtFlaeche.Quellen, voll und Teilprogramme Boden/Haus/Baum, als Godot-Shader), die Merkmal-Tabelle der
// Teilprogramme und die Texturen als Bildgitter fuer Godots Texture2DArray nach src/Lernplattform.Godot/daten/ (nie
// eingecheckt). Die Stadt selbst rechnet der Godot-Teil beim Start (StadtRechnen.cs). Nur Bauwerkzeug, nicht ausgeliefert.
// Uebernommen aus dem Ausleser der Godot-Probe (Zweig GP), ohne Netze, Schere und Auflagen.
using System.Numerics;
using System.Reflection;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using SkiaSharp;

namespace Lernplattform.Werkzeuge.GodotErzeuger;

public static class Programm
{
    public static int Main(string[] a)
    {
        if (a.Length < 2)
        {
            Console.Error.WriteLine("Aufruf: GodotErzeuger <repo-wurzel> <ziel-ordner> [ohne-texturen]");
            return 2;
        }
        var wurzel = Path.GetFullPath(a[0]);
        var ziel = Path.GetFullPath(a[1]);
        Directory.CreateDirectory(ziel);
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        ShaderSchreiben(ziel);
        if (!a.Contains("ohne-texturen"))
        {
            TexturenSchreiben(Path.Combine(wurzel, "inhalte_csharp", "texturen", "quelle"), ziel);
        }
        Console.WriteLine($"ENDE {uhr.ElapsedMilliseconds} ms");
        return 0;
    }

    /// <summary>Holt die Shader-Quelle des Spiels (StadtFlaeche.Quellen, intern) per Reflexion aus Lernplattform.App.</summary>
    private static void ShaderSchreiben(string ziel)
    {
        var app = Assembly.Load("Lernplattform.App");
        var typ = app.GetType("Lernplattform.Spiel.StadtFlaeche", throwOnError: true)!;
        var quellen = typ.GetMethod("Quellen", BindingFlags.NonPublic | BindingFlags.Static)!;
        var version = new Avalonia.OpenGL.GlVersion(Avalonia.OpenGL.GlProfileType.OpenGLES, 3, 0);
        // GP-16 (Compatibility zuerst): Teilprogramme Boden/Haus/Baum wie das Spiel ab A 1.53.3 (B-08, ShaderTeile): je Teil
        // ein eigener Shader, der nur den Code seiner Materialien traegt; "voll" bleibt der bisherige Shader (Dateiname gleich)
        var teile = new[] { (ShaderTeil.Voll, ""), (ShaderTeil.Boden, "_boden"), (ShaderTeil.Haus, "_haus"), (ShaderTeil.Baum, "_baum") };
        foreach (var (name0, instanzen, teil, endung) in new[] { ("stadt", false), ("instanz", true) }.SelectMany(a => teile.Select(t => (a.Item1, a.Item2, t.Item1, t.Item2))))
        {
            var name = name0 + endung;
            var t = quellen.Invoke(null, [true, version, false, instanzen, false, 3, teil])!;
            var ecke = (string)t.GetType().GetField("Item1")!.GetValue(t)!;
            var pixel = (string)t.GetType().GetField("Item2")!.GetValue(t)!;
            if (endung.Length == 0)
            {
                File.WriteAllText(Path.Combine(ziel, "spiel_" + name + "_ecke.glsl.txt"), ecke);
                File.WriteAllText(Path.Combine(ziel, "spiel_" + name + "_pixel.glsl.txt"), pixel);
            }
            var godot = GodotShader.Pixel(pixel).Replace("//ECKE", instanzen ? GodotShader.EckeInstanz(ecke) : GodotShader.EckeStadt);
            File.WriteAllText(Path.Combine(ziel, name + ".gdshader"), godot);
        }
        // Merkmale je Materialmarke (-1..127) fuer die Wahl des Teils je Dreieck in der Probe (gleiche Tabelle wie
        // ShaderTeile.MerkmalVon; Bits 1 Baum, 2 Boden, 4 Fenster)
        File.WriteAllText(Path.Combine(ziel, "shaderteile.tabelle"),
            "# ERZEUGT vom Ausleser: ShaderTeile.MerkmalVon(mat) fuer mat = -1 bis 127 (Bits 1 Baum, 2 Boden, 4 Fenster)\n"
            + string.Join(" ", Enumerable.Range(-1, 129).Select(m => ((int)ShaderTeile.MerkmalVon(m)).ToString(System.Globalization.CultureInfo.InvariantCulture))) + "\n");
        Console.WriteLine("Shader des Spiels geschrieben (voll, Boden, Haus, Baum)");
    }

    /// <summary>
    /// Texturen wie der Packer des Spiels (gleiche Liste Texturen.Gepackt, gleiche Faktoren, Mitchell), 1024er Kante wie am Handy,
    /// als Gitter mit 8 Spalten (Godot: Import "Texture2DArray", Schichten = Reihenfolge der Liste).
    /// </summary>
    private static void TexturenSchreiben(string quelle, string ziel)
    {
        const int kante = 1024, spalten = 8;
        var alle = Texturen.Gepackt;
        var zeilen = (alle.Count + spalten - 1) / spalten;
        foreach (var art in new[] { "farbe", "normal" })
        {
            using var gitter = new SKBitmap(new SKImageInfo(kante * spalten, kante * zeilen, SKColorType.Rgba8888, SKAlphaType.Unpremul));
            using (var leinwand = new SKCanvas(gitter))
            {
                leinwand.Clear(art == "normal" ? new SKColor(128, 128, 255) : SKColors.Black);
            }
            for (var i = 0; i < alle.Count; i++)
            {
                var t = alle[i];
                var faktor = art == "farbe" ? Texturen.Faktoren.GetValueOrDefault(t.Kennung, Vector3.One) : Vector3.One;
                using var roh = SKBitmap.Decode(Path.Combine(quelle, t.Kennung + "_" + art + ".jpg")) ?? throw new FileNotFoundException(t.Kennung);
                using var q = roh.Resize(new SKImageInfo(kante, kante, SKColorType.Rgba8888, SKAlphaType.Unpremul), new SKSamplingOptions(SKCubicResampler.Mitchell))!;
                var px = q.Bytes;
                if (faktor != Vector3.One)
                {
                    for (var p = 0; p < px.Length; p += 4)
                    {
                        px[p] = (byte)Math.Clamp(MathF.Round(px[p] * faktor.X), 0, 255);
                        px[p + 1] = (byte)Math.Clamp(MathF.Round(px[p + 1] * faktor.Y), 0, 255);
                        px[p + 2] = (byte)Math.Clamp(MathF.Round(px[p + 2] * faktor.Z), 0, 255);
                    }
                }
                for (var p = 3; p < px.Length; p += 4)
                {
                    px[p] = 255;
                }
                var x0 = (i % spalten) * kante;
                var y0 = (i / spalten) * kante;
                for (var y = 0; y < kante; y++)
                {
                    System.Runtime.InteropServices.Marshal.Copy(px, y * kante * 4, gitter.GetPixels() + ((((y0 + y) * kante * spalten) + x0) * 4), kante * 4);
                }
            }
            using var bild = SKImage.FromBitmap(gitter);
            using var png = bild.Encode(SKEncodedImageFormat.Png, 90);
            using var f = File.Create(Path.Combine(ziel, "texturen_" + art + ".png"));
            png.SaveTo(f);
            Console.WriteLine($"texturen_{art}.png {alle.Count} Schichten, {spalten}x{zeilen}");
        }
        File.WriteAllText(Path.Combine(ziel, "texturen.txt"), $"{alle.Count} {spalten} {zeilen}\n" + string.Join("\n", alle.Select(t => t.Kennung)) + "\n");
    }
}
