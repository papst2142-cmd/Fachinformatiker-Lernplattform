using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Design;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotLernen;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Gruppe AUSSEHEN der Optionen wie die App: Optische Anpassungen (Schriftgroesse, Darstellung, Vorlagen, eigene Farben),
/// Vollbild und Grafik. Schrift, Darstellung und Farben gelten wie in der App sofort: der Godot-Teil baut dafuer die Oberflaeche mit
/// der neuen Farbwelt bzw. Schriftstufe neu (<see cref="Neubau"/>) und zeigt danach dieselbe Stelle der Optionen.
/// </summary>
internal sealed partial class OptionenSeite
{
    private readonly List<CheckBox> _schrift = [];
    private readonly List<CheckBox> _darstellung = [];
    private EigeneFarbenTeil? _eigene;
    private Lernplattform.GodotLernen.Seiten.Klappe? _vorlagen;

    /// <summary>Nach gespeicherter Schrift, Darstellung oder Farbe: Oberflaeche neu bauen (Seitenwahl), Stelle der Optionen bleibt.</summary>
    public event Action? Neubau;

    // -- Optische Anpassungen -------------------------------------------------

    private Control Optik(OptionenBereich bereich)
    {
        var panel = AppStil.Stapel(10);
        foreach (var abschnitt in Geraetetexte.OptionenAbschnitte(bereich, Pc))
        {
            panel.AddChild(Abschnitt(abschnitt.Titel));
            if (abschnitt.Id == Optionen.AbschnittSchrift)
            {
                panel.AddChild(SchriftWahl());
                panel.AddChild(AppStil.Text(SchriftTexte.HinweisKurz, AppStil.Klein, false, AppStil.F(_p, "muted")));
            }
            else if (abschnitt.Id == Optionen.AbschnittFarben)
            {
                panel.AddChild(Farben());
            }
        }
        return panel;
    }

    private Control SchriftWahl()
    {
        var reihe = AppStil.Umbruch(0, 0);
        var aktuell = Einstellungen.Schriftgroesse(Zustand.Werte);
        var gruppe = new ButtonGroup { AllowUnpress = false };
        foreach (var stufe in SchriftTexte.Stufen)
        {
            var wahl = OptionenTeile.Auswahl(_p, stufe.Name, gruppe, stufe.Id == aktuell);
            wahl.SetMeta("wert", stufe.Id);
            wahl.Toggled += an =>
            {
                if (_setzen || !an)
                {
                    return;
                }
                if (Ergebnis(Zustand.Setze(Einstellungen.SchriftSchluessel, stufe.Id)))
                {
                    Neubau?.Invoke();
                }
                else
                {
                    Zuruecksetzen(_schrift, Einstellungen.Schriftgroesse(Zustand.Werte));
                }
            };
            _schrift.Add(wahl);
            reihe.AddChild(OptionenTeile.MitRand(wahl));
        }
        return reihe;
    }

