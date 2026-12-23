using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// „Gebäude entwerfen“ (S 0.9.0), seit S 0.84.0 mit denselben Spalten wie Stadt und Innenraeume: links die Bauteile, rechts das
/// ausgewaehlte Teil, Farben, Pruefung und Grenzen, unten Kamera und Ebene. Das Bild und die Eingabe darauf kommen von
/// <see cref="IDreiEntwurf"/>. Ein angefangenes Gebaeude bleibt offen, wenn man kurz zur Karte oder zu den Quests wechselt.
/// </summary>
public sealed partial class Hauptansicht
{
    private Control? _entwurfSeite;
    private Fussleiste? _entwurfFuss;
    private Border _entwurfEbenen = null!;
    private Button _entwurfEbenenMenue = null!;
    private readonly List<Button> _entwurfEbenenKnoepfe = [], _entwurfEbenenEintraege = [];
    private readonly Dictionary<string, Button> _entwurfTeile = new(StringComparer.Ordinal);
    private readonly TextBlock _entwurfName = Schrift.Text("", "Mittel", FontWeight.Bold);
    private readonly StackPanel _entwurfAuswahl = new() { Spacing = 6 }, _entwurfFarben = new() { Spacing = 6 }, _entwurfFunde = new() { Spacing = 6 };
    private readonly ProgressBar _entwurfGrenze = new() { Minimum = 0, Maximum = 100 };
    private readonly TextBlock _entwurfGrenzText = Schrift.Text("", "Klein");
    private Klappgruppe _entwurfPruefung = null!;
    private Button _entwurfRaster = null!, _entwurfNacht = null!, _entwurfSpeichern = null!;
    private string? _entwurfSetzen;

    /// <summary>Ist der Knopf der Kopfleiste frei (Start-Test)?</summary>
    public bool KopfKnopfFrei(string name) => _kopf[name].IsEnabled;

    /// <summary>Eigene Gebaeude (Blueprints im Format 2) zum Weiterbauen.</summary>
    public List<Blueprint> EigeneBlueprints() => EntwurfAblauf.EigeneBlueprints(_ordner);

    /// <summary>Im offenen Gebaeude stehen Teile, die noch in keinem Blueprint sind.</summary>
    internal bool EntwurfUngespeichert => EntwurfOffen is { Ungespeichert: true } a && a.Entwurf.Teile.Count > 0;

    /// <summary>Das angefangene Gebaeude, auch waehrend eine andere Seite zu sehen ist (null = keins).</summary>
    internal EntwurfAblauf? EntwurfOffen => _entwurfSeite is null ? null : StadtbauApp.Drei?.Entwurf.Ablauf;

