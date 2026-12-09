using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.Design;
using Lernplattform.Programm;

namespace Lernplattform.Views;

/// <summary>
/// Welle Grafik G1 (Weisung P12-182, Nico 1a 2c 3a 4b): Karte „Grafik“ in der Gruppe Aussehen. Oben die Stufe (Niedrig,
/// Mittel, Hoch, Eigene, je mit einem Satz; bei Hoch „für starke Geräte“), bei „Eigene“ die Einzelwerte; darunter die
/// Belastung des Geraets aus dem letzten Aufenthalt in der Stadt (<see cref="Belastung.Letzte"/>, „nicht verfügbar“, wo
/// das System nichts meldet) und der Schalter der Leistungsanzeige im Spiel (Merker <c>leistungsanzeige</c>, Vorgabe aus,
/// derselbe wie seit D2; unter Diagnose steht jetzt nur ein Verweis hierher). Merker nur ueber <c>Einstellungen.Aendern</c>.
/// </summary>
public sealed partial class OptionenSeite
{
    private readonly List<RadioButton> _grafikStufen = [];
    private readonly List<RadioButton> _zeichenwege = [];
    private LernText? _zeichenwegZurzeit;

    /// <summary>Welle Grafik G4b: Zeile „Zurzeit: …“ des Zeichenwegs (Start-Test, Bilder).</summary>
    internal LernText? ZeichenwegZurzeit => _zeichenwegZurzeit;

    private readonly List<RadioButton> _spielwege = [];
    private LernText? _godotZeile;

    /// <summary>Phase 1 (GP-38): Wahlknoepfe „Gewohnte Darstellung“ und „Godot (Test)“ (Start-Test, Layoutpruefung, Bilder).</summary>
    internal IReadOnlyList<RadioButton> SpielwegKnoepfe => _spielwege;

    /// <summary>Phase 1 (GP-38): Zeile „Neue Darstellung nutzt: …“ (nur, wo der Godot-Teil verfuegbar ist).</summary>
    internal LernText? GodotZeile => _godotZeile;

    private StackPanel? _grafikEigene;
    private Grid? _belastungTabelle;
    private TextBlock? _belastungLeer;
    private ToggleSwitch? _grafikAnzeige;
    private ToggleSwitch? _grafikAnpassen;
    private readonly List<(ComboBox Feld, Action Setzen)> _grafikEinzeln = [];

    /// <summary>Start-Test: Wahlknoepfe der Stufen (Reihenfolge Niedrig, Mittel, Hoch, Eigene).</summary>
    internal IReadOnlyList<RadioButton> GrafikStufenKnoepfe => _grafikStufen;

    /// <summary>Start-Test: Schalter der Leistungsanzeige in der Karte.</summary>
    internal ToggleSwitch? GrafikAnzeigeSchalter => _grafikAnzeige;

    /// <summary>Start-Test: Schalter „Bei Wärme oder Last automatisch anpassen“ (Welle G1 A 1.43.0).</summary>
    internal ToggleSwitch? GrafikAnpassenSchalter => _grafikAnpassen;

    /// <summary>Start-Test: Bereich der Einzelwerte von „Eigene“.</summary>
    internal StackPanel? GrafikEigene => _grafikEigene;

