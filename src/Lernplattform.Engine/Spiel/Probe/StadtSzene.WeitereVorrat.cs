using System.Numerics;
using System.Runtime.InteropServices;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// S 0.83.0 (Weisung P12-1020 B3, Teilbau unter 400 ms): Vorrat fuer das Umfaerben der weiteren Tueren eines Hauses in Wandfarbe
/// (<see cref="StadtTueren.WeitereTuerenWeg"/>, im Werkzeug der groesste Teil von „Szene bauen“ nach einer Aenderung). Uebernommen
/// wird nur bei genau gleichen Eingaben: je Stueck des Hauses der Name, die Lage als Bitmuster, das schon umgefaerbte Modell als
/// dasselbe Objekt und ob es schon in der Liste „vorher“ steht; dazu Tuer, Richtung, Kasten des Hauses als Bitmuster, die Art der
/// Tuer und der Stand aller Schalter der Gegenproben. Das Ergebnis (neue Modelle und Eintraege „vorher“, relativ zum ersten Stueck
/// des Hauses) ist so dasselbe wie gerechnet (TeilbauTests, Gegenprobe <see cref="Vorrat.WeitereFalschFuerTests"/>). Das Spiel
/// baut ohne Vorrat und damit genau wie vorher.
/// </summary>
public sealed partial class StadtSzene
{
    /// <summary>Eingaben eines Aufrufs von <see cref="StadtTueren.WeitereTuerenWeg"/> fuer ein Haus.</summary>
    internal sealed class WeitereEingang : IEquatable<WeitereEingang>
    {
        private readonly string[] _namen;
        private readonly GrafikModell?[] _schon;
        private readonly bool[] _vorher;
        private readonly int[] _bits;
        private readonly int _hash;

        internal WeitereEingang(List<ModellStueck> stuecke, int von, int bis, Dictionary<int, GrafikModell> umgefaerbt, Dictionary<int, GrafikModell?> vorher,
            Vector2 tuer, Vector2 aussen, Vector3 min, Vector3 max, bool modell)
        {
            var n = bis - von;
            _namen = new string[n];
            _schon = new GrafikModell?[n];
            _vorher = new bool[n];
            var zahlen = new float[(n * 16) + 10];
            for (var i = 0; i < n; i++)
            {
                var s = stuecke[von + i];
                _namen[i] = s.Name;
                _schon[i] = umgefaerbt.GetValueOrDefault(von + i);
                _vorher[i] = vorher.ContainsKey(von + i);
                var lage = s.Lage;
                MemoryMarshal.Write(MemoryMarshal.AsBytes(zahlen.AsSpan(i * 16, 16)), in lage);
            }
            var r = zahlen.AsSpan(n * 16);
            (r[0], r[1], r[2], r[3]) = (tuer.X, tuer.Y, aussen.X, aussen.Y);
            (r[4], r[5], r[6], r[7], r[8], r[9]) = (min.X, min.Y, min.Z, max.X, max.Y, max.Z);
            _bits = [.. MemoryMarshal.Cast<float, int>(zahlen), modell ? 1 : 0, SchalterStand()];
            var h = new HashCode();
            foreach (var b in _bits)
            {
                h.Add(b);
            }
            foreach (var name in _namen)
            {
                h.Add(name);
            }
            _hash = h.ToHashCode();
        }

        public bool Equals(WeitereEingang? o) => o is not null && _hash == o._hash && _bits.AsSpan().SequenceEqual(o._bits)
            && _namen.AsSpan().SequenceEqual(o._namen) && _vorher.AsSpan().SequenceEqual(o._vorher)
            && _schon.Length == o._schon.Length && _schon.Select((m, i) => ReferenceEquals(m, o._schon[i])).All(x => x);

        public override bool Equals(object? obj) => Equals(obj as WeitereEingang);

        public override int GetHashCode() => _hash;
    }

    /// <summary>Ergebnis eines Aufrufs: neu umgefaerbte Modelle und neue Eintraege „vorher“ (Stelle relativ zum ersten Stueck).</summary>
    internal sealed record WeitereErgebnis((int Stelle, GrafikModell Modell)[] Neu, (int Stelle, GrafikModell? Vorher)[] Vorher);

