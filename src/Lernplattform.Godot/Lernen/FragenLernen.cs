using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Lernen;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Probe EE-W1: Fragen-Lernen (wie die Uebung im Pruefungstrainer der App, <c>TrainerSeite</c>) in echten Godot-Controls.
/// Ablauf und Texte kommen aus dem Core (<see cref="Uebung"/>, <see cref="TrainerTexte"/>, <see cref="LernTexte"/>), die Seite
/// zeigt nur an: Kopf (Fortschritt, richtig), Frage (markierbar, kopierbar), Antworten als Knoepfe, Erklaerung, ein Freitextfeld
/// "Deine Antwort in eigenen Worten" (Bildschirmtastatur am Tablet), Knopf Einreichen bzw. Naechste Frage.
/// Godot ordnet (Container), zeichnet (Theme) und nimmt Text (TextEdit); kein eigenes Anordnen.
/// </summary>
internal sealed partial class FragenLernen : PanelContainer
{
    private readonly LernDaten _daten;
    private readonly Palette _p;
    private readonly Label _fortschritt = new(), _richtig = new();
    private readonly RichTextLabel _frage = Text(18, fett: true), _erklaerung = Text(14);
    private readonly VBoxContainer _optionen = new();
    private readonly TextEdit _freitext = new();
    private readonly Button _knopf = new();
    private readonly ButtonGroup _gruppe = new();
    private string? _auswahl;

