using System.Text.Json;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Alles um den einzelnen Abschnitt herum: Tafeln, Reise mit Ausbauteilen, Endlosfahrt, Schluss an der Kueste und was davon auf dem Geraet bleibt.</summary>
public partial class LichtleiterSpiel
{
    private const string Bestwerte = "bestwerte.json", Reisestand = "reise.json", Vorlieben = "einstellungen.json", Endlos = "endlos";
    private static readonly string[] Helligkeiten = ["hell_normal", "hell_mehr", "hell_viel"];

    private Ausbau _ausbau = null!;
    /// <summary>Die Reise, zu der der gespielte Abschnitt gehoert.</summary>
    private Lauf _lauf = new();
    /// <summary>Etappe der Endlosfahrt, 0 = keine; Balken und Punkte wandern von einer zur naechsten mit.</summary>
    private int _etappe;
    private (int Balken, int Punkte)? _mit;
    private int _helligkeit;
    private bool _allesOffen;
    private Kueste? _kueste;
    /// <summary>Werft (ARK-23 2a): wer ab Abschnitt 11 neu losfaehrt, waehlt erst nacheinander die Teile, die er bis dahin haette; 0 = keine Werft.</summary>
    private int _werftZiel;
    /// <summary>Das zuletzt gewaehlte Teil, sein Anbau leuchtet zu Beginn des naechsten Abschnitts auf.</summary>
    private string _neuerAnbau = "";
    /// <summary>Bestenliste des eben geschafften Abschnitts fuer die Ergebnistafel.</summary>
    private Func<float, float, Control>? _tabelle;
    /// <summary>Bis zu diesem Abschnitt nimmt die laufende Endlosfahrt Landschaften auf.</summary>
    private int _endlosBis = Reise.JeMeer;

    private static int Zufallszahl() => (int)(GD.Randi() & 0x7fffffff);

    // ---------- Starttafel ----------

    private void StartTafel()
    {
        var reise = _allesOffen ? null : ReiseLesen();
        var reihen = new List<Tafelknopf[]>();
        if (reise is not null)
        {
            reihen.Add([new(string.Format(_texte["fortsetzen"], reise.Nummer, Station(reise.Nummer).Name), () => Fortsetzen(reise))]);
        }
        reihen.Add([new(_texte["ruhig"], () => Losfahren(true)), new(_texte["normal"], () => Losfahren(false))]);
        reihen.Add(EndlosOffen ? [new(_texte["endlos"], EndlosBeginnen), HelligkeitsKnopf()] : [HelligkeitsKnopf()]);
        reihen.Add([new(_texte["bestenliste"], () =>
        {
            _bestenSicht = (0, false, false);
            BestenTafel();
        }), new(_texte["zurueck"], Verlassen)]);
        _anzeige.TafelZeigen(_texte["titel"], [_texte["untertitel"]], false, [.. reihen]);
        var weit = _allesOffen ? Reise.Stationen : Erreicht();
        _anzeige.KarteZeigen([.. _missionen.Select(m => m.Abschnitt)], _mission, Geschafft, n => n <= weit, MissionWaehlen, MeerWaehlen);
    }

    /// <summary>Blaettert die Seekarte: es gilt der weiteste offene Abschnitt dieses Meers.</summary>
    private void MeerWaehlen(int meer)
    {
        var weit = _allesOffen ? Reise.Stationen : Erreicht();
        var ziel = Math.Min(weit, (meer + 1) * Reise.JeMeer);
        if (ziel <= meer * Reise.JeMeer)
        {
            return;
        }
        MissionWaehlen(_missionen.FindIndex(m => m.Abschnitt.Nummer == ziel));
        StartTafel();
    }

    /// <summary>Faehrt vom gewaehlten Abschnitt an los, noch ohne Ausbauteile; ab Abschnitt 11 geht es erst in die Werft.</summary>
    private void Losfahren(bool ruhig)
    {
        var nummer = _missionen[_mission].Abschnitt.Nummer;
        _lauf = new Lauf { Ruhig = ruhig, Nummer = nummer, Zufall = Zufallszahl(), Start = nummer };
        if (nummer > Reise.JeMeer)
        {
            _werftZiel = nummer;
            _lauf = _lauf with { Nummer = 2, Waehlen = true };
            TeilWaehlen();
            return;
        }
        Neu(ruhig);
    }

