using System.Globalization;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3: Schreibtischtest wie Views/EchtSchreibtischTeil der App (A 1.20.0, Weisung P12-446, Entwurf P12-267 Bilder 01, 02 und 04):
/// Raster wie auf Papier. Spalte "Zeile" (Zeile im Code) bleibt beim seitlichen Wischen links stehen, je Variable eine Spalte, dazu
/// "Ausgabe". Vorgegebenes steht grau, offene Zellen sind Kaestchen; Eingabetaste oder Tab springt zur naechsten offenen Zelle, die
/// Zeile mit dem Fokus ist gelb markiert (und ueber <see cref="ZeileGewaehlt"/> im Code). Nach dem Abgeben (<c>bewertet</c>) ist jedes
/// Kaestchen gruen oder rot, bei Rot steht der richtige Wert darunter. Rollen zum Kaestchen mit Fokus, Einrasten auf einen
/// Spaltenanfang und Einpassen ganzer Spalten wie die App (Weisung P12-448 Funde A und B). Godot: das Raster ist ein eigener Behaelter
/// (<see cref="SchreibtischRaster"/>) statt des Grid der App, die feste Spalte setzt er selbst an den Versatz.
/// </summary>
internal sealed partial class EchtSchreibtischTeil : VBoxContainer
{
    private readonly Palette _p;
    private readonly EchtAntwort _a;
    private readonly SchreibtischRaster _raster;
    private readonly ScrollContainer _rollen;
    private readonly Label _wischen;
    private readonly List<(Label Nummer, ColorRect Links)> _zeilen = [];
    private readonly List<LineEdit> _felder = [];
    private readonly Dictionary<LineEdit, int> _spalte = [];
    private readonly Godot.Timer _einrasten = new() { WaitTime = 0.2, OneShot = true };
    private int _gewaehlt = -1;
    private bool _selbstGerollt;

