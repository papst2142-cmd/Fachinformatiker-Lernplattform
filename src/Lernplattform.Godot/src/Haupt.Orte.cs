using System.Diagnostics;
using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotEngine;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L2, Sammelliste 596): die Stadt zeigt die freigespielten Orte und Modellteile des
/// Spielstands wie das alte Spiel der App (<see cref="StadtOrte"/>). Die Stadt kommt beim Start wie bisher (Zwischenspeicher: die
/// zuletzt gezeigte Stadt mit Orten, sonst die des neuen Stands); sobald der Spielstand offen ist und bei jeder neuen Szene des Kerns
/// vergleicht das Spiel die Kennungen. Weichen sie ab, rechnet es die Stadt mit einer Kopie des Spielstands im Hintergrund (oder liest
/// sie aus dem Zwischenspeicher) und tauscht sie draussen ohne Ladebild (<see cref="StadtBild.StadtTauschen"/>). Nie in Bilderprobe
/// und Messlauf (feste Stadt), nie in Paket-Staedten (Luecke L7). Gegenprobe <c>--orte-alt</c> (wie bis A 1.65.0: nie ein Tausch).
/// </summary>
public partial class Haupt
{
    /// <summary>Kennung der gezeigten Stadt (null = Stadt eines neuen Spielstands).</summary>
    private string? _orteGezeigt;

    /// <summary>Kennung eines neuen Spielstands (einmal gerechnet).</summary>
    private string? _orteNeu;

    /// <summary>Szene und Ort (drinnen/draussen) des Kerns beim letzten Vergleich.</summary>
    private (StadtSzene? Szene, StadtSzene? Draussen, bool Innen)? _orteGeprueft;

    private Task<Stadtdaten>? _orteRechnen;
    private string? _orteZiel;
    private bool _orteFehler;
    private long _orteAb;

    /// <summary>Eingaben des Stadt-Schluessels aus <see cref="Laden"/> (Schalter, Fest, Jahreszeit), Grund-Schluessel und Speicherort.</summary>
    private (string[] Teile, string Grund, string? Speicher, bool Schere, bool Stellen, string? Fest, Jahreszeit Jahreszeit)? _stadtEingaben;

    private bool OrteAus => BilderprobeAn || Arg("--messlauf") || Arg("--orte-alt");

    /// <summary>Beim Start: die zuletzt gezeigte Stadt mit Orten, wenn sie zum Grund-Schluessel passt (laeuft im Hintergrund).</summary>
    private Stadtdaten? OrteZuletzt(string speicher, (string Schluessel, string Kennung)? zuletzt)
    {
        if (zuletzt is not { } z || StadtSpeicher.Lesen(speicher, z.Schluessel) is not { } d)
        {
            return null;
        }
        _orteGezeigt = z.Kennung;
        GD.Print($"ORTE Stadt des letzten Spielstands aus dem Zwischenspeicher (Kennung {z.Kennung}, Schluessel {z.Schluessel})");
        return d;
    }

