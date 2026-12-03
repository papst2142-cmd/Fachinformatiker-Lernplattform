namespace Lernplattform.Werkzeuge.Texturen;

/// <summary>Einfache, feste (gleiche Eingabe = gleiche Ausgabe) Kodierer fuer BC1 (Farbe) und BC4/BC5 (Normal-Map).</summary>
public static class Bc
{
    private static ushort Zu565(int r, int g, int b) => (ushort)(((r * 31 + 127) / 255 << 11) | ((g * 63 + 127) / 255 << 5) | ((b * 31 + 127) / 255));

    private static (int R, int G, int B) Aus565(ushort c)
    {
        int r = (c >> 11) & 31, g = (c >> 5) & 63, b = c & 31;
        return ((r << 3) | (r >> 2), (g << 2) | (g >> 4), (b << 3) | (b >> 2));
    }

    /// <summary>BC1 eines Bildes (RGBA, Breite und Hoehe Vielfache von 4), 8 Byte je 4x4-Block.</summary>
    public static byte[] Bc1(byte[] rgba, int b, int h)
    {
        var aus = new byte[(b / 4) * (h / 4) * 8];
        var block = new int[16 * 3];
        var o = 0;
        for (var by = 0; by < h; by += 4)
        {
            for (var bx = 0; bx < b; bx += 4)
            {
                for (var i = 0; i < 16; i++)
                {
                    var p = (((by + (i / 4)) * b) + bx + (i % 4)) * 4;
                    block[i * 3] = rgba[p]; block[(i * 3) + 1] = rgba[p + 1]; block[(i * 3) + 2] = rgba[p + 2];
                }
                Bc1Block(block, aus, o);
                o += 8;
            }
        }
        return aus;
    }

    private static void Bc1Block(int[] px, byte[] aus, int o)
    {
        // Hauptachse ueber den Mittelwert und die groesste Ausdehnung; Endpunkte = Projektion mit kleinem Einzug
        double mr = 0, mg = 0, mb = 0;
        for (var i = 0; i < 16; i++) { mr += px[i * 3]; mg += px[(i * 3) + 1]; mb += px[(i * 3) + 2]; }
        mr /= 16; mg /= 16; mb /= 16;
        double cxx = 0, cxy = 0, cxz = 0, cyy = 0, cyz = 0, czz = 0;
        for (var i = 0; i < 16; i++)
        {
            double r = px[i * 3] - mr, g = px[(i * 3) + 1] - mg, bl = px[(i * 3) + 2] - mb;
            cxx += r * r; cxy += r * g; cxz += r * bl; cyy += g * g; cyz += g * bl; czz += bl * bl;
        }
        double ax = 1, ay = 1, az = 1;
        for (var k = 0; k < 8; k++)
        {
            var nx = (cxx * ax) + (cxy * ay) + (cxz * az);
            var ny = (cxy * ax) + (cyy * ay) + (cyz * az);
            var nz = (cxz * ax) + (cyz * ay) + (czz * az);
            var l = Math.Sqrt((nx * nx) + (ny * ny) + (nz * nz));
            if (l < 1e-9) { break; }
            ax = nx / l; ay = ny / l; az = nz / l;
        }
        double tmin = double.MaxValue, tmax = double.MinValue;
        for (var i = 0; i < 16; i++)
        {
            var t = ((px[i * 3] - mr) * ax) + ((px[(i * 3) + 1] - mg) * ay) + ((px[(i * 3) + 2] - mb) * az);
            tmin = Math.Min(tmin, t); tmax = Math.Max(tmax, t);
        }
        var einzug = (tmax - tmin) / 32;
        tmin += einzug; tmax -= einzug;
        static int K(double v) => (int)Math.Clamp(Math.Round(v), 0, 255);
        var c0 = Zu565(K(mr + (ax * tmax)), K(mg + (ay * tmax)), K(mb + (az * tmax)));
        var c1 = Zu565(K(mr + (ax * tmin)), K(mg + (ay * tmin)), K(mb + (az * tmin)));
        if (c0 < c1) { (c0, c1) = (c1, c0); }
        uint idx = 0;
        if (c0 != c1)
        {
            var a = Aus565(c0); var e = Aus565(c1);
            var pal = new (int R, int G, int B)[]
            {
                a, e, (((2 * a.R) + e.R) / 3, ((2 * a.G) + e.G) / 3, ((2 * a.B) + e.B) / 3), ((a.R + (2 * e.R)) / 3, (a.G + (2 * e.G)) / 3, (a.B + (2 * e.B)) / 3),
            };
            for (var i = 0; i < 16; i++)
            {
                var best = 0; var bestD = int.MaxValue;
                for (var j = 0; j < 4; j++)
                {
                    int dr = px[i * 3] - pal[j].R, dg = px[(i * 3) + 1] - pal[j].G, db = px[(i * 3) + 2] - pal[j].B;
                    var d = (dr * dr) + (dg * dg) + (db * db);
                    if (d < bestD) { bestD = d; best = j; }
                }
                idx |= (uint)best << (2 * i);
            }
        }
        aus[o] = (byte)c0; aus[o + 1] = (byte)(c0 >> 8); aus[o + 2] = (byte)c1; aus[o + 3] = (byte)(c1 >> 8);
        aus[o + 4] = (byte)idx; aus[o + 5] = (byte)(idx >> 8); aus[o + 6] = (byte)(idx >> 16); aus[o + 7] = (byte)(idx >> 24);
    }

    /// <summary>BC5 (zwei BC4-Kanaele R und G) eines Bildes, 16 Byte je 4x4-Block.</summary>
    public static byte[] Bc5(byte[] rgba, int b, int h)
    {
        var aus = new byte[(b / 4) * (h / 4) * 16];
        var werte = new int[16];
        var o = 0;
        for (var by = 0; by < h; by += 4)
        {
            for (var bx = 0; bx < b; bx += 4)
            {
                for (var kanal = 0; kanal < 2; kanal++)
                {
                    for (var i = 0; i < 16; i++)
                    {
                        werte[i] = rgba[((((by + (i / 4)) * b) + bx + (i % 4)) * 4) + kanal];
                    }
                    Bc4Block(werte, aus, o);
                    o += 8;
                }
            }
        }
        return aus;
    }

    private static void Bc4Block(int[] w, byte[] aus, int o)
    {
        int lo = 255, hi = 0;
        foreach (var v in w) { lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
        aus[o] = (byte)hi; aus[o + 1] = (byte)lo;
        ulong bits = 0;
        if (hi > lo)
        {
            // Modus 8 Werte (r0 > r1): Index 0 = r0, 1 = r1, 2..7 dazwischen von r0 nach r1
            for (var i = 0; i < 16; i++)
            {
                var t = (double)(hi - w[i]) / (hi - lo) * 7;
                var stufe = (int)Math.Round(t);
                var index = stufe switch { 0 => 0, 7 => 1, _ => stufe + 1 };
                bits |= (ulong)index << (3 * i);
            }
        }
        for (var k = 0; k < 6; k++) { aus[o + 2 + k] = (byte)(bits >> (8 * k)); }
    }
}