    /// <summary>
    /// <paramref name="wert"/>: Eingabe einer Zelle (Schritt, Spalte); <paramref name="feld"/>: meldet jedes Eingabefeld mit
    /// Schritt und Spalte (zum Speichern; Name fuer den Screenreader in <c>AccessibilityName</c>); null = bewertet (nur lesen).
    /// <paramref name="flaeche"/>: Farbe der festen Spalte (Flaeche der Karte darunter; "card" oder "card_alt", auch mit "Pinsel."
    /// wie in der App).
    /// </summary>
    public EchtSchreibtischTeil(Palette p, EchtAntwort a, Func<int, int, string> wert, Action<LineEdit, int, int>? feld, IReadOnlyList<bool>? richtig = null,
        string flaeche = "card")
    {
        _p = p;
        _a = a;
        flaeche = flaeche.StartsWith("Pinsel.", StringComparison.Ordinal) ? flaeche["Pinsel.".Length..] : flaeche;
        AddThemeConstantOverride("separation", 2);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var bewertet = feld is null;
        _raster = new SchreibtischRaster(p, a.Spalten.Count + 1);
        // Kopf: "Zeile" fest links, Flaeche ueber alle Spalten zeichnet das Raster
        _raster.Fest(Fest(Kopf(EchtTexte.SchreibtischZeile), "card_hi", "border_hi", null), 0);
        for (var s = 0; s < a.Spalten.Count; s++)
        {
            _raster.Zelle(Kopf(a.Spalten[s]), 0, s + 1);
        }
        var k = 0;
        for (var z = 0; z < a.Schritte.Count; z++)
        {
            var schritt = a.Schritte[z];
            var reihe = z + 1;
            var nummer = Mitte(AppStil.Zeile(schritt.Zeile.ToString(CultureInfo.InvariantCulture), AppStil.Normal, true, F("accent")));
            var links = new ColorRect { Color = F("yellow") with { A = 0.16f }, Visible = false, MouseFilter = MouseFilterEnum.Ignore };
            _zeilen.Add((nummer, links));
            _raster.Fest(Fest(nummer, flaeche, "border", links), reihe);
            for (var s = 0; s < schritt.Werte.Count; s++)
            {
                var zelle = schritt.Werte[s];
                Control inhalt;
                if (!zelle.Offen)
                {
                    inhalt = Mitte(AppStil.Zeile(zelle.Fest!, AppStil.Normal, false, F("text_soft")));
                }
                else if (bewertet)
                {
                    inhalt = Bewertet(wert(z, s), richtig is not null && k < richtig.Count && richtig[k], zelle.Loesung[0]);
                    k++;
                }
                else
                {
                    var zz = z;
                    var box = Kaestchen(wert(z, s));
                    var name = EchtSchreibtisch.ZellName(a, z, s);
                    void Benennen() => box.AccessibilityName = name + (box.Text.Trim().Length == 0 ? EchtTexte.SchreibtischLeer : "");
                    Benennen();
                    box.TextChanged += _ => Benennen();
                    // Weisung P12-448 Fund A: Kaestchen mit Fokus ganz sichtbar (nicht unter der festen Spalte), tuerkiser Rahmen
                    var ring = new Panel { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
                    var ringStil = new StyleBoxFlat { DrawCenter = false, BorderColor = F("cyan"), AntiAliasing = true };
                    ringStil.SetBorderWidthAll(2);
                    ringStil.SetCornerRadiusAll(10);
                    ring.AddThemeStyleboxOverride("panel", ringStil);
                    box.AddChild(ring);
                    ring.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
                    ring.OffsetLeft = ring.OffsetTop = -3;
                    ring.OffsetRight = ring.OffsetBottom = 3;
                    box.FocusEntered += () =>
                    {
                        ring.Visible = true;
                        Waehlen(zz);
                        Zeigen(box);
                        InSicht(box);
                        // vor dem ersten Layout (Fokus beim Oeffnen) noch einmal, sobald die Groessen feststehen
                        Callable.From(() =>
                        {
                            if (IsInstanceValid(box) && box.HasFocus())
                            {
                                Zeigen(box);
                            }
                        }).CallDeferred();
                    };
                    box.FocusExited += () => ring.Visible = false;
                    box.TextSubmitted += _ => Weiter(box);
                    _felder.Add(box);
                    _spalte[box] = s + 1;
                    feld!(box, z, s);
                    inhalt = Mitte(box);
                }
                _raster.Zelle(inhalt, reihe, s + 1);
            }
        }
        _rollen = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        _rollen.AddChild(_raster);
        _wischen = AppStil.Text("", AppStil.Klein, false, F("muted"));
        _wischen.HorizontalAlignment = HorizontalAlignment.Right;
        _wischen.Visible = false;
        AddChild(_rollen);
        AddChild(_wischen);
        AddChild(_einrasten);
        _rollen.GetHScrollBar().ValueChanged += _ =>
        {
            Anpassen();
            // nach dem Wischen auf den Anfang einer Spalte einrasten (nie ein Wert mitten im Wort abgeschnitten, Fund B)
            if (!_selbstGerollt)
            {
                _einrasten.Stop();
                _einrasten.Start();
            }
        };
        _rollen.Resized += Anpassen;
        _raster.Sortiert += () => Callable.From(() =>
        {
            if (IsInstanceValid(this))
            {
                Anpassen();
                Einpassen();
            }
        }).CallDeferred();
        Resized += Einpassen;
        _einrasten.Timeout += Einrasten;
        VisibilityChanged += () =>
        {
            // Sammelliste 543: auch beim Zeigen/Verstecken der Seite
            if (!IsVisibleInTree())
            {
                _einrasten.Stop();
            }
        };
    }

    private Color F(string n) => AppStil.F(_p, n);

    /// <summary>Linke Kante je Spalte im Raster und ihre Breite (nach dem Layout).</summary>
    private (double[] X, double[] B) Spalten()
    {
        var b = _raster.Breiten;
        var x = new double[b.Length];
        for (var c = 1; c < b.Length; c++)
        {
            x[c] = x[c - 1] + b[c - 1];
        }
        return (x, b.Select(w => (double)w).ToArray());
    }

    private double Versatz => _rollen.ScrollHorizontal;

    private double Sicht => _rollen.Size.X;

    private void RollenAuf(double versatz)
    {
        var hoechst = Math.Max(0, _raster.Size.X - Sicht);
        versatz = Math.Clamp(versatz, 0, hoechst);
        if (Math.Abs(versatz - Versatz) < 0.5)
        {
            return;
        }
        _selbstGerollt = true;
        _rollen.ScrollHorizontal = (int)Math.Round(versatz);
        _selbstGerollt = false;
    }

    /// <summary>Versatz auf den Anfang einer Spalte direkt rechts der festen Spalte „Zeile“ setzen (naechstgelegener).</summary>
    private void Einrasten()
    {
        if (_raster.Breiten.Length < 2)
        {
            return;
        }
        var (x, _) = Spalten();
        var fest = x[1];
        var o = Versatz;
        var bester = 0.0;
        for (var c = 1; c < x.Length; c++)
        {
            var kandidat = x[c] - fest;
            if (Math.Abs(kandidat - o) < Math.Abs(bester - o))
            {
                bester = kandidat;
            }
        }
        RollenAuf(bester);
        Einpassen();
    }

    /// <summary>
    /// Fund A (Weisung P12-448): seitlich so weit rollen, dass das Kaestchen ganz sichtbar ist und nicht unter der festen Spalte
    /// liegt; der Versatz bleibt am Anfang einer Spalte.
    /// </summary>
    private void Zeigen(LineEdit box)
    {
        if (!_spalte.TryGetValue(box, out var c) || Sicht <= 0 || _raster.Breiten.Length <= c)
        {
            return;
        }
        var (x, b) = Spalten();
        var fest = x[1];
        var o = Versatz;
        // sichtbar wird hoechstens die ganze Breite des Teils (Einpassen kuerzt danach auf ganze Spalten)
        var sicht = Math.Max(Sicht, Size.X);
        if (x[c] < o + fest - 0.5)
        {
            o = x[c] - fest;
        }
        else if (x[c] + b[c] > o + sicht + 0.5 || x[c] + b[c] > o + Sicht + 0.5)
        {
            // so wenig wie noetig, aber auf einen Spaltenanfang
            var k = 1;
            while (k < c && x[k] - fest < o - 0.5)
            {
                k++;
            }
            while (k < c && x[c] + b[c] - x[k] > sicht - fest + 0.5)
            {
                k++;
            }
            o = x[k] - fest;
        }
        RollenAuf(o);
        Einpassen();
    }

    /// <summary>
    /// GU 74: BringIntoView der App beim Fokus. Nach dem GotFocus-Handler (<see cref="Zeigen"/>) rollt Avalonia das Kaestchen selbst
    /// noch so wenig wie noetig in die Sicht des Bildlaufs, und zwar mit der Breite, die er bis zum naechsten Layout noch hat (das
    /// Einpassen aus <see cref="Zeigen"/> wirkt erst dann). Das zaehlt wie Wischen von Hand: danach rastet das Raster nach 200 ms
    /// auf einen Spaltenanfang ein (gemessen in der App, schmal 400x880, Schreibtischtest: Zeigen 280, Fokus 363, Einrasten 368).
    /// Godots follow_focus kaeme vor <see cref="Zeigen"/> und mit dem alten Versatz, darum hier von Hand in derselben Reihenfolge.
    /// </summary>
    private void InSicht(LineEdit box)
    {
        if (Sicht <= 0 || !box.IsInsideTree() || !_raster.IsInsideTree())
        {
            return;
        }
        // Lage im Raster (unabhaengig vom Versatz: das Raster ordnet erst beim naechsten Bild neu)
        var links = (double)(box.GlobalPosition.X - _raster.GlobalPosition.X);
        var rechts = links + box.Size.X;
        var o = Versatz;
        if (rechts > o + Sicht)
        {
            o = rechts - Sicht;
        }
        if (links < o)
        {
            o = links;
        }
        o = Math.Clamp(o, 0, Math.Max(0, _raster.Size.X - Sicht));
        if (Math.Abs(o - Versatz) >= 0.5)
        {
            // nicht ueber RollenAuf: wie die App kein eigenes Rollen, das Einrasten startet
            _rollen.ScrollHorizontal = (int)Math.Round(o);
        }
    }

    /// <summary>
    /// Fund B (Weisung P12-448): wischt das Raster, zeigt es nur ganze Spalten (rechts endet die Flaeche an einer Spaltenkante),
    /// so steht kein Wert und kein „richtig: …“ halb am Rand.
    /// </summary>
    private void Einpassen()
    {
        if (_raster.Breiten.Length < 2)
        {
            return;
        }
        var platz = (double)Size.X;
        var (x, b) = Spalten();
        var gesamt = _raster.Mindestbreite;
        if (platz <= 0 || gesamt <= platz + 0.5)
        {
            if (_rollen.CustomMinimumSize.X != 0 || _rollen.SizeFlagsHorizontal != SizeFlags.ExpandFill)
            {
                _rollen.CustomMinimumSize = Vector2.Zero;
                _rollen.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            }
            return;
        }
        var fest = x[1];
        var o = Versatz;
        var breite = fest;
        for (var c = 1; c < x.Length; c++)
        {
            if (x[c] - fest < o - 0.5)
            {
                continue;
            }
            if (breite + b[c] > platz + 0.5)
            {
                break;
            }
            breite += b[c];
        }
        breite = Math.Max(breite, Math.Min(platz, fest + b[1]));
        if (Math.Abs(_rollen.CustomMinimumSize.X - breite) > 0.5 || _rollen.SizeFlagsHorizontal != SizeFlags.ShrinkBegin)
        {
            _rollen.CustomMinimumSize = new Vector2((float)breite, 0);
            _rollen.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        }
    }

    /// <summary>Gewaehlter Schritt (Fokus in einer seiner Zellen): Schritt ab 0 und Zeile im Code.</summary>
    public event Action<int, int>? ZeileGewaehlt;

    /// <summary>Start-Test: die Eingabefelder in der Reihenfolge der Bedienung (Schritt fuer Schritt).</summary>
    public IReadOnlyList<LineEdit> Felder => _felder;

    /// <summary>Start-Test: gewaehlter Schritt (-1 = keiner) und Text des Hinweises „→ wischen …“ (leer, wenn alles passt).</summary>
    public (int Schritt, string Wischen) ProbeStand => (_gewaehlt, _wischen.Visible ? _wischen.Text : "");

    /// <summary>Start-Test: der seitlich verschiebbare Bereich.</summary>
    public ScrollContainer Rollen => _rollen;

    /// <summary>Schritt waehlen wie ein Fokus in einer seiner Zellen (Probe und Bedienung).</summary>
    public void Waehlen(int schritt)
    {
        if (_gewaehlt == schritt)
        {
            return;
        }
        if (_gewaehlt >= 0)
        {
            _zeilen[_gewaehlt].Links.Visible = false;
            _zeilen[_gewaehlt].Nummer.AddThemeColorOverride("font_color", F("accent"));
        }
        _gewaehlt = schritt;
        _raster.Gewaehlt = schritt < 0 ? -1 : schritt + 1;
        if (schritt >= 0)
        {
            _zeilen[schritt].Links.Visible = true;
            _zeilen[schritt].Nummer.AddThemeColorOverride("font_color", F("yellow"));
            ZeileGewaehlt?.Invoke(schritt, _a.Schritte[schritt].Zeile);
        }
    }

    /// <summary>Eingabetaste: naechste offene Zelle (nach der letzten bleibt der Fokus).</summary>
    public void Weiter(LineEdit von)
    {
        var i = _felder.IndexOf(von);
        if (i >= 0 && i + 1 < _felder.Count)
        {
            _felder[i + 1].GrabFocus();
        }
    }

    /// <summary>Kopf einer Spalte: Normal, fett, text, ohne Umbruch, mittig.</summary>
    private Control Kopf(string text) => Mitte(AppStil.Zeile(text, AppStil.Normal, true, F("text")));

    /// <summary>Inhalt einer Zelle mittig (die Zelle bekommt Rand 10/7 vom Raster).</summary>
    private static T Mitte<T>(T c) where T : Control
    {
        c.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        c.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (c is Label l)
        {
            l.HorizontalAlignment = HorizontalAlignment.Center;
            l.VerticalAlignment = VerticalAlignment.Center;
        }
        return c;
    }

    /// <summary>
    /// Zelle der festen Spalte "Zeile": deckende Flaeche mit Linie unten (border, im Kopf border_hi), Rand 16/7; bleibt beim Wischen
    /// links stehen. <paramref name="links"/>: gelbe Markierung der gewaehlten Zeile ueber die ganze Zelle.
    /// </summary>
    private PanelContainer Fest(Control inhalt, string flaeche, string linie, ColorRect? links)
    {
        var stil = new StyleBoxFlat { BgColor = F(flaeche), BorderColor = F(linie), BorderWidthBottom = 1 };
        stil.ContentMarginBottom = 1;
        var zelle = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
        zelle.AddThemeStyleboxOverride("panel", stil);
        if (links is not null)
        {
            zelle.AddChild(links);
        }
        var rand = new MarginContainer();
        rand.AddThemeConstantOverride("margin_left", 16);
        rand.AddThemeConstantOverride("margin_right", 16);
        rand.AddThemeConstantOverride("margin_top", 7);
        rand.AddThemeConstantOverride("margin_bottom", 7);
        rand.AddChild(inhalt);
        zelle.AddChild(rand);
        return zelle;
    }

    /// <summary>TextBox der App: card_alt, Schrift text Normal, mittig, Innenabstand 6/4, Ecken 8, Breite 68 (waechst mit der Schrift).</summary>
    private LineEdit Kaestchen(string text)
    {
        var box = new LineEdit { Text = text, Alignment = HorizontalAlignment.Center };
        box.AddThemeConstantOverride("minimum_character_width", 0);
        AppStil.Schrift(box, AppStil.Normal, false);
        var rand = _p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f);
        var normal = AppStil.Kasten(F("card_alt"), rand, 1, 8, 6, 4);
        box.AddThemeStyleboxOverride("normal", normal);
        box.AddThemeStyleboxOverride("read_only", normal);
        box.AddThemeStyleboxOverride("focus", AppStil.Kasten(_p.Hell ? Colors.White : Colors.Black, AppStil.Akzent(), 2, 8, 5, 3));
        box.AddThemeColorOverride("font_color", F("text"));
        box.AddThemeColorOverride("caret_color", F("text"));
        box.CustomMinimumSize = new Vector2(RechnerTeile.Breite(68), 32);
        return box;
    }

