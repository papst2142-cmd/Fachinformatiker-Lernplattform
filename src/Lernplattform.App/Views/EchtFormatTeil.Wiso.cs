using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Pruefung.Wiso2026;
using Lernplattform.Core.Texte;
using Lernplattform.Design;
using Lernplattform.Programm;

namespace Lernplattform.Views;

/// <summary>
/// Pruefung 2026 (Zusammenbau Thread L mit L-D): WiSo im Format 2026 im Pruefungsteil. Einzeln (Zeile „Prüfung“ unter WiSo)
/// oder als dritter Teil von „Ganze AP2 am Stück“. Ansicht <see cref="Wiso2026Teil"/> (L-D, Bild-OK Nico L-12), Ablauf
/// <see cref="Wiso2026Ablauf"/>: Uhr 60 min ohne Pause, jede Eingabe festgehalten, Abgabe bucht EINE Zeile unter echt_wiso,
/// danach die Auswertung (einzeln) bzw. weiter „am Stück“.
/// </summary>
public sealed partial class EchtFormatTeil
{
    private readonly Wiso2026Ablage _wiso = new(() => Zustand.Einstellungen.Laden(), Zustand.Aendere);
    private readonly DispatcherTimer _wisoTakt = new() { Interval = TimeSpan.FromSeconds(1) };
    private Wiso2026Teil? _wisoTeil;
    private WisoSatz? _wisoSatz;
    private JsonObject? _wisoStand;
    private bool _wisoAbgeben;
    private bool _wisoTaktAngemeldet;

    /// <summary>Laeuft eine WiSo-Pruefung 2026 (gespeichert)?</summary>
    private bool WisoLaeuft => _wiso.Laden() is not null;

    /// <summary>Einzeln aus dem Pruefungsteil WiSo: naechster Satz nach Rueckfrage.</summary>
    internal async Task WisoEinzelnAsync()
    {
        if (_andereLaeuft() || _pruefung.Laeuft || _amStueck.Laden() is not null)
        {
            await Dialog.Zeigen(KartenTexte.HinweisTitel, EchtTexte.AndereLaeuft, Dialog.Ok);
            return;
        }
        if (WisoLaeuft)
        {
            WisoZeigen();
            return;
        }
        if (Wiso2026Ablauf.NaechsterSatz(Zustand.WisoSaetze, Gesamtstand.Verlauf(Zustand.Lernstand)) is not { } satz)
        {
            await Dialog.Zeigen(KartenTexte.HinweisTitel, EchtTexte.WisoOhneSatz, Dialog.Ok);
            return;
        }
        if (await Dialog.Zeigen(PruefungTexte.StartTitel, Beschriftungen.Einsetzen(EchtTexte.WisoFrage, satz.Firma, WisoLader.Minuten),
                TrainerTexte.Ja, TrainerTexte.Nein) != 0 || _andereLaeuft() || _pruefung.Laeuft || WisoLaeuft)
        {
            return;
        }
        _amStueckFertig = null;
        await WisoNeuAsync(satz, amStueck: false);
    }

    /// <summary>K3: dritter Teil „am Stück“ (ohne eigene Rueckfrage, die kam beim Start von „am Stück“).</summary>
    private async Task<bool> WisoAmStueckAsync()
    {
        if (WisoLaeuft)
        {
            WisoZeigen();
            return true;
        }
        if (Wiso2026Ablauf.NaechsterSatz(Zustand.WisoSaetze, Gesamtstand.Verlauf(Zustand.Lernstand)) is not { } satz)
        {
            return false;
        }
        await WisoNeuAsync(satz, amStueck: true);
        return true;
    }

    private async Task WisoNeuAsync(WisoSatz satz, bool amStueck)
    {
        if (!_wiso.Speichern(Wiso2026Ablauf.Neu(satz, DateTimeOffset.Now, amStueck)))
        {
            await Dialog.Zeigen(Optionen.SpeichernFehlgeschlagenTitel, Optionen.SpeichernFehlgeschlagen, Dialog.Ok);
            return;
        }
        WisoZeigen();
    }

    /// <summary>Gespeicherten WiSo-Lauf zeigen (auch nach Neustart); false = keiner oder Satz fehlt (dann entfernt).</summary>
    private bool WisoZeigen()
    {
        if (_wiso.Laden() is not { } stand)
        {
            return false;
        }
        if (Zustand.WisoSaetze.FirstOrDefault(s => s.Kennung == Wiso2026Ablauf.SatzKennung(stand)) is not { } satz)
        {
            _wiso.Loeschen();
            _ = Dialog.Zeigen(KartenTexte.HinweisTitel, EchtTexte.SatzEntfernt, Dialog.Ok);
            return false;
        }
        _leeren();
        Aktiv = true;
        _wisoStand = stand;
        _wisoSatz = satz;
        var teil = _wisoTeil = new Wiso2026Teil(_koerper, satz, Wiso2026Ablauf.Bogen(satz, stand), Zustand.Sicht);
        teil.Uhr = Wiso2026Ablauf.UhrText(Wiso2026Ablauf.Rest(stand, DateTimeOffset.Now));
        teil.Geaendert += bogen =>
        {
            if (_wisoStand is { } s && ReferenceEquals(teil, _wisoTeil))
            {
                Wiso2026Ablauf.Festhalten(s, bogen);
                _wiso.Speichern(s);
            }
        };
        teil.Abgegeben += bogen =>
        {
            if (_wisoStand is { } s && ReferenceEquals(teil, _wisoTeil))
            {
                Wiso2026Ablauf.Festhalten(s, bogen);
            }
            _ = WisoAbgebenAsync(auto: false);
        };
        teil.Abgebrochen += () => _ = WisoAbbrechenAsync();
        teil.Zeigen(Wiso2026Teil.ReiterHinweise, 1);
        if (!_wisoTaktAngemeldet)
        {
            _wisoTaktAngemeldet = true;
            _wisoTakt.Tick += (_, _) => WisoTicken();
        }
        _wisoTakt.Start();
        return true;
    }

