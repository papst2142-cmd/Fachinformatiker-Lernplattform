using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Hilfe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotLernen.Seiten;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen;

/// <summary>
/// U2 (EE-W33/GU-45cm, GU 70): Rundgang wie Views/RundgangEbene der App als Ebene ueber dem ganzen Fenster (Klicks gehen nicht durch),
/// unter den Dialogen (Ebene 40, Dialoge 50). Ablauf, Entwurf, Speichern und Tab-Reihenfolge kommen unveraendert aus
/// <see cref="RundgangAblauf"/> (Core), geschrieben wird ueber denselben <see cref="Zustand"/> wie in der App. Bild wie die App:
/// abgedunkelte Flaeche (schwarz 0x99), Karte hoechstens 640 breit (Rand 14 seitlich, 24 oben und unten, senkrecht mittig, rollt bei
/// wenig Hoehe), Rahmen 2 in accent, Ecken 22, Innenabstand 16; Kopf "RUNDGANG · SCHRITT n VON 5" mit Seitenpunkten, Titel, Text,
/// auf Seite 5 die Einrichtung (Name, Rahmenplan-Schalter, Termine, Fehlerzeile), Knopfzeile wie KnopfReihe, am PC die Tastenzeile.
/// Tastatur wie die App: Tab/Umschalt+Tab ringfoermig, Eingabe/Leertaste loest aus bzw. schaltet um, Eingabe im Textfeld speichert
/// (Seite 5), Esc, Controller-Zurueck und die Zurueck-Geste ueberspringen. Godot-Bausteine: CanvasLayer, Container, LineEdit, Schalter.
/// </summary>
internal sealed partial class RundgangEbene : Control
{
    private static readonly bool Pc = !OperatingSystem.IsAndroid();

    /// <summary>Gerade offener Rundgang (ein Rundgang zur Zeit).</summary>
    public static RundgangEbene? Offen { get; private set; }

    /// <summary>Nach "Speichern und loslegen" (wie MainView.Neu der App: Optionen und Dashboard zeigen die neuen Werte).</summary>
    public static event Action? Gespeichert;

    private readonly RundgangAblauf _ablauf = new(Einrichten.Startwerte(Zustand.Werte));
    private readonly TaskCompletionSource<bool> _fertig = new();
    private readonly Dictionary<RundgangElement, Control> _elemente = [];
    private readonly Palette _p;
    private readonly KartenPlatz _platz = new();
    private CanvasLayer? _schicht;
    private LineEdit? _name;
    private LineEdit? _ap1;
    private LineEdit? _ap2;
    private Label? _fehler;
    private bool _probe;

