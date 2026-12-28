using System.Numerics;
using System.Text.Json;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.Tests;

/// <summary>
/// Laternenwacht, Schritt 1 (Konzept AR-7): die Maus fuehrt. Geprueft mit den echten Dateien des Pakets; das Bild prueft die Blickprobe
/// (<c>arkade/arkade_laternenwacht/werkzeug/neu/blickprobe.py</c>).
/// </summary>
public sealed class ArkadeWachtTests
{
    private static string Datei(string name) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht", "daten", name));

    private static readonly WachtZahlen Zahlen = WachtZahlen.Lesen(Datei("wacht_zahlen.json"));

    /// <summary>Im Spiel sucht Godot den Weg; hier reicht die gerade Linie (die Halle der Tests ist leer).</summary>
    private sealed class Gerade : IWachtWege { public IReadOnlyList<Vector2> Weg(Vector2 von, Vector2 nach) => [nach]; }

    /// <summary>Leere Halle 20 x 20, Held in der Mitte.</summary>
    private static WachtRaum Leer(params float[][] gegner) => WachtRaum.Lesen(JsonSerializer.Serialize(new
    {
        name = "Leer", breite = 20, tiefe = 20, start = new[] { 10, 10 }, zeichen = new[] { 10, 10, 1 }, saeulen = Array.Empty<object>(), feuer = Array.Empty<object>(), kerzen = Array.Empty<object>(),
        dinge = Array.Empty<object>(), boegen_hinten = Array.Empty<object>(), boegen_links = Array.Empty<object>(), tor = new[] { 1, 10 }, gruppen = gegner.Select(g => new[] { g }).ToArray(), nachschub_pause = 1000, nachschub = new[] { 1 },
    }));

    private static WachtWelt Welt(params float[][] gegner) => new(Zahlen, Leer(gegner), new Gerade(), 1);

    private static List<WachtEreignis> Lauf(WachtWelt w, float sekunden, Func<int, WachtEingabe> e)
    {
        var alle = new List<WachtEreignis>();
        for (var i = 0; i < (int)MathF.Round(sekunden / WachtWelt.Takt); i++) { w.Schritt(e(i)); alle.AddRange(w.Ereignisse); }
        return alle;
    }

    [Fact]
    public void Zahlen_WieImKonzept()
    {
        Assert.Equal((100, 4, 10), (Zahlen.Held.Leben, Zahlen.Held.SeelenStart, Zahlen.Held.SeelenGrenze));
        Assert.Equal((10, 0.45f), (Zahlen.Schwert.Schaden, Zahlen.Schwert.Alle));
        Assert.Equal((20, 2, 3, 3, 30), (Zahlen.Aschling.Leben, Zahlen.Seelenhieb.Seelen, Zahlen.Eisenhaut.Seelen, Zahlen.Laterne.Seelen, Zahlen.Laterne.Heilt));
    }

    [Fact]
    public void EchteHalle_JederPlatzFrei()
    {
        var r = WachtRaum.Lesen(Datei("wacht_halle.json"));
        Assert.True(r.Breite * r.Tiefe >= 400, "Die Halle soll gross sein");
        Assert.All(r.Gruppen.SelectMany(g => g), p => Assert.True(Vector2.Distance(WachtRaum.Punkt(p), WachtRaum.Punkt(r.Start)) > Zahlen.Aschling.Sieht, "Am Start greift noch niemand an"));
        Assert.Throws<JsonException>(() => WachtRaum.Lesen(Datei("wacht_halle.json").Replace("\"start\": [16.5, 15.0]", "\"start\": [5.5, 5.0]", StringComparison.Ordinal)));
        Assert.Throws<JsonException>(() => WachtZahlen.Lesen(Datei("wacht_zahlen.json").Replace("\"seelen_start\": 4,", "", StringComparison.Ordinal)));
    }

