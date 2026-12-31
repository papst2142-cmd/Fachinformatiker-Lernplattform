using System.Text.Json;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Bestenliste und Zeiten (Weisung ARK-39, Nico 27.12.2026: „keine Bestenliste und keine Zeiten“). Alles ueber die gemeinsame Arkade-Grundlage
/// (<see cref="ArkadeBestenstand"/> in <c>bestenliste.json</c>, <see cref="ArkadeBestenTafel"/>, <see cref="ArkadeUhr"/> fuer Fehlversuche):
/// <list type="bullet">
/// <item>zwei Listen (Nico, Weisung ARK-85): Punkte ist die Hauptliste, daneben eine eigene Liste nach Zeit, beide je Stufe;</item>
/// <item>je Abschnitt, fuer die ganze Reise 1 bis 40 und, wie vor der versunkenen Stadt, fuer 1 bis 30 (Weisung ARK-88). Zeit = gesamte Spielzeit mit allen Versuchen, auch abgebrochenen; Punkte = nur geschaffte
/// Abschnitte; in die Reise-Listen kommt nur eine Reise, die bei 1 begonnen hat;</item>
/// <item>die Endlosfahrt nach Punkten mit der Fahrzeit daneben.</item>
/// </list>
/// Die alte Datei <c>bestwerte.json</c> bleibt daneben unveraendert (sie bestimmt, was auf der Seekarte geschafft ist). B = belegte Bestwerte aus
/// <c>bestenliste_b.json</c> im Paket (gerechnet von der Regelpruefung). Keine laufende Uhr im Bild: Zeiten erst nach dem Abschnitt.
/// </summary>
public partial class LichtleiterSpiel
{
    private ArkadeBestenstand _besten = new();
    private JsonElement _b;
    /// <summary>Der laufende Versuch ist schon gezaehlt (Ende, Abbruch): nie doppelt.</summary>
    private bool _gezaehlt;
    /// <summary>Fahrzeit der laufenden Endlosfahrt ohne die laufende Etappe.</summary>
    private double _endlosZeit;
    /// <summary>Was die Tafel „Bestenliste“ zeigt: 0 = gewaehlter Abschnitt, 1 = ganze Reise, 2 = Reise 1 bis 30, 3 = Endlosfahrt; dazu die Stufe und ob nach Zeit statt nach Punkten.</summary>
    private (int Was, bool Ruhig, bool Zeit) _bestenSicht;

    private static readonly IReadOnlyList<string> KeineReihe = [];

    /// <summary>Nur im echten Spiel wird der Stand gelesen und geschrieben; Probe und Wiedergabe rechnen mit einem leeren.</summary>
    private bool _bestenEcht;

    private void BestenLaden(bool echt)
    {
        _b = JsonDocument.Parse(Lesen("bestenliste_b.json")).RootElement.Clone();
        (_bestenEcht, _besten) = (echt, echt ? ArkadeBestenTafel.Laden(Kontext) : new());
    }

    private static string Stufe(bool ruhig) => ruhig ? "ruhig" : "normal";

    private string AbschnittSchluessel(int mission, bool ruhig) => $"{_missionen[mission].Datei}_{Stufe(ruhig)}";

    private ArkadeBestenliste PunkteListe(int mission, bool ruhig)
    {
        var s = AbschnittSchluessel(mission, ruhig);
        return _besten.Liste(s, _b.GetProperty("abschnitte").GetProperty(s).GetProperty("punkte").GetDouble(), ArkadeWertung.Punkte);
    }

    private ArkadeBestenliste ZeitListe(int mission, bool ruhig)
    {
        var s = AbschnittSchluessel(mission, ruhig);
        return _besten.Liste(s + "_zeit", _b.GetProperty("abschnitte").GetProperty(s).GetProperty("zeit").GetDouble(), ArkadeWertung.Zeit);
    }

    /// <summary>Name der beiden Listen einer Reise: „reise“ = 1 bis 30 (heisst seit der ersten Fassung so, gefahrene Zeilen bleiben), „reise40“ = die ganze Reise.</summary>
    private static string ReiseName(bool ganz) => ganz ? "reise40_" : "reise_";

    private ArkadeBestenliste ReiseListe(bool ganz, bool ruhig) => ReiseAlle(ReiseName(ganz) + Stufe(ruhig), ArkadeWertung.Zeit);

    private ArkadeBestenliste ReisePunkteListe(bool ganz, bool ruhig) => ReiseAlle(ReiseName(ganz) + "punkte_" + Stufe(ruhig), ArkadeWertung.Punkte);

    private ArkadeBestenliste ReiseAlle(string name, ArkadeWertung wertung) => _besten.Liste(name, _b.GetProperty(name).GetDouble(), wertung);

