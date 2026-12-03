using System.Numerics;
using System.Runtime.CompilerServices;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle Grafik G3a (A 1.46.0 / S 0.75.0, Weisung P12-578, Kurzplan P12-350): Verdeckung auf dem Prozessor. Je Bild ein kleines
/// Tiefenbild (<see cref="Tiefenbild"/>) aus Kaesten, die ganz in geschlossenen Haeusern liegen (<see cref="Huelle"/>); ein Haus,
/// eine Zelle des Paket-Netzes oder ein Instancing-Stueck faellt nur weg, wenn es in jedem Bildpunkt sicher dahinter liegt. Das
/// Bild bleibt darum gleich (pixelgleich); die Grenzen zaehlen weiter ohne Verdeckung (Nico P12-573 Antwort 2a).
/// </summary>
public static class Verdeckung
{
    /// <summary>Versteckter Notschalter (Weisung P12-578 Punkt 2): „aus“ oder „0“ = ohne Verdeckung wie bis A 1.45.0.</summary>
    public const string NotschalterName = "LERNPLATTFORM_3D_VERDECKUNG";

    /// <summary>Grund fuer „ohne Verdeckung“ aus dem Notschalter (null = Verdeckung an).</summary>
    public static string? Aus(string? notschalter) =>
        notschalter?.Trim() is { } w && (string.Equals(w, "aus", StringComparison.OrdinalIgnoreCase) || w == "0")
            ? "Notschalter " + NotschalterName + "=" + w : null;

    /// <summary>Der Notschalter dieses Prozesses (einmal gelesen).</summary>
    public static readonly string? AusGrund = Aus(Environment.GetEnvironmentVariable(NotschalterName));

    private static readonly AsyncLocal<bool> AusTest = new();

    /// <summary>Gegenprobe (nur Tests, je Ablauf): ohne Verdeckung zaehlen.</summary>
    public static bool AusFuerTests { get => AusTest.Value; set => AusTest.Value = value; }

    /// <summary>Verdeckung fuer diesen Ablauf an (kein Notschalter, keine Gegenprobe)?</summary>
    public static bool An => AusGrund is null && !AusTest.Value;
}

/// <summary>
/// Welle G3a: die Huelle eines Hauses (Netz in der Welt): Kugel und Kasten um das ganze Netz (fuer den Sichtkegel und als
/// verdecktes Stueck) und der Kasten INNEN (<see cref="Innen"/>), der ganz von Waenden und Dach umschlossen ist (als Verdecker).
/// Der innere Kasten wird einmal je Netz gerechnet (<see cref="InnenRechnen"/>, im Spiel nebenher); bis er fertig ist, verdeckt
/// das Haus nichts (das Bild bleibt gleich, es wird nur nichts gespart).
/// </summary>
public sealed class Huelle
{
    private static readonly ConditionalWeakTable<Netz, Huelle> Vorrat = [];

    private readonly Lazy<(Vector3 Min, Vector3 Max)?> _innen;
    private int _gestartet;

