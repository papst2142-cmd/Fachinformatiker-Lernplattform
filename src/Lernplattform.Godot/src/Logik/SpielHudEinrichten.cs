using Lernplattform.Core;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Weisung GP-73 (Frage 1 = a): die untere Tafel beim Einrichten wie die App (<c>SpielSeite.TafelBauen</c> und <c>WohnungKarte</c>,
/// Python <c>_home_editor</c>). Oben die Zeile des Kerns, dann die Einrichten-Tafel (Ausgewaehlt mit Drehen, Aufstellen, Uebernehmen,
/// In den Karton, Zurueckverkaufen; Im Karton je Stueck "Aufstellen"; Wohnung mit Umziehen), darunter die Knoepfe des Orts mit
/// "Fertig". Alles fuehrt nur der Kern aus (<see cref="Ausfuehren"/>); Zurueckverkaufen und Umziehen fragen vorher wie die App
/// (<see cref="Rueckfrage"/>). Das Platzieren durch Tippen in den Raum macht P2-B (Eingabe der Kamera).
/// </summary>
public static class SpielHudEinrichten
{
    /// <summary>Text wie <c>Schrift.Text(text, groesse, gewicht, pinsel)</c> der App.</summary>
    public sealed record Text(string Inhalt, string Groesse = "Normal", string Gewicht = "Normal", string Farbe = "text");

    /// <summary>Knopf wie <c>Schrift.Knopf(text, betont)</c>; <paramref name="Aufgabe"/> mit <paramref name="Wert"/> fuer den Kern.</summary>
    public sealed record Knopf(string Inhalt, string Aufgabe, string? Wert = null, bool Betont = false, bool An = true);

    /// <summary>Ein Teil der Tafel: ein Text, eine Reihe Knoepfe (WrapPanel) oder Zeilen links mit Knopf rechts (Grid "*,Auto").</summary>
    public sealed record Teil(Text? Text = null, IReadOnlyList<Knopf>? Reihe = null, IReadOnlyList<Text>? Zeilen = null, Knopf? Rechts = null);

    public const string Drehen = "drehen", Aufstellen = "aufstellen", Uebernehmen = "uebernehmen", Karton = "karton",
        Verkaufen = "verkaufen", Waehlen = "waehlen", Umziehen = "umziehen", OrtKnopf = "knopf", Betreten = "betreten",
        Warten = "warten", Fertig = "einrichten";

    /// <summary>Die Zeile oben in der Rolle (wie <c>_zeile.Text = SpielProbeTexte.Tafelzeile(spiel.Zeile, AntippenGilt)</c>).</summary>
    public static string Zeile(StadtSpiel spiel, bool antippen) => SpielProbeTexte.Tafelzeile(spiel.Zeile, antippen);

    /// <summary>Die Einrichten-Tafel (leer, wenn nicht eingerichtet wird) in der Reihenfolge der App.</summary>
    public static IReadOnlyList<Teil> Tafel(StadtSpiel spiel)
    {
        var teile = new List<Teil>();
        if (!spiel.Einrichten)
        {
            return teile;
        }
        if (spiel.AusgewaehltName is { } name)
        {
            teile.Add(new(new Text(SpielProbeTexte.Ausgewaehlt, "Klein", "Bold", "muted")));
            teile.Add(new(new Text(name, "Normal", "Bold")));
            var reihe = new List<Knopf> { new(SpielProbeTexte.Drehen, Drehen) };
            if (spiel.Vorschau is not null)
            {
                reihe.Add(new(SpielProbeTexte.Aufstellen, Aufstellen, Betont: true));
            }
            if (spiel.KannUebernehmen)
            {
                reihe.Add(new(SpielProbeTexte.Uebernehmen, Uebernehmen, Betont: true));
            }
            if (spiel.AusgewaehltSteht)
            {
                reihe.Add(new(SpielProbeTexte.InDenKarton, Karton));
            }
            if (spiel.AusgewaehltRueckkauf is { } preis)
            {
                reihe.Add(new(PyFormat.Prozent(SpielProbeTexte.Zurueckverkaufen, Wohnung.GanzeEuro(preis)), Verkaufen));
            }
            teile.Add(new(Reihe: reihe));
        }
        teile.Add(new(new Text(SpielProbeTexte.ImKarton, "Klein", "Bold", "muted")));
        var karton = spiel.ImKarton();
        if (karton.Count == 0)
        {
            teile.Add(new(new Text(SpielProbeTexte.AllesAusgepackt, "Klein", "Normal", "muted")));
        }
        foreach (var (stueck, stueckName) in karton)
        {
            teile.Add(new(Zeilen: [new Text(stueckName, "Normal", "SemiBold")], Rechts: new Knopf(SpielProbeTexte.Aufstellen, Waehlen, stueck)));
        }
        WohnungKarte(spiel, teile);
        return teile;
    }

    /// <summary>Karte "Wohnung" wie <c>SpielSeite.WohnungKarte</c> der App (ab 160 % Schrift steht der Knopf unter den Zeilen).</summary>
    private static void WohnungKarte(StadtSpiel spiel, List<Teil> teile)
    {
        var stand = spiel.Ablauf.Stand;
        if (Wohnung.Bleibe(stand.Wohnung, stand.Inhalt) is not { } jetzt)
        {
            return;
        }
        var miete = spiel.Ablauf.MieteSchalter();
        teile.Add(new(new Text(Wohnung.WohnungTitel, "Klein", "Bold", "muted")));
        teile.Add(new(new Text(Wohnung.WohnungUntertitel(miete), "Klein", "Normal", "muted")));
        teile.Add(new(new Text(Wohnung.WohntIn(jetzt), "Normal", "Bold")));
        if (Wohnung.MietText(stand) is { Length: > 0 } mietText)
        {
            teile.Add(new(new Text(mietText, "Klein", "Bold", "orange")));
        }
        if (Py.Str(SpielDaten.Get(jetzt, "text", "")) is { Length: > 0 } beschreibung)
        {
            teile.Add(new(new Text(beschreibung, "Klein", "Normal", "text_dim")));
        }
        var ziele = Wohnung.Umzuege(stand);
        foreach (var ziel in ziele)
        {
            var zeilen = new List<Text> { new(Py.Str(ziel["name"]), "Normal", "SemiBold") };
            if (Py.Str(SpielDaten.Get(ziel, "text", "")) is { Length: > 0 } text)
            {
                zeilen.Add(new(text, "Klein", "Normal", "muted"));
            }
            zeilen.Add(new(Wohnung.UmzugTexte(stand, ziel, miete).Preis, "Klein", "Normal", "text_dim"));
            var an = !Py.Wahr(Wohnung.UmzugAngebot(stand, ziel, miete)["fehlt"]);
            teile.Add(new(Zeilen: zeilen, Rechts: new Knopf(Wohnung.UmziehenKnopf, Umziehen, Py.Str(ziel["id"]), An: an)));
        }
        if (ziele.Count == 0)
        {
            teile.Add(new(new Text(Wohnung.GroessteWohnung, "Klein", "Normal", "text_dim")));
        }
    }

    /// <summary>
    /// Die Knoepfe des Orts unten (wie <c>_knoepfe</c> der App: Knoepfe des Kerns betont, Hineingehen, Einrichten/Fertig, Zur Stadt,
    /// Warten; "Orte" nur ohne 3D, das Godot-Spiel nicht kennt).
    /// </summary>
    public static IReadOnlyList<Knopf> OrtKnoepfe(StadtSpiel spiel)
    {
        var liste = spiel.Knoepfe.Select(k => new Knopf(k.Name, OrtKnopf, k.Aktion, Betont: true)).ToList();
        if (spiel.KannBetreten)
        {
            liste.Add(new(SpielProbeTexte.Betreten, Betreten, Betont: true));
        }
        if (spiel.KannEinrichten)
        {
            liste.Add(new(spiel.Einrichten ? SpielProbeTexte.Fertig : SpielProbeTexte.Einrichten, Fertig));
        }
        if (spiel.ImInnenraum && !spiel.Einrichten && spiel.Etage == 0)
        {
            liste.Add(new(SpielProbeTexte.ZurStadt, "zurstadt", Betont: true));
        }
        if (spiel.KannWarten)
        {
            liste.Add(new(StadtTexte.Warten, Warten));
        }
        return liste;
    }

    /// <summary>Rueckfrage vor dem Ausfuehren wie die App (Titel, Text, Nein, Ja) oder null ohne Rueckfrage.</summary>
    public static (string Titel, string Frage, string Nein, string Ja)? Rueckfrage(StadtSpiel spiel, Knopf knopf)
    {
        switch (knopf.Aufgabe)
        {
            case Verkaufen when spiel.AusgewaehltRueckkauf is { } preis && spiel.AusgewaehltName is { } name:
                return (SpielProbeTexte.VerkaufenTitel, PyFormat.Prozent(SpielProbeTexte.VerkaufenFrage, name, Wohnung.GanzeEuro(preis)),
                    "Abbrechen", SpielProbeTexte.VerkaufenJa);
            case Umziehen:
                var stand = spiel.Ablauf.Stand;
                if (Wohnung.Bleibe(knopf.Wert, stand.Inhalt) is not { } ziel)
                {
                    return null;
                }
                return (Wohnung.UmziehenKnopf, Wohnung.UmzugTexte(stand, ziel, spiel.Ablauf.MieteSchalter()).Frage, "Abbrechen", "Ja");
            default:
                return null;
        }
    }

    /// <summary>
    /// Fuehrt den Knopf ueber den Kern aus wie die Klicks der App (nach einem "Ja" der <see cref="Rueckfrage"/>). Liefert das
    /// Ergebnis des Kerns (false = nichts getan).
    /// </summary>
    public static bool Ausfuehren(StadtSpiel spiel, Knopf knopf)
    {
        switch (knopf.Aufgabe)
        {
            case Drehen:
                return spiel.Drehen();
            case Aufstellen:
                return spiel.Aufstellen();
            case Uebernehmen:
                return spiel.Uebernehmen();
            case Karton:
                return spiel.InDenKarton();
            case Verkaufen:
                return spiel.Verkaufen();
            case Waehlen:
                spiel.Waehlen(knopf.Wert!);
                return true;
            case Umziehen:
                // wie UmziehenAsync: den Schalter einmal lesen, mit ihm umziehen
                return Wohnung.Bleibe(knopf.Wert, spiel.Ablauf.Stand.Inhalt) is not null && spiel.Umziehen(knopf.Wert, spiel.Ablauf.MieteSchalter());
            case OrtKnopf:
                return spiel.Knopf(knopf.Wert!);
            case Betreten:
                return spiel.Betreten();
            case Warten:
                spiel.Warten();
                return true;
            case Fertig:
                spiel.EinrichtenUmschalten();
                return true;
            case "zurstadt":
                spiel.Verlassen();
                return true;
            default:
                throw new ArgumentException("unbekannte Aufgabe: " + knopf.Aufgabe, nameof(knopf));
        }
    }
}
