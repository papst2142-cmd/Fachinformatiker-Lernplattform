using System.Text.Json;
using Godot;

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
        reihen.Add([new(_texte["zurueck"], Verlassen)]);
        _anzeige.TafelZeigen(_texte["titel"], [_texte["untertitel"]], false, [.. reihen]);
        var weit = _allesOffen ? Reise.Stationen : Erreicht();
        _anzeige.KarteZeigen([.. _missionen.Select(m => m.Abschnitt)], _mission, Geschafft, n => n <= weit, MissionWaehlen);
    }

    /// <summary>Faehrt vom gewaehlten Abschnitt an los, noch ohne Ausbauteile.</summary>
    private void Losfahren(bool ruhig)
    {
        _lauf = new Lauf { Ruhig = ruhig, Nummer = _missionen[_mission].Abschnitt.Nummer, Zufall = Zufallszahl() };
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
        EndlosMerken();
        _etappe = 0;
        MissionWaehlen(_mission);
        StartTafel();
    }

    // ---------- Ausbauteile ----------

    private IReadOnlyList<Ausbauteil> Eingebaut => _ausbau.Zu(_lauf.Teile);

    private string EingebautText => string.Format(_texte["eingebaut"], string.Join(", ", Eingebaut.Select(t => t.Name)));

    /// <summary>Eins von drei Teilen, danach geht es sofort weiter.</summary>
    private void TeilWaehlen()
    {
        var voraus = _missionen.Select(m => m.Abschnitt).Where(a => _etappe > 0 || a.Nummer >= _lauf.Nummer);
        var angebot = _ausbau.Angebot(_lauf.Teile, voraus, _etappe > 0 ? unchecked((_lauf.Zufall * 31) + _etappe) : _lauf.Wuerfel);
        List<string> zeilen = _etappe > 0 ? [string.Format(_texte["punkte"], _mit!.Value.Punkte)] : [string.Format(_texte["als_naechstes"], _lauf.Nummer, Station(_lauf.Nummer).Name)];
        if (_lauf.Teile.Count > 0)
        {
            zeilen.Add(EingebautText);
        }
        if (angebot.Count > 0)
        {
            zeilen.Add(_texte["teil_frage"]);
        }
        Tafelknopf[][] knoepfe = angebot.Count == 0 ? [[new(_texte["weiter"], () => Weiterfahren(null))]] : [.. angebot.Select(t => new Tafelknopf[] { new(t.Name, () => Weiterfahren(t), t.Text) })];
        _anzeige.TafelZeigen(_etappe > 0 ? string.Format(_texte["etappe_geschafft"], _etappe) : _texte["teil_titel"], zeilen, false, knoepfe);
    }

    private void Weiterfahren(Ausbauteil? teil)
    {
        var vorher = _ausbau.Werte(Eingebaut).Balken;
        _lauf = teil is null ? _lauf with { Waehlen = false } : _lauf.Mit(teil);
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

    private bool EndlosOffen => _allesOffen || _missionen.Select((m, i) => (m.Abschnitt.Nummer, i)).Any(m => m.Nummer == Reise.Stationen && Geschafft(m.i));

    private void EndlosBeginnen()
    {
        (_etappe, _mit) = (1, null);
        _lauf = new Lauf { Ruhig = true, Zufall = Zufallszahl() };
        EtappeStarten();
    }

    private void EtappeStarten()
    {
        WeltBauen(Reise.Etappe([.. _missionen.Select(m => m.Abschnitt)], _etappe, _lauf.Zufall));
        Neu(true);
    }

    /// <summary>Punkte der Endlosfahrt zaehlen auch, wenn man sie mittendrin verlaesst.</summary>
    private bool EndlosMerken() => _etappe > 0 && _regeln is { Zeit: > 0 } r && BestwertMerken(Endlos, r.Punkte);

    // ---------- Pause ----------

    private void PauseTafel(string grund)
    {
        List<string> zeilen = grund.Length > 0 ? [grund] : [];
        if (_lauf.Teile.Count > 0)
        {
            zeilen.Add(EingebautText);
        }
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
            _anzeige.TafelZeigen(_texte["verloren"], [string.Format(_texte["punkte"], r.Punkte), _texte["verloren_text"]], false, [wieder], [karte], [halle]);
            return;
        }
        var neu = BestwertMerken(BestwertName(_mission, r.Ruhig), r.Punkte);
        List<string> zeilen = [string.Format(_texte["punkte"], r.Punkte), neu ? _texte["bestwert_neu"] : string.Format(_texte["bestwert"], BestwerteLesen().GetValueOrDefault(BestwertName(_mission, r.Ruhig))), _texte[r.Abschnitt.Wissen]];
        if (r.Abschnitt.Erfolg.Length > 0)
        {
            Erfolg(r.Abschnitt.Erfolg);
        }
        if (Enumerable.Range(1, Reise.Stationen).All(n => Enumerable.Range(0, _missionen.Count).Any(i => _missionen[i].Abschnitt.Nummer == n && Geschafft(i))))
        {
            Erfolg("arkade_lichtleiter_signal_angekommen");
        }
        if (r.Abschnitt.Nummer == Reise.Stationen)
        {
            Ablegen<Lauf>(Reisestand, null);
            zeilen.Add(_texte["endlos_offen"]);
            _anzeige.TafelZeigen(_texte["angekommen"], zeilen, false, [new(_texte["endlos"], EndlosBeginnen)], [wieder, karte], [halle]);
            return;
        }
        var naechster = _lauf with { Nummer = r.Abschnitt.Nummer + 1, Waehlen = true };
        ReiseMerken(naechster);
        _anzeige.TafelZeigen(_texte["geschafft"], zeilen, false, [new(string.Format(_texte["weiter_nach"], naechster.Nummer, Station(naechster.Nummer).Name), () => Fortsetzen(naechster))], [wieder, karte], [halle]);
    }

    private void EtappeZuEnde(Regeln r)
    {
        if (r.Ausgang == Ausgang.Geschafft)
        {
            _mit = (r.Balken, r.Punkte);
            TeilWaehlen();
            return;
        }
        var neu = EndlosMerken();
        _anzeige.TafelZeigen(_texte["endlos_ende"],
            [string.Format(_texte["etappen"], _etappe - 1), string.Format(_texte["punkte"], r.Punkte), neu ? _texte["bestwert_neu"] : string.Format(_texte["bestwert"], BestwerteLesen().GetValueOrDefault(Endlos))], false,
            [new(_texte["nochmal"], EndlosBeginnen)], [new(_texte["seekarte"], ZurStarttafel)], [new(_texte["zurueck"], Verlassen)]);
    }

    // ---------- Schluss an der Kueste ----------

    private void KuesteZeigen()
    {
        RemoveChild(_welt);
        _anzeige.Visible = false;
        _kueste = new Kueste();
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
