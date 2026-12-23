using System.Diagnostics;
using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.GodotSpiel;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.83.0 Schritt 2 (Weisung P12-994/999/1007, WG-08 Abschnitt 2 „Entwerfen“): der Editor „Gebäude entwerfen“ im Godot-Werkzeug.
/// Gezeigt wird wie im bisherigen Werkzeug eine kleine leere Stadt mit dem Gebaeude (<see cref="EntwurfAnsicht3D.Stadt"/>), gerechnet
/// mit derselben Rechnung wie die Stadt (<see cref="StadtRechnen"/>) und gezeichnet mit derselben Darstellung. Maus und Finger gehen an
/// <see cref="EntwurfDreiAblauf"/> (Stadtbau.Core, dieselbe Auswertung wie die bisherige Vorschau), jeder Schritt am Entwurf an
/// <see cref="EntwurfAblauf"/>; Speichern als Blueprint ueber <see cref="EntwurfAblauf.Speichern"/> (dieselbe Datei). Die Leisten
/// haben dieselben Woerter (<see cref="Texte"/>) und dieselbe Reihenfolge wie das bisherige Werkzeug: links die Teile nach Gruppen,
/// oben Titel, Speichern, Zurück und die Ebenen, unten die Kamera, rechts Auswahl, Farbe, Grenzen, Prüfungen, Nacht und Raster.
/// Die Stadt bleibt im Speicher und kommt beim Zurückgehen ohne neue Rechnung wieder.
/// </summary>
public partial class Ansicht : IEntwurfBild
{
    private EntwurfAblauf? _entwurf;
    private EntwurfDreiAblauf? _entwurfDrei;
    private List<StadtbauFund> _entwurfFunde = [];
    private (Stadtdaten D, StadtSzene? Szene, Kamera? K, int Jahreszeit)? _stadtVorEntwurf;
    private Task<(Stadtdaten Daten, StadtSzene Szene, StadtFassung Fassung)>? _entwurfBau;
    private int _entwurfStand, _entwurfGebaut = -1;
    private long _entwurfAenderung;
    private bool _entwurfNacht;
    private bool _entwurfRaster = true;
    private Control _entwurfLinks = null!, _entwurfOben = null!, _entwurfRechts = null!, _entwurfKamera = null!;
    private Label _entwurfTitel = null!, _entwurfStatus = null!, _entwurfGrenzText = null!;
    private ProgressBar _entwurfGrenzBalken = null!;
    private HBoxContainer _entwurfEbenen = null!;
    private VBoxContainer _entwurfAuswahl = null!, _entwurfPruefungen = null!, _entwurfFarbe = null!;
    private readonly Dictionary<string, Button> _teilKnoepfe = [];
    private Button _entwerfenKnopf = null!;
    private CheckBox _entwurfNachtKnopf = null!, _entwurfRasterKnopf = null!;

    /// <summary>Ist der Editor offen?</summary>
    internal bool EntwurfOffen => _entwurf is not null;

    /// <summary>Zeit von der letzten Aenderung im Editor bis zur neu gebauten Vorschau in ms (Messung, -1 = noch keine).</summary>
    internal double EntwurfMs { get; private set; } = -1;

    Kamera? IEntwurfBild.Kamera => _k;

    float IEntwurfBild.Breite => GetViewport().GetVisibleRect().Size.X;

    float IEntwurfBild.Hoehe => GetViewport().GetVisibleRect().Size.Y;

    IReadOnlyList<StadtbauFund> IEntwurfBild.Funde => _entwurfFunde;

    void IEntwurfBild.AnfordernBild()
    {
    }

    void IEntwurfBild.NeuZeichnen() => _zeichen?.QueueRedraw();

    void IEntwurfBild.Melden(string text) => Melden(text);

    // ---- Oeffnen und Schliessen ------------------------------------------------------------------------