    private RundgangEbene(Palette p)
    {
        _p = p;
        SetAnchorsPreset(LayoutPreset.FullRect);
        // wie grab_set: Klicks und Ziehen gehen nicht an die Ansicht darunter
        var dunkel = new ColorRect { Color = new Color(0, 0, 0, 0x99 / 255f), MouseFilter = MouseFilterEnum.Stop };
        dunkel.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(dunkel);
        _platz.SetAnchorsPreset(LayoutPreset.FullRect);
        _platz.MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_platz);
    }

    /// <summary>Ablauf (Proben).</summary>
    public RundgangAblauf Ablauf => _ablauf;

    /// <summary>Bedienelemente der gezeigten Seite.</summary>
    public IReadOnlyDictionary<RundgangElement, Control> Elemente => _elemente;

    /// <summary>Geschlossen (Proben).</summary>
    public bool Geschlossen => _fertig.Task.IsCompleted;

    /// <summary>Fehlerzeile der Seite 5, wenn sichtbar.</summary>
    public string? FehlerZeile => _fehler is { Visible: true } f ? f.Text : null;

    /// <summary>Element mit dem Fokus (Proben, Tastaturpruefung).</summary>
    public RundgangElement? FokusElement => Fokus();

    /// <summary>
    /// "Rundgang starten" der Seitenwahl (Hilfe) anbinden. Die Ebene haengt an der Wurzel des Baums, nicht am Rahmen (der Rahmen wird
    /// nach Schrift- und Farbwechsel neu gebaut, Seitenwahl.Neugebaut).
    /// </summary>
    public static void Anbinden(Seitenwahl wahl, Node wirt, Palette p) => wahl.RundgangStarten += () => _ = Starten(wirt, p);

    /// <summary>
    /// Rundgang zeigen; Ergebnis true nach "Speichern und loslegen", false nach Ueberspringen. Ist schon einer offen, kommt dessen
    /// Ergebnis (kein zweiter Rundgang).
    /// </summary>
    public static Task<bool> Starten(Node wirt, Palette p)
    {
        if (Offen is { } offen)
        {
            return offen._fertig.Task;
        }
        return Oeffnen(wirt, p, false)._fertig.Task;
    }

    /// <summary>Probe ohne Bedienung und Bilder: derselbe Rundgang, der nichts speichert. null, wenn schon einer offen ist.</summary>
    public static RundgangEbene? Probe(Node wirt, Palette p) => Offen is null ? Oeffnen(wirt, p, true) : null;

    private static RundgangEbene Oeffnen(Node wirt, Palette p, bool probe)
    {
        var rundgang = new RundgangEbene(p) { _probe = probe, Theme = LernThema.Bauen(p) };
        Offen = rundgang;
        rundgang._schicht = new CanvasLayer { Layer = 40 };
        rundgang._schicht.AddChild(rundgang);
        wirt.GetTree().Root.AddChild(rundgang._schicht);
        FingerWischen.Anmelden(rundgang._schicht);   // EE-W52: auch im Rundgang ueberall wischen
        rundgang.Zeigen();
        return rundgang;
    }

    /// <summary>Seite direkt zeigen (Proben, Bilder).</summary>
    public void Springen(int index)
    {
        Entwurf();
        _ablauf.Springen(index);
        Zeigen();
    }

    /// <summary>Wurzel der Karte (Layoutpruefung).</summary>
    public Control Karte => _platz;

    private void Zeigen()
    {
        foreach (var kind in _platz.GetChildren())
        {
            _platz.RemoveChild(kind);
            kind.QueueFree();
        }
        _elemente.Clear();
        _name = _ap1 = _ap2 = null;
        _fehler = null;
        var seite = _ablauf.Seite;
        var punkte = new HBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        punkte.AddThemeConstantOverride("separation", 6);
        for (var i = 0; i < RundgangAblauf.Anzahl; i++)
        {
            punkte.AddChild(new Punkt(AppStil.F(_p, i == _ablauf.Index ? "accent" : "border_hi")));
        }
        var kopf = new HBoxContainer();
        var kopfText = AppStil.Text(_ablauf.Kopf, AppStil.Klein, true, AppStil.F(_p, "accent"));
        kopfText.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        kopf.AddChild(kopfText);
        kopf.AddChild(punkte);
        var koerper = AppStil.Stapel(10);
        koerper.AddChild(kopf);
        koerper.AddChild(new LernText(seite.Titel, AppStil.Gross, true, AppStil.F(_p, "text")));
        koerper.AddChild(new LernText(seite.Text, AppStil.Normal, false, AppStil.F(_p, "text_soft")));
        if (_ablauf.Letzte)
        {
            koerper.AddChild(EinrichtenTeil());
        }
        koerper.AddChild(Knoepfe());
        if (Geraetetexte.RundgangTasten(Pc) is { } tasten)
        {
            koerper.AddChild(new LernText(tasten, AppStil.Klein, false, AppStil.F(_p, "muted")));
        }
        // FW6 (Sammelliste 61): rechts Platz fuer die Scrollleiste, sonst liegt sie ueber den Seitenpunkten
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        rand.AddThemeConstantOverride("margin_right", 12);
        rand.AddChild(koerper);
        var rollen = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        rollen.AddChild(rand);
        var karte = new PanelContainer { AccessibilityName = RundgangTexte.Titel };
        karte.AddThemeStyleboxOverride("panel", LernThema.Kasten(AppStil.F(_p, "card"), AppStil.F(_p, "accent"), 2, 22, 16));
        karte.AddChild(rollen);
        _platz.Setzen(karte, rand);
        // Fokus: erstes Eingabefeld der Einrichtung, sonst "Weiter"
        if (_elemente.TryGetValue(_ablauf.Reihenfolge[0], out var erstes))
        {
            var ziel = FokusAuf(erstes);
            // erst nach dem Einhaengen; nach einem Seitenwechsel im selben Bild ist das alte Element schon wieder weg
            Callable.From(() =>
            {
                if (IsInstanceValid(ziel) && ziel.IsInsideTree())
                {
                    ziel.GrabFocus();
                }
            }).CallDeferred();
        }
    }

    private Label Beschriftung(string text) => AppStil.Text(Beschriftungen.Gross(text), AppStil.Klein, true, AppStil.F(_p, "muted"));

    private LineEdit Feld(string wert, string platzhalter, string name, int breite)
    {
        var feld = LernTeile.Feld(_p, platzhalter, breite, 600, fluent: true);
        feld.AccessibilityName = name;
        feld.Text = wert;
        feld.EmitSignal(LineEdit.SignalName.TextChanged, wert);   // Breite wie die TextBox der App (waechst mit dem Text)
        return feld;
    }

    private static Control Abstand(Control c, int oben)
    {
        var rand = new MarginContainer();
        rand.AddThemeConstantOverride("margin_top", oben);
        rand.AddChild(c);
        return rand;
    }

    private Control EinrichtenTeil()
    {
        var form = AppStil.Stapel(6);
        form.AddChild(Beschriftung(RundgangTexte.Name));
        _name = Feld(_ablauf.Name, RundgangTexte.NameZusatz, RundgangTexte.Name, 260);
        _elemente[RundgangElement.Name] = _name;
        form.AddChild(_name);
        form.AddChild(Abstand(Beschriftung(RundgangTexte.Plan), 8));
        foreach (var (abschnitt, text) in RahmenplanTexte.AbschnittTexte)
        {
            var schalter = new Schalter(_p, new LernText(text, AppStil.Klein, false, AppStil.F(_p, "text_dim")), text, _ablauf.Abschnitte[abschnitt]);
            schalter.Geschaltet += an => _ablauf.Abschnitte[abschnitt] = an;
            _elemente[abschnitt switch { "B" => RundgangElement.AbschnittB, "D" => RundgangElement.AbschnittD, _ => RundgangElement.AbschnittE }] = schalter;
            form.AddChild(schalter);
        }
        form.AddChild(new LernText(RundgangTexte.PlanHinweis, AppStil.Klein, false, AppStil.F(_p, "muted")));
        form.AddChild(Abstand(Beschriftung(RundgangTexte.Termine), 8));
        var reihe = AppStil.Umbruch(0, 0);
        foreach (var (element, text, wert) in new[]
        {
            (RundgangElement.TerminAp1, RahmenplanTexte.TerminAp1, _ablauf.TerminAp1),
            (RundgangElement.TerminAp2, RahmenplanTexte.TerminAp2, _ablauf.TerminAp2),
        })
        {
            var feld = Feld(wert, "", text, 130);      // kein Platzhalter "TT.MM.JJJJ" (N12)
            _elemente[element] = feld;
            if (element == RundgangElement.TerminAp1)
            {
                _ap1 = feld;
            }
            else
            {
                _ap2 = feld;
            }
            var paar = new HBoxContainer();
            paar.AddThemeConstantOverride("separation", 10);
            var beschriftung = AppStil.Text(text, AppStil.Klein, false, AppStil.F(_p, "text_dim"));
            beschriftung.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            beschriftung.AutowrapMode = TextServer.AutowrapMode.Off;
            feld.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            paar.AddChild(beschriftung);
            paar.AddChild(feld);
            var rand = new MarginContainer();
            rand.AddThemeConstantOverride("margin_right", 28);
            rand.AddThemeConstantOverride("margin_bottom", 6);
            rand.AddChild(paar);
            reihe.AddChild(rand);
        }
        form.AddChild(reihe);
        form.AddChild(new LernText(HilfeTexte.TermineHinweis, AppStil.Klein, false, AppStil.F(_p, "muted")));
        _fehler = new LernText(_ablauf.Fehler ?? "", AppStil.Klein, false, AppStil.F(_p, "red")) { Visible = _ablauf.Fehler is not null };
        form.AddChild(_fehler);
        return Abstand(form, 6);
    }

    private Control Knoepfe()
    {
        var weiter = LernTeile.Knopf(_ablauf.Letzte ? RundgangTexte.Fertig : RundgangTexte.Weiter, true, _p);
        weiter.Pressed += Fertig;
        _elemente[_ablauf.Letzte ? RundgangElement.Fertig : RundgangElement.Weiter] = weiter;
        var ueberspringen = LernTeile.Knopf(RundgangTexte.Ueberspringen, false, _p);
        ueberspringen.Pressed += Ueberspringen;
        _elemente[RundgangElement.Ueberspringen] = ueberspringen;
        Button? zurueck = null;
        if (_ablauf.Index > 0)
        {
            zurueck = LernTeile.Knopf(RundgangTexte.Zurueck, false, _p);
            zurueck.Pressed += () =>
            {
                Entwurf();
                if (_ablauf.Zurueck())
                {
                    Zeigen();
                }
            };
            _elemente[RundgangElement.Zurueck] = zurueck;
        }
        // PC eine Zeile (links Ueberspringen, rechts Zurueck und Weiter/Speichern), wenn sie passt; sonst wie am Handy oben der
        // Hauptknopf, darunter Ueberspringen und Zurueck (main.py 5059-5066)
        var reihe = new KnopfReihe { EineZeile = Pc };
        foreach (var knopf in new[] { weiter, ueberspringen, zurueck })
        {
            if (knopf is not null)
            {
                // Schrift.Knopf der App: Rand rechts 8 und unten 8 (gehoert zum Knopf, auch in der Knopfzeile)
                knopf.AddThemeStyleboxOverride("focus", FokusRahmen(_p));
                var rand = new MarginContainer();
                rand.AddThemeConstantOverride("margin_right", 8);
                rand.AddThemeConstantOverride("margin_bottom", 8);
                rand.AddChild(knopf);
                reihe.AddChild(rand);
            }
        }
        return Abstand(reihe, 10);
    }

    /// <summary>
    /// Fokusrahmen wie Fluent in der App (Fokus per Tab, im Rundgang beim Zeigen auf "Weiter"): 2 breit in Schwarz (hell) bzw. Weiss
    /// (dunkel), 3 ausserhalb der Pille. Die Pillen der Lernseiten zeichnen sonst keinen Fokus (AppStil.Flaechen).
    /// </summary>
    private static StyleBoxFlat FokusRahmen(Palette p)
    {
        var rahmen = new StyleBoxFlat { DrawCenter = false, BorderColor = p.Hell ? Colors.Black : Colors.White, AntiAliasing = true };
        rahmen.SetBorderWidthAll(2);
        rahmen.SetCornerRadiusAll(999);
        rahmen.SetExpandMarginAll(3);
        return rahmen;
    }

    /// <summary>_keep_draft: Eingaben der Seite 5 behalten.</summary>
    private void Entwurf()
    {
        if (_name is not null)
        {
            _ablauf.Name = _name.Text;
        }
        if (_ap1 is not null)
        {
            _ablauf.TerminAp1 = _ap1.Text;
        }
        if (_ap2 is not null)
        {
            _ablauf.TerminAp2 = _ap2.Text;
        }
    }

    /// <summary>"Weiter" bzw. "Speichern und loslegen" (finish).</summary>
    public void Fertig()
    {
        Entwurf();
        var aenderung = _ablauf.Fertig(DateOnly.FromDateTime(DateTime.Now));
        if (!_ablauf.Letzte || (aenderung is null && _ablauf.Fehler is null))
        {
            Zeigen();
            return;
        }
        if (_probe && aenderung is not null)
        {
            Schliessen(false);
            return;
        }
        if (aenderung is null || !Zustand.Aendere(aenderung))
        {
            if (aenderung is not null)
            {
                _ablauf.SpeichernFehlgeschlagen();
            }
            FehlerZeigen();
            return;
        }
        Schliessen(true);
    }

    private void FehlerZeigen()
    {
        if (_fehler is not null)
        {
            _fehler.Text = _ablauf.Fehler ?? "";
            _fehler.Visible = _ablauf.Fehler is not null;
        }
        foreach (var (element, feld) in new[] { (RundgangElement.TerminAp1, _ap1), (RundgangElement.TerminAp2, _ap2) })
        {
            if (feld is null)
            {
                continue;
            }
            var rand = _ablauf.FehlerFeld == element ? AppStil.F(_p, "red") : _p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f);
            if (feld.GetThemeStylebox("normal") is StyleBoxFlat normal && normal.Duplicate() is StyleBoxFlat neu)
            {
                neu.BorderColor = rand;
                feld.AddThemeStyleboxOverride("normal", neu);
            }
        }
    }

    /// <summary>"Ueberspringen", Esc, Zurueck-Geste: nur der Merker (geht er nicht, schliesst der Rundgang trotzdem).</summary>
    public void Ueberspringen()
    {
        if (!_probe)
        {
            Zustand.Aendere(RundgangAblauf.Ueberspringen(DateOnly.FromDateTime(DateTime.Now)));
        }
        Schliessen(false);
    }

    private void Schliessen(bool gespeichert)
    {
        _schicht?.QueueFree();
        Offen = null;
        _fertig.TrySetResult(gespeichert);
        if (gespeichert)
        {
            Gespeichert?.Invoke();
        }
    }

    /// <summary>Godot-Steuerelement, das den Fokus bekommt (beim Schalter der Knopf darin).</summary>
    private static Control FokusAuf(Control element) =>
        element is Schalter s ? s.GetChildren().OfType<Button>().First() : element;

    private RundgangElement? Fokus()
    {
        for (Node? n = GetViewport()?.GuiGetFocusOwner(); n is not null; n = n.GetParent())
        {
            foreach (var (element, control) in _elemente)
            {
                if (ReferenceEquals(n, control))
                {
                    return element;
                }
            }
        }
        return null;
    }

    /// <summary>Ein Dialog ueber dem Rundgang bekommt die Tasten (wie Dialog.Offen in der App).</summary>
    private bool DialogDarueber() =>
        GetTree().Root.GetChildren().OfType<CanvasLayer>().Any(c => c != _schicht && c.Layer > (_schicht?.Layer ?? 0) && c.GetChildCount() > 0);

    public override void _Input(InputEvent e)
    {
        if (!e.IsPressed() || DialogDarueber())
        {
            return;
        }
        var aktuell = Fokus();
        if (e.IsActionPressed("ui_cancel") || e is InputEventKey { Keycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            Ueberspringen();
            return;
        }
        if (e is not InputEventKey taste)
        {
            return;
        }
        switch (taste.Keycode)
        {
            case Key.Tab:
                GetViewport().SetInputAsHandled();
                var naechstes = _ablauf.Naechstes(aktuell ?? _ablauf.Reihenfolge[^1], taste.ShiftPressed);
                if (_elemente.TryGetValue(naechstes, out var ziel))
                {
                    FokusAuf(ziel).GrabFocus();
                }
                break;
            case Key.Enter or Key.KpEnter or Key.Space when aktuell is { } element && _elemente[element] is Schalter schalter:
                GetViewport().SetInputAsHandled();
                var feld = (Button)FokusAuf(schalter);
                feld.ButtonPressed = !feld.ButtonPressed;
                break;
            case Key.Enter or Key.KpEnter when aktuell is { } element && _elemente[element] is LineEdit:
                GetViewport().SetInputAsHandled();
                if (_ablauf.Letzte)
                {
                    Fertig();
                }
                break;
            case Key.Enter or Key.KpEnter or Key.Space when aktuell is { } element && _elemente[element] is Button knopf:
                GetViewport().SetInputAsHandled();
                knopf.EmitSignal(BaseButton.SignalName.Pressed);
                break;
        }
    }

    /// <summary>Seitenpunkt 8x8 (Ellipse der App).</summary>
    private sealed partial class Punkt(Color farbe) : Control
    {
        public override Vector2 _GetMinimumSize() => new(8, 8);

        public override void _Draw() => DrawCircle(new Vector2(4, 4), 4, farbe, true, -1, true);
    }

    /// <summary>
    /// Platz der Karte wie in der App: Breite hoechstens 640 (Rand 14 je Seite), Hoehe so gross wie der Inhalt, hoechstens Fensterhoehe
    /// weniger 24 oben und unten (dann rollt die Karte), senkrecht mittig.
    /// </summary>
    private sealed partial class KartenPlatz : Container
    {
        private Control? _karte;
        private Control? _inhalt;

        public void Setzen(Control karte, Control inhalt)
        {
            (_karte, _inhalt) = (karte, inhalt);
            AddChild(karte);
            inhalt.MinimumSizeChanged += QueueSort;
            QueueSort();
        }

        public override void _Notification(int what)
        {
            if (what != NotificationSortChildren || _karte is null || _inhalt is null)
            {
                return;
            }
            var breite = Mathf.Min(640, Size.X - 28);
            // Innenabstand 16 und Rahmen 2 je Seite
            var hoehe = Mathf.Min(_inhalt.GetCombinedMinimumSize().Y + 36, Size.Y - 48);
            FitChildInRect(_karte, new Rect2((Size.X - breite) / 2, (Size.Y - hoehe) / 2, breite, hoehe));
        }
    }
}

