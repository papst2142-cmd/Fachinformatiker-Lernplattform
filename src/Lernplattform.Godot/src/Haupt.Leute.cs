using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotSpiel.Figuren;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 3 Welle 3a T4 "Leute" (Plan P3 Abschnitt 1, Nico 2a: ohne Fussgaenger; Uebergabe P3-L): die Leute des alten Spiels im
/// Godot-Teil, Lagen aus <see cref="LeuteAnsicht"/> (Godot rechnet nichts selbst).
/// <list type="bullet">
/// <item>Personen drinnen als echte Figur mit ihrem Aussehen (statt der Kapsel aus P2-D): ein Netz je Person beim Betreten, je Bild nur
/// die Lage (stehende schauen zur Spielfigur, sitzende zum Tisch); Material des Innenraums (immer Tageslicht). Auftrag = gruenes „!“.</item>
/// <item>Wartende an Haltestellen: eine <see cref="BewegtGruppe"/> (ein Aufruf, Instanz-Shader der Stadt mit Tag/Nacht); wer in den Bus
/// gestiegen ist, fehlt, bis er nach 25 s wieder dasteht (rechnet die Engine im Takt).</item>
/// </list>
/// Festgestalten zeichnet P3-V (sie fahren auf den Strecken der Autos). Je Bild keine neuen Objekte.
/// </summary>
public partial class Haupt
{
    /// <summary>Leute drinnen: Nahfassung bis zu diesem Kameraabstand (Meter), dahinter die Fernfassung (Dreiecke, Grenzen unveraendert).</summary>
    public const float LeuteNahBisM = 6f;

    private static readonly Color AuftragFarbe = new(0.20f, 0.78f, 0.35f);
    private readonly Dictionary<InnenPerson, (Spielfigur Figur, Label3D? Ausruf)> _innenPersonen = [];

    // ---------- Wartende (A 1.62.0, E3; B2P-30 F5 = a): 3D-Figur in Ruhehaltung (Fernfassung), ein Netz je Koerper ----------

    /// <summary>Netz und Atlas der wartenden Figur je Koerper (einmal je Programmlauf gebacken).</summary>
    private static readonly Dictionary<string, (ArrayMesh Netz, Texture2D Atlas)> WartendNetze = [];

    /// <summary>Je Koerper (0 Mann, 1 Frau) ein MultiMesh: ein Aufruf je Koerper fuer alle Wartenden.</summary>
    private readonly (MultiMeshInstance3D Knoten, MultiMesh Mm, ShaderMaterial Material)?[] _wartend = new (MultiMeshInstance3D, MultiMesh, ShaderMaterial)?[2];
    private int[] _wartendStellen = [];

    /// <summary>Wahl je Wartendem (Stelle in <see cref="Verkehr.Wartende"/>), einmal beim Aufbau (je Bild keine neuen Objekte).</summary>
    private (string Koerper, int Haut, int Haar, int Oberteil)[] _wartendWahl = [];
    private static readonly string[] WartendKoerper = ["mann", "frau"];

    /// <summary>So weit (Meter) steht die Wartende vor ihrem Platz in Blickrichtung, vor der Sitzbank des Wartehauses.</summary>
    public const float WartendVorBankM = 0.7f;

