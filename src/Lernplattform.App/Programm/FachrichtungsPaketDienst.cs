using Lernplattform.Core.Pakete;
using Lernplattform.Core.Texte;
#if !GODOT
using Lernplattform.Views;
#endif

namespace Lernplattform.Programm;

/// <summary>
/// Welle A 0.91.0 (Weisung P12-300, Nico 1b 2c 3a, Zusatz a): Ablaeufe der Fachrichtungs-Pakete ausserhalb der Karte
/// „Inhaltspakete“: Laden aus dem Hinweis oben in der Lernansicht und aus der Rueckfrage, wenn einer Fachrichtung alle Inhalte
/// fehlen (Vorbereitung 386; die App 0.91.0 bringt FIAE, FIDP und FIDV noch selbst mit), und der Hinweis nach einem Abgleich. Nichts
/// laedt von allein; am Handy ohne WLAN zuerst die Rueckfrage mit der Groesse. Der Lernstand wird nie geaendert.
/// </summary>
public static class FachrichtungsPaketDienst
{
    private static readonly HashSet<string> Gezeigt = new(StringComparer.Ordinal);

#if GODOT
    /// <summary>U1-4 (EE-W34): im Godot-Teil zeigt der Lernteil die Rueckfragen (Dialoge); ohne Anzeige gilt der letzte Knopf.</summary>
    public static Func<string, string, string[], Task<int>>? Anzeige { get; set; }

    /// <summary>U1-4: ist gerade ein Dialog offen (dann kein Hinweis beim Start)?</summary>
    public static Func<bool>? DialogOffen { get; set; }

    private static class Dialog
    {
        public const string Ok = "OK";

        public static object? Offen => DialogOffen?.Invoke() == true ? Ok : null;

        public static Task<int> Zeigen(string titel, string text, params string[] knoepfe) =>
            Anzeige?.Invoke(titel, text, knoepfe) ?? Task.FromResult(knoepfe.Length - 1);
    }
#endif

    /// <summary>
    /// Hinweis oben in der Lernansicht (Nico 3a): ein neuerer Stand des Pakets der Sicht ist angeboten (letzte Suche) und der
    /// Hinweis zu diesem Stand wurde in diesem Programmlauf noch nicht gezeigt. null = kein Hinweis.
    /// </summary>
    public static (string Fachrichtung, PaketAngebot Angebot)? Hinweis()
    {
        var sicht = Zustand.Sicht;
        foreach (var (fr, angebot) in PaketDienst.Verwaltung.NeueFachrichtungsStaende())
        {
            if (fr == sicht && !Gezeigt.Contains(fr + ":" + angebot.Stand))
            {
                return (fr, angebot);
            }
        }
        return null;
    }

    /// <summary>Der Hinweis zu diesem Stand ist gezeigt (einmal je Programmlauf).</summary>
    public static void HinweisGezeigt(string fachrichtung, long stand) => Gezeigt.Add(fachrichtung + ":" + stand);

    /// <summary>Text des Hinweises (Nico 3a).</summary>
    public static string HinweisText(string fachrichtung, PaketAngebot angebot) =>
        PaketTexte.Format(PaketTexte.FrHinweisNeu, PaketTexte.Fr(fachrichtung), angebot.Stand, PaketTexte.Mb(angebot.Groesse));

    /// <summary>
    /// Laedt das Fachrichtungs-Paket (Angebot der letzten Suche, sonst wird erst gesucht); am Handy ohne WLAN vorher die
    /// Rueckfrage mit der Groesse. Danach werden die Inhalte neu gebildet. null = geladen, sonst der Grund.
    /// </summary>
    public static async Task<string?> LadenAsync(string fachrichtung)
    {
        var v = PaketDienst.Verwaltung;
        var kennung = FachrichtungsPaket.Kennung(fachrichtung);
        if (v.Angebote.All(a => a.Kennung != kennung))
        {
            await Task.Run(() => v.SuchenAsync());
        }
        if (v.Zeilen().FirstOrDefault(z => z.Kennung == kennung && z.Angebot is not null) is not { Angebot: { } angebot } zeile)
        {
            return v.SuchFehler ?? PaketTexte.KeineAngebote;
        }
        if (PaketDienst.MobilFrage(zeile) is { } frage && !await frage)
        {
            return PaketTexte.Abgebrochen;
        }
        var grund = await Task.Run(() => v.LadenAsync(angebot, null, CancellationToken.None));
        if (grund is null)
        {
            await Zustand.PaketeNeu(fachrichtung);
        }
        return grund;
    }

