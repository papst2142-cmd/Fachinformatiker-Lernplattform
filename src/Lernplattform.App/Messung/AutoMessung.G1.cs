using System.Globalization;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Programm;
using Lernplattform.Spiel;

namespace Lernplattform.Messung;

/// <summary>
/// Welle Grafik G1 (Weisung P12-182, Nico 1a 2c 3a 4b): Grafikstufen im Start-Test. Jede Stufe Niedrig, Mittel, Hoch wird
/// in der Gesamt- und der Nahansicht (Weihnachten, Winter, nachts, alle Orte) gegen IHRE Grenze gemessen (Niedrig 125 000 /
/// 32, Mittel 160 000 / 40, Hoch 200 000 / 48, nie lockern), die Zaehlung ohne Grafikkarte muss jedes Bild treffen. Dazu:
/// Niedrig zeichnet mit 75 % Aufloesung und hoechstens 30 Bildern je Sekunde, Niedrig ist guenstiger und Hoch teurer als
/// Mittel, die Belastung des letzten Aufenthalts ist da, und der Ablauf des ersten Starts (Wahl nach dem Geraet nur ohne
/// Merker, danach nie wieder; Gegenprobe mit Merker).
/// </summary>
public static partial class AutoMessung
{
    /// <summary>Merker <c>grafik_stufe</c> vor dem Start-Test (null = fehlte, der Start-Test setzt Mittel).</summary>
    private static Grafikstufe? GrafikMerkerVorStart;