/// <summary>
/// Knopfzeile des Rundgangs wie Views/KnopfReihe der App. Kinder: zuerst der Hauptknopf, dann die Nebenknoepfe. Passt alles in eine
/// Zeile (nur wenn <see cref="EineZeile"/>, PC): links "Überspringen", rechts "Zurück" und der Hauptknopf. Sonst oben der Hauptknopf
/// ueber die ganze Breite, darunter die Nebenknoepfe gleich breit nebeneinander; passen sie auch so nicht, steht jeder Knopf ueber die
/// ganze Breite untereinander.
/// </summary>
internal sealed partial class KnopfReihe : Container
{
    private enum Art { Zeile, HauptOben, Untereinander }

    public bool EineZeile { get; init; }

    private List<Control> Kinder() => GetChildren().OfType<Control>().Where(k => k.Visible).ToList();

    private Art Bestimmen(float breite, List<Control> kinder)
    {
        var neben = kinder.Skip(1).ToList();
        var summe = kinder.Sum(k => k.GetCombinedMinimumSize().X);
        var breitesterNeben = neben.Count == 0 ? 0 : neben.Max(k => k.GetCombinedMinimumSize().X);
        return EineZeile && summe <= breite ? Art.Zeile
            : breitesterNeben * neben.Count <= breite && kinder[0].GetCombinedMinimumSize().X <= breite ? Art.HauptOben
            : Art.Untereinander;
    }

