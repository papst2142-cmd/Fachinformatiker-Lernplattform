using System.Text;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Texte;
using Lernplattform.GodotLernen.Seiten;
using Lernplattform.GodotTeil;
using Lernplattform.Programm;
using Update = Lernplattform.Aktualisierung.Aktualisierung;

namespace Lernplattform.GodotLernen;

/// <summary>
/// A 1.68.4 (Weisung EE-W56e): App-Seite des Arkade-Berichts. Haelt das Laufbuch (<see cref="ArkadeLaufbuch"/> unter
/// <c>user://arkade/</c>), fragt beim Start der App nach einem erkannten Absturz und sendet den Arkade-Bericht ueber dieselbe befristete
/// Strecke wie der heutige Bericht (<see cref="BerichtVersand.Ablegen"/>, eigener Dateiname <see cref="ArkadeBericht.DateiName"/>).
/// Godot liefert Geraet und Grafik (OS, RenderingServer); gerechnet wird in <see cref="ArkadeBericht"/> (ohne Godot, mit Tests).
/// </summary>
internal static class ArkadeDienst
{
    private static ArkadeLaufbuch? _laufbuch;

    public static ArkadeLaufbuch Laufbuch => _laufbuch ??= new ArkadeLaufbuch(ProjectSettings.GlobalizePath("user://arkade"));

    /// <summary>Ordner der Pakete, sobald die Arkade-Seite ihn bestimmt hat (sonst null).</summary>
    public static string? PaketOrdner { get; set; }

    /// <summary>Letzter Startfehler dieses Laufs (Spiel, Text, Grund) fuer den Bericht.</summary>
    public static string? LetzterStartfehler { get; set; }

    /// <summary>Zeile ins Godot-Protokoll und ins Protokoll des Spiels.</summary>
    public static void Zeile(string kennung, string zeile)
    {
        GD.Print(zeile);
        Laufbuch.Protokoll(kennung, zeile, DateTime.Now);
    }

    /// <summary>Beim Start der App: Absturz beim letzten Mal? Dann fragen (Senden / Spaeter), nie still, nie ohne Knopf.</summary>
    public static async Task AbsturzFragen(Node wirt, Palette p)
    {
        if (Laufbuch.AbsturzPruefen(DateTime.Now) is not { } kennung)
        {
            return;
        }
        var titel = ArkadeListe.Spiele.FirstOrDefault(s => s.Kennung == kennung)?.Titel ?? kennung;
        GD.Print("LERNPROBE arkade absturz_erkannt=" + kennung + " hinweis=sichtbar");
        var wahl = await Dialoge.Zeigen(wirt, p, ArkadeBericht.AbsturzTitel, string.Format(System.Globalization.CultureInfo.InvariantCulture,
            ArkadeBericht.AbsturzFrage, titel), [BerichtSendenTexte.Senden, ArkadeBericht.Spaeter]);
        GD.Print("LERNPROBE arkade absturz_hinweis wahl=" + (wahl == 0 ? "senden" : "spaeter"));
        if (wahl == 0)
        {
            await BerichtSenden(wirt, p);
        }
    }

    /// <summary>Knopf "Bericht senden (Arkade-Spiele)": Rueckfrage, Versand, Rueckmeldung.</summary>
    public static Task BerichtSenden(Node wirt, Palette p)
    {
        var geraetZeilen = GeraetZeilen();
        var pc = !OperatingSystem.IsAndroid();
        var logs = ProjectSettings.GlobalizePath("user://logs");   // Godot-Aufrufe im Oberflaechen-Faden, der Bau laeuft im Hintergrund
        _ = Laufbuch;
        return BerichtSendenDialog.Zeigen(wirt, p, ArkadeBericht.RueckfrageTitel, ArkadeBericht.Rueckfrage, beschreibung =>
        {
            var zeit = DateTime.Now;
            var geraet = Hardware.GeraetArt(pc);
            var text = BerichtVersand.Inhalt(BerichtText(zeit, geraet, geraetZeilen, logs), beschreibung);
            return BerichtVersand.Ablegen(Encoding.UTF8.GetBytes(text), n => ArkadeBericht.DateiName(zeit, geraet, Update.Anzeige, n),
                "Arkade-Bericht " + geraet + " " + Update.Anzeige);
        });
    }

