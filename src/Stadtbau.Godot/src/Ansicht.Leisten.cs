using Godot;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.83.0 Schritt 1 (Nico 17.12.2026, P12-996 Frage 1 = a): das Godot-Fenster bekommt selbst die Leisten der 3D-Teile, mit denselben
/// Woertern (<see cref="Texte"/>) und in derselben Reihenfolge wie das bisherige Werkzeug. Links die Gruppen zum Setzen (Straßen und
/// Wege, Natur und Licht mit „Gelände malen“, Wasser), oben „Wählen“, „Mehrere wählen“, „Maßband“, „Einrasten“, „Setzen beenden“,
/// rechts „Ausgewähltes Stück“ (Drehen, Spiegeln, Kopieren, Löschen, Tür setzen) und Rückgängig/Wiederholen, unten die Knoepfe der
/// Kamera (+, −, „Ganze Stadt zeigen“, Steiler, Flacher, ?). Jeder Knopf ruft nur den Ablauf (<see cref="AussenAblauf"/>,
/// <see cref="DreiAblauf"/>); die Knoepfe sind fingergross (Tablet).
/// </summary>
public partial class Ansicht
{
    private PanelContainer _links = null!, _rechts = null!, _kameraLeiste = null!;
    private Label _auswahlName = null!;
    private Button _rueck = null!, _vor = null!, _einrasten = null!, _mehrere = null!, _massband = null!, _setzenEnde = null!;
    private readonly List<Button> _stueckKnoepfe = [];
    private Label _pinselGroesse = null!;

    private void LeistenBauen()
    {
        var sk = Skalierung();
        var thema = new Theme { DefaultFont = GD.Load<FontFile>("res://schrift/Roboto-Regular.ttf"), DefaultFontSize = (int)Math.Round(16 * sk) };
        Button Knopf(string text, Action a, Container wohin)
        {
            var k = new Button { Text = text, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 44) * sk };
            k.Pressed += () =>
            {
                a();
                LeistenZeigen();
            };
            wohin.AddChild(k);
            return k;
        }
        Button Setzen(string text, AussenArt art, string? modell, Container wohin, string? tipp = null)
        {
            var k = Knopf(text, () => SetzenWaehlen(art, modell), wohin);
            k.TooltipText = (tipp is null ? "" : tipp + " ") + Texte.SetzenKnopfTipp;
            return k;
        }
        HFlowContainer Reihe(Container wohin)
        {
            var r = new HFlowContainer();
            r.AddThemeConstantOverride("h_separation", (int)(4 * sk));
            r.AddThemeConstantOverride("v_separation", (int)(4 * sk));
            wohin.AddChild(r);
            return r;
        }
        Label Titel(string text, Container wohin)
        {
            var l = new Label { Text = text, ThemeTypeVariation = "HeaderSmall", MouseFilter = Control.MouseFilterEnum.Pass };
            wohin.AddChild(l);
            return l;
        }

        // ---- links: Setzen ----
        _links = new PanelContainer { Theme = thema };
        _links.SetAnchorsPreset(Control.LayoutPreset.LeftWide);
        _links.OffsetTop = 64 * sk;
        _links.OffsetRight = 300 * sk;
        _oberflaeche.AddChild(_links);
        var rollen = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _links.AddChild(rollen);
        var spalte = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rollen.AddChild(spalte);
        var werkzeuge = Reihe(spalte);
        Knopf(Texte.Waehlen, () =>
        {
            _ablauf.MassbandAn = false;
            _ablauf.MehrereWaehlen = false;
            _ablauf.SetzenBeenden();
        }, werkzeuge);
        _mehrere = Knopf(Texte.MehrereWaehlen, () => _ablauf.MehrereWaehlen = !_ablauf.MehrereWaehlen, werkzeuge);
        _massband = Knopf(Texte.Massband, () => _ablauf.MassbandAn = !_ablauf.MassbandAn, werkzeuge);
        _einrasten = Knopf(Texte.Einrasten, () => _ablauf.Raster = !_ablauf.Raster, werkzeuge);
        _mehrere.ToggleMode = _massband.ToggleMode = _einrasten.ToggleMode = true;
        _setzenEnde = Knopf(Texte.SetzenBeenden, _ablauf.SetzenBeenden, spalte);

