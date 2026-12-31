using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Weisung EE-W14 (Plan EE-7 Abschnitt 2 Punkt 3, Android): die Arkade-Pakete liegen in der APK unter <c>res://arkade_apk/&lt;kennung&gt;/</c>.
/// Die Paket-Pruefung der Arkade-Grundlage (<see cref="ArkadePaket.Pruefen"/>) liest echte Dateien (System.IO); Dateien in der APK sind
/// keine. Darum kopiert Godots <c>DirAccess.CopyAbsolute</c> sie beim ersten Start in den Datenordner (<c>user://arkade_pakete</c>),
/// danach nur, wenn sich <c>arkade.json</c> (mit Pruefsumme) geaendert hat. Die volle Pruefung macht danach der Lader wie am PC.
/// Zeile <c>LERNPROBE arkade apk ...</c> nennt je Spiel kopiert/vorhanden und die Zeit; dazu einmal die Messung, ob Godot das Paket
/// auch direkt aus der APK oeffnen kann (Grundlage fuer die Frage an Chat, ob die Kopie entfallen kann).
/// <para>A 1.68.4 (Weisungen EE-W56a/56c, Ursache belegt im Emulator mit den installierten Release-APKs vA1.68.2 und vA1.68.3, Lauf
/// 52833423623): <c>DirAccess.CopyAbsolute</c> legte auf Android aus <c>res://</c> eine LEERE <c>spiel.pck</c> an (0 Byte, SHA-256
/// e3b0c442...; Rueckgabe Ok bzw. FileEof). Danach meldete die Pruefung zu Recht "beschaedigt", und weil der Kopf gleich blieb, hiess
/// die kaputte Kopie bei jedem weiteren Start "vorhanden". Jetzt liest Godots <c>FileAccess</c> die Datei aus der APK in Stuecken,
/// die Kopie gilt erst, wenn Groesse und SHA-256 zum Kopf passen (sonst kein Kopf, Grund im Protokoll); eine vorhandene Kopie mit
/// falscher Groesse wird neu kopiert. Die Pruefung beim Start (<see cref="ArkadePaket.Pruefen"/>) bleibt unveraendert streng.</para>
/// </summary>
internal static class ArkadeApk
{
    public const string Quelle = "res://arkade_apk";

    public const string Ziel = "user://arkade_pakete";

    public static string Bereitstellen()
    {
        var ziel = ProjectSettings.GlobalizePath(Ziel);
        foreach (var spiel in ArkadeListe.Spiele)
        {
            var q = $"{Quelle}/{spiel.Kennung}/";
            if (!Godot.FileAccess.FileExists(q + ArkadePaket.KopfDatei))
            {
                GD.Print($"LERNPROBE arkade apk {spiel.Kennung} fehlt_in_apk");
                continue;
            }
            var z = Path.Combine(ziel, spiel.Kennung);
            var kopf = Godot.FileAccess.GetFileAsString(q + ArkadePaket.KopfDatei);
            var kopfZiel = Path.Combine(z, ArkadePaket.KopfDatei);
            var inhaltZiel = Path.Combine(z, ArkadePaket.InhaltDatei);
            var laenge = Laenge(q + ArkadePaket.InhaltDatei);
            if (File.Exists(kopfZiel) && File.ReadAllText(kopfZiel) == kopf && File.Exists(inhaltZiel) && new FileInfo(inhaltZiel).Length == laenge)
            {
                GD.Print($"LERNPROBE arkade apk {spiel.Kennung} vorhanden");
                continue;
            }
            var t = Time.GetTicksMsec();
            Directory.CreateDirectory(z);
            File.Delete(kopfZiel);   // Kopf zuletzt: fehlt er, gilt das Paket als nicht installiert (abgebrochene Kopie)
            var grund = Kopieren(q + ArkadePaket.InhaltDatei, inhaltZiel, kopf);
            if (grund is null)
            {
                File.WriteAllText(kopfZiel, kopf);
            }
            else
            {
                GD.PushError($"Arkade {spiel.Kennung}: Paket aus der APK nicht kopiert: {grund}");
            }
            GD.Print($"LERNPROBE arkade apk {spiel.Kennung} kopiert={(grund is null ? "Ok" : "nein")} grund={grund ?? "geprueft"} byte={laenge} ms={Time.GetTicksMsec() - t}");
        }
        return ziel;
    }

    /// <summary>
    /// A 1.68.4 (EE-W56c, Beleg Lauf 52909394708 ff.): <see cref="Bereitstellen"/> vergleicht nur Kopf und Groesse (der volle SHA-256 bei
    /// jedem Oeffnen kostete Zeit). Eine Kopie gleicher Groesse mit falschem Inhalt hiesse so fuer immer "vorhanden", auch nach einem
    /// Update mit gleichem Paket. Darum: nennt die Pruefung beim Start (<see cref="ArkadePaket.Pruefen"/>, unveraendert streng) die
    /// Kopie im Datenordner beschaedigt, wird ihr Kopf geloescht; das naechste Bereitstellen (spaetestens beim naechsten "Spielen")
    /// kopiert das Paket neu aus der APK. Nur fuer den Datenordner, nie fuer Pakete im Programmordner (PC, Mac).
    /// </summary>
    public static void Verwerfen(string pakete, string kennung, string grund)
    {
        var ziel = ProjectSettings.GlobalizePath(Ziel);
        if (Path.GetFullPath(pakete).TrimEnd('/') != Path.GetFullPath(ziel).TrimEnd('/'))
        {
            return;
        }
        File.Delete(Path.Combine(ziel, kennung, ArkadePaket.KopfDatei));
        GD.Print($"LERNPROBE arkade apk {kennung} verworfen grund={grund}");
    }

    /// <summary>Groesse einer Datei in der APK ueber Godots <c>FileAccess</c> (-1 = nicht lesbar).</summary>
    private static long Laenge(string quelle)
    {
        using var q = Godot.FileAccess.Open(quelle, Godot.FileAccess.ModeFlags.Read);
        return q is null ? -1 : (long)q.GetLength();
    }

    /// <summary>
    /// Kopiert <paramref name="quelle"/> (res://, in der APK) mit Godots <c>FileAccess</c> in Stuecken nach <paramref name="ziel"/> und prueft
    /// Groesse und SHA-256 gegen den Kopf (<see cref="ArkadePaket.KopieStimmt"/>). Rueckgabe null = Kopie stimmt, sonst der Grund
    /// (die falsche Kopie wird dann geloescht).
    /// </summary>
    private static string? Kopieren(string quelle, string ziel, string kopf)
    {
        string? grund;
        using (var q = Godot.FileAccess.Open(quelle, Godot.FileAccess.ModeFlags.Read))
        {
            if (q is null)
            {
                return "nicht lesbar: " + Godot.FileAccess.GetOpenError();
            }
            var laenge = (long)q.GetLength();
            using (var z = File.Create(ziel))
            {
                var rest = laenge;
                while (rest > 0)
                {
                    var teil = q.GetBuffer(Math.Min(rest, 1 << 20));
                    if (teil.Length == 0)
                    {
                        break;
                    }
                    z.Write(teil);
                    rest -= teil.Length;
                }
            }
            grund = ArkadePaket.KopieStimmt(ziel, laenge, kopf);
        }
        if (grund is not null)
        {
            File.Delete(ziel);
        }
        return grund;
    }
}
