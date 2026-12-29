using System.Text.Json;
using Godot;
using Lernplattform.GodotTeil;
using FileAccess = Godot.FileAccess;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Automatenspiel „Neustart“ (Weisung ARK-1): zeigt einen <see cref="Lauf"/> an. Die Regeln rechnen im festen Takt ohne Godot, hier sind
/// nur Eingabe, Bild, Ton und die Tafeln. Level, Zahlen, Grafik und Toene kommen aus dem Paket.
/// </summary>
public sealed partial class Neustart : ArkadeSpiel
{
    private const string ErfolgProbe = "neustart_probe_geschafft";
    private Reihe _reihe = null!;
    private Fortschritt _fortschritt = new();
    private string _kennung = "";
    private readonly Dictionary<string, Level> _alle = [];
    private string _ordner = "";
    private Level _level = null!;
    private Werte _werte = null!;
    private Texte _woerter = new();

    /// <summary>Weisung ARK-39: Bestenlisten und Uhr (Datei der Arkade-Grundlage), die Zeiten fuer Platz 1 (ARK-87) und was nach dem Level zu zeigen ist.</summary>
    private ArkadeBestenstand _besten = new();
    private Bestwerte _platz1 = null!;
    private string _laufKennung = "";
    private bool _gezaehlt;
    private ArkadeErgebnis? _ergebnis, _durchErgebnis;

    /// <summary>Aufgehobene Tablets (Nummer des Dings), die aufgehen, sobald eine Sekunde lang Ruhe ist (Plan JR-16).</summary>
    private readonly Queue<int> _lesen = new();
    private float _ruheSeit;
    private bool _buchAusAuswahl;
    private Lauf _lauf = null!;
    private Node3D _welt = null!;
    private Station _station = null!;
    private Figur _figur = null!;
    private Camera3D _kamera = null!;
    private Anzeige _anzeige = null!;
    private Klang _klang = null!;
    private readonly List<(Node3D Knoten, AnimationPlayer? Spieler, string Jetzt)> _gegner = [];
    private MeshInstance3D _ping = null!;
    private ShaderMaterial _pingFarbe = null!, _schild = null!;
    private MultiMesh _schein = null!, _zellen = null!, _brocken = null!, _tablets = null!, _wissen = null!;
    private readonly List<(Vector3 Ort, Color Farbe, float Groesse, float Alter, float Dauer)> _blitze = [];
    private MeshInstance3D _holo = null!;
    private ShaderMaterial _holoFarbe = null!;
    private float _holoDa;
    private Vector3 _pingOrt, _pingBei, _schildRichtung = new(1, 0, 0);

    /// <summary>Auf welcher Seite der Figur Ping schwebt: -1 links, 1 rechts, dazwischen fliegt er vor ihr herum.</summary>
    private float _pingSeite = -1;

    /// <summary>Kurzes Stocken nach einem Treffer und die Zeit seit dem Hauptschalter (-1 = noch nicht).</summary>
    private float _stockt, _ende = -1, _abstand = 27, _voraus;
    private Node3D? _knopf;
    private float[] _zuckt = [];
    private float _rest, _zeit, _stromZiel, _strom, _kameraX, _kameraY, _schildAn, _wackeln;
    /// <summary>Es wird geschossen; <c>_angetippt</c> = dauerhaft an, wenn Schießen nur angetippt wird.</summary>
    private bool _dauerfeuer, _angetippt, _springen, _aktion, _waffe, _rad;
    private readonly ArkadeFadenkreuz _kreuz = new();
    private Einstellung _einstellung = new();

    /// <summary>Was sich das Spiel merkt (Speicherort des Automaten).</summary>
    public sealed record Einstellung
    {
        public bool Ruhig { get; init; }

        /// <summary>false = Schießen antippen (Dauerfeuer an/aus), true = gedrueckt halten; ohne eigene Wahl mit dem Finger antippen, sonst halten.</summary>
        public bool? Halten { get; init; }
    }

    protected override void Beginnen()
    {
        _ordner = $"res://arkade/{Kontext.Kennung}";
        ArkadeEingabe.Einrichten(Kontext.Tasten);
        foreach (var (aufgabe, knopf) in Steuerung.Knoepfe)
        {
            ArkadeEingabe.Knopf(aufgabe, knopf);
        }
        foreach (var (aufgabe, knopf) in Steuerung.Zusatz)
        {
            ArkadeEingabe.KnopfZusaetzlich(aufgabe, knopf);
        }
        if (!Kontext.Touch)
        {
            // Nico 24.12.2026: am PC zielt und schiesst die Maus; Tasten und Controller bleiben daneben
            ArkadeEingabe.MausSchiesst();
            ArkadeEingabe.MausWechselt();
        }
        ProbeLesen();
        // vereinfachte Fassungen der Modelle (macht der Import von selbst) je nach Grafikstufe frueher nehmen (auch auf Hoch unter 80 000 Dreiecken); am Ende zurueck
        _lodVorher = GetViewport().MeshLodThreshold;
        Vereinfachen();
        GetViewport().SizeChanged += Vereinfachen;
        _einstellung = Laden();
        _werte = Werte.Lesen(Text("werte.json"));
        _reihe = Reihe.Lesen(Text("level/reihe.json"));
        _woerter = Texte.Lesen(Text("texte.json"));
        foreach (var k in _reihe.MitBonus)
        {
            _alle[k] = ProbeLevel(_woerter.Einsetzen(k, Level.Lesen(Text($"level/{k}.json"))));
        }
        _fortschritt = Fortschritt.Lesen(Gespeichert("fortschritt.json"));
        _platz1 = Bestwerte.Lesen(Text("platz1.json"));
        _besten = !Probe || _gespeichert ? ArkadeBestenTafel.Laden(Kontext) : new();
        _kennung = _probeLevel.Length > 0 ? _probeLevel : _fortschritt.Weiter(_reihe);
        // auch die eigene Startszene bleibt fuer „Noch einmal spielen“ festgehalten
        _ = Vorrat.Laden<PackedScene>(SceneFilePath);
        _klang = new Klang($"{_ordner}/ton", Kontext.Ton, Kontext.Musik);
        AddChild(_klang);
        Aufbauen();
        _anzeige = new Anzeige(Kontext.Touch, Geraet);
        _anzeige.Weiter += () =>
        {
            if (!_begonnen && _fortschritt.Level.Count == 0)
            {
                BilderZeigen(true, Los);
            }
            else
            {
                Los();
            }
        };
        _anzeige.Verlassen += () =>
        {
            if (_knopfprobe)
            {
                // die Probe zaehlt nur, sonst waere das Spiel nach dem ersten Mal weg (den echten Weg prueft die Endprobe des Wirts)
                _verlassen++;
                return;
            }
            VersuchZaehlen();
            Beenden(_lauf.AnzahlZellen);
        };
        _anzeige.NochEinmal += Neu;
        _anzeige.Gewaehlt += Wechseln;
        _anzeige.Auswahl += () => _anzeige.Karte(_reihe, _fortschritt, _alle, Bestzeit);
        _anzeige.Gelesen += () => Pause(false);
        _anzeige.BuchGewuenscht += () =>
        {
            _buchAusAuswahl = !_anzeige.InPause;
            _anzeige.Buch(_reihe, _buchAusAuswahl ? _fortschritt : _fortschritt.Gefunden(_kennung, _lauf), _alle, _woerter, 0, Listen());
        };
        _anzeige.Zurueck += () =>
        {
            if (_anzeige.InBuch && _buchAusAuswahl)
            {
                _anzeige.Karte(_reihe, _fortschritt, _alle, Bestzeit);
            }
            else if (_ende >= 0)
            {
                EndeZeigen();
            }
            else if (_begonnen)
            {
                Pause(true);
            }
            else
            {
                Titelbild();
            }
        };
        _anzeige.RuhigGeaendert += r => { _lauf.Schwierigkeit(r); Merken(_einstellung with { Ruhig = r }); };
        _anzeige.HaltenGeaendert += h => { _dauerfeuer = _angetippt = false; Merken(_einstellung with { Halten = h }); };
        // ein Controller am Tablet schießt gehalten wie am PC, der Finger angetippt
        Geraet.Gewechselt += () =>
        {
            _angetippt = false;
            _anzeige.Einstellen(_einstellung.Ruhig, Halten);
        };
        AddChild(_anzeige);
        _anzeige.AddChild(_kreuz);
        _anzeige.Einstellen(_einstellung.Ruhig, Halten);
        Neu();
        if (!Probe)
        {
            Titelbild();
        }
        else if (_tafelProbe.Length > 0)
        {
            ProbeTafel();
        }
    }

    private bool _begonnen;

    private void Los()
    {
        Pause(false);
        Anfangen();
    }

    /// <summary>Vier stehende Bilder mit je einem Satz, vor dem ersten Level oder nach dem Finale; jederzeit zu ueberspringen (Konzept Kapitel 1).</summary>
    private void BilderZeigen(bool anfang, Action danach)
    {
        _klang.Musik(anfang ? "4" : "5");
        _anzeige.Bilder(BilderVorlegen(anfang), () =>
        {
            if (anfang)
            {
                _klang.Musik(Musikwelt);
            }
            danach();
        });
    }

    private List<(Texture2D, string)> BilderVorlegen(bool anfang) =>
        [.. (anfang ? _woerter.Anfang : _woerter.Schluss).Select((satz, i) => (Vorrat.Laden<Texture2D>($"{_ordner}/grafik/bilder/{(anfang ? "anfang" : "schluss")}{i + 1}.jpg"), satz))];

    /// <summary>Jede Welt hat ihre eigene Musik, Bonuslevel und Bilder die ruhige „4“, der Schluss „5“.</summary>
    /// <summary>Welt 4 „Aussenhuelle“ spielt draussen: dort traegt die Figur den Raumanzug (Nico, ARK-89).</summary>
    private bool Draussen => _kennung.StartsWith('4');

    private string Musikwelt => _level.Stimmung == "erinnerung" ? "4" : _kennung[0] switch { >= '1' and <= '3' and var welt => welt.ToString(), '4' => "6", '5' => "7", _ => "3" };

    /// <summary>Anfang: das naechste Level steht schon da, darueber der Titel.</summary>
    private void Titelbild() => _anzeige.Titelbild(_level.Name, _reihe.Alle.Any(k => _fortschritt.Von(k).Geschafft), _woerter.Titel);

    private void Wechseln(string kennung)
    {
        if (kennung != _kennung)
        {
            _kennung = kennung;
            Aufbauen();
        }
        Neu();
        Anfangen();
    }

    private void Anfangen()
    {
        if (!_begonnen)
        {
            _begonnen = true;
            SanftAnfangen();
        }
    }

    public override void _ExitTree()
    {
        if (Kontext is not null)
        {
            VersuchZaehlen();
            GetViewport().SizeChanged -= Vereinfachen;
            GetViewport().MeshLodThreshold = _lodVorher;
            _anzeige?.AllesLos();
            ArkadeEingabe.Aufraeumen();
        }
    }

    /// <summary>Die Schwelle zaehlt in Bildpunkten: mit der Fensterbreite mitwachsen, sonst zeigt ein grosser Bildschirm mehr Dreiecke, als hier gemessen wurde.</summary>
    private void Vereinfachen() =>
        GetViewport().MeshLodThreshold = Kontext.Grafik switch { ArkadeGrafik.Niedrig => 4, ArkadeGrafik.Mittel => 2, _ => 1.8f } * Math.Max(1, GetViewport().GetVisibleRect().Size.X / 1280);

