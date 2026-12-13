// A 1.62.0 (Weisung P12-861, Schritt E1): Werkzeug-Laeufe der Figurteile aus der Befehlszeile (nie im normalen Spiel):
//   -- --figuren-bauen <quellen> <ziel>      fertige Figurteile bauen (FigurBau)
//   -- --figuren-pruefen <bericht.json>      Figurteile aus res://figuren pruefen (FigurPruefung: Haut, Frisur, Durchstich)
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
        if (i < 0 && j < 0) { return false; }
        var ok = true;
        try
        {
            if (i >= 0) { FigurBau.Ausfuehren(wurzel, a[i + 1], a[i + 2]); }
            else { ok = FigurPruefung.Ausfuehren(wurzel, a[j + 1]); }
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
