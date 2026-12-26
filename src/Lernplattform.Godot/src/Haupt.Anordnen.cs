using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotTeil;
using AK = Lernplattform.Core.Spiel.KnopfAnordnung.Knopf;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Luecke L4 Teil 2 (Umstieg Godot): Optionen &gt; Steuerung &gt; „Knöpfe anordnen“ im Godot-Spiel, wie der Bearbeiten-Modus der alten
/// Spielseite (<c>SpielSeite.Anordnen.cs</c>, Abnahmebilder P12-240/241): ueber dem Spiel (Sticks, Antippen und Tasten gesperrt, das
/// HUD weg) liegen die sechs runden Knoepfe und die Sticks zum Ziehen; oben die Leiste mit Name, Regler 50 bis 150 %, Raster,
/// Pfeilen, Aus-/Einblenden, „Standard“ (mit Rueckfrage), „Abbrechen“, „Fertig“; darunter der Hinweis, der nie ueber einem Knopf
/// liegt. Rechnen nur in <see cref="AnordnenSitzung"/>; „Fertig“ und „Abbrechen“ beenden die Runde, das Ergebnis geht in der
/// Rueckgabe an die App (die allein in einstellungen.json schreibt).
/// </summary>
public partial class Haupt
{
    private AnordnenSitzung? _anordnen;
    private bool _anordnenBegonnen;
    private System.Text.Json.Nodes.JsonObject? _anordnenErgebnis;
    private CanvasLayer? _anordnenEbene;
    private AnordnenBild? _anordnenBild;
    private AnordnenBild? _anordnenOben;
    private readonly Dictionary<AK, HudRund> _anordnenKnoepfe = [];
    private PanelContainer? _anordnenLeiste;
    private Label? _anordnenTitel;
    private Label? _anordnenName;
    private HSlider? _anordnenRegler;
    private Label? _anordnenProzent;
    private CheckButton? _anordnenRaster;
    private HBoxContainer? _anordnenPfeile;
    private Control? _anordnenAusblenden;
    private Control? _anordnenAlleEin;
    private PanelContainer? _anordnenHinweis;
    private Label? _anordnenHinweisText;
    private Control? _anordnenFrage;
    private bool _anordnenSetzen;
    private string _anordnenSchluessel = "";
    private (float M, Rect2 Hinweis) _anordnenLetztes;
    private int _anordnenNachlegen;
    private string _anordnenHinweisZuletzt = "";

    /// <summary>Laeuft der Bearbeiten-Modus?</summary>
    internal bool AnordnenAktiv => _anordnen is not null;

    /// <summary>Start-Test und Bilder: die Sitzung (Lagen, gewaehlter Knopf, Fehler).</summary>
    internal AnordnenSitzung? AnordnenStand => _anordnen;

    /// <summary>Start-Test und Bilder: Stelle des Hinweises (Bildpunkte).</summary>
    internal Rect2 AnordnenHinweisStelle => _anordnenLetztes.Hinweis;

    /// <summary>
    /// Je Bild aus <see cref="HudTakt"/>: mit der Uebergabe „anordnen“ oeffnet der Modus, sobald das HUD einmal gelegt ist (dann ist
    /// der Bereich mit Kopfzeile bekannt); danach folgt er Groesse und Drehung.
    /// </summary>
    private void AnordnenTakt()
    {
        if (!_anordnenBegonnen && (_uebergabe?.Anordnen == true || Arg("--anordnen")) && _hudGrund.Breite > 1)
        {
            _anordnenBegonnen = true;
            AnordnenStarten();
        }
        // ein neuer Hinweistext bricht erst nach einem Durchgang des Layouts in seiner Breite um: dann noch zweimal legen
        if (_anordnenNachlegen > 0)
        {
            _anordnenNachlegen--;
            _anordnenSchluessel = "";
        }
        AnordnenLegen();
    }

    private void AnordnenStarten()
    {
        if (_anordnen is not null)
        {
            return;
        }
        _anordnen = AnordnenSitzung.AusGespeichertem();
        _hud?.AuswahlZu();
        HudHandyZu();
        AnordnenAnlegen();
        _anordnenEbene!.Visible = true;
        _anordnenSchluessel = "";
        BerichtEreignis("Knöpfe anordnen");
        GD.Print("ANORDNEN start");
        AnordnenLegen();
    }

    /// <summary>„Fertig“ (<paramref name="speichern"/>) oder „Abbrechen“ (auch Zurueck-Taste): Ergebnis merken, Runde beenden.</summary>
    private void AnordnenEnde(bool speichern)
    {
        if (_anordnen is not { } s)
        {
            return;
        }
        _anordnenErgebnis = s.Ergebnis(speichern);
        GD.Print("ANORDNEN ende " + (speichern ? "fertig" : "abbrechen") + " " + (_anordnenErgebnis?.ToJsonString() ?? "-"));
        _anordnen = null;
        _anordnenEbene!.Visible = false;
        TonEnde();
        AustauschEnde(speichern ? "anordnen_fertig" : "anordnen_abbrechen");
        GodotEnde.Beenden(GetTree());
    }

