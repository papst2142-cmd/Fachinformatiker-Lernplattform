using System.Text.RegularExpressions;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Texte;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.68.2 (EE-W49/49a, Fund aus der Handy-Probe am Emulator): bis A 1.68.1 fehlten im Godot-Programm die Sammelseiten "Lernen" und
/// "Mehr"; zwei der Knoepfe der unteren Leiste oeffneten nichts ("SEITEN fehlt"), es fiel erst im Hochformat auf. Waechter: jeder Eintrag
/// der unteren Leiste, der Seitenleiste (oben und unten) und der beiden Sammelseiten hat im Godot-Teil eine Seite in
/// <c>Seitenwahl.Holen</c> oder einen eigenen Weg in <c>Zeige</c> (Spiel, Pruefung, Bereiche). Der Godot-Teil laeuft ohne Godot nicht,
/// darum liest der Test den Quelltext; die Gegenprobe zeigt, dass er ohne die Arme fuer "Lernen" und "Mehr" rot waere.
/// </summary>
public class GodotHandySeitenTests
{
    private static string Wurzel()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        return ordner!.FullName;
    }

    private static string SeitenCode() => File.ReadAllText(Path.Combine(Wurzel(), "src/Lernplattform.Godot/Lernen/Seiten/Seiten.cs"));

    /// <summary>Kennungen der Arme im switch von <c>Holen</c> (Text, Navigation.LernenId, Pruefungsteile.*).</summary>
    private static HashSet<string> Arme(string code)
    {
        var a = code.IndexOf("private Control? Holen(string id, out bool gebaut)", StringComparison.Ordinal);
        Assert.True(a >= 0, "Seitenwahl.Holen fehlt");
        var b = code.IndexOf("_ => null,", a, StringComparison.Ordinal);
        Assert.True(b > a, "Holen ohne Rueckfall _ => null");
        var rumpf = code[a..b];
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match m in Regex.Matches(rumpf, "^\\s*(.+?)\\s*=>", RegexOptions.Multiline))
        {
            foreach (var teil in m.Groups[1].Value.Split(" or "))
            {
                var t = teil.Trim();
                var id = t switch
                {
                    _ when t.StartsWith('"') => t.Trim('"'),
                    "Navigation.LernenId" => Navigation.LernenId,
                    "Pruefungsteile.Mehr" => Pruefungsteile.Mehr,
                    "Pruefungsteile.Teil1" => Pruefungsteile.Teil1,
                    "Pruefungsteile.Teil2" => Pruefungsteile.Teil2,
                    _ => null,
                };
                if (id is not null)
                {
                    ids.Add(id);
                }
            }
        }
        return ids;
    }

    /// <summary>Wege in <c>Zeige</c> ohne eigene Seite: Spiel (Stadt), Pruefung (letzte Haelfte), Bereiche (AP2), Fachbereiche (Karteikarten).</summary>
    private static bool EigenerWeg(string id) =>
        id == "game" || id is Pruefungsteile.Pruefung or Pruefungsteile.B1 or Pruefungsteile.B2 or Pruefungsteile.Wiso
        || Core.Inhalte.Fachbereiche.Alle.Contains(id);

    private static List<string> Ziele()
    {
        var ziele = new List<string>();
        ziele.AddRange(Navigation.Handy.Select(e => e.Id));
        foreach (var fr in Fachrichtung.Alle)
        {
            ziele.AddRange(Pruefungsteile.Seitenleiste(fr).Select(z => z.Id).OfType<string>());
        }
        ziele.AddRange(Pruefungsteile.SeitenleisteUnten.Select(z => z.Id).OfType<string>());
        ziele.AddRange(Navigation.Lernen.Select(e => e.Id));
        ziele.AddRange(Pruefungsteile.MehrEintraege.Select(e => e.Id));
        return [.. ziele.Distinct()];
    }

    private static List<string> Fehlend(HashSet<string> arme) => [.. Ziele().Where(id => !arme.Contains(id) && !EigenerWeg(id))];

    [Fact]
    public void JederLeistenEintrag_HatEineSeite()
    {
        var arme = Arme(SeitenCode());
        Assert.Contains("dashboard", arme);   // der Leser findet die Arme
        Assert.Empty(Fehlend(arme));
    }

    [Fact]
    public void Gegenprobe_OhneLernenUndMehr_Rot()
    {
        var code = SeitenCode();
        var ohne = string.Join('\n', code.Split('\n').Where(z => !z.TrimStart().StartsWith("Navigation.LernenId =>", StringComparison.Ordinal)
            && !z.TrimStart().StartsWith("Pruefungsteile.Mehr =>", StringComparison.Ordinal)));
        Assert.NotEqual(code, ohne);
        Assert.Equal(new[] { Navigation.LernenId, Pruefungsteile.Mehr }.Order(StringComparer.Ordinal), Fehlend(Arme(ohne)).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void SammelseitenSymbole_AlleGezeichnet()
    {
        // jedes Symbol der Sammelseiten hat im Godot-Teil seinen Pfad (sonst Ausnahme beim Bauen der Seite)
        var code = File.ReadAllText(Path.Combine(Wurzel(), "src/Lernplattform.Godot/Lernen/Seiten/LernenSeite.cs"));
        foreach (var e in Navigation.Lernen.Concat(Pruefungsteile.MehrEintraege))
        {
            Assert.Contains("[\"" + e.Symbol + "\"] = \"M", code, StringComparison.Ordinal);
        }
    }
}
