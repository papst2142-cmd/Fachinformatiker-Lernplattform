using System.Globalization;
using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-112: Lichtleiter zeigt vom ersten eigenen Bild an sein Startbild, und die Welt wird beim ersten Start hinter ihm Teil fuer Teil
/// aufgebaut, nie in einem einzigen Bild. Der Beleg im laufenden Spiel sind die Videos der Meldung SS-28 und die Zeilen „START“ im Protokoll.
/// </summary>
public sealed class ArkadeLichtleiterStartbildTests
{
    private static string Spiel() => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "sidescroller", "LichtleiterSpiel.cs"));

    /// <summary>Das Startbild haengt vor allem anderen Laden im Baum.</summary>
    internal static bool StartbildZuerst(string text)
    {
        var beginnen = text[text.IndexOf("protected override void Beginnen()", StringComparison.Ordinal)..];
        var start = beginnen.IndexOf("AddChild(_start)", StringComparison.Ordinal);
        return start >= 0 && start < beginnen.IndexOf("werte.json", StringComparison.Ordinal) && start < beginnen.IndexOf("abschnitte", StringComparison.Ordinal);
    }

    /// <summary>Das Spiel wird erst bereit, wenn die Welt hinter dem Startbild aufgebaut ist; das Startbild geht im selben Schritt.</summary>
    internal static bool WeltVorDemSpiel(string text)
    {
        var bereit = text[text.IndexOf("private async void Bereitmachen()", StringComparison.Ordinal)..];
        bereit = bereit[..bereit.IndexOf("\n    }\n", StringComparison.Ordinal)];
        var welt = bereit.IndexOf("await WeltVorbereiten()", StringComparison.Ordinal);
        var spiel = bereit.IndexOf("_bereit) = (true, true, true)", StringComparison.Ordinal);
        var weg = bereit.IndexOf("_start?.QueueFree()", StringComparison.Ordinal);
        // das Startbild geht im selben Schritt wie das Spiel bereit wird, nie erst nach einem weiteren Bild (es finge sonst Klicks ab)
        return welt >= 0 && welt < weg && weg < spiel && !bereit[weg..spiel].Contains("await", StringComparison.Ordinal);
    }

    [Fact]
    public void Startbild_KommtVorDemLaden() => Assert.True(StartbildZuerst(Spiel()));

    [Fact]
    public void Welt_WirdHinterDemStartbildAufgebaut() => Assert.True(WeltVorDemSpiel(Spiel()));

    [Fact]
    public void Welt_WirdStueckweiseAufgedeckt()
    {
        var text = Spiel();
        var vorbereiten = text[text.IndexOf("private async Task<bool> WeltVorbereiten()", StringComparison.Ordinal)..];
        Assert.Contains("teile[i].Visible = true", vorbereiten, StringComparison.Ordinal);
        Assert.Contains("FramePostDraw", vorbereiten, StringComparison.Ordinal);
        Assert.True(EinProgrammJeBild(text));
    }

    /// <summary>
    /// Weisung ARK-141: der Treiber baut ein Programm beim ersten Zeichnen, solange wirkt kein X. Darum endet ein Bild vor dem naechsten neuen Programm, und mit
    /// leerem Vorrat werden es nie mehr je Bild.
    /// </summary>
    internal static bool EinProgrammJeBild(string text)
    {
        var bild = text.IndexOf("if (neue > 0 && neue + programme.Count > schub)", StringComparison.Ordinal);
        var zeigen = text.IndexOf("teile[i].Visible = true", StringComparison.Ordinal);
        return bild >= 0 && bild < zeigen && text.Contains("(i, schub) = (0, 1)", StringComparison.Ordinal)
            && text.Contains("schub = !kalt && dauer < SchnellesBild ? schub * 2 : 1;", StringComparison.Ordinal);
    }

    /// <summary>So war es bis 0349611: nach einem schnellen Bild zwei Teile auf einmal, beim ersten Start also drei Programme in einem Bild (8 s).</summary>
    [Fact]
    public void Gegenprobe_MehrereProgrammeJeBild() => Assert.False(EinProgrammJeBild(
        "for (var (i, schub) = (0, 1); i < teile.Count;) { for (var k = i; k < ende; k++) { teile[k].Visible = true; } schub = dauer < SchnellesBild ? schub * 2 : 1; }"));

    [Fact]
    public void AndereMeere_NurBeiLeeremVorrat_UndJeArtEinmal()
    {
        var text = Spiel();
        Assert.Contains("if (await WeltVorbereiten() && DarfVorbereiten)", text, StringComparison.Ordinal);
        var andere = text[text.IndexOf("private async Task AndereMeereVorbereiten()", StringComparison.Ordinal)..];
        andere = andere[..andere.IndexOf("\n    }\n", StringComparison.Ordinal)];
        Assert.Contains("GroupBy(x => (x.Kulisse.Landschaft, x.Kulisse.Ferne, x.Nacht))", andere, StringComparison.Ordinal);
        // die eigene Welt kommt zurueck in den Baum
        Assert.Contains("AddChild(eigene)", andere, StringComparison.Ordinal);
    }

    /// <summary>Weisung ARK-141: nach dem X wird nichts mehr vorbereitet; jede Stelle, die auf ein Bild wartet, prueft es danach.</summary>
    internal static bool SchliessenHaeltAn(string text)
    {
        var decken = text[text.IndexOf("private async Task<bool> Aufdecken(", StringComparison.Ordinal)..];
        decken = decken[..decken.IndexOf("\n    }\n", StringComparison.Ordinal)];
        var stuecke = decken.Split("await ToSignal(")[1..];
        return text.Contains("DarfVorbereiten => !_schliesst && IsInstanceValid(this) && IsInsideTree();", StringComparison.Ordinal) && text.Contains("was == NotificationWMCloseRequest", StringComparison.Ordinal)
            && stuecke.Length == 2 && stuecke.All(s => s.Split('\n')[1].Trim() == "if (!DarfVorbereiten)")
            // das erste Bild gehoert den Vorboten; sie warten mit derselben Bedingung und melden, ob es weitergehen darf
            && Regex.IsMatch(decken, @"var darf = await Vorboten\.Abwarten\(boten, \(\) => DarfVorbereiten, TafelMalen\);[\s\S]*?if \(!darf\)\s*\{\s*return kalt;");
    }

    [Fact]
    public void Schliessen_HaeltDieVorbereitungAn() => Assert.True(SchliessenHaeltAn(Spiel()));

    [Fact]
    public void Gegenprobe_VorbereitungLiefNachDemXWeiter() => Assert.False(SchliessenHaeltAn(Spiel().Replace("if (!DarfVorbereiten)", "if (!IsInsideTree())", StringComparison.Ordinal)));

    /// <summary>
    /// Weisung ARK-144: Godot baut je Stoff erst eine Fassung fuer alle Lagen; was das Spiel nie braucht (Schatten), sagt der Stoff ab, sonst haelt sein erstes Bild
    /// das X laenger auf. Gilt nur, solange kein Licht des Spiels Schatten wirft.
    /// </summary>
    internal static bool OhneSchatten(string spiel, IEnumerable<string> stoffe) => !Regex.IsMatch(spiel, @"ShadowEnabled\s*=\s*true")
        && Regex.Count(spiel, @"new (DirectionalLight3D|OmniLight3D|SpotLight3D)\b") == Regex.Count(spiel, @"ShadowEnabled\s*=\s*false")
        && stoffe.All(s => Regex.Match(s, @"render_mode ([^;]*);").Groups[1].Value.Split(", ") is var m && (m.Contains("unshaded") || m.Contains("shadows_disabled")));

    private static string AlleQuellen() => string.Concat(Directory.GetFiles(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "sidescroller"), "*.cs").Select(File.ReadAllText));

    private static string[] AlleStoffe() => [.. Directory.GetFiles(Path.Combine(Pfade.Wurzel, "arkade", "arkade_lichtleiter", "stoffe"), "*.gdshader").Select(File.ReadAllText).Where(s => s.Contains("shader_type spatial", StringComparison.Ordinal))];

    [Fact]
    public void Stoffe_BauenKeineSchatten()
    {
        Assert.NotEmpty(AlleStoffe());
        Assert.True(OhneSchatten(AlleQuellen(), AlleStoffe()));
    }

    [Fact]
    public void Gegenprobe_StoffeMitSchatten()
    {
        Assert.False(OhneSchatten(AlleQuellen(), AlleStoffe().Select(s => s.Replace(", shadows_disabled", "", StringComparison.Ordinal))));
        Assert.False(OhneSchatten(AlleQuellen().Replace("ShadowEnabled = false", "ShadowEnabled = true", StringComparison.Ordinal), AlleStoffe()));
    }

    /// <summary>
    /// Weisung ARK-147: vor dem ersten Zeichnen fordert je Schar ein leerer Vorbote (Godots <c>use_indirect</c>, Stueckzahl 0 auf der Grafikkarte) das passende
    /// Programm an; sonst baut der Treiber zuerst die Fassung fuer alle Lagen, 1,5 bis 4 s am Stueck, und solange wirkt kein X. Einen Vorboten gibt es nur fuer
    /// Scharen, darum steht im Spiel kein Modell mit Licht als <c>MeshInstance3D</c> (die Hinweistafeln rechnen kein Licht).
    /// </summary>
    internal static bool VorbotenZuerst(string spiel, string vorboten, IEnumerable<(string Datei, string Text)> quellen)
    {
        var decken = spiel[spiel.IndexOf("private async Task<bool> Aufdecken(", StringComparison.Ordinal)..];
        var (stellen, warten, zeigen) = (decken.IndexOf("Vorboten.Stellen(", StringComparison.Ordinal), decken.IndexOf("await Vorboten.Abwarten(", StringComparison.Ordinal), decken.IndexOf("teile[i].Visible = true", StringComparison.Ordinal));
        return stellen >= 0 && stellen < warten && warten < zeigen
            && Regex.IsMatch(vorboten, @"MultimeshAllocateData\([^;]*, true\);") && !vorboten.Contains("VisibleInstanceCount", StringComparison.Ordinal)
            && quellen.All(q => q.Datei == "Schilder.cs" || !Regex.IsMatch(q.Text, @"\bnew MeshInstance3D\b|MeshInstance3D \w+ = new\("));
    }

    private static string Vorboten() => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "sidescroller", "Vorboten.cs"));

    /// <summary>
    /// SS-37: Ob der Vorrat des Treibers leer war, entscheidet unter OpenGL eine eigene, groessere Grenze. Dort steckt das Zeichnen in der gemessenen Zeit; mit der
    /// Grenze der Vorboten galt jeder Start als erster und dauerte 10,2 statt 5,9 s.
    /// </summary>
    internal static bool OpenGlHatEigeneGrenze(string spiel)
        => Regex.Match(spiel, @"const ulong LangesProgrammOpenGl = (\d+);") is { Success: true } gl && int.Parse(gl.Groups[1].Value, CultureInfo.InvariantCulture) >= 1000
            && Regex.IsMatch(spiel, @"kalt = Vorboten\.Moeglich \? [^:;]*LangesProgramm \* zahl\) : [^;]*LangesProgrammOpenGl \* \(ulong\)neue\);");

    [Fact]
    public void Vorrat_OpenGlHatEigeneGrenze() => Assert.True(OpenGlHatEigeneGrenze(Spiel()));

    [Fact]
    public void Gegenprobe_VorratOpenGl()
    {
        Assert.False(OpenGlHatEigeneGrenze(Spiel().Replace("LangesProgrammOpenGl = 1000", "LangesProgrammOpenGl = 100", StringComparison.Ordinal)));
        Assert.False(OpenGlHatEigeneGrenze(Spiel().Replace("LangesProgrammOpenGl * (ulong)neue", "LangesProgramm * (ulong)neue", StringComparison.Ordinal)));
    }

    private static List<(string Datei, string Text)> Quellen() => [.. Directory.GetFiles(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "sidescroller"), "*.cs").Select(d => (Path.GetFileName(d), File.ReadAllText(d)))];

    [Fact]
    public void Vorboten_FordernDieProgrammeVorDemZeichnenAn() => Assert.True(VorbotenZuerst(Spiel(), Vorboten(), Quellen()));

    [Fact]
    public void Gegenprobe_Vorboten()
    {
        Assert.False(VorbotenZuerst(Spiel().Replace("Vorboten.Stellen(", "Weg(", StringComparison.Ordinal), Vorboten(), Quellen()));
        Assert.False(VorbotenZuerst(Spiel(), Vorboten().Replace(", true);", ", false);", StringComparison.Ordinal), Quellen()));
        Assert.False(VorbotenZuerst(Spiel(), Vorboten(), [.. Quellen(), ("Alt.cs", "AddChild(new MeshInstance3D { Mesh = x });")]));
        Assert.False(VorbotenZuerst(Spiel(), Vorboten(), [.. Quellen(), ("Alt.cs", "private readonly MeshInstance3D _kabel = new(), _boden = new();")]));
    }

    /// <summary>
    /// Weisung ARK-147 (Bilder unveraendert): Schatten und Tinte decken ab (blend_mix), der Schein addiert (blend_add), und alle liegen in derselben Tiefe. Die
    /// Reihenfolge darf nicht davon abhaengen, was beim Laden zuerst sichtbar wurde: jeder abdeckende Stoff hat den Rang nach dem Licht, das Licht keinen.
    /// </summary>
    internal static bool FesteReihenfolge(string spiel, IEnumerable<(string Name, string Text)> stoffe) =>
        Regex.IsMatch(spiel, @"ShaderMaterial UeberDemLicht\(string name\)\s*\{[^}]*RenderPriority = 1;")
        && !spiel.Contains("UeberDemLicht(\"licht\")", StringComparison.Ordinal)
        && stoffe.Where(s => s.Text.Contains("blend_mix", StringComparison.Ordinal)).ToList() is { Count: > 0 } decken
        && decken.All(s => spiel.Contains($"UeberDemLicht(\"{s.Name}\")", StringComparison.Ordinal) && !spiel.Contains($" Stoff(\"{s.Name}\")", StringComparison.Ordinal));

    private static List<(string Name, string Text)> StoffeMitNamen() => [.. Directory.GetFiles(Path.Combine(Pfade.Wurzel, "arkade", "arkade_lichtleiter", "stoffe"), "*.gdshader").Select(d => (Path.GetFileNameWithoutExtension(d), File.ReadAllText(d)))];

    [Fact]
    public void Durchsichtiges_HatFesteReihenfolge() => Assert.True(FesteReihenfolge(AlleQuellen(), StoffeMitNamen()));

    [Fact]
    public void Gegenprobe_OhneFesteReihenfolge()
    {
        Assert.False(FesteReihenfolge(AlleQuellen().Replace("UeberDemLicht(\"schatten\")", "Stoff(\"schatten\")", StringComparison.Ordinal), StoffeMitNamen()));
        Assert.False(FesteReihenfolge(AlleQuellen().Replace("stoff.RenderPriority = 1;", "", StringComparison.Ordinal), StoffeMitNamen()));
    }

    [Fact]
    public void Gegenprobe_AlterStand()
    {
        // so sah Testprogramm 18 aus: kein Startbild, die Welt wurde sofort sichtbar
        const string alt = "protected override void Beginnen()\n{\n _texte = Lesen(\"texte.json\"); _werte = Lesen(\"werte.json\"); abschnitte\n}\n"
            + "    private async void Bereitmachen()\n    {\n        await _buch.Malen(_schilder);\n        (_welt.Visible, _anzeige.Visible, _bereit) = (true, true, true);\n    }\n";
        Assert.False(StartbildZuerst(alt));
        Assert.False(WeltVorDemSpiel(alt));
    }
}