    public FragenLernen(LernDaten daten, Palette p)
    {
        _daten = daten;
        _p = p;
        SetAnchorsPreset(LayoutPreset.FullRect);
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = LernThema.Farbe(p, "bg") });
        var rollen = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(rollen);
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + seite, 16);
        }
        rollen.AddChild(rand);
        var karte = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        karte.AddThemeStyleboxOverride("panel", LernThema.Kasten(LernThema.Farbe(p, "card"), LernThema.Farbe(p, "border"), 1, 12, 16));
        rand.AddChild(karte);
        var liste = new VBoxContainer();
        liste.AddThemeConstantOverride("separation", 14);
        karte.AddChild(liste);
        var kopf = new HBoxContainer();
        var titel = new Label { Text = TrainerTexte.AufgabeTitel, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        titel.AddThemeFontOverride("font", LernThema.Fett);
        titel.AddThemeFontSizeOverride("font_size", 16);
        kopf.AddChild(titel);
        _fortschritt.AddThemeColorOverride("font_color", LernThema.Farbe(p, "muted"));
        _richtig.AddThemeColorOverride("font_color", LernThema.Farbe(p, "green"));
        kopf.AddChild(_fortschritt);
        kopf.AddChild(new Control { CustomMinimumSize = new Vector2(16, 0) });
        kopf.AddChild(_richtig);
        liste.AddChild(kopf);
        liste.AddChild(_frage);
        _optionen.AddThemeConstantOverride("separation", 8);
        liste.AddChild(_optionen);
        liste.AddChild(_erklaerung);
        var hinweis = new Label { Text = KartenTexte.FreitextHinweis, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        hinweis.AddThemeColorOverride("font_color", LernThema.Farbe(p, "muted"));
        liste.AddChild(hinweis);
        _freitext.CustomMinimumSize = new Vector2(0, 90);
        _freitext.WrapMode = TextEdit.LineWrappingMode.Boundary;
        _freitext.PlaceholderText = KartenTexte.AntwortTitel;
        _freitext.AccessibilityName = KartenTexte.AntwortTitel;
        liste.AddChild(_freitext);
        _knopf.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _knopf.CustomMinimumSize = new Vector2(220, 44);
        LernThema.KnopfStil(_knopf, p, "accent", 10);
        _knopf.Pressed += KnopfGedrueckt;
        liste.AddChild(_knopf);
    }

    private static RichTextLabel Text(int groesse, bool fett = false)
    {
        var t = new RichTextLabel
        {
            FitContent = true,
            BbcodeEnabled = false,
            ScrollActive = false,
            SelectionEnabled = true,
            ContextMenuEnabled = true,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        t.AddThemeFontSizeOverride("normal_font_size", groesse);
        if (fett)
        {
            t.AddThemeFontOverride("normal_font", LernThema.Fett);
        }
        return t;
    }

    private Uebung U => _daten.Uebung;

    public void Starten()
    {
        U.Starten();
        Zeigen();
    }

    private void Zeigen()
    {
        _fortschritt.Text = U.Fortschritt;
        _richtig.Text = U.RichtigText;
        _frage.Text = U.FrageText;
        _erklaerung.Text = "";
        _erklaerung.Visible = false;
        _auswahl = null;
        foreach (var k in _optionen.GetChildren())
        {
            k.QueueFree();
        }
        foreach (var o in U.Optionen)
        {
            var k = new Button
            {
                Text = o,
                ToggleMode = true,
                ButtonGroup = _gruppe,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Alignment = HorizontalAlignment.Left,
                AccessibilityName = o,
            };
            LernThema.KnopfStil(k, _p, "card_alt", 12);
            k.AddThemeStyleboxOverride("pressed", LernThema.Kasten(LernThema.Farbe(_p, "card_hi"), LernThema.Farbe(_p, "accent"), 2, 10, 12));
            k.Toggled += an =>
            {
                if (an)
                {
                    _auswahl = o;
                }
            };
            _optionen.AddChild(k);
        }
        _knopf.Text = TrainerTexte.Einreichen;
    }

    private void KnopfGedrueckt()
    {
        if (U.Beantwortet)
        {
            Weiter();
        }
        else
        {
            Einreichen();
        }
    }

    private void Einreichen()
    {
        if (U.Einreichen(_auswahl) is not { } a)
        {
            return;
        }
        _erklaerung.Visible = true;
        _erklaerung.Text = a.Warnung ?? a.Erklaerung;
        _erklaerung.AddThemeColorOverride("default_color", LernThema.Farbe(_p, a.Warnung is not null ? "orange" : a.Richtig ? "green" : "red"));
        if (a.Warnung is null)
        {
            // nach dem Einreichen bleiben alle Antworten lesbar: die richtige gruen umrandet, die eigene falsche rot
            var antwort = U.Frage?.Antwort;
            foreach (var k in _optionen.GetChildren().OfType<Button>())
            {
                k.Disabled = true;
                k.AddThemeColorOverride("font_disabled_color", LernThema.Farbe(_p, "text"));
                var rand = k.Text == antwort ? "green" : k.Text == _auswahl ? "red" : null;
                k.AddThemeStyleboxOverride("disabled", LernThema.Kasten(LernThema.Farbe(_p, "card_alt"),
                    LernThema.Farbe(_p, rand ?? "border"), rand is null ? 1 : 2, 10, 12));
            }
            _knopf.Text = a.Knopf;
            _richtig.Text = U.RichtigText;
        }
    }

    public void Weiter()
    {
        if (U.Weiter() is { } ergebnis)
        {
            _frage.Text = ergebnis.Text;
            foreach (var k in _optionen.GetChildren())
            {
                k.QueueFree();
            }
            _erklaerung.Visible = false;
            _knopf.Text = TrainerTexte.Starten;
            U.Starten();
            CallDeferred(MethodName.Zeigen);
            return;
        }
        Zeigen();
    }

    /// <summary>Nur Probe: Fragetext ganz markieren und in die Zwischenablage kopieren (wie Strg+A, Strg+C).</summary>
    public string FrageMarkierenUndKopieren()
    {
        _frage.SelectAll();
        var text = _frage.GetSelectedText();
        DisplayServer.ClipboardSet(text);
        return text;
    }

    /// <summary>Nur Probe: Fokus ins Freitextfeld (Godot oeffnet am Tablet die Bildschirmtastatur) und ein Wort tippen.</summary>
    public void FreitextFokus()
    {
        _freitext.GrabFocus();
        _freitext.InsertTextAtCaret("Subnetz");
    }

    /// <summary>Nur Messung: die erste Antwort waehlen und einreichen (wie ein Tippen).</summary>
    public void ErsteOptionWaehlenUndEinreichen()
    {
        if (_optionen.GetChildCount() > 0 && _optionen.GetChild(0) is Button k)
        {
            k.ButtonPressed = true;
        }
        Einreichen();
    }
}