    private VBoxContainer Bewertet(string eingabe, bool ok, string erwartet)
    {
        var farbe = F(ok ? "green" : "red");
        var text = AppStil.Zeile(eingabe.Trim().Length > 0 ? eingabe : EchtTexte.SchreibtischLeerZelle, AppStil.Normal, false, F(ok ? "green" : "text"));
        text.HorizontalAlignment = HorizontalAlignment.Center;
        // Flaeche leicht in der Farbe (wie im Entwurf, Deckkraft 0,14), Rand 1 in der Farbe, Text bleibt gut lesbar
        var kasten = new PanelContainer
        {
            CustomMinimumSize = new Vector2(RechnerTeile.Breite(68), 0),
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            AccessibilityName = (ok ? EchtTexte.Richtig : EchtTexte.Falsch) + ": " + eingabe,
        };
        kasten.AddThemeStyleboxOverride("panel", AppStil.Kasten(farbe with { A = 0.14f }, farbe, 1, 8, 8, 3));
        kasten.AddChild(text);
        var zelle = AppStil.Stapel(2);
        zelle.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        zelle.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        zelle.AddChild(kasten);
        if (!ok)
        {
            var richtig = AppStil.Zeile(Beschriftungen.Einsetzen(EchtTexte.SchreibtischRichtigWert, erwartet), AppStil.Klein, false, F("muted"));
            richtig.HorizontalAlignment = HorizontalAlignment.Center;
            zelle.AddChild(richtig);
        }
        return zelle;
    }

