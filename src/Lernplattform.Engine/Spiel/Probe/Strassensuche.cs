using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Engine-Welle V3b (Weisung P12-481): <see cref="Nachtlicht.StrasseVon"/> ueber ein Raster der Strassenstuecke. Bis A 1.27.0
/// rechnete jede Laterne gegen jedes Stueck jeder Strasse (grosse Karten: viele hundert Laternen mal viele tausend Stuecke,
/// bei jedem Bau der Szene). Das Ergebnis ist GENAU dasselbe:
/// <list type="bullet">
/// <item>je Stueck dieselben Rechenschritte wie bisher (Laenge, Richtung, Lotfuss, Abstand, Laenge bis zum Stueck);</item>
/// <item>gewaehlt wird wie bisher in der Reihenfolge der Stuecke: ein Stueck mit dem Lotfuss auf seiner Strecke („innen“) vor
/// jedem anderen, sonst das naechste, bei gleichem Abstand das erste;</item>
/// <item>gesucht wird in Ringen um die Stelle, bis ein innen liegendes Stueck gefunden ist und jedes nicht gesehene Stueck
/// sicher weiter weg liegt (ganz ausserhalb des abgesuchten Quadrats); sonst alle Stuecke.</item>
/// </list>
/// Gegenprobe <see cref="AltFuerTests"/> (AsyncLocal), Test <c>StrassensucheTests</c> (Stadt 1, Fassung 0, Testkarte, zufaellige Stellen).
/// </summary>
public sealed class Strassensuche
{
    /// <summary>Seitenlaenge eines Felds (Karteneinheiten).</summary>
    public const float Feld = 4f;

    /// <summary>Spielraum gegen Rundung an den Feldgrenzen (ein Stueck knapp ausserhalb des Quadrats zaehlt erst ab diesem Abstand als sicher weiter weg).</summary>
    public const float Zugabe = 0.01f;

    /// <summary>Gegenprobe (nur Tests, je Ablauf): jede Abfrage rechnet alle Stuecke wie bis A 1.27.0.</summary>
    public static bool AltFuerTests { get => Alt.Value; set => Alt.Value = value; }
    private static readonly AsyncLocal<bool> Alt = new();

    private readonly record struct Stueck(int Strasse, Vector2 A, Vector2 D, float L, float Bisher, Vector2 Min, Vector2 Max);

    private readonly IReadOnlyList<IReadOnlyList<Vector2>> _strassen;
    private readonly Stueck[] _stuecke;
    private readonly Dictionary<(int, int), List<int>> _felder = [];
    private readonly int _x0, _z0, _x1, _z1;
    private readonly bool _alt = AltFuerTests;

    public Strassensuche(IEnumerable<IReadOnlyList<Vector2>> strassen)
    {
        _strassen = strassen as IReadOnlyList<IReadOnlyList<Vector2>> ?? [.. strassen];
        var stuecke = new List<Stueck>();
        for (var s = 0; s < _strassen.Count; s++)
        {
            var strasse = _strassen[s];
            var bisher = 0f;
            for (var i = 0; i + 1 < strasse.Count; i++)
            {
                var a = strasse[i];
                var b = strasse[i + 1];
                var l = Vector2.Distance(a, b);
                if (l < 1e-4f)
                {
                    continue;
                }
                var d = (b - a) / l;
                stuecke.Add(new Stueck(s, a, d, l, bisher, Vector2.Min(a, b), Vector2.Max(a, b)));
                bisher += l;
            }
        }
        _stuecke = [.. stuecke];
        (_x0, _z0, _x1, _z1) = (int.MaxValue, int.MaxValue, int.MinValue, int.MinValue);
        for (var n = 0; n < _stuecke.Length; n++)
        {
            var st = _stuecke[n];
            var (fx0, fz0, fx1, fz1) = (Zelle(st.Min.X), Zelle(st.Min.Y), Zelle(st.Max.X), Zelle(st.Max.Y));
            for (var fx = fx0; fx <= fx1; fx++)
            {
                for (var fz = fz0; fz <= fz1; fz++)
                {
                    if (!_felder.TryGetValue((fx, fz), out var liste))
                    {
                        _felder[(fx, fz)] = liste = [];
                    }
                    liste.Add(n);
                }
            }
            (_x0, _z0, _x1, _z1) = (Math.Min(_x0, fx0), Math.Min(_z0, fz0), Math.Max(_x1, fx1), Math.Max(_z1, fz1));
        }
    }

