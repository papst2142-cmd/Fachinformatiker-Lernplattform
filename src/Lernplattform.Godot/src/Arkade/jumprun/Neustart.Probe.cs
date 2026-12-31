using System.Globalization;
using Godot;
using Lernplattform.GodotTeil;
using FileAccess = Godot.FileAccess;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Proben ueber die Kommandozeile des Test-Wirts (nach <c>--</c>), im normalen Spiel ohne Wirkung: <c>--lauf datei</c> spielt gespeicherte
/// Eingaben (<see cref="Griffe"/>, wie in den Tests), <c>--bei x</c> beginnt an einer Stelle (<c>--hoehe y</c>: auf dem Boden unter dieser Hoehe), <c>--waffe 0|1|2</c> gibt alle drei Waffen und feuert mit dieser,
/// <c>--alle-waffen</c> gibt sie nur, <c>--level 1-2</c> beginnt in diesem Level, <c>--rutschen</c> kann schon alle Bewegungen, <c>--licht</c> schaltet ueberall das Licht ein, <c>--dunkel</c> laesst es auch dort aus, wo ein Riese es einschaltet,
/// <c>--bilder ordner s1,s2,…</c> speichert Bilder zu diesen Sekunden und beendet, <c>--messen</c> meldet Dreiecke und Zeichenaufrufe, <c>--abfahrt</c>
/// faehrt dazu das ganze Level ohne Spielregeln ab (oben und in den Gaengen darunter, alle Gegner an) und beendet,
/// <c>--hologramm</c> laesst Nachtweih dauernd stehen, <c>--nah x,y,abstand[,drehung,neigung]</c> stellt die Kamera davor, <c>--mit-maus</c> spielt den Durchlauf mit echten Tasten- und Mausereignissen, <c>--ziel grad</c> zielt und schießt fest in diese Richtung,
/// <c>--trefferprobe</c> (mit <c>--lauf</c>) misst Stocken und Ausschlag der Kamera je Treffer und beendet nach dem Lauf,
/// <c>--muendungsprobe</c> prueft, ob jeder Schuss aus der gezeichneten Muendung kommt (geht auch ohne Fenster),
/// <c>--eingabeprobe</c> spielt mit gestellten Tasten, Controller und (mit <c>--touch</c>) Fingern und meldet je Punkt gut oder FEHLER.
/// </summary>
public sealed partial class Neustart
{
    private string _griffe = "", _bilder = "";
    private bool _griffeSchiessen = true;
    private readonly Queue<float> _bildZeiten = [];
    private float _bei = float.NaN, _hoehe = 1.5f;
    private bool _alleWaffen, _messen, _eingabeprobe, _abfahrt, _unten, _holoProbe;
    private string _probeLevel = "";
    private string _tafelProbe = "";
    private bool _rutschen, _licht, _dunkel;
    private float[] _nah = [];
    private float? _zielGrad;
    private int _bildNr, _waffeNr = -1;
    private readonly int[] _hoechstSpiel = [0, 0], _hoechstTafel = [0, 0];

    private bool Probe => _griffe.Length > 0 || _bilder.Length > 0 || _messen || _eingabeprobe || _fensterprobe || _erstbildprobe || _geisterprobe || _zielprobe.Length > 0 || _schwenk || _armprobe;

    /// <summary>ARK-80: Geisterprobe laeuft.</summary>
    private bool _geisterprobe;

    /// <summary>ARK-59: Fensterprobe laeuft, nichts wird gespeichert.</summary>
    private bool _fensterprobe;

    /// <summary>Probe-Schalter <c>--frau</c>: der Wirt des Testprogramms baut immer den Mann; in der App kann die Figur auch eine Frau sein.</summary>
    private bool _frau;


    /// <summary><c>--schwenk</c>: stehend zielen von -95 bis 95 Grad und zurueck (mit der Maus geht beides; bis JR-43b erst ab -45) (8 s), dabei schießen; kopfueber vom Koerper aus gerechnet (90 = zu den Fuessen).</summary>
    private bool _schwenk;

    /// <summary><c>--schwenk-laufen</c> (mit <c>--schwenk</c>): derselbe Schwenk, dabei hin und her laufen (Hinweis Pruefprogramm P12-1112g1: Laufen bringt den Unterarm naeher an den Kopf).</summary>
    private bool _schwenkLaufen;

    /// <summary><c>--schwenk-springen</c> (mit <c>--schwenk</c>): derselbe Schwenk, dabei immer wieder springen (ARK-131: auch im Sprung messen).</summary>
    private bool _schwenkSpringen;

    /// <summary><c>--schwenk-aktion</c> (mit <c>--schwenk</c>): dabei immer wieder die Aktionstaste, also rutschen (mit <c>--schwenk-laufen</c>) oder stampfen (mit <c>--schwenk-springen</c>).</summary>
    private bool _schwenkAktion;

    /// <summary><c>--schwenk-links</c> (mit <c>--schwenk</c>): derselbe Schwenk nach links gespiegelt (ARK-131: alle Funde aus JR-42 lagen im Blick nach links).</summary>
    private bool _schwenkLinks, _schwenkVersatz;

    /// <summary><c>--schwenk-heben</c> (mit <c>--schwenk</c>): dabei alle 0,5 s die Waffe neu aus der Bewegung an die Schulter nehmen, ohne zu schießen (der Schuss hebt sie in einem Bild). Diesen Weg sah bis JR-43 keine Messung (P12-1154d).</summary>
    private bool _schwenkHeben;
    private float _bildSpaet;

    /// <summary><c>--bild-spaet SEKUNDEN</c>: meldet das erste Bild erst so spaet (Probe ARK-122a); sonst sofort wie bisher.</summary>
    protected override bool MeldetErstesBild => _bildSpaet > 0;


    /// <summary>Die Spielfigur aus dem Kontext, mit <c>--frau</c> die Frau aus der Stadt (wie der Wirt den Mann baut).</summary>
    private Node3D? Koerper()
    {
        if (!_frau)
        {
            return Kontext.Figur?.Invoke();
        }
        var f = Lernplattform.GodotSpiel.Figuren.FigurModell.Bauen("frau", "alltag", "kurz", false, fern: false);
        f.Wurzel.Scale = Vector3.One * f.Skala;
        return f.Wurzel;
    }

