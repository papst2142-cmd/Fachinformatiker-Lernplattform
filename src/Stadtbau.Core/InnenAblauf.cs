using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Stadtbau;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Stadtbau.Core;

/// <summary>
/// S 0.83.0 (Weisung P12-995 Schritt 0, WG-08 Frage 2 = a): der Ablauf im Grundriss eines Innenraums ohne Oberflaeche (Auswahl,
/// Setzen, Verschieben, Drehen, Kopieren, Loeschen, Ankunft) mit jedem Schritt in den Verlauf des Projekts. Vorher stand das in
/// der Avalonia-Flaeche <c>GrundrissFlaeche</c>; Grundriss, bisherige 3D-Ansicht des Innenraums und das Godot-Werkzeug rufen
/// dieselben Schritte.
/// </summary>
public sealed partial class InnenAblauf
{
    private Projekt? _projekt;
    private string? _ort;

    /// <summary>Stueck, das gerade gewaehlt ist (Feld rechts zeigt es).</summary>
    public Stelle? Auswahl { get; private set; }

    /// <summary>Typ aus dem Katalog, der beim naechsten Tippen gesetzt wird (null = waehlen und schieben).</summary>
    public string? SetzenTyp { get; set; }

    /// <summary>Auf dem Raster 0,5 schieben (aus: 0,1).</summary>
    public bool Raster { get; set; } = true;

    /// <summary>Funde der letzten Pruefung (mit Stelle als Markierung im Grundriss).</summary>
    public IReadOnlyList<StadtbauFund> Funde { get; set; } = [];

    public event Action? AuswahlGeaendert;

    /// <summary>Text fuer Screenreader und Statuszeile nach einer Aenderung.</summary>
    public event Action<string>? Gemeldet;

    /// <summary>
    /// Nur ansehen: Projekt nur zum Lesen oder ein Raum des Spiels (Welle S 0.60.0, <see cref="SpielRaeume"/>); dann waehlt ein
    /// Tipp nur, nichts wird verschoben, gesetzt, gedreht, kopiert oder geloescht.
    /// </summary>
    /// <remarks>Seit S 0.64.0 (Weisung P12-381): ein Raum des Spiels nur, solange „Ändern“ aus ist.</remarks>
    public bool Gesperrt => _projekt is null || _projekt.NurLesen || (SpielRaeume.Ist(_ort) && !_projekt.SpielRaumInBearbeitung(_ort!));

    private PyObjekt? Gebaeude => _projekt is not null && _ort is not null ? _projekt.Grundriss(_ort) : null;

    public void Waehlen(Stelle? stelle)
    {
        Auswahl = stelle;
        AuswahlGeaendert?.Invoke();
        Neuzeichnen();
    }

    public static bool Gueltig(PyObjekt g, Stelle s)
    {
        try
        {
            _ = Bearbeitung.Deko(g, s);
            return true;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or InvalidCastException or NullReferenceException)
        {
            return false;
        }
    }

    /// <summary>
    /// Das gewaehlte Stueck um (dx, dy) verschieben (ganze Rasterschritte) und neu waehlen; ein Schritt im Verlauf. S 0.50.0:
    /// derselbe Schritt fuer das Ziehen im Grundriss und in 3D (<see cref="InnenDreiBedienung"/>).
    /// </summary>
    public Stelle? VerschiebenUm(double dx, double dy)
    {
        if (_projekt is null || _ort is null || Auswahl is not { } a || Gesperrt)
        {
            return null;
        }
        var neu = _projekt.Aendern(_ort, "Verschieben", g => Bearbeitung.Verschieben(g, a, dx, dy, Raster));
        Waehlen(neu);
        Gemeldet?.Invoke("Verschoben");
        return neu;
    }

    /// <summary>S 0.50.0: das Projekt dieser Flaeche (die 3D-Bedienung des Innenraums arbeitet auf demselben).</summary>
    public Projekt? Projekt => _projekt;