    private void Fortsetzen(Lauf lauf)
    {
        _lauf = lauf;
        if (lauf.Waehlen)
        {
            TeilWaehlen();
        }
        else
        {
            AbschnittStarten();
        }
    }

    private Abschnitt Station(int nummer) => _missionen.First(m => m.Abschnitt.Nummer == nummer).Abschnitt;

    private void AbschnittStarten()
    {
        MissionWaehlen(_missionen.FindIndex(m => m.Abschnitt.Nummer == _lauf.Nummer));
        Neu(_lauf.Ruhig);
    }

    private void ZurStarttafel()
    {
        VersuchZaehlen();
        EndlosMerken();
        _etappe = 0;
        MissionWaehlen(_mission);
        StartTafel();
    }

    // ---------- Ausbauteile ----------

    private IReadOnlyList<Ausbauteil> Eingebaut => _ausbau.Zu(_lauf.Teile);

    /// <summary>
    /// Uebersicht der eingebauten Teile als kleine Tafel (ARK-54): je Teil Symbol, Stufenpunkte und Name, voll ausgebaut in Gold, darueber die Gesamtzahl.
    /// Nur bei der Teile-Wahl (Nico 20:16: waehrend des Spiels nicht).
    /// </summary>
    private Func<float, float, Control>? EingebautTafel()
    {
        // auch vor dem ersten Teil: dieselbe Tafel mit lauter freien Plaetzen, damit das Fenster immer gleich gross ist (ARK-59)
        var alle = _ausbau.Teile.Select(t => t.Name).ToList();
        var teile = Eingebaut.GroupBy(t => t.Kennung).Select(g => (g.Key, g.First().Name, Math.Min(Ausbau.HoechsteStufe, g.Count()))).ToList();
        var kopf = string.Format(_texte["ausbau_stand"], teile.Count, _ausbau.Teile.Count, teile.Count(t => t.Item3 >= 2));
        if (teile.Count(t => t.Item3 >= Ausbau.HoechsteStufe) is > 0 and var gold)
        {
            kopf += string.Format(_texte["ausbau_gold"], gold);
        }
        return (m, breite) => new Teiletafel(teile, alle, kopf, m, breite, Color.FromHtml("#2fe0fa"));
    }

    /// <summary>Eins von drei Teilen, danach geht es sofort weiter.</summary>
    private void TeilWaehlen()
    {
        var voraus = _missionen.Select(m => m.Abschnitt).Where(a => _etappe > 0 || a.Nummer >= _lauf.Nummer);
        // in der Endlosfahrt gelten zweite Stufe und Gold, sobald die Reise so weit war
        var vor = _etappe > 0 ? (_allesOffen ? Reise.Stationen : Erreicht()) : _lauf.Nummer;
        var angebot = _ausbau.Angebot(_lauf.Teile, voraus, vor, _etappe > 0 ? unchecked((_lauf.Zufall * 31) + _etappe) : _lauf.Wuerfel);
        List<string> zeilen = _etappe > 0 ? [string.Format(_texte["punkte"], Punkte(_mit!.Value.Punkte))]
            : _werftZiel > 0 ? [string.Format(_texte["werft_zeile"], _lauf.Nummer - 1, _werftZiel - 1, _werftZiel, Station(_werftZiel).Name)]
            : [string.Format(_texte["als_naechstes"], _lauf.Nummer, Station(_lauf.Nummer).Name)];
        if (angebot.Count > 0)
        {
            zeilen.Add(_texte["teil_frage"]);
        }
        Tafelknopf[][] knoepfe = angebot.Count == 0 ? [[new(_texte["weiter"], () => Weiterfahren(null))]] : [.. angebot.Select(t => new Tafelknopf[] { Ausbau.NaechsteStufe(_lauf.Teile, t) switch
        {
            1 => new(t.Name, () => Weiterfahren(t), t.Text),
            2 => new(string.Format(_texte["stufe2"], t.Name), () => Weiterfahren(t), t.Text2.Length > 0 ? t.Text2 : string.Format(_texte["stufe2_text"], t.Text)),
            _ => new(string.Format(_texte["gold"], t.Name), () => Weiterfahren(t), t.TextGold.Length > 0 ? t.TextGold : string.Format(_texte["gold_text"], t.Text)),
        } })];
        _anzeige.TafelZeigen(_etappe > 0 ? string.Format(_texte["etappe_geschafft"], _etappe) : _werftZiel > 0 ? _texte["werft"] : _texte["teil_titel"], zeilen, EingebautTafel(), false, knoepfe);
    }

