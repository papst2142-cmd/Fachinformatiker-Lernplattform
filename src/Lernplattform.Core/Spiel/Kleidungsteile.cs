using Lernplattform.Core.Daten;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Lernplattform.Core.Spiel;

/// <summary>
/// A 1.65.0 (Weisung P12-958, Roadmap A3; Plan B2P-51): Kleidung der 3D-Figur frei mischen aus den vorhandenen Stuecken.
/// Jedes Outfit von Alltag und der Kleidungswelle besteht aus Stuecken je Stelle (Oberteil, Unterteil, Schuhe; das Kleid ist
/// Oberteil und Unterteil in einem). Am Kleiderschrank waehlt man je Stelle ein Stueck aus dem Besitz, im Kaufhaus kauft man
/// Stuecke einzeln. Bauer und Waldlaeufer bleiben ganze Outfits (eigene Haut mit Handschuhen und Kapuze, Plan B2P-51 Frage 1).
/// <para>
/// Im Aussehen bleibt <c>kleidung</c> das Modell des Oberteils und <see cref="Outfits.FarbenTeil"/> seine Farben; kommt ein
/// anderes Stueck von einem anderen Modell oder in anderen Farben, steht es im Teil <see cref="TeileTeil"/>
/// {stelle: {modell, farben}} (nur C#; aeltere Versionen zeigen das ganze Outfit des Oberteils).
/// Neues Ereignis <see cref="Gekauft"/> {modell, stelle, farben, geld, tag, laden} (nur angehaengt).
/// </para>
/// </summary>
public static class Kleidungsteile
{
    /// <summary>Neues Ereignis (nur C#): ein einzelnes Stueck im Kaufhaus gekauft.</summary>
    public const string Gekauft = "kleidungsteil_gekauft";

    /// <summary>Teil im Aussehen (nur C#): Stuecke, die nicht vom Oberteil-Modell in seinen Farben kommen.</summary>
    public const string TeileTeil = Aussehen.KleidungsteileTeil;

    public const string Oberteil = "oberteil";
    public const string Unterteil = "unterteil";
    public const string Schuhe = "schuhe";

    /// <summary>Die Stellen in der Reihenfolge am Schrank.</summary>
    public static readonly IReadOnlyList<(string Id, string Name)> Stellen = [(Oberteil, "Oberteil"), (Unterteil, "Hose oder Rock"), (Schuhe, "Schuhe")];

    public const string Ueberschrift = "Deine Kleidung";
    public const string SchrankHinweis = "Wähle für jede Stelle ein Stück aus deinem Schrank. Neue Stücke und Farben gibt es im Kaufhaus.";
    public const string KaufUeberschrift = "Einzelteile";
    public const string KaufHinweis = "Einzelne Stücke für deine Figur. Die Farbe wählst du beim Kauf, jede Farbe ist ein eigenes Stück.";
    public const string KnopfAnziehen = "Anziehen";
    public const string Getragen = "Trägst du";
    public const string Gewaehlt = "Gewählt";
    public const string KnopfWaehlen = "Wählen";
    public const string KnopfZuruecksetzen = "Wie getragen";
    public const string GanzeOutfits = "Ganze Outfits";
    public const string KnopfGanzesOutfit = "Ganzes Outfit anziehen";
    public const string NichtImBesitz = "Dieses Stück hast du nicht.";
    public const string SchonGekauft = "Dieses Stück in diesen Farben hast du schon. Anziehen kannst du es an deinem Kleiderschrank.";
    public const string GanzesOutfit = "ganzes Outfit";
    public const string DecktUnterteil = "Oberteil und Rock in einem";

    /// <summary>Modelle, deren Stuecke sich mischen lassen (Alltag und Kleidungswelle).</summary>
    public static bool Mischbar(string modell) => modell is "alltag" or "anzug" or "hemd" or "jacke" or "bluse_rock" or "hosenanzug" or "kleid";

    /// <summary>Ganzteil: das Stueck an der Stelle Oberteil deckt auch das Unterteil (Kleid) oder alles (Bauer, Waldlaeufer).</summary>
    public static IReadOnlyList<string> Deckt(string modell) => modell switch
    {
        "kleid" => [Oberteil, Unterteil],
        "peasant" or "ranger" => [Oberteil, Unterteil, Schuhe],
        _ => [Oberteil],
    };

