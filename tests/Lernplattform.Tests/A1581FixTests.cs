using System.Numerics;
using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.58.1 (Weisung P12-814 Punkt 1 und 2, P12-815; Sammelliste 577 und 575). Abnahmesaetze:
/// <list type="bullet">
/// <item>(1) Der Godot-Bericht nennt die CPU-Zeit des Zeichnens „CPU Zeichnen“ und die echte Spiel-Logik in einer eigenen Spalte
/// „Logik“; der Messschalter „Bedienelemente aus“ steht mit seinen Zeiten im Bericht.</item>
/// <item>(2) Das Licht wird beim Gehen nur gesetzt, wenn sich ein Wert sichtbar aendert (halber Farbschritt).</item>
/// <item>(3) Die Bedienelemente werden nur neu gelegt, wenn sich etwas aendert, das sie zeigen; nie veraltet (Gegenproben).</item>
/// <item>(4) Die Kamera der Ich-Sicht ist nie in einem Fahrzeug: liegt ihr Auge in einem Zugwagen oder Auto, zeigt das Bild die Sicht
/// hinter der Figur; die Spielregeln (Anteil der Ich-Sicht) bleiben gleich. Gegenprobe ohne Schutz: das Auge laege im Fahrzeug.</item>
/// </list>
/// </summary>
public sealed class A1581FixTests
{
    // ---------------- (1) Bericht: Spalten und Messschalter ----------------

    [Fact]
    public void BildLog_LogikUndCpuZeichnenGetrennt_MitMessschalter()
    {
        var log = new GodotBildLog();
        var t = 0.0;
        for (var i = 0; i < 700; i++)
        {
            t += 16.7 / 1000;
            // Logik 2 ms, CPU Zeichnen 9 ms: beide Spalten mit ihrem eigenen Wert
            log.Aufnehmen(t, 16.7, 2, 9, -1, 0, 0, 0, 1000, 16.7);
            if (i == 100)
            {
                log.MessSchalter(true, t);
            }
            if (i == 400)
            {
                log.MessSchalter(false, t);
            }
        }
        var text = log.Text();
        Assert.Contains(GodotBildLog.SpaltenText, text, StringComparison.Ordinal);
        var zeile = text.Split('\n').First(z => z.Contains(" Bilder, ", StringComparison.Ordinal));
        Assert.Contains("Logik 2", zeile, StringComparison.Ordinal);
        Assert.Contains(GodotBildLog.CpuZeichnen + " 9", zeile, StringComparison.Ordinal);
        Assert.DoesNotContain(", Zeichnen ", zeile, StringComparison.Ordinal);
        Assert.Contains("Messschalter „Bedienelemente aus“ (nur Messung): 00:00:01 bis 00:00:06", text, StringComparison.Ordinal);
        // Gegenprobe: ohne Schalter keine Zeile; die App behaelt „Zeichnen“
        Assert.Null(new GodotBildLog().MessSchalterZeile());
        Assert.Equal("Zeichnen", new BildZeiten().ZeichnenName);
        var b = new BildZeiten.Bild(1, 16.7, 1, 0, 8, 0, 0, 0, 0, 0, false);
        Assert.Equal("Zeichnen", BildZeiten.Teil(b));
        Assert.Equal(GodotBildLog.CpuZeichnen, BildZeiten.Teil(b, GodotBildLog.CpuZeichnen));
    }

    [Fact]
    public void BildLog_MessschalterBisEnde()
    {
        var log = new GodotBildLog();
        log.MessSchalter(true, 3661);
        Assert.Equal("Messschalter „Bedienelemente aus“ (nur Messung): 01:01:01 bis Ende", log.MessSchalterZeile());
        log.MessSchalter(false, 3700);
        log.MessSchalter(false, 3800);
        Assert.Equal("Messschalter „Bedienelemente aus“ (nur Messung): 01:01:01 bis 01:01:40", log.MessSchalterZeile());
    }

    // ---------------- (2) Licht nur bei sichtbarer Aenderung ----------------