    private (double Versatz, double Breite, double Platz) _angepasst = (-1, -1, -1);

    /// <summary>Feste Spalte mitschieben und den Hinweis „→ wischen (Spalten …)“ setzen.</summary>
    private void Anpassen()
    {
        var versatz = Versatz;
        var jetzt = (versatz, (double)_raster.Size.X, Sicht);
        if (jetzt == _angepasst || Sicht <= 0)
        {
            return;
        }
        _angepasst = jetzt;
        _raster.Versatz = (float)versatz;
        var b = _raster.Breiten;
        var rechts = versatz + Sicht;
        var links = versatz + (b.Length > 0 ? b[0] : 0);
        var verdeckt = new List<string>();
        var x = 0.0;
        for (var c = 0; c < b.Length; c++)
        {
            var breite = b[c];
            if (c > 0 && (x + breite > rechts + 0.5 || x < links - 0.5))
            {
                verdeckt.Add(_a.Spalten[c - 1]);
            }
            x += breite;
        }
        var wischen = verdeckt.Count > 0;
        _wischen.Text = wischen ? Beschriftungen.Einsetzen(EchtTexte.SchreibtischWischen, string.Join(", ", verdeckt)) : "";
        if (_wischen.Visible != wischen)
        {
            _wischen.Visible = wischen;
            // Platz unter der letzten Zeile fuer die waagrechte Scrollleiste (Layoutpruefung 9, Dialog.RandFuerLeiste der App)
            _raster.UntenFrei = wischen ? 12 : 0;
        }
    }
}

