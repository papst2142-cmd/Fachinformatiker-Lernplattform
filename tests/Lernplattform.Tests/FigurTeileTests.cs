using System.Security.Cryptography;
using System.Text.Json;
using Lernplattform.GodotTeil;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.62.0 (Weisung P12-861 Schritt E1, Kurzplan B2P-30 mit Nicos Antworten). Abnahmesaetze:
/// <list type="bullet">
/// <item>(1) Je Koerper (Mann, Frau), Kleidung (Alltag, Peasant, Ranger) und Frisur liegt ein fertiges Figurteil (glb) im Godot-Teil,
/// mit Fernfassung; Texturen und Materialien liegen je einmal daneben (glb ohne Bilder), Texturen hoechstens 1 024 Bildpunkte.</item>
/// <item>(2) Die feste Pruefung der Teile (Godot, <c>--figuren-pruefen</c>, Bericht <c>figuren/pruefung.json</c>) ist gruen und passt zu
/// genau diesen Dateien: sichtbare Haut je Figur = Soll (P12-852), unter der Kapuze die Kapuzen-Fassung der Frisur (P12-858),
/// in allen Bewegungen kein Durchstich (P12-855), die Gegenprobe mit roher Frisur ist rot.</item>
/// <item>(3) Aus UAL1 sind nur die Bewegungen des Spiels ausgeliefert (keine Rohdatei, kein Netz); die Fusshoehen-Tabelle
/// (P12-851 a) hat je Koerper und Bewegung jedes Bild.</item>
/// <item>(4) Jede Quelle (UBC, Outfits, UAL1 Source) hat einen Lizenzeintrag mit CC0-Beleg.</item>
/// <item>(5) Wahl ohne freies Modell (B2P-30 F4 = a): Locken -> Lang, Schnurrbart -> Vollbart, Glatze ohne Frisur.</item>
/// </list>
/// </summary>
public class FigurTeileTests
{
    private static string Ordner => Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", FigurTabelle.Ordner);

    private static JsonElement Glb(string datei)
    {
        var b = File.ReadAllBytes(Path.Combine(Ordner, datei));
        Assert.Equal("glTF", System.Text.Encoding.ASCII.GetString(b, 0, 4));
        var laenge = BitConverter.ToInt32(b, 12);
        return JsonDocument.Parse(b.AsMemory(20, laenge)).RootElement.Clone();
    }

    private static JsonElement Bericht() => JsonDocument.Parse(File.ReadAllText(Path.Combine(Ordner, "pruefung.json"))).RootElement.Clone();

    [Fact]
    public void Teile_Vollstaendig_OhneBilder_MitFernfassung()
    {
        foreach (var d in FigurTabelle.Dateien()) { Assert.True(File.Exists(Path.Combine(Ordner, d)), d); }
        foreach (var d in FigurTabelle.Dateien().Where(d => d.EndsWith(".glb", StringComparison.Ordinal) && d != "bewegungen.glb"))
        {
            var j = Glb(d);
            Assert.False(j.TryGetProperty("images", out var bilder) && bilder.GetArrayLength() > 0, d + ": Bilder in der glb");
            var namen = j.GetProperty("nodes").EnumerateArray().Select(n => n.TryGetProperty("name", out var x) ? x.GetString()! : "").ToHashSet();
            var netze = namen.Where(n => n.StartsWith("Haut_", StringComparison.Ordinal) || n.StartsWith("Haar", StringComparison.Ordinal) || n.StartsWith("Eye", StringComparison.Ordinal) || n.Contains("_Alltag_", StringComparison.Ordinal) || n.StartsWith("Male_", StringComparison.Ordinal) || n.StartsWith("Female_", StringComparison.Ordinal)).Where(n => !n.EndsWith("_fern", StringComparison.Ordinal)).ToList();
            Assert.NotEmpty(netze);
            foreach (var n in netze) { Assert.Contains(n + "_fern", namen); }
            // jedes Material hat seine Datei (Name = Datei unter materialien/)
            foreach (var m in j.GetProperty("materials").EnumerateArray())
            {
                Assert.True(File.Exists(Path.Combine(Ordner, "materialien", m.GetProperty("name").GetString() + ".tres")), d + " " + m);
            }
        }
        foreach (var (ko, _) in FigurTabelle.Koerper)
        {
            foreach (var k in FigurTabelle.KleidungenVon(ko)) { Assert.Contains($"Haut_{k}", Glb($"koerper_{ko}.glb").GetProperty("nodes").EnumerateArray().Select(n => n.GetProperty("name").GetString())); }
        }
    }

