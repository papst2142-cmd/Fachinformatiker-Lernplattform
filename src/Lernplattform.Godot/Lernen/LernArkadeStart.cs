using System.Reflection;
using Godot;
using Lernplattform.GodotSpiel.Arkade;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Weisung EE-W14 (Plan EE-7 Abschnitt 2 Punkt 2): der Haken <see cref="LernStart.SpielStarten"/> an den Lader der Arkade-Grundlage.
/// Godot macht die Arbeit: <see cref="ArkadeLader.Laden"/> prueft das Paket (Pruefsumme, nur eigene Dateien, App-Version) und laedt es mit
/// <c>ProjectSettings.LoadResourcePack</c>, <see cref="ArkadeLader.Starten"/> haengt die Startszene im selben Prozess unter die Buehne der
/// Lern-Oberflaeche (Spiel fuellt den Bildschirm). Ende des Spiels (auch "Verlassen" in der Pause) = Rueckweg zur Arkade-Liste
/// (EE-W12 Antwort 2). Eigenbau hier nur das Zusammenstecken; Spielstaende liegen wie im Test-Wirt unter <c>user://arkade/&lt;kennung&gt;/</c>.
/// </summary>
internal static class LernArkadeStart
{
    /// <summary>Version der App ohne Stufe und Zusatz ("1.67.7"), gegen <c>braucht_app</c> des Pakets.</summary>
    public static string AppVersion()
    {
        var a = typeof(Lernplattform.Core.Inhalte.Lerninhalte).Assembly;
        return a.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";
    }

    /// <summary>Letzter Befund (fuer den Hinweis unter der Liste, wenn ein Paket nicht startet).</summary>
    public static ArkadeBefund? LetzterBefund { get; private set; }

    /// <summary>
    /// A 1.68.4 (EE-W54b Punkt 2, Startfehler nie still): Grund des letzten gescheiterten Starts fuer Tafel und Protokoll, mit Status,
    /// Grund der Pruefung und Ordner des Pakets; null nach einem gelungenen Start.
    /// </summary>
    public static string? LetzterGrund { get; private set; }

    public static bool Starten(ArkadeSpielEintrag spiel, string pakete, Node buehne, Action rueckweg)
    {
        var befund = ArkadeLader.Laden(Path.Combine(pakete, spiel.Kennung), spiel.Kennung, AppVersion());
        LetzterBefund = befund;
        LetzterGrund = null;
        ArkadeDienst.Zeile(spiel.Kennung, $"LERNPROBE arkade paket={befund.Status} kennung={spiel.Kennung} grund={befund.Grund}");
        if (befund.Status != ArkadeStatus.Bereit)
        {
            LetzterGrund = $"Paket {befund.Status}: {befund.Grund} (Ordner {Path.Combine(pakete, spiel.Kennung)})";
            return false;
        }
        var kontext = new ArkadeKontext
        {
            Kennung = spiel.Kennung,
            Speicherort = $"user://arkade/{spiel.Kennung}/",
            Touch = OS.HasFeature("mobile") && DisplayServer.IsTouchscreenAvailable(),
            Protokoll = z => ArkadeDienst.Zeile(spiel.Kennung, "ARKADE " + spiel.Kennung + " " + z),
        };
        var gestartet = ArkadeLader.Starten(buehne, befund.Kopf!.Startszene, kontext, s =>
        {
            // A 1.68.4 (EE-W56e 4): Marke "Spiel laeuft" vor dem Start, das saubere Ende (auch Verlassen, Rueckweg, Programmende)
            // loescht sie; bleibt sie liegen, fragt die App beim naechsten Start nach dem Arkade-Bericht
            ArkadeDienst.Laufbuch.Gestartet(spiel.Kennung, DateTime.Now);
            s.TreeExiting += () => ArkadeDienst.Laufbuch.SauberBeendet(spiel.Kennung, DateTime.Now);
            s.ErfolgErreicht += e => GD.Print("LERNPROBE arkade erfolg=" + e);
            s.Beendet += p =>
            {
                GD.Print("LERNPROBE arkade punkte=" + p);
                Callable.From(rueckweg).CallDeferred();
            };
        });
        if (gestartet is null)
        {
            ArkadeDienst.Zeile(spiel.Kennung, "LERNPROBE arkade startszene_fehlt=" + befund.Kopf.Startszene);
            LetzterGrund = $"Startszene {befund.Kopf.Startszene} fehlt nach dem Laden (Ordner {Path.Combine(pakete, spiel.Kennung)})";
        }
        return gestartet is not null;
    }
}