    private void WisoTicken()
    {
        if (_wisoStand is not { } stand || _wisoTeil is not { } teil)
        {
            _wisoTakt.Stop();
            return;
        }
        var rest = Wiso2026Ablauf.Rest(stand, DateTimeOffset.Now);
        teil.UhrZeigen(Wiso2026Ablauf.UhrText(rest));
        if (rest <= 0)
        {
            _ = WisoAbgebenAsync(auto: true);
        }
    }

    private async Task WisoAbgebenAsync(bool auto)
    {
        if (_wisoAbgeben || _wisoStand is not { } stand || _wisoSatz is not { } satz || _wisoTeil is not { } teil)
        {
            return;
        }
        _wisoAbgeben = true;
        try
        {
            if (!auto && await Dialog.Zeigen(PruefungTexte.AbgebenTitel, PruefungTexte.AbgebenFrage, TrainerTexte.Ja, TrainerTexte.Nein) != 0
                && Wiso2026Ablauf.Rest(stand, DateTimeOffset.Now) > 0)
            {
                return;
            }
            if (!ReferenceEquals(stand, _wisoStand))
            {
                return;
            }
            auto = auto || Wiso2026Ablauf.Rest(stand, DateTimeOffset.Now) <= 0;
            _wisoTakt.Stop();
            if (!Wiso2026Ablauf.Buchen(Zustand.Schreiber, satz, stand, DateTimeOffset.Now))
            {
                // nichts gebucht: der Lauf bleibt stehen, ein neuer Versuch bucht nicht doppelt (Kennung)
                await Dialog.Zeigen(KartenTexte.HinweisTitel, TrainerTexte.NichtGespeichert, Dialog.Ok);
                _wisoTakt.Start();
                return;
            }
            _wiso.Loeschen();
            _wisoStand = null;
            if (auto)
            {
                await Dialog.Zeigen(PruefungTexte.ZeitTitel, EchtTexte.WisoZeitUm, Dialog.Ok);
            }
            if (Wiso2026Ablauf.AmStueck(stand))
            {
                _wisoTeil = null;
                AmStueckWisoMerken(satz, stand, DateTimeOffset.Now);      // K4: Ergebnis fuer die Karte
                await AmStueckTeilAbgegebenAsync(new JsonObject
                {
                    ["art"] = WisoLader.Art,
                    ["satz"] = satz.Kennung,
                    ["dauer"] = Math.Min(WisoLader.Minuten * 60L, Wiso2026Ablauf.Vergangen(stand, DateTimeOffset.Now)),
                });
                return;
            }
            // einzeln: Auswertung des Loesungsbogens (vom Programm), darunter zurueck
            teil.Bewertet = true;
            teil.Zeigen(Wiso2026Teil.ReiterBogen, 1);
            var zurueck = LernTeile.Knopf(EchtTexte.WisoZurueck, false);
            zurueck.HorizontalAlignment = HorizontalAlignment.Left;
            zurueck.Click += (_, _) => WisoBeenden();
            _koerper.Children.Add(zurueck);
        }
        finally
        {
            _wisoAbgeben = false;
        }
    }

    private async Task WisoAbbrechenAsync()
    {
        var stand = _wisoStand;
        if (stand is null || await Dialog.Zeigen(PruefungTexte.AbbrechenTitel, PruefungTexte.AbbrechenFrage, TrainerTexte.Ja, TrainerTexte.Nein) != 0
            || !ReferenceEquals(stand, _wisoStand))
        {
            return;
        }
        _wisoTakt.Stop();
        _wiso.Loeschen();
        if (Wiso2026Ablauf.AmStueck(stand))
        {
            _amStueck.Loeschen();       // wie Bereich 1 und 2: Abbrechen beendet „am Stück“ ganz
        }
        WisoBeenden();
    }

    private void WisoBeenden()
    {
        _wisoTakt.Stop();
        _wisoStand = null;
        _wisoSatz = null;
        _wisoTeil = null;
        Aktiv = false;
        _zurAuswahl();
    }

    /// <summary>Vom Koerper geleert oder verborgen: Uhr los (der Lauf bleibt gespeichert).</summary>
    private void WisoGeleert()
    {
        _wisoTakt.Stop();
        _wisoTeil = null;
        _wisoStand = null;
        _wisoSatz = null;
    }
}
