using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2 Teil P2-D (Weisung GP-59, Kurzplan GP-44 C1/C3): Handlung an der Stelle der Figur im Godot-Teil wie die bisherige
/// Spielseite: unten der Hinweis des Kerns (Ort, Oeffnungszeit, Grund, Text der Person oder des Questgebers) und die Anzeige
/// „F: …“ (Klick = Haupthandlung), Taste der Belegung kurz = Haupthandlung, gehalten = Auswahl aller Handlungen. Am Handy der
/// Knopf mit dem Namen der Haupthandlung ueber dem linken Stick (kurz/lang wie die Taste). Logik: <see cref="HandlungSteuerung"/>.
/// ENTWURF: Lage und Aussehen stimmt Chat mit Teil P2-C ab (Knopf-/Hinweis-Bereich der Tafel).
/// </summary>
public partial class Haupt
{
    private HandlungSteuerung? _handlung;
    private CanvasLayer? _handlungEbene;
    private PanelContainer? _hinweisKasten;
    private RichTextLabel? _hinweisText;
    private float _hinweisBreiteMax = 600;
    private PanelContainer? _handlungKarte;
    private Label? _auswahlTitel;
    private Button? _handlungKnopf;
    private VBoxContainer? _auswahl;
    private PanelContainer? _auswahlKarte;
    private static readonly Color KarteFarbe = new(0.11f, 0.06f, 0.20f, 0.96f);
    private static readonly Color AkzentFarbe = new(0.71f, 0.19f, 0.62f);
    private static readonly Color RandFarbe = new(0.30f, 0.22f, 0.45f);

    /// <summary>BBCode-Zeichen im Text des Kerns nicht als Befehl lesen.</summary>
    private static string Bb(string t) => t.Replace("[", "[lb]", StringComparison.Ordinal);

    private StyleBoxFlat Kasten(Color farbe, float rund, float rand = 0, float innenX = 14, float innenY = 8)
    {
        int P(float v) => Math.Max(0, (int)MathF.Round(v * _uiS));
        return new StyleBoxFlat
        {
            BgColor = farbe, BorderColor = RandFarbe,
            BorderWidthLeft = P(rand), BorderWidthRight = P(rand), BorderWidthTop = P(rand), BorderWidthBottom = P(rand),
            CornerRadiusTopLeft = P(rund), CornerRadiusTopRight = P(rund), CornerRadiusBottomLeft = P(rund), CornerRadiusBottomRight = P(rund),
            ContentMarginLeft = P(innenX), ContentMarginRight = P(innenX), ContentMarginTop = P(innenY), ContentMarginBottom = P(innenY),
        };
    }

    /// <summary>Knopf wie die App: betont = Akzent (Haupthandlung, Handlungen der Auswahl), sonst dunkel mit Rand.</summary>
    private Button KnopfHandlung(string text, bool betont)
    {
        var b = new Button { Text = text };
        b.AddThemeFontSizeOverride("font_size", Math.Max(1, (int)MathF.Round(19 * _uiS)));
        b.AddThemeColorOverride("font_color", Colors.White);
        foreach (var zustand in (string[])["normal", "hover", "pressed", "focus"])
        {
            b.AddThemeStyleboxOverride(zustand, Kasten(betont ? AkzentFarbe : KarteFarbe, 30, betont ? 0 : 1.5f, 22, 10));
        }
        return b;
    }
    private string? _handlungZustand;
    private float _handlungHoehe;
    private bool _knopfGedrueckt;
    private float _uiS = 1f;

    private static double Sekunden => Time.GetTicksMsec() / 1000.0;

    private static bool Handy => OS.GetName() == "Android";

    /// <summary>Taste einer Aufgabe der Tastenbelegung (Namen wie die App, z. B. „F“, „L“, „Escape“)?</summary>
    private static bool IstTaste(InputEventKey k, string aufgabe)
    {
        var name = OS.GetKeycodeString(k.Keycode);
        return Tastenbelegung.Aktuell.Tasten(aufgabe).Any(t => string.Equals(t, name, StringComparison.OrdinalIgnoreCase));
    }

    partial void EingabeVorherWelt(InputEvent e, ref bool verbraucht)
    {
        if (QuestEingabe(e))
        {
            verbraucht = true;
            return;
        }
        if (_handlung is not { } h || e is not InputEventKey k || k.Echo || !IstTaste(k, Tastenbelegung.Handeln))
        {
            return;
        }
        if (k.Pressed)
        {
            h.TasteRunter(Sekunden);
        }
        else
        {
            h.TasteHoch(Sekunden);
        }
        _handlungZustand = null;
        verbraucht = true;
    }

