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

    // Preise: Vorschlag a aus B2P-42 Frage 4 (Platzhalter bis Nicos Antwort, P12-919 Punkt 5)
    private static readonly Modell Alltag = new("alltag", "Alltag", 60, [("oberteil", "Pullover", "#22D3EE")]);
    private static readonly Modell Bauer = new("peasant", "Bauer", 50, []);
    private static readonly Modell Waldlaeufer = new("ranger", "Waldläufer", 80, []);

    /// <summary>Die Modelle je Koerper in der Reihenfolge des Kaufhauses (Gruppen nach KW-06, anlagen/KW-06_Farbgruppen.json).</summary>
    public static IReadOnlyList<Modell> Modelle(string koerper) => koerper == "frau"
        ? [
            new("bluse_rock", "Bluse mit Rock", 90, [("oberteil", "Bluse", "#F0EEEA"), ("hose", "Rock", "#202226"), ("schuhe", "Schuhe", "#1A1A1A")]),
            new("hosenanzug", "Hosenanzug", 170, [("oberteil", "Hosenanzug", "#1F2A44"), ("unterhemd", "Top", "#F2F2F2"), ("schuhe", "Schuhe", "#1A1A1A")]),
            new("jacke", "Jacke mit Hose", 120, [("oberteil", "Jacke", "#6B4E71"), ("hose", "Hose", "#2E4A6B"), ("zubehoer", "Reißverschluss", "#B8B8B8"), ("schuhe", "Schuhe", "#2A2A2A")]),
            new("kleid", "Kleid", 110, [("oberteil", "Kleid", "#9B2335"), ("zubehoer", "Gürtel", "#2A2A2A"), ("schuhe", "Schuhe", "#1A1A1A")]),
            Alltag, Bauer, Waldlaeufer,
        ]
        : [
            new("anzug", "Anzug", 180, [("oberteil", "Anzug", "#1F2A44"), ("unterhemd", "Hemd", "#F2F2F2"), ("zubehoer", "Krawatte", "#7A1F2B"), ("schuhe", "Schuhe", "#1A1A1A")]),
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

    /// <summary>Name der naechsten Farbe der Vorwahl (fuer den Schrank: Farbfeld und Name).</summary>
    public static string FarbName(string hex)
    {
        var (r, g, b) = Haarfarben.Rgb(hex);
        return Vorwahl.MinBy(v =>
        {
            var (r2, g2, b2) = Haarfarben.Rgb(v.Hex);
            return ((r - r2) * (r - r2)) + ((g - g2) * (g - g2)) + ((b - b2) * (b - b2));
        }).Name;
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
    public static (string Gruppe, float Faktor, (float R, float G, float B) Fest)? Stoff(string koerper, string modell, string schluessel)
    {
        (string, float, (float, float, float)) G(string g, float f = 1f) => (g, f, (0f, 0f, 0f));
        (string, float, (float, float, float)) F(float r, float g, float b) => ("fest", 1f, (r, g, b));
        var sohle = F(0.06f, 0.06f, 0.06f);
        var radler = F(0.08f, 0.08f, 0.08f);
        (string, float, (float, float, float))? e = (koerper, modell, schluessel) switch
        {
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
            (_, _, "sohle") => sohle,
            _ => null,
        };
        return e;
    }

    /// <summary>Ein Stueck im Besitz: Modell, Farben (leer = Vorwahl bzw. feste Farben), Tag des Kaufs (null = ohne Kauf).</summary>
    public sealed record Stueck(string Modell, PyObjekt Farben, long? Tag)
    {
        /// <summary>Gleiches Modell mit gleichen Farben.</summary>
        public bool Gleich(string modell, PyObjekt farben) => Modell == modell && Py.Gleich(Farben, farben);
    }

    /// <summary>
    /// Was die Figur besitzt: zuerst alles ohne Kauf (getragen in einer Zeile profil_gesetzt, auch die Startkleidung), dann die
    /// Kaeufe in ihrer Reihenfolge. Gleiches Modell mit gleichen Farben steht einmal da.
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
        return liste;
    }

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
