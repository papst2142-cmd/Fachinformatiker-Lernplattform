using Lernplattform.Core.Stadtbau;

namespace Stadtbau.Core;

/// <summary>
/// S 0.83.0 (Weisung P12-995 Schritt 0, WG-08 Frage 2 = a): der Ablauf im Editor „Gebäude entwerfen“ ohne Oberflaeche (gewaehlte
/// Ebene, Teil zum Setzen und seine Drehung, Auswahl, Setzen und die Schritte der Karte rechts und der Tasten). Die Schritte selbst
/// mit Verlauf stehen in <see cref="Entwurf"/>; vorher hielt die Avalonia-Ansicht <c>EntwurfAnsicht</c> den Ablauf. Die bisherige
/// 3D-Vorschau und das Godot-Werkzeug rufen dieselben Schritte.
/// </summary>
public sealed class EntwurfAblauf
{
    public EntwurfAblauf(Entwurf entwurf)
    {
        Entwurf = entwurf;
        Entwurf.Geaendert += () =>
        {
            Ungespeichert = true;
            if (Auswahl >= Entwurf.Teile.Count)
            {
                Auswahl = -1;
            }
        };
    }

    public Entwurf Entwurf { get; }

    /// <summary>Gewaehlte Ebene (0 = EG); Ebenen darueber sind ausgeblendet.</summary>
    public int Ebene { get; private set; }

    /// <summary>Teil, das beim naechsten Tippen gesetzt wird (null = waehlen).</summary>
    public string? SetzenTeil { get; private set; }

    /// <summary>Drehung des naechsten gesetzten Teils.</summary>
    public int SetzenDreh { get; set; }

    /// <summary>Ausgewaehltes Teil (Stelle in <see cref="Entwurf.Teile"/>) oder -1.</summary>
    public int Auswahl { get; private set; } = -1;

    /// <summary>Seit dem letzten Speichern geaendert?</summary>
    public bool Ungespeichert { get; private set; }

    /// <summary>Die Auswahl hat sich geaendert (Karte rechts neu).</summary>
    public event Action? AuswahlGeaendert;

    /// <summary>Teil waehlen (-1 = keines).</summary>
    public void Waehlen(int i)
    {
        Auswahl = i >= 0 && i < Entwurf.Teile.Count ? i : -1;
        AuswahlGeaendert?.Invoke();
    }

    /// <summary>Teil zum Setzen waehlen (null = wieder waehlen statt setzen); ein Teil zum Setzen hebt die Auswahl auf.</summary>
    public void TeilSetzen(string? id)
    {
        SetzenTeil = id;
        // S 0.31.0: die Gruppe „Industrie“ macht ein leeres Gebaeude zur Halle, die anderen zum Wohnbau (Aufsaetze passen zu beiden)
        if (id is not null && !Bauteile.IstAufsatz(id))
        {
            Entwurf.HalleWunsch = Bauteile.IstHalle(id);
        }
        SetzenDreh = 0;
        if (id is not null)
        {
            Waehlen(-1);
        }
    }

    /// <summary>Ebene waehlen (auf die vorhandenen Ebenen begrenzt).</summary>
    public void EbeneSetzen(int e) => Ebene = Math.Clamp(e, 0, Bauteile.Ebenen - 1);

    /// <summary>Beim Setzen um 90 Grad weiterdrehen (Taste R).</summary>
    public void SetzenDrehen() => SetzenDreh = (SetzenDreh + 1) % 4;

    /// <summary>Das gewaehlte Teil an das Feld der aktuellen Ebene setzen; Rueckgabe: neue Stelle oder -1.</summary>
    public int SetzenAn(int x, int y)
    {
        if (SetzenTeil is not { } id)
        {
            return -1;
        }
        var i = Entwurf.Setzen(id, x, y, Ebene, SetzenDreh);
        if (i >= 0)
        {
            Auswahl = i;
            AuswahlGeaendert?.Invoke();
        }
        return i;
    }

    /// <summary>Nach dem Speichern: nichts mehr ungespeichert.</summary>
    public void Gespeichert() => Ungespeichert = false;

    // ---- Schritte der Karte rechts und der Tasten (Teil an der Stelle i, ein Schritt im Verlauf des Entwurfs) ------------------

    public void Drehen(int i) => Entwurf.Drehen(i);

    /// <summary>Kopie anlegen und sie waehlen (passt keine: nichts).</summary>
    public void Kopieren(int i)
    {
        if (Entwurf.Kopieren(i) is var neu and >= 0)
        {
            Waehlen(neu);
        }
    }

    /// <summary>Loeschen, danach ist nichts gewaehlt.</summary>
    public void Loeschen(int i)
    {
        Entwurf.Loeschen(i);
        Waehlen(-1);
    }

    public bool EbeneWechseln(int i, int d) => Entwurf.EbeneWechseln(i, d);

    public bool Verschieben(int i, int dx, int dy) => Entwurf.Verschieben(i, dx, dy);

    public bool EingangFestlegen(int i) => Entwurf.EingangFestlegen(i);
}
