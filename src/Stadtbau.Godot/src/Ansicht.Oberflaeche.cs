using System.Globalization;
using Godot;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.82.0 (W1): Bedienleiste oben wie die Kopfzeile des bisherigen Werkzeugs, nur die Teile von W1 (Texte aus
/// <see cref="Texte"/>, gleiche Woerter): Projektliste mit "Projekt öffnen", Fassungen von Stadt 1 zum Ansehen, "Projekt speichern"
/// und eine Meldezeile. Kamera mit der Maus wie die 3D-Ansicht des Werkzeugs (Texte.Ansicht3DHinweis): rechte Taste drehen und
/// kippen, linke Taste ziehen verschiebt, Rad zoomt (Regeln der Engine, <see cref="Lernplattform.Core.Spiel.Kamerabedienung"/>).
/// </summary>
public partial class Ansicht
{
    private CanvasLayer _oberflaeche = null!;
    private OptionButton _liste = null!;
    private Button _oeffnen = null!, _speichern = null!;
    private Label _meldung = null!;
    private readonly List<(string? Datei, long? Fassung)> _eintraege = [];
    private bool _rechts, _links;

    private OptionButton _lichtWahl = null!, _jahrWahl = null!, _festWahl = null!;

    /// <summary>Weisung P12-964 G3: Groesse der Leiste nach der Systemskalierung wie das bisherige Werkzeug (es uebergibt seine
    /// Skalierung mit <c>--skalierung</c>; allein gestartet die des Bildschirms, mindestens 1).</summary>
    private static float Skalierung()
    {
        if (Wert("--skalierung") is { } w)
        {
            return Math.Clamp(float.Parse(w, CultureInfo.InvariantCulture), 1f, 4f);
        }
        var s = DisplayServer.ScreenGetScale();
        return float.IsFinite(s) ? Math.Clamp(s, 1f, 4f) : 1f;
    }

    private void OberflaecheBauen()
    {
        _oberflaeche = new CanvasLayer { Layer = 2 };
        AddChild(_oberflaeche);
        var sk = Skalierung();
        var schrift = GD.Load<FontFile>("res://schrift/Roboto-Regular.ttf");
        var thema = new Theme { DefaultFont = schrift, DefaultFontSize = (int)Math.Round(18 * sk) };
        var leiste = new PanelContainer { Theme = thema };
        leiste.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        _oberflaeche.AddChild(leiste);
        // Weisung P12-964 G3/G4: die Leiste bricht um, wenn das Fenster schmal ist (vorher ragten Teile rechts aus dem Fenster)
        var reihe = new HFlowContainer();
        reihe.AddThemeConstantOverride("h_separation", (int)Math.Round(8 * sk));
        reihe.AddThemeConstantOverride("v_separation", (int)Math.Round(4 * sk));
        leiste.AddChild(reihe);
        reihe.AddChild(new Label { Text = Werkzeug.Name + " " + Werkzeug.Anzeige + " · Godot (Test)" });
        _liste = new OptionButton { CustomMinimumSize = new Vector2(320, 40) * sk, FocusMode = Control.FocusModeEnum.None };
        reihe.AddChild(_liste);
        _oeffnen = new Button { Text = Texte.Oeffnen, FocusMode = Control.FocusModeEnum.None };
        _oeffnen.Pressed += AuswahlOeffnen;
        reihe.AddChild(_oeffnen);
        _speichern = new Button { Text = Texte.Speichern, FocusMode = Control.FocusModeEnum.None, Disabled = true };
        _speichern.Pressed += Speichern;
        reihe.AddChild(_speichern);
        // Weisung P12-964 G1: Vorschau wie im bisherigen Werkzeug (Tag/Nacht, Jahreszeit, Fest; gleiche Woerter). Tag/Nacht wirkt
        // sofort; Jahreszeit und Fest rechnen die Stadt neu (wie das Spiel je Programmlauf eine Stadt): das Werkzeug startet sich
        // dafuer mit der offenen Stadt und der neuen Wahl neu
        _lichtWahl = Wahl(reihe, [Texte.Tag, Texte.Nacht], NachtGewaehlt() ? 1 : 0, sk);
        _lichtWahl.ItemSelected += i =>
        {
            _minute = i == 1 ? Nacht : Tag;
            LichtSetzen();
        };
        _jahrWahl = Wahl(reihe, [.. GodotAnsicht.Jahreszeiten.Select(j => j.Name)], GodotAnsicht.Jahreszeiten.Select(j => j.Wert).ToList().IndexOf(Jahreszeit()), sk);
        _jahrWahl.ItemSelected += _ => VorschauNeu();
        _festWahl = Wahl(reihe, [.. GodotAnsicht.Feste.Select(f => f.Name)], GodotAnsicht.Feste.Select(f => f.Wert).ToList().IndexOf(Fest()), sk);
        _festWahl.ItemSelected += _ => VorschauNeu();
        _meldung = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        reihe.AddChild(_meldung);
        ListeFuellen();
    }

    private static OptionButton Wahl(HFlowContainer reihe, string[] namen, int start, float sk)
    {
        var w = new OptionButton { FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 40) * sk };
        foreach (var n in namen)
        {
            w.AddItem(n);
        }
        w.Select(start);
        reihe.AddChild(w);
        return w;
    }

    /// <summary>Jahreszeit oder Fest gewechselt: mit der offenen Stadt und der neuen Wahl neu starten (vorher nichts offen: nur merken,
    /// die naechste geoeffnete Stadt nimmt sie).</summary>
    private void VorschauNeu()
    {
        if (_d is null && _rechnen is null)
        {
            return;
        }
        NeuStarten(_projekt?.Datei, _projekt is null ? _fassung : null);
    }

    /// <summary>Das Werkzeug mit dieser Stadt (Projekt oder Fassung) und der Wahl der Leiste neu starten; dieses Fenster endet.</summary>
    private void NeuStarten(string? datei, long? fassung)
    {
        var o = _ordner;
        var vorschau = new Ansicht3D.Einstellung(_lichtWahl.Selected == 1, GodotAnsicht.Jahreszeiten[Math.Max(_jahrWahl.Selected, 0)].Wert,
            GodotAnsicht.Feste[Math.Max(_festWahl.Selected, 0)].Wert);
        var neu = GodotAnsicht.Argumente(o, datei, vorschau, Skalierung());
        if (datei is null && fassung is { } n)
        {
            neu.AddRange(["--fassung", n.ToString(CultureInfo.InvariantCulture)]);
        }
        OS.CreateProcess(OS.GetExecutablePath(), [.. OS.GetCmdlineArgs().TakeWhile(a => a != "--"), .. neu]);
        GetTree().Quit(0);
    }

    /// <summary>Projekte des Datenordners (wie "Projekt öffnen") und danach die Fassungen von Stadt 1 (nur ansehen).</summary>
    private void ListeFuellen()
    {
        _liste.Clear();
        _eintraege.Clear();
        foreach (var d in Projekt.Liste(_ordner))
        {
            _liste.AddItem(Projekt.AnzeigeName(d));
            _eintraege.Add((d, null));
        }
        foreach (var n in GodotAnsicht.Fassungen(Quelle.Lesen))
        {
            _liste.AddItem("Stadt 1, Fassung " + n.ToString(CultureInfo.InvariantCulture));
            _eintraege.Add((null, n));
        }
        _liste.Select(-1);
        LeerBeschriften();
    }

    /// <summary>Die Auswahlliste zeigt die offene Stadt (Projekt oder Fassung); nicht in der Liste: keine Auswahl.</summary>
    private void AuswahlZeigen(string? datei, long? fassung)
    {
        var voll = datei is null ? null : Path.GetFullPath(datei);
        _liste.Select(_eintraege.FindIndex(e => voll is not null
            ? e.Datei is not null && string.Equals(Path.GetFullPath(e.Datei), voll, StringComparison.Ordinal)
            : e.Fassung == fassung));
        LeerBeschriften();
    }

    /// <summary>Weisung P12-976 W2: ohne Auswahl (keine Stadt offen oder nicht in der Liste) steht im Feld, was es tut, statt eines
    /// leeren Kastens mit Pfeil.</summary>
    private void LeerBeschriften()
    {
        if (_liste.Selected < 0)
        {
            _liste.Text = Texte.AnsichtStadtWaehlen;
        }
    }

    private void ListeZeigen()
    {
        _oberflaeche.Visible = true;
        if (_d is null && _rechnen is null)
        {
            Melden(Texte.OeffnenTitel);
        }
    }

    private void AuswahlOeffnen()
    {
        var i = _liste.Selected;
        if (i < 0 || i >= _eintraege.Count || _rechnen is not null)
        {
            return;
        }
        var (datei, fassung) = _eintraege[i];
        if (_d is not null)
        {
            // eine andere Stadt: das Werkzeug startet sich mit ihr neu (die Darstellung baut je Programmlauf genau eine Stadt auf,
            // wie das Spiel); dieses Fenster endet danach
            NeuStarten(datei, fassung);
            return;
        }
        if (datei is not null)
        {
            ProjektOeffnen(datei);
        }
        else if (fassung is { } n)
        {
            FassungOeffnen(n);
        }
    }

    private void Speichern()
    {
        if (_projekt is null)
        {
            return;
        }
        try
        {
            GodotAnsicht.Speichern(_projekt);
            Melden(Texte.Gespeichert);
        }
        catch (Exception f) when (f is IOException or UnauthorizedAccessException)
        {
            Melden(f.Message);
            GD.PrintErr("STADTBAU_GODOT_FEHLER Speichern: " + f);
        }
    }

    private void Melden(string text)
    {
        if (_meldung is not null)
        {
            _meldung.Text = text;
        }
        GD.Print("MELDUNG " + text);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_k is null || BilderprobeAn)
        {
            return;
        }
        var hoehe = GetViewport().GetVisibleRect().Size.Y;
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } rad:
                Lernplattform.Core.Spiel.Kamerabedienung.Mausrad(_k, (rad.ButtonIndex == MouseButton.WheelUp ? 1 : -1) * (rad.Factor > 0 ? rad.Factor : 1f));
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right } m:
                _rechts = m.Pressed;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } m:
                _links = m.Pressed;
                break;
            case InputEventMouseMotion mm when _rechts:
                _k.Drehen(-mm.Relative.X * Lernplattform.Core.Spiel.Probe.Kameragriff.GradJePunkt);
                Lernplattform.Core.Spiel.SpielKamera.Neigen(_k, -mm.Relative.Y * Lernplattform.Core.Spiel.SpielKamera.NeigenJePunkt);
                break;
            case InputEventMouseMotion mm when _links:
                Lernplattform.Core.Spiel.Kamerabedienung.Ziehen(_k, false, mm.Relative.X, mm.Relative.Y, hoehe);
                break;
        }
    }
}