    private void ProbeLesen()
    {
        var a = OS.GetCmdlineUserArgs();
        string? Wert(string name, int n = 1) => Array.IndexOf(a, name) is >= 0 and var i && i + n < a.Length ? a[i + n] : null;
        (_griffe, _griffeSchiessen) = Griffe.Gespeichert(Wert("--lauf") is { } datei ? FileAccess.GetFileAsString(datei) : "");
        _bilder = Wert("--bilder") ?? "";
        foreach (var s in (Wert("--bilder", 2) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            _bildZeiten.Enqueue(float.Parse(s, CultureInfo.InvariantCulture));
        }
        _hoehe = float.TryParse(Wert("--hoehe"), CultureInfo.InvariantCulture, out var h) ? h : 1.5f;
        _bei = float.TryParse(Wert("--bei"), CultureInfo.InvariantCulture, out var x) ? x : float.NaN;
        _holoProbe = a.Contains("--hologramm");
        _trefferprobe = a.Contains("--trefferprobe");
        _zielGrad = float.TryParse(Wert("--ziel"), CultureInfo.InvariantCulture, out var z) ? z : null;
        _nah = [.. (Wert("--nah") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(t => float.Parse(t, CultureInfo.InvariantCulture))];
        _probeLevel = Wert("--level") ?? "";
        (_rutschen, _licht) = (a.Contains("--rutschen"), a.Contains("--licht"));
        _dunkel = a.Contains("--dunkel");
        _frau = a.Contains("--frau");
        _schwenk = a.Contains("--schwenk");
        _schwenkLaufen = a.Contains("--schwenk-laufen");
        _schwenkSpringen = a.Contains("--schwenk-springen");
        _schwenkAktion = a.Contains("--schwenk-aktion");
        _schwenkLinks = a.Contains("--schwenk-links");
        _schwenkVersatz = a.Contains("--schwenk-versatz");
        _schwenkHeben = a.Contains("--schwenk-heben");
        _armprobe = a.Contains("--armprobe");
        // die Armprobe rechnet nur am Skelett, das Bild dazu braucht niemand (Filme laufen ohne sie)
        RenderingServer.RenderLoopEnabled = !_armprobe;
        _haltungStarr = a.Contains("--haltung-starr");
        _haendeAlt = a.Contains("--haende-alt");
        _ellenbogenAlt = a.Contains("--ellenbogen-alt");
        _handgelenkAlt = a.Contains("--handgelenk-alt");
        _nahFolgen = a.Contains("--nah-folgen");
        _bildSpaet = float.TryParse(Wert("--bild-spaet"), CultureInfo.InvariantCulture, out var sp) ? sp : 0;
        if (_bildSpaet > 0)
        {
            // Probe zu ARK-122a: das Spiel meldet sein erstes Bild erst nach so vielen Sekunden, bis dahin muss das Ladebild des Wirts stehen
            GetTree().CreateTimer(_bildSpaet).Timeout += ErstesBildFertig;
        }
        _tafelProbe = Wert("--tafel") ?? "";
        _waffeNr = int.TryParse(Wert("--waffe"), out var w) ? w : -1;
        (_alleWaffen, _messen) = (_waffeNr >= 0 || a.Contains("--alle-waffen"), a.Contains("--messen"));
        _abfahrt = a.Contains("--abfahrt");
        _rieseform = a.Contains("--rieseform");
        _formenZeigen = a.Contains("--formen");
        _mitMaus = a.Contains("--mit-maus");
        _zeigerWeit = float.TryParse(Wert("--mit-maus"), CultureInfo.InvariantCulture, out var zw) ? zw : 7;
        if (_messen)
        {
            // weniger Bildpunkte rechnen: die Auswahl der vereinfachten Modelle haengt nur an der Fenstergroesse
            GetViewport().Scaling3DScale = 0.25f;
            // die neuen Gegner (ARK-42): je Form hoechstens 1 500 Dreiecke; die Probe meldet jede und bricht bei mehr mit FEHLER ab
            foreach (var (name, form) in new[] { ("laeufer", Formen.Laeufer()), ("schilddrohne", Formen.Schilddrohne()), ("kuppel", Formen.Schild()), ("spaeher", Formen.Spaeher()), ("kegel", Formen.Kegel()) })
            {
                var dreiecke = Enumerable.Range(0, form.GetSurfaceCount()).Sum(i => form.SurfaceGetArrayIndexLen(i) > 0 ? form.SurfaceGetArrayIndexLen(i) / 3 : form.SurfaceGetArrayLen(i) / 3);
                GD.Print($"GEGNERFORM {name} Dreiecke {dreiecke}" + (dreiecke > 1500 ? " FEHLER: mehr als 1 500" : ""));
            }
            // ARK-55 Fund 4: der Umriss der Regeln (Strecke, Pruefung „nie in Festem“) muss alles Gezeichnete fassen, in jeder Drehung zur
            // Laufrichtung, beim Wenden, beim Neigen und beim Schweben (+-0,1 m), wie NeuenZeigen es zeichnet
            foreach (var (art, form) in new[] { ("laeufer", Formen.Laeufer()), ("schilddrohne", Formen.Schilddrohne()), ("spaeher", Formen.Spaeher()) })
            {
                var g = new Gegner(new GegnerAngabe(art, 0, 0, 0));
                // Ecken mit UV: beim Laeufer schwingt der Shader (laeufer.gdshader) die Beine (UV.y = 1) um die Huefte, laufend um bis zu
                // LaeuferSchwung, im Sprung angezogen um LaeuferAnziehen, der Fuss geht dabei hoch; die Probe rechnet das genauso nach
                var flaeche = form.SurfaceGetArrays(0);
                var ecken = flaeche.Hole<Vector3[]>(Mesh.ArrayType.Vertex);
                var uvs = flaeche.Hole<Vector2[]>(Mesh.ArrayType.TexUV);
                var (l, r, u, o) = (float.MaxValue, float.MinValue, float.MaxValue, float.MinValue);
                var schweben = g.Fliegt ? 0.1f : 0;
                // (Beinwinkel, Neigung, beide Beine gleich, abgesenkt): am Boden laufend ohne Neigung (Winkel je Seite mal UV.x), im Sprung angezogen
                // und geneigt, abgeschaltet eingeknickt und abgesenkt (ARK-55: frueher gekippt, lag dann bis 0,81 m im Boden)
                var haltungen = g.IstLaeufer
                    ? Enumerable.Range(0, 21).Select(j => ((j - 10) * Formen.LaeuferSchwung / 10, 0f, false, 0f))
                        .Concat(new[] { -1f, 0f, 1f }.Select(k => (-Formen.LaeuferAnziehen, k * Formen.LaeuferSprungNeigung, true, 0f)))
                        .Append((-Formen.LaeuferAusAnziehen, 0f, true, Formen.LaeuferAusTief)).ToArray()
                    : [(0f, 0f, false, 0f)];
                var neigen = g.IstSpaeher ? 0.17f : 0;
                for (var i = 0; i <= 40; i++)
                {
                    var dreh = (i - 20) * Formen.ZurLaufrichtung(art) / 20;
                    foreach (var (bein, k, springt, tief) in haltungen)
                    {
                        var b = Basis.FromEuler(new(neigen, dreh, k));
                        for (var e = 0; e < ecken.Length; e++)
                        {
                            var p = ecken[e];
                            if (g.IstLaeufer && uvs[e].Y > 0.5f)
                            {
                                // wie laeufer.gdshader: a = sin(schritt) * weit * Seite - hocke; Huefte (y 1,3, z -0,05); Fuss hoch um heben * |sin a|
                                var winkel = springt ? bein : bein * uvs[e].X;
                                var unten = 1 - Math.Clamp(p.Y / 1.3f, 0, 1);
                                var (py, pz) = (p.Y - 1.3f, p.Z + 0.05f);
                                var (c, sn) = (MathF.Cos(winkel), MathF.Sin(winkel));
                                p = new(p.X, 1.3f + (py * c) - (pz * sn) + (Formen.LaeuferHeben * MathF.Abs(sn) * unten), -0.05f + (py * sn) + (pz * c));
                            }
                            var q = (b * p) - new Vector3(0, tief, 0);
                            (l, r, u, o) = (Math.Min(l, q.X), Math.Max(r, q.X), Math.Min(u, q.Y - schweben), Math.Max(o, q.Y + schweben));
                        }
                    }
                }
                if (g.IstLaeufer)
                {
                    // abgeschaltet ist er eine Auflage in Hoehe Oben: das Bild muss genau so hoch sein (ARK-55)
                    var oben = ecken.Max(p => p.Y) - Formen.LaeuferAusTief;
                    var aus = new Gegner(new GegnerAngabe(art, 0, 0, 0)) { Aus = true };
                    GD.Print(FormattableString.Invariant($"GEGNERUMRISS laeufer abgeschaltet oben {oben:0.00}, Auflage {aus.Oben - aus.Y:0.00}") + (Math.Abs(oben - (aus.Oben - aus.Y)) > 0.05f ? " FEHLER: Auflage passt nicht zum Bild" : ""));
                }
                var (ul, ur, uu, uo) = (-g.UmrissHalb, g.UmrissHalb, g.UmrissUnten - g.Y, g.UmrissOben - g.Y);
                var raus = l < ul - 0.005f || r > ur + 0.005f || u < uu - 0.005f || o > uo + 0.005f;
                GD.Print(FormattableString.Invariant($"GEGNERUMRISS {art} gezeichnet x {l:0.00}..{r:0.00} y {u:0.00}..{o:0.00}, Umriss x {ul:0.00}..{ur:0.00} y {uu:0.00}..{uo:0.00}") + (raus ? " FEHLER: ragt aus dem Umriss" : ""));
            }
        }
        if (a.Contains("--controller"))
        {
            // Bilder mit den Schildern fuer den Controller
            Callable.From(() => ArkadeFesthalten.Senden(new InputEventJoypadButton { ButtonIndex = JoyButton.Back, Pressed = true })).CallDeferred();
        }
        if (a.Contains("--muendungsprobe"))
        {
            Callable.From(Muendungsprobe).CallDeferred();
        }
        if (a.Contains("--speicherprobe"))
        {
            var dauer = double.TryParse(Wert("--speicherprobe"), CultureInfo.InvariantCulture, out var sek) ? sek : 60;
            Callable.From(() => Speicherprobe(dauer)).CallDeferred();
        }
        if (a.Contains("--handleprobe"))
        {
            Callable.From(Handleprobe).CallDeferred();
        }
        if (_knopfprobe = a.Contains("--knopfprobe"))
        {
            Callable.From(() => Knopfprobe(Wert("--nur") ?? "", a.Contains("--sichtbar"))).CallDeferred();
        }
        if (a.Contains("--steckprobe"))
        {
            Callable.From(() => Steckprobe(Wert("--steckprobe") is { } s && !s.StartsWith("--", StringComparison.Ordinal) ? s : "", Wert("--laeufe") ?? "")).CallDeferred();
        }
        if (a.Contains("--dunkelprobe"))
        {
            Callable.From(() => Dunkelprobe(Wert("--dunkelprobe") is { } s && !s.StartsWith("--", StringComparison.Ordinal) ? s : "", Wert("--bogen") ?? "")).CallDeferred();
        }
        if (a.Contains("--nullprobe"))
        {
            Callable.From(NullProbe).CallDeferred();
        }
        if (_fensterprobe = a.Contains("--fensterprobe"))
        {
            var ordner = Wert("--fensterprobe") is { } o && !o.StartsWith("--", StringComparison.Ordinal) ? o : "";
            Callable.From(() => Fensterprobe(ordner, a.Contains("--fensterprobe-alt"))).CallDeferred();
        }
        if (_erstbildprobe = a.Contains("--erstbildprobe"))
        {
            Callable.From(() => Erstbildprobe(Wert("--erstbildprobe") is { } o && !o.StartsWith("--", StringComparison.Ordinal) ? o : "")).CallDeferred();
        }
        if (_geisterprobe = a.Contains("--geisterprobe"))
        {
            _alleWaffen = true;
            Callable.From(() => Geisterprobe(a.Contains("--geisterprobe-alt"))).CallDeferred();
        }
        _zielprobe = Wert("--zielprobe") ?? "";
        if (_zielprobe.Length > 0)
        {
            (_alleWaffen, _bilderordner) = (true, Wert("--zielbilder") ?? "");
            Callable.From(() => Zielprobe(a.Contains("--zielprobe-alt"))).CallDeferred();
        }
        _gespeichert = a.Contains("--gespeichert");
        if (_eingabeprobe = a.Contains("--eingabeprobe"))
        {
            _alleWaffen = true;
            Callable.From(Eingabeprobe).CallDeferred();
        }
    }

    private Level ProbeLevel(Level l)
    {
        l = _rutschen ? l with { Rutschen = true, Stampfen = true } : l;
        // die Eingabeprobe prueft Tasten: am Anfang stoert dabei kein Krabbler
        return _zielprobe.Length > 0 ? Zielstand(l) : _geisterprobe ? l with { Gegner = [] } : _eingabeprobe ? l with { Gegner = [.. l.Gegner.Where(g => g.Von > 40)] } : l;
    }

    /// <summary>Erfundener Stand fuer das Bild der Bestenliste: je Level eine Zeit von 0,95 bis 2,35 mal Platz 1, also auch die Summe der Bestzeiten.</summary>
    private ArkadeBestenstand BestenProbe()
    {
        var stand = new ArkadeBestenstand().Gespielt(11225);
        var i = 0;
        foreach (var k in _reihe.MitBonus)
        {
            var platz1 = _platz1.Von(k);
            stand = stand.Mit(k, stand.Liste(k, platz1, ArkadeWertung.Zeit, Bestwerte.Platzfaktoren).Eintragen(platz1 * (0.95 + (0.1 * (i++ % 15))), "2026-12-26").Liste);
        }
        return stand;
    }

    private void ProbeNeu()
    {
        if (_waffeNr >= 0)
        {
            _lauf.WaffeNr = _waffeNr;
        }
        if (_alleWaffen)
        {
            for (var i = 0; i < _level.Dinge.Count; i++)
            {
                // schon im Besitz: die Handpistole des Levels liegt dann nicht mehr da
                _lauf.DingFertig[i] |= _level.Dinge[i].Art == "waffe";
            }
        }
        if (!float.IsNaN(_bei))
        {
            (_lauf.X, _lauf.Y) = (_bei, Math.Max(0, _lauf.BodenUnter(_bei, _hoehe)));
            _lauf.PingDa |= _level.Dinge.Any(d => d.Art == "ping" && d.X < _bei);
            foreach (var d in _level.Dinge.Where(d => d.Art == "pult" && d.X < _bei))
            {
                _stromZiel = _strom = _level.Dinge.SkipWhile(p => p != d).Skip(1).FirstOrDefault(p => p.Art == "pult")?.X - 4 ?? _level.Dinge[^1].X - 6;
            }
            _station.Strom = _strom;
        }
        if (_licht)
        {
            _station.Strom = _strom = _stromZiel = 9999;
        }
        if (_dunkel)
        {
            _strom = float.PositiveInfinity;
        }
    }

    /// <summary>Titel oder Levelauswahl mit einem erfundenen Stand zeigen (<c>--tafel titel</c>, <c>auswahl</c>, <c>auswahlvoll</c>, <c>auswahlganz</c> = alles offen) oder eines der Bilder (<c>anfang1</c> bis <c>schluss4</c>).</summary>
    private void ProbeTafel()
    {
        var level = (_tafelProbe == "auswahlganz" ? _reihe.MitBonus : _reihe.Alle.Take(_tafelProbe == "auswahlvoll" ? 11 : 2)).ToDictionary(k => k, k => new LevelStand(true, 27.3f + (k[0] % 4 * 6) + (k[^1] % 8 * 3.4f), 20) { Karten = k[^1] == '1' ? [0, 2] : [0, 1, 2] });
        _fortschritt = _gespeichert ? _fortschritt : new Fortschritt { Level = level };
        if (_tafelProbe == "pause")
        {
            _anzeige.Tafel(Anzeige.Welche.Pause);
        }
        else if (_tafelProbe == "titel")
        {
            Titelbild();
        }
        else if (_tafelProbe.StartsWith("auswahl", StringComparison.Ordinal))
        {
            _anzeige.Karte(_reihe, _fortschritt, _alle);
        }
        else if (_tafelProbe.StartsWith("nachwort", StringComparison.Ordinal))
        {
            // Weisung ARK-25: die Seite nach dem Schluss; „nachwortunten“ rollt ans Ende (Moral)
            _anzeige.Nachwort(_woerter.Nachwort, () => { });
            Unten(_tafelProbe.EndsWith("unten", StringComparison.Ordinal));
        }
        else if (_tafelProbe.StartsWith("buch", StringComparison.Ordinal))
        {
            // „buchvorher“: alles bis vor das Finale geschafft, der vierte Reiter fehlt; „buchgerettet“: Station gerettet, vierter Reiter offen
            var gerettet = _tafelProbe.StartsWith("buchgerettet", StringComparison.Ordinal) || _tafelProbe.StartsWith("buchbesten", StringComparison.Ordinal);
            _fortschritt = new Fortschritt { Level = _reihe.MitBonus.Where(k => gerettet || k != _reihe.Alle[^1]).ToDictionary(k => k, _ => new LevelStand(true, 60, 20) { Karten = [0, 1, 2], Wissen = true }) };
            if (_tafelProbe.StartsWith("buchbesten", StringComparison.Ordinal) && !_gespeichert)
            {
                // Weisung ARK-39: erfundene eigene Zeiten (zwei Durchlaeufe, je Level eine), nur fuer das Bild; gespeichert wird nichts.
                // Mit --gespeichert zeigt das Buch den echten Stand aus bestenliste.json
                _besten = BestenProbe();
            }
            _anzeige.Buch(_reihe, _fortschritt, _alle, _woerter, _tafelProbe.StartsWith("buchbesten", StringComparison.Ordinal) ? 4 : gerettet ? 3 : 2, Listen());
            Unten(_tafelProbe.EndsWith("unten", StringComparison.Ordinal));
        }
        else
        {
            BilderZeigen(_tafelProbe.StartsWith("anfang", StringComparison.Ordinal), () => { });
            for (var i = '1'; i < _tafelProbe[^1]; i++)
            {
                _anzeige.Umblaettern();
            }
        }
    }

    private void Unten(bool ja)
    {
        if (ja)
        {
            // erst wenn die Tafel ihre Groesse kennt, weiss die Rolle, wie weit es nach unten geht
            GetTree().CreateTimer(1.5).Timeout += _anzeige.GanzUnten;
        }
    }

    private int _abgefeuert;
    private bool _mitMaus, _linkeMaustaste;
    private float _zeigerWeit;
    private readonly Dictionary<Key, bool> _gedrueckt = [];

    /// <summary>
    /// <c>--mit-maus [Meter]</c>: Der gespeicherte Durchlauf wird mit echten Ereignissen gespielt, Tasten fuer Laufen, Springen und Aktion, der Zeiger zielt nach
    /// vorn (so viele Meter vor die Figur), die linke Maustaste schießt. Braucht ein Fenster und <c>--fixed-fps 120</c> (ein Bild = ein Rechenschritt); je feiner das Fenster, desto genauer der Zeiger.
    /// </summary>
    private void MitMausSpielen()
    {
        // ohne Bild, sonst dauert ein Durchlauf ohne Grafikchip viele Minuten
        GetViewport().Disable3D = true;
        _sperre = 0;
        var i = _lauf.Schritte / Griffe.Schritte;
        var g = i < _griffe.Length ? Griffe.Lesen(_lauf, _griffe[i] - '0', _lauf.Schritte % Griffe.Schritte, _griffeSchiessen) : new Eingabe(1, false, false, false, false, false);
        if (i == _griffe.Length + 30 && _trefferprobe)
        {
            // der Durchlauf ist zu Ende und das Ziel nicht erreicht
            _trefferprobe = false;
            ProbeEnde();
        }
        void Taste(Key k, bool an)
        {
            if (_gedrueckt.GetValueOrDefault(k) != an)
            {
                _gedrueckt[k] = an;
                ArkadeFesthalten.Senden(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = an });
            }
        }
        Taste(Key.D, g.X > 0);
        Taste(Key.A, g.X < 0);
        Taste(Key.Space, g.Springen);
        Taste(Key.F, g.Aktion);
        Taste(Key.K, g.Waffe);
        var ort = GetViewport().GetMousePosition();
        // Maustaste gehalten oder, je nach Einstellung, einmal angetippt
        if (Halten ? _linkeMaustaste != g.Schiessen && _lauf.WaffeNr >= 0 : _linkeMaustaste || (_lauf.WaffeNr >= 0 && !_dauerfeuer))
        {
            _linkeMaustaste = !_linkeMaustaste;
            ArkadeFesthalten.Senden(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = _linkeMaustaste, Position = ort, GlobalPosition = ort });
        }
        Input.FlushBufferedEvents();
        var seite = g.X != 0 ? Math.Sign(g.X) : _lauf.Blick;
        Input.WarpMouse(_kamera.UnprojectPosition(new(_lauf.X + (seite * _zeigerWeit), _lauf.Y + Lauf.Anschlag, 0)).Round());
    }

