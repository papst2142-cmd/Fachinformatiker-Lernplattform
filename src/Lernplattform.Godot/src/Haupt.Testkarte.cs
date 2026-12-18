using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Umstieg Godot (GU-01 Frage 3a, Luecke L12): Nachlade-Probe mit der grossen Testkarte (256 x 256 Felder, Stadt 1 als 4 x 4
/// Kopien), nur mit <c>--testkarte &lt;datei.fistadt&gt; --startmessung &lt;bericht.txt&gt;</c>, ohne Spielstand. Wie der Teil
/// "nachladen" des alten Start-Tests (AutoMessung.Nachladen): die Stadt wird aus der Datei gerechnet und aufgebaut, dann geht der
/// Mittelpunkt der Stadtteile (wie die Figur) die Schlangenlinie ueber die ganze Karte (Reihen 64 Felder, Rand 32, Tempo 3 x
/// Gehtempo, ein Bild hoechstens 0,25 s). Gemessen: Startzeiten, jedes Bild ("Testkarte Gang"), Wechsel der Stadtteile; Fehler,
/// wenn ein Stadtteil nie geladen war (Weg deckt die Karte nicht) oder ein Stadtteil im Nahkreis nicht geladen ist.
/// </summary>
public partial class Haupt
{
    /// <summary>GU-17: Grenzen der Testkarte; true erst mit dem echten Nachladen (Meldung GU-13).</summary>
    private static readonly bool TestkarteGrenzenScharf = false;

    private List<(float X, float Z)>? _tkWeg;
    private int _tkI;
    private double _tkLetztes = -1, _tkAb;
    private int _tkWechsel, _tkGeladenVorher = -1, _tkLoecher;
    private readonly HashSet<int> _tkJemals = [];
    private bool _tkFertig;

    private string? TestkarteDatei()
    {
        var a = AlleArgs();
        var i = Array.IndexOf(a, "--testkarte");
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    /// <summary>Fassung aus der Testkarte (null = ohne Schalter: die Stadt des Spiels).</summary>
    private Lernplattform.Core.Stadtbau.StadtFassung? TestkarteFassung() =>
        TestkarteDatei() is { } p ? Lernplattform.Core.Stadtbau.StadtFassung.Lesen(File.ReadAllBytes(p)) : null;

    /// <summary>Je Bild vor dem Nachladen der Stadtteile (aus _Process).</summary>
    private void TestkarteSchritt(double dt)
    {
        if (_tkFertig)
        {
            // GU-24: erst beenden, wenn der Zwischenspeicher geschrieben ist (nach den Pruefzeilen), damit der zweite Start nur liest
            if (_tkEndeWarten && _pruefzeilen is null or { IsCompleted: true })
            {
                _tkEndeWarten = false;
                GetTree().Quit();
            }
            return;
        }
        if (TestkarteDatei() is null || StartmessungDatei() is not { } datei || _d is null || !_startZeiten.Hat("vorgewaermt"))
        {
            return;
        }
        var jetzt = SmJetzt();
        if (_tkWeg is null)
        {
            _sm = new StartMessung();
            foreach (var n in new[] { "Stadt gerechnet", "aufgebaut", "erstes Stadtbild", "vorgewaermt" })
            {
                if (_startZeiten.Ms(n) is { } ms)
                {
                    _sm.Punkt("Testkarte: Start bis " + n, ms);
                }
                else
                {
                    _sm.Fehlt("Testkarte: Startzeit fehlt: " + n);
                }
            }
            _tkWeg = Schlange(_d.Breite, _d.Tiefe, 64f, 32f);
            _ort = new Vector3(_tkWeg[0].X, _d.BodenAn(_tkWeg[0].X, _tkWeg[0].Z), _tkWeg[0].Z);
            _tkI = 1;
            _tkAb = jetzt;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"TESTKARTE Karte {_d.Breite} x {_d.Tiefe}, Stadtteile {_d.Kacheln.Count}, Netze {_d.Netze.Count}, Wegpunkte {_tkWeg.Count}"));
        }
        else
        {
            _sm!.Bild("Testkarte Gang", jetzt - _tkLetztes);
        }
        _tkLetztes = jetzt;
        // Stadtteile des letzten Bilds: Wechsel zaehlen, jeder im Nahkreis muss geladen sein (Wunsch: nie ein Loch vor der Figur)
        if (_geladen.Count != _tkGeladenVorher)
        {
            _tkWechsel++;
            _tkGeladenVorher = _geladen.Count;
        }
        _tkJemals.UnionWith(_geladen);
        for (var i = 0; i < _d.Kacheln.Count; i++)
        {
            if (_d.Kacheln[i].Abstand(_ort.X, _ort.Z) <= _d.Nah && !_geladen.Contains(i) && _tkI > 1)
            {
                _tkLoecher++;
            }
        }
        // weiter auf dem Weg
        var schritt = (float)Math.Min(dt, 0.25) * 3f * StadtSpiel.Tempo;
        var pos = new Vector2(_ort.X, _ort.Z);
        while (schritt > 0 && _tkI < _tkWeg.Count)
        {
            var ziel = new Vector2(_tkWeg[_tkI].X, _tkWeg[_tkI].Z);
            var rest = pos.DistanceTo(ziel);
            if (rest <= schritt)
            {
                pos = ziel;
                schritt -= rest;
                _tkI++;
            }
            else
            {
                pos += (ziel - pos) / rest * schritt;
                schritt = 0;
            }
        }
        _ort = new Vector3(pos.X, _d.BodenAn(pos.X, pos.Y), pos.Y);
        if (_tkI < _tkWeg.Count && jetzt - _tkAb < 30 * 60_000)
        {
            return;
        }
        _tkFertig = true;
        _sm!.Punkt("Testkarte: Gang ueber die ganze Karte", jetzt - _tkAb);
        if (_tkI < _tkWeg.Count)
        {
            _sm.Fehlt($"Testkarte: Gang nach 30 Minuten nicht fertig (Wegpunkt {_tkI} von {_tkWeg.Count})");
        }
        if (_tkJemals.Count < _d.Kacheln.Count)
        {
            _sm.Fehlt($"Testkarte: nur {_tkJemals.Count} von {_d.Kacheln.Count} Stadtteilen je geladen (Weg deckt die Karte nicht)");
        }
        if (_tkLoecher > 0)
        {
            _sm.Fehlt($"Testkarte: {_tkLoecher}-mal ein Stadtteil im Nahkreis nicht geladen");
        }
        // GU-17 Frage 4 = b: Stadt gerechnet hoechstens 2 s und Gehen 400/100 ms auch mit der Testkarte. Scharf erst mit dem
        // echten Nachladen (TestkarteGrenzenScharf, Meldung GU-13): heute rechnet Godot alle 256 Stadtteile vorab (195 s), die
        // Grenze waere in jedem Lauf rot und braeche die Probe vor den folgenden Schritten ab; bis dahin nur Angabe im Protokoll
        if (TestkarteGrenzenScharf)
        {
            _sm.GrenzenPruefen("Testkarte: ", false, "Testkarte Gang", true, Arg("--startmessung-grenzen-gegenprobe") ? 0.01 : 1);
        }
        else
        {
            var probe = new StartMessung();
            foreach (var (n, ms) in _sm.Punkte)
            {
                probe.Punkt(n, ms);
            }
            probe.GrenzenPruefen("Testkarte: ", false, "Testkarte Gang", false);
            foreach (var f in probe.Fehler)
            {
                GD.Print("TESTKARTE GRENZE (noch nicht scharf, wartet auf Nachladen): " + f);
            }
        }
        GD.Print($"TESTKARTE Wechsel der Stadtteile {_tkWechsel}, je geladen {_tkJemals.Count} von {_d.Kacheln.Count}, Loecher {_tkLoecher}");
        var bericht = _sm.Bericht();
        GD.Print(bericht);
        File.WriteAllText(datei, bericht);
        _tkEndeWarten = true;
    }

    private bool _tkEndeWarten;

    /// <summary>Stadt nicht gerechnet: mit --testkarte Bericht mit Fehler schreiben und beenden (sonst nichts).</summary>
    private void TestkarteAbbruch(string grund)
    {
        if (TestkarteDatei() is null || StartmessungDatei() is not { } datei || _tkFertig)
        {
            return;
        }
        _tkFertig = true;
        var m = new StartMessung();
        m.Fehlt("Testkarte: " + grund);
        File.WriteAllText(datei, m.Bericht());
        GetTree().Quit(1);
    }

    /// <summary>Weg wie <c>Nachladeprobe.Schlange</c> der App: Reihen im Abstand <paramref name="reihen"/>, Rand <paramref name="rand"/>.</summary>
    internal static List<(float X, float Z)> Schlange(float breite, float tiefe, float reihen, float rand)
    {
        var punkte = new List<(float X, float Z)>();
        var links = true;
        for (var z = rand; z <= tiefe - rand + 0.01f; z += reihen)
        {
            punkte.Add((links ? rand : breite - rand, z));
            punkte.Add((links ? breite - rand : rand, z));
            links = !links;
        }
        return punkte;
    }
}