    private void Weiterfahren(Ausbauteil? teil)
    {
        var vorher = _ausbau.Werte(Eingebaut).Balken;
        _lauf = teil is null ? _lauf with { Waehlen = false } : _lauf.Mit(teil);
        if (teil is not null)
        {
            // man sieht, was dazugekommen ist: zu Beginn des naechsten Abschnitts leuchtet der Anbau kurz auf
            _neuerAnbau = teil.Kennung;
        }
        if (_werftZiel > 0 && _lauf.Nummer < _werftZiel)
        {
            _lauf = _lauf with { Nummer = _lauf.Nummer + 1, Waehlen = true };
            TeilWaehlen();
            return;
        }
        _werftZiel = 0;
        if (_etappe > 0)
        {
            // ein Balken mehr gilt sofort, nicht erst ab der naechsten Kiste
            _mit = (_mit!.Value.Balken + _ausbau.Werte(Eingebaut).Balken - vorher, _mit.Value.Punkte);
            _etappe++;
            EtappeStarten();
            return;
        }
        ReiseMerken(_lauf);
        AbschnittStarten();
    }

    // ---------- Endlosfahrt ----------

    private bool EndlosOffen => _allesOffen || _missionen.Select((m, i) => (m.Abschnitt.Nummer, i)).Any(m => m.Nummer == Reise.JeMeer && Geschafft(m.i));

    private void EndlosBeginnen()
    {
        (_etappe, _mit, _endlosZeit) = (1, null, 0);
        // fest fuer die ganze Fahrt: welche Landschaften sie aufnimmt
        _endlosBis = _allesOffen ? Reise.Stationen : Erreicht();
        _lauf = new Lauf { Ruhig = true, Zufall = Zufallszahl() };
        EtappeStarten();
    }

    private void EtappeStarten()
    {
        WeltBauen(Reise.Etappe([.. _missionen.Select(m => m.Abschnitt)], _etappe, _lauf.Zufall, _endlosBis));
        Neu(true);
    }

    /// <summary>Punkte der Endlosfahrt zaehlen auch, wenn man sie mittendrin verlaesst.</summary>
    private bool EndlosMerken()
    {
        if (_etappe <= 0 || _regeln is not { Zeit: > 0 } r)
        {
            return false;
        }
        _endlosErgebnis = EndlosEintragen() ?? _endlosErgebnis;
        return BestwertMerken(Endlos, r.Punkte);
    }

    /// <summary>Platz der zuletzt beendeten Endlosfahrt (fuer die Tafel danach).</summary>
    private ArkadeErgebnis? _endlosErgebnis;

    // ---------- Pause ----------

    private void PauseTafel(string grund)
    {
        // die eingebauten Teile zeigt nur die Teile-Wahl (ARK-54, Nico 20:16)
        List<string> zeilen = grund.Length > 0 ? [grund] : [];
        _anzeige.TafelZeigen(_texte["pause"], zeilen, mitBedienung: !Kontext.Touch,
            [new(_texte["weiter"], Weiter)],
            [_etappe > 0 ? new(_texte["endlos_neu"], () => { EndlosMerken(); EndlosBeginnen(); }) : new(_texte["neu"], () => Neu(_regeln!.Ruhig))],
            [new(_texte["seekarte"], ZurStarttafel), HelligkeitsKnopf()],
            [new(_texte["zurueck"], Verlassen)]);
    }

