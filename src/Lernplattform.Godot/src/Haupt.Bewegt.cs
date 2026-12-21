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
    private LichtUhr? _lichtUhr;
    private readonly float[] _lichtPuffer = new float[8];
    private Tageslicht.Licht _lichtZuletzt;
    private double _bewegtZeit;
    private bool _bewegtBusFaehrtFigur, _bewegtFigurVersteckt, _bewegtNeueMaterialien;

    /// <summary>
    /// Werte der Grafikstufe fuer alles Bewegte (P12-790 B: eine Regel fuer Autos, Wartende und Busse): die Stufe der Uebergabe der
    /// App, sonst die Voreinstellung des Godot-Teils (<see cref="BewegtTakt.StufeWerte"/>). A 1.67.0 (GU-45b Punkt 3): hat die App
    /// Einzelwerte mitgegeben (Stufe „Eigene“), gelten diese.
    /// </summary>
    private Grafikwerte BewegtWerte() => BewegtTakt.Werte(_uebergabe, _g.Stufe);

    /// <summary>
    /// A 1.67.0 (Weisung GU-45b Punkt 3 = a): mit Einzelwerten der App gilt „Kleingrün“ wie im alten Spiel nach dem Abstand der
    /// Spielkamera (aus = nie, mittel bis 18, weit bis 30); ohne bleibt die Voreinstellung. <c>KachelnAnwenden</c> schaltet nur
    /// bei Aenderung um (Sichtbarkeit der Netze, nichts wird neu gebaut).
    /// </summary>
    private void GruenNachAbstand()
    {
        if (_uebergabe?.Werte is null)
        {
            return;
        }
        var abstand = _kameraFuehrung?.Aktuell.Abstand ?? _abstand;
        var gruen = BewegtTakt.Gruen(_uebergabe, abstand, _g.Gruen);
        if (gruen != _g.Gruen)
        {
            _g.Gruen = gruen;
            GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"GRAFIKWERTE kleingruen {(gruen ? "an" : "aus")} bei abstand {abstand:0.0}"));
        }
    }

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

    /// <summary>Teile von <see cref="BewegtSchritt"/> (Verkehr, Bus, Zug, Leute), je Bild einer gebaut; <see cref="_bewegtAufbau"/> zaehlt.</summary>
    private const int BewegtTeile = 4;
    private int _bewegtAufbau = BewegtTeile;

    /// <summary>GU-19 Punkt 3: so lange (ms Aufbau in einem Bild) baut <see cref="BewegtSchritt"/> im selben Bild den naechsten Teil.</summary>
    public const double BewegtBudgetMs = 40;

    /// <summary>Noch ein Teil im selben Bild? Nur unter dem Budget und nicht in der Gegenprobe <c>--bewegt-ein-teil-je-bild</c>.</summary>
    private bool BewegtWeiterImSelbenBild(double bisherMs) => bisherMs < BewegtBudgetMs && !Arg("--bewegt-ein-teil-je-bild");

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
            using var neuMessen = Zeitbuch.Abschnitt("Logik/Haken/Bewegt/Takt neu");
            var vorab = _bewegtVorab is { } v && ReferenceEquals(v.Szene, spiel.Szene) ? v : ((StadtSzene, Verkehr, ZugAnsicht)?)null;
            _bewegtVorab = null;
            _zugVorab = vorab?.Item3;
            _bewegt = new BewegtTakt(spiel.Szene, spiel, vorab?.Item2);
            _lichtUhr = new LichtUhr(spiel);
            _bewegtZeit = 0;
            _lichtZuletzt = default;
            _bewegtAufbau = 0;
        }
        // A 1.64.0 (Weisung P12-913 Punkt 2b / P12-915 Punkt 2, S24: ein Bild mit 1 054 ms Logik und 50 MB nach dem Spielstart): die
        // vier Teile bauten alle im ersten Bild des Spiels (lokal gemessen Takt 84 ms/3,4 MB, Verkehr 22 ms/4,0 MB, Zug 103 ms/25,6 MB,
        // Leute 242 ms/5,9 MB). Jetzt ein Teil je Bild (die Leute-Netze dazu schon beim Laden, LeuteVorwaermen); jeder Teil zeichnet erst,
        // wenn er gebaut ist (die Zeichnen-Teile pruefen das selbst).
        // Umstieg Godot (Weisung GU-19 Punkt 3): mindestens ein Teil je Bild wie bisher; ist der Aufbau in diesem Bild noch unter
        // BewegtBudgetMs, gleich der naechste Teil (gleiche Arbeit, nur in weniger Bildern, wenn der Rechner schnell genug ist; auf
        // einem langsamen Handy bleibt es bei einem Teil je Bild). Gegenprobe --bewegt-ein-teil-je-bild (wie bis GU-14).
        var aufbauAb = Time.GetTicksUsec();
        var erstesBild = _bewegtAufbau == 0;
        while (_bewegtAufbau < BewegtTeile)
        {
            using (Zeitbuch.Abschnitt("Logik/Haken/Bewegt/Aufbau " + _bewegtAufbau))
            {
                switch (_bewegtAufbau++)
                {
                    case 0: BewegtVerkehrNeu(_bewegt); break;
                    case 1: BewegtBusNeu(_bewegt); break;
                    case 2: BewegtZugNeu(_bewegt); break;
                    default: BewegtLeuteNeu(_bewegt); break;
                }
            }
            // im ersten Spielbild (Figur und Kopfzeile kommen dazu) nur ein Teil wie bisher, damit "Los geht's" nicht laenger wird
            if (erstesBild || !BewegtWeiterImSelbenBild((Time.GetTicksUsec() - aufbauAb) / 1000.0))
            {
                break;
            }
        }
        _bewegt.Weiter(dt, spiel.FigurX, spiel.FigurZ, !spiel.ImInnenraum);
        BewegtVerkehrZeichnen(_bewegt);
        BewegtBusZeichnen(_bewegt);
        BewegtZugZeichnen(_bewegt);
        BewegtLeuteZeichnen(_bewegt);
        BewegtFigurSetzen(_bewegtBusFaehrtFigur || spiel.FigurImZug);
        BewegtLicht(dt);
    }

    /// <summary>
    /// Licht nach der Spieluhr wie die App (P12-790 C Frage 2 = a, <see cref="LichtUhr"/>); die Uniforms nur, wenn sich das Licht
    /// sichtbar aendert. A 1.58.1 (Weisung P12-814 Punkt 1 (2), Sammelliste 577): beim Gehen laeuft die Uhr, das Licht blendet dann
    /// fast jedes Bild um winzige Werte ueber; gesetzt wird nur, wenn ein Wert um mindestens <see cref="LichtUhr.SichtbarAb"/> vom
    /// zuletzt gesetzten abweicht, und sobald das Licht steht, genau der Endwert (gleiches Bild wie vorher). Gegenprobe
    /// <c>--licht-je-bild</c> (jede Aenderung wie bis A 1.58.0).
    /// </summary>
    private void BewegtLicht(double dt)
    {
        _bewegtZeit += dt;
        // S 0.82.0 (Weisung P12-959): im Bildvergleich "nur die Stadt" das Licht der Uhr ohne Ueberblenden genau aus der Lichttabelle
        // der Stadt (wie das Werkzeug; das Ueberblenden ist Spiel-Logik und laesst je nach Bildtakt Rundungsreste von 1/2^24).
        // Ohne den Schalter unveraendert.
        if (BilderprobeNurStadt)
        {
            var minute = checked((int)(Tageslicht.FesteUhr ?? _minute));
            if (_lichtSpiel is not null || minute != _minute)
            {
                _lichtSpiel = null;
                _minute = minute;
                LichtSetzen();
            }
            return;
        }
        var l = _lichtUhr!.Takt(_bewegtZeit);
        var stabil = l == _lichtZuletzt;
        _lichtZuletzt = l;
        if (_lichtSpiel is not null && l == _lichtGesetzt)
        {
            return;
        }
        if (_lichtSpiel is not null && !stabil && !LichtUhr.Sichtbar(l, _lichtGesetzt) && !_lichtJeBild)
        {
            return;
        }
        _lichtGesetzt = l;
        LichtUhr.Schreiben(l, _lichtPuffer);
        _lichtSpiel = _lichtPuffer;
        LichtSetzen();
    }

    private Tageslicht.Licht _lichtGesetzt;
    private readonly bool _lichtJeBild = OS.GetCmdlineUserArgs().Contains("--licht-je-bild");

    /// <summary>
    /// Figur zentral zeigen oder verstecken (Wunsch P3-B): weg, solange der Bus oder der Zug sie faehrt (wie <c>l.FigurWeg</c> der
    /// App). Zeigt sie nur wieder, wenn sie hier versteckt wurde.
    /// </summary>
    private void BewegtFigurSetzen(bool weg)
    {
        if (_figur is null)
        {
            return;
        }
        if (weg)
        {
            _figur.Visible = false;
            _bewegtFigurVersteckt = true;
        }
        else if (_bewegtFigurVersteckt)
        {
            _figur.Visible = true;
            _bewegtFigurVersteckt = false;
        }
        if (_kameraFuehrung is { } fuehrung)
        {
            fuehrung.BusFaehrtFigur = _bewegtBusFaehrtFigur;
        }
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
        BewegtFigurSetzen(false);
        _bewegtBusFaehrtFigur = false;
        _lichtUhr?.Loesen();
        _lichtUhr = null;
        if (_lichtSpiel is not null)
        {
            _lichtSpiel = null;
            LichtSetzen();
        }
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
        // Wunsch P3-B (Fund Bus schwarz): neue Materialien bekommen Helligkeit, Ton und Nacht sofort, fuer alle Teile hier zentral
        if (_bewegtNeueMaterialien)
        {
            _bewegtNeueMaterialien = false;
            LichtSetzen();
        }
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
        // Fund F2 (P12-792): kein gebackenes Licht auf Bewegtem, wie das Auto-Programm der App (Fest-Fassung _bewegtFest)
        m.SetShaderParameter("uSchattenAn", 0f);
        _instanzMaterialien.Add(m);
        _bewegtMaterialien.Add(m);
        _bewegtNeueMaterialien = true;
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