    /// <summary>Nicos wichtigster Punkt: die Figur schaut zum Zeiger, in jeder Richtung, ohne Klick und ohne zu gehen.</summary>
    [Fact]
    public void OhneKlick_SchautZumZeiger_UndBleibtStehen()
    {
        var w = Welt();
        for (var i = 0; i < 16; i++)
        {
            var hin = new Vector2(MathF.Cos(i * MathF.Tau / 16), MathF.Sin(i * MathF.Tau / 16));
            w.Schritt(new(Zeiger: new Vector2(10, 10) + (hin * 3)));
            Assert.True(Vector2.Distance(hin, w.Blick) < 1e-3f, $"Richtung {i}");
        }
        Assert.Equal((new Vector2(10, 10), HeldTun.Steht), (w.Ort, w.Tun));
    }

    [Fact]
    public void KlickAufBoden_GehtHin_BlickBleibtBeimZeiger()
    {
        var w = Welt();
        Lauf(w, 0.5f, i => new(Zeiger: i < 3 ? new Vector2(14, 10) : new Vector2(w.Ort.X, 5), Klick: i == 0, Halten: i < 3));
        // nach dem kurzen Klick wandert der Zeiger: die Beine gehen weiter zum Ziel, der Blick folgt dem Zeiger
        Assert.True(w.Tun == HeldTun.Geht && w.Lauf.X > 4);
        Assert.True(w.Blick.Y < -0.99f);
    }

    [Fact]
    public void KurzerKlick_KommtAn_HaltenFolgtDemZeiger()
    {
        var w = Welt();
        Lauf(w, 2, i => new(Zeiger: new Vector2(14, 12), Klick: i == 0, Halten: i < 2));
        Assert.True(Vector2.Distance(w.Ort, new(14, 12)) < 0.2f);
        Lauf(w, 2, i => new(Zeiger: new Vector2(14, 12 - MathF.Min(6, i * 0.1f)), Klick: i == 0, Halten: true));
        Assert.True(Vector2.Distance(w.Ort, new(14, 6)) < 0.3f);
    }

    [Fact]
    public void KlickAufGegner_LaeuftHin_UndSchlaegtEinmal_HaltenBesiegt()
    {
        var w = Welt([15, 10]);
        var g = w.Gegner[0];
        var e = Lauf(w, 1.2f, i => new(Zeiger: g.Ort, Gegner: g.Nr, Klick: i == 0, Halten: i < 2));
        Assert.Equal(1, e.Count(x => x.Art == WachtArt.Schlag));
        Assert.Equal(10, Assert.Single(e, x => x.Art == WachtArt.Treffer).Wert);
        e = Lauf(w, 2.5f, i => new(Zeiger: g.Ort, Gegner: w.Finden(g.Nr)?.Nr ?? 0, Klick: i == 0, Halten: true));
        Assert.Single(e, x => x.Art == WachtArt.Zerfallen);
        Assert.Equal(1, w.Besiegt);
        // seine Seele fuellt die Laterne
        Lauf(w, 2, i => new(Zeiger: w.Seelen.Count > 0 ? w.Seelen[0].Ort : w.Ort, Klick: i == 0, Halten: true));
        Assert.Equal(Zahlen.Held.SeelenStart + 1, w.Seelenvorrat);
    }

    [Fact]
    public void Schwert_ImTaktDerZahlen_NieSchneller()
    {
        var w = Welt();
        var schlaege = new List<int>();
        for (var i = 0; i < 300; i++) { w.Schritt(new(Zeiger: new Vector2(12, 10), Halten: true, Schlag: true)); if (w.Ereignisse.Any(x => x.Art == WachtArt.Schlag)) { schlaege.Add(i); } }
        Assert.True(schlaege.Count >= 10);
        Assert.All(schlaege.Zip(schlaege.Skip(1)), p => Assert.True((p.Second - p.First) * WachtWelt.Takt >= Zahlen.Schwert.Alle - 1e-3f));
        Assert.Equal(new Vector2(10, 10), w.Ort);
    }