        Titel(Texte.GruppeStrassen, spalte).TooltipText = Texte.TippGruppeStrassen;
        var strassen = Reihe(spalte);
        Setzen(Texte.Strasse, AussenArt.Strasse, null, strassen);
        Setzen(Texte.Zebrastreifen, AussenArt.Zebrastreifen, null, strassen, Texte.ZebrastreifenTipp);
        Setzen(Texte.Ampel, AussenArt.Ampel, null, strassen, Texte.AmpelTipp);
        Setzen(Texte.Haltestelle, AussenArt.Haltestelle, null, strassen, Texte.HaltestelleTipp);
        Setzen(Texte.Parkplatz, AussenArt.Parkplatz, null, strassen, Texte.ParkplatzTipp);
        var ziehen = Reihe(spalte);
        Setzen(Texte.StrasseZiehen, AussenArt.Ziehen, AussenBearbeitung.ZiehKennung(ZiehArt.Strasse), ziehen, Texte.StrasseZiehenTipp);
        Setzen(Texte.FusswegZiehen, AussenArt.Ziehen, AussenBearbeitung.ZiehKennung(ZiehArt.Fussweg), ziehen, Texte.FusswegZiehenTipp);
        Setzen(Texte.BahnZiehen, AussenArt.Ziehen, AussenBearbeitung.ZiehKennung(ZiehArt.Bahn), ziehen, Texte.BahnZiehenTipp);
        var kurven = Reihe(spalte);
        Knopf(Texte.Kurve90, () => SetzenWaehlen(AussenArt.Kurve, Strassenkurve.Kennung(Strassenkurve.Bogen, 90, KurvenRadius, false)), kurven).TooltipText =
            Texte.Kurve90Tipp + " " + Texte.SetzenKnopfTipp;
        Setzen(Texte.Kurve45, AussenArt.Kurve, Strassenkurve.Kennung(Strassenkurve.Bogen, 45, 2, false), kurven, Texte.Kurve45Tipp);
        Setzen(Texte.SKurve, AussenArt.Kurve, Strassenkurve.Kennung(Strassenkurve.S, 45, 2, false), kurven, Texte.SKurveTipp);
        var radius = Reihe(spalte);
        radius.AddChild(new Label { Text = Texte.KurvenRadius, TooltipText = Texte.KurvenRadiusTipp, MouseFilter = Control.MouseFilterEnum.Pass });
        _radiusWahl = new OptionButton { FocusMode = Control.FocusModeEnum.None, TooltipText = Texte.KurvenRadiusTipp, CustomMinimumSize = new Vector2(80, 44) * sk };
        foreach (var r in new[] { "1", "2", "3" })
        {
            _radiusWahl.AddItem(r);
        }
        // Vorgabe 2 wie die Auswahl „Radius“ des bisherigen Werkzeugs
        _radiusWahl.Select(1);
        _radiusWahl.ItemSelected += _ =>
        {
            if (_ablauf.SetzenArt == AussenArt.Kurve && Strassenkurve.Lesen(_ablauf.SetzenModell) is { Form: Strassenkurve.Bogen, Winkel: 90 } k)
            {
                _ablauf.SetzenModell = Strassenkurve.Kennung(k.Form, 90, KurvenRadius, k.Gespiegelt);
            }
        };
        radius.AddChild(_radiusWahl);
        var kreise = Reihe(spalte);
        Setzen(Texte.KreisverkehrKlein, AussenArt.Kreisverkehr, AussenBearbeitung.Kennung(2), kreise, Texte.KreisverkehrKleinTipp);
        Setzen(Texte.KreisverkehrGross, AussenArt.Kreisverkehr, AussenBearbeitung.Kennung(3), kreise, Texte.KreisverkehrGrossTipp);
        Titel(Texte.BahnGruppe, spalte).TooltipText = Texte.TippBahn;
        var bahn = Reihe(spalte);
        Setzen(Texte.Bahn, AussenArt.Bahn, null, bahn, Texte.BahnTipp);

        Titel(Texte.GruppeNatur, spalte).TooltipText = Texte.TippGruppeNatur;
        var natur = Reihe(spalte);
        Setzen(Texte.Baum, AussenArt.Baum, null, natur);
        Setzen(Texte.Park, AussenArt.Park, null, natur);
        Setzen(Texte.Beet, AussenArt.Beet, null, natur);
        Setzen(Texte.Laterne, AussenArt.Laterne, null, natur);
        Setzen(Texte.Huegel, AussenArt.Huegel, null, natur, Texte.HuegelTipp);
        Titel(Texte.Pinsel, spalte).TooltipText = Texte.PinselTipp;
        var pinsel = Reihe(spalte);
        foreach (var (art, name) in new[] { (PinselArt.Heben, Texte.PinselHeben), (PinselArt.Senken, Texte.PinselSenken), (PinselArt.Glaetten, Texte.PinselGlaetten) })
        {
            _pinselKnoepfe[art] = Knopf(name, () =>
            {
                _ablauf.SetzenBeenden();
                _ablauf.GelaendePinsel = _ablauf.GelaendePinsel == art ? null : art;
            }, pinsel);
        }
        var groesse = Reihe(spalte);
        groesse.AddChild(new Label { Text = Texte.PinselGroesse });
        Knopf("−", () => PinselGroesseSchritt(-1), groesse);
        _pinselGroesse = new Label();
        groesse.AddChild(_pinselGroesse);
        Knopf("+", () => PinselGroesseSchritt(1), groesse);
        spalte.AddChild(new Label { Text = Texte.PinselStaerkeTitel });
        var staerken = Reihe(spalte);
        for (var i = 0; i < AussenBearbeitung.PinselStaerken.Count; i++)
        {
            var wert = AussenBearbeitung.PinselStaerken[i];
            _staerkeKnoepfe[wert] = Knopf(Texte.PinselStaerkeName(i, wert), () => _ablauf.PinselStaerke = wert, staerken);
        }