    /// <summary>Szenenwechsel: offene Auswahl zu (wie die App nach dem Hineingehen).</summary>
    private void HandlungSzeneGewechselt()
    {
        _handlung?.AuswahlZu();
        _handlungZustand = null;
    }

    /// <summary>Je Bild: Steuerung anlegen, sobald gespielt wird; Anzeige nur bei einer Aenderung neu.</summary>
    private void HandlungTakt()
    {
        if (_kern is not { Spiel: not null } kern)
        {
            return;
        }
        if (_handlung is null)
        {
            _handlung = new HandlungSteuerung(kern);
            HandlungAnlegen();
        }
        var h = _handlung;
        h.Takt(Sekunden);
        HandlungMasse();
        var anzeige = Handy ? h.Haupt?.Name ?? "" : h.Anzeige(Tastenbelegung.Aktuell);
        var zustand = h.Zeile + "\u0001" + anzeige + "\u0001" + h.AuswahlOffen + "\u0001" + string.Join("|", h.Liste.Select(x => x.Aktion + "#" + x.Name));
        if (zustand == _handlungZustand)
        {
            return;
        }
        _handlungZustand = zustand;
        var (titel, rest) = HinweisOben.Teile(h.Zeile);
        var einzeilig = HinweisOben.RestInEinerZeile(h.Zeile);
        _hinweisText!.Text = titel.Length > 0 ? $"[b]{Bb(titel)}[/b] {Bb(einzeilig)}" : Bb(einzeilig);
        // Pille so breit wie der Text, lange Hinweise brechen ab der Hoechstbreite um
        var schrift = _hinweisText.GetThemeFont("bold_font");
        var groesse = _hinweisText.GetThemeFontSize("bold_font_size");
        var textBreite = schrift.GetStringSize((titel.Length > 0 ? titel + " " : "") + einzeilig, HorizontalAlignment.Left, -1, groesse).X + 4;
        var umbrechen = textBreite > _hinweisBreiteMax;
        _hinweisText.AutowrapMode = umbrechen ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        _hinweisText.CustomMinimumSize = new Vector2(umbrechen ? _hinweisBreiteMax : textBreite, 0);
        _hinweisKasten!.Size = Vector2.Zero;
        _hinweisKasten.Visible = h.Zeile.Length > 0;
        _handlungKnopf!.Text = anzeige;
        _handlungKarte!.Visible = anzeige.Length > 0;
        foreach (var c in _auswahl!.GetChildren())
        {
            _auswahl.RemoveChild(c);
            c.QueueFree();
        }
        _auswahlKarte!.Visible = h.AuswahlOffen;
        if (h.AuswahlOffen)
        {
            // wie die App: Titel „Was möchtest du tun?“, je Handlung ein Knopf, darunter „Schließen“
            foreach (var x in h.Liste)
            {
                var aktion = x.Aktion;
                var b = KnopfHandlung(x.Name, true);
                b.Pressed += () => { h.Ausfuehren(aktion); _handlungZustand = null; };
                _auswahl.AddChild(b);
            }
            var zu = KnopfHandlung(SpielProbeTexte.HandlungAuswahlSchliessen, false);
            zu.Pressed += () => { h.AuswahlZu(); _handlungZustand = null; };
            _auswahl.AddChild(zu);
        }
        HandlungLage();
    }

    // Karten nach dem Inhalt setzen (Groesse haengt vom Text ab): Handlung unten mittig, Auswahl darueber
    private void HandlungLage()
    {
        int P(float v) => Math.Max(1, (int)MathF.Round(v * _uiS));
        var groesse = GetViewport().GetVisibleRect().Size;
        _handlungKarte!.Size = Vector2.Zero;
        var k = _handlungKarte.GetCombinedMinimumSize();
        _handlungKarte.Position = Handy ? new Vector2(P(40), groesse.Y - P(420)) : new Vector2((groesse.X - k.X) / 2f, groesse.Y - k.Y - P(14));
        _auswahlKarte!.Size = Vector2.Zero;
        var a = _auswahlKarte.GetCombinedMinimumSize();
        _auswahlKarte.Position = Handy ? new Vector2(P(40), groesse.Y - P(440) - a.Y) : new Vector2((groesse.X - a.X) / 2f, _handlungKarte.Position.Y - a.Y - P(10));
    }

