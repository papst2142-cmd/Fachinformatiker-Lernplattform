using System.Text.RegularExpressions;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Weisung AE-70 Punkt 2: Rechenzeit der Kulisse zerlegen. In EINEM Spiel, an denselben Blicken wie <c>kulisse</c>, werden die Shader nacheinander durch
/// Fassungen ersetzt, in denen je ein Teil der Bilder fehlt; jede Fassung wird in jeder Runde gleich oft und in wechselnder Reihenfolge gemessen
/// (gleiche Last, gleiche Bilder). Nur eine Messhilfe: das Spiel selbst benutzt nie eine dieser Fassungen.
/// Aufruf: <c>--spielprobe rechenzeit [--runden N] [--teil tag|nacht]</c>. Zeilen <c>MESS Rechenzeit Blick Fassung Runde: gpu ms, wand ms</c>.
/// </summary>
public sealed partial class AeSpielprobe
{
    private static readonly (string Name, (string Alt, string Neu)[] Ersatz)[] Fassungen =
    [
        ("voll", []),
        ("boden_ohne_bild",
        [
            ("textureLod(boden, vec3(uv, art), stufe)", "vec4(0.33, 0.36, 0.22, 0.5)"),
            ("textureLod(boden_neigung, vec3(uv, art), stufe).rgb", "vec3(0.5, 0.5, 0.8)"),
            ("texture(boden, vec3(welt.zx * 0.031, 1.0)).a", "0.6"),
        ]),
        ("boden_ohne_grund",
        [
            ("texture(grund, karte).rgb", "vec3(0.0)"),
            ("texture(grund, karte + sonne_versatz).b", "0.0"),
        ]),
        ("stoff_ohne_bild",
        [
            ("texture(stoffe, vec3(lage, float(schicht)))", "vec4(0.4, 0.4, 0.4, 1.0)"),
        ]),
        ("stoff_ohne_ausschnitt",
        [
            ("if (deckung < 0.5) { discard; }", ""),
        ]),
        ("wasser_ohne_bild",
        [
            ("re:texture\\(wellen, [^;]*\\)\\.rgb", "vec3(0.5, 0.5, 1.0)"),
        ]),
        ("nebel_ohne_bild",
        [
            ("re:texture\\(nebel, [^;]*\\)\\.r", "1.0"),
        ]),
        ("wasser_ein_bild",
        [
            ("vec3 w2 = texture(wellen, lauf * vec2(0.37, 0.45) + vec2(TIME * 0.12, TIME * 0.015)).rgb;", "vec3 w2 = w1.gbr;"),
        ]),
    ];

    /// <summary>Fassungen mit demselben Shader, aber ausgepackten Bildern (ohne Kompression der Grafikkarte, mit Mipmaps): kostet das Auspacken je Zugriff?</summary>
    private static readonly string[] Ausgepackt = ["wellen", "boden", "boden_neigung", "stoffe", "stoffe_neigung"];

