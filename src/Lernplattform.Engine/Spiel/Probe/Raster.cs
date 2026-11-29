using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Engine-Welle V3 (Weisung P12-460, Nico 1a 2a 3a 4a): Linien einer Karte nach Feldern einsortiert, damit eine Regel, die
/// fuer einen Punkt die Linien in seiner Naehe braucht, nicht jede Linie der Stadt anfasst. Eine Linie steht in jedem Feld,
/// das ihr Rahmen (um <see cref="Weite"/> groesser) beruehrt; ein Punkt findet so jede Linie, die naeher als die Weite liegt,
/// und dazu einige weiter weg (Kandidaten). Die Regel rechnet an den Kandidaten genau wie bisher, in derselben Reihenfolge
/// (kleinster Index zuerst): gleiche Ergebnisse, Gegenprobe <see cref="AusFuerTests"/>.
/// </summary>
public sealed class Linienraster
{
    /// <summary>Seitenlaenge eines Felds (Karteneinheiten).</summary>
    public const float Feld = 2f;

    /// <summary>Spielraum auf jeden Rahmen gegen Rundung.</summary>
    public const float Zugabe = 0.05f;

    /// <summary>Hoechstens so viele Felder je Linie, sonst gehoert sie zu den Linien, die jeder Punkt prueft.</summary>
    private const int HoechstensFelder = 4096;

    private readonly Dictionary<(int, int), List<int>> _felder = [];

    private readonly List<int> _immer = [];

    private readonly int _anzahl;

    /// <summary>Schalter der Gegenprobe beim Bau (gilt fuer alle Abfragen dieses Rasters).</summary>
    private readonly bool _aus = AusFuerTests;

    /// <summary>Die Linien (wie uebergeben).</summary>
    public IReadOnlyList<IReadOnlyList<Vector2>> Linien { get; }

    /// <summary>Groesster Abstand, fuer den <see cref="Kandidaten"/> vollstaendig ist.</summary>
    public float Weite { get; }

