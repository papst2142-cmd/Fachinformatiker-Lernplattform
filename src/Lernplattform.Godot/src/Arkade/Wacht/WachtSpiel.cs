using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Wacht;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Laternenwacht, Schritt 1 (Konzept AR-7): eine Halle, die Maus fuehrt. Setzt Regeln (<see cref="WachtWelt"/>), Bild, Leiste, Tafeln und Ton zusammen.
/// Angaben nur zum Pruefen stehen in <c>WachtSpiel.Probe.cs</c>.
/// </summary>
public sealed partial class WachtSpiel : ArkadeSpiel
{
    private string _ordner = "";
    private Dictionary<string, string> _texte = [];
    private WachtZahlen _zahlen = null!;
    private WachtRaum _raum = null!;
    private WachtWege _wege = null!;
    private WachtWelt _welt = null!;
    private WachtBild _bild = null!;
    private WachtAnzeige _anzeige = null!;
    private WachtTafel _tafel = null!;
    private WachtZeichen _zeichen = null!;
    private WachtZeiger _zeiger = null!;
    private WachtTon _ton = null!;
    private SubViewportContainer _rahmen = null!;
    private SubViewport _fenster = null!;
    private WachtEingabe _tipps;
    private Vector2? _klickOrt;
    private bool _laeuft, _ende, _haelt;
    private float _rest, _nachEnde;
    private int _startzahl;

    private string T(string name) => _texte[name];

    protected override void Beginnen()
    {
        _ordner = $"res://arkade/{Kontext.Kennung}/";
        _texte = JsonSerializer.Deserialize<Dictionary<string, string>>(Datei("daten/wacht_texte.json"))!;
        _zahlen = WachtZahlen.Lesen(Datei("daten/wacht_zahlen.json"));
        _raum = WachtRaum.Lesen(Datei("daten/wacht_halle.json"));
        _wege = new WachtWege(_raum);
        _startzahl = Startzahl();

        _rahmen = new SubViewportContainer { Stretch = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        _rahmen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_rahmen);
        _fenster = new SubViewport { OwnWorld3D = true, HandleInputLocally = false, AudioListenerEnable3D = false };
        _rahmen.AddChild(_fenster);

        ArkadeEingabe.Einrichten(Kontext.Tasten);
        ArkadeEingabe.MausTaste(ArkadeBelegung.Schiessen, MouseButton.Left);
        // die erste Kraft liegt auf der rechten Maustaste, dadurch rueckt die zweite auf Q
        ArkadeEingabe.Taste(ArkadeBelegung.Kraft1, "");
        ArkadeEingabe.MausTaste(ArkadeBelegung.Kraft1, MouseButton.Right);
        ArkadeEingabe.Taste(ArkadeBelegung.Kraft2, "Q");
        AddChild(_zeiger = new WachtZeiger(Kontext.Touch && !OS.HasFeature("pc")));
        AddChild(_ton = new WachtTon());
        _ton.Beginnen(_ordner, Kontext.Ton, Kontext.Musik);

        _welt = NeueWelt();
        _bild = new WachtBild();
        _fenster.AddChild(_bild);
        _bild.Aufbauen(_ordner, _welt, Kontext.Figur);
        _zeichen = new WachtZeichen(Datei("daten/wacht_zeichen.json"));
        var schrift = new WachtSchrift(_ordner);
        var ebene = new CanvasLayer { Layer = 5 };
        AddChild(ebene);
        ebene.AddChild(_anzeige = new WachtAnzeige { Visible = false });
        _anzeige.Beginnen(_zeichen, schrift, T, _bild.Bildpunkt, _welt);
        ebene.AddChild(_tafel = new WachtTafel());
        _tafel.Beginnen(_zeichen, schrift);

        GrafikStellen();
        GetTree().Root.SizeChanged += Masse;
        Masse();
        _bild.Zeigen(1, 0);
        _tafel.Start(T("tafel"), Kurz(), T("los"), Los);
        ProbeBeginnen();
    }

    private string Datei(string pfad) => Godot.FileAccess.GetFileAsString(_ordner + pfad) is { Length: > 0 } t ? t : throw new InvalidOperationException("Datei fehlt: " + pfad);

    private void GrafikStellen()
    {
        var g = Kontext.Grafik;
        _fenster.Msaa3D = g switch { ArkadeGrafik.Hoch => Viewport.Msaa.Msaa4X, ArkadeGrafik.Mittel => Viewport.Msaa.Msaa2X, _ => Viewport.Msaa.Disabled };
        _fenster.Scaling3DScale = g == ArkadeGrafik.Niedrig ? 0.75f : 1;
        _fenster.PositionalShadowAtlasSize = g == ArkadeGrafik.Hoch ? 2048 : 0;
        _bild.Grafik(g);
    }