    private string Text(string datei) => FileAccess.GetFileAsString($"{_ordner}/{datei}") is { Length: > 0 } t ? t : throw new InvalidOperationException("Datei fehlt im Paket: " + datei);

    private bool Halten => _einstellung.Halten ?? Geraet.Jetzt != ArkadeGeraet.Art.Finger;

    private string Gespeichert(string datei) => FileAccess.FileExists(Kontext.Speicherort + datei) ? FileAccess.GetFileAsString(Kontext.Speicherort + datei) : "{}";

    private void Speichern(string datei, string inhalt)
    {
        DirAccess.MakeDirRecursiveAbsolute(Kontext.Speicherort);
        // erst daneben schreiben, dann tauschen: bricht es ab, bleibt der alte Stand heil
        using (var f = FileAccess.Open(Kontext.Speicherort + datei + ".neu", FileAccess.ModeFlags.Write))
        {
            if (f is null || !f.StoreString(inhalt))
            {
                Kontext.Protokoll?.Invoke("Speichern ging nicht: " + datei);
                return;
            }
        }
        DirAccess.RenameAbsolute(Kontext.Speicherort + datei + ".neu", Kontext.Speicherort + datei);
    }

    private Einstellung Laden()
    {
        try
        {
            return JsonSerializer.Deserialize<Einstellung>(Gespeichert("einstellung.json")) ?? new();
        }
        catch (JsonException)
        {
            return new();
        }
    }

    private void Merken(Einstellung e)
    {
        _einstellung = e;
        Speichern("einstellung.json", JsonSerializer.Serialize(e));
    }

    // ---------- Aufbau ----------