    private static Texture Auspacken(Texture t)
    {
        static Image Roh(Image i)
        {
            var r = (Image)i.Duplicate();
            if (r.IsCompressed())
            {
                r.Decompress();
            }
            if (!r.HasMipmaps())
            {
                r.GenerateMipmaps();
            }
            return r;
        }
        if (t is Texture2D t2)
        {
            return ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(Roh(t2.GetImage()))));
        }
        var l = (TextureLayered)t;
        var bilder = new Godot.Collections.Array<Image>();
        for (var i = 0; i < l.GetLayers(); i++)
        {
            bilder.Add(Roh(l.GetLayerData(i)));
        }
        var neu = new Texture2DArray();
        // Bilder bis zum Ende der Probe festhalten (Weisung AE-74): Godot kopiert sie erst im Aufruf
        RechenzeitBilder.Add(bilder);
        neu.CreateFromImages(bilder);
        return neu;
    }

    // Godots Anbindung haelt die neuen Shader nicht fest (Lehre AEA-13): hier bleiben sie bis zum Ende der Probe
    private static readonly List<Shader> RechenzeitShader = [];

    // ... und die Bilder der neuen Bilderstapel (Texture2DArray)
    private static readonly List<Godot.Collections.Array<Image>> RechenzeitBilder = [];

    private async Task Rechenzeit()
    {
        KulisseAufbauen();
        var args = OS.GetCmdlineUserArgs();
        var runden = Array.IndexOf(args, "--runden") is var ri and >= 0 && ri + 1 < args.Length ? int.Parse(args[ri + 1], System.Globalization.CultureInfo.InvariantCulture) : 3;
        (string Name, (string Alt, string Neu)[] Ersatz)[] alle = [.. Fassungen, ("alles_ohne_bild", Fassungen.Where(f => f.Name.Contains("_ohne_", StringComparison.Ordinal)).SelectMany(f => f.Ersatz).ToArray())];
        // je Stoff: die Shader aller Fassungen; jede Ersetzung muss irgendwo greifen, sonst misst die Fassung nichts
        var stoffe = _spiel.Bild.MitNebel.ToList();
        var shader = new Dictionary<string, Shader[]>(StringComparer.Ordinal);
        foreach (var (name, ersatz) in alle)
        {
            var neu = new Shader[stoffe.Count];
            var gegriffen = new bool[ersatz.Length];
            for (var s = 0; s < stoffe.Count; s++)
            {
                var code = stoffe[s].Shader.Code;
                for (var e = 0; e < ersatz.Length; e++)
                {
                    var (alt, ein) = ersatz[e];
                    var vorher = code;
                    code = alt.StartsWith("re:", StringComparison.Ordinal) ? Regex.Replace(code, alt[3..], ein) : code.Replace(alt, ein, StringComparison.Ordinal);
                    gegriffen[e] |= code != vorher;
                }
                neu[s] = name == "voll" ? stoffe[s].Shader : new Shader { Code = code };
                RechenzeitShader.Add(neu[s]);
            }
            for (var e = 0; e < ersatz.Length; e++)
            {
                Pruefen($"Fassung {name} ersetzt \"{ersatz[e].Alt}\"", gegriffen[e], "Shadertext", immer: true);
            }
            shader[name] = neu;
        }
        // je Bildname: Original und ausgepackt; die Fassung "ausgepackt" tauscht nur die Bilder, nicht den Shader
        var bild = new Dictionary<(int, string), (Texture Alt, Texture Neu)>();
        for (var s = 0; s < stoffe.Count; s++)
        {
            foreach (var n in Ausgepackt)
            {
                if (stoffe[s].GetShaderParameter(n).AsGodotObject() is Texture t)
                {
                    bild[(s, n)] = (t, Auspacken(t));
                }
            }
        }
        Pruefen("ausgepackte Bilder", Ausgepackt.All(n => bild.Keys.Any(k => k.Item2 == n)), string.Join(", ", bild.Keys.Select(k => k.Item2).Distinct()), immer: true);
        shader["ausgepackt"] = shader["voll"];
        alle = [.. alle, ("ausgepackt", [])];
        var rid = GetViewport().GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(rid, true);
        void Setzen(string name)
        {
            for (var s = 0; s < stoffe.Count; s++)
            {
                stoffe[s].Shader = shader[name][s];
            }
            foreach (var ((s, n), (alt, neu)) in bild)
            {
                stoffe[s].SetShaderParameter(n, name == "ausgepackt" ? neu : alt);
            }
        }
        foreach (var (zeit, nacht) in new[] { (Sim.W.TagSekunden * 0.4f, false), (Sim.W.TagSekunden + (Sim.W.NachtSekunden * 0.5f), true) })
        {
            if (args.Contains(nacht ? "tag" : "nacht"))
            {
                continue;
            }
            Sim.S.Zeit = zeit;
            Sim.GebaeudeGeaendert = true;
            foreach (var (blick, ort, abstand) in Blicke)
            {
                _lage = blick;
                await Schauen(Sim.Karte.Auf(ort), abstand);
                // jede Fassung einmal uebersetzen lassen, bevor gemessen wird
                foreach (var (name, _) in alle)
                {
                    Setzen(name);
                    await Bilder(4);
                }
                for (var r = 0; r < runden; r++)
                {
                    for (var k = 0; k < alle.Length; k++)
                    {
                        var name = alle[(k + r) % alle.Length].Name;
                        Setzen(name);
                        await Bilder(5);
                        double gpu = 0, cpu = 0;
                        const int N = 24;
                        var t0 = Time.GetTicksUsec();
                        for (var i = 0; i < N; i++)
                        {
                            await Bilder(1);
                            gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid);
                            cpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid);
                        }
                        var wand = (Time.GetTicksUsec() - t0) / 1000.0 / N;
                        Zeile(FormattableString.Invariant($"MESS Rechenzeit {blick}{(nacht ? "_Nacht" : "_Tag")} {name} {r + 1}: gpu {gpu / N:F2} ms, cpu {cpu / N:F2} ms, wand {wand:F2} ms"));
                    }
                }
                Setzen("voll");
            }
        }
        Pruefen("Rechenzeit zerlegt", true, $"{alle.Length} Fassungen, {runden} Runden, {Blicke.Length} Blicke", immer: true);
    }
}