    private Eingabe ProbeEingabe(Eingabe e)
    {
        Schweben();
        if (_mitMaus)
        {
            return e;
        }
        if (_schwenk)
        {
            // Probe zur Waffenlage mit Anzug: langsam von senkrecht nach unten bis senkrecht nach oben schwenken und dabei schießen, je 5 Grad
            // ueber die Senkrechte hinaus: so weit behaelt die Figur ihre Seite (bis JR-44 endete es bei 90, die Funde dahinter sah nur der Blick nach links)
            var w = -95 * MathF.Cos(_lauf.Schritte * Lauf.Dt * MathF.PI / 4);
            // im Laufen alle 1,2 s die Richtung wechseln (bleibt im Bild), nach links gespiegelt zielen
            // --schwenk-versatz: die Richtungswechsel um 1,2 s verschoben, damit die steilsten Bilder einmal im Blick nach rechts liegen
            var links = _schwenkLinks || (_schwenkLaufen && (int)((_lauf.Schritte * Lauf.Dt / 1.2f) + (_schwenkVersatz ? 1 : 0)) % 2 == 1);
            w = links ? 180 - w : w;
            var springen = _schwenkSpringen && (int)(_lauf.Schritte * Lauf.Dt / 0.5f) % 2 == 0;
            return e with { X = !_schwenkLaufen ? (_schwenkLinks && _lauf.Schritte < 3 ? -0.1f : 0) : links ? -1 : 1, Springen = springen, Aktion = _schwenkAktion && _lauf.Schritte * Lauf.Dt % (_schwenkLaufen ? 1.2f : 1) is > 0.35f and < 0.45f, Schiessen = !_schwenkHeben, Ziel = (_lauf.Kopfueber ? -w : w) * MathF.PI / 180 };
        }
        if (_zielGrad is { } grad)
        {
            // stehende Aufnahme: in diese Richtung zielen und schießen
            return e with { X = _lauf.Schritte < 3 && Math.Abs(grad) > 90 ? -0.1f : 0, Schiessen = true, Ziel = grad * MathF.PI / 180 };
        }
        var i = _lauf.Schritte / Griffe.Schritte;
        if (i >= _griffe.Length)
        {
            if (_trefferprobe && !_abfahrt)
            {
                _trefferprobe = false;
                ProbeEnde();
            }
            _dauerfeuer |= _waffeNr >= 0;
            return _waffeNr >= 0 ? e with { Schiessen = true } : e;
        }
        _dauerfeuer = _griffeSchiessen && _lauf.WaffeNr >= 0;
        return Griffe.Lesen(_lauf, _griffe[i] - '0', _lauf.Schritte % Griffe.Schritte, _griffeSchiessen);
    }