    /// <summary>Eingabe-Sperre: im Modus geht nichts ins Spiel; Escape = Abbrechen (bzw. Rueckfrage zu).</summary>
    private bool AnordnenEingabe(InputEvent e)
    {
        if (_anordnen is null)
        {
            return false;
        }
        if (e is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            if (_anordnenFrage is { Visible: true } frage)
            {
                frage.Visible = false;
            }
            else
            {
                AnordnenEnde(false);
            }
        }
        return true;
    }

    // ---------------------------------------------------------------- Aufbau

    private void AnordnenAnlegen()
    {
        if (_anordnenEbene is not null)
        {
            return;
        }
        _anordnenEbene = new CanvasLayer { Layer = 6, Visible = false };
        AddChild(_anordnenEbene);
        var wurzel = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        wurzel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _anordnenEbene.AddChild(wurzel);
        // Flaeche: zeichnet Abdunkeln, Raster, Sperren, Sticks, Ringe; nimmt Druck, Ziehen und Loslassen
        _anordnenBild = new AnordnenBild { MouseFilter = Control.MouseFilterEnum.Stop };
        _anordnenBild.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _anordnenBild.GuiInput += AnordnenFlaecheEingabe;
        wurzel.AddChild(_anordnenBild);
        var symbole = new Dictionary<AK, string>
        {
            [AK.Springen] = "springen", [AK.Knien] = "knien", [AK.Liegen] = "liegen",
            [AK.Handlung] = "hand", [AK.Ich] = "auge", [AK.Telefon] = "telefon",
        };
        foreach (var k in KnopfAnordnung.Alle)
        {
            // A 1.67.10 (GU-104): beim Anordnen zieht der Finger die Knoepfe um Bruchteile von Bildpunkten, darum direkt gezeichnet
            var rund = new HudRund { Symbol = symbole[k], Scheibe = k is AK.Springen or AK.Knien or AK.Liegen, MouseFilter = Control.MouseFilterEnum.Ignore, AlsBild = false };
            _anordnenKnoepfe[k] = rund;
            wurzel.AddChild(rund);
        }
        // Ring des gewaehlten (gezogenen, roten) Knopfs und die Texte in den Knoepfen liegen ueber allem (A10)
        _anordnenOben = new AnordnenBild { MouseFilter = Control.MouseFilterEnum.Ignore, NurRing = true };
        _anordnenOben.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _anordnenLeiste = AnordnenLeisteBauen();
        wurzel.AddChild(_anordnenLeiste);
        var hinweis = HudLabel("", "Klein");
        hinweis.AddThemeColorOverride("font_color", Colors.White);
        hinweis.HorizontalAlignment = HorizontalAlignment.Center;
        hinweis.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _anordnenHinweisText = hinweis;
        _anordnenHinweis = HudKarte(hinweis, 14, 6, 16, rand: false);
        ((StyleBoxFlat)_anordnenHinweis.GetThemeStylebox("panel")).BgColor = new Color(20 / 255f, 28 / 255f, 36 / 255f, 200 / 255f);
        _anordnenHinweis.MouseFilter = Control.MouseFilterEnum.Ignore;
        wurzel.AddChild(_anordnenHinweis);
        wurzel.AddChild(_anordnenOben);
        _anordnenFrage = AnordnenFrageBauen();
        wurzel.AddChild(_anordnenFrage);
    }