    private Tafelknopf HelligkeitsKnopf() => new(_texte[Helligkeiten[_helligkeit]], () =>
    {
        _helligkeit = (_helligkeit + 1) % Helligkeiten.Length;
        _welt.Helligkeit = _helligkeit;
        _anzeige.Beschriften(_texte[Helligkeiten[_helligkeit]]);
        Ablegen(Vorlieben, new Dictionary<string, int> { ["helligkeit"] = _helligkeit });
    });

    // ---------- Ende eines Abschnitts ----------

    private void EndeTafel(Regeln r)
    {
        if (_etappe > 0)
        {
            EtappeZuEnde(r);
            return;
        }
        var wieder = new Tafelknopf(_texte["nochmal"], () => Neu(r.Ruhig));
        Tafelknopf karte = new(_texte["seekarte"], ZurStarttafel), halle = new(_texte["zurueck"], Verlassen);
        if (r.Ausgang != Ausgang.Geschafft)
        {
            VersuchZaehlen();
            _anzeige.TafelZeigen(_texte["verloren"], [string.Format(_texte["punkte"], Punkte(r.Punkte)), _texte["verloren_text"]], false, [wieder], [karte], [halle]);
            return;
        }
        var neu = BestwertMerken(BestwertName(_mission, r.Ruhig), r.Punkte);
        // Punkte und Bestwert in einer Zeile, damit die Liste darunter auch auf kleinen Bildern Platz hat
        List<string> zeilen = [string.Format(_texte["punkte"], Punkte(r.Punkte)) + " · " + (neu ? _texte["bestwert_neu"] : string.Format(_texte["bestwert"], Punkte(BestwerteLesen().GetValueOrDefault(BestwertName(_mission, r.Ruhig)))))];
        // Weisung ARK-39: Zeit mit allen Fehlversuchen, Bestzeit, Platz und die Liste des Abschnitts
        var (besten, liste, platz, lauf) = Eintragen(r);
        zeilen[0] += besten[0];
        zeilen.AddRange(besten.Skip(1));
        // Chat-Fund zu SS-22a: die Tafel nennt Abschnitt und Stufe
        zeilen.Insert(0, string.Format(_texte["besten_abschnitt"], r.Abschnitt.Nummer, r.Abschnitt.Name, _texte[Stufe(r.Ruhig)]));
        _lauf = lauf;
        _tabelle = Tabelle(liste, platz);
        var satz = _texte[r.Abschnitt.Wissen];
        if (r.Abschnitt.Erfolg.Length > 0)
        {
            Erfolg(r.Abschnitt.Erfolg);
        }
        // je Meer ein Erfolg, wenn alle seine Abschnitte geschafft sind; „Signal angekommen“ bleibt beim ersten Meer
        string[] meerErfolge = ["arkade_lichtleiter_signal_angekommen", "arkade_lichtleiter_nordmeer", "arkade_lichtleiter_stadt_online", "arkade_lichtleiter_versunkene_stadt"];
        for (var meer = 0; meer < meerErfolge.Length; meer++)
        {
            if (Enumerable.Range((meer * Reise.JeMeer) + 1, Reise.JeMeer).All(n => Enumerable.Range(0, _missionen.Count).Any(i => _missionen[i].Abschnitt.Nummer == n && Geschafft(i))))
            {
                Erfolg(meerErfolge[meer]);
            }
        }
        var naechster = _lauf with { Nummer = r.Abschnitt.Nummer + 1, Waehlen = true };
        if (r.Abschnitt.Nummer == Reise.Stationen)
        {
            Ablegen<Lauf>(Reisestand, null);
            zeilen.Add(_texte["endlos_alle"]);
            MitWissen(_texte["angekommen_40"], zeilen, satz, [new(_texte["endlos"], EndlosBeginnen)], [wieder, karte], [halle]);
            return;
        }
        if (r.Abschnitt.Nummer % Reise.JeMeer == 0)
        {
            // Schluss eines Meers: die Reise bleibt liegen, es geht im naechsten Meer weiter
            ReiseMerken(naechster);
            zeilen.Add(_texte[r.Abschnitt.Nummer switch { 10 => "endlos_offen", 20 => "meer_weiter", _ => "meer_weiter_30" }]);
            MitWissen(_texte[r.Abschnitt.Nummer switch { 10 => "angekommen", 20 => "angekommen_20", _ => "angekommen_30" }], zeilen, satz,
                [new(string.Format(_texte["weiter_nach"], naechster.Nummer, Station(naechster.Nummer).Name), () => Fortsetzen(naechster))], [new(_texte["endlos"], EndlosBeginnen), wieder], [karte, halle]);
            return;
        }
        ReiseMerken(naechster);
        MitWissen(_texte["geschafft"], zeilen, satz, [new(string.Format(_texte["weiter_nach"], naechster.Nummer, Station(naechster.Nummer).Name), () => Fortsetzen(naechster))], [wieder, karte], [halle]);
    }

