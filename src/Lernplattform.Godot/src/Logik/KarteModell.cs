using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 2, Teil P2-B3 (Weisung GP-59): der Reiter „Karte“ des Spiel-Handys ohne Godot. Inhalt, Zeichnung und Antippen genau wie im
/// bisherigen Spiel (<c>SpielSeite.KarteFuellen</c> und <c>StadtKarteBild.Render</c>): oben der Hinweis, die gezeichnete Stadt
/// (Norden oben, Orte mit Nummer, Questziel-Marke „!“, Haltestellen „H“, Stadtteile gestrichelt, Ring der Figur), darunter Legende,
/// Stadtteile und die Liste der Orte mit „Mit dem Bus“, wo der Bus schneller ist. Antippen eines Orts oder seines Knopfs laesst die
/// Figur sofort losgehen (<see cref="Ausfuehren"/>). Godot zeichnet nur die <see cref="Form"/>en (Haupt.Karte.cs).
/// </summary>
public sealed class KarteModell
{
    /// <summary>Farbe als RGBA 0..255 (gleiche Werte wie <c>StadtKarteBild</c>, wie ein Bild gleich in hell und dunkel).</summary>
    public readonly record struct Farbe(byte R, byte G, byte B, byte A = 255);

    public static readonly Farbe Gras = new(143, 178, 122);
    public static readonly Farbe Park = new(112, 158, 96);
    public static readonly Farbe Wasser = new(74, 154, 200);
    public static readonly Farbe Haus = new(214, 204, 190);
    public static readonly Farbe OrtHaus = new(200, 135, 90);
    public static readonly Farbe HausRand = new(110, 70, 50);
    public static readonly Farbe Fahrbahn = new(66, 60, 88);
    public static readonly Farbe Gehweg = new(150, 148, 160);
    public static readonly Farbe Gleis = new(120, 84, 60);
    public static readonly Farbe Marke = new(36, 32, 52);
    public static readonly Farbe Lila = new(139, 61, 240);
    public static readonly Farbe HaltGruen = new(30, 120, 66);
    public static readonly Farbe Weiss = new(255, 255, 255);
    public static readonly Farbe Cyan = new(20, 170, 215);
    public static readonly Farbe Bereich = new(58, 40, 96);
    public static readonly Farbe BereichFlaeche = new(255, 255, 255, 28);
    public static readonly Farbe BereichSchild = new(255, 255, 255, 225);

    /// <summary>Art einer Form der Zeichnung.</summary>
    public enum Art
    {
        /// <summary>Rechteck Punkte[0]..Punkte[1], <see cref="Form.Rund"/> = Eckradius.</summary>
        Rechteck,
        /// <summary>Gefuellte Flaeche (Vieleck) mit optionalem Rand.</summary>
        Flaeche,
        /// <summary>Linie durch die Punkte, runde Enden und Ecken.</summary>
        Linie,
        /// <summary>Gestrichelter Rahmen (Striche 4, Luecken 3, mal Breite) mit Fuellung.</summary>
        Rahmen,
        /// <summary>Kreis um Punkte[0] mit Radius <see cref="Form.Radius"/> (Fuellung und/oder Rand).</summary>
        Kreis,
        /// <summary>Text mittig um Punkte[0].</summary>
        TextMitte,
        /// <summary>Stadtteil-Schild: Text unten mittig auf Punkte[0] in einem runden Kasten (Rand 5 mal Schrift).</summary>
        Schild,
    }

    /// <summary>Eine Form der Zeichnung in Punkten der Karte (Godot rechnet mit dem Massstab des Handys in Bildpunkte um).</summary>
    public sealed record Form(Art Art, Vector2[] Punkte, Farbe? Fuellung, Farbe? Rand = null, float Breite = 1f, float Radius = 0f,
        float Rund = 0f, string Text = "", float Groesse = 0f, bool Fett = false);

    /// <summary>Ein Eintrag der Liste unter der Karte (gleiche Nummer wie auf der Karte).</summary>
    public sealed record Eintrag(string Id, string Knopf, string Vorlesen, bool Aufgabe, bool Hier, string? BusZeiten, string? BusVorlesen);