    /// <summary>Den Bericht bauen (im Hintergrund aufrufbar; <paramref name="geraetZeilen"/> vorher im Oberflaechen-Faden holen).</summary>
    public static string BerichtText(DateTime zeit, string geraet, IReadOnlyList<string> geraetZeilen, string logs)
    {
        var ordner = PaketOrdner;
        var spiele = ArkadeListe.Spiele.Select(s => new ArkadeBerichtSpiel(s.Kennung, s.Titel, PaketText(ordner, s.Kennung))).ToList();
        return ArkadeBericht.Bauen(zeit, Update.Anzeige, geraet, geraetZeilen, spiele, Laufbuch, LetzterStartfehler, GodotProtokolle(logs));
    }

    /// <summary>Im Oberflaechen-Faden: Geraet, System, Grafik (Godot-Bausteine OS, DisplayServer, RenderingServer).</summary>
    public static List<string> GeraetZeilen()
    {
        var z = new List<string>();
        try
        {
            z.Add("System: " + OS.GetName() + " " + OS.GetVersion() + ", Modell " + OS.GetModelName() + ", Prozessor " + OS.GetProcessorName());
            z.Add("Godot: " + Engine.GetVersionInfo()["string"].AsString());
            z.Add("Grafik: " + RenderingServer.GetVideoAdapterVendor() + " " + RenderingServer.GetVideoAdapterName() + ", "
                + RenderingServer.GetVideoAdapterApiVersion() + ", Weg " + RenderingServer.GetCurrentRenderingMethod());
            var s = DisplayServer.WindowGetCurrentScreen();
            z.Add("Bildschirm: " + DisplayServer.ScreenGetSize(s) + ", Fenster " + DisplayServer.WindowGetSize() + ", Dichte "
                + DisplayServer.ScreenGetDpi(s) + " dpi, Ausrichtung " + DisplayServer.ScreenGetOrientation(s));
        }
        catch (Exception e)
        {
            z.Add("Geräteangaben unvollständig: " + e.GetType().Name);
        }
        return z;
    }

    private static string PaketText(string? ordner, string kennung)
    {
        if (ordner is null)
        {
            return "Arkade-Seite in diesem Lauf nicht geöffnet";
        }
        var pfad = Path.Combine(ordner, kennung);
        var befund = ArkadePaket.Pruefen(pfad, kennung, LernArkadeStart.AppVersion());
        var pck = Path.Combine(pfad, ArkadePaket.InhaltDatei);
        var groesse = File.Exists(pck) ? new FileInfo(pck).Length : -1;
        return befund.Status + ", Stand " + (befund.Kopf?.Stand.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "?")
            + ", Prüfsumme " + (befund.Kopf?.Pruefsumme is { Length: >= 12 } summe ? summe[..12] : "?") + ", spiel.pck "
            + groesse.ToString(System.Globalization.CultureInfo.InvariantCulture) + " Byte, Grund " + befund.Grund;
    }

    /// <summary>Godots Protokoll dieses Laufs und das letzte aeltere (Godot dreht die Dateien unter user://logs selbst).</summary>
    private static List<(string, IReadOnlyList<string>)> GodotProtokolle(string ordner)
    {
        var liste = new List<(string, IReadOnlyList<string>)>();
        try
        {
            if (!Directory.Exists(ordner))
            {
                return liste;
            }
            foreach (var f in new DirectoryInfo(ordner).GetFiles("*.log").OrderByDescending(f => f.LastWriteTimeUtc).Take(2))
            {
                using var strom = new FileStream(f.FullName, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var leser = new StreamReader(strom);
                liste.Add((f.Name, leser.ReadToEnd().Split('\n').Select(z => z.TrimEnd('\r')).ToList()));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
        return liste;
    }
}