    /// <summary>Nach dem Schaffen (Nico, ARK-62 Frage 1 a): erst das Ergebnis mit "Weiter", dann eine eigene Karte "Hast du schon gewusst?" mit den Knoepfen fuer den naechsten Schritt. Nach einem Fehlversuch nur die Tafel "Signal verloren" (Frage 2 a).</summary>
    private void MitWissen(string titel, List<string> zeilen, string satz, params Tafelknopf[][] reihen)
    {
        var kopf = _texte["wissen_kopf"];
        satz = satz.StartsWith(kopf, StringComparison.Ordinal) ? satz[kopf.Length..].TrimStart() : satz;
        _anzeige.ErgebnisZeigen(titel, zeilen, _tabelle!, new Tafelknopf(_texte["weiter"], () => _anzeige.WissenZeigen(kopf, satz, reihen)));
    }

    private void EtappeZuEnde(Regeln r)
    {
        if (r.Ausgang == Ausgang.Geschafft)
        {
            _endlosZeit += r.Zeit;
            _mit = (r.Balken, r.Punkte);
            TeilWaehlen();
            return;
        }
        _endlosErgebnis = null;
        var neu = EndlosMerken();
        var fahrt = ArkadeBestenliste.Text(_endlosZeit + r.Zeit, ArkadeWertung.Zeit);
        _anzeige.ErgebnisZeigen(_texte["endlos_ende"],
            [string.Format(_texte["etappen"], _etappe - 1), string.Format(_texte["punkte"], Punkte(r.Punkte)) + " · " + (neu ? _texte["bestwert_neu"] : string.Format(_texte["bestwert"], Punkte(BestwerteLesen().GetValueOrDefault(Endlos)))),
                _endlosErgebnis is { Platz: > 0 } e ? string.Format(_texte["endlos_platz"], fahrt, e.Platz) : string.Format(_texte["endlos_keiner"], fahrt)],
            Tabelle(EndlosListe(), _endlosErgebnis?.Platz ?? 0),
            new(_texte["nochmal"], EndlosBeginnen), new(_texte["seekarte"], ZurStarttafel), new(_texte["zurueck"], Verlassen));
    }

    // ---------- Schluss an der Kueste ----------

    private void KuesteZeigen()
    {
        RemoveChild(_welt);
        _anzeige.Visible = false;
        _kueste = new Kueste(_regeln!.Abschnitt.Kulisse.Landschaft);
        _kueste.Heller += () => _klang.Spielen(Ereignis.Geflickt);
        AddChild(_kueste);
        _klang.Neu();
        _klang.AlleSpuren();
    }

    /// <summary>true = das Schlussbild laeuft noch oder steht hinter der Tafel.</summary>
    private bool KuesteLaeuft()
    {
        if (_kueste is null)
        {
            return false;
        }
        if (!_anzeige.Visible && _kueste.Zeit >= Kueste.Dauer)
        {
            _anzeige.Visible = true;
            EndeTafel(_regeln!);
        }
        return true;
    }