/// <summary>
/// Raster des Schreibtischtests (Grid der App: Spalte 0 Auto, je Variable eine Spalte 1*, Zeilen Auto). Jede Zelle bekommt Rand 10/7;
/// die Spalten sind mindestens so breit wie ihr Inhalt, der Rest verteilt sich gleich auf die Variablen-Spalten (Stern wie Avalonia).
/// Hinter den Zellen zeichnet es die Kopf-Flaeche (card_hi, Linie border_hi), die Trennlinien (border) und die gelbe Markierung der
/// gewaehlten Zeile (Deckkraft 0,16); die Zellen der festen Spalte stehen am <see cref="Versatz"/> ueber den anderen.
/// </summary>
internal sealed partial class SchreibtischRaster : Container
{
    private readonly Palette _p;
    private readonly int _spalten;
    private readonly List<(Control Zelle, int Reihe, int Spalte)> _zellen = [];
    private readonly List<(Control Zelle, int Reihe)> _fest = [];
    private float[] _hoehen = [];
    private float _versatz;
    private int _gewaehlt = -1;
    private float _untenFrei;

    public SchreibtischRaster(Palette p, int spalten)
    {
        _p = p;
        _spalten = spalten;
        Breiten = new float[spalten];
        MouseFilter = MouseFilterEnum.Pass;
    }

