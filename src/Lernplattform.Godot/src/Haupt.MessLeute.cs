using System.Globalization;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotSpiel.Figuren;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.62.0 (Weisung P12-861 E3, Kurzplan B2P-30 Abschnitt 6): Messpunkt Leute. Nach den 8 Runden des Messlaufs (nicht Tor 1, nicht
/// Kosten) sechs weitere Abschnitte am Messort (Tag, Neigung 52, Kamera dreht wie in den Runden), mit eigener Figur plus 1, 10 und 16
/// Leuten: "draussen" = Wartende (Fernfassung in Ruhehaltung, ein Netz je Koerper wie an den Haltestellen), "drinnen" = bewegte
/// Personen wie im Innenraum (je Figur ein Netz mit Atlas, Nah-/Fernfassung nach Abstand). Die Leute stehen in einer Spirale 1,5 bis
/// 5,5 m um die Spielfigur. Die Ergebnisse stehen getrennt im Bericht; "Zusammen" und Tor 1 zaehlen weiter nur die 8 Runden.
/// </summary>
public partial class Haupt
{
    /// <summary>Abschnitte des Messpunkts: (draussen?, Zahl der Leute).</summary>
    public static readonly (bool Draussen, int Zahl)[] MessLeute = [(true, 1), (true, 10), (true, 16), (false, 1), (false, 10), (false, 16)];

    private static readonly string[] MessLeuteNamen = [.. MessLeute.Select(m => string.Create(CultureInfo.InvariantCulture,
        $"Leute {(m.Draussen ? "draussen" : "drinnen")} {m.Zahl} (Tag, Neigung 52)"))];

    private readonly List<Messung.Ergebnis> _leuteErgebnisse = [];
    private readonly List<Spielfigur> _messLeuteFiguren = [];
    private readonly List<(MultiMeshInstance3D Knoten, ShaderMaterial Material)> _messLeuteWartend = [];

    /// <summary>Mit Messpunkt Leute (nicht im Tor-1-Lauf, der feste Vergleichszahlen hat).</summary>
    private bool MitMessLeute => !_tor1Lauf;

    /// <summary>Ort der Person <paramref name="i"/> um die Spielfigur (Spirale, goldener Winkel), in Welt-Einheiten.</summary>
    private Vector3 MessLeuteOrt(int i)
    {
        var w = i * 2.39996f;
        var r = (1.5f + (i * 0.25f)) * StadtSzene.Meter;
        var x = _ort.X + (MathF.Sin(w) * r);
        var z = _ort.Z + (MathF.Cos(w) * r);
        return new Vector3(x, _d?.BodenAn(x, z) ?? _ort.Y, z);
    }

    private void MessLeuteSetzen(int nr)
    {
        MessLeuteWeg();
        var (draussen, zahl) = MessLeute[nr];
        if (draussen)
        {
            for (var k = 0; k < 2; k++)
            {
                var (haut, haar, oben) = Spielfigur.WartendFarben(WartendKoerper[k]);
                var (netz, atlas) = WartendNetz(WartendKoerper[k]);
                var mat = FigurLicht.WartendMaterial(atlas, haut, haar, oben);
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, UseColors = true, Mesh = netz, InstanceCount = zahl };
                var je = 0;
                for (var i = 0; i < zahl; i++)
                {
                    var (koerper, h, ha, o) = LeuteWahl.Wartend(1000 + i);
                    if ((koerper == "frau" ? 1 : 0) != k) { continue; }
                    var ort = MessLeuteOrt(i);
                    var zur = MathF.Atan2(_ort.X - ort.X, _ort.Z - ort.Z);
                    mm.SetInstanceTransform(je, new Transform3D(new Basis(Vector3.Up, zur).Scaled(new Vector3(StadtSzene.Meter, StadtSzene.Meter, StadtSzene.Meter)), ort));
                    mm.SetInstanceColor(je, Colors.White);
                    mm.SetInstanceCustomData(je, new Color((h + 0.5f) / 8f, (ha + 0.5f) / 8f, (o + 0.5f) / 8f, 0f));
                    je++;
                }
                mm.VisibleInstanceCount = je;
                var knoten = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = je > 0, Name = "MessLeute_" + WartendKoerper[k] };
                AddChild(knoten);
                _messLeuteWartend.Add((knoten, mat));
            }
        }
        else
        {
            for (var i = 0; i < zahl; i++)
            {
                var kennung = "messlauf:" + i.ToString(CultureInfo.InvariantCulture);
                var f = new Spielfigur(LeuteWahl.Aussehen(null, kennung), zusammen: true, nahBis: LeuteNahBisM * StadtSzene.Meter)
                {
                    ZeitVersatz = (LeuteWahl.Zahl(kennung) % 1000) / 1000f * 2f,
                };
                foreach (var m in f.Modell.Haut)
                {
                    m.CastShadow = _sonne.ShadowEnabled ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
                }
                AddChild(f.Knoten);
                _messLeuteFiguren.Add(f);
            }
        }
        MessLeuteTakt(0f);
    }

    /// <summary>Je Bild des Messpunkts: Licht wie die Stadt, bewegte Personen in Ruhehaltung mit Blick zur Spielfigur.</summary>
    private void MessLeuteTakt(float dt)
    {
        if (_materialien.Count == 0) { return; }
        var quelle = _materialien[0];
        foreach (var (_, mat) in _messLeuteWartend)
        {
            foreach (var name in FigurLicht.Werte) { mat.SetShaderParameter(name, quelle.GetShaderParameter(name)); }
        }
        for (var i = 0; i < _messLeuteFiguren.Count; i++)
        {
            var f = _messLeuteFiguren[i];
            foreach (var name in FigurLicht.Werte) { f.LichtSetzen(name, quelle.GetShaderParameter(name)); }
            var ort = MessLeuteOrt(i);
            f.Takt(dt, ort, Mathf.RadToDeg(MathF.Atan2(_ort.X - ort.X, _ort.Z - ort.Z)), StadtSzene.Meter, 0f, FigurTun.Stehen);
        }
    }

    private void MessLeuteWeg()
    {
        foreach (var f in _messLeuteFiguren) { f.Knoten.QueueFree(); }
        _messLeuteFiguren.Clear();
        foreach (var (k, _) in _messLeuteWartend) { k.QueueFree(); }
        _messLeuteWartend.Clear();
    }

    /// <summary>Abschnitt des Messpunkts Leute im Bericht (eigener Block, nach "Zusammen").</summary>
    private string MessLeuteText()
    {
        if (_leuteErgebnisse.Count == 0) { return ""; }
        var s = new System.Text.StringBuilder();
        s.Append("Messpunkt Leute (eigene Figur plus 1/10/16 Leute um sie, draussen = Wartende in Ruhehaltung, drinnen = bewegte Personen wie im Innenraum; je 7,5 s, Kamera dreht 90 Grad):\n");
        foreach (var e in _leuteErgebnisse)
        {
            s.Append(Messung.Zeile(e)).Append(" = wie Stufe ").Append(WieStufe(e.Dreiecke, e.Aufrufe)).Append('\n');
        }
        return s.ToString();
    }
}
