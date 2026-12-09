using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.56.1 (Weisungen GP-71/GP-72 Punkt 4, Nico-Fund Kaufhaus und Stellwerk Talheim-Nord: "die Wand hinter der Tuer ... ragt bis in die
/// Fenster rein"). Abnahmesatz: an keiner Tuer der aktiven Stadt (alle Orte, Sommer und Winter) deckt die Tuerplatte ein Fenster ab, und
/// sie endet unter dem Obergeschoss. Fehlerart "Tuerplatte deckt Fenster" (<see cref="Tuerfeld.Feld.Fenster"/>,
/// <see cref="Tuerfeld.Feld.UeberObergeschoss"/>), Gegenprobe mit der Platte bis A 1.55.4 (<see cref="Tuerfeld.PlatteAltFuerProbe"/>).
/// </summary>
public class TuerplatteTests(ITestOutputHelper aus)
{
    private static GrafikBibliothek Grafik => SpielGrafikTests.Bibliothek.Value;

    private static byte[]? Lesen(string p) => File.Exists(Path.Combine(Pfade.Wurzel, p)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, p)) : null;

    private static readonly Lazy<StadtFassung> Aktiv = new(() => AktiveFassung.Laden(Lesen));

    /// <summary>
    /// Alle Tueren in allen Staenden der Stadt (Fehlerarten GP-71 und GP-74: Fenster unter der Platte, Platte im Obergeschoss, Band angeschnitten, Schneekante unter einem Band breiter als Tuerfeld.KanteHoechstens) (<see cref="DaecherTests.Staende"/>: je Wohnung vor der Gruendung, je Firmen- und
    /// Filialstufe), je Tuer eine Zeile (Ort, Platte ja/nein, Masse, Fenster unter der Platte, Punkte ueber dem Obergeschoss, Staende),
    /// dazu die Fehlertueren und die Zahl der gebauten Tueren.
    /// </summary>
    internal static (List<string> Liste, List<string> Fehler, int Tueren) Pruefen(Jahreszeit j)
    {
        var stadt = Aktiv.Value.StadtFuer(Aktiv.Value.MitKarte(SpielInhaltTests.Inhalt));
        var zeilen = new SortedDictionary<string, (bool Fehler, List<string> Staende)>(StringComparer.Ordinal);
        var tueren = 0;
        foreach (var (name, stand) in DaecherTests.Staende())
        {
            var szene = StadtSzene.Bauen(stadt, stand, Grafik, jahreszeit: j);
            tueren += szene.Tueren.Count;
            foreach (var t in szene.Tueren)
            {
                var zeile = t.Platte is { } f
                    ? FormattableString.Invariant($"{t.Ort}: Platte ja, Breite {f.Q2 - f.Q1:0.00}, Oberkante {f.Oben:0.00} (Tuer {t.Hoehe:0.00}), Fenster darunter {f.Fenster}, ueber Obergeschoss {f.UeberObergeschoss}, Kante {f.Kante:0.000}{(f.AmObergeschoss ? " (im Obergeschoss)" : "")}, Band angeschnitten {(f.BandAngeschnitten ? "ja" : "nein")}, unter Band {(f.UnterBand ? "ja" : "nein")}, Fensterrahmen {f.Rahmen}, Stufe neben Vordach {f.StufeNeben:0.00}, ueber Modell {(f.UeberModell < 1f ? f.UeberModell.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) : "-")}")
                    : $"{t.Ort}: Platte nein";
                // GP-81: alle Fehlerarten (dazu Fensterrahmen T1b, Stufe neben dem Vordach T3, Oberkante gleich hoch wie das Modell L-c)
                var fehlerhaft = t.Platte is { Fehlerhaft: true };
                if (!zeilen.TryGetValue(zeile, out var eintrag))
                {
                    zeilen[zeile] = eintrag = (fehlerhaft, []);
                }
                eintrag.Staende.Add(name);
            }
        }
        var liste = zeilen.Select(z => $"{z.Key} [{z.Value.Staende.Count} Staende]").ToList();
        var fehler = zeilen.Where(z => z.Value.Fehler).Select(z => $"{z.Key} [{z.Value.Staende.Count} Staende]").ToList();
        return (liste, fehler, tueren);
    }

    [Theory]
    [InlineData(Jahreszeit.Sommer)]
    [InlineData(Jahreszeit.Winter)]
    public void KeineTuerplatteDecktFenster(Jahreszeit j)
    {
        var (liste, fehler, tueren) = Pruefen(j);
        aus.WriteLine(string.Join("\n", liste));
        Assert.True(tueren >= 100, $"nur {tueren} Tueren");
        Assert.True(fehler.Count == 0, "Tuerplatte deckt Fenster: " + string.Join("; ", fehler));
    }

    [Fact]
    public void Gegenprobe_PlatteBisA1554_DecktFenster()
    {
        Tuerfeld.PlatteAltFuerProbe = true;
        try
        {
            var (liste, fehler, _) = Pruefen(Jahreszeit.Winter);
            aus.WriteLine(string.Join("\n", liste));
            Assert.Contains(fehler, f => f.StartsWith("kaufhaus:", StringComparison.Ordinal));
            Assert.Contains(fehler, f => f.StartsWith("talheim_nord:", StringComparison.Ordinal));
        }
        finally
        {
            Tuerfeld.PlatteAltFuerProbe = false;
        }
    }

    /// <summary>
    /// GP-74 Fund T1 (Talheim-Nord): mit der Platte ohne Stufe (Entwurf GP-64, ganz so weit vor wie unten an der Tuer) steht ihre
    /// Oberkante unter dem Band breit vor (weisse Schneekante); die Pruefung muss das finden.
    /// </summary>
    [Fact]
    public void Gegenprobe_PlatteOhneStufe_SchneekanteUnterBand()
    {
        Tuerfeld.StufeAltFuerProbe = true;
        try
        {
            var (liste, fehler, _) = Pruefen(Jahreszeit.Winter);
            aus.WriteLine(string.Join("\n", liste));
            Assert.Contains(fehler, f => f.StartsWith("talheim_nord:", StringComparison.Ordinal) && f.Contains("unter Band ja", StringComparison.Ordinal)
                && f.Contains("Fenster darunter 0,", StringComparison.Ordinal) && !f.Contains("Kante 0.00", StringComparison.Ordinal));
        }
        finally
        {
            Tuerfeld.StufeAltFuerProbe = false;
        }
    }
    /// <summary>GP-81 Fund T1b: mit der Platte wie bis Kopf fb67c45 deckt sie in Talheim-Nord den Rahmen des Fensters; die Pruefung findet es.</summary>
    [Fact]
    public void Gegenprobe_PlatteDecktFensterrahmen()
    {
        Tuerfeld.RahmenAltFuerProbe = true;
        try
        {
            var (liste, fehler, _) = Pruefen(Jahreszeit.Winter);
            aus.WriteLine(string.Join("\n", liste));
            Assert.Contains(fehler, f => f.StartsWith("talheim_nord:", StringComparison.Ordinal) && !f.Contains("Fensterrahmen 0,", StringComparison.Ordinal));
        }
        finally
        {
            Tuerfeld.RahmenAltFuerProbe = false;
        }
    }

    /// <summary>GP-81 Fund T3: mit dem unteren Teil ueber die ganze Breite (bis Kopf fb67c45) steht die Stufe neben dem Vordach; gefunden.</summary>
    [Fact]
    public void Gegenprobe_StufeNebenVordach()
    {
        Tuerfeld.StufeBreitAltFuerProbe = true;
        try
        {
            var (liste, fehler, _) = Pruefen(Jahreszeit.Winter);
            aus.WriteLine(string.Join("\n", liste));
            Assert.Contains(fehler, f => f.StartsWith("talheim_nord:", StringComparison.Ordinal) && !f.Contains("Stufe neben Vordach 0.00", StringComparison.Ordinal));
        }
        finally
        {
            Tuerfeld.StufeBreitAltFuerProbe = false;
        }
    }

    /// <summary>GP-81 Fund L-c: mit der Oberkante gleich hoch wie das Vordach des Modells (Loft, bis Kopf fb67c45) findet die Pruefung es.</summary>
    [Fact]
    public void Gegenprobe_OberkanteGleichHochWieModell()
    {
        Tuerfeld.ObenAltFuerProbe = true;
        try
        {
            var (liste, fehler, _) = Pruefen(Jahreszeit.Winter);
            aus.WriteLine(string.Join("\n", liste));
            Assert.Contains(fehler, f => f.StartsWith("zuhause:", StringComparison.Ordinal) && f.Contains("Breite 0.84", StringComparison.Ordinal)
                && System.Text.RegularExpressions.Regex.Match(f, @"ueber Modell (-?[0-9.]+)") is { Success: true } m
                && float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) < Tuerfeld.UeberModellMindestens);
        }
        finally
        {
            Tuerfeld.ObenAltFuerProbe = false;
        }
    }

    /// <summary>
    /// A 1.56.1 (GP-74 T1): liegt die Ecke (Welt) auf der Oberseite eines Teils einer Tuerplatte (<see cref="StadtSzene.PlattenTeile"/>,
    /// Drehung des Teils beachtet)?
    /// </summary>
    internal static bool AufPlatte(StadtSzene szene, float x, float y, float z)
    {
        foreach (var i in szene.PlattenTeile)
        {
            var t = szene.Teile[i];
            if (MathF.Abs(y - MathF.Max(t.Y1, t.Y2)) > 0.002f)
            {
                continue;
            }
            var (px, pz) = (x, z);
            if (t.Dreh.Z != 0f)
            {
                var (sin, cos) = MathF.SinCos(-t.Dreh.Z * MathF.PI / 180);
                var (dx, dz) = (x - t.Dreh.X, z - t.Dreh.Y);
                (px, pz) = (t.Dreh.X + (dx * cos) - (dz * sin), t.Dreh.Y + (dx * sin) + (dz * cos));
            }
            if (px >= MathF.Min(t.X1, t.X2) - 0.002f && px <= MathF.Max(t.X1, t.X2) + 0.002f
                && pz >= MathF.Min(t.Z1, t.Z2) - 0.002f && pz <= MathF.Max(t.Z1, t.Z2) + 0.002f)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// GP-74 Fund T1 (Talheim-Nord, Chat: "kein weisser Schneerand sichtbar"): im Winter in allen Staenden je Haus die Ecken mit
    /// Schnee auf der Oberseite eines Teils einer Tuerplatte (Oberkante unter dem Band, Stufe neben dem Vordach). Ergebnis: Haus -> Zahl,
    /// dazu die Zahl der Platten-Teile und der Haeuser mit Platte.
    /// </summary>
    internal static (SortedDictionary<string, int> Schnee, int Teile, SortedSet<string> Haeuser) SchneeAnPlatten()
    {
        var stadt = Aktiv.Value.StadtFuer(Aktiv.Value.MitKarte(SpielInhaltTests.Inhalt));
        var schnee = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var haeuser = new SortedSet<string>(StringComparer.Ordinal);
        var teile = 0;
        foreach (var (name, stand) in DaecherTests.Staende())
        {
            var szene = StadtSzene.Bauen(stadt, stand, Grafik, jahreszeit: Jahreszeit.Winter);
            teile += szene.PlattenTeile.Count;
            foreach (var h in szene.Haeuser.Where(h => szene.PlattenTeile.Any(i => i >= h.TeileVon && i < h.TeileBis)))
            {
                haeuser.Add(h.Id);
                var netz = szene.HausNetz(h);
                var z = netz.EckenFeld;
                var zahl = 0;
                for (var e = 0; e < netz.AnzahlEcken; e++)
                {
                    var o = e * Netz.Zahlen;
                    if (z[o + 4] > Jahreszeitfarben.SchneeDach && Jahreszeitfarben.IstSchnee(new Vector3(z[o + 6], z[o + 7], z[o + 8]))
                        && AufPlatte(szene, z[o], z[o + 1], z[o + 2]))
                    {
                        zahl++;
                    }
                }
                var schluessel = $"{h.Id} ({name})";
                if (zahl > 0 || !schnee.Keys.Any(k => k.StartsWith(h.Id + " (", StringComparison.Ordinal)))
                {
                    schnee[schluessel] = zahl;
                }
            }
        }
        return (schnee, teile, haeuser);
    }

    [Fact]
    public void Winter_KeinSchneeAnDerTuerplatte()
    {
        var (schnee, teile, haeuser) = SchneeAnPlatten();
        aus.WriteLine(string.Join("\n", schnee.Select(s => $"{s.Key}: Schnee-Ecken auf der Platte {s.Value}")));
        Assert.True(teile >= 20, $"nur {teile} Platten-Teile");
        Assert.Contains(haeuser, h => h.StartsWith("talheim", StringComparison.Ordinal));
        Assert.True(schnee.Values.All(v => v == 0), "Schnee an der Tuerplatte: " + string.Join("; ", schnee.Where(s => s.Value > 0).Select(s => $"{s.Key} {s.Value}")));
    }

    /// <summary>GP-74 T1 Gegenprobe: mit Schnee auf den Platten wie bis A 1.55.4 (<see cref="StadtSzene.PlattenSchneeFuerProbe"/>) findet die Pruefung ihn an Talheim-Nord.</summary>
    [Fact]
    public void Gegenprobe_PlattenMitSchnee_Gefunden()
    {
        StadtSzene.PlattenSchneeFuerProbe = true;
        try
        {
            var (schnee, _, _) = SchneeAnPlatten();
            aus.WriteLine(string.Join("\n", schnee.Select(s => $"{s.Key}: Schnee-Ecken auf der Platte {s.Value}")));
            Assert.Contains(schnee, s => s.Key.StartsWith("talheim", StringComparison.Ordinal) && s.Value > 0);
        }
        finally
        {
            StadtSzene.PlattenSchneeFuerProbe = false;
        }
    }
}