    [Fact]
    public void Licht_NurSichtbareAenderungZaehlt()
    {
        var a = new Tageslicht.Licht(0.8f, new Vector3(1f, 0.9f, 0.8f), 0.1f, new Vector3(0.5f, 0.6f, 0.7f));
        Assert.False(LichtUhr.Sichtbar(a, a));
        var klein = LichtUhr.SichtbarAb / 2;
        // jeder der acht Werte einzeln: unter der Schwelle unsichtbar, ab ihr sichtbar (Gegenprobe)
        Func<float, Tageslicht.Licht>[] aendern =
        [
            d => a with { Hell = a.Hell + d },
            d => a with { Nacht = a.Nacht + d },
            d => a with { Ton = a.Ton + new Vector3(d, 0, 0) },
            d => a with { Ton = a.Ton + new Vector3(0, d, 0) },
            d => a with { Ton = a.Ton + new Vector3(0, 0, d) },
            d => a with { Himmel = a.Himmel + new Vector3(d, 0, 0) },
            d => a with { Himmel = a.Himmel + new Vector3(0, d, 0) },
            d => a with { Himmel = a.Himmel + new Vector3(0, 0, -d) },
        ];
        foreach (var f in aendern)
        {
            Assert.False(LichtUhr.Sichtbar(a, f(klein)));
            Assert.True(LichtUhr.Sichtbar(a, f(LichtUhr.SichtbarAb * 1.01f)));
        }
        // ein halber Farbschritt
        Assert.Equal(1f / 512, LichtUhr.SichtbarAb);
    }

    // ---------------- (3) Bedienelemente nur bei Aenderung ----------------

    private static HudStand.Rahmen Rahmen(float breite = 960) =>
        new(breite, 600, 1.5f, false, true, false, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120, false);

    [Fact]
    public void Hud_NurBeiAenderungNeu_NieVeraltet()
    {
        var s = SpielHaltungBedienungTests.ZuHause(SpielHaltungBedienungTests.NeuesSpiel());
        var innen = s.Innen!;
        s.Ansehen(innen, innen.StartX, innen.StartZ, 0f);
        var hud = new SpielHud(SpielHud.Optionen.Lesen(JsonNode.Parse("{}")!.AsObject()), daumen: true);
        var stand = new HudStand();
        Assert.True(stand.Geaendert(s, hud, Rahmen()));
        // gleiches Bild: nichts neu (100 Bilder, kein einziges Mal)
        for (var i = 0; i < 100; i++)
        {
            Assert.False(stand.Geaendert(s, hud, Rahmen()));
        }
        Assert.Equal(1, stand.Neu);
        // Gegenproben: Groesse des Fensters, Figur drinnen an anderer Stelle (Handlung „Zur Stadt“ haengt daran), Vergessen
        Assert.True(stand.Geaendert(s, hud, Rahmen(1280)));
        Assert.False(stand.Geaendert(s, hud, Rahmen(1280)));
        s.Ansehen(innen, innen.StartX + 0.5f, innen.StartZ, 0f);
        Assert.True(stand.Geaendert(s, hud, Rahmen(1280)));
        stand.Vergessen();
        Assert.True(stand.Geaendert(s, hud, Rahmen(1280)));
        Assert.Equal(4, stand.Neu);
        // Kopfzeile: gleich = nicht neu, andere Bildrate = neu
        Assert.True(stand.KopfGeaendert(s, 60, 20, true, false));
        Assert.False(stand.KopfGeaendert(s, 60, 20, true, false));
        Assert.True(stand.KopfGeaendert(s, 59, 20, true, false));
        Assert.True(stand.KopfGeaendert(s, 59, 20, true, true));
    }

    [Fact]
    public void Hud_Hinweis_OhneAenderungDasselbeBild()
    {
        var s = SpielHaltungBedienungTests.ZuHause(SpielHaltungBedienungTests.NeuesSpiel());
        var hud = new SpielHud(SpielHud.Optionen.Vorgabe, daumen: true);
        hud.HinweisTakt(s, TimeSpan.FromSeconds(1));
        var a = hud.Hinweis;
        Assert.Same(a, hud.Hinweis);
        // Gegenprobe: neuer Text oder neue Stufe gibt ein neues Bild mit dem neuen Inhalt
        var vorher = (hud.HinweisStufe, hud.HinweisText);
        for (var t = 2; t < 40 && (hud.HinweisStufe, hud.HinweisText) == vorher; t++)
        {
            hud.HinweisTakt(s, TimeSpan.FromSeconds(t));
        }
        if ((hud.HinweisStufe, hud.HinweisText) != vorher)
        {
            Assert.NotSame(a, hud.Hinweis);
            Assert.Equal(hud.HinweisStufe, hud.Hinweis.Stufe);
        }
    }

    // ---------------- (4) Kamera nie im Fahrzeug ----------------

    /// <summary>Auge der Ich-Sicht wie <see cref="IchSicht.Auge"/> draussen (stehend, Blick <paramref name="grad"/>).</summary>
    private static Vector3 Auge(StadtSzene szene, float x, float z, float grad)
    {
        var r = grad * MathF.PI / 180f;
        var vor = new Vector3(MathF.Sin(r), 0f, MathF.Cos(r)) * IchSicht.AugeVor;
        var boden = MathF.Max(StadtSzene.Hoehe.Figur, szene.BodenHoehe(x, z));
        return new Vector3(x, boden + (Figur.StadtHoehe * IchSicht.AugeAnteil), z) + (vor * Figur.StadtHoehe);
    }

