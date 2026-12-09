using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2 Teil P2-D (Weisung GP-59, Kurzplan GP-44 C3): Questlog im Godot-Teil wie das Spiel-Handy der App
/// (<c>SpielSeite.Questlog.cs</c>): Handy-Knopf mit der Zahl der offenen Auftraege, Taste der Belegung (Vorgabe L); Fenster im
/// Aussehen eines Handys mit den Reitern „Offen (n)“ und „Erledigt (n)“, je Auftrag Titel, „neu heute“, Von, Wo, Ticket, Kette
/// und „Hingehen“ (die Figur geht den Weg des Kerns). Die Reiter Karte und Uebersicht des Handys kommen von P2-B bzw. P2-C.
/// Logik und Texte: <see cref="QuestAnzeige"/>. ENTWURF: Aussehen erst nach Bild-OK von Chat/Nico endgueltig.
/// </summary>
public partial class Haupt
{
    private QuestAnzeige? _quest;
    private Button? _questKnopf;
    private Control? _questFenster;
    private PanelContainer? _questHandy;
    private Label? _questTitel;
    private Button? _questReiterOffen;
    private Button? _questReiterErledigt;
    private VBoxContainer? _questListe;
    private string? _questZustand;
    private int _questZahl = -1;
    private double _questGezaehlt;
    private static readonly Color QuestGruen = new(0.20f, 0.78f, 0.35f);

    /// <summary>Taste der Belegung (Auftraege, Vorgabe L) oeffnet und schliesst; Escape schliesst. true = verbraucht.</summary>
    private bool QuestEingabe(InputEvent e)
    {
        if (_quest is not { } q || e is not InputEventKey { Pressed: true, Echo: false } k)
        {
            return false;
        }
        if (IstTaste(k, Tastenbelegung.Auftraege))
        {
            if (q.Offen)
            {
                q.Schliessen();
            }
            else
            {
                q.Oeffnen();
            }
            _questZustand = null;
            return true;
        }
        if (q.Offen && k.Keycode == Key.Escape)
        {
            q.Schliessen();
            _questZustand = null;
            return true;
        }
        return false;
    }

