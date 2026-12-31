using Godot;
using Godot.Collections;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>Eine gebackene Karte (karte_&lt;name&gt;.json aus werkzeuge/arkade/aeterna_b): Wege, Sockel, Obelisk und Hoehen. Ohne Darstellung.</summary>
public sealed class DrKarte
{
    private readonly float[] _hoehen;
    private readonly int _nx;
    private readonly int _nz;
    private readonly float _jeMeter;
    private readonly (Vector2 Mitte, float Dreh, Vector2 Halb, float Oben)[] _stege;

    public DrKarte(string name, Dictionary d)
    {
        Name = name;
        var b = Zahlen(d["bereich"]);
        Bereich = new Rect2(b[0], b[1], b[2], b[3]);
        var s = Zahlen(d["spielfeld"]);
        Spielfeld = new Rect2(s[0], s[1], s[2], s[3]);
        Obelisk = Punkt(d["obelisk"]);
        Farbe = Color.FromHtml((string)d["farbe"]);
        Risse = Punkte(d["risse"]);
        Sockel = Punkte(d["sockel"]);
        Wege = [.. d["wege"].AsGodotArray().Select(w => new DrWeg(Punkte(w)))];
        _stege = [.. d["stege"].AsGodotArray<Dictionary>().Select(x => (Punkt(x["mitte"]), (float)x["dreh"], Punkt(x["halb"]), (float)x["oben"]))];
        Hindernisse = [.. d["hindernisse"].AsGodotArray().Select(Zahlen).Select(z => (new Vector2(z[0], z[1]), z[2], z[3]))];
        GrasTon = Color.FromHtml((string)d["gras_ton"]);
        WegTon = Color.FromHtml((string)d["weg_ton"]);
        Licht = d["licht"].AsGodotDictionary();
        _jeMeter = (float)d["hoehe_je_m"];
        _nx = (int)d["hoehe_nx"];
        _nz = (int)d["hoehe_nz"];
        _hoehen = Zahlen(d["hoehen"]);
        if (_hoehen.Length != _nx * _nz)
        {
            throw new InvalidOperationException($"Karte {name}: {_hoehen.Length} Hoehen, erwartet {_nx * _nz}");
        }
    }

    public string Name { get; }

    public Rect2 Bereich { get; }

    /// <summary>Hier duerfen Kamera und Kommandant hin (x, z).</summary>
    public Rect2 Spielfeld { get; }

    public Vector2 Obelisk { get; }

    public Color Farbe { get; }

    public Vector2[] Risse { get; }

    public Vector2[] Sockel { get; }

    public DrWeg[] Wege { get; }

    /// <summary>Baeume, Felsen und Klippen: Mitte, Radius und Hoehe ueber dem Boden.</summary>
    public (Vector2 Ort, float Radius, float Hoehe)[] Hindernisse { get; }

    public Color GrasTon { get; }

    public Color WegTon { get; }

    public Dictionary Licht { get; }

    /// <summary>Hoehe, auf der etwas steht: Boden oder Bruecke, was hoeher liegt.</summary>
    public float Hoehe(Vector2 p)
    {
        var x = Math.Clamp((p.X - Bereich.Position.X) * _jeMeter, 0, _nx - 1.001f);
        var z = Math.Clamp((p.Y - Bereich.Position.Y) * _jeMeter, 0, _nz - 1.001f);
        var (ix, iz) = ((int)x, (int)z);
        var i = (iz * _nx) + ix;
        var h = Mathf.Lerp(Mathf.Lerp(_hoehen[i], _hoehen[i + 1], x - ix), Mathf.Lerp(_hoehen[i + _nx], _hoehen[i + _nx + 1], x - ix), z - iz);
        foreach (var (mitte, dreh, halb, oben) in _stege)
        {
            // Drehung um die Hochachse: in der (x, z)-Ebene laeuft sie andersherum als Vector2.Rotated
            var lokal = (p - mitte).Rotated(dreh);
            if (Math.Abs(lokal.X) <= halb.X && Math.Abs(lokal.Y) <= halb.Y)
            {
                h = Math.Max(h, oben);
            }
        }
        return h;
    }

    public Vector3 Stand(Vector2 p, float dy = 0) => new(p.X, Hoehe(p) + dy, p.Y);

    private static float[] Zahlen(Variant v) => v.AsFloat32Array();

    private static Vector2 Punkt(Variant v) => new(Zahlen(v)[0], Zahlen(v)[1]);

    private static Vector2[] Punkte(Variant v) => [.. v.AsGodotArray().Select(Punkt)];
}

/// <summary>Ein Laufweg vom Schattenriss bis zum Obelisken, nach Metern abfragbar.</summary>
public sealed class DrWeg
{
    private readonly Vector2[] _punkte;
    private readonly float[] _bis;

    public DrWeg(Vector2[] punkte)
    {
        _punkte = punkte;
        _bis = new float[punkte.Length];
        for (var i = 1; i < punkte.Length; i++)
        {
            _bis[i] = _bis[i - 1] + punkte[i].DistanceTo(punkte[i - 1]);
        }
    }

    public float Laenge => _bis[^1];

    /// <summary>Ort und Laufrichtung nach <paramref name="meter"/> Metern. Die Richtung gilt fuer einen ganzen Koerper, darum ueber je einen Meter nach vorn und hinten.</summary>
    public (Vector2 Ort, Vector2 Richtung) Bei(float meter) => (Punkt(meter), (Punkt(Math.Min(meter + 1.5f, Laenge)) - Punkt(Math.Max(meter - 1.5f, 0))).Normalized());

    private Vector2 Punkt(float meter)
    {
        meter = Math.Clamp(meter, 0, Laenge);
        var i = System.Array.BinarySearch(_bis, meter);
        i = Math.Clamp(i < 0 ? ~i - 1 : i, 0, _punkte.Length - 2);
        var strecke = _bis[i + 1] - _bis[i];
        return _punkte[i].Lerp(_punkte[i + 1], strecke > 0 ? (meter - _bis[i]) / strecke : 0);
    }
}
