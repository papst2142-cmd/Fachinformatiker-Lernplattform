using Lernplattform.Core.Daten;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Lernplattform.Core.Spiel;

/// <summary>
/// A 1.64.0 (Weisungen P12-879/880/912, Kurzplan B2P-42, Chat P12-919 Fragen 1-3 = a): ganze Outfits der 3D-Figur im Kaufhaus.
/// Man kauft ein Modell mit freier Farbe je Farbgruppe (KW-06: Oberteil, Hose/Rock, Hemd/Top, Zubehoer, Schuhe; ganzes Spektrum
/// und Vorwahl). Jeder Kauf ist eigener Besitz (gleiches Modell in zwei Farben = zwei Eintraege) und schreibt EIN neues Ereignis
/// <see cref="Gekauft"/> {modell, farben, geld, tag, laden} (nur angehaengt; aeltere Versionen und Python uebergehen die Art).
/// Anziehen geht nur am Kleiderschrank und schreibt die bestehende Zeile profil_gesetzt mit Aussehen <c>kleidung</c> = Modell und
/// <see cref="FarbenTeil"/> = die Farben des Stuecks. Am Schrank gibt es keine Farbwahl (P12-879). Die Startkleidung der Anlage
/// (Alltag, Bauer, Waldlaeufer) und was je getragen wurde, zaehlt als Besitz ohne Kaufzeile.
/// </summary>
public static class Outfits
{
    /// <summary>Neues Ereignis (nur C#): ein Outfit im Kaufhaus gekauft.</summary>
    public const string Gekauft = "outfit_gekauft";

    /// <summary>Teil im Aussehen (nur C#): Farben des getragenen Outfits {gruppe: "#rrggbb"}; steht nur, wenn gesetzt.</summary>
    public const string FarbenTeil = Aussehen.KleidungsfarbenTeil;

    public const string Ueberschrift = "Outfits";
    public const string FuerDieFigur = "Ganze Outfits für deine Figur. Die Farbe wählst du beim Kauf, jede Farbe ist ein eigenes Stück.";
    public const string KnopfAnsehen = "Ansehen";
    public const string KnopfKaufen = "Kaufen";
    public const string KnopfZurueck = "Zurück";
    public const string KnopfAnziehen = "Anziehen";
    public const string Getragen = "Trägst du";
    public const string SchonGekauft = "Dieses Outfit in diesen Farben hast du schon. Anziehen kannst du es an deinem Kleiderschrank.";
    public const string NichtFuerDich = "Dieses Outfit passt nicht zu deiner Figur.";
    public const string NichtImBesitz = "Dieses Outfit hast du nicht.";
    public const string FarbeFehlt = "Bitte wähle für jeden Teil eine Farbe.";
    public const string SchrankUeberschrift = "Deine Kleidung";
    public const string SchrankHinweis = "Anziehen kannst du alles, was du hast. Neue Farben gibt es im Kaufhaus.";
    public const string KeineFarbeAmSchrank = "Kleidung und ihre Farbe wählst du in der Liste „Deine Kleidung“.";

    /// <summary>Ein Modell: Kennung (Wert von Aussehen <c>kleidung</c>), Name, Preis (EUR) und Farbgruppen mit Vorwahl.</summary>
    public sealed record Modell(string Id, string Name, long Preis, IReadOnlyList<(string Gruppe, string Name, string Vorwahl)> Gruppen);

    // Preise fest: Nico 14.12.2026 10:42 MEZ, B2P-42 Frage 4 = a (Weisung P12-920)
    private static readonly Modell Alltag = new("alltag", "Alltag", 60, [("oberteil", "Pullover", "#22D3EE")]);
    private static readonly Modell Bauer = new("peasant", "Bauer", 50, []);
    private static readonly Modell Waldlaeufer = new("ranger", "Waldläufer", 80, []);

