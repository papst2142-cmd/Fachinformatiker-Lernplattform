using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.53.1 (Weisung P12-698, Grenzwerte P12-701, Nico 07.12.2026 08:45 MEZ Antwort a): feste Pruefung "Shader-Budget".
/// Lehre A 1.51.0: der Pixel-Shader wuchs unbemerkt auf ~1 860 Befehle und 40 Texturabrufe, Lenovo TB311FU und Tab A9+ brachen ein.
/// Jede ausgelieferte Variante (Jahreszeit, mit/ohne Texturteile; Niedrig = Mittel = Hoch, gleicher Shader) hat feste
/// Hoechstwerte fuer Befehle, Texturabrufe und Verzweigungen. Die Werte zaehlt <c>werkzeuge/shader/spirv.py schreiben</c>
/// (glslang + <c>spirv-opt -O</c>) in <c>programme.json</c>; hier wird nur gelesen (laeuft auf allen Systemen ohne glslang).
/// Grenzen nie lockern; Texturabrufe ohne Reserve (jeder neue Abruf nur mit Nicos OK); jede Senkung senkt die Grenze mit.
/// </summary>
public class ShaderBudgetTests
{
    /// <summary>Hoechstwerte (Befehle, Abrufe, Verzweigungen) je Jahreszeit (0 Fruehling .. 3 Winter) und Texturteil.</summary>
    public static readonly IReadOnlyDictionary<(int Jahreszeit, bool OhneTex), (int Befehle, int Abrufe, int Verzweigungen)> Grenzen =
        new Dictionary<(int, bool), (int, int, int)>
        {
            [(0, false)] = (1320, 31, 57),
            [(1, false)] = (1280, 29, 55),
            [(2, false)] = (1510, 32, 68),
            [(3, false)] = (1420, 23, 65),
            [(0, true)] = (700, 1, 40),
            [(1, true)] = (700, 1, 40),
            [(2, true)] = (700, 1, 40),
            [(3, true)] = (700, 1, 40),
        };

    private static readonly string[] JzNamen = ["Fruehling", "Sommer", "Herbst", "Winter"];

    public sealed record Budget(string Name, int Jahreszeit, bool OhneTex, int Befehle, int Abrufe, int Verzweigungen);

    /// <summary>Alle Ueberschreitungen als klare Zeilen (Variante, Wert, Grenze); leer = im Budget.</summary>
    public static List<string> Pruefen(IEnumerable<Budget> budgets)
    {
        var fehler = new List<string>();
        foreach (var b in budgets)
        {
            var variante = string.Create(CultureInfo.InvariantCulture,
                $"{b.Name} ({(b.Jahreszeit is >= 0 and <= 3 ? JzNamen[b.Jahreszeit] : "ohne Jahreszeit")}, {(b.OhneTex ? "ohne Texturteile" : "mit Texturteilen")})");
            if (!Grenzen.TryGetValue((b.Jahreszeit, b.OhneTex), out var g))
            {
                fehler.Add(variante + ": keine Grenze in der Tabelle (neue Variante nur mit eigenem Budget)");
                continue;
            }
            void Eins(string was, int wert, int grenze)
            {
                if (wert > grenze)
                {
                    fehler.Add(string.Create(CultureInfo.InvariantCulture, $"{variante}: {was} {wert} > Grenze {grenze}"));
                }
            }
            Eins("Befehle", b.Befehle, g.Befehle);
            Eins("Texturabrufe", b.Abrufe, g.Abrufe);
            Eins("Verzweigungen", b.Verzweigungen, g.Verzweigungen);
        }
        return fehler;
    }