    /// <summary>Je Bild: Kennungen vergleichen, im Hintergrund rechnen, draussen tauschen.</summary>
    private void OrteTakt()
    {
        if (_d is null || _vorwaermen >= 0 || _orteFehler || OrteAus || _stadtEingaben is not { } e || _kern?.Spiel is not { } spiel
            || spiel.Stadt.Vorsatz is not null)
        {
            return;
        }
        if (_orteRechnen is { } t)
        {
            if (!t.IsCompleted || spiel.ImInnenraum)
            {
                return;
            }
            _orteRechnen = null;
            if (!t.IsCompletedSuccessfully)
            {
                _orteFehler = true;
                var f = t.Exception?.GetBaseException();
                GD.PrintErr("ORTE_FEHLER " + f);
                Fehler.Melden("Stadt mit Orten rechnen: " + f);
                return;
            }
            var uhr = Stopwatch.StartNew();
            StadtTauschen(t.Result);
            _orteGezeigt = _orteZiel;
            GD.Print(string.Create(CultureInfo.InvariantCulture,
                $"ORTE_TAUSCH Kennung {_orteZiel ?? "neuer Stand"}: gerechnet in {Stopwatch.GetElapsedTime(_orteAb).TotalMilliseconds:0} ms, getauscht in {uhr.Elapsed.TotalMilliseconds:0} ms (Tausch {_getauscht})"));
            _orteGeprueft = null;
        }
        var jetzt = (spiel.Szene, spiel.SzeneDraussen, spiel.ImInnenraum);
        if (_orteGeprueft == jetzt)
        {
            return;
        }
        _orteGeprueft = jetzt;
        _orteNeu ??= StadtOrte.Kennung(spiel.Stadt, StadtOrte.NeuerStand(spiel.Stadt));
        var stand = spiel.Ablauf.Stand;
        var soll = StadtOrte.Kennung(spiel.Stadt, stand);
        var schritt = StadtOrte.Pruefen(_orteGezeigt ?? _orteNeu, soll, _orteNeu);
        if (schritt == StadtOrte.Schritt.Passt)
        {
            return;
        }
        var kopie = schritt == StadtOrte.Schritt.MitOrten ? stand.Kopie() : null;
        var schluessel = kopie is null ? e.Grund
            : StadtSpeicher.Schluessel(StadtRechnen.Rechner, [.. e.Teile, .. StadtOrte.SchluesselTeile(soll, StadtOrte.Spieltag(spiel.Stadt, stand))]);
        _orteZiel = kopie is null ? null : soll;
        _orteAb = Stopwatch.GetTimestamp();
        GD.Print($"ORTE andere Orte im Spielstand: gezeigt {_orteGezeigt ?? "neuer Stand"}, Spielstand {soll} ({schritt}), Schluessel {schluessel}");
        var kennung = soll;
        _orteRechnen = Task.Run(() =>
        {
            if (e.Speicher is { } sp && StadtSpeicher.Lesen(sp, schluessel) is { } fertig)
            {
                try
                {
                    StadtSpeicher.ZuletztSchreiben(sp, e.Grund, schluessel, kennung);
                }
                catch (Exception f) when (f is IOException or UnauthorizedAccessException)
                {
                    GD.PrintErr("STADT_SPEICHER_FEHLER " + f.Message);
                }
                return fertig;
            }
            var neu = StadtRechnen.Rechnen(Quelle.Lesen, null, e.Schere, e.Stellen, e.Fest, e.Jahreszeit, stand: kopie);
            if (e.Speicher is { } speicher)
            {
                try
                {
                    // beide nebeneinander: die Stadt des neuen Stands (Grund) und die mit den Orten des Spielers
                    StadtSpeicher.Schreiben(speicher, schluessel, neu, e.Grund);
                    StadtSpeicher.ZuletztSchreiben(speicher, e.Grund, schluessel, kennung);
                }
                catch (Exception f) when (f is IOException or UnauthorizedAccessException)
                {
                    GD.PrintErr("STADT_SPEICHER_FEHLER " + f.Message);
                }
            }
            return neu;
        });
    }

    /// <summary>Vor dem Tausch: Zwischenwerte der Durchsicht zur alten Stadt weg (ihre Netze und Materialien gibt es dann nicht mehr).</summary>
    private protected override void VorDemTausch()
    {
        _netzeJeHaus = null;
        _durchKasten.Clear();   // A 1.67.0 (GU-45a): Kaesten gehoeren zu den alten Netzen
        _durchJetzt.Clear();
        _durchGesetzt.Clear();
        _durchVorher.Clear();
        _durchJeQuelle.Clear();
        (_durchTeile, _durchDreiecke) = (0, 0);
    }

    /// <summary>Nach dem Tausch: Ampellichter der neuen Netze suchen, Werte der Kamera neu auf alle Materialien.</summary>
    private protected override void NachDemTausch()
    {
        if (_ampelKnoten.Length > 0)
        {
            AmpelKnotenSuchen();
        }
        _augeGesetzt = false;
    }
}
