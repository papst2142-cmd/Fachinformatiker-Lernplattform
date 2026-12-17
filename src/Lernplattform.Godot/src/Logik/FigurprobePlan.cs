// A 1.65.0 (Weisung P12-931 Baustein 5, Kurzplan B2P-44/B2P-48 Schritt 2): Plan der Pruefszene im echten Spiel. Jede Aufnahme =
// ein Aussehen der Spielfigur, eine Bewegung (wie im Spiel: stehen, gehen, joggen, rennen, ducken; oder eine feste Haltung einer
// Bewegung "anim:<Name>@<Sekunde>"), ein Rahmen (ganze Figur oder nah an einem Knochen) und Blicke (Grad um die Figur, 0 = von vorn).
// Der Plan "voll" deckt ab, was P12-931 auf dem Spielbild misst: Hautton Gesicht = Hals = Haende je Hautstufe (P12-932),
// gewaehlte = gezeigte Farbe (Stoff, Haut, Haar, Bart; P12-929), Loecher und Durchstiche je Koerper, Outfit und mehreren Bewegungen,
// dazu die Referenzbilder abgenommener Staende (Baustein 6, werkzeuge/godot/figurprobe_daten/referenz/referenz.json). Eine Liste (JSON) kann eigene Aufnahmen
// bringen (Pruefbilder bei Rot, Baustein 4; Bilder fuer Meldungen).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;

namespace Lernplattform.GodotTeil;

/// <summary>Eine Aufnahme der Pruefszene.</summary>
/// <param name="Punkte">Stellen im Skelettraum der Figur (Meter der Datei, wie die Pruefungen rechnen), im Bild markiert.</param>
public sealed record FigurAufnahme(string Name, string Zweck, PyObjekt Aussehen, string Tun, float Zeit, int[] Blicke, string Rahmen,
    string? Stelle = null, float[][]? Punkte = null, float Groesse = 0f, float Neigung = 0f, bool OhneBoden = false);

public static class FigurprobePlan
{
    /// <summary>Hautstufen der Figur-Anlage (Aussehen "haut").</summary>
    public static IEnumerable<string> Hautstufen => Aussehen.WahlFuer("haut").Select(x => x.Kennung);

    /// <summary>Bewegungen der Loch-Pruefung: Stehen, Gehen, zwei Lagen Joggen (Arme vorn und hinten) und Ducken (wie im Spiel
    /// gesteuert). Jede Haltung einzeln pruefen die Pruefungen der Netze (FigurPruefung, 30 Bilder je Sekunde jeder Bewegung).</summary>
    public static readonly (string Tun, float Zeit)[] LochBewegungen =
    [
        ("stehen", 1.0f), ("gehen", 1.0f), ("joggen", 1.0f), ("joggen", 1.17f), ("ducken", 1.0f),
    ];

    /// <summary>
    /// A 1.66.0 (Weisung P12-992, Nicos Dauerregel 17.12.: jeder Fund wird Fehlerart): feste Haltungen, in denen die Funde aus B2P-50n
    /// lagen und die die Loch-Pruefung vorher nie sah (Sitzen, Hocke, Kriechen): Hinsetzen 1,25 s (Pullover-Ecke am Hals, Kerbe im
    /// Schritt), Sitzen, Hocke (Zacken Hosenanzug), Kriechen Anfang 1,07 s (Sohle Mann Hemd), Kriechen Mitte. Je Outfit ganz und Rumpf
    /// nah (Huefte bis Brust), rundum, mit allen Messungen der Loch-Pruefung.
    /// </summary>
    public static readonly string[] Haltungen = ["GroundSit_Enter@1.25", "GroundSit_Idle_Loop@0%", "Crouch_Idle_Loop@0%", "Crawl_Enter@1.07", "Crawl_Fwd_Loop@50%"];

    /// <summary>Bildhoehe (m) der Rumpf-Aufnahme einer Haltung (um spine_02, Huefte bis Brust).</summary>
    public const float HaltungRumpf = 0.6f;