    /// <summary>Breite je Spalte nach dem letzten Ordnen (ActualWidth der App).</summary>
    public float[] Breiten { get; private set; }

    /// <summary>Summe der Mindestbreiten (DesiredSize der App unter unendlicher Breite).</summary>
    public double Mindestbreite => MindestBreiten().Sum();

    /// <summary>Nach jedem Ordnen der Zellen.</summary>
    public event Action? Sortiert;

    /// <summary>Seitlicher Versatz des Bildlaufs: dort steht die feste Spalte.</summary>
    public float Versatz
    {
        get => _versatz;
        set
        {
            if (Math.Abs(_versatz - value) > 0.01f)
            {
                _versatz = value;
                QueueSort();
            }
        }
    }

    /// <summary>Gewaehlte Reihe im Raster (Kopf = 0, -1 = keine).</summary>
    public int Gewaehlt
    {
        get => _gewaehlt;
        set
        {
            _gewaehlt = value;
            QueueRedraw();
        }
    }

    /// <summary>Platz unter der letzten Zeile (fuer die Scrollleiste).</summary>
    public float UntenFrei
    {
        get => _untenFrei;
        set
        {
            _untenFrei = value;
            UpdateMinimumSize();
        }
    }

    public void Zelle(Control inhalt, int reihe, int spalte)
    {
        // Rand ueber einen Rahmen (Border Padding 10/7 der App)
        var rand = new MarginContainer { MouseFilter = MouseFilterEnum.Pass };
        rand.AddThemeConstantOverride("margin_left", 10);
        rand.AddThemeConstantOverride("margin_right", 10);
        rand.AddThemeConstantOverride("margin_top", 7);
        rand.AddThemeConstantOverride("margin_bottom", 7);
        rand.AddChild(inhalt);
        _zellen.Add((rand, reihe, spalte));
        AddChild(rand);
        // die feste Spalte bleibt zuletzt (zeichnet ueber den anderen, ZIndex 2 der App)
        foreach (var (f, _) in _fest)
        {
            MoveChild(f, -1);
        }
    }