    private PanelContainer AnordnenLeisteBauen()
    {
        _anordnenTitel = HudLabel(SpielProbeTexte.KnoepfeAnordnen, "Normal", fett: true);
        _anordnenName = HudLabel(SpielProbeTexte.AnordnenTippen, "Normal", fett: true, farbe: "muted");
        _anordnenRegler = new HSlider
        {
            MinValue = KnopfAnordnung.GroesseMin, MaxValue = KnopfAnordnung.GroesseMax, Step = KnopfAnordnung.GroesseSchritt,
            Value = KnopfAnordnung.GroesseVorgabe, Editable = false, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            TooltipText = string.Format(System.Globalization.CultureInfo.InvariantCulture, SpielProbeTexte.AnordnenGroesse, "").TrimEnd(),
        };
        _anordnenRegler.ValueChanged += v =>
        {
            if (!_anordnenSetzen && _anordnen is { } s)
            {
                // zu gross fuer diese Stelle: AnordnenLegen setzt den Regler auf die letzte passende Groesse zurueck
                s.Groesse((int)Math.Round(v));
                AnordnenLegen();
            }
        };
        _anordnenProzent = HudLabel("–", "Normal");
        _anordnenRaster = new CheckButton { Text = SpielProbeTexte.AnordnenRaster, ButtonPressed = KnopfAnordnung.RasterAn, FocusMode = Control.FocusModeEnum.None };
        _anordnenRaster.AddThemeFontSizeOverride("font_size", HudS("Normal"));
        _anordnenRaster.AddThemeColorOverride("font_color", HudFarbe("text"));
        _anordnenRaster.AddThemeColorOverride("font_pressed_color", HudFarbe("text"));
        _anordnenRaster.AddThemeColorOverride("font_hover_color", HudFarbe("text"));
        _anordnenRaster.Toggled += an =>
        {
            if (!_anordnenSetzen && _anordnen is { } s)
            {
                s.RasterSetzen(an);
                AnordnenLegen();
            }
        };
        _anordnenPfeile = new HBoxContainer { Visible = false };
        _anordnenPfeile.AddThemeConstantOverride("separation", (int)HudP(4));
        foreach (var (winkel, dx, dy) in new[] { (180f, -1, 0), (0f, 1, 0), (270f, 0, -1), (90f, 0, 1) })
        {
            var pfeil = new AnordnenPfeil { Winkel = winkel, Fuellung = HudFarbe("card"), Rand = HudFarbe("border"), Farbe = HudFarbe("text"),
                CustomMinimumSize = new Vector2(HudP(40), Pt(32)) };
            pfeil.Getippt += () =>
            {
                _anordnen?.Schritt(dx, dy);
                AnordnenLegen();
            };
            _anordnenPfeile.AddChild(pfeil);
        }
        _anordnenAusblenden = HudKnopf(SpielProbeTexte.AnordnenAusblenden, false, () =>
        {
            _anordnen?.AusblendenUmschalten();
            AnordnenLegen();
        });
        _anordnenAlleEin = HudKnopf(SpielProbeTexte.AnordnenAlleEinblenden, false, () =>
        {
            _anordnen?.AlleEinblenden();
            AnordnenLegen();
        });
        var standard = HudKnopf(SpielProbeTexte.AnordnenStandard, false, () =>
        {
            if (_anordnen is { } s && _anordnenFrage is { } f)
            {
                ((Label)f.FindChild("Frage", true, false)).Text = s.StandardFrage;
                f.Visible = true;
            }
        });
        var abbrechen = HudKnopf(SpielProbeTexte.AnordnenAbbrechen, false, () => AnordnenEnde(false));
        var fertig = HudKnopf(SpielProbeTexte.AnordnenFertig, true, () => AnordnenEnde(true));
        var zeile = new HFlowContainer();
        zeile.AddThemeConstantOverride("h_separation", (int)HudP(12));
        zeile.AddThemeConstantOverride("v_separation", (int)HudP(4));
        foreach (var c in new Control[] { _anordnenTitel, _anordnenName, _anordnenRegler, _anordnenProzent, _anordnenRaster, _anordnenPfeile, _anordnenAusblenden, _anordnenAlleEin })
        {
            c.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            zeile.AddChild(c);
        }
        // rechts: Standard, Abbrechen, Fertig (rutschen bei wenig Platz in die naechste Zeile, wie die App)
        var rechts = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill | Control.SizeFlags.ShrinkEnd, Alignment = BoxContainer.AlignmentMode.End };
        rechts.AddThemeConstantOverride("separation", (int)HudP(8));
        rechts.AddChild(standard);
        rechts.AddChild(abbrechen);
        rechts.AddChild(fertig);
        zeile.AddChild(rechts);
        var leiste = HudKarte(zeile, 12, 6, 14);
        leiste.MouseFilter = Control.MouseFilterEnum.Stop;
        return leiste;
    }

    /// <summary>Rueckfrage zu „Standard“ (wie Dialog.Zeigen der App): Titel, Frage, „Zurücksetzen“ und „Abbrechen“.</summary>
    private Control AnordnenFrageBauen()
    {
        var schutz = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = Control.MouseFilterEnum.Stop, Visible = false };
        schutz.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", (int)HudP(12));
        spalte.AddChild(HudLabel(SpielProbeTexte.AnordnenStandardTitel, "Mittel", fett: true));
        var frage = HudLabel("", "Normal");
        frage.Name = "Frage";
        frage.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        frage.CustomMinimumSize = new Vector2(HudP(300), 0);
        spalte.AddChild(frage);
        var knoepfe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        knoepfe.AddThemeConstantOverride("separation", (int)HudP(8));
        knoepfe.AddChild(HudKnopf(SpielProbeTexte.AnordnenZuruecksetzen, true, () =>
        {
            schutz.Visible = false;
            _anordnen?.StandardSetzen();
            AnordnenLegen();
        }));
        knoepfe.AddChild(HudKnopf(SpielProbeTexte.AnordnenAbbrechen, false, () => schutz.Visible = false));
        spalte.AddChild(knoepfe);
        var karte = HudKarte(spalte, 20, 16, 16);
        var mitte = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        mitte.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        mitte.AddChild(karte);
        schutz.AddChild(mitte);
        return schutz;
    }

    // ---------------------------------------------------------------- Eingabe

    private void AnordnenFlaecheEingabe(InputEvent e)
    {
        if (_anordnen is not { } s)
        {
            return;
        }
        var m = TafelMassstab;
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } b:
                if (b.Pressed)
                {
                    s.Druecken(b.Position.X / m, b.Position.Y / m);
                }
                else
                {
                    s.Loslassen();
                }
                _anordnenBild!.AcceptEvent();
                AnordnenLegen();
                break;
            case InputEventMouseMotion mm when s.Zieht:
                s.Ziehen(mm.Position.X / m, mm.Position.Y / m);
                _anordnenBild!.AcceptEvent();
                AnordnenLegen();
                break;
        }
    }

    // ---------------------------------------------------------------- Legen

    /// <summary>Alles an seine Stelle (nur bei einer Aenderung), wie AnordnenLegen der alten Spielseite.</summary>
    private void AnordnenLegen()
    {
        if (_anordnen is not { } s || _anordnenLeiste is null)
        {
            return;
        }
        var m = TafelMassstab;
        var bild = GetViewport().GetVisibleRect().Size;
        var b = _hudGrund;
        var sicher = _hudSicherRand;
        s.Legen(b, sicher);
        var schluessel = string.Join(";", s.Lagen.Select(e => $"{e.Key}:{e.Value.X:0.##},{e.Value.Y:0.##},{e.Value.Prozent}"))
            + $"|{string.Join(",", s.Aus)}|{b}|{sicher}|{s.Gewaehlt}|{s.Fehler}|{s.Rot}|{s.RotFehler}|{s.Raster}|{s.Zieht}|{bild}|{m}";
        if (schluessel == _anordnenSchluessel)
        {
            return;
        }
        _anordnenSchluessel = schluessel;
        var oben = s.Oben;
        // Knoepfe (nur Anzeige; ausgeblendete blass)
        foreach (var (k, knopf) in _anordnenKnoepfe)
        {
            if (!s.Lagen.TryGetValue(k, out var p))
            {
                knopf.Visible = false;
                continue;
            }
            knopf.Visible = true;
            knopf.Modulate = new Color(1, 1, 1, s.Aus.Contains(k) ? 0.35f : 1f);
            var d = (float)KnopfAnordnung.Durchmesser(k, b, p.Prozent) * m;
            knopf.Position = new Vector2(((float)p.X * m) - (d / 2), ((float)p.Y * m) - (d / 2));
            knopf.Size = new Vector2(d, d);
            knopf.TooltipText = string.Format(System.Globalization.CultureInfo.InvariantCulture, SpielProbeTexte.AnordnenVerschieben, AnordnenSitzung.Name(k));
            if (knopf.Massstab != m)
            {
                knopf.Massstab = m;
            }
            knopf.QueueRedraw();
        }
        // Leiste oben (statt der Kopfzeile)
        _anordnenSetzen = true;
        try
        {
            var gewaehlt = s.Gewaehlt is { } gw ? AnordnenSitzung.Name(gw) : null;
            _anordnenTitel!.Visible = b.Breite >= 1000;
            _anordnenName!.Text = gewaehlt is null ? SpielProbeTexte.AnordnenTippen : gewaehlt + ":";
            _anordnenName.AddThemeColorOverride("font_color", HudFarbe(gewaehlt is null ? "muted" : "accent"));
            _anordnenRegler!.CustomMinimumSize = new Vector2(HudP(b.Breite >= 1000 ? 200 : 120), HudP(24));
            _anordnenRegler.Editable = gewaehlt is not null;
            _anordnenRegler.Value = s.Gewaehlt is { } gk ? s.Lagen[gk].Prozent : KnopfAnordnung.GroesseVorgabe;
            _anordnenProzent!.Text = s.Gewaehlt is { } gp ? KnopfAnordnung.ProzentText(s.Lagen[gp].Prozent) : "–";
            _anordnenProzent.CustomMinimumSize = new Vector2(HudP(48), 0);
            _anordnenRaster!.ButtonPressed = s.Raster;
            _anordnenPfeile!.Visible = gewaehlt is not null;
            _anordnenAusblenden!.Visible = gewaehlt is not null;
            if (s.Gewaehlt is { } ga)
            {
                AnordnenKnopfText(_anordnenAusblenden, s.Aus.Contains(ga) ? SpielProbeTexte.AnordnenEinblenden : SpielProbeTexte.AnordnenAusblenden);
            }
            _anordnenAlleEin!.Visible = s.Aus.Count > 0;
        }
        finally
        {
            _anordnenSetzen = false;
        }
        var leisteBreite = Math.Max(0, bild.X - HudP(sicher.L + sicher.R + 16));
        _anordnenLeiste.Size = new Vector2(leisteBreite, 0);
        _anordnenLeiste.Position = new Vector2(HudP(sicher.L + 8), HudP(sicher.O + 8));
        var leisteHoehe = _anordnenLeiste.GetCombinedMinimumSize().Y;
        _anordnenLeiste.Size = new Vector2(leisteBreite, leisteHoehe);
        // Hinweis: nie ueber einem Knopf oder Stick (Ring mit Rand), nie ueber „Platz fuer den Stick“ und nie ueber der Leiste
        var text = s.Hinweis;
        _anordnenHinweisText!.Text = text;
        if (text != _anordnenHinweisZuletzt)
        {
            _anordnenHinweisZuletzt = text;
            _anordnenNachlegen = 2;
        }
        var sticks = s.StickPlaetze();
        var schrift = SchriftArt(false, false);
        var stickText = AnordnenBild.TextGroesse(schrift, SpielProbeTexte.PlatzFuerStick, HudP(11));
        var hindernisse = new List<(double X, double Y, double W, double H)>();
        foreach (var (x, y, _) in sticks)
        {
            hindernisse.Add(((x * m) - (stickText.X / 2) - HudP(4), (y * m) - (stickText.Y / 2) - HudP(4), stickText.X + HudP(8), stickText.Y + HudP(8)));
        }
        foreach (var (k, p) in s.Lagen)
        {
            var r = HudP((KnopfAnordnung.Treffer(KnopfAnordnung.Durchmesser(k, b, p.Prozent)) / 2) + 9);
            hindernisse.Add(((p.X * m) - r, (p.Y * m) - r, 2 * r, 2 * r));
        }
        var texte = AnordnenTexte(s, b, m, schrift);
        hindernisse.AddRange(texte.Select(t => ((double)t.Rahmen.Position.X - HudP(2), (double)t.Rahmen.Position.Y - HudP(2), (double)t.Rahmen.Size.X + HudP(4), (double)t.Rahmen.Size.Y + HudP(4))));
        var hyOben = HudP(sicher.O + 8) + leisteHoehe + HudP(8);
        var hinweisMax = Math.Max(0, Math.Min(HudP(560), bild.X - HudP(32)));
        double Wunsch(Vector2 g) => Math.Max(hyOben, (bild.Y * (s.Fehler != KnopfAnordnung.Fehler.Keiner ? 0.42 : 0.36)) - (g.Y / 2));
        // Groesse aus der Schrift gerechnet (Zeilenumbruch in der Breite w ohne Innenabstand 14 + 14 und 6 + 6), nicht aus dem
        // Label: ein umbrechendes Label kennt seine Hoehe erst nach dem naechsten Legen (Fund eigenes Bild 1: Pille viel zu hoch)
        var groesseText = HudS("Klein");
        Vector2 Groesse(float w)
        {
            var innen = Math.Max(HudP(20), w - HudP(28));
            var einzeilig = schrift.GetStringSize(text, HorizontalAlignment.Left, -1, groesseText).X + 2;
            var breiteText = Math.Min(einzeilig, innen);
            var g = schrift.GetMultilineStringSize(text, HorizontalAlignment.Center, breiteText, groesseText, -1,
                TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive | TextServer.LineBreakFlag.Mandatory);
            return new Vector2((float)Math.Ceiling(breiteText) + HudP(28), (float)Math.Ceiling(g.Y) + HudP(12));
        }
        var (lr, rr, ur) = (HudP(sicher.L + 8), bild.X - HudP(sicher.R + 8), bild.Y - HudP(sicher.U + 4));
        var hs = Vector2.Zero;
        (double X, double Y) stelle = (0, 0);
        foreach (var anteil in new[] { 1.0f, 0.8f, 0.65f, 0.5f, 0.4f })
        {
            var w = Math.Max(Math.Min(HudP(200), hinweisMax), hinweisMax * anteil);
            hs = Groesse(w);
            stelle = KnopfAnordnung.HinweisStelle((bild.X - hs.X) / 2, Wunsch(hs), lr, hyOben, rr, ur, hs.X, hs.Y, hindernisse);
            if (KnopfAnordnung.HinweisFrei(stelle.X, stelle.Y, hs.X, hs.Y, hindernisse))
            {
                break;
            }
        }
        _anordnenHinweisText.CustomMinimumSize = new Vector2(hs.X - HudP(28), 0);
        // die Breite gleich setzen, sonst bricht das Label im ersten Bild in seiner alten (kleinen) Breite um und waechst
        _anordnenHinweisText.Size = new Vector2(hs.X - HudP(28), hs.Y - HudP(12));
        _anordnenHinweis!.Size = hs;
        _anordnenHinweis.Position = new Vector2((float)stelle.X, (float)stelle.Y);
        _anordnenLetztes = (m, new Rect2(_anordnenHinweis.Position, hs));
        // Bild darunter: Abdunkeln, Raster, gesperrte Flaechen, Platz fuer die Sticks, Ringe, Hilfslinien; darueber Ring obenauf und Texte
        var (lx, ly) = s.Zieht && s.Gewaehlt is { } hk && s.Raster ? KnopfAnordnung.Hilfslinien(s.Lagen, hk) : (null, null);
        var ringe = s.Lagen.Select(e => (e.Key, Ring: (e.Value.X, e.Value.Y, KnopfAnordnung.Durchmesser(e.Key, b, e.Value.Prozent),
            e.Key == s.Rot ? AnordnenBild.Ring.Rot : e.Key == s.Gewaehlt ? AnordnenBild.Ring.Gewaehlt : AnordnenBild.Ring.Normal))).ToList();
        var joy = s.Lagen.Where(e => KnopfAnordnung.IstStick(e.Key)).Select(e => (e.Value.X, e.Value.Y, KnopfAnordnung.Durchmesser(e.Key, b, e.Value.Prozent), s.Aus.Contains(e.Key))).ToList();
        var farben = (HudFarbe("accent"), HudFarbe("red"), HudFarbe("text"), HudFarbe("card"));
        _anordnenBild!.Setzen(new AnordnenBild.Stand(m, b, s.Raster, [.. ringe.Where(e => e.Key != oben).Select(e => e.Ring)], [.. sticks], lx, ly, joy, [], farben, schrift, HudP(11)));
        _anordnenOben!.Setzen(new AnordnenBild.Stand(m, b, false, [.. ringe.Where(e => e.Key == oben).Select(e => e.Ring)], [], null, null, [], texte, farben, schrift, HudP(11)));
    }

    /// <summary>Text eines Knopfs der Leiste setzen (Bau.Knopf: Label irgendwo darin).</summary>
    private static void AnordnenKnopfText(Control knopf, string text)
    {
        if (knopf.FindChildren("*", "Label", true, false).FirstOrDefault() is Label l && l.Text != text)
        {
            l.Text = text;
        }
        else if (knopf is Button btn && btn.Text != text)
        {
            btn.Text = text;
        }
    }

    /// <summary>
    /// „ausgeblendet“ innen im Knopf bzw. im Ring, im Stick auch sein Name (Weisung P12-476 Z1): je Wunschmitte und Schriftgroesse
    /// von 11 abwaerts bis 5 die erste Fassung, deren Pille ganz im Kreis liegt (Knopf: Trefferflaeche, mindestens 40 Punkte).
    /// </summary>
    private List<AnordnenBild.Text> AnordnenTexte(AnordnenSitzung s, Sticks.Bereich b, float m, Font schrift)
    {
        var texte = new List<AnordnenBild.Text>();
        foreach (var (k, p) in s.Lagen)
        {
            var d = KnopfAnordnung.Durchmesser(k, b, p.Prozent);
            var aus = s.Aus.Contains(k);
            if (KnopfAnordnung.IstStick(k))
            {
                var name = k == AK.StickLinks ? SpielProbeTexte.StickKurzGehen : SpielProbeTexte.StickKurzDrehen;
                string[] varianten = aus ? [name + "\n" + SpielProbeTexte.AusgeblendetKurz, name + "\n" + SpielProbeTexte.AusgeblendetGetrennt] : [name];
                texte.Add(AnordnenBild.TextImKreis(schrift, varianten, p.X, p.Y, d / 2, [p.Y + (d * 0.225) + 4, p.Y], m));
            }
            else if (aus)
            {
                texte.Add(AnordnenBild.TextImKreis(schrift, [SpielProbeTexte.AusgeblendetKurz, SpielProbeTexte.AusgeblendetGetrennt], p.X, p.Y,
                    KnopfAnordnung.Treffer(d) / 2, [p.Y], m));
            }
        }
        return texte;
    }
}

