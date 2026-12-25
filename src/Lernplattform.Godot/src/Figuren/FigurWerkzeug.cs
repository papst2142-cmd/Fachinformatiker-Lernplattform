using Lernplattform.GodotEngine;
// A 1.62.0 (Weisung P12-861, Schritt E1): Werkzeug-Laeufe der Figurteile aus der Befehlszeile (nie im normalen Spiel):
//   -- --figuren-bauen <quellen> <ziel>      fertige Figurteile bauen (FigurBau)
//   -- --figuren-pruefen <bericht.json>      Figurteile aus res://figuren pruefen (FigurPruefung: Haut, Frisur, Durchstich)
//        [--teil <abschnitte>]   Teilpruefung (L-67 M4): nur diese Abschnitte, nie einchecken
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
        var mi = Array.IndexOf(a, "--mischungen-pruefen");
        var z = Array.IndexOf(a, "--figuren-zusammen");
        if (i < 0 && j < 0 && mi < 0 && z < 0) { return false; }
        var ok = true;
        try
        {
            if (z >= 0) { ok = FigurPruefungZusammen.Ausfuehren(a[z + 1], a[(z + 2)..]); }
            else if (i >= 0) { FigurBau.Ausfuehren(wurzel, a[i + 1], a[i + 2]); }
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
                ok = FigurPruefung.Ausfuehren(wurzel, a[j + 1], t >= 0 ? a[t + 1] : null);
            }
        }
        catch (Exception e)
        {
            GD.PrintErr("FIGUREN FEHLER " + e);
            ok = false;
        }
        GodotEnde.Beenden(wurzel.GetTree(), ok ? 0 : 1);
        return true;
    }
}