    /// <summary>Die Modelle je Koerper in der Reihenfolge des Kaufhauses (Gruppen nach KW-06, anlagen/KW-06_Farbgruppen.json).</summary>
    public static IReadOnlyList<Modell> Modelle(string koerper) => koerper == "frau"
        ? [
            new("bluse_rock", "Bluse mit Rock", 90, [("oberteil", "Bluse", "#F0EEEA"), ("hose", "Rock", "#202226"), ("schuhe", "Schuhe", "#1A1A1A")]),
            // A 1.68.0 (Nico 17.12.2026 23:29 MEZ: jedes Stueck farblich selbst waehlen, Oberteil und Unterteil getrennt, im Kaufhaus erst
            // die Grundfarbe): Hose mit eigener Farbe; Grundfarbe = Entwurf C (Nico 21:36/21:59 MEZ: Blazer und Schuhe #11182A, Hose #1F2A44)
            new("hosenanzug", "Hosenanzug", 170, [("oberteil", "Blazer", "#11182A"), ("hose", "Hose", "#1F2A44"), ("unterhemd", "Top", "#F2F2F2"), ("schuhe", "Schuhe", "#11182A")]),
            new("jacke", "Jacke mit Hose", 120, [("oberteil", "Jacke", "#6B4E71"), ("hose", "Hose", "#2E4A6B"), ("zubehoer", "Reißverschluss", "#B8B8B8"), ("schuhe", "Schuhe", "#2A2A2A")]),
            new("kleid", "Kleid", 110, [("oberteil", "Kleid", "#9B2335"), ("zubehoer", "Gürtel", "#2A2A2A"), ("schuhe", "Schuhe", "#1A1A1A")]),
            Alltag, Bauer, Waldlaeufer,
        ]
        : [
            // A 1.68.0 (Nico 23:29 MEZ): Hose mit eigener Farbe (Grundfarbe wie bisher: gleich dem Sakko)
            new("anzug", "Anzug", 180, [("oberteil", "Sakko", "#1F2A44"), ("hose", "Hose", "#1F2A44"), ("unterhemd", "Hemd", "#F2F2F2"), ("zubehoer", "Krawatte", "#7A1F2B"), ("schuhe", "Schuhe", "#1A1A1A")]),
            new("hemd", "Hemd mit Hose", 90, [("oberteil", "Hemd", "#A9C4E0"), ("hose", "Hose", "#3A3F47"), ("unterhemd", "Unterhemd", "#F2F2F2"), ("schuhe", "Schuhe", "#4A3121")]),
            new("jacke", "Jacke mit Hose", 120, [("oberteil", "Jacke", "#2F4A3A"), ("hose", "Hose", "#2E4A6B"), ("unterhemd", "Shirt", "#8A8F96"), ("zubehoer", "Reißverschluss", "#B8B8B8"), ("schuhe", "Schuhe", "#2A2A2A")]),
            Alltag, Bauer, Waldlaeufer,
        ];

    /// <summary>Ein Modell des Koerpers nach Kennung (null = gibt es fuer diesen Koerper nicht).</summary>
    public static Modell? Finden(string koerper, string id) => Modelle(koerper).FirstOrDefault(m => m.Id == id);

    /// <summary>Die Kennungen aller Modelle (beide Koerper), fuer die Pruefung des Aussehens.</summary>
    public static IReadOnlyList<string> AlleIds => Aussehen.KleidungAlle;

    /// <summary>Die Vorwahl fuer die Farbwahl (ganzes Spektrum dazu ueber drei Spuren wie die freie Haarfarbe).</summary>
    public static readonly IReadOnlyList<(string Name, string Hex)> Vorwahl =
    [
        ("Schwarz", "#1A1A1A"), ("Weiß", "#F2F2F2"), ("Grau", "#8A8F96"), ("Marineblau", "#1F2A44"), ("Hellblau", "#A9C4E0"),
        ("Jeansblau", "#2E4A6B"), ("Dunkelgrün", "#2F4A3A"), ("Bordeaux", "#7A1F2B"), ("Rot", "#C0392B"), ("Beige", "#D8C7A6"),
        ("Braun", "#4A3121"), ("Senf", "#C9A227"), ("Lila", "#6B4E71"), ("Rosa", "#E8A0B4"), ("Cyan", "#22D3EE"),
    ];