    /// <summary>S 0.50.0: offener Innenraum oder Etage „ort@k“ (null = keiner).</summary>
    public string? Ort => _ort;

    /// <summary>S 0.50.0: Grundriss des offenen Innenraums (null = keiner).</summary>
    public PyObjekt? GebaeudeJetzt => Gebaeude;

    public void Drehen()
    {
        if (_projekt is not null && _ort is not null && Auswahl is { } a && !Gesperrt)
        {
            _projekt.Aendern(_ort, "Drehen", g => Bearbeitung.Drehen(g, a));
            Waehlen(a);
            Gemeldet?.Invoke("Gedreht");
        }
    }

    public void Kopieren()
    {
        if (_projekt is not null && _ort is not null && Auswahl is { } a && !Gesperrt)
        {
            Waehlen(_projekt.Aendern(_ort, "Kopie", g => Bearbeitung.Kopieren(g, a)));
            Gemeldet?.Invoke("Kopie angelegt");
        }
    }

    public void Loeschen()
    {
        if (_projekt is not null && _ort is not null && Auswahl is { } a && !Gesperrt)
        {
            _projekt.Aendern(_ort, "Löschen", g => Bearbeitung.Loeschen(g, a));
            Waehlen(null);
            Gemeldet?.Invoke("Gelöscht");
        }
    }

    /// <summary>Das Stueck aus dem Katalog (<see cref="SetzenTyp"/>) mit der Mitte bei (x, y) setzen und waehlen.</summary>
    public Stelle? SetzenAn(double x, double y)
    {
        if (_projekt is null || _ort is null || SetzenTyp is not { } typ || Gesperrt)
        {
            return null;
        }
        var neu = _projekt.Aendern(_ort, "Setzen", g => Bearbeitung.Setzen(g, typ, x, y, Raster));
        SetzenTyp = null;
        if (neu is not null)
        {
            Waehlen(neu);
            Gemeldet?.Invoke(Bearbeitung.TeilName(typ) + " gesetzt");
        }
        return neu;
    }

    public void AnkunftAblegen(string id, double x, double y)
    {
        if (_projekt is null || _ort is null || Gesperrt)
        {
            Neuzeichnen();
            return;
        }
        var r = Raster ? Bearbeitung.RasterFein : 0.01;
        var (nx, ny) = (Bearbeitung.AufRaster(x, r), Bearbeitung.AufRaster(y, r));
        _projekt.EtagenAendern(_ort, Texte.AnkunftVerschoben, (g, k) => EtagenBearbeitung.AnkunftSetzen(g, id, k, nx, ny));
        Neuzeichnen();
        Gemeldet?.Invoke(Texte.AnkunftVerschoben);
    }

    /// <summary>Etwas Sichtbares hat sich geaendert: die Oberflaeche zeichnet neu.</summary>
    public event Action? NeuZeichnen;

    private void Neuzeichnen() => NeuZeichnen?.Invoke();

    /// <summary>Projekt und Innenraum (oder Etage „ort@k“) zeigen; true = ein anderer als vorher (die Auswahl ist dann leer).</summary>
    public bool Zeigen(Projekt? projekt, string? ort)
    {
        var anderer = !ReferenceEquals(projekt, _projekt) || ort != _ort;
        _projekt = projekt;
        _ort = ort;
        if (anderer)
        {
            Waehlen(null);
        }
        return anderer;
    }

    /// <summary>Pfeiltasten im Grundriss: das gewaehlte Stueck verschieben ohne Meldung (wie bisher), ein Schritt im Verlauf.</summary>
    public void VerschiebenStill(double dx, double dy)
    {
        if (_projekt is null || _ort is null || Auswahl is not { } a || Gesperrt)
        {
            return;
        }
        Waehlen(_projekt.Aendern(_ort, "Verschieben", g => Bearbeitung.Verschieben(g, a, dx, dy, Raster)));
    }
}