    private void KuesteWeg()
    {
        if (_kueste is not null)
        {
            RemoveChild(_kueste);
            _kueste.QueueFree();
            _kueste = null;
        }
    }

    // ---------- Auf dem Geraet, getrennt vom Lernstand ----------

    private T? Holen<T>(string datei, Func<string, T> lesen) where T : class
    {
        var pfad = Kontext.Speicherort + datei;
        try
        {
            return Godot.FileAccess.FileExists(pfad) ? lesen(Godot.FileAccess.GetFileAsString(pfad)) : null;
        }
        catch (Exception e) when (e is JsonException or InvalidDataException)
        {
            GD.PushWarning($"Lichtleiter: {datei} unlesbar, sie beginnt neu: {e.Message}");
            return null;
        }
    }

    /// <summary>Erst daneben schreiben, dann tauschen: ein Absturz mittendrin laesst den alten Stand heil. null loescht.</summary>
    private void Ablegen<T>(string datei, T? was) where T : class
    {
        if (_wiedergabe is not null)
        {
            return;
        }
        var pfad = Kontext.Speicherort + datei;
        if (was is null)
        {
            if (Godot.FileAccess.FileExists(pfad))
            {
                DirAccess.RemoveAbsolute(pfad);
            }
            return;
        }
        using (var d = Godot.FileAccess.Open(pfad + ".neu", Godot.FileAccess.ModeFlags.Write))
        {
            if (d is null || !d.StoreString(was is Lauf l ? l.Schreiben() : JsonSerializer.Serialize(was)))
            {
                GD.PushWarning($"Lichtleiter: {datei} nicht gespeichert ({Godot.FileAccess.GetOpenError()})");
                return;
            }
        }
        if (DirAccess.RenameAbsolute(pfad + ".neu", pfad) is not Error.Ok and var fehler)
        {
            GD.PushWarning($"Lichtleiter: {datei} nicht gespeichert ({fehler})");
        }
    }

    private Dictionary<string, int> BestwerteLesen() => Holen(Bestwerte, t => JsonSerializer.Deserialize<Dictionary<string, int>>(t) ?? []) ?? [];

    private Lauf? ReiseLesen() => Holen(Reisestand, Lauf.Lesen);

    /// <summary>Es bleibt die Reise, die am weitesten ist: wer nebenbei einen frueheren Abschnitt noch einmal spielt, verliert seine Teile nicht.</summary>
    private void ReiseMerken(Lauf lauf)
    {
        if (ReiseLesen() is not { } alt || alt.Nummer <= lauf.Nummer)
        {
            Ablegen(Reisestand, lauf);
        }
    }

    /// <summary>Je Mission und Stufe; die erste Mission behaelt ihre alten Namen, damit schon erreichte Bestwerte bleiben.</summary>
    private string BestwertName(int mission, bool ruhig) => (mission == 0 ? "" : _missionen[mission].Datei + "_") + (ruhig ? "ruhig" : "normal");

    private bool Geschafft(int mission)
    {
        var alle = BestwerteLesen();
        return alle.ContainsKey(BestwertName(mission, true)) || alle.ContainsKey(BestwertName(mission, false));
    }

    /// <summary>Bis zu diesem Abschnitt darf man auf der Seekarte waehlen: einer weiter als der letzte geschaffte.</summary>
    private int Erreicht() => Math.Max(ReiseLesen()?.Nummer ?? 1, Enumerable.Range(0, _missionen.Count).Where(Geschafft).Select(i => _missionen[i].Abschnitt.Nummer + 1).DefaultIfEmpty(1).Max());

    /// <summary>true = neuer Bestwert.</summary>
    private bool BestwertMerken(string name, int punkte)
    {
        var alle = BestwerteLesen();
        if (punkte <= alle.GetValueOrDefault(name))
        {
            return false;
        }
        alle[name] = punkte;
        Ablegen(Bestwerte, alle);
        return true;
    }
}