    private static int Zelle(float v) => (int)MathF.Floor(v / Feld);

    /// <summary>Wie <see cref="Nachtlicht.StrasseVon"/> (gleiches Ergebnis).</summary>
    public (IReadOnlyList<Vector2> Strasse, float Laenge, float Seite) Von(Vector2 ziel)
    {
        if (_alt)
        {
            return Nachtlicht.StrasseVonAlt(_strassen, ziel);
        }
        if (_stuecke.Length == 0)
        {
            return ([], 0, 1);
        }
        // Ringe um die Stelle; danach die gesehenen Stuecke in ihrer Reihenfolge wie bisher vergleichen
        var (cx, cz) = (Zelle(ziel.X), Zelle(ziel.Y));
        var gesehen = new List<int>();
        var markiert = new HashSet<int>();
        var (besteInnen, besteAbstand) = (false, float.MaxValue);
        for (var r = 0; ; r++)
        {
            for (var fx = cx - r; fx <= cx + r; fx++)
            {
                for (var fz = cz - r; fz <= cz + r; fz++)
                {
                    if (Math.Max(Math.Abs(fx - cx), Math.Abs(fz - cz)) != r || !_felder.TryGetValue((fx, fz), out var liste))
                    {
                        continue;
                    }
                    foreach (var n in liste)
                    {
                        if (!markiert.Add(n))
                        {
                            continue;
                        }
                        gesehen.Add(n);
                        var (innen, abstand, _, _) = Rechnen(_stuecke[n], ziel);
                        if ((innen && !besteInnen) || (innen == besteInnen && abstand < besteAbstand))
                        {
                            (besteInnen, besteAbstand) = (innen, abstand);
                        }
                    }
                }
            }
            // jedes nicht gesehene Stueck liegt ganz ausserhalb des Quadrats der Felder cx-r..cx+r
            var rand = MathF.Min(MathF.Min(ziel.X - ((cx - r) * Feld), ((cx + r + 1) * Feld) - ziel.X),
                MathF.Min(ziel.Y - ((cz - r) * Feld), ((cz + r + 1) * Feld) - ziel.Y));
            var allesGesehen = cx - r <= _x0 && cz - r <= _z0 && cx + r >= _x1 && cz + r >= _z1;
            if (allesGesehen || (besteInnen && rand - Zugabe > besteAbstand))
            {
                break;
            }
        }
        gesehen.Sort();
        (int Strasse, float Laenge, float Seite, float Abstand, bool Innen) beste = (-1, 0, 1, float.MaxValue, false);
        foreach (var n in gesehen)
        {
            var st = _stuecke[n];
            var (innen, abstand, t, fuss) = Rechnen(st, ziel);
            if ((innen && !beste.Innen) || (innen == beste.Innen && abstand < beste.Abstand))
            {
                var quer = new Vector2(-st.D.Y, st.D.X);
                beste = (st.Strasse, st.Bisher + Math.Clamp(t, 0, st.L), Vector2.Dot(ziel - fuss, quer) >= 0 ? 1 : -1, abstand, innen);
            }
        }
        return beste.Strasse < 0 ? ([], 0, 1) : (_strassen[beste.Strasse], beste.Laenge, beste.Seite);
    }

    private static (bool Innen, float Abstand, float T, Vector2 Fuss) Rechnen(in Stueck st, Vector2 ziel)
    {
        var t = Vector2.Dot(ziel - st.A, st.D);
        var innen = t >= 0 && t <= st.L;
        var fuss = st.A + (st.D * Math.Clamp(t, 0, st.L));
        return (innen, Vector2.Distance(ziel, fuss), t, fuss);
    }
}
