// A 1.68.0 (Haupt Teil 16, Nico 17.12.2026 21:21 MEZ, Probe-Video Frau Hosenanzug Sekunde 29: "die Haende glitschen in die Hose").
// Fehlerart "Hand steckt beim Sitzen in der Kleidung" (FigurHandSitz.Messen): echte Spielfigur, Spielfigur.Takt mit FigurTun.Sitzen auf
// einer Sitzstelle, 2 s sitzen (Wechsel fertig), dann je Hand die groesste Tiefe einer Hand-Ecke unter der Oberflaeche der sichtbaren
// Kleidung (mm). Rot ueber TiefeMm. Zur Information auch der Stand ohne Heben (vorher).
// Gegenprobe je Koerper: dieselbe Figur mit den Haenden GegenprobeTieferMm tiefer als die Spielfigur sie legt: rot.
// A 1.68.0 Teil 17 (Fund Pruefbilder 4: nach dem Heben schwebte die linke Hand 1-4 cm ueber dem Stoff): Fehlerart "Hand schwebt": liegt
// keine Hand-Ecke im Stoff, ist der kleinste Abstand einer Hand-Ecke zum Stoff hoechstens SchwebtMm (nur wo Stoff im Umkreis ist);
// Gegenprobe Haende GegenprobeTieferMm hoeher: rot.
// A 1.68.0 Teil 18 (Fund Pruefbilder 4 haende3: kleiner Finger 28 mm seitlich im Rock, Pruefung sagte 0): FigurHandSitz misst zusaetzlich
// gegen die naechste Stoff-Flaeche (alle Neigungen); zum Vergleich steht die Messung von Teil 17 im Bericht (messung_teil17_*). Bleibt eine
// Hand nach dem Heben im Stoff oder schwebt, schwenkt die Spielfigur den Unterarm (Spielfigur.Schwenken); Gegenprobe ohne Schwenken: bei
// mindestens einer Kleidung rot (Bluse/Rock, Kleid).
// A 1.68.0 Teil 20 (Fund Pruefung handsitz, Bluse/Rock links: im Lauf der Sitz-Bewegung kippte die Hand in der Haelfte der Bilder
// 37 mm unter den Rock, gemessen war nur ein Bild): gemessen wird nach 2 s Sitzen ueber eine ganze Sitz-Schleife (jedes zweite Bild), es
// zaehlt das schlechteste Bild (tiefste Hand, groesster Abstand ueber dem Stoff). Gegenprobe ohne Nachpruefung ueber die Schleife
// (FigurHandSitz.OhneSchleifeFuerPruefung): bei mindestens einer Kleidung rot.
// A 1.68.0 Teil 22: Fehlerart "Haende zu nah" (Fund haende4 Teil 19): kleinster Abstand der Gelenke beider Haende in jedem gemessenen Bild
// der Schleife mindestens HaendeMm; Gegenprobe Schwenk ohne Abstand (FigurHandSitz.OhneAbstandFuerPruefung): bei mindestens einer Kleidung rot.
// A 1.68.0 Teil 22 (Fund haende5: Zeigefinger gestreckt in der Luft): Fehlerart "Finger steht ab": keine Fingerspitze eines Fingers in
// der Luft (mehr als SchwebtMm ueber dem Stoff oder ohne Stoff im Umkreis) mehr als SchwebtMm hoeher als die Spitzen beider Nachbarfinger (FigurHandSitz.FingerUeber, jedes gemessene Bild); Gegenprobe Finger ohne Stoff gestreckt
// (FigurHandSitz.OhneNachbarnFuerPruefung, Stand Teil 21): bei mindestens einer Kleidung rot.
// A 1.68.0 Teil 23 (Fund Pruefbilder 5 "Daumen 6-28 mm im eigenen Oberteil", Diagnose 34/36 mm Frau Jacke; die Pruefung liess die eigenen
// Aermel ganz aus und war dafuer blind): nachgemessen laengs des Unterarms endet das Buendchen 17-21 mm VOR dem Handgelenk und die Haut des
// Daumens liegt fast ganz davor (Frau Jacke 2 von 45 Ecken, hoechstens 0,8 mm unter dem Aermel). Die Messung "naechste Flaeche" zaehlte
// Punkte vor dem offenen Aermelende und Ecken am Handgelenk (die richtig im Aermel stecken) als tief im Stoff. Nico 18.12.2026 15:01 MEZ:
// Daumen bleibt so. Fehlerart "Finger im Aermel": jede Ecke eines Finger- oder Daumenglieds ab 02 (sichtbare Finger), die laengs der
// Unterarm-Achse vor dem Ende des eigenen Aermels liegt und naeher an der Achse als der Aermel dort (innerster Aermel-Ecke im Abschnitt von
// AbschnittMm), zaehlt mit der Tiefe min(Abstand zur Aermelwand, Abstand zum Aermelende); jedes gemessene Bild, rot ueber TiefeMm
// (dieselbe Grenze wie "Hand im Stoff"). Gegenprobe je Koerper (erste Kleidung): Hand-Ecken GegenprobeAermelMm laengs des Unterarms in den
// Aermel geschoben, Abstand zur Achse x GegenprobeRadial: rot.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurHandSitzPruefung
{
    /// <summary>Grenze (mm) und Gegenprobe (mm tiefer).</summary>
    public const float TiefeMm = 4f, GegenprobeTieferMm = 25f, SchwebtMm = 8f, GegenprobeOhneM = 0.30f;

    /// <summary>Teil 23: so weit (mm) schiebt die Gegenprobe "Finger im Aermel" die Hand-Ecken laengs des Unterarms Richtung Ellbogen und
    /// verkleinert ihren Abstand zur Achse auf GegenprobeRadial (die
    /// Daumenglieder 02 beginnen 18-64 mm hinter dem Handgelenk, das Buendchen endet bis 21 mm davor); Abschnitt (mm) laengs der Achse, in
    /// dem die Aermel-Ecken den Aermel-Radius an einer Stelle bestimmen.</summary>
    public const float GegenprobeAermelMm = 120f, AbschnittMm = 5f, GegenprobeRadial = 0.3f;

    public readonly record struct Ergebnis(float L, float R, string Wo, float FreiL = float.NaN, float FreiR = float.NaN, float[]? Finger = null,
        float HaendeMm = float.NaN, float UeberL = float.NaN, float UeberR = float.NaN, string UeberWo = "-",
        float AermelL = 0f, float AermelR = 0f, string AermelWo = "-", float AermelGegenL = 0f, float AermelGegenR = 0f);

    /// <summary>Teil 19: Finger-Abstaende als Text (links Zeige/Mittel/Ring/klein | rechts ...), mm.</summary>
    private static string FingerText(Ergebnis e) => e.Finger is { } f ? string.Join("/", f.Take(4).Select(Zahl)) + " | " + string.Join("/", f.Skip(4).Select(Zahl)) : "-";

    /// <summary>Teil 22: kleinster Abstand (mm) der Gelenke beider Haende beim Sitzen (= FigurHandSitz.HaendeMinM).</summary>
    public const float HaendeMm = FigurHandSitz.HaendeMinM * 1000f;

    private static bool Schwebt(Ergebnis e) => e.FreiL > SchwebtMm || e.FreiR > SchwebtMm;

    /// <summary>Teil des Berichts (pruefung.json) und rote Funde.</summary>
    public static string Bericht(Node wurzel, List<string> rot)
    {
        var zeilen = new List<string>();
        var ohneSchwenkenRot = false;
        var ohneSchleifeRot = false;
        var ohneAbstandRot = false;
        var ohneAbstandText = "";
        var ohneNachbarnRot = false;
        var ohneNachbarnText = "";
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            var erste = true;
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                if (System.Environment.GetEnvironmentVariable("B2HANDSITZKL") is { Length: > 0 } nurKl && nurKl != kl) { continue; }
                var aus = new PyObjekt { { "koerper", k }, { "kleidung", kl }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
                var e = Messen(wurzel, aus, 0f, false);
                var suchMs = Spielfigur.HandSucheMs;
                var v = Messen(wurzel, aus, 0f, true);
                // Gegenprobe Teil 18: ohne Schwenken (Stand Teil 17 plus neue Messung) muss mindestens eine Kleidung rot sein
                FigurHandSitz.OhneSchwenkenFuerPruefung.Value = true;
                Ergebnis os;
                try { os = Messen(wurzel, aus, 0f, false); }
                finally { FigurHandSitz.OhneSchwenkenFuerPruefung.Value = false; }
                var osRot = Math.Max(os.L, os.R) > TiefeMm || Schwebt(os);
                ohneSchwenkenRot |= osRot;
                // Gegenprobe Teil 20: ohne Nachpruefung ueber die Sitz-Schleife muss mindestens eine Kleidung rot sein
                FigurHandSitz.OhneSchleifeFuerPruefung.Value = true;
                Ergebnis oz;
                try { oz = Messen(wurzel, aus, 0f, false); }
                finally { FigurHandSitz.OhneSchleifeFuerPruefung.Value = false; }
                ohneSchleifeRot |= Math.Max(oz.L, oz.R) > TiefeMm;
                // A 1.68.0 Teil 18: zum Vergleich die Messung von Teil 17 (nur senkrechte Strahlen; sah den kleinen Finger seitlich im Rock nicht)
                FigurHandSitz.OhneNaechsteFuerPruefung.Value = true;
                Ergebnis e17;
                try { e17 = Messen(wurzel, aus, 0f, false); }
                finally { FigurHandSitz.OhneNaechsteFuerPruefung.Value = false; }
                var r = Math.Max(e.L, e.R) > TiefeMm || Schwebt(e);
                // A 1.68.0 Teil 22 (Fehlerart zu Fund haende4 Teil 19: Fingerspitzen der einen Hand an/in der anderen Hand): kleinster Abstand
                // der Gelenke beider Haende mindestens HaendeMinM (wie die Spielfigur beim Schwenken)
                if (e.HaendeMm < HaendeMm)
                {
                    r = true;
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Haende zu nah beim Sitzen {k} {kl}: {e.HaendeMm:0} mm (Grenze {HaendeMm:0} mm)"));
                }
                // A 1.68.0 Teil 22 (Fund haende5: Zeigefinger gestreckt ueber den gekruemmten Nachbarn in der Luft): keine Fingerspitze mehr als
                // SchwebtMm hoeher als beide Nachbarfinger, in jedem gemessenen Bild der Schleife
                if (Math.Max(Null(e.UeberL), Null(e.UeberR)) > SchwebtMm)
                {
                    r = true;
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Finger steht ab beim Sitzen {k} {kl}: links {Zahl(e.UeberL)} mm, rechts {Zahl(e.UeberR)} mm ueber den Nachbarfingern (Grenze {SchwebtMm}, {e.UeberWo})"));
                }
                // Gegenprobe Teil 22: Finger ohne Stoff darunter gestreckt (Stand Teil 21) muss bei mindestens einer Kleidung abstehen
                if (!ohneNachbarnRot)
                {
                    FigurHandSitz.OhneNachbarnFuerPruefung.Value = true;
                    Ergebnis on;
                    try { on = Messen(wurzel, aus, 0f, false); }
                    finally { FigurHandSitz.OhneNachbarnFuerPruefung.Value = false; }
                    ohneNachbarnRot = Math.Max(Null(on.UeberL), Null(on.UeberR)) > SchwebtMm;
                    ohneNachbarnText += string.Create(CultureInfo.InvariantCulture, $" {k} {kl} {Zahl(on.UeberL)}/{Zahl(on.UeberR)} mm;");
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG handsitz gegenprobe finger ohne nachbarn {k} {kl}: {Zahl(on.UeberL)}/{Zahl(on.UeberR)} mm {(ohneNachbarnRot ? "rot" : "nicht rot")}"));
                }
                // Gegenprobe Teil 22: Schwenk ohne Abstand der Haende (Stand Teil 18) muss bei mindestens einer Kleidung zu nah sein; nur wo die
                // Haende schon nah beieinander liegen (unter 1,5 x Grenze, Bluse/Rock und Kleid; spart Zeit im CI-Teil der Figurpruefung)
                if (!ohneAbstandRot && e.HaendeMm < 1.5f * HaendeMm)
                {
                    FigurHandSitz.OhneAbstandFuerPruefung.Value = true;
                    Ergebnis oa;
                    try { oa = Messen(wurzel, aus, 0f, false); }
                    finally { FigurHandSitz.OhneAbstandFuerPruefung.Value = false; }
                    ohneAbstandRot = oa.HaendeMm < HaendeMm;
                    ohneAbstandText += string.Create(CultureInfo.InvariantCulture, $" {k} {kl} {oa.HaendeMm:0} mm;");
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG handsitz gegenprobe ohne abstand {k} {kl}: haende {oa.HaendeMm:0} mm {(ohneAbstandRot ? "rot" : "nicht rot")}"));
                }
                // Teil 23: Finger im eigenen Aermel
                if (Math.Max(e.AermelL, e.AermelR) > TiefeMm)
                {
                    r = true;
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Finger im Aermel beim Sitzen {k} {kl}: links {e.AermelL:0} mm, rechts {e.AermelR:0} mm (Grenze {TiefeMm}, {e.AermelWo})"));
                }
                if (Math.Max(e.L, e.R) > TiefeMm)
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Hand im Stoff beim Sitzen {k} {kl}: links {e.L:0} mm, rechts {e.R:0} mm (Grenze {TiefeMm}, {e.Wo})"));
                }
                // Hand ohne Stoff: vorher lag Stoff unter/um die Hand, nach dem Anpassen nicht mehr (Hand vom Oberschenkel gerutscht)
                var ohne = (L: float.IsNaN(e.FreiL) && (v.L > 0f || !float.IsNaN(v.FreiL)), R: float.IsNaN(e.FreiR) && (v.R > 0f || !float.IsNaN(v.FreiR)));
                if (ohne.L || ohne.R)
                {
                    r = true;
                    rot.Add($"Hand ohne Stoff darunter beim Sitzen {k} {kl}: {(ohne.L ? "links " : "")}{(ohne.R ? "rechts" : "")} (vorher lag sie auf, {e.Wo})");
                }
                if (Schwebt(e))
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Hand schwebt beim Sitzen {k} {kl}: links {e.FreiL:0} mm, rechts {e.FreiR:0} mm ueber dem Stoff (Grenze {SchwebtMm}, {e.Wo})"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                    $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"links_mm\":{e.L:0},\"rechts_mm\":{e.R:0},\"frei_links_mm\":{Zahl(e.FreiL)},\"frei_rechts_mm\":{Zahl(e.FreiR)},\"wo\":\"{e.Wo}\",\"vorher_links_mm\":{v.L:0},\"vorher_rechts_mm\":{v.R:0},\"messung_teil17_links_mm\":{e17.L:0},\"messung_teil17_rechts_mm\":{e17.R:0},\"ohne_schwenken_links_mm\":{os.L:0},\"ohne_schwenken_rechts_mm\":{os.R:0},\"ohne_schwenken_frei_links_mm\":{Zahl(os.FreiL)},\"ohne_schwenken_frei_rechts_mm\":{Zahl(os.FreiR)},\"ohne_schleife_links_mm\":{oz.L:0},\"ohne_schleife_rechts_mm\":{oz.R:0},\"suche_ms\":{suchMs:0},\"haende_mm\":{Zahl(e.HaendeMm)},\"finger_ueber_links_mm\":{Zahl(e.UeberL)},\"finger_ueber_rechts_mm\":{Zahl(e.UeberR)},\"finger_im_aermel_links_mm\":{e.AermelL:0.0},\"finger_im_aermel_rechts_mm\":{e.AermelR:0.0},\"rot\":{(r ? "true" : "false")}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG handsitz {k} {kl}: links {e.L:0} rechts {e.R:0} mm, frei {Zahl(e.FreiL)}/{Zahl(e.FreiR)} mm ({e.Wo}), vorher {v.L:0}/{v.R:0} mm, Messung Teil 17 {e17.L:0}/{e17.R:0} mm, ohne Schwenken {os.L:0}/{os.R:0} mm frei {Zahl(os.FreiL)}/{Zahl(os.FreiR)}, ohne Schleife {oz.L:0}/{oz.R:0} mm, Suche {suchMs:0} ms, finger {FingerText(e)} mm, haende {e.HaendeMm:0} mm, finger ueber nachbarn {Zahl(e.UeberL)}/{Zahl(e.UeberR)} mm ({e.UeberWo}), finger im aermel {e.AermelL:0.0}/{e.AermelR:0.0} mm ({e.AermelWo}) {(r ? "ROT" : "ok")}"));
                if (!erste) { continue; }
                erste = false;
                // Gegenprobe Teil 23: Hand in den Aermel geschoben muss rot sein (beide Haende)
                if (Math.Min(e.AermelGegenL, e.AermelGegenR) <= TiefeMm)
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Gegenprobe Finger im Aermel {k}: Hand-Ecken {GegenprobeAermelMm} mm in den Aermel geschoben nicht rot ({e.AermelGegenL:0}/{e.AermelGegenR:0} mm, Pruefung blind)"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                    $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"gegenprobe_aermel\":true,\"links_mm\":{e.AermelGegenL:0},\"rechts_mm\":{e.AermelGegenR:0}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG handsitz gegenprobe aermel {k} {kl}: {e.AermelGegenL:0}/{e.AermelGegenR:0} mm"));
                var g = Messen(wurzel, aus, -GegenprobeTieferMm / 1000f, false);
                if (Math.Max(g.L, g.R) <= TiefeMm)
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Gegenprobe Hand im Stoff {k}: Haende {GegenprobeTieferMm} mm tiefer nicht rot ({g.L:0}/{g.R:0} mm, Pruefung blind)"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                    $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"gegenprobe\":true,\"links_mm\":{g.L:0},\"rechts_mm\":{g.R:0},\"wo\":\"{g.Wo}\"}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG handsitz gegenprobe {k}: {g.L:0}/{g.R:0} mm"));
                var gs = Messen(wurzel, aus, GegenprobeTieferMm / 1000f, false);
                if (!Schwebt(gs))
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Gegenprobe Hand schwebt {k}: Haende {GegenprobeTieferMm} mm hoeher nicht rot (frei {Zahl(gs.FreiL)}/{Zahl(gs.FreiR)} mm, Pruefung blind)"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                    $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"gegenprobe_schwebt\":true,\"frei_links_mm\":{Zahl(gs.FreiL)},\"frei_rechts_mm\":{Zahl(gs.FreiR)}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG handsitz gegenprobe schwebt {k}: frei {Zahl(gs.FreiL)}/{Zahl(gs.FreiR)} mm"));
                // Gegenprobe "ohne Stoff": Haende 30 cm hoeher (Winkel bis 25 Grad) haben nichts mehr in Reichweite unter sich und muessen als
                // "ohne Stoff" zaehlen (sonst haelt die Spielfigur eine weggerutschte Hand fuer fertig, Fund Kleid rechts -25 Grad)
                var go = Messen(wurzel, aus, GegenprobeOhneM, false);
                if (!float.IsNaN(go.FreiL) || !float.IsNaN(go.FreiR))
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Gegenprobe Hand ohne Stoff {k}: Haende {GegenprobeOhneM * 100f:0} cm hoeher haben noch Stoff darunter (frei {Zahl(go.FreiL)}/{Zahl(go.FreiR)} mm, Pruefung blind)"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                    $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"gegenprobe_ohne_stoff\":true,\"frei_links_mm\":{Zahl(go.FreiL)},\"frei_rechts_mm\":{Zahl(go.FreiR)}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG handsitz gegenprobe ohne stoff {k}: frei {Zahl(go.FreiL)}/{Zahl(go.FreiR)} mm"));
            }
        }
        if (!ohneSchleifeRot && System.Environment.GetEnvironmentVariable("B2HANDSITZKL") is not { Length: > 0 })
        {
            rot.Add("Gegenprobe Hand ohne Nachpruefung ueber die Sitz-Schleife: keine Kleidung rot (Pruefung blind fuer die Hand im Lauf der Sitz-Bewegung)");
        }
        if (!ohneNachbarnRot && System.Environment.GetEnvironmentVariable("B2HANDSITZKL") is not { Length: > 0 })
        {
            rot.Add($"Gegenprobe Finger ohne Stoff gestreckt: keine Kleidung rot (Pruefung blind fuer abstehende Finger;{ohneNachbarnText})");
        }
        if (!ohneAbstandRot && System.Environment.GetEnvironmentVariable("B2HANDSITZKL") is not { Length: > 0 })
        {
            rot.Add($"Gegenprobe Haende ohne Abstand: keine Kleidung zu nah (Pruefung blind fuer Haende aneinander;{ohneAbstandText})");
        }
        if (!ohneSchwenkenRot && System.Environment.GetEnvironmentVariable("B2HANDSITZKL") is not { Length: > 0 })
        {
            rot.Add("Gegenprobe Hand ohne Schwenken: keine Kleidung rot (Pruefung blind fuer die Hand am Rand des Oberschenkels)");
        }
        return string.Join(",\n", zeilen);
    }

    /// <summary>Teil 23: je Hand (mm) die tiefste Ecke eines Finger- oder Daumenglieds ab 02 im eigenen Aermel (siehe Kopf), Hand-Ecken
    /// <paramref name="inAermelMm"/> laengs des Unterarms Richtung Ellbogen verschoben (Gegenprobe, sonst 0); <paramref name="mm"/> = mm je
    /// Einheit des Skelettraums.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MeshInstance3D, List<FigurHaut>> Netze = new();

    public static (float L, float R, string WoL, string WoR) FingerImAermel(Skeleton3D sk, IEnumerable<MeshInstance3D> haut,
        IEnumerable<MeshInstance3D> kleidung, Func<int, Transform3D> pose, float mm, float inAermelMm)
    {
        var erg = new (float T, string Wo)[2];
        var hautNetze = haut.Where(m => m.Visible && m.Mesh is not null && m.Skin is not null).ToList();
        var stoffNetze = kleidung.Where(m => m.Visible && m.Mesh is not null && m.Skin is not null && !FigurAermelZu.IstRing(m.Name)).ToList();
        for (var s = 0; s < 2; s++)
        {
            erg[s] = (0f, "-");
            var seite = s == 0 ? "_l" : "_r";
            var (u, hnd) = (sk.FindBone("lowerarm" + seite), sk.FindBone("hand" + seite));
            if (u < 0 || hnd < 0) { continue; }
            var (el, ha) = (pose(u).Origin, pose(hnd).Origin);
            var ax = (ha - el).Normalized();
            float T(Vector3 p) => (p - ha).Dot(ax);
            float R(Vector3 p) { var d = p - ha; return (d - (ax * d.Dot(ax))).Length(); }
            bool Seite(string b) => b.EndsWith(seite, StringComparison.Ordinal);
            // Aermel-Ecken dieser Seite (staerkster Knochen am Unterarm): Lage laengs, Abstand zur Achse, Kleidung
            var aermel = new List<(float T, float R, string Name)>();
            foreach (var m in stoffNetze)
            {
                foreach (var h in Netze.GetValue(m, x => FigurNetz.HautVon(sk, x, null)))
                {
                    var g = FigurNetz.Gehaeutet(sk, h, pose);
                    foreach (var v in h.Punkte)
                    {
                        var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]).ToString();
                        if (FigurNetz.Gruppe(bn) == "unterarm" && Seite(bn)) { aermel.Add((T(g[v]), R(g[v]), m.Name.ToString())); }
                    }
                }
            }
            if (aermel.Count == 0) { continue; }
            var schieb = -ax * (inAermelMm / mm);
            var abschnitt = AbschnittMm / mm;
            foreach (var m in hautNetze)
            {
                foreach (var h in Netze.GetValue(m, x => FigurNetz.HautVon(sk, x, null)))
                {
                    var g = FigurNetz.Gehaeutet(sk, h, pose);
                    foreach (var v in h.Punkte)
                    {
                        var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]).ToString();
                        if (FigurNetz.Gruppe(bn) != "hand" || !Seite(bn) || bn.StartsWith("hand", StringComparison.Ordinal) || bn.Contains("_01_", StringComparison.Ordinal)) { continue; }
                        // Gegenprobe: laengs in den Aermel schieben und den Abstand zur Achse auf GegenprobeRadial verkleinern (die Hand
                        // ist beim Sitzen abgeknickt; nur geschoben laegen die Finger neben dem Aermel)
                        var p = g[v];
                        if (inAermelMm > 0f) { var d = p - ha; var laengs = ax * d.Dot(ax); p = ha + laengs + ((d - laengs) * GegenprobeRadial) + schieb; }
                        var (tp, rp) = (T(p), R(p));
                        // Aermel an dieser Stelle laengs: innerste Aermel-Ecke und Ende des Aermels (vorderste Ecke derselben Kleidung)
                        foreach (var grp in aermel.GroupBy(a => a.Name))
                        {
                            var ende = grp.Max(a => a.T);
                            if (tp >= ende) { continue; }
                            var ring = grp.Where(a => Math.Abs(a.T - tp) < abschnitt).ToList();
                            if (ring.Count == 0) { continue; }
                            var ra = ring.Min(a => a.R);
                            if (rp >= ra) { continue; }
                            var tief = Math.Min(ra - rp, ende - tp) * mm;
                            if (tief > erg[s].T) { erg[s] = (tief, $"{bn} in {grp.Key}"); }
                        }
                    }
                }
            }
        }
        return (erg[0].T, erg[1].T, erg[0].Wo, erg[1].Wo);
    }

    private static float Null(float x) => float.IsNaN(x) ? 0f : x;

    private static string Zahl(float x) => float.IsNaN(x) ? "null" : x.ToString("0", CultureInfo.InvariantCulture);

    /// <summary>Figur 2 s sitzen lassen, dann messen; <paramref name="zusatz"/> (m) Haende zusaetzlich heben (negativ = tiefer, Gegenprobe).</summary>
    public static Ergebnis Messen(Node wurzel, PyObjekt aussehen, float zusatz, bool ohneHeben)
    {
        var (az, ao) = (FigurHandSitz.ZusatzFuerPruefung.Value, FigurHandSitz.AusFuerPruefung.Value);
        FigurHandSitz.ZusatzFuerPruefung.Value = zusatz;
        FigurHandSitz.AusFuerPruefung.Value = ohneHeben;
        var sf = new Spielfigur(aussehen);
        wurzel.AddChild(sf.Knoten);
        try
        {
            const float dt = 1f / 60f;
            var alte = Innenraum.FigurHoehe / Innenraum.Meter;
            var hl = (Ort: new Vector3(0f, 0.45f, 0f), Blick: 0f, AlteGroesse: alte);
            var sk = sf.Modell.Skelett;
            var diagT = System.Environment.GetEnvironmentVariable("B2HANDDIAG") == "1";
            for (var i = 0; i < 120; i++)
            {
                sf.Takt(dt, hl.Ort, 0f, 1f, 0f, FigurTun.Sitzen, hl);
                if (diagT && i % 6 == 5)
                {
                    var td = FigurHandSitz.Messen(sk, sf.Modell.Haut, sf.Modell.Kleidung, sk.GetBoneGlobalPose, Vector3.Zero);
                    var mmd = sk.GlobalTransform.Basis.Y.Length() * 1000f;
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"HANDSITZTAKT {i + 1}: links {td.L * mmd:0.0} frei {td.FreiL * mmd:0.0} ({td.WoL}) rechts {td.R * mmd:0.0} frei {td.FreiR * mmd:0.0}"));
                }
            }
            var st = FigurHandSitz.Stoff.Bauen(sk, sf.Modell.Haut, sf.Modell.Kleidung, sk.GetBoneGlobalPose);
            var t = st.Messen(sk.GetBoneGlobalPose, Vector3.Zero);
            var mm = sk.GlobalTransform.Basis.Y.Length() * 1000f;
            // Teil 23: Finger im eigenen Aermel (schlechtestes Bild) und Gegenprobe (Hand in den Aermel geschoben)
            var (al, ar, awl, awr) = (0f, 0f, "-", "-");
            // nur in der eigentlichen Messung (nicht in den Gegenproben der anderen Fehlerarten; spart Zeit im CI-Teil der Figurpruefung)
            var aermelMessen = zusatz == 0f && !ohneHeben && !FigurHandSitz.OhneSchwenkenFuerPruefung.Value && !FigurHandSitz.OhneSchleifeFuerPruefung.Value
                && !FigurHandSitz.OhneNaechsteFuerPruefung.Value && !FigurHandSitz.OhneNachbarnFuerPruefung.Value && !FigurHandSitz.OhneAbstandFuerPruefung.Value;
            void Aermel()
            {
                if (!aermelMessen) { return; }
                var a = FingerImAermel(sk, sf.Modell.Haut, sf.Modell.Kleidung, sk.GetBoneGlobalPose, mm, 0f);
                if (a.L > al) { (al, awl) = (a.L, a.WoL); }
                if (a.R > ar) { (ar, awr) = (a.R, a.WoR); }
            }
            Aermel();
            var gegenA = !aermelMessen ? (L: 0f, R: 0f, WoL: "-", WoR: "-") : FingerImAermel(sk, sf.Modell.Haut, sf.Modell.Kleidung, sk.GetBoneGlobalPose, mm, GegenprobeAermelMm);
            var haende = FigurHandSitz.HaendeAbstand(sk, sk.GetBoneGlobalPose);
            var ueber = FigurHandSitz.FingerUeberNachbarn(sk, sk.GetBoneGlobalPose, st.FingerFrei(sk.GetBoneGlobalPose), SchwebtMm / mm);
            // Teil 20: eine ganze Sitz-Schleife weiter, jedes zweite Bild; das schlechteste Bild zaehlt (tiefste Hand, groesster Abstand)
            var schleife = (int)MathF.Ceiling(FigurBewegungen.Hole("Sitting_Idle_Loop").Length / dt);
            for (var i = 0; i < schleife; i++)
            {
                sf.Takt(dt, hl.Ort, 0f, 1f, 0f, FigurTun.Sitzen, hl);
                if (i % 2 != 1) { continue; }
                var sti = FigurHandSitz.Stoff.Bauen(sk, sf.Modell.Haut, sf.Modell.Kleidung, sk.GetBoneGlobalPose);
                var ti = sti.Messen(sk.GetBoneGlobalPose, Vector3.Zero);
                haende = Math.Min(haende, FigurHandSitz.HaendeAbstand(sk, sk.GetBoneGlobalPose));
                var ui = FigurHandSitz.FingerUeberNachbarn(sk, sk.GetBoneGlobalPose, sti.FingerFrei(sk.GetBoneGlobalPose), SchwebtMm / mm);
                Aermel();
                for (var q = 0; q < 2; q++) { if (!float.IsNaN(ui[q].Wert) && (float.IsNaN(ueber[q].Wert) || ui[q].Wert > ueber[q].Wert)) { ueber[q] = ui[q]; } }
                static float Mehr(float a, float b) => float.IsNaN(a) ? b : float.IsNaN(b) ? a : Math.Max(a, b);
                t = t with
                {
                    L = Math.Max(t.L, ti.L), R = Math.Max(t.R, ti.R), WoL = ti.L > t.L ? ti.WoL : t.WoL, WoR = ti.R > t.R ? ti.WoR : t.WoR,
                    FreiL = Mehr(t.FreiL, ti.FreiL), FreiR = Mehr(t.FreiR, ti.FreiR),
                };
            }
            var finger = FigurHandSitz.FingerFrei(sk, sf.Modell.Haut, sf.Modell.Kleidung, sk.GetBoneGlobalPose).Select(x => x * mm).ToArray();
            return new Ergebnis(t.L * mm, t.R * mm, $"links {t.WoL}, rechts {t.WoR}", t.FreiL * mm, t.FreiR * mm, finger, haende * mm, ueber[0].Wert * mm, ueber[1].Wert * mm, $"links {ueber[0].Finger}, rechts {ueber[1].Finger}",
                al, ar, $"links {awl}, rechts {awr}", gegenA.L, gegenA.R);
        }
        finally
        {
            wurzel.RemoveChild(sf.Knoten);
            sf.Knoten.QueueFree();
            FigurHandSitz.ZusatzFuerPruefung.Value = az;
            FigurHandSitz.AusFuerPruefung.Value = ao;
        }
    }
}
