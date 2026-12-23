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

    /// <summary>S 0.82.0 (Weisung P12-964 G1): Jahreszeit der Shader (JZ: 0 Fruehling, 1 Sommer, 2 Herbst, 3 Winter). Die erzeugten
    /// Shader tragen fest Winter (<c>#define JZ 3</c>); das Werkzeug setzt hier vor dem Aufbau die gewaehlte Jahreszeit, das Spiel
    /// seit Umstieg Godot (GU-02, L1) die Jahreszeit des Datums (Bilderprobe: ihre Wahl; Messlauf: Winter).</summary>
    private protected int _shaderJahreszeit = 3;

    /// <summary>S 0.82.0 (Weisung P12-978, Nico 17.12.2026 08:42 MEZ): das Werkzeug zeichnet ohne Dunst ("ich muss die Stadt ja schon
    /// so sehen, wie ich sie mir vorstelle"); das Spiel setzt nichts und behaelt den Dunst.</summary>
    private protected bool _ohneDunst;

    /// <summary>Shader mit der Jahreszeit <see cref="_shaderJahreszeit"/>; bei Winter derselbe Shader. Fehlt die Zeile
    /// <c>#define JZ 3</c> genau einmal, ist das ein Fehler (nie still Winter zeigen, wenn eine andere Jahreszeit gewaehlt ist).</summary>
    private protected Shader MitJahreszeit(Shader s) => MitJahreszeit(s, _shaderJahreszeit);

    /// <summary>Umstieg Godot (GU-02, L1): Shader mit einer bestimmten Jahreszeit (Innenraeume immer Sommer wie im alten Spiel); bei
    /// Winter derselbe Shader, sonst gleiche Pruefung wie oben.</summary>
    private protected static Shader MitJahreszeit(Shader s, int jahreszeit)
    {
        if (Arg("--ohne-fassadenfarbe"))
        {
            s = OhneFassadenfarbe(s);
        }
        if (jahreszeit == 3)
        {
            return s;
        }
        // S 0.83.0 (Weisung P12-1008, Ursache Messpunkt Entwurf/Neubau): je Shader-Datei und Jahreszeit nur einmal ein neuer Shader;
        // vorher bekam jeder Aufbau (Vorschau des Entwurfs, Neubau nach jeder Aenderung) neue Shader, die Godot jedes Mal neu
        // uebersetzte. Gleicher Code, gleiches Bild. Das Spiel ruft nur mit Winter (oben) und merkt nichts.
        var schluessel = (s.ResourcePath, jahreszeit);
        if (s.ResourcePath.Length > 0 && JahreszeitShader.TryGetValue(schluessel, out var schon))
        {
            return schon;
        }
        const string Winter = "#define JZ 3\n";
        var code = s.Code.Replace("\r", "", StringComparison.Ordinal);
        var i = code.IndexOf(Winter, StringComparison.Ordinal);
        if (i < 0 || code.IndexOf(Winter, i + 1, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidOperationException("Shader ohne genau eine Zeile '#define JZ 3': " + s.ResourcePath);
        }
        var neu = new Shader { Code = code.Remove(i, Winter.Length).Insert(i, "#define JZ " + jahreszeit.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\n") };
        if (s.ResourcePath.Length > 0)
        {
            JahreszeitShader[schluessel] = neu;
        }
        return neu;
    }

    /// <summary>
    /// Bilderprobe (Weisung GU-45v): Shader ohne das Einfaerben gewaehlter Fassaden. In der Stadt des Spiels hat kein Haus eine gewaehlte
    /// Farbe, das Bild muss also genau gleich bleiben; vorher trafen die Rechnung und ihre Marke auch Laub und Tannen.
    /// </summary>
    private static Shader OhneFassadenfarbe(Shader s)
    {
        if (OhneFassade.TryGetValue(s.ResourcePath, out var schon))
        {
            return schon;
        }
        const string Frage = "bool fassadeGewaehlt = ";
        var i = s.Code.IndexOf(Frage, StringComparison.Ordinal);
        var ende = i < 0 ? -1 : s.Code.IndexOf(';', i);
        if (ende < 0)
        {
            throw new InvalidOperationException("Shader ohne die Zeile '" + Frage + "': " + s.ResourcePath);
        }
        var neu = new Shader { Code = s.Code[..i] + Frage + "false" + s.Code[ende..] };
        OhneFassade[s.ResourcePath] = neu;
        return neu;
    }

    private static readonly Dictionary<string, Shader> OhneFassade = [];

    /// <summary>Shader mit anderer Jahreszeit als Winter je (Datei, Jahreszeit), siehe <see cref="MitJahreszeit"/>.</summary>
    private static readonly Dictionary<(string Pfad, int Jahreszeit), Shader> JahreszeitShader = [];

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
