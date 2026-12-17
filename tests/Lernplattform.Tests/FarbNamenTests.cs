using Lernplattform.Core.Spiel;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.65.0 (Weisung P12-937 F1, Nico 15.12.2026 04:58): Farbname = gezeigte Farbe, in Schrank und Kaufhaus, fuer alle Stuecke und
/// alle Farben. Fehlerart: der Name kam aus dem kleinsten RGB-Abstand (Grau #6b7280 hiess "Lila", Schwarz #1f2937 "Marineblau").
/// Pruefung: (1) jede Farbe im Raster (Schritt 5 je Kanal, 140 608 Farben) bekommt einen Namen derselben Familie (unbunt bleibt
/// unbunt, bunt bleibt bunt mit Farbton hoechstens 45 Grad daneben (schwach bunt 60 Grad), Helligkeit hoechstens 30 daneben), (2) jedes alte Stueck heisst
/// wie die Farbe in seinem Namen, (3) jede Vorwahl- und Outfit-Farbe beider Koerper. Gegenprobe: die alte RGB-Regel und ein
/// absichtlich falscher Name sind rot.
/// </summary>
public class FarbNamenTests
{
    /// <summary>Die alte Regel bis A 1.64.0 (kleinster RGB-Abstand nur zu Vorwahl und den ersten zehn Benennungen), nur fuer die Gegenprobe.</summary>
    private static (string Name, string Hex) AltRgb(string hex)
    {
        var (r, g, b) = Haarfarben.Rgb(hex);
        return Outfits.Vorwahl.Concat(Outfits.Benennung.Take(10)).MinBy(v =>
        {
            var (r2, g2, b2) = Haarfarben.Rgb(v.Hex);
            return ((r - r2) * (r - r2)) + ((g - g2) * (g - g2)) + ((b - b2) * (b - b2));
        });
    }

    /// <summary>Buntheit (Chroma) und Farbton (Grad) einer Lab-Farbe.</summary>
    private static (double C, double H) Ch((double L, double A, double B) l) =>
        (Math.Sqrt((l.A * l.A) + (l.B * l.B)), ((Math.Atan2(l.B, l.A) * 180 / Math.PI) + 360) % 360);

    /// <summary>Passt der Name (mit seiner Stuetzfarbe) zur Farbe? null = ja, sonst der Grund.</summary>
    private static string? Passt(string hex, (string Name, string Hex) stuetze)
    {
        var l = Outfits.Lab(hex);
        var ls = Outfits.Lab(stuetze.Hex);
        var (c, h) = Ch(l);
        var (_, hs) = Ch(ls);
        var unbunt = Outfits.Unbunt.Contains(stuetze.Name);
        if (c < 8 && !unbunt) { return "unbunt heisst bunt"; }
        if (c > 20 && l.L > 15 && unbunt) { return "bunt heisst unbunt"; }
        if (c >= 8 && !unbunt && Math.Abs(((h - hs + 540) % 360) - 180) > (c > 20 ? 45 : 60)) { return "Farbton daneben"; }
        if (Math.Abs(l.L - ls.L) > 30) { return "Helligkeit daneben"; }
        return null;
    }

    private static List<string> RasterFunde(Func<string, (string Name, string Hex)> namen, int schritt)
    {
        var funde = new List<string>();
        for (var r = 0; r < 256; r += schritt)
        {
            for (var g = 0; g < 256; g += schritt)
            {
                for (var b = 0; b < 256; b += schritt)
                {
                    var hex = $"#{r:x2}{g:x2}{b:x2}";
                    var s = namen(hex);
                    if (Passt(hex, s) is { } grund) { funde.Add($"{hex} -> {s.Name}: {grund}"); }
                }
            }
        }
        return funde;
    }

