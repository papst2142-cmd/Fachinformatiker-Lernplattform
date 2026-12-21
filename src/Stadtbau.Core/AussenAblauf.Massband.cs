using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using static Lernplattform.Core.Spiel.SpielDaten;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Core;

/// <summary>Teil von <see cref="AussenAblauf"/> (aus <c>KartenFlaeche.Werkzeuge.cs</c>, Weisung P12-995 Schritt 0).</summary>
public sealed partial class AussenAblauf
{
    /// <summary>Die Messung (gilt fuer die Draufsicht und die 3D-Ansicht).</summary>
    public Massband Massband { get; } = new();

    private bool _massbandAn;

    /// <summary>Massband an: Tippen setzt Anfang und Ende, waehlt und setzt nichts. Kein Schritt im Verlauf.</summary>
    public bool MassbandAn
    {
        get => _massbandAn;
        set
        {
            if (_massbandAn == value)
            {
                return;
            }
            _massbandAn = value;
            Massband.Leeren();
            if (value)
            {
                GelaendePinsel = null;
                AndereBeenden();
                SetzenBeenden();
                Waehlen(null);
            }
            MassbandGeaendert?.Invoke();
            Gemeldet?.Invoke(value ? Texte.MassbandAnfang : Texte.MassbandAus);
            Neuzeichnen();
        }
    }

    /// <summary>Massband an/aus oder ein neuer Punkt (Knopf markieren, 3D neu zeichnen).</summary>
    public event Action? MassbandGeaendert;

    /// <summary>Gemessene Laenge als Text („3,5 Felder“), null ohne fertige Messung.</summary>
    public string? MassbandText => Massband.Ende is not null && Massband.Laenge is { } l ? Massband.Text(l) : null;

    /// <summary>Ein Tipp mit dem Massband an der Weltstelle (x, y); Fangweite aus dem Massstab der Ansicht.</summary>
    /// <param name="fang">Fangweite in Karten-Einheiten (null = aus dem Massstab der Draufsicht).</param>
    /// <param name="dreiD">aus der 3D-Ansicht: dort gelten die Ebenen der Draufsicht nicht, nur Notizen fangen nie.</param>
    public void MassbandTippen(double x, double y, double? fang = null, bool dreiD = false)
    {
        if (Stand is not { } a || !MassbandAn)
        {
            return;
        }
        Massband.Tippen(a, x, y, fang ?? (Massband.FangBildpunkte / Massstab()), Raster, dreiD ? AussenBearbeitung.NurDraufsicht : AusArten);
        MassbandMelden();
        MassbandGeaendert?.Invoke();
        Neuzeichnen();
    }

    /// <summary>3D: Vorschau des Endes, waehrend die Maus schwebt.</summary>
    public void MassbandSchweben3D(double x, double y, double fang)
    {
        if (Stand is { } a && MassbandAn)
        {
            Massband.Schweben(a, x, y, fang, Raster, AussenBearbeitung.NurDraufsicht);
        }
    }

    public void MassbandMelden() =>
        Gemeldet?.Invoke(MassbandText is { } t ? Texte.MassbandErgebnis(t) : Massband.Anfang is null ? Texte.MassbandAnfang : Texte.MassbandEnde);
}
