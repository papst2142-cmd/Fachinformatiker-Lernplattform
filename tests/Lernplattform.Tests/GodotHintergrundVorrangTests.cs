namespace Lernplattform.Tests;

/// <summary>
/// Umstieg Godot (Weisung GU-25, Testkarte kalt Mitte je Bild 101,6/102,3 ms in den Godot-Laeufen 94/97, Grenze 100): Quelltext-Pruefung
/// der Entlastung beim kalten Start. (1) Alle Hintergrund-Straenge des Nachladens (Schneiden, Pruefzeilen, Pruefzeilen dauernd) laufen
/// auf eigenen Straengen mit dem geringsten Vorrang des Systems (Linux/Android nice 19), nie im Thread-Pool; Gegenprobe
/// --hintergrund-normal. (2) Die Pruefzeile Wege-Stoss sucht Stellen ueber ein Gitter statt ueber die ganze Liste und die Flaechen
/// ohne Aufzaehler (gleiches Ergebnis, Testkarte lokal bitgleich gegen den alten Stand, Stadt 1 prueft der Start-Test).
/// Die Zeiten belegt der Start-Test (startmessung.sh, Runde testkarte).
/// </summary>
public sealed class GodotHintergrundVorrangTests
{
    private static string Lesen(string pfad) => File.ReadAllText(Path.Combine(Pfade.Wurzel, pfad));

    [Fact]
    public void Nachladen_AlleHintergrundStraenge_MitGeringstemVorrang()
    {
        var n = Lesen("src/Lernplattform.Godot/src/Haupt.Nachladen.cs");
        Assert.Contains("NiedrigStarten(\"Nachladen\", () => HintergrundStrang(d, arbeit));", n, StringComparison.Ordinal);
        Assert.Contains("NiedrigStarten(\"Pruefzeilen\", () => Abschliessen(d, arbeit));", n, StringComparison.Ordinal);
        Assert.Contains("NiedrigStarten(\"Pruefzeilen dauernd\", () =>", n, StringComparison.Ordinal);
        // nice 19 nur fuer den eigenen Strang (PRIO_PROCESS mit der Kennung des Strangs), nie fuer einen Strang des Thread-Pools
        Assert.Contains("SetPriority(0, GetTid(), 19) == 0", n, StringComparison.Ordinal);
        Assert.Contains("new System.Threading.Thread(() =>", n, StringComparison.Ordinal);
        Assert.DoesNotContain("Task.Run(() => Abschliessen", n, StringComparison.Ordinal);
        Assert.DoesNotContain("Task.Run(() =>\n                {\n                    while (!Volatile.Read(ref _smFertig))", n, StringComparison.Ordinal);
        // Gegenprobe und Beleg im Protokoll
        Assert.Contains("Arg(\"--hintergrund-normal\")", n, StringComparison.Ordinal);
        Assert.Contains("Straenge mit geringstem Vorrang {Volatile.Read(ref _niedrigZahl)}", n, StringComparison.Ordinal);
    }

    [Fact]
    public void WegeStoss_StellenUeberGitter_FlaechenOhneAufzaehler()
    {
        var w = Lesen("src/Lernplattform.GodotEngine/WegeStoss.cs");
        // keine Suche ueber die ganze Liste je Probe mehr
        Assert.DoesNotContain("stellen.FindIndex(", w, StringComparison.Ordinal);
        Assert.DoesNotContain("einmal.Any(", w, StringComparison.Ordinal);
        Assert.Contains("var i = gitter.Erste(stellen, artText, p);", w, StringComparison.Ordinal);
        Assert.Contains("if (einmalGitter.Erste(einmal, s.Art, s.Ort) < 0)", w, StringComparison.Ordinal);
        // gleiche Stelle wie vorher: kleinste Nummer mit gleicher Art und Abstand unter StelleRadius, neun Zellen der Kante StelleRadius
        Assert.Contains("private static int Zahl(float v) => (int)MathF.Floor(v / StelleRadius);", w, StringComparison.Ordinal);
        Assert.Contains("if ((beste < 0 || i < beste) && Vector2.Distance(liste[i].Ort, p) < StelleRadius)", w, StringComparison.Ordinal);
        Assert.Contains("for (var dx = -1; dx <= 1; dx++)", w, StringComparison.Ordinal);
        // Weg, Eben, Strasse ohne Aufzaehler
        Assert.DoesNotContain("=> An(p).Any(", w, StringComparison.Ordinal);
        Assert.Contains("foreach (var i in ZelleBei(p))", w, StringComparison.Ordinal);
    }
}
