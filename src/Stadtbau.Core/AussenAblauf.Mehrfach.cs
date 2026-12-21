using System.Globalization;
using Lernplattform.Core.Daten;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Core;

/// <summary>Teil von <see cref="AussenAblauf"/> (aus <c>KartenFlaeche.Mehrfach.cs</c>, Weisung P12-995 Schritt 0).</summary>
public sealed partial class AussenAblauf
{
    private List<AussenStelle> _gruppe = [];

    /// <summary>Gewaehlte Stuecke (nur wenn es mindestens zwei sind; ein einzelnes steht in <see cref="Auswahl"/>).</summary>
    public IReadOnlyList<AussenStelle> Gruppe => _gruppe;

    /// <summary>Sind mehrere Stuecke gewaehlt?</summary>
    public bool GruppeAktiv => _gruppe.Count > 1;

    /// <summary>Alles Gewaehlte (Gruppe, sonst das eine Stueck, sonst nichts).</summary>
    public IReadOnlyList<AussenStelle> Gewaehlt => GruppeAktiv ? _gruppe : Auswahl is { } s ? [AussenBearbeitung.Ganz(s)] : [];

    private bool _mehrereWaehlen;

    /// <summary>„Mehrere wählen“: Tippen nimmt dazu oder heraus, ein Finger auf freier Flaeche zieht einen Rahmen.</summary>
    public bool MehrereWaehlen
    {
        get => _mehrereWaehlen;
        set
        {
            if (_mehrereWaehlen == value)
            {
                return;
            }
            _mehrereWaehlen = value;
            if (value)
            {
                SetzenBeenden();
                MassbandAn = false;
                AndereBeenden();
            }
            MehrereGeaendert?.Invoke();
            Neuzeichnen();
        }
    }

    /// <summary>„Mehrere wählen“ an oder aus (Knopf, Markierung).</summary>
    public event Action? MehrereGeaendert;

    /// <summary>Mehrere Stuecke waehlen (0 = nichts, 1 = wie <see cref="Waehlen"/>).</summary>
    public void GruppeSetzen(IEnumerable<AussenStelle> stellen)
    {
        var liste = stellen.Select(AussenBearbeitung.Ganz).Distinct().Where(s => Stand is { } a && AussenBearbeitung.Gueltig(a, s)).ToList();
        if (liste.Count <= 1)
        {
            Waehlen(liste.FirstOrDefault());
            return;
        }
        TuerSetzenBeenden();
        Auswahl = null;
        _gruppe = liste;
        AuswahlGeaendert?.Invoke();
        Neuzeichnen();
    }

    /// <summary>Ein Stueck dazunehmen oder herausnehmen (Umschalt+Klick, Tipp mit „Mehrere wählen“).</summary>
    public void Umschalten(AussenStelle s)
    {
        var drin = Gewaehlt.Contains(AussenBearbeitung.Ganz(s));
        GruppeSetzen(AussenBearbeitung.Umschalten(Gewaehlt, s));
        GewaehltMelden(drin ? Texte.GruppeHeraus : null);
    }

    /// <summary>
    /// S 0.51.0: Umschalt+Klick (oder Tipp mit „Mehrere wählen“) auf gemalten Boden: der ganze zusammenhaengende gemalte
    /// Bereich kommt dazu, oder heraus, wenn er schon ganz gewaehlt ist. false = dort ist nichts gemalt.
    /// </summary>
    public bool BereichUmschalten(double x, double y)
    {
        if (Stand is not { } a || AusArten?.Contains(AussenArt.Hoehe) == true)
        {
            return false;
        }
        var bereich = AussenBearbeitung.HoehenBereichBei(a, x, y);
        if (bereich.Count == 0)
        {
            return false;
        }
        var ganz = bereich.All(Gewaehlt.Contains);
        GruppeSetzen(ganz ? Gewaehlt.Except(bereich) : Gewaehlt.Concat(bereich));
        GewaehltMelden((ganz ? Texte.GruppeHeraus + " " : "") + Texte.GemaltePunkte(bereich.Count) + ".");
        return true;
    }

