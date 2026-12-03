using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Spiel;

namespace Lernplattform.Messung;

/// <summary>
/// Welle Grafik G3a (A 1.46.0 / S 0.75.0, Weisung P12-578, Abnahmesaetze P12-350 V1 bis V4): Verdeckung im Start-Test des
/// Spiels und des Werkzeugs (<see cref="VerdeckungPruefenAsync"/>, beide mit derselben Flaeche).
/// <list type="number">
/// <item>Suche ohne Grafikkarte: an jeder 4. Stelle der Stadt normale Kamera (Abstand 8, Neigung 35/52/70, vier Drehungen),
/// im Spiel dazu die Ich-Sicht (vier Drehungen, ausserhalb der Haeuser); gezaehlt mit und ohne Verdeckung (nur Info, die
/// Grenzen zaehlen ohne). Mit Verdeckung darf nie mehr gezaehlt werden als ohne.</item>
/// <item>V1 Bild gleich: die Blicke mit dem groessten Gewinn werden gezeichnet und Bildpunkt fuer Bildpunkt verglichen: mit,
/// ohne, wieder mit (das zweite „mit“ prueft, dass die Szene still steht). Im Spiel bei Mittel auch nachts.</item>
/// <item>V3 Zaehlung: jedes gezeichnete Bild mit Verdeckung = Zaehlung mit demselben Tiefenbild; ohne = wie bisher.</item>
/// <item>Gegenprobe: mit zu grossen Verdeckern findet derselbe Vergleich Unterschiede (sonst waere er blind).</item>
/// <item>V4 Rechenzeit je Bild (Median, 95 %, hoechstens), Grenze 0,5 ms im Median.</item>
/// </list>
/// </summary>
public static partial class AutoMessung
{
    /// <summary>So viele Blicke je Art (normal, Ich) werden je Stufe gezeichnet und verglichen.</summary>
    private const int VerdeckungBlicke = 8;

    /// <summary>In Mittel so viele Blicke je Art (die Stufe, die fast alle Geraete nutzen).</summary>
    public const int VerdeckungBlickeMittel = 40;

    /// <summary>Abnahmesatz V4 (Kurzplan P12-350, Weisung P12-578 Punkt 3): Rechenzeit der Verdeckung je Bild hoechstens 0,5 ms.</summary>
    public const double VerdeckungMsHoechstens = 0.5;

    private sealed record VerdeckungBlick(bool Ich, float X, float Z, float Neigung, float Drehung, long Gespart);

    /// <summary>Spiel: Verdeckung in der Stufe <paramref name="stufe"/> mit einem frischen Spiel in Stadt 1.</summary>
    private static async Task<int> VerdeckungAsync(SpielSeite seite, Grafikstufe stufe)
    {
        var name = "Spiel: Verdeckung " + GrafikTexte.Name(stufe);
        if (seite.Spiel is not { } vorher || !seite.Flaeche.GlBereit || seite.Flaeche.AktuelleKamera is null)
        {
            Messwerte.Notiere(name + ": nicht gemessen (ohne 3D)");
            return 0;
        }
        var mittel = stufe == Grafikstufe.Mittel;
        try
        {
            var spiel = Frisch(seite);
            await seite.Flaeche.NaechstesBildAsync();
            var fehler = await VerdeckungPruefenAsync(seite.Flaeche, spiel, Grafikstufen.Werte(stufe), name, ich: true, nacht: mittel,
                gegenprobe: mittel, zeiten: mittel, je: mittel ? VerdeckungBlickeMittel : VerdeckungBlicke);
            foreach (var f in fehler)
            {
                Messwerte.Notiere("  FEHLER: " + f);
            }
            return fehler.Count;
        }
        finally
        {
            seite.SpielSetzen(vorher);
            await seite.Flaeche.NaechstesBildAsync();
        }
    }

