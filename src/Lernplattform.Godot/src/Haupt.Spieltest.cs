using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2 Welle 1 (Kurzplan GP-44 A1/A2, "Spieltests im Godot-Prozess"): <c>--spieltest &lt;ordner&gt;</c> prueft den Spielkern
/// im echten Godot-Prozess (SQLite, Kern, Schlange mit den Bibliotheken des Godot-Pakets): neuer Spielstand mit Figur im leeren
/// Ordner, Weg zu einem Ort je Bild ueber <see cref="SpielAnbindung.Takt"/>, Ende schreibt alles, ein neuer Leser findet Ort und
/// Uhr wieder. Ergebnis als Zeile <c>SPIELTEST OK ...</c> oder <c>SPIELTEST FEHLER ...</c> und Exit-Code 0/1. Nichts davon
/// laeuft aus der App.
/// </summary>
public partial class Haupt
{
    private SpielAnbindung? _test;
    private string _testZiel = "";
    private int _testBilder;

    // Phase 3 Welle 3a (P12-792 Frage 3 = ja): zweiter Teil "Zug faehrt" im echten Spielweg (Kern, Takt, Zeichnen der Teile)
    private bool _testZug;
    private string _testErster = "";
    private int _zugBilder, _zugSichtbar, _zugAuf;
    private double _zugSekunden;
    private float _zugVorneMin = float.MaxValue, _zugVorneMax = float.MinValue;
    private bool _zugGestartet, _zugWarDa;
    private readonly HashSet<int> _zugStellenZu = [];
    private readonly HashSet<int> _zugStellenBlinken = [];