    /// <summary>
    /// Weitere Farbnamen nur zum Benennen (nicht in der Farbwahl). A 1.64.0 (Fund Bilder-Thread 14.12. am Schrank mit alten Stuecken):
    /// mit der Vorwahl allein hiess Blau #3B82F6 "Cyan", Gruen #22C55E "Jeansblau", Anthrazit #3A3F47 "Dunkelgruen".
    /// A 1.65.0 (Weisung P12-937 F1, Nico 15.12.2026 04:58: Kapuzenpulli grau hiess "Lila", T-Shirt schwarz "Marineblau", Jacke braun
    /// "Bordeaux", Mantel grau "Jeansblau", Hemd hellblau "Hellgrau", Bluse flieder "Hellblau", Reissverschluss hellgrau "Beige"):
    /// weitere Stuetzfarben (ein Name darf mehrere haben), der Abstand wird im Lab-Farbraum gemessen (wie das Auge), nicht in RGB.
    /// Der Test <c>FarbName_AlleFarben_PassendeFamilie</c> prueft jede Farbe in Schritten von 5 je Kanal.
    /// </summary>
    public static readonly IReadOnlyList<(string Name, string Hex)> Benennung =
    [
        ("Blau", "#3B82F6"), ("Dunkelblau", "#1E3A8A"), ("Grün", "#22C55E"), ("Gelb", "#FACC15"), ("Orange", "#F97316"),
        ("Anthrazit", "#3A3F47"), ("Hellgrau", "#D1D5DB"), ("Dunkelrot", "#991B1B"), ("Olivgrün", "#4D5B2E"), ("Türkis", "#14B8A6"),
        ("Dunkelgrau", "#4B5563"), ("Schwarz", "#111827"), ("Schwarz", "#000000"), ("Weiß", "#FFFFFF"), ("Braun", "#7C4A21"),
        ("Braun", "#78350F"), ("Flieder", "#C4B5FD"), ("Violett", "#7C3AED"), ("Pink", "#EC4899"), ("Hellgrün", "#86EFAC"),
        ("Hellgelb", "#FEF08A"), ("Dunkelgrün", "#14532D"), ("Rosa", "#FBCFE8"), ("Hellbraun", "#A16207"), ("Mittelblau", "#2563EB"),
        ("Petrol", "#0E7490"), ("Graublau", "#5B7A99"), ("Salbeigrün", "#7A9A7E"), ("Altrosa", "#B07A80"), ("Aubergine", "#4A1D3F"),
        ("Khaki", "#9A9A6A"), ("Dunkelbraun", "#3B1F14"), ("Lavendel", "#9A8FB5"), ("Mint", "#88CCB8"), ("Dunkelviolett", "#2E1065"),
        ("Nachtblau", "#0B1A4A"), ("Olivgrün", "#3A3A14"), ("Graugrün", "#5A9696"), ("Hellbraun", "#B88560"), ("Hellgrün", "#DDF8D0"),
        ("Dunkelgrau", "#404640"), ("Dunkelgrau", "#3E3832"), ("Weinrot", "#6A3840"), ("Violett", "#9C4CB4"), ("Hellgrau", "#ABB6BE"),
        ("Eisblau", "#B0EEF6"), ("Hellgrau", "#C4B6AE"), ("Lachs", "#F0B4A4"), ("Petrol", "#0A5058"), ("Dunkelrot", "#2A0812"),
        ("Hellpetrol", "#86BCC6"), ("Lavendel", "#C8B9E1"), ("Hellpink", "#F5A0F5"),
        // A 1.65.0 (Weisung P12-969 N1): warmes dunkles Grau-Braun (Alltag-Hose Mann #5a5241) hiess "Dunkelgrau" (Stuetze #404640, gruenlich)
        ("Graubraun", "#605230"),
    ];

    /// <summary>Unbunte Farbnamen (Grautoene, Schwarz, Weiss) fuer die Pruefung der Farbnamen.</summary>
    public static readonly IReadOnlySet<string> Unbunt = new HashSet<string>(StringComparer.Ordinal)
    {
        "Schwarz", "Weiß", "Grau", "Hellgrau", "Dunkelgrau", "Anthrazit",
    };

    /// <summary>Name der naechsten Farbe aus Vorwahl und Benennung (Schrank und Kaufhaus: Farbfeld und Name), Abstand im Lab-Farbraum.</summary>
    public static string FarbName(string hex) => FarbStuetze(hex).Name;

    /// <summary>Die Stuetzfarbe (Name und Farbe), deren Name <see cref="FarbName"/> nennt.</summary>
    public static (string Name, string Hex) FarbStuetze(string hex)
    {
        var l = Lab(hex);
        return Vorwahl.Concat(Benennung).MinBy(v =>
        {
            var l2 = Lab(v.Hex);
            return ((l.L - l2.L) * (l.L - l2.L)) + ((l.A - l2.A) * (l.A - l2.A)) + ((l.B - l2.B) * (l.B - l2.B));
        });
    }