    /// <summary>Alle Stuecke der Karte waehlen, die zu sehen sind (Strg+A; automatische Laternen nicht).</summary>
    public void AlleWaehlen()
    {
        if (Stand is not { } a)
        {
            return;
        }
        var (b, h) = Aussen.Groesse(a);
        GruppeSetzen(AussenBearbeitung.ImRahmen(a, -1, -1, b + 1, h + 1, AusArten));
        GewaehltMelden(null);
    }

    public void GewaehltMelden(string? vorher)
    {
        var n = Gewaehlt.Count;
        Gemeldet?.Invoke((vorher is null ? "" : vorher + " ") + (n == 1 && Stand is { } a && Auswahl is { } s ? AussenBearbeitung.Beschreibung(a, s, OrtName) : Texte.GruppeGewaehlt(n)));
    }

    // ---- Aktionen (je ein Schritt) -----------------------------------------------------------------

    /// <summary>Die Gruppe verschieben (ein Schritt, ohne Einrasten).</summary>
    public void GruppeVerschieben(double dx, double dy)
    {
        if (_projekt is null || _projekt.NurLesen || Gewaehlt.Count == 0)
        {
            return;
        }
        var (gruppe, raster) = (Gewaehlt.ToList(), Raster);
        var e = _projekt.AussenAendern(Texte.GruppeVerschoben, a => AussenBearbeitung.Verschieben(a, gruppe, dx, dy, raster));
        Gemeldet?.Invoke(Texte.GruppeVerschobenMeldung(e.Erledigt));
        GruppeSetzen(e.Auswahl);
    }

    /// <summary>Die Gruppe um ihre Mitte vierteldrehen (ein Schritt).</summary>
    public void GruppeDrehen(bool rueckwaerts = false)
    {
        if (_projekt is null || _projekt.NurLesen || !GruppeAktiv)
        {
            return;
        }
        var gruppe = _gruppe.ToList();
        var e = _projekt.AussenAendern(Texte.GruppeGedreht, a => AussenBearbeitung.Drehen(a, gruppe, rueckwaerts));
        Gemeldet?.Invoke(Texte.GruppeGedrehtMeldung(e.Erledigt));
        GruppeSetzen(e.Auswahl);
    }

    /// <summary>Die Gruppe daneben kopieren (ein Schritt); danach sind die Kopien gewaehlt.</summary>
    public void GruppeKopieren()
    {
        if (_projekt is null || _projekt.NurLesen || !GruppeAktiv)
        {
            return;
        }
        var gruppe = _gruppe.ToList();
        var e = _projekt.AussenAendern(Texte.GruppeKopiert, a => AussenBearbeitung.Kopieren(a, gruppe));
        Gemeldet?.Invoke(Texte.GruppeKopiertMeldung(e.Erledigt, e.Uebersprungen));
        GruppeSetzen(e.Auswahl.Count > 0 ? e.Auswahl : gruppe);
    }

    /// <summary>Die Gruppe loeschen (ein Schritt); Haeuser mit Ort und Paketplatz bleiben stehen.</summary>
    public void GruppeLoeschen()
    {
        if (_projekt is null || _projekt.NurLesen || !GruppeAktiv)
        {
            return;
        }
        var gruppe = _gruppe.ToList();
        var e = _projekt.AussenAendern(Texte.GruppeGeloescht, a => AussenBearbeitung.Loeschen(a, gruppe));
        Gemeldet?.Invoke(Texte.GruppeGeloeschtMeldung(e.Erledigt, e.Uebersprungen));
        if (e.Uebersprungen > 0 && Stand is { } st)
        {
            // was stehen bleiben musste, bleibt gewaehlt
            GruppeSetzen(gruppe.Where(s => s.Art is AussenArt.Haus or AussenArt.Paketplatz && AussenBearbeitung.Gueltig(st, s)));
            return;
        }
        Waehlen(null);
    }

    /// <summary>3D: die Stuecke eines Rahmens waehlen (<paramref name="dazu"/>: zur Gruppe dazu), mit Meldung.</summary>
    public void RahmenWaehlen(IEnumerable<AussenStelle> drin, bool dazu)
    {
        GruppeSetzen(dazu ? Gewaehlt.Concat(drin) : drin);
        GewaehltMelden(null);
    }

    /// <summary>3D: ein Stueck dazunehmen oder herausnehmen, ohne das Fenster zu wechseln.</summary>
    public void UmschaltenMitMeldung(AussenStelle s) => Umschalten(s);
}
