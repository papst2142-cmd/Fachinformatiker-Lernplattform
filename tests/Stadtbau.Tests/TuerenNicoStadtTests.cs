using System.Collections;
using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Xunit;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.78.0 (Weisungen P12-633 bis P12-635, Nico-Funde Tueren): Nico oeffnet seine Stadt 1 (aktive Fassung) im Werkzeug; die
/// 3D-Ansicht zeichnet jede Tuer genau dort, wo das Spiel sie im selben Spielstand zeichnet (hoechstens 0,02 Abstand), und
/// seitlich hoechstens 0,02 neben Nicos Tuerpunkt. Alle Stufen des Spiels prueft <c>Lernplattform.Tests.TuerenNicoStadtTests</c>
/// (dieselbe Engine). Gegenprobe: eine um 0,5 verschobene Tuer im Spiel findet der Vergleich.
/// </summary>
public sealed class TuerenNicoStadtTests
{
    private const float Grenze = 0.02f;

    private static readonly Lazy<Spieldaten> Aktiv = new(() => Spieldaten.Laden(Daten.Lesen));

    private static Vector2? NicoPunkt(Stadt stadt, string ort)
    {
        var z = stadt.Zugaenge;
        if (!Py.Hat(z, ort) || z[ort] is not PyObjekt o || o["weg"] is not IList w || w.Count == 0 || w[0] is not IList p)
        {
            return null;
        }
        return new Vector2(Convert.ToSingle(p[0], CultureInfo.InvariantCulture), Convert.ToSingle(p[1], CultureInfo.InvariantCulture));
    }

    private static List<string> Vergleich(StadtSzene werkzeug, StadtSzene spiel, Stadt stadt, Func<string, Vector2, Vector2>? spielVerschieben = null)
    {
        var funde = new List<string>();
        var inv = CultureInfo.InvariantCulture;
        foreach (var t in werkzeug.Tueren)
        {
            if (NicoPunkt(stadt, t.Ort) is not { } nico)
            {
                continue;
            }
            var s = spiel.Tueren.FirstOrDefault(x => x.Ort == t.Ort);
            if (s is null)
            {
                funde.Add($"{t.Ort}: im Spiel keine Tuer");
                continue;
            }
            var sm = spielVerschieben?.Invoke(t.Ort, s.Mitte) ?? s.Mitte;
            if (Vector2.Distance(t.Mitte, sm) > Grenze || Vector2.Distance(t.Aussen, s.Aussen) > 0.01f)
            {
                funde.Add(string.Create(inv, $"{t.Ort}: Werkzeug {t.Mitte.X:F2}/{t.Mitte.Y:F2}, Spiel {sm.X:F2}/{sm.Y:F2}"));
            }
            var an = t.Windfang ? t.AnWand : t.Mitte;
            var seitlich = Vector2.Dot(nico - an, new Vector2(-t.Aussen.Y, t.Aussen.X));
            if (MathF.Abs(seitlich) > Grenze)
            {
                funde.Add(string.Create(inv, $"{t.Ort}: seitlich {seitlich:F3} neben Nicos Tuer"));
            }
        }
        if (werkzeug.Tueren.Count != spiel.Tueren.Count)
        {
            funde.Add($"Werkzeug {werkzeug.Tueren.Count} Tueren, Spiel {spiel.Tueren.Count}");
        }
        return funde;
    }

    private static (StadtSzene Werkzeug, StadtSzene Spiel, Stadt Stadt) Bauen()
    {
        var d = Aktiv.Value;
        var ablage = Daten.NeueAblage();
        var p = Projekt.Neu("Stadt 1", d, ablage);
        var werkzeug = Ansicht3D.Bauen(p.Stand(), d, Ansicht3D.Einstellung.Standard).Szene;
        var stadt = d.Fassung.StadtFuer(d.Fassung.MitKarte(d.Inhalt));
        var spiel = StadtSzene.Bauen(stadt, StadtbauSpiel.Probestand(stadt.Inhalt).Stand, d.Grafik);
        return (werkzeug, spiel, stadt);
    }

    [Fact]
    public void Werkzeug_ZeichnetJedeTuerWieDasSpiel_AnNicosStelle()
    {
        var (werkzeug, spiel, stadt) = Bauen();
        // alle 15 Orte mit Tuer in Nicos Stadt 1 (feste Zahl: aendert sich nur mit Nicos Stadt)
        Assert.Equal(15, werkzeug.Tueren.Count(t => NicoPunkt(stadt, t.Ort) is not null));
        var funde = Vergleich(werkzeug, spiel, stadt);
        Assert.True(funde.Count == 0, string.Join("\n", funde));
    }

    [Fact]
    public void Gegenprobe_VerschobeneTuer_WirdGefunden()
    {
        var (werkzeug, spiel, stadt) = Bauen();
        var funde = Vergleich(werkzeug, spiel, stadt, (ort, m) => ort == "gewerbehof" ? m + new Vector2(0.5f, 0) : m);
        Assert.Contains(funde, f => f.StartsWith("gewerbehof: Werkzeug", StringComparison.Ordinal));
    }
}