    private void Abfahren()
    {
        _lauf.X += 1.5f;
        if (_lauf.X > _level.Boeden.Max(b => b.Bis))
        {
            if (_unten)
            {
                ProbeEnde();
            }
            (_unten, _lauf.X) = (true, _level.StartX);
        }
        var boden = _lauf.BodenUnter(_lauf.X, 1.5f);
        while (_unten && _lauf.X < _level.Boeden.Max(b => b.Bis) && !_level.Boeden.Any(b => b.Y < -4 && _lauf.X > b.Von && _lauf.X < b.Bis))
        {
            _lauf.X += 1.5f;
        }
        var tief = _level.Boeden.Where(b => _lauf.X > b.Von && _lauf.X < b.Bis).Select(b => b.Y).DefaultIfEmpty(boden).Min();
        _lauf.Y = _unten ? tief : Math.Max(0, boden);
        _kameraY = _lauf.Y;
        _lauf.AmBoden = true;
        _strom = _stromZiel = 9999;
        _station.Strom = _strom;
    }

    /// <summary>
    /// Kommt jeder Schuss aus der gezeichneten Muendung? Alle Waffen, Haltungen, Blick- und Zielrichtungen: Abstand der gezeichneten Muendung vom
    /// Startpunkt des Schusses und Winkel zwischen Lauf und Flugbahn (Weisung ARK-5).
    /// </summary>
    private void Muendungsprobe()
    {
        SetProcess(false);
        var level = _level with { Name = "Probe", StartX = 0, StartY = 0, Abgrund = -50, Boeden = [new(-900, 900, 0)], Platten = [], Kisten = [], Sperren = [], Luefter = [], Gegner = [], Dinge = [], Zellen = [], Sprueche = [] };
        (string Name, float Lauf, bool Springt)[] haltungen = [("stehen", 0, false), ("gehen", 0.4f, false), ("rennen", 1, false), ("rueckwaerts", -1, false), ("springen", 0, true), ("springen im Lauf", 1, true)];
        float?[] richtungen = [null, 90, 86, 75, 60, 45, 30, 15, 0, -15, -30, -45, -60, -75, -86, -90];
        var alle = new List<(string Waffe, string Haltung, float Abstand, float Quer, float Winkel)>();
        for (var w = 0; w < _werte.Waffen.Count; w++)
        {
            foreach (var h in haltungen)
            {
                foreach (var seite in new[] { 1, -1 })
                {
                    foreach (var grad in richtungen)
                    {
                        var l = new Lauf(level, _werte, false, true) { WaffeNr = w, Haltung = _figur.Zielt };
                        var ziel = grad is { } g ? (seite > 0 ? g : 180 - g) * MathF.PI / 180 : (float?)null;
                        for (var i = 0; i < 3 * Lauf.Takt; i++)
                        {
                            // erst laufen und zielen, dann schießen; gesprungen wird immer wieder, damit die Schuesse ueber den ganzen Sprung verteilt sind
                            l.Schritt(new(h.Lauf * seite, grad is null, h.Springt && i % 110 < 60, i > 40, false, false, ziel));
                            _figur.Zeigen(l, new(l.X, l.Y, 0), Lauf.Dt, i > 40);
                            if (!l.Ereignisse.Any(e => e.Was == Was.Schuss) || l.Schuesse.LastOrDefault(s => s.Eigen) is null)
                            {
                                continue;
                            }
                            var strahl = l.Schuesse[^_werte.Waffen[w].Winkel.Count];
                            var (vx, vy) = (strahl.Vx, strahl.Vy);
                            var start = new Vector2(strahl.X - (vx * Lauf.Dt), strahl.Y - (vy * Lauf.Dt));
                            var (m, richtung) = _figur.GezeichneteMuendung();
                            var ab = new Vector2(m.X, m.Y) - start;
                            var flug = new Vector2(vx, vy).Normalized();
                            alle.Add((_werte.Waffen[w].Name, h.Name, ab.Length(), ab.Dot(new Vector2(-flug.Y, flug.X) * Math.Sign(flug.X)), Mathf.RadToDeg(Math.Abs(flug.AngleTo(new(richtung.X, richtung.Y))))));
                        }
                    }
                }
            }
        }
        static string Werte5(IEnumerable<float> z)
        {
            float[] s = [.. z.Order()];
            var mittel = s.Average();
            return string.Create(CultureInfo.InvariantCulture, $"Mittel {mittel:0.000} Streuung {MathF.Sqrt(s.Average(x => (x - mittel) * (x - mittel))):0.000} von {s[0]:0.000} bis {s[^1]:0.000}");
        }
        foreach (var g in alle.GroupBy(a => (a.Waffe, a.Haltung)))
        {
            GD.Print($"MUENDUNG {g.Key.Waffe}, {g.Key.Haltung}: {g.Count()} Schuesse, Abstand m {Werte5(g.Select(a => a.Abstand))}; Muendung ueber dem Schuss m {Werte5(g.Select(a => a.Quer))}; Winkel Grad {Werte5(g.Select(a => a.Winkel))}");
        }
        var schlecht = alle.Count(a => a.Abstand > 0.03f || a.Winkel > 1);
        GD.Print($"MUENDUNG {(schlecht == 0 && alle.Count > 0 ? "gut" : "FEHLER")}: {schlecht} von {alle.Count} Schuessen starten weiter als 3 cm neben der Muendung oder fliegen anders, als der Lauf zeigt");
        GD.Print($"MUENDUNG gesamt: Abstand m {Werte5(alle.Select(a => a.Abstand))}; ueber dem Schuss m {Werte5(alle.Select(a => a.Quer))}; Winkel Grad {Werte5(alle.Select(a => a.Winkel))}; Schuss unter der Muendung (mehr als 3 cm) {alle.Count(a => a.Quer > 0.03f)}");
        ArkadeEnde.Beenden(GetTree());
    }

    private int _texte, _hinweise, _verdeckt, _blasen, _blasenVerdeckt, _blasenFigur, _pingBilder, _pingDrin;
    private float _pingNah = 99;

    /// <summary><c>--gespeichert</c>: auch eine Probe merkt sich den Fortschritt, und <c>--tafel auswahl</c> zeigt ihn statt eines erfundenen.</summary>
    private bool _gespeichert;

    /// <summary>Die Mitte von Ping und dieser Umkreis (Ohren, Antenne) duerfen keinem Knochen der Figur zu nahe kommen: dazu kommt deren halbe Dicke.</summary>
    private const float PingKugel = 0.34f;

    /// <summary>In allen Proben: keine Blase ueber der Leiste oben links oder ueber Ping, und Ping nie in der Figur, aus keiner Richtung (gemessen im Raum).</summary>
    private void PingUndBlasePruefen()
    {
        if (_anzeige.Blase is { } blase && !_anzeige.Steht)
        {
            _blasen++;
            var leiste = blase.Intersects(_anzeige.Leiste);
            _blasenFigur += blase.Intersects(_anzeige.Frei[^1]) ? 1 : 0;
            var ping = _lauf.PingDa && blase.Intersects(ImBild(_pingOrt, 0.36f, 0.4f, 0.45f));
            if ((leiste || ping) && _blasenVerdeckt++ % 30 == 0)
            {
                GD.Print($"BLASE Fund: ueber {(leiste ? "der Leiste" : "Ping")} (x {_lauf.X:0.0}, Zeit {_lauf.Zeit:0.0}, Spruch {_lauf.SpruchNr}, Blase {blase}, Leiste {_anzeige.Leiste})");
            }
        }
        if (_lauf.PingDa && _figur.Visible)
        {
            _pingBilder++;
            var ab = _figur.AbstandVomKoerper(_pingOrt) - PingKugel;
            _pingNah = Math.Min(_pingNah, ab);
            if (ab < 0 && _pingDrin++ % 30 == 0)
            {
                GD.Print($"PING Fund: {-ab * 100:0} cm in der Figur (x {_lauf.X:0.0}, Zeit {_lauf.Zeit:0.0}, Tempo {_lauf.Vx:0.0}/{_lauf.Vy:0.0}, Blick {_lauf.Blick}, Ping {_pingOrt - _figur.Position})");
            }
        }
    }

    /// <summary>In allen Proben: ueber dem Spiel darf nie eine Taste stehen (Nico 24.12.2026), nur auf Tafeln und in der Pause.</summary>
    private void EinblendungPruefen()
    {
        string[] namen = [.. Steuerung.Lagen.SelectMany(l => l.Aufgaben).Select(a => a.Aufgabe).Distinct()
            .SelectMany(a => new[] { ArkadeGeraet.Art.Tastatur, ArkadeGeraet.Art.Controller }.SelectMany(g => ArkadeEingabe.Zeichen(a, g))).Select(z => z.Text)];
        // vom Titel zaehlt im Bonuslevel nur der Teil vor der Uhr
        var titel = _anzeige.Titelzeile.Split("   ")[0];
        foreach (var t in _anzeige.Eingeblendet.Concat(titel.Length == 0 || LevelTexte.TitelMeintKeineTaste(_kennung, titel) ? [] : [titel]))
        {
            _texte++;
            if (ArkadeBelegung.NenntTaste(t, namen) && _hinweise++ < 5)
            {
                GD.Print($"EINBLENDUNG Fund: „{t}“ (x {_lauf.X:0.0})");
            }
        }
    }

    private readonly Dictionary<string, (Vector3 Soll, int Bilder, int Aussen, int Weg, int Schwebt, float Max)> _teile = [];

