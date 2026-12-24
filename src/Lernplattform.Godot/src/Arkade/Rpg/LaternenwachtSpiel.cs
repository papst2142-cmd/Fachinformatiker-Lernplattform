using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Rpg;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Arkade-Prototyp „Laternenwacht“ (Weisung ARK-1, Konzept Schritt 3): ein Raum der Klosterruine mit dem Weg des Totenbeschwoerers. Setzt
/// Regeln (<see cref="RpgWelt"/>), Bild, Eingabe, Anzeige und Ton zusammen. Grafikstufe niedrig zeigt dieselbe 3D-Szene klein berechnet
/// als Pixel-Optik, sonst volles 3D; in der Pause laesst sich das umschalten.
/// Angaben nur zum Pruefen: <c>--rpg-probe</c> (automatischer Spieler), <c>--rpg-startzahl n</c>, <c>--rpg-bilder ordner s1,s2,…</c>
/// (Bilder nach Spielsekunden, danach Ende), <c>--rpg-tafel beginn|pause|ende</c>, <c>--rpg-controller</c> (Tafel wie mit Controller), <c>--rpg-nah 0.5</c> (Kamera naeher), <c>--rpg-rundum</c> (Laterne nah aus vier Richtungen),
/// <c>--rpg-eingabeprobe</c>, <c>--rpg-zaehlen</c> (hoechste Zeichenlast der ganzen Runde, danach Ende),
/// <c>--rpg-messen [ohne-bild]</c> (Faust, Durchdringung, Blick ins Leere ueber die ganze Runde), <c>--rpg-ohne-seelen</c> (automatischer
/// Spieler ohne Seelen), Gegenproben <c>--rpg-ohne-faust</c>, <c>--rpg-ohne-abstand</c> und <c>--rpg-ohne-ausweichen</c> (Laterne).
/// </summary>
public sealed partial class LaternenwachtSpiel : ArkadeSpiel
{
    /// <summary>Zeilen der Pixel-Optik.</summary>
    private const int PixelZeilen = 270;

    private string _ordner = "";
    private Dictionary<string, string> _texte = [];
    private RpgZahlen _zahlen = null!;
    private RpgRaum _raum = null!;
    private RpgWege _wege = null!;
    private RpgWelt _welt = null!;
    private RpgBuehne _buehne = null!;
    private RpgAnzeige _anzeige = null!;
    private RpgTafel _tafel = null!;
    private RpgSteuerung _steuerung = null!;
    private RpgTon _ton = null!;
    private RpgProbespieler? _probe;
    private SubViewportContainer _rahmen = null!;
    private SubViewport _bild = null!;
    private ShaderMaterial _raster = null!;
    private bool _laeuft, _pixel, _ende;
    private float _rest, _nachEnde;
    private int _startzahl;

    private string T(string name) => _texte.TryGetValue(name, out var t) ? t : name;