    private void HandlungAnlegen()
    {
        _handlungEbene = new CanvasLayer { Layer = 4 };
        AddChild(_handlungEbene);
        _hinweisKasten = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _hinweisText = new RichTextLabel { BbcodeEnabled = true, FitContent = true, AutowrapMode = TextServer.AutowrapMode.Off, ScrollActive = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _hinweisKasten.AddChild(_hinweisText);
        _handlungEbene.AddChild(_hinweisKasten);
        // unten mittig eine dunkle Karte mit dem Knopf der Haupthandlung („F: Hineingehen“)
        _handlungKarte = new PanelContainer { Visible = false };
        _handlungKnopf = KnopfHandlung("", true);
        // kurz = Haupthandlung, gehalten = Auswahl (wie Taste und runder Knopf der App)
        _handlungKnopf.ButtonDown += () => { _knopfGedrueckt = true; _handlung?.TasteRunter(Sekunden); };
        _handlungKnopf.ButtonUp += () =>
        {
            if (_knopfGedrueckt)
            {
                _knopfGedrueckt = false;
                _handlung?.TasteHoch(Sekunden);
                _handlungZustand = null;
            }
        };
        _handlungKarte.AddChild(_handlungKnopf);
        _handlungEbene.AddChild(_handlungKarte);
        _auswahlKarte = new PanelContainer { Visible = false };
        var spalte = new VBoxContainer();
        _auswahlKarte.AddChild(spalte);
        _auswahlTitel = new Label { Text = SpielProbeTexte.HandlungAuswahl };
        _auswahlTitel.AddThemeColorOverride("font_color", Colors.White);
        spalte.AddChild(_auswahlTitel);
        _auswahl = new VBoxContainer();
        spalte.AddChild(_auswahl);
        _handlungEbene.AddChild(_auswahlKarte);
        QuestAnlegen(_handlungEbene);
        _handlungHoehe = 0;
    }

    /// <summary>Groessen und Lage nach der Bildgroesse (nur bei einer Aenderung).</summary>
    private void HandlungMasse()
    {
        var groesse = GetViewport().GetVisibleRect().Size;
        if (Math.Abs(groesse.Y - _handlungHoehe) < 0.5f || _hinweisKasten is null)
        {
            return;
        }
        _handlungHoehe = groesse.Y;
        var s = groesse.Y / 1080f;
        _uiS = s;
        _handlungZustand = null;
        int P(float v) => Math.Max(1, (int)MathF.Round(v * s));
        // Hinweis oben links neben der Uhr (Platz fuer die Kopfzeile der Tafel, P2-C), schmale Pille wie die App
        _hinweisKasten.AddThemeStyleboxOverride("panel", Kasten(KarteFarbe, 14, 0, 12, 6));
        _hinweisText!.AddThemeFontSizeOverride("normal_font_size", P(19));
        _hinweisText.AddThemeFontSizeOverride("bold_font_size", P(19));
        _hinweisText.AddThemeColorOverride("default_color", Colors.White);
        var links = P(170);
        var breite = Math.Max(P(200), groesse.X - links - P(80));
        _hinweisBreiteMax = Math.Min(breite - P(24), P(1000));
        _hinweisText.CustomMinimumSize = Vector2.Zero;
        _hinweisText.AutowrapMode = TextServer.AutowrapMode.Off;
        _hinweisKasten.Position = new Vector2(links, P(12));
        _handlungKarte!.AddThemeStyleboxOverride("panel", Kasten(KarteFarbe, 16, 0, 12, 10));
        foreach (var b in new[] { _handlungKnopf! })
        {
            b.AddThemeFontSizeOverride("font_size", P(Handy ? 26 : 19));
            foreach (var zustand in (string[])["normal", "hover", "pressed", "focus"])
            {
                b.AddThemeStyleboxOverride(zustand, Kasten(AkzentFarbe, 30, 0, 22, 10));
            }
        }
        _auswahlKarte!.AddThemeStyleboxOverride("panel", Kasten(KarteFarbe, 14, 1.5f, 12, 10));
        _auswahlTitel!.AddThemeFontSizeOverride("font_size", P(18));
        _auswahl!.AddThemeConstantOverride("separation", P(8));
        HandlungLage();
        QuestMasse(s);
    }
}
