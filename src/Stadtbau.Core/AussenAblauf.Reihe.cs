using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Core;

/// <summary>Teil von <see cref="AussenAblauf"/> (aus <c>KartenFlaeche.Reihe.cs</c>, Weisung P12-995 Schritt 0).</summary>
public sealed partial class AussenAblauf
{
    private bool _reiheAn;
    private ReiheWahl _reiheWahl = new(1.0);

    /// <summary>Schalter „Als Reihe setzen“ (gilt fuer Baum und Katalog-Stueck, bleibt bis zum Ausschalten).</summary>
    public bool ReiheAn
    {
        get => _reiheAn;
        set
        {
            if (_reiheAn == value)
            {
                return;
            }
            _reiheAn = value;
            ReiheZuruecksetzen();
            ReiheGeaendert?.Invoke();
        }
    }

    /// <summary>Wird gerade eine Reihe gesetzt (Schalter an und ein Baum oder Katalog-Stueck gewaehlt)?</summary>
    public bool ReiheAktiv => _reiheAn && AussenBearbeitung.ReiheMoeglich(SetzenArt);

    /// <summary>Abstand, beide Seiten, zufaellig drehen.</summary>
    public ReiheWahl ReiheWahl
    {
        get => _reiheWahl;
        set
        {
            _reiheWahl = value with { Abstand = Math.Clamp(Bearbeitung.Runden(value.Abstand), AussenBearbeitung.ReiheAbstandMin, AussenBearbeitung.ReiheAbstandMax) };
            if (ReiheZiel is { } z)
            {
                ReiheZielSetzen(z.X, z.Y);
            }
            ReiheGeaendert?.Invoke();
        }
    }

    /// <summary>Anfang der Reihe (Weltpunkt) nach dem ersten Tipp, sonst null.</summary>
    public Punkt? ReiheAnfang { get; private set; }

    /// <summary>Wo das Ende gerade laege (Zeiger, Finger).</summary>
    public Punkt? ReiheZiel { get; private set; }

    /// <summary>Plan der Vorschau (gleich dem Schritt), null = keine.</summary>
    public ReihenPlan? ReiheVorschau { get; private set; }

    /// <summary>Anfang, Vorschau oder Wahl geaendert (Infozeile rechts, 3D-Schatten).</summary>
    public event Action? ReiheGeaendert;

    public void ReiheZuruecksetzen()
    {
        if (ReiheAnfang is null && ReiheZiel is null && ReiheVorschau is null)
        {
            return;
        }
        ReiheAnfang = null;
        ReiheZiel = null;
        ReiheVorschau = null;
        ReiheGeaendert?.Invoke();
        Neuzeichnen();
    }

    /// <summary>Den Anfang setzen (erster Tipp, auch aus der 3D-Ansicht).</summary>
    public void ReiheAnfangSetzen(double x, double y)
    {
        if (!ReiheAktiv || _projekt is null || _projekt.NurLesen)
        {
            return;
        }
        ReiheAnfang = new Punkt(x, y);
        ReiheZiel = null;
        ReiheVorschau = null;
        Gemeldet?.Invoke(Texte.ReiheEnde);
        ReiheGeaendert?.Invoke();
        Neuzeichnen();
    }

    /// <summary>Vorschau bis (x, y): Plan wie der Schritt.</summary>
    public void ReiheZielSetzen(double x, double y)
    {
        ReiheZiel = new Punkt(x, y);
        ReiheVorschau = ReiheAnfang is { } a && Stand is { } st && SetzenArt is { } art
            ? AussenBearbeitung.ReihePlanen(st, art, SetzenModell, a.X, a.Y, x, y, _reiheWahl, SetzenDreh, Raster, _projekt?.Daten.Grafik)
            : null;
        ReiheGeaendert?.Invoke();
        Neuzeichnen();
    }

    /// <summary>Abbrechen (Escape, Rechtsklick): true = es gab einen Anfang, er ist verworfen; die Reihe bleibt gewaehlt.</summary>
    public bool ReiheAbbrechen()
    {
        if (ReiheAnfang is null)
        {
            return false;
        }
        ReiheZuruecksetzen();
        Gemeldet?.Invoke(Texte.ReiheAnfang);
        return true;
    }

    /// <summary>Vom Anfang bis (x, y) die Reihe setzen: ein Schritt im Verlauf; danach sind die neuen Stuecke gewaehlt.</summary>
    public IReadOnlyList<AussenStelle> ReiheBis(double x, double y)
    {
        if (_projekt is null || _projekt.NurLesen || !ReiheAktiv || ReiheAnfang is not { } a || SetzenArt is not { } art)
        {
            return [];
        }
        var (modell, wahl, dreh, raster) = (SetzenModell, _reiheWahl, SetzenDreh, Raster);
        var plan = AussenBearbeitung.ReihePlanen(_projekt.AussenStand, art, modell, a.X, a.Y, x, y, wahl, dreh, raster);
        ReiheAnfang = null;
        ReiheZiel = null;
        ReiheVorschau = null;
        if (plan.Frei == 0)
        {
            Gemeldet?.Invoke(Texte.ReiheNichtsFrei);
            ReiheGeaendert?.Invoke();
            Neuzeichnen();
            return [];
        }
        var (neu, ausgelassen) = _projekt.AussenAendern(Texte.ReiheSchritt, st => AussenBearbeitung.ReiheSetzen(st, art, modell, a.X, a.Y, x, y, wahl, dreh, raster));
        Gemeldet?.Invoke(Texte.ReiheGesetzt(neu.Count, ausgelassen));
        ReiheGeaendert?.Invoke();
        // die neuen Stuecke sind gewaehlt (gleich zusammen verschieben); die Reihe bleibt fuer die naechste Linie gewaehlt
        GruppeSetzen(neu);
        Neuzeichnen();
        return neu;
    }
}