    [Fact]
    public void Materialien_Texturen_DaUndHoechstens1024()
    {
        var genutzt = new HashSet<string>();
        foreach (var t in Directory.GetFiles(Path.Combine(Ordner, "materialien"), "*.tres"))
        {
            foreach (var z in File.ReadLines(t).Where(z => z.StartsWith("[ext_resource", StringComparison.Ordinal)))
            {
                var pfad = z.Split("path=\"")[1].Split('"')[0];
                Assert.StartsWith("res://figuren/texturen/", pfad);
                var datei = Path.Combine(Ordner, "texturen", pfad["res://figuren/texturen/".Length..]);
                Assert.True(File.Exists(datei), t + " -> " + pfad);
                genutzt.Add(Path.GetFileName(datei));
            }
        }
        foreach (var png in Directory.GetFiles(Path.Combine(Ordner, "texturen"), "*.png"))
        {
            var b = File.ReadAllBytes(png);
            var breite = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
            var hoehe = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
            Assert.True(breite <= FigurTabelle.TexturGroesse && hoehe <= FigurTabelle.TexturGroesse, $"{png}: {breite}x{hoehe}");
            Assert.Contains(Path.GetFileName(png), genutzt);
            // VRAM-Textur mit Mipmaps; Normalen als Normalenkarte (sonst ohne Detail und flimmernd)
            var imp = File.ReadAllText(png + ".import");
            Assert.Contains("compress/mode=2", imp, StringComparison.Ordinal);
            Assert.Contains("mipmaps/generate=true", imp, StringComparison.Ordinal);
            Assert.Contains(png.Contains("normal", StringComparison.OrdinalIgnoreCase) ? "compress/normal_map=1" : "compress/normal_map=2", imp, StringComparison.Ordinal);
            // A 1.65.0 (P12-932 Hautton): die Haut-Texturen (Farbe) mit hoher Guete (BPTC/ASTC); die einfache Kompression (S3TC/ETC2,
            // Blau mit 5 Bit) verschiebt den Median eines Koerperteils um bis zu 1,3 % (gemessen Mann Hals 2,5 % -> 3,8 %, Grenze 3 %)
            var name = Path.GetFileName(png);
            if (name.StartsWith("T_Superhero_", StringComparison.Ordinal) && !name.Contains("Normal", StringComparison.Ordinal) && !name.Contains("Roughness", StringComparison.Ordinal))
            {
                Assert.Contains("compress/high_quality=true", imp, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void Pruefung_Gruen_UndPasstZuDenDateien()
    {
        var r = Bericht();
        // A 1.64.0 (Weisung P12-934): "gruen_mit_liste" nur bis Version 1.65.0 und nur, wenn jede rote Zeile von der Liste gedeckt ist
        var ergebnis = r.GetProperty("ergebnis").GetString();
        Assert.True(ergebnis == "gruen" || (ergebnis == "gruen_mit_liste" && VorListenEnde()), $"Figurpruefung: {ergebnis}");
        Assert.Empty(r.GetProperty("rot_ungedeckt").EnumerateArray());
        var liste = BekanntRot.Laden(ListenPfad);
        var rotZeilen = r.GetProperty("rot").EnumerateArray().Select(x => x.GetString()!).ToList();
        Assert.Empty(BekanntRot.Ungedeckt(rotZeilen, liste));
        var summen = r.GetProperty("dateien");
        foreach (var d in FigurTabelle.Dateien())
        {
            var ist = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(Ordner, d))));
            Assert.True(ist == summen.GetProperty(d).GetString(), $"{d}: Bericht passt nicht zur Datei (Pruefung neu laufen lassen)");
        }
        var figuren = r.GetProperty("figuren").EnumerateArray().ToList();
        Assert.Equal(FigurTabelle.Koerper.Sum(k => FigurTabelle.KleidungenVon(k.Item1).Count()), figuren.Count);
        foreach (var f in figuren)
        {
            var k = f.GetProperty("koerper").GetString()!;
            var kl = f.GetProperty("kleidung").GetString()!;
            var sichtbar = f.GetProperty("sichtbar").EnumerateArray().Select(x => x.GetString()!).ToHashSet();
            Assert.True(sichtbar.SetEquals(FigurSoll.Sichtbar(k, kl)), $"{k} {kl}: {string.Join(",", sichtbar)}");
            Assert.Equal(FigurTabelle.MitKapuze(kl) ? "Haar_kapuze" : "Haar", f.GetProperty("frisur").GetString());
            Assert.True(f.GetProperty("dreiecke_fern").GetInt32() < f.GetProperty("dreiecke_nah").GetInt32() / 2, $"{k} {kl}: Fernfassung");
        }
        var durch = r.GetProperty("durchstich").EnumerateArray().ToList();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            foreach (var (fr, _) in FigurTabelle.Frisuren(k))
            {
                var e = durch.Single(x => x.GetProperty("koerper").GetString() == k && x.GetProperty("frisur").GetString() == fr);
                Assert.True(e.GetProperty("bilder").GetInt32() > 1000, $"{k} {fr}: zu wenig Bilder");
                Assert.Equal(0, e.GetProperty("rot").GetInt32());
            }
        }
        var gegen = r.GetProperty("gegenprobe").EnumerateArray().ToList();
        Assert.Equal(FigurTabelle.Koerper.Length, gegen.Count);
        Assert.All(gegen, g => Assert.True(g.GetProperty("rot").GetInt32() > 0, "Gegenprobe nicht rot: Pruefung waere blind"));
        // A 1.63.0 (P12-902 Punkt 2b): Beine passen zum Tempo bis zum Hoechsttempo, Gegenprobe alte Mischung im Takt rot
        var gang = r.GetProperty("gang").EnumerateArray().ToList();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            var hoechst = gang.Single(x => x.GetProperty("koerper").GetString() == k && x.GetProperty("bewegung").GetString() == "hoechst");
            Assert.Equal(FigurGang.HoechstMs, hoechst.GetProperty("ms").GetSingle(), 2);
            Assert.InRange(hoechst.GetProperty("takt").GetSingle(), 0.7f, 1.35f);
            var alt = gang.Single(x => x.GetProperty("koerper").GetString() == k && x.GetProperty("bewegung").GetString() == "gegenprobe_alt");
            Assert.False(alt.GetProperty("takt").GetSingle() is >= 0.7f and <= 1.35f, k + ": Gegenprobe Gang nicht rot");
        }
        // A 1.63.0 (P12-897/899 Punkt 2): Nacken ohne dunkles Band in jeder Hemd-Kleidung (alle Bewegungen), Gegenprobe ohne Halshaut rot
        var nacken = r.GetProperty("nacken").EnumerateArray().ToList();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            foreach (var kl in FigurTabelle.KleidungenVon(k).Where(x => !FigurTabelle.MitKapuze(x)))
            {
                var e = nacken.Single(x => x.GetProperty("koerper").GetString() == k && x.GetProperty("kleidung").GetString() == kl && !x.TryGetProperty("gegenprobe_ohne_halshaut", out _));
                Assert.True(e.GetProperty("bilder").GetInt32() > 500, $"{k} {kl}: zu wenig Bilder");
                // Pflicht sind die Hemd-Kleidungen der Kleidungswelle (P12-899 "am Hemd"); die alten stehen als Befund im Bericht
                Assert.Equal(FigurTabelle.IstKw(kl), e.GetProperty("pflicht").GetBoolean());
                if (FigurTabelle.IstKw(kl)) { Assert.Equal(0, e.GetProperty("rot").GetInt32()); }
            }
            Assert.Contains(nacken, x => x.GetProperty("koerper").GetString() == k && x.TryGetProperty("gegenprobe_ohne_halshaut", out _) && x.GetProperty("rot").GetInt32() > 0);
        }
        // A 1.64.0 (P12-909/910, Nico 14.12.2026): Haaransatz unter der Kapuze ohne Haarinseln, Hautsplitter und (Zopf) flache Kappe, jede Frisur (ohne
        // Bart) beider Koerper von vorn und schraeg; Gegenproben (Fleck Kappe, Ring Haar) rot
        var haaransatz = r.GetProperty("haaransatz").EnumerateArray().ToList();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            foreach (var (fr, _) in FigurTabelle.Frisuren(k).Where(f => f.Frisur != "bart"))
            {
                // je Blick eine Zeile; dazu bei Mann kurz die Zeile der geraden Haarlinie (P12-923): Abweichung unter der Grenze, Gegenprobe darueber
                foreach (var hl in haaransatz.Where(x => x.GetProperty("koerper").GetString() == k && x.TryGetProperty("frisur", out var f) && f.GetString() == fr && x.TryGetProperty("haarlinie_mm", out _)))
                {
                    Assert.True(hl.GetProperty("haarlinie_mm").GetDouble() <= hl.GetProperty("grenze_mm").GetDouble(), $"{k} {fr}: Haarlinie nicht gerade");
                    Assert.True(hl.GetProperty("gegenprobe_bucht_mm").GetDouble() > hl.GetProperty("grenze_mm").GetDouble(), $"{k} {fr}: Gegenprobe Haarlinie blind");
                }
                var e = haaransatz.Where(x => x.GetProperty("koerper").GetString() == k && x.TryGetProperty("frisur", out var f) && f.GetString() == fr && x.TryGetProperty("blick", out _)).ToList();
                Assert.Equal(3, e.Count);
                foreach (var x in e)
                {
                    Assert.True(x.GetProperty("haut").GetInt32() > 500, $"{k} {fr}: zu wenig Stirn im Raster");
                    // P12-934/935: eine Zeile, deren Rot auf der befristeten Liste steht (bis A 1.65.0, Hoechstwert), prueft der Listen-Teil
                    var schluessel = $"Haaransatz {k} {fr} blick {x.GetProperty("blick").GetInt32()}";
                    if (VorListenEnde() && rotZeilen.Any(z => BekanntRot.Schluessel(z) == schluessel) && BekanntRot.Ungedeckt(rotZeilen.Where(z => BekanntRot.Schluessel(z) == schluessel), liste).Count == 0) { continue; }
                    Assert.Equal(0, x.GetProperty("inseln").GetInt32());
                    Assert.Equal(0, x.GetProperty("splitter").GetInt32());
                    Assert.Equal(0, x.GetProperty("flach").GetInt32());
                    if (fr == "zopf") { Assert.Equal(0, x.GetProperty("kappe").GetInt32()); }
                }
            }
            var g = haaransatz.Single(x => x.GetProperty("koerper").GetString() == k && x.TryGetProperty("gegenprobe", out _));
            Assert.True(g.GetProperty("inseln_fleck").GetInt32() > 0, k + ": Gegenprobe Fleck nicht rot");
            Assert.True(g.GetProperty("splitter_ring").GetInt32() > 0, k + ": Gegenprobe Ring nicht rot");
            Assert.True(g.GetProperty("flach_fleck").GetInt32() > 0, k + ": Gegenprobe flache Kappe nicht rot");
        }
    }

    [Fact]
    public void Bewegungen_NurDieDesSpiels_OhneNetz()
    {
        var j = Glb("bewegungen.glb");
        var namen = j.GetProperty("animations").EnumerateArray().Select(a => a.GetProperty("name").GetString()!).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(FigurTabelle.Bewegungen.Order(StringComparer.Ordinal).ToArray(), namen);
        Assert.False(j.TryGetProperty("meshes", out _), "bewegungen.glb enthaelt Netze");
        Assert.False(j.TryGetProperty("images", out _), "bewegungen.glb enthaelt Bilder");
        Assert.DoesNotContain("Wave", namen);
        Assert.Equal(FigurTabelle.Bewegungen.Length, FigurTabelle.Bewegungen.Distinct().Count());
    }

    [Fact]
    public void Fusshoehe_JedeBewegung_JedesBild()
    {
        var d = FigurFusshoehe.Lesen(File.ReadAllText(Path.Combine(Ordner, "fusshoehe.json")));
        var r = Bericht();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            Assert.InRange(d.Hoehe[k], 1.7f, 1.9f);
            Assert.Equal(FigurTabelle.Bewegungen.Order(StringComparer.Ordinal), d.Fuss[k].Keys.Order(StringComparer.Ordinal));
            // nur heben, hoechstens wenige Zentimeter (Fund B2P-26: 3,7 bis 4,5 cm im Boden)
            Assert.All(d.Fuss[k].Values.SelectMany(x => x), h => Assert.InRange(h, 0f, 0.08f));
            Assert.True(d.Fuss[k]["Walk_Loop"].Max() > 0.01f, k + ": Gehen ohne Hebung");
            foreach (var n in FigurTabelle.Bewegungen.Where(n => FigurTabelle.Vorgaenger(n) is not null))
            {
                Assert.All(d.Fuss[k][n], h => Assert.Equal(d.Fuss[k][FigurTabelle.Vorgaenger(n)!][^1], h, 4));
            }
        }
        Assert.Contains(r.GetProperty("ergebnis").GetString(), (string[])["gruen", "gruen_mit_liste"]);
        Assert.Empty(r.GetProperty("rot_ungedeckt").EnumerateArray());
    }

    [Fact]
    public void Fusshoehe_LueckenMitLetztemWert()
    {
        Assert.Equal([0, 0, 0], FigurFusshoehe.Fuellen([null, null, null], false));
        Assert.Equal([100, 100, 200, 200, 300], FigurFusshoehe.Fuellen([null, 0.01f, 0.02f, null, 0.03f], false));
        // Schleife: Anfang mit dem letzten Wert der Schleife
        Assert.Equal([300, 100, 100, 300], FigurFusshoehe.Fuellen([null, 0.01f, null, 0.03f], true));
        // ohne jeden Messwert: Endwert der Bewegung davor (Robben nach Crawl_Enter)
        Assert.Equal([97, 97], FigurFusshoehe.Fuellen([null, null], true, 0.0097f));
        Assert.Equal("Crawl_Enter", FigurTabelle.Vorgaenger("Crawl_Fwd_Loop"));
        Assert.Equal(0.015f, FigurFusshoehe.Bei([0.01f, 0.02f], 0.5 / FigurTabelle.FussBilderJeS), 5);
    }

    [Fact]
    public void Lizenz_JedeQuelleMitCc0Beleg()
    {
        var hinweise = File.ReadAllText(Path.Combine(Pfade.Wurzel, "THIRD_PARTY_NOTICES.txt"));
        var bestand = File.ReadAllText(Path.Combine(Pfade.Wurzel, "werkzeuge", "lizenzen", "bestandteile.json"));
        foreach (var (id, text) in new[]
                 {
                     ("Grafik Quaternius Universal Base Characters", "Quaternius_UniversalBaseCharacters_CC0.txt"),
                     ("Grafik Quaternius Modular Character Outfits Fantasy", "Quaternius_ModularCharacterOutfitsFantasy_CC0.txt"),
                     ("Grafik Quaternius Universal Animation Library Source", "Quaternius_UniversalAnimationLibrarySource_CC0.txt"),
                 })
        {
            Assert.Contains("- " + id + " (", hinweise, StringComparison.Ordinal);
            Assert.Contains(text, bestand, StringComparison.Ordinal);
            var t = File.ReadAllText(Path.Combine(Pfade.Wurzel, "werkzeuge", "lizenzen", "texte", text));
            Assert.Contains("CC0 1.0 Universal", t, StringComparison.Ordinal);
            Assert.Contains("SHA-256 der ZIP", t, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void WahlOhneModell_NaechstesPassendes()
    {
        Assert.Equal("lang", FigurTabelle.FrisurZu("locken"));
        Assert.Equal("lang", FigurTabelle.FrisurZu("lang"));
        Assert.Equal("kurz", FigurTabelle.FrisurZu("kurz"));
        Assert.Equal("zopf", FigurTabelle.FrisurZu("zopf"));
        Assert.Null(FigurTabelle.FrisurZu("glatze"));
        Assert.True(FigurTabelle.MitBart("schnurrbart"));
        Assert.True(FigurTabelle.MitBart("vollbart"));
        Assert.False(FigurTabelle.MitBart("keiner"));
        // jede Wahl im Aussehen hat eine Zuordnung (keine unbekannte Frisur)
        foreach (var (f, _) in Core.Spiel.Aussehen.WahlFuer("frisur")) { Assert.True(f == "glatze" || FigurTabelle.FrisurZu(f) is not null, f); }
    }

    /// <summary>
    /// A 1.64.0 (Weisung P12-929 Nachtrag: gewaehlte = gezeigte Farbe "fuer Spielfigur und Leute in der Stadt"): Leute (nah und fern)
    /// und Wartende je Koerper mit Haut, Haar und Oberteil gemessen, nichts rot; beide Gegenproben (Licht und Eckfarbe bis A 1.64.0) rot.
    /// </summary>
    [Fact]
    public void Pruefung_FarbeDerLeute_WieGewaehlt_GegenprobenRot()
    {
        var leute = Bericht().GetProperty("leute_farbe").EnumerateArray().ToList();
        foreach (var art in new[] { "leute", "wartend" })
        {
            foreach (var k in new[] { "mann", "frau" })
            {
                foreach (var teil in new[] { "haut", "haar", "oberteil", "fest" })
                {
                    var e = leute.Single(x => !x.TryGetProperty("gegenprobe", out _) && x.GetProperty("art").GetString() == art
                        && x.GetProperty("koerper").GetString() == k && x.GetProperty("teil").GetString() == teil);
                    Assert.True(e.GetProperty("stellen").GetInt32() >= 10, $"{art} {k} {teil}: zu wenig Stellen");
                    Assert.Equal(0, e.GetProperty("rot").GetInt32());
                }
            }
        }
        var g = leute.Single(x => x.TryGetProperty("gegenprobe", out _));
        Assert.True(g.GetProperty("rot_alt").GetInt32() > 0, "Gegenprobe Licht nicht rot");
        Assert.True(g.GetProperty("rot_teiler2").GetInt32() > 0, "Gegenprobe Eckfarbe nicht rot");
    }

    /// <summary>A 1.64.0 (Weisung P12-917 Punkt 6): Hand, Unterarm und Hals im Hautton des Gesichts (Grenze 3 %), Gegenprobe Quelle rot.</summary>
    [Fact]
    public void Pruefung_Hautton_GesichtHalsHaende_GegenprobeRot()
    {
        var ton = Bericht().GetProperty("hautton").EnumerateArray().ToList();
        foreach (var k in new[] { "mann", "frau" })
        {
            var e = ton.Single(x => x.GetProperty("koerper").GetString() == k);
            Assert.True(e.GetProperty("abweichung").GetSingle() <= 0.03f, $"{k}: Hautton weicht ab");
            Assert.True(e.GetProperty("gegenprobe_abweichung").GetSingle() > 0.03f, $"{k}: Gegenprobe nicht rot");
            foreach (var t in new[] { "kopf", "hals", "hand" }) { Assert.True(e.GetProperty("median").TryGetProperty(t, out _), $"{k}: {t} nicht gemessen"); }
        }
    }

    /// <summary>
    /// A 1.64.0 (Weisung P12-918 Punkt 8): zwischen Hand und Buendchen kein Loch (kein Hintergrund, keine Hose), jede Kleidung in allen
    /// Bewegungen; Gegenprobe ohne Unterarm-Haut (Stand bis A 1.63.0) bei Alltag und je Koerper mindestens einer weiteren Kleidung rot.
    /// </summary>
    [Fact]
    public void Pruefung_HandLuecke_KeinLochZwischenHandUndAermel_GegenprobeRot()
    {
        var liste = Bericht().GetProperty("hand_luecke").EnumerateArray().ToList();
        foreach (var k in new[] { "mann", "frau" })
        {
            var je = liste.Where(x => x.GetProperty("koerper").GetString() == k).ToList();
            Assert.True(je.Single(x => x.GetProperty("kleidung").GetString() == "alltag").GetProperty("gegenprobe_rot").GetInt32() > 0, $"{k} alltag: Gegenprobe nicht rot");
            Assert.Contains(je, x => x.GetProperty("kleidung").GetString() != "alltag" && x.GetProperty("gegenprobe_rot").GetInt32() > 0);
        }
        foreach (var e in liste)
        {
            var name = $"{e.GetProperty("koerper").GetString()} {e.GetProperty("kleidung").GetString()}";
            Assert.True(e.GetProperty("bilder").GetInt32() > 0, $"{name}: keine Bilder");
            Assert.True(e.GetProperty("rot").GetInt32() == 0, $"{name}: Loch zwischen Hand und Aermel");
        }
    }

    /// <summary>
    /// A 1.65.0 (Weisung P12-946 Punkt 2): Buendchen ohne Zacke (kein spitzer Stachel am Buendchenrand) bei jeder Kleidung mit langen
    /// Aermeln in allen Bewegungen; Gegenprobe (jede zweite Rand-Ecke 2 cm nach aussen) je Koerper rot.
    /// </summary>
    [Fact]
    public void Pruefung_Buendchen_OhneZacke_GegenprobeRot()
    {
        PruefeZacken(saum: false, "Buendchen");
    }

    /// <summary>
    /// A 1.65.0 (Weisung P12-949 W4/W5: Saum-Stufe am Pullover-Unterrand, Hosen-Spitze durch den Saum): dieselbe Zacken-Messung am Saum
    /// (Rand-Ecken an Rumpf und Oberschenkel bis 25 cm um das Becken) jeder Kleidung in allen Bewegungen; Gegenprobe je Koerper rot.
    /// </summary>
    [Fact]
    public void Pruefung_Saum_OhneZacke_GegenprobeRot()
    {
        PruefeZacken(saum: true, "Saum");
    }

    private static void PruefeZacken(bool saum, string wo)
    {
        var liste = Bericht().GetProperty("buendchen").EnumerateArray()
            .Where(x => (x.TryGetProperty("saum", out var s) && s.GetBoolean()) == saum).ToList();
        foreach (var k in new[] { "mann", "frau" })
        {
            var g = liste.Single(x => x.GetProperty("koerper").GetString() == k && x.TryGetProperty("gegenprobe", out _));
            Assert.True(g.GetProperty("zacke_mm").GetSingle() > 5f, $"{k}: Gegenprobe {wo} nicht rot");
            Assert.Contains(liste, x => x.GetProperty("koerper").GetString() == k && x.TryGetProperty("kleidung", out var kl) && kl.GetString() == "alltag");
            if (!saum) { continue; }
            // A 1.66.0 (P12-983, P12-991, P12-998/1003 Nico: Absenkung b): Pflicht-Gegenproben am Saum je Koerper rot (Spitze verlaengert,
            // Rampe in Ruhe, Absacken nur in einer Bewegung)
            foreach (var art in new[] { "gegenprobe_spitze", "gegenprobe_rampe", "gegenprobe_bewegung" })
            {
                var gp = liste.Single(x => x.GetProperty("koerper").GetString() == k && x.TryGetProperty(art, out _));
                Assert.True(gp.GetProperty("zacke_mm").GetSingle() > 5f, $"{k}: {art} am Saum nicht rot");
            }
        }
        foreach (var e in liste.Where(x => x.TryGetProperty("kleidung", out _)))
        {
            var name = $"{e.GetProperty("koerper").GetString()} {e.GetProperty("kleidung").GetString()}";
            Assert.True(e.GetProperty("bilder").GetInt32() > 0, $"{name}: keine Bilder");
            Assert.True(e.GetProperty("rot").GetInt32() == 0, $"{name}: Zacke am {wo}");
        }
    }

    /// <summary>
    /// A 1.66.0 Teil 15 (Nico-Fund 17.12.2026: Aermel Frau Hosenanzug steht ab, P12-992): kein Aermel steht ab (Median Stoff - Haut je
    /// Armstueck in Ruhe hoechstens 20 mm, nackter Arm aus arm_haut.json); Gegenprobe (Aermel 15 mm weiter) je Koerper rot.
    /// </summary>
    [Fact]
    public void Pruefung_Aermel_StehtNichtAb_GegenprobeRot()
    {
        var liste = Bericht().GetProperty("aermel_weite").EnumerateArray().ToList();
        foreach (var k in new[] { "mann", "frau" })
        {
            var g = liste.Single(x => x.GetProperty("koerper").GetString() == k && x.TryGetProperty("gegenprobe", out _));
            Assert.True(g.GetProperty("median_mm").GetSingle() > 20f, $"{k}: Gegenprobe Aermel steht ab nicht rot");
            Assert.Contains(liste, x => x.GetProperty("koerper").GetString() == k && x.TryGetProperty("stueck", out _));
        }
        foreach (var e in liste.Where(x => x.TryGetProperty("stueck", out _)))
        {
            Assert.True(e.GetProperty("median_mm").GetSingle() <= 20f, $"{e.GetProperty("koerper").GetString()} {e.GetProperty("kleidung").GetString()} {e.GetProperty("stueck").GetString()}: Aermel steht ab");
        }
    }

    private static string ListenPfad => Path.Combine(Ordner, BekanntRot.Datei);

    private static bool VorListenEnde() =>
        new Version(typeof(FigurTeileTests).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .Cast<System.Reflection.AssemblyInformationalVersionAttribute>().First().InformationalVersion.Split('+', '-')[0]) < new Version(BekanntRot.Bis);

    /// <summary>
    /// A 1.64.0 (Weisung P12-934): die Liste "bekannt rot" ist befristet; ab Version 1.66.0 muss sie leer sein (A 1.65.0, Weisung P12-958:
    /// Frist von 1.65.0 auf 1.66.0, gleiche Pruefung).
    /// </summary>
    [Fact]
    public void BekanntRot_AbVersion166_Leer()
    {
        var liste = BekanntRot.Laden(ListenPfad);
        Assert.True(VorListenEnde() || liste.Count == 0, $"Liste bekannt rot hat noch {liste.Count} Eintraege, Version >= {BekanntRot.Bis}");
    }

    /// <summary>Die Liste deckt nur gleiche Art und Figur und nur gleiche oder kleinere Kennzahlen (Gegenproben: groesser, neue Figur).</summary>
    [Fact]
    public void BekanntRot_DecktNurGleichesOderKleineres()
    {
        const string e = "Saum gezackt mann alltag: 2 von 44 Bildern, groesste Zacke 2.8 mm (Male_Alltag_Pullover Jog_Fwd_Loop 0.00 s), Grenze 2.0 mm";
        Assert.True(BekanntRot.Deckt(e, e));
        Assert.True(BekanntRot.Deckt(e, "Saum gezackt mann alltag: 1 von 44 Bildern, groesste Zacke 2.1 mm (Male_Alltag_Pullover Walk_Loop 0.93 s), Grenze 2.0 mm"));
        Assert.False(BekanntRot.Deckt(e, "Saum gezackt mann alltag: 3 von 44 Bildern, groesste Zacke 2.8 mm (Male_Alltag_Pullover Jog_Fwd_Loop 0.00 s), Grenze 2.0 mm"));
        Assert.False(BekanntRot.Deckt(e, "Saum gezackt mann alltag: 2 von 44 Bildern, groesste Zacke 2.9 mm (Male_Alltag_Pullover Jog_Fwd_Loop 0.00 s), Grenze 2.0 mm"));
        Assert.False(BekanntRot.Deckt(e, "Saum gezackt mann hemd: 1 von 44 Bildern, groesste Zacke 2.1 mm (Male_Hemd_Hemd Walk_Loop 0.00 s), Grenze 2.0 mm"));
        Assert.False(BekanntRot.Deckt(e, "Durchblick mann alltag: 2 Loecher in der Kleidung"));
        Assert.Equal([2.0, 2.8, 2.0], BekanntRot.Kennzahlen(e));
        // die Liste selbst: jede Zeile hat Kennzahlen oder ist eine Gegenprobe-Zeile, keine doppelt
        var liste = BekanntRot.Laden(ListenPfad);
        Assert.Equal(liste.Count, liste.Distinct().Count());
        // P12-935 (ersetzt den Ausschluss aus P12-934): jedes heutige Rot darf auf die Liste, aber nur mit Hoechstwert (Kennzahlen)
        Assert.All(liste, x => Assert.True(BekanntRot.Kennzahlen(x).Count > 0, x));
    }
    /// <summary>A 1.65.0 (Weisung P12-954 Punkt 1): die Netz-Pruefung "selbst" wird rot, sobald eine Zahl gegenueber dem abgenommenen
    /// Stand steigt; die Pruefsumme der Stand-Datei deckt jede Aenderung auf (Gegenproben: mehr Stellen, tiefer, neue Bewegung, Datei
    /// von Hand geaendert).</summary>
    [Fact]
    public void SelbstStand_SteigenIstRot_UndPruefsumme()
    {
        var stand = new Dictionary<string, SelbstStand.Wert>(StringComparer.Ordinal)
        {
            [SelbstStand.Schluessel("mann", "alltag", "Idle_Loop")] = new(3, 25),
            [SelbstStand.Schluessel("mann", "alltag", "Walk_Loop")] = new(0, 0),
        };
        Assert.Empty(SelbstStand.Gestiegen(stand, stand));
        Assert.Empty(SelbstStand.Gestiegen(stand, new Dictionary<string, SelbstStand.Wert> { ["mann alltag Idle_Loop"] = new(2, 20) }));
        Assert.Single(SelbstStand.Gestiegen(stand, new Dictionary<string, SelbstStand.Wert> { ["mann alltag Idle_Loop"] = new(4, 25) }));
        Assert.Single(SelbstStand.Gestiegen(stand, new Dictionary<string, SelbstStand.Wert> { ["mann alltag Idle_Loop"] = new(3, 26) }));
        Assert.Single(SelbstStand.Gestiegen(stand, new Dictionary<string, SelbstStand.Wert> { ["mann alltag Jump_Start"] = new(1, 1) }));
        Assert.Equal(25, SelbstStand.Zehntel(0.00251f));
        var pfad = Path.Combine(Path.GetTempPath(), $"selbst_stand_{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(pfad, SelbstStand.Text(stand, "Test"));
            var (geladen, fehler) = SelbstStand.Laden(pfad);
            Assert.Null(fehler);
            Assert.Equal(stand, geladen!);
            File.WriteAllText(pfad, File.ReadAllText(pfad).Replace("[3, 25]", "[9, 25]", StringComparison.Ordinal));
            Assert.NotNull(SelbstStand.Laden(pfad).Fehler);
        }
        finally { File.Delete(pfad); }
        Assert.Equal((null, null), SelbstStand.Laden(pfad));
    }

    /// <summary>A 1.65.0 (P12-954): ab Version 1.65.0 gibt es den abgenommenen Stand (erster sauberer Bau), seine Pruefsumme stimmt und
    /// der Bericht wurde gegen genau diesen Stand gemessen.</summary>
    [Fact]
    public void SelbstStand_AbVersion165_DaUndPasstZumBericht()
    {
        if (VorListenEnde()) { return; }
        var pfad = Path.Combine(Ordner, SelbstStand.Datei);
        Assert.True(File.Exists(pfad), $"{SelbstStand.Datei} fehlt (abgenommener Stand der Pruefung selbst, P12-954)");
        var (stand, fehler) = SelbstStand.Laden(pfad);
        Assert.Null(fehler);
        var selbst = Bericht().GetProperty("selbst").EnumerateArray().Single(x => x.TryGetProperty("stand", out _));
        Assert.Equal(SelbstStand.Pruefsumme(stand!), selbst.GetProperty("stand").GetString());
        foreach (var b in selbst.GetProperty("bewegungen").EnumerateObject())
        {
            var w = b.Value.EnumerateArray().Select(x => x.GetInt32()).ToArray();
            var s = stand!.TryGetValue(b.Name, out var sw) ? sw : new SelbstStand.Wert(0, 0);
            Assert.True(w[0] <= s.Stellen && w[1] <= s.TiefeZehntelMm, $"{b.Name}: Selbstueberlappung gestiegen");
        }
    }
}
