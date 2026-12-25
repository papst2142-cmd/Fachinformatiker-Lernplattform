using Godot;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Beendet das Programm aus einem Arkade-Spiel, ohne haengen zu bleiben. Weisung EE-W16 (Chat, Zusammenfuehren mit der App): seit A 1.67.7
/// gibt es dafuer genau eine Stelle, <see cref="GodotEnde.Beenden"/> (Regel <c>GodotEndeTests.Spiel_UndEngine_BeendenNurUeberGodotEnde</c>).
/// Sie macht alles, was hier vorher eigens stand (Grundgedanke kam von hier, 58df9bd und 76a3f73): nichts mehr zeichnen, allen Tonspielern
/// ihren Ton wegnehmen und warten, bis Godot ihn freigegeben hat, die Schlange der Hilfsarbeiter leeren, .NET vorher aufraeumen, dann
/// beenden. Der Test-Wirt bekommt GodotEnde ueber <c>werkzeuge/arkade/arkade.sh</c> in seine Arbeitskopie.
/// </summary>
public static class ArkadeEnde
{
    public static void Beenden(SceneTree baum) => GodotEnde.Beenden(baum);
}
