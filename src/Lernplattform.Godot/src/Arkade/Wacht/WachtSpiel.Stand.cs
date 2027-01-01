using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Spielstand (Nico 28.12.2026): beim naechsten Start dort weiterspielen, wo man war, und jeden schon erreichten Dungeon waehlen. Gespeichert wird bei
/// jeder Tuer, in der Pause und beim Verlassen; „Befreien“ stellt den Helden an eine sichere Stelle des Raums.
/// </summary>
public sealed partial class WachtSpiel
{
    private WachtSpielstand _stand = WachtSpielstand.Leer;
    private WachtStaerkung _dauerhaft = new(0, 0, 0);
    private int _eingang;

    /// <summary>Hat der Mensch schon losgespielt? Vorher steht nur das Bild hinter der Starttafel, das ist kein Lauf.</summary>
    private bool _begonnen;

    /// <summary>Proben lassen den Stand des Menschen in Ruhe (nur die Standprobe prueft ihn und nimmt dafuer eine eigene Datei).</summary>
    private static bool StandErlaubt => !Angaben.Any(a => a.StartsWith("--wacht-", System.StringComparison.Ordinal)) || Hat("--wacht-standprobe");

    /// <summary>Den Lauf festhalten; false, wenn gerade keiner laeuft (gefallen, gewonnen, noch nicht begonnen).</summary>
    private bool StandMerken(bool anfang)
    {
        if (!StandErlaubt || !_begonnen || _ende || _vorbei || _stand.Fremd) { return false; }
        var geraeumt = _geraeumt.ToHashSet();
        if (_welt.Gegner.Count == 0) { geraeumt.Add(_raumNr); }
        var (leben, seelen, besiegt, boss) = _welt.Stand;
        return Sichern(_stand.Mit(new WachtLaufstand(_startzahl, _dungeon.Abschnitt, _dungeon.Nummer, _raumNr, _eingang, [.. geraeumt], [.. _besucht], new Dictionary<int, int>(_uebrig),
            _erledigt.ToDictionary(e => e.Key, e => e.Value.ToArray()), _dungeonZeit, leben, seelen, besiegt, _besitz.Merken(), [.. _geschichte.Gelesen], boss), anfang));
    }

    private bool Sichern(WachtSpielstand stand)
    {
        _stand = stand;
        // auch die Uhr des Durchlaufs, sonst passte sie nach dem naechsten Start nicht zum Stand
        BestenSichern();
        // erst daneben schreiben, dann tauschen: bricht es ab, bleibt der alte Stand heil
        var ziel = Kontext.Speicherort + "stand.json";
        using (var f = Godot.FileAccess.Open(ziel + ".neu", Godot.FileAccess.ModeFlags.Write))
        {
            if (f is null || !f.StoreString(stand.Schreiben())) { Kontext.Protokoll?.Invoke("Spielstand nicht gespeichert"); return false; }
        }
        return DirAccess.RenameAbsolute(ziel + ".neu", ziel) == Error.Ok;
    }

    /// <summary>Alle dreissig geschafft: es gibt nichts weiterzuspielen, waehlen kann man jeden.</summary>
    private void StandVorbei() { if (StandErlaubt && _begonnen && !_stand.Fremd) { Sichern(_stand with { Jetzt = null }); } }