    protected override void Beginnen()
    {
        _ordner = $"res://arkade/{Kontext.Kennung}/";
        _texte = JsonSerializer.Deserialize<Dictionary<string, string>>(Datei("daten/texte.json"))!;
        _zahlen = RpgZahlen.Lesen(Datei("daten/zahlen.json"));
        _raum = RpgRaum.Lesen(Datei("daten/raum_kreuzgang.json"));
        _wege = new RpgWege(_raum);
        _startzahl = int.TryParse(Angabe("--rpg-startzahl"), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : (int)(Time.GetUnixTimeFromSystem() % 100000);
        if (Hat("--rpg-probe")) { _probe = new RpgProbespieler(_wege) { NutztSeelen = !Hat("--rpg-ohne-seelen") }; }

        // hinter dem Streifen der Anzeige, solange sie im Startfenster noch fehlt; sonst schiene dort Godots Grau durch
        var grund = new ColorRect { Color = new Color(0.055f, 0.045f, 0.085f), MouseFilter = Control.MouseFilterEnum.Ignore };
        grund.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(grund);
        _rahmen = new SubViewportContainer { Stretch = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        _rahmen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_rahmen);
        _bild = new SubViewport { OwnWorld3D = true, HandleInputLocally = false, AudioListenerEnable3D = false };
        _rahmen.AddChild(_bild);
        _raster = new ShaderMaterial { Shader = GD.Load<Shader>(_ordner + "grafik/pixel.gdshader") };

        _steuerung = new RpgSteuerung();
        AddChild(_steuerung);
        _steuerung.Beginnen(Geraet, Kontext.Touch);
        ArkadeEingabe.FingerNamen(Fingernamen());
        Geraet.Gewechselt += TafelWaehlen;
        _ton = new RpgTon();
        AddChild(_ton);
        _ton.Beginnen(_ordner, Kontext.Ton, Kontext.Musik);

        _welt = new RpgWelt(_zahlen, _raum, _wege, _startzahl);
        var ebene = new CanvasLayer { Layer = 5 };
        AddChild(ebene);
        var (normal, fett) = (SchriftLaden("Roboto-Regular"), SchriftLaden("Roboto-Bold"));
        _anzeige = new RpgAnzeige();
        ebene.AddChild(_anzeige);
        _anzeige.Beginnen(T, _steuerung, Geraet, _welt, normal, fett);
        _anzeige.PauseGewuenscht += Pause;
        _tafel = new RpgTafel(normal, fett);
        ebene.AddChild(_tafel);

        _pixel = Kontext.Grafik == ArkadeGrafik.Niedrig;
        BuehneBauen();
        GetTree().Root.SizeChanged += Darstellung;
        Darstellung();
        BildAnzeigen(0);
        if (_probe is null || Angabe("--rpg-tafel") == "beginn") { BeginnTafel(); } else { Spielen(); }
        if (Hat("--rpg-controller")) { Achse(JoyAxis.RightX, 0.9f); }
        if (Angabe("--rpg-bilder") is { } ziel) { BilderMachen(ziel); }
        if (Hat("--rpg-eingabeprobe")) { Eingabeprobe(); }
        if (Hat("--rpg-zaehlen")) { Zaehlen(); }
        if (Hat("--rpg-ohne-faust")) { _buehne.Heldfigur.HandOffen = true; }
        RpgAbstand.Aus = Hat("--rpg-ohne-abstand");
        RpgLaternenlage.Aus = Hat("--rpg-ohne-ausweichen");
        if (Hat("--rpg-messen")) { Messen(); }
    }

    private static string Datei(string pfad, string ordner) => Godot.FileAccess.GetFileAsString(ordner + pfad) is { Length: > 0 } t ? t : throw new InvalidOperationException("Datei fehlt: " + pfad);

    private string Datei(string pfad) => Datei(pfad, _ordner);

    /// <summary>Schrift der App; im Test-Wirt fehlt sie, dann Godots eingebaute.</summary>
    private static Font SchriftLaden(string name) => ResourceLoader.Exists($"res://schrift/{name}.ttf") ? GD.Load<Font>($"res://schrift/{name}.ttf") : ThemeDB.FallbackFont;

    private void BuehneBauen()
    {
        _buehne = new RpgBuehne();
        _bild.AddChild(_buehne);
        _buehne.Aufbauen(_ordner, _welt, _pixel ? ArkadeGrafik.Niedrig : Kontext.Grafik, Kontext.Figur);
        TafelLegen();
        if (Angabe("--rpg-nah") is { } nah) { _buehne.Naehe = float.Parse(nah, CultureInfo.InvariantCulture); }
    }

    // ---------- Darstellung ----------

    private void Darstellung()
    {
        // Anzeige oben in einem eigenen Streifen, das Spielfeld beginnt darunter: so verschwindet kein Gegner hinter Leben oder Punkten
        _rahmen.OffsetTop = MathF.Round(RpgAnzeige.Streifen * _rahmen.GetViewportRect().Size.Y / 720f);
        var hoehe = _rahmen.GetViewportRect().Size.Y;
        _rahmen.StretchShrink = _pixel ? Math.Max(1, (int)MathF.Round(hoehe / PixelZeilen)) : 1;
        _rahmen.TextureFilter = _pixel ? CanvasItem.TextureFilterEnum.Nearest : CanvasItem.TextureFilterEnum.Linear;
        _rahmen.Material = _pixel ? _raster : null;
        var g = _pixel ? ArkadeGrafik.Niedrig : Kontext.Grafik == ArkadeGrafik.Niedrig ? ArkadeGrafik.Mittel : Kontext.Grafik;
        _bild.Msaa3D = g switch { ArkadeGrafik.Hoch => Viewport.Msaa.Msaa4X, ArkadeGrafik.Mittel => Viewport.Msaa.Msaa2X, _ => Viewport.Msaa.Disabled };
        _bild.PositionalShadowAtlasSize = g == ArkadeGrafik.Hoch ? 2048 : 0;
        _buehne.Grafik(g);
    }

    // ---------- Ablauf ----------

    private void BeginnTafel()
    {
        _tafel.Zeigen(T("titel"), T("geschichte"), T("steuerung_wo"), (T("los"), Spielen), (T("verlassen"), Verlassen));
        _anzeige.Visible = false;
        MausZeigen(true);
    }

    private string Steuertext()
    {
        var t = T(Geraet.Jetzt switch { ArkadeGeraet.Art.Finger => "steuer_touch", ArkadeGeraet.Art.Controller => "steuer_controller", _ => "steuer_maus" });
        string K(string a) => _steuerung.Taste(a);
        var geh = $"{K(ArkadeBelegung.Hoch)} {K(ArkadeBelegung.Links)} {K(ArkadeBelegung.Runter)} {K(ArkadeBelegung.Rechts)}";
        return t.Replace("{geh}", geh, StringComparison.Ordinal).Replace("{aus}", K(ArkadeBelegung.Ausweichen), StringComparison.Ordinal)
            .Replace("{krieger}", K(ArkadeBelegung.Kraft1), StringComparison.Ordinal).Replace("{laterne}", K(ArkadeBelegung.Laterne), StringComparison.Ordinal)
            .Replace("{pause}", K(ArkadeBelegung.Pause), StringComparison.Ordinal).Replace("{funke}", K(ArkadeBelegung.Schiessen), StringComparison.Ordinal);
    }

    private void Spielen()
    {
        _tafel.Schliessen();
        _anzeige.Visible = true;
        _steuerung.Loslassen();
        _laeuft = true;
        _ton.MusikLeise(false);
        MausZeigen(false);
    }

    private void Pause()
    {
        if (!_laeuft || _ende) { return; }
        _laeuft = false;
        _steuerung.Loslassen();
        _ton.MusikLeise(true);
        PauseTafel();
        MausZeigen(true);
    }

    private void PauseTafel() => _tafel.Zeigen(T("pause"), "", Steuertext(), (T("weiter"), Spielen), (T(_pixel ? "darstellung_pixel" : "darstellung_3d"), Umschalten), (T("neu"), Neu), (T("verlassen"), Verlassen));

    private void Umschalten()
    {
        _pixel = !_pixel;
        Darstellung();
        PauseTafel();
    }

    private void Neu()
    {
        _welt = new RpgWelt(_zahlen, _raum, _wege, ++_startzahl);
        (_rest, _nachEnde, _ende) = (0, 0, false);
        _bild.RemoveChild(_buehne);
        _buehne.QueueFree();
        BuehneBauen();
        Darstellung();
        _anzeige.Runde(_welt);
        Spielen();
    }

    private void EndeTafel()
    {
        var gewonnen = _welt.Stand == RundenStand.Gewonnen;
        var zeit = TimeSpan.FromSeconds(_welt.Zeit).ToString(@"m\:ss", CultureInfo.InvariantCulture);
        var bilanz = string.Format(CultureInfo.InvariantCulture, T("bilanz"), _welt.Punkte, _welt.WelleNr, _raum.Wellen.Count, zeit, _welt.Gefressen);
        _tafel.Zeigen(T(gewonnen ? "gewonnen" : "verloren"), T(gewonnen ? "gewonnen_text" : "verloren_text"), bilanz, (T("noch_einmal"), Neu), (T("verlassen"), Verlassen));
        MausZeigen(true);
    }

    private async void Verlassen()
    {
        _laeuft = false;
        await _ton.Verstummen();
        Beenden(_welt.Punkte);
    }

    private static void MausZeigen(bool an) => Input.MouseMode = an ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Hidden;

    public override void _UnhandledInput(InputEvent e)
    {
        if (_welt is null || e.IsEcho() || _ende) { return; }
        if (_laeuft && e.IsActionPressed(ArkadeBelegung.Pause)) { Pause(); GetViewport().SetInputAsHandled(); }
        else if (!_laeuft && _welt.Zeit > 0 && (e.IsActionPressed(ArkadeBelegung.Pause) || e.IsActionPressed(ArkadeBelegung.Zurueck))) { Spielen(); GetViewport().SetInputAsHandled(); }
    }

    public override void _Notification(int was)
    {
        // Fenster ueber das X geschlossen: das Beenden ist Sache des Wirts (ArkadeEnde), hier nur die Toene freigeben
        if (was == NotificationWMCloseRequest) { _laeuft = false; _ton?.SofortVerstummen(); }
        // Anruf, App-Wechsel, anderes Fenster: von selbst Pause (Konzept Abschnitt 5)
        if (_welt is null) { return; }
        if (was == NotificationApplicationFocusOut || was == NotificationApplicationPaused) { if (_probe is null) { Pause(); } }
        else if (was == NotificationWMGoBackRequest) { if (_laeuft) { Pause(); } else if (!_ende && _welt.Zeit > 0) { Spielen(); } }
    }

    public override void _Process(double delta)
    {
        if (_welt is null) { return; }
        var anfang = System.Diagnostics.Stopwatch.GetTimestamp();
        var zeit = MathF.Min((float)delta, 0.1f);
        if (_laeuft)
        {
            _rest += zeit;
            while (_rest >= RpgWelt.Takt)
            {
                _rest -= RpgWelt.Takt;
                Takt();
            }
            if (_ende && (_nachEnde += zeit) > 1.9f) { _laeuft = false; EndeTafel(); }
        }
        BildAnzeigen(_laeuft ? zeit : 0);
        _rechenzeit += System.Diagnostics.Stopwatch.GetElapsedTime(anfang).TotalMilliseconds;
        _bilder++;
    }

    private double _rechenzeit;
    private int _bilder;

    private void Takt()
    {
        _buehne.Merken();
        _welt.Schritt(_probe is null ? _steuerung.Holen(_welt, MausOrt()) : _probe.Naechste(_welt));
        foreach (var e in _welt.Ereignisse)
        {
            _buehne.Ereignis(e);
            _anzeige.Ereignis(e);
            Klang(e);
            _ende |= e.Art is EreignisArt.Gewonnen or EreignisArt.Verloren;
        }
    }

    private System.Numerics.Vector2? MausOrt() => _buehne.Unter(_rahmen.GetLocalMousePosition() / _rahmen.StretchShrink);

    private void BildAnzeigen(float zeit)
    {
        var anteil = _ende ? 1f : Math.Clamp(_rest / RpgWelt.Takt, 0f, 1f);
        _buehne.Zeigen(anteil, zeit);
        _anzeige.Zielkreuz = _laeuft && _probe is null && _steuerung.MausZielt ? _rahmen.GetLocalMousePosition() + _rahmen.Position : null;
        _anzeige.Zeigen(zeit, _buehne.UeberKoepfen(), _rahmen.StretchShrink, _rahmen.Position);
    }

    private void Klang(in Ereignis e)
    {
        var (name, laut) = e.Art switch
        {
            EreignisArt.Funke => ("funke", 0.45f),
            EreignisArt.Treffer => ("treffer", 0.6f),
            EreignisArt.HeldGetroffen => ("held_getroffen", 1f),
            EreignisArt.Zerfallen when e.Wer != WesenArt.Held => ("zerfallen", 0.7f),
            EreignisArt.SeeleGenommen => ("seele", 0.7f),
            EreignisArt.SeeleGefressen => ("seele_gefressen", 0.9f),
            EreignisArt.KriegerGerufen => ("krieger", 0.9f),
            EreignisArt.Geheilt => ("laterne", 0.9f),
            EreignisArt.ZuWenigSeelen or EreignisArt.GrenzeErreicht or EreignisArt.KeinPlatz => ("geht_nicht", 0.7f),
            EreignisArt.Ausgewichen => ("ausweichen", 0.6f),
            EreignisArt.Welle => ("welle", 0.8f),
            EreignisArt.Gewonnen => ("gewonnen", 1f),
            EreignisArt.Verloren => ("verloren", 1f),
            _ => ("", 0f),
        };
        if (name.Length > 0) { _ton.Spielen(name, laut); }
    }

    public override void _ExitTree()
    {
        if (_welt is null) { return; }
        GetTree().Root.SizeChanged -= Darstellung;
        MausZeigen(true);
        _wege.Dispose();
    }

    // ---------- nur zum Pruefen ----------

    private static readonly string[] Angaben = OS.GetCmdlineUserArgs();

    private static bool Hat(string name) => Array.IndexOf(Angaben, name) >= 0;

    private static string? Angabe(string name, int weiter = 1) => Array.IndexOf(Angaben, name) is >= 0 and var i && i + weiter < Angaben.Length ? Angaben[i + weiter] : null;

    /// <summary>Zeichenaufrufe und Dreiecke jedes Bildes der ganzen Runde (bis zur Ende-Tafel), einmal sichtbar und einmal fuer Schatten.</summary>
    private async void Zaehlen()
    {
        int Info(Viewport.RenderInfoType art, Viewport.RenderInfo was) => _bild.GetRenderInfo(art, was);
        (int A, int S, float Zeit, int Figuren) aufrufe = default, dreiecke = default;
        long summe = 0;
        int bilder = 0, fest = 0, meiste = 0;
        while (_laeuft)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            // je Figur ein Aufruf und einer fuer ihren Schatten (Zerfallende ohne), dazu ein fester Teil: daraus folgt die Obergrenze jeder Runde
            var figuren = _buehne.AlleFiguren.Count;
            fest = Math.Max(fest, Info(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.DrawCallsInFrame) + Info(Viewport.RenderInfoType.Shadow, Viewport.RenderInfo.DrawCallsInFrame) - figuren - _buehne.AlleFiguren.Count(f => f.Zerfall < 0));
            meiste = Math.Max(meiste, figuren);
            var a = (Info(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.DrawCallsInFrame), Info(Viewport.RenderInfoType.Shadow, Viewport.RenderInfo.DrawCallsInFrame), _welt.Zeit, figuren);
            var d = (Info(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.PrimitivesInFrame), Info(Viewport.RenderInfoType.Shadow, Viewport.RenderInfo.PrimitivesInFrame), _welt.Zeit, figuren);
            if (a.Item1 + a.Item2 > aufrufe.A + aufrufe.S) { aufrufe = a; }
            if (d.Item1 + d.Item2 > dreiecke.A + dreiecke.S) { dreiecke = d; }
            summe += a.Item1 + a.Item2;
            bilder++;
        }
        string Zeile(string was, (int A, int S, float Zeit, int Figuren) x) => string.Create(CultureInfo.InvariantCulture, $"{was} hoechstens {x.A + x.S} (sichtbar {x.A}, Schatten {x.S}) bei {x.Zeit:0.0} s mit {x.Figuren} Figuren");
        GD.Print($"RPG Zaehlung {RenderingServer.GetCurrentRenderingMethod()} {(_pixel ? "Pixel" : Kontext.Grafik)}, {bilder} Bilder, {_welt.Stand}: {Zeile("Zeichenaufrufe", aufrufe)}, im Mittel {(double)summe / Math.Max(1, bilder):0.0}; {Zeile("Dreiecke", dreiecke)}; fester Teil {fest}, meiste Figuren {meiste}");
        await _ton.Verstummen();
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>Griff, Abstand der Figuren und Blick ins Leere in jedem Bild einer ganzen Runde.</summary>
    private async void Messen()
    {
        var p = RpgFigur.Pruefung = new RpgPruefung();
        _buehne.LeereZeigen();
        var ohneBild = Angabe("--rpg-messen") == "ohne-bild";
        if (ohneBild) { _bild.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; }
        while (_laeuft)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            p.Figuren(_buehne.AlleFiguren, _welt.Zeit);
            if (ohneBild) { continue; }
            using var bild = _bild.GetTexture().GetImage();
            p.Leere(bild, _welt.Zeit);
        }
        RpgFigur.Pruefung = null;
        GD.Print($"RPG Messung Startzahl {_startzahl}, {_welt.Stand}, {_welt.Zeit.ToString("0.0", CultureInfo.InvariantCulture)} s, Leben {_welt.Held.Leben}, {_bild.Size.X}x{_bild.Size.Y}");
        foreach (var z in p.Bericht()) { GD.Print("RPG   " + z); }
        await _ton.Verstummen();
        ArkadeEnde.Beenden(GetTree());
    }