    internal static (ArrayMesh Netz, Texture2D Atlas) WartendNetz(string koerper)
    {
        if (!WartendNetze.TryGetValue(koerper, out var fertig))
        {
            var aussehen = new PyObjekt
            {
                { "haut", "mittel" }, { "frisur", koerper == "frau" ? "zopf" : "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "gruen" },
                { "koerper", koerper }, { "kleidung", "alltag" },
            };
            var figur = new Spielfigur(aussehen, zusammen: true, nurFern: true);
            var netz = figur.RuheNetz(Color.FromHtml(FigurAnlageFarben.Kapsel(aussehen).Koerper));
            fertig = (netz, figur.AtlasBild!);
            figur.Knoten.Free();
            WartendNetze[koerper] = fertig;
        }
        return fertig;
    }

    private static bool _leuteVorgewaermt;

    /// <summary>
    /// A 1.64.0 (Weisung P12-913 Punkt 2b): die Netze der Wartenden (je Koerper eine Figur bauen, zusammenlegen, Atlas, Ruhe-Netz;
    /// lokal 242 ms und 5,9 MB) einmal schon beim Laden backen, nicht erst im ersten Bild des Spiels. Gleiches Ergebnis (derselbe
    /// Vorrat <see cref="WartendNetze"/>), nur frueher.
    /// </summary>
    private static void LeuteVorwaermen()
    {
        if (_leuteVorgewaermt)
        {
            return;
        }
        _leuteVorgewaermt = true;
        foreach (var k in WartendKoerper)
        {
            WartendNetz(k);
        }
    }

    partial void BewegtLeuteNeu(BewegtTakt takt)
    {
        var anzahl = takt.Szene.Haltestellen.Count;
        if (anzahl == 0)
        {
            return;
        }
        _wartendStellen = new int[anzahl];
        _wartendWahl = [.. takt.Verkehr.Wartende.Select(w => LeuteWahl.Wartend(w.Haltestelle))];
        for (var k = 0; k < 2; k++)
        {
            var (haut, haar, oben) = Spielfigur.WartendFarben(WartendKoerper[k]);
            var (netz, atlas) = WartendNetz(WartendKoerper[k]);
            var mat = FigurLicht.WartendMaterial(atlas, haut, haar, oben);
            var mm = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, UseColors = true, Mesh = netz, InstanceCount = anzahl, VisibleInstanceCount = 0,
            };
            var knoten = new MultiMeshInstance3D
            {
                Multimesh = mm, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, Name = "Wartende_" + WartendKoerper[k],
            };
            AddChild(knoten);
            _koerper.Add(knoten);
            _wartend[k] = (knoten, mm, mat);
        }
    }

    partial void BewegtLeuteZeichnen(BewegtTakt takt)
    {
        if (_wartend[0] is null)
        {
            return;
        }
        // "nur jedes zweite Auto" aus derselben Stufe wie die Autos (BewegtWerte, P12-790 B): dann bleibt mehr Platz fuer Wartende
        var n = LeuteAnsicht.WartendeSichtbar(takt.Verkehr, BewegtWerte().AutosHalb, _wartendStellen);
        Span<int> je = stackalloc int[2];
        for (var i = 0; i < n; i++)
        {
            var w = takt.Verkehr.Wartende[_wartendStellen[i]];
            var (koerper, haut, haar, oberteil) = _wartendWahl[_wartendStellen[i]];
            var k = koerper == "frau" ? 1 : 0;
            var (_, mm, _) = _wartend[k]!.Value;
            var winkel = MathF.Atan2(w.Blick.X, w.Blick.Y);
            // vor der Bank stehen (der Platz der alten Figur liegt hinter der Sitzbank; die 3D-Figur stand mit den Beinen in ihr)
            var vor = w.Blick.LengthSquared() > 1e-12f ? System.Numerics.Vector2.Normalize(w.Blick) * (WartendVorBankM * StadtSzene.Meter) : default;
            mm.SetInstanceTransform(je[k], new Transform3D(new Basis(Vector3.Up, winkel).Scaled(new Vector3(StadtSzene.Meter, StadtSzene.Meter, StadtSzene.Meter)),
                new Vector3(w.Ort.X + vor.X, StadtSzene.Hoehe.Gehweg + 0.012f, w.Ort.Y + vor.Y)));
            mm.SetInstanceColor(je[k], Colors.White);
            mm.SetInstanceCustomData(je[k], new Color((haut + 0.5f) / 8f, (haar + 0.5f) / 8f, (oberteil + 0.5f) / 8f, 0f));
            je[k]++;
        }
        for (var k = 0; k < 2; k++)
        {
            var (knoten, mm, mat) = _wartend[k]!.Value;
            mm.VisibleInstanceCount = je[k];
            knoten.Visible = je[k] > 0;
            // Licht wie die Stadt (Werte des ersten Stadt-Materials, wie die Spielfigur)
            if (je[k] > 0 && _materialien.Count > 0)
            {
                foreach (var name in FigurLicht.Werte)
                {
                    mat.SetShaderParameter(name, _materialien[0].GetShaderParameter(name));
                }
            }
        }
    }

    partial void BewegtLeuteWeg()
    {
        for (var k = 0; k < 2; k++)
        {
            if (_wartend[k] is { } g)
            {
                _koerper.Remove(g.Knoten);
                g.Knoten.QueueFree();
            }
            _wartend[k] = null;
        }
        _wartendStellen = [];
        _wartendWahl = [];
    }

