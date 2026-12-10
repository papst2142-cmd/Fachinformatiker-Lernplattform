using System.Runtime.InteropServices;
using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 3 Welle 3a T0 (Plan P3 Abschnitt 1 und 4): Grundlage "Bewegtes" im Godot-Teil. Je Bild rechnet <see cref="BewegtTakt"/> in
/// festen Schritten Zug, Schranken, Verkehr und Mitfahrt (Engine und Kern wie die App); danach zeichnen die Teile ihre Lagen.
/// <para><b>Schnittstelle fuer die Teile</b> (jeder Teil baut nur in eigenen Dateien, partial class Haupt, und setzt diese Haken um;
/// ohne Umsetzung tut ein Haken nichts):</para>
/// <list type="bullet">
/// <item>P3-V Autos/Festzeiten: <see cref="BewegtVerkehrNeu"/>, <see cref="BewegtVerkehrZeichnen"/>, <see cref="BewegtVerkehrWeg"/>
/// (Dateien <c>Haupt.Verkehr.cs</c>, <c>Logik/VerkehrAnsicht.cs</c>).</item>
/// <item>P3-B Bus und Mitfahrt: <see cref="BewegtBusNeu"/>, <see cref="BewegtBusZeichnen"/>, <see cref="BewegtBusWeg"/>
/// (<c>Haupt.Bus.cs</c>, <c>Logik/BusAnsicht.cs</c>).</item>
/// <item>P3-Z Zug und Bahnuebergang (Baum, Lichter): <see cref="BewegtZugNeu"/>, <see cref="BewegtZugZeichnen"/>, <see cref="BewegtZugWeg"/>
/// (<c>Haupt.Zug.cs</c>, <c>Logik/ZugAnsicht.cs</c>).</item>
/// <item>P3-L Leute: <see cref="BewegtLeuteNeu"/>, <see cref="BewegtLeuteZeichnen"/>, <see cref="BewegtLeuteWeg"/>
/// (<c>Haupt.Leute.cs</c>, <c>Logik/LeuteAnsicht.cs</c>).</item>
/// </list>
/// Gezeichnet wird je Modell als <see cref="BewegtGruppe"/> (MultiMesh: ein Aufruf je Flaeche fuer alle Stuecke des Modells), mit
/// demselben Shader wie die Instanz-Saetze der Stadt (Tag/Nacht, Nachtmarke, Texturen). Neu: <see cref="BewegtGruppeAnlegen"/>.
/// Nur im Spiel (mit Spielstand); nur ansehen = nichts bewegt sich (wie Phase 1).
/// </summary>
public partial class Haupt
{
    private BewegtTakt? _bewegt;
    private Func<int, ShaderMaterial>? _bewegtMaterial;
    private int _bewegtNetzNr = -1000;
    private readonly List<BewegtGruppe> _bewegtGruppen = [];

    /// <summary>Der Takt fuer die Teile (null = nichts bewegt sich: nur ansehen, Stadt noch nicht da).</summary>
    private BewegtTakt? Bewegt => _bewegt;

    partial void BewegtVerkehrNeu(BewegtTakt takt);

    partial void BewegtVerkehrZeichnen(BewegtTakt takt);

    partial void BewegtVerkehrWeg();

    partial void BewegtBusNeu(BewegtTakt takt);

    partial void BewegtBusZeichnen(BewegtTakt takt);

    partial void BewegtBusWeg();

    partial void BewegtZugNeu(BewegtTakt takt);

    partial void BewegtZugZeichnen(BewegtTakt takt);

    partial void BewegtZugWeg();

    partial void BewegtLeuteNeu(BewegtTakt takt);

    partial void BewegtLeuteZeichnen(BewegtTakt takt);

    partial void BewegtLeuteWeg();

    /// <summary>Je Bild (aus <see cref="SpielHakenTakt"/>): rechnen, dann zeichnen die Teile.</summary>
    private void BewegtSchritt(double dt)
    {
        if (_d is null || _kern?.Spiel is not { } spiel)
        {
            BewegtEntfernen();
            return;
        }
        if (_bewegt is null || !ReferenceEquals(_bewegt.Spiel, spiel) || !ReferenceEquals(_bewegt.Szene, spiel.Szene))
        {
            BewegtEntfernen();
            _bewegt = new BewegtTakt(spiel.Szene, spiel);
            BewegtVerkehrNeu(_bewegt);
            BewegtBusNeu(_bewegt);
            BewegtZugNeu(_bewegt);
            BewegtLeuteNeu(_bewegt);
        }
        _bewegt.Weiter(dt, spiel.FigurX, spiel.FigurZ, !spiel.ImInnenraum);
        BewegtVerkehrZeichnen(_bewegt);
        BewegtBusZeichnen(_bewegt);
        BewegtZugZeichnen(_bewegt);
        BewegtLeuteZeichnen(_bewegt);
    }