    /// <summary>Leiste, Tafeln und Zeiger zur Fenstergroesse; die Skizzen rechnen mit 1920 x 1080.</summary>
    private void Masse()
    {
        var g = _rahmen.GetViewportRect().Size;
        var f = MathF.Max(0.4f, MathF.Min(g.Y / 1080, g.X / 1300));
        _zeichen.Vergessen();
        _anzeige.Mass(f);
        _tafel.Mass(f);
        _zeiger.Bilder(_zeichen, Math.Clamp(f, 0.55f, 2));
    }

    // ---------- Steuerung auf den Tafeln: nur, was es schon gibt ----------

    private static string Taste(string aufgabe, ArkadeGeraet.Art a) => ArkadeEingabe.Zeichen(aufgabe, a) is { Count: > 0 } z ? z[0].Text : "";

    private bool Controller => Geraet.Jetzt == ArkadeGeraet.Art.Controller;

    private IReadOnlyList<WachtTafel.Zeile> Kurz()
    {
        var a = Controller ? ArkadeGeraet.Art.Controller : ArkadeGeraet.Art.Tastatur;
        return Controller
            ? [new(T("nur_gehen"), Wort: T("stick_links")), new(T("schlagen"), Tasten: Taste(ArkadeBelegung.Schiessen, a)), new(T("rechts"), Tasten: Taste(ArkadeBelegung.Kraft1, a)), new(T("heilen"), Tasten: Taste(ArkadeBelegung.Laterne, a)), new(T("ausweichen"), Tasten: Taste(ArkadeBelegung.Ausweichen, a))]
            : [new(T("links"), "maus_links"), new(T("rechts"), "maus_rechts"), new(T("heilen"), Tasten: Taste(ArkadeBelegung.Laterne, a)), new(T("ausweichen"), Tasten: Taste(ArkadeBelegung.Ausweichen, a))];
    }

    private IReadOnlyList<WachtTafel.Zeile> Lang()
    {
        var a = Controller ? ArkadeGeraet.Art.Controller : ArkadeGeraet.Art.Tastatur;
        string K(string aufgabe) => Taste(aufgabe, a);
        return Controller
            ? [new(T("nur_gehen"), Wort: T("stick_links")), new(T("zielen"), Wort: T("stick_rechts")), new(T("schlagen"), Tasten: K(ArkadeBelegung.Schiessen)), new(T("seelenhieb"), Tasten: Taste(ArkadeBelegung.Kraft1, a)), new(T("eisenhaut"), Tasten: K(ArkadeBelegung.Kraft2)),
                new(T("laterne"), Tasten: K(ArkadeBelegung.Laterne)), new(T("ausweichen"), Tasten: K(ArkadeBelegung.Ausweichen)), new(T("taste_pause"), Tasten: K(ArkadeBelegung.Pause))]
            : [new(T("links"), Wort: T("maus_links")), new(T("seelenhieb"), Wort: T("maus_rechts")), new(T("eisenhaut"), Tasten: K(ArkadeBelegung.Kraft2)), new(T("laterne"), Tasten: K(ArkadeBelegung.Laterne)), new(T("ausweichen"), Tasten: K(ArkadeBelegung.Ausweichen)),
                new(T("stehen"), Tasten: K(ArkadeBelegung.Stehen)), new(T("gehen"), Tasten: [K(ArkadeBelegung.Hoch), K(ArkadeBelegung.Links), K(ArkadeBelegung.Runter), K(ArkadeBelegung.Rechts)]), new(T("taste_pause"), Tasten: K(ArkadeBelegung.Pause))];
    }

    // ---------- Ablauf ----------

    private WachtWelt NeueWelt() => new(_zahlen, _raum, _wege, _startzahl, OhneGegner);

    private void Los()
    {
        SanftAnfangen();
        Spielen();
    }

    private void Spielen()
    {
        _tafel.Schliessen();
        _anzeige.Visible = true;
        (_tipps, _haelt, _laeuft) = (default, false, true);
        _ton.Leise(false);
    }

    private void Pause()
    {
        if (!_laeuft || _ende) { return; }
        _laeuft = false;
        _ton.Leise(true);
        _zeiger.Ueber(false);
        _tafel.Pause(T("pause"), T("steuerung"), Lang(), (T("weiter"), Spielen), (T("neu"), Neu), (T("verlassen"), Verlassen));
    }

    private void Neu()
    {
        _startzahl++;
        _welt = NeueWelt();
        (_rest, _nachEnde, _ende) = (0, 0, false);
        _bild.Runde(_welt);
        _anzeige.Runde(_welt);
        Spielen();
    }