    /// <summary>
    /// A 1.62.0 (Weisung P12-861 E3): Personen des Raums als 3D-Figuren (<see cref="Spielfigur"/>, Aussehen fest aus der Kennung,
    /// <see cref="LeuteWahl"/>), bewegt in der Ruhehaltung bzw. sitzend; Licht wie der Innenraum (Tageslicht).
    /// </summary>
    private void LeuteInnenAufbauen(InnenAnsicht ansicht)
    {
        if (_innenKnoten is null)
        {
            return;
        }
        var tag = Tageslicht.Tag;
        foreach (var p in ansicht.Raum.Personen)
        {
            var figur = new Spielfigur(LeuteWahl.Aussehen(p.Aussehen, p.Id), zusammen: true, nahBis: LeuteNahBisM * Innenraum.Meter)
            {
                // je Person ein anderer Beginn der Ruhebewegung (fest aus der Kennung)
                ZeitVersatz = (LeuteWahl.Zahl(p.Id) % 1000) / 1000f * 2f,
            };
            figur.LichtSetzen("uHell", (_g.Variante != 2 ? DunkelFaktor : 1f) * tag.Hell);
            figur.LichtSetzen("uTonR", tag.Ton.X);
            figur.LichtSetzen("uTonG", tag.Ton.Y);
            figur.LichtSetzen("uTonB", tag.Ton.Z);
            figur.LichtSetzen("uDunst", 0f);
            _innenKnoten.AddChild(figur.Knoten);
            Label3D? ausruf = null;
            if (p.Auftrag)
            {
                var o = LeuteAnsicht.AusrufOrt(ansicht.Raum, p);
                // ueber dem Kopf der 3D-Figur (ihre Groesse; sitzend etwa 0,72 davon), Mitte des Zeichens 0,4 m darueber
                var kopf = (ansicht.Raum.Sitz(p) is null ? figur.GroesseM : figur.GroesseM * 0.72f) + 0.4f;
                ausruf = new Label3D
                {
                    Text = "!", FontSize = 96, PixelSize = 0.006f, Modulate = AuftragFarbe, OutlineSize = 12,
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, Position = new Vector3(o.X, kopf * Innenraum.Meter, o.Z),
                };
                _innenKnoten.AddChild(ausruf);
            }
            _innenPersonen[p] = (figur, ausruf);
        }
        // erstes Bild sofort in Haltung (kein Bild in der Ruhehaltung der Datei)
        LeuteInnenTakt(ansicht, _kern?.Spiel, 0f);
    }

    /// <summary>Je Bild drinnen: Bewegung und Lage jeder Person (aus <see cref="InnenraumTakt"/>); stehende schauen zur Spielfigur,
    /// sitzende sitzen auf ihrem Stuhl mit Blick zum Tisch (wie vorher <see cref="LeuteAnsicht.PersonLage"/>).</summary>
    private void LeuteInnenTakt(InnenAnsicht ansicht, StadtSpiel? spiel, float dt)
    {
        foreach (var (p, k) in _innenPersonen)
        {
            if (ansicht.Raum.Sitz(p) is { } sitz)
            {
                var ort = new Vector3(sitz.X, 0f, sitz.Z);
                k.Figur.Takt(dt, ort, Mathf.RadToDeg(sitz.Blick), Innenraum.Meter, 0f, FigurTun.Sitzen, (ort, sitz.Blick, Innenraum.FigurHoehe));
            }
            else
            {
                var blick = spiel is null ? 0f : MathF.Atan2(spiel.FigurX - p.X, spiel.FigurZ - p.Z);
                k.Figur.Takt(dt, new Vector3(p.X, 0f, p.Z), Mathf.RadToDeg(blick), Innenraum.Meter, 0f, FigurTun.Stehen);
            }
        }
    }

    /// <summary>Personen vergessen (die Knoten gehen mit dem Raumknoten weg, aus <see cref="InnenAbbauen"/>).</summary>
    private void LeuteInnenAbbauen() => _innenPersonen.Clear();

    /// <summary>Matrix der Engine (Zeilen = Achsen, letzte Zeile = Ort) als Godot-Lage, ohne neue Objekte.</summary>
    private static Transform3D LeuteTransform(in System.Numerics.Matrix4x4 m) => new(
        new Basis(new Vector3(m.M11, m.M12, m.M13), new Vector3(m.M21, m.M22, m.M23), new Vector3(m.M31, m.M32, m.M33)),
        new Vector3(m.M41, m.M42, m.M43));
}