    private async void BilderMachen(string ziel)
    {
        async System.Threading.Tasks.Task Bild(string name)
        {
            for (var i = 0; i < 2; i++) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
            GetViewport().GetTexture().GetImage().SavePng($"{ziel}/{name}.png");
            GD.Print($"RPG Bild {name}, Spielzeit {_welt.Zeit:0.0}, Welle {_welt.WelleNr}, Gegner {_welt.Gegner}, Stand {_welt.Stand}, eigene Rechenzeit {_rechenzeit / Math.Max(1, _bilder):0.00} ms je Bild ({_bilder} Bilder), Zeichenaufrufe {Zaehler(Viewport.RenderInfo.DrawCallsInFrame)}, Dreiecke {Zaehler(Viewport.RenderInfo.PrimitivesInFrame)}");
            (_rechenzeit, _bilder) = (0, 0);
        }
        int Zaehler(Viewport.RenderInfo was) => _bild.GetRenderInfo(Viewport.RenderInfoType.Visible, was) + _bild.GetRenderInfo(Viewport.RenderInfoType.Shadow, was);
        foreach (var s in (Angabe("--rpg-bilder", 2) ?? "0").Split(','))
        {
            var soll = float.Parse(s, CultureInfo.InvariantCulture);
            // bis kurz vor dem Bild nur rechnen, nicht zeichnen (im Container ohne Grafikchip sonst sehr langsam)
            _bild.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
            while (_laeuft && _welt.Zeit < soll)
            {
                Engine.TimeScale = _welt.Zeit < soll - 1.2f || Angabe("--rpg-tafel") == "ende" ? 3 : 1;
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            if (Angabe("--rpg-tafel") == "ende")
            {
                while (_laeuft) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
            }
            if (Angabe("--rpg-tafel") == "pause" && _laeuft) { Pause(); }
            _bild.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
            if (Hat("--rpg-rundum"))
            {
                _laeuft = false;
                foreach (var grad in new[] { 0, 90, 180, 270 }) { _buehne.Rundum = grad; await Bild($"{s.Replace('.', '_')}_{grad}"); }
                _laeuft = true;
                continue;
            }
            await Bild(s.Replace('.', '_'));
        }
        await _ton.Verstummen();
        ArkadeEnde.Beenden(GetTree());
    }
}
