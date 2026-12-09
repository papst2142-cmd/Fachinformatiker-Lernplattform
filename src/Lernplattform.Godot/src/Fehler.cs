using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>Fehler des Godot-Teils in <c>fehler.log</c> im Austausch-Ordner (aus der App) bzw. im Benutzerordner von Godot;
/// die App nimmt die Datei in "Bericht senden" auf. Nur Zeit und Text, keine Lerndaten.</summary>
internal static class Fehler
{
    public const string Datei = "fehler.log";

    public static void Melden(string text)
    {
        try
        {
            var ordner = OS.GetCmdlineUserArgs().Concat(OS.GetCmdlineArgs()).SkipWhile(a => a != Austausch.Schalter).Skip(1).FirstOrDefault()
                ?? OS.GetUserDataDir();
            Directory.CreateDirectory(ordner);
            File.AppendAllText(Path.Combine(ordner, Datei), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + " " + text + "\n");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr("fehler.log nicht geschrieben: " + e.Message);
        }
    }
}