/// <summary>Pfeil-Knopf der Leiste (Pille mit Winkel als Linien; Godot-Schrift hat keine Pfeilzeichen).</summary>
public partial class AnordnenPfeil : Control
{
    public float Winkel { get; set; }
    public Color Fuellung { get; set; }
    public Color Rand { get; set; }
    public Color Farbe { get; set; }

    public event Action? Getippt;

    private bool _unten;

    public AnordnenPfeil()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        Resized += QueueRedraw;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } b)
        {
            if (b.Pressed)
            {
                _unten = true;
            }
            else if (_unten)
            {
                _unten = false;
                if (new Rect2(Vector2.Zero, Size).HasPoint(b.Position))
                {
                    Getippt?.Invoke();
                }
            }
            AcceptEvent();
        }
    }

    public override void _Draw()
    {
        var box = new StyleBoxFlat { BgColor = Fuellung, BorderColor = Rand };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll((int)(Size.Y / 2));
        DrawStyleBox(box, new Rect2(Vector2.Zero, Size));
        var k = Math.Min(Size.X, Size.Y) * 0.22f;
        var mitte = Size / 2;
        var dreh = Mathf.DegToRad(Winkel);
        Vector2 P(float x, float y) => mitte + new Vector2(x, y).Rotated(dreh);
        DrawPolyline([P(-k * 0.5f, -k), P(k * 0.5f, 0), P(-k * 0.5f, k)], Farbe, Math.Max(1.5f, Size.Y * 0.07f), true);
    }
}