    [Fact]
    public void Kraefte_KostenSeelen_OhneSeelenGehtNichts()
    {
        var w = Welt([11, 10], [10, 11.2f], [9, 9.5f]);
        var e = Lauf(w, 0.6f, i => new(Zeiger: new Vector2(12, 10), Seelenhieb: i == 0));
        Assert.Equal(2, w.Seelenvorrat);
        // drei auf einmal getroffen; keiner faellt mehr vom ersten Hieb (Nico 28.12.: nicht alles mit einem Schlag)
        Assert.Equal((3, 0), (e.Count(x => x.Art == WachtArt.Treffer), e.Count(x => x.Art == WachtArt.Zerfallen)));
        e = Lauf(w, 0.1f, i => new(Zeiger: new Vector2(12, 10), Eisenhaut: i == 0));
        Assert.Contains(e, x => x.Art == WachtArt.ZuWenigSeelen);
        Assert.Equal((2, 0f), (w.Seelenvorrat, w.Eisen));
    }

    /// <summary>Beliebige, auch entartete Eingaben (Zeiger genau auf dem Helden, Stick in der Mitte, alles zugleich): Ort und Blick bleiben immer gueltig.</summary>
    [Fact]
    public void EntarteteEingaben_NieEineUngueltigeRichtung()
    {
        var z = new Random(7);
        for (var lauf = 0; lauf < 40; lauf++)
        {
            var w = Welt([11, 10], [10, 11.2f], [9, 9.5f]);
            for (var i = 0; i < 400 && w.Lebt; i++)
            {
                Vector2 R() => z.Next(3) switch { 0 => Vector2.Zero, 1 => new(z.Next(-1, 2), z.Next(-1, 2)), _ => new((z.NextSingle() * 2) - 1, (z.NextSingle() * 2) - 1) };
                bool J(int selten) => z.Next(selten) == 0;
                w.Schritt(new WachtEingabe(Gehen: R(), Zeiger: J(2) ? w.Ort + (R() * z.Next(3)) : null, Gegner: J(5) ? z.Next(5) : 0, Klick: J(3), Halten: J(2), Schlag: J(4), Seelenhieb: J(20), Eisenhaut: J(20), Laterne: J(20), Ausweichen: J(10), Richtung: J(3) ? R() : null));
                Assert.True(float.IsFinite(w.Ort.X + w.Ort.Y) && MathF.Abs(w.Blick.Length() - 1) < 1e-3f, $"Lauf {lauf}, Schritt {i}: Ort {w.Ort}, Blick {w.Blick}");
            }
        }
    }

    /// <summary>Nico 28.12.2026: mit vollem Leben heilt die Laterne nicht und kostet auch keine Seelen; fehlt nur ein Punkt, heilt sie genau bis voll.</summary>
    [Fact]
    public void Laterne_HeiltNurWennLebenFehlt_UndNieUeberVoll()
    {
        var w = Welt([11.2f, 10]);
        var e = Lauf(w, 0.1f, i => new(Zeiger: new Vector2(12, 10), Laterne: i == 0));
        Assert.Equal((Zahlen.Held.Leben, Zahlen.Held.SeelenStart), (w.Leben, w.Seelenvorrat));
        Assert.Contains(e, x => x.Art == WachtArt.LebenIstVoll);
        Assert.DoesNotContain(e, x => x.Art is WachtArt.Geheilt or WachtArt.ZuWenigSeelen);
        Lauf(w, 1.4f, _ => new(Zeiger: new Vector2(12, 10)));
        Assert.True(w.Leben < Zahlen.Held.Leben);
        e = Lauf(w, WachtWelt.Takt, _ => new(Zeiger: new Vector2(12, 10), Laterne: true));
        Assert.Equal((Zahlen.Held.Leben, Zahlen.Held.SeelenStart - Zahlen.Laterne.Seelen), (w.Leben, w.Seelenvorrat));
        Assert.Contains(e, x => x.Art == WachtArt.Geheilt);
    }

    [Fact]
    public void Aschling_HoltSichtbarAus_AusweichenRettet_EisenhautHalbiert()
    {
        int Schaden(Func<WachtWelt, int, WachtEingabe> e)
        {
            var w = Welt([11.2f, 10]);
            Lauf(w, 1.4f, i => e(w, i));
            return Zahlen.Held.Leben - w.Leben;
        }
        Assert.Equal(8, Schaden((_, _) => new(Zeiger: new Vector2(12, 10))));
        Assert.Equal(4, Schaden((_, i) => new(Zeiger: new Vector2(12, 10), Eisenhaut: i == 0)));
        var gerollt = false;
        Assert.Equal(0, Schaden((w, _) => { var jetzt = !gerollt && w.Gegner[0] is { Tun: AschlingTun.HoltAus, Zeit: > 0.3f }; gerollt |= jetzt; return new(Zeiger: new Vector2(5, 10), Ausweichen: jetzt); }));
    }