    private ArkadeBestenliste EndlosListe() => _besten.Liste(Endlos, _b.GetProperty("endlos").GetDouble(), ArkadeWertung.Punkte);

    /// <summary>Punkte in den Tafeln ueberall gleich geschrieben wie in der Liste (81.550).</summary>
    private static string Punkte(int punkte) => ArkadeBestenliste.Text(punkte, ArkadeWertung.Punkte);

    private void BestenSpeichern()
    {
        if (_bestenEcht)
        {
            ArkadeBestenTafel.Speichern(Kontext, _besten);
        }
    }

    /// <summary>
    /// Ein Versuch endet, ohne geschafft zu sein (Signal verloren, neu begonnen, Seekarte, Halle): seine Zeit zaehlt beim Abschnitt und bei der Reise
    /// mit. In der Endlosfahrt zaehlt stattdessen die Fahrt (<see cref="EndlosEintragen"/>).
    /// </summary>
    private void VersuchZaehlen()
    {
        if (_gezaehlt || _regeln is not { Zeit: > 0 } r || _etappe > 0 || _kueste is not null)
        {
            return;
        }
        _gezaehlt = true;
        _besten = _besten with { Uhr = _besten.Uhr.Zaehlen(AbschnittSchluessel(_mission, r.Ruhig), r.Zeit, KeineReihe) };
        BestenSpeichern();
        if (r.Abschnitt.Nummer == _lauf.Nummer)
        {
            _lauf = _lauf with { Zeit = _lauf.Zeit + r.Zeit };
            ReiseMerken(_lauf);
        }
    }

    /// <summary>Der Abschnitt ist geschafft: Zeit mit allen Fehlversuchen, Platz, Bestzeit; bei Abschnitt 30 und 40 dazu die Reise. Gibt die Zeilen fuer die Tafel.</summary>
    private (List<string> Zeilen, ArkadeBestenliste Liste, int Platz, Lauf Lauf) Eintragen(Regeln r)
    {
        _gezaehlt = true;
        var heute = ArkadeBestenTafel.Heute();
        var s = AbschnittSchluessel(_mission, r.Ruhig);
        var (uhr, zeit, _) = _besten.Uhr.Geschafft(s, r.Zeit, KeineReihe);
        var (punkte, ergebnis) = PunkteListe(_mission, r.Ruhig).Eintragen(r.Punkte, heute, zeit: zeit);
        var (zeiten, zeitErgebnis) = ZeitListe(_mission, r.Ruhig).Eintragen(zeit, heute);
        _besten = _besten.Mit(s, punkte).Mit(s + "_zeit", zeiten) with { Uhr = uhr };
        var t = ArkadeBestenliste.Text(zeit, ArkadeWertung.Zeit);
        // erst der Platz der Punkte (die Zeile faengt die Ergebnistafel an), dann Zeit mit eigenem Platz
        string Platz(ArkadeErgebnis e) => " · " + (e.Platz > 0 ? string.Format(_texte["platz"], e.Platz) : _texte["platz_keiner"]);
        List<string> zeilen =
        [
            Platz(ergebnis),
            (zeitErgebnis.NeueBestzeit ? string.Format(_texte["zeit_neu"], t) : string.Format(_texte["zeit"], t, ArkadeBestenliste.Text(zeitErgebnis.Bestwert, ArkadeWertung.Zeit)))
                + Platz(zeitErgebnis),
        ];
        var lauf = r.Abschnitt.Nummer == _lauf.Nummer ? _lauf.Geschafft(_lauf.Nummer, r.Zeit, r.Punkte) : _lauf;
        var ganz = r.Abschnitt.Nummer == Reise.Stationen;
        if ((ganz || (r.Abschnitt.Nummer == Reise.AlteReise && !lauf.Bis30)) && lauf is { Start: 1, Zeit: > 0, Punkte: > 0 })
        {
            var (reise, reiseErgebnis) = ReiseListe(ganz, r.Ruhig).Eintragen(lauf.Zeit, heute);
            var (reisePunkte, punkteErgebnis) = ReisePunkteListe(ganz, r.Ruhig).Eintragen(lauf.Punkte, heute, zeit: lauf.Zeit);
            _besten = _besten.Mit(ReiseName(ganz) + Stufe(r.Ruhig), reise).Mit(ReiseName(ganz) + "punkte_" + Stufe(r.Ruhig), reisePunkte);
            zeilen.Add(string.Format(_texte[ganz ? "reise_punkte" : "reise30_punkte"], Punkte(lauf.Punkte)) + Platz(punkteErgebnis));
            zeilen.Add(string.Format(_texte[ganz ? "reise_zeit" : "reise30_zeit"], ArkadeBestenliste.Text(lauf.Zeit, ArkadeWertung.Zeit)) + Platz(reiseErgebnis));
            // eingetragen: derselbe Abschnitt noch einmal gefahren gibt keine zweite Zeile
            lauf = ganz ? lauf with { Start = 0 } : lauf with { Bis30 = true };
        }
        BestenSpeichern();
        return (zeilen, punkte, ergebnis.Platz, lauf);
    }