    private Control Farben()
    {
        var panel = AppStil.Stapel(10);
        panel.AddChild(AppStil.Text(DarstellungTexte.Beschriftung, AppStil.Normal, true, AppStil.F(_p, "text_dim")));
        var reihe = AppStil.Umbruch(0, 0);
        var aktuell = Einstellungen.Darstellung(Zustand.Werte);
        var gruppe = new ButtonGroup { AllowUnpress = false };
        foreach (var (id, name) in DarstellungTexte.Modi)
        {
            var wahl = OptionenTeile.Auswahl(_p, name, gruppe, id == aktuell);
            wahl.SetMeta("wert", id);
            wahl.Toggled += an =>
            {
                if (_setzen || !an)
                {
                    return;
                }
                if (Ergebnis(Zustand.Setze(Einstellungen.DarstellungSchluessel, id)))
                {
                    _eigene?.Neu();
                    Neubau?.Invoke();
                }
                else
                {
                    Zuruecksetzen(_darstellung, Einstellungen.Darstellung(Zustand.Werte));
                }
            };
            _darstellung.Add(wahl);
            reihe.AddChild(OptionenTeile.MitRand(wahl));
        }
        panel.AddChild(reihe);

        _eigene = new EigeneFarbenTeil(_p, Ergebnis);
        _eigene.Angewandt += () => Neubau?.Invoke();
        var vorlagen = AppStil.Stapel(8);
        vorlagen.AddChild(AppStil.Text(FarbenTexte.VorlagenHinweis, AppStil.Klein, false, AppStil.F(_p, "text_dim")));
        vorlagen.AddChild(Abschnitt(FarbenTexte.Grundfarbe));
        var grund = AppStil.Umbruch(0, 0);
        foreach (var g in Farbwelt.Grundfarben)
        {
            grund.AddChild(Kachel(g.Name, g.Primaer.Item1, g.Primaer.Item2, () => _eigene.Kachel(grundfarbe: g.Id), out _));
        }
        vorlagen.AddChild(grund);
        vorlagen.AddChild(Abschnitt(FarbenTexte.Hintergrund));
        var hinter = AppStil.Umbruch(0, 0);
        foreach (var h in Farbwelt.Hintergruende)
        {
            var knopf = Kachel(FarbenTexte.HintergrundName(h, Einstellungen.Darstellung(Zustand.Werte)), h.Dunkel[0], h.Hell[0],
                () => _eigene.Kachel(hintergrund: h.Id), out var name);
            // Name je Darstellung (im Hellen z. B. "Weiss" statt "Schwarz"), wird beim Wechsel nachgefuehrt
            _eigene.Hintergrundnamen.Add((h, name));
            hinter.AddChild(knopf);
        }
        vorlagen.AddChild(hinter);
        vorlagen.AddChild(AppStil.Text(FarbenTexte.VorlagenText, AppStil.Klein, false, AppStil.F(_p, "muted")));
        // Expander der App (Fluent) mit Flaeche card_alt und Rand border: Klappe wie in der Hilfe, ohne eigene Karte
        _vorlagen = new Lernplattform.GodotLernen.Seiten.Klappe(_p, AppStil.Text(FarbenTexte.VorlagenTitel, AppStil.Normal, true, AppStil.F(_p, "text")), vorlagen,
            FarbenTexte.VorlagenTitel, "card_alt", 16, karte: false);
        panel.AddChild(_vorlagen);
        panel.AddChild(_eigene.Bauen());
        return panel;
    }