    private void Aufbauen()
    {
        _level = _alle[_kennung];
        (_knopf, _klappe, _kanzel, _auge) = (null, null, null, null);
        _klang.Musik(Musikwelt);
        _welt?.QueueFree();
        _gegner.Clear();
        _schilder.Clear();
        _kegel.Clear();
        _kuppel.Clear();
        _schritt.Clear();
        _welt = new Node3D();
        AddChild(_welt);
        var (reaktor, warm, notlicht) = (_level.Stimmung == "reaktor", _level.Stimmung == "erinnerung", _level.Stimmung == "dunkel");
        var himmel = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new("9db4e0"), SkyHorizonColor = new("6d7fa8"), GroundHorizonColor = new("3a4358"), GroundBottomColor = new("20283c"), SunAngleMax = 0 }, RadianceSize = Sky.RadianceSizeEnum.Size64 };
        _welt.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new(reaktor ? "0a0305" : _level.Orte.Any(o => Station.Gedanken(o.Art)) ? "060a1e" : "02040c"),
                Sky = himmel,
                AmbientLightSource = Godot.Environment.AmbientSource.Sky,
                AmbientLightSkyContribution = 1,
                // Leitwarte (ARK-40): Notbetrieb, dunkel, aber als Raum lesbar; hell sind nur Bildschirme und der Kegel der Suchdrohne
                AmbientLightEnergy = notlicht ? 0.3f : reaktor ? 0.6f : 0.75f,
                ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
                TonemapMode = Godot.Environment.ToneMapper.Aces,
                TonemapExposure = 1.15f,
            },
        });
        _welt.AddChild(new DirectionalLight3D { Position = new(-5, 10, 14), LightColor = new(warm ? "ffdca0" : "fff0d8"), LightEnergy = warm ? 1.9f : notlicht ? 0.55f : reaktor ? 1.3f : 1.5f, ShadowEnabled = false }.Blickend());
        _kamera = new Camera3D { KeepAspect = Camera3D.KeepAspectEnum.Width, Fov = 42, Far = 120 };
        _welt.AddChild(_kamera);
        var grafik = _ordner + "/grafik";
        var waffen = _werte.Waffen.Select(w => w.Modell).ToArray();
        _station = new Station(_level, waffen, grafik);
        _welt.AddChild(_station);
        foreach (var s in _level.Schilder)
        {
            var schild = new ArkadeSchild(Geraet, [.. s.Zeilen.Select(z => new ArkadeSchild.Zeile(z.Text, z.Tasten ?? [], z.Klein))], s.Breite) { Position = new(s.X, s.Y, -1.55f) };
            _welt.AddChild(schild);
            if (s.Nach.Length > 0)
            {
                // bis dahin steht dieselbe Tafel mit dunklem Bildschirm da
                var bild = schild.GetNode<MeshInstance3D>("Bild");
                var dunkel = (MeshInstance3D)bild.Duplicate();
                dunkel.MaterialOverride = ArkadeFesthalten.Halten(new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new("08101f") });
                schild.AddChild(dunkel);
                _schilder.Add((s, bild, dunkel));
            }
        }
        foreach (var g in _level.Gegner)
        {
            if (g.Art is "koloss" or "null")
            {
                _gegner.Add((GrosserBauen(g), null, ""));
                continue;
            }
            if (g.Art == "greifer")
            {
                _gegner.Add((GreiferBauen(g), null, ""));
                continue;
            }
            if (g.Art == "sicherung")
            {
                var s = new MeshInstance3D { Mesh = SicherungNetz(g, true), MaterialOverride = _station.Shader("form"), Position = new(g.Von, g.Y, 0) };
                _welt.AddChild(s);
                _gegner.Add((s, null, ""));
                continue;
            }
            if (g.Art is "laeufer" or "schilddrohne" or "spaeher")
            {
                _gegner.Add((NeuerGegner(g), null, ""));
                continue;
            }
            if (g.Art == "mine")
            {
                _gegner.Add((_station.Einzeln("roboter/Prop_Mine", g.Von, g.Y, 0, 20, 1.5f), null, ""));
                continue;
            }
            var n = _station.Einzeln("roboter/" + (g.Art is "auge" or "riesenauge" ? "Enemy_EyeDrone" : "Enemy_QuadShell"), g.Von, g.Y, 0, 0, g.Art switch { "auge" => 0.95f, "riese" => 1.85f, "riesenauge" => 2.5f, "haftlaeufer" => HaftGross, _ => 0.9f });
            // Gruppen von Robotern: vereinfachte Fassung etwas frueher, sonst reisst der Kampf die Grenze von 80 000 Dreiecken
            foreach (var m in n.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            {
                m.LodBias = g.Art is "riese" or "riesenauge" ? 1 : 0.4f;
            }
            // Nico 27.12. (Testprogramm 14): beim Riesenauge in 2-7 sah man den Schalter nicht, er steckte in der Kugel (Mitte im Ursprung, Halbmesser
            // Gegner.Halb = 1,25 m). Jetzt sitzt der Fuss des Schalters auf der Kugel: dort, wo sein Rand (0,5 m von der Mitte) die Kugel trifft; der
            // leuchtende Teil steht ueber der Kugel. Die Klappe liegt ebenso darauf. Die Regeln (Treffer ab Gegner.Oben) bleiben gleich.
            if (g.Art is "riese" or "riesenauge")
            {
                var halb = new Gegner(g).Halb;
                _knopf = Anheften(new MeshInstance3D { Name = "Knopf", Mesh = Formen.Knopf(), MaterialOverride = _station.Shader("form"), Visible = false }, n,
                    new(0, g.Art == "riese" ? RieseSchalterHoch : AufKugel(halb, 0.5f), 0));
            }
            if (g.Art == "riesenauge")
            {
                _klappe = Anheften(new MeshInstance3D { Name = "Klappe", Mesh = Formen.Klappe(), MaterialOverride = _station.Shader("form"), Visible = false }, n,
                    new(0, AufKugel(new Gegner(g).Halb, 0.78f) + 0.08f, 0));
            }
            _gegner.Add((n, null, ""));
        }
        _figur = new Figur(Koerper(), _werte.Waffen, grafik, anzug: Draussen);
        _figur.AlteTiefe = _tiefeAlt;
        _figur.SeiteAlt = _seiteAlt;
        _welt.AddChild(_figur);

        // Nachtweih ist ein festes Netz (werkzeuge/arkade/nachtweih.py), ein Zeichenaufruf
        var nachtweih = Vorrat.Laden<PackedScene>($"{grafik}/nachtweih.glb").Instantiate();
        _holoFarbe = _station.Shader("hologramm");
        _holoFarbe.SetShaderParameter("bild", Vorrat.Laden<Texture2D>($"{grafik}/nachtweih.png"));
        _holo = new MeshInstance3D { Mesh = nachtweih.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().First().Mesh, MaterialOverride = _holoFarbe, Rotation = new(0, Umriss.HoloDrehung, 0), Scale = Vector3.One * Umriss.HoloGroesse, Visible = false };
        nachtweih.Free();
        _welt.AddChild(_holo);

        _pingFarbe = _station.Shader("form");
        _ping = new MeshInstance3D { Mesh = Formen.Ping(), MaterialOverride = _pingFarbe, Scale = Vector3.One * 1.15f };
        _welt.AddChild(_ping);
        _schild = _station.Shader("schild");
        _ping.AddChild(new MeshInstance3D { Name = "Schild", Mesh = Formen.Schild(), MaterialOverride = _schild, Position = new(0, 0, -0.12f) });

        Welt4Bauen(grafik);
        _schein = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = ArkadeFesthalten.Halten(new QuadMesh { Size = new(2, 2) }), InstanceCount = 256 };
        _welt.AddChild(new Stapelbild { Multimesh = _schein, MaterialOverride = _station.Shader("schein"), CustomAabb = Ueberall });
        _brocken = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = Formen.Brocken(), InstanceCount = 48, VisibleInstanceCount = 0 };
        _welt.AddChild(new Stapelbild { Multimesh = _brocken, MaterialOverride = _station.Shader("form"), CustomAabb = Ueberall });
        _zellen = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Formen.Zelle(), InstanceCount = _level.Zellen.Sum(z => z.Anzahl) };
        _welt.AddChild(new Stapelbild { Multimesh = _zellen, MaterialOverride = _station.Shader("form"), CustomAabb = Ueberall });
        // je Art eine Gruppe: hoechstens zwei Zeichenaufrufe, wie viele Tablets auch im Bild sind
        foreach (var wissen in new[] { false, true })
        {
            var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Formen.Tablet(wissen), InstanceCount = Math.Max(1, _level.Dinge.Count(d => d.Art == (wissen ? "wissen" : "karte"))), VisibleInstanceCount = 0 };
            _welt.AddChild(new Stapelbild { Multimesh = m, MaterialOverride = _station.Shader("form"), CustomAabb = Ueberall });
            (wissen ? ref _wissen : ref _tablets) = m;
        }
    }

    private readonly List<(Schild Angabe, Node3D Bild, Node3D Dunkel)> _schilder = [];
    private readonly List<(Vector3 Ort, Vector3 Tempo, Color Farbe, float Alter)> _stuecke = [];
    private const float StueckDauer = 0.9f;

    /// <summary>Weiter weg von der Figur (in x) ist in der Spielebene nichts im Bild: die Kamera zeigt dort bei jedem Seitenverhaeltnis hoechstens 12 Meter je Seite, dazu der Blick voraus.</summary>
    private const float Sichtweite = 15;

    private static readonly Aabb Ueberall = new(new(-1000, -1000, -50), new(3000, 3000, 100));

    private void Neu()
    {
        VersuchZaehlen();
        if (_laufKennung != _kennung)
        {
            _besten = _besten with { Uhr = _besten.Uhr.Anfangen(_kennung, _reihe.Alle) };
            _laufKennung = _kennung;
        }
        (_gezaehlt, _ergebnis, _durchErgebnis) = (false, null, null);
        _lauf = new Lauf(_level, _werte, _einstellung.Ruhig, _alleWaffen, Probe ? [] : _fortschritt.Waffen) { Senkung = _senkenAlt ? 0 : _figur.Senkung };
        (_dauerfeuer, _angetippt) = (false, false);
        (_rest, _strom, _stromZiel) = (0, -30, -30);
        if (_level.Stimmung == "erinnerung")
        {
            _strom = _stromZiel = 9999;
        }
        _station.Strom = _strom;
        (_kolossOben, _nullGut, _haende[0], _haende[1], _katze) = (0, false, default, default, 0);
        _haftBlick.Clear();

        _anzeige.Dunkel(0);
        _klang.Musik(Musikwelt);
        _kameraY = _lauf.Y;
        (_pingOrt, _pingBei, _pingSeite) = (Ort(-0.75f, 2.15f), Ort(0, 0), -1);
        _blitze.Clear();
        _stuecke.Clear();
        (_holoDa, _stockt, _ende, _ruheSeit) = (0, 0, -1, 0);
        _lesen.Clear();
        _zuckt = new float[_level.Gegner.Count];
        _abstand = _station.Abstand(_lauf.X);
        _station.Welle = -9999;
        for (var i = 0; i < _level.Dinge.Count; i++)
        {
            if (_station.Dinge[i] is { } n)
            {
                n.Visible = true;
                Station.Spielen(n, "Close", false);
            }
        }
        _anzeige.Titel(_level.Name);
        SperrenZeigen(0);
        _anzeige.Tafel(Anzeige.Welche.Keine);
        GetTree().Paused = false;
        ProbeNeu();
    }

    /// <summary>Etwas groesser als die Figur, damit man das Gesicht erkennt.</summary>
    private const float HoloTiefe = -1.1f;

    private Vector3 Ort(float dx, float dy) => new(_lauf.X + dx, _lauf.Y + dy, 0);

    // ---------- Eingabe und Takt ----------

    public override void _UnhandledInput(InputEvent e)
    {
        if (Kontext is null || _lauf.Geschafft || _anzeige.InTafel)
        {
            return;
        }
        // das Mausrad ist im selben Augenblick wieder los: merken, bis der naechste Rechenschritt es nimmt
        _rad |= e is InputEventMouseButton && e.IsActionPressed(ArkadeBelegung.Waffe);
        if (e is InputEventKey && (e.IsActionPressed(ArkadeBelegung.Schiessen) || e.IsActionPressed(ArkadeBelegung.Hoch)))
        {
            Geraet.MausAus();
        }
        if (e.IsActionPressed(ArkadeBelegung.Pause) || (_anzeige.InPause && e.IsActionPressed(ArkadeBelegung.Zurueck)))
        {
            Pause(!_anzeige.InPause);
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Notification(int was)
    {
        // Fenster verloren oder App im Hintergrund: von selbst anhalten
        if (was is (int)NotificationApplicationFocusOut or (int)NotificationApplicationPaused && Kontext is not null && _lauf is { Geschafft: false } && _anzeige is { InTafel: false, InPause: false } && !Probe)
        {
            Pause(true);
        }
    }

    private void Pause(bool an)
    {
        _anzeige.Tafel(an ? Anzeige.Welche.Pause : Anzeige.Welche.Keine);
        _springen = _aktion = false;
        // der Knopf, der die Tafel schliesst, soll nicht gleich springen
        _sperre = 0.15f;
    }

    private float _sperre, _schub, _lodVorher = 1;

    public override void _Process(double delta)
    {
        if (Kontext is null)
        {
            return;
        }
        var dt = (float)Math.Min(delta, 0.1);
        var (vergangen, steht) = (dt, false);
        _zeit += dt;
        if (_abfahrt)
        {
            Abfahren();
        }
        else if (_anzeige.Steht)
        {
            dt = 0;
        }
        else if (_lauf.Geschafft)
        {
            Abgehen(dt);
        }
        else if (_stockt > 0)
        {
            // ein Treffer haelt das Bild einen Wimpernschlag an, die Regeln merken davon nichts
            _stockt -= dt;
            (dt, steht) = (0, true);
        }
        else
        {
            Takten(dt);
        }
        _kreuz.An = Geraet.Maus && !Kontext.Touch && _lauf.WaffeNr >= 0 && !_anzeige.Steht && !_lauf.Geschafft;
        // beim Rutschen und Stampfen sind die Haende beschaeftigt: das Fadenkreuz wird grau
        _kreuz.Farbe = _dauerfeuer && _lauf.HaendeVoll ? new("9aa3b5") : new("2fe6d6");
        Zeichnen(dt);
        // nach der Kamera, sonst haengt das Fadenkreuz beim Laufen ein Bild hinterher
        _kreuz.Stick = Stickziel() is { } z && _lauf.WaffeNr >= 0 && !_anzeige.Steht && !_lauf.Geschafft ? Zielpunkt(z) : null;
        KlangDauern(vergangen);
        TrefferMessen(vergangen, steht, _schub);
        ProbeBild();
    }

    private const float EndeWarten = 1.6f, EndeTafel = 3.4f;

    /// <summary>
    /// Nach dem Hauptschalter gehoert das Bild erst dem Licht: es laeuft durch die Station, dann laeuft die Figur nach rechts weiter, und erst danach kommt die Tafel.
    /// </summary>
    private void Abgehen(float dt)
    {
        var vorher = _ende;
        _ende += dt;
        if (IstFinale)
        {
            Neustarten(vorher);
            return;
        }
        _station.Welle = _lauf.X - (_ende * 26);
        if (_ende > EndeWarten)
        {
            (_lauf.Blick, _lauf.Vx) = (1, _werte.LaufTempo);
            _lauf.X += _lauf.Vx * dt;
        }
        if (vorher < EndeTafel && _ende >= EndeTafel)
        {
            EndeZeigen();
        }
    }

    private void EndeZeigen()
    {
        var weiter = _reihe.Alle.SkipWhile(k => k != _kennung).Skip(1).FirstOrDefault();
        _anzeige.Geschafft(_lauf, _fortschritt.Von(_kennung), weiter is null ? null : (weiter, _alle[weiter].Name), Nachricht(), _woerter.Von(_kennung).Einsatzbuch, _ergebnis, _durchErgebnis,
            EndeVorrat());
    }

    /// <summary>ARK-59: alle Titel und Texte, die ein Tablet zeigen kann (jedes Tablet-Fenster ist so gross wie das laengste).</summary>
    private (IEnumerable<string>, IEnumerable<string>) LesenVorrat()
    {
        var dinge = _alle.Values.SelectMany(l => l.Dinge).Where(d => d.Art is "karte" or "wissen").ToList();
        return (dinge.Select(d => d.Art == "wissen" ? "Hast du schon gewusst?  " + d.Titel : "Tablet"), dinge.Select(d => d.Art == "wissen" ? d.Text : "„" + d.Text + "“"));
    }

    /// <summary>
    /// ARK-59: die laengste Tafel im Ziel je Level (alle Tablets gefunden, Wissen noch versteckt, jede Zahl mit den meisten Stellen, Platz ausserhalb der Liste,
    /// die laengere Zeile der Nachricht, dazu die Summe der Bestzeiten); das Fenster ist in jedem Level so gross wie die laengste von allen.
    /// </summary>
    private (IEnumerable<string>, IEnumerable<string>) EndeVorrat()
    {
        if (_endeVorrat is { } fertig)
        {
            return fertig;
        }
        var lang = Anzeige.Ergebnis("Zeit", new(35999, 35999, 0, false)) + "\n";
        var (titel, texte) = (new List<string> { "Zielzeit geschlagen!", "Angekommen!", "Der Strom ist wieder da!" }, new List<string>());
        foreach (var k in _reihe.MitBonus)
        {
            var (l, w) = (_alle[k], _reihe.WeltVon(k));
            titel.Add(w.Licht + " leuchtet wieder!");
            var zellen = l.Zellen.Sum(z => z.Anzahl);
            var zellenZeile = $"Stromzellen {zellen} von {zellen}" + (l.Dinge.Any(d => d.Art == "truhe") ? $", dazu {Lauf.TruheZellen} aus der Truhe" : "");
            var karten = l.Dinge.Where(d => d.Art == "karte").Select(d => "„" + d.Text + "“").ToList();
            var roboter = l.Gegner.Count(g => new Gegner(g).IstRoboter);
            var zeilen = k == w.Bonus ? new[] { "9:59 schneller als die Besatzung von damals", "Die Besatzung von damals brauchte 9:59" }
                : [w.Bonus.Length > 0 ? $"Das Bonuslevel {_alle[w.Bonus].Name} ist offen" : ""];
            foreach (var zeile in zeilen)
            {
                texte.Add(Anzeige.EndeText(lang, Anzeige.Ergebnis(Anzeige.GesamtName, new(35999, 35999, 0, false)) + "\n", zellenZeile,
                    (karten.Count, karten.Count), l.Dinge.Any(d => d.Art == "wissen") ? false : null, (roboter, roboter, 999, 999), zeile, _woerter.Von(k).Einsatzbuch, string.Join("\n", karten)));
            }
        }
        return (_endeVorrat = (titel, texte)).Value;
    }

    private (IEnumerable<string>, IEnumerable<string>)? _endeVorrat;

    // ---------- Bestzeiten (Weisung ARK-39) ----------

    /// <summary>
    /// Ein Versuch, der nicht im Ziel endet (noch einmal, anderes Level, Spiel verlassen), zaehlt zur Zeit des Levels und des Durchlaufs: Fehlversuche
    /// zaehlen mit. Ein gescheiterter Versuch am Pult laeuft im selben Lauf weiter und steckt schon in seiner Zeit.
    /// </summary>
    private void VersuchZaehlen()
    {
        if (_lauf is null || _gezaehlt || _lauf.Geschafft || _laufKennung.Length == 0 || (Probe && !_gespeichert))
        {
            return;
        }
        _gezaehlt = true;
        _besten = _besten.Gespielt(_lauf.Zeit) with { Uhr = _besten.Uhr.Zaehlen(_laufKennung, _lauf.Zeit, _reihe.Alle) };
        ArkadeBestenTafel.Speichern(Kontext, _besten);
    }

    /// <summary>Im Ziel: Zeit des Levels mit allen Fehlversuchen in seine Liste, danach die Summe der Bestzeiten neu gerechnet.</summary>
    private void Eintragen()
    {
        _gezaehlt = true;
        var gesamtVorher = Gesamt().Ergebnis;
        var (uhr, zeit, durch) = _besten.Uhr.Geschafft(_kennung, _lauf.Zeit, _reihe.Alle);
        var heute = ArkadeBestenTafel.Heute();
        var (liste, ergebnis) = Liste(_kennung).Eintragen(zeit, heute);
        _besten = _besten.Mit(_kennung, liste).Gespielt(_lauf.Zeit) with { Uhr = uhr };
        _ergebnis = ergebnis;
        // Nico 27.12.2026: die Gesamtliste ist die Summe der Bestzeiten (ein fester Wert, mit dem man sich messen kann), nicht die Zeit eines Durchlaufs,
        // die mit jedem weiteren Spielen nur waechst. Sie steht nach jedem Level, sobald jedes Level eine Bestzeit hat.
        _ = durch;
        _durchErgebnis = Gesamt().Ergebnis is { } g ? g with { NeueBestzeit = gesamtVorher is null || g.Wert < gesamtVorher.Wert - 0.0005 } : null;
        Kontext.Protokoll?.Invoke(FormattableString.Invariant($"BESTENLISTE {_kennung} Zeit {zeit:0.00} Bestzeit {ergebnis.Bestwert:0.00} Platz {ergebnis.Platz}")
            + (_durchErgebnis is { } e ? FormattableString.Invariant($" Summe der Bestzeiten {e.Wert:0.00} Platz {e.Platz}") : ""));
        ArkadeBestenTafel.Speichern(Kontext, _besten);
    }

    /// <summary>Eigene Bestzeit eines Levels aus seiner Liste; 0 = noch keine (aeltere Spielstaende zeigen dann ihre Zeit aus dem Fortschritt).</summary>
    private double Bestzeit(string kennung) => _besten.Listen.TryGetValue(kennung, out var l) ? l.EigenerBestwert : 0;

    /// <summary>
    /// Gesamtliste (Nico 27.12.2026): die zehn ausgedachten Plaetze dazu, aus der Summe der Zeiten fuer Platz 1 aller Level mit den Bonusleveln, und „Du“ genau
    /// einmal mit der Summe deiner Bestzeiten, sobald jedes Level (auch jedes Bonuslevel) eine hat; Tag = der Tag der juengsten dieser Bestzeiten. Sie wird jedes Mal
    /// frisch gerechnet und waechst darum nie durch weiteres Spielen, nur eine neue Bestzeit macht sie kleiner.
    /// </summary>
    private (ArkadeBestenliste Liste, ArkadeErgebnis? Ergebnis) Gesamt()
    {
        var basis = ArkadeBestenliste.Neu(_platz1.Gesamt(_reihe), ArkadeWertung.Zeit, Bestwerte.Platzfaktoren);
        var eigene = _reihe.MitBonus.Select(k => _besten.Listen.TryGetValue(k, out var l) && l.EigenerBestwert > 0
            ? l.Eintraege.FirstOrDefault(e => e.Eigen && e.Wert == l.EigenerBestwert) ?? new ArkadeEintrag(ArkadeBestenliste.EigenerName, l.EigenerBestwert, "", ArkadeBestenliste.Hier)
            : null).ToList();
        if (eigene.Any(e => e is null))
        {
            return (basis, null);
        }
        var (liste, ergebnis) = basis.Eintragen(eigene.Sum(e => e!.Wert), eigene.Max(e => e!.Datum) ?? "");
        return (liste, ergebnis);
    }

    /// <summary>Liste eines Levels mit den heutigen ausgedachten Plaetzen; die eigenen Zeiten aelterer Fassungen bleiben.</summary>
    private ArkadeBestenliste Liste(string kennung) => _besten.Liste(kennung, _platz1.Von(kennung), ArkadeWertung.Zeit, Bestwerte.Platzfaktoren);

    /// <summary>Alle Listen und die gesamte Spielzeit samt dem laufenden Versuch, fuer das Einsatzbuch.</summary>
    private (ArkadeBestenliste Durchlauf, IReadOnlyDictionary<string, ArkadeBestenliste> Level, double Spielzeit) Listen() =>
        (Gesamt().Liste, _reihe.MitBonus.ToDictionary(k => k, Liste),
            _besten.Spielzeit + (_lauf is null || _gezaehlt || _lauf.Geschafft || (Probe && !_gespeichert) ? 0 : _lauf.Zeit));

    /// <summary>Was nach einem Level außer Zeit und Karten zu sagen ist: Titel und eine Zeile.</summary>
    private (string Titel, string Zeile) Nachricht()
    {
        var w = _reihe.WeltVon(_kennung);
        if (_kennung == w.Bonus)
        {
            var knapp = _lauf.Zeit - _level.Zielzeit;
            return knapp <= 0 ? ("Zielzeit geschlagen!", $"{Anzeige.Uhr(-knapp)} schneller als die Besatzung von damals")
                : ("Angekommen!", $"Die Besatzung von damals brauchte {Anzeige.Uhr(_level.Zielzeit)}");
        }
        var offen = w.Bonus.Length > 0 && _fortschritt.Frei(_reihe, w.Bonus) && !_fortschritt.Von(w.Bonus).Geschafft;
        return (_kennung == w.Level[^1] ? w.Licht + " leuchtet wieder!" : "Der Strom ist wieder da!", offen ? $"Das Bonuslevel {_alle[w.Bonus].Name} ist offen" : "");
    }

    private Mesh SicherungNetz(GegnerAngabe g, bool an) => g.Gruppe == "null" ? Formen.NullSicherung(an, g.Weg) : Formen.Sicherung(an);

    /// <summary>Gegenprobe der Zielprobe: die alte Fassung, der linke Stick zielt nach oben immer schraeg, der rechte tut nichts.</summary>
    private bool _altesZielen;

    /// <summary>So weit vor der Figur (Meter) steht das Fadenkreuz, wenn ein Stick zielt.</summary>
    private const float KreuzWeit = 4;

    /// <summary>ARK-86: der rechte Stick (Controller oder Bildschirm) zielt rundum wie die Maus.</summary>
    private Vector2? Stickziel() => _altesZielen ? null : ArkadeEingabe.ZielRichtung();

    private Vector2 Zielpunkt(Vector2 richtung)
    {
        var g = GetViewport().GetVisibleRect().Size;
        var rand = g.Y * 0.05f;
        // vom Drehpunkt der Waffe aus, der zu genau dieser Richtung gehoert (die Frau senkt die Waffe beim steilen Zielen)
        var (x, y) = _lauf.Drehpunkt(MathF.Atan2(richtung.Y, richtung.X));
        return _kamera.UnprojectPosition(new(x + (richtung.X * KreuzWeit), y + (richtung.Y * KreuzWeit), 0)).Clamp(new(rand, rand), g - new Vector2(rand, rand));
    }

    /// <summary>
    /// Zielrichtung der Maus (Bogenmaß): vom Drehpunkt der Waffe zum Mauspunkt in der Spielebene, so trifft der Schuss genau den Mauspunkt, auch
    /// wenn die Frau die Waffe beim steilen Zielen senkt (<see cref="Lauf.RichtungZu"/>). Null, wenn die Maus auf dem Drehpunkt steht.
    /// </summary>
    private float? Mauswinkel()
    {
        var maus = GetViewport().GetMousePosition();
        if (new Plane(Vector3.Back, 0).IntersectsRay(_kamera.ProjectRayOrigin(maus), _kamera.ProjectRayNormal(maus)) is not { } p)
        {
            return null;
        }
        var winkel = _lauf.RichtungZu(p.X, p.Y);
        var (x, y) = _lauf.Drehpunkt(winkel);
        return new Vector2(p.X - x, p.Y - y).Length() > 0.05f ? winkel : null;
    }

    private void Takten(float dt)
    {
        if (_mitMaus)
        {
            // die ersten Bilder ohne Rechenschritt: Zeiger und Maustaste stehen dann schon
            dt = _zeit < 0.3f ? 0 : dt;
            MitMausSpielen();
        }
        _sperre -= dt;
        var frei = _sperre <= 0;
        var r = ArkadeEingabe.Richtung();
        var finger = Geraet.Jetzt == ArkadeGeraet.Art.Finger;
        var stick = Stickziel();
        _angetippt ^= !Halten && frei && Input.IsActionJustPressed(ArkadeBelegung.Schiessen) && _lauf.WaffeNr >= 0;
        // auf dem Bildschirm schießt der rechte Stick, solange er deutlich gezogen ist: ein zweiter rechter Daumen fehlt
        _dauerfeuer = _lauf.WaffeNr >= 0 && ((Halten ? Input.IsActionPressed(ArkadeBelegung.Schiessen) : _angetippt) || (finger && stick is not null && ArkadeEingabe.Ziel().Length() > ArkadeBelegung.GezogenAb));
        // ebenso springt und handelt dort auch der linke Stick (steil nach oben oder unten), damit man dabei zielen kann
        var steil = finger && Math.Abs(r.Y) > 0.6f && Math.Abs(r.Y) > 0.8f * Math.Abs(r.X) ? Math.Sign(r.Y) : 0;
        r.X = finger ? Math.Clamp(r.X * 1.5f, -1, 1) : r.X;
        _lauf.Zielhilfe = finger;
        (_springen, _aktion, _waffe) = (frei && (steil > 0 || Input.IsActionPressed(ArkadeBelegung.Springen)), frei && (steil < 0 || Input.IsActionPressed(ArkadeBelegung.Handeln)), Input.IsActionPressed(ArkadeBelegung.Waffe) || _rad);
        var e = new Eingabe(Math.Abs(r.X) < 0.2f ? 0 : r.X, _altesZielen ? r.Y > 0.6f : stick is null && Input.IsActionPressed(ArkadeBelegung.Hoch), _springen, _dauerfeuer, _aktion, _waffe,
            stick is { } ziel ? MathF.Atan2(ziel.Y, ziel.X) : _kreuz.An ? Mauswinkel() : null);
        _rest += dt;
        while (_rest >= Lauf.Dt)
        {
            _rest -= Lauf.Dt;
            _rad = false;
            _lauf.Schritt(ProbeEingabe(e));
            foreach (var was in _lauf.Ereignisse)
            {
                Geschehen(was);
            }
            if (_lauf.Geschafft)
            {
                break;
            }
        }
        TabletOeffnen(dt);
    }

    /// <summary>
    /// Ein aufgehobenes Tablet geht sofort auf und haelt das Spiel an, aber nie mitten im Kampf: erst nach einer Sekunde Ruhe (Plan JR-16).
    /// Die automatischen Proben lesen nicht. Ist das Level vorher geschafft, steht der Text ohnehin auf der Tafel danach.
    /// </summary>
    private void TabletOeffnen(float dt)
    {
        if (_lesen.Count == 0 || _anzeige.Steht || _lauf.Geschafft || Probe)
        {
            _ruheSeit = 0;
            if (_lauf.Geschafft || Probe)
            {
                _lesen.Clear();
            }
            return;
        }
        _ruheSeit = _lauf.Ruhe ? _ruheSeit + dt : 0;
        if (_ruheSeit < 1)
        {
            return;
        }
        var d = _level.Dinge[_lesen.Dequeue()];
        _anzeige.Lesen(d.Art == "wissen" ? "Hast du schon gewusst?  " + d.Titel : "Tablet", d.Art == "wissen" ? d.Text : "„" + d.Text + "“", LesenVorrat());
        (_springen, _aktion, _dauerfeuer, _angetippt, _ruheSeit) = (false, false, false, false, 0);
    }

    private void Geschehen(Ereignis e)
    {
        var ort = new Vector3(e.X, e.Y, 0.3f);
        var (tuerkis, orange) = (new Color("2fe6d6"), new Color("ff8a3a"));
        if (e.Was == Was.Ziel && IstFinale)
        {
            _klang.Musik("");
        }
        else
        {
            _klang.Spielen(e.Was == Was.Wissen ? Was.Karte : e.Was);
        }
        TrefferMerken(e.Was);
        _abgefeuert += e.Was == Was.Schuss ? 1 : 0;
        if (e.Was == Was.Schuss && _zielprobe.Length > 0)
        {
            _schussOrte.Add(new(e.X, e.Y));
        }
        if (e.Was is not (Was.Schuss or Was.Aufprall or Was.Zelle))
        {
            Kontext.Protokoll?.Invoke($"{e.Was} nach {_lauf.Zeit:0.00} s x {_lauf.X:0.0} y {_lauf.Y:0.0}");
        }
        Welt4Geschehen(e, ort);
        switch (e.Was)
        {
            case Was.Doppelsprung:
                _blitze.Add((ort, tuerkis with { A = 0.7f }, 0.6f, 0, 0.18f));
                break;
            case Was.GegnerTreffer:
                _zuckt[e.Nr] = 0.12f;
                _blitze.Add((ort, tuerkis, 0.35f, 0, 0.12f));
                break;
            case Was.Aufprall:
                _blitze.Add((ort, e.Nr == 1 ? tuerkis : orange, 0.25f, 0, 0.12f));
                break;
            case Was.GegnerAus when _lauf.Gegner[e.Nr] is { IstSicherung: true } or { IstNull: true }:
                _blitze.Add((ort + new Vector3(0, 0, 0.4f), tuerkis, 0.9f, 0, 0.3f));
                break;
            case Was.GegnerAus:
                _blitze.Add((ort + new Vector3(0, 0.5f, 0.6f), orange, 1.1f, 0, 0.3f));
                break;
            case Was.Bemerkt:
                _blitze.Add((ort + new Vector3(0, 0.5f, 0.3f), orange, 0.4f, 0, 0.3f));
                break;
            case Was.Abprall:
                _blitze.Add((ort + new Vector3(0, 0, 1), new Color("e8eefc"), 0.35f, 0, 0.12f));
                break;
            case Was.Presse:
                for (var i = -1; i <= 1; i += 2)
                {
                    _blitze.Add((ort + new Vector3(i * 1.3f, 0.2f, 1), new Color("c8c2b0") with { A = 0.6f }, 0.6f, 0, 0.25f));
                }
                _wackeln = Math.Max(_wackeln, 0.08f);
                break;
            case Was.RieseWach when _lauf.Gegner[e.Nr].IstNull:
                _wackeln = 0.5f;
                break;
            case Was.KolossHebt:
                _wackeln = Math.Max(_wackeln, 0.06f);
                break;
            case Was.KolossStampft or Was.ArmSchlaegt:
                _wackeln = 0.45f;
                for (var i = -1; i <= 1; i += 2)
                {
                    _blitze.Add((ort + new Vector3(i * 1.2f, 0.25f, 0.8f), new Color("c8c2b0") with { A = 0.7f }, 0.9f, 0, 0.3f));
                }
                Zerspringen(ort, new(2.2f, 0.2f, 0.8f), new Color("6b6270"), 8);
                break;
            case Was.BeinTreffer:
                _zuckt[e.Nr] = 0.05f;
                _blitze.Add((ort + new Vector3(0, 0, 0.6f), new Color("ffd060"), 0.4f, 0, 0.12f));
                break;
            case Was.KolossKniet:
                (_stockt, _wackeln) = (0.08f, 0.5f);
                Zerspringen(ort + new Vector3(0, 1.4f, 0.4f), new(2.6f, 1.6f, 1), new Color("8f8894"), 16);
                break;
            case Was.SicherungAus:
                // jede Sicherung gibt ein Drittel des Kernraums zurueck
                var kern = _level.Gegner.First(g => g.Art == "null");
                (_stockt, _wackeln) = (0.12f, 0.5f);
                _stromZiel = Math.Max(_stromZiel, kern.Von + ((kern.Bis - kern.Von) * e.Nr / 3f));
                _blitze.Add((ort + new Vector3(0, 0, 0.5f), new Color("ffd060"), 2, 0, 0.4f));
                Zerspringen(ort, new(0.6f, 0.6f, 0.6f), new Color("ffb300"), 12);
                break;
            case Was.NullAus:
                _stromZiel = Math.Max(_stromZiel, _level.Dinge[^1].X - 6);
                _wackeln = 0.8f;
                break;
            case Was.RieseWach or Was.RieseScharrt:
                // mit ihm geht das Licht in seiner Halle an: den Kampf soll man sehen
                _stromZiel = Math.Max(_stromZiel, _level.Gegner[e.Nr].Bis);
                _wackeln = 0.2f;
                break;
            case Was.StrahlLaedt:
                _wackeln = Math.Max(_wackeln, 0.12f);
                break;
            case Was.Strahl:
                _wackeln = 0.3f;
                break;
            case Was.KlappeTreffer:
                _zuckt[e.Nr] = 0.12f;
                _blitze.Add((ort + new Vector3(0, 0, 0.6f), new Color("ffd060"), 0.6f, 0, 0.15f));
                break;
            case Was.KlappeAuf:
                (_stockt, _wackeln) = (0.08f, 0.35f);
                _blitze.Add((ort + new Vector3(0, 0, 0.6f), new Color("ffd060"), 1.6f, 0, 0.3f));
                Zerspringen(ort, new(1.2f, 0.4f, 1), new Color("8a93a8"), 14);
                break;
            case Was.PingGetroffen:
                // Ping geht aus und taumelt zurueck
                _blitze.Add((ort + new Vector3(0, 0, 0.4f), orange, 0.8f, 0, 0.3f));
                Zerspringen(ort + new Vector3(0, 0, 0.3f), new(0.3f, 0.3f, 0.2f), tuerkis, 5);
                _pingOrt.X -= _lauf.Blick * 0.9f;
                break;
            case Was.RiesePrallt when _lauf.Gegner[e.Nr].IstRiesenauge:
                _wackeln = 0.5f;
                for (var i = -1; i <= 1; i += 2)
                {
                    _blitze.Add((ort + new Vector3(i * 1.5f, 0.2f, 1), new Color("c8c2b0") with { A = 0.6f }, 0.8f, 0, 0.3f));
                }
                break;
            case Was.RiesePrallt:
                _wackeln = 0.6f;
                Zerspringen(ort + new Vector3(_lauf.Gegner[e.Nr].Richtung * 1.6f, 1.2f, 0), new(0.4f, 2.2f, 1.6f), new Color("6b7386"), 16);
                break;
            case Was.RieseTreffer:
                (_stockt, _wackeln, _zuckt[e.Nr]) = (0.12f, 0.35f, 0.3f);
                _blitze.Add((ort, tuerkis, 1.8f, 0, 0.35f));
                break;
            case Was.RieseAus:
                _blitze.Add((ort + new Vector3(0, 1.2f, 1.6f), orange, 3, 0, 0.5f));
                Zerspringen(ort + new Vector3(0, 1.5f, 0.5f), new(2.4f, 1.2f, 1.6f), new Color("4a5672"), 24);
                _stromZiel = Math.Max(_stromZiel, _level.Dinge[^1].X - 6);
                _wackeln = 0.7f;
                break;
            case Was.Kopfsprung:
                _stockt = 0.05f;
                _blitze.Add((ort, tuerkis, 0.9f, 0, 0.2f));
                break;
            case Was.PingFaengt:
                _blitze.Add((ort, orange, 0.6f, 0, 0.25f));
                _schildAn = 0.6f;
                // vor den Schuss, aber neben die Figur und vor ihre Waffe, nicht in sie hinein
                _pingOrt = new Vector3(_lauf.X, _lauf.Y + 1, 0.75f) + (new Vector3(e.X - _lauf.X, (e.Y - _lauf.Y - 1) * 1.3f, 0).Normalized() * 0.8f);
                _schildRichtung = ort - _pingOrt;
                break;
            case Was.Explosion:
                _blitze.Add((ort + new Vector3(0, 0, 0.6f), new Color("ffd060"), 1.3f, 0, 0.18f));
                _blitze.Add((ort + new Vector3(0, 0.1f, 0.5f), orange, _werte.MinenRadius, 0, 0.4f));
                Zerspringen(ort, new(0.5f, 0.4f, 0.5f), new Color("4a5672"), 14);
                _wackeln = 0.35f;
                break;
            case Was.Bricht:
                var s = _level.Sperren[e.Nr];
                Zerspringen(new((s.Von + s.Bis) / 2, (s.Unten + s.Oben) / 2, 0.4f), new(s.Bis - s.Von, s.Oben - s.Unten, 1.4f), new Color("8a7f76"), 24);
                _wackeln = 0.25f;
                break;
            case Was.Stampfer:
                _blitze.Add((ort + new Vector3(0, 0.15f, 0.2f), tuerkis with { A = 0.8f }, 0.9f, 0, 0.2f));
                _wackeln = Math.Max(_wackeln, 0.15f);
                break;
            case Was.Getroffen:
                (_wackeln, _stockt) = (0.35f, 0.09f);
                break;
            case Was.Pult:
                _stromZiel = _level.Dinge.Skip(e.Nr + 1).FirstOrDefault(d => d.Art == "pult")?.X - 4 ?? _level.Dinge[^1].X - 6;
                if (IstFinale)
                {
                    // im Kernraum gibt erst jede Sicherung Licht frei
                    _stromZiel = Math.Min(_stromZiel, _level.Gegner.First(g => g.Art == "null").Von);
                }
                _strom = Math.Max(_strom, e.X - 10);
                break;
            case Was.Ziel:
                _stromZiel = _level.Boeden.Max(b => b.Bis) + 40;
                _ende = 0;
                _wackeln = 0.4f;
                if (!Probe || _gespeichert)
                {
                    _fortschritt = _fortschritt.Mit(_kennung, _lauf);
                    Speichern("fortschritt.json", _fortschritt.Schreiben());
                    Eintragen();
                }
                if (_kennung == _reihe.Alle[^1])
                {
                    Erfolg(ErfolgProbe);
                }
                break;
            case Was.Truhe or Was.Ping:
                Station.Spielen(_station.Dinge[e.Nr]!, "Open", false);
                break;
            case Was.Karte or Was.Wissen:
                _lesen.Enqueue(e.Nr);
                break;
        }
    }

    // ---------- Bild ----------

    private void Zeichnen(float dt)
    {
        var l = _lauf;
        var ort = new Vector3(l.X + (l.Vx * _rest), l.Y + (l.AmBoden ? 0 : l.Vy * _rest), 0);
        _figur.Zeigen(l, ort, dt, _dauerfeuer && !l.FeuerRuht);
        if (_armprobe)
        {
            ArmMessen(l);
        }

        // Licht laeuft vom Pult aus durch die Halle
        if (_strom < _stromZiel)
        {
            _strom = Math.Min(_stromZiel, _strom + (dt * 32));
            _station.Strom = _strom;
        }

        _wackeln = Math.Max(0, _wackeln - dt);
        var boden = l.BodenUnter(ort.X, ort.Y);
        var sollY = boden < -50 ? _kameraY : Math.Max(boden, ort.Y - 3.4f);
        _kameraY = Mathf.Lerp(_kameraY, sollY, 1 - MathF.Exp(-dt * 5));
        // zittert um die Achse zurueck in die Ruhe, unabhaengig davon, wie lange das Spiel schon laeuft
        var schub = _schub = MathF.Sin(_wackeln * 90) * _wackeln * 0.35f;
        if (IstFinale && _ende > DunkelAb)
        {
            // im Dunkeln zurueck zum Kern: dort geht das Licht zuerst wieder an
            (_kameraX, _kameraY, _abstand, _voraus) = (_level.Gegner.First(g => g.Art == "null") is var kern ? (kern.Von + kern.Bis) / 2 : 0, 0.4f, 30.5f, 0);
        }
        else if (_ende <= EndeWarten)
        {
            // am Schluss bleibt die Kamera stehen und die Figur laeuft aus dem Bild
            _kameraX = ort.X;
        }
        _voraus = Mathf.Lerp(_voraus, Math.Clamp(l.Vx * 0.22f, -1.4f, 1.4f), 1 - MathF.Exp(-dt * 2));
        _abstand = Mathf.Lerp(_abstand, _station.Abstand(ort.X), 1 - MathF.Exp(-dt * 1.6f));
        // die Laufebene liegt im unteren Fuenftel: darueber sieht man den Raum, darunter nur einen schmalen Streifen Boden
        var blickY = _kameraY + (_abstand * 0.125f);
        _kamera.Position = new(_kameraX + _voraus + schub, blickY + 1.6f, _abstand);
        _kamera.Rotation = new(-MathF.Atan2(1.6f, _abstand), 0, 0);
        if (_nah.Length >= 3)
        {
            // Aufnahme aus der Naehe: um den Punkt herum gedreht und geneigt
            var lage = _nah.Length == 5 ? Basis.FromEuler(new(-Mathf.DegToRad(_nah[4]), Mathf.DegToRad(_nah[3]), 0)) : Basis.Identity;
            // --nah-folgen: der Punkt wandert mit der Figur (x und y gelten dann von der Figur aus)
            var punkt = _nahFolgen ? new Vector3(ort.X + _nah[0], ort.Y + _nah[1], 0) : new Vector3(_nah[0], _nah[1], 0);
            _kamera.Transform = new(lage, punkt + (lage * new Vector3(0, 0, _nah[2])));
        }
        _station.Mitwandern(_kamera.Position);

        GegnerZeigen(dt);
        BewegtesZeigen(dt);
        Welt4Zeigen(dt);
        SperrenZeigen(dt);
        StueckeZeigen(dt);
        PingZeigen(ort, dt);
        HoloZeigen(dt);
        ScheinZeigen(dt, ort, boden);
        var dreh = Basis.FromEuler(new(0, _zeit * 2.5f, 0.25f));
        // nur die Zellen im Bild: ein Stapel zeichnet sonst jedes Mal alle des Levels, auch eingesammelte
        var zellen = 0;
        for (var i = 0; i < l.ZelleWeg.Length; i++)
        {
            var (x, y) = l.ZellenOrte[i];
            if (!l.ZelleWeg[i] && Math.Abs(x - ort.X) < Sichtweite)
            {
                _zellen.SetInstanceTransform(zellen++, new(dreh, new(x, y + (0.06f * MathF.Sin((_zeit * 3) + x)), 0)));
            }
        }
        _zellen.VisibleInstanceCount = zellen;
        var (tablets, wissen) = (0, 0);
        var schwenk = Basis.FromEuler(new(0, Mathf.DegToRad(35 * MathF.Sin(_zeit * 1.6f)), 0));
        for (var i = 0; i < _level.Dinge.Count; i++)
        {
            var d = _level.Dinge[i];
            if (d.Art == "waffe" && _station.Dinge[i] is { } n)
            {
                n.Visible = !l.DingFertig[i];
                n.RotationDegrees = new(0, 180 + (35 * MathF.Sin(_zeit * 1.6f)), 0);
            }
            else if (d.Art is "karte" or "wissen" && !l.DingFertig[i] && Math.Abs(d.X - ort.X) < Sichtweite)
            {
                var lage = new Transform3D(schwenk, new(d.X, d.Y + 0.75f + (0.06f * MathF.Sin((_zeit * 2) + d.X)), 0));
                if (d.Art == "karte")
                {
                    _tablets.SetInstanceTransform(tablets++, lage);
                }
                else
                {
                    _wissen.SetInstanceTransform(wissen++, lage);
                }
            }
        }
        (_tablets.VisibleInstanceCount, _wissen.VisibleInstanceCount) = (tablets, wissen);
        foreach (var (s, bild, dunkel) in _schilder)
        {
            // die Notiz erscheint auf dem Bildschirm, sobald die Karte daneben eingesteckt ist
            var nr = Enumerable.Range(0, _level.Dinge.Count).Where(i => _level.Dinge[i].Art == s.Nach).MinBy(i => Math.Abs(_level.Dinge[i].X - s.X));
            (bild.Visible, dunkel.Visible) = (l.DingFertig[nr], !l.DingFertig[nr]);
        }
        _anzeige.Sprecher = l.BlaseNr < 0 ? null
            : _level.Sprueche[l.BlaseNr].Holo is not null ? _kamera.UnprojectPosition(_holo.Position + new Vector3(0, 2.6f, 0))
            : _level.Sprueche[l.BlaseNr].Wer == "Ping" ? _kamera.UnprojectPosition(_pingOrt + new Vector3(0, 0.55f, 0)) : null;
        // Ping darf keine Blase verdecken, auch nicht, wenn jemand anderes spricht; die eigene steht neben ihm
        _anzeige.Frei = [.. l.PingDa ? [ImBild(_pingOrt, 0.5f, 0.45f, 0.5f)] : Array.Empty<Rect2>(), ImBild(ort, 0.5f, 0, 1.9f)];
        _anzeige.Zeigen(l, _dauerfeuer);
    }

    /// <summary>Rechteck im Bild um eine Stelle in der Welt: so weit nach beiden Seiten, nach unten und nach oben.</summary>
    private Rect2 ImBild(Vector3 ort, float seite, float unten, float oben)
    {
        var (a, b) = (_kamera.UnprojectPosition(ort + new Vector3(-seite, oben, 0)), _kamera.UnprojectPosition(ort + new Vector3(seite, -unten, 0)));
        return new Rect2(a, b - a).Abs();
    }

    /// <summary>Bahnen, Pressen und Foerderbaender stehen genau dort, wo die Regeln sie rechnen.</summary>
    private void BewegtesZeigen(float dt)
    {
        for (var i = 0; i < _level.Bahnen.Count; i++)
        {
            var (x, y) = _lauf.BahnOrt(i);
            _station.Bahnen[i].Position = new(x, y, 0);
            BahnZustand(i, _station.Bahnen[i]);
        }
        for (var i = 0; i < _level.Pressen.Count; i++)
        {
            var p = _level.Pressen[i];
            var ruettelt = p.Warnt(_lauf.Zeit) ? 0.05f * MathF.Sin(_lauf.Zeit * 80) : 0;
            _station.Pressen[i].Position = new(((p.Von + p.Bis) / 2) + ruettelt, p.Unterkante(_lauf.Zeit), 0);
        }
        _station.Zeit = _lauf.Zeit;
        for (var i = 0; i < _level.Baender.Count; i++)
        {
            _station.Laufend[i].SetShaderParameter("weg", _lauf.Zeit * _level.Baender[i].Tempo);
        }
        for (var i = 0; i < _zuckt.Length; i++)
        {
            _zuckt[i] = Math.Max(0, _zuckt[i] - dt);
        }
    }

    /// <summary>Etwas nach hinten, sonst steht ein Bein ueber der Kante des Bodens in der Luft.</summary>
    private const float RieseTiefe = -0.45f;

    /// <summary>Der Riesenkrabbler: Bewegung je nachdem, was er tut; auf dem Ruecken sein Schalter, der nur leuchtet, wenn man ihn treffen kann.</summary>
    private void RieseZeigen(int i, Gegner g, float dt)
    {
        var (n, spieler, jetzt) = _gegner[i];
        var steckt = g is { Aus: false, Tut: Riese.Steckt };
        var zittern = g.Tut is Riese.Scharrt or Riese.Erwacht or Riese.Schuettelt && !g.Aus ? 0.08f * MathF.Sin(_zeit * 60) : 0;
        n.Position = new(g.X + zittern, g.Y, RieseTiefe);
        // festgefahren: vorn unten, hinten hoch, so zeigt er seinen Ruecken
        n.Rotation = new(Mathf.MoveToward(n.Rotation.X, steckt ? 0.16f : g.Tut == Riese.Scharrt ? -0.12f : 0, dt * 2), Mathf.MoveToward(n.Rotation.Y, g.Richtung * ((Mathf.Pi / 2) - 0.3f), dt * 7), 0);
        var will = g.Aus || g.Tut == Riese.Schlaeft ? "TurnOff" : g.Tut switch { Riese.Rennt => "Run", Riese.Geht => g.Feuert ? "Charge" : "Walk", Riese.Schuettelt or Riese.Steckt => "Hit", _ => "Idle" };
        if (will != jetzt)
        {
            spieler = Station.Spielen(n, will, will is "Run" or "Walk" or "Idle") ?? spieler;
            _gegner[i] = (n, spieler, will);
        }
        if (spieler is not null)
        {
            spieler.SpeedScale = dt <= 0 ? 0 : will == "Run" ? 1.6f : 1;
        }
        // mit dem dritten Treffer ist der Schalter zersprungen
        _knopf!.Visible = !g.Aus;
        SchalterZeigen(steckt);
    }

    /// <summary>Der Schalter sitzt so hoch ueber dem Boden des stehenden Riesen wie bisher: 20 cm unter der Hoehe, ab der die Regeln treffen.</summary>
    private const float RieseSchalterHoch = 2.3f;

    /// <summary>Hoehe ueber der Kugelmitte, auf der ein runder Fuss mit diesem Halbmesser mit seinem Rand auf einer Kugel aufliegt.</summary>
    private static float AufKugel(float kugel, float fuss) => MathF.Sqrt((kugel * kugel) - (fuss * fuss));

    private void GegnerZeigen(float dt)
    {
        KuppelnZeigen();
        for (var i = 0; i < _gegner.Count; i++)
        {
            var (n, spieler, jetzt) = _gegner[i];
            var g = _lauf.Gegner[i];
            n.Visible = Math.Abs(g.X - _lauf.X) < Sichtweite + g.UmrissHalb && !((g.Fliegt || g.IstMine) && g.Aus);
            if (g.IstKoloss)
            {
                (_glieder!.VisibleInstanceCount, _gelenke!.VisibleInstanceCount, _enden!.VisibleInstanceCount) = n.Visible ? (-1, -1, -1) : (0, 0, 0);
                if (n.Visible)
                {
                    KolossZeigen(i, g, dt);
                }
                else
                {
                    _knopf!.Visible = false;
                }
                continue;
            }
            if (g.IstNull)
            {
                n.Visible = Math.Abs(g.X - _kameraX) < Sichtweite + 12;
                (_glieder!.VisibleInstanceCount, _gelenke!.VisibleInstanceCount, _enden!.VisibleInstanceCount) = n.Visible ? (-1, -1, -1) : (0, 0, 0);
                if (n.Visible)
                {
                    NullZeigen(g, dt);
                }
                continue;
            }
            if (g.IstGreifer)
            {
                n.Visible = Math.Abs(g.X - _lauf.X) < Sichtweite + 8;
                (_glieder!.VisibleInstanceCount, _gelenke!.VisibleInstanceCount, _enden!.VisibleInstanceCount) = n.Visible ? (-1, -1, -1) : (0, 0, 0);
                if (n.Visible)
                {
                    GreiferZeigen(i, g, dt);
                }
                continue;
            }
            // nur die Sicherungen wechseln ihr Netz (ARK-55: der Laeufer ist auch ein MeshInstance3D und wurde abgeschaltet zur Sicherung)
            if (g.IstSicherung && n is MeshInstance3D sicherung && g.Aus != (jetzt == "aus"))
            {
                sicherung.Mesh = SicherungNetz(g.Angabe, !g.Aus);
                _gegner[i] = (n, null, g.Aus ? "aus" : "");
            }
            if (!n.Visible || !g.IstRoboter)
            {
                continue;
            }
            if (g.IstRiese)
            {
                RieseZeigen(i, g, dt);
                continue;
            }
            if (g.IstRiesenauge)
            {
                RiesenaugeZeigen(i, g, dt);
                continue;
            }
            if (g.IstLaeufer || g.IstSchilddrohne || g.IstSpaeher)
            {
                NeuenZeigen(i, g, n, dt);
                continue;
            }
            if (g.IstHaftlaeufer)
            {
                HaftlaeuferZeigen(i, g, dt);
                continue;
            }
            var schweben = g.IstAuge ? 0.12f * MathF.Sin((_zeit * 2) + i) : 0;
            // getroffen zuckt er zurueck, beim Stutzen macht er einen kleinen Satz
            var zuck = _zuckt[i] / 0.12f * 0.18f * Math.Sign(g.X - _lauf.X);
            var satz = g is { Bemerkt: true, Stutzt: > 0 } ? 0.3f * MathF.Sin(g.Stutzt / _werte.AufmerkZeit * Mathf.Pi) : 0;
            n.Position = new(g.X + zuck, g.Y + schweben + satz, 0);
            var soll = g.Richtung * (Mathf.Pi / 2 - 0.35f);
            var neigung = 0f;
            if (g is { IstAuge: true, Laedt: > 0 })
            {
                neigung = MathF.Atan2(g.Y - g.ZielY, Math.Abs(g.ZielX - g.X) + 0.1f);
            }
            n.Rotation = new(Mathf.MoveToward(n.Rotation.X, neigung, dt * 6), Mathf.MoveToward(n.Rotation.Y, soll, dt * 8), 0);
            var will = g.Aus ? "TurnOff" : g.Feuert ? (g.IstAuge ? "Charging" : "Charge") : g.IstAuge ? "Idle" : "Walk";
            if (will != jetzt)
            {
                spieler = Station.Spielen(n, will, !g.Aus && !g.Feuert) ?? spieler;
                _gegner[i] = (n, spieler, will);
            }
            if (spieler is not null)
            {
                spieler.SpeedScale = dt <= 0 ? 0 : 1;
            }
        }
    }

    /// <summary>Tore fahren in den Balken hinauf, durchbrochene Waende und Boeden sind weg.</summary>
    private void SperrenZeigen(float dt)
    {
        for (var i = 0; i < _level.Sperren.Count; i++)
        {
            if (_station.Sperren[i] is not { } n)
            {
                continue;
            }
            var s = _level.Sperren[i];
            var auf = _lauf.SperreOffen[i];
            if (s.Art == "feuer")
            {
                // mit der richtigen Farbe am Schild bleiben nur blasse Flammen, durch die man geht
                var f = (ShaderMaterial)((MeshInstance3D)n).MaterialOverride;
                f.SetShaderParameter("da", _lauf.SperreZu(i) ? 1f : 0f);
                f.SetShaderParameter("zeit", _lauf.Zeit);
            }
            else if (s.Art is "tor" or "schott" or "schleuse")
            {
                n.Position = n.Position with { Y = auf ? Mathf.MoveToward(n.Position.Y, s.Oben, dt * 6) : s.Unten };
                n.Visible = n.Position.Y < s.Oben - 0.01f;
            }
            else
            {
                n.Visible = !auf;
            }
        }
    }

    private void Zerspringen(Vector3 mitte, Vector3 groesse, Color farbe, int anzahl)
    {
        for (var i = 0; i < anzahl && _stuecke.Count < _brocken.InstanceCount; i++)
        {
            // gleichmaessig verteilt statt gewuerfelt: jede Explosion sieht gleich aus
            var (a, b) = (((i * 0.7549f) % 1) - 0.5f, ((i * 0.5698f) % 1) - 0.5f);
            _stuecke.Add((mitte + (groesse * new Vector3(a, b, ((i * 0.27f) % 1) - 0.3f)), new(a * 11, 3 + (b * 7), 2.5f * ((i * 0.733f) % 1)), farbe.Darkened(0.4f * ((i * 0.45f) % 1)), 0));
        }
    }

    private void StueckeZeigen(float dt)
    {
        for (var i = _stuecke.Count - 1; i >= 0; i--)
        {
            var s = _stuecke[i];
            s.Alter += dt;
            s.Tempo.Y -= 22 * dt;
            s.Ort += s.Tempo * dt;
            _stuecke[i] = s;
            if (s.Alter > StueckDauer)
            {
                _stuecke.RemoveAt(i);
            }
        }
        for (var i = 0; i < _stuecke.Count; i++)
        {
            var s = _stuecke[i];
            // zum Schluss werden sie kleiner statt durchsichtig: bleibt ein Aufruf
            var klein = Math.Min(1, (StueckDauer - s.Alter) * 4) * (0.7f + ((i % 5) * 0.2f));
            _brocken.SetInstanceTransform(i, new(Basis.FromEuler(new(s.Alter * (3 + (i % 4)), i, s.Alter * 5)).Scaled(Vector3.One * Math.Max(0.01f, klein)), s.Ort));
            _brocken.SetInstanceColor(i, s.Farbe);
        }
        _brocken.VisibleInstanceCount = _stuecke.Count;
    }

    private void PingZeigen(Vector3 ort, float dt)
    {
        _ping.Visible = _lauf.PingDa;
        _schildAn = Math.Max(0, _schildAn - dt);
        _schild.SetShaderParameter("staerke", Math.Min(1, _schildAn * 4));
        _ping.GetNode<Node3D>("Schild").Visible = _schildAn > 0;
        // er fliegt fest mit der Figur mit: bliebe er zurueck, stiege sie beim Springen und beim Rueckwaertslaufen in ihn hinein
        _pingOrt += ort - _pingBei;
        _pingBei = ort;
        // die Seite wechselt er im Bogen vor der Figur, nicht durch ihren Kopf
        _pingSeite = _schildAn > 0.25f ? Math.Sign(_pingOrt.X - ort.X) : Mathf.MoveToward(_pingSeite, -_lauf.Blick, dt * 6);
        var bogen = _pingSeite * Mathf.Pi / 2;
        var hoehe = 2.15f + (0.1f * MathF.Sin(_zeit * 2.4f));
        // kopfueber schwebt er unter der Figur, ebenfalls auf dem Kopf
        var platz = ort + new Vector3(0.75f * MathF.Sin(bogen), Mathf.Lerp(hoehe, _lauf.Hoehe - hoehe, _figur.Gewendet), 0.25f + (0.65f * MathF.Cos(bogen)));
        if (_schildAn <= 0.25f)
        {
            _pingOrt = _pingOrt.Lerp(platz, 1 - MathF.Exp(-dt * 14));
        }
        // um die Figur herum: nach einem tiefen Fang laege sein Rueckweg sonst mitten durch sie. Er gleitet vorn ueber eine Eiform, in die sie samt Armen passt
        var (quer, hoch) = ((_pingOrt.X - ort.X) / 0.9f, (_pingOrt.Y - ort.Y - 1) / 1.2f);
        _pingOrt.Z = MathF.Max(_pingOrt.Z, 1.05f * MathF.Sqrt(MathF.Max(0, 1 - (quer * quer) - (hoch * hoch))));
        _ping.Position = _pingOrt;
        var ziel = _schildAn > 0 ? _schildRichtung : new Vector3(_lauf.Blick, 0, 0.9f);
        _ping.Rotation = new(-MathF.Atan2(ziel.Y, new Vector2(ziel.X, ziel.Z).Length()), MathF.Atan2(ziel.X, ziel.Z), _figur.Gewendet * Mathf.Pi);
        // leer = Gesicht dunkel, laedt = flackert auf; im Stoersignal zuckt es nur noch
        _pingFarbe.SetShaderParameter("hell", _lauf.PingGestoert ? 0.05f + (0.5f * MathF.Max(0, MathF.Sin(_zeit * 23) * MathF.Sin(_zeit * 5.3f))) : _lauf.PingLadung >= 1 ? 1.4f : 0.35f + (0.3f * MathF.Sin(_zeit * 9)));
    }

    /// <summary>Wer als Hologramm spricht, baut sich von den Fuessen her auf und faellt nach dem Satz ebenso wieder zusammen.</summary>
    private void HoloZeigen(float dt)
    {
        var x = _lauf.BlaseNr >= 0 ? _level.Sprueche[_lauf.BlaseNr].Holo : _holoProbe ? _level.Sprueche.First(s => s.Holo is not null).Holo : null;
        if (x is { } hier)
        {
            _holo.Position = new(hier, Umriss.HoloBoden(_level, hier), HoloTiefe);
        }
        _holoDa = Mathf.MoveToward(_holoDa, x is null ? 0 : 1, dt * 2.5f);
        _holo.Visible = _holoDa > 0;
        _holoFarbe.SetShaderParameter("da", _holoDa);
    }

    private void ScheinZeigen(float dt, Vector3 ort, float boden)
    {
        var n = 0;
        void Dazu(Vector3 o, float breit, float hoch, float winkel, Color f, int form)
        {
            if (n >= _schein.InstanceCount)
            {
                return;
            }
            var (s, c) = MathF.SinCos(winkel);
            _schein.SetInstanceTransform(n, new(new Basis(new(c * breit, s * breit, 0), new(-s * hoch, c * hoch, 0), new(0, 0, 1)), o));
            _schein.SetInstanceColor(n, f);
            _schein.SetInstanceCustomData(n, new(form, 0, 0, 0));
            n++;
        }
        void Schatten(float x, float y, float breit, Color? farbe = null, float z = 0)
        {
            if (y > -50)
            {
                // liegt auf dem Boden: flach gelegt
                _schein.SetInstanceTransform(n, new(new Basis(new(breit, 0, 0), new(0, 0, -0.55f * breit), new(0, 1, 0)), new(x, y + 0.02f, z)));
                _schein.SetInstanceColor(n, farbe ?? Colors.Black);
                _schein.SetInstanceCustomData(n++, new(3, 0, 0, 0));
            }
        }
        void Strich(Vector3 a, Vector3 b, float breit, Color f)
        {
            // Streifen zwischen zwei Punkten im Raum, zur Kamera gedreht
            if (n < _schein.InstanceCount)
            {
                var weg = (b - a) / 2;
                _schein.SetInstanceTransform(n, new(new Basis(weg, new Vector3(-weg.Y, weg.X, 0).Normalized() * breit, new(0, 0, 1)), (a + b) / 2));
                _schein.SetInstanceColor(n, f);
                _schein.SetInstanceCustomData(n++, new(1, 0, 0, 0));
            }
        }
        void Flach(Vector3 o, float breit, float tief, Color f, int form)
        {
            // liegt auf dem Boden wie der Schatten, aber in jeder Form
            if (n < _schein.InstanceCount)
            {
                _schein.SetInstanceTransform(n, new(new Basis(new(breit, 0, 0), new(0, 0, -tief * breit), new(0, 1, 0)), o));
                _schein.SetInstanceColor(n, f);
                _schein.SetInstanceCustomData(n++, new(form, 0, 0, 0));
            }
        }
        Schatten(ort.X, _lauf.Kopfueber ? -99 : boden, Math.Clamp(0.75f - ((ort.Y - boden) * 0.08f), 0.3f, 0.75f));
        var (orange, tuerkis) = (new Color("ff6a1a"), new Color("2fe6d6"));
        if (_holoDa > 0)
        {
            // Lichtfleck, aus dem das Hologramm aufsteigt
            Schatten(_holo.Position.X, _holo.Position.Y, 1.1f, tuerkis with { A = _holoDa }, HoloTiefe);
        }
        SchalterSchein(Dazu);
        WindSchein(Dazu);
        DampfSchein(Dazu);
        StoerSchein(Dazu);
        WellenSchein(Dazu);
        Welt4Schein(Dazu, Flach, ort);
        if (IstFinale)
        {
            ArmSchein(Dazu, (o, breit, f) => Schatten(o.X, o.Y, breit, f));
        }
        if (_lauf.Rutscht)
        {
            // Rutschen: Staub wirbelt hinter der Figur auf, am Fuß vorn sprueht es
            for (var i = 0; i < 7; i++)
            {
                var t = Mathf.PosMod((_zeit * 2.6f) + (i / 7f), 1);
                var gross = 0.12f + (0.3f * t);
                Dazu(new(ort.X - (_lauf.Blick * (0.35f + (1.5f * t))), ort.Y + 0.1f + (0.45f * t * (0.4f + ((i * 0.618f) % 1))), 0.45f), gross, gross, 0, new Color("d8d2c4") with { A = 0.75f * (1 - t) }, 3);
            }
            for (var i = 0; i < 3; i++)
            {
                var t = Mathf.PosMod((_zeit * 5) + (i / 3f), 1);
                Dazu(new(ort.X + (_lauf.Blick * (0.95f - (0.5f * t))), ort.Y + 0.05f + (0.3f * t * (i + 1) / 3), 0.5f), 0.16f, 0.025f, -_lauf.Blick * (0.3f + (0.2f * i)), new Color("ffd08a") with { A = 1 - t }, 1);
            }
        }
        if (_dauerfeuer && _lauf.HaendeVoll)
        {
            // es wird nicht geschossen: aus der Waffe kommt nur ein graues Woelkchen
            var t = Mathf.PosMod(_zeit * 3, 1);
            Dazu(new(ort.X + (_lauf.Blick * (0.55f + (0.3f * t))), ort.Y + 0.6f + (0.5f * t), 0.5f), 0.16f + (0.2f * t), 0.16f + (0.2f * t), 0, new Color("b9c0cf") with { A = 1 - t }, 3);
        }
        for (var i = 0; i < _lauf.Gegner.Count; i++)
        {
            if (_lauf.Gegner[i] is { IstRiesenauge: true, Aus: false } auge && Math.Abs(auge.X - _lauf.X) < Sichtweite + 8)
            {
                StrahlSchein(auge, _gegner[i].Knoten.Position, Strich, Dazu, (o, breit, f) => Schatten(o.X, o.Y, breit, f));
            }
        }
        foreach (var g in _lauf.Gegner)
        {
            if (g.IstNull)
            {
                if (g is { Aus: false, Laedt: > 0 })
                {
                    var w = 1 - (g.Laedt / _werte.Ankuendigung);
                    Dazu(new(g.X, g.Y, -1.2f), 0.4f + (1.3f * w), 0.4f + (1.3f * w), _zeit * 6, orange, w > 0.75f ? 2 : 0);
                }
                continue;
            }
            if (Math.Abs(g.X - _lauf.X) > Sichtweite + 1 || (g.Aus && !(g.IstRoboter && !g.Fliegt)) || g.IstSicherung)
            {
                continue;
            }
            if (g.IstSchilddrohne && !g.Aus && g.Schuetzling >= 0 && _lauf.Gegner[g.Schuetzling] is { Aus: false } schuetzling)
            {
                // Strahl von der Drohne zur Kuppel ueber ihrem Schuetzling
                var kuppel = new Vector3(schuetzling.X, schuetzling.Y + KuppelHoch(schuetzling), 0);
                var drohne = _gegner[_lauf.Gegner.IndexOf(g)].Knoten.Position + new Vector3(0, -0.5f, 0);
                Strich(drohne, kuppel, 0.06f + (0.02f * MathF.Sin(_zeit * 9)), new Color("6fd0ff"));
            }
            if (g.IstMine)
            {
                // blinkt im Halbsekundentakt, kurz vor der Kettenexplosion dauernd
                Schatten(g.X, _lauf.BodenUnter(g.X, g.Y), 0.9f);
                if (g.Zuendet > 0 || Mathf.PosMod(_zeit, 1) < 0.5f)
                {
                    Dazu(new(g.X, g.Y + 0.7f, 0.8f), 0.34f, 0.34f, 0, orange, 0);
                }
                continue;
            }
            Schatten(g.X, _lauf.BodenUnter(g.X, g.Kopfunter ? g.Unten - 0.1f : g.Y), g.IstGreifer ? 0.01f : g.IstHaftlaeufer ? 0.8f : g.IstSpaeher ? 1.4f : g.IstSchilddrohne ? 0.9f : g.IstLaeufer ? 1.1f : g.IstAuge ? 0.55f : g.IstRiese || g.IstKoloss ? 2.3f : g.IstRiesenauge ? 1.4f : 1.2f);
            if (g.Feuert)
            {
                // Ankuendigung: oranges Licht waechst an der Muendung und bleibt an, bis die Salve vorbei ist
                var w = 1 - (g.Laedt / _werte.Ankuendigung);
                var (dx, dy) = g.Fliegt || g.IstRiesenauge ? (g.ZielX - g.X, g.ZielY - g.Y) : g.IstKoloss ? (g.ZielX - g.X, g.ZielY - g.Y - Lauf.KolossKanone) : (g.Richtung, 0f);
                var lang = Math.Max(0.1f, MathF.Sqrt((dx * dx) + (dy * dy)));
                Dazu(new(g.X + (dx / lang * Math.Max(0.9f, g.Halb)), g.Y + (g.Fliegt || g.IstRiesenauge ? 0 : g.IstKoloss ? Lauf.KolossKanone : g.Kanone) + (dy / lang * Math.Max(0.9f, g.IstRiesenauge ? g.Halb : 0)), 0.75f), 0.15f + (0.45f * w), 0.15f + (0.45f * w), _zeit * 6, orange, w > 0.75f ? 2 : 0);
            }
        }
        for (var i = 0; i < _level.Dinge.Count; i++)
        {
            // zum Aufheben: weicher Schein dahinter, Schatten darunter
            if (_level.Dinge[i] is { Art: "ping" } kiste && !_lauf.DingFertig[i] && Math.Abs(kiste.X - _lauf.X) < Sichtweite)
            {
                // jemand klopft von innen: zweimal kurz, dabei leuchtet die Kiste und huepft
                var t = Mathf.PosMod(_zeit, 2.2f);
                var schlag = t < 0.5f ? MathF.Max(0, MathF.Sin(t * 4 * Mathf.Pi)) : 0;
                if ((t < dt || (t >= 0.5f && t - dt < 0.5f)) && dt > 0)
                {
                    _klang.Spielen(Klang.Klopfen);
                }
                _station.Dinge[i]!.Position = new(kiste.X, kiste.Y + (0.09f * schlag), -0.5f);
                Dazu(new(kiste.X, kiste.Y + 0.5f, -0.9f), 1.6f, 1.2f, 0, tuerkis with { A = 0.45f + (0.55f * schlag) }, 3);
                continue;
            }
            if (_level.Dinge[i] is { Art: "waffe" or "karte" or "wissen" } d && !_lauf.DingFertig[i] && Math.Abs(d.X - _lauf.X) < 14)
            {
                Schatten(d.X, d.Y, 0.5f);
                var farbe = d.Art == "wissen" ? new Color("ffd84a") : tuerkis;
                Dazu(new(d.X, d.Y + 0.75f, -0.4f), d.Art == "waffe" ? 1.3f : 1.8f, d.Art == "waffe" ? 1.3f : 1.5f, 0, farbe with { A = 0.8f + (0.2f * MathF.Sin(_zeit * 3)) }, 3);
            }
        }
        foreach (var f in _level.Luefter.Where(f => f.Art != "funk" && Math.Abs(f.X - _lauf.X) < Sichtweite))
        {
            // Luftstrom: helle Striche steigen auf und werden oben duenner
            for (var i = 0; i < 7; i++)
            {
                var hoch = Mathf.PosMod((_zeit * 0.9f) + (i * 0.377f), 1);
                Dazu(new(f.X + (f.Halb * 0.8f * (((i * 0.618f) % 1 * 2) - 1)), f.Y + (hoch * f.Hoehe), -0.9f), 0.7f, 0.05f, Mathf.Pi / 2, new Color("bfeaff") with { A = 0.55f * MathF.Sin(hoch * Mathf.Pi) }, 1);
            }
        }
        foreach (var s in _lauf.Schuesse)
        {
            var o = new Vector3(s.X + (s.Vx * _rest), s.Y + (s.Vy * _rest), s.Eigen ? Figur.Tiefe(s.Vx, MathF.Atan2(s.Vy, MathF.Abs(s.Vx)), _figur.WeitVorn) : 0.3f);
            if (s.Eigen)
            {
                Dazu(o, 0.5f, 0.13f, MathF.Atan2(s.Vy, s.Vx), tuerkis, 1);
            }
            else
            {
                Dazu(o, 0.3f, 0.3f, 0, orange, 0);
            }
        }
        for (var i = _blitze.Count - 1; i >= 0; i--)
        {
            var b = _blitze[i];
            b.Alter += dt;
            if (b.Alter > b.Dauer)
            {
                _blitze.RemoveAt(i);
                continue;
            }
            _blitze[i] = b;
            var w = b.Alter / b.Dauer;
            Dazu(b.Ort, b.Groesse * (0.5f + (0.5f * w)), b.Groesse * (0.5f + (0.5f * w)), w, b.Farbe with { A = b.Farbe.A * (1 - (w * w)) }, 2);
        }
        _schein.VisibleInstanceCount = n;
    }
}

internal static class Licht
{
    /// <summary>Richtet ein Licht von seinem Ort auf den Ursprung.</summary>
    public static DirectionalLight3D Blickend(this DirectionalLight3D l)
    {
        l.LookAtFromPosition(l.Position, Vector3.Zero);
        return l;
    }
}