/// <summary>Gezeichnete Teile des Bearbeiten-Modus (wie AnordnenBild der alten Spielseite, Punkte mal Massstab).</summary>
public partial class AnordnenBild : Control
{
    public enum Ring { Normal, Gewaehlt, Rot }

    public readonly record struct Text(string Inhalt, int Groesse, Rect2 Rahmen);

    public sealed record Stand(float M, Sticks.Bereich B, bool Raster, List<(double X, double Y, double D, Ring Ring)> Knoepfe,
        List<(double X, double Y, double R)> Sticks, double? LinieX, double? LinieY, List<(double X, double Y, double D, bool Aus)> Joysticks,
        List<Text> Texte, (Color Akzent, Color Rot, Color Text, Color Karte) Farben, Font Schrift, float StickSchrift);

    private Stand? _stand;

    public bool NurRing { get; init; }

    public void Setzen(Stand s)
    {
        _stand = s;
        QueueRedraw();
    }

    public static Vector2 TextGroesse(Font f, string text, float groesse) =>
        f.GetMultilineStringSize(text, HorizontalAlignment.Center, -1, (int)Math.Round(groesse));

    /// <summary>Text in einen Kreis (Mitte x, y, Radius r in Punkten); Ergebnis in Bildpunkten.</summary>
    public static Text TextImKreis(Font f, IReadOnlyList<string> varianten, double x, double y, double r, IReadOnlyList<double> mitten, float m)
    {
        var (cx, cy, rr) = (x * m, y * m, (r - 1) * m);
        bool Innen(Rect2 q) => new[] { q.Position, q.Position + new Vector2(q.Size.X, 0), q.Position + new Vector2(0, q.Size.Y), q.End }
            .All(e => ((e.X - cx) * (e.X - cx)) + ((e.Y - cy) * (e.Y - cy)) <= rr * rr);
        Rect2 Pille(Vector2 g, double my) => new((float)(cx - (g.X / 2) - (2 * m)), (float)((my * m) - (g.Y / 2)), g.X + (4 * m), g.Y);
        for (var groesse = 11.0; groesse >= 5 - 1e-9; groesse -= 0.5)
        {
            var px = (int)Math.Round(groesse * m);
            foreach (var my in mitten)
            {
                foreach (var v in varianten)
                {
                    var q = Pille(TextGroesse(f, v, px), my);
                    if (Innen(q))
                    {
                        return new Text(v, px, q);
                    }
                }
            }
        }
        var klein = (int)Math.Round(5 * m);
        return new Text(varianten[^1], klein, Pille(TextGroesse(f, varianten[^1], klein), y));
    }