    /// <summary>Vorlage wie Kachel der App: Knopf (card, innen 8, Rand 8 rechts und unten, mindestens 96 breit) mit Verlaufsfeld 64 x 36
    /// (Ecken 8, schraeg) und Name darunter (Klein, mittig), 4 Abstand.</summary>
    private Control Kachel(string name, string von, string bis, Action klick, out Label text)
    {
        var knopf = new Button { CustomMinimumSize = new Vector2(96, 0), AccessibilityName = name, FocusMode = FocusModeEnum.All };
        AppStil.Flaechen(knopf, AppStil.Kasten(AppStil.F(_p, "card"), AppStil.F(_p, "card"), 1, 4, 8, 8));
        var stapel = AppStil.Stapel(4);
        stapel.MouseFilter = MouseFilterEnum.Ignore;
        var feld = new Verlauf((von, bis), waagerecht: false, ecke: 8) { CustomMinimumSize = new Vector2(64, 36), SizeFlagsHorizontal = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        stapel.AddChild(feld);
        text = AppStil.Zeile(name, AppStil.Klein, false, AppStil.F(_p, "text"));
        text.HorizontalAlignment = HorizontalAlignment.Center;
        text.MouseFilter = MouseFilterEnum.Ignore;
        stapel.AddChild(text);
        var rand = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + seite, 9);
        }
        rand.AddChild(stapel);
        knopf.AddChild(rand);
        rand.SetAnchorsPreset(LayoutPreset.FullRect);
        rand.MinimumSizeChanged += () => knopf.CustomMinimumSize = new Vector2(Math.Max(96, rand.GetCombinedMinimumSize().X), rand.GetCombinedMinimumSize().Y);
        knopf.Pressed += klick;
        return OptionenTeile.MitRand(knopf, 8, 8);
    }

    // -- Vollbild -------------------------------------------------------------

    private Schalter? _vollbild;
    private OptionButton? _bildschirm;
    private Control? _bildschirmZeile;
    private IReadOnlyList<Core.Spiel.Ton.Bildschirm> _bildschirme = [];

    private Control VollbildKarte()
    {
        var panel = AppStil.Stapel(6);
        var schalter = new Schalter(_p, AppStil.Text(TonTexte.Vollbild, AppStil.Normal, false, AppStil.F(_p, "text")), TonTexte.Vollbild, LernVollbild.Dauerhaft);
        schalter.Geschaltet += an =>
        {
            if (Ergebnis(Zustand.Aendere(w => Core.Spiel.Ton.VollbildWahl.Wert(w, an))))
            {
                LernVollbild.DauerhaftSetzen(an);
            }
            else
            {
                VollbildNeu();
            }
        };
        // A 1.69.1 (Funktionsprobe Lauf 53222447574): abmelden, wenn die Karte den Baum verlaesst (wie AbgleichDienst/UpdateDienst); sonst
        // riefen F11 oder der Schalter die freigegebene Seite einer frueheren Oeffnung auf (ObjectDisposedException brach die Kette ab)
        void Neu() => Callable.From(() =>
        {
            if (IsInstanceValid(this) && IsInstanceValid(schalter))
            {
                VollbildNeu();
            }
        }).CallDeferred();
        LernVollbild.Geaendert += Neu;
        panel.TreeExiting += () => LernVollbild.Geaendert -= Neu;
        panel.TreeEntered += () =>
        {
            LernVollbild.Geaendert -= Neu;
            LernVollbild.Geaendert += Neu;
        };
        _vollbild = schalter;
        panel.AddChild(schalter);
        panel.AddChild(new LernText(TonTexte.VollbildSatz, AppStil.Klein, false, AppStil.F(_p, "muted")));
        var auswahl = LernTeile.Themenliste(_p, TonTexte.VollbildBildschirm);
        auswahl.CustomMinimumSize = new Vector2(220, 32);
        auswahl.ItemSelected += index =>
        {
            if (_setzen || index < 0)
            {
                return;
            }
            var wahl = index == 0 || index > _bildschirme.Count ? null : _bildschirme[(int)index - 1];
            if (Ergebnis(Zustand.Aendere(w => Core.Spiel.Ton.VollbildBildschirm.Wert(w, wahl))))
            {
                LernVollbild.BildschirmNeu();
            }
            else
            {
                VollbildNeu();
            }
        };
        _bildschirm = auswahl;
        var zeile = AppStil.Stapel(4);
        zeile.AddChild(LernTeile.Beschriftung(Beschriftungen.Gross(TonTexte.VollbildBildschirm), _p));
        zeile.AddChild(auswahl);
        _bildschirmZeile = zeile;
        panel.AddChild(zeile);
        VollbildNeu();
        return panel;
    }

    private void VollbildNeu()
    {
        if (_vollbild is null || !IsInstanceValid(_vollbild))
        {
            return;
        }
        _setzen = true;
        _vollbild.An = LernVollbild.Dauerhaft;
        if (_bildschirm is not null && _bildschirmZeile is not null)
        {
            // nur am PC und nur bei mehr als einem Bildschirm; die Wahl zeigt den gemerkten, sonst "Bildschirm des Fensters"
            _bildschirme = OperatingSystem.IsAndroid() ? [] : LernVollbild.AlleBildschirme();
            _bildschirmZeile.Visible = _bildschirme.Count > 1;
            _bildschirm.Clear();
            foreach (var eintrag in Core.Spiel.Ton.VollbildBildschirm.Eintraege(_bildschirme))
            {
                _bildschirm.AddItem(eintrag);
            }
            var stelle = Core.Spiel.Ton.VollbildBildschirm.Finden(_bildschirme, Core.Spiel.Ton.VollbildBildschirm.Lesen(Zustand.Werte));
            _bildschirm.Selected = stelle is { } i ? i + 1 : 0;
        }
        _setzen = false;
    }

    // -- Grafik ---------------------------------------------------------------

    private readonly List<CheckBox> _grafikStufen = [];
    private LernText? _godotZeile;
    private VBoxContainer? _grafikEigene;
    private GridContainer? _belastungTabelle;
    private LernText? _belastungLeer;
    private Schalter? _grafikAnzeige;
    private Schalter? _grafikAnpassen;
    private readonly List<Action> _grafikEinzeln = [];
    private DateTime _godotStand = DateTime.MinValue;
    private Belastung.Werte? _belastungGezeigt;

    private Control GrafikKarte()
    {
        var panel = AppStil.Stapel(6);
        panel.AddChild(new LernText(GrafikTexte.Satz, AppStil.Klein, false, AppStil.F(_p, "text_dim")));
        panel.AddChild(Abschnitt(GrafikTexte.StufeTitel));
        var gewaehlt = Grafikstufen.Lesen(Zustand.Werte) ?? Grafikstufe.Mittel;
        var gruppe = new ButtonGroup { AllowUnpress = false };
        foreach (var stufe in (Grafikstufe[])[Grafikstufe.Niedrig, Grafikstufe.Mittel, Grafikstufe.Hoch, Grafikstufe.Eigene])
        {
            var name = GrafikTexte.Name(stufe);
            var wahl = OptionenTeile.Auswahl(_p, "", gruppe, stufe == gewaehlt);
            wahl.AccessibilityName = name + ". " + GrafikTexte.Erklaerung(stufe);
            wahl.SetMeta("wert", Grafikstufen.Name(stufe));
            wahl.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            // Inhalt der App: Name (Normal halbfett) und Erklaerung (Klein muted) untereinander, neben dem Kreis
            var texte = AppStil.Stapel(2);
            texte.MouseFilter = MouseFilterEnum.Ignore;
            texte.AddChild(AppStil.Text(name, AppStil.Normal, true, AppStil.F(_p, "text")));
            texte.AddChild(new LernText(GrafikTexte.Erklaerung(stufe), AppStil.Klein, false, AppStil.F(_p, "muted")));
            foreach (var c in texte.GetChildren().OfType<Control>())
            {
                c.MouseFilter = MouseFilterEnum.Ignore;
            }
            var rand = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
            rand.AddThemeConstantOverride("margin_left", 28);
            // Fluent-RadioButton der App: Inhalt ohne Innenabstand oben, Kreis mittig in der ersten 32 hohen Zeile (nicht in
            // der Mitte des ganzen Knopfs); am Bild app_settings_auf_grafik gemessen: Stufen 44 auseinander, Kreise auf gleicher Hoehe
            rand.AddThemeConstantOverride("margin_top", 0);
            rand.AddThemeConstantOverride("margin_bottom", 0);
            rand.AddChild(texte);
            wahl.AddChild(rand);
            rand.SetAnchorsPreset(LayoutPreset.FullRect);
            rand.MinimumSizeChanged += () => wahl.CustomMinimumSize = new Vector2(0, Math.Max(32, rand.GetCombinedMinimumSize().Y));
            wahl.Resized += () => wahl.AddThemeConstantOverride("check_v_offset", (int)Math.Round(16 - wahl.Size.Y / 2));
            wahl.Toggled += an =>
            {
                if (_setzen || !an)
                {
                    return;
                }
                var mitEigenen = stufe == Grafikstufe.Eigene && Zustand.Werte[Grafikstufen.SchluesselEigene] is null;
                var vorher = Grafikstufen.Aktuell(Zustand.Werte);
                if (!Ergebnis(Zustand.Aendere(w =>
                {
                    Grafikstufen.Wert(w, stufe);
                    if (mitEigenen)
                    {
                        Grafikstufen.EigeneWert(w, vorher);
                    }
                })))
                {
                    Zuruecksetzen(_grafikStufen, Grafikstufen.Name(Grafikstufen.Lesen(Zustand.Werte) ?? Grafikstufe.Mittel));
                }
                GrafikNeu();
            };
            _grafikStufen.Add(wahl);
            panel.AddChild(OptionenTeile.MitRand(wahl, 0, 4));
        }
        _grafikEigene = AppStil.Stapel(6);
        EinzelWahl(GrafikTexte.FernAbTitel, Grafikstufen.FernAbWahl, GrafikTexte.FernAbName, w => w.FernAb, (w, v) => w with { FernAb = v });
        EinzelWahl(GrafikTexte.GruenTitel, Grafikstufen.GruenBisWahl, GrafikTexte.GruenName, w => w.GruenBis, (w, v) => w with { GruenBis = v });
        EinzelWahl(GrafikTexte.AutosTitel, [true, false], h => h ? GrafikTexte.AutosHalb : GrafikTexte.AutosAlle, w => w.AutosHalb, (w, v) => w with { AutosHalb = v });
        EinzelWahl(GrafikTexte.AufloesungTitel, Grafikstufen.AufloesungWahl, GrafikTexte.AufloesungName, w => w.Aufloesung, (w, v) => w with { Aufloesung = v });
        EinzelWahl(GrafikTexte.BilderTitel, Grafikstufen.BilderWahl, GrafikTexte.BilderName, w => w.BilderHoechstens, (w, v) => w with { BilderHoechstens = v });
        var eigeneRand = new MarginContainer();
        eigeneRand.AddThemeConstantOverride("margin_left", 24);
        eigeneRand.AddThemeConstantOverride("margin_bottom", 4);
        eigeneRand.AddChild(_grafikEigene);
        panel.AddChild(eigeneRand);
        panel.AddChild(MitAbstandOben(new LernText(GrafikTexte.AnpassenHilfe, AppStil.Klein, false, AppStil.F(_p, "muted")), 8));
        var anpassen = new Schalter(_p, AppStil.Text(GrafikTexte.AnpassenSchalter, AppStil.Normal, false, AppStil.F(_p, "text")), GrafikTexte.AnpassenSchalter,
            Lastanpassung.Lesen(Zustand.Werte));
        anpassen.Geschaltet += an =>
        {
            if (!Ergebnis(Zustand.Aendere(w => Lastanpassung.Wert(w, an))))
            {
                GrafikNeu();
            }
        };
        _grafikAnpassen = anpassen;
        panel.AddChild(anpassen);
        // Zeichenweg: wie die App mit der Zeile aus grafikweg.json (der Godot-Teil misst und schreibt sie selbst). Der Abschnitt
        // "Probe: Lernen in Godot" der App entfaellt: hier ist der Lernteil selbst Godot (Abweichungsliste)
        panel.AddChild(MitAbstandOben(Abschnitt(Lernplattform.Spiel.Godot.GodotOptionen.Titel), 8));
        _godotZeile = new LernText(Lernplattform.Spiel.Godot.GodotOptionen.Zeile(Ablage.Datenordner()), AppStil.Normal, false, AppStil.F(_p, "text_dim"));
        panel.AddChild(_godotZeile);
        panel.AddChild(MitAbstandOben(Abschnitt(GrafikTexte.BelastungTitel), 8));
        panel.AddChild(new LernText(GrafikTexte.BelastungSatz, AppStil.Klein, false, AppStil.F(_p, "muted")));
        _belastungLeer = new LernText(GrafikTexte.BelastungNochNicht, AppStil.Normal, false, AppStil.F(_p, "text_dim"));
        panel.AddChild(_belastungLeer);
        _belastungTabelle = new GridContainer { Columns = 2 };
        _belastungTabelle.AddThemeConstantOverride("h_separation", 12);
        _belastungTabelle.AddThemeConstantOverride("v_separation", 2);
        panel.AddChild(_belastungTabelle);
        panel.AddChild(MitAbstandOben(new LernText(GrafikTexte.AnzeigeHilfe, AppStil.Klein, false, AppStil.F(_p, "muted")), 8));
        var schalter = new Schalter(_p, AppStil.Text(Leistungsanzeige.Schalter, AppStil.Normal, false, AppStil.F(_p, "text")), Leistungsanzeige.Schalter,
            Leistungsanzeige.Lesen(Zustand.Werte));
        schalter.Geschaltet += an =>
        {
            if (!Ergebnis(Zustand.Aendere(w => Leistungsanzeige.Wert(w, an))))
            {
                GrafikNeu();
            }
        };
        _grafikAnzeige = schalter;
        panel.AddChild(schalter);
        // einmal je Sekunde Belastung und Zeichenweg-Zeile nachsehen, solange die Karte sichtbar ist (SeitenSicht der App)
        var takt = new Godot.Timer { WaitTime = 1, Autostart = true };
        takt.Timeout += () =>
        {
            if (panel.IsVisibleInTree())
            {
                BelastungNeu();
                GodotZeileNeu();
            }
        };
        panel.AddChild(takt);
        panel.VisibilityChanged += () =>
        {
            if (panel.IsVisibleInTree())
            {
                GrafikNeu();
            }
        };
        GrafikNeu();
        return panel;
    }

    private void GodotZeileNeu()
    {
        if (_godotZeile is null)
        {
            return;
        }
        var datenordner = Ablage.Datenordner();
        var stand = Lernplattform.Spiel.Godot.GodotOptionen.Stand(datenordner);
        if (stand == _godotStand)
        {
            return;
        }
        _godotStand = stand;
        _godotZeile.Text = Lernplattform.Spiel.Godot.GodotOptionen.Zeile(datenordner);
    }

    private void EinzelWahl<T>(string titel, IReadOnlyList<T> werte, Func<T, string> name, Func<Grafikwerte, T> lesen, Func<Grafikwerte, T, Grafikwerte> mit)
    {
        var feld = LernTeile.Themenliste(_p, titel);
        feld.CustomMinimumSize = new Vector2(200, 32);
        foreach (var w in werte)
        {
            feld.AddItem(name(w));
        }
        feld.ItemSelected += index =>
        {
            if (_setzen || index < 0)
            {
                return;
            }
            var neu = mit(Grafikstufen.EigeneLesen(Zustand.Werte), werte[(int)index]);
            Ergebnis(Zustand.Aendere(w => Grafikstufen.EigeneWert(w, neu)));
            GrafikNeu();
        };
        void Setzen()
        {
            var aktuell = lesen(Grafikstufen.EigeneLesen(Zustand.Werte));
            var stelle = -1;
            for (var i = 0; i < werte.Count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(werte[i], aktuell))
                {
                    stelle = i;
                }
            }
            feld.Selected = stelle;
        }
        _grafikEinzeln.Add(Setzen);
        var stapel = AppStil.Stapel(2);
        stapel.AddChild(LernTeile.Beschriftung(Beschriftungen.Gross(titel), _p));
        stapel.AddChild(feld);
        _grafikEigene!.AddChild(stapel);
    }

    private void GrafikNeu()
    {
        if (_grafikEigene is null)
        {
            return;
        }
        _setzen = true;
        var stufe = Grafikstufen.Lesen(Zustand.Werte) ?? Grafikstufe.Mittel;
        foreach (var w in _grafikStufen)
        {
            w.ButtonPressed = (string)w.GetMeta("wert") == Grafikstufen.Name(stufe);
        }
        _grafikEigene.GetParent<Control>().Visible = stufe == Grafikstufe.Eigene;
        foreach (var setzen in _grafikEinzeln)
        {
            setzen();
        }
        if (_grafikAnzeige is not null)
        {
            _grafikAnzeige.An = Leistungsanzeige.Lesen(Zustand.Werte);
        }
        if (_grafikAnpassen is not null)
        {
            _grafikAnpassen.An = Lastanpassung.Lesen(Zustand.Werte);
        }
        if (_godotZeile is not null)
        {
            _godotZeile.Text = Lernplattform.Spiel.Godot.GodotOptionen.Zeile(Ablage.Datenordner());
        }
        _setzen = false;
        BelastungNeu();
    }

    private void BelastungNeu()
    {
        if (_belastungTabelle is null || _belastungLeer is null)
        {
            return;
        }
        var werte = Belastung.Letzte;
        _belastungLeer.Visible = werte is null;
        _belastungTabelle.Visible = werte is not null;
        if (werte is null || ReferenceEquals(werte, _belastungGezeigt))
        {
            return;
        }
        _belastungGezeigt = werte;
        foreach (var kind in _belastungTabelle.GetChildren())
        {
            kind.QueueFree();
        }
        foreach (var (name, wert) in GrafikTexte.Zeilen(werte))
        {
            var links = new LernText(name, AppStil.Klein, false, AppStil.F(_p, "text_dim")) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var rechts = AppStil.Zeile(wert, AppStil.Klein, true, AppStil.F(_p, wert == GrafikTexte.NichtVerfuegbar ? "muted" : "text"));
            _belastungTabelle.AddChild(links);
            _belastungTabelle.AddChild(rechts);
        }
    }
}