    public override Vector2 _GetMinimumSize()
    {
        var kinder = Kinder();
        if (kinder.Count == 0)
        {
            return Vector2.Zero;
        }
        var hoch = kinder.Max(k => k.GetCombinedMinimumSize().Y);
        return Bestimmen(Size.X, kinder) switch
        {
            Art.Zeile => new Vector2(0, hoch),
            Art.HauptOben => new Vector2(0, kinder[0].GetCombinedMinimumSize().Y + (kinder.Count > 1 ? kinder.Skip(1).Max(k => k.GetCombinedMinimumSize().Y) : 0)),
            _ => new Vector2(0, kinder.Sum(k => k.GetCombinedMinimumSize().Y)),
        };
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            UpdateMinimumSize();
        }
        if (what != NotificationSortChildren)
        {
            return;
        }
        var kinder = Kinder();
        if (kinder.Count == 0)
        {
            return;
        }
        var breite = Size.X;
        var neben = kinder.Skip(1).ToList();
        switch (Bestimmen(breite, kinder))
        {
            case Art.Zeile:
            {
                var hoehe = Size.Y;
                var links = kinder[1 % kinder.Count];
                FitChildInRect(links, new Rect2(0, 0, links.GetCombinedMinimumSize().X, hoehe));
                var x = breite - kinder[0].GetCombinedMinimumSize().X;
                FitChildInRect(kinder[0], new Rect2(x, 0, kinder[0].GetCombinedMinimumSize().X, hoehe));
                foreach (var k in neben.Skip(1).Reverse<Control>())
                {
                    x -= k.GetCombinedMinimumSize().X;
                    FitChildInRect(k, new Rect2(x, 0, k.GetCombinedMinimumSize().X, hoehe));
                }
                break;
            }
            case Art.HauptOben:
            {
                var oben = kinder[0].GetCombinedMinimumSize().Y;
                FitChildInRect(kinder[0], new Rect2(0, 0, breite, oben));
                var spalte = neben.Count == 0 ? breite : breite / neben.Count;
                var zeile = neben.Count == 0 ? 0 : neben.Max(k => k.GetCombinedMinimumSize().Y);
                for (var i = 0; i < neben.Count; i++)
                {
                    FitChildInRect(neben[i], new Rect2(i * spalte, oben, spalte, zeile));
                }
                break;
            }
            default:
            {
                var y = 0f;
                foreach (var k in kinder)
                {
                    var h = k.GetCombinedMinimumSize().Y;
                    FitChildInRect(k, new Rect2(0, y, breite, h));
                    y += h;
                }
                break;
            }
        }
    }
}