    /// <param name="linien">Die Linien.</param>
    /// <param name="weite">Groesster Abstand der Abfragen.</param>
    /// <param name="flaechen">true: jede Linie ist der Rand einer Flaeche (Teich); sie steht in jedem Feld ihres ganzen Rahmens,
    /// damit auch ein Punkt innen und das schliessende Stueck vom letzten zum ersten Punkt sie finden.</param>
    public Linienraster(IReadOnlyList<IReadOnlyList<Vector2>> linien, float weite, bool flaechen = false)
    {
        Linien = linien;
        Weite = weite;
        _anzahl = linien.Count;
        var rand = weite + Zugabe;
        for (var i = 0; i < linien.Count; i++)
        {
            var l = linien[i];
            if (l.Count == 0)
            {
                _immer.Add(i);   // keine Punkte: jede Abfrage nimmt sie mit (die Regel entscheidet wie bisher)
                continue;
            }
            // je Stueck der Linie (lange Linien wie ein Gleis stehen so nur in den Feldern laengs ihres Wegs), bei Flaechen der
            // ganze Rahmen
            var ok = true;
            if (flaechen)
            {
                var (x0, y0, x1, y1) = (float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
                foreach (var q in l)
                {
                    ok &= float.IsFinite(q.X) && float.IsFinite(q.Y);
                    (x0, y0, x1, y1) = (MathF.Min(x0, q.X), MathF.Min(y0, q.Y), MathF.Max(x1, q.X), MathF.Max(y1, q.Y));
                }
                ok = ok && Eintragen(i, x0 - rand, y0 - rand, x1 + rand, y1 + rand);
            }
            for (var k = 0; ok && !flaechen && k < Math.Max(1, l.Count - 1); k++)
            {
                var (a, b) = (l[k], l[Math.Min(k + 1, l.Count - 1)]);
                ok = float.IsFinite(a.X) && float.IsFinite(a.Y) && float.IsFinite(b.X) && float.IsFinite(b.Y)
                    && Eintragen(i, MathF.Min(a.X, b.X) - rand, MathF.Min(a.Y, b.Y) - rand, MathF.Max(a.X, b.X) + rand, MathF.Max(a.Y, b.Y) + rand);
            }
            if (!ok)
            {
                _immer.Add(i);
            }
        }
    }

    private bool Eintragen(int i, float x0, float y0, float x1, float y1)
    {
        var (a0, b0, a1, b1) = (FeldVon(x0), FeldVon(y0), FeldVon(x1), FeldVon(y1));
        if (((long)(a1 - a0 + 1) * (b1 - b0 + 1)) > HoechstensFelder)
        {
            return false;
        }
        for (var a = a0; a <= a1; a++)
        {
            for (var b = b0; b <= b1; b++)
            {
                if (!_felder.TryGetValue((a, b), out var liste))
                {
                    _felder[(a, b)] = liste = [];
                }
                if (liste.Count == 0 || liste[^1] != i)
                {
                    liste.Add(i);
                }
            }
        }
        return true;
    }

    private static int FeldVon(float wert) => (int)Math.Clamp(MathF.Floor(wert / Feld), -1_000_000f, 1_000_000f);

    /// <summary>
    /// Alle Linien, die naeher als <see cref="Weite"/> an <paramref name="p"/> liegen koennen, aufsteigend nach Index (ohne
    /// Doppelte). Mit <see cref="AusFuerTests"/> oder einem Punkt ausserhalb der Zahlen: alle Linien.
    /// </summary>
    public IEnumerable<int> Kandidaten(Vector2 p)
    {
        if (_aus || !float.IsFinite(p.X) || !float.IsFinite(p.Y))
        {
            for (var i = 0; i < _anzahl; i++)
            {
                yield return i;
            }
            yield break;
        }
        _felder.TryGetValue((FeldVon(p.X), FeldVon(p.Y)), out var feld);
        // beide Listen sind aufsteigend: zusammenfuehren
        var (a, b) = (0, 0);
        var (na, nb) = (feld?.Count ?? 0, _immer.Count);
        var zuletzt = -1;
        while (a < na || b < nb)
        {
            var i = b >= nb || (a < na && feld![a] < _immer[b]) ? feld![a++] : _immer[b++];
            if (i != zuletzt)
            {
                yield return i;
                zuletzt = i;
            }
        }
    }

    /// <summary>Gibt es eine Linie mit <c>Kurve.Abstand(p, linie) &lt; r</c>? (<paramref name="r"/> hoechstens <see cref="Weite"/>.)</summary>
    public bool Naeher(Vector2 p, float r) => Erste(p, r) >= 0;

    /// <summary>Kleinster Index einer Linie mit <c>Kurve.Abstand(p, linie) &lt; r</c>, sonst -1.</summary>
    public int Erste(Vector2 p, float r)
    {
        if (r > Weite + 1e-6f)
        {
            throw new ArgumentOutOfRangeException(nameof(r), "Abstand groesser als die Weite des Rasters.");
        }
        foreach (var i in Kandidaten(p))
        {
            if (Kurve.Abstand(p, Linien[i]) < r)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>Gegenprobe V3: jede Abfrage nimmt alle Linien wie bis A 1.21.0 (nur in Tests, je Ablauf).</summary>
    public static bool AusFuerTests
    {
        get => Aus.Value;
        set => Aus.Value = value;
    }

    private static readonly AsyncLocal<bool> Aus = new();
}

/// <summary>
/// V3: Punkte nach Feldern einsortiert (siehe <see cref="Linienraster"/>): <see cref="Im"/> liefert alle Punkte in einem
/// Rechteck und dazu einige daneben, aufsteigend nach Index. Gegenprobe <see cref="Linienraster.AusFuerTests"/>.
/// </summary>
public sealed class Punktraster
{
    private readonly Dictionary<(int, int), List<int>> _felder = [];

    private readonly List<int> _immer = [];

    private readonly bool _aus = Linienraster.AusFuerTests;

    public IReadOnlyList<Vector2> Punkte { get; }

    public Punktraster(IReadOnlyList<Vector2> punkte)
    {
        Punkte = punkte;
        for (var i = 0; i < punkte.Count; i++)
        {
            var q = punkte[i];
            if (!float.IsFinite(q.X) || !float.IsFinite(q.Y))
            {
                _immer.Add(i);
                continue;
            }
            var k = (FeldVon(q.X), FeldVon(q.Y));
            if (!_felder.TryGetValue(k, out var liste))
            {
                _felder[k] = liste = [];
            }
            liste.Add(i);
        }
    }

    private static int FeldVon(float wert) => (int)Math.Clamp(MathF.Floor(wert / Linienraster.Feld), -1_000_000f, 1_000_000f);

    /// <summary>Alle Punkte im Rechteck (Grenzen eingeschlossen, um <see cref="Linienraster.Zugabe"/> groesser) und einige daneben.</summary>
    public List<int> Im(float x0, float y0, float x1, float y1)
    {
        var z = Linienraster.Zugabe;
        if (_aus || !float.IsFinite(x0) || !float.IsFinite(y0) || !float.IsFinite(x1) || !float.IsFinite(y1)
            || ((long)(FeldVon(x1 + z) - FeldVon(x0 - z) + 1) * (FeldVon(y1 + z) - FeldVon(y0 - z) + 1)) > _felder.Count)
        {
            return [.. Enumerable.Range(0, Punkte.Count)];
        }
        var ergebnis = new List<int>(_immer);
        if (x1 < x0 || y1 < y0)
        {
            return ergebnis;
        }
        for (var a = FeldVon(x0 - z); a <= FeldVon(x1 + z); a++)
        {
            for (var b = FeldVon(y0 - z); b <= FeldVon(y1 + z); b++)
            {
                if (_felder.TryGetValue((a, b), out var liste))
                {
                    ergebnis.AddRange(liste);
                }
            }
        }
        ergebnis.Sort();
        return ergebnis;
    }

    /// <summary>Alle Punkte im Kreis um <paramref name="m"/> mit Radius <paramref name="r"/> und einige daneben.</summary>
    public List<int> Um(Vector2 m, float r) => Im(m.X - r, m.Y - r, m.X + r, m.Y + r);
}
