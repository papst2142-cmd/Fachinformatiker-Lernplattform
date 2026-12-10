using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 3 Welle 3a T2 (Teil P3-B, Plan P3 Abschnitt 1 "Bus", Leitlinie "Godot = altes Spiel 1:1"): die Busse der Linie fahren
/// sichtbar, halten an den Haltestellen und fahren die Figur. Rechnen tun Engine und Kern im festen Takt (<see cref="BewegtTakt"/>:
/// <see cref="Verkehr.Weiter"/>, <see cref="StadtSpiel.MitfahrtTakt"/>); hier werden nur die Lagen aus <see cref="BusAnsicht"/>
/// gezeichnet: je Bus das Modell <see cref="Buslinie.Modell"/> (nah) bzw. die Fernform wie die App (ab dem Kameraabstand der
/// Grafikstufe), je ein MultiMesh. Mitfahrt (Einsteigen, Aussteigen) laeuft ueber die Knoepfe des Kerns wie in der App; sitzt die
/// Figur im Bus oder faehrt sie mit "Mit dem Bus" im Zeitraffer, wird sie nicht gezeichnet, die Kamera folgt ihr und damit dem Bus.
/// Drinnen ist kein Bus zu sehen; an Festabenden hat der Verkehr des Festsatzes (Teil P3-V, <see cref="BewegtTakt.VerkehrSetzen"/>) keinen Bus,
/// wie in der App.
/// </summary>
public partial class Haupt
{
    private BusAnsicht? _busAnsicht;
    private BewegtGruppe? _busNah;
    private BewegtGruppe? _busFern;
    private bool _busFigurVersteckt;

    partial void BewegtBusNeu(BewegtTakt takt)
    {
        _busAnsicht = null;
        _busNah = null;
        _busFern = null;
        if (takt.Szene.Grafik is not { } grafik || grafik.Modell(Buslinie.Modell) is not { } modell)
        {
            return;
        }
        _busAnsicht = new BusAnsicht(modell);
        _busNah = BewegtGruppeAnlegen("bus-nah", FestVerkehr.AutoNetz(grafik, Buslinie.Modell, false), BusAnsicht.Hoechstens);
        _busFern = BewegtGruppeAnlegen("bus-fern", FestVerkehr.AutoNetz(grafik, Buslinie.Modell, true), BusAnsicht.Hoechstens);
        // Fund P3-B (Bild 1 der Probe: Bus schwarz bis zum naechsten Tag/Nacht-Wechsel): die neuen Materialien bekommen Helligkeit,
        // Ton und Nacht erst mit LichtSetzen; darum einmal nach dem Anlegen (ein Aufruf je neuem Takt, nicht je Bild)
        if (_busNah is not null || _busFern is not null)
        {
            LichtSetzen();
        }
    }

    partial void BewegtBusZeichnen(BewegtTakt takt)
    {
        if (_busAnsicht is not { } ansicht)
        {
            return;
        }
        var spiel = takt.Spiel;
        // drinnen zeichnet die App draussen nichts (auch keinen Bus)
        var anzahl = spiel?.ImInnenraum == true ? 0 : ansicht.Rechnen(takt.Verkehr, spiel);
        var abstand = _kameraFuehrung?.Aktuell.Abstand ?? _abstand;
        var fern = BusAnsicht.Werte(_g.Stufe).Fern(abstand);
        var (zeigen, aus) = fern ? (_busFern, _busNah) : (_busNah, _busFern);
        aus?.Zeigen(0);
        if (zeigen is not null)
        {
            for (var i = 0; i < anzahl; i++)
            {
                zeigen.Setzen(i, ansicht.Lagen[i]);
            }
            zeigen.Zeigen(anzahl);
        }
        BusFigurSichtbar(!(anzahl > 0 && ansicht.FaehrtFigur) && spiel?.SitztImBus != true);
    }

    partial void BewegtBusWeg()
    {
        BusFigurSichtbar(true);
        _busAnsicht = null;
        _busNah = null;
        _busFern = null;
    }

    /// <summary>
    /// Figur im Bus verstecken bzw. wieder zeigen. Zeigt sie nur wieder, wenn dieser Teil sie versteckt hat (andere Teile, z. B. der
    /// Zug, verstecken sie nach derselben Regel).
    /// </summary>
    private void BusFigurSichtbar(bool sichtbar)
    {
        if (_figur is null)
        {
            return;
        }
        if (!sichtbar)
        {
            _figur.Visible = false;
            _busFigurVersteckt = true;
        }
        else if (_busFigurVersteckt)
        {
            _figur.Visible = true;
            _busFigurVersteckt = false;
        }
    }
}