    /// <summary>Alle Schalter der Gegenproben (statische <c>AsyncLocal&lt;bool&gt;</c>) der Engine; einmal gesucht (erst beim ersten
    /// Teilbau, eigene Klasse: das Spiel baut ohne Vorrat und sucht nie), je Aufruf gelesen.</summary>
    private static class Schalter
    {
        internal static readonly AsyncLocal<bool>[] Alle = [.. typeof(StadtSzene).Assembly.GetTypes()
            .Where(t => !t.ContainsGenericParameters)
            .SelectMany(t => t.GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public))
            .Where(f => f.FieldType == typeof(AsyncLocal<bool>))
            .Select(f => (AsyncLocal<bool>)f.GetValue(null)!)];
    }

    /// <summary>Anzahl der gefundenen Schalter (Test: jeder Schalter der Tueren ist dabei).</summary>
    internal static int SchalterAnzahl => Schalter.Alle.Length;

    /// <summary>Stand aller Schalter als Zahl (gleich = dieselben Schalter an).</summary>
    internal static int SchalterStand()
    {
        var h = new HashCode();
        var alle = Schalter.Alle;
        for (var i = 0; i < alle.Length; i++)
        {
            if (alle[i].Value)
            {
                h.Add(i);
            }
        }
        return h.ToHashCode();
    }

    /// <summary>
    /// <see cref="StadtTueren.WeitereTuerenWeg"/> mit Vorrat: gleiche Eingaben wie im letzten Bau = dessen Ergebnis, sonst gerechnet
    /// und fuer den naechsten Bau gemerkt (<paramref name="neu"/>).
    /// </summary>
    private static void WeitereTuerenMitVorrat(Vorrat vorrat, Dictionary<WeitereEingang, WeitereErgebnis> neu, List<ModellStueck> stuecke, int von, int bis,
        GrafikBibliothek grafik, Dictionary<int, GrafikModell> umgefaerbt, Vector2 tuer, Vector2 aussen, Vector3 min, Vector3 max, bool modell,
        Dictionary<int, GrafikModell?> vorher)
    {
        var ein = new WeitereEingang(stuecke, von, bis, umgefaerbt, vorher, tuer, aussen, min, max, modell);
        if (vorrat.Weitere.TryGetValue(ein, out var alt) || neu.TryGetValue(ein, out alt)
            || (vorrat.WeitereFalschFuerTests && vorrat.Weitere.Count > 0 && (alt = vorrat.Weitere.Values.First()) is not null))
        {
            foreach (var (stelle, m) in alt.Neu)
            {
                umgefaerbt[von + stelle] = m;
            }
            foreach (var (stelle, m) in alt.Vorher)
            {
                vorher.TryAdd(von + stelle, m);
            }
            neu[ein] = alt;
            vorrat.WeitereUebernommen++;
            return;
        }
        var vorUm = new GrafikModell?[bis - von];
        for (var i = von; i < bis; i++)
        {
            vorUm[i - von] = umgefaerbt.GetValueOrDefault(i);
        }
        var vorKeys = vorher.Keys.Where(k => k >= von && k < bis).ToHashSet();
        StadtTueren.WeitereTuerenWeg(stuecke, von, bis, grafik, umgefaerbt, tuer, aussen, min, max, modell, vorher);
        var neuUm = new List<(int, GrafikModell)>();
        for (var i = von; i < bis; i++)
        {
            if (umgefaerbt.GetValueOrDefault(i) is { } m && !ReferenceEquals(m, vorUm[i - von]))
            {
                neuUm.Add((i - von, m));
            }
        }
        var neuVorher = vorher.Where(k => k.Key >= von && k.Key < bis && !vorKeys.Contains(k.Key)).Select(k => (k.Key - von, k.Value)).OrderBy(k => k.Item1).ToArray();
        neu[ein] = new WeitereErgebnis([.. neuUm], neuVorher);
        vorrat.WeitereNeu++;
    }
}
