using System.Globalization;
using Godot;
using Lernplattform.GodotSpiel;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.82.0 (W1): Bedienleiste oben wie die Kopfzeile des bisherigen Werkzeugs, nur die Teile von W1 (Texte aus
/// <see cref="Texte"/>, gleiche Woerter): Projektliste mit "Projekt öffnen", Fassungen von Stadt 1 zum Ansehen, "Projekt speichern"
/// und eine Meldezeile. Seit S 0.83.0 gehen Maus und Finger an die Auswertung der 3D-Ansicht (Ansicht.Bauen.cs).
/// </summary>
public partial class Ansicht
{
    private CanvasLayer _oberflaeche = null!;
    private OptionButton _liste = null!;
    private Button _oeffnen = null!, _speichern = null!;
    private Label _meldung = null!;
    private PanelContainer _kopf = null!;
    private readonly List<(string? Datei, long? Fassung)> _eintraege = [];

    private OptionButton _lichtWahl = null!, _jahrWahl = null!, _festWahl = null!;

    /// <summary>Reihe der Kopfleiste (S 0.83.0: dort steht auch „Gebäude entwerfen“).</summary>
    private HFlowContainer _kopfReihe = null!;

    /// <summary>Weisung P12-964 G3: Groesse der Leiste nach der Systemskalierung wie das bisherige Werkzeug (es uebergibt seine
    /// Skalierung mit <c>--skalierung</c>; allein gestartet die des Bildschirms, mindestens 1).</summary>
    private float Skalierung()
    {
        if (_teil is { } teil)
        {
            return (float)teil.Skala;
        }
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
        LeistenDeckend(thema);
        var leiste = new PanelContainer { Theme = thema };
        leiste.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        _kopf = leiste;
        _oberflaeche.AddChild(leiste);
        // Weisung P12-964 G3/G4: die Leiste bricht um, wenn das Fenster schmal ist (vorher ragten Teile rechts aus dem Fenster)
        var reihe = new HFlowContainer();
        reihe.AddThemeConstantOverride("h_separation", (int)Math.Round(8 * sk));
        reihe.AddThemeConstantOverride("v_separation", (int)Math.Round(4 * sk));
        leiste.AddChild(reihe);
        _kopfReihe = reihe;
        reihe.AddChild(new Label { Text = Werkzeug.Name + " " + Werkzeug.Anzeige });
        _liste = new OptionButton { CustomMinimumSize = new Vector2(320, 40) * sk, FocusMode = Control.FocusModeEnum.None };
        reihe.AddChild(_liste);
        _oeffnen = new Button { Text = Texte.Oeffnen, FocusMode = Control.FocusModeEnum.None };
        _oeffnen.Pressed += AuswahlOeffnen;
        reihe.AddChild(_oeffnen);
        _speichern = new Button { Text = Texte.Speichern, FocusMode = Control.FocusModeEnum.None, Disabled = true };
        _speichern.Pressed += Speichern;
        reihe.AddChild(_speichern);
        // Weisung P12-964 G1: Vorschau wie im bisherigen Werkzeug (Tag/Nacht, Jahreszeit, Fest; gleiche Woerter). Tag/Nacht wirkt
        // sofort; Jahreszeit und Fest rechnen die Stadt im Hintergrund neu und tauschen sie im selben Fenster (VorschauNeu)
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

    /// <summary>
    /// S 0.84.0: Jahreszeit oder Fest gewechselt. Die Stadt rechnet im Hintergrund mit der neuen Wahl neu und wird in diesem Fenster
    /// getauscht (Kamera und Projekt bleiben). Vorher startete sich das Programm dafuer neu: das Werkzeug wartet auf sein Ende und
    /// las das Projekt schon wieder, waehrend das neue Fenster weiter hineinschrieb, und auf dem Tablet gibt es keinen zweiten Prozess.
    /// Nichts offen: nur merken, die naechste geoeffnete Stadt nimmt die Wahl.
    /// </summary>
    private void VorschauNeu()
    {
        var jahreszeit = GodotAnsicht.Jahreszeiten[Math.Max(_jahrWahl.Selected, 0)].Wert;
        var fest = GodotAnsicht.Feste[Math.Max(_festWahl.Selected, 0)].Wert;
        if (jahreszeit == _jahreszeit && fest == _fest)
        {
            return;
        }
        (_jahreszeit, _fest) = (jahreszeit, fest);
        VorschauGeaendert?.Invoke();
        if (_projekt is null && _fassung is null)
        {
            return;
        }
        // der Vorrat des Teilbaus gehoert zur alten Wahl
        _teilbau = new StadtRechnen.Teilbau();
        Melden(Texte.Ansicht3DBaut);
        NeubauAnstossen();
    }

    /// <summary>S 0.84.0: die offene Stadt schliessen, bevor dieses Fenster eine andere oeffnet (ein laufender Neubau faellt weg).</summary>
    private void StadtSchliessen()
    {
        if (_projekt is { } p)
        {
            p.Geaendert -= NeubauAnstossen;
            p.Geaendert -= InnenProjektGeaendert;
        }
        if (_teil is null)
        {
            _ablauf.Zeigen(null);
        }
        _projekt = null;
        _fassung = null;
        _neubau = null;
        _neubauNoetig = false;
        _neubauUhr = _bildUhr = null;
        _innenVorwaerm = null;
        _teilbau = new StadtRechnen.Teilbau();
        StadtAbbauen();
        _szene = null;
        _k = null;
        _augeGesetzt = false;
        OrteFuellen();
        LeistenZeigen();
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
            StadtSchliessen();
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
        _teil?.Melden(text);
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
        // S 0.83.0 Schritt 2: im Editor „Gebäude entwerfen“ an dessen Auswertung (EntwurfDreiAblauf, Stadtbau.Core)
        if (EntwurfOffen)
        {
            EingabeAnEntwurf(e);
            return;
        }
        // S 0.83.0 Schritt 3: im Innenraum an dessen Auswertung (InnenDreiAblauf, Stadtbau.Core)
        if (InnenOffen)
        {
            EingabeAnInnen(e);
            return;
        }
        // S 0.83.0 Schritt 1: Maus und Finger wie die 3D-Ansicht des bisherigen Werkzeugs (DreiAblauf, Stadtbau.Core)
        EingabeAnDrei(e);
    }
}