    /// <summary>
    /// Rueckfrage, wenn der Fachrichtung alle Inhalte fehlen (Weisung P12-300 Punkt 4, wortgleich): „Für FIAE fehlt das
    /// Fachrichtungs-Paket (1,2 MB). Jetzt laden?“ mit „Laden“ und „Später“. Ohne Verbindung ein Hinweis. Nie ein Absturz.
    /// </summary>
    public static async Task FehltAsync(string fachrichtung) => await FehltAsync(fachrichtung, FehltArt.Fehlt);

    /// <summary>Welle A 1.30.0 (Entwurf 484): welche Rueckfrage kommt, wenn der Fachrichtung die Inhalte fehlen.</summary>
    public enum FehltArt
    {
        /// <summary>Wie bisher: „Fachrichtungs-Paket fehlt“ (Wechsel in den Optionen, FIAE/FIDP/FIDV beim Start).</summary>
        Fehlt,

        /// <summary>Bild 2: direkt nach der Wahl der Fachrichtung („Inhalte für FISI laden“).</summary>
        NachWahl,

        /// <summary>Bild 6: bestehende FISI-Nutzer beim ersten Start nach dem Update („FISI-Inhalte laden“).</summary>
        Bestand,
    }

    /// <summary>Titel und Text der Rueckfrage (wortgleich Entwurf 484 Bild 2 und 6, sonst wie bisher).</summary>
    public static (string Titel, string Text) FehltFrage(string fachrichtung, FehltArt art, long groesse)
    {
        var fr = PaketTexte.Fr(fachrichtung);
        var mb = PaketTexte.Mb(groesse);
        return art switch
        {
            FehltArt.NachWahl => (PaketTexte.Format(PaketTexte.FrNachWahlTitel, fr), PaketTexte.Format(PaketTexte.FrNachWahlFrage, fr, mb)),
            FehltArt.Bestand => (PaketTexte.Format(PaketTexte.FrBestandTitel, fr), PaketTexte.Format(PaketTexte.FrBestandFrage, fr, mb)),
            _ => (PaketTexte.FrFehltTitel, PaketTexte.Format(PaketTexte.FrFehltFrage, fr, mb)),
        };
    }

    private static string? _nachWahl;

    /// <summary>
    /// Welle A 1.30.0 (Entwurf 484 Bild 2): direkt nach der Wahl der Fachrichtung (erster Start oder Knopf „Fachrichtung wählen“)
    /// die Rueckfrage „Inhalte für … laden“, wenn ihr die Inhalte fehlen. Danach fragt der Wechsel der Sicht nicht noch einmal.
    /// </summary>
    public static async Task NachWahlAsync(string fachrichtung)
    {
        if (!Zustand.Aktuell.Fehlt(fachrichtung))
        {
            return;
        }
        _nachWahl = fachrichtung;
        await FehltAsync(fachrichtung, FehltArt.NachWahl);
    }

    /// <summary>Kam zu dieser Fachrichtung gerade die Rueckfrage nach der Wahl? Gilt fuer den naechsten Wechsel der Sicht einmal.</summary>
    public static bool NachWahlGefragt(string fachrichtung)
    {
        var gefragt = _nachWahl == fachrichtung;
        _nachWahl = null;
        return gefragt;
    }

    /// <summary>Die Rueckfrage nach der Wahl ist abgeschlossen (nach dem Pruefen der Sicht), sie unterdrueckt nichts mehr.</summary>
    public static void NachWahlVergessen() => _nachWahl = null;

