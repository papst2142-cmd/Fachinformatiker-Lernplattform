namespace Lernplattform.Tests;

/// <summary>
/// Umstieg Godot (Weisung GU-19 Punkte 2 und 3): Quelltext-Pruefung, dass das Vorwaermen auch die Innenraum-Materialien uebersetzt
/// und das Dreieck danach wieder entfernt, dass Verkehr, Bus, Zug und Leute mindestens einen Teil je Bild bauen (Budget nur fuer weitere Teile) und dass der
/// Start-Test die Vergleichsrunde "vorher" mit beiden Gegenproben-Schaltern faehrt. Die Zeiten selbst belegt der Start-Test
/// (startmessung.sh, Runden 1 bis 3 gegen "vorher"), die Bildgleichheit die Bilderprobe.
/// </summary>
public sealed class GodotVorwaermExtraTests
{
    private static string Lesen(string pfad) => File.ReadAllText(Path.Combine(Pfade.Wurzel, pfad));

    private const string Ordner = "src/Lernplattform.Godot/src/";

    [Fact]
    public void Vorwaermen_ZeigtExtraImLetztenTeil_UndEntferntEs()
    {
        var v = Lesen(Ordner + "Haupt.Vorwaermen.cs");
        var zeigen = v.IndexOf("VorwaermExtraZeigen(mitte);", StringComparison.Ordinal);
        Assert.True(zeigen > 0, "VorwaermExtraZeigen fehlt im Vorwaerm-Schritt");
        Assert.Contains("if (saetze)", v[(zeigen - 200)..zeigen], StringComparison.Ordinal);
        var ende = v.IndexOf("StartAbschnitt(\"vorgewaermt\");", StringComparison.Ordinal);
        var entfernen = v.IndexOf("VorwaermExtraEntfernen();", StringComparison.Ordinal);
        Assert.True(ende > 0 && entfernen > ende && entfernen < zeigen, "VorwaermExtraEntfernen muss im Abschluss des Vorwaermens stehen");
    }

    [Fact]
    public void Extra_WaermtBeideInnenMaterialien_MitDemEckformatDesInnenraums()
    {
        var x = Lesen(Ordner + "Haupt.VorwaermExtra.cs");
        Assert.Contains("InnenMaterial(0f)", x, StringComparison.Ordinal);
        Assert.Contains("InnenMaterial(1f)", x, StringComparison.Ordinal);
        Assert.Contains("--ohne-vorwaermen-extra", x, StringComparison.Ordinal);
        // gleiches Eckformat wie der Innenraum (sonst andere Programme)
        var innen = Lesen(Ordner + "Haupt.Innenraum.cs");
        const string format = "(Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)";
        Assert.Contains(format, innen, StringComparison.Ordinal);
        Assert.Contains(format, x, StringComparison.Ordinal);
        // Innen-Materialien sind fest auf Tageslicht (sonst duerfte man sie nicht vorab anlegen)
        Assert.Contains("var tag = Tageslicht.Tag;", innen, StringComparison.Ordinal);
    }

    [Fact]
    public void Bewegt_MindestensEinTeilJeBild_BudgetNurFuerWeitere()
    {
        var b = Lesen(Ordner + "Haupt.Bewegt.cs");
        var schleife = b.IndexOf("while (_bewegtAufbau < BewegtTeile)", StringComparison.Ordinal);
        Assert.True(schleife > 0, "Aufbau-Schleife fehlt");
        var teil = b.IndexOf("switch (_bewegtAufbau++)", schleife, StringComparison.Ordinal);
        var budget = b.IndexOf("BewegtWeiterImSelbenBild(", schleife, StringComparison.Ordinal);
        Assert.True(teil > schleife && budget > teil, "das Budget darf erst nach dem ersten Teil des Bilds pruefen");
        Assert.Contains("bisherMs < BewegtBudgetMs && !Arg(\"--bewegt-ein-teil-je-bild\")", b, StringComparison.Ordinal);
        Assert.Contains("public const double BewegtBudgetMs = 40;", b, StringComparison.Ordinal);
        // im ersten Spielbild nur ein Teil (Los geht's bleibt wie vorher)
        Assert.Contains("if (erstesBild || !BewegtWeiterImSelbenBild(", b, StringComparison.Ordinal);
    }

    /// <summary>Lauf 90 (Emulator Runde 2 rot): "--ende-nach" endet erst nach dem fertigen Laden bis zum Menue (spaetestens nach der Frist).</summary>
    [Fact]
    public void EndeNach_WartetAufFertigesLaden()
    {
        var a = Lesen(Ordner + "Haupt.Austausch.cs");
        // GU-15 Schritt 1 (54c79e9): --ende-nach wartet auch auf die Pruefzeilen im Hintergrund (und damit auf den Zwischenspeicher)
        // S 0.83.0 (Lauf 1681, Export-Start-Test "Kamera: keine Zeile"): und auf die Kamera-Fahrt der Pruefung (--pruefsummen)
        Assert.Contains("&& ((_ladeFertig && _pruefzeilen is null or { IsCompleted: true } && _kameraHang is null or { IsCompleted: true })", a, StringComparison.Ordinal);
        Assert.Contains("|| jetzt >= _endeNachMs + EndeNachSpaetestensMs))", a, StringComparison.Ordinal);
        Assert.Contains("_kameraHang = Task.Run(() => KameraHangPruefen(d));", Lesen(Ordner + "Haupt.Nachladen.cs"), StringComparison.Ordinal);
        Assert.Contains("private const double EndeNachSpaetestensMs = 120_000;", a, StringComparison.Ordinal);
    }

    [Fact]
    public void StartTest_FaehrtVorherRunde_MitBeidenSchaltern()
    {
        var s = Lesen("werkzeuge/godot/startmessung.sh");
        // frischer Shader-Speicher fuer die Runde vorher
        Assert.Contains("[ -d \"$sc\" ] && mv \"$sc\" \"$sc.vorher\"", s, StringComparison.Ordinal);
        Assert.Contains("MESA_SHADER_CACHE_DISABLE=true runde vorher \"$aus/vorher\" --startmessung \"$aus/vorher.txt\" --ohne-vorwaermen-extra --bewegt-ein-teil-je-bild", s, StringComparison.Ordinal);
    }
}