    private Control EntwurfBauen(IDreiAnsicht drei)
    {
        var e = drei.Entwurf;
        e.Bereit += () => _ = EntwurfFragenAsync(e);
        e.Geaendert += EntwurfZeigen;
        e.ZurueckGewuenscht += () => _ = EntwurfVerlassenAsync(StadtZeigen);

        // links: Name, Bauteile nach Gruppen, unten „Als Blueprint speichern“
        var zurueck = Chip(Texte.EntwurfZurueck, Texte.TippEntwurfZurueck, () => _ = EntwurfVerlassenAsync(StadtZeigen));
        zurueck.HorizontalAlignment = HorizontalAlignment.Stretch;
        zurueck.Margin = new Thickness(0);
        _entwurfName.TextWrapping = TextWrapping.Wrap;
        var oben = Schrift.Karte(new StackPanel { Spacing = 8, Children = { _entwurfName, zurueck } });
        var gruppen = new StackPanel { Spacing = 8 };
        foreach (var (name, tipp, teile) in EntwurfAblauf.TeileNachGruppen())
        {
            var reihe = new WrapPanel();
            foreach (var (id, a) in teile)
            {
                var k = Chip(a.Anzeige, a.Anzeige, () => e.TeilWaehlen(_entwurfSetzen == id ? null : id));
                _entwurfTeile[id] = k;
                reihe.Children.Add(k);
            }
            gruppen.Children.Add(new Klappgruppe("entwurf_" + name, name, tipp, name == Texte.EntwurfGruppeWaende, reihe));
        }
        _entwurfSpeichern = Schrift.Knopf(Texte.EntwurfSpeichern, betont: true).Vorlese(Texte.EntwurfSpeichern).Mit(Texte.TippEntwurfSpeichern);
        _entwurfSpeichern.HorizontalAlignment = HorizontalAlignment.Stretch;
        _entwurfSpeichern.Click += (_, _) => _ = EntwurfSpeichernAsync(e);
        var links = LinkeSpalte(oben, gruppen, _entwurfSpeichern, katalog: false);

        // unten: Kamera, Ebene, Anzeigen
        _entwurfFuss = new Fussleiste(_entwurfMitte);
        _entwurfFuss.Knopf("+", Texte.Vergroessern, Texte.ZoomTipp, () => drei.Kamera(DreiKamera.Naeher));
        _entwurfFuss.Knopf("−", Texte.Verkleinern, Texte.ZoomTipp, () => drei.Kamera(DreiKamera.Weiter));
        _entwurfFuss.Knopf(Texte.EntwurfGanzZeigen, Texte.EntwurfGanzZeigen, Texte.GanzeStadt3DTipp, () => drei.Kamera(DreiKamera.Ganz));
        var ebenenListe = new StackPanel { Spacing = 4 };
        for (var i = 0; i < Bauteile.Ebenen; i++)
        {
            var nr = i;
            var tipp = Texte.EntwurfEbene + " " + Entwurf.EbeneName(i) + ": " + Texte.TippEntwurfEbene;
            _entwurfEbenenKnoepfe.Add(Chip(Texte.EbeneKurz(i), tipp, () => e.EbeneSetzen(nr)));
            var eintrag = Fussleiste.Eintrag(Entwurf.EbeneName(i), tipp, () => e.EbeneSetzen(nr));
            _entwurfEbenenEintraege.Add(eintrag);
            ebenenListe.Children.Add(eintrag);
        }
        _entwurfEbenen = Umschalter([.. _entwurfEbenenKnoepfe]);
        AutomationProperties.SetName(_entwurfEbenen, Texte.EntwurfEbene);
        _entwurfFuss.Dazu(_entwurfEbenen);
        _entwurfEbenenMenue = _entwurfFuss.MenueKnopf(Texte.EntwurfEbene, Texte.TippEntwurfEbene, ebenenListe);
        Button Bleibt(string text, string tipp, Action a)
        {
            var k = Fussleiste.Eintrag(text, tipp, a);
            k.Tag = Fussleiste.Bleibt;
            return k;
        }
        _entwurfRaster = Bleibt(Texte.EntwurfRaster, Texte.TippEntwurfRaster, () => e.Raster = !e.Raster);
        _entwurfNacht = Bleibt(Texte.EntwurfNacht, Texte.TippEntwurfNacht, () => e.Nacht = !e.Nacht);
        _entwurfFuss.MenueKnopf(Texte.LeisteAnzeigen, Texte.EntwurfAnzeigenTipp, new StackPanel
        {
            Spacing = 4,
            Children =
            {
                Bleibt(Texte.EntwurfKameraDrehen, Texte.TippEntwurfKamera, e.KameraDrehen),
                Bleibt(Texte.Steiler, Texte.KippenTipp, () => drei.Kamera(DreiKamera.Steiler)),
                Bleibt(Texte.Flacher, Texte.KippenTipp, () => drei.Kamera(DreiKamera.Flacher)),
                _entwurfRaster,
                _entwurfNacht,
            },
        });

        // rechts: Auswahl, Farben, Pruefung, Grenzen
        _entwurfPruefung = new Klappgruppe("entwurf_pruefung", Texte.EntwurfPruefungen, null, true, _entwurfFunde);
        _entwurfGrenzText.TextWrapping = TextWrapping.Wrap;
        var rechts = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                Schrift.Karte(new StackPanel { Spacing = 6, Children = { Schrift.Text(Texte.EntwurfAuswahl, "Mittel", FontWeight.Bold), _entwurfAuswahl } }),
                new Klappgruppe("entwurf_farben", Texte.GruppeFarben, null, true, _entwurfFarben),
                _entwurfPruefung,
                new Klappgruppe("entwurf_grenzen", Texte.EntwurfGrenzen, null, true, _entwurfGrenze, _entwurfGrenzText),
            },
        };
        var seite = SpaltenBauen(new Grid(), links,
            _entwurfFuss, new ScrollViewer { Content = new Border { Child = rechts, Padding = new Thickness(0, 0, Dialog.RandFuerLeiste, 0) } });
        // die Farbwahl und die Auswahl gibt es erst mit dem Gebaeude
        _entwurfSeite = seite;
        EntwurfZeigen();
        return seite;
    }

    /// <summary>Ebenen einzeln oder als Menue, je nach Breite.</summary>
    private void EntwurfRahmenZeigen()
    {
        if (_entwurfSeite is not null)
        {
            _entwurfEbenen.IsVisible = !_schmal;
            _entwurfEbenenMenue.IsVisible = _schmal;
        }
    }

    private void StadtZeigen() => ReiterGedrueckt(Texte.Draufsicht);

    /// <summary>Alles neben dem Bild nach dem Stand des Gebaeudes.</summary>
    private void EntwurfZeigen()
    {
        if (StadtbauApp.Drei?.Entwurf is not { } e)
        {
            return;
        }
        var ablauf = e.Ablauf;
        var entwurf = ablauf?.Entwurf;
        _entwurfName.Text = _entwurfGespeichert ?? entwurf?.Name ?? Texte.EntwurfTitelNeu;
        _entwurfSpeichern.IsEnabled = entwurf is not null;
        if (_entwurfSetzen != ablauf?.SetzenTeil)
        {
            _entwurfSetzen = ablauf?.SetzenTeil;
            if (_entwurfSetzen is not null)
            {
                // auf dem Tablet das Bild frei machen
                SeiteZu();
            }
        }
        foreach (var (id, k) in _entwurfTeile)
        {
            k.IsEnabled = entwurf is not null;
            ChipFarbe(k, id == _entwurfSetzen);
        }
        var ebene = ablauf?.Ebene ?? 0;
        for (var i = 0; i < _entwurfEbenenKnoepfe.Count; i++)
        {
            ReiterFarbe(_entwurfEbenenKnoepfe[i], i == ebene);
            ChipFarbe(_entwurfEbenenEintraege[i], i == ebene);
            var name = Texte.EntwurfEbene + " " + Entwurf.EbeneName(i);
            _entwurfEbenenKnoepfe[i].Vorlese(i == ebene ? Texte.Gewaehlt(name) : name);
        }
        ((TextBlock)_entwurfEbenenMenue.Content!).Text = Texte.EbeneKurz(ebene) + " ▾";
        ChipFarbe(_entwurfRaster, e.Raster);
        ChipFarbe(_entwurfNacht, e.Nacht);
        EntwurfAuswahlZeigen(ablauf);
        EntwurfFarbenZeigen(entwurf);
        EntwurfPruefungZeigen(e);
        var dreiecke = entwurf is null ? 0 : Bauteile.Dreiecke(entwurf.Teile, Katalog.Bauteil);
        var anteil = dreiecke / (double)Bauteile.GrenzeDreiecke;
        _entwurfGrenze.Value = Math.Min(100, anteil * 100);
        _entwurfGrenze.Farbe(ProgressBar.ForegroundProperty, anteil > 1 ? "Pinsel.red" : anteil >= StadtbauPruefung.GelbAb ? "Pinsel.yellow" : "Pinsel.green");
        _entwurfGrenzText.Text = Texte.EntwurfGrenzText(dreiecke);
        KnoepfeFreigeben();
    }

    private void EntwurfAuswahlZeigen(EntwurfAblauf? ablauf)
    {
        _entwurfAuswahl.Children.Clear();
        if (ablauf is null || ablauf.Auswahl < 0)
        {
            _entwurfAuswahl.Children.Add(Schrift.Text(ablauf?.SetzenTeil is null ? Texte.EntwurfNichtsGewaehlt : Texte.EntwurfHinweis, "Klein", farbe: "Pinsel.muted"));
            return;
        }
        var nr = ablauf.Auswahl;
        var t = ablauf.Entwurf.Teile[nr];
        Button Knopf(string text, string name, string tipp, Action a)
        {
            var k = Schrift.Knopf(text).Vorlese(name).Mit(tipp);
            k.Click += (_, _) => a();
            return k;
        }
        _entwurfAuswahl.Children.Add(Schrift.Text(t.Art?.Anzeige ?? t.Name, gewicht: FontWeight.Bold));
        _entwurfAuswahl.Children.Add(Schrift.Text(Texte.EntwurfTeilStelle(t.Stockwerk, t.X, t.Y, Texte.SeiteName(t.Fassade)), "Klein", farbe: "Pinsel.muted"));
        var drehen = Schrift.Knopf(Texte.EntwurfDrehen, betont: true).Mit(Texte.TippEntwurfDrehen);
        drehen.Click += (_, _) => ablauf.Drehen(nr);
        var weg = Schrift.Gefahrknopf(Texte.EntwurfLoeschen).Mit(Texte.TippEntwurfLoeschen);
        weg.Click += (_, _) => ablauf.Loeschen(nr);
        _entwurfAuswahl.Children.Add(new WrapPanel
        {
            Children = { drehen, Knopf(Texte.EntwurfKopieren, Texte.EntwurfKopieren, Texte.TippEntwurfKopieren, () => ablauf.Kopieren(nr)), weg },
        });
        _entwurfAuswahl.Children.Add(new WrapPanel
        {
            Children =
            {
                Knopf(Texte.EntwurfWest, Texte.EntwurfNachWest, Texte.TippEntwurfPfeile, () => ablauf.Verschieben(nr, -1, 0)),
                Knopf(Texte.EntwurfNord, Texte.EntwurfNachNord, Texte.TippEntwurfPfeile, () => ablauf.Verschieben(nr, 0, -1)),
                Knopf(Texte.EntwurfSued, Texte.EntwurfNachSued, Texte.TippEntwurfPfeile, () => ablauf.Verschieben(nr, 0, 1)),
                Knopf(Texte.EntwurfOst, Texte.EntwurfNachOst, Texte.TippEntwurfPfeile, () => ablauf.Verschieben(nr, 1, 0)),
            },
        });
        _entwurfAuswahl.Children.Add(new WrapPanel
        {
            Children =
            {
                Knopf(Texte.EntwurfHoeher, Texte.EntwurfHoeher, Texte.TippEntwurfEbeneWechseln, () => ablauf.EbeneWechseln(nr, 1)),
                Knopf(Texte.EntwurfTiefer, Texte.EntwurfTiefer, Texte.TippEntwurfEbeneWechseln, () => ablauf.EbeneWechseln(nr, -1)),
            },
        });
        if (!Entwurf.EingangMoeglich(t))
        {
            return;
        }
        _entwurfAuswahl.Children.Add(ablauf.Entwurf.Eingaenge.Any(x => x.X == t.X && x.Y == t.Y && x.Seite == t.Fassade)
            ? Schrift.Text(Texte.EntwurfIstEingang, "Klein", FontWeight.Bold, "Pinsel.green")
            : Knopf(Texte.EntwurfAlsEingang, Texte.EntwurfAlsEingang, Texte.TippEntwurfEingang, () => ablauf.EingangFestlegen(nr)));
    }

    private void EntwurfFarbenZeigen(Entwurf? entwurf)
    {
        _entwurfFarben.Children.Clear();
        if (entwurf is null)
        {
            return;
        }
        string? Farbe(string teil) => SpielDaten.Get(entwurf.Farben, teil) as string;
        foreach (var teil in Gebaeudefarben.AlleSchluessel)
        {
            _entwurfFarben.Children.Add(FarbeZeile(teil, Farbe(teil), gesperrt: false, wert => entwurf.FarbeSetzen(teil, wert), () => EntwurfFarbenZeigen(entwurf)));
        }
        if (_farbeOffen)
        {
            _entwurfFarben.Children.Add(new FarbWahl(Farbe, (teil, wert) => entwurf.FarbeSetzen(teil, wert), mitTeilen: false).Ansicht);
        }
        else
        {
            _entwurfFarben.Children.Add(Schrift.Text(Texte.EntwurfFarbenTipp, "Klein", farbe: "Pinsel.muted"));
        }
    }

    private void EntwurfPruefungZeigen(IDreiEntwurf e)
    {
        _entwurfFunde.Children.Clear();
        if (e.Ablauf is not { } a)
        {
            _entwurfPruefung.TitelSetzen(Texte.Pruefen);
            return;
        }
        var rot = e.Funde.Count(f => f.Rot);
        _entwurfPruefung.TitelSetzen(Texte.EntwurfPruefungTitel(rot, e.Funde.Count - rot), rot > 0 ? "Pinsel.red" : "Pinsel.text");
        if (e.Funde.Count == 0)
        {
            _entwurfFunde.Children.Add(Schrift.Text("✓ " + Texte.EntwurfAllesGut, "Klein", farbe: "Pinsel.green"));
            return;
        }
        foreach (var f in e.Funde.OrderByDescending(f => f.Rot))
        {
            // S 0.33.0 (Sammelliste 273): Antippen zeigt die Ebene des Teils und waehlt es
            _entwurfFunde.Children.Add(FundListe.Eintrag(f, a.TeilVon(f) < 0 ? null : () =>
            {
                if (a.TeilVon(f) is var i and >= 0)
                {
                    e.EbeneSetzen(a.Entwurf.Teile[i].Stockwerk);
                    a.Waehlen(i);
                }
            }));
        }
        // S 0.19.0 (Nico 3a): Etagen passen nicht mehr zum Entwurf: Knopf „Vorschlag neu“
        if (a.Entwurf.EtagenHinweise().Count > 0)
        {
            _entwurfFunde.Children.Add(Chip(Texte.EtagenVorschlagNeu, Texte.EntwurfVorschlagNeuTipp, e.InnenraumNeu));
        }
    }

    // ---- Fragen ----------------------------------------------------------------------------------------

    /// <summary>Name nach dem Speichern (der Entwurf selbst behaelt seinen ersten).</summary>
    private string? _entwurfGespeichert;

    /// <summary>Gibt es eigene Blueprints: neu oder weiterbauen.</summary>
    private async Task EntwurfFragenAsync(IDreiEntwurf e)
    {
        _entwurfGespeichert = null;
        var eigene = EigeneBlueprints();
        if (eigene.Count == 0)
        {
            e.Oeffnen(null);
            return;
        }
        var wahl = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch }.Vorlese(Texte.EntwurfWeiter);
        foreach (var b in eigene)
        {
            wahl.Items.Add(new ComboBoxItem { Content = b.Name, Tag = b });
        }
        wahl.SelectedIndex = 0;
        var inhalt = new StackPanel { Spacing = 8, Children = { Schrift.Text(Texte.EntwurfFrage), Schrift.Text(Texte.EntwurfWeiter + ":", "Klein").Fuer(wahl), wahl } };
        switch (await Dialog.Zeigen(Texte.GebaeudeEntwerfen, inhalt, Texte.EntwurfNeu, Texte.EntwurfWeiter, Texte.Abbrechen))
        {
            case 0:
                e.Oeffnen(null);
                break;
            case 1:
                e.Oeffnen((wahl.SelectedItem as ComboBoxItem)?.Tag as Blueprint);
                break;
            default:
                StadtZeigen();
                break;
        }
    }

    /// <summary>Das Gebaeude schliessen, bei ungespeicherten Teilen mit Rueckfrage; danach <paramref name="weiter"/>.</summary>
    private async Task EntwurfVerlassenAsync(Action weiter)
    {
        if (EntwurfUngespeichert
            && await Dialog.Zeigen(Texte.EntwurfZurueck, Texte.EntwurfZurueckFrage, Texte.EntwurfVerwerfen, Texte.Abbrechen) != 0)
        {
            return;
        }
        StadtbauApp.Drei?.Entwurf.Schliessen();
        weiter();
    }

    private async Task EntwurfSpeichernAsync(IDreiEntwurf e)
    {
        if (e.Ablauf is null)
        {
            return;
        }
        var name = new TextBox { Text = _entwurfGespeichert ?? e.Ablauf.Entwurf.Name ?? "", MaxLength = 40, HorizontalAlignment = HorizontalAlignment.Stretch };
        var fehler = Schrift.Text("", "Klein", farbe: "Pinsel.red");
        var inhalt = new StackPanel
        {
            Spacing = 8,
            Children = { Schrift.Text(Texte.BlueprintName, gewicht: FontWeight.Bold).Fuer(name), name, Schrift.Text(Texte.BlueprintNameHinweis, "Klein", farbe: "Pinsel.muted"), fehler },
        };
        while (await Dialog.Zeigen(Texte.EntwurfSpeichern, inhalt, Texte.BlueprintSpeichernKnopf, Texte.Abbrechen) == 0)
        {
            var neu = (name.Text ?? "").Trim();
            if (e.Speichern(neu) is not { } grund)
            {
                _entwurfGespeichert = neu;
                EntwurfZeigen();
                return;
            }
            fehler.Text = grund;
        }
    }
}
