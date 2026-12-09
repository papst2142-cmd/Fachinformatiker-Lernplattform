using System.Text.Json.Nodes;
using Lernplattform.GodotTeil;
using Lernplattform.Spiel.Godot;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 1 (Weisungen GP-38/GP-39, Nico Bild-OK 08.12.2026 18:04 MEZ): Optionen-Abschnitt „Spiel: neue Darstellung (Test)“.
/// Abnahmesaetze: (1) die Texte stehen woertlich wie im Entwurf v2; (2) die Zeile der neuen Darstellung beginnt mit
/// „Neue Darstellung nutzt:“, „Zurzeit:“ bleibt allein beim Zeichenweg (GP-35 F1); (3) sie zeigt den gewaehlten Weg und beide
/// Messwerte aus grafikweg.json, ein Weg, der nicht lief, heisst „nicht verfügbar“; (4) die Wahl schreibt nur den Merker
/// <see cref="GodotStart.Schluessel"/>, „Gewohnte Darstellung“ ist die Vorgabe (Merker fehlt); (5) der Abschnitt steht in
/// Optionen &gt; Grafik direkt unter dem Zeichenweg, auf Linux/Mac ausgegraut ohne Knopf (GP-35 F2).
/// </summary>
public sealed class GodotOptionenTests
{
    private static GrafikwegStand Gemessen(WegWert? vulkan) => new()
    {
        Weg = GrafikwegStand.OpenGl,
        Datum = "08.12.2026",
        WertOpenGl = new WegWert(18.2, 21.0, 54.95, "opengl3 ES 3.2 | Mali-G57"),
        WertVulkan = vulkan,
    };

    [Fact]
    public void Zeile_WieEntwurfV2()
    {
        Assert.Equal("Neue Darstellung nutzt: OpenGL (gemessen am 08.12.2026: OpenGL 55, Vulkan 31 Bilder je Sekunde)",
            GodotOptionen.Zeile(Gemessen(new WegWert(32.1, 40.0, 31.2, "vulkan 1.3 | Mali-G57"))));
    }

    [Fact]
    public void Zeile_VulkanNichtVerfuegbar_UndNochNichtGemessen()
    {
        Assert.Equal("Neue Darstellung nutzt: OpenGL (gemessen am 08.12.2026: OpenGL 55 Bilder je Sekunde, Vulkan: nicht verfügbar)",
            GodotOptionen.Zeile(Gemessen(WegWert.Fehlt("Messung abgebrochen"))));
        Assert.Equal("Neue Darstellung nutzt: noch nicht gemessen (misst beim ersten Start der neuen Darstellung)", GodotOptionen.Zeile((GrafikwegStand?)null));
        // eine offene Messung (Weg noch leer) ist noch nicht gemessen
        Assert.Equal(GodotOptionen.Zeile((GrafikwegStand?)null), GodotOptionen.Zeile(new GrafikwegStand { Laeuft = GrafikwegStand.Vulkan, MessBeginn = true }));
        Assert.Equal("Neue Darstellung nutzt: Vulkan (gemessen am 08.12.2026: OpenGL 55, Vulkan 120 Bilder je Sekunde)",
            GodotOptionen.Zeile(Gemessen(new WegWert(8.3, 9.0, 120.0, "vulkan")) with { Weg = GrafikwegStand.Vulkan }));
    }

    [Fact]
    public void Zeile_AusDemDatenordner()
    {
        var daten = Path.Combine(Path.GetTempPath(), "godot_optionen_" + Guid.NewGuid().ToString("N"));
        try
        {
            Assert.EndsWith(GodotOptionen.NochNichtGemessen, GodotOptionen.Zeile(daten), StringComparison.Ordinal);
            Austausch.Schreiben(Path.Combine(Austausch.Ordner(daten), Austausch.GrafikwegDatei), Gemessen(new WegWert(32.1, 40.0, 31.2, "v")).Json());
            Assert.Equal(GodotOptionen.Zeile(Gemessen(new WegWert(32.1, 40.0, 31.2, "v"))), GodotOptionen.Zeile(daten));
            // Gegenprobe: unlesbare Datei = noch nicht gemessen (Godot misst dann neu)
            File.WriteAllText(Path.Combine(Austausch.Ordner(daten), Austausch.GrafikwegDatei), "{kaputt");
            Assert.EndsWith(GodotOptionen.NochNichtGemessen, GodotOptionen.Zeile(daten), StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(daten))
            {
                Directory.Delete(daten, true);
            }
        }
    }

