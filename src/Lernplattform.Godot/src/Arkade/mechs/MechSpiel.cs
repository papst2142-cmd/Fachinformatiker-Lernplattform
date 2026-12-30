using Godot;
using Godot.Collections;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Mechs;

/// <summary>
/// Weisung MX-W19 (Umzug auf die Arkade-Grundlage): Wurzel der Startszene des Mech-Spiels „Schweiß, Stahl und Mechs“. Das Spiel selbst ist
/// GDScript und liegt mit seinen Daten im Paket (<c>res://arkade/arkade_mechs/</c>); diese Klasse verbindet es mit der Grundlage: Eingabe nur
/// ueber <see cref="ArkadeEingabe"/> (Tasten, Maus, Controller, Bildschirmknoepfe), Klang ueber den Tonkanal von <see cref="ArkadeTon"/>,
/// Bestenliste und Uhr der Grundlage (<see cref="ArkadeBestenstand"/>), Speicherort und Ende ueber den Kontext. Das GDScript ruft nur die
/// oeffentlichen Methoden hier (Name wie hier, ueber Godots Aufruf nach Namen).
/// </summary>
public sealed partial class MechSpiel : ArkadeSpiel
{
    public const string Ordner = "res://arkade/arkade_mechs/";

    /// <summary>Aufgabe des Mech-Spiels zu Aufgabe der Grundlage (so heissen die Aktionen in <see cref="ArkadeBelegung"/>).</summary>
    public static readonly System.Collections.Generic.Dictionary<string, string> Aufgaben = new()
    {
        ["feuer"] = ArkadeBelegung.Schiessen,
        ["feuer2"] = ArkadeBelegung.Kraft1,
        ["wechsel"] = ArkadeBelegung.Waffe,
        ["stoss"] = ArkadeBelegung.Springen,
        ["schild"] = ArkadeBelegung.Stehen,
        ["einheit"] = ArkadeBelegung.Handeln,
        ["sicht"] = ArkadeBelegung.Kraft3,
        ["pause"] = ArkadeBelegung.Pause,
    };

    private Node _spiel = null!;
    private ArkadeTouchSticks _sticks = null!;
    private ArkadeTouchKnoepfe _knoepfe = null!;
    private readonly List<ArkadeKnopf> _liste = [];
    private ArkadeBestenstand _besten = new();
    private string[] _reihe = [];
    private double[] _bestwerte = [];

    /// <summary>Angaben fuer das Spiel: alles nach <c>--mx</c> (Proben), sonst leer (normales Spiel).</summary>
    public string[] Angaben { get; private set; } = [];