    /// <summary>
    /// Gemeinsame Pruefung fuer Spiel und Werkzeug an der Flaeche <paramref name="fl"/> mit dem Spiel <paramref name="spiel"/> (die
    /// Figur wird umgestellt, die Kamera nachher wie vorher): Info-Zeilen nach <see cref="Messwerte"/>, zurueck kommen die Funde
    /// (Text ohne „FEHLER“). <paramref name="ich"/> = auch die Ich-Sicht, <paramref name="nacht"/> = einige Blicke auch nachts,
    /// <paramref name="gegenprobe"/> = Gegenprobe mit zu grossen Verdeckern, <paramref name="zeiten"/> = Rechenzeit (V4).
    /// </summary>
    public static async Task<List<string>> VerdeckungPruefenAsync(StadtFlaeche fl, StadtSpiel spiel, Grafikwerte werte, string name, bool ich,
        bool nacht, bool gegenprobe, bool zeiten, int je)
    {
        var inv = CultureInfo.InvariantCulture;
        var fehler = new List<string>();
        if (Verdeckung.AusGrund is { } grund)
        {
            Messwerte.Notiere(name + ": aus (" + grund + "), nicht gemessen");
            return fehler;
        }
        if (fl.AktuelleKamera is not { } kam0)
        {
            Messwerte.Notiere(name + ": nicht gemessen (keine Kamera)");
            return fehler;
        }
        var uhrVorher = Tageslicht.FesteUhr;
        var autoVorher = StadtFlaeche.AutoSchritt;
        var (kx, kz, kab, kneig, kdreh) = (kam0.ZielX, kam0.ZielZ, kam0.Abstand, kam0.Neigung, kam0.Drehung);
        var (fx, fz) = (spiel.FigurX, spiel.FigurZ);
        try
        {
            Tageslicht.FesteUhr = 720;
            StadtFlaeche.AutoSchritt = 1e-9;
            await fl.NaechstesBildAsync();
            for (var n = 0; n < 500 && !fl.VerdeckungBereit; n++)
            {
                await Task.Delay(20);
                await fl.NaechstesBildAsync();
            }
            var szene = spiel.Szene;
            var zaehlung = new Core.Stadtbau.StadtbauGrenzen.Draussen(szene, szene.Vorbereiten());
            var tb = new Tiefenbild();
            var (breite, hoehe) = fl.LetzteBildgroesse;

            // 1. Suche ohne Grafikkarte
            var blicke = new List<VerdeckungBlick>();
            var gezaehlt = 0;
            long summeOhne = 0, summeMit = 0;
            var durch = new HashSet<StadtHaus>();
            for (var x = 2f; x < szene.Breite; x += 4f)
            {
                for (var z = 2f; z < szene.Tiefe; z += 4f)
                {
                    var frei = !szene.Haeuser.Any(h => h.Drin(new Vector2(x, z), 0.1f));
                    foreach (var dreh in (float[])[0f, 90f, 180f, 270f])
                    {
                        foreach (var neig in (float[])[SpielKamera.NeigungMin, SpielKamera.NeigungStart, SpielKamera.NeigungMax, float.NaN])
                        {
                            var mitIch = float.IsNaN(neig);
                            if (mitIch && (!ich || !frei))
                            {
                                continue;
                            }
                            var k = SpielKamera.Draussen(x, z, szene.Breite, szene.Tiefe);
                            using var messFrei = k.MessungFrei();
                            k.Drehung = dreh;
                            durch.Clear();
                            if (mitIch)
                            {
                                k.IchAuge = new Vector3(x, MathF.Max(StadtSzene.Hoehe.Figur, szene.BodenHoehe(x, z)) + (Figur.StadtHoehe * IchSicht.AugeAnteil), z);
                                k.IchNeigung = SpielKamera.IchNeigungStart;
                                k.IchAnteil = 1f;
                            }
                            else
                            {
                                k.Neigung = neig;
                                k.Zoomen(k.Abstand / SpielKamera.Abstand);
                                k.Setzen(x, z);
                                szene.Verdeckt(k.Auge, x, z, Figur.StadtHoehe, durch);
                            }
                            var sp = k.Sicht * k.Projektion(breite, hoehe);
                            var ab = mitIch ? 0f : k.Abstand;
                            var ohne = zaehlung.BildJe(sp, ab, [werte])[0];
                            var mit = zaehlung.BildJe(sp, ab, [werte], tiefe: zaehlung.Tiefe(sp, k.Auge, durch, tb))[0];
                            gezaehlt++;
                            summeOhne += ohne.Dreiecke;
                            summeMit += mit.Dreiecke;
                            if (mit.Aufrufe > ohne.Aufrufe || mit.Dreiecke > ohne.Dreiecke)
                            {
                                fehler.Add(string.Create(inv, $"{name}: mit Verdeckung teurer als ohne ({mit.Dreiecke}/{mit.Aufrufe} statt {ohne.Dreiecke}/{ohne.Aufrufe}) bei {x}/{z}"));
                            }
                            if (ohne.Dreiecke > mit.Dreiecke)
                            {
                                blicke.Add(new VerdeckungBlick(mitIch, x, z, mitIch ? SpielKamera.IchNeigungStart : neig, dreh, ohne.Dreiecke - mit.Dreiecke));
                            }
                        }
                    }
                }
            }
            Messwerte.Notiere(string.Create(inv,
                $"{name} Suche ohne Grafikkarte (nur Info, Grenzen zaehlen ohne): {gezaehlt} Blicke, mit Verdeckung {blicke.Count}, im Mittel {(summeOhne == 0 ? 0 : 100.0 * (summeOhne - summeMit) / summeOhne):0.00} % weniger Dreiecke"));

            // 2. die besten Blicke zeichnen und vergleichen
            var auswahl = blicke.Where(b => !b.Ich).OrderByDescending(b => b.Gespart).Take(je)
                .Concat(blicke.Where(b => b.Ich).OrderByDescending(b => b.Gespart).Take(je)).ToList();
            var verglichen = 0;
            var ungleich = new List<string>();
            var zaehlFehler = new List<string>();
            var unruhig = new List<string>();
            var mitTiefe = new List<VerdeckungBlick>();
            var nichtGeladen = 0;
            long gespartGezeichnet = 0;
            async Task Setzen(VerdeckungBlick b)
            {
                spiel.HinstellenFuerTests(b.X, b.Z);
                var k = fl.AktuelleKamera!;
                k.IchZiel = b.Ich ? 1f : 0f;
                k.IchAnteil = b.Ich ? 1f : 0f;
                k.Drehung = b.Drehung;
                if (b.Ich)
                {
                    k.IchNeigung = b.Neigung;
                }
                else
                {
                    k.Neigung = b.Neigung;
                    k.Zoomen(k.Abstand / SpielKamera.Abstand);
                }
                k.Setzen(b.X, b.Z);
                await fl.NaechstesBildAsync();
                await fl.NaechstesBildAsync();
            }
            string Wo(VerdeckungBlick b, string zeit) =>
                string.Create(inv, $"{(b.Ich ? "Ich-Sicht" : "Kamera")} bei {b.X:F0}/{b.Z:F0}, Neigung {b.Neigung:F0}, Drehung {b.Drehung:F0}, {zeit}");
            async Task Vergleichen(VerdeckungBlick b, string zeit)
            {
                using var messFrei = fl.AktuelleKamera!.MessungFrei();
                await Setzen(b);
                var mit = await fl.BildLesenAsync();
                var mitAn = fl.LetzteVerdeckungAn;
                var mitGrund = fl.LetzteVerdeckungGrund;
                var auge = fl.LetztesAuge;
                var spJetzt = fl.LetzteSichtProj;
                var durchJetzt = new HashSet<StadtHaus>(fl.LetzteDurchsichtig);
                var (d, a, vd, va) = (fl.LetzteStadtDreiecke, fl.LetzteStadtAufrufe, fl.LetzteVerdecktDreiecke, fl.LetzteVerdecktAufrufe);
                if (fl.InstancingDa)
                {
                    // V3: gezaehlt mit demselben Tiefenbild = gezeichnet; ohne = wie bisher
                    var sp = fl.LetzteSichtProj;
                    var zOhne = zaehlung.BildJe(sp, fl.LetzterAbstand, [werte])[0];
                    var zMit = zaehlung.BildJe(sp, fl.LetzterAbstand, [werte], tiefe: zaehlung.Tiefe(sp, fl.LetztesAuge, new HashSet<StadtHaus>(fl.LetzteDurchsichtig), tb))[0];
                    if (zOhne != (d, a) || zMit != (d - vd, a - va))
                    {
                        zaehlFehler.Add(string.Create(inv, $"{Wo(b, zeit)}: gezeichnet {d}/{a}, davon verdeckt {vd}/{va}; gezaehlt ohne {zOhne.Dreiecke}/{zOhne.Aufrufe}, mit {zMit.Dreiecke}/{zMit.Aufrufe}"));
                    }
                }
                fl.VerdeckungAusFuerMessung = true;
                var ohne = await fl.BildLesenAsync();
                var ohneAn = fl.LetzteVerdeckungAn;
                fl.VerdeckungAusFuerMessung = false;
                var wieder = await fl.BildLesenAsync();
                verglichen++;
                gespartGezeichnet += vd;
                if (mit.Length == 0)
                {
                    unruhig.Add(Wo(b, zeit) + ": Bild nicht lesbar");
                    return;
                }
                if (!mit.AsSpan().SequenceEqual(wieder))
                {
                    unruhig.Add(Wo(b, zeit) + string.Create(inv, $": zweimal mit Verdeckung {Unterschiede(mit, wieder)} Bildpunkte verschieden"));
                    return;
                }
                // Die Kamera des Spiels setzt sich nach dem Umstellen selbst (Zielhoehe am Gelaende, Rand der Karte); die Suche kennt
                // darum nur ungefaehr den Blick. Massgeblich ist der gezeichnete Blick: mit den Huellen der Flaeche nachgerechnet
                // muss das Bild genau dann ein Tiefenbild haben, wenn die Rechnung Verdecker findet (sonst FEHLER).
                var erwartet = fl.VerdeckerPruefen(spJetzt, auge, durchJetzt).Verdecker > 0;
                if (ohneAn || mitAn != erwartet)
                {
                    unruhig.Add(Wo(b, zeit) + string.Create(inv, $": Verdeckung im Bild mit {mitAn}, ohne {ohneAn}, nachgerechnet {erwartet}; Grund {mitGrund}"));
                }
                else if (!mitAn)
                {
                    // gezeichneter Blick ohne Verdecker (Kamera anders als in der Suche oder mit Nachladen Haus nicht geladen)
                    nichtGeladen++;
                }
                else if (zeit == "Tag")
                {
                    mitTiefe.Add(b);
                }
                if (Unterschiede(mit, ohne) is var u and > 0)
                {
                    ungleich.Add(string.Create(inv, $"{Wo(b, zeit)}: {u} Bildpunkte verschieden (verdeckt {vd} Dreiecke, {va} Aufrufe)"));
                }
            }
            foreach (var b in auswahl)
            {
                await Vergleichen(b, "Tag");
            }
            if (nacht)
            {
                Tageslicht.FesteUhr = 1260;
                foreach (var b in auswahl.Where(b => !b.Ich).Take(2).Concat(auswahl.Where(b => b.Ich).Take(2)))
                {
                    await Vergleichen(b, "Nacht");
                }
                Tageslicht.FesteUhr = 720;
            }
            Messwerte.Notiere(string.Create(inv,
                $"{name} Bildvergleich (V1, mit/ohne/mit): {verglichen} Bilder, davon {mitTiefe.Count} am Tag mit Tiefenbild, {nichtGeladen} ohne (gezeichneter Blick ohne Verdecker), {ungleich.Count} ungleich, {unruhig.Count} unruhig; gezeichnet verdeckt zusammen {gespartGezeichnet} Dreiecke; Zaehlung mit Verdeckung (V3): {zaehlFehler.Count} Abweichungen"));
            fehler.AddRange(ungleich.Take(10).Select(t => name + " Bild mit Verdeckung anders: " + t));
            fehler.AddRange(unruhig.Take(10).Select(t => name + " Vergleich nicht moeglich: " + t));
            fehler.AddRange(zaehlFehler.Take(10).Select(t => name + " Zaehlung mit Verdeckung weicht ab: " + t));
            if (blicke.Count > 0 && gespartGezeichnet <= 0)
            {
                fehler.Add(name + ": gezeichnet wurde nie etwas verdeckt, obwohl die Suche Blicke fand");
            }

            if (gegenprobe)
            {
                // Gegenprobe: zu grosse Verdecker veraendern das Bild (der Vergleich sieht Unterschiede)
                var gefunden = 0;
                var probiert = 0;
                fl.VerdeckungZuGrossFuerMessung = true;
                try
                {
                    foreach (var b in mitTiefe.Take(8))
                    {
                        probiert++;
                        using var messFrei = fl.AktuelleKamera!.MessungFrei();
                        await Setzen(b);
                        var zuGross = await fl.BildLesenAsync();
                        fl.VerdeckungAusFuerMessung = true;
                        var ohne = await fl.BildLesenAsync();
                        fl.VerdeckungAusFuerMessung = false;
                        gefunden = Unterschiede(zuGross, ohne);
                        if (gefunden > 0)
                        {
                            break;
                        }
                    }
                }
                finally
                {
                    fl.VerdeckungZuGrossFuerMessung = false;
                    fl.VerdeckungAusFuerMessung = false;
                }
                Messwerte.Notiere(string.Create(inv, $"{name} Gegenprobe zu grosse Verdecker: {gefunden} Bildpunkte verschieden (nach {probiert} Blicken)"));
                if (gefunden <= 0)
                {
                    fehler.Add(name + " Gegenprobe: zu grosse Verdecker aendern das Bild nicht (Vergleich blind)");
                }
            }

            if (zeiten)
            {
                // V4: Rechenzeit je Bild (vorn, auf der Oberflaeche), alle Bilder mit Verdeckung seit dem letzten Abholen
                var ms = fl.VerdeckungZeitenAbholen();
                Array.Sort(ms);
                if (ms.Length > 0)
                {
                    var median = ms[ms.Length / 2];
                    var p95 = ms[Math.Min(ms.Length - 1, (int)(ms.Length * 0.95))];
                    Messwerte.Notiere(string.Create(inv,
                        $"{name} Rechenzeit je Bild (V4): Median {median:0.000} ms, 95 % {p95:0.000} ms, hoechstens {ms[^1]:0.000} ms in {ms.Length} Bildern (Grenze Median {VerdeckungMsHoechstens} ms)"));
                    if (median > VerdeckungMsHoechstens)
                    {
                        fehler.Add(string.Create(inv, $"{name} Rechenzeit: Median {median:0.000} ms ueber {VerdeckungMsHoechstens} ms"));
                    }
                }
            }
        }
        finally
        {
            fl.VerdeckungAusFuerMessung = false;
            fl.VerdeckungZuGrossFuerMessung = false;
            Tageslicht.FesteUhr = uhrVorher;
            StadtFlaeche.AutoSchritt = autoVorher;
            if (fl.AktuelleKamera is { } k)
            {
                k.IchZiel = 0f;
                k.IchAnteil = 0f;
                k.Drehung = kdreh;
                k.Neigung = kneig;
                k.Zoomen(k.Abstand / kab);
                k.Setzen(kx, kz);
            }
            spiel.HinstellenFuerTests(fx, fz);
            await fl.NaechstesBildAsync();
        }
        return fehler;
    }

    /// <summary>Zahl der verschiedenen Bildpunkte (RGBA, gleiche Groesse; andere Groesse = alle).</summary>
    private static int Unterschiede(byte[] a, byte[] b)
    {
        if (a.Length != b.Length)
        {
            return Math.Max(a.Length, b.Length) / 4;
        }
        var n = 0;
        for (var i = 0; i < a.Length; i += 4)
        {
            if (a[i] != b[i] || a[i + 1] != b[i + 1] || a[i + 2] != b[i + 2])
            {
                n++;
            }
        }
        return n;
    }
}
