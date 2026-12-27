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
            if (File.Exists(kopfZiel) && File.ReadAllText(kopfZiel) == kopf && File.Exists(Path.Combine(z, ArkadePaket.InhaltDatei)))
            {
                GD.Print($"LERNPROBE arkade apk {spiel.Kennung} vorhanden");
                continue;
            }
            var t = Time.GetTicksMsec();
            Directory.CreateDirectory(z);
            File.Delete(kopfZiel);   // Kopf zuletzt: fehlt er, gilt das Paket als nicht installiert (abgebrochene Kopie)
            var fehler = DirAccess.CopyAbsolute(q + ArkadePaket.InhaltDatei, Path.Combine(z, ArkadePaket.InhaltDatei));
            if (fehler == Error.Ok)
            {
                File.WriteAllText(kopfZiel, kopf);
            }
            GD.Print($"LERNPROBE arkade apk {spiel.Kennung} kopiert={fehler} ms={Time.GetTicksMsec() - t} direkt_lesbar={Godot.FileAccess.FileExists(q + ArkadePaket.InhaltDatei)}");
        }
        return ziel;
    }
}