    [Fact]
    public void Texte_WieEntwurfV2_UndNurEinZurzeit()
    {
        Assert.Equal("Spiel: neue Darstellung (Test)", GodotOptionen.Titel);
        Assert.Equal("Die Stadt kann zum Ausprobieren in der neuen Darstellung (Godot) gezeigt werden. Lernstand und Spielstand bleiben gleich.", GodotOptionen.Einleitung);
        Assert.Equal(("Gewohnte Darstellung", "Das Spiel wie bisher."), (GodotOptionen.NameGewohnt, GodotOptionen.TextGewohnt));
        Assert.Equal(("Godot (Test)", "Die Stadt in der neuen Darstellung ansehen und herumlaufen. Noch ohne Läden, Aufgaben und Bus."), (GodotOptionen.NameGodot, GodotOptionen.TextGodot));
        Assert.Equal("Kommt für Linux und Mac mit einem späteren Update.", GodotOptionen.TextGodotSpaeter);
        foreach (var z in new[] { GodotOptionen.Zeile((GrafikwegStand?)null), GodotOptionen.Zeile(Gemessen(null)) })
        {
            Assert.StartsWith("Neue Darstellung nutzt: ", z, StringComparison.Ordinal);
            Assert.DoesNotContain("Zurzeit", z, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Wahl_NurDerMerker_GewohntIstVorgabe()
    {
        var werte = new JsonObject { ["zeichenweg"] = "opengl" };
        Assert.False(GodotStart.Gewaehlt(werte));
        GodotStart.Waehlen(werte, true);
        Assert.Equal("{\"zeichenweg\":\"opengl\",\"spiel_godot\":\"godot\"}", werte.ToJsonString());
        Assert.True(GodotStart.Gewaehlt(werte));
        GodotStart.Waehlen(werte, false);
        Assert.Equal("{\"zeichenweg\":\"opengl\"}", werte.ToJsonString());
        Assert.False(GodotStart.Gewaehlt(werte));
    }

    /// <summary>Ort, Merkerweg und Linux/Mac-Fall im Quelltext der Karte (die Oberflaeche selbst prueft der Start-Test,
    /// Ansicht „optionen/grafik-neue-darstellung“ in allen Schriftstufen und Farbwelten).</summary>
    [Fact]
    public void Karte_UnterDemZeichenweg_MerkerUeberAendern_LinuxMacAusgegraut()
    {
        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Views", "OptionenSeite.Grafik.cs"));
        Assert.Contains("panel.Children.Add(_zeichenwegZurzeit);\n        SpielwegAbschnitt(panel);\n", quelle.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("Ergebnis(Zustand.Aendere(werte => Spiel.Godot.GodotStart.Waehlen(werte, godot)));", quelle, StringComparison.Ordinal);
        Assert.Contains("IsEnabled = waehlbar,", quelle, StringComparison.Ordinal);
        Assert.Contains("w.Opacity = AusgegrautDeckkraft;", quelle, StringComparison.Ordinal);
        // GP-50 Fund 2 (Nico 09.12.2026 05:42): kein Mess-Knopf und kein Hilfetext mehr, nur die Zeile
        Assert.Contains("if (!verfuegbar)\n        {\n            return;\n        }\n", quelle.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.DoesNotContain("Schrift.Knopf(", quelle[quelle.IndexOf("private void SpielwegAbschnitt", StringComparison.Ordinal)..quelle.IndexOf("internal const double AusgegrautDeckkraft", StringComparison.Ordinal)], StringComparison.Ordinal);
        Assert.DoesNotContain("NeuMessen", quelle, StringComparison.Ordinal);
    }

    /// <summary>
    /// Sammelliste 549 (Weisung GP-60): nach der Rueckkehr aus dem Godot-Teil zeigte die offene Seite weiter „noch nicht
    /// gemessen“. Der Stand von grafikweg.json aendert sich mit jeder Messung; die Seite liest die Zeile im Sekundentakt neu,
    /// sobald er sich aendert. Gegenprobe: ohne Datei bleibt der Stand gleich (keine Zeile neu).
    /// </summary>
    [Fact]
    public void Zeile_FolgtDerMessung_WennDieSeiteOffenBleibt()
    {
        var daten = Path.Combine(Path.GetTempPath(), "godotoptionen_" + Guid.NewGuid().ToString("N"));
        var ordner = Austausch.Ordner(daten);
        Directory.CreateDirectory(ordner);
        Assert.Equal(DateTime.MinValue, GodotOptionen.Stand(daten));
        Assert.Equal(DateTime.MinValue, GodotOptionen.Stand(daten));
        Assert.Equal(GodotOptionen.ZeilenAnfang + GodotOptionen.NochNichtGemessen, GodotOptionen.Zeile(daten));
        var datei = Path.Combine(ordner, Austausch.GrafikwegDatei);
        File.WriteAllText(datei, "{\"format\":1,\"weg\":\"opengl\",\"laeuft\":\"\",\"opengl\":{\"mitte_ms\":16.6,\"p95_ms\":18,\"bilder_je_s\":59.8,\"treiber\":\"x\"},\"vulkan\":{\"mitte_ms\":16.7,\"p95_ms\":18,\"bilder_je_s\":59.7,\"treiber\":\"y\"},\"datum\":\"09.12.2026\"}");
        var erster = GodotOptionen.Stand(daten);
        Assert.NotEqual(DateTime.MinValue, erster);
        Assert.Equal("Neue Darstellung nutzt: OpenGL (gemessen am 09.12.2026: OpenGL 60, Vulkan 60 Bilder je Sekunde)", GodotOptionen.Zeile(daten));
        File.SetLastWriteTimeUtc(datei, erster.AddSeconds(5));
        Assert.NotEqual(erster, GodotOptionen.Stand(daten));
        Directory.Delete(daten, true);

        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Views", "OptionenSeite.Grafik.cs")).ReplaceLineEndings("\n");
        Assert.Contains("            BelastungNeu();\n            GodotZeileNeu();\n", quelle, StringComparison.Ordinal);
        Assert.Contains("var stand = Spiel.Godot.GodotOptionen.Stand(datenordner);", quelle, StringComparison.Ordinal);
    }
}
