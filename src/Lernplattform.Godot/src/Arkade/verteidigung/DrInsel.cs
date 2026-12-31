using Godot;
using Godot.Collections;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>Ein Punkt der Missionskarte in Bildpunkten der Originalkarte; <paramref name="Mission"/> leer = kommt spaeter.</summary>
public sealed record DrPunkt(string Gebiet, int Nr, Vector2 Ort, string Mission);

/// <summary>
/// Die Missionskarte: Nicos Originalkarte als Bild (AE-67), kein Dreieck Gelaende. Neun Gebiete, 41 Missionen; Punkte, Wege und den Drachen malt
/// <see cref="DrAnzeige"/> darueber, die Namen stehen schon im Bild. Das Meer reicht in jedem Bildformat bis an den Rand, die Karte behaelt ihr Seitenverhaeltnis.
/// </summary>
public sealed partial class DrInsel : CanvasLayer
{
    /// <summary>Platz oben und fuer die Knopfleiste unten, in Einheiten der Anzeige.</summary>
    private const float Oben = 14, Unten = 72, Seite = 14;

    /// <summary>Der Rahmen in Einheiten je Bildpunkt seines Bilds.</summary>
    private const float RahmenMass = 0.36f;

    private readonly ColorRect _bild;
    private readonly NinePatchRect _rahmen;
    private readonly ShaderMaterial _stoff;
    private readonly Rect2 _inhalt;
    private readonly System.Collections.Generic.Dictionary<string, Vector2[]> _wege;
    private Vector2 _anfang;
    private float _mass = 1;

    public DrInsel(DrWerte werte)
    {
        Name = "Insel";
        Layer = -1;   // unter der Anzeige
        var d = DrBild.Lesen("weltkarte.json");
        Punkte = [.. d["punkte"].AsGodotArray().Select(v => v.AsGodotArray()).Select(p =>
        {
            var (gebiet, nr) = ((string)p[0], (int)p[1]);
            var kennung = Kennung(gebiet, nr);
            return new DrPunkt(gebiet, nr, new Vector2((float)p[2], (float)p[3]), werte.Missionen.ContainsKey(kennung) ? kennung : "");
        })];
        _wege = d["wege"].AsGodotDictionary().ToDictionary(w => (string)w.Key, w => w.Value.AsGodotArray().Select(o => o.AsFloat32Array()).Select(o => new Vector2(o[0], o[1])).ToArray());
        var inhalt = d["inhalt"].AsFloat32Array();
        _inhalt = new Rect2(inhalt[0], inhalt[1], inhalt[2], inhalt[3]);
        _stoff = DrBild.Bemalt("karte", ("karte", "karte.webp"), ("meer", "meer.png"));
        foreach (var name in new[] { "fenster", "netz" })
        {
            var f = d[name].AsFloat32Array();
            _stoff.SetShaderParameter(name, new Vector4(f[0], f[1], f[2], f[3]));
        }
        AddChild(_bild = new ColorRect { Material = _stoff, MouseFilter = Control.MouseFilterEnum.Ignore });
        AddChild(_rahmen = new NinePatchRect
        {
            Texture = DrBild.Bild("rahmen.png"),
            PatchMarginLeft = 48,
            PatchMarginRight = 48,
            PatchMarginTop = 48,
            PatchMarginBottom = 48,
            DrawCenter = false,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
    }

    public IReadOnlyList<DrPunkt> Punkte { get; }

    private static string Kennung(string gebiet, int nr) => gebiet == "prolog" ? gebiet : $"{gebiet}_{nr}";

    /// <summary>Rueckt die Karte in den Platz links neben der Missionstafel, auf jedem Bildschirm ganz sichtbar und nie verzerrt.</summary>
    /// <param name="flaeche">Groesse der Anzeige in Einheiten.</param>
    /// <param name="jeEinheit">Bildpunkte des Schirms je Einheit.</param>
    public void Einpassen(Vector2 flaeche, float jeEinheit)
    {
        var platz = new Rect2(Seite, Oben, flaeche.X - DrAnzeige.MissionstafelBreite - (2 * Seite), flaeche.Y - Oben - Unten);
        _mass = Math.Min(platz.Size.X / _inhalt.Size.X, platz.Size.Y / _inhalt.Size.Y);
        _anfang = _inhalt.GetCenter() - (platz.GetCenter() / _mass);
        _bild.Size = flaeche * jeEinheit;
        _stoff.SetShaderParameter("anfang", _anfang);
        _stoff.SetShaderParameter("schritt", 1 / (_mass * jeEinheit));
        _rahmen.Scale = Vector2.One * RahmenMass * jeEinheit;
        _rahmen.Size = flaeche / RahmenMass;
    }

    /// <summary>Wo eine Stelle der Karte auf der Anzeige liegt, in Einheiten.</summary>
    public Vector2 Schirm(Vector2 ort) => (ort - _anfang) * _mass;

    /// <summary>Der Weg zu einer Mission als Punkte in gleichem Abstand (Einheiten der Anzeige), ohne die beiden Orte selbst.</summary>
    public IEnumerable<Vector2> Weg(string von, string nach, float abstand, float frei)
    {
        var kurve = new Curve2D { BakeInterval = 4 };
        Vector2 Ort(string mission) => Schirm(Punkte.First(p => p.Mission == mission).Ort);
        Vector2[] stellen = [Ort(von), .. _wege[nach].Select(Schirm), Ort(nach)];
        for (var i = 0; i < stellen.Length; i++)
        {
            var schwung = (stellen[Math.Min(i + 1, stellen.Length - 1)] - stellen[Math.Max(i - 1, 0)]) / 6;
            kurve.AddPoint(stellen[i], -schwung, schwung);
        }
        var lang = kurve.GetBakedLength() - (2 * frei);
        var anzahl = Math.Max(1, Mathf.RoundToInt(lang / abstand));
        return Enumerable.Range(0, anzahl + 1).Select(i => kurve.SampleBaked(frei + (lang * i / anzahl)));
    }
}