    /// <summary>Knopf „Gebäude entwerfen“ der Kopfleiste: gibt es eigene Blueprints, fragt es wie bisher „neu oder weiter“.</summary>
    private void EntwerfenFragen()
    {
        if (_entwurf is not null || _d is null || _neubau is not null)
        {
            return;
        }
        if (_teil is not null)
        {
            EntwurfBereit?.Invoke();
            return;
        }
        var eigene = EntwurfAblauf.EigeneBlueprints(_ordner);
        if (eigene.Count == 0)
        {
            EntwurfOeffnen(null);
            return;
        }
        var fenster = new ConfirmationDialog { Title = Texte.GebaeudeEntwerfen, OkButtonText = Texte.EntwurfNeu, CancelButtonText = Texte.Abbrechen };
        var inhalt = new VBoxContainer();
        inhalt.AddChild(new Label { Text = Texte.EntwurfFrage, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        inhalt.AddChild(new Label { Text = Texte.EntwurfWeiter + ":" });
        var wahl = new OptionButton();
        foreach (var b in eigene)
        {
            wahl.AddItem(b.Name);
        }
        wahl.Select(0);
        inhalt.AddChild(wahl);
        fenster.AddChild(inhalt);
        fenster.Confirmed += () => EntwurfOeffnen(null);
        fenster.AddButton(Texte.EntwurfWeiter, true, "weiter");
        fenster.CustomAction += a =>
        {
            if (a == "weiter" && wahl.Selected >= 0)
            {
                fenster.Hide();
                EntwurfOeffnen(eigene[wahl.Selected]);
            }
        };
        Zeigen(fenster);
    }

    /// <summary>Fenster ueber der Oberflaeche zeigen; es loescht sich beim Schliessen selbst.</summary>
    private void Zeigen(AcceptDialog fenster)
    {
        fenster.DialogAutowrap = true;
        fenster.VisibilityChanged += () =>
        {
            if (!fenster.Visible)
            {
                fenster.QueueFree();
            }
        };
        _oberflaeche.AddChild(fenster);
        fenster.PopupCentered(new Vector2I(560, 220));
    }

    /// <summary>Editor oeffnen (neu oder mit einem eigenen Blueprint); die Stadt bleibt im Speicher.</summary>
    internal void EntwurfOeffnen(Blueprint? weiter)
    {
        if (_d is null || _entwurf is not null)
        {
            return;
        }
        var e = weiter is null ? new Entwurf() : Entwurf.Aus(weiter);
        if (e is null)
        {
            return;
        }
        _stadtVorEntwurf = (_d, _szene, _k, _shaderJahreszeit);
        _entwurf = new EntwurfAblauf(e);
        _entwurfDrei = new EntwurfDreiAblauf(_entwurf, this);
        _entwurfRaster = WerkzeugEinstellungen.RasterZeigen(_ordner);
        _entwurfRasterKnopf.SetPressedNoSignal(_entwurfRaster);
        _entwurf.AuswahlGeaendert += () =>
        {
            EntwurfAuswahlZeigen();
            EntwurfAnders?.Invoke();
            _zeichen.QueueRedraw();
        };
        e.Geaendert += EntwurfNeu;
        _entwurfTitel.Text = Texte.EntwurfTitel(e.Name ?? Texte.EntwurfTitelNeu);
        _k = null;
        _entwurfGebaut = -1;
        EntwurfEbenenZeigen();
        EntwurfLeistenZeigen();
        LeistenZeigen();
        EntwurfNeu();
        Melden(Texte.GebaeudeEntwerfen);
    }

    /// <summary>„Zurück zur Stadt“: bei ungespeicherten Teilen wie bisher mit Rueckfrage.</summary>
    private void EntwurfZurueckFragen()
    {
        if (_entwurf is not { } a)
        {
            return;
        }
        if (_teil is not null)
        {
            EntwurfZurueck?.Invoke();
            return;
        }
        if (!a.Ungespeichert || a.Entwurf.Teile.Count == 0)
        {
            EntwurfSchliessen();
            return;
        }
        var frage = new ConfirmationDialog { Title = Texte.EntwurfZurueck, DialogText = Texte.EntwurfZurueckFrage, OkButtonText = Texte.EntwurfVerwerfen, CancelButtonText = Texte.Abbrechen };
        frage.Confirmed += EntwurfSchliessen;
        Zeigen(frage);
    }

    /// <summary>Zurueck zur Stadt ohne Rueckfrage: die Stadt kommt aus dem Speicher wieder (keine neue Rechnung), die Kamera bleibt.</summary>
    internal void EntwurfSchliessen()
    {
        if (_entwurf is null || _stadtVorEntwurf is not { } vorher)
        {
            return;
        }
        _entwurf = null;
        _entwurfDrei = null;
        _entwurfBau = null;
        StadtAbbauen();
        _szene = vorher.Szene;
        _shaderJahreszeit = vorher.Jahreszeit;
        Aufbauen(vorher.D);
        _k = vorher.K;
        _augeGesetzt = false;
        _stadtVorEntwurf = null;
        _minute = _lichtWahl.Selected == 1 ? Nacht : Tag;
        LichtSetzen();
        EntwurfLeistenZeigen();
        LeistenZeigen();
        EntwurfAnders?.Invoke();
        _drei.StandGeaendert();
        Melden(_titel + (_projekt is null ? " (nur ansehen)" : ""));
    }

    // ---- Vorschau bauen -------------------------------------------------------------------------------

    /// <summary>Nach jeder Aenderung: Pruefung, Grenzen, Auswahl und die Vorschau neu (wie bisher).</summary>
    private void EntwurfNeu()
    {
        if (_entwurf is not { } a)
        {
            return;
        }
        _entwurfStand++;
        _entwurfAenderung = Stopwatch.GetTimestamp();
        _entwurfFunde = a.Entwurf.Pruefen(Katalog.Bauteil);
        var dreiecke = Bauteile.Dreiecke(a.Entwurf.Teile, Katalog.Bauteil);
        _entwurfGrenzBalken.Value = Math.Min(100, dreiecke * 100.0 / Bauteile.GrenzeDreiecke);
        var anteil = dreiecke / (double)Bauteile.GrenzeDreiecke;
        _entwurfGrenzBalken.Modulate = anteil > 1 ? new Color("#F87171") : anteil >= StadtbauPruefung.GelbAb ? new Color("#FBBF24") : new Color("#34D399");
        _entwurfGrenzText.Text = Texte.EntwurfGrenzText(dreiecke);
        EntwurfPruefungZeigen();
        EntwurfAuswahlZeigen();
        EntwurfFarbeZeigen();
        _entwurfDrei?.StandGeaendert();
        EntwurfAnders?.Invoke();
        EntwurfBauen();
    }

    /// <summary>Die kleine Stadt mit dem Gebaeude im Hintergrund rechnen (der neueste Stand gewinnt).</summary>
    private void EntwurfBauen()
    {
        if (_entwurf is not { } a || _entwurfBau is not null || (_entwurfGebaut == _entwurfStand && _d is not null))
        {
            return;
        }
        var kopie = new Entwurf { HalleWunsch = a.Entwurf.HalleWunsch };
        kopie.Teile.AddRange(a.Entwurf.Teile);
        kopie.Eingaenge.AddRange(a.Entwurf.Eingaenge);
        foreach (var (teil, wert) in a.Entwurf.Farben)
        {
            Py.Setzen(kopie.Farben, teil, wert);
        }
        var ebene = a.Ebene;
        var daten = _projekt?.Daten ?? _vorrat.Aktiv;
        var stand = _entwurfStand;
        _entwurfStatus.Text = Texte.Ansicht3DBaut;
        var ohneVorrat = EntwurfOhneVorrat;
        _entwurfBau = Task.Run(() =>
        {
            StadtSzene? szene = null;
            var fassung = EntwurfAnsicht3D.Stadt(kopie, ebene, daten);
            Stadtdaten d;
            // P12-1020 B4: mit eigenem Vorrat der Entwurfs-Stadt (Grafik, Festzeiten, Geschaefte nur einmal lesen, unveraenderte Orte
            // und Stadtteile aus dem letzten Bau); das Ergebnis ist dasselbe wie frisch gerechnet (Entwurfprobe: Bytes und Bild)
            lock (_entwurfTeilbau)
            {
                _entwurfTeilbau.Pruefen = _entwurfTeilbauErstes;
                d = StadtRechnen.Rechnen(Quelle.Lesen, z => { if (z.StartsWith("Stadt gerechnet", StringComparison.Ordinal)) { GD.Print("ENTWURF " + z); } }, true, true, null, Lernplattform.Core.Spiel.Jahreszeit.Sommer, fassung, s => szene = s, grafikDazu: GrafikDazu(fassung),
                    teilbau: ohneVorrat ? null : _entwurfTeilbau);
                _entwurfTeilbauErstes = false;
            }
            return (d, szene ?? throw new InvalidOperationException("keine Szene"), fassung);
        });
        _entwurfBauStand = stand;
    }

    private int _entwurfBauStand;

    /// <summary>P12-1020 B4: Vorrat der Entwurfs-Stadt fuer die ganze Sitzung (eigener, nie der Vorrat der Projekt-Stadt).</summary>
    private readonly StadtRechnen.Teilbau _entwurfTeilbau = new();
    private bool _entwurfTeilbauErstes = true;

    /// <summary>Gegenprobe und Messung „vorher“: <c>--entwurf-ohne-vorrat</c> rechnet die Vorschau jedes Mal frisch (wie bis S 0.82.0).</summary>
    private static bool EntwurfOhneVorrat => AlleArgs().Contains("--entwurf-ohne-vorrat");

    /// <summary>Je Bild: ist die Vorschau fertig, sie in diesem Bild aufbauen (die Kamera bleibt; beim ersten Mal ganz zeigen).</summary>
    private void EntwurfPruefen()
    {
        if (_entwurfBau is not { IsCompleted: true } t)
        {
            return;
        }
        _entwurfBau = null;
        if (_entwurf is null)
        {
            return;
        }
        if (t.IsFaulted)
        {
            _entwurfStatus.Text = Texte.Ansicht3DFehler;
            _ordner.FehlerEinmal("3D-Ansicht Gebaeude entwerfen (Godot)", t.Exception);
            GD.PrintErr("STADTBAU_GODOT_FEHLER Entwurf bauen: " + t.Exception?.GetBaseException());
            _entwurfGebaut = _entwurfBauStand;
            return;
        }
        var (d, szene, gerechnet) = t.Result;
        var erstes = _k is null;
        EntwurfBytesPruefen(d, gerechnet);
        var aufbauUhr = Stopwatch.StartNew();
        StadtAbbauen();
        _szene = szene;
        _shaderJahreszeit = (int)Lernplattform.Core.Spiel.Jahreszeit.Sommer;
        Aufbauen(d);
        _augeGesetzt = false;
        _minute = _entwurfNacht ? Nacht : Tag;
        LichtSetzen();
        if (erstes)
        {
            _k = SpielKamera.Draussen(EntwurfAnsicht3D.Groesse / 2f, EntwurfAnsicht3D.Groesse / 2f, szene.Breite, szene.Tiefe);
            _entwurfDrei?.GanzZeigen();
        }
        _entwurfGebaut = _entwurfBauStand;
        _entwurfStatus.Text = "";
        EntwurfMs = Stopwatch.GetElapsedTime(_entwurfAenderung).TotalMilliseconds;
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"ENTWURF gebaut in {EntwurfMs:0} ms (davon Rechnen {d.GesamtMs} ms, Aufbau {aufbauUhr.Elapsed.TotalMilliseconds:0} ms), Teile {_entwurf.Entwurf.Teile.Count}"));
        _zeichen.QueueRedraw();
        EntwurfBauen();
    }

