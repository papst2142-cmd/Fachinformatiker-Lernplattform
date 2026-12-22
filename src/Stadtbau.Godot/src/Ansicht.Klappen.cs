using Godot;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>S 0.84.0: Leisten auf einem kleinen Schirm auf- und zuklappen (Regeln in <see cref="LeistenKlappen"/>, Stadtbau.Core).</summary>
public partial class Ansicht
{
    private readonly LeistenKlappen _klappen = new();
    private PanelContainer _klappZeile = null!;
    private HBoxContainer _klappReihe = null!;
    private Button _klappMenue = null!, _klappLinks = null!, _klappRechts = null!;
    private int _klappAnsicht;

    /// <summary>Hinweise der Kamera-Leisten: nur auf dem grossen Schirm, auf dem kleinen verdecken sie die Mitte.</summary>
    private readonly List<Label> _nurGross = [];

    private void KlappenBauen(Theme thema, float sk)
    {
        _klappZeile = new PanelContainer { Theme = thema, Visible = false };
        _klappZeile.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        _oberflaeche.AddChild(_klappZeile);
        _klappReihe = new HBoxContainer();
        _klappReihe.AddThemeConstantOverride("separation", (int)(4 * sk));
        _klappZeile.AddChild(_klappReihe);
        Button Knopf(string text, string tipp, LeistenKlappen.Teil teil)
        {
            var k = new Button { Text = text, TooltipText = tipp, ToggleMode = true, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 44) * sk };
            k.Pressed += () =>
            {
                _klappen.Druecken(teil);
                KlappenLegen();
            };
            _klappReihe.AddChild(k);
            return k;
        }
        _klappMenue = Knopf(Texte.KlappMenue, Texte.TippKlappMenue, LeistenKlappen.Teil.Menue);
        _klappLinks = Knopf(Texte.KlappStuecke, Texte.TippKlappLinks, LeistenKlappen.Teil.Links);
        _klappRechts = Knopf(Texte.KlappAuswahl, Texte.TippKlappRechts, LeistenKlappen.Teil.Rechts);
        _speichern.Pressed += KlappenZu;
        _kopf.Resized += KlappenLegen;
        GetViewport().SizeChanged += KlappenLegen;
        Callable.From(KlappenLegen).CallDeferred();
    }

    /// <summary>Ein Stueck ist gewaehlt oder gespeichert: auf dem kleinen Schirm ist die Stadt wieder frei.</summary>
    private void KlappenZu()
    {
        _klappen.Zuklappen();
        KlappenLegen();
    }

    /// <summary>Alle Leisten nach Schirmgroesse, Ansicht (Stadt, Gebaeude entwerfen, Innenraum) und offener Leiste zeigen und legen.</summary>
    private void KlappenLegen()
    {
        if (_klappZeile is null)
        {
            return;
        }
        var sk = Skalierung();
        var fenster = GetViewport().GetVisibleRect().Size;
        if (_klappen.Groesse(fenster.X, fenster.Y, sk))
        {
            // die Meldung bleibt auf dem kleinen Schirm immer lesbar
            _meldung.Reparent(_klappen.Klein ? _klappReihe : _kopfReihe, false);
            _meldung.ClipText = _klappen.Klein;
            _meldung.TextOverrunBehavior = _klappen.Klein ? TextServer.OverrunBehavior.TrimEllipsis : TextServer.OverrunBehavior.NoTrimming;
            _klappZeile.Visible = _klappen.Klein;
            foreach (var l in _nurGross)
            {
                l.Visible = !_klappen.Klein;
            }
        }
        var ansicht = EntwurfOffen ? 1 : InnenOffen ? 2 : 0;
        if (ansicht != _klappAnsicht)
        {
            _klappAnsicht = ansicht;
            _klappen.Zuklappen();
        }
        // im Fenster des Werkzeugs stehen Stuecke, Auswahl und Kamera neben und auf dem Bild; hier bleibt nur der Editor
        var allein = _teil is null;
        _klappZeile.Visible = _klappen.Klein && (allein || EntwurfOffen);
        var bauen = allein && _ablauf.Projekt is not null && ansicht == 0;
        var innen = allein && ansicht == 2 && !SpielRaeume.Ist(_innenOrt);
        var frei = !_klappen.Klein || _klappen.Offen == LeistenKlappen.Teil.Keins;
        var menue = _klappen.Zeigen(LeistenKlappen.Teil.Menue, _projekt is not null || _fassung is not null);
        var links = _klappen.Zeigen(LeistenKlappen.Teil.Links);
        var rechts = _klappen.Zeigen(LeistenKlappen.Teil.Rechts);
        // im Editor steht unter „Menü“ seine eigene Leiste (Speichern, Zurück, Ebene)
        _kopf.Visible = menue && (allein ? !(_klappen.Klein && EntwurfOffen) : EntwurfOffen && !_klappen.Klein);
        _entwurfOben.Visible = EntwurfOffen && menue;
        _links.Visible = bauen && links;
        _entwurfLinks.Visible = EntwurfOffen && links;
        _innenLinks.Visible = innen && links;
        _rechts.Visible = bauen && rechts;
        _entwurfRechts.Visible = EntwurfOffen && rechts;
        _innenRechts.Visible = innen && rechts;
        _kameraLeiste.Visible = allein && ansicht == 0 && frei;
        _entwurfKamera.Visible = EntwurfOffen && frei;
        _innenKamera.Visible = allein && InnenOffen && frei;

        _klappMenue.SetPressedNoSignal(menue);
        _klappLinks.SetPressedNoSignal(links);
        _klappRechts.SetPressedNoSignal(rechts);
        _klappLinks.Visible = _klappRechts.Visible = bauen || EntwurfOffen || innen;
        _klappLinks.Text = ansicht switch { 1 => Texte.EntwurfTeile, 2 => Texte.Katalog, _ => Texte.KlappStuecke };

        // alle Leisten beginnen unter der Kopfleiste, auf dem kleinen Schirm unter der schmalen Zeile
        var zeile = _klappZeile.GetCombinedMinimumSize().Y;
        _kopf.OffsetTop = _klappen.Klein ? zeile : 0;
        var unten = (_klappen.Klein ? zeile : _kopf.Size.Y) + (4 * sk);
        foreach (var l in new Control[] { _links, _rechts, _entwurfLinks, _entwurfOben, _entwurfRechts, _innenLinks, _innenRechts })
        {
            l.OffsetTop = unten;
        }
        RollenLegen(_rechts, fenster.Y - unten);
        RollenLegen(_innenRechts, fenster.Y - unten);
    }

    /// <summary>Rechte Leiste, so hoch wie ihr Inhalt; passt sie nicht auf den Schirm, rollt sie.</summary>
    private static void RollenLegen(Control leiste, float platz)
    {
        if (leiste.GetChild(0) is ScrollContainer s && s.GetChild(0) is Control inhalt)
        {
            var rand = leiste.GetThemeStylebox("panel").GetMinimumSize().Y;
            var hoehe = Math.Min(inhalt.GetCombinedMinimumSize().Y, Math.Max(0, platz - rand));
            if (!Mathf.IsEqualApprox(s.CustomMinimumSize.Y, hoehe))
            {
                s.CustomMinimumSize = new Vector2(0, hoehe);
                leiste.ResetSize();
            }
        }
    }

    /// <summary>Inhalt einer rechten Leiste in einen Rollbereich legen (<see cref="RollenLegen"/>).</summary>
    private void Rollbar(PanelContainer leiste, Control inhalt)
    {
        var s = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        inhalt.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        s.AddChild(inhalt);
        leiste.AddChild(s);
        inhalt.MinimumSizeChanged += () => Callable.From(KlappenLegen).CallDeferred();
    }
}
