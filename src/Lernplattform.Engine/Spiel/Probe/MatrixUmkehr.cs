using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.54.0 (Weisung H-11, Lauf 1477): Umkehrmatrix, auf jedem Prozessor bitgleich. <see cref="Matrix4x4.Invert"/> rechnet auf x64
/// mit SSE-Befehlen und auf ARM (Apple-Chip, Android) mit einfachen Rechenschritten; die Ergebnisse unterscheiden sich im letzten
/// Bit. Damit lagen weggefaerbte Tueren (<see cref="StadtTueren"/>, Lindenau und Gewerbehof) auf ARM um 0,002 mm anders, und die
/// Hausnetze passten nicht zur Vorrat-Datei. Hier immer dieselben Schritte in fester Reihenfolge (wie der einfache Weg von .NET 10,
/// nur Gleitkomma-Einzelschritte ohne zusammengefasste Multiplikation und Addition). Test <c>MatrixUmkehrTests</c>.
/// </summary>
public static class MatrixUmkehr
{
    /// <summary>Wie <see cref="Matrix4x4.Invert"/>: false (und NaN) bei Determinante 0.</summary>
    public static bool Invertieren(Matrix4x4 matrix, out Matrix4x4 ergebnis)
    {
        float a = matrix.M11, b = matrix.M12, c = matrix.M13, d = matrix.M14;
        float e = matrix.M21, f = matrix.M22, g = matrix.M23, h = matrix.M24;
        float i = matrix.M31, j = matrix.M32, k = matrix.M33, l = matrix.M34;
        float m = matrix.M41, n = matrix.M42, o = matrix.M43, p = matrix.M44;

        var kp_lo = Minus(k, p, l, o);
        var jp_ln = Minus(j, p, l, n);
        var jo_kn = Minus(j, o, k, n);
        var ip_lm = Minus(i, p, l, m);
        var io_km = Minus(i, o, k, m);
        var in_jm = Minus(i, n, j, m);

        var a11 = Drei(f, kp_lo, g, jp_ln, h, jo_kn);
        var a12 = -Drei(e, kp_lo, g, ip_lm, h, io_km);
        var a13 = Drei(e, jp_ln, f, ip_lm, h, in_jm);
        var a14 = -Drei(e, jo_kn, f, io_km, g, in_jm);

        var det = Mal(a, a11);
        det = Plus(det, Mal(b, a12));
        det = Plus(det, Mal(c, a13));
        det = Plus(det, Mal(d, a14));
        if (float.Abs(det) < float.Epsilon)
        {
            ergebnis = new Matrix4x4(float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN,
                float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN);
            return false;
        }
        var inv = 1.0f / det;

        var gp_ho = Minus(g, p, h, o);
        var fp_hn = Minus(f, p, h, n);
        var fo_gn = Minus(f, o, g, n);
        var ep_hm = Minus(e, p, h, m);
        var eo_gm = Minus(e, o, g, m);
        var en_fm = Minus(e, n, f, m);

        var gl_hk = Minus(g, l, h, k);
        var fl_hj = Minus(f, l, h, j);
        var fk_gj = Minus(f, k, g, j);
        var el_hi = Minus(e, l, h, i);
        var ek_gi = Minus(e, k, g, i);
        var ej_fi = Minus(e, j, f, i);

        ergebnis = new Matrix4x4(
            Mal(a11, inv), Mal(-Drei(b, kp_lo, c, jp_ln, d, jo_kn), inv), Mal(Drei(b, gp_ho, c, fp_hn, d, fo_gn), inv), Mal(-Drei(b, gl_hk, c, fl_hj, d, fk_gj), inv),
            Mal(a12, inv), Mal(Drei(a, kp_lo, c, ip_lm, d, io_km), inv), Mal(-Drei(a, gp_ho, c, ep_hm, d, eo_gm), inv), Mal(Drei(a, gl_hk, c, el_hi, d, ek_gi), inv),
            Mal(a13, inv), Mal(-Drei(a, jp_ln, b, ip_lm, d, in_jm), inv), Mal(Drei(a, fp_hn, b, ep_hm, d, en_fm), inv), Mal(-Drei(a, fl_hj, b, el_hi, d, ej_fi), inv),
            Mal(a14, inv), Mal(Drei(a, jo_kn, b, io_km, c, in_jm), inv), Mal(-Drei(a, fo_gn, b, eo_gm, c, en_fm), inv), Mal(Drei(a, fk_gj, b, ek_gi, c, ej_fi), inv));
        return true;
    }

    // x * y - z * w, Schritt fuer Schritt
    private static float Minus(float x, float y, float z, float w) => Mal(x, y) - Mal(z, w);

    // x1 * y1 - x2 * y2 + x3 * y3, Schritt fuer Schritt
    private static float Drei(float x1, float y1, float x2, float y2, float x3, float y3) => Plus(Mal(x1, y1) - Mal(x2, y2), Mal(x3, y3));

    // eigene Schritte (NoInlining): kein Uebersetzer darf Multiplikation und Addition zu einem Befehl zusammenfassen
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static float Mal(float x, float y) => x * y;

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static float Plus(float x, float y) => x + y;
}