    private static async Task<int> GrafikStufenAsync(SpielSeite seite)
    {
        var inv = CultureInfo.InvariantCulture;
        var funde = 0;
        void Pruefe(string punkt, bool ok, string wert)
        {
            Messwerte.Notiere("Spiel: Grafik " + punkt + ": " + wert);
            if (!ok)
            {
                Messwerte.Notiere("  FEHLER: Spiel Grafik " + punkt + ": " + wert);
                funde++;
            }
        }
        var flaeche = seite.Flaeche;
        if (!flaeche.GlBereit || flaeche.AktuelleKamera is null || seite.Spiel is null)
        {
            Messwerte.Notiere("Spiel: Grafikstufen ohne OpenGL nicht gemessen");
            return 0;
        }

        // automatische Wahl dieses Rechners (nur Angabe; der Start-Test misst mit gesetztem Merker)
        var geraet = Grafikstufen.DiesesGeraet(flaeche.GlRenderer, Core.Diagnose.Hardware.Plattform?.Invoke().Modell);
        var wahl = Grafikstufen.Automatisch(geraet);
        Messwerte.Notiere(string.Create(inv,
            $"Spiel: Grafik automatische Wahl dieses Rechners: {GrafikTexte.Name(wahl.Stufe)} (Regel: {wahl.Regel}; Renderer \"{flaeche.GlRenderer}\", RAM {(geraet.RamBytes is { } r ? (r / (1024.0 * 1024 * 1024)).ToString("F1", inv) + " GB" : "unbekannt")}, Kerne {geraet.Kerne}); Merker vor dem Start-Test: {(GrafikMerkerVorStart is { } m ? Grafikstufen.Name(m) : "fehlte")}"));
        Messwerte.Notiere(string.Create(inv,
            $"Spiel: Grafik Faehigkeiten: 75 % Aufloesung {(flaeche.AufloesungDa ? "ja" : "nein")}, GPU-Zeitabfrage {(flaeche.ZeitabfrageDa ? "ja" : "nein")}"));

        // Belastung des letzten Aufenthalts in der Stadt (die Stadt lief schon mehrere Sekunden)
        var belastung = Belastung.Letzte;
        Pruefe("Belastung gemessen", belastung is not null && belastung.BilderJeSekunde > 0 && belastung.RamBytes > 0,
            belastung is null ? "keine Werte" : string.Join("; ", GrafikTexte.Zeilen(belastung).Select(z => z.Name + " " + z.Wert)));

        var war = Grafikstufen.Lesen(Zustand.Werte) ?? Grafikstufe.Mittel;
        var groesseMittel = flaeche.LetzteBildgroesse;
        var gesamt = new Dictionary<Grafikstufe, GesamtWert>();
        try
        {
            foreach (var stufe in (Grafikstufe[])[Grafikstufe.Mittel, Grafikstufe.Niedrig, Grafikstufe.Hoch])
            {
                Zustand.Aendere(w => Grafikstufen.Wert(w, stufe));
                seite.GrafikAnwenden();
                await flaeche.NaechstesBildAsync();
                await flaeche.NaechstesBildAsync();
                var name = GrafikTexte.Name(stufe);
                gesamt[stufe] = await GesamtStufeAsync(seite, stufe, Pruefe);
                if (stufe != Grafikstufe.Mittel)
                {
                    Messwerte.Notiere("Spiel: Nahansicht " + name + " mit allen Orten (Weihnachten, Winter, nachts)");
                    funde += await NahansichtAsync(seite, stufe);
                }
                // Welle A 0.92.0 (Weisung P12-301 Punkt 5): Ich-Sicht draussen an jeder Kachel und drinnen in jedem Raum
                funde += await IchGrenzenAsync(seite, stufe);
                // Welle Grafik G3a (Weisung P12-578): Verdeckung (Bild gleich mit und ohne, Zaehlung, Rechenzeit)
                funde += await VerdeckungAsync(seite, stufe);
                // Welle A 0.99.0 (Weisung P12-317): Serverfarm mit Werkstatt-Teilen und offener Glastuer
                funde += await WerkstattGrenzenAsync(seite, stufe);
                // Welle A 1.22.0 (Weisung P12-466, A7): Durchfahrt des Zugs am Bahnsteig
                funde += await ZugGrenzenAsync(seite, stufe);
                if (stufe == Grafikstufe.Niedrig)
                {
                    var g = flaeche.LetzteBildgroesse;
                    if (flaeche.AufloesungDa)
                    {
                        var soll = ((int)Math.Round(groesseMittel.Breite * 0.75), (int)Math.Round(groesseMittel.Hoehe * 0.75));
                        Pruefe("Niedrig 75 % Aufloesung", Math.Abs(g.Breite - soll.Item1) <= 1 && Math.Abs(g.Hoehe - soll.Item2) <= 1,
                            string.Create(inv, $"Bild {g.Breite} x {g.Hoehe}, Mittel {groesseMittel.Breite} x {groesseMittel.Hoehe}, Soll {soll.Item1} x {soll.Item2}"));
                    }
                    else
                    {
                        Messwerte.Notiere("Spiel: Grafik Niedrig: 75 % Aufloesung nicht moeglich (Treiber ohne eigenen Bildspeicher), gezeichnet mit 100 %");
                    }
                    // Bildbremse: die Flaeche im Dauerlauf von selbst zeichnen lassen (NaechstesBildAsync fordert selbst Bilder
                    // an und ginge an der Bremse vorbei), eine Sekunde einschwingen, dann zwei Sekunden zaehlen. Ohne Dauerlauf
                    // ruht die Flaeche, wenn sich nichts bewegt, und die Zahl der letzten Sekunde stammte noch aus der
                    // Nahansicht (Windows, voller Lauf 828: 48)
                    flaeche.Dauerlauf = true;
                    flaeche.AnfordernBild();
                    await Task.Delay(1000);
                    var bremseUhr = System.Diagnostics.Stopwatch.StartNew();
                    var bremseVorher = flaeche.BilderGesamt;
                    await Task.Delay(2000);
                    var bremseBilder = flaeche.BilderGesamt - bremseVorher;
                    var bremseSek = bremseUhr.Elapsed.TotalSeconds;
                    // Welle Grafik G2b: wonach die Bremse zaehlt (am PC der gemessene Takt, wenn er gleichmaessig ist)
                    Messwerte.Notiere(string.Create(inv, $"Spiel: Bildbremse Niedrig zaehlt: {flaeche.PcTaktText}, {bremseBilder / Math.Max(0.001, bremseSek):0.0} Bilder je Sekunde"));
                    flaeche.Dauerlauf = false;
                    Pruefe("Niedrig hoechstens 30 Bilder je Sekunde",
                        bremseBilder > 0 && bremseBilder <= (int)Math.Floor(bremseSek * Grafikstufen.BilderNiedrig) + 1,
                        string.Create(inv, $"{bremseBilder} Bilder in {bremseSek:0.00} s im Dauerlauf, {flaeche.BilderJeSekunde} in der letzten Sekunde"));
                }
                if (stufe == Grafikstufe.Mittel)
                {
                    Pruefe("Mittel 100 % Aufloesung", flaeche.LetzteBildgroesse == groesseMittel,
                        string.Create(inv, $"Bild {flaeche.LetzteBildgroesse.Breite} x {flaeche.LetzteBildgroesse.Hoehe}"));
                }
            }
            // Vergleich der Stufen: Niedrig guenstiger (Nah), Hoch teurer (Gesamt, volle Formen bis 40)
            if (NahTeuerstes.TryGetValue(Grafikstufe.Niedrig, out var nahN) && NahTeuerstes.TryGetValue(Grafikstufe.Mittel, out var nahM))
            {
                Pruefe("Niedrig guenstiger als Mittel (Nahansicht)", nahN.Dreiecke < nahM.Dreiecke,
                    string.Create(inv, $"Niedrig {nahN.Dreiecke}, Mittel {nahM.Dreiecke}"));
            }
            Pruefe("Hoch teurer als Mittel (Gesamtansicht)", gesamt[Grafikstufe.Hoch].Dreiecke > gesamt[Grafikstufe.Mittel].Dreiecke,
                string.Create(inv, $"Hoch {gesamt[Grafikstufe.Hoch].Dreiecke}, Mittel {gesamt[Grafikstufe.Mittel].Dreiecke}"));
            // A 1.58.3 (Weisung P12-850, Chat 1a mit Zusatz): in der Weihnachts-Nachtszene fahren nur Festgestalten, und die halbiert
            // Niedrig seit Sammelliste 581 nicht mehr (Nico: "alle Geschenke"). Bis A 1.58.2 stand hier "Niedrig guenstiger als
            // Mittel" streng; das traf nur, weil jede zweite Festgestalt fehlte. Jetzt: hoechstens Mittel, Festgestalten gleich,
            // alles uebrige hoechstens Mittel; streng guenstiger bei Tag mit Autos (GesamtTagAsync, mit Gegenprobe).
            var (gNie, gMit) = (gesamt[Grafikstufe.Niedrig], gesamt[Grafikstufe.Mittel]);
            Pruefe("Niedrig hoechstens Mittel (Gesamtansicht, Weihnachten nachts)", gNie.Dreiecke <= gMit.Dreiecke,
                string.Create(inv, $"Niedrig {gNie.Dreiecke}, Mittel {gMit.Dreiecke}"));
            if (gNie.Fahrzeuge is { } fn && gMit.Fahrzeuge is { } fm)
            {
                Pruefe("Festgestalten bei Niedrig und Mittel gleich (Gesamtansicht, Weihnachten nachts)", gNie.Festgestalten && gMit.Festgestalten && fn == fm,
                    string.Create(inv, $"Niedrig {fn}, Mittel {fm} ({(gNie.Festgestalten && gMit.Festgestalten ? "Festgestalten" : "Autos, erwartet Festgestalten")})"));
                Pruefe("ohne Festgestalten Niedrig hoechstens Mittel (Gesamtansicht, Weihnachten nachts)", gNie.Dreiecke - fn <= gMit.Dreiecke - fm,
                    string.Create(inv, $"Niedrig {gNie.Dreiecke - fn}, Mittel {gMit.Dreiecke - fm}"));
            }
            else
            {
                Pruefe("Festgestalten getrennt zaehlbar (Gesamtansicht, Weihnachten nachts)", false, "ohne Zaehlung ohne Grafikkarte (Instancing fehlt)");
            }
            funde += await GesamtTagAsync(seite, Pruefe);

            // Welle G1 A 1.43.0 (Nico 1a 2a): Anpassung an Waerme und Last. Gemeldete Waerme „maessig“ -> 75 %, Mittel bleibt sonst
            // gleich; Gegenprobe mit Schalter aus: 100 %. Danach wieder gesperrt.
            {
                Zustand.Aendere(w => Grafikstufen.Wert(w, Grafikstufe.Mittel));
                StadtFlaeche.AnpassungGesperrt = false;
                try
                {
                    Pruefe("Schalter Anpassung Vorgabe an", Lastanpassung.Lesen(Zustand.Werte), "Merker " + (Zustand.Werte[Lastanpassung.Schluessel]?.ToJsonString() ?? "fehlt"));
                    seite.GrafikAnwenden();
                    flaeche.Anpassung.Waerme(1e9, Lastanpassung.WaermeAufloesung);
                    await flaeche.NaechstesBildAsync();
                    await flaeche.NaechstesBildAsync();
                    var warm = flaeche.LetzteBildgroesse;
                    var soll = ((int)Math.Round(groesseMittel.Breite * 0.75), (int)Math.Round(groesseMittel.Hoehe * 0.75));
                    Pruefe("Waerme maessig: Mittel mit 75 %", !flaeche.AufloesungDa || (Math.Abs(warm.Breite - soll.Item1) <= 1 && Math.Abs(warm.Hoehe - soll.Item2) <= 1),
                        string.Create(inv, $"Bild {warm.Breite} x {warm.Hoehe}, soll {soll.Item1} x {soll.Item2}; {flaeche.Anpassung.Text()}"));
                    Zustand.Aendere(w => Lastanpassung.Wert(w, false));
                    seite.GrafikAnwenden();
                    flaeche.Anpassung.Waerme(1e9, Lastanpassung.WaermeAufloesung);
                    await flaeche.NaechstesBildAsync();
                    await flaeche.NaechstesBildAsync();
                    Pruefe("Gegenprobe Schalter aus: 100 %", flaeche.LetzteBildgroesse == groesseMittel,
                        string.Create(inv, $"Bild {flaeche.LetzteBildgroesse.Breite} x {flaeche.LetzteBildgroesse.Hoehe}; {flaeche.Anpassung.Text()}"));
                }
                finally
                {
                    Zustand.Aendere(w => w.Remove(Lastanpassung.Schluessel));
                    StadtFlaeche.AnpassungGesperrt = true;
                    seite.GrafikAnwenden();
                    await flaeche.NaechstesBildAsync();
                }
            }

            // erster Start: ohne Merker waehlt das Programm einmal nach dem Geraet und merkt es
            Zustand.Aendere(w => w.Remove(Grafikstufen.Schluessel));
            var erste = seite.GrafikErsterStart();
            var gemerkt = Grafikstufen.Lesen(Zustand.Werte);
            Pruefe("erster Start waehlt nach dem Geraet", erste is not null && erste.Stufe == wahl.Stufe && gemerkt == wahl.Stufe
                && flaeche.GrafikWerte == Grafikstufen.Werte(wahl.Stufe),
                $"Wahl {(erste is null ? "keine" : GrafikTexte.Name(erste.Stufe))}, gemerkt {(gemerkt is { } gm ? Grafikstufen.Name(gm) : "nichts")}");
            // Gegenprobe: mit Merker (auch einer anderen Stufe) waehlt das Programm nie wieder
            var andere = wahl.Stufe == Grafikstufe.Hoch ? Grafikstufe.Niedrig : Grafikstufe.Hoch;
            Zustand.Aendere(w => Grafikstufen.Wert(w, andere));
            var zweite = seite.GrafikErsterStart();
            Pruefe("Gegenprobe mit Merker keine neue Wahl", zweite is null && Grafikstufen.Lesen(Zustand.Werte) == andere,
                $"Wahl {(zweite is null ? "keine" : GrafikTexte.Name(zweite.Stufe))}, Merker {Grafikstufen.Name(Grafikstufen.Lesen(Zustand.Werte) ?? Grafikstufe.Mittel)}");
        }
        finally
        {
            Zustand.Aendere(w => Grafikstufen.Wert(w, war));
            seite.GrafikAnwenden();
            await flaeche.NaechstesBildAsync();
            await flaeche.NaechstesBildAsync();
        }
        return funde;
    }