    /// <summary>Kommen viele von einer Seite, umringen sie den Helden, statt uebereinander zu stehen.</summary>
    [Fact]
    public void Aschlinge_UmringenDenHelden_StattSichZuStapeln()
    {
        var w = Welt([14, 9], [14, 10], [14, 11], [15, 9], [15, 10], [15, 11]);
        Lauf(w, 3.5f, _ => default);
        Assert.Equal(6, w.Gegner.Count);
        var winkel = w.Gegner.Select(g => MathF.Atan2(g.Ort.Y - w.Ort.Y, g.Ort.X - w.Ort.X)).Order().ToArray();
        var luecke = winkel.Select((a, i) => i == 0 ? a + MathF.Tau - winkel[^1] : a - winkel[i - 1]).Max();
        Assert.True(luecke < MathF.PI, $"alle auf einer Seite, Luecke {luecke * 180 / MathF.PI:0} Grad");
        Assert.All(w.Gegner.SelectMany(a => w.Gegner.Where(b => b.Nr > a.Nr).Select(b => Vector2.Distance(a.Ort, b.Ort))), d => Assert.True(d > 0.8f, $"zu eng: {d:0.00}"));
    }

    [Fact]
    public void Laterne_Heilt_AuchMittenImSchlag()
    {
        var w = Welt([11.2f, 10]);
        Lauf(w, 1.4f, _ => new(Zeiger: new Vector2(12, 10)));
        var vorher = w.Leben;
        Lauf(w, 0.1f, i => new(Zeiger: new Vector2(5, 10), Schlag: true, Laterne: i == 3));
        Assert.True(vorher < 100 && w.Leben == 100 && w.Seelenvorrat == 1);
    }

    [Fact]
    public void GleicheEingaben_GleichesErgebnis_SeelenUndLebenInGrenzen()
    {
        var raum = WachtRaum.Lesen(Datei("wacht_halle.json"));
        string Runde()
        {
            var w = new WachtWelt(Zahlen, raum, new Gerade(), 7);
            var z = new Random(3);
            var ort = w.Ort;
            for (var i = 0; i < 60 * 90; i++)
            {
                if (i % 40 == 0) { ort = new(z.NextSingle() * raum.Breite, z.NextSingle() * raum.Tiefe); }
                var g = w.Gegner.Count > 0 && i % 80 < 50 ? w.Gegner.MinBy(a => Vector2.DistanceSquared(a.Ort, w.Ort)) : null;
                w.Schritt(new(g?.Ort ?? ort, g?.Nr ?? 0, i % 40 == 0, true, Seelenhieb: i % 300 == 7, Eisenhaut: i % 500 == 9, Laterne: w.Leben < 60, Ausweichen: i % 210 == 3));
                Assert.InRange(w.Seelenvorrat, 0, Zahlen.Held.SeelenGrenze);
                Assert.InRange(w.Leben, 0, Zahlen.Held.Leben);
                Assert.True(raum.Kreise.All(k => Vector2.Distance(k.Ort, w.Ort) > k.Radius), "Der Held steht in etwas Festem");
            }
            return $"{w.Ort} {w.Leben} {w.Seelenvorrat} {w.Besiegt} {w.Gegner.Count}";
        }
        var erste = Runde();
        Assert.Equal(erste, Runde());
    }

    /// <summary>Nico: Tasten auf der Starttafel, in der Pause und unter der Leiste (ARK-26). Darum nennt kein Text eine Taste, alle holen sie aus der echten Belegung.</summary>
    [Fact]
    public void Texte_NennenKeineTasten()
    {
        var texte = JsonSerializer.Deserialize<Dictionary<string, string>>(Datei("wacht_texte.json"))!;
        Assert.All(texte.Values, t => Assert.DoesNotMatch(@"\b(Leertaste|Umschalt|Esc|WASD|[A-Z])\b", t));
    }
}