    protected override void Beginnen()
    {
        var alle = OS.GetCmdlineUserArgs();
        var ab = System.Array.IndexOf(alle, "--mx");
        Angaben = ab >= 0 ? alle[(ab + 1)..] : [];
        // Belegung des Mech-Spiels (wie in Testprogramm 1d): rechte Maustaste und LT = zweite Waffe, Rad und RB = Waffe wechseln,
        // Leertaste und A = Satz, Umschalt und LB = Schild, F und X = Einheit, V und Y = Sicht, Esc und Start = Pause
        ArkadeEingabe.Knopf(ArkadeBelegung.Kraft1, "LT");
        ArkadeEingabe.Knopf(ArkadeBelegung.Springen, "A");
        ArkadeEingabe.Knopf(ArkadeBelegung.Stehen, "LB");
        ArkadeEingabe.Knopf(ArkadeBelegung.Handeln, "X");
        ArkadeEingabe.Taste(ArkadeBelegung.Kraft3, "V");
        if (!Kontext.Touch)
        {
            ArkadeEingabe.MausSchiesst();
            ArkadeEingabe.MausTaste(ArkadeBelegung.Kraft1, MouseButton.Right);
            ArkadeEingabe.MausTaste(ArkadeBelegung.Waffe, MouseButton.WheelUp);
            ArkadeEingabe.MausTaste(ArkadeBelegung.Waffe, MouseButton.WheelDown);
        }
        ArkadeEingabe.ControllerZielt("rechter Stick");
        // Anzeigen sind fuer 1920 × 1080 gebaut und wachsen mit dem Fenster (wie Testprogramm 1d); beim Verlassen gilt wieder die Einstellung der App
        var f = GetWindow();
        _vorher = (f.ContentScaleSize, f.ContentScaleMode, f.ContentScaleAspect, GetViewport().Msaa3D, GetViewport().Scaling3DScale, GetViewport().Scaling3DMode);
        (f.ContentScaleSize, f.ContentScaleMode, f.ContentScaleAspect) = (new Vector2I(1920, 1080), Window.ContentScaleModeEnum.CanvasItems, Window.ContentScaleAspectEnum.Expand);
        // Sticks und Knoepfe auf dem Bildschirm (Weisung ARK-86a): ueber der Kampfanzeige, unter den Tafeln; zu sehen nur beim Spielen mit dem Finger
        var ebene = new CanvasLayer { Name = "Bildschirm", Layer = 5 };
        AddChild(ebene);
        ebene.AddChild(_sticks = new ArkadeTouchSticks(Geraet));
        ebene.AddChild(_knoepfe = new ArkadeTouchKnoepfe(() => _liste));
        _knoepfe.An = false;
        // Proben beginnen mit leerer Liste und speichern nichts: sonst faerbt eine Probe die naechste und den echten Stand
        _besten = Angaben.Length > 0 ? new() : ArkadeBestenTafel.Laden(Kontext);
        _spiel = GD.Load<PackedScene>(Ordner + "main.tscn").Instantiate();
        _spiel.Set("wirt", this);
        AddChild(_spiel);
    }

    private (Vector2I, Window.ContentScaleModeEnum, Window.ContentScaleAspectEnum, Viewport.Msaa, float, Viewport.Scaling3DModeEnum)? _vorher;