    private static Kamera IchKamera(Vector3 auge, float x, float z, float drehung) =>
        new(x, z, 7f) { IchAnteil = 1f, IchZiel = 1f, IchAuge = auge, Drehung = drehung };

    /// <summary>
    /// Messpunkte wie P3-10: die Figur auf allen begehbaren Punkten im Umkreis 3 um den Bahnuebergang (32, 17) (Raster 0,1), der Zug
    /// an allen Stellen seiner Durchfahrt (alle 0,25 s), Blick in 8 Richtungen. Mit Schutz liegt das Auge des Bilds nie in einem Wagen;
    /// ohne Schutz (Gegenprobe) laege es in weit ueber tausend Faellen darin.
    /// </summary>
    [Fact]
    public void Zug_AugeNieImWagen_GegenprobeOhneSchutz()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var bahn = szene.Zug!;
        var kaesten = bahn.Wagen.Select(w => new FahrzeugKasten(w.Min, w.Max)).ToArray();
        // der Kasten des Godot-Teils (aus den Netzen) umschliesst den der App (aus dem Modell)
        var netze = szene.ZugNetze();
        for (var k = 0; k < kaesten.Length; k++)
        {
            var n = FahrzeugKasten.Von(netze[k]);
            Assert.True(n.Min.X <= kaesten[k].Min.X + 1e-4f && n.Max.X >= kaesten[k].Max.X - 1e-4f && n.Min.Z <= kaesten[k].Min.Z + 1e-4f
                && n.Max.Z >= kaesten[k].Max.Z - 1e-4f && n.Max.Y >= kaesten[k].Max.Y - 1e-4f, $"Wagen {k}: {n} / {kaesten[k]}");
        }
        var punkte = new List<(float X, float Z)>();
        for (var x = 29f; x <= 35.001f; x += 0.1f)
        {
            for (var z = 14f; z <= 20.001f; z += 0.1f)
            {
                if ((x - 32) * (x - 32) + ((z - 17) * (z - 17)) <= 9 && szene.Laufraster.KannStehen(x, z))
                {
                    punkte.Add((x, z));
                }
            }
        }
        Assert.True(punkte.Count > 1000, "Punkte: " + punkte.Count);
        var lagen = new Matrix4x4[bahn.Wagen.Count];
        var (faelle, ohneSchutzDrin, mitSchutzDrin, stellen) = (0, 0, 0, 0);
        var getroffen = new HashSet<(float, float)>();
        for (var t = 0.0; t < 400; t += 0.25)
        {
            if (bahn.Durchzug(t) is not { } vorne)
            {
                continue;
            }
            bahn.Lagen(szene, vorne, lagen);
            if (!lagen.Any(l => Vector2.Distance(new Vector2(l.M41, l.M43), new Vector2(32, 17)) < 12))
            {
                continue;
            }
            stellen++;
            foreach (var (x, z) in punkte)
            {
                for (var grad = 0f; grad < 360f; grad += 45f)
                {
                    var k = IchKamera(Auge(szene, x, z, grad), x, z, IchSicht.DrehungZu(grad));
                    var drin = Drin(kaesten, lagen, k.AugeIch);
                    // Regel wie Haupt.KameraSchutz / StadtFlaeche.IchSchutzRechnen
                    if (drin)
                    {
                        faelle++;
                        getroffen.Add((x, z));
                        ohneSchutzDrin += Drin(kaesten, lagen, k.Auge) ? 1 : 0;
                    }
                    k.IchGesperrt = drin;
                    mitSchutzDrin += Drin(kaesten, lagen, k.Auge) ? 1 : 0;
                    // Spielregeln: Anteil und „ganz in der Ich-Sicht“ bleiben
                    Assert.Equal(1f, k.IchAnteil);
                    Assert.True(k.Ich);
                }
            }
        }
        Assert.True(stellen > 20, "Stellen des Zugs: " + stellen);
        Assert.True(faelle > 1000, $"Faelle: {faelle} an {getroffen.Count} Punkten");
        Assert.Equal(faelle, ohneSchutzDrin);
        Assert.Equal(0, mitSchutzDrin);
    }

    private static bool Drin(FahrzeugKasten[] kaesten, Matrix4x4[] lagen, Vector3 p)
    {
        for (var i = 0; i < kaesten.Length; i++)
        {
            if (kaesten[i].Drin(p, lagen[i]))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Auto seitlich: tritt die Figur neben ein fahrendes Auto, liegt das Auge darin; mit Schutz zeigt das Bild die Sicht dahinter.</summary>
    [Fact]
    public void Auto_Seitlich_AugeNieImAuto()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var grafik = SpielGrafikTests.Bibliothek.Value;
        var verkehr = FestVerkehr.VerkehrFuer(szene, FestVerkehr.Satz.Autos);
        var modelle = verkehr.Autos.Select(a => a.Modell).Distinct().ToList();
        Assert.NotEmpty(modelle);
        foreach (var modell in modelle)
        {
            var am = grafik.Modell(Fahrzeugmodelle.Zeichnen(modell))!;
            var kasten = new FahrzeugKasten(am.Min, am.Max);
            // Godot-Teil: Kasten aus dem Netz der Zeichnung (gleiche Ecken)
            var netz = FahrzeugKasten.Von(FestVerkehr.AutoNetz(grafik, modell, false));
            Assert.True(Vector3.Distance(netz.Min, kasten.Min) < 1e-3f && Vector3.Distance(netz.Max, kasten.Max) < 1e-3f, modell);
            var anker = new Vector3((am.Min.X + am.Max.X) / 2, am.Min.Y, (am.Min.Z + am.Max.Z) / 2);
            var ort = new Vector2(20, 30);
            var lage = StadtSzene.Lage(am, anker, new Vector3(StadtSzene.Meter * 1.1f), new Vector3(ort.X, StadtSzene.Hoehe.Strasse, ort.Y), new Vector2(1, 0));
            var (drin, daneben) = (0, 0);
            // die Figur kommt von der Seite (quer zur Fahrtrichtung) an das Auto heran und steht darin
            for (var quer = -1.5f; quer <= 1.5f; quer += 0.05f)
            {
                var (x, z) = (ort.X, ort.Y + quer);
                var auge = new Vector3(x, StadtSzene.Hoehe.Strasse + (Figur.StadtHoehe * IchSicht.AugeAnteil), z);
                var k = IchKamera(auge, x, z, 0f);
                var imAuto = kasten.Drin(k.AugeIch, lage);
                (drin, daneben) = imAuto ? (drin + 1, daneben) : (drin, daneben + 1);
                k.IchGesperrt = imAuto;
                Assert.False(kasten.Drin(k.Auge, lage), $"{modell} quer {quer}");
                // Gegenprobe ohne Schutz: das Auge laege im Auto
                k.IchGesperrt = false;
                Assert.Equal(imAuto, kasten.Drin(k.Auge, lage));
            }
            Assert.True(drin > 0 && daneben > 0, $"{modell}: drin {drin}, daneben {daneben}");
        }
    }

    [Fact]
    public void Kasten_LeerUndUnsichtbar()
    {
        Assert.False(FahrzeugKasten.Leer.Drin(Vector3.Zero, Matrix4x4.Identity));
        var k = new FahrzeugKasten(new Vector3(-1), new Vector3(1));
        Assert.True(k.Drin(Vector3.Zero, Matrix4x4.Identity));
        // auf einen Punkt verkleinerte Lage (unsichtbares Fahrzeug): nie drin
        Assert.False(k.Drin(new Vector3(0, -1000, 0), Matrix4x4.CreateScale(0) * Matrix4x4.CreateTranslation(0, -1000, 0)));
        // Zugabe Rand: knapp ausserhalb noch drin, weiter weg nicht
        Assert.True(k.Drin(new Vector3(1 + (FahrzeugKasten.Rand / 2), 0, 0), Matrix4x4.Identity));
        Assert.False(k.Drin(new Vector3(1 + (FahrzeugKasten.Rand * 2), 0, 0), Matrix4x4.Identity));
        // skaliertes Modell: Rand in Welt-Einheiten
        var gross = Matrix4x4.CreateScale(10);
        Assert.True(k.Drin(new Vector3(10 + (FahrzeugKasten.Rand / 2), 0, 0), gross));
        Assert.False(k.Drin(new Vector3(10 + (FahrzeugKasten.Rand * 2), 0, 0), gross));
    }

    [Fact]
    public void Kamera_Gesperrt_ZeigtSichtHinterDerFigur()
    {
        var k = IchKamera(new Vector3(5, 0.3f, 5), 5, 5, 30f);
        var normal = new Kamera(5, 5, 7f) { Drehung = 30f };
        Assert.NotEqual(normal.Auge, k.Auge);
        k.IchGesperrt = true;
        Assert.Equal(normal.Auge, k.Auge);
        Assert.Equal(normal.Sicht, k.Sicht);
        Assert.Equal(normal.Nah, k.Nah);
        Assert.Equal(0f, k.IchAnteilBild);
        Assert.Equal(1f, k.IchAnteil);
        Assert.NotEqual(k.Auge, k.AugeIch);
        // Zwischenbild-Kopie nimmt die Sperre mit
        var kopie = new Kamera(0, 0, 10);
        kopie.ZustandVon(k);
        Assert.True(kopie.IchGesperrt);
        k.IchGesperrt = false;
        Assert.Equal(k.AugeIch, k.Auge);
    }
}
