using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Engine-Welle V3b (Weisung P12-481): der Sichtkegel einer Matrix (Sicht mal Projektion) einmal je Bild vorbereitet. Die
/// fuenf Ebenen (vier Seiten und die Ebene vor der Kamera) und ihre Laengen rechnet <see cref="FestUebergang.ImSichtkegel"/>
/// bis A 1.27.0 fuer JEDE Kugel neu; hier einmal, danach je Kugel dieselben Rechenschritte in derselben Reihenfolge (gleiche
/// Gleitkomma-Ergebnisse, Test <c>SichtkegelTests</c> gegen die alte Rechnung). Die Grenzen live des Werkzeugs pruefen je Bild
/// alle Stuecke des Instancing einer grossen Karte.
/// </summary>
public readonly struct Sichtkegel
{
    private readonly Vector4 _e0, _e1, _e2, _e3, _e4;
    private readonly float _l0, _l1, _l2, _l3, _l4;

    /// <summary>Gegenprobe V3b (nur Tests, je Ablauf): Schleifen rufen je Kugel <see cref="FestUebergang.ImSichtkegel"/> wie bis A 1.27.0.</summary>
    public static bool AltFuerTests { get => Alt.Value; set => Alt.Value = value; }
    private static readonly AsyncLocal<bool> Alt = new();

    private readonly Matrix4x4 _sichtProj;
    private readonly bool _alt;

    public Sichtkegel(Matrix4x4 sichtProj)
    {
        _sichtProj = sichtProj;
        _alt = Alt.Value;
        var m = sichtProj;
        Vector4 s0 = new(m.M11, m.M21, m.M31, m.M41), s1 = new(m.M12, m.M22, m.M32, m.M42),
            s2 = new(m.M13, m.M23, m.M33, m.M43), s3 = new(m.M14, m.M24, m.M34, m.M44);
        (_e0, _e1, _e2, _e3, _e4) = (s3 + s0, s3 - s0, s3 + s1, s3 - s1, s2);
        _l0 = Laenge(_e0);
        _l1 = Laenge(_e1);
        _l2 = Laenge(_e2);
        _l3 = Laenge(_e3);
        _l4 = Laenge(_e4);
    }

    private static float Laenge(Vector4 e) => new Vector3(e.X, e.Y, e.Z).Length();

    private static bool Ausserhalb(Vector4 e, float laenge, Vector3 p, float halb) =>
        laenge >= 1e-9f && (Vector3.Dot(new Vector3(e.X, e.Y, e.Z), p) + e.W) / laenge < -halb;

    /// <summary>Liegt die Kugel um <paramref name="p"/> mit Halbmesser <paramref name="halb"/> (teilweise) im Sichtkegel?</summary>
    public bool Enthaelt(Vector3 p, float halb) => _alt ? FestUebergang.ImSichtkegel(_sichtProj, p, halb) :
        !Ausserhalb(_e0, _l0, p, halb) && !Ausserhalb(_e1, _l1, p, halb) && !Ausserhalb(_e2, _l2, p, halb)
        && !Ausserhalb(_e3, _l3, p, halb) && !Ausserhalb(_e4, _l4, p, halb);
}