    /// <summary>Stellen, die ein Modell als eigenes Stueck hat (Kleid: Oberteil und Schuhe; Bauer/Waldlaeufer: nur Oberteil).</summary>
    public static IReadOnlyList<string> StellenVon(string modell) => modell switch
    {
        "kleid" => [Oberteil, Schuhe],
        "peasant" or "ranger" => [Oberteil],
        _ => [Oberteil, Unterteil, Schuhe],
    };

    /// <summary>
    /// Farbgruppen des Outfits, die das Stueck an der Stelle traegt (nach den Stoffen seiner Netze, <see cref="Outfits.Stoff"/>;
    /// die Hose des Anzugs und des Hosenanzugs hat die Gruppe "oberteil", die Farbe des Anzugs).
    /// </summary>
    public static IReadOnlyList<string> Gruppen(string koerper, string modell, string stelle) => (koerper, modell, stelle) switch
    {
        (_, "alltag", Oberteil) => ["oberteil"],
        (_, "alltag", _) => [],
        (_, "peasant" or "ranger", _) => [],
        ("mann", "anzug", Oberteil) => ["oberteil", "unterhemd", "zubehoer"],
        ("mann", "anzug", Unterteil) => ["oberteil"],
        ("mann", "hemd", Oberteil) => ["oberteil", "unterhemd"],
        ("mann", "jacke", Oberteil) => ["oberteil", "unterhemd", "zubehoer"],
        ("frau", "bluse_rock", Oberteil) => ["oberteil"],
        ("frau", "hosenanzug", Oberteil) => ["oberteil", "unterhemd"],
        ("frau", "hosenanzug", Unterteil) => ["oberteil"],
        ("frau", "jacke", Oberteil) => ["oberteil", "zubehoer"],
        ("frau", "kleid", Oberteil) => ["oberteil", "zubehoer"],
        (_, _, Unterteil) => ["hose"],
        (_, _, Schuhe) => ["schuhe"],
        _ => throw new ArgumentException($"{koerper} {modell} {stelle}"),
    };

    /// <summary>Name des Stuecks (fuer Schrank und Kaufhaus); dahinter steht am Schrank das Outfit, aus dem es kommt.</summary>
    public static string Name(string koerper, string modell, string stelle) => (koerper, modell, stelle) switch
    {
        (_, "alltag", Oberteil) => "Pullover",
        ("mann", "alltag", Unterteil) => "Hose",
        ("frau", "alltag", Unterteil) => "Jeans",
        (_, "alltag", Schuhe) => "Turnschuhe",
        ("mann", "anzug", Oberteil) => "Sakko mit Hemd und Krawatte",
        ("mann", "anzug", Unterteil) => "Anzughose",
        ("mann", "hemd", Oberteil) => "Hemd",
        ("mann", "jacke", Oberteil) => "Jacke mit Shirt",
        ("frau", "bluse_rock", Oberteil) => "Bluse",
        ("frau", "bluse_rock", Unterteil) => "Rock",
        ("frau", "hosenanzug", Oberteil) => "Blazer mit Top",
        ("frau", "hosenanzug", Unterteil) => "Anzughose",
        ("frau", "jacke", Oberteil) => "Jacke",
        ("frau", "kleid", Oberteil) => "Kleid",
        (_, "peasant" or "ranger", _) => GanzesOutfit,
        (_, _, Unterteil) => "Hose",
        (_, _, Schuhe) => "Schuhe",
        _ => throw new ArgumentException($"{koerper} {modell} {stelle}"),
    };

    /// <summary>
    /// A 1.65.0 (Weisung P12-965 S2): Farbe der Stuecke ohne Farbwahl (Hose/Jeans und Turnschuhe der Alltagskleidung), fuer die
    /// Farbzeile im Kleiderschrank wie bei allen anderen Stuecken: Mittel der Textur des Hauptmaterials (texturen/*_M_Hose_0,
    /// *_M_Jeans_0, *_M_Schuhe_0_Albedo.png). null = keine feste Einzelfarbe (Bauer, Waldlaeufer).
    /// </summary>
    public static string? FesteFarbe(string koerper, string modell, string stelle) => (koerper, modell, stelle) switch
    {
        ("mann", "alltag", Unterteil) => "#5a5241",
        ("mann", "alltag", Schuhe) => "#603a1e",
        ("frau", "alltag", Unterteil) => "#334b7a",
        ("frau", "alltag", Schuhe) => "#dadad6",
        _ => null,
    };