    /// <summary>Alles Bewegte entfernen (anderer Spielstand, andere Stadt, Ende).</summary>
    private void BewegtEntfernen()
    {
        if (_bewegt is null)
        {
            return;
        }
        BewegtVerkehrWeg();
        BewegtBusWeg();
        BewegtZugWeg();
        BewegtLeuteWeg();
        foreach (var g in _bewegtGruppen)
        {
            _koerper.Remove(g.Knoten);
            g.Knoten.QueueFree();
        }
        _bewegtGruppen.Clear();
        _bewegt = null;
    }

    /// <summary>
    /// Eine Gruppe gleicher bewegter Dinge (ein Modell der Engine, <paramref name="netz"/>) mit hoechstens <paramref name="hoechstens"/>
    /// Stuecken; anfangs keins sichtbar. null, wenn das Netz leer ist oder die Stadt noch nicht aufgebaut wurde.
    /// </summary>
    private BewegtGruppe? BewegtGruppeAnlegen(string name, Lernplattform.Core.Spiel.Probe.Netz netz, int hoechstens)
    {
        if (_bewegtMaterial is null || hoechstens <= 0)
        {
            return null;
        }
        var daten = new Stadtdaten.NetzDaten(name, 0, netz.EckenFeld.ToArray(), MemoryMarshal.Cast<uint, int>(netz.IndizesFeld).ToArray(), true);
        var (mesh, teile) = Netz(daten, _bewegtNetzNr--);
        if (mesh is null)
        {
            return null;
        }
        for (var f = 0; f < mesh.GetSurfaceCount(); f++)
        {
            var teil = f < teile.Length ? teile[f] : 0;
            mesh.SurfaceSetMaterial(f, _bewegtMaterial(teil));
            _teilZahl[teil]++;
        }
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = hoechstens, VisibleInstanceCount = 0 };
        var knoten = new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, Name = name };
        AddChild(knoten);
        _koerper.Add(knoten);
        var g = new BewegtGruppe(knoten, mm);
        _bewegtGruppen.Add(g);
        return g;
    }

    /// <summary>Material fuer bewegte Dinge (aus <see cref="Aufbauen"/>): Instanz-Shader der Stadt mit dem Teilprogramm <paramref name="teil"/>.</summary>
    private void BewegtMaterialMerken(Func<Shader, int, ShaderMaterial> material) => _bewegtMaterial = teil =>
    {
        var m = material(_instanzTeile[teil], teil);
        // keine Tanne, kein Laub-Wackeln (Werte der Instanz-Saetze ohne Baum)
        m.SetShaderParameter("uTanneAn", 0f);
        m.SetShaderParameter("uTanneSaat", 0f);
        m.SetShaderParameter("uTanneB", 0f);
        m.SetShaderParameter("uTanneH", 0f);
        m.SetShaderParameter("uTanneFuss", 0f);
        m.SetShaderParameter("uLaubH", 0f);
        _instanzMaterialien.Add(m);
        return m;
    };

    /// <summary>Eine Gruppe gleicher bewegter Dinge (MultiMesh); Lagen als Matrix der Engine (Zeilen = Achsen, letzte Zeile = Ort).</summary>
    private sealed class BewegtGruppe(MultiMeshInstance3D knoten, MultiMesh mm)
    {
        /// <summary>Der Knoten in der Szene.</summary>
        public MultiMeshInstance3D Knoten { get; } = knoten;

        /// <summary>Hoechstzahl der Stuecke.</summary>
        public int Hoechstens => mm.InstanceCount;

        /// <summary>Lage des Stuecks <paramref name="i"/> setzen (ohne neue Objekte je Bild).</summary>
        public void Setzen(int i, in System.Numerics.Matrix4x4 m) => mm.SetInstanceTransform(i, new Transform3D(
            new Basis(new Vector3(m.M11, m.M12, m.M13), new Vector3(m.M21, m.M22, m.M23), new Vector3(m.M31, m.M32, m.M33)),
            new Vector3(m.M41, m.M42, m.M43)));

        /// <summary>Die ersten <paramref name="anzahl"/> Stuecke zeigen (0 = Knoten unsichtbar).</summary>
        public void Zeigen(int anzahl)
        {
            mm.VisibleInstanceCount = Math.Clamp(anzahl, 0, mm.InstanceCount);
            Knoten.Visible = anzahl > 0;
        }
    }
}
