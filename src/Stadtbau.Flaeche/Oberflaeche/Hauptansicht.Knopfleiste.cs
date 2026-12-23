using Lernplattform.Core.Spiel;
using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Knoepfe unten im Bild der Stadt (<see cref="Fussleiste"/>): naeher, weiter, „Ganze Stadt“, „Wählen ▾“ (Einzeln, Mehrere, Einfügen,
/// Maßband, Notiz, Plätze, Stadtteil-Namen), „Anzeigen ▾“ und „Einrasten“. Der aktive Modus steht im Knopf („Maßband ▾“). In 3D
/// haben „Anzeigen ▾“ die Kamera und dazu kommt die Vorschau („Sommer, Tag ▾“). Tasten P, T, B, L, N, U, W, E wirken ohne Menue.
/// </summary>
public sealed partial class Hauptansicht
{
    private Fussleiste _fuss = null!;
    private Button _waehlenMenue = null!, _anzeigenMenue = null!, _drei3DMenue = null!, _vorschauMenue = null!;
    private Button _einrastenKnopf = null!;
    private readonly Dictionary<Button, StackPanel> _leisteMenues = [];
    private readonly StackPanel _vorschauListe = new() { Spacing = 4 };

    /// <summary>Start-Test: Knoepfe unten im Bild der Stadt.</summary>
    internal Fussleiste Fuss => _fuss;

    /// <summary>Start-Test: „Wählen ▾“ und „Anzeigen ▾“ mit ihren Eintraegen (Karte).</summary>
    internal IReadOnlyDictionary<Button, StackPanel> LeisteMenues => _leisteMenues;

    /// <summary>Start-Test: die Knoepfe im Bild, die gerade zu sehen sind.</summary>
    internal List<Button> LeisteKnoepfe => [.. _fuss.Knoepfe.Where(k => k.IsEffectivelyVisible)];

    /// <summary>Die Knoepfe unten bauen (nach dem Bau aller Eintraege).</summary>
    private void KnopfleisteOrdnen()
    {
        _werkzeugLeiste.Children.Clear();
        _fuss.Knopf("+", Texte.Vergroessern, Texte.ZoomTipp, () => KameraSchritt(DreiKamera.Naeher, Karte.Vergroessern));
        _fuss.Knopf("−", Texte.Verkleinern, Texte.ZoomTipp, () => KameraSchritt(DreiKamera.Weiter, Karte.Verkleinern));
        _fuss.Knopf(Texte.GanzeStadtKurz, Texte.GanzeStadtZeigen, Texte.GanzeStadtZeigenTipp, () => KameraSchritt(DreiKamera.Ganz, Karte.Einpassen));
        foreach (var (k, text) in new[] { (_waehlenChip, Texte.LeisteEinzeln), (_mehrereChip, Texte.LeisteMehrere), (_ebenenChip, Texte.LeisteEbenen) })
        {
            k.Content = Schrift.Text(text);
        }
        _waehlenMenue = MenueMit(Texte.LeisteWaehlen, Texte.LeisteWaehlenTipp, _waehlenChip, _mehrereChip, _einfuegenChip, _massbandChip, _notizChip, _plaetzeChip, _namenChip);
        _anzeigenMenue = MenueMit(Texte.LeisteAnzeigen, Texte.LeisteTipps[Texte.LeisteAnzeigen], _ebenenChip, _waermeChip, _stadtteileChip);
        _drei3DMenue = Menue3D(_fuss);
        _vorschauMenue = _fuss.MenueKnopf(Texte.Tag, Texte.VorschauTipp, _vorschauListe);
        _einrastenKnopf = EinrastenKnopf(_fuss, _aussenRasterAus, Texte.EinrastenTipp);
        _fuss.Dazu(_setzenBeendenLinks);
        LeisteZeigen();
    }

    private Button MenueMit(string text, string tipp, params Button[] eintraege)
    {
        var liste = new StackPanel { Spacing = 4 };
        foreach (var e in eintraege)
        {
            liste.Children.Add(Fussleiste.AlsEintrag(e));
        }
        var k = _fuss.MenueKnopf(text, tipp, liste);
        _leisteMenues[k] = liste;
        return k;
    }

    /// <summary>„Anzeigen ▾“ in 3D: Kamera kippen und die Erklaerung.</summary>
    private Button Menue3D(Fussleiste leiste)
    {
        Button Kippen(string text, DreiKamera schritt)
        {
            var k = Fussleiste.Eintrag(text, Texte.KippenTipp, () => StadtbauApp.Drei?.Kamera(schritt));
            k.Tag = Fussleiste.Bleibt;
            return k;
        }
        var liste = new StackPanel { Spacing = 4, Children = { Kippen(Texte.Steiler, DreiKamera.Steiler), Kippen(Texte.Flacher, DreiKamera.Flacher) } };
        if (leiste == _fuss)
        {
            liste.Children.Add(Fussleiste.Eintrag(Texte.StadtteilHier, Texte.StadtteilHierTipp, StadtteileUmschalten));
        }
        liste.Children.Add(Fussleiste.Eintrag(Texte.Hilfe3DKnopf, Texte.Hilfe3DTipp,
            () => _ = Dialog.Zeigen(Texte.Hilfe3D, _innen ? Texte.Innen3DHinweis : Texte.Ansicht3DHinweis, Texte.Ok)));
        return leiste.MenueKnopf(Texte.LeisteAnzeigen, Texte.Anzeigen3DTipp, liste);
    }

    /// <summary>„✓ Einrasten“: schaltet denselben Schalter wie die Taste E.</summary>
    private static Button EinrastenKnopf(Fussleiste leiste, CheckBox schalter, string tipp)
    {
        var k = leiste.Knopf("", Texte.Einrasten, tipp, () => schalter.IsChecked = schalter.IsChecked != true);
        void Zeigen()
        {
            var an = schalter.IsChecked == true;
            ((TextBlock)k.Content!).Text = (an ? "✓ " : "") + Texte.Einrasten;
            AutomationProperties.SetName(k, an ? Texte.Gewaehlt(Texte.Einrasten) : Texte.Einrasten);
        }
        schalter.IsCheckedChanged += (_, _) => Zeigen();
        Zeigen();
        return k;
    }

    /// <summary>Kamera in 3D, sonst die Karte oder der Grundriss.</summary>
    private void KameraSchritt(DreiKamera schritt, Action zweiD)
    {
        if (ZeigtDrei)
        {
            StadtbauApp.Drei!.Kamera(schritt);
        }
        else
        {
            zweiD();
        }
    }

    /// <summary>Start-Test (Bedienweg wie ein Mensch): das Menue oeffnen, in dem <paramref name="eintrag"/> steht.</summary>
    internal void LeisteMenueFuer(Button eintrag)
    {
        if (_leisteMenues.FirstOrDefault(m => m.Value.Children.Contains(eintrag)).Key is { } k && _fuss.Offen != k)
        {
            _fuss.MenueUmschalten(k);
        }
    }

    /// <summary>Welche Knoepfe es gerade gibt (Karte oder 3D, schmales Fenster mit offener Spalte) und was in ihnen steht.</summary>
    private void LeisteZeigen()
    {
        if (_einrastenKnopf is null)
        {
            return;
        }
        var drei = ZeigtDrei;
        var werkzeug = Karte.MassbandAn ? Texte.Massband : Karte.SetzenArt == AussenArt.Notiz ? Texte.Notiz : Karte.PlaetzeAn ? Texte.Plaetze
            : Karte.NamenAn ? Texte.StadtteilNamen : Karte.MehrereWaehlen ? Texte.LeisteMehrere : _einfuegen is not null ? Texte.Einfuegen : null;
        Setzen(_waehlenMenue, werkzeug ?? Texte.LeisteWaehlen, werkzeug is not null);
        Setzen(_anzeigenMenue, Texte.LeisteAnzeigen, Karte.WaermeAn || Karte.StadtteileAn || Karte.EbenenAus.Count > 0);
        foreach (var k in (Button?[])[_notizChip, _plaetzeChip, _namenChip])
        {
            if (k is not null)
            {
                k.IsVisible = !drei;
            }
        }
        _waehlenMenue.IsVisible = !_leisteSchmal;
        _anzeigenMenue.IsVisible = !drei && !_leisteSchmal;
        _drei3DMenue.IsVisible = drei && !_leisteSchmal;
        _vorschauMenue.IsVisible = drei && !_leisteSchmal;
        // Haekchen vor den Anzeigen, die an sind
        Haken(_waermeChip, Texte.Waermekarte, Karte.WaermeAn);
        Haken(_stadtteileChip, Texte.Stadtteile, Karte.StadtteileAn);
        Haken(_ebenenChip, Texte.LeisteEbenen, Karte.EbenenAus.Count == 0);

        static void Setzen(Button k, string text, bool an)
        {
            ((TextBlock)k.Content!).Text = text + " ▾";
            ChipFarbe(k, an);
            AutomationProperties.SetName(k, text);
        }
    }

    /// <summary>„Sommer, Tag ▾“: Tag und Nacht, Jahreszeit und Fest der 3D-Ansicht.</summary>
    private void VorschauZeigen()
    {
        if (StadtbauApp.Drei is not { } drei || _vorschauMenue is null)
        {
            return;
        }
        var v = drei.Vorschau;
        var jahr = GodotAnsicht.Jahreszeiten.First(j => j.Wert == v.Jahreszeit).Name;
        var text = jahr + ", " + (v.Nacht ? Texte.Nacht : Texte.Tag);
        ((TextBlock)_vorschauMenue.Content!).Text = text + " ▾";
        AutomationProperties.SetName(_vorschauMenue, text);
        _vorschauListe.Children.Clear();
        void Reihe(params (string Text, DreiVorschau Wert)[] wahl)
        {
            var reihe = new WrapPanel { ItemSpacing = 6, LineSpacing = 6, MaxWidth = 380 };
            foreach (var (t, wert) in wahl)
            {
                var k = Schrift.Knopf(t, betont: wert == v).Vorlese(wert == v ? Texte.Gewaehlt(t) : t).Mit(Texte.VorschauTipp);
                k.Margin = new Thickness(0);
                k.Tag = Fussleiste.Bleibt;
                k.Click += (_, _) => drei.Vorschau = wert;
                reihe.Children.Add(k);
            }
            _vorschauListe.Children.Add(reihe);
        }
        _vorschauListe.Spacing = 10;
        Reihe((Texte.Tag, v with { Nacht = false }), (Texte.Nacht, v with { Nacht = true }));
        Reihe([.. GodotAnsicht.Jahreszeiten.Select(j => (j.Name, v with { Jahreszeit = j.Wert }))]);
        Reihe([.. GodotAnsicht.Feste.Select(f => (f.Name, v with { Fest = f.Wert }))]);
    }

    /// <summary>
    /// Eben gezeigte oder verschobene Knoepfe sofort antippbar machen: nach dem ersten Zeichnen alle Teile noch einmal zeichnen
    /// (Treffer von Maus und Finger zaehlen gegen die beim letzten Zeichnen gemerkten Grenzen).
    /// </summary>
    internal static void Antippbar(Control c)
    {
        // nach dem ersten Zeichnen (naechstes Bild, danach wartende Arbeit) alle Teile neu zeichnen lassen
        TopLevel.GetTopLevel(c)?.RequestAnimationFrame(_ => Dispatcher.UIThread.Post(() =>
        {
            foreach (var v in c.GetSelfAndVisualDescendants())
            {
                v.InvalidateVisual();
            }
        }, DispatcherPriority.Background));
    }

    private static void Haken(Button? k, string text, bool an)
    {
        if (k?.Content is TextBlock t)
        {
            t.Text = (an ? "✓ " : "    ") + text;
        }
    }
}