        Titel(Texte.WasserGruppe, spalte).TooltipText = Texte.TippWasser;
        var wasser = Reihe(spalte);
        Setzen(Texte.Fluss, AussenArt.Fluss, null, wasser, Texte.FlussTipp);
        Setzen(Texte.FlussZiehen, AussenArt.Ziehen, AussenBearbeitung.ZiehKennung(ZiehArt.Fluss), wasser, Texte.FlussZiehenTipp);
        Setzen(Texte.Teich, AussenArt.Teich, null, wasser, Texte.TeichTipp);
        Setzen(Texte.TeichRund, AussenArt.Teich, "rund", wasser, Texte.TeichRundTipp);
        Setzen(Texte.Steg, AussenArt.Steg, null, wasser, Texte.StegTipp);

        // ---- rechts: Ausgewähltes Stück, Rückgängig/Wiederholen ----
        _rechts = new PanelContainer { Theme = thema };
        _rechts.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _rechts.OffsetTop = 64 * sk;
        _rechts.OffsetLeft = -280 * sk;
        _rechts.GrowHorizontal = Control.GrowDirection.Begin;
        _oberflaeche.AddChild(_rechts);
        var rechts = new VBoxContainer();
        _rechts.AddChild(rechts);
        var verlauf = Reihe(rechts);
        _rueck = Knopf(Texte.Rueckgaengig, () => _projekt?.Rueckgaengig(), verlauf);
        _vor = Knopf(Texte.Wiederholen, () => _projekt?.Wiederholen(), verlauf);
        Titel(Texte.Auswahl, rechts);
        _auswahlName = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(240, 0) * sk };
        rechts.AddChild(_auswahlName);
        var stueck = Reihe(rechts);
        _stueckKnoepfe.Add(Knopf(Texte.Drehen, () =>
        {
            if (_ablauf.GruppeAktiv)
            {
                _ablauf.GruppeDrehen();
            }
            else
            {
                _ablauf.Drehen();
            }
        }, stueck));
        _stueckKnoepfe.Add(Knopf(Texte.Spiegeln, _ablauf.Spiegeln, stueck));
        _stueckKnoepfe.Add(Knopf(Texte.Kopie, () =>
        {
            if (_ablauf.GruppeAktiv)
            {
                _ablauf.GruppeKopieren();
            }
            else
            {
                _ablauf.Kopieren();
            }
        }, stueck));
        _stueckKnoepfe.Add(Knopf(Texte.Loeschen, () =>
        {
            if (_ablauf.GruppeAktiv)
            {
                _ablauf.GruppeLoeschen();
            }
            else
            {
                _ablauf.Loeschen();
            }
        }, stueck));
        _stueckKnoepfe.Add(Knopf(Texte.TuerSetzenKnopf, () =>
        {
            if (_ablauf.TuerFuer is not null)
            {
                _ablauf.TuerSetzenBeenden();
            }
            else if (_ablauf.Auswahl is { } s)
            {
                _ablauf.TuerSetzenStarten(s);
            }
        }, stueck));

        // ---- unten: Kamera ----
        _kameraLeiste = new PanelContainer { Theme = thema };
        _kameraLeiste.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        _kameraLeiste.GrowHorizontal = Control.GrowDirection.Both;
        _kameraLeiste.GrowVertical = Control.GrowDirection.Begin;
        _oberflaeche.AddChild(_kameraLeiste);
        var kamera = new HBoxContainer();
        _kameraLeiste.AddChild(kamera);
        Knopf("+", () => _drei.Zoomen(1.25f), kamera).TooltipText = Texte.Vergroessern + ": " + Texte.ZoomTipp;
        Knopf("−", () => _drei.Zoomen(0.8f), kamera).TooltipText = Texte.Verkleinern + ": " + Texte.ZoomTipp;
        Knopf(Texte.GanzeStadtZeigen, _drei.GanzeStadt, kamera).TooltipText = Texte.GanzeStadt3DTipp;
        Knopf(Texte.Steiler, () => _drei.Kippen(8), kamera).TooltipText = Texte.KippenTipp;
        Knopf(Texte.Flacher, () => _drei.Kippen(-8), kamera).TooltipText = Texte.KippenTipp;
        var hilfe = Knopf("?", () => _hilfe.PopupCentered(), kamera);
        hilfe.TooltipText = Texte.Hilfe3DKnopf + ": " + Texte.Hilfe3DTipp;
        _hilfe = new AcceptDialog { Title = Texte.Hilfe3D, DialogText = Texte.Ansicht3DHinweis, DialogAutowrap = true, Size = new Vector2I(520, 300) * (int)Math.Ceiling(sk) };
        _oberflaeche.AddChild(_hilfe);

        _ablauf.AuswahlGeaendert += LeistenZeigen;
        _ablauf.SetzenGeaendert += LeistenZeigen;
        _ablauf.MehrereGeaendert += LeistenZeigen;
        _ablauf.TuerModusGeaendert += LeistenZeigen;
        _ablauf.PinselGeaendert += LeistenZeigen;
        LeistenZeigen();
    }

    private AcceptDialog _hilfe = null!;
    private readonly Dictionary<PinselArt, Button> _pinselKnoepfe = [];
    private readonly Dictionary<float, Button> _staerkeKnoepfe = [];
    private OptionButton _radiusWahl = null!;

    /// <summary>Radius der Kurve 90° wie im bisherigen Werkzeug (Auswahl 1, 2, 3).</summary>
    private double KurvenRadius => _radiusWahl.Selected switch { 0 => 1, 2 => 3, _ => 2 };

    /// <summary>Pinselgroesse einen Schritt in der festen Liste (wie das bisherige Werkzeug).</summary>
    private void PinselGroesseSchritt(int richtung)
    {
        var liste = AussenBearbeitung.PinselGroessen;
        var i = liste.ToList().IndexOf(_ablauf.PinselGroesse);
        _ablauf.PinselGroesse = liste[Math.Clamp((i < 0 ? 1 : i) + richtung, 0, liste.Count - 1)];
    }

    /// <summary>Welche Art das naechste Setzen hat (wie „AussenSetzenWaehlen“ des bisherigen Werkzeugs).</summary>
    private void SetzenWaehlen(AussenArt art, string? modell)
    {
        if (_ablauf.Projekt is null)
        {
            return;
        }
        _ablauf.GelaendePinsel = null;
        _ablauf.SetzenArt = art;
        _ablauf.SetzenModell = modell;
    }

    /// <summary>Leisten nach einer Aenderung auffrischen (Knopf an/aus, Name des Stuecks).</summary>
    private void LeistenZeigen()
    {
        if (_links is null)
        {
            return;
        }
        var bauen = _ablauf.Projekt is not null;
        _links.Visible = _rechts.Visible = bauen;
        _rueck.Disabled = _projekt is null || _projekt.NurLesen;
        _vor.Disabled = _rueck.Disabled;
        _mehrere.SetPressedNoSignal(_ablauf.MehrereWaehlen);
        _massband.SetPressedNoSignal(_ablauf.MassbandAn);
        _einrasten.SetPressedNoSignal(_ablauf.Raster);
        _setzenEnde.Visible = _ablauf.SetzenArt is not null || _ablauf.GelaendePinsel is not null;
        _pinselGroesse.Text = _ablauf.PinselGroesse.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));
        var gewaehlt = _ablauf.Gewaehlt;
        _auswahlName.Text = _ablauf.GruppeAktiv ? Texte.GruppeGewaehlt(_ablauf.Gruppe.Count)
            : _ablauf.Auswahl is { } s && _ablauf.Projekt is { } p && AussenBearbeitung.Gueltig(p.AussenStand, s) ? Texte.ArtName(s.Art) : "";
        // gewaehlter Pinsel und gewaehlte Staerke gedrueckt, im Tipp „gewählt“ (wie die Namen des bisherigen Werkzeugs)
        foreach (var (art, k) in _pinselKnoepfe)
        {
            k.ToggleMode = true;
            k.SetPressedNoSignal(_ablauf.GelaendePinsel == art);
            k.TooltipText = Texte.PinselTipp + (_ablauf.GelaendePinsel == art ? ", " + Texte.SetzenGewaehlt : "");
        }
        foreach (var (wert, k) in _staerkeKnoepfe)
        {
            k.ToggleMode = true;
            var an = Math.Abs(_ablauf.PinselStaerke - wert) < 1e-6f;
            k.SetPressedNoSignal(an);
            k.TooltipText = Texte.PinselStaerkeTipp + (an ? ", " + Texte.SetzenGewaehlt : "");
        }
        foreach (var k in _stueckKnoepfe)
        {
            k.Disabled = gewaehlt.Count == 0;
        }
    }
}
