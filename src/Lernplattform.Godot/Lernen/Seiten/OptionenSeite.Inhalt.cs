using Godot;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>U4 (EE-W33): Inhalt je Bereich wie OptionenSeite.Inhalt der App.</summary>
internal sealed partial class OptionenSeite
{
    private LineEdit? _name;

    private Control Inhalt(OptionenBereich bereich) => bereich.Id switch
    {
        Optionen.Ausbildung => Ausbildung(),
        Optionen.Tagesziel => Tagesziel(),
        Optionen.Lerninhalte => Lerninhalte(bereich),
        Optionen.Optik => Optik(bereich),
        Optionen.Vollbild => VollbildKarte(),
        Optionen.Grafik => GrafikKarte(),
        Optionen.Spiel => SpielKarte(),
        Optionen.Ton => Ton(),
        Optionen.Tasten => Tasten(),
        Optionen.Loeschen => Loeschen(),
        Optionen.Abgleich => AbgleichKarte(),
        Optionen.Datenbank => Datenbank(),
        Optionen.Sicherung => SicherungKarte(),
        Optionen.Rundgang => RundgangUndHilfe(),
        Optionen.Ueber => Ueber(),
        Optionen.Beenden => BeendenKarte(),
        Optionen.Pakete => PaketeKarte(),
        Optionen.Diagnose => DiagnoseKarte(bereich),
        _ => Platzhalterzeile(),
    };

    /// <summary>on_show: beim Oeffnen der Seite alle Gruppen zu; die Fachrichtung kann per Abgleich gekommen sein; Name und Rahmenplan.</summary>
    public void Gezeigt()
    {
        GruppenZu();
        _ = ZaehlteilAsync();
        if (_fachrichtung.Count > 0)
        {
            Zuruecksetzen(_fachrichtung, Core.Pruefung.Ausbildung.Aktuell(Zustand.Schreiber));
        }
        RahmenplanNeu();
        _tageszielNeu?.Invoke();
        DiagnoseNeu();
    }

    /// <summary>Alle Gruppen zu (die Karten darin bleiben, wie sie sind); danach wieder nur eine offen.</summary>
    public void GruppenZu()
    {
        _alleZugleich = false;
        foreach (var gruppe in _gruppen)
        {
            gruppe.Offen = false;
        }
    }

    /// <summary>Beim Aufklappen einer Karte (Spiel: Spielstand neu lesen, Loeschen: Text zum Spielstand).</summary>
    private void BeimAufklappen(string id)
    {
        if (id == Optionen.Spiel)
        {
            SpielZeileNeu();
        }
        else if (id == Optionen.Loeschen)
        {
            SpielstandTextNeu();
        }
    }

    /// <summary>"Vorlagen" der optischen Anpassungen aufklappen (Suche); null, solange es sie nicht gibt.</summary>
    private Control? VorlagenOeffnen()
    {
        if (_vorlagen is not null)
        {
            _vorlagen.Offen = true;
        }
        return _vorlagen;
    }

    private void UpdatesAnbinden()
    {
    }

    private Label Platzhalterzeile() => AppStil.Text(Beschriftungen.Platzhalter, AppStil.Normal, false, AppStil.F(_p, "text_dim"));

    /// <summary>Zwischenueberschrift (Grossbuchstaben, Klein fett muted) wie Abschnitt der App.</summary>
    private Label Abschnitt(string titel) => AppStil.Text(Beschriftungen.Gross(titel), AppStil.Klein, true, AppStil.F(_p, "muted"));
}