    /// <summary>
    /// Weisung ARK-30, fuer alle Bosse mit Schalter oder Klappe: in jedem Bild, auch ausser Sicht, sitzt das Teil am selben Ort seines Koerpers (gemessen
    /// im Raum des Knochens „Body“ bzw. des Koerpers, Soll = erstes Bild), und es ist nie zu sehen, wenn der Koerper es nicht ist. Unabhaengig davon,
    /// wie das Teil befestigt ist; so prueft dieselbe Probe auch den alten Stand (Gegenprobe).
    /// </summary>
    private void TeilePruefen()
    {
        var r = _lauf.Gegner.FindIndex(g => g.IstRiese || g.IstRiesenauge || g.IstKoloss);
        if (r < 0 || _lauf.Gegner[r].Aus)
        {
            return;
        }
        var koerper = _gegner[r].Knoten;
        var bezug = koerper.GlobalTransform;
        if (koerper.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().FirstOrDefault() is { } gerippe && gerippe.FindBone("Body") is var k and >= 0)
        {
            bezug = gerippe.GlobalTransform * gerippe.GetBoneGlobalPose(k);
        }
        foreach (var (name, teil) in new[] { ("Schalter", _knopf), ("Klappe", (Node3D?)_klappe) })
        {
            if (teil is null)
            {
                continue;
            }
            var ort = bezug.AffineInverse() * teil.GlobalPosition;
            (Vector3 Soll, int Bilder, int Aussen, int Weg, int Schwebt, float Max) t = _teile.TryGetValue(name, out var alt) ? alt : (ort, 0, 0, 0, 0, 0f);
            var ab = (bezug * ort).DistanceTo(bezug * t.Soll);
            t = (t.Soll, t.Bilder + 1, t.Aussen + (koerper.Visible ? 0 : 1), t.Weg + (ab > 0.005f ? 1 : 0), t.Schwebt + (teil.IsVisibleInTree() && !koerper.Visible ? 1 : 0), Math.Max(t.Max, ab));
            _teile[name] = t;
        }
    }

    /// <summary><c>--armprobe</c> (mit <c>--schwenk</c>): misst je Bild den Abstand linker Unterarm zu Kopf und Hals (ARK-119) und endet nach einem Schwenk.</summary>
    private bool _armprobe;

    /// <summary>Gegenprobe <c>--haltung-starr</c> (ARK-134): der Oberkoerper lehnt sich beim Zielen nicht mit.</summary>
    private bool _haltungStarr;

    /// <summary>Gegenprobe <c>--haende-alt</c> (ARK-139): Haende und Finger wie bis JR-43.</summary>
    private bool _haendeAlt;

    /// <summary>Gegenprobe <c>--ellenbogen-alt</c> (ARK-143): die Ellenbogen wie vor der Behebung von Handgelenk und Aermel.</summary>
    private bool _ellenbogenAlt;

    /// <summary>Gegenprobe <c>--handgelenk-alt</c> (ARK-143): die Waffe rollt beim Zielen nach unten nicht mit dem Oberkoerper mit.</summary>
    private bool _handgelenkAlt;

    /// <summary><c>--nah-folgen</c> (mit <c>--nah</c>): die Nahkamera laeuft mit der Figur mit (Filme vom Laufen).</summary>
    private bool _nahFolgen;

    private readonly List<float> _armAbstaende = [];
    private bool _armMisst;
    private int _gehoben;
    private readonly List<float> _helmTief = [], _rechtsAbstaende = [], _waffenAbstaende = [], _waffeImKopf = [], _linksImRumpf = [], _linksInWaffe = [], _knickRechts = [], _rechtsInWaffe = [], _linksOberarm = [], _rechtsOberarm = [], _rechtsImRumpf = [], _rumpfGrade = [], _kolbenAbstaende = [], _linksKnick = [], _linksDreh = [], _rechtsDreh = [], _handFehler = [], _schulterFehler = [];
    private readonly List<(float Grad, float Links, float Rechts, float Kolben, float Gelenk, float Polster, float Innen, float Tiefer)> _angelegt = [];
    private readonly List<Handmessung.Hoehe> _hoehen = [];
    private readonly List<float> _anlegen = [];
    private readonly List<(Handform.Hand Links, Handform.Hand Rechts)> _handformen = [];
    private readonly List<Handmessung.Griff> _handGriffe = [], _handGriffeFrei = [];

