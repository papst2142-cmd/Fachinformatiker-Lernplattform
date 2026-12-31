using Godot;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Haelt frisch angelegte Dinge fest, waehrend Godot sie liest. Godots C#-Anbindung haelt bei einem Aufruf nur das Objekt selbst fest, nie das Uebergebene:
/// Wer <c>new …</c> direkt in den Aufruf schreibt, erlaubt der Speicherbereinigung, es MITTEN im Aufruf wegzuraeumen (Fund und Belastungsprobe von Aeterna
/// Teil A, 28.12.2026: Absturz in <c>Window::_window_input</c>, 6 von 8 Laeufen, mit Festhalten 0 von 8). Dieselbe Ursache wie bei <c>NetzFelder</c>.
/// Knoten brauchen das nicht, sie raeumt C# nie weg.
/// </summary>
public static class ArkadeFesthalten
{
    private static readonly GodotObject?[] Zuletzt = new GodotObject?[32];
    private static int _nr;

    /// <summary>
    /// Fuer Netze, Stoffe, Rahmen und Bilder, die sofort in einen Aufruf oder eine Eigenschaft gehen: die letzten 32 bleiben am Leben, also auch dieses,
    /// bis Godot es selbst haelt. Nur vom Hauptstrang aus.
    /// </summary>
    public static T Halten<T>(T ding) where T : RefCounted
    {
        Zuletzt[_nr++ % Zuletzt.Length] = ding;
        return ding;
    }

    private static readonly Dictionary<string, Resource> Vorrat = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> Plaetze = new(StringComparer.Ordinal);

    /// <summary>
    /// Einziger Weg fuer <c>GD.Load</c>: laedt eine Datei des Spiels einmal und haelt sie bis zum Ende des Spiels. Wer sie fallen laesst und spaeter neu laedt,
    /// kann die Speicherbereinigung treffen, die im eigenen Strang gerade dieselbe Datei weglegt: Godots C#-Anbindung meldet dann „Handle is not initialized“
    /// (Fund ARK-137, nachgestellt: 47 mal bei 1 020 660 Ladevorgaengen, mit Vorrat 0 bei 2 239 440). Nur vom Hauptstrang aus.
    /// </summary>
    public static T Laden<T>(string pfad) where T : Resource
    {
        if (Vorrat.TryGetValue(pfad, out var da))
        {
            return (T)da;
        }
        var ding = GD.Load<T>(pfad);
        Vorrat[pfad] = ding;
        return ding;
    }

    /// <summary>
    /// Wie <see cref="Laden"/>, aber fuer grosse Bilder, von denen immer nur eines gebraucht wird: das naechste auf demselben <paramref name="platz"/> gibt das
    /// vorige sofort und im Hauptstrang frei (Godot behaelt es, solange ein Stoff es noch zeigt). Das vorige danach in C# nicht mehr benutzen.
    /// </summary>
    public static T LadenAnstatt<T>(string platz, string pfad) where T : Resource
    {
        if (Plaetze.TryGetValue(platz, out var vorher) && vorher != pfad && Vorrat.Remove(vorher, out var alt))
        {
            alt.Dispose();
        }
        Plaetze[platz] = pfad;
        return Laden<T>(pfad);
    }

    /// <summary>Gibt den Vorrat im Hauptstrang frei; ruft <see cref="ArkadeLader"/>, wenn das Spiel weg ist.</summary>
    public static void Loslassen()
    {
        foreach (var ding in Vorrat.Values)
        {
            ding.Dispose();
        }
        Vorrat.Clear();
        Plaetze.Clear();
    }

    /// <summary>Schickt ein Eingabe-Ereignis an Godot (einziger Weg fuer <c>Input.ParseInputEvent</c>).</summary>
    public static void Senden(InputEvent e)
    {
        Input.ParseInputEvent(e);
        GC.KeepAlive(e);
    }

    /// <summary>Schickt ein Ereignis direkt in ein Fenster (einziger Weg fuer <c>Viewport.PushInput</c>).</summary>
    public static void Senden(Viewport fenster, InputEvent e)
    {
        fenster.PushInput(e, true);
        GC.KeepAlive(e);
    }
}