    /// <summary>Blicke der Rumpf-Aufnahme: rundum; beim Kriechen im Rock nicht von hinten (die Kamera stuende im Rock).</summary>
    public static int[] HaltungRumpfBlicke(string kleidung, string haltung) =>
        RockKleidungen.Contains(kleidung) && haltung.StartsWith("Crawl", StringComparison.Ordinal) ? [0, 90, 270] : Rundum;

    /// <summary>Name einer Haltung im Bildnamen (ohne @, % und Punkt).</summary>
    public static string HaltungName(string h) => h.Replace("@", "_", StringComparison.Ordinal).Replace("%", "", StringComparison.Ordinal).Replace(".", "", StringComparison.Ordinal);

    /// <summary>Blicke rundum (0 = von vorn, 90 = von links der Figur, 180 = von hinten).</summary>
    public static readonly int[] Rundum = [0, 90, 180, 270];

    public static PyObjekt Person(string koerper, string kleidung, string haut = "mittel", string frisur = "kurz", string haarfarbe = "braun",
        string bart = "keiner", string oberteil = "cyan", string? farbe = null)
    {
        var a = new PyObjekt { { "koerper", koerper }, { "kleidung", kleidung }, { "frisur", frisur }, { "haarfarbe", haarfarbe }, { "haut", haut }, { "bart", bart }, { "oberteil", oberteil } };
        if (farbe is not null && Outfits.Finden(koerper, kleidung) is { } om && om.Gruppen.Count > 0)
        {
            var f = new PyObjekt();
            foreach (var (g, _, _) in om.Gruppen) { f.Add(g, farbe.ToLowerInvariant()); }
            a.Add(Outfits.FarbenTeil, f);
        }
        return a;
    }

    /// <summary>Gegenprobe Innenseite (Weisung P12-954 Punkt 1): die Loch-Bilder im Stehen aus dem vollen Plan (jedes Outfit, rundum),
    /// mit <c>--figurprobe-gegenprobe umgedreht</c> aufgenommen; je Outfit muss "Innenseite im Stoff" mehr zeigen als im vollen Lauf.</summary>
    public static List<FigurAufnahme> Umgedreht() => Voll().Where(a => a.Zweck == "loch" && a.Tun == "stehen").ToList();