    private string? SpieltestOrdner()
    {
        var a = AlleArgs();
        var i = Array.IndexOf(a, "--spieltest");
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    /// <summary>Beginn nach dem Aufbau der Stadt (Figur anlegen, Weg setzen).</summary>
    private void SpieltestStarten()
    {
        if (SpieltestOrdner() is not { } ordner)
        {
            return;
        }
        try
        {
            Directory.CreateDirectory(ordner);
            var g = SpielGrundlage.Laden(Quelle.Lesen);
            var anlegen = SpielAnbindung.Oeffnen(ordner, "PC", g, Festzeit.Heute, Jahreszeiten.Heute);
            if (anlegen.NurAnsehen != SpielAnbindung.GrundOhneFigur)
            {
                throw new InvalidOperationException("Ordner nicht leer: " + anlegen.NurAnsehen);
            }
            anlegen.Verwaltung.NeuerLauf(1);
            anlegen.Verwaltung.Ablauf!.Profil("Spieltest", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "schwarz" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
            anlegen.Beenden();
            _test = SpielAnbindung.Oeffnen(ordner, "PC", g, Festzeit.Heute, Jahreszeiten.Heute);
            var spiel = _test.Spiel ?? throw new InvalidOperationException("kein Spiel: " + _test.NurAnsehen);
            _testZiel = spiel.Szene.Orte.First(o => o.Id != spiel.Jetzt.Ort && spiel.HatInnenraum(o.Id)).Id;
            GD.Print("SPIELTEST start " + spiel.Jetzt.Ort + " | " + spiel.Kopfzeile + " -> " + _testZiel);
            if (spiel.GeheZu(_testZiel) != StadtGrund.Ok)
            {
                throw new InvalidOperationException("kein Weg nach " + _testZiel);
            }
        }
        catch (Exception f)
        {
            SpieltestEnde("FEHLER " + f.GetType().Name + " " + f.Message);
        }
    }

    /// <summary>Je Bild: der Weg laeuft ueber den Takt wie im Spiel; am Ziel Ende und neu lesen.</summary>
    private void SpieltestSchritt(double dt)
    {
        if (_testZug)
        {
            SpieltestZug(dt);
            return;
        }
        // A 1.64.0 (P12-916): statt Teil 2 die Handy-Probe (Haupt.Handyprobe.cs)
        if (_testHandy)
        {
            HandyprobeSchritt();
            return;
        }
        // A 1.67.10 (GU-45bv Punkt 9): statt Teil 2 die Messung Handy auf und zu (Haupt.Handymessung.cs)
        if (_testHandyMessung)
        {
            HandymessungSchritt();
            return;
        }
        // A 1.67.10 (GU-45bv Punkt 1): statt Teil 2 die Probe "Umschaltung der Anpassung im Bericht" (Haupt.Anpassungprobe.cs)
        if (_testAnpassung)
        {
            AnpassungprobeSchritt();
            return;
        }
        // A 1.67.2 (GU-45an Punkt 4): statt Teil 2 die Eingabe-Probe (Haupt.Eingabeprobe.cs)
        if (_testEingabe)
        {
            EingabeprobeSchritt();
            return;
        }
        if (_test?.Spiel is not { } spiel)
        {
            return;
        }
        _testBilder++;
        if (_test.Takt(Math.Min(dt, 0.1), 0, 0, 0) && _testBilder < 20000)
        {
            return;
        }
        try
        {
            var lage = spiel.Jetzt.Ort + " | " + spiel.Kopfzeile;
            _test.Beenden();
            var neu = SpielAnbindung.Oeffnen(SpieltestOrdner()!, "PC", SpielGrundlage.Laden(Quelle.Lesen), Festzeit.Heute, Jahreszeiten.Heute);
            var lageNeu = neu.Spiel is { } n ? n.Jetzt.Ort + " | " + n.Kopfzeile : "kein Spiel";
            _test = null;
            if (!(spiel.Jetzt.Ort == _testZiel && lage == lageNeu && neu.Schreibfehler == 0))
            {
                SpieltestEnde($"FEHLER Ziel {_testZiel}, vorher '{lage}', neu gelesen '{lageNeu}'");
                return;
            }
            _testErster = $"{lage} nach {_testBilder} Bildern, neu gelesen gleich";
            GD.Print("SPIELTEST Teil 1 OK " + _testErster);
            // Teil 2: der neu gelesene Stand ist das Spiel (wie aus der App), dann faehrt ein Stundenzug
            _kern = neu;
            // A 1.67.2 (GU-45an): neuer Kern = neue Kameraregeln (wie SpielKernNeuOeffnen)
            KameraNeuFuerNeuenKern();
            if (EingabeprobeAn)
            {
                _testEingabe = true;
                return;
            }
            if (HandymessungAn)
            {
                _testHandyMessung = true;
                return;
            }
            if (AnpassungprobeAn)
            {
                _testAnpassung = true;
                return;
            }
            if (HandyprobeAn)
            {
                HandyWischenOhneLoesung = AlleArgs().Contains("--handyprobe-ohne-loesung");
                _testHandy = true;
                return;
            }
            _testZug = true;
        }
        catch (Exception f)
        {
            SpieltestEnde("FEHLER " + f.GetType().Name + " " + f.Message);
        }
    }

    /// <summary>
    /// Teil 2 "Zug faehrt": Stundenzug sofort (<see cref="StadtSpiel.StundenzugJetzt"/>), dann je Bild ueber den echten Weg
    /// (<see cref="BewegtSchritt"/> aus <see cref="SpielHakenTakt"/>) pruefen: der Zug faehrt ganz durch (Front steigt bis hinter das
    /// Gleisende), seine Wagen sind sichtbar, jede Schranke am Zug blinkt und ist ganz zu, danach alle offen; "Bewegtes ms" gemessen.
    /// </summary>
    private void SpieltestZug(double dt)
    {
        if (_kern?.Spiel is not { } spiel || Bewegt is not { } takt)
        {
            if (++_zugBilder > 600)
            {
                SpieltestEnde("FEHLER Zug: kein Takt fuer Bewegtes nach 600 Bildern");
            }
            return;
        }
        if (!_zugGestartet)
        {
            _zugGestartet = true;
            _zugBilder = 0;
            spiel.StundenzugJetzt();
            return;
        }
        _zugBilder++;
        _zugSekunden += dt;
        if (takt.ZugVorne is { } vorne)
        {
            _zugWarDa = true;
            _zugVorneMin = Math.Min(_zugVorneMin, vorne);
            _zugVorneMax = Math.Max(_zugVorneMax, vorne);
            if (_zugWagen.Any(w => w is { Knoten.Visible: true }))
            {
                _zugSichtbar++;
            }
        }
        var stellen = takt.Schranken?.Stellen ?? [];
        for (var i = 0; i < stellen.Count; i++)
        {
            if (stellen[i].Zu >= 1f)
            {
                _zugStellenZu.Add(i);
            }
            if (stellen[i].Warnt)
            {
                _zugStellenBlinken.Add(i);
            }
        }
        var alleOffen = stellen.All(st => st.Offen);
        if (_zugWarDa && takt.ZugVorne is null && alleOffen)
        {
            _zugAuf++;
        }
        if (_zugAuf < 30 && _zugSekunden < 240)
        {
            return;
        }
        var amZug = Enumerable.Range(0, stellen.Count).Where(i => stellen[i].AmZug).ToList();
        var gleis = spiel.Szene.Zug?.GleisLaenge ?? 0;
        var (mitte, p95) = takt.Messwerte();
        var text = string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"Zug faehrt: {_zugBilder} Bilder in {_zugSekunden:0.0} s, Front {_zugVorneMin:0.0} bis {_zugVorneMax:0.0} (Gleis {gleis:0.0}), Wagen sichtbar in {_zugSichtbar} Bildern, Schranken am Zug {amZug.Count} von {stellen.Count}, geblinkt {amZug.Count(_zugStellenBlinken.Contains)}, zu {amZug.Count(_zugStellenZu.Contains)}, danach offen {(alleOffen ? "ja" : "nein")}, Bewegtes Mitte {mitte:0.000} ms, 95 % {p95:0.000} ms");
        var ok = _zugWarDa && _zugVorneMin < 0 && _zugVorneMax > gleis && _zugSichtbar > 0 && amZug.Count > 0
            && amZug.All(_zugStellenZu.Contains) && amZug.All(_zugStellenBlinken.Contains) && alleOffen && takt.Gemessen > 0;
        SpieltestEnde((ok ? "OK " : "FEHLER ") + _testErster + " | " + text);
    }

    private void SpieltestEnde(string text)
    {
        _test = null;
        _testZug = false;
        _testHandy = false;
        _testHandyMessung = false;
        _testAnpassung = false;
        _testEingabe = false;
        GD.Print("SPIELTEST " + text);
        GodotEnde.Beenden(GetTree(), text.StartsWith("OK", StringComparison.Ordinal) ? 0 : 1);
    }
}
