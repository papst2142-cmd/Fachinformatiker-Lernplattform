using System.Security.Cryptography;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Stadtbau.Core;

/// <summary>
/// A 1.52.0 / S 0.79.0 (Weisung P12-689, Werkzeug schneller): das gebackene Licht (<see cref="LichtFuer"/>) rechnet jedes Haus
/// der Stadt neu (mehrere Sekunden seit dem sauberen Hausbau). Die 3D-Ansicht rechnete es bei jedem Oeffnen im Hintergrund,
/// oft mehrmals gleichzeitig fuer denselben Stand (Werkzeug-Start-Test: 21 Rechnungen in 30 s, 11 davon fuer denselben Stand);
/// die Rechnungen nahmen den Kernen die Zeit fuer die gemessenen Schritte. Jetzt rechnet derselbe Stand (gleiche Datei-Bytes,
/// gleiche Spieldaten, gleicher Katalog) das Licht genau einmal; wer zur selben Zeit fragt, wartet auf dieselbe Rechnung.
/// Ergebnis gleich (dieselbe Rechnung derselben Eingaben). Ein neuer Stand baut nur die geaenderten Haeuser neu (eigener
/// Teilbau-Vorrat <see cref="LichtHausVorrat"/>, gleiche Eingaben wie die 3D-Ansicht). Gegenprobe P689L: jedes Mal alles neu rechnen.
/// </summary>
public sealed partial class Projekt
{
    /// <summary>So viele zuletzt gerechnete Staende behaelt der Vorrat (Rueckgaengig und Wiederholen treffen sie).</summary>
    internal const int LichtVorratGroesse = 4;

    /// <summary>Hausnetze des letzten Licht-Baus (nur fuer <see cref="LichtNeu"/>; eigener Vorrat, die Ansicht hat ihren).</summary>
    private static readonly StadtSzene.Vorrat LichtHausVorrat = new();

    private static readonly object LichtSperre = new();
    private static readonly List<(Katalog? Katalog, Spieldaten Daten, string Schluessel, Lazy<Lichtkarte?> Karte)> LichtVorrat = [];

    /// <summary>Nur Tests: wie oft das Licht wirklich gerechnet wurde (nicht aus dem Vorrat).</summary>
    internal static int LichtGerechnet;

    private static Lichtkarte? LichtMitVorrat(StadtFassung stand, Spieldaten daten, Func<Lichtkarte?> rechnen)
    {
        if (Gegenprobe.Ohne("P689L"))
        {
            Interlocked.Increment(ref LichtGerechnet);
            return rechnen();
        }
        string schluessel;
        try
        {
            // das gespeicherte Licht des Stands zaehlt nicht mit (die Rechnung liest es nicht)
            schluessel = Convert.ToHexString(SHA256.HashData((stand.Licht is null ? stand : stand.MitLicht(null)).Schreiben()));
        }
        catch (Exception fehler) when (fehler is InvalidDataException or InvalidCastException or ArgumentException or FormatException)
        {
            Interlocked.Increment(ref LichtGerechnet);
            return rechnen();
        }
        var katalog = Katalog.Aktiv;
        Lazy<Lichtkarte?> karte;
        lock (LichtSperre)
        {
            var i = LichtVorrat.FindIndex(e => ReferenceEquals(e.Katalog, katalog) && ReferenceEquals(e.Daten, daten) && e.Schluessel == schluessel);
            if (i >= 0)
            {
                var treffer = LichtVorrat[i];
                LichtVorrat.RemoveAt(i);
                LichtVorrat.Add(treffer);
                karte = treffer.Karte;
            }
            else
            {
                karte = new Lazy<Lichtkarte?>(() =>
                {
                    Interlocked.Increment(ref LichtGerechnet);
                    return rechnen();
                }, LazyThreadSafetyMode.ExecutionAndPublication);
                LichtVorrat.Add((katalog, daten, schluessel, karte));
                if (LichtVorrat.Count > LichtVorratGroesse)
                {
                    LichtVorrat.RemoveAt(0);
                }
            }
        }
        try
        {
            return karte.Value;
        }
        catch
        {
            // ein Fehler bleibt nicht im Vorrat (der naechste Aufruf rechnet neu und meldet ihn wie bisher)
            lock (LichtSperre)
            {
                LichtVorrat.RemoveAll(e => ReferenceEquals(e.Karte, karte));
            }
            throw;
        }
    }
}