    private static string SpirvOrdner => Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "Vulkan", "spirv");

    /// <summary>Budgets aus programme.json; prueft dabei, dass jedes zum ausgelieferten Pixel-Shader gehoert (Pruefsumme).</summary>
    public static List<Budget> Ausgeliefert()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(SpirvOrdner, "programme.json")));
        var liste = new List<Budget>();
        foreach (var p in doc.RootElement.GetProperty("programme").EnumerateObject())
        {
            var frag = p.Value.GetProperty("frag");
            var datei = Path.Combine(SpirvOrdner, frag.GetProperty("datei").GetString()!);
            Assert.True(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(datei))) == frag.GetProperty("sha256").GetString(),
                p.Name + ": Pixel-Shader passt nicht zur Liste (spirv.py schreiben laufen lassen)");
            Assert.True(p.Value.TryGetProperty("budget", out var b), p.Name + ": ohne Shader-Budget (spirv.py schreiben laufen lassen)");
            liste.Add(new Budget(p.Name, b.GetProperty("jahreszeit").GetInt32(), b.GetProperty("ohne_tex").GetBoolean(),
                b.GetProperty("befehle").GetInt32(), b.GetProperty("abrufe").GetInt32(), b.GetProperty("verzweigungen").GetInt32()));
        }
        return liste;
    }

    [Fact]
    public void AlleVarianten_ImBudget()
    {
        var liste = Ausgeliefert();
        // 24 volle Programme plus je Jahreszeit drei Teilprogramme (B3) fuer Stadt und Saetze; dazu (B-13) fuer Niedrig je
        // Jahreszeit 9 Programme ohne Normal-Maps (Stadt und Saetze voll und je Teil, Autos voll), gleiche Grenze wie mit Texturteilen
        Assert.Equal(84, liste.Count);
        // jede Jahreszeit mit und ohne Texturteile ist ausgeliefert und gemessen (keine Variante faellt still heraus)
        Assert.Equal(Grenzen.Keys.OrderBy(k => k).ToList(), liste.Select(b => (b.Jahreszeit, b.OhneTex)).Distinct().OrderBy(k => k).ToList());
        var fehler = Pruefen(liste);
        Assert.True(fehler.Count == 0, "Shader-Budget ueberschritten:\n" + string.Join("\n", fehler));
    }

    /// <summary>
    /// Gegenprobe (P12-698): der Pixel-Shader von A 1.52.0 (ein Shader fuer alle Jahreszeiten, gemessen mit demselben Weg,
    /// Meldung P12-411: mit Texturen 1 863/40/93, ohne Texturteile 864/1/52) waere in jeder Jahreszeit rot.
    /// </summary>
    [Fact]
    public void Gegenprobe_A152_Rot()
    {
        var alt = Enumerable.Range(0, 4).SelectMany(jz => new[]
        {
            new Budget("A 1.52.0", jz, false, 1863, 40, 93),
            new Budget("A 1.52.0", jz, true, 864, 1, 52),
        }).ToList();
        var fehler = Pruefen(alt);
        foreach (var b in alt)
        {
            Assert.Contains(fehler, f => f.StartsWith("A 1.52.0 (" + JzNamen[b.Jahreszeit] + ", " + (b.OhneTex ? "ohne" : "mit"), StringComparison.Ordinal)
                && f.Contains("Befehle " + b.Befehle.ToString(CultureInfo.InvariantCulture) + " > Grenze", StringComparison.Ordinal));
        }
        // ein einziger Befehl ueber der Grenze ist schon rot; genau an der Grenze gruen
        Assert.Single(Pruefen([new Budget("x", 1, false, 1281, 29, 55)]));
        Assert.Empty(Pruefen([new Budget("x", 1, false, 1280, 29, 55)]));
        // ein neuer Texturabruf ohne Nicos OK ist rot (keine Reserve)
        Assert.Contains("Texturabrufe 24 > Grenze 23", Pruefen([new Budget("x", 3, false, 1300, 24, 60)])[0], StringComparison.Ordinal);
        // Variante ohne Jahreszeit (wie A 1.52.0) hat keine Grenze
        Assert.Contains("keine Grenze", Pruefen([new Budget("x", -1, false, 100, 1, 1)])[0], StringComparison.Ordinal);
    }
}
