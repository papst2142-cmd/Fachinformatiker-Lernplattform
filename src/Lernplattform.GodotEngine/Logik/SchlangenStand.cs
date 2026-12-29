using System.Globalization;

namespace Lernplattform.GodotEngine;

/// <summary>
/// A 1.67.7 (Weisung GU-45bj Frage 2a, Meldung GU-91): Stand der Schlange niedrigen Vorrangs der Godot-Hilfsarbeiter fuer die Ende-Probe.
/// Godot 4.8 haengt beim Beenden nur, wenn dort noch Auftraege stehen (Meldung GU-90); ob das beim Fenster-X so war, hing bisher vom
/// Tempo des Rechners ab (lokal 0 von 3 Gegenproben getroffen). Darum misst das Spiel, nur mit dem Schalter
/// <see cref="GodotEnde.SchlangeMessenSchalter"/>, wie lange ein eigener leerer Auftrag niedrigen Vorrangs wartet: immer genau einer
/// steht an, der naechste erst nach dem Ende des vorigen. Wartet er mindestens <see cref="VollAbMs"/>, ist die Schlange "voll" (ein
/// fremder Auftrag belegt den einen Platz niedrigen Vorrangs so lange). Zeilen nur beim Wechsel: <c>SCHLANGE voll ...</c> und
/// <c>SCHLANGE leer ...</c>; beim Beenden <see cref="Ende"/>. Reine Logik ohne Godot (Tests <c>GodotSchlangenStandTests</c>).
/// Ohne Schalter laeuft nichts davon (kein Auftrag, keine Zeile): das Spiel bleibt unveraendert.
/// </summary>
public sealed class SchlangenStand
{
    /// <summary>Ab so langer Wartezeit des eigenen Auftrags gilt die Schlange als voll (GU-90: leer 2-7 ms, voll 112-182 ms).</summary>
    public const double VollAbMs = 50;

    /// <summary>So lange nach einem langen Warten (ab <see cref="VollAbMs"/>) gilt sie beim Beenden noch als voll, auch wenn der
    /// naechste eigene Auftrag gerade erst angestellt ist (sonst wuerde ein Beenden genau zwischen zwei Messungen "leer" melden).</summary>
    public const double NachwirkungMs = 200;

    private double? _angestelltMs;
    private bool _voll;
    private double _letzteWartezeitMs = -1;
    private double _letztesEndeMs = double.NegativeInfinity;

    /// <summary>Steht gerade ein eigener Auftrag an (dann wird kein neuer angestellt)?</summary>
    public bool Offen => _angestelltMs is not null;

    /// <summary>Zuletzt gemeldeter Stand (Wechsel-Zeilen).</summary>
    public bool Voll => _voll;

    /// <summary>Ein neuer eigener Auftrag wurde zur Zeit <paramref name="jetztMs"/> angestellt.</summary>
    public void Angestellt(double jetztMs)
    {
        _angestelltMs = jetztMs;
    }

    /// <summary>
    /// Je Bild: <paramref name="erledigtMs"/> ist die Zeit, zu der der Auftrag lief (vom Auftrag selbst notiert), sonst null.
    /// Gibt eine Zeile beim Wechsel voll/leer zurueck, sonst null.
    /// </summary>
    public string? Bild(double jetztMs, double? erledigtMs)
    {
        if (_angestelltMs is not { } seit)
        {
            return null;
        }
        if (erledigtMs is { } fertig)
        {
            var wartete = Math.Max(0, fertig - seit);
            _angestelltMs = null;
            _letzteWartezeitMs = wartete;
            _letztesEndeMs = fertig;
            if (wartete >= VollAbMs && !_voll)
            {
                _voll = true;
                return Zeile("voll", wartete);
            }
            if (wartete < VollAbMs && _voll)
            {
                _voll = false;
                return Zeile("leer", wartete);
            }
            return null;
        }
        var wartet = jetztMs - seit;
        if (wartet >= VollAbMs && !_voll)
        {
            _voll = true;
            return Zeile("voll", wartet);
        }
        return null;
    }

    /// <summary>Stand beim Beenden fuer die Zeile <c>GODOTENDE ...</c>: <c>schlange=voll|leer wartet_ms=...</c>.
    /// <paramref name="erledigtMs"/> wie bei <see cref="Bild"/>: die Zeit, zu der der anstehende eigene Auftrag schon lief, sonst null.
    /// Meldung GU-122 (Lauf 52278882682, Halten-Gegenprobe <c>schlange=voll wartet_ms=62</c> nach <c>SCHLANGE leer</c>, Leeren 7 ms):
    /// das X kommt zwischen zwei Bildern. Der eigene Auftrag des letzten Bildes ist dann meist laengst gelaufen, sein Ergebnis liest aber
    /// erst das naechste Bild. Vorher zaehlte hier "jetzt minus angestellt", also die Dauer eines Bildes (im CI-Lauf ueber 50 ms beim
    /// Vorwaermen), als Wartezeit: die Schlange galt als voll, obwohl sie leer war. Jetzt zaehlt ein gelaufener Auftrag mit seiner echten
    /// Wartezeit; nur ein noch nicht gelaufener zaehlt bis jetzt.</summary>
    public string Ende(double jetztMs, double? erledigtMs = null)
    {
        if (_angestelltMs is { } lief && erledigtMs is { } fertig)
        {
            var w = Math.Max(0, fertig - lief);
            var vollLief = w >= VollAbMs || (_letzteWartezeitMs >= VollAbMs && fertig - _letztesEndeMs <= NachwirkungMs);
            var wertLief = Math.Max(w, vollLief && w < VollAbMs ? _letzteWartezeitMs : 0);
            return string.Create(CultureInfo.InvariantCulture, $"schlange={(vollLief ? "voll" : "leer")} wartet_ms={wertLief:F0}");
        }
        var wartet = _angestelltMs is { } seit ? jetztMs - seit : 0;
        var voll = wartet >= VollAbMs || (_letzteWartezeitMs >= VollAbMs && jetztMs - _letztesEndeMs <= NachwirkungMs);
        var wert = Math.Max(wartet, voll && wartet < VollAbMs ? _letzteWartezeitMs : 0);
        return string.Create(CultureInfo.InvariantCulture, $"schlange={(voll ? "voll" : "leer")} wartet_ms={wert:F0}");
    }

    private static string Zeile(string stand, double ms) =>
        string.Create(CultureInfo.InvariantCulture, $"SCHLANGE {stand} wartet_ms={ms:F0}");
}