    public KarteModell(StadtSpiel spiel, IReadOnlyList<Questlog.Eintrag> offen)
    {
        Spiel = spiel;
        var aufgaben = offen.Where(e => !e.Erledigt && e.Ziel is not null).Select(e => e.Ziel!).ToHashSet(StringComparer.Ordinal);
        Karte = new StadtKarte(spiel.Szene, aufgaben);
        Figur = StadtKarte.Figur(spiel);
        Stadtteile = spiel.Szene.StadtteilNamen.Count > 0
            ? string.Format(CultureInfo.CurrentCulture, KarteTexte.StadtteileListe, string.Join(", ", spiel.Szene.StadtteilNamen.Select(b => b.Name)))
            : null;
        var hier = spiel.ImFreien && !spiel.ImInnenraum ? null : spiel.Jetzt.Ort;
        var liste = new List<Eintrag>();
        foreach (var ort in Karte.Orte)
        {
            string? zeiten = null;
            string? busName = null;
            // wie die Ortsliste seit A 0.67.0 (Nico 5a): Zeiten und „Mit dem Bus“ nur, wenn der Bus schneller ist
            if (spiel.Linie is not null && !spiel.Geht && spiel.BusLohntVorab(ort.Id) is { } l)
            {
                zeiten = string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.BusZeiten, l.ZuFuss, l.Bus);
                busName = string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.MitDemBusName, ort.Name, l.Bus);
            }
            liste.Add(new Eintrag(ort.Id, string.Format(CultureInfo.InvariantCulture, KarteTexte.Eintrag, ort.Nr, ort.Name),
                string.Format(CultureInfo.InvariantCulture, ort.Aufgabe ? KarteTexte.EintragNameAufgabe : KarteTexte.EintragName, ort.Name),
                ort.Aufgabe, ort.Id == hier, zeiten, busName));
        }
        Eintraege = liste;
    }

    public StadtSpiel Spiel { get; }

    public StadtKarte Karte { get; }

    /// <summary>Stelle der Figur in Feldern (Norden oben).</summary>
    public Vector2 Figur { get; }

    /// <summary>Zeile „Stadtteile: …“ oder null, wenn die Stadt keine Namen hat.</summary>
    public string? Stadtteile { get; }

    public IReadOnlyList<Eintrag> Eintraege { get; }

    /// <summary>Hinweis ueber der Karte.</summary>
    public static string Hinweis => KarteTexte.Antippen;

    /// <summary>Vorlese-Name des Kartenbilds.</summary>
    public string BildName => string.Format(CultureInfo.InvariantCulture, KarteTexte.BildName, Karte.Orte.Count);

    /// <summary>Legende: (Art des Zeichens, Text). Ring = Du, gruen „H“ = Haltestelle, lila „!“ = Aufgabe, Rahmen = Stadtteil.</summary>
    public IReadOnlyList<(string Zeichen, string Text)> Legende =>
        Spiel.Szene.StadtteilNamen.Count > 0
            ? [("du", KarteTexte.Du), ("H", KarteTexte.Haltestelle), ("!", KarteTexte.Aufgabe), ("rahmen", KarteTexte.Stadtteil)]
            : [("du", KarteTexte.Du), ("H", KarteTexte.Haltestelle), ("!", KarteTexte.Aufgabe)];

    /// <summary>Hoehe der Karte bei dieser Breite (wie <c>StadtKarteBild.MeasureOverride</c>).</summary>
    public float Hoehe(float breite) => breite * Karte.Szene.Tiefe / Math.Max(1, Karte.Szene.Breite);

    /// <summary>Massstab (Punkte je Feld) bei dieser Groesse.</summary>
    public float Massstab(float breite) => Karte.Massstab(breite, Hoehe(breite));

    /// <summary>Getroffener Ort an <paramref name="p"/> (Punkte der Karte) oder null; <paramref name="schrift"/> = Schriftfaktor der App.</summary>
    public string? Treffer(Vector2 p, float breite, float schrift) => Karte.Treffer(p, Massstab(breite), schrift)?.Id;

    /// <summary>Mitte der Marke eines Orts (Start-Test: echtes Antippen) oder null.</summary>
    public Vector2? MarkeVon(string id, float breite, float schrift)
    {
        var i = Karte.Orte.ToList().FindIndex(o => o.Id == id);
        return i < 0 ? null : Karte.Marken(Massstab(breite), schrift)[i];
    }

    /// <summary>Nach dem Schliessen des Handys: mit dem Bus oder zu Fuss losgehen, wie <c>SpielSeite.QuestlogZeigen</c> (ohne 3D sofort da).</summary>
    /// <summary>
    /// A 1.59.1 (Weisung P12-866): hoechstens so viele Punkte (Summe aus waagrecht und senkrecht) darf sich der Finger zwischen
    /// Druecken und Loslassen auf dem Bildschirm bewegen, damit es ein Tipp auf einen Ort ist (wie die App); mehr ist Wischen der Rolle.
    /// </summary>
    public const float TippGrenze = 12f;

    /// <summary>Tipp oder Wischen? Bewegung in Bildschirm-Punkten (nicht im Bild, das die Rolle mitschiebt).</summary>
    public static bool IstTipp(float dx, float dy) => Math.Abs(dx) + Math.Abs(dy) < TippGrenze;

    public static bool Ausfuehren(StadtSpiel spiel, string? ziel, string? busZiel)
    {
        if (busZiel is { } bus)
        {
            spiel.MitBusZu(bus);
            return true;
        }
        if (ziel is { } hin)
        {
            spiel.GeheZu(hin);
            return true;
        }
        return false;
    }

    /// <summary>
    /// A 1.67.10 (Weisung GU-45cb, E1): Stand des Kartenbilds aus seinen Eingaben statt aus den fertigen Formen. <see cref="Zeichnung"/>
    /// ohne den Ring „Du“ haengt nur ab von der Szene (unveraenderlich, neue Stadt oder Jahreszeit = neue Szene), den Orten mit Aufgabe
    /// (<see cref="StadtKarte.Orte"/> aus Szene und Aufgaben) und der Schrift; das Bild dazu vom Massstab des Handys
    /// (<paramref name="punkt"/>). Bis dahin baute jedes Oeffnen alle Formen der Stadt und ihren Stand als Text (Container ~917 KB je
    /// Oeffnen, GU-101).
    /// </summary>
    public string StadtStand(float punkt, float schrift)
    {
        var sb = new System.Text.StringBuilder(64);
        sb.Append(CultureInfo.InvariantCulture, $"karte {punkt} {schrift} {BildName} szene {HandyStand.Nummer(Karte.Szene)} aufgaben");
        foreach (var o in Karte.Orte)
        {
            if (o.Aufgabe)
            {
                sb.Append(' ').Append(o.Nr);
            }
        }
        return sb.ToString();
    }

    /// <summary>Alle Formen der Karte in Zeichenreihenfolge (wie <c>StadtKarteBild.Render</c>).</summary>
    public List<Form> Zeichnung(float breite, float schrift)
    {
        var s = Massstab(breite);
        var sz = Karte.Szene;
        Vector2 P(Vector2 w) => StadtKarte.Bild(w, s);
        var formen = new List<Form>
        {
            new(Art.Rechteck, [Vector2.Zero, new(sz.Breite * s, sz.Tiefe * s)], Gras, Rund: 10),
        };
        foreach (var (x1, z1, x2, z2) in sz.Parks)
        {
            formen.Add(new(Art.Rechteck, [P(new(x1, z1)), P(new(x2, z2))], Park));
        }
        foreach (var t in sz.Teiche)
        {
            formen.Add(new(Art.Flaeche, [.. t.Rund.Select(P)], Wasser));
        }
        foreach (var fluss in sz.Fluesse)
        {
            formen.Add(new(Art.Linie, [.. fluss.Select(P)], null, Wasser, MathF.Max(3, 1.6f * s)));
        }
        foreach (var g in sz.Gleise)
        {
            formen.Add(new(Art.Linie, [.. g.Select(P)], null, Gleis, MathF.Max(2, 0.5f * s)));
        }
        foreach (var st in sz.Strassen)
        {
            formen.Add(new(Art.Linie, [.. st.Select(P)], null, Gehweg, MathF.Max(4, 1.8f * s)));
        }
        foreach (var st in sz.Strassen)
        {
            formen.Add(new(Art.Linie, [.. st.Select(P)], null, Fahrbahn, MathF.Max(2, 1.0f * s)));
        }
        var orteIds = Karte.Orte.Select(o => o.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var h in sz.Haeuser.Where(h => !orteIds.Contains(h.Id)))
        {
            formen.Add(new(Art.Flaeche, [.. h.Grundflaeche.Select(P)], Haus, HausRand));
        }
        foreach (var o in Karte.Orte)
        {
            formen.Add(new(Art.Rechteck, [P(o.Min), P(o.Max)], OrtHaus, HausRand));
        }
        foreach (var b in sz.StadtteilNamen)
        {
            formen.Add(new(Art.Rahmen, [P(new((float)b.X1, (float)b.Z1)), P(new((float)b.X2, (float)b.Z2))], BereichFlaeche, Bereich, 2));
        }
        foreach (var b in sz.StadtteilNamen)
        {
            // unten in der Mitte des Rahmens: oben stehen in einer Stadt meist die Marken der Orte (Bild P12-168)
            formen.Add(new(Art.Schild, [P(new((float)((b.X1 + b.X2) / 2), (float)b.Z2))], BereichSchild, Rund: 5 * schrift,
                Text: b.Name, Groesse: 11 * schrift, Fett: true, Rand: Bereich));
        }
        foreach (var h in sz.Haltestellen)
        {
            var m = P(h.Mitte);
            formen.Add(new(Art.Kreis, [m], HaltGruen, Weiss, 1.5f, 8 * schrift));
            formen.Add(new(Art.TextMitte, [m], Weiss, Text: "H", Groesse: 10 * schrift, Fett: true));
        }
        var marken = Karte.Marken(s, schrift);
        for (var i = 0; i < Karte.Orte.Count; i++)
        {
            var o = Karte.Orte[i];
            var m = marken[i];
            var r = StadtKarte.MarkeRadius * schrift;
            formen.Add(new(Art.Kreis, [m], Marke, Weiss, 1.5f, r));
            formen.Add(new(Art.TextMitte, [m], Weiss, Text: o.Nr.ToString(CultureInfo.InvariantCulture), Groesse: 11 * schrift, Fett: true));
            if (o.Aufgabe)
            {
                var a = new Vector2(m.X + r, m.Y - r);
                formen.Add(new(Art.Kreis, [a], Lila, Weiss, 1.5f, 7 * schrift));
                formen.Add(new(Art.TextMitte, [a], Weiss, Text: "!", Groesse: 10 * schrift, Fett: true));
            }
        }
        formen.AddRange(DuFormen(breite, schrift));
        return formen;
    }

    /// <summary>
    /// A 1.67.10 (Weisung GU-45bv Punkt 9): Anzahl der Formen am Ende von <see cref="Zeichnung"/>, die nur die Stelle der Figur
    /// zeigen (<see cref="DuFormen"/>); alles davor aendert sich nur mit der Stadt und den Aufgaben.
    /// </summary>
    public const int DuAnzahl = 2;

    /// <summary>Ring „Du“ an der Stelle der Figur (die letzten <see cref="DuAnzahl"/> Formen der Zeichnung).</summary>
    public List<Form> DuFormen(float breite, float schrift)
    {
        var du = StadtKarte.Bild(Figur, Massstab(breite));
        return
        [
            new(Art.Kreis, [du], null, Cyan, 4, 12 * schrift),
            new(Art.Kreis, [du], Marke, Radius: 4 * schrift),
        ];
    }
}