    private Control GrafikKarte()
    {
        var panel = new StackPanel { Spacing = 6 };
        panel.Children.Add(new LernText(GrafikTexte.Satz, "Klein", FontWeight.Normal, "Pinsel.text_dim"));
        panel.Children.Add(Abschnitt(GrafikTexte.StufeTitel));
        var gewaehlt = Grafikstufen.Lesen(Zustand.Werte) ?? Grafikstufe.Mittel;
        foreach (var stufe in (Grafikstufe[])[Grafikstufe.Niedrig, Grafikstufe.Mittel, Grafikstufe.Hoch, Grafikstufe.Eigene])
        {
            var name = GrafikTexte.Name(stufe);
            var wahl = new RadioButton
            {
                Content = new StackPanel
                {
                    Spacing = 2,
                    Children =
                    {
                        Schrift.Text(name, "Normal", FontWeight.SemiBold),
                        new LernText(GrafikTexte.Erklaerung(stufe), "Klein", FontWeight.Normal, "Pinsel.muted"),
                    },
                },
                GroupName = "grafik_stufe",
                IsChecked = stufe == gewaehlt,
                Tag = Grafikstufen.Name(stufe),
                Margin = new Thickness(0, 0, 0, 4),
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            wahl.Farbe(RadioButton.ForegroundProperty, "Pinsel.text");
            Avalonia.Automation.AutomationProperties.SetName(wahl, name + ". " + GrafikTexte.Erklaerung(stufe));
            wahl.IsCheckedChanged += (_, _) =>
            {
                if (_setzen || wahl.IsChecked != true)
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
                        // „Eigene“ beginnt mit den Werten der bisherigen Stufe
                        Grafikstufen.EigeneWert(w, vorher);
                    }
                })))
                {
                    Zuruecksetzen(_grafikStufen, Grafikstufen.Name(Grafikstufen.Lesen(Zustand.Werte) ?? Grafikstufe.Mittel));
                }
                GrafikNeu();
            };
            _grafikStufen.Add(wahl);
            panel.Children.Add(wahl);
        }
        _grafikEigene = new StackPanel { Spacing = 6, Margin = new Thickness(24, 0, 0, 4) };
        EinzelWahl(GrafikTexte.FernAbTitel, Grafikstufen.FernAbWahl, GrafikTexte.FernAbName, w => w.FernAb, (w, v) => w with { FernAb = v });
        EinzelWahl(GrafikTexte.GruenTitel, Grafikstufen.GruenBisWahl, GrafikTexte.GruenName, w => w.GruenBis, (w, v) => w with { GruenBis = v });
        EinzelWahl(GrafikTexte.AutosTitel, [true, false], h => h ? GrafikTexte.AutosHalb : GrafikTexte.AutosAlle, w => w.AutosHalb, (w, v) => w with { AutosHalb = v });
        EinzelWahl(GrafikTexte.AufloesungTitel, Grafikstufen.AufloesungWahl, GrafikTexte.AufloesungName, w => w.Aufloesung, (w, v) => w with { Aufloesung = v });
        EinzelWahl(GrafikTexte.BilderTitel, Grafikstufen.BilderWahl, GrafikTexte.BilderName, w => w.BilderHoechstens, (w, v) => w with { BilderHoechstens = v });
        panel.Children.Add(_grafikEigene);

        // Welle G1 A 1.43.0 (Weisung P12-566, Nico 1a 2a, Entwurf P12-345 woertlich): Anpassung an Waerme und Last, Vorgabe an
        panel.Children.Add(new LernText(GrafikTexte.AnpassenHilfe, "Klein", FontWeight.Normal, "Pinsel.muted") { Margin = new Thickness(0, 8, 0, 0) });
        var anpassen = new ToggleSwitch
        {
            Content = Schrift.Text(GrafikTexte.AnpassenSchalter),
            IsChecked = Lastanpassung.Lesen(Zustand.Werte),
            OnContent = null,
            OffContent = null,
        };
        Avalonia.Automation.AutomationProperties.SetName(anpassen, GrafikTexte.AnpassenSchalter);
        anpassen.IsCheckedChanged += (_, _) =>
        {
            if (_setzen)
            {
                return;
            }
            var an = anpassen.IsChecked == true;
            if (!Ergebnis(Zustand.Aendere(w => Lastanpassung.Wert(w, an))))
            {
                GrafikNeu();
            }
        };
        _grafikAnpassen = anpassen;
        panel.Children.Add(anpassen);

        // Welle Grafik G4b (A 1.52.0, Weisung P12-636 2a, Texte P12-637): Zeichenweg Automatisch (Vulkan, wenn sicher) oder OpenGL
        var zwTitel = Abschnitt(Zeichenweg.Titel);
        zwTitel.Margin = new Thickness(0, 8, 0, 0);
        panel.Children.Add(zwTitel);
        panel.Children.Add(new LernText(Zeichenweg.Einleitung, "Klein", FontWeight.Normal, "Pinsel.muted"));
        RadioButton ZeichenwegWahl(string name, string erklaerung, ZeichenwegOption option)
        {
            var w = new RadioButton
            {
                Content = new StackPanel
                {
                    Spacing = 2,
                    Children = { Schrift.Text(name, "Normal", FontWeight.SemiBold), new LernText(erklaerung, "Klein", FontWeight.Normal, "Pinsel.muted") },
                },
                GroupName = "zeichenweg",
                IsChecked = Zeichenweg.OptionLesen(Zustand.Werte) == option,
                Tag = option,
                Margin = new Thickness(0, 0, 0, 4),
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            w.Farbe(RadioButton.ForegroundProperty, "Pinsel.text");
            Avalonia.Automation.AutomationProperties.SetName(w, name + ". " + erklaerung);
            w.IsCheckedChanged += (_, _) =>
            {
                if (_setzen || w.IsChecked != true)
                {
                    return;
                }
                Ergebnis(Zustand.Aendere(werte => Zeichenweg.OptionWert(werte, option)));
                GrafikNeu();
            };
            _zeichenwege.Add(w);
            panel.Children.Add(w);
            return w;
        }
        ZeichenwegWahl(Zeichenweg.NameAutomatisch, Zeichenweg.TextAutomatisch, ZeichenwegOption.Automatisch);
        ZeichenwegWahl(Zeichenweg.NameOpenGl, Zeichenweg.TextOpenGl, ZeichenwegOption.OpenGl);
        _zeichenwegZurzeit = new LernText(Spiel.Vulkan.ZeichenwegJetzt.Zurzeit(), "Normal", FontWeight.Normal, "Pinsel.text_dim");
        panel.Children.Add(_zeichenwegZurzeit);
        SpielwegAbschnitt(panel);

        var belastungTitel = Abschnitt(GrafikTexte.BelastungTitel);
        belastungTitel.Margin = new Thickness(0, 8, 0, 0);
        panel.Children.Add(belastungTitel);
        panel.Children.Add(new LernText(GrafikTexte.BelastungSatz, "Klein", FontWeight.Normal, "Pinsel.muted"));
        _belastungLeer = new LernText(GrafikTexte.BelastungNochNicht, "Normal", FontWeight.Normal, "Pinsel.text_dim");
        panel.Children.Add(_belastungLeer);
        _belastungTabelle = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12, RowSpacing = 2 };
        panel.Children.Add(_belastungTabelle);

        var hilfe = new LernText(GrafikTexte.AnzeigeHilfe, "Klein", FontWeight.Normal, "Pinsel.muted") { Margin = new Thickness(0, 8, 0, 0) };
        panel.Children.Add(hilfe);
        var schalter = new ToggleSwitch
        {
            Content = Schrift.Text(Leistungsanzeige.Schalter),
            IsChecked = Leistungsanzeige.Lesen(Zustand.Werte),
            OnContent = null,
            OffContent = null,
        };
        Avalonia.Automation.AutomationProperties.SetName(schalter, Leistungsanzeige.Schalter);
        schalter.IsCheckedChanged += (_, _) =>
        {
            if (_setzen)
            {
                return;
            }
            var an = schalter.IsChecked == true;
            if (!Ergebnis(Zustand.Aendere(w => Leistungsanzeige.Wert(w, an))))
            {
                GrafikNeu();
            }
        };
        _grafikAnzeige = schalter;
        panel.Children.Add(schalter);

        // die Belastung aendert sich nur, waehrend das Spiel laeuft; solange die Karte zu sehen ist, jede Sekunde neu lesen
        // Sammelliste 549 (GP-60): die Zeile "Neue Darstellung nutzt" folgt der Messung des Godot-Teils, auch wenn die Seite
        // waehrenddessen offen bleibt (sonst erst beim naechsten Oeffnen)
        var takt = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (_, _) =>
        {
            BelastungNeu();
            GodotZeileNeu();
        });
        // Sammelliste 543: auch beim Zeigen/Verstecken der Seite (der Takt laeuft nur bei sichtbarer Seite)
        SeitenSicht.Beobachten(panel, () =>
        {
            GrafikNeu();
            takt.Start();
        }, takt.Stop);
        GrafikNeu();
        return panel;
    }

    /// <summary>
    /// Phase 1 (Weisungen GP-38/GP-39, Nico Bild-OK 08.12.2026 18:04 MEZ, woertlich nach den Entwurfsbildern v2): Abschnitt
    /// „Spiel: neue Darstellung (Test)“ direkt unter „Zeichenweg“ (GP-35 Frage 1 = a). Wahl „Gewohnte Darstellung“ (Vorgabe,
    /// Merker fehlt) oder „Godot (Test)“ (Merker <see cref="Spiel.Godot.GodotStart.Schluessel"/> nur ueber
    /// <c>Einstellungen.Aendern</c>) und die Zeile „Neue Darstellung nutzt: …“. Auf Linux und Mac
    /// (<see cref="Spiel.Godot.GodotStart.Verfuegbar"/> = false) ist „Godot (Test)“ sichtbar ausgegraut und nicht waehlbar, mit
    /// Satz, ohne Knopf und Zeile (GP-35 F2). Der Abzweig am Spiel-Knopf gehoert nicht hierher (Thread GP3).
    /// </summary>
    private void SpielwegAbschnitt(StackPanel panel)
    {
        var verfuegbar = Spiel.Godot.GodotStart.Verfuegbar;
        var titel = Abschnitt(Spiel.Godot.GodotOptionen.Titel);
        titel.Margin = new Thickness(0, 8, 0, 0);
        panel.Children.Add(titel);
        panel.Children.Add(new LernText(Spiel.Godot.GodotOptionen.Einleitung, "Klein", FontWeight.Normal, "Pinsel.muted"));
        var godotJetzt = verfuegbar && Spiel.Godot.GodotStart.Gewaehlt(Zustand.Werte);
        foreach (var (name, erklaerung, godot) in new[]
        {
            (Spiel.Godot.GodotOptionen.NameGewohnt, Spiel.Godot.GodotOptionen.TextGewohnt, false),
            (Spiel.Godot.GodotOptionen.NameGodot, verfuegbar ? Spiel.Godot.GodotOptionen.TextGodot : Spiel.Godot.GodotOptionen.TextGodotSpaeter, true),
        })
        {
            var waehlbar = !godot || verfuegbar;
            var w = new RadioButton
            {
                Content = new StackPanel
                {
                    Spacing = 2,
                    Children = { Schrift.Text(name, "Normal", FontWeight.SemiBold), new LernText(erklaerung, "Klein", FontWeight.Normal, "Pinsel.muted") },
                },
                GroupName = "spielweg",
                IsChecked = godot == godotJetzt,
                IsEnabled = waehlbar,
                Tag = godot,
                Margin = new Thickness(0, 0, 0, 4),
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            w.Farbe(RadioButton.ForegroundProperty, "Pinsel.text");
            if (!waehlbar)
            {
                // GP-35 F2: sichtbar ausgegraut (Schrift und Kreis blass), der Satz bleibt lesbar
                w.Opacity = AusgegrautDeckkraft;
            }
            Avalonia.Automation.AutomationProperties.SetName(w, name + ". " + erklaerung);
            w.IsCheckedChanged += (_, _) =>
            {
                if (_setzen || w.IsChecked != true)
                {
                    return;
                }
                Ergebnis(Zustand.Aendere(werte => Spiel.Godot.GodotStart.Waehlen(werte, godot)));
                GrafikNeu();
            };
            _spielwege.Add(w);
            panel.Children.Add(w);
        }
        if (!verfuegbar)
        {
            return;
        }
        // GP-50 Fund 2 (Nico 09.12.2026 05:42: "dieser Messknopf [kann] komplett verschwinden"): kein Knopf und kein
        // Hilfetext mehr; gemessen wird von selbst (GrafikwegPlan.Planen: erster Start, App-Update, Treiber, Systemversion)
        _godotZeile = new LernText(Spiel.Godot.GodotOptionen.Zeile(Core.Daten.Ablage.Datenordner()), "Normal", FontWeight.Normal, "Pinsel.text_dim");
        panel.Children.Add(_godotZeile);
    }

    private DateTime _godotStand = DateTime.MinValue;

    /// <summary>Sammelliste 549: Zeile „Neue Darstellung nutzt“ neu lesen, wenn sich grafikweg.json geaendert hat.</summary>
    private void GodotZeileNeu()
    {
        if (_godotZeile is null)
        {
            return;
        }
        var datenordner = Core.Daten.Ablage.Datenordner();
        var stand = Spiel.Godot.GodotOptionen.Stand(datenordner);
        if (stand == _godotStand)
        {
            return;
        }
        _godotStand = stand;
        _godotZeile.Text = Spiel.Godot.GodotOptionen.Zeile(datenordner);
    }

    /// <summary>Deckkraft der ausgegrauten Wahl „Godot (Test)“ auf Linux und Mac (GP-35 F2, Entwurf v2).</summary>
    internal const double AusgegrautDeckkraft = 0.4;

    /// <summary>Eine Auswahl der Stufe „Eigene“ (Titel darueber, Werte als Liste).</summary>
    private void EinzelWahl<T>(string titel, IReadOnlyList<T> werte, Func<T, string> name, Func<Grafikwerte, T> lesen, Func<Grafikwerte, T, Grafikwerte> mit)
    {
        var feld = new ComboBox { MinWidth = 200, HorizontalAlignment = HorizontalAlignment.Left, ItemsSource = werte.Select(name).ToList() }
            .Farbe(ComboBox.BackgroundProperty, "Pinsel.card_alt").Farbe(ComboBox.ForegroundProperty, "Pinsel.text");
        Avalonia.Automation.AutomationProperties.SetName(feld, titel);
        feld.SelectionChanged += (_, _) =>
        {
            if (_setzen || feld.SelectedIndex < 0)
            {
                return;
            }
            var neu = mit(Grafikstufen.EigeneLesen(Zustand.Werte), werte[feld.SelectedIndex]);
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
            feld.SelectedIndex = stelle;
        }
        _grafikEinzeln.Add((feld, Setzen));
        _grafikEigene!.Children.Add(new StackPanel { Spacing = 2, Children = { LernTeile.Label(Beschriftungen.Gross(titel)), feld } });
    }

    /// <summary>Anzeige der Karte nach dem Merker (Stufe, Einzelwerte, Schalter) und die Belastung neu.</summary>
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
            w.IsChecked = (string?)w.Tag == Grafikstufen.Name(stufe);
        }
        _grafikEigene.IsVisible = stufe == Grafikstufe.Eigene;
        foreach (var (_, setzen) in _grafikEinzeln)
        {
            setzen();
        }
        if (_grafikAnzeige is not null)
        {
            _grafikAnzeige.IsChecked = Leistungsanzeige.Lesen(Zustand.Werte);
        }
        if (_grafikAnpassen is not null)
        {
            _grafikAnpassen.IsChecked = Lastanpassung.Lesen(Zustand.Werte);
        }
        var zeichenweg = Zeichenweg.OptionLesen(Zustand.Werte);
        foreach (var w in _zeichenwege)
        {
            w.IsChecked = (ZeichenwegOption?)w.Tag == zeichenweg;
        }
        if (_zeichenwegZurzeit is not null)
        {
            _zeichenwegZurzeit.Text = Spiel.Vulkan.ZeichenwegJetzt.Zurzeit();
        }
        var godot = Spiel.Godot.GodotStart.Verfuegbar && Spiel.Godot.GodotStart.Gewaehlt(Zustand.Werte);
        foreach (var w in _spielwege)
        {
            w.IsChecked = (bool?)w.Tag == godot;
        }
        if (_godotZeile is not null)
        {
            _godotZeile.Text = Spiel.Godot.GodotOptionen.Zeile(Core.Daten.Ablage.Datenordner());
        }
        _setzen = false;
        BelastungNeu();
    }

    private Belastung.Werte? _belastungGezeigt;

    /// <summary>Tabelle der Belastung (Werte des letzten Aufenthalts in der Stadt) neu fuellen, wenn sie sich geaendert hat.</summary>
    private void BelastungNeu()
    {
        if (_belastungTabelle is null || _belastungLeer is null)
        {
            return;
        }
        var werte = Belastung.Letzte;
        _belastungLeer.IsVisible = werte is null;
        _belastungTabelle.IsVisible = werte is not null;
        if (werte is null || ReferenceEquals(werte, _belastungGezeigt))
        {
            return;
        }
        _belastungGezeigt = werte;
        _belastungTabelle.Children.Clear();
        _belastungTabelle.RowDefinitions.Clear();
        var zeile = 0;
        foreach (var (name, wert) in GrafikTexte.Zeilen(werte))
        {
            _belastungTabelle.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var links = new LernText(name, "Klein", FontWeight.Normal, "Pinsel.text_dim");
            var rechts = Schrift.Text(wert, "Klein", FontWeight.SemiBold, wert == GrafikTexte.NichtVerfuegbar ? "Pinsel.muted" : "Pinsel.text");
            Grid.SetRow(links, zeile);
            Grid.SetRow(rechts, zeile);
            Grid.SetColumn(rechts, 1);
            _belastungTabelle.Children.Add(links);
            _belastungTabelle.Children.Add(rechts);
            zeile++;
        }
    }
}