    /// <summary>Rueckfrage der Art <paramref name="art"/> (siehe <see cref="FehltArt"/>); ohne Verbindung der Hinweis (Bild 4).</summary>
    public static async Task FehltAsync(string fachrichtung, FehltArt art)
    {
        try
        {
            // Welle A 1.5.0 (Nico 1a): wer die Rueckfrage zu dieser Fachrichtung gesehen hat, bekommt sie beim Start nicht noch einmal
            Gefragt(fachrichtung);
            var v = PaketDienst.Verwaltung;
            var kennung = FachrichtungsPaket.Kennung(fachrichtung);
            if (v.Angebote.All(a => a.Kennung != kennung))
            {
                await Task.Run(() => v.SuchenAsync());
            }
            var fr = PaketTexte.Fr(fachrichtung);
            if (v.Angebote.FirstOrDefault(a => a.Kennung == kennung) is not { } angebot)
            {
                await Dialog.Zeigen(PaketTexte.FrFehltTitel, PaketTexte.Format(PaketTexte.FrFehltOhneNetz, fr), Dialog.Ok);
                return;
            }
            var (titel, text) = FehltFrage(fachrichtung, art, angebot.Groesse);
            if (await Dialog.Zeigen(titel, text, PaketTexte.Laden, PaketTexte.Spaeter) != 0)
            {
                return;
            }
            if (await LadenAsync(fachrichtung) is { } grund && grund != PaketTexte.Abgebrochen)
            {
                await Dialog.Zeigen(PaketTexte.FrFehltTitel, grund, Dialog.Ok);
            }
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
    }

    /// <summary>Welle A 1.5.0: Merker in einstellungen.json, zu welchen Fachrichtungen die Rueckfrage schon kam (Liste ae/dpa/dv, ab A 1.30.0 auch si).</summary>
    public const string GefragtSchluessel = "fachrichtungs_paket_gefragt";

    /// <summary>Kam die Rueckfrage zu <paramref name="fachrichtung"/> auf diesem Geraet schon einmal?</summary>
    public static bool SchonGefragt(System.Text.Json.Nodes.JsonObject werte, string fachrichtung) =>
        werte[GefragtSchluessel] is System.Text.Json.Nodes.JsonArray liste
        && liste.Any(w => w is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<string>(out var s) && s == fachrichtung);

    private static void Gefragt(string fachrichtung)
    {
        var einstellungen = Zustand.Einstellungen;
        if (einstellungen.NurAnzeige || SchonGefragt(einstellungen.Laden(), fachrichtung))
        {
            return;
        }
        // nur ueber Einstellungen.Aendern (nach einem Lesefehler schreibt es nichts)
        einstellungen.Aendern(werte =>
        {
            var liste = werte[GefragtSchluessel] as System.Text.Json.Nodes.JsonArray ?? [];
            if (!liste.Any(w => w is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<string>(out var s) && s == fachrichtung))
            {
                liste.Add(fachrichtung);
            }
            werte[GefragtSchluessel] = liste.DeepClone();
        });
    }

    /// <summary>
    /// Welle A 1.5.0 (Weisung P12-358, Nico 1a): beim ersten Start nach dem Update einmal die Rueckfrage, wenn der gewaehlten
    /// Fachrichtung die Inhalte fehlen (sie kommen seit A 1.5.0 nur als Paket). Danach bleibt die Karte auf der Startseite mit
    /// „Laden“. Nichts laedt von allein; der Lernstand wird nie geaendert.
    /// </summary>
    public static async Task BeimStartAsync()
    {
        try
        {
            if (await Zustand.AlleInhalte is null)
            {
                return;
            }
            var sicht = Zustand.Sicht;
            if (!Zustand.Aktuell.Fehlt(sicht) || Zustand.Einstellungen.NurAnzeige || SchonGefragt(Zustand.Einstellungen.Laden(), sicht)
                || Dialog.Offen is not null)
            {
                return;
            }
            // Welle A 1.30.0 (Entwurf 484): noch keine Fachrichtung gewaehlt = keine Rueckfrage (Karte Bild 7); FISI = Bild 6
            if (sicht == FachrichtungsPaket.BisherFachrichtung)
            {
                if (await Task.Run(() => Zustand.FachrichtungOffen))
                {
                    return;
                }
                await FehltAsync(sicht, FehltArt.Bestand);
                return;
            }
            await FehltAsync(sicht);
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
    }

    private static string? _nachAbgleichGezeigt;

    /// <summary>
    /// Nach einem Abgleich (Kurzplan P12-180 Abschnitt 4): kennt der Lernstand Szenarien oder Testprojekte, die auf diesem
    /// Geraet fehlen, oder fehlen der Sicht alle Inhalte, einmal der Hinweis aufs Fachrichtungs-Paket. Nur lesen.
    /// </summary>
    public static async Task NachAbgleichAsync()
    {
        try
        {
            if (await Zustand.AlleInhalte is not { } alle)
            {
                return;
            }
            var fehlen = await Task.Run(() => FachrichtungsPaket.FehlenNachAbgleich(Zustand.Lernstand, alle, Zustand.Aktuell, Zustand.Sicht));
            if (fehlen.Count == 0)
            {
                return;
            }
            var text = PaketTexte.Format(PaketTexte.FrNachAbgleich, string.Join(", ", fehlen.Select(PaketTexte.Fr)));
            if (text == _nachAbgleichGezeigt)
            {
                return;
            }
            _nachAbgleichGezeigt = text;
            await Dialog.Zeigen(KartenTexte.HinweisTitel, text, Dialog.Ok);
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
    }
}
