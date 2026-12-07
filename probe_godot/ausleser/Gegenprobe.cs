using System.Globalization;
using System.Text;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace GodotProbe.Ausleser;

/// <summary>
/// Gegenprobe GP-10: Dreiecke und Aufrufe, die UNSERE Engine an denselben Kamerastellungen wie der Messlauf der Godot-Probe
/// zeichnet (Figur am Start, Abstand 8, Neigung 52 und 35, Kamera dreht 90 Grad je Abschnitt), je Grafikstufe. Gezaehlt mit
/// <see cref="StadtbauGrenzen.Nachladen"/> (dieselben Regeln wie StadtFlaeche.NachladenZeichnen; der Start-Test des Werkzeugs
/// vergleicht diese Zaehlung mit dem gezeichneten Bild). Ohne Bewegtes (Autos, Figuren): die Probe zeichnet keine Autos.
/// </summary>
internal static class Gegenprobe
{
    /// <summary>Schaetzung, was Godot bei einem Weg zeichnet: Godot verwirft nur ganze Knoten ausserhalb des Bilds (AABB), ein
    /// MultiMesh immer mit allen Stuecken, Fernkaesten der nicht geladenen Stadtteile als ein Netz.</summary>
    private static (long, int) GodotRegel(string regel, System.Numerics.Matrix4x4 sp, StadtSzene.Grundlage g, Nachlader.Paket[] pakete, HashSet<Stadtteile.Kachel> geladen, bool gruen, StadtSzene szene)
    {
        var kegel = new Sichtkegel(sp);
        long d = g.Boden.Indizes.Count / 3;
        var a = 1;
        var fernImBild = false;
        foreach (var p in pakete)
        {
            var (m, h) = Nachlader.Kugel(g, p.Kachel);
            if (!kegel.Enthaelt(m, h))
            {
                continue;
            }
            if (!geladen.Contains(p.Kachel))
            {
                fernImBild = true;
                continue;
            }
            if (regel == "kachel" && p.Fest.Indizes.Count > 0)
            {
                d += p.Fest.Indizes.Count / 3;
                a++;
            }
            if (regel == "zelle")
            {
                foreach (var z in p.Fest.Zellen ?? [])
                {
                    if (kegel.Enthaelt(z.Mitte, z.Halb))
                    {
                        d += z.Anzahl / 3;
                        a++;
                    }
                }
            }
            foreach (var (_, n) in p.Haeuser)
            {
                var (hm, hh) = n.Kugel();
                if (kegel.Enthaelt(hm, hh))
                {
                    d += n.Indizes.Count / 3;
                    a++;
                }
            }
        }
        if (fernImBild)
        {
            d += pakete.Where(p => !geladen.Contains(p.Kachel)).Sum(p => g.FernBereiche.TryGetValue(p.Kachel, out var b) ? b.Anzahl / 3 : 0);
            a++;
        }
        if (g.AmpelLichter.Count > 0)
        {
            d += g.AmpelLichter.Sum(n => n.Indizes.Count / 3);
            a += g.AmpelLichter.Count;
        }
        foreach (var st in g.Instanzen?.Saetze ?? [])
        {
            if (st.Ziel == Instanzen.Gruen && !gruen)
            {
                continue;
            }
            // GP-10: Godot-Probe waehlt je Bild die Stuecke im Bild selbst aus (wie die Engine), ein Aufruf je Satz
            var zahl = st.ImBild(kegel, null);
            if (zahl > 0)
            {
                d += (long)zahl * st.DreieckeNah;
                a++;
            }
        }
        return (d, a);
    }