    private async void Verlassen()
    {
        _laeuft = false;
        await _ton.Verstummen();
        Beenden(_welt.Besiegt);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_welt is null || e.IsEcho()) { return; }
        if (e.IsActionReleased(ArkadeBelegung.Schiessen)) { _haelt = false; }
        if (!_laeuft)
        {
            if (_welt.Uhr > 0 && !_ende && (e.IsActionPressed(ArkadeBelegung.Pause) || e.IsActionPressed(ArkadeBelegung.Zurueck))) { Spielen(); GetViewport().SetInputAsHandled(); }
            return;
        }
        if (e.IsActionPressed(ArkadeBelegung.Pause)) { Pause(); GetViewport().SetInputAsHandled(); return; }
        // Tastendruck bis zum naechsten Takt merken, damit kein kurzer Klick zwischen zwei Bildern verloren geht
        if (e.IsActionPressed(ArkadeBelegung.Schiessen)) 
        {
            (_haelt, _tipps) = (true, _tipps with { Klick = true });
            // der Klick gilt dort, wo geklickt wurde, auch wenn die Maus bis zum naechsten Bild schon weiter ist
            _klickOrt = e is InputEventMouseButton m ? m.GlobalPosition - _rahmen.GlobalPosition : null;
        }
        if (e.IsActionPressed(ArkadeBelegung.Kraft1)) { _tipps = _tipps with { Seelenhieb = true }; }
        if (e.IsActionPressed(ArkadeBelegung.Kraft2)) { _tipps = _tipps with { Eisenhaut = true }; }
        if (e.IsActionPressed(ArkadeBelegung.Laterne)) { _tipps = _tipps with { Laterne = true }; }
        if (e.IsActionPressed(ArkadeBelegung.Ausweichen)) { _tipps = _tipps with { Ausweichen = true }; }
    }

    public override void _Notification(int was)
    {
        if (_welt is null) { return; }
        if (was == NotificationWMCloseRequest) { _laeuft = false; _ton.SofortVerstummen(); }
        else if (was == NotificationApplicationFocusOut || was == NotificationApplicationPaused) { if (!OhnePause) { Pause(); } }
        else if (was == NotificationWMGoBackRequest) { if (_laeuft) { Pause(); } else if (!_ende && _welt.Uhr > 0) { Spielen(); } }
    }

    /// <summary>Bildschirmrichtung (x nach rechts, y nach oben) in der Halle; die Kamera schaut um 45 Grad gedreht.</summary>
    private static NVec Halle(Vector2 r) => new NVec(r.X - r.Y, -r.X - r.Y) * MathF.Sqrt(0.5f);

    private WachtEingabe Eingabe()
    {
        var e = _tipps with { Gehen = Halle(ArkadeEingabe.Richtung()), Halten = _haelt };
        if (_zeiger.Maus)
        {
            var (boden, gegner) = _bild.Unter(e.Klick && _klickOrt is { } k ? k : _rahmen.GetLocalMousePosition());
            return e with { Zeiger = boden, Gegner = gegner, Schlag = (_haelt || e.Klick) && Input.IsActionPressed(ArkadeBelegung.Stehen) };
        }
        var ziel = ArkadeEingabe.Ziel();
        return e with { Klick = false, Halten = false, Schlag = _haelt || e.Klick, Richtung = ziel.Length() > 0.3f ? Halle(ziel) : null };
    }

    public override void _Process(double delta)
    {
        if (_welt is null) { return; }
        var zeit = MathF.Min((float)delta, 0.1f);
        if (_laeuft)
        {
            _rest += zeit;
            while (_rest >= WachtWelt.Takt && _laeuft) { _rest -= WachtWelt.Takt; Takt(); }
            if (_ende && (_nachEnde += zeit) > 2.2f)
            {
                _laeuft = false;
                _ton.Leise(true);
                _tafel.Ende(T("gefallen"), string.Format(CultureInfo.InvariantCulture, T("besiegt"), _welt.Besiegt), (T("noch_einmal"), Neu), (T("verlassen"), Verlassen));
            }
        }
        if (!_laeuft) { return; }
        var unter = _zeiger.Maus && !_ende ? _bild.Unter(_rahmen.GetLocalMousePosition()).Gegner : 0;
        _zeiger.Ueber(unter != 0);
        _bild.Markiert = _anzeige.Gegner = unter != 0 ? unter : _welt.Ziel;
        _bild.Zeigen(Math.Clamp(_rest / WachtWelt.Takt, 0, 1), zeit, _zeiger.Maus ? _rahmen.GetLocalMousePosition() : null);
        _anzeige.Zeigen(zeit);
    }

    private void Takt()
    {
        var e = Eingabe();
        _tipps = default;
        _bild.Merken();
        _welt.Schritt(e);
        if (e.Klick && e.Gegner == 0 && !e.Schlag && _welt.Gehziel is { } z) { _bild.Klickring(z); }
        foreach (var was in _welt.Ereignisse)
        {
            _bild.Ereignis(was);
            _anzeige.Ereignis(was);
            _ton.Ereignis(was);
            _ende |= was.Art == WachtArt.HeldGefallen;
        }
    }

    public override void _ExitTree()
    {
        if (_welt is null) { return; }
        GetTree().Root.SizeChanged -= Masse;
        ArkadeEingabe.Aufraeumen();
        _wege.Dispose();
        ProbeEnde();
    }
}
