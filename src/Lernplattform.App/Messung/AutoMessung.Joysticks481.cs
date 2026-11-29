using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.Design;
using Lernplattform.Spiel;
using Lernplattform.Views;
using Knopf = Lernplattform.Core.Spiel.KnopfAnordnung.Knopf;
using Platz = Lernplattform.Core.Spiel.KnopfAnordnung.Platz;

namespace Lernplattform.Messung;

/// <summary>
/// Welle A 1.23.0 (Sammelliste 481, Weisungen P12-475/P12-476, Nico 1a bis 5a): Joysticks und Tasten am Handy quer und Tablet
/// quer, Schrift 100/160/200 %. Abnahmesaetze mit Gegenprobe: N1 beide Sticks als Vorgabe fest sichtbar, der Daumen auf dem Ring
/// greift, daneben entsteht kein Stick; N2 ein Stick laesst sich verschieben und groesser stellen, im Spiel steht er dort; N3 jeder
/// der sechs Knoepfe und jeder Stick einzeln aus- und wieder einblendbar (gespeichert, im Spiel weg, kein Tipp darauf); N4 ein
/// ausgeblendeter Stick erscheint wie bisher unter dem Daumen; N5 Hinweis sagt, was fehlt, „Alle einblenden“, „Standard“ holt
/// alle zurueck; N6 am PC keine festen Sticks; Schalter in Optionen > Steuerung = Ausblenden; Z1 „ausgeblendet“ ganz im Knopf
/// bzw. Ring und im Bild; Z2 der Hinweis liegt nie ueber einem Knopf oder Stick und nie ueber der Leiste.
/// </summary>
public static partial class AutoMessung
{
    private static async Task<int> Joysticks481Async(MainView ansicht)
    {
        var inv = CultureInfo.InvariantCulture;
        var funde = 0;
        void Pruefe(string punkt, bool ok, string wert)
        {
            Messwerte.Notiere("Spiel: Joysticks 481 " + punkt + ": " + wert);
            if (!ok)
            {
                Messwerte.Notiere("  FEHLER: Spiel Joysticks 481 " + punkt + ": " + wert);
                funde++;
            }
        }
        var seite = await SpielSeiteAsync(ansicht);
        if (seite?.Spiel is null || TopLevel.GetTopLevel(ansicht) is not Window fenster)
        {
            Messwerte.Notiere("  FEHLER: Spiel Joysticks 481: Spielseite oder Fenster fehlt");
            return 1;
        }
        if (!await GlAbwartenAsync(seite))
        {
            Messwerte.Notiere("Spiel: Joysticks 481: ohne 3D keine Sticks (nicht gemessen)");
            return 0;
        }
        var (breiteVorher, hoeheVorher) = (fenster.Width, fenster.Height);
        var tafelVorher = seite.Tafel?.IsVisible ?? false;
        var schriftVorher = Schrift.Faktor;
        var (minB, minH) = (fenster.MinWidth, fenster.MinHeight);
        fenster.MinWidth = 0;
        fenster.MinHeight = 0;
        var fl = seite.Flaeche;
        async Task Warten()
        {
            // die Tafel (am Handy nach einer neuen Groesse wieder offen) liegt sonst ueber dem Spiel: dann gibt es keine Sticks
            if (seite.Tafel is { IsVisible: true } tafel)
            {
                tafel.IsVisible = false;
            }
            await ansicht.BildFertigAsync();
            await Task.Delay(300);
            await ansicht.BildFertigAsync();
        }
        var (springen, knien, liegen) = seite.DaumenKnoepfe;
        DaumenKnopf? Echt(Knopf k) => k switch
        {
            Knopf.Springen => springen,
            Knopf.Knien => knien,
            Knopf.Liegen => liegen,
            Knopf.Handlung => seite.HandlungRund,
            Knopf.Ich => seite.IchRund,
            Knopf.Telefon => seite.HandyRund,
            _ => null,
        };
        void AusSetzen(IEnumerable<Knopf> aus)
        {
            Programm.Zustand.Aendere(w => KnopfAnordnung.AusWert(w, aus));
            KnopfAnordnung.Uebernehmen(Programm.Zustand.Werte);
            seite.Beschriften();
        }
        void AllesStandard()
        {
            Programm.Zustand.Aendere(w =>
            {
                KnopfAnordnung.Wert(w, "quer", null);
                KnopfAnordnung.Wert(w, "hoch", null);
                KnopfAnordnung.RasterWert(w, true);
                KnopfAnordnung.AusWert(w, []);
            });
            KnopfAnordnung.Uebernehmen(Programm.Zustand.Werte);
        }
        string P(double x, double y) => string.Create(inv, $"({x:0.#}/{y:0.#})");
        // Z1: jeder Text ganz im Kreis seines Knopfs (alle vier Ecken der Pille) und ganz im Bild; null = alles gut
        string? TexteFalsch()
        {
            if (seite.AnordnenTexteFuerTests is not { } t)
            {
                return "kein Bearbeiten-Modus";
            }
            var falsch = new List<string>();
            foreach (var (k, mitte, r0, aus) in t.Ringe)
            {
                // ein Knopf ist im Anordnen so gross wie seine Trefferflaeche (mindestens 40 Punkte), ein Stick so gross wie sein Ring
                var r = KnopfAnordnung.IstStick(k) ? r0 : KnopfAnordnung.Treffer(2 * r0) / 2;
                var texte = t.Texte.Where(e => e.Knopf == k).Select(e => e.Rahmen).ToList();
                if (aus && texte.Count == 0)
                {
                    falsch.Add($"{k}: kein Text");
                }
                foreach (var q in texte)
                {
                    var ecken = new[] { q.TopLeft, q.TopRight, q.BottomLeft, q.BottomRight };
                    var weit = ecken.Max(e => Math.Sqrt(((e.X - mitte.X) * (e.X - mitte.X)) + ((e.Y - mitte.Y) * (e.Y - mitte.Y))));
                    if (weit > r + 0.01 || q.X < 0 || q.Y < 0 || q.Right > seite.Bounds.Width || q.Bottom > seite.Bounds.Height)
                    {
                        falsch.Add(string.Create(inv, $"{k}: Text {q} reicht {weit:0.#} weit, Radius {r:0.#}"));
                    }
                }
            }
            return falsch.Count == 0 ? null : string.Join("; ", falsch.Take(4)) + (falsch.Count > 4 ? $" (+{falsch.Count - 4})" : "");
        }
        // Z1 Bildpunkte: die Texte so zeichnen wie im Anordnen (mit 40 Punkten Rand um die Spielflaeche); jeder gezeichnete
        // Bildpunkt liegt in seiner Pille und in der Flaeche, in jeder Pille steht Schrift (heller Bildpunkt); null = alles gut
        string? TextPixelFalsch(bool alt)
        {
            var texte = seite.AnordnenTexteRohFuerTests;
            var fb = seite.Flaeche.Bounds;
            const int Rand = 40;
            var groesse = new PixelSize((int)Math.Ceiling(fb.Width) + (2 * Rand), (int)Math.Ceiling(fb.Height) + (2 * Rand));
            var bildTexte = new TexteBild(texte, alt, Rand);
            bildTexte.Measure(new Size(groesse.Width, groesse.Height));
            bildTexte.Arrange(new Rect(0, 0, groesse.Width, groesse.Height));
            using var bild = new RenderTargetBitmap(groesse, new Vector(96, 96));
            bild.Render(bildTexte);
            var pixel = Pixel(bild);
            var pillen = texte.Select(t => t.Rahmen.Translate(new Vector(Rand, Rand)).Inflate(1)).ToList();
            var flaeche = new Rect(Rand, Rand, fb.Width, fb.Height);
            var draussen = 0;
            var ersterDraussen = "";
            var hell = new int[pillen.Count];
            for (var y = 0; y < groesse.Height; y++)
            {
                for (var x = 0; x < groesse.Width; x++)
                {
                    var c = pixel[(y * groesse.Width) + x];
                    if (c.A == 0)
                    {
                        continue;
                    }
                    var pt = new Point(x + 0.5, y + 0.5);
                    var i = pillen.FindIndex(q => q.Contains(pt));
                    if (i < 0 || !flaeche.Contains(pt))
                    {
                        if (draussen++ == 0)
                        {
                            ersterDraussen = string.Create(inv, $"({x - Rand}/{y - Rand})");
                        }
                        continue;
                    }
                    if (c.R > 150 && c.G > 150 && c.B > 150)
                    {
                        hell[i]++;
                    }
                }
            }
            var ohneSchrift = Enumerable.Range(0, pillen.Count).Where(i => hell[i] == 0).Select(i => texte[i].Inhalt.Replace('\n', ' ')).ToList();
            return texte.Count > 0 && draussen == 0 && ohneSchrift.Count == 0 ? null
                : string.Create(inv, $"{texte.Count} Texte, {draussen} Bildpunkte ausserhalb der Pille oder der Flaeche (erster {ersterDraussen}), ohne Schrift: {string.Join(",", ohneSchrift)}");
        }
        // Z2: Hinweis ueber keinem Ring (Knopf oder Stick mit dem gestrichelten Ring, 5 Punkte) und unter der Leiste
        (bool Frei, string Wert) HinweisFrei()
        {
            if (seite.AnordnenTexteFuerTests is not { } t || seite.AnordnenTeile.Leiste is not { } leiste)
            {
                return (false, "kein Bearbeiten-Modus");
            }
            var h = t.Hinweis;
            var ueber = t.Ringe.Where(e =>
            {
                var rr = (Math.Max(2 * e.Radius, KnopfAnordnung.TrefferMin) / 2) + 5;
                return new Rect(e.Mitte.X - rr, e.Mitte.Y - rr, 2 * rr, 2 * rr).Intersects(h);
            }).Select(e => e.Knopf.ToString()).ToList();
            var unterLeiste = h.Y >= leiste.Bounds.Bottom - 0.01;
            return (ueber.Count == 0 && unterLeiste && h.Width > 0,
                string.Create(inv, $"Hinweis {h}, Leiste bis {leiste.Bounds.Bottom:0.#}, liegt ueber {(ueber.Count == 0 ? "keinem Knopf" : string.Join(",", ueber))}"));
        }
        void Ziehen(Platz von, Platz nach)
        {
            seite.AnordnenDruecken(93, new Point(von.X, von.Y));
            for (var i = 1; i <= 3; i++)
            {
                seite.AnordnenZiehen(93, new Point(von.X + ((nach.X - von.X) * i / 3), von.Y + ((nach.Y - von.Y) * i / 3)));
            }
            seite.AnordnenLoslassen(93);
        }
        long finger = 4800;
        try
        {
            AllesStandard();
            seite.MenueAltFuerTests = false;
            seite.TuerenSelbstFuerTests = false;
            if (seite.Tafel is { } t0)
            {
                t0.IsVisible = false;
            }
            // N6: am PC (ohne runde Knoepfe) keine festen Sticks; Gegenprobe: am Handy beide
            seite.DaumenKnoepfeFuerTests = false;
            seite.Beschriften();
            await Warten();
            var pc = fl.StickBereich;
            var pcRing = seite.StickRing(Sticks.Seite.Links);
            seite.DaumenKnoepfeFuerTests = true;
            seite.Beschriften();
            await Warten();
            var handy = fl.StickBereich;
            Pruefe("N6 PC ohne feste Sticks (Gegenprobe Handy)", pc.FestLinks is null && pc.FestRechts is null && pcRing is null
                && handy.FestLinks is not null && handy.FestRechts is not null,
                $"PC {pc.FestLinks}/{pc.FestRechts} Ring {pcRing}, Handy {handy.FestLinks}/{handy.FestRechts}");
            var (hoechstB, hoechstH) = Hoechstgroesse(fenster);
            var erstes = true;
            foreach (var (geraet, w, h) in new[] { ("Handy quer", 915.0, 412.0), ("Tablet quer", 1280.0, 800.0) })
            {
                foreach (var faktor in new[] { 1.0, 1.6, 2.0 })
                {
                    Schrift.Anwenden(faktor);
                    fenster.Width = Math.Min(w, hoechstB);
                    fenster.Height = Math.Min(h, hoechstH);
                    seite.Beschriften();
                    await Warten();
                    var punkt = string.Create(inv, $"{geraet} {fenster.Width:0}x{fenster.Height:0} {faktor * 100:0} %");
                    var b = fl.GrundBereich;
                    var std = KnopfAnordnung.Standard(b);
                    var f0 = fl.TranslatePoint(default, seite) ?? default;
                    // N1: beide Sticks fest an ihrem Standard-Platz, der Ring ist zu sehen
                    var sb = fl.StickBereich;
                    string? StickFalsch(Knopf k, (double X, double Y, double R)? fest, Rect? ring)
                    {
                        var p = std[k];
                        var r = KnopfAnordnung.Durchmesser(k, b, 100) / 2;
                        return fest is { } f && Math.Abs(f.X - p.X) < 0.01 && Math.Abs(f.Y - p.Y) < 0.01 && Math.Abs(f.R - r) < 0.01
                            && ring is { } rg && Math.Abs(rg.Center.X - (f0.X + p.X)) < 0.6 && Math.Abs(rg.Center.Y - (f0.Y + p.Y)) < 0.6 && Math.Abs(rg.Width - (2 * r)) < 0.6
                            ? null : $"{k}: fest {fest}, Ring {ring}, Soll {P(p.X, p.Y)} r {r:0.#}";
                    }
                    var n1 = StickFalsch(Knopf.StickLinks, sb.FestLinks, seite.StickRing(Sticks.Seite.Links)) ?? StickFalsch(Knopf.StickRechts, sb.FestRechts, seite.StickRing(Sticks.Seite.Rechts));
                    Pruefe(punkt + " N1 Sticks fest sichtbar", n1 is null, n1 ?? "beide Sticks an ihrem Platz, Ring sichtbar");
                    if (faktor == 1.0 && sb.FestLinks is { } fLinks)
                    {
                        // N1: Daumen auf dem Ring greift den Stick, der Ring bleibt an seinem Platz
                        var moeglich = fl.SticksMoeglich;
                        var warum = $"feste Kamera {fl.FesteKamera}, ohne Gehen {fl.OhneGehen}, GL {fl.GlBereit}, Handy {seite.HandyOffen}, Tafel {seite.Tafel?.IsVisible}, Anordnen {seite.AnordnenAktiv}";
                        var id = ++finger;
                        var auf = new Point(fLinks.X + (fLinks.R * 0.5), fLinks.Y);
                        fl.FingerAuf(id, auf);
                        fl.FingerBewegt(id, auf + new Point(Sticks.AnfangAb + 4, 0));
                        var st = fl.StickZustand.Links;
                        var ring = seite.StickRing(Sticks.Seite.Links);
                        fl.FingerAb(id, auf + new Point(Sticks.AnfangAb + 4, 0));
                        Pruefe(punkt + " N1 Daumen auf dem Ring", moeglich && st is not null && Math.Abs(st.MitteX - fLinks.X) < 0.01 && Math.Abs(st.MitteY - fLinks.Y) < 0.01
                            && ring is { } rg && Math.Abs(rg.Center.X - (f0.X + fLinks.X)) < 0.6,
                            $"moeglich {moeglich} ({warum}), Stick {(st is null ? "keiner" : P(st.MitteX, st.MitteY))}, Ring {ring}");
                        // daneben (gleiche Haelfte unten, nicht auf einem Knopf): kein Stick, dort bleibt Antippen
                        // (unten in der linken Haelfte die erste Stelle, die weder auf einem Knopf noch auf dem Ring liegt)
                        var daneben = new Point(-1, -1);
                        var sbx = fl.StickBereich;
                        for (var yy = sbx.Hoehe - sbx.Unten - 12; yy > sbx.Hoehe / 2 && daneben.X < 0; yy -= 8)
                        {
                            for (var xx = 12.0; xx < (sbx.Breite / 2) - 12; xx += 8)
                            {
                                var weg = Math.Sqrt(((xx - fLinks.X) * (xx - fLinks.X)) + ((yy - fLinks.Y) * (yy - fLinks.Y)));
                                if (weg > fLinks.R + Sticks.FestRand + 30 && !sbx.Gesperrt(xx, yy) && Sticks.SeiteFuer(xx, yy, sbx with { FestLinks = null }) == Sticks.Seite.Links)
                                {
                                    daneben = new Point(xx, yy);
                                    break;
                                }
                            }
                        }
                        var frei = daneben.X >= 0;
                        id = ++finger;
                        fl.FingerAuf(id, daneben);
                        fl.FingerBewegt(id, daneben + new Point(Sticks.AnfangAb + 4, 0));
                        var stDaneben = fl.StickZustand.Links;
                        fl.FingerWeg(id);
                        Pruefe(punkt + " N1 daneben kein Stick", frei && stDaneben is null, $"Punkt {P(daneben.X, daneben.Y)} frei {frei}, Stick {(stDaneben is null ? "keiner" : P(stDaneben.MitteX, stDaneben.MitteY))}");
                        // N4: beide Sticks ausgeblendet: kein fester Ring, an derselben Stelle erscheint der Stick unter dem Daumen
                        AusSetzen([Knopf.StickLinks, Knopf.StickRechts]);
                        await Warten();
                        var ohne = fl.StickBereich;
                        var ringOhne = seite.StickRing(Sticks.Seite.Links);
                        id = ++finger;
                        fl.FingerAuf(id, daneben);
                        fl.FingerBewegt(id, daneben + new Point(Sticks.AnfangAb + 4, 0));
                        var stUnter = fl.StickZustand.Links;
                        fl.FingerWeg(id);
                        Pruefe(punkt + " N4 ausgeblendet unter dem Daumen", ohne.FestLinks is null && ohne.FestRechts is null && ringOhne is null
                            && stUnter is not null && Math.Abs(stUnter.MitteX - fLinks.X) > 1,
                            $"fest {ohne.FestLinks}/{ohne.FestRechts}, Ring in Ruhe {ringOhne}, Stick {(stUnter is null ? "keiner" : P(stUnter.MitteX, stUnter.MitteY))}");
                        AusSetzen([]);
                        await Warten();
                    }
                    seite.AnordnenStarten();
                    await Warten();
                    var layout = Layoutpruefung.Pruefe(seite);
                    Pruefe(punkt + " Anordnen Layout", layout.Count == 0, layout.Count == 0 ? "keine Funde" : string.Join(" | ", layout.Take(5)));
                    if (seite.AnordnenStand is not { } s0)
                    {
                        Pruefe(punkt + " Anordnen", false, "Modus nicht offen");
                        continue;
                    }
                    if (erstes)
                    {
                        // N2: linken Stick in die rechte Haelfte ziehen (Nico 2a) und auf 120 %; nach „Fertig“ steht er im Spiel dort
                        var von = s0.Lagen[Knopf.StickLinks];
                        var ziel = KnopfAnordnung.NaechsteErlaubte(s0.Lagen, Knopf.StickLinks, new Platz(b.Breite * 0.6, b.Oben + ((b.Hoehe - b.Oben) * 0.45), 100), b, ohneStick: false, aus: new HashSet<Knopf>());
                        if (ziel is { } z)
                        {
                            Ziehen(von, z);
                        }
                        seite.AnordnenWaehlen(Knopf.StickLinks);
                        var gross = new[] { 120, 115, 110, 105 }.FirstOrDefault(seite.AnordnenGroesse);
                        var entwurf = seite.AnordnenStand!.Value.Lagen[Knopf.StickLinks];
                        seite.AnordnenEnde(true);
                        await Warten();
                        var fest = fl.StickBereich.FestLinks;
                        var r120 = KnopfAnordnung.Durchmesser(Knopf.StickLinks, b, entwurf.Prozent) / 2;
                        var gespeichert = KnopfAnordnung.Lesen(Programm.Zustand.Werte);
                        Pruefe(punkt + " N2 Stick verschoben und groesser", ziel is not null && gross > 100 && entwurf.X > b.Breite / 2 && fest is { } fs
                            && Math.Abs(fs.X - entwurf.X) < 0.01 && Math.Abs(fs.Y - entwurf.Y) < 0.01 && Math.Abs(fs.R - r120) < 0.01
                            && gespeichert.TryGetValue("quer", out var gq) && gq.ContainsKey(Knopf.StickLinks) && !gespeichert.ContainsKey("hoch"),
                            string.Create(inv, $"Ziel {ziel}, Groesse {gross} %, Entwurf {P(entwurf.X, entwurf.Y)}, im Spiel {fest}, gespeichert {string.Join("/", gespeichert.Keys)}"));
                        // Gegenprobe N2: auf einen Knopf gezogen wird der Stick rot und springt zurueck
                        seite.AnordnenStarten();
                        await Warten();
                        var s2 = seite.AnordnenStand!.Value;
                        var stickVor = s2.Lagen[Knopf.StickRechts];
                        seite.AnordnenDruecken(93, new Point(stickVor.X, stickVor.Y));
                        seite.AnordnenZiehen(93, new Point(s2.Lagen[Knopf.Springen].X, s2.Lagen[Knopf.Springen].Y));
                        var rot = seite.AnordnenStand!.Value.Fehler;
                        seite.AnordnenLoslassen(93);
                        Pruefe(punkt + " N2 Gegenprobe Stick auf Knopf", rot != KnopfAnordnung.Fehler.Keiner && seite.AnordnenStand!.Value.Lagen[Knopf.StickRechts] == stickVor,
                            $"Fehler {rot}, zurueck {seite.AnordnenStand!.Value.Lagen[Knopf.StickRechts] == stickVor}");
                        seite.AnordnenStandardSetzen();
                        seite.AnordnenEnde(true);
                        await Warten();
                        // N3: jeder Knopf und jeder Stick einzeln aus (gespeichert, im Spiel weg, kein Tipp) und wieder ein
                        foreach (var k in KnopfAnordnung.MitSticks)
                        {
                            var lage = KnopfAnordnung.Standard(fl.GrundBereich)[k];
                            seite.AnordnenStarten();
                            await Warten();
                            seite.AnordnenWaehlen(k);
                            var umgeschaltet = seite.AnordnenAusblendenUmschalten();
                            await Warten();
                            var satz = (seite.AnordnenTeile.Hinweis?.Child as TextBlock)?.Text ?? "";
                            var folge = k switch
                            {
                                Knopf.Springen => SpielProbeTexte.AusFolgeSpringen,
                                Knopf.Knien => SpielProbeTexte.AusFolgeKnien,
                                Knopf.Liegen => SpielProbeTexte.AusFolgeLiegen,
                                Knopf.Handlung => SpielProbeTexte.AusFolgeHandlung,
                                Knopf.Ich => SpielProbeTexte.AusFolgeIch,
                                Knopf.Telefon => SpielProbeTexte.AusFolgeTelefon,
                                _ => SpielProbeTexte.AusFolgeStick,
                            };
                            var alleSichtbar = seite.AnordnenAlleEinblendenSichtbar;
                            seite.AnordnenEnde(true);
                            await Warten();
                            var aus = KnopfAnordnung.AusLesen(Programm.Zustand.Werte);
                            var knopf = Echt(k);
                            var seiteStick = k == Knopf.StickLinks ? Sticks.Seite.Links : Sticks.Seite.Rechts;
                            var weg = KnopfAnordnung.IstStick(k)
                                ? fl.StickBereich.Fest(seiteStick) is null && seite.StickRing(seiteStick) is null
                                : knopf is { IsVisible: false } && !(seite.InputHitTest(new Point(f0.X + lage.X, f0.Y + lage.Y)) is Visual v && (ReferenceEquals(v, knopf) || knopf.IsVisualAncestorOf(v)));
                            Pruefe(punkt + $" N3 N5 {k} ausgeblendet", umgeschaltet && satz.Contains(folge, StringComparison.Ordinal) && alleSichtbar
                                && aus.SetEquals([k]) && weg, $"umgeschaltet {umgeschaltet}, Satz \"{satz}\", Alle einblenden {alleSichtbar}, gespeichert {string.Join(",", aus)}, im Spiel weg {weg}");
                            // wieder einblenden (Gegenprobe: im Spiel wieder da)
                            seite.AnordnenStarten();
                            await Warten();
                            seite.AnordnenWaehlen(k);
                            var ein = seite.AnordnenAusblendenUmschalten();
                            seite.AnordnenEnde(true);
                            await Warten();
                            var da = KnopfAnordnung.IstStick(k) ? fl.StickBereich.Fest(seiteStick) is not null && seite.StickRing(seiteStick) is not null : knopf is { IsVisible: true };
                            Pruefe(punkt + $" N3 {k} wieder eingeblendet", ein && da && KnopfAnordnung.AusLesen(Programm.Zustand.Werte).Count == 0,
                                $"eingeblendet {ein}, im Spiel {da}, gespeichert {string.Join(",", KnopfAnordnung.AusLesen(Programm.Zustand.Werte))}");
                        }
                        seite.AnordnenStarten();
                        await Warten();
                    }
                    // Z1: alle sechs Knoepfe und beide Sticks ausgeblendet: „ausgeblendet“ steht ganz im Knopf bzw. Ring und im Bild
                    foreach (var k in KnopfAnordnung.MitSticks)
                    {
                        seite.AnordnenWaehlen(k);
                        seite.AnordnenAusblendenUmschalten();
                    }
                    seite.AnordnenWaehlen(null);
                    await Warten();
                    var z1 = TexteFalsch();
                    var zahlTexte = seite.AnordnenTexteFuerTests?.Texte.Count ?? 0;
                    Pruefe(punkt + " Z1 Text ausgeblendet ganz im Knopf und im Bild", z1 is null && zahlTexte == 8, z1 ?? $"{zahlTexte} Texte, alle im Knopf und im Bild");
                    var z1pixel = TextPixelFalsch(false);
                    Pruefe(punkt + " Z1 Bildpunkte Text ganz in der Pille", z1pixel is null, z1pixel ?? $"{zahlTexte} Texte gezeichnet, jeder Bildpunkt in seiner Pille und in der Flaeche");
                    var z1pixelAlt = TextPixelFalsch(true);
                    Pruefe(punkt + " Z1 Bildpunkte Gegenprobe (Text um die halbe Breite verschoben wie im ersten Bau)", z1pixelAlt is not null, z1pixelAlt ?? "Gegenprobe findet nichts");
                    seite.AusTextAltFuerTests = true;
                    var z1alt = TexteFalsch();
                    seite.AusTextAltFuerTests = false;
                    Pruefe(punkt + " Z1 Gegenprobe (Text unter dem Knopf wie im Entwurf)", z1alt is not null, z1alt ?? "Gegenprobe findet nichts");
                    // Z2: Springen gewaehlt (langer Hinweis), alle ausgeblendet
                    seite.AnordnenWaehlen(Knopf.Springen);
                    await Warten();
                    var (frei1, wert1) = HinweisFrei();
                    Pruefe(punkt + " Z2 Hinweis frei (alle ausgeblendet)", frei1, wert1);
                    // N5: „Alle einblenden“ holt alle zurueck (der Knopf verschwindet danach)
                    var alle = seite.AnordnenAlleEinblenden();
                    await Warten();
                    Pruefe(punkt + " N5 Alle einblenden", alle && seite.AnordnenTexteFuerTests is { } te && te.Ringe.All(e => !e.Aus) && !seite.AnordnenAlleEinblendenSichtbar,
                        $"alle {alle}, ausgeblendet {seite.AnordnenTexteFuerTests?.Ringe.Count(e => e.Aus)}");
                    // Z2 mit Gegenprobe: die Handlung genau an die Wunschstelle des Hinweises ziehen; die alte Regel legt den Hinweis
                    // darueber, die neue nie
                    // (die alte Stelle zuerst ablesen: Springen ausgeblendet, langer Hinweis)
                    seite.AnordnenWaehlen(Knopf.Springen);
                    seite.AnordnenAusblendenUmschalten();
                    seite.HinweisAltFuerTests = true;
                    var alt = seite.AnordnenTexteFuerTests?.Hinweis ?? default;
                    seite.HinweisAltFuerTests = false;
                    var s3 = seite.AnordnenStand!.Value;
                    var wunsch = new Platz(alt.Center.X - f0.X, alt.Center.Y - f0.Y, 100);
                    var hz = KnopfAnordnung.NaechsteErlaubte(s3.Lagen, Knopf.Handlung, wunsch, b, ohneStick: false, aus: new HashSet<Knopf> { Knopf.Springen });
                    if (hz is { } hzz)
                    {
                        Ziehen(s3.Lagen[Knopf.Handlung], hzz);
                    }
                    seite.AnordnenWaehlen(Knopf.Springen);
                    await Warten();
                    var (frei2, wert2) = HinweisFrei();
                    Pruefe(punkt + " Z2 Hinweis frei (Handlung in der Mitte)", frei2, wert2);
                    seite.HinweisAltFuerTests = true;
                    var (frei3, wert3) = HinweisFrei();
                    seite.HinweisAltFuerTests = false;
                    Pruefe(punkt + " Z2 Gegenprobe (alte Stelle liegt ueber dem Knopf)", !frei3, wert3);
                    // N5: „Standard“ holt auch die ausgeblendeten zurueck (Nico 5a)
                    seite.AnordnenStandardSetzen();
                    await Warten();
                    var nachStandard = seite.AnordnenTexteFuerTests;
                    Pruefe(punkt + " N5 Standard holt ausgeblendete zurueck", nachStandard is { } ns && ns.Ringe.All(e => !e.Aus) && seite.AnordnenStand is { } s4
                        && KnopfAnordnung.IstStandard(s4.Lagen, b), $"ausgeblendet {nachStandard?.Ringe.Count(e => e.Aus)}");
                    seite.AnordnenEnde(false);
                    await Warten();
                    erstes = false;
                }
            }
            // Schalter in Optionen > Steuerung (Nico 3a): gleicher Wert wie „Ausblenden“ im Anordnen, gespeichert
            var vorher = OptionenSeite.KnoepfeAnordnenFuerTests;
            OptionenSeite.KnoepfeAnordnenFuerTests = true;
            try
            {
                var opt = new OptionenSeite(knoepfeAnordnen: () => { });
                var schalter = opt.SticksSchalter;
                var gehen = schalter.FirstOrDefault(e => e.Art == Knopf.StickLinks).Schalter;
                var drehen = schalter.FirstOrDefault(e => e.Art == Knopf.StickRechts).Schalter;
                var anfangs = gehen?.IsChecked == true && drehen?.IsChecked == true;
                if (gehen is not null)
                {
                    gehen.IsChecked = false;
                }
                var ausNach = KnopfAnordnung.AusLesen(Programm.Zustand.Werte);
                var sichtbarNach = KnopfAnordnung.StickSichtbar(Knopf.StickLinks);
                seite.AnordnenStarten();
                await Warten();
                var imAnordnen = seite.AnordnenTexteFuerTests?.Ringe.FirstOrDefault(e => e.Knopf == Knopf.StickLinks).Aus ?? false;
                seite.AnordnenWaehlen(Knopf.StickLinks);
                seite.AnordnenAusblendenUmschalten();
                seite.AnordnenEnde(true);
                await Warten();
                opt.SticksSchalterAuffrischenFuerTests();
                var zurueck = gehen?.IsChecked == true;
                Pruefe("Schalter Stick zum Gehen = Ausblenden", schalter.Count == 2 && anfangs && ausNach.SetEquals([Knopf.StickLinks]) && !sichtbarNach && imAnordnen
                    && zurueck && KnopfAnordnung.AusLesen(Programm.Zustand.Werte).Count == 0,
                    $"Schalter {schalter.Count}, anfangs an {anfangs}, aus gespeichert {string.Join(",", ausNach)}, im Anordnen ausgeblendet {imAnordnen}, nach Einblenden im Anordnen Schalter an {zurueck}");
            }
            finally
            {
                OptionenSeite.KnoepfeAnordnenFuerTests = vorher;
            }
        }
        finally
        {
            if (seite.AnordnenAktiv)
            {
                seite.AnordnenEnde(false);
            }
            seite.AusTextAltFuerTests = false;
            seite.HinweisAltFuerTests = false;
            AllesStandard();
            Schrift.Anwenden(schriftVorher);
            seite.DaumenKnoepfeFuerTests = null;
            seite.MenueAltFuerTests = true;
            seite.TuerenSelbstFuerTests = true;
            fenster.Width = breiteVorher;
            fenster.Height = hoeheVorher;
            fenster.MinWidth = minB;
            fenster.MinHeight = minH;
            if (seite.Tafel is { } t1)
            {
                t1.IsVisible = tafelVorher;
            }
            seite.Beschriften();
            await ansicht.BildFertigAsync();
        }
        return funde;
    }
}

/// <summary>Start-Test Z1: zeichnet nur die Texte des Anordnens (wie <c>SpielSeite.AnordnenBild</c>), um <c>rand</c> verschoben.</summary>
internal sealed class TexteBild(IReadOnlyList<SpielSeite.AnordnenBild.Text> texte, bool alt, double rand) : Control
{
    public override void Render(DrawingContext context)
    {
        using (context.PushTransform(Matrix.CreateTranslation(rand, rand)))
        {
            SpielSeite.AnordnenBild.TexteZeichnen(context, texte, alt);
        }
    }
}