    /// <summary>Ende der Endlosfahrt: Punkte mit Fahrzeit in die Liste; null, wenn schon eingetragen oder nichts gefahren.</summary>
    private ArkadeErgebnis? EndlosEintragen()
    {
        if (_gezaehlt || _etappe <= 0 || _regeln is not { Zeit: > 0 } r)
        {
            return null;
        }
        _gezaehlt = true;
        if (r.Punkte <= 0)
        {
            return null;
        }
        var (liste, ergebnis) = EndlosListe().Eintragen(r.Punkte, ArkadeBestenTafel.Heute(), zeit: _endlosZeit + r.Zeit);
        _besten = _besten.Mit(Endlos, liste);
        BestenSpeichern();
        return ergebnis;
    }

    /// <summary>Die Tabelle unter den Zeilen einer Tafel.</summary>
    private static Func<float, float, Control> Tabelle(ArkadeBestenliste liste, int neu) => (m, breite) =>
    {
        var t = new ArkadeBestenTafel { CustomMinimumSize = new Vector2(breite, 0) };
        // Die eben erspielte Zeile liegt auf einem Balken. Fett waere sie teurer: Rand und Schrift wechseln sich je Feld ab,
        // das sind zehn Zeichenaufrufe mehr und ueber 32 im Bild (Tiefsee, breites Handy).
        t.Fuellen(liste, (int)(17 * m));
        if (neu > 0)
        {
            var (erstes, letztes) = (t.GetChild<Control>(neu * t.Columns), t.GetChild<Control>((neu * t.Columns) + t.Columns - 1));
            // erst wenn das Gitter seine Felder gelegt hat, steht fest, wo die Zeile liegt
            t.SortChildren += t.QueueRedraw;
            t.Draw += () => t.DrawRect(new Rect2(erstes.Position - new Vector2(6 * m, 0), new Vector2(letztes.Position.X + letztes.Size.X - erstes.Position.X + (12 * m), erstes.Size.Y)), ArkadeBestenTafel.Eigen with { A = 0.22f });
        }
        return t;
    };

    // ---------- Tafel „Bestenliste“ (von der Starttafel) ----------

    private void BestenTafel()
    {
        var (was, ruhig, nachZeit) = _bestenSicht;
        var a = _missionen[_mission].Abschnitt;
        var (zeile, liste) = was switch
        {
            1 or 2 => (string.Format(_texte[was == 1 ? "besten_reise" : "besten_reise30"], _texte[Stufe(ruhig)]), nachZeit ? ReiseListe(was == 1, ruhig) : ReisePunkteListe(was == 1, ruhig)),
            3 => (_texte["endlos"], EndlosListe()),
            _ => (string.Format(_texte["besten_abschnitt"], a.Nummer, a.Name, _texte[Stufe(ruhig)]), nachZeit ? ZeitListe(_mission, ruhig) : PunkteListe(_mission, ruhig)),
        };
        if (was != 3)
        {
            zeile += " · " + _texte[nachZeit ? "besten_nach_zeit" : "besten_nach_punkten"];
        }
        // der Rahmen bleibt auf dem gedrueckten Knopf: mit Controller und Tasten geht es dort weiter
        void Zeigen((int, bool, bool) sicht, int knopf)
        {
            _bestenSicht = sicht;
            BestenTafel();
            _anzeige.KnopfWaehlen(knopf);
        }
        // die Endlosfahrt hat nur Punkte und nur eine Stufe
        Tafelknopf[] stufe = was == 3 ? [] :
        [
            new(string.Format(_texte["besten_stufe"], _texte[Stufe(!ruhig)]), () => Zeigen((was, !ruhig, nachZeit), 4)),
            new(_texte[nachZeit ? "besten_punkte_knopf" : "besten_zeit_knopf"], () => Zeigen((was, ruhig, !nachZeit), 5)),
        ];
        _anzeige.TafelZeigen(_texte["bestenliste"], [zeile], Tabelle(liste, 0), false,
            [new(_texte["besten_hier"], () => Zeigen((0, ruhig, nachZeit), 0)), new(_texte["besten_reise_knopf"], () => Zeigen((1, ruhig, nachZeit), 1)), new(_texte["besten_reise30_knopf"], () => Zeigen((2, ruhig, nachZeit), 2)),
                new(_texte["besten_endlos_knopf"], () => Zeigen((3, ruhig, nachZeit), 3))],
            [.. stufe, new(_texte["seekarte"], StartTafel)]);
        _anzeige.KnopfWaehlen(was);
    }
}