    public override void _Draw()
    {
        if (_stand is not { } s)
        {
            return;
        }
        var m = s.M;
        var b = s.B;
        Vector2 P(double x, double y) => new((float)x * m, (float)y * m);
        if (!NurRing)
        {
            DrawRect(new Rect2(Vector2.Zero, Size), new Color(0, 0, 0, 95 / 255f));
            if (s.Raster)
            {
                // alle 16 Punkte ein Punkt (eingerastet wird auf 8)
                var punkt = new Color(1, 1, 1, 90 / 255f);
                for (var x = 16.0; x < b.Breite; x += 16)
                {
                    for (var y = (Math.Floor(b.Oben / 16) * 16) + 16; y < b.Hoehe; y += 16)
                    {
                        DrawRect(new Rect2(P(x - 0.75, y - 0.75), new Vector2(1.5f * m, 1.5f * m)), punkt);
                    }
                }
            }
            Schraffur(new Rect2(Vector2.Zero, P(b.Breite, b.Oben + KnopfAnordnung.RandBild)), m);
            var leiste = KnopfAnordnung.Leiste(b);
            if (leiste.X2 > leiste.X1)
            {
                Schraffur(new Rect2(P(leiste.X1, leiste.Y1), P(leiste.X2 - leiste.X1, leiste.Y2 - leiste.Y1)), m);
            }
        }
        var hell = new Color(1, 1, 1, 170 / 255f);
        foreach (var (x, y, r) in s.Sticks)
        {
            Gestrichelt(P(x, y), (float)r * m, hell, 2 * m, 4 * m);
            var g = TextGroesse(s.Schrift, SpielProbeTexte.PlatzFuerStick, s.StickSchrift);
            DrawMultilineString(s.Schrift, P(x, y) - (g / 2) + new Vector2(0, s.Schrift.GetAscent((int)s.StickSchrift)), SpielProbeTexte.PlatzFuerStick,
                HorizontalAlignment.Center, g.X, (int)s.StickSchrift, -1, new Color(1, 1, 1, 220 / 255f));
        }
        if (!NurRing)
        {
            foreach (var (x, y, d, aus) in s.Joysticks)
            {
                var r = (float)d / 2 * m;
                var a = aus ? 0.35f : 0.75f;
                DrawCircle(P(x, y), r, s.Farben.Karte with { A = a });
                DrawArc(P(x, y), r, 0, Mathf.Tau, 64, s.Farben.Text with { A = a }, 3 * m, true);
                DrawCircle(P(x, y), r * 0.45f, s.Farben.Akzent with { A = a });
                DrawArc(P(x, y), r * 0.45f, 0, Mathf.Tau, 48, s.Farben.Text with { A = a }, 2 * m, true);
            }
        }
        var linie = new Color(120 / 255f, 230 / 255f, 245 / 255f);
        if (s.LinieX is { } lx)
        {
            DrawDashedLine(P(lx, b.Oben), P(lx, b.Hoehe), linie, 3 * m, 2.5f * m);
        }
        if (s.LinieY is { } ly)
        {
            DrawDashedLine(P(0, ly), P(b.Breite, ly), linie, 3 * m, 2.5f * m);
        }
        var weiss = new Color(1, 1, 1, 230 / 255f);
        foreach (var (x, y, d, ring) in s.Knoepfe)
        {
            var r = (float)d / 2 * m;
            var c = P(x, y);
            switch (ring)
            {
                case Ring.Rot:
                case Ring.Gewaehlt:
                    DrawArc(c, r + (5 * m), 0, Mathf.Tau, 72, ring == Ring.Rot ? s.Farben.Rot : s.Farben.Akzent, 4 * m, true);
                    DrawArc(c, r + (9 * m), 0, Mathf.Tau, 72, weiss, 2 * m, true);
                    if (ring == Ring.Gewaehlt && d < KnopfAnordnung.TrefferMin)
                    {
                        // Trefferflaeche bleibt mindestens 40 Punkte (Frage 1a, Abnahmebild N1)
                        Gestrichelt(c, (float)((KnopfAnordnung.TrefferMin / 2) + 10) * m, new Color(1, 220 / 255f, 120 / 255f), 2 * m, 3 * m);
                    }
                    break;
                default:
                    Gestrichelt(c, r + (5 * m), new Color(1, 1, 1, 235 / 255f), 2 * m, 3 * m);
                    break;
            }
        }
        foreach (var t in s.Texte)
        {
            var box = new StyleBoxFlat { BgColor = new Color(20 / 255f, 28 / 255f, 36 / 255f, 190 / 255f) };
            box.SetCornerRadiusAll((int)(4 * m));
            DrawStyleBox(box, t.Rahmen);
            DrawMultilineString(s.Schrift, t.Rahmen.Position + new Vector2(0, s.Schrift.GetAscent(t.Groesse)), t.Inhalt, HorizontalAlignment.Center,
                t.Rahmen.Size.X, t.Groesse, -1, new Color(1, 1, 1, 235 / 255f));
        }
    }

