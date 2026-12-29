using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Hilfe;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Gruppe LERNEN der Optionen wie die App: Ausbildung (Fachrichtung, Warnhinweis Rahmenplan, Fenster zum Spiel nach dem
/// Wechsel), Tagesziel (drei Schalter, Aufgaben pro Tag, Erinnerung um) und Lerninhalte (Zaehlteil, Rahmenplan). Jede Aenderung
/// sofort ueber <see cref="Zustand"/> bzw. den Lernstand; geht das nicht, "Speichern fehlgeschlagen" und der gespeicherte Wert.
/// </summary>
internal sealed partial class OptionenSeite
{
    private readonly List<CheckBox> _fachrichtung = [];
    private bool _setzen;
    private Action? _tageszielNeu;
    private readonly Dictionary<string, Schalter> _rpSchalter = new(StringComparer.Ordinal);
    private readonly Dictionary<string, LineEdit> _rpTermine = new(StringComparer.Ordinal);
    private OptionButton? _rpLernfeld;
    private List<string> _lernfelder = [];
    private Label? _rpFehler;
    private Label? _zaehlteil;

    // -- Ausbildung ---------------------------------------------------------

    /// <summary>Fachrichtung waehlen: gespeichert im Lernstand (mit dem Abgleich auf die anderen Geraete); die Anzeige zeigt den neuen Wert
    /// erst nach Erfolg, sonst "Speichern fehlgeschlagen" und den alten Wert.</summary>
    private Control Ausbildung()
    {
        var panel = AppStil.Stapel(8);
        var kopf = AppStil.Stapel(2);
        kopf.AddChild(AppStil.Text(PruefungTexte.AusbildungTitel, AppStil.Normal, true, AppStil.F(_p, "text")));
        kopf.AddChild(AppStil.Text(PruefungTexte.AusbildungUntertitel, AppStil.Klein, false, AppStil.F(_p, "muted")));
        panel.AddChild(kopf);
        var aktuell = Core.Pruefung.Ausbildung.Aktuell(Zustand.Schreiber);
        var reihe = AppStil.Umbruch(0, 0);
        var gruppe = new ButtonGroup { AllowUnpress = false };
        foreach (var (wert, text) in PruefungTexte.Fachrichtungen)
        {
            var wahl = OptionenTeile.Auswahl(_p, text, gruppe, wert == aktuell);
            wahl.SetMeta("wert", wert);
            wahl.Toggled += an =>
            {
                if (_setzen || !an)
                {
                    return;
                }
                // die bisherige Fachrichtung fuer das Fenster zum Spiel nach dem Wechsel
                var vorher = Core.Pruefung.Ausbildung.Aktuell(Zustand.Schreiber);
                if (Ergebnis(Core.Pruefung.Ausbildung.Waehlen(Zustand.Schreiber, wert)))
                {
                    AbgleichDienst.NachDemLernen();     // wie nach jedem Speichern im Lernstand
                    Zustand.AusbildungGespeichert();    // Inhalte der neuen Fachrichtung
                    _ = WarnungAsync(wert, vorher);     // Warnhinweis Rahmenplan
                }
                else
                {
                    Zuruecksetzen(_fachrichtung, Core.Pruefung.Ausbildung.Aktuell(Zustand.Schreiber));
                }
            };
            _fachrichtung.Add(wahl);
            reihe.AddChild(OptionenTeile.MitRand(wahl));
        }
        panel.AddChild(reihe);
        panel.AddChild(AppStil.Text(PruefungTexte.AusbildungHinweis, AppStil.Klein, false, AppStil.F(_p, "muted")));
        return panel;
    }

    private void Zuruecksetzen(List<CheckBox> wahlen, string id)
    {
        _setzen = true;
        foreach (var w in wahlen)
        {
            w.ButtonPressed = (string)w.GetMeta("wert") == id;
        }
        _setzen = false;
    }

    private async Task WarnungAsync(string wert, string vorher)
    {
        await SpielNachWechselAsync(wert, vorher);
        // AusbildungTeil.GewechseltAsync der App: Merker setzen (kein zweiter Hinweis spaeter), dann der Hinweis
        Zustand.Aendere(w => AusbildungFrage.Merken(w, wert));
        if (AusbildungFrage.WarnungNoetig(wert, Zustand.Werte))
        {
            var antwort = await Dialoge.Zeigen(this, _p, RundgangTexte.WarnungTitel,
                new LernText(AusbildungFrage.WarnungText(wert), AppStil.Normal, false, AppStil.F(_p, "text")), [RundgangTexte.Ja, RundgangTexte.Nein]);
            if (AusbildungFrage.WarnungAntwort(antwort, wert) is { } aenderung && !Zustand.Aendere(aenderung))
            {
                await Dialoge.Zeigen(this, _p, Optionen.SpeichernFehlgeschlagenTitel, Optionen.SpeichernFehlgeschlagen, [Dialoge.Ok]);
            }
        }
        RahmenplanNeu();
    }

    /// <summary>
    /// Nach einem Wechsel der Fachrichtung einmal das Fenster "Dein Spiel nach dem Wechsel", wenn die bisherige Fachrichtung schon einen
    /// Spielstand hat; vorher werden alle offenen Spielschritte geschrieben.
    /// </summary>
    private async Task SpielNachWechselAsync(string neu, string vorher)
    {
        if (neu == vorher)
        {
            return;
        }
        if (!Core.Spiel.Spielstaende.FrHinweisGezeigt(Zustand.Werte))
        {
            Zustand.Aendere(Core.Spiel.Spielstaende.FrHinweisMerken);
        }
        bool gespielt;
        try
        {
            gespielt = await Task.Run(() =>
            {
                Core.Spiel.Spielschlange.AlleLeeren();
                using var verbindung = Zustand.Schreiber.Lernstand.Verbindung();
                return Core.Spiel.Spielstaende.HatSpielstand(verbindung, vorher);
            });
        }
        catch (Microsoft.Data.Sqlite.SqliteException)
        {
            return;
        }
        if (gespielt)
        {
            await Dialoge.Zeigen(this, _p, Core.Spiel.Spielstaende.WechselTitel, Core.Spiel.Spielstaende.WechselText(neu, vorher), [Dialoge.Ok]);
        }
    }

    // -- Tagesziel -----------------------------------------------------------

    private Control Tagesziel()
    {
        var panel = AppStil.Stapel(10);
        var ziel = Einstellungen.Ziel(Zustand.Werte);
        var schalterListe = new List<(string Schluessel, Schalter Schalter)>();
        static bool Wert(Einstellungen.Tagesziel z, string schluessel) => schluessel switch
        {
            "ziel_an" => z.ZielAn,
            "serie_an" => z.SerieAn,
            _ => z.ErinnerungAn,
        };
        foreach (var (schluessel, text) in TageszielTexte.Schalter)
        {
            var schalter = new Schalter(_p, AppStil.Text(text, AppStil.Normal, false, AppStil.F(_p, "text")), text, Wert(ziel, schluessel));
            schalter.Geschaltet += an =>
            {
                if (!Ergebnis(Zustand.Setze(schluessel, an)))
                {
                    schalter.An = Wert(Einstellungen.Ziel(Zustand.Werte), schluessel);
                }
            };
            panel.AddChild(schalter);
            schalterListe.Add((schluessel, schalter));
        }
        var anzahl = new Zahlfeld(_p, TageszielTexte.AufgabenProTag, Einstellungen.ZielMin, Einstellungen.ZielMax, TageszielTexte.Schritt, ziel.ZielAnzahl);
        anzahl.Geaendert += wert =>
        {
            if (!Ergebnis(Zustand.Setze("ziel_anzahl", wert)))
            {
                anzahl.Wert = Einstellungen.Ziel(Zustand.Werte).ZielAnzahl;
            }
        };
        panel.AddChild(OptionenTeile.Zeile(_p, TageszielTexte.AufgabenProTag, anzahl));
        // "Erinnerung um": speichern beim Verlassen des Felds oder mit Enter, ungueltig = der gespeicherte Wert kommt zurueck;
        // am Handy zusaetzlich beim Tippen, sobald gueltig
        var uhrzeit = LernTeile.Feld(_p, TageszielTexte.ErinnerungPlatzhalter, 110, 110, true);
        uhrzeit.AccessibilityName = TageszielTexte.ErinnerungUm;
        uhrzeit.Text = ziel.ErinnerungZeit;
        void UhrzeitSpeichern(bool beimTippen)
        {
            var wert = Einstellungen.Uhrzeit(uhrzeit.Text ?? "");
            if (wert is null)
            {
                if (!beimTippen)
                {
                    _setzen = true;
                    uhrzeit.Text = Einstellungen.Ziel(Zustand.Werte).ErinnerungZeit;
                    _setzen = false;
                }
                return;
            }
            if (wert != Einstellungen.Ziel(Zustand.Werte).ErinnerungZeit && !Ergebnis(Zustand.Setze("erinnerung_zeit", wert)))
            {
                wert = Einstellungen.Ziel(Zustand.Werte).ErinnerungZeit;
            }
            if (!beimTippen)
            {
                _setzen = true;
                uhrzeit.Text = wert;
                _setzen = false;
            }
        }
        uhrzeit.FocusExited += () => UhrzeitSpeichern(false);
        uhrzeit.TextSubmitted += _ => UhrzeitSpeichern(false);
        if (!Pc)
        {
            uhrzeit.TextChanged += _ =>
            {
                if (!_setzen)
                {
                    UhrzeitSpeichern(true);
                }
            };
        }
        panel.AddChild(OptionenTeile.Zeile(_p, TageszielTexte.ErinnerungUm, uhrzeit));
        panel.AddChild(AppStil.Text(Geraetetexte.TageszielHinweis(Pc), AppStil.Klein, false, AppStil.F(_p, "muted")));
        // nach "Alles ersetzen" (Ruecksicherung) die Werte aus der Sicherung zeigen
        _tageszielNeu = () =>
        {
            var jetzt = Einstellungen.Ziel(Zustand.Werte);
            foreach (var (schluessel, schalter) in schalterListe)
            {
                schalter.An = Wert(jetzt, schluessel);
            }
            anzahl.Wert = jetzt.ZielAnzahl;
            _setzen = true;
            uhrzeit.Text = jetzt.ErinnerungZeit;
            _setzen = false;
        };
        return panel;
    }

    // -- Lerninhalte > Rahmenplan --------------------------------------------

    /// <summary>Zahlen der Lerninhalte der aktuellen Sicht eintragen.</summary>
    private async Task ZaehlteilAsync()
    {
        if (_zaehlteil is not { } feld || await Zustand.Inhalte is not { } inhalte)
        {
            return;
        }
        var text = FachrichtungTexte.Zaehlteil(inhalte, inhalte.Sicht ?? Core.Inhalte.Fachrichtungen.Vorgabe);
        Callable.From(() => feld.Text = text).CallDeferred();
    }

    private Control Lerninhalte(OptionenBereich bereich)
    {
        var panel = AppStil.Stapel(8);
        _zaehlteil = AppStil.Text(FarbenTexte.Laden, AppStil.Normal, false, AppStil.F(_p, "text_dim"));
        panel.AddChild(_zaehlteil);
        _ = ZaehlteilAsync();
        foreach (var abschnitt in Geraetetexte.OptionenAbschnitte(bereich, Pc))
        {
            panel.AddChild(MitAbstandOben(Abschnitt(abschnitt.Titel), 10));
            if (abschnitt.Id == Optionen.AbschnittRahmenplan)
            {
                panel.AddChild(Rahmenplan());
            }
        }
        return panel;
    }

    /// <summary>Rand oben (Margin der App) um ein Element.</summary>
    private static MarginContainer MitAbstandOben(Control c, int oben)
    {
        var rand = new MarginContainer();
        rand.AddThemeConstantOverride("margin_top", oben);
        rand.AddChild(c);
        return rand;
    }

    private Control Rahmenplan()
    {
        var panel = AppStil.Stapel(8);
        panel.AddChild(AppStil.Text(RahmenplanTexte.NurDiesesGeraet, AppStil.Klein, false, AppStil.F(_p, "muted")));
        panel.AddChild(new LernText(RahmenplanTexte.Untertitel, AppStil.Klein, false, AppStil.F(_p, "text_dim")));
        var schalter = Einrichten.Abschnitte
            .Select(a => (a.Schluessel, RahmenplanTexte.AbschnittText(a.Abschnitt)))
            .Append((Einrichten.GewichtungSchluessel, RahmenplanTexte.Gewichtung));
        foreach (var (schluessel, text) in schalter)
        {
            var knopf = new Schalter(_p, new LernText(text, AppStil.Klein, false, AppStil.F(_p, "text_dim")), text, false);
            knopf.Geschaltet += an =>
            {
                if (!Ergebnis(Zustand.Aendere(w => Einrichten.RahmenplanSetzen(w, schluessel, an))))
                {
                    RahmenplanNeu();
                }
            };
            _rpSchalter[schluessel] = knopf;
            panel.AddChild(knopf);
        }
        panel.AddChild(new LernText(RahmenplanTexte.GewichtungHinweis, AppStil.Klein, false, AppStil.F(_p, "muted")));
        var reihe = AppStil.Umbruch(0, 0);
        _rpLernfeld = LernTeile.Themenliste(_p, RahmenplanTexte.Lernfeld, true);
        _rpLernfeld.CustomMinimumSize = new Vector2(110, 32);
        _rpLernfeld.AddItem(RahmenplanTexte.LernfeldAus);
        _rpLernfeld.Selected = 0;
        _rpLernfeld.ItemSelected += index =>
        {
            if (_setzen || index < 0)
            {
                return;
            }
            var wert = index == 0 ? "" : _lernfelder[(int)index - 1];
            if (!Ergebnis(Zustand.Aendere(w => Einrichten.RahmenplanSetzen(w, Einrichten.LernfeldSchluessel, wert))))
            {
                RahmenplanNeu();
            }
        };
        reihe.AddChild(OptionenTeile.Paar(_p, RahmenplanTexte.Lernfeld, _rpLernfeld));
        foreach (var (schluessel, text) in new[]
        {
            (Einrichten.TerminAp1Schluessel, RahmenplanTexte.TerminAp1),
            (Einrichten.TerminAp2Schluessel, RahmenplanTexte.TerminAp2),
        })
        {
            var feld = LernTeile.Feld(_p, "", 130, 400, true);   // kein Platzhalter
            feld.AccessibilityName = text;
            feld.FocusExited += () => TerminSpeichern(schluessel, false);
            feld.TextSubmitted += _ => TerminSpeichern(schluessel, false);
            if (!Pc)
            {
                // am Handy speichern beim Tippen, sobald das Datum gueltig ist
                feld.TextChanged += _ =>
                {
                    if (!_setzen)
                    {
                        TerminSpeichern(schluessel, true);
                    }
                };
            }
            _rpTermine[schluessel] = feld;
            reihe.AddChild(OptionenTeile.Paar(_p, text, feld));
        }
        panel.AddChild(reihe);
        _rpFehler = AppStil.Text(RahmenplanTexte.DatumUngueltig, AppStil.Klein, false, AppStil.F(_p, "red"));
        _rpFehler.Visible = false;
        panel.AddChild(_rpFehler);
        RahmenplanNeu();
        _ = LernfelderAsync();
        return panel;
    }

    /// <summary>Nach dem Wechsel der Sicht Zaehlteil und Lernfelder der neuen Fachrichtung zeigen.</summary>
    public void SichtNeu()
    {
        _ = ZaehlteilAsync();
        _ = LernfelderAsync();
    }

    /// <summary>"Aus" und alle Lernfelder (Reihenfolge der Lerninhalte), sobald sie geladen sind.</summary>
    private async Task LernfelderAsync()
    {
        if (await Zustand.Inhalte is not { } inhalte || _rpLernfeld is null)
        {
            return;
        }
        var felder = inhalte.Rahmenplan["lernfelder"]!.AsArray().Select(f => (string)f!["id"]!).ToList();
        Callable.From(() =>
        {
            _lernfelder = felder;
            _setzen = true;
            _rpLernfeld.Clear();
            _rpLernfeld.AddItem(RahmenplanTexte.LernfeldAus);
            foreach (var f in felder)
            {
                _rpLernfeld.AddItem(f);
            }
            _setzen = false;
            RahmenplanNeu();
        }).CallDeferred();
    }

    /// <summary>Termin: leer = kein Termin, ungueltig = Fehlerzeile (beim Tippen am Handy still), sonst JJJJ-MM-TT speichern und als
    /// TT.MM.JJJJ zeigen.</summary>
    private void TerminSpeichern(string schluessel, bool beimTippen)
    {
        var feld = _rpTermine[schluessel];
        var (iso, fehler) = Einrichten.PruefeDatum(feld.Text);
        if (fehler is not null)
        {
            if (!beimTippen)
            {
                _rpFehler!.Visible = true;
            }
            return;
        }
        _rpFehler!.Visible = false;
        var alt = Zustand.Werte[schluessel] is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<string>(out var t) ? t : null;
        if (alt != iso && !Ergebnis(Zustand.Aendere(w => Einrichten.RahmenplanSetzen(w, schluessel, iso))))
        {
            RahmenplanNeu();
            return;
        }
        if (!beimTippen)
        {
            _setzen = true;
            feld.Text = Einrichten.DatumText(iso);
            _setzen = false;
        }
    }

    /// <summary>Name und Rahmenplan-Werte aus den Einstellungen zeigen (nach Einrichten, Abgleich, Fehler).</summary>
    private void RahmenplanNeu()
    {
        _setzen = true;
        if (_name is not null && !_name.HasFocus())
        {
            _name.Text = Einrichten.NameLesen(Zustand.Werte);
        }
        var werte = Einrichten.Startwerte(Zustand.Werte);
        foreach (var (abschnitt, schluessel) in Einrichten.Abschnitte)
        {
            if (_rpSchalter.TryGetValue(schluessel, out var knopf))
            {
                knopf.An = werte.Abschnitt(abschnitt);
            }
        }
        if (_rpSchalter.TryGetValue(Einrichten.GewichtungSchluessel, out var gewichtung))
        {
            gewichtung.An = Einrichten.Gewichtung(Zustand.Werte);
        }
        if (_rpTermine.Count > 0)
        {
            _rpTermine[Einrichten.TerminAp1Schluessel].Text = werte.TerminAp1;
            _rpTermine[Einrichten.TerminAp2Schluessel].Text = werte.TerminAp2;
            _rpFehler!.Visible = false;
        }
        if (_rpLernfeld is not null)
        {
            var feld = Zustand.Werte[Einrichten.LernfeldSchluessel] is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<string>(out var t) ? t : "";
            _rpLernfeld.Selected = _lernfelder.IndexOf(feld) + 1;
        }
        _setzen = false;
    }
}