    /// <summary>CIE-Lab (D65) einer Farbe <c>#rrggbb</c>: Helligkeit L 0..100, a (Gruen-Rot), b (Blau-Gelb).</summary>
    public static (double L, double A, double B) Lab(string hex)
    {
        var (r8, g8, b8) = Haarfarben.Rgb(hex);
        static double Lin(int c)
        {
            var v = c / 255.0;
            return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        double r = Lin(r8), g = Lin(g8), b = Lin(b8);
        var x = ((0.4124 * r) + (0.3576 * g) + (0.1805 * b)) / 0.95047;
        var y = (0.2126 * r) + (0.7152 * g) + (0.0722 * b);
        var z = ((0.0193 * r) + (0.1192 * g) + (0.9505 * b)) / 1.08883;
        static double F(double t) => t > 0.008856 ? Math.Cbrt(t) : (7.787 * t) + (16.0 / 116.0);
        double fx = F(x), fy = F(y), fz = F(z);
        return ((116 * fy) - 16, 500 * (fx - fy), 200 * (fy - fz));
    }

    /// <summary>Vorwahl-Farben eines Modells (eine je Gruppe).</summary>
    public static PyObjekt VorwahlFarben(Modell m)
    {
        var f = new PyObjekt();
        foreach (var (gruppe, _, vorwahl) in m.Gruppen)
        {
            f.Add(gruppe, vorwahl.ToLowerInvariant());
        }
        return f;
    }

    /// <summary>Gueltige Farben fuer das Modell: genau seine Gruppen, je eine Farbe <c>#rrggbb</c> (klein); sonst null.</summary>
    public static PyObjekt? FarbenGueltig(Modell m, object? farben)
    {
        if (farben is not PyObjekt f || f.Count != m.Gruppen.Count)
        {
            return m.Gruppen.Count == 0 && (farben is null || farben is PyObjekt { Count: 0 }) ? new PyObjekt() : null;
        }
        var ergebnis = new PyObjekt();
        foreach (var (gruppe, _, _) in m.Gruppen)
        {
            if (!Aussehen.HaartonGueltig(Get(f, gruppe)))
            {
                return null;
            }
            ergebnis.Add(gruppe, Get(f, gruppe));
        }
        return ergebnis;
    }

    /// <summary>
    /// Farbgruppe je Stoff-Schluessel der KW-Materialien (<c>&lt;koerper&gt;_KW_&lt;schluessel&gt;[_xNNN]__&lt;teil&gt;</c>, KW-06/KW-09):
    /// Gruppe und Faktor (Spielfarbe = Wahl der Gruppe mal Faktor mal NNN/100), "fest" = feste Farbe ohne Wahl.
    /// </summary>
    public static (string Gruppe, float Faktor, (float R, float G, float B) Fest)? Stoff(string koerper, string modell, string schluessel, string? teil = null)
    {
        (string, float, (float, float, float)) G(string g, float f = 1f) => (g, f, (0f, 0f, 0f));
        (string, float, (float, float, float)) F(float r, float g, float b) => ("fest", 1f, (r, g, b));
        var sohle = F(0.06f, 0.06f, 0.06f);
        var radler = F(0.08f, 0.08f, 0.08f);
        (string, float, (float, float, float))? e = (koerper, modell, schluessel) switch
        {
            // A 1.68.0 (Nico 23:29 MEZ): die Hose von Anzug und Hosenanzug (Stoff "grund" wie das Sakko) hat eine eigene Farbe
            (_, "anzug" or "hosenanzug", "grund") when teil == "Hose" => G("hose"),
            (_, _, "grund") => G("oberteil"),
            (_, _, "revers") => G("oberteil", 0.85f),
            (_, _, "leiste") => G("oberteil", 0.94f),
            (_, _, "futter") => G("oberteil", 0.70f),
            (_, _, "hose" or "rock" or "bund") => G("hose"),
            (_, _, "hemd" or "unterhemd" or "top") => G("unterhemd"),
            (_, _, "krawatte" or "zipper" or "guertel") => G("zubehoer"),
            (_, _, "schuh") => G("schuhe"),
            (_, _, "radler") => radler,
            ("frau", "jacke", "sohle") => F(0.4f, 0.38f, 0.36f),
            // A 1.65.0 (P12-945 Frage 1 = a): Strumpf am Knoechel (Haut an Fuss und Unterschenkel, FigurStrumpf), feste Farbe unabhaengig
            // von der gewaehlten Hautfarbe: Hosenanzug grau, Jacke dunkles Anthrazit
            ("frau", "hosenanzug", "strumpf") => F(0.26f, 0.26f, 0.28f),
            ("frau", "jacke", "strumpf") => F(0.19f, 0.18f, 0.18f),
            (_, _, "sohle") => sohle,
            _ => null,
        };
        return e;
    }

    /// <summary>
    /// A 1.68.0: Farbe einer Gruppe aus gespeicherten Farben. Stuecke von Anzug und Hosenanzug von vor A 1.68.0 haben keine eigene
    /// Hosenfarbe (die Hose trug die Farbe "oberteil"): dann gilt fuer "hose" weiter die Farbe des Oberteils. null = nicht gespeichert.
    /// </summary>
    public static string? Farbe(PyObjekt? farben, string modell, string gruppe) =>
        farben?[gruppe] as string ?? (gruppe == "hose" && modell is "anzug" or "hosenanzug" ? farben?["oberteil"] as string : null);

    /// <summary>Ein Stueck im Besitz: Modell, Farben (leer = Vorwahl bzw. feste Farben), Tag des Kaufs (null = ohne Kauf).</summary>
    public sealed record Stueck(string Modell, PyObjekt Farben, long? Tag)
    {
        /// <summary>Name des alten Einzelstuecks, aus dem dieses Outfit stammt (null = kein altes Stueck).</summary>
        public string? AltName { get; init; }

        /// <summary>Gleiches Modell mit gleichen Farben.</summary>
        public bool Gleich(string modell, PyObjekt farben) => Modell == modell && Py.Gleich(Farben, farben);
    }

    /// <summary>
    /// Was die Figur besitzt: zuerst alles ohne Kauf (getragen in einer Zeile profil_gesetzt, auch die Startkleidung), dann die
    /// Kaeufe in ihrer Reihenfolge, dann die alten Einzelstuecke mit Form als Outfit in ihrer Farbe (P12-928, <see cref="AlteStuecke"/>).
    /// Gleiches Modell mit gleichen Farben steht einmal da.
    /// </summary>
    public static List<Stueck> Besitz(Spielstand stand)
    {
        var liste = new List<Stueck>();
        foreach (var o in stand.KleidungGetragen.Concat(stand.Outfits))
        {
            var modell = Py.Str(o["modell"]);
            var farben = o["farben"] as PyObjekt ?? new PyObjekt();
            if (!liste.Any(s => s.Gleich(modell, farben)))
            {
                var kauf = stand.Outfits.FirstOrDefault(k => Py.Gleich(k["modell"], modell) && Py.Gleich(k["farben"], farben));
                liste.Add(new Stueck(modell, farben, kauf is null ? null : Py.Int(kauf["tag"])));
            }
        }
        var koerper = Koerper(stand);
        foreach (var (kennung, tag) in stand.Kleider)
        {
            if (AltesAlsOutfit(koerper, Py.Str(kennung), tag is null ? null : Py.Int(tag)) is { } alt && !liste.Any(x => x.Gleich(alt.Modell, alt.Farben)))
            {
                liste.Add(alt);
            }
        }
        return liste;
    }

    /// <summary>
    /// A 1.64.0 (Weisung P12-928, Nico 14.12.2026 13:38: "Outfits + alte Stuecke als Outfit"; Zuordnung B2P-42b): die alten Einzelstuecke
    /// mit vorhandener Form sind als Outfit in ihrer Farbe tragbar. Je Stueck das Modell fuer Mann und Frau (null = keine Form, Kleid
    /// und Rock nur Frau), die Farbgruppe, die die alte Farbe bekommt, und die alte Farbe (wie geschaefte.json); die anderen Gruppen
    /// haben die Vorwahl des Modells. Kopfbedeckungen, Event-Kleidung, Brillen und Taschen kommen erst in A 1.65.0.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, (string? Mann, string? Frau, string Gruppe, string Farbe)> AlteStuecke =
        new Dictionary<string, (string? Mann, string? Frau, string Gruppe, string Farbe)>(StringComparer.Ordinal)
    {
        ["shirt_weiss"] = ("alltag", "alltag", "oberteil", "#f1f5f9"),
        ["shirt_schwarz"] = ("alltag", "alltag", "oberteil", "#1f2937"),
        ["polo_blau"] = ("alltag", "alltag", "oberteil", "#2563eb"),
        ["hemd_hellblau"] = ("hemd", "bluse_rock", "oberteil", "#93c5fd"),
        ["pulli_rot"] = ("alltag", "alltag", "oberteil", "#dc2626"),
        ["hoodie_grau"] = ("alltag", "alltag", "oberteil", "#6b7280"),
        ["hoodie_gruen"] = ("alltag", "alltag", "oberteil", "#15803d"),
        ["jeans_blau"] = ("hemd", "jacke", "hose", "#1e3a8a"),
        ["jeans_schwarz"] = ("hemd", "jacke", "hose", "#111827"),
        ["chino_beige"] = ("hemd", "jacke", "hose", "#c8b48a"),
        ["stoffhose_grau"] = ("hemd", "jacke", "hose", "#6b7280"),
        ["sneaker_weiss"] = ("hemd", "bluse_rock", "schuhe", "#f8fafc"),
        ["sneaker_rot"] = ("hemd", "bluse_rock", "schuhe", "#ef4444"),
        ["lederschuhe"] = ("hemd", "bluse_rock", "schuhe", "#6b3f1d"),
        ["stiefel"] = ("hemd", "bluse_rock", "schuhe", "#1f1f1f"),
        ["tshirt_kurz_gelb"] = ("alltag", "alltag", "oberteil", "#facc15"),
        ["tshirt_kurz_rot"] = ("alltag", "alltag", "oberteil", "#ef4444"),
        ["tshirt_kurz_blau"] = ("alltag", "alltag", "oberteil", "#3b82f6"),
        ["tshirt_kurz_gruen"] = ("alltag", "alltag", "oberteil", "#22c55e"),
        ["tshirt_kurz_rosa"] = ("alltag", "alltag", "oberteil", "#f9a8d4"),
        ["hemd_lang_weiss"] = ("hemd", "bluse_rock", "oberteil", "#f8fafc"),
        ["hemd_lang_hellblau"] = ("hemd", "bluse_rock", "oberteil", "#bfdbfe"),
        ["hemd_lang_dunkelrot"] = ("hemd", "bluse_rock", "oberteil", "#991b1b"),
        ["bluse_weiss"] = ("hemd", "bluse_rock", "oberteil", "#ffffff"),
        ["bluse_rosa"] = ("hemd", "bluse_rock", "oberteil", "#fbcfe8"),
        ["bluse_flieder"] = ("hemd", "bluse_rock", "oberteil", "#c4b5fd"),
        ["kurze_hose_blau"] = ("hemd", "jacke", "hose", "#1d4ed8"),
        ["kurze_hose_beige"] = ("hemd", "jacke", "hose", "#d6c7a1"),
        ["kurze_hose_schwarz"] = ("hemd", "jacke", "hose", "#111827"),
        ["kurze_hose_gruen"] = ("hemd", "jacke", "hose", "#4d7c0f"),
        ["kurze_hose_rot"] = ("hemd", "jacke", "hose", "#b91c1c"),
        ["kleid_rot"] = (null, "kleid", "oberteil", "#dc2626"),
        ["kleid_blau"] = (null, "kleid", "oberteil", "#2563eb"),
        ["kleid_schwarz"] = (null, "kleid", "oberteil", "#111827"),
        ["kleid_gelb"] = (null, "kleid", "oberteil", "#eab308"),
        ["kleid_gruen"] = (null, "kleid", "oberteil", "#16a34a"),
        ["kleid_rosa"] = (null, "kleid", "oberteil", "#ec4899"),
        ["rock_schwarz"] = (null, "bluse_rock", "hose", "#111827"),
        ["rock_blau"] = (null, "bluse_rock", "hose", "#1e3a8a"),
        ["rock_rot"] = (null, "bluse_rock", "hose", "#b91c1c"),
        ["rock_grau"] = (null, "bluse_rock", "hose", "#6b7280"),
        ["rock_beige"] = (null, "bluse_rock", "hose", "#c8b48a"),
        ["jacke_schwarz"] = ("jacke", "jacke", "oberteil", "#1f2937"),
        ["jacke_blau"] = ("jacke", "jacke", "oberteil", "#1e40af"),
        ["jacke_rot"] = ("jacke", "jacke", "oberteil", "#b91c1c"),
        ["jacke_gruen"] = ("jacke", "jacke", "oberteil", "#3f6212"),
        ["jacke_braun"] = ("jacke", "jacke", "oberteil", "#7c4a21"),
        ["mantel_beige"] = ("jacke", "jacke", "oberteil", "#c8b48a"),
        ["mantel_grau"] = ("jacke", "jacke", "oberteil", "#4b5563"),
        ["mantel_schwarz"] = ("jacke", "jacke", "oberteil", "#111827"),
        ["mantel_dunkelblau"] = ("jacke", "jacke", "oberteil", "#1e3a8a"),
        ["mantel_braun"] = ("jacke", "jacke", "oberteil", "#78350f"),
    };

    /// <summary>Ein altes Einzelstueck als Outfit des Koerpers (null = ohne Form fuer diesen Koerper).</summary>
    public static Stueck? AltesAlsOutfit(string koerper, string kennung, long? tag)
    {
        if (!AlteStuecke.TryGetValue(kennung, out var z)) { return null; }
        if ((koerper == "frau" ? z.Frau : z.Mann) is not { } id || Finden(koerper, id) is not { } m) { return null; }
        var farben = VorwahlFarben(m);
        Py.Setzen(farben, z.Gruppe, z.Farbe);
        return new Stueck(id, farben, tag) { AltName = AlteNamen.GetValueOrDefault(kennung) };
    }

    /// <summary>Namen der alten Einzelstuecke wie in geschaefte.json (fuer den Schrank; Test prueft die Gleichheit).</summary>
    public static readonly IReadOnlyDictionary<string, string> AlteNamen = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["shirt_weiss"] = "T-Shirt weiß",
        ["shirt_schwarz"] = "T-Shirt schwarz",
        ["polo_blau"] = "Poloshirt blau",
        ["hemd_hellblau"] = "Hemd hellblau",
        ["pulli_rot"] = "Pullover rot",
        ["hoodie_grau"] = "Kapuzenpulli grau",
        ["hoodie_gruen"] = "Kapuzenpulli grün",
        ["jeans_blau"] = "Jeans blau",
        ["jeans_schwarz"] = "Jeans schwarz",
        ["chino_beige"] = "Chinohose beige",
        ["stoffhose_grau"] = "Stoffhose grau",
        ["sneaker_weiss"] = "Turnschuhe weiß",
        ["sneaker_rot"] = "Turnschuhe rot",
        ["lederschuhe"] = "Lederschuhe braun",
        ["stiefel"] = "Stiefel schwarz",
        ["tshirt_kurz_gelb"] = "T-Shirt kurzarm gelb",
        ["tshirt_kurz_rot"] = "T-Shirt kurzarm rot",
        ["tshirt_kurz_blau"] = "T-Shirt kurzarm blau",
        ["tshirt_kurz_gruen"] = "T-Shirt kurzarm grün",
        ["tshirt_kurz_rosa"] = "T-Shirt kurzarm rosa",
        ["hemd_lang_weiss"] = "Hemd langarm weiß",
        ["hemd_lang_hellblau"] = "Hemd langarm hellblau",
        ["hemd_lang_dunkelrot"] = "Hemd langarm dunkelrot",
        ["bluse_weiss"] = "Bluse weiß",
        ["bluse_rosa"] = "Bluse rosa",
        ["bluse_flieder"] = "Bluse flieder",
        ["kurze_hose_blau"] = "Kurze Hose blau",
        ["kurze_hose_beige"] = "Kurze Hose beige",
        ["kurze_hose_schwarz"] = "Kurze Hose schwarz",
        ["kurze_hose_gruen"] = "Kurze Hose grün",
        ["kurze_hose_rot"] = "Kurze Hose rot",
        ["kleid_rot"] = "Kleid rot",
        ["kleid_blau"] = "Kleid blau",
        ["kleid_schwarz"] = "Kleid schwarz",
        ["kleid_gelb"] = "Kleid gelb",
        ["kleid_gruen"] = "Kleid grün",
        ["kleid_rosa"] = "Kleid rosa",
        ["rock_schwarz"] = "Rock schwarz",
        ["rock_blau"] = "Rock blau",
        ["rock_rot"] = "Rock rot",
        ["rock_grau"] = "Rock grau",
        ["rock_beige"] = "Rock beige",
        ["jacke_schwarz"] = "Jacke schwarz",
        ["jacke_blau"] = "Jacke blau",
        ["jacke_rot"] = "Jacke rot",
        ["jacke_gruen"] = "Jacke grün",
        ["jacke_braun"] = "Jacke braun",
        ["mantel_beige"] = "Mantel beige",
        ["mantel_grau"] = "Mantel grau",
        ["mantel_schwarz"] = "Mantel schwarz",
        ["mantel_dunkelblau"] = "Mantel dunkelblau",
        ["mantel_braun"] = "Mantel braun",
    };

