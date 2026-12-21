using Lernplattform.Core.Stadtbau;
using Lernplattform.Core.Daten;
namespace Stadtbau.Core;

/// <summary>Ein Punkt der Karte (Weltlage in Feldern), ohne Oberflaeche.</summary>
public readonly record struct Punkt(double X, double Y);

/// <summary>
/// S 0.83.0 (Weisung P12-994/995 Schritt 0, WG-08 Frage 2 = a): der Ablauf beim Bauen draussen ohne Oberflaeche. Was gerade
/// gesetzt, gewaehlt, gezogen, gemalt oder gemessen wird und jeder Schritt in den Verlauf des Projekts. Vorher stand das in der
/// Avalonia-Karte (<c>KartenFlaeche</c>); die bisherige Draufsicht, die bisherige 3D-Ansicht und das Godot-Werkzeug rufen
/// dieselben Schritte (gleiches Ergebnis in der Datei durch Bauart). Die Oberflaeche zeichnet nur und gibt Weltpunkte weiter.
/// </summary>
public sealed partial class AussenAblauf
{
    /// <summary>Etwas Sichtbares hat sich geaendert: die Oberflaeche zeichnet neu.</summary>
    public event Action? NeuZeichnen;

    /// <summary>Andere Arten der Oberflaeche enden (Stadtteil-Namen, Plaetze), weil Setzen oder „Mehrere wählen“ beginnt.</summary>
    public event Action? AndereEnden;

    /// <summary>Legt eine Arbeit aus dem Hintergrund zurueck auf den Faden der Oberflaeche (Avalonia: Dispatcher, Godot: CallDeferred).
    /// Ohne Angabe laeuft sie sofort (Tests).</summary>
    public Action<Action> Zurueck { get; set; } = a => a();

    /// <summary>Massstab der Draufsicht (Bildpunkte je Feld) fuer Greifweiten, die von der Ansicht abhaengen.</summary>
    public Func<double> Massstab { get; set; } = () => 20;

    /// <summary>Stuecke, die gerade nicht anwaehlbar sind (ausgeblendete Ebenen der Draufsicht; die Oberflaeche setzt sie).</summary>
    public IReadOnlySet<AussenArt> AusArten { get; set; } = new HashSet<AussenArt>();

    /// <summary>Meldung in die Meldezeile (auch fuer Schritte der Oberflaeche, die nur hier melden).</summary>
    public void Melden(string text) => Gemeldet?.Invoke(text);

    /// <summary>Innenraum dieses Orts oeffnen (Doppeltipp).</summary>
    public void OrtWaehlen(string ort) => OrtGewaehlt?.Invoke(ort);

    /// <summary>Vorschau des Ziehens weg, der Anfang bleibt (zweiter Finger nach einem alten Anfang).</summary>
    public void ZiehZielWeg()
    {
        ZiehZiel = null;
        Neuzeichnen();
    }

    /// <summary>Vorschau der Reihe weg, der Anfang bleibt.</summary>
    public void ReiheZielWeg()
    {
        ReiheZiel = null;
        ReiheVorschau = null;
        Neuzeichnen();
    }

    private void Neuzeichnen() => NeuZeichnen?.Invoke();

    private void AndereBeenden() => AndereEnden?.Invoke();

    private PyObjekt? Stand => _projekt?.AussenStand;

    private Projekt? _projekt;

    private string OrtName(string id) => _projekt?.OrtName(id) ?? id;

    /// <summary>Ein Projekt zeigen; true = es ist ein anderes als vorher (die Auswahl ist dann leer).</summary>
    public bool Zeigen(Projekt? projekt)
    {
        var anders = !ReferenceEquals(_projekt, projekt);
        if (anders)
        {
            Auswahl = null;
        }
        _projekt = projekt;
        return anders;
    }
}