    /// <summary>Einen gespeicherten Lauf aufnehmen; passt der Raum nicht mehr (anderes Spiel gebaut), beginnt der Dungeon von vorn.</summary>
    private void Aufnehmen(WachtLaufstand s)
    {
        _startzahl = s.Startzahl;
        _besitz = WachtBesitz.Aus(s.Besitz, _dauerhaft);
        _geschichte.Setzen(s.Gelesen);
        DungeonBeginnen(s.Abschnitt, s.Nummer);
        if (s.Raum >= 0 && s.Raum < _dungeon.Raeume.Count && s.Eingang >= 0 && s.Eingang < _dungeon.Raeume[s.Raum].Tueren.Count)
        {
            _geraeumt.UnionWith(s.Geraeumt);
            _besucht.Clear();
            _besucht.UnionWith(s.Besucht.Where(r => r < _dungeon.Raeume.Count));
            foreach (var (r, n) in s.Uebrig) { _uebrig[r] = n; }
            foreach (var (r, was) in s.Erledigt) { _erledigt[r] = [.. was]; }
            RaumBetreten(s.Raum, s.Eingang);
        }
        _dungeonZeit = s.Sekunden;
        _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl + _raumNr, OhneGegner || _geraeumt.Contains(_raumNr), new(s.Leben, s.Seelen, s.Besiegt, s.BossLeben), _dungeon.Schwierigkeit, _besitz, Erledigt());
        (_rest, _nachEnde, _ende, _vorbei, _begonnen, _klickOrt, _geschafft) = (0, 0, false, false, true, null, null);
        BildNeu();
        _anzeige.Runde(_welt);
        LageZeigen();
    }

    private void Weiterspielen()
    {
        Aufnehmen(_stand.Jetzt!);
        // die Uhr des angefangenen Durchlaufs, wie sie beim Speichern stand
        _besten = ArkadeBestenTafel.Laden(Kontext);
        Starttafel();
    }

    /// <summary>Ein erreichter Dungeon von vorn, so wie man ihn zuletzt betreten hat.</summary>
    private void Waehlen(string schluessel)
    {
        VersuchZaehlen();
        _besten = _zeiten.Gewaehlt(_besten, schluessel);
        Aufnehmen(_stand.Anfaenge[schluessel]);
        StandMerken(false);
        Spielen();
    }

    /// <summary>Gefallen: denselben Dungeon noch einmal, mit dem Stand vom Betreten. Der Durchlauf geht weiter, die verlorene Zeit zaehlt mit.</summary>
    private void NochEinmal()
    {
        Aufnehmen(_stand.Anfaenge[WachtZeiten.Schluessel(_dungeon.Abschnitt, _dungeon.Nummer)]);
        StandMerken(false);
        Spielen();
    }

    private void Befreien()
    {
        _welt.Befreien();
        _bild.Merken();
        Spielen();
    }

    private string Wo(WachtLaufstand s) => s.Raum < 0 ? Dungeonname(s.Schluessel) : string.Format(CultureInfo.InvariantCulture, T("stand_raum"), Dungeonname(s.Schluessel), s.Besucht.Length);

    private void Weitertafel()
    {
        var j = _stand.Jetzt;
        _tafel.Liste(T("tafel"), j is null ? T("stand_fertig") : Wo(j), [.. j is null ? [] : new (string, System.Action)[] { (T("weiterspielen"), Weiterspielen) },
            (T("waehlen"), () => Dungeonwahl(Weitertafel)), (T("neu"), Starttafel), .. Ausgang is { } raus ? [raus] : System.Array.Empty<(string, System.Action)>()]);
    }

    private void Dungeonwahl(System.Action zurueck) => _tafel.Dungeonwahl(T("waehlen"), T("waehlen_text"),
        [.. WachtGenerator.Abschnitte.Select((a, i) => (a, (IReadOnlyList<string>)[.. Enumerable.Range(1, 10).Select(n => WachtZeiten.Schluessel(i, n))]))],
        k => _stand.Erreicht(k), Waehlen, T("zurueck"), zurueck);

    private void GefallenTafel()
    {
        var k = WachtZeiten.Schluessel(_dungeon.Abschnitt, _dungeon.Nummer);
        // wer jetzt schliesst, faengt beim naechsten Start diesen Dungeon wieder an
        var da = StandErlaubt && _stand.Anfaenge.TryGetValue(k, out _);
        if (da) { Sichern(_stand with { Jetzt = _stand.Anfaenge[k] }); }
        _tafel.Ende(T("gefallen"), string.Format(CultureInfo.InvariantCulture, T("besiegt"), _welt.Besiegt),
            [.. da ? [(string.Format(CultureInfo.InvariantCulture, T("dungeon_nochmal"), Dungeonname(k)), NochEinmal)] : System.Array.Empty<(string, System.Action)>(), (T("neu"), Neu), (T("verlassen"), Verlassen)]);
    }
}
