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

    // ---- S 0.83.0 Schritt 2: Funde und Speichern ohne Oberflaeche (vorher in EntwurfAnsicht und Hauptansicht.Entwurf) -----------

    /// <summary>Teil eines Funds: Feld aus der Stelle und Ebene aus dem Anfang des Texts (Texte.EntwurfStelle), sonst -1.</summary>
    public int TeilVon(StadtbauFund f)
    {
        if (f.X is not { } x || f.Y is not { } y)
        {
            return -1;
        }
        var teile = Entwurf.Teile;
        for (var i = 0; i < teile.Count; i++)
        {
            var t = teile[i];
            var feld = Bauteile.Feld(Bauteile.IstHalle(teile));
            if (Math.Abs(((t.X + 0.5) * feld) - x) < 1e-6 && Math.Abs(((t.Y + 0.5) * feld) - y) < 1e-6
                && f.Text.StartsWith(Texte.EntwurfStelle(t.Stockwerk, t.X, t.Y), StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>Eigene Gebaeude (Blueprints im Format 2) zum Weiterbauen (Lesefehler: leer, Eintrag in fehler.log).</summary>
    public static List<Blueprint> EigeneBlueprints(Werkzeugordner ordner)
    {
        try
        {
            return Blueprint.Alle(ordner).Select(e => e.Vorlage).Where(b => b?.Bauteile is not null).Select(b => b!).ToList();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            ordner.Fehler("Blueprints lesen: " + e.GetType().Name + ": " + e.Message);
            return [];
        }
    }

    /// <summary>
    /// Als Blueprint speichern: null = gespeichert (<paramref name="meldung"/> = Text fuer die Statuszeile), sonst der Grund.
    /// Weiterbauen unter demselben Namen ersetzt die Datei (Sicherung vorher), sonst ein neuer Blueprint.
    /// </summary>
    public string? Speichern(string name, Werkzeugordner ordner, Projekt? projekt, DateTime jetzt, out string meldung)
    {
        meldung = "";
        if (!Blueprint.NameGueltig(name))
        {
            return Texte.NameUngueltig;
        }
        var e = Entwurf;
        bool grundrissNeu;
        int etagenNeu;
        try
        {
            var b = e.AlsBlueprint(name, Katalog.Bauteil, projekt?.Name ?? "", projekt?.Basis.StadtId ?? "", out grundrissNeu, out etagenNeu);
            if (e.Datei is { } datei && File.Exists(datei) && string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                b.Ersetzen(ordner, datei, jetzt);
            }
            else
            {
                b.Speichern(ordner, jetzt);
            }
        }
        catch (StadtbauFehler f)
        {
            return Texte.EntwurfRotSpeichern + " " + string.Join(" ", f.Funde);
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException)
        {
            return x.Message;
        }
        Gespeichert();
        meldung = Texte.EntwurfGespeichert + ": „" + name + "“" + (grundrissNeu ? " " + Texte.EntwurfGrundrissNeu : "")
            + (etagenNeu > 0 ? " " + Texte.EntwurfEtagenAngelegt(etagenNeu) : "");
        return null;
    }

    /// <summary>Gruppen der Teile links (Reihenfolge der Anzeige).</summary>
    public static readonly (string Name, string Tipp, Func<Bauteile.Ausrichtung, bool> Passt)[] Gruppen =
    [
        (Texte.EntwurfGruppeWaende, Texte.TippEntwurfWaende, a => a.Art is Bauteile.Art.Wand or Bauteile.Art.Block),
        (Texte.EntwurfGruppeEcken, Texte.TippEntwurfEcken, a => a.Art == Bauteile.Art.Ecke),
        (Texte.EntwurfGruppeTueren, Texte.TippEntwurfTueren, a => a.Art == Bauteile.Art.Tuer),
        (Texte.EntwurfGruppeDaecher, Texte.TippEntwurfDaecher, a => a.Art == Bauteile.Art.Dach),
        (Texte.EntwurfGruppeDetails, Texte.TippEntwurfDetails, a => a.Art is Bauteile.Art.Detail or Bauteile.Art.DachDetail),
    ];

    /// <summary>Alle Gruppen links mit ihren Teilen (Kennung, Ausrichtung), je Gruppe nach dem Anzeigenamen; zuletzt Industrie und Aufsaetze.</summary>
    public static List<(string Name, string Tipp, List<(string Id, Bauteile.Ausrichtung A)> Teile)> TeileNachGruppen()
    {
        static List<(string, Bauteile.Ausrichtung)> Sortiert(IEnumerable<(string Id, Bauteile.Ausrichtung A)> t) =>
            [.. t.OrderBy(p => p.A.Anzeige, StringComparer.CurrentCulture)];
        var aus = Gruppen.Select(g => (g.Name, g.Tipp, Sortiert(Bauteile.Tabelle.Where(p => g.Passt(p.Value)).Select(p => (Bauteile.Praefix + p.Key, p.Value))))).ToList();
        aus.Add((Texte.EntwurfGruppeIndustrie, Texte.TippEntwurfIndustrie, Sortiert(Bauteile.TabelleHalle.Select(p => (Bauteile.PraefixHalle + p.Key, p.Value)))));
        aus.Add((Texte.EntwurfGruppeAufsaetze, Texte.TippEntwurfAufsaetze, Sortiert(Bauteile.TabelleAufsatz.Select(p => (Bauteile.PraefixAufsatz + p.Key, p.Value)))));
        return aus;
    }
}
