// A 1.62.0 (Weisung P12-861, Schritt E1): Werkzeug-Laeufe der Figurteile aus der Befehlszeile (nie im normalen Spiel):
//   -- --figuren-bauen <quellen> <ziel> [--nur <liste>]   fertige Figurteile bauen (FigurBau; --nur = Teilbau, --gegenprobe naht-je-flaeche, A 1.65.0)
//   -- --figuren-pruefen <bericht.json>      Figurteile aus res://figuren pruefen (FigurPruefung: Haut, Frisur, Durchstich)
//        [--teil <abschnitte>] [--kleidung <kleidungen>]   Teilpruefung (A 1.65.0): nur diese Abschnitte bzw. Kleidungen, nie einchecken
//   -- --figuren-saumform <quellen> <datei>   Saum-Ecken der Datei-Form nach saum_form.json (A 1.66.0, P12-983)
//   -- --figuren-zusammen <bericht.json> <teil.json>...   Teilberichte zum vollen Bericht und einer FIGUREN-Zeile (L-67 M4)
//   -- --mischungen-pruefen <bericht.json> [teil teile]  gemischte Kombinationen pruefen (A 1.65.0, FigurPruefung.Mischungen)
//   -- --mischungen-pruefen <bericht.json> stichprobe    feste Stichprobe nachrechnen, gleich dem eingecheckten Bericht (godot_spiel)
using System;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurWerkzeug
{
    public static bool Start(Node wurzel)
    {
        var a = OS.GetCmdlineUserArgs();
        var i = Array.IndexOf(a, "--figuren-bauen");
        var j = Array.IndexOf(a, "--figuren-pruefen");
        var z = Array.IndexOf(a, "--figuren-zusammen");
        var f = Array.IndexOf(a, "--figuren-saumform");
        var mi = Array.IndexOf(a, "--mischungen-pruefen");
        if (i < 0 && j < 0 && z < 0 && f < 0 && mi < 0) { return false; }
        var ok = true;
        try
        {
            var n = Array.IndexOf(a, "--nur");
            var g = Array.IndexOf(a, "--gegenprobe");
            if (f >= 0) { FigurBau.SaumForm(wurzel, a[f + 1], a[f + 2]); }
            else if (z >= 0) { ok = FigurPruefungZusammen.Ausfuehren(a[z + 1], a[(z + 2)..]); }
            else if (i >= 0) { FigurBau.Ausfuehren(wurzel, a[i + 1], a[i + 2], n >= 0 ? a[n + 1] : null, g >= 0 ? a[g + 1] : null); }
            else if (mi >= 0)
            {
                if (a.Length > mi + 2 && a[mi + 2] == "stichprobe") { ok = FigurPruefung.Mischungen(wurzel, a[mi + 1], 0, 1, stichprobe: true); }
                else
                {
                    var teil = a.Length > mi + 3 ? int.Parse(a[mi + 2], System.Globalization.CultureInfo.InvariantCulture) : 0;
                    var teile = a.Length > mi + 3 ? int.Parse(a[mi + 3], System.Globalization.CultureInfo.InvariantCulture) : 1;
                    ok = FigurPruefung.Mischungen(wurzel, a[mi + 1], teil, teile);
                }
            }
            else
            {
                var t = Array.IndexOf(a, "--teil");
                var kl = Array.IndexOf(a, "--kleidung");
                ok = FigurPruefung.Ausfuehren(wurzel, a[j + 1], t >= 0 ? a[t + 1] : null, kl >= 0 ? a[kl + 1] : null);
            }
        }
        catch (Exception e)
        {
            GD.PrintErr("FIGUREN FEHLER " + e);
            ok = false;
        }
        wurzel.GetTree().Quit(ok ? 0 : 1);
        return true;
    }
}
