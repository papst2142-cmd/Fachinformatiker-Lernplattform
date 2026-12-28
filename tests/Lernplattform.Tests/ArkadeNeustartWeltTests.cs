using Lernplattform.GodotSpiel.Arkade.Jumprun;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-7, Automatenspiel „Neustart“: die Level des Spiels (<c>level/reihe.json</c>) und ihre Bausteine Schott, Bahn, Foerderband, Presse,
/// Riesenkrabbler und Fortschritt. Zu jedem Beleg gehoert eine Gegenprobe.
/// </summary>
public sealed class ArkadeNeustartWeltTests
{
    private static readonly string Ordner = Path.Combine(Pfade.Wurzel, "arkade", "arkade_neustart");
    private static readonly string Daten = Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "arkade_neustart");
    private static readonly Werte W = Werte.Lesen(File.ReadAllText(Path.Combine(Ordner, "werte.json")));
    private static readonly Reihe Folge = Reihe.Lesen(File.ReadAllText(Path.Combine(Ordner, "level", "reihe.json")));
    private static readonly Texte Woerter = Texte.Lesen(File.ReadAllText(Path.Combine(Ordner, "texte.json")));
    private static readonly Dictionary<string, Level> Alle = Folge.MitBonus.ToDictionary(k => k, k => Woerter.Einsetzen(k, Level.Lesen(File.ReadAllText(Path.Combine(Ordner, "level", k + ".json")))));
    private const string TitelMitStart = "5-Bonus Der erste Start";
    private static readonly Level Leer = new() { Name = "Test", StartX = 0, StartY = 0, Abgrund = -7, Boeden = [new(-50, 200, 0)] };

    public static TheoryData<string> Kennungen => [.. Folge.MitBonus];

    public static TheoryData<string, bool> Laeufe => [.. Folge.MitBonus.SelectMany(k => new (string, bool)[] { (k, false), (k, true) })];

    /// <summary>Alle drei gespeicherten Laeufe je Level: mit Ping, ohne Ping und komplett (sammelt alles, Bestwert).</summary>
    public static TheoryData<string, string> AlleLaeufe => [.. Folge.MitBonus.SelectMany(k => new[] { (k, "mit"), (k, "ohne"), (k, "komplett") })];

    public static TheoryData<string, int> Karten => [.. Folge.Alle.SelectMany(k => Enumerable.Range(0, Alle[k].Dinge.Count(d => d.Art == "karte")).Select(i => (k, i)))];

    /// <summary>In diesen Leveln braucht man noch keine Waffe (Nico 24.12.2026: der Anfang geht ohne Schießen, danach nicht mehr).</summary>
    private static bool OhneSchiessen(string kennung) => kennung is "1-1" or "1-2";

    private static List<Was> Laufen(Lauf l, float sekunden, float x = 0, bool springen = false, bool schiessen = false)
    {
        List<Was> alles = [];
        for (var i = 0; i < (int)MathF.Round(sekunden * Lauf.Takt); i++)
        {
            l.Schritt(new(x, false, springen, schiessen, false, false));
            alles.AddRange(l.Ereignisse.Select(e => e.Was));
        }
        return alles;
    }

    // ---------- ganze Level ----------

    /// <summary>Je Level zwei gespeicherte Laeufe ohne Treffer und Absturz, einer davon ohne Ping; wo es geht, ganz ohne Schießen.</summary>
    [Theory]
    [MemberData(nameof(Laeufe))]
    public void Level_IstOhneTrefferZuSchaffen(string kennung, bool ohnePing)
    {
        var l = new Lauf(Alle[kennung], W) { OhnePing = ohnePing };
        var text = File.ReadAllText(Path.Combine(Daten, $"{kennung}_{(ohnePing ? "ohne" : "mit")}.txt"));
        Assert.Equal(!OhneSchiessen(kennung), Griffe.Gespeichert(text).Schiessen);
        ArkadeNeustartSuche.Abspielen(l, text);
        Assert.True(l.Geschafft, $"stehen geblieben bei x {l.X}");
        Assert.Equal((0, 0), (l.Treffer, l.Stuerze));
    }

    /// <summary>
    /// Ob geschossen wird, gehoert zum gespeicherten Durchlauf: der Weg mit Ping durch 1-2 ist ohne Schießen aufgenommen. Wird dabei geschossen, liegen andere
    /// Huellen im Weg, und er kommt nicht an.
    /// </summary>
    [Fact]
    public void Durchlauf_OhneSchiessen_KommtMitSchuessenNichtAn()
    {
        var l = new Lauf(Alle["1-2"], W);
        ArkadeNeustartSuche.Abspielen(l, File.ReadAllText(Path.Combine(Daten, "1-2_mit.txt")), true);
        Assert.False(l.Geschafft);
    }

    /// <summary>
    /// Gegenproben: ohne das, was ein Level verlangt, ist genau dort Schluss. 1-1: Pult am Schott, Pult am Kran; 1-2: Pings Kiste; 1-3 bis 1-5: Schießen am
    /// Tor. Damit ist auch belegt, dass jedes dieser Pulte etwas bewirkt. Welt 2: Schrotflinte an der morschen Wand, Rutschen unter dem Balken, Rueckenwind.
    /// Welt 3: Stampfer durch den morschen Boden, Luefter wieder hinauf, Schrotflinte statt Maschinengewehr an der morschen Wand.
    /// Welt 4: Funkstrahl, Wagen, Schuesse auf den Greifarm. Welt 5: Einsen, zweiter Schalter durch die Kopie, Pakete, Farbe, Umkehrung, Blume.
    /// </summary>
    [Theory]
    [InlineData("1-1", "pult", 49, true, 53, 54.6f)]
    [InlineData("1-1", "pult", 134, true, 137, 146.75f)]
    [InlineData("1-2", "ping", 14, true, 23, 24.4f)]
    [InlineData("1-4", "", 0, false, 189, 192)]
    [InlineData("1-5", "", 0, false, 98, 100)]
    [InlineData("1-7", "", 0, false, 80, 81.6f)]
    [InlineData("2-1", "", 0, false, 58, 60)]
    [InlineData("2-1", "waffe", 53, true, 58, 60)]
    [InlineData("2-1", "rutschen", 0, true, 22, 24)]
    [InlineData("2-3", "rutschen", 0, true, 77, 79)]
    [InlineData("2-5", "rutschen", 0, true, 101, 103)]
    [InlineData("2-5", "wind", 0, true, 148, 150.4f)]
    [InlineData("2-7", "", 0, false, 79, 81)]
    [InlineData("3-1", "stampfen", 0, true, 45, 46.5f)]
    [InlineData("3-1", "luft", 0, true, 138, 140)]
    [InlineData("3-1", "", 0, false, 181, 183)]
    [InlineData("3-3", "stampfen", 0, true, 66, 68)]
    [InlineData("3-5", "mg", 0, true, 54, 56)]
    [InlineData("3-7", "stampfen", 0, true, 62, 63.5f)]
    [InlineData("4-3", "funk", 0, true, 42, 44)]
    [InlineData("4-5", "bahnen", 0, true, 34, 56)]
    [InlineData("4-7", "", 0, false, 100, 138)]
    [InlineData("5-1", "bits", 0, true, 34, 48)]
    [InlineData("5-2", "kopie", 0, true, 78, 82)]
    [InlineData("5-3", "bahnen", 0, true, 38, 46)]
    [InlineData("5-4", "farben", 0, true, 34, 36.5f)]
    [InlineData("5-5", "umkehr", 0, true, 38, 56)]
    [InlineData("5-6", "blume", 57.9f, true, 57, 77.5f)]
    public void OhneDasNoetige_IstDortSchluss(string kennung, string art, float x, bool schiessen, float von, float bis)
    {
        var level = Alle[kennung];
        if (art is not ("" or "pult" or "ping" or "waffe" or "blume"))
        {
            level = art switch
            {
                "wind" => level with { Winde = [] },
                "stampfen" => level with { Stampfen = false },
                "luft" or "funk" => level with { Luefter = [] },
                "bahnen" => level with { Bahnen = [] },
                "bits" => level with { Bits = [] },
                "kopie" => level with { Kopie = 0 },
                "farben" => level with { Farben = [] },
                "umkehr" => level with { Umkehrungen = [] },
                "mg" => level with { Waffen = [2] },
                "rutschen" => level with { Rutschen = false },
                _ => throw new ArgumentOutOfRangeException(nameof(art), art, null),
            };
        }
        else if (art.Length > 0)
        {
            var weg = Assert.Single(level.Dinge, d => d.Art == art && d.X == x);
            // ohne dieses Pult kaeme sonst das naechste an seine Stelle: darum bleibt es stehen, nur unerreichbar
            level = level with { Dinge = [.. level.Dinge.Select(d => d == weg ? d with { Y = 90 } : d)] };
        }
        var start = new Lauf(level, W) { OhnePing = true };
        start.X = Math.Max(level.StartX, von - 12);
        // ohne Luefter geht es im unteren Gang los, ohne Umkehrung unter der Decke, sonst auf dem obersten Boden
        start.Y = start.BodenUnter(start.X, art switch { "luft" => -1.5f, "umkehr" => 5, _ => 20 });
        Assert.Null(ArkadeNeustartSuche.Suchen(start, 60, 40, out var weit, schiessen));
        Assert.InRange(weit, von, bis);
    }

    /// <summary>Jede Schluesselkarte ist von ihrem Boden aus zu holen, ohne Treffer. Gegenprobe: acht Meter hoeher nicht.</summary>
    [Theory]
    [MemberData(nameof(Karten))]
    public void Karte_IstZuHolen(string kennung, int nr)
    {
        var level = Alle[kennung];
        var karte = level.Dinge.Where(d => d.Art == "karte").ElementAt(nr);
        Assert.NotNull(Suche(karte));
        // draussen auf der Huelle springt man hoeher (kleine Schwere), dort liegt die Gegenprobe entsprechend hoeher
        Assert.Null(Suche(karte with { Y = karte.Y + (8 / level.Schwere) }));
        Assert.True(karte.Text.Length > 10, "Karte ohne Notiz");

        int[]? Suche(Ding k)
        {
            var l = new Lauf(level with { Dinge = [k], Gegner = [], Sperren = [.. level.Sperren.Where(s => s.Art is "balken" or "decke")] }, W);
            // vom letzten festen Boden davor, links von der Stelle (die erste Karte liegt hinter dem Start)
            l.X = k.X < level.StartX ? level.StartX : level.Boeden.Where(b => b.Von < k.X - 3).Select(b => Math.Min(b.Bis - 0.5f, k.X - 3)).Max();
            l.Y = level.Boeden.Where(b => l.X > b.Von && l.X < b.Bis).Max(b => b.Y);
            return ArkadeNeustartSuche.Suchen(l, 80, 12, out _, false, k);
        }
    }

    /// <summary>
    /// Bilder JR-17: kein Tablet (Geschichte oder Wissen) steckt in einer Stromzelle. Das Tablet schwebt mit der Mitte 0,75 m ueber seinem Ort,
    /// ist 1,3 m breit und 0,91 m hoch; eine Zelle (gut 0,3 m breit, 0,5 m hoch) darf mit ihrer Mitte nicht naeher als halbe Breiten bzw. Hoehen
    /// zusammen kommen. Vorher steckten Zellen in den Tablets von 2-2 und 3-1 und im Wissens-Tablet von 3-Bonus.
    /// </summary>
    [Theory]
    [MemberData(nameof(Kennungen))]
    public void Tablet_StecktNieInEinerZelle(string kennung)
    {
        var level = Alle[kennung];
        var zellen = level.Zellen.SelectMany(z => Enumerable.Range(0, z.Anzahl).Select(i => (X: z.X + (i * z.Dx), Y: z.Y + (i * z.Dy)))).ToList();
        foreach (var d in level.Dinge.Where(d => d.Art is "karte" or "wissen"))
        {
            Assert.DoesNotContain(zellen, z => Math.Abs(z.X - d.X) < 0.65f + 0.2f && Math.Abs(z.Y - (d.Y + 0.75f)) < 0.455f + 0.3f);
        }
    }

    /// <summary>
    /// Plan JR-16: in jedem Level (auch Bonus und Finale) genau ein Wissens-Tablet, vom Boden davor zu holen, ohne Treffer; Gegenprobe acht Meter
    /// hoeher nicht. Es liegt nie im Kampfraum eines grossen Gegners (zwischen seinen Waenden bzw. im Kernraum).
    /// </summary>
    [Theory]
    [MemberData(nameof(Kennungen))]
    public void Wissen_IstZuHolen_UndNieImKampfraum(string kennung)
    {
        var level = Alle[kennung];
        var wissen = Assert.Single(level.Dinge, d => d.Art == "wissen");
        Assert.NotNull(Suche(wissen));
        Assert.Null(Suche(wissen with { Y = wissen.Y + (8 / level.Schwere) }));
        Assert.True(wissen.Text.Length > 40 && wissen.Titel.Length > 3, "Wissens-Tablet ohne Text");
        Assert.DoesNotContain(level.Gegner.Where(g => g.Art is "riese" or "riesenauge" or "koloss" or "greifer"), g => wissen.X > g.Von - 4 && wissen.X < g.Bis + 4);
        Assert.DoesNotContain(level.Orte.Where(o => o.Art is "kern" or "torhalle" or "kuppel" or "verlade" or "a_arm"), o => wissen.X > o.Von && wissen.X < o.Bis);

        int[]? Suche(Ding k)
        {
            var l = new Lauf(level with { Dinge = [k], Gegner = [], Sperren = [.. level.Sperren.Where(s => s.Art is "balken" or "decke")] }, W);
            l.X = k.X < level.StartX ? level.StartX : level.Boeden.Where(b => b.Von < k.X - 3).Select(b => Math.Min(b.Bis - 0.5f, k.X - 3)).Max();
            l.Y = level.Boeden.Where(b => l.X > b.Von && l.X < b.Bis).Max(b => b.Y);
            return ArkadeNeustartSuche.Suchen(l, 80, 12, out _, false, k);
        }
    }

    /// <summary>
    /// Weisung ARK-24: alle Woerter stehen nur in <c>texte.json</c>. Die Level-Dateien nennen weder Text noch Sprecher, die Zahl der Saetze, Tablets und
    /// Wissens-Tablets passt, je Bild ein Satz, das Einsatzbuch steht genau am Ende jeder Welt, Wissen hat hoechstens zwei Saetze und nennt keine Taste.
    /// Gegenprobe: ein Satz zu wenig ist ein klarer Fehler.
    /// </summary>
    [Fact]
    public void Texte_StehenNurInDerTextdatei_UndPassen()
    {
        foreach (var k in Folge.MitBonus)
        {
            // nur die Starttafel mit den Tasten (1-1) behaelt ihre Beschriftung in der Level-Datei, sie gehoert nicht zur Geschichte
            using var roh = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(Ordner, "level", k + ".json")));
            foreach (var liste in new[] { "dinge", "sprueche" })
            {
                Assert.All(roh.RootElement.GetProperty(liste).EnumerateArray(), e => Assert.False(e.TryGetProperty("text", out _) || e.TryGetProperty("wer", out _), $"{k} {liste}: {e}"));
            }
        }
        var bilder = Path.Combine(Ordner, "grafik", "bilder");
        Assert.Equal(Directory.GetFiles(bilder, "anfang*.jpg").Length, Woerter.Anfang.Count);
        Assert.Equal(Directory.GetFiles(bilder, "schluss*.jpg").Length, Woerter.Schluss.Count);
        Assert.Equal(2, Woerter.NachSchluss.Count);
        Assert.True(Woerter.Titel.Length > 20);
        // das Finale hat statt eines Einsatzbuch-Eintrags den Schluss
        Assert.Equal(Folge.Welten.Select(w => w.Level[^1]).Where(k => k != "Finale").Order(), Folge.MitBonus.Where(k => Woerter.Von(k).Einsatzbuch.Length > 0).Order());
        Assert.Equal(40, Folge.MitBonus.Count(k => Woerter.Von(k).Wissen is not null));
        string[] namen = ["Leertaste", "Esc", "Maustaste", "Mausrad", "Stick", "Start", .. ArkadeBelegung.Aufgaben.SelectMany(a => a.Tasten.Append(a.Knopf))];
        var wissen = Folge.MitBonus.Select(k => Woerter.Von(k).Wissen!).Concat(Woerter.NachSchluss).ToList();
        Assert.All(wissen, w => Assert.InRange(System.Text.RegularExpressions.Regex.Matches(w.Text, @"[.!?](\s|$)").Count, 1, 2));
        Assert.All(wissen.Select(w => w.Text).Concat(Woerter.Anfang).Concat(Woerter.Schluss), t => Assert.False(ArkadeBelegung.NenntTaste(t, namen), t));
        Assert.DoesNotContain(Woerter.Anfang, s => s.Contains("NULL", StringComparison.Ordinal) || s.Contains("Nachtweih", StringComparison.Ordinal));
        var falsch = Woerter with { Level = new Dictionary<string, LevelTexte>(Woerter.Level) { ["1-1"] = Woerter.Von("1-1") with { Sprueche = [] } } };
        Assert.Throws<FormatException>(() => falsch.Einsetzen("1-1", Level.Lesen(File.ReadAllText(Path.Combine(Ordner, "level", "1-1.json")))));
    }

    /// <summary>
    /// Weisung ARK-25: nach dem Schluss die Seite „Was wirklich geschah“ mit den sieben Punkten der Geschichte und am Ende der Moral (Nachtweih gab anderen
    /// die Schuld fuer seinen eigenen Fehler). Der Name im Spiel bleibt „Nachtweih“. Weder Titel noch Vorspann
    /// verraten die Aufloesung (die Tablets klaeren sie erst nach und nach auf). Die Seite kommt im Spiel genau nach den Schlussbildern.
    /// </summary>
    [Fact]
    public void Nachwort_SiebenPunkteUndMoral_ErstNachDemSchluss()
    {
        var n = Woerter.Nachwort;
        Assert.Equal("Was wirklich geschah", n.Titel);
        Assert.Equal(7, n.Absaetze.Count);
        Assert.All(n.Absaetze, a => Assert.InRange(System.Text.RegularExpressions.Regex.Matches(a, @"[.!?“](\s|$)").Count, 2, 4));
        Assert.StartsWith("Die Moral der Geschichte:", n.Moral, StringComparison.Ordinal);
        Assert.Contains("Nachtweih", n.Moral, StringComparison.Ordinal);
        Assert.Contains("Viktor Nachtweih", n.Absaetze[0], StringComparison.Ordinal);
        Assert.Contains("sein eigener", n.Absaetze[^1], StringComparison.Ordinal);
        Assert.DoesNotContain("Nachtwey", n.Ganz, StringComparison.Ordinal);
        Assert.EndsWith(n.Moral, n.Ganz, StringComparison.Ordinal);
        string[] namen = ["Leertaste", "Esc", "Maustaste", "Mausrad", "Stick", "Start", .. ArkadeBelegung.Aufgaben.SelectMany(a => a.Tasten.Append(a.Knopf))];
        Assert.False(ArkadeBelegung.NenntTaste(n.Ganz, namen), n.Ganz);
        // kein Spoiler vorher: Titel und Vorspann verraten die Aufloesung nicht, und die Seite steht nirgends sonst
        Assert.All(Woerter.Anfang.Append(Woerter.Titel), t => Assert.False(t.Contains("selbst neu", StringComparison.Ordinal) || t.Contains("NULL", StringComparison.Ordinal), t));
        var sonst = Folge.MitBonus.SelectMany(k => Woerter.Von(k).Sprueche.Select(s => s.Text).Concat(Woerter.Von(k).Tablets).Append(Woerter.Von(k).Einsatzbuch)).Concat(Woerter.Schluss);
        Assert.All(sonst, t => Assert.DoesNotContain("Was wirklich geschah", t, StringComparison.Ordinal));
        // im Spiel: nach den Schlussbildern zuerst die Seite, dann die Ergebnis-Tafel
        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "jumprun", "Neustart.Welt3.cs"));
        Assert.Contains("BilderZeigen(false, () => _anzeige.Nachwort(_woerter.Nachwort, EndeZeigen));", quelle, StringComparison.Ordinal);
    }

    /// <summary>
    /// Wissens-Tablet aufheben: merkt der Lauf und der Fortschritt, zaehlt aber nicht als Geschichts-Tablet (nicht fuers Bonuslevel, E1 JR-16).
    /// Ein alter Spielstand ohne den Eintrag laedt mit „nicht gefunden“. In der Pause zeigt das Einsatzbuch das schon Gefundene (Gefunden), ohne das Level zu schaffen.
    /// </summary>
    [Fact]
    public void Wissen_WirdGemerkt_UndZaehltNichtFuersBonuslevel()
    {
        var l = new Lauf(Leer with { Dinge = [new("wissen", 2, 0, Text: "Test", Titel: "T"), new("karte", 4, 0, Text: "Notiz"), new("schalter", 30, 0)] }, W);
        var was = Laufen(l, 1.5f, 1);
        Assert.Contains(Was.Wissen, was);
        Assert.True(l.Wissen);
        Assert.Equal(1, l.Karten);
        var f = new Fortschritt().Mit("1-1", l);
        Assert.True(f.Von("1-1").Wissen);
        Assert.Equal([0], f.Von("1-1").Karten);
        Assert.False(Fortschritt.Lesen("""{"level":{"1-1":{"geschafft":true,"karten":[0]}}}""").Von("1-1").Wissen);
        Assert.True(Fortschritt.Lesen(f.Schreiben()).Von("1-1").Wissen);
        // Pause (Einsatzbuch): das Gefundene ist schon zu lesen, das Level aber nicht geschafft und keine Bestzeit; Gegenprobe ohne Lauf-Funde
        var pause = new Fortschritt().Gefunden("1-1", l);
        Assert.True(pause.Von("1-1").Wissen);
        Assert.Equal([0], pause.Von("1-1").Karten);
        Assert.False(pause.Von("1-1").Geschafft);
        Assert.Equal(new Fortschritt().Von("1-1").Bestzeit, pause.Von("1-1").Bestzeit);
        Assert.False(new Fortschritt().Gefunden("1-1", new Lauf(l.Level, W)).Von("1-1").Wissen);
        Assert.Empty(new Fortschritt().Gefunden("1-1", new Lauf(l.Level, W)).Von("1-1").Karten);
        var ohne = new Lauf(Leer with { Dinge = [new("karte", 4, 0, Text: "Notiz"), new("schalter", 30, 0)] }, W);
        Laufen(ohne, 1.5f, 1);
        Assert.False(ohne.Wissen);
    }

    /// <summary>
    /// Ruhe zum Lesen (E1 JR-16): ein Tablet geht nie auf, solange ein wacher Roboter in Sichtweite ist oder jemand spricht. Gegenprobe: abgeschaltet,
    /// weit weg oder nur Minen ist Ruhe.
    /// </summary>
    [Fact]
    public void Ruhe_NurOhneKampfUndOhneSpruch()
    {
        Assert.True(new Lauf(Leer, W).Ruhe);
        Assert.False(new Lauf(Leer with { Gegner = [new("krabbler", 6, 10, 0)] }, W).Ruhe);
        Assert.True(new Lauf(Leer with { Gegner = [new("krabbler", 60, 70, 0)] }, W).Ruhe);
        Assert.True(new Lauf(Leer with { Gegner = [new("mine", 5, 5, 0)] }, W).Ruhe);
        var aus = new Lauf(Leer with { Gegner = [new("krabbler", 6, 10, 0)] }, W);
        aus.Gegner[0].Aus = true;
        Assert.True(aus.Ruhe);
        var spricht = new Lauf(Leer with { Dinge = [new("pult", 0.5f, 0)], Sprueche = [new("Ping", "Hallo", 3, Nach: "pult1")] }, W);
        spricht.Schritt(new(0, false, false, false, true, false));
        Laufen(spricht, 0.3f);
        Assert.True(spricht.SpruchNr >= 0);
        Assert.False(spricht.Ruhe);
    }

    /// <summary>
    /// Lange Saetze bleiben stehen, bis man sie lesen konnte (14 Zeichen je Sekunde), auch wenn die Sprechzeit aus der Level-Datei kuerzer ist. Das Dauerfeuer
    /// ruht trotzdem nur die Sprechzeit, damit gespielte Wege gleich bleiben.
    /// </summary>
    [Fact]
    public void Blase_BleibtZumLesen_FeuerRuhtNurDieSprechzeit()
    {
        var lang = new string('a', 70);
        var l = new Lauf(Leer with { Dinge = [new("pult", 0.5f, 0)], Sprueche = [new("Ping", lang, 3, Nach: "pult1"), new("Ping", "Kurz", 3, X: 50)] }, W);
        Assert.Equal(5.5f, Lauf.Lesezeit(l.Level.Sprueche[0]), 3);
        Assert.Equal(3f, Lauf.Lesezeit(l.Level.Sprueche[1]), 3);
        l.Schritt(new(0, false, false, false, true, false));
        Laufen(l, 3.2f);
        Assert.Equal(-1, l.SpruchNr);
        Assert.Equal(0, l.BlaseNr);
        // das Feuer ruht hier nur noch, weil man am Pult steht, nicht mehr wegen des Spruchs
        Assert.Equal(l.DingHier() >= 0, l.FeuerRuht);
        Assert.False(l.Ruhe);
        Laufen(l, 2.5f);
        Assert.Equal(-1, l.BlaseNr);
        Assert.True(l.Ruhe);
        // alle Saetze im Spiel sind in ihrer Lesezeit lesbar und keine Blase steht laenger als 7 Sekunden
        Assert.All(Alle.Values.SelectMany(v => v.Sprueche), s => Assert.InRange(Lauf.Lesezeit(s), s.Dauer, 7f));
    }

    /// <summary>Die Orte liegen luecklos hintereinander, vom Anfang bis zum Hauptschalter; der letzte ist die Kanzel mit dem Schalter.</summary>
    [Theory]
    [MemberData(nameof(Kennungen))]
    public void Orte_LiegenLueckenlos_UndDasLevelHatAlles(string kennung)
    {
        var l = Alle[kennung];
        Assert.StartsWith(kennung + " ", l.Name);
        Assert.All(l.Orte.Zip(l.Orte.Skip(1)), p => Assert.Equal(p.First.Bis, p.Second.Von));
        Assert.True(l.Orte[0].Von <= l.StartX - 8 && l.Orte[^1].Bis >= l.Boeden.Max(b => b.Bis));
        // Bonuslevel sind Erinnerungen ohne Gegner und Karten; im Finale zaehlt nur der Kernraum
        var (bonus, finale) = (kennung.EndsWith("Bonus", StringComparison.Ordinal), kennung == "Finale");
        Assert.True(l.Orte.Select(o => o.Art).Distinct().Count() >= 4, "zu wenig verschiedene Orte");
        Assert.All(l.Orte.Zip(l.Orte.Skip(1)), p => Assert.True(p.First.Art != p.Second.Art || p.First.Decke != p.Second.Decke, "zweimal derselbe Ort"));
        Assert.Equal("schalter", l.Dinge[^1].Art);
        Assert.Equal(bonus || finale ? 0 : 3, l.Dinge.Count(d => d.Art == "karte"));
        Assert.Equal((bonus, bonus), (l.Gegner.Count == 0, l.Zielzeit > 0));
        // die Leitwarte 3-2 liegt im Notlicht (Plan JR-23c, ARK-40)
        Assert.Equal(bonus ? "erinnerung" : kennung == "3-2" ? "dunkel" : kennung[0] is '3' or 'F' ? "reaktor" : "", l.Stimmung);
        Assert.True(l.Dinge[^1].X > l.Orte[^1].Von, "Hauptschalter nicht in der letzten Kanzel");
    }

    /// <summary>
    /// Nico 24.12.2026: am Start eine kleine Tafel mit Funktion und Tasten, sonst keine. Kein Spruch nennt eine Taste, hoechstens zwei je Level, und
    /// was man nicht benutzen kann, ist nicht da: im ersten Level weder Waffe noch Ping noch Schuesse. Salven gibt es in Welt 1 nur beim Riesenkrabbler.
    /// Ping sagt nie, was zu tun ist (Weisung ARK-8).
    /// </summary>
    [Fact]
    public void Tafeln_NurEineEinzigeAmAnfang()
    {
        var tafel = Assert.Single(Alle.Values.SelectMany(l => l.Schilder));
        Assert.Same(tafel, Alle["1-1"].Schilder[0]);
        Assert.Equal(["Laufen", "Springen", "Benutzen"], tafel.Zeilen.Select(z => z.Text));
        Assert.InRange(tafel.X, Alle["1-1"].StartX, Alle["1-1"].StartX + 6);
        string[] namen = ["Leertaste", "Esc", "Maustaste", "Mausrad", "Stick", "Start", .. ArkadeBelegung.Aufgaben.SelectMany(a => a.Tasten.Append(a.Knopf))];
        Assert.All(Alle, e =>
        {
            Assert.InRange(e.Value.Sprueche.Count, 1, 2);
            Assert.True(TastenIn(e.Key, e.Value).Count == 0, string.Join("; ", TastenIn(e.Key, e.Value)));
        });
        // Gegenproben: der Titel gilt nur ganz und nur dort, Saetze und Tablets sind nie ausgenommen
        Assert.Single(TastenIn("5-Bonus", Alle["5-Bonus"] with { Name = "5-Bonus Drücke Start" }));
        Assert.Single(TastenIn("4-Bonus", Alle["4-Bonus"] with { Name = TitelMitStart }));
        Assert.Single(TastenIn("5-1", Alle["5-1"] with { Name = "5-1 Der erste Start" }));
        Assert.Single(TastenIn("5-Bonus", Alle["5-Bonus"] with { Sprueche = [new("Ping", TitelMitStart, 3)] }));
        Assert.Single(TastenIn("5-Bonus", Alle["5-Bonus"] with { Dinge = [new("karte", 4, 0, Text: "Der erste Start"), new("schalter", 9, 0)] }));
        Assert.True(Alle["1-1"].Gegner.All(g => !g.Schiesst) && !Alle["1-1"].Dinge.Any(d => d.Art is "waffe" or "ping"));
        Assert.All(Alle.Where(l => l.Key.StartsWith("1-", StringComparison.Ordinal)).SelectMany(l => l.Value.Gegner), g => Assert.Equal(g.Art == "riese" ? 3 : 1, g.Salve));
        Assert.All(Alle.Values.SelectMany(l => l.Sprueche), s => Assert.False(Anweisung(s.Text), s.Text));
        Assert.True(Anweisung("Spring auf den Schalter!") && Anweisung("Schieß sie aus!"));

        List<string> TastenIn(string kennung, Level l) => [.. l.Sprueche.Select(s => s.Text).Concat(l.Dinge.Select(d => d.Text).Where(t => t.Length > 0))
            .Concat(LevelTexte.TitelMeintKeineTaste(kennung, l.Name) ? [] : [l.Name]).Where(t => ArkadeBelegung.NenntTaste(t, namen))];

        static bool Anweisung(string text) => System.Text.RegularExpressions.Regex.IsMatch(text, @"(^|[.!?] )(Spring|Schieß|Rutsch|Stampf|Lauf|Drück|Benutz|Nimm|Ziel|Triff|Geh|Warte|Pass)\b");
    }

    /// <summary>
    /// Nico ARK-20 Antwort 3 („so spaet wie moeglich, so frueh wie noetig“): der Name faellt erst im letzten Level von Welt 1 (beim Riesenkrabbler, seit
    /// dem Wohnquartier 1-5), in keinem Satz, Sprecher, Tablet, Wissen oder Einsatzbuch davor; dort aber sicher. Gegenprobe: ein Name schon in 1-3 faellt auf.
    /// </summary>
    [Fact]
    public void Name_FaelltErstAmEndeVonWelt1()
    {
        var erst = Folge.Welten[0].Level[^1];
        Assert.Equal("1-7", erst);
        static bool Nennt(LevelTexte t) => System.Text.Json.JsonSerializer.Serialize(t, new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }).Contains("Nachtweih", StringComparison.Ordinal);
        Assert.DoesNotContain(Folge.MitBonus.TakeWhile(k => k != erst), k => Nennt(Woerter.Von(k)));
        Assert.True(Nennt(Woerter.Von(erst)));
        Assert.True(Nennt(Woerter.Von("1-4") with { Sprueche = [new("Dr. Nachtweih", "Raus.")] }));
    }

    /// <summary>
    /// Weisung ARK-33 (Nico: in 3-2 steckte das Hologramm des Professors in der Plattform): kein Hologramm und kein Tablet steckt in etwas Festem, das
    /// man sieht (Boden, Kiste, Sperre, Plattform mit Duesen, Fahrbahn auf ihrem ganzen Weg, Presse, Decke), und alles liegt im Level. Gegenprobe: das
    /// Hologramm von 3-2 an seinem alten Ort (36,9) unter der Plattform faellt auf.
    /// </summary>
    [Theory]
    [MemberData(nameof(Kennungen))]
    public void HologrammeUndTablets_SteckenNirgendsDrin(string kennung)
    {
        var l = Alle[kennung];
        var (anfang, ende) = (l.Orte[0].Von, l.Orte[^1].Bis);
        foreach (var s in l.Sprueche.Where(s => s.Holo is not null))
        {
            var r = Umriss.Holo(l, s.Holo!.Value);
            Assert.True(!Umriss.SteckteIn(l, r).Any(), $"{kennung}: Hologramm bei {s.Holo} steckt in {string.Join(", ", Umriss.SteckteIn(l, r))}");
            Assert.InRange(r.L, anfang, ende - (2 * Umriss.HoloHalb));
        }
        foreach (var d in l.Dinge.Where(d => d.Art is "karte" or "wissen"))
        {
            var r = Umriss.Tablet(d);
            Assert.True(!Umriss.SteckteIn(l, r).Any(), $"{kennung}: Tablet ({d.Art}) bei {d.X}/{d.Y} steckt in {string.Join(", ", Umriss.SteckteIn(l, r))}");
            Assert.InRange(r.L, anfang, ende - (2 * Umriss.TabletHalb));
        }
        if (kennung == "3-3")
        {
            Assert.Contains(Umriss.SteckteIn(l, Umriss.Holo(l, 36.9f)), f => f.StartsWith("Plattform", StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// Weisung ARK-35 (Nico: eine kleine Spinne lief in eine Kiste und steckte darin fest): in allen drei gespeicherten Laeufen jedes Levels steckt in keinem Bild
    /// ein Gegner in etwas Festem (<see cref="Umriss.Feste"/>), ob er geht, jagt, aufmerkt, schiesst oder abgeschaltet daliegt, auch die Bosse und die Sicherungen. Die Zahl der Bilder je Art steht
    /// in der Ausgabe. ARK-55 Fund 4: seit JR-26a auch im kompletten Lauf (vorher nur mit und ohne Ping); dass der Umriss alles Gezeichnete fasst, prueft die
    /// Probe <c>--messen</c> (Zeile GEGNERUMRISS).
    /// </summary>
    [Theory]
    [MemberData(nameof(AlleLaeufe))]
    public void Gegner_SteckenInKeinemBildInFestem(string kennung, string lauf)
    {
        var l = new Lauf(Alle[kennung], W) { OhnePing = lauf == "ohne" };
        var text = File.ReadAllText(Path.Combine(Daten, $"{kennung}_{lauf}.txt"));
        var (bilder, funde) = (new Dictionary<string, int>(), new List<string>());
        foreach (var griff in ArkadeNeustartSuche.Lesen(text))
        {
            for (var i = 0; i < Griffe.Schritte && !l.Geschafft; i++)
            {
                l.Schritt(Griffe.Lesen(l, griff, i, Griffe.Gespeichert(text).Schiessen, true));
                foreach (var g in l.Gegner)
                {
                    bilder[g.Angabe.Art] = bilder.GetValueOrDefault(g.Angabe.Art) + 1;
                    var r = (g.X - g.UmrissHalb, g.X + g.UmrissHalb, g.UmrissUnten, g.UmrissOben);
                    funde.AddRange(Umriss.SteckteIn(Alle[kennung], r).Select(f => $"{g.Angabe.Art} {g.Angabe.Von}..{g.Angabe.Bis} bei x {g.X:0.##}: {f}"));
                }
            }
        }
        TestContext.Current.SendDiagnosticMessage($"ARK-35 {kennung} {lauf}: {string.Join(", ", bilder.Select(b => $"{b.Key} {b.Value}"))}, Funde {funde.Count}");
        Assert.True(l.Geschafft);
        Assert.True(funde.Count == 0, $"{kennung}: {funde.Count} Bilder, zuerst {funde.FirstOrDefault()}");
    }

    /// <summary>
    /// Gegenprobe zu ARK-35: die Strecken in den Level-Dateien reichen an sieben Stellen in Kisten und Sperren hinein (so lief die Spinne in 3-4 in die Kiste);
    /// erst <see cref="Umriss.Strecke"/> haelt die Gegner heraus. Kein gehender Gegner bleibt dabei ohne Strecke, und seine Strecke wird nie laenger.
    /// </summary>
    [Fact]
    public void Gegner_StreckenOhneFestes()
    {
        var roh = new List<string>();
        foreach (var (k, l) in Alle)
        {
            var lauf = new Lauf(l, W);
            foreach (var g in lauf.Gegner.Where(g => g.Geht))
            {
                if (Umriss.SteckteIn(l, (g.Angabe.Von - g.Halb, g.Angabe.Bis + g.Halb, g.Unten, g.Oben)).Any())
                {
                    roh.Add($"{k} {g.Angabe.Art} {g.Angabe.Von}");
                }
                Assert.False(Umriss.SteckteIn(l, (g.Links - g.Halb, g.Rechts + g.Halb, g.Unten, g.Oben)).Any(), $"{k} {g.Angabe.Art} {g.Angabe.Von}");
                Assert.InRange(g.Links, g.Angabe.Von, g.Rechts - 0.5f);
                Assert.InRange(g.Rechts, g.Links + 0.5f, g.Angabe.Bis);
            }
        }
        Assert.Equal(["2-3 auge 205", "2-7 krabbler 13.5", "3-5 krabbler 102.8", "3-5 krabbler 125.8", "3-5 krabbler 211.5", "3-7 krabbler 12.5", "3-7 krabbler 67.5"], roh.Order());
    }

    /// <summary>Die Masse in <see cref="Umriss"/> stimmen mit dem Modell des Hologramms und dem Tablet ueberein (aus der Datei gerechnet).</summary>
    [Fact]
    public void Umriss_PasstZuDenModellen()
    {
        var glb = File.ReadAllBytes(Directory.GetFiles(Ordner, "nachtweih.glb", SearchOption.AllDirectories).Single());
        var laenge = BitConverter.ToInt32(glb, 12);
        using var json = System.Text.Json.JsonDocument.Parse(glb.AsMemory(20, laenge));
        var bin = 20 + laenge + 8;
        var (halb, hoch) = (0f, 0f);
        var (sin, cos) = MathF.SinCos(Umriss.HoloDrehung);
        foreach (var prim in json.RootElement.GetProperty("meshes").EnumerateArray().SelectMany(m => m.GetProperty("primitives").EnumerateArray()))
        {
            var a = json.RootElement.GetProperty("accessors")[prim.GetProperty("attributes").GetProperty("POSITION").GetInt32()];
            var v = json.RootElement.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
            var start = bin + v.GetProperty("byteOffset").GetInt32() + (a.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0);
            var schritt = v.TryGetProperty("byteStride", out var st) ? st.GetInt32() : 12;
            for (var i = 0; i < a.GetProperty("count").GetInt32(); i++)
            {
                var (x, y, z) = (BitConverter.ToSingle(glb, start + (i * schritt)), BitConverter.ToSingle(glb, start + (i * schritt) + 4), BitConverter.ToSingle(glb, start + (i * schritt) + 8));
                // Drehung um die Hochachse wie im Spiel, dann in die Spielebene
                halb = Math.Max(halb, Math.Abs((x * cos) + (z * sin)) * Umriss.HoloGroesse);
                hoch = Math.Max(hoch, y * Umriss.HoloGroesse);
            }
        }
        Assert.InRange(Umriss.HoloHalb - halb, 0, 0.02f);
        Assert.InRange(Umriss.HoloHoch - hoch, 0, 0.02f);
    }

    /// <summary>Nachtweih erscheint nur als Hologramm, auf festem Boden, in keiner Kiste und dicht an dem Pult, das ihn ruft. Ping und der Funk nie so.</summary>
    [Theory]
    [MemberData(nameof(Kennungen))]
    public void Nachtweih_StehtFreiAufFestemBoden(string kennung)
    {
        var l = Alle[kennung];
        // bis 1-5 heisst er noch „Fremder“ (Geschichte JR-15, Nico ARK-20 Antwort 3)
        Assert.All(l.Sprueche, s => Assert.Equal(s.Wer is "Dr. Nachtweih" or "Fremder", s.Holo is not null));
        Assert.All(l.Sprueche.Where(s => s.Holo is not null), s =>
        {
            var x = s.Holo!.Value;
            var pult = l.Dinge.Where(d => d.Art == "pult").ElementAt(int.Parse(s.Nach["pult".Length..], System.Globalization.CultureInfo.InvariantCulture) - 1);
            Assert.InRange(Math.Abs(x - pult.X), 1, 13);
            Assert.Contains(l.Boeden, b => b.Von < x - 0.9f && b.Bis > x + 0.9f);
            Assert.DoesNotContain(l.Kisten, k => x > k.X - 0.6f && x < k.X + k.Breit + 0.6f);
        });
    }

    // ---------- Bausteine ----------

    /// <summary>Das Schott geht mit seinem Pult auf, nicht mit einem anderen, und der Container faehrt erst dann.</summary>
    [Fact]
    public void Schott_UndKran_GehorchenIhremPult()
    {
        var l = new Lauf(Leer with
        {
            Dinge = [new("pult", 2, 0), new("pult", 6, 0)],
            Sperren = [new("schott", 9, 10, 0, 9, "pult2")],
            Bahnen = [new(20, 11, 5, 0, -8, 2, Nach: "pult1", Art: "container")],
        }, W);
        Laufen(l, 3);
        Assert.Equal((20, 11), l.BahnOrt(0));
        l.X = 2;
        l.Schritt(new(0, false, false, false, true, false));
        Laufen(l, 1);
        Assert.InRange(l.BahnOrt(0).Y, 6, 8);
        Laufen(l, 3);
        Assert.Equal(3, l.BahnOrt(0).Y, 0.01f);
        Assert.False(l.SperreOffen[0]);
        Laufen(l, 2, 1);
        Assert.InRange(l.X, 8.6f, 8.75f);
        l.X = 6;
        l.Schritt(new(0, false, false, false, true, false));
        Assert.True(l.SperreOffen[0]);
    }

    /// <summary>Wer still auf einer Bahn steht, faehrt mit, in beide Richtungen und auch hinauf; daneben bewegt sich nichts.</summary>
    [Fact]
    public void Bahn_NimmtMit()
    {
        var l = new Lauf(Leer with { Boeden = [new(-50, -5, 0)], Abgrund = -30, StartY = 1, Bahnen = [new(0, 1, 4, 10, 3, 3, 1)] }, W);
        var (weit, hoch) = (0f, 0f);
        for (var i = 0; i < 8 * Lauf.Takt; i++)
        {
            l.Schritt(default);
            Assert.Equal((l.BahnOrt(0).X, l.BahnOrt(0).Y), (l.X, l.Y), (a, b) => Math.Abs(a.Item1 - b.Item1) < 0.05f && Math.Abs(a.Item2 - b.Item2) < 0.05f);
            (weit, hoch) = (Math.Max(weit, l.X), Math.Max(hoch, l.Y));
        }
        Assert.Equal((10, 4), (MathF.Round(weit, 1), MathF.Round(hoch, 1)));
        Assert.Equal((0, 0), (l.Stuerze, l.Treffer));
        var daneben = new Lauf(Leer with { Bahnen = [new(20, 1, 4, 10, 3, 3, 1)] }, W);
        Laufen(daneben, 3);
        Assert.Equal((0f, 0f), (daneben.X, daneben.Y));
    }

    [Theory]
    [InlineData(3, 6)]
    [InlineData(-2.5f, -5)]
    [InlineData(0, 0)]
    public void Foerderband_Traegt(float tempo, float weg)
    {
        var l = new Lauf(Leer with { Baender = [new(-20, 20, 0, tempo)] }, W);
        Laufen(l, 2);
        Assert.Equal(weg, l.X, 0.1f);
        // in der Luft traegt es nicht
        var vorher = l.X;
        l.Schritt(new(0, false, true, false, false, false));
        Laufen(l, 0.4f, springen: true);
        Assert.False(l.AmBoden);
        Assert.InRange(Math.Abs(l.X - vorher), 0, 0.06f);
    }

    /// <summary>Die Presse kuendigt sich an, kostet ein Herz und schiebt hinaus; wer daneben steht oder waehrend sie oben ist durchlaeuft, bleibt heil.</summary>
    [Fact]
    public void Presse_KuendigtSichAn_UndLaesstSichDurchlaufen()
    {
        var p = new Presse(4, 6.4f, 0, 4, 3);
        Assert.All(Enumerable.Range(0, 900).Select(i => i / 100f).Where(z => p.Unterkante(z + 0.13f) < p.Unterkante(z + 0.12f) && p.Unterkante(z + 0.01f) == 4), z => Assert.True(p.Warnt(z), $"{z}"));
        // offene Zeit reicht, um im Laufschritt hindurchzukommen
        Assert.True(3 - Presse.Fallen - Presse.Liegen - Presse.Heben > (2.4f + (2 * Lauf.Halb)) / W.LaufTempo);
        var level = Leer with { Pressen = [p] };
        var drunter = new Lauf(level, W) { X = 5 };
        var gesehen = Laufen(drunter, 3.5f);
        Assert.Equal((1, true), (drunter.Treffer, drunter.X is < 4 or > 6.4f));
        Assert.Contains(Was.Presse, gesehen);
        var daneben = new Lauf(level, W) { X = 3.6f };
        Laufen(daneben, 9);
        Assert.Equal(0, daneben.Treffer);
        var durch = new Lauf(level, W) { X = 1 };
        Laufen(durch, 1.35f);
        Laufen(durch, 1.4f, 1);
        Assert.Equal((0, true), (durch.Treffer, durch.X > 6.4f));
    }

    /// <summary>Ein Krabbler bemerkt die Figur in seiner Naehe, stutzt und kommt, verlaesst seine Strecke aber nie; von weitem bleibt er auf seinem Weg.</summary>
    [Fact]
    public void Krabbler_BemerktDieFigur()
    {
        var l = new Lauf(Leer with { Gegner = [new("krabbler", 3, 9, 0, false)] }, W) { X = 1 };
        l.Gegner[0].X = 5;
        Assert.Contains(Was.Bemerkt, Laufen(l, 0.1f));
        Assert.Equal(5, l.Gegner[0].X, 0.1f);
        Laufen(l, 3);
        Assert.Equal(3, l.Gegner[0].X, 0.05f);
        Assert.Equal(0, l.Treffer);
        var weit = new Lauf(Leer with { Gegner = [new("krabbler", 13, 19, 0, false)] }, W);
        Assert.DoesNotContain(Was.Bemerkt, Laufen(weit, 8));
    }

    // ---------- Riesenkrabbler ----------

    private static Lauf Kampf(float x = 14) => new(Leer with { Boeden = [new(-1, 41, 0)], Sperren = [new("balken", -1, 0, 0, 20), new("schott", 40, 41, 0, 20, "riese")], Waffen = [0], Gegner = [new("riese", 0, 40, 0, Salve: 3)] }, W with { Unverwundbar = 0, Herzen = 99 }) { X = x };

    private static void Bis(Lauf l, Riese was)
    {
        for (var i = 0; l.Gegner[0].Tut != was; i++)
        {
            Assert.True(i < 30 * Lauf.Takt, $"nie {was}, haengt bei {l.Gegner[0].Tut}");
            l.Schritt(default);
        }
    }

    /// <summary>Er tut immer dasselbe in derselben Reihenfolge und kuendigt jeden Anlauf an; das ist der Kampf, den man lernen kann.</summary>
    [Fact]
    public void Riese_HatEinenFestenAblauf()
    {
        var l = Kampf();
        List<Riese> folge = [];
        while (folge.Count < 9)
        {
            l.Schritt(default);
            if (folge.Count == 0 || folge[^1] != l.Gegner[0].Tut)
            {
                folge.Add(l.Gegner[0].Tut);
            }
        }
        Assert.Equal([Riese.Erwacht, Riese.Geht, Riese.Scharrt, Riese.Rennt, Riese.Steckt, Riese.Geht, Riese.Scharrt, Riese.Rennt, Riese.Steckt], folge);
        Assert.True(W.RieseScharrt >= 0.6f);
        Assert.InRange(l.Gegner[0].X, l.Gegner[0].Halb - 0.01f, 40 - l.Gegner[0].Halb + 0.01f);
    }

    /// <summary>Nur wer auf den Ruecken springt, waehrend er feststeckt, trifft; nach dem dritten Mal ist er aus und das Schott offen.</summary>
    [Fact]
    public void Riese_DreiTrefferNurWennErFeststeckt()
    {
        var l = Kampf();
        for (var n = 1; n <= 3; n++)
        {
            Bis(l, Riese.Geht);
            Assert.Contains(Was.Abprall, Drauf());
            Assert.Equal(W.RieseLeben - n + 1, l.Gegner[0].Leben);
            Bis(l, Riese.Steckt);
            Assert.False(l.SperreOffen[1]);
            Assert.Contains(Was.RieseTreffer, Drauf());
            Assert.Equal(W.RieseLeben - n, l.Gegner[0].Leben);
            l.X = 20;
        }
        Assert.True(l.Gegner[0].Aus && l.SperreOffen[1]);

        List<Was> Drauf()
        {
            (l.X, l.Y, l.Vy, l.AmBoden) = (l.Gegner[0].X, l.Gegner[0].Oben + 0.4f, -3, false);
            return Laufen(l, 0.3f);
        }
    }

    /// <summary>
    /// Weisung ARK-30 (Nico: in der Naehe seines Beins kostete es schon ein Leben): Schaden nur, wo sein sichtbarer Koerper die Figur erreicht. Knapp
    /// hinter ihm im Hochspringen (Fuesse 1,6 m hoch, 1,9 m neben der Mitte) kein Schaden, obwohl der alte Kasten dort getroffen haette (Gegenprobe);
    /// am Boden an den Beinen Schaden; von oben auf den Ruecken weiter ein Treffer bzw. Abprall wie bisher, auch 1,9 m neben der Mitte.
    /// </summary>
    [Fact]
    public void Riese_SchadetNurBeiEchterBeruehrung()
    {
        var l = Kampf();
        Bis(l, Riese.Geht);
        var g = l.Gegner[0];
        Assert.Equal(0, Treffer(-1.9f, 1.6f, 2));
        Assert.True(1.9f <= Lauf.Halb + g.Halb && 1.6f <= g.Oben - g.Y);
        Assert.Equal(1, Treffer(1.9f, 0, 0));
        Assert.Equal(1, Treffer(-1.9f, 0, 0));
        Assert.Equal(1, Treffer(0.5f, 2.1f, 2));
        (l.X, l.Y, l.Vy, l.AmBoden) = (g.X + (g.Richtung * 1.9f), g.Oben + 0.3f, -3, false);
        var vorher = l.Treffer;
        Assert.Contains(Was.Abprall, Laufen(l, 0.3f));
        Assert.Equal(vorher, l.Treffer);

        int Treffer(float neben, float fuesse, float hoch)
        {
            var vor = l.Treffer;
            (l.X, l.Y, l.Vy, l.AmBoden) = (g.X + (g.Richtung * neben), g.Y + fuesse, hoch, fuesse == 0);
            l.Schritt(default);
            return l.Treffer - vor;
        }
    }

    /// <summary>Wer sich an die Wand stellt, damit er sofort feststeckt, hat nichts davon: ohne sechs Meter Anlauf dreht er um. Mit Anlauf steckt er fest.</summary>
    [Theory]
    [InlineData(39.5f, 37, false)]
    [InlineData(39.5f, 20, true)]
    public void Riese_BrauchtAnlauf_UmSteckenzubleiben(float figur, float riese, bool gleich)
    {
        var l = Kampf();
        Bis(l, Riese.Scharrt);
        (l.X, l.Gegner[0].X, l.Gegner[0].Richtung) = (figur, riese, 1);
        Bis(l, Riese.Steckt);
        Assert.Equal(gleich, l.Gegner[0].X > 20);
    }

    /// <summary>Schuesse prallen ab, auch wenn er feststeckt; schlafend tut er niemandem etwas.</summary>
    [Fact]
    public void Riese_SchuessePrallenAb_UndSchlafendIstErHarmlos()
    {
        var l = Kampf(5);
        Bis(l, Riese.Steckt);
        var g = l.Gegner[0];
        l.X = g.X > 20 ? g.X - 6 : g.X + 6;
        var gesehen = Laufen(l, 2, g.X > l.X ? 0.2f : -0.2f, schiessen: true);
        Assert.Contains(Was.Abprall, gesehen);
        Assert.Equal(W.RieseLeben, g.Leben);
        var schlaeft = new Lauf(Leer with { Gegner = [new("riese", 10, 50, 0)] }, W);
        schlaeft.X = 10.5f;
        Laufen(schlaeft, 3);
        Assert.Equal((Riese.Schlaeft, 0), (schlaeft.Gegner[0].Tut, schlaeft.Treffer));
    }

    // ---------- Wind ----------

    /// <summary>Wind schiebt in der Luft voll, am Boden halb und beim Rutschen kaum; außerhalb und in der Pause eines Stoßes gar nicht.</summary>
    [Fact]
    public void Wind_Schiebt()
    {
        var level = Leer with { Rutschen = true, Winde = [new(-40, 40, -1, 50, 4)] };
        var steht = new Lauf(level, W);
        Laufen(steht, 1);
        Assert.Equal(2, steht.X, 0.05f);
        var springt = new Lauf(level, W) { Y = 30, AmBoden = false };
        Laufen(springt, 0.5f);
        Assert.False(springt.AmBoden);
        Assert.Equal(2, springt.X, 0.05f);
        var (mit, ohne) = (Rutschen(level), Rutschen(level with { Winde = [] }));
        Assert.InRange(mit - ohne, 0.01f, 0.35f);
        Assert.Equal(0, new Wind(0, 1, 0, 1, 4, 4, 2).Staerke(3));
        Assert.Equal(1, new Wind(0, 1, 0, 1, 4, 4, 2).Staerke(1));
        Assert.Equal(0.5f, new Wind(0, 1, 0, 1, 4, 4, 2).Staerke(0.25f), 0.001f);

        static float Rutschen(Level level)
        {
            var l = new Lauf(level, W);
            Laufen(l, 0.4f, -1);
            var x = l.X;
            for (var i = 0; i < 0.4f * Lauf.Takt; i++)
            {
                l.Schritt(new(-1, false, false, false, i < 5, false));
                Assert.True(l.Rutscht);
            }
            return l.X - x;
        }
    }

    /// <summary>Der staerkste Wind drueckt niemanden durch eine Wand, von keiner Seite.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Wind_DruecktNichtDurchWaende(int seite)
    {
        var l = new Lauf(Leer with { Winde = [new(-40, 40, -1, 50, 30 * seite)], Sperren = [new("balken", seite > 0 ? 3 : -4, seite > 0 ? 4 : -3, 0, 20)] }, W);
        Laufen(l, 3, seite);
        Assert.Equal(seite * (3 - Lauf.Halb), l.X, 0.05f);
    }

    // ---------- Riesenauge ----------

    private static Lauf AugeKampf(int waffe, float x = 13) => new(Leer with { Boeden = [new(-1, 27, 0)], Sperren = [new("balken", -1, 0, 0, 20), new("schott", 26, 27, 0, 20, "riese")], Waffen = [0, 1], Gegner = [new("riesenauge", 0, 26, 0, Salve: 2)] }, W with { Unverwundbar = 0, Herzen = 9999 }) { X = x, WaffeNr = waffe };

    private static void Bis(Lauf l, Riesenauge was)
    {
        for (var i = 0; l.Gegner[0].Blickt != was; i++)
        {
            Assert.True(i < 40 * Lauf.Takt, $"nie {was}, haengt bei {l.Gegner[0].Blickt}");
            l.Schritt(default);
        }
    }

    /// <summary>Immer derselbe Ablauf; der Strahl kuendigt sich an und beginnt an der Wand, von der die Figur weiter weg ist.</summary>
    [Fact]
    public void Riesenauge_HatEinenFestenAblauf()
    {
        var l = AugeKampf(1, 20);
        foreach (var was in new[] { Riesenauge.Erwacht, Riesenauge.Schwebt, Riesenauge.Zielt })
        {
            Bis(l, was);
        }
        Assert.InRange(l.Gegner[0].TutNoch, 1, 1.2f);
        Bis(l, Riesenauge.Strahlt);
        Assert.InRange(l.Gegner[0].StrahlX, 0, 0.5f);
        Assert.Equal(1, l.Gegner[0].StrahlRichtung);
        Bis(l, Riesenauge.Heiss);
        Bis(l, Riesenauge.Schwebt);
    }

    /// <summary>Der Strahl trifft, wer am Boden stehen bleibt, und nicht, wer darueber ist.</summary>
    [Fact]
    public void Riesenauge_StrahlIstZuUeberspringen()
    {
        Assert.Equal((1, 0), (Strahl(0), Strahl(3)));

        static int Strahl(float hoch)
        {
            var l = AugeKampf(1, 20);
            Bis(l, Riesenauge.Strahlt);
            var vorher = l.Treffer;
            while (l.Gegner[0].Blickt == Riesenauge.Strahlt)
            {
                (l.X, l.Y, l.Vy) = (20, hoch, 0);
                l.Schritt(default);
                if (l.Treffer > vorher)
                {
                    return 1;
                }
            }
            return 0;
        }
    }

    /// <summary>Nur die Schrotflinte oeffnet die Klappe, nur die offene Klappe laesst den Sprung wirken; drei Mal, dann ist es aus und das Schott offen.</summary>
    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void Riesenauge_DreiTreffer_NurMitSchrotflinte(int waffe, bool geht)
    {
        var l = AugeKampf(waffe);
        for (var n = 1; n <= 3; n++)
        {
            Bis(l, Riesenauge.Heiss);
            Assert.Contains(Was.Abprall, Drauf());
            var g = l.Gegner[0];
            l.X = g.X > 13 ? g.X - 4 : g.X + 4;
            var gesehen = Laufen(l, 1.5f, g.X > l.X ? 0.21f : -0.21f, schiessen: true);
            Assert.Equal(geht, gesehen.Contains(Was.KlappeAuf));
            if (!geht)
            {
                Assert.Contains(Was.Abprall, gesehen);
                return;
            }
            Assert.Equal(Riesenauge.Offen, g.Blickt);
            Assert.Contains(Was.RieseTreffer, Drauf());
            Assert.Equal(n == 3, g.Aus && l.SperreOffen[1]);
            l.X = 13;
        }

        List<Was> Drauf()
        {
            (l.X, l.Y, l.Vy, l.AmBoden) = (l.Gegner[0].X, l.Gegner[0].Oben + 0.4f, -3, false);
            return Laufen(l, 0.3f);
        }
    }

    /// <summary>Ein Auge, das auf Ping zielt, nimmt ihm die Ladungen und nicht der Figur ein Herz; ohne Ping zielt es auf die Figur.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Auge_KannAufPingZielen(bool ping)
    {
        var l = new Lauf(Leer with { Gegner = [new("auge", 5, 5.1f, 4, AufPing: true)] }, W with { PingLadungen = 0 }) { PingDa = ping };
        var gesehen = Laufen(l, 3);
        Assert.Equal(ping, gesehen.Contains(Was.PingGetroffen));
        Assert.Equal(!ping, l.Treffer > 0);
    }

    /// <summary>Beim Rutschen kommt kein Schuss, und das Bild erfaehrt es (<see cref="Lauf.HaendeVoll"/>); danach geht es weiter.</summary>
    [Fact]
    public void Rutschen_HatKeineHandFrei()
    {
        var l = new Lauf(Leer with { Rutschen = true, Waffen = [0] }, W) { WaffeNr = 0 };
        Laufen(l, 0.5f, 1, schiessen: true);
        var (rutscht, schuesse) = (0, 0);
        for (var i = 0; i < Lauf.Takt * 2; i++)
        {
            l.Schritt(new(1, false, false, true, i < 5, false));
            Assert.Equal(l.Rutscht || l.Stampft, l.HaendeVoll);
            rutscht += l.Rutscht ? 1 : 0;
            Assert.False(l.Rutscht && l.Ereignisse.Any(e => e.Was == Was.Schuss));
            schuesse += l.Ereignisse.Count(e => e.Was == Was.Schuss);
        }
        Assert.True(rutscht > 20 && schuesse > 0);
    }

    // ---------- Fortschritt ----------

    /// <summary>Ein Level oeffnet das naechste; Bestzeit, Zellen und Karten werden nie schlechter, und Waffen behaelt man.</summary>
    [Fact]
    public void Fortschritt_OeffnetDasNaechste_UndVerliertNichts()
    {
        var f = new Fortschritt();
        Assert.Equal((true, false, "1-1"), (f.Frei(Folge, "1-1"), f.Frei(Folge, "1-2"), f.Weiter(Folge)));
        f = f.Mit("1-1", Fertig("1-1", 2, 0, 2));
        f = f.Mit("1-1", Fertig("1-1", 3, 1));
        Assert.Equal((true, false, "1-2"), (f.Frei(Folge, "1-2"), f.Frei(Folge, "1-3"), f.Weiter(Folge)));
        Assert.Equal((2f, "0,1,2"), (MathF.Round(f.Von("1-1").Bestzeit, 2), string.Join(',', f.Von("1-1").Karten)));
        f = f.Mit("1-2", Fertig("1-3", 1));
        Assert.Equal([0], f.Waffen);
        // hin und zurueck durch die Datei; eine kaputte Datei ist ein leerer Stand
        var gelesen = Fortschritt.Lesen(f.Schreiben());
        Assert.Equal(f.Schreiben(), gelesen.Schreiben());
        Assert.Equal((2f, "1-3"), (MathF.Round(gelesen.Von("1-1").Bestzeit, 2), gelesen.Weiter(Folge)));
        Assert.All(new[] { "", "{", "null", "[]", "{\"level\":null}" }, t => Assert.Equal("1-1", Fortschritt.Lesen(t).Weiter(Folge)));

        static Lauf Fertig(string kennung, float zeit, params int[] karten)
        {
            var l = new Lauf(Alle[kennung], W);
            Laufen(l, zeit);
            foreach (var i in Alle[kennung].Dinge.Select((d, i) => (d, i)).Where(d => d.d.Art == "karte").Select(d => d.i).Where((_, nr) => karten.Contains(nr)))
            {
                l.DingFertig[i] = true;
            }
            return l;
        }
    }

    /// <summary>
    /// Drei Viertel der Karten einer Welt oeffnen ihr Bonuslevel (Nico 25.12. 14:40: Welt 1 mit dem Wohnquartier elf von fuenfzehn, Welt 2 und 3 neun
    /// von zwoelf); eine weniger nicht, die alten neun in Welt 1 auch nicht mehr, und die Karten einer anderen Welt nie. Auf dem Weg zum Finale liegt es nie.
    /// </summary>
    [Fact]
    public void Bonuslevel_OeffnetMitDreiViertelDerKarten()
    {
        Assert.Equal(["1-Bonus", "2-Bonus", "3-Bonus", "4-Bonus", "5-Bonus"], Folge.Welten.Select(w => w.Bonus));
        Assert.Equal((35, 40, 102), (Folge.Alle.Count, Folge.MitBonus.Count, Alle.Values.Sum(l => l.Dinge.Count(d => d.Art == "karte"))));
        foreach (var w in Folge.Welten.Where(w => w.Bonus.Length > 0))
        {
            Assert.Equal(w.Level.Count(k => k != "Finale") * Fortschritt.KartenJeLevel, w.Level.Sum(k => Alle[k].Dinge.Count(d => d.Art == "karte")));
        }
        // Welt 5 hat sechs Level mit Karten, das Finale hat keine
        Assert.Equal([15, 15, 15, 15, 13], Folge.Welten.Where(w => w.Bonus.Length > 0).Select(Fortschritt.KartenFuerBonus));
        Assert.Equal((false, false, true, false), (Mit(13).Frei(Folge, "1-Bonus"), Mit(14).Frei(Folge, "1-Bonus"), Mit(15).Frei(Folge, "1-Bonus"), Mit(21).Frei(Folge, "2-Bonus")));
        Assert.Equal("2-1", Mit(21).Weiter(Folge));

        static Fortschritt Mit(int karten) => new()
        {
            Level = Folge.Welten[0].Level.Select((k, i) => (k, i)).ToDictionary(k => k.k, k => new LevelStand(true) { Karten = [.. Enumerable.Range(0, Math.Clamp(karten - (3 * k.i), 0, 3))] }),
        };
    }

    /// <summary>
    /// Ein Spielstand aus der Zeit vor dem Wohnquartier (ohne Feld „stand“) gehoert zu den heutigen Namen: das alte 1-3 hiess nach ARK-27 1-4 und
    /// heisst nach ARK-40/42 1-5, das alte 1-4 (Großes Tor) erst 1-5, jetzt 1-7. Das neue 1-3 (Frachtaufzug) ist nicht geschafft und als naechstes dran.
    /// Ein Stand 1 (mit Wohnquartier) rueckt nur einmal nach. Einmal gehoben und wieder geschrieben, verschiebt sich nichts ein zweites Mal (Gegenprobe),
    /// und ein neuer Stand mit 1-3 bleibt 1-3.
    /// </summary>
    [Fact]
    public void AlterSpielstand_BekommtDieNeuenLevelnamen()
    {
        var alt = Fortschritt.Lesen("""{"level":{"1-1":{"geschafft":true,"karten":[0,1,2]},"1-2":{"geschafft":true,"karten":[0,1,2]},"1-3":{"geschafft":true,"bestzeit":61,"karten":[0,2]},"1-4":{"geschafft":true,"bestzeit":95,"karten":[1]}},"waffen":[0],"zuletzt":"1-4"}""");
        Assert.Equal((false, false, true, 61f, true, 95f, "1-7"), (alt.Von("1-3").Geschafft, alt.Von("1-4").Geschafft, alt.Von("1-5").Geschafft, alt.Von("1-5").Bestzeit, alt.Von("1-7").Geschafft, alt.Von("1-7").Bestzeit, alt.Zuletzt));
        Assert.Equal([0, 2], alt.Von("1-5").Karten);
        Assert.Equal("1-3", alt.Weiter(Folge));
        Assert.Equal(9, alt.Karten(Folge.Welten[0]));
        var eins = Fortschritt.Lesen("""{"level":{"1-3":{"geschafft":true,"karten":[1]},"1-5":{"geschafft":true,"bestzeit":80},"2-4":{"geschafft":true,"bestzeit":51},"3-3":{"geschafft":true}},"waffen":[0,1],"zuletzt":"2-4","stand":1}""");
        Assert.Equal((true, true, 80f, true, 51f, true, "2-7"), (alt.Von("1-1").Geschafft, eins.Von("1-4").Geschafft, eins.Von("1-7").Bestzeit, eins.Von("2-7").Geschafft, eins.Von("2-7").Bestzeit, eins.Von("3-5").Geschafft, eins.Zuletzt));
        Assert.Equal([1], eins.Von("1-4").Karten);
        Assert.Equal((false, false, false), (eins.Von("1-3").Geschafft, eins.Von("2-4").Geschafft, eins.Von("3-3").Geschafft));
        var wieder = Fortschritt.Lesen(alt.Schreiben());
        Assert.Equal((false, false, true, true), (wieder.Von("1-3").Geschafft, wieder.Von("1-4").Geschafft, wieder.Von("1-5").Geschafft, wieder.Von("1-7").Geschafft));
        Assert.Equal(alt.Schreiben(), wieder.Schreiben());
        Assert.Equal(eins.Schreiben(), Fortschritt.Lesen(eins.Schreiben()).Schreiben());
        var neu = Fortschritt.Lesen(new Fortschritt { Level = new Dictionary<string, LevelStand> { ["1-3"] = new(true) } }.Schreiben());
        Assert.Equal((true, false), (neu.Von("1-3").Geschafft, neu.Von("1-4").Geschafft));
    }

    /// <summary>Wer mit seiner Pistole noch einmal in 1-2 kommt, findet sie dort nicht ein zweites Mal.</summary>
    [Fact]
    public void Waffe_DieManHat_LiegtNichtNochEinmalDa()
    {
        var nr = Alle["1-2"].Dinge.ToList().FindIndex(d => d.Art == "waffe");
        Assert.False(new Lauf(Alle["1-2"], W).DingFertig[nr]);
        var l = new Lauf(Alle["1-2"], W, mitgebracht: [0]);
        Assert.Equal((true, 0, 1), (l.DingFertig[nr], l.WaffeNr, l.WaffenAnzahl));
    }

    /// <summary>
    /// Nico 27.12.2026 (Testprogramm 14): „ein Terminal haengt in der Luft ueber einer Schlucht, da kommt man nicht ran … bitte alle Level ueberpruefen“.
    /// Jedes Terminal, jeder Hauptschalter und jede Truhe steht mit dem ganzen Fuss (0,8 m breit) auf etwas Festem, das immer da ist: Boden, feste
    /// Platte, Kiste oder Balken. Vorher stand das Terminal in 1-6 bei x 115 und in 3-4 bei x 42 mitten ueber einer Luecke.
    /// </summary>
    [Fact]
    public void Terminals_SchalterUndTruhen_StehenGanzAufFestem()
    {
        var falsch = Alle.SelectMany(e => Schwebende(e.Value).Select(d => $"{e.Key}: {d.Art} bei x {d.X}, y {d.Y}")).ToList();
        Assert.True(falsch.Count == 0, string.Join("; ", falsch));
        // Gegenprobe: das Terminal von 1-6 an der alten Stelle ueber der Luecke wird erkannt
        var alt = Alle["1-6"] with { Dinge = [.. Alle["1-6"].Dinge.Select(d => d.Art == "pult" && Math.Abs(d.X - 117.5f) < 0.01f ? d with { X = 115 } : d)] };
        Assert.Single(Schwebende(alt));
    }

    private static IEnumerable<Ding> Schwebende(Level l)
    {
        const float fuss = 0.4f;
        var flaechen = l.Boeden.Select(b => (Von: b.Von, Bis: b.Bis, Y: b.Y))
            .Concat(l.Platten.Select(p => (Von: p.X - (p.Breite / 2), Bis: p.X + (p.Breite / 2), Y: p.Y)))
            .Concat(l.Kisten.Select(k => (Von: k.X, Bis: k.X + k.Breit, Y: k.Y + k.Hoch)))
            .Concat(l.Sperren.Where(s => s.Art == "balken").Select(s => (Von: s.Von, Bis: s.Bis, Y: s.Oben))).ToList();
        return l.Dinge.Where(d => d.Art is "pult" or "schalter" or "truhe"
            && !flaechen.Any(f => f.Von <= d.X - fuss + 0.01f && d.X + fuss <= f.Bis + 0.01f && Math.Abs(f.Y - d.Y) < 0.05f));
    }
}