    /// <summary>Der volle Plan (P12-931 Baustein 5 und 6).</summary>
    public static List<FigurAufnahme> Voll()
    {
        var r = new List<FigurAufnahme>();
        foreach (var k in new[] { "mann", "frau" })
        {
            // Hautton je Hautstufe (P12-932): Gesicht und Hals nah von vorn, Haende nah von vorn und von aussen (270; von 90 stuende die
                // Kamera so nah an der Hand im Koerper), ganze Figur
            foreach (var h in Hautstufen)
            {
                var a = Person(k, "alltag", haut: h);
                r.Add(new FigurAufnahme($"haut_{k}_{h}_kopf", "hautbild", a, "stehen", 1f, [0, 30], "nah:Head", Groesse: 0.42f));
                r.Add(new FigurAufnahme($"haut_{k}_{h}_hand", "hautbild", a, "stehen", 1f, [0, 270], "nah:hand_r", Groesse: 0.30f));
                r.Add(new FigurAufnahme($"haut_{k}_{h}_ganz", "hautbild", a, "stehen", 1f, [0], "ganz"));
            }
            // gewaehlte = gezeigte Farbe der Kleidung (P12-929/925): je Outfit mit Farbgruppen erste Farbe der Vorwahl, Weiss, Gelb
            foreach (var om in Outfits.Modelle(k).Where(x => x.Gruppen.Count > 0))
            {
                foreach (var hex in new[] { Outfits.Vorwahl[0].Hex, "#FFFFFF", "#FACC15" })
                {
                    var a = Person(k, om.Id, oberteil: hex.ToLowerInvariant(), farbe: hex);
                    r.Add(new FigurAufnahme($"farbe_{k}_{om.Id}_{hex.TrimStart('#').ToLowerInvariant()}", "farbe", a, "stehen", 1f, [0], "ganz"));
                }
            }
            // Haar und Bart (P12-929): natuerliche Haarfarben, beim Mann mit Vollbart, nah von vorn
            foreach (var (hex, wahl) in Haarfarben.Natuerlich.Select(n => (n.Hex, n.Wahl)))
            {
                var a = Person(k, "alltag", bart: k == "mann" ? "vollbart" : "keiner");
                Haarfarben.Setzen(a, hex, wahl);
                r.Add(new FigurAufnahme($"haar_{k}_{hex.TrimStart('#').ToLowerInvariant()}", "farbe", a, "stehen", 1f, [0], "nah:Head", Groesse: 0.42f));
            }
            // Loecher und Durchstiche: jedes Outfit (3D-Modell), Bewegungen wie im Spiel, rundum
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                foreach (var (tun, zeit) in LochBewegungen)
                {
                    var a = Person(k, kl, frisur: k == "frau" ? "lang" : "kurz");
                    r.Add(new FigurAufnahme(string.Create(CultureInfo.InvariantCulture, $"loch_{k}_{kl}_{tun}_{zeit:0.00}"), "loch", a, tun, zeit, Rundum, "ganz"));
                }
                // P12-992: dieselben Messungen in Sitzen, Hocke und Kriechen (ganz und Rumpf nah)
                foreach (var h in Haltungen)
                {
                    var a = Person(k, kl, frisur: k == "frau" ? "lang" : "kurz");
                    r.Add(new FigurAufnahme($"haltung_{k}_{kl}_{HaltungName(h)}_ganz", "loch", a, $"anim:{h}", 1f, Rundum, "ganz"));
                    r.Add(new FigurAufnahme($"haltung_{k}_{kl}_{HaltungName(h)}_rumpf", "loch", a, $"anim:{h}", 1f, HaltungRumpfBlicke(kl, h), "nah:spine_02", Groesse: HaltungRumpf));
                }
            }
        }
        return r;
    }

    /// <summary>Outfits mit Rock fuer die Rock-Probe (Frau).</summary>
    public static readonly string[] RockKleidungen = ["bluse_rock", "kleid"];

    /// <summary>Blicke der Rock-Probe: vorn, +-40, +-90, hinten (wie FigurRockPruefung.Blick).</summary>
    public static readonly int[] RockBlicke = [0, 40, 320, 90, 270, 180];

    /// <summary>Kamera der Rock-Probe 15 Grad von oben (wie FigurRockPruefung.KameraHoehe).</summary>
    public const float RockNeigung = 15f;

    /// <summary>
    /// Rock-Probe (Zusatz zu P12-949, Nico 16.12.: das Bein darf nie aus dem Rock "durchglitschen"): je Outfit mit Rock jede Bewegung des
    /// Spiels am Anfang, in der Mitte und am Ende, aus <see cref="RockBlicke"/> 15 Grad von oben. Die Maske markiert Bein-Haut nahe der
    /// Schnittkante (Gruppe "schnittkante"); figurprobe.py meldet sie ab 2 Bildpunkten rot.
    /// </summary>
    public static List<FigurAufnahme> Rock()
    {
        var r = new List<FigurAufnahme>();
        foreach (var kl in RockKleidungen)
        {
            foreach (var bn in FigurTabelle.Bewegungen)
            {
                foreach (var (teil, wort) in new[] { ("0%", "anfang"), ("50%", "mitte"), ("100%", "ende") })
                {
                    r.Add(new FigurAufnahme($"rock_frau_{kl}_{bn}_{wort}", "rock", Person("frau", kl), $"anim:{bn}@{teil}", 1f, RockBlicke, "ganz",
                        Neigung: RockNeigung));
                }
            }
        }
        return r;
    }

    /// <summary>Aufnahmen aus einer Liste (JSON-Feld "aufnahmen", Felder wie <see cref="FigurAufnahme"/> klein geschrieben).</summary>
    /// <summary>Blicke der Schritt-Probe: vorn und beide Seiten (Lappen zwischen den Beinen sieht man von der Seite, Zacken von vorn).</summary>
    public static readonly int[] SchrittBlicke = [0, 90, 270];

    /// <summary>Bildhoehe der Schritt-Probe (m) um das Becken: Huefte bis Knie, etwa 1,3 mm je Bildpunkt.</summary>
    public const float SchrittGroesse = 0.9f;

    /// <summary>
    /// A 1.65.0 (Weisung P12-956, Fehlerart Schritt-Lappen/Zacken T1-T4): jedes Outfit mit Hose (alle ausser Rock und Kleid), jede
    /// Bewegung zu vier Zeiten (Anfang, Viertel, Mitte, drei Viertel wie die Selbstpruefung), nah um das Becken, vorn und von beiden
    /// Seiten. Wie die Rock-Probe zusaetzlich Maske und Tiefe ohne Kleidung (wo hinter dem Stoff kein Koerper ist).
    /// </summary>
    public static List<FigurAufnahme> Schritt()
    {
        var r = new List<FigurAufnahme>();
        foreach (var k in new[] { "mann", "frau" })
        {
            foreach (var kl in FigurTabelle.KleidungenVon(k).Where(x => !RockKleidungen.Contains(x)))
            {
                foreach (var bn in FigurTabelle.Bewegungen)
                {
                    foreach (var teil in new[] { "0", "25", "50", "75" })
                    {
                        r.Add(new FigurAufnahme($"schritt_{k}_{kl}_{bn}_{teil}", "schritt", Person(k, kl, frisur: k == "frau" ? "lang" : "kurz"),
                            $"anim:{bn}@{teil}%", 1f, SchrittBlicke, "nah:pelvis", Groesse: SchrittGroesse));
                    }
                }
            }
        }
        return r;
    }

    public static List<FigurAufnahme> Lesen(string json)
    {
        using var d = JsonDocument.Parse(json);
        var r = new List<FigurAufnahme>();
        foreach (var e in d.RootElement.GetProperty("aufnahmen").EnumerateArray())
        {
            string S(string n, string vor) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : vor;
            float F(string n, float vor) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : vor;
            var blicke = e.TryGetProperty("blicke", out var b) ? b.EnumerateArray().Select(x => x.GetInt32()).ToArray() : [0];
            float[][]? punkte = e.TryGetProperty("punkte", out var p) ? p.EnumerateArray().Select(q => q.EnumerateArray().Select(x => x.GetSingle()).ToArray()).ToArray() : null;
            r.Add(new FigurAufnahme(S("name", "bild"), S("zweck", "bild"), Py(e.GetProperty("aussehen")), S("tun", "stehen"), F("zeit", 1f), blicke,
                S("rahmen", "ganz"), e.TryGetProperty("stelle", out var st) ? st.GetString() : null, punkte, F("groesse", 0f), F("neigung", 0f),
                e.TryGetProperty("ohne_boden", out var ob) && ob.ValueKind == JsonValueKind.True));
        }
        return r;
    }

    /// <summary>Aufnahmen der Referenzbilder (Baustein 6): je Referenz ihre Aufnahme mit genau ihrem Blick (ersetzte ausgenommen).</summary>
    public static List<FigurAufnahme> Referenzen(string json)
    {
        using var d = JsonDocument.Parse(json);
        var r = new List<FigurAufnahme>();
        foreach (var e in d.RootElement.GetProperty("referenzen").EnumerateArray())
        {
            if (e.TryGetProperty("ersetzt_durch", out var ers) && ers.ValueKind == JsonValueKind.String) { continue; }
            var a = e.GetProperty("aufnahme");
            var name = a.GetProperty("aufnahme").GetString()!;
            if (r.Any(x => x.Name == name && x.Blicke[0] == a.GetProperty("blick").GetInt32())) { continue; }
            r.Add(new FigurAufnahme(name, "referenz", Py(a.GetProperty("aussehen")), a.GetProperty("tun").GetString()!, a.GetProperty("zeit").GetSingle(),
                [a.GetProperty("blick").GetInt32()], a.GetProperty("rahmen").GetString()!, Groesse: a.TryGetProperty("groesse", out var g) ? g.GetSingle() : 0f));
        }
        return r;
    }

    private static PyObjekt Py(JsonElement e)
    {
        var o = new PyObjekt();
        foreach (var p in e.EnumerateObject())
        {
            o.Add(p.Name, p.Value.ValueKind == JsonValueKind.Object ? Py(p.Value) : p.Value.GetString());
        }
        return o;
    }
}
