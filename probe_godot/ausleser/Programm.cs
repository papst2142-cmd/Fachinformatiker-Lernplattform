// Godot-Probe Stufe 0 (Weisung GP-01): Ausleser.
// Baut Stadt 1 (geltende Fassung, aktiv.json) mit unserer Engine GENAU wie das Spiel (StadtSzene.Bauen + Vorbereiten,
// Winter, Fest wie im Start-Test) und schreibt die fertigen Netze in eine Datei fuer Godot. Je Netz steht eine SHA-256 der
// Ecken- und Indexbytes dabei; die Godot-Probe rechnet sie beim Laden nach (Beleg: bytegleich zu unseren Netzen).
// Dazu: Texturen als zwei Bildgitter (Farbe, Normal-Map) fuer Godots Texture2DArray-Import, Lichtkarte (Schatten/Saum),
// Laternen, Laufraster, Startpunkt, Tageslicht-Tabelle und der Pixel-Shader des Spiels (als GLSL, Godot-Probe setzt ihn um).
// Aendert keine Datei der Lernplattform.
using System.Numerics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using SkiaSharp;

namespace GodotProbe.Ausleser;

public static class Programm
{
    public static int Main(string[] a)
    {
        if (a.Length < 2)
        {
            Console.Error.WriteLine("Aufruf: Ausleser <repo-wurzel> <ziel-ordner> [ohne-texturen]");
            return 2;
        }
        var wurzel = Path.GetFullPath(a[0]);
        var ziel = Path.GetFullPath(a[1]);
        Directory.CreateDirectory(ziel);
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        byte[]? Lesen(string pfad)
        {
            var p = Path.Combine(wurzel, pfad.Replace('/', Path.DirectorySeparatorChar));
            return File.Exists(p) ? File.ReadAllBytes(p) : null;
        }
        byte[] Muss(string pfad) => Lesen(pfad) ?? throw new FileNotFoundException(pfad);

        // wie SpielStart (App): Fassung, breite Grundrisse, geaenderte Raeume, Inhalt mit Moebeln
        var lernen = Lernplattform.Core.Inhalte.Lerninhalte.Laden(Path.Combine(wurzel, "inhalte"));
        SpielThemen.Standard ??= new SpielThemen(lernen);
        var breit = GrundrisseBreit.Lesen(Lesen(GrundrisseBreit.Datei));
        // GP-10: mit "karte=<datei.fistadt>" eine andere Karte (Testkarte des Start-Tests) statt Stadt 1
        var kartePfad = a.FirstOrDefault(x => x.StartsWith("karte=", StringComparison.Ordinal))?["karte=".Length..];
        var fassung = SpielRaumErsatz.Fassung(GrundrisseBreit.Fassung(kartePfad is null ? AktiveFassung.Laden(Lesen) : StadtFassung.Lesen(File.ReadAllBytes(kartePfad)), breit));
        var karte = PythonJson.Utf8(PythonJson.Standard(fassung.Karte));
        var inhalt0 = SpielInhalt.Laden(name => name == "orte" ? karte : Lesen("inhalte/spiel/" + name + ".json"), null);
        var mitMoebeln = Geschaefte.NeueMoebelEinfuegen(inhalt0, Py.Lesen(Muss("inhalte_csharp/spiel/geschaefte.json")) as PyObjekt);
        var inhalt = SpielRaumErsatz.Inhalt(GrundrisseBreit.Einsetzen(mitMoebeln, GrundrisseBreit.Inhalt, breit), fassung);
        var stadt = fassung.StadtFuer(inhalt);
        var feste = Py.Lesen(Muss("inhalte_csharp/spiel/festzeiten.json")) as PyObjekt;
        var grafik = GrafikBibliothek.Laden(Muss("inhalte_csharp/grafik/modelle.bin"),
                Encoding.UTF8.GetString(Muss("inhalte_csharp/grafik/modelle.json")),
                Encoding.UTF8.GetString(Muss("inhalte_csharp/grafik/zuordnung.json")))
            .Mit(GrafikBibliothek.KatalogLaden(Muss("inhalte_csharp/grafik/katalog_verbaut.bin"),
                Encoding.UTF8.GetString(Muss("inhalte_csharp/grafik/katalog_verbaut.json"))));
        var ablauf = new Spielablauf(stadt.Inhalt);
        ablauf.Profil("Probe", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
        var ladenMs = uhr.ElapsedMilliseconds;
        // GP-25 (nur lokal fuer Fotos Sommer/Winter): GP_JAHRESZEIT=sommer baut die Stadt im Sommer; Standard Winter wie bisher
        var jahreszeit = Environment.GetEnvironmentVariable("GP_JAHRESZEIT") == "sommer" ? Jahreszeit.Sommer : Jahreszeit.Winter;
        var szene = StadtSzene.Bauen(stadt, ablauf.Stand, grafik, Festzeit.Weihnachten, feste, jahreszeit);
        var fertig = szene.Vorbereiten();
        var bauMs = uhr.ElapsedMilliseconds - ladenMs;
        Console.WriteLine($"Stadt 1 Fassung {fassung.Nummer}: geladen {ladenMs} ms, gebaut {bauMs} ms, Haeuser {fertig.Haeuser.Count}");

        if (a.Contains("vergleich-kacheln"))
        {
            KachelVergleich.Zeigen(szene, fertig);
            return 0;
        }
        // GP-10: wie das Spiel MIT Nachladen (StadtFlaeche.NachladenZeichnen): Boden, Fernkaesten, je Stadtteil (Kachel) das feste
        // Netz mit und ohne Kleingruen (wie die Grafikstufe beim Laden) und die Hausnetze, Ampellichter, Instancing der Grundlage.
        // Gleiche Netze (gleiche Bytes) nur einmal.
        var grundlage = szene.GrundlageVorbereiten();
        var kacheln = Stadtteile.Alle(szene.Breite, szene.Tiefe).ToList();
        var (mitPakete, ohnePakete) = szene.KachelnPacken(kacheln);
        var netze = new List<(string Name, int Art, Netz Netz)>();
        var nachSha = new Dictionary<string, int>(StringComparer.Ordinal);
        int Netz(string name, int art, Netz n)
        {
            var sha = Convert.ToHexString(SHA256.HashData([.. MemoryMarshalBytes(n.EckenFeld), .. MemoryMarshalBytes(n.IndizesFeld)]));
            if (nachSha.TryGetValue(sha + art, out var schon))
            {
                return schon;
            }
            nachSha[sha + art] = netze.Count;
            netze.Add((name, art, n));
            return netze.Count - 1;
        }
        Netz("boden", 10, grundlage.Boden);
        Netz("fernkaesten", 11, grundlage.FernKaesten);
        var kachelInfo = new List<(Stadtteile.Kachel K, int Mit, int Ohne, List<int> HausMit, List<int> HausOhne)>();
        foreach (var k in kacheln)
        {
            var pm = mitPakete.First(p => p.Kachel == k);
            var po = ohnePakete.First(p => p.Kachel == k);
            var name = $"kachel:{k.Spalte},{k.Reihe}";
            kachelInfo.Add((k, Netz(name + ":mit", 12, pm.Fest), Netz(name + ":ohne", 13, po.Fest),
                [.. pm.Haeuser.Select(h => Netz(name + ":haus:" + h.Haus.Id, 1, h.Netz))],
                [.. po.Haeuser.Select(h => Netz(name + ":haus_ohne:" + h.Haus.Id, 1, h.Netz))]));
        }
        for (var i = 0; i < grundlage.AmpelLichter.Count; i++)
        {
            Netz("ampel:" + i, 4, grundlage.AmpelLichter[i]);
        }
        var saetze = grundlage.Instanzen?.Saetze ?? [];
        var satzNetz = new List<int>();
        foreach (var s in saetze)
        {
            satzNetz.Add(Netz("instanz:" + s.Modell + "@" + s.Ziel, 5, s.Nah));
        }
        foreach (var h in szene.Haeuser)
        {
            Console.WriteLine(System.FormattableString.Invariant($"HAUS {h.Id} {h.Min.X:0.0},{h.Min.Z:0.0} .. {h.Max.X:0.0},{h.Max.Z:0.0}"));
        }
        Console.WriteLine($"Kacheln {kacheln.Count}, Netze {netze.Count} (Boden {grundlage.Boden.Indizes.Count / 3} Dreiecke, Fernkaesten {grundlage.FernKaesten.Indizes.Count / 3})");
        // GP-25 Punkt 2 (Entwurf "Boden mit der Schere"): zusaetzliche Netze (Art + 10), der Boden bleibt unveraendert daneben.
        var schere = Schere.Bauen(netze, Console.WriteLine);
        var alle = new List<(string Name, int Art, float[] Ecken, uint[] Indizes)>();
        foreach (var (name, art, netz) in netze)
        {
            alle.Add((name, art, netz.EckenFeld.ToArray(), netz.IndizesFeld.ToArray()));
        }
        foreach (var s in schere)
        {
            alle.Add((s.Name, s.Art, s.Ecken, s.Indizes));
        }
        // GP-26 Messung: Haeuser ohne Auflagen (Art 31), nur fuer den Kostenfall
        foreach (var s in Auflagen.Bauen(netze, Console.WriteLine))
        {
            alle.Add((s.Name, s.Art, s.Ecken, s.Indizes));
        }
        float startX = 0, startZ = 0;
        var datei = Path.Combine(ziel, "stadt1.gpn");
        using (var aus = new BinaryWriter(File.Create(datei)))
        {
            aus.Write("GPN1"u8);
            aus.Write(2);
            Text(aus, $"Stadt 1, Fassung {fassung.Nummer}, Winter, Fest weihnachten, Engine-Stand {typeof(StadtSzene).Assembly.GetName().Version}");
            aus.Write(szene.Breite);
            aus.Write(szene.Tiefe);
            aus.Write(StadtSzene.Meter);
            aus.Write(alle.Count);
            long ecken = 0, dreiecke = 0;
            var pruef = new StringBuilder();
            foreach (var (name, art, eckenFeld, indizesFeld) in alle)
            {
                Text(aus, name);
                aus.Write(art);
                var e = MemoryMarshalBytes<float>(eckenFeld);
                var ix = MemoryMarshalBytes<uint>(indizesFeld);
                aus.Write(eckenFeld.Length / 9);
                aus.Write(e);
                aus.Write(indizesFeld.Length);
                aus.Write(ix);
                var sha = SHA256.HashData([.. e, .. ix]);
                aus.Write(sha);
                ecken += eckenFeld.Length / 9;
                dreiecke += indizesFeld.Length / 3;
                pruef.Append(Convert.ToHexString(sha)).Append(' ').Append(name).Append('\n');
            }
            // Instancing: je Satz das Netz (Nummer in der Liste oben) und die Lagen (Matrix4x4, Zeilen wie System.Numerics)
            aus.Write(saetze.Count);
            for (var i = 0; i < saetze.Count; i++)
            {
                aus.Write(satzNetz[i]);
                // Werte des Instanz-Shaders je Satz wie StadtFlaeche.Instanzen (nahe Form): Tanne an, Saat, Breite, Hoehe, Fuss, Laub-Hoehe
                var streck = Tannenersatz.Streckung(saetze[i].Modell);
                aus.Write(streck is null ? 0f : 1f);
                aus.Write((float)Tannenersatz.Saat);
                aus.Write(streck?.X ?? 1f);
                aus.Write(streck?.Y ?? 1f);
                aus.Write(streck?.Z ?? 0f);
                aus.Write(Laubersatz.SatzHoehe(saetze[i].Modell) ?? 0f);
                aus.Write(saetze[i].Lagen.Length);
                foreach (var m in saetze[i].Lagen)
                {
                    foreach (var f in new[] { m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24, m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44 })
                    {
                        aus.Write(f);
                    }
                }
            }
            // Laternen wie StadtFlaeche.Jahreszeiten (Lampenlicht im Shader, hoechstens 22)
            var ls = szene.Laternen;
            aus.Write(ls.Count);
            foreach (var l in ls)
            {
                aus.Write(l.Ort.X + (l.Richtung.X * 0.15f));
                aus.Write(0.75f);
                aus.Write(l.Ort.Y + (l.Richtung.Y * 0.15f));
            }
            // Lichtkarte (R Schatten, G Saum) wie im Spiel: nur das gebackene Licht der Stadt-Datei (StadtSzene.LichtRechnen),
            // nie selbst gerechnet (Stadt 1 Fassung 2 hat keins -> im Spiel und in der Probe ohne Schatten)
            var licht = szene.LichtRechnen().Result;
            Console.WriteLine("Lichtkarte: " + (licht is null ? "keine (wie im Spiel)" : $"{licht.Breite}x{licht.Hoehe}"));
            aus.Write(licht is null ? 0 : 1);
            if (licht is not null)
            {
                aus.Write(licht.Breite);
                aus.Write(licht.Hoehe);
                aus.Write(licht.X);
                aus.Write(licht.Z);
                aus.Write(Lichtkarte.Zelle);
                aus.Write(licht.Rg.Length);
                aus.Write(licht.Rg);
            }
            // Laufraster (Zellen frei/gesperrt) und Startpunkt (naechste freie Zelle zur Mitte des Stadtplatzes)
            var weg = szene.Laufraster;
            var spalten = (int)Math.Ceiling(szene.Breite / weg.Schritt);
            var zeilen = (int)Math.Ceiling(szene.Tiefe / weg.Schritt);
            aus.Write(weg.Schritt);
            aus.Write(spalten);
            aus.Write(zeilen);
            var bits = new byte[((spalten * zeilen) + 7) / 8];
            for (var z = 0; z < zeilen; z++)
            {
                for (var x = 0; x < spalten; x++)
                {
                    if (weg.IstFrei((x, z)))
                    {
                        var i = (z * spalten) + x;
                        bits[i / 8] |= (byte)(1 << (i % 8));
                    }
                }
            }
            aus.Write(bits);
            // Bodenhoehe je Zelle (Mitte) fuer die Figur (Gelaende, gemalte Huegel)
            for (var z = 0; z < zeilen; z++)
            {
                for (var x = 0; x < spalten; x++)
                {
                    var (mx, mz) = weg.Mitte((x, z));
                    aus.Write(szene.BodenHoehe((float)mx, (float)mz));
                }
            }
            // Startpunkt wie im Spiel: Stehplatz des Start-Orts (Spielstand), sonst Mitte der Haeuser
            var startOrt = szene.Ort(((Lernplattform.Core.Spiel.Probe.IStadtSicht)stadt).StartOrt);
            float sx, sz;
            if (startOrt is not null)
            {
                (sx, sz) = (startOrt.StehX, startOrt.StehZ);
            }
            else
            {
                var mx0 = szene.Haeuser.Count > 0 ? szene.Haeuser.Average(h => (h.Min.X + h.Max.X) / 2) : szene.Breite / 2;
                var mz0 = szene.Haeuser.Count > 0 ? szene.Haeuser.Average(h => (h.Min.Z + h.Max.Z) / 2) : szene.Tiefe / 2;
                var (fx, fz) = weg.Mitte(weg.NaechsteFreie(mx0, mz0) ?? (0, 0));
                (sx, sz) = ((float)fx, (float)fz);
            }
            Console.WriteLine(System.FormattableString.Invariant($"Start {startOrt?.Id ?? "Mitte"} {sx} {sz}"));
            aus.Write(sx);
            aus.Write(sz);
            (startX, startZ) = (sx, sz);
            // Tageslicht im Winter je 10 Spielminuten (Hell, Ton, Nacht, Himmel) wie Tageslicht.Fuer
            aus.Write(144);
            for (var m = 0; m < 1440; m += 10)
            {
                var t = Tageslicht.Fuer(m, jahreszeit);
                aus.Write(t.Hell); aus.Write(t.Ton.X); aus.Write(t.Ton.Y); aus.Write(t.Ton.Z); aus.Write(t.Nacht);
                aus.Write(t.Himmel.X); aus.Write(t.Himmel.Y); aus.Write(t.Himmel.Z);
            }
            // Format 2 (GP-10): Stadtteile und Ziel je Satz
            aus.Write(kachelInfo.Count);
            foreach (var (k, mit, ohne, hm, ho) in kachelInfo)
            {
                var (kugelMitte, halb) = Nachlader.Kugel(grundlage, k);
                var fb = grundlage.FernBereiche.TryGetValue(k, out var b) ? b : (0, 0);
                aus.Write(k.Spalte); aus.Write(k.Reihe);
                aus.Write(k.Min.X); aus.Write(k.Min.Y); aus.Write(k.Max.X); aus.Write(k.Max.Y);
                aus.Write(kugelMitte.X); aus.Write(kugelMitte.Y); aus.Write(kugelMitte.Z); aus.Write(halb);
                aus.Write(fb.Item1); aus.Write(fb.Item2);
                aus.Write(mit); aus.Write(ohne);
                aus.Write(hm.Count); hm.ForEach(aus.Write);
                aus.Write(ho.Count); ho.ForEach(aus.Write);
            }
            aus.Write(saetze.Count);
            foreach (var s in saetze)
            {
                aus.Write(s.Ziel == Instanzen.Gruen ? 1 : 0);
            }
            aus.Write(Ladeplan.Nah);
            aus.Write(Ladeplan.NahWeg);
            Console.WriteLine($"Netze {netze.Count}, Ecken {ecken}, Dreiecke {dreiecke}, Instanz-Saetze {saetze.Count}, Laternen {ls.Count}, Laufraster {spalten}x{zeilen}");
            File.WriteAllText(Path.Combine(ziel, "stadt1_pruefsummen.txt"), pruef.ToString());
        }
        Console.WriteLine($"FERTIG {datei} {new FileInfo(datei).Length} Byte");
        Gegenprobe.Zeigen(szene, grundlage, mitPakete, ohnePakete, startX, startZ, Path.Combine(ziel, "gegenprobe_engine.txt"));
        if (kartePfad is null)
        {
            // Nico 07.12.: teuerste Stelle (Kaufhaus, Elektromarkt, Moebelhaus); gleiche Suche wie die Probe (naechste freie Zelle)
            var (kx, kz) = szene.Laufraster.Mitte(szene.Laufraster.NaechsteFreie(15.0, 7.8) ?? (0, 0));
            Gegenprobe.Zeigen(szene, grundlage, mitPakete, ohnePakete, (float)kx, (float)kz, Path.Combine(ziel, "gegenprobe_engine_kaufhaus.txt"));
        }

        // Pixel-Shader des Spiels (OpenGL ES, Winter) ueber die App, wenn vorhanden (Godot-Probe setzt ihn um)
        ShaderSchreiben(ziel);

        if (!a.Contains("ohne-texturen"))
        {
            TexturenSchreiben(Path.Combine(wurzel, "inhalte_csharp", "texturen", "quelle"), ziel);
        }
        Console.WriteLine($"ENDE {uhr.ElapsedMilliseconds} ms");
        return 0;
    }

    private static byte[] MemoryMarshalBytes<T>(ReadOnlySpan<T> feld) where T : struct =>
        System.Runtime.InteropServices.MemoryMarshal.AsBytes(feld).ToArray();

    private static void Text(BinaryWriter aus, string s)
    {
        var b = Encoding.UTF8.GetBytes(s);
        aus.Write(b.Length);
        aus.Write(b);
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