    private void QuestAnlegen(CanvasLayer ebene)
    {
        _quest = new QuestAnzeige(_kern!);
        _questKnopf = new Button();
        _questKnopf.Pressed += () => { _quest.Oeffnen(); _questZustand = null; };
        ebene.AddChild(_questKnopf);
        // Fenster: ganze Flaeche abgedunkelt (nimmt Klicks, die Figur geht nicht), in der Mitte das Handy
        _questFenster = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        _questFenster.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _questFenster.AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = Control.MouseFilterEnum.Ignore, AnchorRight = 1, AnchorBottom = 1 });
        _questFenster.GuiInput += e =>
        {
            // Tippen neben das Handy schliesst
            if (e is InputEventMouseButton { Pressed: true } && _questHandy is { } h && !h.GetGlobalRect().HasPoint(_questFenster.GetGlobalMousePosition()))
            {
                _quest.Schliessen();
                _questZustand = null;
            }
        };
        ebene.AddChild(_questFenster);
        _questHandy = new PanelContainer();
        _questFenster.AddChild(_questHandy);
        var spalte = new VBoxContainer();
        _questHandy.AddChild(spalte);
        var kopf = new HBoxContainer();
        spalte.AddChild(kopf);
        _questTitel = new Label { Text = QuestlogTexte.Titel, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        kopf.AddChild(_questTitel);
        var zu = new Button { Text = "✕", TooltipText = KarteTexte.HandySchliessen };
        zu.Pressed += () => { _quest.Schliessen(); _questZustand = null; };
        kopf.AddChild(zu);
        var reiter = new HBoxContainer();
        spalte.AddChild(reiter);
        _questReiterOffen = new Button { ToggleMode = true };
        _questReiterOffen.Pressed += () => { _quest.ReiterWaehlen(false); _questZustand = null; };
        _questReiterErledigt = new Button { ToggleMode = true };
        _questReiterErledigt.Pressed += () => { _quest.ReiterWaehlen(true); _questZustand = null; };
        foreach (var r in new[] { _questReiterOffen, _questReiterErledigt })
        {
            r.AddThemeStyleboxOverride("normal", Kasten(KarteFarbe, 30, 1.5f, 18, 8));
            r.AddThemeStyleboxOverride("hover", Kasten(KarteFarbe, 30, 1.5f, 18, 8));
            r.AddThemeStyleboxOverride("focus", Kasten(KarteFarbe, 30, 1.5f, 18, 8));
            r.AddThemeStyleboxOverride("pressed", Kasten(AkzentFarbe, 30, 0, 18, 8));
            r.AddThemeStyleboxOverride("hover_pressed", Kasten(AkzentFarbe, 30, 0, 18, 8));
            reiter.AddChild(r);
        }
        var rollen = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        spalte.AddChild(rollen);
        _questListe = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rollen.AddChild(_questListe);
    }

    /// <summary>Groessen nach der Bildhoehe (aus <see cref="HandlungMasse"/>).</summary>
    private void QuestMasse(float s)
    {
        if (_questKnopf is null || _questHandy is null)
        {
            return;
        }
        int P(float v) => Math.Max(1, (int)MathF.Round(v * s));
        var groesse = GetViewport().GetVisibleRect().Size;
        _questKnopf.AddThemeFontSizeOverride("font_size", P(24));
        _questKnopf.Position = Handy ? new Vector2(P(300), groesse.Y - P(300)) : new Vector2(P(24), groesse.Y - P(110));
        _questKnopf.CustomMinimumSize = new Vector2(P(150), P(56));
        // Handy: hochkant, hoechstens 90 % der Hoehe
        var h = groesse.Y * 0.9f;
        var b = Math.Min(h * 0.56f, groesse.X - P(32));
        _questHandy.Position = new Vector2((groesse.X - b) / 2f, (groesse.Y - h) / 2f);
        _questHandy.Size = new Vector2(b, h);
        _questHandy.CustomMinimumSize = new Vector2(b, h);
        _questHandy.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.10f, 0.08f, 0.17f),
            BorderColor = new Color(0.30f, 0.27f, 0.40f),
            BorderWidthLeft = P(10), BorderWidthRight = P(10), BorderWidthTop = P(28), BorderWidthBottom = P(28),
            CornerRadiusTopLeft = P(36), CornerRadiusTopRight = P(36), CornerRadiusBottomLeft = P(36), CornerRadiusBottomRight = P(36),
            ContentMarginLeft = P(26), ContentMarginRight = P(26), ContentMarginTop = P(40), ContentMarginBottom = P(40),
        });
        _questTitel!.AddThemeFontSizeOverride("font_size", P(30));
        _questReiterOffen!.AddThemeFontSizeOverride("font_size", P(22));
        _questReiterErledigt!.AddThemeFontSizeOverride("font_size", P(22));
        _questListe!.AddThemeConstantOverride("separation", P(12));
        _questZustand = null;
        _questZahl = -1;
    }

    /// <summary>Je Bild: Zahl am Handy-Knopf und das offene Fenster (nur bei einer Aenderung neu).</summary>
    private void QuestTakt()
    {
        if (_quest is not { } q || _questKnopf is null)
        {
            return;
        }
        _questKnopf.Visible = _kern?.Spiel is { Einrichten: false };
        // Zahl hoechstens einmal je Sekunde neu zaehlen (nicht je Bild)
        if (_questZahl < 0 || Sekunden - _questGezaehlt >= 1.0)
        {
            _questGezaehlt = Sekunden;
            var zahl = q.ZahlOffen;
            if (zahl != _questZahl)
            {
                _questZahl = zahl;
                _questKnopf.Text = zahl > 0 ? $"{KarteTexte.HandyTitel}  {zahl}" : KarteTexte.HandyTitel;
                _questKnopf.AddThemeColorOverride("font_color", zahl > 0 ? QuestGruen : Colors.White);
            }
        }
        _questFenster!.Visible = q.Offen;
        if (!q.Offen)
        {
            _questZustand = null;
            return;
        }
        var (offen, erledigt) = q.Reiter();
        var karten = q.Karten();
        var zustand = offen + erledigt + q.ErledigtGewaehlt + string.Join("|", karten.Select(k => k.Id));
        if (zustand == _questZustand)
        {
            return;
        }
        _questZustand = zustand;
        _questReiterOffen!.Text = offen;
        _questReiterOffen.ButtonPressed = !q.ErledigtGewaehlt;
        _questReiterErledigt!.Text = erledigt;
        _questReiterErledigt.ButtonPressed = q.ErledigtGewaehlt;
        foreach (var c in _questListe!.GetChildren())
        {
            c.QueueFree();
        }
        var s = _uiS;
        int P(float v) => Math.Max(1, (int)MathF.Round(v * s));
        var breite = _questHandy!.Size.X - P(52) - P(36);
        if (karten.Count == 0)
        {
            var leer = new Label { Text = q.LeerText, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(breite, 0) };
            leer.AddThemeFontSizeOverride("font_size", P(22));
            _questListe.AddChild(leer);
        }
        foreach (var k in karten)
        {
            var karte = new PanelContainer();
            karte.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = new Color(0.17f, 0.14f, 0.26f),
                CornerRadiusTopLeft = P(10), CornerRadiusTopRight = P(10), CornerRadiusBottomLeft = P(10), CornerRadiusBottomRight = P(10),
                ContentMarginLeft = P(14), ContentMarginRight = P(14), ContentMarginTop = P(12), ContentMarginBottom = P(12),
            });
            var teil = new VBoxContainer();
            teil.AddThemeConstantOverride("separation", P(4));
            karte.AddChild(teil);
            foreach (var (text, art) in k.Zeilen)
            {
                var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(breite - P(28), 0) };
                l.AddThemeFontSizeOverride("font_size", P(art == QuestAnzeige.Art.Titel ? 24 : 19));
                l.AddThemeColorOverride("font_color", art switch
                {
                    QuestAnzeige.Art.NeuHeute => QuestGruen,
                    QuestAnzeige.Art.Leise => new Color(0.72f, 0.70f, 0.80f),
                    _ => Colors.White,
                });
                teil.AddChild(l);
            }
            if (k.Ziel is { } ziel)
            {
                var hin = KnopfHandlung(QuestlogTexte.Hingehen, true);
                hin.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
                hin.AddThemeFontSizeOverride("font_size", P(20));
                hin.Pressed += () => { q.Hingehen(ziel); _questZustand = null; };
                teil.AddChild(hin);
            }
            _questListe.AddChild(karte);
        }
    }
}