    public void Fest(Control zelle, int reihe)
    {
        _fest.Add((zelle, reihe));
        AddChild(zelle);
    }

    private int Reihen => Math.Max(_zellen.Select(z => z.Reihe + 1).DefaultIfEmpty(0).Max(), _fest.Select(f => f.Reihe + 1).DefaultIfEmpty(0).Max());

    private float[] MindestBreiten()
    {
        var b = new float[_spalten];
        foreach (var (z, _, s) in _zellen)
        {
            b[s] = Math.Max(b[s], z.GetCombinedMinimumSize().X);
        }
        foreach (var (f, _) in _fest)
        {
            b[0] = Math.Max(b[0], f.GetCombinedMinimumSize().X);
        }
        return b;
    }

    private float[] MindestHoehen()
    {
        var h = new float[Reihen];
        foreach (var (z, r, _) in _zellen)
        {
            h[r] = Math.Max(h[r], z.GetCombinedMinimumSize().Y);
        }
        foreach (var (f, r) in _fest)
        {
            h[r] = Math.Max(h[r], f.GetCombinedMinimumSize().Y);
        }
        return h;
    }

    public override Vector2 _GetMinimumSize() => new(MindestBreiten().Sum(), MindestHoehen().Sum() + _untenFrei);

    public override void _Notification(int what)
    {
        if (what != NotificationSortChildren)
        {
            return;
        }
        var b = MindestBreiten();
        // Stern: der Rest gleich auf die Variablen-Spalten; eine Spalte mit breiterem Inhalt behaelt ihre Breite
        var frei = new HashSet<int>(Enumerable.Range(1, _spalten - 1));
        while (frei.Count > 0)
        {
            var rest = Size.X - b[0] - Enumerable.Range(1, _spalten - 1).Where(c => !frei.Contains(c)).Sum(c => b[c]);
            var anteil = rest / frei.Count;
            var zuBreit = frei.Where(c => b[c] > anteil).ToList();
            if (zuBreit.Count == 0)
            {
                foreach (var c in frei)
                {
                    b[c] = Math.Max(b[c], anteil);
                }
                break;
            }
            frei.ExceptWith(zuBreit);
        }
        var h = MindestHoehen();
        var x = new float[_spalten];
        for (var c = 1; c < _spalten; c++)
        {
            x[c] = x[c - 1] + b[c - 1];
        }
        var y = new float[h.Length];
        for (var r = 1; r < h.Length; r++)
        {
            y[r] = y[r - 1] + h[r - 1];
        }
        foreach (var (z, r, s) in _zellen)
        {
            FitChildInRect(z, new Rect2(x[s], y[r], b[s], h[r]));
        }
        foreach (var (f, r) in _fest)
        {
            FitChildInRect(f, new Rect2(_versatz, y[r], b[0], h[r]));
        }
        Breiten = b;
        _hoehen = h;
        QueueRedraw();
        Sortiert?.Invoke();
    }

    public override void _Draw()
    {
        var y = 0f;
        for (var r = 0; r < _hoehen.Length; r++)
        {
            var h = _hoehen[r];
            if (r == 0)
            {
                DrawRect(new Rect2(0, 0, Size.X, h), AppStil.F(_p, "card_hi"));
            }
            if (r == _gewaehlt)
            {
                DrawRect(new Rect2(0, y, Size.X, h), AppStil.F(_p, "yellow") with { A = 0.16f });
            }
            DrawRect(new Rect2(0, y + h - 1, Size.X, 1), AppStil.F(_p, r == 0 ? "border_hi" : "border"));
            y += h;
        }
    }
}
