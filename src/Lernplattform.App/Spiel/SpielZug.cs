using Lernplattform.Core.Pakete;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle A 0.88.0 (Inhaltspakete W2, Weisung P12-296, Plan P12-175 Abschnitte 3 und 5, Nico 1a): Fahrplan am Bahnhof und seine
/// Knoepfe. Der Fahrplan nennt Stadt 1 und jede Stadt der Paketliste (geladen oder angeboten). Fehlt ein Paket, laedt der Knopf
/// „Paket fehlt (…) – Laden“ es ueber denselben Weg wie die Karte in den Optionen (<see cref="PaketDienst.MobilFrage"/>, dann
/// <see cref="PaketVerwaltung.LadenAsync"/>); nichts laedt von allein, gesucht wird nur auf Knopfdruck.
/// </summary>
public static class SpielZug
{
    /// <summary>
    /// Die Staedte im Fahrplan; <paramref name="gut"/> sagt, ob die Stadt eines geladenen Pakets laedt. A 1.67.0 (Weisung GU-45b
    /// Punkt 1 = a): das Godot-Spiel bekommt diese Liste mit der Uebergabe (<c>GodotZug.MitFahrplan</c>, dort mit „gut“ = ja; das
    /// Spiel prueft die Stadt beim Bau selbst und zeigt sonst „fehlerhaft“).
    /// </summary>
    public static IReadOnlyList<FahrplanStadt> Fahrplan(Func<string, bool> gut)
    {
        var verwaltung = PaketDienst.Verwaltung;
        var liste = new List<FahrplanStadt>
        {
            new(null, ZugTexte.Stadt1, true, verwaltung.Gesucht is null && !Laedt ? (StadtSpiel.AktionPaketSuchen, ZugTexte.Suchen) : null),
        };
        // Sammelliste 376: nur Pakete, deren Art als Stadt bekannt ist (sonst nur in den Optionen)
        foreach (var z in verwaltung.Zeilen().Where(z => z.ImFahrplan))
        {
            switch (z.Zustand)
            {
                case PaketZustand.Geladen:
                    liste.Add(gut(z.Kennung) ? new(z.Kennung, z.Name, true)
                        : new(z.Kennung, z.Name, false, null, ZugTexte.Format(ZugTexte.Fehlerhaft, z.Name)));
                    break;
                case PaketZustand.NeuerStand:
                    liste.Add(new(z.Kennung, z.Name, gut(z.Kennung),
                        Laedt ? null : (StadtSpiel.AktionPaketLaden + z.Kennung, ZugTexte.Format(ZugTexte.NeuerStand, z.Name))));
                    break;
                case PaketZustand.NichtGeladen:
                    liste.Add(new(z.Kennung, z.Name, false,
                        Laedt ? null : (StadtSpiel.AktionPaketLaden + z.Kennung, ZugTexte.Format(ZugTexte.PaketFehlt, z.Name, PaketTexte.Mb(z.Groesse)))));
                    break;
                default:
                    // fehlerhaft: Grund steht in den Optionen
                    liste.Add(new(z.Kennung, z.Name, false, null, ZugTexte.Format(ZugTexte.Fehlerhaft, z.Name)));
                    break;
            }
        }
        return liste;
    }

    /// <summary>Laedt gerade ein Paket vom Bahnhof aus (dann keine Lade-Knoepfe).</summary>
    public static bool Laedt { get; private set; }

    /// <summary>
    /// A 1.67.0 (GU-45b Punkt 1): ein Knopf des Fahrplans im Godot-Spiel („Paket fehlt (…) – Laden“, „Weitere Städte suchen“),
    /// ausgefuehrt von der App nach der Runde (das Laden braucht Netz und die Rueckfrage am Handy). Rueckgabe: die Zeile, die das
    /// Spiel am Bahnhof zeigt (wie die alte Spielseite nach dem Knopf), null = keine.
    /// </summary>
    public static async Task<string?> GodotKnopfAsync(string aktion)
    {
        string? zeile = null;
        if (aktion.StartsWith(StadtSpiel.AktionPaketLaden, StringComparison.Ordinal))
        {
            var ergebnis = await LadenAsync(aktion[StadtSpiel.AktionPaketLaden.Length..], z => zeile = z, () => { });
            return ergebnis == PaketTexte.Abgebrochen ? null : zeile;
        }
        if (aktion == StadtSpiel.AktionPaketSuchen && !Laedt)
        {
            Laedt = true;
            try
            {
                await Task.Run(() => PaketDienst.Verwaltung.SuchenAsync());
            }
            finally
            {
                Laedt = false;
            }
            return PaketDienst.Verwaltung.SuchFehler;
        }
        return null;
    }

    private static async Task<string?> LadenAsync(string kennung, Action<string> zeigen, Action nachher)
    {
        if (Laedt)
        {
            return null;
        }
        var verwaltung = PaketDienst.Verwaltung;
        if (verwaltung.Zeilen().FirstOrDefault(z => z.Kennung == kennung && z.Angebot is not null) is null)
        {
            await Task.Run(() => verwaltung.SuchenAsync());
        }
        if (verwaltung.Zeilen().FirstOrDefault(z => z.Kennung == kennung) is not { Angebot: { } angebot } zeile)
        {
            var grund = verwaltung.SuchFehler ?? PaketTexte.KeineVerbindung;
            zeigen(grund);
            return grund;
        }
        if (PaketDienst.MobilFrage(zeile) is { } frage && !await frage)
        {
            return PaketTexte.Abgebrochen;
        }
        Laedt = true;
        string? ergebnis;
        try
        {
            zeigen(ZugTexte.Format(ZugTexte.Laedt, zeile.Name));
            ergebnis = await Task.Run(() => verwaltung.LadenAsync(angebot, null, CancellationToken.None));
        }
        finally
        {
            Laedt = false;
        }
        nachher();
        zeigen(ergebnis ?? ZugTexte.Format(ZugTexte.Geladen, zeile.Name));
        return ergebnis;
    }
}
