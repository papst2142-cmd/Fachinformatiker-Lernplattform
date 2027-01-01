using Godot;
using Lernplattform.Core.Diagnose;
using Lernplattform.GodotTeil;

namespace Lernplattform.Programm;

/// <summary>
/// A 1.69.1 (Fehler-Patch, Meldung EE-39a F5, P12-506): setzt im Godot-Programm auf Android die Haken fuer "Gerät und Hardware"
/// im Bericht, wie es die alte App (<c>GeraetZusatz.cs</c>) und das Werkzeug (<c>Fenster.Tablet.cs</c>) tun. Godot gegen Eigenbau:
/// Godot liefert Modell, Android-Version und Chip (<c>OS.GetModelName</c>, <c>OS.GetVersion</c>, <c>OS.GetProcessorName</c>) und
/// Bildschirm/Dichte (<c>DisplayServer</c>); Hersteller, kleinste Breite in dp, Waerme, Akku und Stromsparen gibt es nur ueber
/// Android selbst, darum liest sie das Plugin (<c>LernUpdate.geraet()</c>, ein Aufruf je Bericht). Fehlt das Plugin, gelten die
/// Godot-Werte. Gegenprobe <c>--geraet-alt</c> (Stand bis A 1.69.0: keine Haken) macht das Tablet im Bericht wieder zum "Handy".
/// </summary>
public static class GeraetGodot
{
    public const string Gegenprobe = "--geraet-alt";

    public static void Einrichten()
    {
        if (!OperatingSystem.IsAndroid() || OS.GetCmdlineArgs().Contains(Gegenprobe))
        {
            return;
        }
        Hardware.Plattform = () =>
        {
            var w = Lesen();
            var system = "Android " + (GeraetAngaben.Text(w, "release") ?? OS.GetVersion())
                + (GeraetAngaben.Zahl(w, "api") is { } api ? " (API " + api.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")" : "");
            return (GeraetAngaben.Text(w, "hersteller"), GeraetAngaben.Text(w, "modell") ?? OS.GetModelName(), system);
        };
        Hardware.KleinsteBreiteDp = () =>
        {
            var g = DisplayServer.ScreenGetSize();
            return GeraetAngaben.KleinsteBreiteDp(Lesen(), g.X, g.Y, DisplayServer.ScreenGetDpi());
        };
        Hardware.PlattformZusatz = ordner =>
        {
            var w = Lesen();
            var prozessor = Hardware.ProzessorText(GeraetAngaben.Text(w, "soc_hersteller"), GeraetAngaben.Text(w, "soc_modell"),
                GeraetAngaben.Text(w, "hardware")) ?? OS.GetProcessorName();
            long? frei = null, gesamt = null;
            try
            {
                var d = new DriveInfo(ordner);
                (frei, gesamt) = (d.AvailableFreeSpace, d.TotalSize);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                // unbekannt: der Bericht geht trotzdem
            }
            var g = DisplayServer.ScreenGetSize();
            var bildschirm = Hardware.BildschirmText(GeraetAngaben.Zahl(w, "breite") ?? g.X, GeraetAngaben.Zahl(w, "hoehe") ?? g.Y,
                GeraetAngaben.Zahl(w, "dpi") ?? DisplayServer.ScreenGetDpi(), GeraetAngaben.Komma(w, "hz") ?? DisplayServer.ScreenGetRefreshRate(),
                GeraetAngaben.Komma(w, "hz_max") ?? 0, GeraetAngaben.Komma(w, "schrift") ?? 0);
            var energie = Hardware.EnergieText(GeraetAngaben.JaNein(w, "sparen"), GeraetAngaben.Zahl(w, "waerme"), GeraetAngaben.Zahl(w, "akku"),
                GeraetAngaben.JaNein(w, "laedt"));
            return new Hardware.Zusatz(prozessor, frei, gesamt, bildschirm, energie);
        };
        GD.Print("GERAET bericht=eingerichtet art=" + Hardware.GeraetArt(false));
    }

    private static Dictionary<string, string> Lesen()
    {
        if (!Engine.HasSingleton(HandyGeraet.PluginName))
        {
            return [];
        }
        // nur Lesen (Build, Configuration, Dienste), ein Aufruf je Bericht
        return GeraetAngaben.Lesen(Engine.GetSingleton(HandyGeraet.PluginName).Call("geraet").AsString());
    }
}
