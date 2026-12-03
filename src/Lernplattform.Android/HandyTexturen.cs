using Android.Content.Res;

namespace Lernplattform.Android;

/// <summary>
/// Welle G5a (A 1.50.0, Weisung P12-591, Nico 4b): am Handy liegen die Texturen als Assets in der APK
/// (<c>texturen/texturen_handy.fltx</c> ASTC 6x6 1K, Rueckfall <c>texturen/texturen_klein.fltx</c> RGBA8 512 fuer Geraete ohne
/// ASTC). Datei ist in beide Android-Projekte eingebunden (Lernplattform und Stadtbau-Werkzeug).
/// </summary>
public static class HandyTexturen
{
    /// <summary>Im OnCreate der Activity aufrufen, bevor das Spiel oder die 3D-Ansicht geoeffnet werden kann.</summary>
    public static void Einrichten(global::Android.App.Activity activity)
    {
        var assets = activity.Assets;
        Lernplattform.Spiel.StadtFlaeche.TexturenDateien = ["texturen_handy.fltx", "texturen_klein.fltx"];
        Lernplattform.Spiel.StadtFlaeche.TexturenQuelle = name => Oeffnen(assets, "texturen/" + name);
    }

    private static Stream? Oeffnen(AssetManager? assets, string pfad)
    {
        if (assets is null)
        {
            return null;
        }
        try
        {
            return assets.Open(pfad, Access.Streaming);
        }
        catch (Java.IO.FileNotFoundException)
        {
            return null;
        }
    }
}