    /// <summary>Erlaubte Namen je Farbwort im Namen eines alten Stuecks (letztes Wort, z. B. "Mantel grau").</summary>
    private static readonly Dictionary<string, string[]> Familie = new(StringComparer.Ordinal)
    {
        ["weiß"] = ["Weiß"],
        ["schwarz"] = ["Schwarz"],
        ["grau"] = ["Grau", "Dunkelgrau", "Hellgrau", "Anthrazit"],
        ["blau"] = ["Blau", "Mittelblau", "Dunkelblau", "Marineblau", "Nachtblau", "Jeansblau"],
        ["hellblau"] = ["Hellblau", "Eisblau"],
        ["dunkelblau"] = ["Dunkelblau", "Marineblau", "Nachtblau"],
        ["rot"] = ["Rot", "Dunkelrot"],
        ["dunkelrot"] = ["Dunkelrot", "Bordeaux", "Weinrot"],
        ["grün"] = ["Grün", "Dunkelgrün", "Hellgrün", "Olivgrün"],
        ["beige"] = ["Beige"],
        ["braun"] = ["Braun", "Dunkelbraun", "Hellbraun"],
        ["gelb"] = ["Gelb", "Senf"],
        ["rosa"] = ["Rosa", "Pink", "Hellpink"],
        ["flieder"] = ["Flieder", "Lavendel"],
    };

    private static List<string> AlteFunde(Func<string, (string Name, string Hex)> namen)
    {
        var funde = new List<string>();
        foreach (var (kennung, z) in Outfits.AlteStuecke)
        {
            var wort = Outfits.AlteNamen[kennung].Split(' ')[^1];
            var name = namen(z.Farbe).Name;
            if (!Familie[wort].Contains(name)) { funde.Add($"{Outfits.AlteNamen[kennung]} {z.Farbe} heisst {name}"); }
        }
        return funde;
    }

    [Fact]
    public void FarbName_AlleFarben_PassendeFamilie()
    {
        var funde = RasterFunde(Outfits.FarbStuetze, 5);
        Assert.True(funde.Count == 0, string.Join("\n", funde.Take(30)));
        // Gegenprobe: die alte RGB-Regel hat im selben Raster viele Funde
        Assert.True(RasterFunde(AltRgb, 5).Count > 1000);
    }

    [Fact]
    public void FarbName_AlteStuecke_WieIhrName()
    {
        var funde = AlteFunde(Outfits.FarbStuetze);
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        // Gegenprobe: die alte Regel hatte genau die Funde aus Nicos Bildern
        var alt = AlteFunde(AltRgb);
        Assert.Contains("Kapuzenpulli grau #6b7280 heisst Lila", alt);
        Assert.Contains("Stoffhose grau #6b7280 heisst Lila", alt);
        Assert.Contains("Rock grau #6b7280 heisst Lila", alt);
        Assert.Contains("T-Shirt schwarz #1f2937 heisst Marineblau", alt);
        Assert.Contains("Jacke braun #7c4a21 heisst Bordeaux", alt);
        Assert.Contains("Mantel grau #4b5563 heisst Jeansblau", alt);
        Assert.Contains("Hemd langarm hellblau #bfdbfe heisst Hellgrau", alt);
        Assert.Contains("Bluse flieder #c4b5fd heisst Hellblau", alt);
        // Gegenprobe: ein absichtlich falscher Name (Grau heisst "Rot") ist rot
        var falsch = AlteFunde(hex => hex == "#6b7280" ? ("Rot", "#C0392B") : Outfits.FarbStuetze(hex));
        Assert.Contains("Kapuzenpulli grau #6b7280 heisst Rot", falsch);
        Assert.NotNull(Passt("#6b7280", ("Rot", "#C0392B")));
    }