    /// <summary>Gesamtansicht (ganz weit weg ueber der Mitte) in einer Stufe gegen ihre Grenze, Zaehlung ohne Grafikkarte gleich.</summary>
    /// <summary>Gesamtansicht einer Stufe: gezeichnet, dazu der Fahrzeug-Teil der Zaehlung (null ohne Zaehlung) und ob er Festgestalten sind.</summary>
    private readonly record struct GesamtWert(long Dreiecke, int Aufrufe, long? Fahrzeuge, bool Festgestalten);

    /// <summary>
    /// A 1.58.3 (Weisung P12-850 Punkt 1): dieselbe Stadt bei Tag ohne Fest (12:00, Sommer, Autos fahren): Niedrig streng
    /// guenstiger als Mittel in der Gesamtansicht. Gegenprobe: ohne die Halbierung der Autos waere Niedrig nicht guenstiger
    /// (die Pruefung haengt also an der Halbierung und nicht an etwas anderem). Danach Spiel, Uhr und Stufe wie vorher.
    /// </summary>
    private static async Task<int> GesamtTagAsync(SpielSeite seite, Action<string, bool, string> pruefe)
    {
        var inv = CultureInfo.InvariantCulture;
        var flaeche = seite.Flaeche;
        var vorher = seite.Spiel!;
        var uhrVorher = Tageslicht.FesteUhr;
        var stufeVorher = Grafikstufen.Lesen(Zustand.Werte) ?? Grafikstufe.Mittel;
        var tag = new StadtSpiel(vorher.Stadt, vorher.Ablauf, vorher.Grafik, vorher.Innenraeume, vorher.GeschaefteDaten, vorher.Feste,
            () => null, () => Core.Spiel.Jahreszeit.Sommer);
        var funde = 0;
        void Pruefe(string punkt, bool ok, string wert)
        {
            pruefe(punkt, ok, wert);
            funde += ok ? 0 : 1;
        }
        try
        {
            Tageslicht.FesteUhr = 720;
            seite.SpielSetzen(tag);
            await flaeche.NaechstesBildAsync();
            var werte = new Dictionary<Grafikstufe, GesamtWert>();
            foreach (var stufe in (Grafikstufe[])[Grafikstufe.Mittel, Grafikstufe.Niedrig])
            {
                Zustand.Aendere(w => Grafikstufen.Wert(w, stufe));
                seite.GrafikAnwenden();
                await flaeche.NaechstesBildAsync();
                await flaeche.NaechstesBildAsync();
                werte[stufe] = await GesamtStufeAsync(seite, stufe, (p, ok, w) => Pruefe(p + " (Tag ohne Fest)", ok, w));
            }
            var (n, m) = (werte[Grafikstufe.Niedrig], werte[Grafikstufe.Mittel]);
            Pruefe("Niedrig guenstiger als Mittel (Gesamtansicht, Tag ohne Fest)", n.Dreiecke < m.Dreiecke && n.Fahrzeuge is not null && !n.Festgestalten,
                string.Create(inv, $"Niedrig {n.Dreiecke}, Mittel {m.Dreiecke}, Fahrzeuge Niedrig {n.Fahrzeuge?.ToString(inv) ?? "?"}, Mittel {m.Fahrzeuge?.ToString(inv) ?? "?"} ({(n.Festgestalten ? "Festgestalten, erwartet Autos" : "Autos")})"));
            if (n.Fahrzeuge is { } fn)
            {
                var w = Grafikstufen.Werte(Grafikstufe.Niedrig);
                var ohneHalb = Core.Stadtbau.StadtbauSpiel.Fahrzeuge(tag, w.Fern(flaeche.LetzterAbstand), StadtFlaeche.AutosHoechstens, halb: false).Dreiecke;
                var nOhneHalb = n.Dreiecke - fn + ohneHalb;
                Pruefe("Gegenprobe Tag ohne Halbierung der Autos: Niedrig nicht guenstiger", nOhneHalb >= m.Dreiecke,
                    string.Create(inv, $"Niedrig ohne Halbierung {nOhneHalb}, Mittel {m.Dreiecke} (Autos {fn} halbiert, {ohneHalb} ganz)"));
            }
        }
        finally
        {
            Tageslicht.FesteUhr = uhrVorher;
            seite.SpielSetzen(vorher);
            Zustand.Aendere(w => Grafikstufen.Wert(w, stufeVorher));
            seite.GrafikAnwenden();
            await flaeche.NaechstesBildAsync();
            await flaeche.NaechstesBildAsync();
        }
        return funde;
    }

