using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// A 1.61.0 (P456 Welle 0, Weisung P12-891): die Stadt-Darstellung als Godot-Knoten, gemeinsam fuer das Godot-Spiel und
/// spaeter das Werkzeug (Stadtbau.Godot, W1). Baut aus <see cref="Stadtdaten"/> die Netze, Materialien und Shader-Teile
/// (StadtBild.Aufbau, .Teile, .Sparen), laedt Stadtteile nach (.Kacheln), setzt Grafikstufe und Licht (.Grafik), Kamera-Grundlage
/// (.Kamera) und Messwerte (.Diagnose). Kennt nur unsere Engine und Godot (Pruefbau.csproj, Test GodotEngineGrenzenTests). Das
/// Spiel (<c>Lernplattform.GodotSpiel.Haupt</c>) leitet davon ab; was es an derselben Stelle einhaengt, kommt ueber die
/// ueberschreibbaren Methoden in StadtBild.Aufbau, nie ueber einen Spiel-Typ in der Darstellung.
/// </summary>
public partial class StadtBild : Node3D
{
    private protected const int Tag = 720, Nacht = 1260;

    private protected Stadtdaten? _d;
    private protected readonly List<ShaderMaterial> _materialien = [];
    private protected Camera3D _kamera = null!;
    private protected WorldEnvironment _umgebung = null!;
    private protected Vector3 _ort;
    private protected int _minute = Tag;
    private protected readonly HashSet<ShaderMaterial> _bewegtMaterialien = [];
    private protected float[]? _lichtSpiel;

    // GP-27 Takt: die Argumente aendern sich waehrend des Laufs nicht; einmal holen (vorher je Abfrage neue Felder, mehrmals je Bild)
    private protected static string[]? _alleArgs;

    private protected static string[] AlleArgs() => _alleArgs ??= OS.GetCmdlineUserArgs().Concat(OS.GetCmdlineArgs()).ToArray();

    private protected static bool Arg(string s) => AlleArgs().Contains(s);

    /// <summary>GP-27: Ablaeufe der Probe, die nicht jedes Bild gleich laufen (je Bild festgehalten, im Bericht beim Ruckler).</summary>
    [Flags]
    private protected enum TaktEreignis
    {
        Keins = 0,
        FernNeu = 1,
        InstanzenNeu = 2,
        Stadtteile = 4,
        Restzeit = 8,
        Protokoll = 16,
        Licht = 32,
    }

    private protected TaktEreignis _taktEreignisse;

    private protected void Ereignis(TaktEreignis e) => _taktEreignisse |= e;
}
