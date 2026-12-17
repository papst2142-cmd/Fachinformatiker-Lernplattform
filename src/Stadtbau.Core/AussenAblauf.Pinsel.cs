using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Texte = Stadtbau.Core.Texte;
using V2 = System.Numerics.Vector2;

namespace Stadtbau.Core;

/// <summary>Teil von <see cref="AussenAblauf"/> (aus <c>KartenFlaeche.Gelaende.cs</c>, Weisung P12-995 Schritt 0).</summary>
public sealed partial class AussenAblauf
{
    private PinselArt? _pinselArt;

    /// <summary>Pinsel an (Heben, Senken, Glaetten) oder aus (null). An: kein Setzen, keine Auswahl, kein Massband.</summary>
    public PinselArt? GelaendePinsel
    {
        get => _pinselArt;
        set
        {
            if (_pinselArt == value)
            {
                return;
            }
            _pinselArt = value;
            if (value is not null)
            {
                SetzenBeenden();
                MassbandAn = false;
                AndereBeenden();
                Waehlen(null);
            }
            PinselGeaendert?.Invoke();
            Gemeldet?.Invoke(value is null ? Texte.PinselAus : Texte.PinselHinweis);
            Neuzeichnen();
        }
    }

    /// <summary>Groesse des Pinsels (Halbmesser in Feldern, <see cref="AussenBearbeitung.PinselGroessen"/>).</summary>
    public float PinselGroesse { get; set; } = 1f;

    /// <summary>Welle E4 Nachtrag: Staerke eines Zugs (<see cref="AussenBearbeitung.PinselStaerken"/>), voreingestellt „Mittel“.</summary>
    public float PinselStaerke { get; set; } = AussenBearbeitung.PinselStaerken[1];

    /// <summary>Pinsel an/aus oder anderer Pinsel (Knoepfe markieren).</summary>
    public event Action? PinselGeaendert;

    /// <summary>Einen Pinselzug ueber die Weltpunkte malen (ein Schritt; auch fuer den Start-Test). false = nichts geaendert.</summary>
    internal bool PinselZugAnwenden(IReadOnlyList<V2> zug)
    {
        if (_projekt is null || _projekt.NurLesen || _pinselArt is not { } art)
        {
            return false;
        }
        var groesse = PinselGroesse;
        var staerke = PinselStaerke;
        var malbar = _projekt.PinselMalbar();
        var malbarSenke = _projekt.PinselMalbar(senke: true);
        var geaendert = _projekt.AussenAendern(Texte.PinselZug, a => AussenBearbeitung.Pinselzug(a, art, zug, groesse, staerke, malbar, malbarSenke) > 0);
        Gemeldet?.Invoke(geaendert ? Texte.PinselZug : Texte.PinselNichts);
        return geaendert;
    }
}