    /// <summary>Zusatz hinter dem Farbnamen eines Stuecks ohne Farbwahl.</summary>
    public const string FestZusatz = " (fest)";

    /// <summary>
    /// Preis eines Stuecks (EUR, Plan B2P-51): Oberteil 50 %, Unterteil 30 %, Schuhe der Rest vom Outfit-Preis, je auf 5 EUR gerundet
    /// (Summe = Outfit-Preis); das Kleid hat das Oberteil mit dem Rock (80 %). Bauer und Waldlaeufer gibt es nur als ganzes Outfit.
    /// </summary>
    public static long Preis(string koerper, string modell, string stelle)
    {
        var p = Outfits.Finden(koerper, modell)?.Preis ?? throw new ArgumentException(modell);
        static long Fuenf(long x) => checked((x + 2) / 5 * 5);
        var ober = Fuenf(checked(p * (modell == "kleid" ? 80 : 50) / 100));
        var unter = modell == "kleid" ? 0 : Fuenf(checked(p * 30 / 100));
        return stelle switch
        {
            Oberteil when !Mischbar(modell) => p,
            Oberteil => ober,
            Unterteil => unter,
            Schuhe => checked(p - ober - unter),
            _ => throw new ArgumentException(stelle),
        };
    }

    /// <summary>Ein Stueck: Modell, Stelle, Farben genau seiner Gruppen (Vorwahl fuer fehlende), Tag des Kaufs (null = ohne Kauf).</summary>
    public sealed record Teil(string Modell, string Stelle, PyObjekt Farben, long? Tag = null)
    {
        /// <summary>Name des alten Einzelstuecks, aus dem dieses Stueck stammt (null = kein altes Stueck).</summary>
        public string? AltName { get; init; }

        public bool Gleich(Teil t) => Modell == t.Modell && Stelle == t.Stelle && Py.Gleich(Farben, t.Farben);
    }

    /// <summary>Die Farben eines Stuecks aus den Farben seines Outfits (Vorwahl fuer fehlende Gruppen), sortiert wie die Gruppen.</summary>
    public static PyObjekt FarbenAus(string koerper, string modell, string stelle, PyObjekt? outfitFarben)
    {
        // Pullover der Startkleidung ohne eigene Farbe: er traegt die Oberteil-Farbe der Anlage (Aussehen "oberteil"), keine Vorwahl
        if (modell == "alltag" && stelle == Oberteil && outfitFarben?["oberteil"] is not string)
        {
            return new PyObjekt();
        }
        var vorwahl = Outfits.Finden(koerper, modell) is { } m ? Outfits.VorwahlFarben(m) : new PyObjekt();
        var r = new PyObjekt();
        foreach (var g in Gruppen(koerper, modell, stelle))
        {
            if ((outfitFarben?[g] as string ?? vorwahl[g] as string) is { } hex) { r.Add(g, hex); }
        }
        return r;
    }

    /// <summary>Die Stuecke eines ganzen Outfits in seinen Farben.</summary>
    public static IEnumerable<Teil> TeileVon(string koerper, string modell, PyObjekt farben, long? tag = null, string? altName = null) =>
        StellenVon(modell).Select(s => new Teil(modell, s, FarbenAus(koerper, modell, s, farben), tag) { AltName = altName });

    /// <summary>Was die Figur traegt: je Stelle das Stueck (Ganzteil: die gedeckten Stellen fehlen).</summary>
    public static IReadOnlyDictionary<string, Teil> Traegt(string koerper, PyObjekt aussehen)
    {
        var (modell, farben) = Outfits.Traegt(aussehen);
        var r = new Dictionary<string, Teil>(StringComparer.Ordinal);
        foreach (var t in TeileVon(koerper, modell, farben)) { r[t.Stelle] = t; }
        if (aussehen[TeileTeil] is PyObjekt teile && Mischbar(modell))
        {
            foreach (var (stelle, wert) in teile)
            {
                if (wert is PyObjekt w && Py.Str(w["modell"]) is { } m2 && Mischbar(m2) && StellenVon(m2).Contains(stelle))
                {
                    r[stelle] = new Teil(m2, stelle, FarbenAus(koerper, m2, stelle, w["farben"] as PyObjekt));
                }
            }
            // ein Kleid an der Stelle Oberteil deckt das Unterteil
            if (Deckt(r[Oberteil].Modell).Contains(Unterteil)) { r.Remove(Unterteil); }
        }
        return r;
    }

