using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using Lernplattform.GodotEngine;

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
    /// <summary>
    /// GU-17/GU-24: Grenzen der Testkarte scharf (seit dem echten Nachladen, GU-15 Schritte 2-5). Zweiter Start (Stadt aus dem
    /// Zwischenspeicher, Schalter --testkarte-zweit): alle Grenzen und "Kachel bauen" hoechstens 200 ms. Kalter Start: nur die
    /// Gehen-Grenzen (400/100 ms) und kein Loch im Nahkreis, die Startzeiten nur Angabe (GU-23 F3, GU-24).
    /// </summary>
    private static readonly bool TestkarteGrenzenScharf = true;

    /// <summary>GU-23 F3 = a: Grenze eines Stadtteils aus dem Zwischenspeicher (lesen und bauen), ms.</summary>
    internal const double KachelBauenGrenzeMs = 200;

    private List<(float X, float Z)>? _tkWeg;
    private int _tkI;
    private double _tkLetztes = -1, _tkAb;
    private int _tkWechsel, _tkGeladenVorher = -1, _tkLoecher;
    private readonly HashSet<int> _tkJemals = [];
    private bool _tkFertig;
    private double _tkGcPause;
    private int _tkGebautVorher = -1, _tkGebautZahl;
    private long _tkGebautBytes;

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
                GodotEnde.Beenden(GetTree());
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
            // GU-23 F3: langsame Bilder des Gangs zerlegt ins Protokoll (nur Angabe, Ursache finden)
            var gcPause = GC.GetTotalPauseDuration().TotalMilliseconds;
            if (_zbLetztesBild is { Ms: >= 200 } lb)
            {
                GD.Print(Zeitbuch.Zerlegung(string.Create(CultureInfo.InvariantCulture,
                    $"Testkarte langsames Bild (Speicherbereinigung {gcPause - _tkGcPause:0} ms, Gen2 {GC.CollectionCount(2)})"), [lb]));
            }
            _tkGcPause = gcPause;
        }
        _tkLetztes = jetzt;
        // Stadtteile des letzten Bilds: Wechsel zaehlen, jeder im Nahkreis muss geladen sein (Wunsch: nie ein Loch vor der Figur)
        if (_geladen.Count != _tkGeladenVorher)
        {
            _tkWechsel++;
            _tkGeladenVorher = _geladen.Count;
        }
        _tkJemals.UnionWith(_geladen);
        // GU-15 Schritt 4: ferne Stadtteile entladen; hoechste Zahl gleichzeitig gebauter Stadtteile und ihre Netzdaten
        if (_gebaut.Count != _tkGebautVorher)
        {
            _tkGebautVorher = _gebaut.Count;
            var netze = _gebaut.SelectMany(KachelNetze).ToHashSet();
            var bytes = netze.Sum(nr => ((long)_d.Netze[nr].Ecken.Length + _d.Netze[nr].Indizes.Length) * 4);
            if (bytes > _tkGebautBytes)
            {
                (_tkGebautBytes, _tkGebautZahl) = (bytes, _gebaut.Count);
            }
        }
        for (var i = 0; i < _d.Kacheln.Count; i++)
        {
            if (_d.Kacheln[i].Abstand(_ort.X, _ort.Z) <= _d.Nah && !_geladen.Contains(i) && _tkI > 1)
            {
                _tkLoecher++;
            }
        }
        // Gegenprobe der Loch-Pruefung: beim ersten Loch fertig (der Rest des Gangs zeigt nichts Neues)
        var lochGegenprobe = Arg("--nachladen-gegenprobe-langsam") && _tkLoecher > 0;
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
        if (_tkI < _tkWeg.Count && jetzt - _tkAb < 30 * 60_000 && !lochGegenprobe)
        {
            return;
        }
        _tkFertig = true;
        _sm!.Punkt("Testkarte: Gang ueber die ganze Karte", jetzt - _tkAb);
        var zweit = Arg("--testkarte-zweit");
        // GU-23 F3: Tempo des Gangs mindestens schnellstes Joggen (6,0 m/s): kein Loch im Nahkreis auch beim Joggen
        var gangMs = 3f * StadtSpiel.Tempo / StadtSzene.Meter;
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"TESTKARTE Tempo des Gangs {gangMs:0.0} m/s (schnellstes Joggen {FigurGang.HoechstMs:0.0} m/s), {(zweit ? "zweiter Start" : "kalter Start")}{(_nachAusSpeicher ? ", Stadt aus dem Zwischenspeicher" : "")}"));
        if (gangMs < FigurGang.HoechstMs)
        {
            _sm.Fehlt($"Testkarte: Gang langsamer als schnellstes Joggen ({gangMs:0.0} m/s)");
        }
        if (zweit && !_nachAusSpeicher)
        {
            _sm.Fehlt("Testkarte: zweiter Start las die Stadt nicht aus dem Zwischenspeicher");
        }
        // GU-23 F3 = a: Kachel bauen = Stadtteil lesen (kalt: schneiden) und bauen, hoechster Wert ueber alle gebauten Stadtteile
        if (_kachelBauJe.Count > 0)
        {
            var (kHoch, msHoch) = _kachelBauJe.Select(kv => (kv.Key, kv.Value + (kv.Key < _nachTeilMs.Length ? _nachTeilMs[kv.Key] : 0)))
                .MaxBy(x => x.Item2);
            _sm.Punkt(zweit ? "Testkarte: Kachel bauen (lesen und bauen, hoechstens)" : "Testkarte: Kachel bauen kalt (schneiden und bauen, hoechstens)", msHoch);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"TESTKARTE Kachel bauen: {_kachelBauJe.Count} Stadtteile gebaut, hoechstens {msHoch:0.0} ms (Stadtteil {kHoch}, davon bauen {_kachelBauJe[kHoch]:0.0} ms)"));
        }
        else
        {
            _sm.Fehlt("Testkarte: kein Stadtteil nachgebaut (Messpunkt Kachel bauen fehlt)");
        }
        if (_tkI < _tkWeg.Count && !lochGegenprobe)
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
        var faktor = Arg("--startmessung-grenzen-gegenprobe") ? 0.01 : 1;
        if (TestkarteGrenzenScharf)
        {
            _sm.GrenzenPruefen("Testkarte: ", false, "Testkarte Gang", true, faktor, nurGehen: !zweit);
            if (zweit && _sm.Punkte.FirstOrDefault(p => p.Name.StartsWith("Testkarte: Kachel bauen (", StringComparison.Ordinal)) is { Name: not null } kb
                && kb.Ms > KachelBauenGrenzeMs * faktor)
            {
                _sm.Fehlt(string.Create(CultureInfo.InvariantCulture, $"Grenze: {kb.Name} {kb.Ms:0} ms ueber {KachelBauenGrenzeMs * faktor:0} ms"));
            }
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
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"TESTKARTE gebaut hoechstens {_tkGebautZahl} von {_d.Kacheln.Count} Stadtteilen gleichzeitig, Netzdaten {_tkGebautBytes / 1048576.0:0.0} MB (alle Netze der Stadt {_d.Netze.Sum(n => ((long)n.Ecken.Length + n.Indizes.Length) * 4) / 1048576.0:0.0} MB)"));
        GD.Print($"TESTKARTE Wechsel der Stadtteile {_tkWechsel}, je geladen {_tkJemals.Count} von {_d.Kacheln.Count}, Loecher {_tkLoecher}");
        var bericht = _sm.Bericht();
        GD.Print(bericht);
        File.WriteAllText(datei, bericht);
        _tkEndeWarten = true;
        if (lochGegenprobe)
        {
            // Gegenprobe: nicht auf Pruefzeilen und Zwischenspeicher warten (der langsame Hintergrund braeuchte Minuten)
            _tkEndeWarten = false;
            GodotEnde.Beenden(GetTree());
        }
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
        GodotEnde.Beenden(GetTree(), 1);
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
