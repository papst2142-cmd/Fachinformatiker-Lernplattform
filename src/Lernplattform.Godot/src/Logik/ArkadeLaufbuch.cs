using System.Globalization;
using System.Text.Json;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.68.4 (Weisung EE-W56e, Nico 30.12.2026 21:45-21:49): Laufbuch der Arkade-Spiele fuer den eigenen Arkade-Bericht. Je Spiel die Zahl
/// der Starts und der erkannten Abstuerze, die letzten Protokollzeilen des Spiels und eine Marke "Spiel X laeuft": beim Start geschrieben,
/// beim sauberen Ende geloescht. Ist sie beim naechsten Start der App noch da, ist das Spiel (oder die App mit ihm) abgestuerzt
/// (<see cref="AbsturzPruefen"/>). Ohne Godot, damit die Tests es pruefen; nie eine Ausnahme nach aussen (das Laufbuch darf kein Spiel
/// stoeren). Ort: <c>user://arkade/</c> (neben den Spielstaenden, keine Lerndaten).
/// </summary>
public sealed class ArkadeLaufbuch(string ordner)
{
    public const string MarkeDatei = "laeuft.txt";
    public const string BuchDatei = "laufbuch.json";
    public const string AbsturzDatei = "letzter_absturz.txt";
    public const string ProtokollDatei = "protokoll.log";

    /// <summary>Hoechstens so viele Zeilen je Spielprotokoll (beim Ueberschreiten wird auf <see cref="ProtokollRest"/> gekuerzt).</summary>
    public const int ProtokollHoechst = 400;
    public const int ProtokollRest = 300;

    /// <summary>Zaehler eines Spiels.</summary>
    public sealed record Eintrag(int Starts, int Abstuerze, string? LetzterStart, string? LetzterAbsturz);

    public string Ordner => ordner;

    /// <summary>Alle Zaehler (leer, wenn noch nichts gezaehlt oder die Datei unlesbar ist).</summary>
    public Dictionary<string, Eintrag> Lesen()
    {
        try
        {
            var pfad = Path.Combine(ordner, BuchDatei);
            if (File.Exists(pfad) && JsonSerializer.Deserialize<Dictionary<string, Eintrag>>(File.ReadAllText(pfad)) is { } buch)
            {
                return new(buch, StringComparer.Ordinal);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
        }
        return new(StringComparer.Ordinal);
    }

    /// <summary>Ein Spiel startet: Start zaehlen, Marke setzen.</summary>
    public void Gestartet(string kennung, DateTime zeit)
    {
        Sicher(() =>
        {
            var buch = Lesen();
            var alt = buch.GetValueOrDefault(kennung) ?? new Eintrag(0, 0, null, null);
            buch[kennung] = alt with { Starts = alt.Starts + 1, LetzterStart = Zeit(zeit) };
            Schreiben(buch);
            File.WriteAllText(Path.Combine(ordner, MarkeDatei), kennung + "\t" + Zeit(zeit) + "\n");
        });
        Protokoll(kennung, "Start", zeit);
    }

    /// <summary>Das Spiel ist sauber zu Ende (oder wurde verlassen): Marke loeschen.</summary>
    public void SauberBeendet(string kennung, DateTime zeit)
    {
        Sicher(() =>
        {
            if (MarkeLesen() is { } marke && marke.Kennung == kennung)
            {
                File.Delete(Path.Combine(ordner, MarkeDatei));
            }
        });
        Protokoll(kennung, "Ende (sauber)", zeit);
    }

    /// <summary>
    /// Beim Start der App: liegt noch eine Marke, ist das Spiel beim letzten Mal nicht sauber zu Ende gegangen. Dann den Absturz zaehlen,
    /// ihn in <see cref="AbsturzDatei"/> festhalten (fuer den Bericht), die Marke loeschen und die Kennung liefern; sonst null.
    /// </summary>
    public string? AbsturzPruefen(DateTime zeit)
    {
        string? kennung = null;
        Sicher(() =>
        {
            if (MarkeLesen() is not { } marke)
            {
                return;
            }
            kennung = marke.Kennung;
            var buch = Lesen();
            var alt = buch.GetValueOrDefault(marke.Kennung) ?? new Eintrag(0, 0, null, null);
            buch[marke.Kennung] = alt with { Abstuerze = alt.Abstuerze + 1, LetzterAbsturz = marke.Gestartet };
            Schreiben(buch);
            File.WriteAllText(Path.Combine(ordner, AbsturzDatei),
                "Spiel: " + marke.Kennung + "\nGestartet: " + marke.Gestartet + "\nErkannt beim naechsten Start der App: " + Zeit(zeit) + "\n");
            File.Delete(Path.Combine(ordner, MarkeDatei));
        });
        if (kennung is not null)
        {
            Protokoll(kennung, "Absturz erkannt (Marke vom letzten Start lag noch)", zeit);
        }
        return kennung;
    }

    /// <summary>Text des letzten erkannten Absturzes (null = keiner).</summary>
    public string? LetzterAbsturz()
    {
        try
        {
            var pfad = Path.Combine(ordner, AbsturzDatei);
            return File.Exists(pfad) ? File.ReadAllText(pfad) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Eine Zeile ins Protokoll des Spiels (mit Zeit); haelt hoechstens <see cref="ProtokollHoechst"/> Zeilen.</summary>
    public void Protokoll(string kennung, string zeile, DateTime zeit)
    {
        Sicher(() =>
        {
            var pfad = ProtokollPfad(kennung);
            Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
            File.AppendAllText(pfad, Zeit(zeit) + " " + zeile.Replace('\n', ' ').Replace('\r', ' ') + "\n");
            if (new FileInfo(pfad).Length > 64 * 1024 || File.ReadLines(pfad).Count() > ProtokollHoechst)
            {
                var zeilen = File.ReadAllLines(pfad);
                File.WriteAllLines(pfad, zeilen[Math.Max(0, zeilen.Length - ProtokollRest)..]);
            }
        });
    }

    /// <summary>Die letzten <paramref name="anzahl"/> Zeilen des Spielprotokolls.</summary>
    public IReadOnlyList<string> ProtokollLesen(string kennung, int anzahl)
    {
        try
        {
            var pfad = ProtokollPfad(kennung);
            if (!File.Exists(pfad))
            {
                return [];
            }
            var zeilen = File.ReadAllLines(pfad);
            return zeilen[Math.Max(0, zeilen.Length - anzahl)..];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private string ProtokollPfad(string kennung) => Path.Combine(ordner, kennung, ProtokollDatei);

    private (string Kennung, string Gestartet)? MarkeLesen()
    {
        var pfad = Path.Combine(ordner, MarkeDatei);
        if (!File.Exists(pfad))
        {
            return null;
        }
        var teile = File.ReadAllText(pfad).Trim().Split('\t', 2);
        return teile[0].Length == 0 ? null : (teile[0], teile.Length > 1 ? teile[1] : "?");
    }

    private void Schreiben(Dictionary<string, Eintrag> buch)
    {
        Directory.CreateDirectory(ordner);
        var pfad = Path.Combine(ordner, BuchDatei);
        File.WriteAllText(pfad + ".neu", JsonSerializer.Serialize(buch, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(pfad + ".neu", pfad, true);
    }

    private void Sicher(Action tun)
    {
        try
        {
            Directory.CreateDirectory(ordner);
            tun();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
        }
    }

    private static string Zeit(DateTime zeit) => zeit.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}