    /// <summary>Kennung einer Kombination fuer Figur und Sperrliste: "o+u+s" (Ganzteil: Modell; ein Modell: nur der Name).</summary>
    public static string Kennung(string oberteil, string? unterteil, string schuhe)
    {
        var u = unterteil ?? oberteil;
        return oberteil == u && u == schuhe ? oberteil : $"{oberteil}+{u}+{schuhe}";
    }

    /// <summary>Kennung der getragenen Kombination.</summary>
    public static string Kennung(IReadOnlyDictionary<string, Teil> wahl) =>
        Deckt(wahl[Oberteil].Modell).Count == 3 ? wahl[Oberteil].Modell : Kennung(wahl[Oberteil].Modell, wahl.TryGetValue(Unterteil, out var u) ? u.Modell : null, wahl[Schuhe].Modell);

    /// <summary>
    /// Gesperrte Kombinationen (Weisung P12-958: neue rote Zeilen der Figurpruefung, nicht von bekannt_rot.json gedeckt) je Koerper
    /// und Kennung mit Grund; Quelle Bericht <c>figuren/mischung_pruefung.json</c> (Test prueft die Gleichheit).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Sperrliste = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["frau alltag+alltag+bluse_rock"] = "zwischen Hose und Schuh ist Haut zu sehen",
        ["frau alltag+alltag+hosenanzug"] = "zwischen Hose und Schuh ist Haut zu sehen",
        ["frau alltag+alltag+kleid"] = "zwischen Hose und Schuh ist Haut zu sehen",
        ["frau alltag+bluse_rock+alltag"] = "der Rock sticht am Bund durch",
        ["frau alltag+bluse_rock+bluse_rock"] = "der Rock sticht am Bund durch",
        ["frau alltag+bluse_rock+hosenanzug"] = "der Rock sticht am Bund durch",
        ["frau alltag+bluse_rock+jacke"] = "der Rock sticht am Bund durch",
        ["frau alltag+bluse_rock+kleid"] = "der Rock sticht am Bund durch",
        ["frau alltag+hosenanzug+alltag"] = "die Anzughose sticht am Bund durch",
        ["frau alltag+hosenanzug+bluse_rock"] = "zwischen Hose und Schuh ist Haut zu sehen, die Anzughose sticht am Bund durch",
        ["frau alltag+hosenanzug+hosenanzug"] = "die Anzughose sticht am Bund durch",
        ["frau alltag+hosenanzug+jacke"] = "die Anzughose sticht am Bund durch",
        ["frau alltag+hosenanzug+kleid"] = "zwischen Hose und Schuh ist Haut zu sehen, die Anzughose sticht am Bund durch",
        ["frau alltag+jacke+alltag"] = "zwischen Hose und Schuh ist Haut zu sehen, die Hose sticht am Bund durch",
        ["frau alltag+jacke+bluse_rock"] = "zwischen Hose und Schuh ist Haut zu sehen, die Hose sticht am Bund durch",
        ["frau alltag+jacke+hosenanzug"] = "die Hose sticht am Bund durch",
        ["frau alltag+jacke+jacke"] = "die Hose sticht am Bund durch",
        ["frau alltag+jacke+kleid"] = "zwischen Hose und Schuh ist Haut zu sehen, die Hose sticht am Bund durch",
        ["frau bluse_rock+alltag+alltag"] = "die Jeans sticht durch das Oberteil, die Jeans sticht am Bund durch",
        ["frau bluse_rock+alltag+bluse_rock"] = "die Jeans sticht durch das Oberteil, zwischen Hose und Schuh ist Haut zu sehen, die Jeans sticht am Bund durch",
        ["frau bluse_rock+alltag+hosenanzug"] = "die Jeans sticht durch das Oberteil, zwischen Hose und Schuh ist Haut zu sehen, die Jeans sticht am Bund durch",
        ["frau bluse_rock+alltag+jacke"] = "die Jeans sticht durch das Oberteil, die Jeans sticht am Bund durch",
        ["frau bluse_rock+alltag+kleid"] = "die Jeans sticht durch das Oberteil, zwischen Hose und Schuh ist Haut zu sehen, die Jeans sticht am Bund durch",
        ["frau bluse_rock+hosenanzug+alltag"] = "die Anzughose sticht am Bund durch",
        ["frau bluse_rock+hosenanzug+bluse_rock"] = "zwischen Hose und Schuh ist Haut zu sehen, die Anzughose sticht am Bund durch",
        ["frau bluse_rock+hosenanzug+hosenanzug"] = "die Anzughose sticht am Bund durch",
        ["frau bluse_rock+hosenanzug+jacke"] = "die Anzughose sticht am Bund durch",
        ["frau bluse_rock+hosenanzug+kleid"] = "zwischen Hose und Schuh ist Haut zu sehen, die Anzughose sticht am Bund durch",
        ["frau bluse_rock+jacke+alltag"] = "zwischen Hose und Schuh ist Haut zu sehen, die Hose sticht am Bund durch",
        ["frau bluse_rock+jacke+bluse_rock"] = "zwischen Hose und Schuh ist Haut zu sehen, die Hose sticht am Bund durch",
        ["frau bluse_rock+jacke+hosenanzug"] = "die Hose sticht am Bund durch",
        ["frau bluse_rock+jacke+jacke"] = "die Hose sticht am Bund durch",
        ["frau bluse_rock+jacke+kleid"] = "zwischen Hose und Schuh ist Haut zu sehen, die Hose sticht am Bund durch",
        ["frau hosenanzug+alltag+bluse_rock"] = "zwischen Hose und Schuh ist Haut zu sehen",
        ["frau hosenanzug+alltag+hosenanzug"] = "zwischen Hose und Schuh ist Haut zu sehen",
        ["frau hosenanzug+alltag+kleid"] = "zwischen Hose und Schuh ist Haut zu sehen",
        ["frau hosenanzug+bluse_rock+alltag"] = "ein Saum ist gezackt, der Rock sticht am Bund durch",
        ["frau hosenanzug+bluse_rock+bluse_rock"] = "ein Saum ist gezackt, der Rock sticht am Bund durch",
        ["frau hosenanzug+bluse_rock+hosenanzug"] = "ein Saum ist gezackt, der Rock sticht am Bund durch",
        ["frau hosenanzug+bluse_rock+jacke"] = "ein Saum ist gezackt, der Rock sticht am Bund durch",
        ["frau hosenanzug+bluse_rock+kleid"] = "ein Saum ist gezackt, der Rock sticht am Bund durch",
        ["frau hosenanzug+hosenanzug+bluse_rock"] = "zwischen Hose und Schuh ist Haut zu sehen",
        ["frau hosenanzug+hosenanzug+kleid"] = "zwischen Hose und Schuh ist Haut zu sehen",
        ["frau hosenanzug+jacke+alltag"] = "die Hose sticht am Bund durch",
        ["frau hosenanzug+jacke+bluse_rock"] = "zwischen Hose und Schuh ist Haut zu sehen, die Hose sticht am Bund durch",
        ["frau hosenanzug+jacke+hosenanzug"] = "die Hose sticht am Bund durch",
        ["frau hosenanzug+jacke+jacke"] = "die Hose sticht am Bund durch",
        ["frau hosenanzug+jacke+kleid"] = "zwischen Hose und Schuh ist Haut zu sehen, die Hose sticht am Bund durch",
        ["frau jacke+alltag+alltag"] = "die Jeans sticht durch das Oberteil",
        ["frau jacke+alltag+bluse_rock"] = "die Jeans sticht durch das Oberteil, zwischen Hose und Schuh ist Haut zu sehen",
        ["frau jacke+alltag+hosenanzug"] = "die Jeans sticht durch das Oberteil, zwischen Hose und Schuh ist Haut zu sehen",
        ["frau jacke+alltag+jacke"] = "die Jeans sticht durch das Oberteil",
        ["frau jacke+alltag+kleid"] = "die Jeans sticht durch das Oberteil, zwischen Hose und Schuh ist Haut zu sehen",
        ["frau jacke+hosenanzug+alltag"] = "die Anzughose sticht am Bund durch",
        ["frau jacke+hosenanzug+bluse_rock"] = "zwischen Hose und Schuh ist Haut zu sehen, die Anzughose sticht am Bund durch",
        ["frau jacke+hosenanzug+hosenanzug"] = "die Anzughose sticht am Bund durch",
        ["frau jacke+hosenanzug+jacke"] = "die Anzughose sticht am Bund durch",
        ["frau jacke+hosenanzug+kleid"] = "zwischen Hose und Schuh ist Haut zu sehen, die Anzughose sticht am Bund durch",
        ["frau jacke+jacke+alltag"] = "zwischen Hose und Schuh ist Haut zu sehen",
        ["frau jacke+jacke+bluse_rock"] = "zwischen Hose und Schuh ist Haut zu sehen",
        ["frau jacke+jacke+kleid"] = "zwischen Hose und Schuh ist Haut zu sehen",
        ["mann anzug+alltag+alltag"] = "die Hose sticht durch das Oberteil, die Hose sticht am Bund durch",
        ["mann anzug+alltag+anzug"] = "die Hose sticht durch das Oberteil, die Hose sticht am Bund durch",
        ["mann anzug+alltag+hemd"] = "die Hose sticht durch das Oberteil, die Hose sticht am Bund durch",
        ["mann anzug+alltag+jacke"] = "die Hose sticht durch das Oberteil, die Hose sticht am Bund durch",
        ["mann hemd+alltag+alltag"] = "die Hose sticht durch das Oberteil, die Hose sticht am Bund durch",
        ["mann hemd+alltag+anzug"] = "die Hose sticht durch das Oberteil, die Hose sticht am Bund durch",
        ["mann hemd+alltag+hemd"] = "die Hose sticht durch das Oberteil, die Hose sticht am Bund durch",
        ["mann hemd+alltag+jacke"] = "die Hose sticht durch das Oberteil, die Hose sticht am Bund durch",
        ["mann hemd+anzug+alltag"] = "die Anzughose sticht am Bund durch",
        ["mann hemd+anzug+anzug"] = "die Anzughose sticht am Bund durch",
        ["mann hemd+anzug+hemd"] = "die Anzughose sticht am Bund durch",
        ["mann hemd+anzug+jacke"] = "die Anzughose sticht am Bund durch",
        ["mann hemd+jacke+alltag"] = "die Hose sticht am Bund durch",
        ["mann hemd+jacke+anzug"] = "die Hose sticht am Bund durch",
        ["mann hemd+jacke+hemd"] = "die Hose sticht am Bund durch",
        ["mann hemd+jacke+jacke"] = "die Hose sticht am Bund durch",
        ["mann jacke+alltag+alltag"] = "die Hose sticht durch das Oberteil, die Hose sticht am Bund durch",
        ["mann jacke+alltag+anzug"] = "die Hose sticht durch das Oberteil, die Hose sticht am Bund durch",
        ["mann jacke+alltag+hemd"] = "die Hose sticht durch das Oberteil, die Hose sticht am Bund durch",
        ["mann jacke+alltag+jacke"] = "die Hose sticht durch das Oberteil, die Hose sticht am Bund durch",
        ["mann jacke+anzug+alltag"] = "die Anzughose sticht am Bund durch",
        ["mann jacke+anzug+anzug"] = "die Anzughose sticht am Bund durch",
        ["mann jacke+anzug+hemd"] = "die Anzughose sticht am Bund durch",
        ["mann jacke+anzug+jacke"] = "die Anzughose sticht am Bund durch",
    };

    /// <summary>Grund, warum die Kombination nicht waehlbar ist (null = waehlbar).</summary>
    public static string? Gesperrt(string koerper, string kennung) => Sperrliste.GetValueOrDefault(koerper + " " + kennung);

    public const string SperrHinweis = "Diese Stücke passen noch nicht zusammen: %s";

    /// <summary>
    /// Besitz je Stelle: die Stuecke aller Outfits im Besitz (<see cref="Outfits.Besitz"/>, auch die alten Einzelstuecke), was
    /// gemischt getragen wurde und die einzeln gekauften Stuecke. Gleiches Stueck steht einmal da.
    /// </summary>
    public static List<Teil> Besitz(Spielstand stand)
    {
        var koerper = Outfits.Koerper(stand);
        var liste = new List<Teil>();
        void Neu(Teil t)
        {
            if (!liste.Any(x => x.Gleich(t))) { liste.Add(t); }
        }
        foreach (var st in Outfits.Besitz(stand))
        {
            if (Outfits.Finden(koerper, st.Modell) is null) { continue; }
            foreach (var t in TeileVon(koerper, st.Modell, st.Farben, st.Tag, st.AltName)) { Neu(t); }
        }
        foreach (var g in stand.KleidungGetragen)
        {
            if (g[TeileTeil] is not PyObjekt teile || Outfits.Finden(koerper, Py.Str(g["modell"])) is null) { continue; }
            var aus = new PyObjekt { { "kleidung", g["modell"] }, { Outfits.FarbenTeil, g["farben"] }, { TeileTeil, teile } };
            foreach (var t in Traegt(koerper, aus).Values) { Neu(t); }
        }
        foreach (var k in stand.Kleidungsteile)
        {
            var modell = Py.Str(k["modell"]);
            var stelle = Py.Str(k["stelle"]);
            if (Outfits.Finden(koerper, modell) is null || !StellenVon(modell).Contains(stelle)) { continue; }
            Neu(new Teil(modell, stelle, FarbenAus(koerper, modell, stelle, k["farben"] as PyObjekt), Py.Int(k["tag"])));
        }
        return liste;
    }

    /// <summary>Gueltige Farben fuer ein Stueck: genau seine Gruppen, je <c>#rrggbb</c> (klein); sonst null.</summary>
    public static PyObjekt? FarbenGueltig(string koerper, string modell, string stelle, object? farben)
    {
        var gruppen = Gruppen(koerper, modell, stelle);
        if (farben is not PyObjekt f || f.Count != gruppen.Count)
        {
            return gruppen.Count == 0 && (farben is null || farben is PyObjekt { Count: 0 }) ? new PyObjekt() : null;
        }
        var r = new PyObjekt();
        foreach (var g in gruppen)
        {
            if (!Aussehen.HaartonGueltig(Get(f, g))) { return null; }
            r.Add(g, Get(f, g));
        }
        return r;
    }

    /// <summary>Ein Stueck im geoeffneten Kaufhaus kaufen (mit Kleiderschrank und freiem Platz): Preis ab, kommt in den Schrank.</summary>
    public static List<(string Art, PyObjekt Daten)> Kaufen(Stadt stadt, Spielstand stand, string laden, string modell, string stelle, object? farben)
    {
        if (Geschaefte.ImLaden(stadt, stand, laden) is { Length: > 0 } grund)
        {
            throw new SpielFehler(grund);
        }
        if (laden != Kleidung.Laden)
        {
            throw new SpielFehler(Geschaefte.GibtEsNicht);
        }
        var koerper = Outfits.Koerper(stand);
        if (Outfits.Finden(koerper, modell) is null || !Mischbar(modell) || !StellenVon(modell).Contains(stelle))
        {
            throw new SpielFehler(Outfits.NichtFuerDich);
        }
        if (FarbenGueltig(koerper, modell, stelle, farben) is not { } f)
        {
            throw new SpielFehler(Outfits.FarbeFehlt);
        }
        if (Besitz(stand).Any(t => t.Gleich(new Teil(modell, stelle, f))))
        {
            throw new SpielFehler(SchonGekauft);
        }
        if (Charakter.KaufGrund(stand) is { Length: > 0 } platz)
        {
            throw new SpielFehler(platz);
        }
        var preis = Preis(koerper, modell, stelle);
        if (stand.Geld < preis)
        {
            throw new SpielFehler(PyFormat.Prozent("Dafür reicht dein Geld noch nicht (%d € fehlen).", checked(preis - Math.Max(0, stand.Geld))));
        }
        return [(Gekauft, new PyObjekt { { "modell", modell }, { "stelle", stelle }, { "farben", f }, { "geld", checked(-preis) }, { "tag", stand.Tag }, { "laden", laden } })];
    }

    /// <summary>
    /// Die Wahl am Schrank: je Stelle ein Stueck (Ganzteil an der Stelle Oberteil: gedeckte Stellen ohne Stueck). Fehlt eine
    /// Stelle, gilt das Stueck, das die Figur dort traegt; sonst das Stueck des Oberteil-Modells in seiner Vorwahl.
    /// </summary>
    public static Dictionary<string, Teil> Wahl(string koerper, Teil oberteil, Teil? unterteil, Teil? schuhe)
    {
        var r = new Dictionary<string, Teil>(StringComparer.Ordinal) { [Oberteil] = oberteil };
        var deckt = Deckt(oberteil.Modell);
        if (!deckt.Contains(Unterteil) && unterteil is not null) { r[Unterteil] = unterteil; }
        if (!deckt.Contains(Schuhe) && schuhe is not null) { r[Schuhe] = schuhe; }
        return r;
    }

    /// <summary>
    /// Aussehen mit der Wahl: <c>kleidung</c> = Modell des Oberteils, Farben = die des Oberteils; Stuecke von einem anderen Modell oder in
    /// anderen Farben als das Oberteil-Outfit stehen in <see cref="TeileTeil"/>. Unvollstaendige Wahl: <see cref="ArgumentException"/>.
    /// </summary>
    public static PyObjekt MitWahl(PyObjekt aussehenAlt, string koerper, IReadOnlyDictionary<string, Teil> wahl)
    {
        var ober = wahl[Oberteil];
        var a = Aussehen.Normalisieren(aussehenAlt);
        Py.Setzen(a, "kleidung", ober.Modell);
        a.RemoveAll(kv => kv.Key == Outfits.FarbenTeil || kv.Key == TeileTeil);
        if (ober.Farben.Count > 0) { a.Add(Outfits.FarbenTeil, Py.Flach(ober.Farben)); }
        var teile = new PyObjekt();
        foreach (var (stelle, _) in Stellen.Skip(1))
        {
            if (Deckt(ober.Modell).Contains(stelle)) { continue; }
            if (!wahl.TryGetValue(stelle, out var t)) { throw new ArgumentException("Stelle fehlt: " + stelle); }
            var vomOberteil = new Teil(ober.Modell, stelle, FarbenAus(koerper, ober.Modell, stelle, ober.Farben));
            if (StellenVon(ober.Modell).Contains(stelle) && vomOberteil.Gleich(t)) { continue; }
            teile.Add(stelle, new PyObjekt { { "modell", t.Modell }, { "farben", Py.Flach(t.Farben) } });
        }
        if (teile.Count > 0) { a.Add(TeileTeil, teile); }
        return a;
    }

    /// <summary>Am Kleiderschrank anziehen: jedes Stueck im Besitz, Kombination nicht gesperrt; profil_gesetzt mit dem neuen Aussehen.</summary>
    public static List<(string Art, PyObjekt Daten)> Anziehen(Spielstand stand, IReadOnlyDictionary<string, Teil> wahl)
    {
        if (stand.Profil is not { } profil)
        {
            throw new SpielFehler(Charakter.KeinProfil);
        }
        if (!Charakter.SchrankAufgestellt(stand))
        {
            throw new SpielFehler(Charakter.KeinSchrankAufgestellt);
        }
        var koerper = Outfits.Koerper(stand);
        var besitz = Besitz(stand);
        if (!wahl.TryGetValue(Oberteil, out var ober) || wahl.Values.Any(t => !besitz.Any(b => b.Gleich(t))))
        {
            throw new SpielFehler(NichtImBesitz);
        }
        foreach (var (stelle, _) in Stellen)
        {
            if (!Deckt(ober.Modell).Contains(stelle) && !wahl.ContainsKey(stelle)) { throw new SpielFehler(NichtImBesitz); }
        }
        if (Gesperrt(koerper, Kennung(wahl)) is { } grund)
        {
            throw new SpielFehler(PyFormat.Prozent(SperrHinweis, grund));
        }
        var aussehen = MitWahl((PyObjekt)profil["aussehen"]!, koerper, wahl);
        return SpielAktionen.Profil(stand, Py.Str(profil["name"]), aussehen, null);
    }
}
