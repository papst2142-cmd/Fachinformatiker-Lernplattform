// A 1.65.0 Teil 10 (Nico 16.12.2026 17:33 MEZ: "Anhalten aus vollem Rennen: die Beine flippen nach vorn weg, als ob man die Figur an
// den Schultern nach hinten zieht"; Fund Rock-Thread: Schuhe verschwinden kurz beim Uebergang ins Sitzen und beim Aufstehen aus der
// Hocke). Pruefung der Uebergaenge mit der echten Spielfigur (Spielfigur.Takt wie das Spiel, 60 Bilder je Sekunde, Auslauf beim
// Loslassen wie Haupt.Spiel ueber FigurGang.Auslauf):
//  a) Anhalten aus Gehen, ruhigem Laufschritt und Hoechsttempo; b) Stehen -> Hocken -> Stehen; c) Stehen -> Sitzen -> Stehen.
// Gemessen je Bild: Fuesse (Ballen, Fussknochen) unter dem Boden (Schuh im Boden = "verschwindet") und Ruck der Fuesse gegenueber dem
// Becken (waagrecht, Aenderung der Geschwindigkeit von einem Bild zum naechsten, "flippt"); beim Anhalten beides nur nach dem Loslassen. Mit B2UEBERGANGDIAG=1 schreibt sie jedes Bild (nur Probe).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurUebergangPruefung
{
    public readonly record struct Ergebnis(float TiefCm, string TiefWo, float SprungCm, string SprungWo, float HaltCm, float RutschCm = 0f, string RutschWo = "-", float LuftS = 0f, string LuftWo = "-", float BallMm = 0f, string BallWo = "-", float BremsLuftS = 0f, string BremsLuftWo = "-", float BeckenCm = 0f, string BeckenWo = "-", float ZehGradS = 0f, string ZehWo = "-");

    /// <summary>Grenzen: Fuesse hoechstens UnterCm unter dem Boden des Stehens; beim Anhalten rueckt kein Fuss gegenueber dem Becken
    /// mehr als SprungCm (Ruck je Bild) (Halt = groesste Verschiebung durch den Fuss-Halt, nur gemeldet).</summary>
    public const float UnterCm = 1f, SprungCm = 8f;

    /// <summary>A 1.66.0 Teil 15 (Nico 17.12.2026 21:28 MEZ, Rundum-Video Hosenanzug Sekunde 24: "wenn die Dame beim Rennen aufhoert,
    /// glitschen die Beine nochmal"): beim Anhalten und Aufstehen (letzter Abschnitt jedes Ablaufs) rutscht kein Fuss, der am Boden steht (Ballen hoechstens BodenCm ueber dem Boden
    /// des Stehens), waagrecht in der Welt um mehr als RutschCm (wie FigurGangPruefung.RutschenCm) waehrend er steht. Gegenprobe:
    /// derselbe Ablauf, aber die Figur gleitet nach dem Loslassen noch GegenprobeGleitenMs weiter (muss rot sein).</summary>
    public const float RutschCm = 2f, BodenCm = 2f, GegenprobeGleitenMs = 0.5f;

    /// <summary>A 1.68.0 Teil 22 (Nico 18.12.2026 07:51 MEZ, Rock-Video Sekunde 44: beim Stehenbleiben nach dem Rennen knickt das linke Bein
    /// hart nach): Fehlerart "Fuss haengt in der Luft": nach dem Wechsel ins Stehen (Anhalten, letzter Abschnitt, nicht "gang") liegt kein
    /// Ballen laenger als LuftS am Stueck mehr als LuftCm (Hub eines Ruheschritts 5 cm plus BodenCm) ueber dem Boden des Stehens (ein
    /// Ruheschritt dauert je Fuss 0,3 s). Gegenprobe: Ruheschritt wie Teil 21 (Spielfigur.RuheErsterNachWegFuerPruefung), anhalten_hoechst
    /// bei mindestens einem Koerper rot.</summary>
    public const float LuftCm = 7f, LuftS = 0.3f;

    /// <summary>A 1.68.0 Teil 22 Punkt 2: so viele Haltezeiten (je 1/30 s nach 3 s Rennen) prueft die Fehlerart "Fuss in der Luft"
    /// zusaetzlich (Ablaeufe anhalten_zeit1..n).</summary>
    public const int AnhaltenZeiten = 10;

    /// <summary>A 1.68.0 Teil 22 (Nico 18.12.2026 12:40 MEZ, Anhalten aus dem Rennen: "das Bein knickt komplett nach hinten durch, dann ist
    /// es wie ein C ... das Knie drueckt nach vorne durch"): zwei Fehlerarten beim Anhalten (letzter Abschnitt):
    /// "Bein haengt beim Bremsen" (aus dem Joggen/Rennen, nicht anhalten_gehen): im Auslauf (noch "gang", Tempo unter dem eigenen Gehtempo) liegt kein Ballen laenger als LuftS am Stueck
    /// mehr als LuftCm ueber dem Boden (bisher bis 0,5 s, der Schritt lief in Zeitlupe); Gegenprobe Spielfigur.BremsStehenAltFuerPruefung.
    /// "Becken springt": nach dem Wechsel ins Stehen aendert sich die Hoehe des Beckens von einem Bild zum naechsten um hoechstens
    /// BeckenRuckCm mehr als im Bild davor (zweite Differenz, das Bild des Wechsels zaehlt mit; bisher 22 mm im ersten Bild des Stehens, das
    /// Standbein streckte sich in einem Bild durch); Grenze wie UnterCm;
    /// Gegenprobe Spielfigur.HebungSprungAltFuerPruefung. Geprueft in anhalten_hoechst und anhalten_brems1..n (Hoechsttempo, Halt zu
    /// AnhaltenZeiten Zeitpunkten im Schritt); Gegenprobe = beide alt, bei anhalten_brems bei mindestens einem Koerper rot.</summary>
    public const float BeckenRuckCm = UnterCm;

    /// <summary>A 1.68.0 Teil 22 (Sammelliste 599: beim gewoehnlichen Losgehen aus dem Stehen sprang ein Fuss 26 cm in einem Bild):
    /// Fehlerart "Ballen springt" in allen Ablaeufen und jedem Abschnitt: kein STEHENDER Ballen (im Bild davor hoechstens BodenCm ueber dem
    /// Boden des Stehens und waagrecht hoechstens BallStehMm bewegt, auch jetzt am Boden) bewegt sich in einem Bild waagrecht weiter als BallSprungMm (wie
    /// FigurAufstehenPruefung j). Neue Ablaeufe "losgehen" (Stehen, dann Gehen im Hoechsttempo) und "losgehen_ruhig"; Gegenprobe: alter Stand
    /// (AlteUebergaengeFuerPruefung, ohne Nachsetzen im ersten Schritt) bei "losgehen" bei mindestens einem Koerper rot.</summary>
    public const float BallSprungMm = FigurAufstehenPruefung.BallSprungMm, BallStehMm = FigurAufstehenPruefung.BallStehMm;

    /// <summary>Nur die Gegenprobe: Uebergaenge wie bis Teil 9 (kein Mischen der Hoehe, keine Boden-Regel, kein Loesen des Fuss-Halts;
    /// AsyncLocal, Sammelliste 307).</summary>
    public static readonly System.Threading.AsyncLocal<bool> AlteUebergaengeFuerPruefung = new();

    /// <summary>A 1.68.0 Teil 24 (Nico 18.12.2026 18:32 MEZ, Zehen "flippen noch ein bisschen nach oben"): Fehlerart "Zehen springen"
    /// in allen Ablaeufen: die Zehen-Hebung gegen den Boden (Spielfigur.ZehGrad) aendert sich schneller als Spielfigur.ZehGradJeS (Grad je
    /// Sekunde, plus 1 Grad je Sekunde fuer Rundung). Gegenprobe: Losgehen mit Zehen-Hebung ohne Tempo-Grenze wie Teil 23 bei mindestens
    /// einem Koerper rot.</summary>
    public const float ZehSprungZugabe = 1f;

    private static bool Diag => System.Environment.GetEnvironmentVariable("B2UEBERGANGDIAG") == "1";

    /// <summary>Ein Ablauf: Liste von (Dauer s, Tun, Wunsch-Tempo m/s); Tempo 0 bei Stehen = loslassen (Auslauf).</summary>
    public static Ergebnis Pruefen(Node wurzel, PyObjekt aussehen, string name, (float Dauer, FigurTun Tun, float Ms)[] ablauf, float gleiten = 0f)
    {
        var sf = new Spielfigur(aussehen);
        wurzel.AddChild(sf.Knoten);
        var sk = sf.Modell.Skelett;
        var kn = new[] { "ball_l", "ball_r", "foot_l", "foot_r" }.Select(sk.FindBone).ToArray();
        var becken = sk.FindBone("pelvis");
        const float dt = 1f / 60f;
        var einheiten = 1f;
        var ort = Vector3.Zero;
        var gehMs = 0f;
        var auslauf = 0f;
        float? ruheTief = null;
        var (tief, tiefWo, sprung, sprungWo, halt) = (0f, "-", 0f, "-", 0f);
        var letzter = ablauf.Length - 1;
        var nr = -1;
        Vector3[]? alt = null;
        Vector3[]? alt2 = null;
        var t = 0f;
        var (rutsch, rutschWo) = (0f, "-");
        var (luft, luftWo) = (0f, "-");
        var luftSeit = new float[2];
        var (ball, ballWo) = (0f, "-");
        Vector3[]? ballAlt = null, ballAlt2 = null;
        var (bremsLuft, bremsLuftWo) = (0f, "-");
        var bremsSeit = new float[2];
        var (beckenRuck, beckenWo) = (0f, "-");
        float? beckenAlt = null, beckenAlt2 = null;
        var stand = new Vector3?[2];
        var zehAlt = new float[2];
        var (zehS, zehWo) = (0f, "-");
        var amBoden = new int[2];
        foreach (var (dauer, tun, wunsch0) in ablauf)
        {
            nr++;
            // Teil 22: Tempo -1 = Rennen wie im Spiel (Spielfigur.RennMs, Frau 7,67 m/s; schneller als FigurGang.HoechstMs)
            var wunsch = wunsch0 < 0f ? sf.RennMs : wunsch0;
            var bilder = (int)MathF.Round(dauer / dt);
            for (var i = 0; i < bilder; i++, t += dt)
            {
                var gehend = tun == FigurTun.Gehen;
                if (gehend && wunsch > 0f) { gehMs = FigurGang.Naeher(Math.Max(gehMs, FigurGang.Anlauf), wunsch, dt); auslauf = 0f; }
                else if (tun == FigurTun.Gehen || tun == FigurTun.Stehen)
                {
                    (gehMs, auslauf) = FigurGang.Auslauf(gehMs, auslauf, dt, sf.KannStehen);
                }
                else { gehMs = 0f; auslauf = 0f; }
                ort += new Vector3(0f, 0f, (gehMs + (nr == letzter ? gleiten : 0f)) * dt);
                var tunJetzt = tun == FigurTun.Sitzen ? FigurTun.Sitzen : tun == FigurTun.Ducken ? FigurTun.Ducken : FigurTun.Gehen;
                (Vector3, float, float)? haltung = tun == FigurTun.Sitzen ? (ort, 0f, Innenraum.FigurHoehe / Innenraum.Meter) : null;
                sf.Takt(dt, ort, 0f, einheiten, gehMs, tunJetzt, haltung);
                for (var zs = 0; zs < 2; zs++)
                {
                    var zg = Math.Abs(sf.ZehGrad[zs] - zehAlt[zs]) / dt;
                    if (zg > zehS) { (zehS, zehWo) = (zg, string.Create(CultureInfo.InvariantCulture, $"{name} {t:0.00} s {(zs == 0 ? "links" : "rechts")} {zehAlt[zs]:0.0} -> {sf.ZehGrad[zs]:0.0} Grad")); }
                    zehAlt[zs] = sf.ZehGrad[zs];
                }
                var p = kn.Select(k => sk.GlobalTransform * sk.GetBoneGlobalPose(k).Origin).ToArray();
                var b = sk.GlobalTransform * sk.GetBoneGlobalPose(becken).Origin;
                var tiefst = p.Min(q => q.Y) - ort.Y;
                ruheTief ??= tiefst;
                var unter = (ruheTief.Value - tiefst) * 100f;
                var rel = p.Select(q => new Vector3(q.X - b.X, 0f, q.Z - b.Z)).ToArray();
                // Ruck: Aenderung der Fuss-Geschwindigkeit gegenueber dem Becken von einem Bild zum naechsten (zweite Differenz); im
                // Laufen bewegt sich der Fuss gleichmaessig schnell (bei 6 m/s rund 10 cm je Bild), ein Sprung aendert sie auf einmal
                var sp = alt is null || alt2 is null ? 0f : Enumerable.Range(0, rel.Length).Max(i => (rel[i] - (2f * alt[i]) + alt2[i]).Length()) * 100f;
                alt2 = alt;
                alt = rel;
                var (_, _, art) = sf.Stand;
                var wo = string.Create(CultureInfo.InvariantCulture, $"{name} {t:0.00} s {art}");
                // unter dem Boden: nicht im Laufen (dort drueckt der Ballen beim Abstossen natuerlich tiefer als im Stehen)
                if (unter > tief && art != "gang") { (tief, tiefWo) = (unter, wo); }
                // Sprung und Halt nur im letzten Abschnitt (Anhalten; im Laufen bewegt sich der schwingende Fuss natuerlich schnell)
                if (nr == letzter && sp > sprung) { (sprung, sprungWo) = (sp, wo); }
                if (nr == letzter) { halt = Math.Max(halt, sf.HaltVerschub * 100f); }
                // Teil 22: stehender Ballen springt (Sammelliste 599)
                if (ballAlt is not null && ballAlt2 is not null)
                {
                    for (var f = 0; f < 2; f++)
                    {
                        // am Boden im Bild davor UND jetzt (Abstossen im Rennen: der Ballen hebt ab und beschleunigt, 7 cm im ersten Bild)
                        var amB = (ballAlt[f].Y - ort.Y - ruheTief.Value) * 100f <= BodenCm && (p[f].Y - ort.Y - ruheTief.Value) * 100f <= BodenCm;
                        var still = new Vector2(ballAlt[f].X - ballAlt2[f].X, ballAlt[f].Z - ballAlt2[f].Z).Length() * 1000f <= BallStehMm;
                        if (!amB || !still) { continue; }
                        var w = new Vector2(p[f].X - ballAlt[f].X, p[f].Z - ballAlt[f].Z).Length() * 1000f;
                        if (w > ball) { (ball, ballWo) = (w, wo + (f == 0 ? " ball_l" : " ball_r")); }
                    }
                }
                ballAlt2 = ballAlt;
                ballAlt = [p[0], p[1]];
                // Teil 22: Fuss haengt nach dem Wechsel ins Stehen in der Luft
                for (var f = 0; f < 2; f++)
                {
                    var hoch = nr == letzter && art != "gang" && (p[f].Y - ort.Y - ruheTief.Value) * 100f > LuftCm;
                    luftSeit[f] = hoch ? luftSeit[f] + dt : 0f;
                    if (luftSeit[f] > luft) { (luft, luftWo) = (luftSeit[f], wo + (f == 0 ? " ball_l" : " ball_r")); }
                }
                // Teil 22 (Nico 12:40 MEZ): Bein haengt beim Bremsen (Auslauf, noch im Gang unter dem eigenen Gehtempo) und Becken springt
                for (var f = 0; f < 2; f++)
                {
                    var hoch = nr == letzter && art == "gang" && gehMs < sf.GehMs && (p[f].Y - ort.Y - ruheTief.Value) * 100f > LuftCm;
                    bremsSeit[f] = hoch ? bremsSeit[f] + dt : 0f;
                    if (bremsSeit[f] > bremsLuft) { (bremsLuft, bremsLuftWo) = (bremsSeit[f], wo + (f == 0 ? " ball_l" : " ball_r")); }
                }
                var bh = b.Y - ort.Y;
                if (nr == letzter && art != "gang" && beckenAlt is { } ba && beckenAlt2 is { } ba2)
                {
                    var br = Math.Abs(bh - (2f * ba) + ba2) * 100f;
                    if (br > beckenRuck) { (beckenRuck, beckenWo) = (br, wo); }
                }
                beckenAlt2 = beckenAlt;
                beckenAlt = bh;
                // Rutschen beim Anhalten (Teil 15): ein Ballen, der zwei Bilder hintereinander am Boden steht, bleibt waagrecht an seinem Platz
                for (var f = 0; f < 2; f++)
                {
                    var amB = (p[f].Y - ort.Y - ruheTief.Value) * 100f <= BodenCm;
                    amBoden[f] = amB ? amBoden[f] + 1 : 0;
                    if (amBoden[f] < 2 || nr != letzter) { stand[f] = amBoden[f] >= 1 ? p[f] : null; continue; }
                    stand[f] ??= p[f];
                    var w = new Vector2(p[f].X - stand[f]!.Value.X, p[f].Z - stand[f]!.Value.Z).Length() * 100f;
                    if (w > rutsch) { (rutsch, rutschWo) = (w, wo + (f == 0 ? " ball_l" : " ball_r")); }
                    if (Diag) { GD.Print(string.Create(CultureInfo.InvariantCulture, $"RUTSCHDIAG {wo} f{f} w {w:0.0} y {(p[f].Y - ort.Y - ruheTief.Value) * 100f:0.0} x {p[f].X:0.000} z {p[f].Z:0.000}")); }
                }
                if (Diag)
                {
                    float Knie(string seite)
                    {
                        var (o, u, f) = (sk.GetBoneGlobalPose(sk.FindBone("thigh" + seite)).Origin, sk.GetBoneGlobalPose(sk.FindBone("calf" + seite)).Origin, sk.GetBoneGlobalPose(sk.FindBone("foot" + seite)).Origin);
                        return Mathf.RadToDeg((u - o).AngleTo(f - u));
                    }
                    GD.Print(string.Create(CultureInfo.InvariantCulture,
                        $"KNIEDIAG {name} t {t:0.000} {art} ms {gehMs:0.00} knieL {Knie("_l"):0.0} knieR {Knie("_r"):0.0} ballLy {p[0].Y - ort.Y:0.000} ballRy {p[1].Y - ort.Y:0.000} footLy {p[2].Y - ort.Y:0.000} footRy {p[3].Y - ort.Y:0.000}"));
                    GD.Print(string.Create(CultureInfo.InvariantCulture,
                        $"UEBERGANGDIAG {name} t {t:0.000} {art} ms {gehMs:0.00} m {sf.Stand.Mischung:0.00} becken {b.Y - ort.Y:0.000} {b.Z - ort.Z:0.000} ballL {rel[0].Z:0.000} ballR {rel[1].Z:0.000} tief {tiefst:0.000} unter {unter:0.0} sprung {sp:0.0} phase {sf.Stand.Phase:0.000} halt {sf.HaltVerschub:0.000} ballLy {p[0].Y - ort.Y:0.000} ballRy {p[1].Y - ort.Y:0.000} knoten {sf.Knoten.Position.Y - ort.Y:0.000}"));
                }
            }
        }
        sf.Knoten.QueueFree();
        return new Ergebnis(tief, tiefWo, sprung, sprungWo, halt, rutsch, rutschWo, luft, luftWo, ball, ballWo, bremsLuft, bremsLuftWo, beckenRuck, beckenWo, zehS, zehWo);
    }

    /// <summary>Teil des Berichts (pruefung.json) und rote Funde: je Koerper die Ablaeufe, jetzt und Gegenprobe (alter Stand).</summary>
    public static string Bericht(Node wurzel, List<string> rotListe)
    {
        var zeilen = new List<string>();
        var gegen = new Dictionary<string, bool>();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            var aus = new PyObjekt { { "koerper", k }, { "kleidung", "alltag" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
            var ablaeufe = new (string, (float, FigurTun, float)[])[]
            {
                ("anhalten_gehen", [(3f, FigurTun.Gehen, 0.98f), (3f, FigurTun.Stehen, 0f)]),
                ("anhalten_ruhig", [(3f, FigurTun.Gehen, FigurGang.RuhigMs), (3f, FigurTun.Stehen, 0f)]),
                ("anhalten_hoechst", [(3f, FigurTun.Gehen, FigurGang.HoechstMs), (3f, FigurTun.Stehen, 0f)]),
                ("hocken", [(1f, FigurTun.Stehen, 0f), (2f, FigurTun.Ducken, 0f), (2f, FigurTun.Stehen, 0f)]),
                ("sitzen", [(1f, FigurTun.Stehen, 0f), (2f, FigurTun.Sitzen, 0f), (2f, FigurTun.Stehen, 0f)]),
                ("losgehen", [(1f, FigurTun.Stehen, 0f), (2f, FigurTun.Gehen, FigurGang.HoechstMs)]),
                ("losgehen_ruhig", [(1f, FigurTun.Stehen, 0f), (2f, FigurTun.Gehen, FigurGang.RuhigMs)]),
            };
            // A 1.68.0 Teil 22 (Nico 18.12.2026 11:03 MEZ, Punkt 2 "Bein beim Anhalten aus dem Rennen"; Pruefbilder 5: bei 7 von 10
            // Haltezeiten haengt ein Bein 0,5 s in der Luft): Anhalten aus dem Rennen wie im Spiel (RennMs) zu AnhaltenZeiten Zeitpunkten im Schritt
            // (je ein Bild bei 30 Bildern/s nach 3 s), auch wenn beide Fuesse in der Luft sind
            ablaeufe = [.. ablaeufe, .. Enumerable.Range(1, AnhaltenZeiten).Select(i => ($"anhalten_zeit{i}", new (float, FigurTun, float)[] { (3f + (i / 30f), FigurTun.Gehen, -1f), (3f, FigurTun.Stehen, 0f) }))];
            // Teil 22 (Nico 12:40 MEZ): Anhalten aus dem Hoechsttempo des Spiels zu AnhaltenZeiten Zeitpunkten im Schritt (Bein haengt beim
            // Bremsen, Becken springt); Gegenprobe = Bremsen und Wechsel ins Stehen wie bis Teil 22
            ablaeufe = [.. ablaeufe, .. Enumerable.Range(1, AnhaltenZeiten).Select(i => ($"anhalten_brems{i}", new (float, FigurTun, float)[] { (3f + (i / 30f), FigurTun.Gehen, FigurGang.HoechstMs), (3f, FigurTun.Stehen, 0f) }))];
            foreach (var (name, ab) in ablaeufe)
            {
                if (System.Environment.GetEnvironmentVariable("B2UEBERGANGNUR") is { Length: > 0 } nur && !name.StartsWith(nur, StringComparison.Ordinal)) { continue; }
                // Teil 22 Punkt 2: Gegenprobe der Haltezeiten = Ruheschritt wie bis Teil 21 (zweiter Fuss wartet in der Luft,
                // Spielfigur.RuheZweiterWartetFuerPruefung), dazu Bremsen und Wechsel ins Stehen wie bis Teil 22 (Nico 12:40 MEZ)
                var zeit = name.StartsWith("anhalten_zeit", StringComparison.Ordinal);
                var brems = name.StartsWith("anhalten_brems", StringComparison.Ordinal);
                foreach (var alt in new[] { false, true })
                {
                    AlteUebergaengeFuerPruefung.Value = alt && !zeit && !brems;
                    Spielfigur.RuheZweiterWartetFuerPruefung.Value = alt && zeit;
                    Spielfigur.BremsStehenAltFuerPruefung.Value = alt && (brems || zeit);
                    Spielfigur.HebungSprungAltFuerPruefung.Value = alt && (brems || zeit);
                    Ergebnis e;
                    try { e = Pruefen(wurzel, aus, name, ab); }
                    finally
                    {
                        AlteUebergaengeFuerPruefung.Value = false;
                        Spielfigur.RuheZweiterWartetFuerPruefung.Value = false;
                        Spielfigur.BremsStehenAltFuerPruefung.Value = false;
                        Spielfigur.HebungSprungAltFuerPruefung.Value = false;
                    }
                    var anhalten = name.StartsWith("anhalten", StringComparison.Ordinal);
                    // (Haltezeiten im Spiel-Renntempo: Fehlerart "Fuss in der Luft" und "unter dem Boden"; Sprung, Rutschen und Ballen im
                    // Renntempo RennMs sind Sammelliste 601, auch in Rock-Version 7 so)
                    // (Bein haengt beim Bremsen: nur aus dem Joggen/Rennen, das Anhalten aus dem Gehen bleibt wie es ist, Nico 11:58 MEZ)
                    var bremsRot = anhalten && ((name != "anhalten_gehen" && e.BremsLuftS > LuftS) || e.BeckenCm > BeckenRuckCm);
                    // (anhalten_brems: nur die beiden Fehlerarten von Nico 12:40 MEZ und unter dem Boden; die uebrigen prueft anhalten_hoechst)
                    var zehRot = e.ZehGradS > Spielfigur.ZehGradJeS + ZehSprungZugabe;
                    var r = zehRot || (brems ? e.TiefCm > UnterCm || bremsRot
                        : zeit ? e.TiefCm > UnterCm || e.LuftS > LuftS || bremsRot
                        : e.TiefCm > UnterCm || e.RutschCm > RutschCm || (anhalten && e.SprungCm > SprungCm) || (anhalten && e.LuftS > LuftS) || e.BallMm > BallSprungMm || bremsRot);
                    var art = alt ? "gegenprobe" : "jetzt";
                    if (!alt && r) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Uebergang {k} {name}: unter Boden {e.TiefCm:0.0} cm (Grenze {UnterCm}), Sprung {e.SprungCm:0.0} cm (Grenze {SprungCm}), Rutschen {e.RutschCm:0.0} cm (Grenze {RutschCm}, {e.RutschWo}), Fuss in der Luft {e.LuftS:0.00} s (Grenze {LuftS}, {e.LuftWo}), Ballen springt {e.BallMm:0} mm (Grenze {BallSprungMm}, {e.BallWo}), Bein haengt beim Bremsen {e.BremsLuftS:0.00} s (Grenze {LuftS}, {e.BremsLuftWo}), Becken springt {e.BeckenCm:0.0} cm (Grenze {BeckenRuckCm}, {e.BeckenWo}), Zehen springen {e.ZehGradS:0} Grad/s (Grenze {Spielfigur.ZehGradJeS + ZehSprungZugabe:0}, {e.ZehWo})")); }
                    zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"ablauf\":\"{name}\",\"stand\":\"{art}\",\"unter_boden_cm\":{e.TiefCm:0.0},\"wo\":\"{e.TiefWo}\",\"sprung_cm\":{e.SprungCm:0.0},\"sprung_wo\":\"{e.SprungWo}\",\"halt_cm\":{e.HaltCm:0.0},\"rutsch_cm\":{e.RutschCm:0.0},\"rutsch_wo\":\"{e.RutschWo}\",\"luft_s\":{e.LuftS:0.00},\"luft_wo\":\"{e.LuftWo}\",\"ballen_mm\":{e.BallMm:0},\"ballen_wo\":\"{e.BallWo}\",\"brems_luft_s\":{e.BremsLuftS:0.00},\"brems_luft_wo\":\"{e.BremsLuftWo}\",\"becken_cm\":{e.BeckenCm:0.0},\"becken_wo\":\"{e.BeckenWo}\",\"zeh_grad_s\":{e.ZehGradS:0},\"zeh_wo\":\"{e.ZehWo}\",\"rot\":{(r ? "true" : "false")}}}"));
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG uebergang {k} {name} {art}: unter boden {e.TiefCm:0.0} cm ({e.TiefWo}) sprung {e.SprungCm:0.0} cm ({e.SprungWo}) rutsch {e.RutschCm:0.0} cm ({e.RutschWo}) halt {e.HaltCm:0.0} cm luft {e.LuftS:0.00} s ({e.LuftWo}) ballen {e.BallMm:0} mm ({e.BallWo}) bremsluft {e.BremsLuftS:0.00} s ({e.BremsLuftWo}) becken {e.BeckenCm:0.0} cm ({e.BeckenWo}) zehen {e.ZehGradS:0} grad/s ({e.ZehWo}) {(r ? "ROT" : "ok")}"));
                    var gk = zeit ? "anhalten_zeit" : brems ? "anhalten_brems" : name;
                    if (alt) { gegen[gk] = gegen.GetValueOrDefault(gk) || r; }
                }
            }
        }
        // Gegenprobe Rutschen (Teil 15): Anhalten aus dem Hoechsttempo, die Figur gleitet nach dem Loslassen noch weiter: rot je Koerper
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            if (System.Environment.GetEnvironmentVariable("B2UEBERGANGNUR") is { Length: > 0 } nur2 && nur2 != "anhalten_hoechst") { continue; }
            var aus = new PyObjekt { { "koerper", k }, { "kleidung", "alltag" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
            var g = Pruefen(wurzel, aus, "gegenprobe_rutschen", [(3f, FigurTun.Gehen, FigurGang.HoechstMs), (3f, FigurTun.Stehen, 0f)], GegenprobeGleitenMs);
            if (g.RutschCm <= RutschCm) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Gegenprobe Uebergang Rutschen {k}: gleitende Figur nicht rot ({g.RutschCm:0.0} cm, Pruefung blind)")); }
            zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"ablauf\":\"anhalten_hoechst\",\"stand\":\"gegenprobe_rutschen\",\"rutsch_cm\":{g.RutschCm:0.0},\"rutsch_wo\":\"{g.RutschWo}\"}}"));
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG uebergang {k} gegenprobe_rutschen: rutsch {g.RutschCm:0.0} cm ({g.RutschWo})"));
        }
        // Gegenprobe Teil 22: Ruheschritt wie Teil 21 (erst der Fuss mit dem weiteren Weg), Anhalten aus dem Hoechsttempo: bei mindestens
        // einem Koerper haengt ein Fuss laenger als LuftS in der Luft
        if (System.Environment.GetEnvironmentVariable("B2UEBERGANGNUR") is not { Length: > 0 } nur3 || nur3 == "anhalten_hoechst")
        {
            var luftRot = false;
            var luftText = "";
            foreach (var (k, _) in FigurTabelle.Koerper)
            {
                var aus = new PyObjekt { { "koerper", k }, { "kleidung", "alltag" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
                // (Stand wie Teil 21: auch zweiter Fuss wartet, Bremsen und Wechsel ins Stehen wie bis Teil 22, sonst setzt der Fuss schon im Auslauf auf)
                Spielfigur.RuheErsterNachWegFuerPruefung.Value = true;
                Spielfigur.RuheZweiterWartetFuerPruefung.Value = true;
                Spielfigur.BremsStehenAltFuerPruefung.Value = true;
                Spielfigur.HebungSprungAltFuerPruefung.Value = true;
                Ergebnis g;
                try { g = Pruefen(wurzel, aus, "gegenprobe_luft", [(3f, FigurTun.Gehen, FigurGang.HoechstMs), (3f, FigurTun.Stehen, 0f)]); }
                finally
                {
                    Spielfigur.RuheErsterNachWegFuerPruefung.Value = false;
                    Spielfigur.RuheZweiterWartetFuerPruefung.Value = false;
                    Spielfigur.BremsStehenAltFuerPruefung.Value = false;
                    Spielfigur.HebungSprungAltFuerPruefung.Value = false;
                }
                luftRot |= g.LuftS > LuftS;
                luftText += string.Create(CultureInfo.InvariantCulture, $" {k} {g.LuftS:0.00} s;");
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"ablauf\":\"anhalten_hoechst\",\"stand\":\"gegenprobe_luft\",\"luft_s\":{g.LuftS:0.00},\"luft_wo\":\"{g.LuftWo}\"}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG uebergang {k} gegenprobe_luft: luft {g.LuftS:0.00} s ({g.LuftWo})"));
            }
            if (!luftRot) { rotListe.Add($"Gegenprobe Uebergang Fuss in der Luft: Ruheschritt wie Teil 21 nicht rot (Pruefung blind;{luftText})"); }
        }
        // Gegenprobe Teil 24: Losgehen mit Zehen-Hebung ohne Tempo-Grenze wie Teil 23 ist bei mindestens einem Koerper rot
        if (System.Environment.GetEnvironmentVariable("B2UEBERGANGNUR") is not { Length: > 0 } nur4 || "losgehen".StartsWith(nur4, StringComparison.Ordinal))
        {
            var zehRotG = false;
            var zehText = "";
            foreach (var (k, _) in FigurTabelle.Koerper)
            {
                var aus = new PyObjekt { { "koerper", k }, { "kleidung", "alltag" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
                Spielfigur.ZehSprungAltFuerPruefung.Value = true;
                Ergebnis g;
                try { g = Pruefen(wurzel, aus, "gegenprobe_zehen", [(1f, FigurTun.Stehen, 0f), (2f, FigurTun.Gehen, 0.98f), (3f, FigurTun.Stehen, 0f)]); }
                finally { Spielfigur.ZehSprungAltFuerPruefung.Value = false; }
                zehRotG |= g.ZehGradS > Spielfigur.ZehGradJeS + ZehSprungZugabe;
                zehText += string.Create(CultureInfo.InvariantCulture, $" {k} {g.ZehGradS:0} Grad/s;");
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"ablauf\":\"losgehen\",\"stand\":\"gegenprobe_zehen\",\"zeh_grad_s\":{g.ZehGradS:0},\"zeh_wo\":\"{g.ZehWo}\"}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG uebergang {k} gegenprobe_zehen: zehen {g.ZehGradS:0} grad/s ({g.ZehWo})"));
            }
            if (!zehRotG) { rotListe.Add($"Gegenprobe Uebergang Zehen springen: Zehen-Hebung wie Teil 23 nicht rot (Pruefung blind;{zehText})"); }
        }
        // Gegenprobe: der alte Stand ist beim Hocken, Sitzen und Anhalten aus dem Hoechsttempo bei mindestens einem Koerper rot (sonst ist
        // die Pruefung blind)
        foreach (var (n, g) in gegen.Where(x => !x.Value && x.Key is "hocken" or "sitzen" or "anhalten_hoechst" or "losgehen" or "anhalten_zeit" or "anhalten_brems"))
        {
            rotListe.Add($"Gegenprobe Uebergang {n}: alter Stand nicht rot (Pruefung blind)");
        }
        return string.Join(",\n", zeilen);
    }
}