    // ---- Leisten --------------------------------------------------------------------------------------

    private void EntwurfLeistenBauen(Theme thema, float sk)
    {
        Button Knopf(string text, string tipp, Action a, Container wohin)
        {
            var k = new Button { Text = text, TooltipText = tipp, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 44) * sk };
            k.Pressed += a;
            wohin.AddChild(k);
            return k;
        }
        Label Titel(string text, Container wohin)
        {
            var l = new Label { Text = text, ThemeTypeVariation = "HeaderSmall", MouseFilter = Control.MouseFilterEnum.Pass };
            wohin.AddChild(l);
            return l;
        }
        VBoxContainer Karte(Container wohin)
        {
            var p = new PanelContainer();
            var v = new VBoxContainer();
            p.AddChild(v);
            wohin.AddChild(p);
            return v;
        }

        // ---- links: Teile nach Gruppen ----
        var links = new PanelContainer { Theme = thema, Visible = false };
        links.SetAnchorsPreset(Control.LayoutPreset.LeftWide);
        links.OffsetRight = 300 * sk;
        _oberflaeche.AddChild(links);
        _entwurfLinks = links;
        var rollen = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        links.AddChild(rollen);
        var spalte = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rollen.AddChild(spalte);
        Titel(Texte.EntwurfTeile, spalte);
        foreach (var (name, tipp, teile) in EntwurfAblauf.TeileNachGruppen())
        {
            var liste = new VBoxContainer { Visible = name == Texte.EntwurfGruppeWaende };
            var kopf = new Button { Text = (liste.Visible ? "▾ " : "▸ ") + name, TooltipText = tipp, ToggleMode = true, ButtonPressed = liste.Visible, FocusMode = Control.FocusModeEnum.None,
                Alignment = HorizontalAlignment.Left, CustomMinimumSize = new Vector2(0, 44) * sk };
            kopf.Toggled += an =>
            {
                liste.Visible = an;
                kopf.Text = (an ? "▾ " : "▸ ") + name;
            };
            spalte.AddChild(kopf);
            spalte.AddChild(liste);
            foreach (var (id, a) in teile)
            {
                var k = Knopf(a.Anzeige, a.Anzeige, () => { }, liste);
                k.ToggleMode = true;
                k.Alignment = HorizontalAlignment.Left;
                k.Toggled += an => EntwurfTeilWaehlen(an ? id : null);
                _teilKnoepfe[id] = k;
            }
        }