    public static void Zeigen(StadtSzene szene, StadtSzene.Grundlage grundlage, Nachlader.Paket[] mit, Nachlader.Paket[] ohne, float sx, float sz, string datei)
    {
        const float abstand = 8f;
        const int breite = 1340, hoehe = 800;
        var zMit = new StadtbauGrenzen.Nachladen(szene, grundlage, mit);
        var zOhne = new StadtbauGrenzen.Nachladen(szene, grundlage, ohne);
        var geladen = Ladeplan.Noetig(sx, sz, szene.Breite, szene.Tiefe).ToHashSet();
        var s = new StringBuilder();
        s.Append(CultureInfo.InvariantCulture, $"Engine-Gegenprobe Start {sx:0.00} {sz:0.00}, geladen {geladen.Count} Stadtteile, Abstand {abstand}, Bild {breite}x{hoehe}\n");
        foreach (var (name, w) in new[] { ("niedrig", Grafikstufen.Niedrig), ("mittel", Grafikstufen.Mittel), ("hoch", Grafikstufen.Hoch) })
        {
            var z = w.Gruen(abstand) ? zMit : zOhne;
            long dMax = 0, dMin = long.MaxValue;
            int aMax = 0, aMin = int.MaxValue;
            for (var i = 0; i < 8; i++)
            {
                var neigung = (i % 4) < 2 ? 52f : 35f;
                for (var t = 0; t <= 30; t++)
                {
                    var dreh = (90f * (i % 4)) + (90f * t / 30f);
                    var k = new Kamera(sx, sz, abstand) { Neigung = neigung, Drehung = dreh };
                    var (d, a) = z.Bild(k.Sicht * k.Projektion(breite, hoehe), abstand, geladen, w);
                    (dMax, dMin, aMax, aMin) = (Math.Max(dMax, d), Math.Min(dMin, d), Math.Max(aMax, a), Math.Min(aMin, a));
                }
            }
            s.Append(CultureInfo.InvariantCulture, $"ENGINE {name}: Dreiecke {dMin}..{dMax}, Aufrufe {aMin}..{aMax} (Kleingruen {(w.Gruen(abstand) ? "an" : "aus")})\n");
            foreach (var regel in new[] { "kachel", "zelle" })
            {
                long gd = 0;
                var ga = 0;
                var pakete = w.Gruen(abstand) ? mit : ohne;
                for (var i = 0; i < 8; i++)
                {
                    var neigung = (i % 4) < 2 ? 52f : 35f;
                    for (var t = 0; t <= 30; t++)
                    {
                        var k = new Kamera(sx, sz, abstand) { Neigung = neigung, Drehung = (90f * (i % 4)) + (90f * t / 30f) };
                        var (d, a) = GodotRegel(regel, k.Sicht * k.Projektion(breite, hoehe), grundlage, pakete, geladen, w.Gruen(abstand), szene);
                        (gd, ga) = (Math.Max(gd, d), Math.Max(ga, a));
                    }
                }
                s.Append(CultureInfo.InvariantCulture, $"GODOT-REGEL {regel} {name}: hoechstens Dreiecke {gd}, Aufrufe {ga}\n");
            }
        }
        // Bestandteile (fuer die Wahl des Godot-Wegs)
        var zellen = mit.Sum(p => p.Fest.Zellen?.Count ?? 0);
        s.Append(CultureInfo.InvariantCulture, $"TEILE: Boden {grundlage.Boden.Indizes.Count / 3}, Fernkaesten {grundlage.FernKaesten.Indizes.Count / 3}, Kachel-Fest mit {mit.Sum(p => (long)p.Fest.Indizes.Count / 3)} (Zellen {zellen}, je Kachel {(double)zellen / mit.Length:0.0}), ohne {ohne.Sum(p => (long)p.Fest.Indizes.Count / 3)}, Haeuser {mit.Sum(p => p.Haeuser.Count)} mit {mit.Sum(p => p.Haeuser.Sum(h => (long)h.Netz.Indizes.Count / 3))}\n");
        foreach (var st in grundlage.Instanzen?.Saetze ?? [])
        {
            s.Append(CultureInfo.InvariantCulture, $"SATZ {st.Modell}@{st.Ziel}: {st.Lagen.Length} Stueck x {st.DreieckeNah} = {(long)st.Lagen.Length * st.DreieckeNah}\n");
        }
        foreach (var p in mit.Where(p => geladen.Contains(p.Kachel)))
        {
            s.Append(CultureInfo.InvariantCulture, $"KACHEL {p.Kachel.Spalte},{p.Kachel.Reihe}: Fest {p.Fest.Indizes.Count / 3} in {p.Fest.Zellen?.Count ?? 0} Zellen, Haeuser {p.Haeuser.Count}\n");
        }
        File.WriteAllText(datei, s.ToString());
        Console.Write(s.ToString());
    }
}