    private static async Task<GesamtWert> GesamtStufeAsync(SpielSeite seite, Grafikstufe stufe, Action<string, bool, string> pruefe)
    {
        var inv = CultureInfo.InvariantCulture;
        var flaeche = seite.Flaeche;
        var kamera = flaeche.AktuelleKamera!;
        var spiel = seite.Spiel!;
        var (abstand, zx, zz, drehung) = (kamera.Abstand, kamera.ZielX, kamera.ZielZ, kamera.Drehung);
        try
        {
            kamera.Drehung = 0;
            // Welle A 0.80.0: die Gesamtansicht liegt ausserhalb des Rest-Zooms 7 bis 9, fuer die Messung frei
            using var messFrei = kamera.MessungFrei();
            kamera.Zoomen(kamera.Abstand / Kamera.AbstandMax);
            kamera.Setzen(spiel.Szene.Breite / 2, spiel.Szene.Tiefe / 2);
            await flaeche.NaechstesBildAsync();
            await flaeche.NaechstesBildAsync();
            var (d, a) = (flaeche.LetzteDreiecke, flaeche.LetzteZeichenaufrufe);
            var (gd, ga) = Grafikstufen.Grenze(stufe);
            var name = GrafikTexte.Name(stufe);
            pruefe("Gesamtansicht " + name, d > 0 && d <= gd && a > 0 && a <= ga,
                string.Create(inv, $"{d} Dreiecke, {a} Zeichenaufrufe (Grenzen {gd} Dreiecke, {ga} Aufrufe)"));
            if (flaeche.InstancingDa)
            {
                var w = Grafikstufen.Werte(stufe);
                var szene = spiel.Szene;
                var fest = new Core.Stadtbau.StadtbauGrenzen.Draussen(szene, szene.Vorbereiten()).Bild(flaeche.LetzteSichtProj, flaeche.LetzterAbstand, werte: w);
                var bewegt = Core.Stadtbau.StadtbauSpiel.Bewegt(spiel, w.Fern(flaeche.LetzterAbstand), StadtFlaeche.AutosHoechstens, halb: w.AutosHalb);
                var ganz = (fest.Dreiecke + bewegt.Dreiecke, fest.Aufrufe + bewegt.Aufrufe);
                var fahrzeuge = Core.Stadtbau.StadtbauSpiel.Fahrzeuge(spiel, w.Fern(flaeche.LetzterAbstand), StadtFlaeche.AutosHoechstens, halb: w.AutosHalb);
                pruefe("Gesamtansicht " + name + " Zaehlung ohne Grafikkarte", ganz == (d, a),
                    string.Create(inv, $"gezaehlt {ganz.Item1}/{ganz.Item2}, gezeichnet {d}/{a} (fest {fest.Dreiecke}/{fest.Aufrufe}, bewegt {bewegt.Dreiecke}/{bewegt.Aufrufe}, davon {(fahrzeuge.Festgestalten ? "Festgestalten" : "Autos")} {fahrzeuge.Dreiecke}, Zug {(spiel.ZugVorne is null ? "nicht zu sehen" : "zu sehen")}, Kamera auf {kamera.ZielX:F2}/{kamera.ZielZ:F2})"));
                return new GesamtWert(d, a, fahrzeuge.Dreiecke, fahrzeuge.Festgestalten);
            }
            return new GesamtWert(d, a, null, false);
        }
        finally
        {
            kamera.Drehung = drehung;
            kamera.Zoomen(kamera.Abstand / abstand);
            kamera.Setzen(zx, zz);
        }
    }
}