    private Huelle(Netz netz)
    {
        Kugel = netz.Kugel();
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        for (var e = 0; e < netz.AnzahlEcken; e++)
        {
            var p = netz.Ort(e);
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }
        (Min, Max) = netz.AnzahlEcken == 0 ? (Vector3.Zero, Vector3.Zero) : (min, max);
        _innen = new Lazy<(Vector3, Vector3)?>(() => InnenRechnen(netz), LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <summary>Die Huelle eines Netzes (dasselbe Netz = dieselbe Huelle, der innere Kasten wird nur einmal gerechnet).</summary>
    public static Huelle Fuer(Netz netz) => Vorrat.GetValue(netz, n => new Huelle(n));

    /// <summary>Kugel um das Netz (wie <see cref="Netz.Kugel"/>).</summary>
    public (Vector3 Mitte, float Halb) Kugel { get; }

    /// <summary>Kasten um alle Ecken des Netzes.</summary>
    public Vector3 Min { get; }

    /// <inheritdoc cref="Min"/>
    public Vector3 Max { get; }

    /// <summary>Innerer Kasten, falls schon gerechnet (sonst null; nie blockierend).</summary>
    public (Vector3 Min, Vector3 Max)? Innen => _innen.IsValueCreated ? _innen.Value : null;

    /// <summary>Ist der innere Kasten gerechnet (auch wenn es keinen gibt)?</summary>
    public bool Fertig => _innen.IsValueCreated;

    /// <summary>Den inneren Kasten nebenher rechnen (einmal je Huelle).</summary>
    public void Starten()
    {
        if (Interlocked.Exchange(ref _gestartet, 1) == 0 && !_innen.IsValueCreated)
        {
            _ = Nebenher.Starten(() => _innen.Value);
        }
    }

    /// <summary>Innerer Kasten, wenn noetig jetzt gerechnet (Zaehlung, Tests).</summary>
    public (Vector3 Min, Vector3 Max)? InnenWarten() => _innen.Value;

    /// <summary>Hoechstens so viele Zellen je Achse im Raster der Huelle.</summary>
    public const int ZellenHoechstens = 96;

    /// <summary>Kleinste Zelle des Rasters (Welt); kleinere Haeuser bekommen feinere Zellen nicht.</summary>
    public const float ZelleMindestens = 0.02f;

    /// <summary>
    /// Kasten ganz innerhalb des Netzes, oder null (offenes Netz, zu klein). Rechnung: das Netz wird in ein Raster gelegt (jede Zelle,
    /// die eine Flaeche beruehrt, ist Wand; Punkte auf jedem Dreieck in hoechstens 1/3 Zelle Abstand); von aussen wird geflutet, was
    /// keine Wand ist. Was nicht erreicht wird, ist innen. Um die innere Zelle nahe der Mitte waechst ein Kasten, solange alle Zellen
    /// innen sind; zuletzt wird er um eine ganze Zelle je Seite kleiner (Sicherheitsrand, falls eine Flaeche eine Zelle nur streift).
    /// Ein Loch groesser als eine Zelle (Tuer offen, Durchgang, Glas fehlt) laesst die Flut hinein: dort ist nichts innen.
    /// </summary>
    public static (Vector3 Min, Vector3 Max)? InnenRechnen(Netz netz)
    {
        if (netz.AnzahlEcken == 0 || netz.Indizes.Count < 36)
        {
            return null;
        }
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        for (var e = 0; e < netz.AnzahlEcken; e++)
        {
            var p = netz.Ort(e);
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }
        var groesse = max - min;
        var zelle = MathF.Max(ZelleMindestens, MathF.Max(groesse.X, MathF.Max(groesse.Y, groesse.Z)) / ZellenHoechstens);
        // eine Zelle Luft rundum, damit die Flut aussen ganz herum kommt
        var ursprung = min - new Vector3(zelle);
        var nx = (int)MathF.Ceiling(groesse.X / zelle) + 3;
        var ny = (int)MathF.Ceiling(groesse.Y / zelle) + 3;
        var nz = (int)MathF.Ceiling(groesse.Z / zelle) + 3;
        if (nx < 5 || ny < 5 || nz < 5)
        {
            return null;
        }
        // 0 = frei, 1 = Wand, 2 = von aussen erreicht
        var raster = new byte[nx * ny * nz];
        int Index(int x, int y, int z) => (((z * ny) + y) * nx) + x;
        void Markieren(Vector3 p)
        {
            var q = (p - ursprung) / zelle;
            var x = Math.Clamp((int)MathF.Floor(q.X), 0, nx - 1);
            var y = Math.Clamp((int)MathF.Floor(q.Y), 0, ny - 1);
            var z = Math.Clamp((int)MathF.Floor(q.Z), 0, nz - 1);
            raster[Index(x, y, z)] = 1;
        }
        var schritt = zelle / 3f;
        var indizes = netz.IndizesFeld;
        for (var i = 0; i + 2 < indizes.Length; i += 3)
        {
            var a = netz.Ort((int)indizes[i]);
            var b = netz.Ort((int)indizes[i + 1]);
            var c = netz.Ort((int)indizes[i + 2]);
            var nab = Math.Max(1, (int)MathF.Ceiling(Vector3.Distance(a, b) / schritt));
            var nac = Math.Max(1, (int)MathF.Ceiling(Vector3.Distance(a, c) / schritt));
            var nbc = Math.Max(1, (int)MathF.Ceiling(Vector3.Distance(b, c) / schritt));
            var n = Math.Max(nab, Math.Max(nac, nbc));
            for (var u = 0; u <= n; u++)
            {
                for (var v = 0; v <= n - u; v++)
                {
                    Markieren(a + ((b - a) * (u / (float)n)) + ((c - a) * (v / (float)n)));
                }
            }
        }
        // Boden zu: Haeuser sind unten offen (Unterseiten weg). Die unterste Schicht mit Netz und die Luft darunter gelten als Wand;
        // ein Strahl kann trotzdem nie von unten in den Kasten (das Auge liegt ueber seinem Boden, Tiefenbild.VerdeckerDazu)
        var boden = Math.Clamp((int)MathF.Floor((min.Y - ursprung.Y) / zelle), 0, ny - 1);
        for (var z = 0; z < nz; z++)
        {
            for (var y = 0; y <= Math.Max(1, boden); y++)
            {
                for (var x = 0; x < nx; x++)
                {
                    raster[Index(x, y, z)] = 1;
                }
            }
        }
        // Flut von aussen (Rand des Rasters ist frei)
        var stapel = new Stack<int>();
        for (var z = 0; z < nz; z++)
        {
            for (var y = 0; y < ny; y++)
            {
                for (var x = 0; x < nx; x++)
                {
                    if ((x == 0 || y == 0 || z == 0 || x == nx - 1 || y == ny - 1 || z == nz - 1) && raster[Index(x, y, z)] == 0)
                    {
                        raster[Index(x, y, z)] = 2;
                        stapel.Push(Index(x, y, z));
                    }
                }
            }
        }
        while (stapel.Count > 0)
        {
            var i = stapel.Pop();
            var x = i % nx;
            var y = i / nx % ny;
            var z = i / (nx * ny);
            void Weiter(int xx, int yy, int zz)
            {
                if (xx < 0 || yy < 0 || zz < 0 || xx >= nx || yy >= ny || zz >= nz)
                {
                    return;
                }
                var j = Index(xx, yy, zz);
                if (raster[j] == 0)
                {
                    raster[j] = 2;
                    stapel.Push(j);
                }
            }
            Weiter(x - 1, y, z);
            Weiter(x + 1, y, z);
            Weiter(x, y - 1, z);
            Weiter(x, y + 1, z);
            Weiter(x, y, z - 1);
            Weiter(x, y, z + 1);
        }
        bool Innen(int x, int y, int z) => raster[Index(x, y, z)] == 0;
        // Anfang: innere Zelle nahe der Mitte des Grundrisses, so tief wie moeglich (Haeuser stehen auf dem Boden)
        var (mx, mz) = (nx / 2, nz / 2);
        var start = (-1, -1, -1);
        var besterAbstand = int.MaxValue;
        for (var z = 0; z < nz; z++)
        {
            for (var y = 0; y < ny; y++)
            {
                for (var x = 0; x < nx; x++)
                {
                    if (!Innen(x, y, z))
                    {
                        continue;
                    }
                    var d = (Math.Abs(x - mx) + Math.Abs(z - mz)) * 4 + y;
                    if (d < besterAbstand)
                    {
                        (besterAbstand, start) = (d, (x, y, z));
                    }
                }
            }
        }
        if (start.Item1 < 0)
        {
            return null;
        }
        // Kasten wachsen lassen: reihum je Seite eine Schicht, solange die ganze neue Schicht innen ist
        int x0 = start.Item1, x1 = start.Item1, y0 = start.Item2, y1 = start.Item2, z0 = start.Item3, z1 = start.Item3;
        bool SchichtInnen(int ax0, int ax1, int ay0, int ay1, int az0, int az1)
        {
            if (ax0 < 0 || ay0 < 0 || az0 < 0 || ax1 >= nx || ay1 >= ny || az1 >= nz)
            {
                return false;
            }
            for (var z = az0; z <= az1; z++)
            {
                for (var y = ay0; y <= ay1; y++)
                {
                    for (var x = ax0; x <= ax1; x++)
                    {
                        if (!Innen(x, y, z))
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }
        var gewachsen = true;
        while (gewachsen)
        {
            gewachsen = false;
            if (SchichtInnen(x0 - 1, x0 - 1, y0, y1, z0, z1)) { x0--; gewachsen = true; }
            if (SchichtInnen(x1 + 1, x1 + 1, y0, y1, z0, z1)) { x1++; gewachsen = true; }
            if (SchichtInnen(x0, x1, y0, y1, z0 - 1, z0 - 1)) { z0--; gewachsen = true; }
            if (SchichtInnen(x0, x1, y0, y1, z1 + 1, z1 + 1)) { z1++; gewachsen = true; }
            if (SchichtInnen(x0, x1, y0 - 1, y0 - 1, z0, z1)) { y0--; gewachsen = true; }
            if (SchichtInnen(x0, x1, y1 + 1, y1 + 1, z0, z1)) { y1++; gewachsen = true; }
        }
        // Sicherheitsrand: eine ganze Zelle je Seite
        var kmin = ursprung + (new Vector3(x0 + 1, y0 + 1, z0 + 1) * zelle);
        var kmax = ursprung + (new Vector3(x1, y1, z1) * zelle);
        var k = kmax - kmin;
        // zu kleine Kaesten verdecken kaum etwas und kosten nur Zeit
        if (k.X < 2 * zelle || k.Y < 2 * zelle || k.Z < 2 * zelle || k.X * k.Y * k.Z < 0.02f * groesse.X * groesse.Y * groesse.Z)
        {
            return null;
        }
        return (kmin, kmax);
    }
}

/// <summary>
/// Welle G3a: das Tiefenbild eines Bilds (<see cref="Breite"/> × <see cref="Hoehe"/> Punkte ueber den ganzen Bildschirm). Je Punkt
/// steht die groesste Tiefe (Abstand nach vorn), bis zu der ein Verdecker den ganzen Punkt sicher deckt; ein Stueck ist verdeckt,
/// wenn sein naechster Punkt in jedem beruehrten Punkt dahinter liegt. Ein Satz je Flaeche, jedes Bild neu gefuellt (keine neuen
/// Felder je Bild).
/// </summary>
public sealed class Tiefenbild
{
    public const int Breite = 128;

    public const int Hoehe = 64;

    /// <summary>Kachel fuer die schnelle Pruefung (groesste Tiefe je Kachel).</summary>
    public const int Kachel = 8;

    private const int Kx = Breite / Kachel;
    private const int Ky = Hoehe / Kachel;

    /// <summary>
    /// Ein Stueck gilt erst als dahinter, wenn es um diesen Anteil weiter weg liegt (Rechengenauigkeit und Tiefenpuffer der
    /// Grafikkarte: was so knapp dahinter liegt, koennte dort durchscheinen; 1 % ist weit darueber).
    /// </summary>
    public const float Zugabe = 0.01f;

    private readonly float[] _t = new float[Breite * Hoehe];
    private readonly float[] _kachelMax = new float[Kx * Ky];
    private readonly float[] _ecken = new float[(Breite + 1) * (Hoehe + 1)];
    private Matrix4x4 _sp;
    private Vector4 _w;
    private Vector3 _o00, _ox, _oy, _f00, _fx, _fy;
    private float _nah, _fern;
    private Vector3 _auge;
    private Sichtkegel _kegel;

    /// <summary>
    /// Nur Gegenprobe der Messung (Start-Test): jedes Haus deckt mit einem zu grossen Kasten (1,5-mal der Kasten um das ganze Netz);
    /// dann muss der Bildvergleich Unterschiede finden.
    /// </summary>
    public bool ZuGrossFuerTests { get; set; }

    /// <summary>Deckt irgendein Verdecker einen Punkt? (Sonst ist nichts verdeckt.)</summary>
    public bool Leer { get; private set; } = true;

    /// <summary>Verdecker dieses Bilds.</summary>
    public int Verdecker { get; private set; }

    /// <summary>Neues Bild mit Kamera <paramref name="sichtProj"/> und Auge <paramref name="auge"/>.</summary>
    public void Beginnen(Matrix4x4 sichtProj, Vector3 auge)
    {
        _sp = sichtProj;
        _auge = auge;
        _kegel = new Sichtkegel(sichtProj);
        _w = new Vector4(sichtProj.M14, sichtProj.M24, sichtProj.M34, sichtProj.M44);
        Matrix4x4.Invert(sichtProj, out var inv);
        Vector3 Punkt(float x, float y, float z)
        {
            var p = Vector4.Transform(new Vector4(x, y, z, 1f), inv);
            return new Vector3(p.X, p.Y, p.Z) / p.W;
        }
        // auf der nahen und der fernen Ebene haengt der Ort linear vom Bildpunkt ab
        _o00 = Punkt(-1f, 1f, 0f);
        _ox = Punkt(1f, 1f, 0f) - _o00;
        _oy = Punkt(-1f, -1f, 0f) - _o00;
        _f00 = Punkt(-1f, 1f, 1f);
        _fx = Punkt(1f, 1f, 1f) - _f00;
        _fy = Punkt(-1f, -1f, 1f) - _f00;
        _nah = Tiefe(_o00);
        _fern = Tiefe(_f00);
        Array.Fill(_t, float.PositiveInfinity);
        Leer = true;
        Verdecker = 0;
    }

    /// <summary>Tiefe eines Punkts der Welt (Abstand nach vorn, w der Projektion).</summary>
    public float Tiefe(Vector3 p) => (p.X * _w.X) + (p.Y * _w.Y) + (p.Z * _w.Z) + _w.W;

    private bool Projizieren(Vector3 p, out float x, out float y, out float w)
    {
        var c = Vector4.Transform(new Vector4(p, 1f), _sp);
        w = c.W;
        if (w <= _nah * (1f + Zugabe))
        {
            x = y = 0;
            return false;
        }
        x = ((c.X / w) + 1f) * 0.5f * Breite;
        y = (1f - (c.Y / w)) * 0.5f * Hoehe;
        return true;
    }

    /// <summary>
    /// Bildpunkt-Rechteck eines Kastens; false = ein Teil liegt vor der nahen Ebene (oder hinter dem Auge).
    /// <paramref name="nahste"/> = kleinste Tiefe seiner Ecken.
    /// </summary>
    private bool Rechteck(Vector3 min, Vector3 max, out int x0, out int y0, out int x1, out int y1, out float nahste)
    {
        float ax = float.MaxValue, ay = float.MaxValue, bx = float.MinValue, by = float.MinValue;
        nahste = float.MaxValue;
        x0 = y0 = x1 = y1 = 0;
        for (var i = 0; i < 8; i++)
        {
            var p = new Vector3((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z);
            if (!Projizieren(p, out var x, out var y, out var w))
            {
                return false;
            }
            ax = MathF.Min(ax, x);
            bx = MathF.Max(bx, x);
            ay = MathF.Min(ay, y);
            by = MathF.Max(by, y);
            nahste = MathF.Min(nahste, w);
        }
        x0 = Math.Max(0, (int)MathF.Floor(ax));
        y0 = Math.Max(0, (int)MathF.Floor(ay));
        x1 = Math.Min(Breite, (int)MathF.Ceiling(bx));
        y1 = Math.Min(Hoehe, (int)MathF.Ceiling(by));
        return true;
    }

    /// <summary>
    /// Eintritt des Strahls durch die Ecke (<paramref name="ex"/>, <paramref name="ey"/>) des Rasters in den Kasten als Tiefe;
    /// NaN, wenn er ihn nicht trifft oder auf der nahen Ebene schon darin beginnt.
    /// </summary>
    private float Eintritt(int ex, int ey, Vector3 min, Vector3 max)
    {
        var fx = ex / (float)Breite;
        var fy = ey / (float)Hoehe;
        var o = _o00 + (_ox * fx) + (_oy * fy);
        var d = _f00 + (_fx * fx) + (_fy * fy) - o;
        float t0 = float.NegativeInfinity, t1 = float.PositiveInfinity;
        for (var a = 0; a < 3; a++)
        {
            var oa = a == 0 ? o.X : a == 1 ? o.Y : o.Z;
            var da = a == 0 ? d.X : a == 1 ? d.Y : d.Z;
            var mn = a == 0 ? min.X : a == 1 ? min.Y : min.Z;
            var mx = a == 0 ? max.X : a == 1 ? max.Y : max.Z;
            if (MathF.Abs(da) < 1e-12f)
            {
                if (oa < mn || oa > mx)
                {
                    return float.NaN;
                }
                continue;
            }
            var ta = (mn - oa) / da;
            var tb = (mx - oa) / da;
            if (ta > tb)
            {
                (ta, tb) = (tb, ta);
            }
            t0 = MathF.Max(t0, ta);
            t1 = MathF.Min(t1, tb);
        }
        // der Strahl muss von aussen durch eine Seite eintreten (beginnt er im Kasten, saehe man ins Haus hinein)
        if (!(t0 > 0f) || t0 > t1 || t0 > 1f)
        {
            return float.NaN;
        }
        return _nah + ((_fern - _nah) * t0);
    }

    /// <summary>
    /// Ein Verdecker (innerer Kasten eines Hauses); <paramref name="kugel"/> = Kugel um das Haus fuer den Sichtkegel. Nur wenn das
    /// Auge ueber dem Boden des Kastens und nicht darin ist (sonst kaeme ein Strahl von unten oder innen hinein, wo das Haus offen
    /// sein darf).
    /// </summary>
    public void VerdeckerDazu(Vector3 min, Vector3 max, (Vector3 Mitte, float Halb) kugel)
    {
        if (kugel.Halb < 0 || !_kegel.Enthaelt(kugel.Mitte, kugel.Halb) || _auge.Y <= min.Y
            || (_auge.X >= min.X && _auge.X <= max.X && _auge.Z >= min.Z && _auge.Z <= max.Z && _auge.Y <= max.Y))
        {
            return;
        }
        if (!Rechteck(min, max, out var x0, out var y0, out var x1, out var y1, out _) || x0 >= x1 || y0 >= y1)
        {
            return;
        }
        var b = x1 - x0 + 1;
        for (var y = y0; y <= y1; y++)
        {
            for (var x = x0; x <= x1; x++)
            {
                _ecken[((y - y0) * b) + (x - x0)] = Eintritt(x, y, min, max);
            }
        }
        var gedeckt = false;
        for (var y = y0; y < y1; y++)
        {
            for (var x = x0; x < x1; x++)
            {
                var i = ((y - y0) * b) + (x - x0);
                var a = _ecken[i];
                var c = _ecken[i + 1];
                var e = _ecken[i + b];
                var f = _ecken[i + b + 1];
                if (float.IsNaN(a) || float.IsNaN(c) || float.IsNaN(e) || float.IsNaN(f))
                {
                    continue;
                }
                // die Vorderseite eines Kastens ist im Bild gewoelbt nach vorn: ihre groesste Tiefe ueber den Punkt liegt an einer Ecke
                var m = MathF.Max(MathF.Max(a, c), MathF.Max(e, f));
                var k = (y * Breite) + x;
                if (m < _t[k])
                {
                    _t[k] = m;
                    gedeckt = true;
                }
            }
        }
        if (gedeckt)
        {
            Leer = false;
            Verdecker++;
        }
    }

    /// <summary>Nach dem letzten Verdecker: groesste Tiefe je Kachel.</summary>
    public void Fertig()
    {
        for (var ky = 0; ky < Ky; ky++)
        {
            for (var kx = 0; kx < Kx; kx++)
            {
                var m = 0f;
                for (var y = ky * Kachel; y < (ky + 1) * Kachel; y++)
                {
                    for (var x = kx * Kachel; x < (kx + 1) * Kachel; x++)
                    {
                        m = MathF.Max(m, _t[(y * Breite) + x]);
                    }
                }
                _kachelMax[(ky * Kx) + kx] = m;
            }
        }
    }

    /// <summary>Liegt der Kasten sicher ganz hinter Verdeckern (in jedem Bildpunkt, den er beruehrt)?</summary>
    public bool Verdeckt(Vector3 min, Vector3 max)
    {
        if (Leer || !Rechteck(min, max, out var x0, out var y0, out var x1, out var y1, out var nahste) || x0 >= x1 || y0 >= y1)
        {
            return false;
        }
        var grenze = nahste * (1f - Zugabe);
        for (var ky = y0 / Kachel; ky <= (y1 - 1) / Kachel; ky++)
        {
            for (var kx = x0 / Kachel; kx <= (x1 - 1) / Kachel; kx++)
            {
                if (_kachelMax[(ky * Kx) + kx] < grenze)
                {
                    continue;
                }
                var ya = Math.Max(y0, ky * Kachel);
                var yb = Math.Min(y1, (ky + 1) * Kachel);
                var xa = Math.Max(x0, kx * Kachel);
                var xb = Math.Min(x1, (kx + 1) * Kachel);
                for (var y = ya; y < yb; y++)
                {
                    for (var x = xa; x < xb; x++)
                    {
                        if (!(_t[(y * Breite) + x] < grenze))
                        {
                            return false;
                        }
                    }
                }
            }
        }
        return true;
    }

    /// <summary>Wie <see cref="Verdeckt(Vector3, Vector3)"/> fuer eine Kugel (der Kasten um sie).</summary>
    public bool Verdeckt(Vector3 mitte, float halb) => halb >= 0 && Verdeckt(mitte - new Vector3(halb), mitte + new Vector3(halb));

    /// <summary>
    /// Gemeinsamer Weg fuer Zeichnen und Zaehlung: Bild beginnen, jede fertige Huelle eines Hauses als Verdecker (ausser den halb
    /// durchsichtigen <paramref name="durchsichtig"/>), fertig. Gibt sich selbst zurueck, oder null, wenn nichts verdeckt.
    /// </summary>
    public Tiefenbild? Fuellen<T>(Matrix4x4 sichtProj, Vector3 auge, Dictionary<T, Huelle> haeuser, ISet<T>? durchsichtig, bool warten = false)
        where T : notnull
    {
        Beginnen(sichtProj, auge);
        foreach (var (haus, h) in haeuser)
        {
            if (durchsichtig is not null && durchsichtig.Contains(haus))
            {
                continue;
            }
            if (ZuGrossFuerTests)
            {
                // Gegenprobe: der ganze Kasten um das Haus, halb so gross noch einmal dazu (deckt sichtbare Teile dahinter zu)
                var m = (h.Min + h.Max) / 2f;
                var g = (h.Max - h.Min) * 0.75f;
                VerdeckerDazu(new Vector3(m.X - g.X, h.Min.Y, m.Z - g.Z), new Vector3(m.X + g.X, h.Min.Y + (2f * g.Y), m.Z + g.Z), (m, h.Kugel.Halb * 2f));
                continue;
            }
            if ((warten ? h.InnenWarten() : h.Innen) is { } innen)
            {
                VerdeckerDazu(innen.Min, innen.Max, h.Kugel);
            }
        }
        Fertig();
        return Leer ? null : this;
    }
}