    private void ArmMessen(Lauf l)
    {
        if (l.WaffeNr < 0 || l.Schritte < 6)
        {
            return;
        }
        if (_schwenkHeben && l.Schritte / 60 != _gehoben)
        {
            _gehoben = l.Schritte / 60;
            _figur.WaffeSenken();
        }
        if (!_armMisst)
        {
            _figur.ArmMessungAn();
            _armMisst = true;
            return;
        }
        var ab = _figur.LetzterArmAbstand;
        if (float.IsNaN(ab))
        {
            return;
        }
        _armAbstaende.Add(ab);
        var helm = _figur.LetztesHelmEindringen;
        _helmTief.Add(helm);
        _rechtsAbstaende.Add(_figur.RechterArmZumKopf);
        _waffenAbstaende.Add(_figur.WaffeZumKopf);
        _waffeImKopf.Add(_figur.WaffeImKopf);
        _knickRechts.Add(_figur.Handgelenk.Rechts.Knick);
        _linksKnick.Add(_figur.Handgelenk.Links.Knick);
        _linksDreh.Add(_figur.Handgelenk.Links.Dreh);
        _rechtsDreh.Add(_figur.Handgelenk.Rechts.Dreh);
        _linksInWaffe.Add(_figur.UnterarmInWaffe.Links);
        _rechtsInWaffe.Add(_figur.UnterarmInWaffe.Rechts);
        _linksOberarm.Add(_figur.WaffeImOberarm.Links);
        _rechtsOberarm.Add(_figur.WaffeImOberarm.Rechts);
        _linksImRumpf.Add(_figur.ArmImRumpf.Links);
        _rechtsImRumpf.Add(_figur.ArmImRumpf.Rechts);
        _rumpfGrade.Add(_figur.Gemessen.Hoehe * 180 / MathF.PI);
        _kolbenAbstaende.Add(_figur.KolbenZurSchulter);
        _schulterFehler.Add(_figur.SchulterNebenRegel);
        _anlegen.Add(_figur.Gemessen.Anlegen);
        // die rechte Hand haelt die Waffe immer; solange die linke noch unterwegs ist, zaehlt nur die rechte
        _handformen.Add(_figur.LetzterGriffFrei ? (_figur.Haendeform.Rechts, _figur.Haendeform.Rechts) : _figur.Haendeform);
        if (_figur.Gemessen.Anlegen >= 0.99f)
        {
            var hoch = _figur.Augenlage;
            _hoehen.Add(new(_figur.Gemessen.Hoehe * 180 / MathF.PI, hoch.UeberVisier * 1000, hoch.UeberLauf * 1000, hoch.Neben * 1000, hoch.KolbenUeberSchulter * 1000, hoch.EllenbogenLinks, hoch.EllenbogenRechts, _figur.ImRueckstoss * 1000, _figur.KopfGesenkt));
            _angelegt.Add((_figur.Gemessen.Hoehe * 180 / MathF.PI, _figur.OberarmSteil.Links, _figur.OberarmSteil.Rechts, _figur.KolbenZurSchulter * 1000, _figur.SchaftZurSchulter * 1000, _figur.WaffeImRumpf * 1000, _figur.KolbenAmGelenk.Innen * 1000, _figur.KolbenAmGelenk.Tiefer * 1000));
        }
        var griffe = _figur.LetzterGriffFrei ? _handGriffeFrei : _handGriffe;
        if (_figur.LetzterGriff is { } griff && !griffe.Contains(griff))
        {
            griffe.Add(griff);
        }
        _handFehler.Add(Math.Max(_figur.HandAmZiel.Links, _figur.HandAmZiel.Rechts));
        var (kopf, brust, huefte) = _figur.LetzteLage;
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"ARM {l.Schritte * Lauf.Dt:0.000} Ziel {l.Zielhoehe() * 180 / MathF.PI:0} Grad Abstand {ab * 1000:0.0} mm rechts {_figur.RechterArmZumKopf * 1000:0.0} Waffe {_figur.WaffeZumKopf * 1000:0.0} mm Kolben {_figur.KolbenZurSchulter * 1000:0.0} mm Helm {helm * 1000:0.0} mm Rumpf {_figur.ArmImRumpf.Links * 1000:0.0} {_figur.ArmImRumpf.Rechts * 1000:0.0} mm UW {_figur.UnterarmInWaffe.Links * 1000:0.0} {_figur.UnterarmInWaffe.Rechts * 1000:0.0} mm Gelenk {_figur.Handgelenk.Links.Dreh:0} {_figur.Handgelenk.Links.Knick:0} {_figur.Handgelenk.Rechts.Dreh:0} {_figur.Handgelenk.Rechts.Knick:0} Zielt {_figur.Gemessen.Anlegen:0.00} Tempo {Math.Abs(l.Vx):0.00} Boden {(l.AmBoden ? 1 : 0)} Oberarm {_figur.WaffeImOberarm.Links * 1000:0.0} {_figur.WaffeImOberarm.Rechts * 1000:0.0} mm OA {_figur.OberarmSteil.Links:0} {_figur.OberarmSteil.Rechts:0} Schaft {_figur.SchaftZurSchulter * 1000:0} Polster {_figur.WaffeImRumpf * 1000:0.0} ImKopf {_figur.WaffeImKopf * 1000:0.0} Neben {_figur.Augenlage.Neben * 1000:0} Arme {_figur.Augenlage.EllenbogenLinks:0} {_figur.Augenlage.EllenbogenRechts:0} Tut {(l.Rutscht ? "rutscht" : l.Stampft ? "stampft" : l.Haftet ? "haftet" : "frei")} Kopf {kopf.X:0.000} {kopf.Y:0.000} {kopf.Z:0.000} Brust {brust.X:0.000} {brust.Y:0.000} {brust.Z:0.000} Huefte {huefte.X:0.000} {huefte.Y:0.000} {huefte.Z:0.000} HandZiel {_figur.HandAmZiel.Links * 1000:0.0} {_figur.HandAmZiel.Rechts * 1000:0.0} mm ZL {V(_figur.ZielLinksHier.Ziel)} HL {V(_figur.ZielLinksHier.Hand)} SL {V(_figur.ZielLinksHier.Schulter)} ZR {V(_figur.ZielLinksHier.ZielRechts)}"));
        static string V(Vector3 v) => string.Create(CultureInfo.InvariantCulture, $"{v.X:0.000} {v.Y:0.000} {v.Z:0.000}");
        if (l.Schritte * Lauf.Dt > 8.1f)
        {
            var a = _armAbstaende;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"ARMPROBE {a.Count} Bilder, kleinster {a.Min() * 1000:0.0} mm, Mittel {a.Average() * 1000:0.0} mm, unter 30 mm {a.Count(x => x < 0.03f)}, unter 50 mm {a.Count(x => x < 0.05f)}, unter 70 mm {a.Count(x => x < 0.07f)}; Unterarm im Helm (ueber 0,5 mm) in {_helmTief.Count(x => x > 0.0005f)} Bildern, tiefste {_helmTief.Max() * 1000:0.0} mm; rechter Unterarm kleinster {_rechtsAbstaende.Min() * 1000:0.0} mm, unter 30 mm {_rechtsAbstaende.Count(x => x < 0.03f)}; Waffe zum Kopf kleinster {_waffenAbstaende.Min() * 1000:0.0} mm, im Kopf {_waffeImKopf.Count(x => x > 0)} bis {_waffeImKopf.Max() * 1000:0.0} mm; Kolben zur Schulter Mittel {_kolbenAbstaende.Average() * 1000:0.0} mm, hoechstens {_kolbenAbstaende.Max() * 1000:0.0} mm; Hand neben dem Griff hoechstens {_handFehler.Max() * 1000:0.0} mm"));
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"SCHULTER {(_schulterFehler.Max() < 0.005f ? "gut" : "FEHLER")}: Rueckengelenke hoechstens {_schulterFehler.Max() * 1000:0.0} mm neben der Regel"));
            GD.Print(Handmessung.Bericht(l.WaffeNr, _handGriffe));
            GD.Print(Handmessung.BerichtFrei(l.WaffeNr, _handGriffeFrei));
            GD.Print(Handmessung.BerichtUm(l.WaffeNr, _handGriffe, _handGriffeFrei));
            string Rumpf(List<float> tief) => string.Create(CultureInfo.InvariantCulture, $"in {tief.Count(x => x * 1000 > Handmessung.Eingedrueckt)} von {tief.Count} Bildern, tiefste {tief.Max() * 1000:0.0} mm bei {_rumpfGrade[tief.IndexOf(tief.Max())]:0} Grad{(tief.Max() > 0 ? $", zu {_anlegen[tief.IndexOf(tief.Max())] * 100:0} Prozent angelegt" : "")}");
            GD.Print($"RUMPF {(_linksImRumpf.Concat(_rechtsImRumpf).Max() * 1000 <= Handmessung.Eingedrueckt ? "gut" : "FEHLER")}: Unterarm oder Hand steckt im Oberkoerper (ueber 8 mm), links {Rumpf(_linksImRumpf)}; rechts {Rumpf(_rechtsImRumpf)}");
            string Arm(List<float> tief) => string.Create(CultureInfo.InvariantCulture, $"in {tief.Count(x => x * 1000 > Handmessung.ArmFrei)} von {tief.Count} Bildern, tiefste {tief.Max() * 1000:0.0} mm bei {_rumpfGrade[tief.IndexOf(tief.Max())]:0} Grad{(tief.Max() > 0 ? $", zu {_anlegen[tief.IndexOf(tief.Max())] * 100:0} Prozent angelegt" : "")}");
            GD.Print($"UNTERARM {(_linksInWaffe.Concat(_rechtsInWaffe).Max() * 1000 <= Handmessung.ArmFrei ? "gut" : "FEHLER")}: Unterarm und Waffe stecken ineinander (ueber 0,5 mm), links {Arm(_linksInWaffe)}; rechts {Arm(_rechtsInWaffe)}");
            GD.Print($"OBERARM {(_linksOberarm.Concat(_rechtsOberarm).Max() * 1000 <= Handmessung.ArmFrei ? "gut" : "FEHLER")}: Waffe steckt im Oberarm (ueber 0,5 mm), links {Arm(_linksOberarm)}; rechts {Arm(_rechtsOberarm)}");
            Haltungsbericht(_werte.Waffen[l.WaffeNr].Stuetze is not null, l.WaffeNr == 1);
            GD.Print(Handmessung.BerichtHoehe(_werte.Waffen[l.WaffeNr].Stuetze is not null, _figur.Anzug, _hoehen));
            GD.Print(Handmessung.BerichtKopf(_waffeImKopf, _anlegen));
            GD.Print(Handform.Bericht(_handformen));
            GD.Print(Handform.BerichtGroesse(_werte.Waffen[l.WaffeNr].Stuetze is not null, _figur.Groessen.Hand, _figur.Groessen.Lang, _figur.Groessen.Hoch));
            GD.Print(Handmessung.BerichtGelenk(_linksDreh, _linksKnick, _rechtsDreh, _knickRechts, _rumpfGrade));
            _armprobe = false;
            ArkadeEnde.Beenden(GetTree());
        }
    }

    /// <summary>ARK-145: der Ellenbogen haengt unter der Schulter, der Schaft liegt in der Schultertasche.</summary>
    private void Haltungsbericht(bool lang, bool schrot)
    {
        if (_angelegt.Count == 0)
        {
            GD.Print("ELLENBOGEN FEHLER: nie angelegt");
            return;
        }
        var oben = _angelegt.Where(a => !lang && a.Grad > Handmessung.Hoch).ToList();
        var normal = _angelegt.Where(a => lang || a.Grad <= Handmessung.Hoch).ToList();
        var (grenzeL, grenzeR) = lang ? (Handmessung.OberarmLinks, Handmessung.OberarmRechts) : (Handmessung.OberarmPistole, Handmessung.OberarmPistole);
        var schlecht = normal.Count(a => a.Links > grenzeL || a.Rechts > grenzeR) + oben.Count(a => Math.Max(a.Links, a.Rechts) > Handmessung.OberarmPistoleHoch);
        string Hoechster(string wo, List<(float Grad, float Links, float Rechts, float Kolben, float Gelenk, float Polster, float Innen, float Tiefer)> z, float l, float r) => z.Count == 0 ? "" : string.Create(CultureInfo.InvariantCulture, $"; {wo} links {z.MaxBy(a => a.Links).Links:0} (Grenze {l:0}) bei {z.MaxBy(a => a.Links).Grad:0} Grad, rechts {z.MaxBy(a => a.Rechts).Rechts:0} (Grenze {r:0}) bei {z.MaxBy(a => a.Rechts).Grad:0} Grad");
        GD.Print($"ELLENBOGEN {(schlecht == 0 ? "gut" : "FEHLER")}: in {schlecht} von {_angelegt.Count} Bildern zu hoch, Oberarm ueber der Waagrechten (negativ = Ellenbogen unter der Schulter){Hoechster("hoechstens", normal, grenzeL, grenzeR)}{Hoechster("steil nach oben", oben, Handmessung.OberarmPistoleHoch, Handmessung.OberarmPistoleHoch)}");
        var schaft = _angelegt.Where(a => lang && a.Grad > Handmessung.SchaftBis).ToList();
        if (schaft.Count > 0)
        {
            var neben = schaft.Count(a => a.Kolben > Handmessung.KolbenAnliegt || a.Gelenk > Handmessung.KolbenGelenk || a.Polster > Handmessung.KolbenPolster);
            var (haut, gelenk, tief) = (schaft.MaxBy(a => a.Kolben), schaft.MaxBy(a => a.Gelenk), schaft.MaxBy(a => a.Polster));
            var (nachInnen, aussen, tiefer) = (schaft.MaxBy(a => a.Innen), schaft.MinBy(a => a.Innen), schaft.Where(a => a.Grad is > Handmessung.KolbenTieferAb and < Handmessung.KolbenTieferBis).DefaultIfEmpty().MaxBy(a => a.Tiefer));
            var innen = schrot ? Handmessung.KolbenInnenSchrot : Handmessung.KolbenInnen;
            var platz = schaft.Count(a => a.Innen > innen || -a.Innen > Handmessung.KolbenAussen || (schrot && a.Grad is > Handmessung.KolbenTieferAb and < Handmessung.KolbenTieferBis && a.Tiefer > Handmessung.KolbenTiefer));
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"KOLBENPLATZ {(platz == 0 ? "gut" : "FEHLER")}: in {platz} von {schaft.Count} Bildern neben der Schultertasche; vom Gelenk hoechstens {nachInnen.Innen:0} mm zur Brust bei {nachInnen.Grad:0} Grad (Grenze {innen}), {-aussen.Innen:0} mm nach aussen bei {aussen.Grad:0} Grad (Grenze {Handmessung.KolbenAussen}), {tiefer.Tiefer:0} mm darunter bei {tiefer.Grad:0} Grad{(schrot ? $" (Grenze {Handmessung.KolbenTiefer})" : "")}"));
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"SCHAFT {(neben == 0 ? "gut" : "FEHLER")}: in {neben} von {schaft.Count} Bildern nicht in der Schultertasche; Kolben hoechstens {haut.Kolben:0.0} mm vor der Schulter bei {haut.Grad:0} Grad (Grenze {Handmessung.KolbenAnliegt}), {gelenk.Gelenk:0} mm vom Schultergelenk bei {gelenk.Grad:0} Grad (Grenze {Handmessung.KolbenGelenk}), {tief.Polster:0.0} mm im Polster bei {tief.Grad:0} Grad (Grenze {Handmessung.KolbenPolster})"));
        }
    }

    private void ProbeEnde()
    {
        RieseformEnde();
        foreach (var (name, t) in _teile)
        {
            GD.Print($"TEIL {name} {(t.Weg == 0 && t.Schwebt == 0 ? "gut" : "FEHLER")}: {t.Bilder} Bilder mit Boss, davon {t.Aussen} ausser Sicht; in {t.Weg} Bildern nicht am Koerper (groesster Abstand {t.Max * 100:0.0} cm), in {t.Schwebt} sichtbar ohne Koerper");
        }
        GD.Print($"BLASE {(_blasenVerdeckt == 0 ? "gut" : "FEHLER")}: in {_blasenVerdeckt} von {_blasen} Bildern mit Sprechblase verdeckt sie die Leiste oben links oder Ping, in {_blasenFigur} die Figur");
        GD.Print($"PING {(_pingDrin == 0 ? "gut" : "FEHLER")}: in {_pingDrin} von {_pingBilder} Bildern steckt er in der Figur, kleinster Abstand {_pingNah * 100:0} cm");
        GD.Print($"SPRUCHTAFEL {(_verdeckt == 0 ? "gut" : "FEHLER")}: in {_verdeckt} Bildern hoeher als ein Viertel des Bildes");
        GD.Print($"EINBLENDUNG {(_hinweise == 0 && _texte > 0 ? "gut" : "FEHLER")}: {_texte} Texte ueber dem Spiel gelesen, {_hinweise} nennen eine Taste");
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>Spielzeit; steht das Spiel, weil eine Tafel offen oder das Level geschafft ist, die Zeit danach.</summary>
    private float BildZeit => _tafelProbe.Length > 0 ? _zeit : _ende >= EndeTafel ? float.MaxValue : _lauf.Zeit + Math.Max(0, _ende);

    private void ProbeBild()
    {
        if (Probe)
        {
            EinblendungPruefen();
            PingUndBlasePruefen();
            TeilePruefen();
            RieseformPruefen();
            FormenZeigen();
            if (_trefferprobe && _ende >= EndeWarten)
            {
                _trefferprobe = false;
                ProbeEnde();
                return;
            }
            _verdeckt += _anzeige.SpruchHoehe > 0.25f ? 1 : 0;
        }
        if (_messen)
        {
            var v = GetViewport();
            int Zahl(Viewport.RenderInfoType art, Viewport.RenderInfo was) => v.GetRenderInfo(art, was);
            // die Grenzen gelten fuer das ganze Bild: Welt und Anzeige zusammen
            var (d, welt) = (Zahl(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.PrimitivesInFrame), Zahl(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.DrawCallsInFrame));
            var anzeige = Zahl(Viewport.RenderInfoType.Canvas, Viewport.RenderInfo.DrawCallsInFrame);
            d += Zahl(Viewport.RenderInfoType.Canvas, Viewport.RenderInfo.PrimitivesInFrame);
            // im Spiel und mit offener Tafel getrennt, sonst verdeckt die groessere Zahl die andere
            var hoechst = _anzeige.InTafel || _anzeige.InPause ? _hoechstTafel : _hoechstSpiel;
            if (d > hoechst[0] || welt + anzeige > hoechst[1])
            {
                (hoechst[0], hoechst[1]) = (Math.Max(d, hoechst[0]), Math.Max(welt + anzeige, hoechst[1]));
                GD.Print($"MESSUNG {(hoechst == _hoechstTafel ? "Tafel " : "")}x {_lauf.X:0} Dreiecke {d} Aufrufe {welt + anzeige} (Welt {welt}, Anzeige {anzeige}) (hoechstens {hoechst[0]} / {hoechst[1]})");
                GD.Print($"  Welt: {Sichtbares(v)}");
            }
        }
        if (_bilder.Length > 0 && _bildZeiten.Count > 0)
        {
            // der Weg bis zum naechsten Bild grob, damit die Probe ohne Grafikchip nicht Minuten dauert
            GetViewport().Scaling3DScale = _bildZeiten.Peek() - BildZeit > 0.3f ? 0.25f : 1;
        }
        if (_bilder.Length > 0 && (_bildZeiten.Count == 0 || BildZeit >= _bildZeiten.Peek()))
        {
            if (_bildZeiten.Count == 0)
            {
                _bilder = "";
                ProbeEnde();
                return;
            }
            var s = _bildZeiten.Dequeue();
            GetViewport().GetTexture().GetImage().SavePng($"{_bilder}/{_bildNr++:00}.png");
            GD.Print($"BILD {_bildNr - 1} bei {s} s, x {_lauf.X:0.0}, Herzen {_lauf.Herzen}, Ping {_lauf.PingLadung:0.0}");
        }
    }

    /// <summary>Welche Netze die Aufrufe der Welt ausmachen: Name, bei mehreren Farbflaechen deren Zahl (jede ist ein Aufruf); fuer <c>--messen</c>.</summary>
    private static string Sichtbares(Viewport v)
    {
        var rand = v.GetCamera3D().GetFrustum();
        // GetAabb eines Stapels rechnet CustomAabb nicht ein, eine leere gilt als ueberall
        bool ImBild(GeometryInstance3D g) => g.CustomAabb.Size != Vector3.Zero || !rand.Any(e => Enumerable.Range(0, 8).All(i => e.DistanceTo(g.GlobalTransform * g.GetAabb().GetEndpoint(i)) > 0));
        return string.Join(", ", v.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>().Where(g => g.IsVisibleInTree() && ImBild(g))
            .Select(g => (g.Name, Zahl: g is MeshInstance3D { Mesh: { } n } ? n.GetSurfaceCount() : g is MultiMeshInstance3D { Multimesh: { VisibleInstanceCount: not 0, Mesh: { } n2 } } ? n2.GetSurfaceCount() : 0,
                Netz: g is MultiMeshInstance3D { Multimesh.Mesh: { } n3 } ? n3.ResourceName : ""))
            .Where(t => t.Zahl > 0).Select(t => $"{t.Name}{(t.Netz.Length > 0 ? "=" + t.Netz : "")}{(t.Zahl > 1 ? $" x{t.Zahl}" : "")}"));
    }

    /// <summary>Echte Ereignisse durch Godots Eingabe schicken (nicht nur Aktionen setzen) und sehen, was die Figur tut.</summary>
    private async void Eingabeprobe()
    {
        async Task Warten(double s)
        {
            await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
            // auf einem langsamen Rechner kommt die Eingabe sonst erst nach der Pruefung an
            for (var i = 0; i < 3; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
        void Pruefen(string was, bool gut) => GD.Print($"EINGABE {(gut ? "gut" : "FEHLER")}: {was} (x {_lauf.X:0.0}, y {_lauf.Y:0.0})");
        // der linke Stick auf dem Bildschirm: aufsetzen und zur Seite ziehen
        void Laufstick(bool an)
        {
            var (mitte, r) = _anzeige.StickOrt(false);
            ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = 0, Pressed = an, Position = mitte });
            if (an)
            {
                ArkadeFesthalten.Senden(new InputEventScreenDrag { Index = 0, Position = mitte + new Vector2(r, 0), Relative = new(r, 0) });
            }
        }
        async Task Weg(string womit, Action<bool> rechts, Action<bool> springen, Action<bool> schiessen, Action<bool> handeln, Action<bool> wechseln)
        {
            var halten = womit != "Finger";
            _einstellung = _einstellung with { Halten = halten };
            const float start = 1;
            _lauf.X = start;
            rechts(true);
            await Warten(0.4);
            Pruefen(womit + ": laufen", _lauf.X > start + 1);
            springen(true);
            await Warten(0.2);
            Pruefen(womit + ": laufen und springen zugleich", _lauf.Y > 0.5f && _lauf.Vx > 3);
            springen(false);
            rechts(false);
            await Warten(0.8);
            Pruefen(womit + ": losgelassen steht die Figur", Math.Abs(_lauf.Vx) < 0.01f && _lauf.AmBoden);
            // vor einem Pult und solange jemand spricht, ruht das Feuer absichtlich
            _lauf.X = start;
            for (var i = 0; i < 600 && _lauf.SpruchNr >= 0; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            schiessen(true);
            // die Schuesse zaehlen, nicht nachsehen: vor einer Wand lebt einer kuerzer als ein Bild
            var vorher = _abgefeuert;
            for (var i = 0; i < 60; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            var geschossen = _abgefeuert > vorher;
            Pruefen(womit + ": Schießen schießt", geschossen);
            schiessen(false);
            await Warten(0.1);
            Pruefen(womit + (halten ? ": losgelassen hört das Schießen auf" : ": einmal antippen schießt dauerhaft"), _dauerfeuer != halten);
            if (!halten)
            {
                schiessen(true);
                await Warten(0.1);
                schiessen(false);
                await Warten(0.1);
                Pruefen(womit + ": noch einmal antippen hört auf", !_dauerfeuer);
            }
            var waffe = _lauf.WaffeNr;
            wechseln(true);
            await Warten(0.1);
            wechseln(false);
            await Warten(0.1);
            Pruefen(womit + ": Waffe wechseln", _lauf.WaffeNr != waffe);
            // mit und ohne --rutschen: ohne kann die Figur beides noch nicht, dort ist es die Gegenprobe
            async Task<bool> Sehen(Func<bool> was)
            {
                handeln(true);
                var gesehen = false;
                for (var i = 0; i < 6; i++)
                {
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    gesehen |= was();
                }
                handeln(false);
                return gesehen;
            }
            // am Pult schaltet die Aktion ein statt zu rutschen: hier geht es nur ums Rutschen, das Pult gilt als bedient
            for (var i = 0; i < _level.Dinge.Count; i++)
            {
                _lauf.DingFertig[i] |= _level.Dinge[i].Art == "pult";
            }
            _lauf.X = start;
            rechts(true);
            await Warten(0.3);
            var (rutscht, soll) = (await Sehen(() => _lauf.Rutscht), _level.Rutschen);
            rechts(false);
            Pruefen(womit + (soll ? ": Aktion beim Laufen rutscht" : ": Level ohne Rutschen, Aktion rutscht noch nicht"), rutscht == soll);
            await Warten(1);
            springen(true);
            await Warten(0.15);
            (var stampft, soll) = (await Sehen(() => _lauf.Stampft || _lauf.Haftet), _level.Stampfen);
            springen(false);
            Pruefen(womit + (soll ? ": Aktion in der Luft stampft" : ": Level ohne Stampfen, Aktion stampft noch nicht"), stampft == soll);
            await Warten(0.6);
        }
        void Taste(Key k, bool an) => ArkadeFesthalten.Senden(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = an });
        void Achse(JoyAxis a, float w) => ArkadeFesthalten.Senden(new InputEventJoypadMotion { Axis = a, AxisValue = w });
        void Knopf(JoyButton b, bool an) => ArkadeFesthalten.Senden(new InputEventJoypadButton { ButtonIndex = b, Pressed = an });
        void Finger(int nr, string aktion, bool an) => ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = nr, Pressed = an, Position = _anzeige.Ort(aktion) });
        // braucht ein Fenster: der Zeiger wird wirklich bewegt (WarpMouse), die Knoepfe kommen als Ereignisse
        async Task Mausprobe()
        {
            var groesse = GetViewport().GetVisibleRect().Size;
            void Maus(MouseButton b, bool an) => ArkadeFesthalten.Senden(new InputEventMouseButton { ButtonIndex = b, Pressed = an, Position = GetViewport().GetMousePosition(), GlobalPosition = GetViewport().GetMousePosition() });
            async Task<float> Zielen(float x, float y)
            {
                Input.WarpMouse(new(groesse.X * x, groesse.Y * y));
                await Warten(0.3);
                return _lauf.Zielwinkel() * 180 / MathF.PI;
            }
            async Task<bool> Klick()
            {
                await Warten(1.5);
                Maus(MouseButton.Left, true);
                var geschossen = false;
                for (var i = 0; i < 40; i++)
                {
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    geschossen |= _lauf.Schuesse.Count > 0;
                }
                Maus(MouseButton.Left, false);
                await Warten(0.1);
                return geschossen;
            }
            _einstellung = _einstellung with { Halten = true };
            _lauf.X = 1;
            await Zielen(0.6f, 0.6f);
            var (hoch, tief) = (await Zielen(0.8f, 0.1f), await Zielen(0.8f, 0.98f));
            Pruefen($"Maus: Zeiger oben und unten ergibt verschiedene Richtungen ({hoch:0} und {tief:0} Grad), Fadenkreuz an", hoch > 15 && tief < hoch - 15 && _kreuz.An);
            await Zielen(0.1f, 0.5f);
            Pruefen("Maus: Zeiger links, die Figur dreht sich um", _lauf.Blick < 0);
            Pruefen("Maus: linke Taste schießt", await Klick());
            var waffe = _lauf.WaffeNr;
            Maus(MouseButton.WheelUp, true);
            Maus(MouseButton.WheelUp, false);
            await Warten(0.3);
            Pruefen("Maus: Rad wechselt die Waffe", _lauf.WaffeNr != waffe);
            waffe = _lauf.WaffeNr;
            Maus(MouseButton.Right, true);
            await Warten(0.2);
            Maus(MouseButton.Right, false);
            await Warten(0.2);
            Pruefen("Maus: rechte Taste wechselt die Waffe", _lauf.WaffeNr != waffe);
            // Gegenprobe: ohne die Belegung darf derselbe Klick nichts tun, sonst prueft diese Probe nichts
            var maus = InputMap.ActionGetEvents(ArkadeBelegung.Schiessen).Where(e => e is InputEventMouseButton).ToList();
            maus.ForEach(e => InputMap.ActionEraseEvent(ArkadeBelegung.Schiessen, e));
            Pruefen("Maus, Gegenprobe: ohne Belegung schießt der Klick nicht", maus.Count > 0 && !await Klick());
            maus.ForEach(e => InputMap.ActionAddEvent(ArkadeBelegung.Schiessen, e));
        }
        await Warten(0.5);
        // jede Taste nur eine Aufgabe je Lage, gelesen aus der echten Belegung; die Gegenprobe legt F zusaetzlich aufs Schießen
        var doppelt = Steuerung.Doppelt(ArkadeEingabe.Womit);
        Pruefen($"Belegung: keine Taste doppelt {string.Join("; ", doppelt)}", doppelt.Count == 0);
        var zuviel = new InputEventKey { Keycode = Key.F, Device = -1 };
        InputMap.ActionAddEvent(ArkadeBelegung.Schiessen, zuviel);
        doppelt = Steuerung.Doppelt(ArkadeEingabe.Womit);
        Pruefen($"Belegung, Gegenprobe: F doppelt wird gefunden ({doppelt.FirstOrDefault()})", doppelt.Count == 3);
        InputMap.ActionEraseEvent(ArkadeBelegung.Schiessen, zuviel);
        // Belegung je Spiel: Umschalt bleibt stehen; Kraefte und Waffe liegen beide auf K, bis ein Spiel eine Taste aendert
        List<string> BeideAufK() => ArkadeBelegung.Doppelt([("Kraefte", ArkadeEingabe.Womit(ArkadeBelegung.Kraefte)), ("Waffe", ArkadeEingabe.Womit(ArkadeBelegung.Waffe))]);
        Taste(Key.Shift, true);
        await Warten(0.05);
        var steht = Input.IsActionPressed(ArkadeBelegung.Stehen);
        Taste(Key.Shift, false);
        await Warten(0.05);
        Pruefen("Belegung: Umschalt loest stehen bleiben aus und laesst los", steht && !Input.IsActionPressed(ArkadeBelegung.Stehen));
        var vorherK = BeideAufK().Count;
        ArkadeEingabe.Taste(ArkadeBelegung.Kraefte, "C");
        Pruefen("Belegung: eine Taste laesst sich je Spiel aendern, der Zusammenstoß auf K ist dann weg", vorherK == 1 && BeideAufK().Count == 0);
        // Gegenprobe: der alte Hinweis am Pult, wieder eingeblendet, muss auffallen
        _anzeige.Titel("F: Licht einschalten");
        // sofort lesen: im Bonuslevel schreibt die Uhr den Titel im naechsten Bild neu
        EinblendungPruefen();
        Pruefen("Einblendung, Gegenprobe: ein Tastenhinweis über dem Spiel fällt auf", _hinweise > 0);
        _hinweise = 0;
        _anzeige.Titel("5-Bonus Drücke Start");
        EinblendungPruefen();
        Pruefen("Einblendung, Gegenprobe: auch ein Titel mit „Drücke Start“ fällt auf", _hinweise > 0);
        _anzeige.Titel(_level.Name);
        await Warten(0.1);
        _hinweise = 0;
        await Weg("Tastatur", an => Taste(Key.D, an), an => Taste(Key.Space, an), an => Taste(Key.J, an), an => Taste(Key.F, an), an => Taste(Key.K, an));
        // seit ARK-80 zaehlt eine Achse erst, wenn ein echter Controller sie aus der Ruhe bewegt
        ArkadeEingabe.EchtesGamepadFuerProbe = _ => true;
        foreach (var a in new[] { JoyAxis.LeftX, JoyAxis.TriggerRight })
        {
            Achse(a, 0);
        }
        await Warten(0.1);
        await Weg("Controller", an => Achse(JoyAxis.LeftX, an ? 1 : 0), an => Knopf(JoyButton.A, an), an => Achse(JoyAxis.TriggerRight, an ? 1 : 0), an => Knopf(JoyButton.X, an), an => Knopf(JoyButton.RightShoulder, an));
        // wer zuletzt dran war, zielt: die Maus auch in winzigen Schritten, wie sie bei vielen Bildern je Sekunde ankommen
        async Task Mausschritte(int zahl)
        {
            for (var i = 0; i < zahl; i++)
            {
                ArkadeFesthalten.Senden(new InputEventMouseMotion { Relative = new(1, 0), Position = GetViewport().GetMousePosition() + Vector2.Right });
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
        Pruefen("Gerät: nach dem Controller zielt die Maus nicht", !Geraet.Maus && Geraet.Jetzt == ArkadeGeraet.Art.Controller);
        await Mausschritte(2);
        Pruefen("Gerät, Gegenprobe: zwei Bildpunkte Zittern sind noch keine Maus", !Geraet.Maus);
        await Mausschritte(6);
        Pruefen("Gerät: Maus langsam bewegt (ein Bildpunkt je Bild), sie zielt trotz Controller", Geraet.Maus && Geraet.Jetzt == ArkadeGeraet.Art.Tastatur);
        Achse(JoyAxis.LeftX, 0.8f);
        await Warten(0.1);
        Pruefen("Gerät: Stick bewegt, der Controller zielt wieder", !Geraet.Maus && Geraet.Jetzt == ArkadeGeraet.Art.Controller);
        Achse(JoyAxis.LeftX, 0);
        await Warten(0.3);
        if (!Kontext.Touch && DisplayServer.GetName() != "headless")
        {
            await Mausprobe();
        }
        if (Kontext.Touch)
        {
            // der Controller war zuletzt dran: die erste Beruehrung bringt Sticks und Knoepfe
            ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = 5, Pressed = true, Position = new(300, 60) });
            ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = 5, Pressed = false, Position = new(300, 60) });
            await Warten(0.2);
            await Weg("Finger", Laufstick, an => Finger(1, ArkadeBelegung.Springen, an), an => Finger(2, ArkadeBelegung.Schiessen, an),
                an => Finger(3, _level.Rutschen ? ArkadeBelegung.Handeln : ArkadeBelegung.Springen, an), an => Finger(4, ArkadeBelegung.Waffe, an));
            Laufstick(true);
            await Warten(0.2);
            Finger(3, ArkadeBelegung.Pause, true);
            Finger(3, ArkadeBelegung.Pause, false);
            await Warten(0.2);
            Pruefen("Finger: Pause öffnet, Laufen ist losgelassen", _anzeige.InPause && ArkadeEingabe.Richtung() == Vector2.Zero);
            Laufstick(false);
            _anzeige.EmitSignal(Anzeige.SignalName.Weiter);
            await Warten(0.3);
        }
        var vorher = _kennung;
        var anderes = _reihe.Alle.First(k => k != vorher);
        _anzeige.EmitSignal(Anzeige.SignalName.Gewaehlt, anderes);
        await Warten(0.5);
        Pruefen("Auswahl wechselt das Level", _kennung == anderes && _level.Name == _alle[anderes].Name && !_anzeige.Steht && _lauf.Zeit > 0.1f);
        Knopf(JoyButton.Start, true);
        Knopf(JoyButton.Start, false);
        await Warten(0.2);
        Pruefen("Controller: Start öffnet die Pause", _anzeige.InPause);
        Knopf(JoyButton.A, true);
        await Warten(0.1);
        Knopf(JoyButton.A, false);
        await Warten(0.3);
        Pruefen("Controller: A wählt Weiterspielen, ohne zu springen", !_anzeige.InPause && _lauf.AmBoden);
        ProbeEnde();
    }
}