        // ---- oben: Titel, Speichern, Zurück, Ebene, Status ----
        var oben = new PanelContainer { Theme = thema, Visible = false };
        oben.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        oben.GrowHorizontal = Control.GrowDirection.Both;
        _oberflaeche.AddChild(oben);
        _entwurfOben = oben;
        // S 0.83.0 (eigene Bildpruefung WG-10): die Leiste oben ist niedrig (zwei Zeilen ohne Umbruch, Hinweis unten an der
        // Kamera-Leiste); vorher verdeckte sie mit fuenf Zeilen das Gebaeude in der Mitte (1280 x 720)
        var obenSpalte = new VBoxContainer();
        oben.AddChild(obenSpalte);
        HBoxContainer Zeile(Container wohin)
        {
            var r = new HBoxContainer();
            r.AddThemeConstantOverride("separation", (int)(4 * sk));
            wohin.AddChild(r);
            return r;
        }
        var knoepfe = Zeile(obenSpalte);
        _entwurfTitel = Titel(Texte.EntwurfTitel(Texte.EntwurfTitelNeu), knoepfe);
        _entwurfTitel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        Knopf(Texte.EntwurfSpeichern, Texte.TippEntwurfSpeichern, EntwurfSpeichernFragen, knoepfe);
        Knopf(Texte.EntwurfZurueck, Texte.TippEntwurfZurueck, EntwurfZurueckFragen, knoepfe);
        var ebenen = Zeile(obenSpalte);
        ebenen.AddChild(new Label { Text = Texte.EntwurfEbene + ":", TooltipText = Texte.TippEntwurfEbene, MouseFilter = Control.MouseFilterEnum.Pass, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
        _entwurfEbenen = Zeile(ebenen);
        _entwurfStatus = new Label();
        obenSpalte.AddChild(_entwurfStatus);

        // ---- unten: Kamera ----
        var kameraLeiste = new PanelContainer { Theme = thema, Visible = false };
        kameraLeiste.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        kameraLeiste.GrowHorizontal = Control.GrowDirection.Both;
        kameraLeiste.GrowVertical = Control.GrowDirection.Begin;
        _oberflaeche.AddChild(kameraLeiste);
        _entwurfKamera = kameraLeiste;
        var kameraSpalte = new VBoxContainer { CustomMinimumSize = new Vector2(440, 0) * sk };
        kameraLeiste.AddChild(kameraSpalte);
        var hinweis = new Label { Text = Texte.EntwurfHinweis, AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.75f) };
        kameraSpalte.AddChild(hinweis);
        _nurGross.Add(hinweis);
        var kamera = new HBoxContainer();
        kameraSpalte.AddChild(kamera);
        Knopf("+", Texte.Vergroessern + ": " + Texte.ZoomTipp, () => _entwurfDrei?.Zoomen(1.25f), kamera);
        Knopf("−", Texte.Verkleinern + ": " + Texte.ZoomTipp, () => _entwurfDrei?.Zoomen(0.8f), kamera);
        Knopf(Texte.EntwurfKameraDrehen, Texte.TippEntwurfKamera, () => _entwurfDrei?.Drehen(45), kamera);
        Knopf(Texte.Steiler, Texte.KippenTipp, () => _entwurfDrei?.Kippen(8), kamera);
        Knopf(Texte.Flacher, Texte.KippenTipp, () => _entwurfDrei?.Kippen(-8), kamera);
        Knopf(Texte.EntwurfGanzZeigen, Texte.GanzeStadt3DTipp, () => _entwurfDrei?.GanzZeigen(), kamera);

        // ---- rechts: Auswahl, Farbe, Grenzen, Prüfungen, Nacht und Raster ----
        var rechts = new PanelContainer { Theme = thema, Visible = false };
        rechts.SetAnchorsPreset(Control.LayoutPreset.RightWide);
        rechts.OffsetLeft = -340 * sk;
        rechts.GrowHorizontal = Control.GrowDirection.Begin;
        _oberflaeche.AddChild(rechts);
        _entwurfRechts = rechts;
        var rRollen = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        rechts.AddChild(rRollen);
        var rSpalte = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rRollen.AddChild(rSpalte);
        _entwurfAuswahl = Karte(rSpalte);
        var farbe = Karte(rSpalte);
        Titel(Texte.FarbeKnopf, farbe);
        _entwurfFarbe = new VBoxContainer();
        farbe.AddChild(_entwurfFarbe);
        var grenzen = Karte(rSpalte);
        Titel(Texte.EntwurfGrenzen, grenzen);
        _entwurfGrenzBalken = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 14) * sk };
        grenzen.AddChild(_entwurfGrenzBalken);
        _entwurfGrenzText = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        grenzen.AddChild(_entwurfGrenzText);
        var pruefung = Karte(rSpalte);
        Titel(Texte.EntwurfPruefungen, pruefung);
        _entwurfPruefungen = new VBoxContainer();
        pruefung.AddChild(_entwurfPruefungen);
        var licht = Karte(rSpalte);
        _entwurfNachtKnopf = new CheckBox { Text = Texte.EntwurfNacht, TooltipText = Texte.TippEntwurfNacht, FocusMode = Control.FocusModeEnum.None };
        _entwurfNachtKnopf.Toggled += EntwurfNachtSetzen;
        licht.AddChild(_entwurfNachtKnopf);
        _entwurfRasterKnopf = new CheckBox { Text = Texte.EntwurfRaster, TooltipText = Texte.TippEntwurfRaster, FocusMode = Control.FocusModeEnum.None, ButtonPressed = true };
        _entwurfRasterKnopf.Toggled += RasterSetzen;
        licht.AddChild(_entwurfRasterKnopf);

        // ---- Kopfleiste: „Gebäude entwerfen“ ----
        _entwerfenKnopf = new Button { Text = Texte.GebaeudeEntwerfen, FocusMode = Control.FocusModeEnum.None };
        _entwerfenKnopf.Pressed += EntwerfenFragen;
        _kopfReihe.AddChild(_entwerfenKnopf);
        _kopfReihe.MoveChild(_entwerfenKnopf, _speichern.GetIndex() + 1);
    }

    private void EntwurfNachtSetzen(bool an)
    {
        _entwurfNacht = an;
        _entwurfNachtKnopf.SetPressedNoSignal(an);
        _minute = an ? Nacht : Tag;
        LichtSetzen();
    }

    /// <summary>Raster ein oder aus (Schalter und Taste G), gemerkt im Werkzeugordner wie bisher.</summary>
    private void RasterSetzen(bool an)
    {
        _entwurfRaster = an;
        _entwurfRasterKnopf.SetPressedNoSignal(an);
        _zeichen.QueueRedraw();
        EntwurfAnders?.Invoke();
        try
        {
            WerkzeugEinstellungen.RasterZeigenSetzen(_ordner, an);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _ordner.Fehler("Raster merken: " + e.Message);
            Melden(Texte.RasterFehler);
        }
    }

    /// <summary>Leisten des Editors zeigen, solange er offen ist; die Kopfleiste ohne Öffnen und Speichern der Stadt.</summary>
    private void EntwurfLeistenZeigen()
    {
        var an = _entwurf is not null;
        KlappenLegen();
        _oeffnen.Disabled = an;
        _liste.Disabled = an;
        _speichern.Disabled = an || _projekt is null || _projekt.NurLesen;
        _entwerfenKnopf.Disabled = _jahrWahl.Disabled = _festWahl.Disabled = an;
    }

    private void EntwurfEbenenZeigen()
    {
        foreach (var k in _entwurfEbenen.GetChildren())
        {
            k.QueueFree();
        }
        if (_entwurf is not { } a)
        {
            return;
        }
        for (var e = 0; e < Bauteile.Ebenen; e++)
        {
            var nr = e;
            var k = new Button
            {
                Text = Entwurf.EbeneName(e), ToggleMode = true, ButtonPressed = e == a.Ebene, TooltipText = Texte.EntwurfEbene + " " + Entwurf.EbeneName(e) + ": " + Texte.TippEntwurfEbene,
                FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 44) * Skalierung(),
            };
            k.Pressed += () => EntwurfEbeneSetzen(nr);
            _entwurfEbenen.AddChild(k);
        }
    }

    /// <summary>Ebene waehlen (Ebenen darueber werden ausgeblendet; die Vorschau baut neu).</summary>
    internal void EntwurfEbeneSetzen(int e)
    {
        if (_entwurf is not { } a)
        {
            return;
        }
        a.EbeneSetzen(e);
        var i = 0;
        foreach (var k in _entwurfEbenen.GetChildren().OfType<Button>())
        {
            k.SetPressedNoSignal(i++ == a.Ebene);
        }
        EntwurfAnders?.Invoke();
        _entwurfStand++;
        _entwurfAenderung = Stopwatch.GetTimestamp();
        _entwurfDrei?.SchattenWeg();
        EntwurfBauen();
    }

    /// <summary>Teil zum Setzen waehlen (null = wieder waehlen statt setzen).</summary>
    internal void EntwurfTeilWaehlen(string? id)
    {
        foreach (var (k, b) in _teilKnoepfe)
        {
            b.SetPressedNoSignal(k == id);
        }
        _entwurf?.TeilSetzen(id);
        EntwurfAnders?.Invoke();
        _entwurfDrei?.SchattenWeg();
        if (id is not null)
        {
            KlappenZu();
        }
    }

    private void EntwurfAuswahlZeigen()
    {
        if (_entwurfAuswahl is null)
        {
            return;
        }
        foreach (var k in _entwurfAuswahl.GetChildren())
        {
            k.QueueFree();
        }
        var sk = Skalierung();
        void Text(string text, bool fett = false, Color? farbe = null)
        {
            var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, ThemeTypeVariation = fett ? "HeaderSmall" : "" };
            if (farbe is { } f)
            {
                l.Modulate = f;
            }
            _entwurfAuswahl.AddChild(l);
        }
        HFlowContainer Reihe()
        {
            var r = new HFlowContainer();
            r.AddThemeConstantOverride("h_separation", (int)(4 * sk));
            _entwurfAuswahl.AddChild(r);
            return r;
        }
        void Knopf(string text, string tipp, Action a, Container wohin)
        {
            var k = new Button { Text = text, TooltipText = tipp, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 44) * sk };
            k.Pressed += a;
            wohin.AddChild(k);
        }
        Text(Texte.EntwurfAuswahl, true);
        if (_entwurf is not { } ab || ab.Auswahl < 0)
        {
            Text(Texte.EntwurfNichtsGewaehlt, farbe: new Color(1, 1, 1, 0.7f));
            return;
        }
        var nr = ab.Auswahl;
        var t = ab.Entwurf.Teile[nr];
        Text(t.Art?.Anzeige ?? t.Name, true);
        Text(Texte.EntwurfTeilStelle(t.Stockwerk, t.X, t.Y, Texte.SeiteName(t.Fassade)), farbe: new Color(1, 1, 1, 0.7f));
        var r1 = Reihe();
        Knopf(Texte.EntwurfDrehen, Texte.TippEntwurfDrehen, () => ab.Drehen(nr), r1);
        Knopf(Texte.EntwurfKopieren, Texte.TippEntwurfKopieren, () => ab.Kopieren(nr), r1);
        Knopf(Texte.EntwurfLoeschen, Texte.TippEntwurfLoeschen, () => ab.Loeschen(nr), r1);
        var r2 = Reihe();
        Knopf(Texte.EntwurfHoeher, Texte.TippEntwurfEbeneWechseln, () => ab.EbeneWechseln(nr, 1), r2);
        Knopf(Texte.EntwurfTiefer, Texte.TippEntwurfEbeneWechseln, () => ab.EbeneWechseln(nr, -1), r2);
        var r3 = Reihe();
        Knopf(Texte.EntwurfWest, Texte.EntwurfNachWest + ": " + Texte.TippEntwurfPfeile, () => ab.Verschieben(nr, -1, 0), r3);
        Knopf(Texte.EntwurfNord, Texte.EntwurfNachNord + ": " + Texte.TippEntwurfPfeile, () => ab.Verschieben(nr, 0, -1), r3);
        Knopf(Texte.EntwurfSued, Texte.EntwurfNachSued + ": " + Texte.TippEntwurfPfeile, () => ab.Verschieben(nr, 0, 1), r3);
        Knopf(Texte.EntwurfOst, Texte.EntwurfNachOst + ": " + Texte.TippEntwurfPfeile, () => ab.Verschieben(nr, 1, 0), r3);
        if (ab.Entwurf.Eingaenge.Any(e => e.X == t.X && e.Y == t.Y && e.Seite == t.Fassade && Entwurf.EingangMoeglich(t)))
        {
            Text(Texte.EntwurfIstEingang, true, new Color("#34D399"));
        }
        else if (Entwurf.EingangMoeglich(t))
        {
            Knopf(Texte.EntwurfAlsEingang, Texte.TippEntwurfEingang, () => ab.EingangFestlegen(nr), _entwurfAuswahl);
        }
    }

    private void EntwurfPruefungZeigen()
    {
        foreach (var k in _entwurfPruefungen.GetChildren())
        {
            k.QueueFree();
        }
        if (_entwurf is not { } a)
        {
            return;
        }
        if (_entwurfFunde.Count == 0)
        {
            _entwurfPruefungen.AddChild(new Label { Text = "✓ " + Texte.EntwurfAllesGut, Modulate = new Color("#34D399") });
            return;
        }
        foreach (var f in _entwurfFunde.OrderByDescending(f => f.Rot))
        {
            // S 0.33.0 (Sammelliste 273): Antippen zeigt die Ebene des Teils und waehlt es
            var k = new Button
            {
                Text = (f.Rot ? "● " : "○ ") + f.Text, TooltipText = f.Tipp, Alignment = HorizontalAlignment.Left, FocusMode = Control.FocusModeEnum.None,
                AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = f.Rot ? new Color("#F87171") : new Color("#FBBF24"), Flat = true,
            };
            var teil = a.TeilVon(f);
            k.Disabled = teil < 0;
            k.Pressed += () =>
            {
                if (a.TeilVon(f) is var i and >= 0)
                {
                    EntwurfEbeneSetzen(a.Entwurf.Teile[i].Stockwerk);
                    a.Waehlen(i);
                }
            };
            _entwurfPruefungen.AddChild(k);
        }
        // S 0.19.0 (Nico 3a): Etagen passen nicht mehr zum Entwurf: Knopf „Vorschlag neu“
        if (a.Entwurf.EtagenHinweise().Count > 0)
        {
            var neu = new Button { Text = Texte.EtagenVorschlagNeu, TooltipText = Texte.EntwurfVorschlagNeuTipp, FocusMode = Control.FocusModeEnum.None };
            neu.Pressed += () =>
            {
                a.Entwurf.EtagenNeu = true;
                EntwurfNeu();
            };
            _entwurfPruefungen.AddChild(neu);
        }
    }

    // ---- Farbe (wie FarbWahl des bisherigen Werkzeugs) -----------------------------------------------

    private string _farbTeil = Gebaeudefarben.Teile[0];
    private HSlider? _ton, _saettigung, _hell;

    private void EntwurfFarbeZeigen()
    {
        if (_entwurfFarbe is null)
        {
            return;
        }
        foreach (var k in _entwurfFarbe.GetChildren())
        {
            k.QueueFree();
        }
        if (_entwurf is not { } a)
        {
            return;
        }
        var sk = Skalierung();
        var reiter = new HFlowContainer();
        foreach (var t in Gebaeudefarben.AlleSchluessel)
        {
            var name = Gebaeudefarben.TeilName(t);
            var k = new Button { Text = name, ToggleMode = true, ButtonPressed = t == _farbTeil, TooltipText = name, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 44) * sk };
            k.Pressed += () =>
            {
                _farbTeil = t;
                EntwurfFarbeZeigen();
            };
            reiter.AddChild(k);
        }
        _entwurfFarbe.AddChild(reiter);
        var jetzt = SpielDaten.Get(a.Entwurf.Farben, _farbTeil) as string;
        var tuer = _farbTeil == Gebaeudefarben.TuerSchluessel;
        var name0 = tuer
            ? Gebaeudefarben.TuerName(jetzt)
            : jetzt is null ? null : Gebaeudefarben.Feste.FirstOrDefault(f => string.Equals(f.Wert, jetzt, StringComparison.OrdinalIgnoreCase)).Name ?? jetzt;
        _entwurfFarbe.AddChild(new Label { Text = Texte.FarbeJetzt(Gebaeudefarben.TeilName(_farbTeil), name0), AutowrapMode = TextServer.AutowrapMode.WordSmart });
        var felder = new HFlowContainer();
        IEnumerable<(string Name, string Wert, string Id)> liste = tuer
            ? Gebaeudefarben.TuerVarianten.Select(v => (v.Name, v.Wert, v.Id))
            : Gebaeudefarben.Feste.Select(f => (f.Name, f.Wert, f.Wert));
        foreach (var (name, wert, id) in liste)
        {
            var gewaehlt = string.Equals(jetzt, id, StringComparison.OrdinalIgnoreCase);
            var k = new Button { TooltipText = gewaehlt ? name + ", gewählt" : name, CustomMinimumSize = new Vector2(44, 44) * sk, FocusMode = Control.FocusModeEnum.None };
            var flaeche = new ColorRect { Color = new Color(wert), MouseFilter = Control.MouseFilterEnum.Ignore };
            flaeche.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            var rand = (gewaehlt ? 5 : 3) * sk;
            flaeche.OffsetLeft = flaeche.OffsetTop = rand;
            flaeche.OffsetRight = flaeche.OffsetBottom = -rand;
            k.AddChild(flaeche);
            k.Pressed += () => FarbeWaehlen(id);
            felder.AddChild(k);
        }
        _entwurfFarbe.AddChild(felder);
        var vorher = new Button { Text = Texte.FarbeWieVorher, TooltipText = Texte.FarbeWieVorherTipp, Disabled = jetzt is null, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 44) * sk };
        vorher.Pressed += () => FarbeWaehlen(null);
        _entwurfFarbe.AddChild(vorher);
        if (tuer)
        {
            _entwurfFarbe.AddChild(new Label { Text = Texte.FarbeTuerHinweis, AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.7f) });
        }
        // Weisung P12-1037: auch die Tuer bekommt eine eigene Farbe (Regler stehen auf der jetzigen Farbe, bei der Tuer auch auf einer festen)
        var jetztFarbe = tuer ? Gebaeudefarben.TuerWert(jetzt) : jetzt is not null && Gebaeudefarben.Gueltig(jetzt) ? Lernplattform.Core.Spiel.Probe.Netz.Farbe(jetzt) : null;
        var (h, s, v) = jetztFarbe is { } jf ? Gebaeudefarben.Hsv(jf) : (30f, 0.2f, 0.7f);
        _entwurfFarbe.AddChild(new Label { Text = Texte.FarbeEigene, TooltipText = Texte.FarbeEigeneTipp, ThemeTypeVariation = "HeaderSmall", MouseFilter = Control.MouseFilterEnum.Pass });
        var vorschau = new ColorRect { CustomMinimumSize = new Vector2(44, 44) * sk };
        var wertText = new Label();
        HSlider Regler(string titel, double max, double wertJetzt)
        {
            _entwurfFarbe.AddChild(new Label { Text = titel, Modulate = new Color(1, 1, 1, 0.7f) });
            var r = new HSlider { MinValue = 0, MaxValue = max, Step = 1, Value = wertJetzt, CustomMinimumSize = new Vector2(160, 44) * sk, FocusMode = Control.FocusModeEnum.None };
            r.ValueChanged += _ => Zeigen();
            _entwurfFarbe.AddChild(r);
            return r;
        }
        void Zeigen()
        {
            vorschau.Color = new Color(EigeneWert());
            wertText.Text = EigeneWert();
        }
        _ton = Regler(Texte.FarbeTon, 360, h);
        _saettigung = Regler(Texte.FarbeSaettigung, 100, s * 100);
        _hell = Regler(Texte.FarbeHell, 100, v * 100);
        var zeile = new HBoxContainer();
        zeile.AddChild(vorschau);
        zeile.AddChild(wertText);
        var uebernehmen = new Button { Text = Texte.FarbeUebernehmen, TooltipText = Texte.FarbeEigeneTipp, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 44) * sk };
        uebernehmen.Pressed += () => FarbeWaehlen(EigeneWert());
        zeile.AddChild(uebernehmen);
        _entwurfFarbe.AddChild(zeile);
        if (!tuer)
        {
            _entwurfFarbe.AddChild(new Label { Text = Texte.FarbeFamilieHinweis, AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.7f) });
        }
        Zeigen();
    }

    private string EigeneWert() => Gebaeudefarben.Wert(Gebaeudefarben.AusHsv((float)(_ton?.Value ?? 30), (float)((_saettigung?.Value ?? 20) / 100), (float)((_hell?.Value ?? 70) / 100)));

    /// <summary>Farbe eines Teils des ganzen Gebaeudes setzen (ein Schritt im Verlauf des Editors, wie bisher).</summary>
    private void FarbeWaehlen(string? wert) => _entwurf?.Entwurf.FarbeSetzen(_farbTeil, wert);

    // ---- Speichern ------------------------------------------------------------------------------------

    private void EntwurfSpeichernFragen()
    {
        if (_entwurf is not { } a)
        {
            return;
        }
        var fenster = new ConfirmationDialog { Title = Texte.EntwurfSpeichern, OkButtonText = Texte.Speichern, CancelButtonText = Texte.Abbrechen };
        var inhalt = new VBoxContainer();
        inhalt.AddChild(new Label { Text = Texte.BlueprintName });
        var name = new LineEdit { Text = a.Entwurf.Name ?? "", MaxLength = 40 };
        inhalt.AddChild(name);
        inhalt.AddChild(new Label { Text = Texte.BlueprintNameHinweis, AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.7f) });
        var fehler = new Label { Modulate = new Color("#F87171"), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        inhalt.AddChild(fehler);
        fenster.AddChild(inhalt);
        // das Fenster bleibt offen, solange der Name nicht passt (wie bisher)
        fenster.DialogHideOnOk = false;
        fenster.Confirmed += () =>
        {
            if (EntwurfSpeichern(name.Text.Trim()) is { } grund)
            {
                fehler.Text = grund;
                return;
            }
            fenster.Hide();
        };
        Zeigen(fenster);
        name.GrabFocus();
    }

    /// <summary>Als Blueprint speichern ohne Fenster (Bauprobe): null = gespeichert, sonst der Grund.</summary>
    internal string? EntwurfSpeichern(string name)
    {
        if (_entwurf is not { } a)
        {
            return Texte.BlueprintNurHaus;
        }
        if (a.Speichern(name, _ordner, _projekt, DateTime.Now, out var meldung) is { } grund)
        {
            return grund;
        }
        _entwurfTitel.Text = Texte.EntwurfTitel(name);
        Melden(meldung);
        EntwurfAnders?.Invoke();
        return null;
    }

    // ---- Eingabe und Zeichnen -------------------------------------------------------------------------

    /// <summary>Tasten des Editors wie bisher: R dreht, Entf loescht, Pfeile schieben, Esc hoert auf zu setzen, G Raster, Bild hoch/runter kippt.</summary>
    private bool EntwurfTaste(InputEventKey t)
    {
        if (_entwurf is not { } a || _entwurfDrei is not { } d || !t.Pressed)
        {
            return false;
        }
        switch (t.Keycode)
        {
            case Key.Escape when a.SetzenTeil is not null:
                EntwurfTeilWaehlen(null);
                return true;
            case Key.R when a.SetzenTeil is not null:
                a.SetzenDrehen();
                d.StandGeaendert();
                return true;
            case Key.R when a.Auswahl >= 0:
                a.Drehen(a.Auswahl);
                return true;
            case Key.Delete or Key.Backspace when a.Auswahl >= 0:
                a.Loeschen(a.Auswahl);
                return true;
            case Key.Left when a.Auswahl >= 0:
                return a.Verschieben(a.Auswahl, -1, 0);
            case Key.Right when a.Auswahl >= 0:
                return a.Verschieben(a.Auswahl, 1, 0);
            case Key.Up when a.Auswahl >= 0:
                return a.Verschieben(a.Auswahl, 0, -1);
            case Key.Down when a.Auswahl >= 0:
                return a.Verschieben(a.Auswahl, 0, 1);
            case Key.G:
                RasterSetzen(!_entwurfRaster);
                return true;
            case Key.Pageup:
                d.Kippen(8);
                return true;
            case Key.Pagedown:
                d.Kippen(-8);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Maus und Finger im Editor an <see cref="EntwurfDreiAblauf"/> (wie <see cref="EingabeAnDrei"/>).</summary>
    private void EingabeAnEntwurf(InputEvent e)
    {
        if (_entwurfDrei is not { } d)
        {
            return;
        }
        const long MausId = 1;
        switch (e)
        {
            case InputEventKey t:
                EntwurfTaste(t);
                return;
            case InputEventMouse em when em.Device == (int)InputEvent.DeviceIdEmulation:
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } rad:
                d.Rad((rad.ButtonIndex == MouseButton.WheelUp ? 1 : -1) * (rad.Factor > 0 ? rad.Factor : 1f));
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle } m when m.Pressed:
                d.Druecken(new DreiAblauf.Druck(MausId, m.Position.X, m.Position.Y, true, m.ButtonIndex == MouseButton.Left,
                    m.ButtonIndex == MouseButton.Right, m.ButtonIndex == MouseButton.Middle, m.ShiftPressed, Input.IsKeyPressed(Key.Space)));
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle }:
                d.Loslassen(MausId);
                return;
            case InputEventMouseMotion mm:
                d.Bewegen(MausId, mm.Position.X, mm.Position.Y, true);
                return;
            case InputEventScreenTouch t when t.Pressed:
                _finger.Add(t.Index + 100);
                d.Druecken(new DreiAblauf.Druck(t.Index + 100, t.Position.X, t.Position.Y, false));
                return;
            case InputEventScreenTouch t:
                if (t.Canceled)
                {
                    d.Verloren(t.Index + 100);
                }
                else
                {
                    d.Loslassen(t.Index + 100);
                }
                _finger.Remove(t.Index + 100);
                return;
            case InputEventScreenDrag dr when _finger.Contains(dr.Index + 100):
                d.Bewegen(dr.Index + 100, dr.Position.X, dr.Position.Y, false);
                return;
        }
    }

    private static readonly Color RasterFarbe = new(1, 1, 1, 0.35f);
    private static readonly Color RasterRandFarbe = new(0x11 / 255f, 0x18 / 255f, 0x27 / 255f, 0.6f);

    /// <summary>Raster, Kanten der Auswahl und Schatten mit Text (gleiche Farben wie die bisherige Vorschau).</summary>
    private void EntwurfZeichnen(Control c)
    {
        if (_entwurfDrei is not { } d || _k is null)
        {
            return;
        }
        static Vector2 V(Punkt p) => new((float)p.X, (float)p.Y);
        if (_entwurfRaster)
        {
            foreach (var (a, b, rand) in d.RasterLinien())
            {
                c.DrawLine(V(a), V(b), rand ? RasterRandFarbe : RasterFarbe, rand ? 1.5f : 1f, true);
            }
        }
        foreach (var (a, b) in d.AuswahlKanten())
        {
            c.DrawLine(V(a), V(b), Colors.White, 3, true);
        }
        foreach (var (a, b) in d.AuswahlKanten())
        {
            c.DrawLine(V(a), V(b), Dunkel, 1.5f, true);
        }
        if (d.SchattenVieleck() is { } ecken)
        {
            var p = ecken.Select(V).ToArray();
            c.DrawColoredPolygon(p, d.Passt == false ? Rot : Gruen);
            Rand(c, p, Dunkel, 1.5f);
            if (d.SchattenText is { } text)
            {
                Schild(c, text, new Vector2(_entwurfLinks.Size.X + 16, GetViewport().GetVisibleRect().Size.Y - 32 - (_entwurfKamera.Size.Y + 8)),
                    d.Passt == false ? new Color(0x7F / 255f, 0x1D / 255f, 0x1D / 255f, 0.9f) : new Color(Dunkel, 0.8f));
            }
        }
    }
}