    private void Gestrichelt(Vector2 mitte, float r, Color farbe, float dicke, float strich)
    {
        var teile = Math.Max(8, (int)(Mathf.Tau * r / (2 * strich)));
        var schritt = Mathf.Tau / teile;
        for (var i = 0; i < teile; i++)
        {
            DrawArc(mitte, r, i * schritt, (i * schritt) + (schritt / 2), 4, farbe, dicke, true);
        }
    }

    private void Schraffur(Rect2 r, float m)
    {
        if (r.Size.X <= 0 || r.Size.Y <= 0)
        {
            return;
        }
        DrawRect(r, new Color(1, 1, 1, 40 / 255f));
        var stift = new Color(1, 1, 1, 70 / 255f);
        var h = r.Size.Y;
        for (var x = r.Position.X - h; x < r.End.X; x += 14 * m)
        {
            // Linie von unten links nach oben rechts, auf das Rechteck beschnitten
            var a = new Vector2(x, r.End.Y);
            var e = new Vector2(x + h, r.Position.Y);
            if (a.X < r.Position.X)
            {
                a = new Vector2(r.Position.X, r.End.Y - (r.Position.X - x));
            }
            if (e.X > r.End.X)
            {
                e = new Vector2(r.End.X, r.Position.Y + (e.X - r.End.X));
            }
            DrawLine(a, e, stift, 2 * m, true);
        }
    }
}
