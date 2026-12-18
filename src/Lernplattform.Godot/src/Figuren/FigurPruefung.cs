// A 1.62.0 (Weisung P12-861 Schritt E1: "pruef_sicht (Haut, Frisur, Durchstich) als Test"): feste Pruefung der fertigen
// Figurteile, so zusammengesetzt wie im Spiel (FigurModell aus res://figuren):
//  1. sichtbare Haut je Koerper und Kleidung = Soll (FigurSoll.Sichtbar, Bezug B2P-19 Bild 03/05 und B2P-26; P12-852)
//  2. Frisur: unter der Kapuze die Kapuzen-Fassung, sonst die Frisur unveraendert (P12-858)
//  3. Durchstich (P12-855): in jeder Bewegung des Spiels und jedem Bild (30 je s) keine Haar- oder Kopf-Ecke mehr als 2 mm
//     ausserhalb der Kopfbedeckung, je Koerper, Frisur und Bart; Gegenprobe mit der rohen Frisur unter der Kapuze muss rot sein
//  4. Bewegungen und Fusshoehen vollstaendig; Fernfassung kleiner als die Nahfassung
//  5. Durchblick (P12-873 Fund 1): kein Loch in der Kleidung (Randschleife bis FigurNetz.LochEcken Ecken und
//     FigurNetz.LochGroesse ohne Haut darin; ein Loch ist in jeder Haltung dasselbe), nah und fern; Gegenprobe: das Loch der
//     Quelle (Peasant-Hose Mann hinten Mitte) wieder auf, muss als Loch zaehlen
//  6. Haaransatz (A 1.64.0, P12-909/910): unter der Kapuze keine Haarinseln und keine Hautsplitter, jede Frisur, von vorn und
//     schraeg (FigurHaaransatzPruefung); Gegenproben Fleck und Ring muessen rot sein
// Schreibt einen Bericht (JSON), den der Test FigurTeileTests gegen Soll und Pruefsummen der Dateien liest.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurPruefung
{
    /// <summary>
    /// A 1.65.0 (B2P-44 Baustein 3, Teilpruefung): nur diese Abschnitte (null = alle). Eine Teilpruefung schreibt "teil" in den Bericht
    /// und endet nie mit "FIGUREN OK" (eingecheckt wird nur der Bericht der vollen Pruefung, FigurTeileTests).
    /// </summary>
    private static HashSet<string>? _teile;

    private static bool Teil(string name) => _teile is null || _teile.Contains(name);

    /// <summary>
    /// Weisung L-67 M4 (Nico 16.12.2026): die Pruefung laeuft in godot_spiel auf 3 Rechnern (Teilpruefungen, je Teil gleiche
    /// Pruefungen und Grenzen) und FigurPruefungZusammen setzt daraus den vollen Bericht und die eine FIGUREN-Zeile zusammen.
    /// "kern" = die Bloecke ohne eigenen Abschnitt (Fusshoehen, figuren, durchstich, gegenproben), "arm_mann"/"arm_frau" = Durchstich
    /// Arm je Koerper. Je Abschnitt
    /// merkt sich die Pruefung die roten Zeilen in Reihenfolge (nur der Teilbericht schreibt sie, der volle Bericht bleibt gleich).
    /// </summary>
    private static (string Schluessel, string Ubc)[] KernKoerper() => Teil("kern") ? FigurTabelle.Koerper : [];

    private static List<string> _rot = [];
    private static readonly List<(string Name, List<string> Rot)> _rotJe = [];
    private static int _rotBis;
    private static readonly System.Diagnostics.Stopwatch _uhr = new();

    /// <summary>Rote Zeilen seit der letzten Grenze gehoeren zu <paramref name="name"/>; die Zeit des Abschnitts steht im Log.</summary>
    private static void Grenze(string name)
    {
        _rotJe.Add((name, _rot.Skip(_rotBis).ToList()));
        _rotBis = _rot.Count;
        if (Teil(name == "kern_2" ? "kern" : name)) { GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG zeit {name}: {_uhr.Elapsed.TotalSeconds:0.0} s")); }
        _uhr.Restart();
    }

    /// <summary>Ein Abschnitt des Berichts (in der Teilpruefung leer, wenn nicht gewaehlt).</summary>
    private static string Abschnitt(string name, Func<string> bericht)
    {
        var text = Teil(name) ? bericht() : "";
        Grenze(name);
        return text;
    }

    public static bool Ausfuehren(Node wurzel, string bericht, string? teile = null, string? kleidungen = null)
    {
        _teile = teile is null ? null : new HashSet<string>(teile.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), StringComparer.Ordinal);
        FigurTabelle.NurKleidungen.Value = kleidungen?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var teilpruefung = _teile is not null || kleidungen is not null;
        var rot = new List<string>();
        _rot = rot;
        _rotJe.Clear();
        _rotBis = 0;
        _uhr.Restart();
        var sb = new StringBuilder();
        sb.Append("{\"format\":1");
        // Pruefsummen der Dateien (der Test vergleicht sie mit den eingecheckten Dateien: Bericht passt zu den Teilen)
        sb.Append(",\n\"dateien\":{");
        sb.Append(string.Join(",", FigurTabelle.Dateien().Select(d => $"\n \"{d}\":\"{Sha(d)}\"")));
        sb.Append("}");
        var bew = GD.Load<PackedScene>($"res://{FigurTabelle.Ordner}/bewegungen.glb").Instantiate<Node3D>();
        var ap = bew.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        var liste = ap.GetAnimationList().Select(x => x.ToString()).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var soll = FigurTabelle.Bewegungen.OrderBy(x => x, StringComparer.Ordinal).ToArray();
        if (!liste.SequenceEqual(soll)) { rot.Add($"Bewegungen {string.Join(",", liste)} statt {string.Join(",", soll)}"); }
        sb.Append(",\n\"bewegungen\":[").Append(string.Join(",", liste.Select(x => $"\"{x}\""))).Append(']');
        var daten = FigurModell.Tabelle();
        foreach (var (k, _) in KernKoerper())
        {
            foreach (var n in FigurTabelle.Bewegungen)
            {
                var a = ap.GetAnimation(n);
                var bilder = Math.Max(1, (int)Math.Round(a.Length * FigurTabelle.FussBilderJeS)) + 1;
                if (!daten.Fuss[k].TryGetValue(n, out var w) || w.Length != bilder) { rot.Add($"Fusshoehe {k} {n}: {(w is null ? "fehlt" : w.Length + " Bilder")} statt {bilder}"); }
            }
        }
        // 1. und 4.: Haut, Frisur und Dreiecke je Figur
        sb.Append(",\n\"figuren\":[");
        var erst = true;
        foreach (var (k, _) in KernKoerper())
        {
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                var nah = FigurModell.Bauen(k, kl, "lang", false, false);
                var fern = FigurModell.Bauen(k, kl, "lang", false, true);
                var sichtbar = Sichtbar(nah);
                var sollS = FigurSoll.Sichtbar(k, kl);
                if (!sichtbar.SetEquals(sollS)) { rot.Add($"Haut {k} {kl}: {string.Join(",", sichtbar.Order())} statt {string.Join(",", sollS.Order())}"); }
                var haar = string.Join(",", nah.Haar.Select(m => m.Name.ToString()));
                var sollH = FigurTabelle.MitKapuze(kl) ? "Haar_kapuze" : "Haar";
                if (haar != sollH) { rot.Add($"Frisur {k} {kl}: {haar} statt {sollH}"); }
                if (FigurTabelle.MitKapuze(kl) != nah.Kopfbedeckung.Any()) { rot.Add($"Kopfbedeckung {k} {kl}: {string.Join(",", nah.Kopfbedeckung.Select(m => m.Name))}"); }
                var loecher = Loecher(nah) + Loecher(fern);
                if (loecher > 0) { rot.Add($"Durchblick {k} {kl}: {loecher} Loecher in der Kleidung"); }
                if (fern.Dreiecke >= nah.Dreiecke) { rot.Add($"Fernfassung {k} {kl}: {fern.Dreiecke} nicht kleiner als {nah.Dreiecke}"); }
                // P12-881 Fund 5: Wimpern als eigene dunkle Flaeche im Brauen-Netz (nah und fern), Brauen bleiben Haar
                foreach (var mm in new[] { nah, fern })
                {
                    var brauen = mm.Haut.FirstOrDefault(x => x.Name.ToString() is "Eyebrows" or "Eyebrows_fern");
                    var wimpern = brauen?.Mesh is { } bm ? FigurWimpern.Dreiecke(bm) : 0;
                    var matW = brauen?.Mesh is { } b2 && b2.GetSurfaceCount() > 1 ? b2.SurfaceGetMaterial(1)?.ResourceName ?? "" : "";
                    var matB = brauen?.Mesh?.SurfaceGetMaterial(0)?.ResourceName ?? "";
                    if (wimpern == 0 || !matW.Contains("_MI_Wimpern", StringComparison.Ordinal) || !matB.Contains("Hair", StringComparison.Ordinal))
                    {
                        rot.Add($"Wimpern {k} {kl}: {wimpern} Dreiecke, Material {matW}, Brauen {matB}");
                    }
                }
                sb.Append(erst ? "\n" : ",\n").Append(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"sichtbar\":[{string.Join(",", sichtbar.Order().Select(x => $"\"{x}\""))}],\"frisur\":\"{haar}\",\"dreiecke_nah\":{nah.Dreiecke},\"dreiecke_fern\":{fern.Dreiecke},\"skala\":{nah.Skala:0.000000},\"loecher\":{loecher}}}");
                erst = false;
                GD.Print($"FIGURPRUEFUNG figur {k} {kl} sichtbar={string.Join(",", sichtbar.Order())} frisur={haar} dreiecke nah {nah.Dreiecke} fern {fern.Dreiecke} loecher {loecher}");
                nah.Wurzel.Free();
                fern.Wurzel.Free();
            }
        }
        sb.Append("]");
        // 3.: Durchstich unter der Kapuze in allen Bewegungen
        sb.Append(",\n\"durchstich\":[");
        erst = true;
        foreach (var (k, _) in KernKoerper())
        {
            foreach (var (f, _) in FigurTabelle.Frisuren(k))
            {
                var m = f == "bart" ? FigurModell.Bauen(k, "ranger", null, true, false) : FigurModell.Bauen(k, "ranger", f, false, false);
                wurzel.AddChild(m.Wurzel);
                var (bilder, rotB, maxCm, ecken) = Durchstich(m, ap);
                wurzel.RemoveChild(m.Wurzel);
                if (bilder == 0 || rotB > 0) { rot.Add($"Durchstich {k} {f}: {rotB} von {bilder} Bildern, bis {maxCm:0.0} cm"); }
                sb.Append(erst ? "\n" : ",\n").Append(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"frisur\":\"{f}\",\"bilder\":{bilder},\"rot\":{rotB},\"ecken\":{ecken},\"max_cm\":{maxCm:0.00}}}");
                erst = false;
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG durchstich {k} {f}: bilder {bilder} rot {rotB} ecken {ecken} max {maxCm:0.00} cm"));
                m.Wurzel.Free();
            }
        }
        sb.Append("]");
        Grenze("kern");
        // A 1.63.0 (Weisung P12-902 Punkt 1): Ich-Sicht dreht die ganze Figur, nie Kopf, Haar, Kapuze oder Kragen im Bild
        // (FigurIchPruefung, mit Gegenprobe Stand A 1.62.0)
        sb.Append(",\n\"ich_sicht\":[\n").Append(Abschnitt("ich_sicht", () => FigurIchPruefung.Bericht(wurzel, rot))).Append(']');
        // A 1.64.0 (Weisung P12-913 Punkt 1): Schalter „Kamera wackelt in der Ich-Sicht beim Laufen“ aus = Auge ruhig, Gegenprobe an wackelt
        sb.Append(",\n\"ich_ruhig\":[\n").Append(Abschnitt("ich_ruhig", () => FigurIchRuhigPruefung.Bericht(wurzel, rot))).Append(']');
        // A 1.65.0 (Weisung P12-937 F2): Vorschau im Kaufhaus zeigt die Vorderseite (pendelt), Gegenprobe Drehung rundum zeigt den Ruecken
        sb.Append(",\n\"vorschau\":[\n").Append(Abschnitt("vorschau", () => FigurVorschauPruefung.Bericht(wurzel, rot))).Append(']');
        // A 1.63.0 (Weisung P12-902 Punkt 2b): Beine passen zum Tempo (Takt, kein Rutschen), Gegenprobe Mischung bis A 1.62.0
        sb.Append(",\n\"gang\":[\n").Append(Abschnitt("gang", () => FigurGangPruefung.Bericht(wurzel, rot))).Append(']');
        // A 1.63.0 (Weisung P12-897/899 Punkt 2): Nacken von hinten ohne dunkles Band in allen Bewegungen, Gegenprobe ohne Halshaut
        sb.Append(",\n\"nacken\":[\n").Append(Abschnitt("nacken", () => FigurNackenPruefung.Bericht(wurzel, ap, rot))).Append(']');
        // A 1.64.0 (Weisung P12-909/910, Nico 14.12.2026): Haaransatz unter der Kapuze ohne Haarinseln und Hautsplitter, alle Frisuren
        sb.Append(",\n\"haaransatz\":[\n").Append(Abschnitt("haaransatz", () => FigurHaaransatzPruefung.Bericht(wurzel, ap, rot))).Append(']');
        // A 1.64.0 (Weisung P12-925 K1): Farbe der Kleidung von vorn im Licht der Figur gleich der gewaehlten Farbe, Gegenprobe Licht bis A 1.64.0
        sb.Append(",\n\"farbe\":[\n").Append(Abschnitt("farbe", () => FigurFarbPruefung.Bericht(rot))).Append(']');
        // A 1.64.0 (Weisung P12-929 Nachtrag: "Gilt fuer Spielfigur und Leute in der Stadt"): Leute (zusammengelegtes Netz, nah und fern) und
        // Wartende zeigen die gewaehlte Haut-, Haar-, Bart- und Kleidungsfarbe, Gegenprobe Licht bis A 1.64.0
        sb.Append(",\n\"leute_farbe\":[\n").Append(Abschnitt("leute_farbe", () => FigurLeuteFarbPruefung.Bericht(rot))).Append(']');
        // A 1.64.0 (Weisung P12-917 Punkt 6): ein Hautton fuer Gesicht, Hals und Haende, Gegenprobe Textur der Quelle
        sb.Append(",\n\"hautton\":[\n").Append(Abschnitt("hautton", () => FigurHautTon.Bericht(rot))).Append(']');
        // A 1.64.0 (Weisung P12-925 K3): kein Unterteil sticht mitten im Oberteil durch, alle Bewegungen, Gegenprobe Stueck im Stoff
        sb.Append(",\n\"oberteil\":[\n").Append(Abschnitt("oberteil", () => FigurOberteilPruefung.Bericht(wurzel, ap, rot))).Append(']');
        // A 1.64.0 (Weisung P12-925 K2): Radlerhose unter Rock und Kleid im Stehen und Gehen nie zu sehen, Gegenprobe gesetzter Strahl
        sb.Append(",\n\"radler\":[\n").Append(Abschnitt("radler", () => FigurOberteilPruefung.RadlerBericht(wurzel, ap, rot))).Append(']');
        // A 1.65.0 Teil 6 (Nico 16.12.2026 05:46 MEZ): Bein im Rock: kein Bein sticht durch Rock oder Kleid, die Schnittkante der Bein-Haut
        // kommt nie aus dem Rock, alle Bewegungen (30 Bilder je s), Gegenproben Bein 1 cm aussen und ohne Rock
        sb.Append(",\n\"rock\":[\n").Append(Abschnitt("rock", () => FigurRockPruefung.Bericht(wurzel, ap, rot))).Append(']');
        // A 1.64.0 (Weisung P12-927 Nachtrag): kein gezackter Saum (Hals, Bund, Aermel, Hosensaum), alle Kleidungen und Bewegungen
        sb.Append(",\n\"saum\":[\n").Append(Abschnitt("saum", () => FigurSaumPruefung.Bericht(wurzel, ap, rot))).Append(']');
        // A 1.64.0 (Weisung P12-927 F-03/04): keine Haut zwischen Hosensaum und Schuh, alle Kleidungen mit langer Hose und Bewegungen
        sb.Append(",\n\"knoechel\":[\n").Append(Abschnitt("knoechel", () => FigurKnoechelPruefung.Bericht(wurzel, ap, rot))).Append(']');
        // A 1.65.0 Teil 7 (Weisung P12-948 K1): kein Saegezahn an der Kante Schuh/Sohle, alle Kleidungen mit eigener Sohle und Bewegungen,
        // Gegenprobe jede zweite Rand-Ecke 1 cm nach innen
        sb.Append(",\n\"schuhrand\":[\n").Append(Abschnitt("schuhrand", () => FigurSchuhRand.Bericht(wurzel, ap, rot))).Append(']');
        // A 1.65.0 Teil 8 (Weisung P12-951 Punkt 1, Nico 12:46 MEZ): Stoff-Rueckseiten werden hell beleuchtet; dafuer prueft das Netz, dass
        // sich kein Stoff selbst tiefer als 2 mm ueberlappt, alle Kleidungen und Bewegungen, Gegenprobe Ecke 5 mm hinter ein nahes Dreieck
        sb.Append(",\n\"selbst\":[\n").Append(Abschnitt("selbst", () => FigurSelbstUeberlappung.Bericht(wurzel, ap, rot))).Append(']');
        // A 1.65.0 (Weisung P12-939 Punkt 3, Nico-Fund 15.12.): Gesaess bleibt in allen Bewegungen (Huefte von der Seite nicht flach),
        // alle Kleidungen (Zeilen "gesaess" des Bauberichts), Gegenprobe Gewichte der Quelle
        sb.Append(",\n\"huefte\":[\n").Append(Abschnitt("huefte", () => FigurHueftePruefung.Bericht(rot))).Append(']');
        // A 1.68.0 Teil 17 (Nico 22:25 MEZ, Blick unter den Blazer beim Liegen): unter dem Saum jedes Oberteils hoechstens 20 cm frei
        // (Futter-Deckel), alle Kleidungen (Zeilen "blick-saum" des Bauberichts), Gegenprobe ohne Deckel beim Hosenanzug rot
        sb.Append(",\n\"blicksaum\":[\n").Append(Abschnitt("blicksaum", () => FigurBlickSaumPruefung.Bericht(rot))).Append(']');
        sb.Append(",\n\"hoseknick\":[\n").Append(Abschnitt("hoseknick", () => FigurHoseKnickPruefung.Bericht(rot))).Append(']');
        // A 1.65.0 Teil 10 (Weisung P12-956 T1-T4): kein Schritt-Lappen (Hose kreuzt die Mitte nicht tief unter dem Koerper-Schritt), alle
        // Kleidungen (Zeilen "schritt" des Bauberichts) und Bewegungen, Gegenprobe Netze der Quelle
        // A 1.65.0 Teil 10 (Nico 16.12. 17:33 MEZ Anhalten aus dem Rennen, Fund Schuhe beim Sitzen/Hocken): Uebergaenge mit der echten Spielfigur
        sb.Append(",\n\"uebergang\":[\n").Append(Abschnitt("uebergang", () => FigurUebergangPruefung.Bericht(wurzel, rot))).Append(']');
        sb.Append(",\n\"liegen\":[\n").Append(Abschnitt("liegen", () => FigurLiegenPruefung.Bericht(wurzel, rot))).Append(']');
        // A 1.68.0 Teil 18 (Funde Probe-Video Aufstehen v2): Aufstehen aus dem Liegen im Bett und am Boden ohne Sprung, nichts unter
        // Boden/Matratze, am Ende an der Steh-Stelle; Gegenprobe Ablauf Teil 17
        sb.Append(",\n\"aufstehen\":[\n").Append(Abschnitt("aufstehen", () => FigurAufstehenPruefung.Bericht(wurzel, rot))).Append(']');
        sb.Append(",\n\"handsitz\":[\n").Append(Abschnitt("handsitz", () => FigurHandSitzPruefung.Bericht(wurzel, rot))).Append(']');
        sb.Append(",\n\"schritt\":[\n").Append(Abschnitt("schritt", () => FigurSchrittPruefung.Bericht(rot))).Append(']');
        // A 1.64.0 (Weisung P12-918 Punkt 8): zwischen Hand und Buendchen kein Loch (kein Hintergrund, keine Hose), alle Kleidungen und
        // Bewegungen, Gegenprobe ohne Unterarm-Haut (Stand bis A 1.63.0)
        // A 1.65.0 (Weisung P12-946 Punkt 2): Buendchen ohne Zacken im Umriss, alle Kleidungen mit langen Aermeln und Bewegungen,
        // Gegenprobe jede zweite Ecke 2 cm nach aussen
        sb.Append(",\n\"buendchen\":[\n").Append(Abschnitt("buendchen", () => FigurBuendchenPruefung.Bericht(wurzel, ap, rot))).Append(']');
        // A 1.66.0 Teil 15 (Nico-Fund 17.12.2026 20:00 MEZ, P12-992): Aermel steht nicht ab (Median Stoff - Haut je Armstueck in Ruhe),
        // Gegenprobe Aermel 15 mm weiter
        sb.Append(",\n\"aermel_weite\":[\n").Append(Abschnitt("aermel_weite", () => FigurAermelWeitePruefung.Bericht(wurzel, rot))).Append(']');
        sb.Append(",\n\"hand_luecke\":[\n").Append(Abschnitt("hand_luecke", () => FigurHandLueckePruefung.Bericht(wurzel, ap, rot))).Append(']');
        // P12-885 (Nico B2P-34a F2 = a): Durchstich Arm: die Haut des Unterarms reicht 6 cm in den Aermel; in keiner Bewegung
        // und keinem Bild (30 je s) liegt eine Haut-Ecke mehr als 2 mm ausserhalb des Aermels (je Figur mit freiem Unterarm, FigurAermel)
        sb.Append(",\n\"durchstich_arm\":[");
        erst = true;
        // L-67 M4: der laengste Block (rund 40 % der Pruefung) je Koerper ein eigener Teil "arm_<koerper>"
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            if (!Teil("arm_" + k)) { Grenze("arm_" + k); continue; }
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                var m = FigurModell.Bauen(k, kl, "kurz", false, false);
                // freier Oberarm (Kleid ohne Aermel): kein Aermel ueber dem Unterarm, nichts zu pruefen
                if (!Sichtbar(m).Contains("unterarm") || Sichtbar(m).Contains("oberarm")) { m.Wurzel.Free(); continue; }
                wurzel.AddChild(m.Wurzel);
                var (bilder, rotB, maxCm, ecken, _) = DurchstichArm(m, ap, 0f);
                // Gegenprobe: dieselbe Haut 1 cm dicker (radial) muss in den Bewegungen durch den Aermel stechen (Pruefung sieht den Fehler)
                // A 1.63.0: die Kleidung der Kleidungswelle sitzt lockerer und ihre Haut ist eingezogen (FigurHautKw), 1 cm reicht dort nicht
                // hinaus; dann 2, 3 und 4 cm (die kleinste Probe, die rot wird, steht im Bericht; rot bleibt rot)
                // A 1.65.0 (bekannt_rot leeren, P12-934): der Alltag-Pullover kommt seit A 1.64.0 auch aus der Kleidungswelle
                // (quellen_kw_alltag, lockerer Sitz, eingezogene Haut): dieselbe Stufung 1..4 cm wie bei den KW-Kleidungen
                var lockerSitz = FigurTabelle.IstKw(kl) || kl == "alltag";
                var probeCm = 1;
                var (_, rotG, maxG, _, _) = DurchstichArm(m, ap, 0.01f);
                while (rotG == 0 && lockerSitz && probeCm < 4) { probeCm++; (_, rotG, maxG, _, _) = DurchstichArm(m, ap, probeCm / 100f); }
                // Gegenprobe P12-893 (B2P-37 F1 = a, zeigt, dass die Unterarm-Achse nicht lockert): die Haut, die im Bild unter dem
                // Aermel liegt (hinter der Aermel-Ecke, nicht vor dem Saum), 1 cm nach aussen geschoben: die Pruefung wird rot (wie die
                // Gegenprobe oben; die Zahl der roten Bilder steht im Bericht)
                var unterCm = 1;
                var (_, rotU, maxU, _, bilderU) = DurchstichArm(m, ap, 0f, unterAussen: 0.01f);
                while ((bilderU == 0 || rotU == 0) && lockerSitz && unterCm < 4) { unterCm++; (_, rotU, maxU, _, bilderU) = DurchstichArm(m, ap, 0f, unterAussen: unterCm / 100f); }
                wurzel.RemoveChild(m.Wurzel);
                if (bilder == 0 || ecken == 0 || rotB > 0) { rot.Add($"Durchstich Arm {k} {kl}: {rotB} von {bilder} Bildern, bis {maxCm:0.0} cm, hoechstens {ecken} Ecken im Aermel"); }
                if (rotG == 0) { rot.Add($"Gegenprobe Durchstich Arm {k} {kl}: {probeCm} cm dickere Haut sticht nicht durch (Pruefung blind)"); }
                if (bilderU == 0 || rotU == 0) { rot.Add($"Gegenprobe Durchstich Arm {k} {kl}: Haut unter dem Aermel {unterCm} cm nach aussen in keinem von {bilderU} Bildern rot (Pruefung zu nachsichtig)"); }
                sb.Append(erst ? "\n" : ",\n").Append(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"bilder\":{bilder},\"rot\":{rotB},\"ecken_im_aermel_hoechstens\":{ecken},\"max_cm\":{maxCm:0.00},\"gegenprobe_cm\":{probeCm},\"gegenprobe_rot\":{rotG},\"gegenprobe_unter_aermel_cm\":{unterCm},\"gegenprobe_unter_aermel_bilder\":{bilderU},\"gegenprobe_unter_aermel_rot\":{rotU}}}");
                erst = false;
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG durchstich arm {k} {kl}: bilder {bilder} rot {rotB} ecken im aermel hoechstens {ecken} max {maxCm:0.00} cm, gegenprobe {probeCm} cm rot {rotG} (max {maxG:0.00} cm), gegenprobe unter dem aermel {unterCm} cm rot {rotU} von {bilderU} bildern mit haut darunter (max {maxU:0.00} cm)"));
                m.Wurzel.Free();
            }
            Grenze("arm_" + k);
        }
        sb.Append("]");
        // Gegenprobe: rohe Frisur (nicht die Kapuzen-Fassung) unter der Kapuze muss durchstechen (Pruefung sieht den Fehler)
        sb.Append(",\n\"gegenprobe\":[");
        erst = true;
        foreach (var (k, _) in KernKoerper())
        {
            var m = FigurModell.Bauen(k, "ranger", "lang", false, false, rohesHaar: true);
            wurzel.AddChild(m.Wurzel);
            var (bilder, rotB, maxCm, _) = Durchstich(m, ap, nurIdle: true);
            wurzel.RemoveChild(m.Wurzel);
            if (rotB == 0) { rot.Add($"Gegenprobe {k}: rohe Frisur sticht nicht durch (Pruefung blind)"); }
            sb.Append(erst ? "\n" : ",\n").Append(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"bilder\":{bilder},\"rot\":{rotB},\"max_cm\":{maxCm:0.00}}}");
            erst = false;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG gegenprobe {k}: rohe Frisur rot {rotB} von {bilder} (soll > 0), max {maxCm:0.00} cm"));
            m.Wurzel.Free();
        }
        sb.Append("]");
        // Gegenprobe Durchblick: das Loch der Quelle wieder auf (das Dreieck der Hose, dessen Mitte der Stelle des Lochs in der
        // Quaternius-Datei am naechsten liegt, faellt weg); die Pruefung muss es finden (sieht Loecher)
        if (Teil("kern"))
        {
            var m = FigurModell.Bauen("mann", "peasant", "kurz", false, false);
            var hose = m.Kleidung.First(x => x.Name.ToString().Contains("Legs", StringComparison.Ordinal));
            var ar = hose.Mesh.SurfaceGetArrays(0);
            var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            var idx = ((int[])ar[(int)Mesh.ArrayType.Index]).ToList();
            var hp = m.Haut.SelectMany(h => Enumerable.Range(0, h.Mesh.GetSurfaceCount()).SelectMany(k => (Vector3[])h.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex])).ToArray();
            var vorher = FigurNetz.Loecher(p, [.. idx], hp).Count;
            var quelleLoch = new Vector3(0f, 0.946f, -0.101f);
            var weg = Enumerable.Range(0, idx.Count / 3).MinBy(t => ((p[idx[3 * t]] + p[idx[(3 * t) + 1]] + p[idx[(3 * t) + 2]]) / 3f).DistanceSquaredTo(quelleLoch));
            idx.RemoveRange(3 * weg, 3);
            var nachher = FigurNetz.Loecher(p, [.. idx], hp).Count;
            if (nachher <= vorher) { rot.Add($"Gegenprobe Durchblick: entferntes Dreieck nicht gefunden ({vorher} -> {nachher}, Pruefung blind)"); }
            sb.Append(CultureInfo.InvariantCulture, $",\n\"gegenprobe_durchblick\":{{\"vorher\":{vorher},\"nachher\":{nachher}}}");
            GD.Print($"FIGURPRUEFUNG gegenprobe durchblick: loecher {vorher} -> {nachher} (soll mehr)");
            m.Wurzel.Free();
        }
        // A 1.64.0 (Weisung P12-934): befristete Liste "bekannt rot bis A 1.65.0" (BekanntRot). Alle roten Zeilen stehen im Bericht;
        // "gruen_mit_liste" nur, wenn jede rote Zeile von einem Eintrag gedeckt ist (gleiche Art und Figur, keine Kennzahl groesser).
        var bekannt = Lernplattform.GodotTeil.BekanntRot.Laden(ProjectSettings.GlobalizePath($"res://{FigurTabelle.Ordner}/" + Lernplattform.GodotTeil.BekanntRot.Datei));
        // A 1.66.0 Teil 11 (Weisung P12-968 Punkt 1, Fund Thread L): "ungedeckt" rechnet erst Abschluss aus der fertigen Liste "rot";
        // vorher stand die Rechnung vor der Naht-Pruefung, eine rote Naht-Zeile blieb ungedeckt unbemerkt ("FIGUREN OK MIT LISTE")
        // A 1.65.0 (Baustein 8): Naht-Pruefung des Baus (Zeilen "naht ..." in bau_bericht.txt, FigurNaht)
        Grenze("kern_2");
        sb.Append(",\n\"naht\":[\n").Append(Abschnitt("naht", () => NahtBericht(rot))).Append(']');
        bew.Free();
        return Abschluss(sb, rot, bekannt, teilpruefung ? $"{teile ?? "alle"} | {kleidungen ?? "alle"}" : null, teilpruefung ? _rotJe : null, bericht);
    }

    /// <summary>
    /// Ende des Berichts (rot, rot_ungedeckt, ergebnis), Datei schreiben, ROT- und FIGUREN-Zeilen. Gemeinsam fuer die volle Pruefung
    /// und FigurPruefungZusammen (L-67 M4), damit der zusammengesetzte Bericht bytegleich dem der vollen Pruefung ist.
    /// </summary>
    internal static bool Abschluss(StringBuilder sb, List<string> rot, IReadOnlyList<string> bekannt, string? teil, List<(string Name, List<string> Rot)>? rotJe, string bericht)
    {
        var ungedeckt = Lernplattform.GodotTeil.BekanntRot.Ungedeckt(rot, bekannt);
        var ergebnis = rot.Count == 0 ? "gruen" : ungedeckt.Count == 0 ? "gruen_mit_liste" : "rot";
        if (rotJe is not null)
        {
            sb.Append(",\n\"rot_je\":[").Append(string.Join(",", rotJe.Select(x => $"\n [{System.Text.Json.JsonSerializer.Serialize(x.Name)},[{string.Join(",", x.Rot.Select(r => System.Text.Json.JsonSerializer.Serialize(r)))}]]"))).Append(']');
        }
        if (teil is not null) { ergebnis = "teil_" + ergebnis; sb.Append(",\n\"teil\":").Append(System.Text.Json.JsonSerializer.Serialize(teil)); }
        sb.Append(",\n\"rot\":[").Append(string.Join(",", rot.Select(r => System.Text.Json.JsonSerializer.Serialize(r)))).Append(']');
        sb.Append(",\n\"rot_ungedeckt\":[").Append(string.Join(",", ungedeckt.Select(r => System.Text.Json.JsonSerializer.Serialize(r)))).Append(']');
        sb.Append(",\n\"ergebnis\":\"").Append(ergebnis).Append("\"\n}\n");
        System.IO.File.WriteAllText(bericht, sb.ToString());
        foreach (var r in rot) { GD.Print((ungedeckt.Contains(r) ? "FIGURPRUEFUNG ROT " : $"FIGURPRUEFUNG ROT (bekannt, Liste bis A {Lernplattform.GodotTeil.BekanntRot.Bis}) ") + r); }
        GD.Print((teil is not null ? "FIGUREN TEILPRUEFUNG " : "") + (rot.Count == 0 ? "FIGUREN OK" : ungedeckt.Count == 0 ? $"FIGUREN OK MIT LISTE ({rot.Count} bekannt rot bis A {Lernplattform.GodotTeil.BekanntRot.Bis})" : $"FIGUREN ROT {ungedeckt.Count} (dazu {rot.Count - ungedeckt.Count} bekannt)"));
        return ungedeckt.Count == 0;
    }

    /// <summary>
    /// A 1.65.0 (Weisung P12-958 Punkt 1, Pflicht: jede neue Kombination durch die Figurpruefung, alle Bewegungen): Werkzeug-Lauf
    /// --mischungen-pruefen. Prueft die gemischten Kombinationen (FigurMischung.Alle, Teil <paramref name="teil"/> von
    /// <paramref name="teile"/>) mit allen Pruefungen, die vom Zusammenspiel der Stellen abhaengen: sichtbare Haut und Durchblick,
    /// fremde Farbe im Oberteil, Radler unter dem Rock, Saum, Knoechel, und am Bund (FigurBundPruefung: fremder Stoff am Bund;
    /// dort auch die ganzen mischbaren Outfits zum Vergleich). Kopf, Hals, Arme und Haende einer Kombination sind die des Oberteils
    /// (gleiche Netze, gleiche Haut): Kapuze, Ich-Sicht, Nacken, Haaransatz, Hand-Luecke und Durchstich Arm pruefen die ganzen Outfits.
    /// Der Bericht (lokal zusammengefuehrt in figuren/mischung_pruefung.json) ergibt die Sperrliste Kleidungsteile.Sperrliste.
    /// </summary>
    public static bool Mischungen(Node wurzel, string bericht, int teil, int teile, bool stichprobe = false)
    {
        var alle = new[] { "mann", "frau" }.SelectMany(k => FigurMischung.Alle(k).Select(kl => (k, kl))).ToList();
        var meine = stichprobe
            ? [.. FigurMischung.Stichprobe.Select(x => (k: x.Split(' ')[0], kl: x.Split(' ')[1]))]
            : alle.Where((_, i) => i % teile == teil).ToList();
        var rot = new List<string>();
        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $"{{\"format\":1,\"teil\":{teil},\"teile\":{teile}");
        // Pruefsummen der echten Dateien (vor der Pruefliste: Dateien() geht ueber KleidungenVon)
        sb.Append(",\n\"dateien\":{");
        sb.Append(string.Join(",", FigurTabelle.Dateien().Select(d => $"\n \"{d}\":\"{Sha(d)}\"")));
        sb.Append('}');
        FigurTabelle.PruefListe = k => [.. meine.Where(x => x.k == k).Select(x => x.kl)];
        try
        {
            sb.Append(",\n\"kombinationen\":[").Append(string.Join(",", meine.Select(x => $"\"{x.k} {x.kl}\""))).Append(']');
            var bew = GD.Load<PackedScene>($"res://{FigurTabelle.Ordner}/bewegungen.glb").Instantiate<Node3D>();
            var ap = bew.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
            sb.Append(",\n\"figuren\":[");
            var erst = true;
            foreach (var (k, kl) in meine)
            {
                var nah = FigurModell.Bauen(k, kl, "lang", false, false);
                var fern = FigurModell.Bauen(k, kl, "lang", false, true);
                var sichtbar = Sichtbar(nah);
                var sollS = FigurSoll.Sichtbar(k, kl);
                if (!sichtbar.SetEquals(sollS)) { rot.Add($"Haut {k} {kl}: {string.Join(",", sichtbar.Order())} statt {string.Join(",", sollS.Order())}"); }
                var loecher = Loecher(nah) + Loecher(fern);
                if (loecher > 0) { rot.Add($"Durchblick {k} {kl}: {loecher} Loecher in der Kleidung"); }
                if (fern.Dreiecke >= nah.Dreiecke) { rot.Add($"Fernfassung {k} {kl}: {fern.Dreiecke} nicht kleiner als {nah.Dreiecke}"); }
                sb.Append(erst ? "\n" : ",\n").Append(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"sichtbar\":[{string.Join(",", sichtbar.Order().Select(x => $"\"{x}\""))}],\"dreiecke_nah\":{nah.Dreiecke},\"dreiecke_fern\":{fern.Dreiecke},\"loecher\":{loecher}}}");
                erst = false;
                GD.Print($"FIGURPRUEFUNG figur {k} {kl} sichtbar={string.Join(",", sichtbar.Order())} dreiecke nah {nah.Dreiecke} fern {fern.Dreiecke} loecher {loecher}");
                nah.Wurzel.Free();
                fern.Wurzel.Free();
            }
            sb.Append(']');
            sb.Append(",\n\"oberteil\":[\n").Append(FigurOberteilPruefung.Bericht(wurzel, ap, rot)).Append(']');
            sb.Append(",\n\"radler\":[\n").Append(FigurOberteilPruefung.RadlerBericht(wurzel, ap, rot)).Append(']');
            sb.Append(",\n\"saum\":[\n").Append(FigurSaumPruefung.Bericht(wurzel, ap, rot)).Append(']');
            sb.Append(",\n\"knoechel\":[\n").Append(FigurKnoechelPruefung.Bericht(wurzel, ap, rot)).Append(']');
            // am Bund: die Kombinationen, im Teil 0 dazu die ganzen mischbaren Outfits (Vergleich und Gegenprobe Alltag)
            var bund = teil == 0 && !stichprobe ? new[] { "mann", "frau" }.SelectMany(k => FigurMischung.Mischbar(k).Select(kl => (k, kl))).Concat(meine).ToList() : meine;
            sb.Append(",\n\"bund\":[\n").Append(FigurBundPruefung.Bericht(wurzel, ap, bund, rot)).Append(']');
            bew.Free();
        }
        finally
        {
            FigurTabelle.PruefListe = null;
        }
        sb.Append(",\n\"rot\":[").Append(string.Join(",", rot.Select(r => System.Text.Json.JsonSerializer.Serialize(r)))).Append(']');
        sb.Append("\n}\n");
        System.IO.File.WriteAllText(bericht, sb.ToString());
        foreach (var r in rot) { GD.Print("FIGURPRUEFUNG ROT " + r); }
        GD.Print($"MISCHUNGEN FERTIG teil {teil} von {teile}: {meine.Count} kombinationen, {rot.Count} rot");
        return !stichprobe || StichprobeGleich(bericht, meine);
    }

    /// <summary>
    /// A 1.65.0 (Weisung P12-961 Frage 3 = a): die feste Stichprobe (FigurMischung.Stichprobe) neu gerechnet muss genau die roten Zeilen
    /// des eingecheckten Berichts figuren/mischung_pruefung.json haben (je Kombination), und der Bericht passt zu den Dateien.
    /// </summary>
    private static bool StichprobeGleich(string bericht, List<(string k, string kl)> meine)
    {
        using var neu = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(bericht));
        using var alt = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString($"res://{FigurTabelle.Ordner}/{MischungSperre.Datei}"));
        var ok = true;
        foreach (var d in alt.RootElement.GetProperty("dateien").EnumerateObject())
        {
            if (d.Value.GetString() != Sha(d.Name)) { GD.Print($"MISCHUNGEN STICHPROBE ROT Bericht passt nicht zu {d.Name}"); ok = false; }
        }
        List<string> Zeilen(System.Text.Json.JsonElement r, string k, string kl) =>
            [.. r.GetProperty("rot").EnumerateArray().Select(x => x.GetString()!).Where(x => Lernplattform.GodotTeil.BekanntRot.Schluessel(x).EndsWith($" {k} {kl}", StringComparison.Ordinal)).Order(StringComparer.Ordinal)];
        foreach (var (k, kl) in meine)
        {
            var (a, n) = (Zeilen(alt.RootElement, k, kl), Zeilen(neu.RootElement, k, kl));
            if (!a.SequenceEqual(n))
            {
                ok = false;
                GD.Print($"MISCHUNGEN STICHPROBE ROT {k} {kl}: eingecheckt [{string.Join(" | ", a)}] neu [{string.Join(" | ", n)}]");
            }
            else
            {
                GD.Print($"MISCHUNGEN STICHPROBE {k} {kl}: {n.Count} rote Zeilen wie eingecheckt, {(Lernplattform.Core.Spiel.Kleidungsteile.Gesperrt(k, kl) is { } g ? "gesperrt (" + g + ")" : "erlaubt")}");
            }
        }
        GD.Print(ok ? "MISCHUNGEN STICHPROBE OK" : "MISCHUNGEN STICHPROBE ROT");
        return ok;
    }

    private static string Sha(string datei)
    {
        var b = Godot.FileAccess.GetFileAsBytes($"res://{FigurTabelle.Ordner}/{datei}");
        return Convert.ToHexStringLower(SHA256.HashData(b));
    }

    /// <summary>Loecher (Durchblick) in allen Kleidungsnetzen einer Figur.</summary>
    private static int Loecher(FigurModell m)
    {
        var hp = m.Haut.SelectMany(h => Enumerable.Range(0, h.Mesh.GetSurfaceCount()).SelectMany(k => (Vector3[])h.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex])).ToArray();
        var zahl = 0;
        foreach (var x in m.Kleidung)
        {
            for (var k = 0; k < x.Mesh.GetSurfaceCount(); k++)
            {
                var p = (Vector3[])x.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex];
                foreach (var l in FigurNetz.Loecher(p, (int[])x.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Index], hp))
                {
                    // A 1.63.0: wo das Loch liegt (Teil, Ecken, Mitte in Ruhe), damit der Fund ohne neuen Lauf zu finden ist
                    var mitte = l.Aggregate(Vector3.Zero, (a, q) => a + p[q]) / l.Length;
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG   loch {x.Name} flaeche {k}: ecken {l.Length} mitte ({mitte.X:0.000},{mitte.Y:0.000},{mitte.Z:0.000})"));
                    zahl++;
                }
            }
        }
        return zahl;
    }

    /// <summary>Gruppen mit sichtbarer Haut ausser Kopf (Dreiecke nach dem Knochen der ersten Ecke, wie die Probe B2VSICHT).</summary>
    private static HashSet<string> Sichtbar(FigurModell m)
    {
        var r = new HashSet<string>();
        var h = m.HautNetz ?? throw new InvalidOperationException("Haut fehlt");
        foreach (var fh in FigurNetz.HautVon(m.Skelett, h, null))
        {
            for (var t = 0; t < fh.Idx.Length; t += 3)
            {
                var g = FigurNetz.Gruppe(m.Skelett.GetBoneName(fh.Knochen[fh.Bo[fh.Idx[t] * fh.St]]));
                if (g != "") { r.Add(g); }
            }
        }
        return r;
    }

    /// <summary>
    /// Durchstich Arm (P12-885) je Bild: jede Haut-Ecke des Unterarms unter dem Aermel (Aermel-Ecke im Umkreis von 3 cm, laengs
    /// nicht hinter ihr, <see cref="FigurAermel"/>) darf hoechstens 2 mm weiter von der Knochenachse dieser Aermel-Ecke liegen als sie.
    /// <paramref name="dicker"/> &gt; 0: Haut radial so viel dicker (Gegenprobe).
    /// <paramref name="unterAussen"/> &gt; 0 (Gegenprobe P12-893): jede Haut-Ecke, die im Bild unter dem Aermel liegt (hoechstens
    /// 5 mm unter ihm), so weit von der Achse ihrer Aermel-Ecke weg geschoben; liegt sie danach nicht mehr unter dem Aermel
    /// (am Saum), zaehlt sie nicht.
    /// Unter dem Aermel heisst auch laengs der Unterarm-Achse nicht hinter der Aermel-Ecke (P12-893, B2P-37 F1 = a).
    /// Rueckgabe: Bilder, rote Bilder, groesster Ueberstand, hoechste Zahl Haut-Ecken unter dem Aermel in einem Bild, Bilder mit
    /// Haut unter dem Aermel.
    /// </summary>
    private static (int Bilder, int Rot, float MaxCm, int Ecken, int BilderUnter) DurchstichArm(FigurModell m, AnimationPlayer ap, float dicker, bool nurIdle = false, float unterAussen = 0f)
    {
        var sk = m.Skelett;
        var haut = FigurNetz.HautVon(sk, m.HautNetz!, null);
        // A 1.65.0: der Abschluss im Aermel (FigurAermelZu) liegt innen am Arm und ist kein Aermel, an dem die Haut gemessen wird
        var stoff = m.Kleidung.Where(x => !FigurAermelZu.IstRing(x.Name)).SelectMany(x => FigurNetz.HautVon(sk, x, null)).ToList();
        int bilder = 0, rotB = 0, eckenMax = 0, bilderUnter = 0, amSaum = 0;
        var maxCm = 0f;
        sk.ResetBonePoses();
        foreach (var n in nurIdle ? ["Idle_Loop"] : FigurTabelle.Bewegungen)
        {
            var a = ap.GetAnimation(n);
            var zahl = Math.Max(1, (int)Math.Round(a.Length * FigurTabelle.FussBilderJeS));
            for (var i = 0; i <= zahl; i++)
            {
                FigurHaltung.Setzen(sk, a, Math.Min(a.Length, i / (double)FigurTabelle.FussBilderJeS));
                var stoffG = stoff.Select(h => (h, FigurNetz.Gehaeutet(sk, h))).ToList();
                var aus = 0;
                var unter = 0;
                foreach (var seite in new[] { "l", "r" })
                {
                    var aermel = FigurAermel.Bauen(sk, stoffG, seite, k => sk.GetBoneGlobalPose(k).Origin, true);
                    for (var hi = 0; hi < haut.Count; hi++)
                    {
                        var h = haut[hi];
                        var g = FigurNetz.Gehaeutet(sk, h);
                        foreach (var v in h.Punkte)
                        {
                            var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                            if (FigurNetz.Gruppe(bn) != "unterarm" || !bn.EndsWith("_" + seite, StringComparison.Ordinal)) { continue; }
                            var q = g[v];
                            if (unterAussen > 0f)
                            {
                                // Gegenprobe: nur Haut, die in diesem Bild unter dem Aermel liegt und ihn fast beruehrt (hoechstens 5 mm
                                // darunter; weiter innen kaeme sie mit 1 cm gar nicht hinaus), nach aussen geschoben
                                // (bei mehr als 1 cm entsprechend tiefer: Schub minus 5 mm)
                                if (aermel.Ueber(q, out var e0) is not { } vor || vor < -(unterAussen - 0.005f)) { continue; }
                                q = FigurAermel.Aussen(q, e0.A, e0.D, unterAussen);
                                // am Saum faellt die geschobene Ecke aus dem Aermel (alte wie neue Regel): sie zaehlt hier nicht
                                if (!aermel.Unter(q, out _)) { amSaum++; continue; }
                                unter++;
                            }
                            if (aermel.Ueber(q) is not { } ueber0) { continue; }
                            if (unterAussen <= 0f) { unter++; }
                            var ueber = ueber0 + dicker;
                            if (ueber > 0.002f) { aus++; maxCm = Math.Max(maxCm, ueber * 100f); }
                        }
                    }
                }
                eckenMax = Math.Max(eckenMax, unter);
                if (unter > 0) { bilderUnter++; }
                bilder++;
                if (aus > 0) { rotB++; }
            }
        }
        sk.ResetBonePoses();
        if (unterAussen > 0f) { GD.Print($"FIGURPRUEFUNG   gegenprobe unter dem aermel: {amSaum} geschobene Ecken am Saum nicht mehr unter dem Aermel (alle Bilder zusammen)"); }
        return (bilder, rotB, maxCm, eckenMax, bilderUnter);
    }

    /// <summary>Durchstich je Bild; die Figur haengt dabei im Baum (sonst rechnet Godot die Knochen der Haltung nicht nach).</summary>
    private static (int Bilder, int Rot, float MaxCm, int Ecken) Durchstich(FigurModell m, AnimationPlayer ap, bool nurIdle = false)
    {
        var sk = m.Skelett;
        var kopf = sk.FindBone("Head");
        var haube = m.Kopfbedeckung.SelectMany(x => FigurNetz.HautVon(sk, x, null)).ToList();
        var haar = m.Haar.SelectMany(x => FigurNetz.HautVon(sk, x, null)).ToList();
        var kopfHaut = FigurNetz.HautVon(sk, m.HautNetz!, "Head");
        sk.ResetBonePoses();
        var mitte = FigurFaecher.MitteVon(sk, kopf, haube);
        var ruhe = sk.GetBoneGlobalPose(kopf);
        int bilder = 0, rotB = 0, bewegt = 0;
        var maxCm = 0f;
        var ecken = haar.Sum(h => h.Punkte.Length) + kopfHaut.Sum(h => h.Punkte.Length);
        var diag = System.Environment.GetEnvironmentVariable("B2DIAG") == "1";
        var ruheG = haar.Concat(kopfHaut).Select(h => FigurNetz.Gehaeutet(sk, h)).ToList();
        foreach (var n in nurIdle ? ["Idle_Loop"] : FigurTabelle.Bewegungen)
        {
            var a = ap.GetAnimation(n);
            int dRot = 0; var dMax = 0f; var dTxt = "";
            var zahl = Math.Max(1, (int)Math.Round(a.Length * FigurTabelle.FussBilderJeS));
            for (var i = 0; i <= zahl; i++)
            {
                FigurHaltung.Setzen(sk, a, Math.Min(a.Length, i / (double)FigurTabelle.FussBilderJeS));
                // Gegenkontrolle: die Haltung wirkt (Kopf nicht in Ruhelage), sonst prueft die Pruefung nur die Ruhehaltung
                if (!sk.GetBoneGlobalPose(kopf).IsEqualApprox(ruhe)) { bewegt++; }
                var fa = new FigurFaecher(sk, kopf, haube, mitte);
                var aus = 0;
                foreach (var h in haar.Concat(kopfHaut))
                {
                    var g = FigurNetz.Gehaeutet(sk, h);
                    foreach (var v in h.Punkte)
                    {
                        var u = fa.Ueber(g[v]);
                        if (u > 0.002f)
                        {
                            aus++; maxCm = Math.Max(maxCm, u * 100f);
                            if (diag && u > dMax)
                            {
                                dMax = u;
                                var hi = haar.Concat(kopfHaut).ToList().IndexOf(h);
                                var rp = ruhe.AffineInverse() * ruheG[hi][v];
                                var bn = sk.GetBoneName(h.Knochen[h.Bo[v * h.St]]);
                                dTxt = string.Create(CultureInfo.InvariantCulture, $"bild {i} netz {hi} ecke {v} knochen {bn} w {h.We[v * h.St]:0.00} ruhe-kopf ({rp.X:0.000},{rp.Y:0.000},{rp.Z:0.000})");
                            }
                        }
                    }
                }
                bilder++;
                if (aus > 0) { rotB++; dRot++; }
            }
            if (diag && dRot > 0) { GD.Print(string.Create(CultureInfo.InvariantCulture, $"B2DIAG {n}: rot {dRot}/{zahl + 1} max {dMax * 100f:0.00} cm {dTxt}")); }
        }
        sk.ResetBonePoses();
        if (bewegt < bilder / 2) { throw new InvalidOperationException($"Durchstich: nur {bewegt} von {bilder} Bildern mit bewegtem Kopf (Haltung wirkt nicht)"); }
        return (bilder, rotB, maxCm, ecken);
    }

    /// <summary>
    /// Naht-Pruefung (A 1.65.0, Weisung P12-933): jede Zeile "naht ..." des Bauberichts (je Kleidung und Bauschritt) muss "ok" sein, und
    /// jede Kleidung jedes Koerpers muss mindestens eine solche Zeile haben (sonst lief die Pruefung im Bau nicht).
    /// </summary>
    private static string NahtBericht(List<string> rot)
    {
        var text = Godot.FileAccess.GetFileAsString($"res://{FigurTabelle.Ordner}/bau_bericht.txt");
        var zeilen = text.Split('\n').Select(z => z.Trim()).Where(z => z.StartsWith("naht ", StringComparison.Ordinal)).ToList();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                if (!zeilen.Any(z => z.StartsWith($"naht {k} {kl} ", StringComparison.Ordinal))) { rot.Add($"Naht {k} {kl}: keine Naht-Zeile im Baubericht (Pruefung lief nicht)"); }
            }
        }
        foreach (var z in zeilen.Where(z => !z.EndsWith(" ok", StringComparison.Ordinal))) { rot.Add("Naht " + z["naht ".Length..]); }
        GD.Print($"FIGURPRUEFUNG naht: {zeilen.Count} Zeilen, rot {zeilen.Count(z => !z.EndsWith(" ok", StringComparison.Ordinal))}");
        return string.Join(",\n", zeilen.Select(z => " " + System.Text.Json.JsonSerializer.Serialize(z)));
    }
}
