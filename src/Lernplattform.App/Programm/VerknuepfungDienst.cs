#if !GODOT
using Avalonia.Platform;
#endif
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Linux;
using Lernplattform.Core.Texte;
#if !GODOT
using Lernplattform.Views;
#endif
using Aktuell = Lernplattform.Aktualisierung.Aktualisierung;

namespace Lernplattform.Programm;

/// <summary>
/// Phase 6 W2 (VE5): Linux-Verknuepfung wie fisi_verknuepfung.py (create_and_report, should_ask) und
/// maybe_ask_shortcut (app_gui 10905). Nur unter Linux im installierten AppImage; der Merker
/// desktop_verknuepfung wird nur ueber Einstellungen.Aendern geschrieben (Zustand.Aendere).
/// </summary>
public static class VerknuepfungDienst
{
    private static readonly Lazy<VerknuepfungUmgebung> Echt = new(() => VerknuepfungUmgebung.Echt(Symbol));

    private static readonly Lazy<bool> Moeglich = new(() =>
    {
        if (!OperatingSystem.IsLinux())
        {
            return false;
        }
        try
        {
            return Verknuepfung.Unterstuetzt(true, Aktuell.Quelle?.Invoke().Installiert ?? false, Echt.Value.AppImage);
        }
        catch (Exception)
        {
            return false;
        }
    });

#if GODOT
    /// <summary>Eine Engine U6 (EE-W34): im Godot-Teil setzt der Lernteil, ob nie gefragt wird (Proben, wie MainView.AutoModus).</summary>
    public static bool Aus { get; set; } = true;

    /// <summary>Dialog mit Titel, Text und Knoepfen (Godot-Teil: Dialoge.Zeigen).</summary>
    public static Func<string, string, string[], Task<int>>? Anzeige { get; set; }

    private static Task<int> Zeigen(string titel, string text, params string[] knoepfe) =>
        Anzeige?.Invoke(titel, text, knoepfe) ?? Task.FromResult(-1);

    private const string OkKnopf = GodotLernen.Seiten.Dialoge.Ok;
#else
    private static bool Aus => MainView.AutoModus;

    private static Task<int> Zeigen(string titel, string text, params string[] knoepfe) => Dialog.Zeigen(titel, text, knoepfe);

    private const string OkKnopf = Dialog.Ok;
#endif

    /// <summary>Knopf und Rueckfrage zeigen (Linux, installiertes AppImage).</summary>
    public static bool Unterstuetzt => Moeglich.Value;

    /// <summary>Umgebung fuer Knopf und Rueckfrage (Start ohne Bedienung: nie gebraucht, dort wird nichts angelegt).</summary>
    public static VerknuepfungUmgebung Umgebung => Echt.Value;

    /// <summary>Zeile neben dem Knopf (W2-2, W2-3).</summary>
    public static string StatusText() => Verknuepfung.StatusText(Umgebung);

    /// <summary>
    /// create_and_report(): anlegen oder erneuern; bei Erfolg Merker "erledigt". Text mit Umbruchstellen in Pfaden.
    /// Sammelliste 77 (Weisung P8-3): Das Anlegen (xdg-user-dir und gio je bis 5 s) laeuft im Hintergrund, die
    /// Oberflaeche bleibt bedienbar; der Merker wird danach wieder auf dem Oberflaechen-Thread gesetzt.
    /// </summary>
    public static async Task<string> AnlegenUndMeldenAsync()
    {
        try
        {
            var umgebung = Umgebung;
            var ergebnis = await Task.Run(() => Verknuepfung.Anlegen(umgebung));
            if (ergebnis.Ok)
            {
                Zustand.Aendere(werte => Verknuepfung.Setzen(werte, Verknuepfung.Erledigt));
            }
            return Brechbar(ergebnis.Text);
        }
        catch (Exception e)
        {
            Fehlerprotokoll.Schreiben(e);
            return VerknuepfungTexte.Fehler.Replace("%s", e.GetType().Name, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// maybe_ask_shortcut(): beim Start nach Ausbildungsfrage und Rundgang einmal fragen (Ja / Nein / Nicht mehr
    /// fragen). "Ja" zeigt das Ergebnis mit OK, "Nicht mehr fragen" setzt den Merker "nie", "Nein" fragt beim
    /// naechsten Start wieder. Bei nur lesbaren Einstellungen und im Start ohne Bedienung nie.
    /// </summary>
    public static async Task StartFrageAsync()
    {
        try
        {
            if (Aus || !Unterstuetzt || Zustand.Einstellungen.NurAnzeige || !Verknuepfung.SollFragen(Zustand.Werte, Umgebung))
            {
                return;
            }
            var wahl = await Zeigen(VerknuepfungTexte.FrageTitel, VerknuepfungTexte.FrageText,
                VerknuepfungTexte.Ja, VerknuepfungTexte.Nein, VerknuepfungTexte.NieFragen);
            if (wahl == 0)
            {
                var text = await AnlegenUndMeldenAsync();
                Geaendert?.Invoke();
                await Zeigen(VerknuepfungTexte.FrageTitel, text, OkKnopf);
            }
            else if (wahl == 2)
            {
                Zustand.Aendere(werte => Verknuepfung.Setzen(werte, Verknuepfung.Nie));
            }
        }
        catch (Exception e)
        {
            Fehlerprotokoll.Schreiben(e);
        }
    }

    /// <summary>Nach "Ja" in der Rueckfrage: die Zeile in den Optionen neu zeigen (settings_view.lbl_shortcut).</summary>
    public static event Action? Geaendert;

    /// <summary>Lange Pfade duerfen nach "/" und "-" umbrechen (U+200B ohne Breite), sonst trennt die Layoutpruefung Woerter.</summary>
    public static string Brechbar(string text)
    {
        var aus = new System.Text.StringBuilder(text.Length * 2);
        foreach (var zeichen in text)
        {
            aus.Append(zeichen);
            if (zeichen is '/' or '-')
            {
                aus.Append('​');
            }
        }
        return aus.ToString();
    }

    private static byte[]? Symbol()
    {
        try
        {
#if GODOT
            // Godot-Teil: dasselbe Symbol als eingebettete Datei (Lernplattform.Godot.csproj, LogicalName symbol/icon.png)
            using var strom = typeof(VerknuepfungDienst).Assembly.GetManifestResourceStream("symbol/icon.png")
                ?? throw new FileNotFoundException("symbol/icon.png");
#else
            using var strom = AssetLoader.Open(new Uri("avares://Lernplattform.App/Assets/icon.png"));
#endif
            using var puffer = new MemoryStream();
            strom.CopyTo(puffer);
            return puffer.ToArray();
        }
        catch (Exception)
        {
            return null;
        }
    }
}