    [Fact]
    public void FarbName_VorwahlUndOutfitFarben_BeideKoerper()
    {
        // Vorwahl nennt sich selbst (Kaufhaus: Pille und Name gleich)
        Assert.All(Outfits.Vorwahl, v => Assert.Equal(v.Name, Outfits.FarbName(v.Hex)));
        // jede Farbe jeder Gruppe jedes Outfits beider Koerper (Vorwahl des Modells) bekommt einen passenden Namen
        foreach (var koerper in new[] { "mann", "frau" })
        {
            foreach (var m in Outfits.Modelle(koerper))
            {
                foreach (var (gruppe, _, vorwahl) in m.Gruppen)
                {
                    Assert.True(Passt(vorwahl, Outfits.FarbStuetze(vorwahl)) is null, $"{koerper} {m.Id} {gruppe} {vorwahl} {Outfits.FarbName(vorwahl)}");
                }
            }
        }
        // Reissverschluss hellgrau (Fund F1) und die Funde aus A 1.64.0
        Assert.Equal("Hellgrau", Outfits.FarbName("#b8b8b8"));
        Assert.Equal("Blau", Outfits.FarbName("#3b82f6"));
        Assert.Equal("Grün", Outfits.FarbName("#22c55e"));
        Assert.Equal("Anthrazit", Outfits.FarbName("#3a3f47"));
        Assert.Equal("Beige", AltRgb("#b8b8b8").Name);
    }

    /// <summary>
    /// A 1.65.0 (Weisung P12-969 N1): die festen Farben der Stuecke ohne Farbwahl (Kleidungsteile.FesteFarbe) heissen wie ihre Farbe;
    /// strenger als das Raster: ab Buntheit 10 kein unbunter Name (Alltag-Hose Mann #5a5241, braungrau, hiess "Dunkelgrau").
    /// Gegenprobe: ohne die Stuetze "Graubraun" ist die Hose wieder "Dunkelgrau" und rot.
    /// </summary>
    [Fact]
    public void FarbName_FesteFarben_KeinGrauFuerBraun()
    {
        static List<string> Funde(Func<string, (string Name, string Hex)> namen)
        {
            var funde = new List<string>();
            foreach (var koerper in new[] { "mann", "frau" })
            {
                foreach (var (stelle, _) in Kleidungsteile.Stellen)
                {
                    if (Kleidungsteile.FesteFarbe(koerper, "alltag", stelle) is not { } hex) { continue; }
                    var s = namen(hex);
                    var (c, _) = Ch(Outfits.Lab(hex));
                    if (Passt(hex, s) is { } grund) { funde.Add($"{koerper} {stelle} {hex} {s.Name}: {grund}"); }
                    else if (c >= 10 && Outfits.Unbunt.Contains(s.Name)) { funde.Add($"{koerper} {stelle} {hex} {s.Name}: braun/bunt heisst grau"); }
                }
            }
            return funde;
        }
        var funde = Funde(Outfits.FarbStuetze);
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        Assert.Equal("Graubraun", Outfits.FarbName(Kleidungsteile.FesteFarbe("mann", "alltag", Kleidungsteile.Unterteil)!));
        Assert.Equal("Braun", Outfits.FarbName(Kleidungsteile.FesteFarbe("mann", "alltag", Kleidungsteile.Schuhe)!));
        Assert.Equal("Jeansblau", Outfits.FarbName(Kleidungsteile.FesteFarbe("frau", "alltag", Kleidungsteile.Unterteil)!));
        Assert.Equal("Hellgrau", Outfits.FarbName(Kleidungsteile.FesteFarbe("frau", "alltag", Kleidungsteile.Schuhe)!));
        // Gegenprobe: die Stuetzen ohne "Graubraun" (Stand Kopf a6d2608)
        (string Name, string Hex) OhneGraubraun(string hex)
        {
            var l = Outfits.Lab(hex);
            return Outfits.Vorwahl.Concat(Outfits.Benennung).Where(v => v.Name != "Graubraun").MinBy(v =>
            {
                var l2 = Outfits.Lab(v.Hex);
                return ((l.L - l2.L) * (l.L - l2.L)) + ((l.A - l2.A) * (l.A - l2.A)) + ((l.B - l2.B) * (l.B - l2.B));
            });
        }
        Assert.Contains("mann " + Kleidungsteile.Unterteil + " #5a5241 Dunkelgrau: braun/bunt heisst grau", Funde(OhneGraubraun));
    }
}