    /// <summary>Koerper der Figur ("mann", "frau" oder "offen").</summary>
    public static string Koerper(Spielstand stand) =>
        stand.Profil is { } p ? Aussehen.Wert(Aussehen.Normalisieren(p["aussehen"]), "koerper") : "offen";

    /// <summary>Getragenes Stueck (Modell und Farben aus dem Aussehen).</summary>
    public static (string Modell, PyObjekt Farben) Traegt(PyObjekt aussehen) =>
        (Aussehen.Wert(aussehen, "kleidung"), aussehen[FarbenTeil] as PyObjekt ?? new PyObjekt());

    /// <summary>Kaufen (nur im geoeffneten Kaufhaus, mit Kleiderschrank und freiem Platz): Kaufpreis ab, kommt in den Schrank.</summary>
    public static List<(string Art, PyObjekt Daten)> Kaufen(Stadt stadt, Spielstand stand, string laden, string modell, object? farben)
    {
        if (Geschaefte.ImLaden(stadt, stand, laden) is { Length: > 0 } grund)
        {
            throw new SpielFehler(grund);
        }
        if (laden != Kleidung.Laden)
        {
            throw new SpielFehler(Geschaefte.GibtEsNicht);
        }
        if (Finden(Koerper(stand), modell) is not { } m)
        {
            throw new SpielFehler(NichtFuerDich);
        }
        if (FarbenGueltig(m, farben) is not { } f)
        {
            throw new SpielFehler(FarbeFehlt);
        }
        if (Besitz(stand).Any(s => s.Gleich(modell, f)))
        {
            throw new SpielFehler(SchonGekauft);
        }
        if (Charakter.KaufGrund(stand) is { Length: > 0 } platz)
        {
            throw new SpielFehler(platz);
        }
        if (stand.Geld < m.Preis)
        {
            throw new SpielFehler(PyFormat.Prozent("Dafür reicht dein Geld noch nicht (%d € fehlen).", checked(m.Preis - Math.Max(0, stand.Geld))));
        }
        return [(Gekauft, new PyObjekt { { "modell", modell }, { "farben", f }, { "geld", checked(-m.Preis) }, { "tag", stand.Tag }, { "laden", laden } })];
    }

    /// <summary>
    /// Ein Stueck aus dem Besitz am Kleiderschrank anziehen: profil_gesetzt mit Aussehen <c>kleidung</c> = Modell und den Farben des
    /// Stuecks (ohne Farben: der Teil faellt weg), alles andere bleibt.
    /// </summary>
    public static List<(string Art, PyObjekt Daten)> Anziehen(Spielstand stand, string modell, PyObjekt farben)
    {
        if (stand.Profil is not { } profil)
        {
            throw new SpielFehler(Charakter.KeinProfil);
        }
        if (!Charakter.SchrankAufgestellt(stand))
        {
            throw new SpielFehler(Charakter.KeinSchrankAufgestellt);
        }
        if (!Besitz(stand).Any(s => s.Gleich(modell, farben)))
        {
            throw new SpielFehler(NichtImBesitz);
        }
        var aussehen = Aussehen.Normalisieren(profil["aussehen"]);
        Py.Setzen(aussehen, "kleidung", modell);
        aussehen.RemoveAll(kv => kv.Key == FarbenTeil);
        if (farben.Count > 0)
        {
            aussehen.Add(FarbenTeil, farben);
        }
        return SpielAktionen.Profil(stand, Py.Str(profil["name"]), aussehen, null);
    }
}