    public override void _ExitTree()
    {
        if (_vorher is var (g, m, a, k, s, sm))
        {
            var f = GetWindow();
            (f.ContentScaleSize, f.ContentScaleMode, f.ContentScaleAspect) = (g, m, a);
            (GetViewport().Msaa3D, GetViewport().Scaling3DScale, GetViewport().Scaling3DMode) = (k, s, sm);
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
    }

    // ---------------------------------------------------------------- Kontext
    public string Speicherort() => Kontext.Speicherort;

    public float TonLaut() => Kontext.Ton;

    public float MusikLaut() => Kontext.Musik;

    /// <summary>0 niedrig (Lenovo), 1 mittel, 2 hoch.</summary>
    public int Grafik() => (int)Kontext.Grafik;

    public bool Finger() => Kontext.Touch;

    public void Protokoll(string zeile) => Kontext.Protokoll?.Invoke(zeile);

    /// <summary>Nur Proben: Geraet 0 gilt als echtes Gamepad (im Container ist keins angeschlossen); <paramref name="alt"/> = alte Eingabe ohne Achsenwache (Gegenprobe).</summary>
    public void GamepadProbe(bool echt, bool alt)
    {
        ArkadeEingabe.EchtesGamepadFuerProbe = echt ? _ => true : null;
        ArkadeEingabe.OhneAchsenwache = alt;
        ArkadeEingabe.GeraetGewechselt(0);
    }

    /// <summary>Nur Proben (ARK-86a): Geraet 0 ist ein Modell, das Godot nicht kennt; <paramref name="android"/> = am Android-Tablet, sonst am PC.</summary>
    public void TabletProbe(bool android)
    {
        ArkadeEingabe.EchtesGamepadFuerProbe = _ => false;
        ArkadeEingabe.AndroidFuerProbe = android;
        ArkadeEingabe.OhneAchsenwache = false;
        ArkadeEingabe.GeraetGewechselt(0);
    }

    /// <summary>Die Starttafel ist zu: die Lautstaerke kommt noch einmal sanft hoch.</summary>
    public void Sanft() => SanftAnfangen();

    /// <summary>Das Spiel wird verlassen (Pause „Beenden“ oder Fenster zu).</summary>
    public void Ende(int punkte) => Beenden(punkte);

    // ---------------------------------------------------------------- Eingabe
    /// <summary>Gehen: x nach rechts, y nach vorn (Tasten, Bildschirmknoepfe, linker Stick).</summary>
    public Vector2 Richtung() => ArkadeEingabe.Richtung();

    /// <summary>Blick: x nach rechts, y nach oben (Pfeiltasten, rechter Stick).</summary>
    public Vector2 Blick() => ArkadeEingabe.Ziel();

    /// <summary>Aktion der Grundlage zu einer Aufgabe des Mech-Spiels (fuer <c>Input.is_action_pressed</c>).</summary>
    public string Aktion(string aufgabe) => Aufgaben.TryGetValue(aufgabe, out var a) ? a : aufgabe;

    /// <summary>Womit eine Aufgabe gerade ausgeloest wird (Text fuer die Starttafel und die Pause), aus der echten Belegung.</summary>
    public string Womit(string aufgabe, bool controller)
    {
        var z = ArkadeEingabe.Zeichen(Aktion(aufgabe), controller ? ArkadeGeraet.Art.Controller : ArkadeGeraet.Art.Tastatur);
        return string.Join(" / ", z.Select(e => e.Text));
    }

    /// <summary>Mit dem Finger gespielt (zuletzt benutzt)?</summary>
    public bool FingerJetzt() => Geraet.Jetzt == ArkadeGeraet.Art.Finger;

    /// <summary>
    /// Bedienung mit dem Finger, je Bild aus dem Kampf: <paramref name="an"/> = es wird gerade gesteuert (keine Tafel offen). Jeder Knopf ist
    /// [Aufgabe, Text, Mitte, Halbmesser, als Ereignis], die Sticks sind [Flaeche, Mitte] links und rechts, <paramref name="gross"/> ihr Durchmesser.
    /// </summary>
    public void Bildschirm(bool an, Godot.Collections.Array knoepfe, Godot.Collections.Array sticks, float gross)
    {
        _liste.Clear();
        if (an)
        {
            foreach (var k in knoepfe.Select(k => k.AsGodotArray()))
            {
                _liste.Add(new ArkadeKnopf(Aktion(k[0].AsString()), k[1].AsString(), k[2].AsVector2(), k[3].AsSingle(), AlsEreignis: k[4].AsBool()));
            }
            _sticks.Legen(sticks[0].AsRect2(), sticks[1].AsVector2(), sticks[2].AsRect2(), sticks[3].AsVector2(), gross);
        }
        (_sticks.An, _knoepfe.An) = (an, an && FingerJetzt());
        _sticks.Zielt = true;
    }

    /// <summary>Mit dem Controller gespielt (zuletzt benutzt)?</summary>
    public bool Controller() => Geraet.Jetzt == ArkadeGeraet.Art.Controller;

    // ---------------------------------------------------------------- Bestenliste (Weisung ARK-39, MX-W22)
    /// <summary>
    /// Bestwerte B der Kaempfe in Reihenfolge der Leiter (Sekunden, belegt im echten Spiel, Untergrenze darunter) und B der ganzen Leiter.
    /// Die Abschnitte heissen „0“, „1“, … und <see cref="ArkadeBestenstand.DurchlaufSchluessel"/>.
    /// </summary>
    public void Bestwerte(double[] kaempfe, double leiter)
    {
        _reihe = [.. Enumerable.Range(0, kaempfe.Length).Select(i => i.ToString(System.Globalization.CultureInfo.InvariantCulture))];
        _bestwerte = [.. kaempfe, leiter];
        for (var i = 0; i < _bestwerte.Length; i++)
        {
            var s = Schluessel(i);
            _besten = _besten.Mit(s, _besten.Liste(s, _bestwerte[i], ArkadeWertung.Zeit));
        }
    }

    private string Schluessel(int nr) => nr < _reihe.Length ? _reihe[nr] : ArkadeBestenstand.DurchlaufSchluessel;

    /// <summary>Ein Kampf beginnt (die ganze Leiter beginnt mit dem ersten, solange keine laeuft).</summary>
    public void Anfangen(int nr) => _besten = _besten with { Uhr = _besten.Uhr.Anfangen(Schluessel(nr), _reihe) };

    /// <summary>
    /// Ein Kampf ist vorbei: Zeit des Versuchs, gewonnen oder nicht. Rueckgabe (nur bei Sieg): zeit (mit Fehlversuchen), best, platz, neu,
    /// dazu leiter und leiterplatz, wenn die ganze Leiter damit geschafft ist.
    /// </summary>
    public Dictionary Ergebnis(int nr, double sekunden, bool sieg, string name)
    {
        var s = Schluessel(nr);
        var r = new Dictionary();
        if (!sieg)
        {
            _besten = _besten with { Uhr = _besten.Uhr.Zaehlen(s, sekunden, _reihe) };
        }
        else
        {
            var (uhr, zeit, durchlauf) = _besten.Uhr.Geschafft(s, sekunden, _reihe);
            _besten = _besten with { Uhr = uhr };
            var (liste, e) = _besten.Liste(s, _bestwerte[nr], ArkadeWertung.Zeit).Eintragen(zeit, ArkadeBestenTafel.Heute(), Spielername(name));
            _besten = _besten.Mit(s, liste);
            (r["zeit"], r["best"], r["platz"], r["neu"]) = (zeit, e.Bestwert, e.Platz, e.NeueBestzeit);
            if (durchlauf is { } d)
            {
                var l = Schluessel(_reihe.Length);
                var (ll, le) = _besten.Liste(l, _bestwerte[^1], ArkadeWertung.Zeit).Eintragen(d, ArkadeBestenTafel.Heute(), Spielername(name));
                _besten = _besten.Mit(l, ll);
                (r["leiter"], r["leiterplatz"]) = (d, le.Platz);
            }
        }
        if (Angaben.Length == 0)
        {
            ArkadeBestenTafel.Speichern(Kontext, _besten);
        }
        return r;
    }

    private static string Spielername(string name) => string.IsNullOrWhiteSpace(name) ? ArkadeBestenliste.EigenerName : name.Trim();

    /// <summary>Die Liste eines Kampfes (nr = Anzahl Kaempfe: ganze Leiter) als Tabelle der Grundlage; <paramref name="neu"/> = markierter Platz.</summary>
    public Control Tafel(int nr, int schrift, int neu) => Tafel(_besten.Liste(Schluessel(nr), _bestwerte[nr], ArkadeWertung.Zeit), schrift, neu);

    private static ArkadeBestenTafel Tafel(ArkadeBestenliste liste, int schrift, int neu)
    {
        var t = new ArkadeBestenTafel();
        t.Fuellen(liste, schrift, neu);
        return t;
    }

    /// <summary>Eigene Bestzeit eines Kampfes und ihr Platz (best 0 = noch keine).</summary>
    public Dictionary Eigen(int nr)
    {
        var l = _besten.Liste(Schluessel(nr), _bestwerte[nr], ArkadeWertung.Zeit);
        var vor = l.Eintraege.Count(e => e.Wert < l.EigenerBestwert);      // PlatzFuer gilt fuer neue Zeiten: die eigene steht schon in der Liste und zaehlte sich selbst mit (Platz 1 hiess dann 2)
        return new Dictionary { ["best"] = l.EigenerBestwert, ["platz"] = l.EigenerBestwert > 0 && vor < ArkadeBestenliste.Plaetze ? vor + 1 : 0 };
    }

    /// <summary>Werte der Liste eines Kampfes (fuer Proben): Sekunden der zehn Plaetze.</summary>
    public double[] Werte(int nr) => [.. _besten.Liste(Schluessel(nr), _bestwerte[nr], ArkadeWertung.Zeit).Eintraege.Select(e => e.Wert)];

    /// <summary>Wie die Grundlage einen Wert zeigt (m:ss).</summary>
    public static string ZeitText(double s) => ArkadeBestenliste.Text(s, ArkadeWertung.Zeit);
}
