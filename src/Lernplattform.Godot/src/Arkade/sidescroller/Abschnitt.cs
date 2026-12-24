using System.Text.Json;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Automatenspiel „Lichtleiter“ (Weisungen ARK-1/ARK-2, Konzept Fassung 3): alle Zahlenwerte der Spielregeln. Sie stehen im Paket
/// (<c>werte.json</c>), damit ein neuer Paketstand das Spiel ohne App-Update nachstellen kann. Laengen in Metern, Zeiten in Sekunden.
/// </summary>
public sealed record Werte
{
    public float FeldBreite { get; init; }
    public float FeldHoehe { get; init; }
    /// <summary>So weit bleibt das Boot unter dem oberen Bildrand (dort stehen Signal und Hinweise).</summary>
    public float PlatzOben { get; init; }
    /// <summary>Platz links vom Signal im Bild.</summary>
    public float SignalAbstand { get; init; }
    public float BootTempo { get; init; }
    public float BootTraegheit { get; init; }
    public float BootRadius { get; init; }
    public float MindestHoehe { get; init; }
    public int Balken { get; init; }
    public float FlickDauer { get; init; }
    public float FlickReichweite { get; init; }
    public float FlickHoehe { get; init; }
    public float LahmDauer { get; init; }
    public float SchutzDauer { get; init; }
    public float RingAbstand { get; init; }
    public float RingTempo { get; init; }
    public float RingWeite { get; init; }
    public float RingRadius { get; init; }
    public float RingWachstum { get; init; }
    public float ZielhilfeWinkel { get; init; }
    public float KrabbeTempo { get; init; }
    public int KrabbeTreffer { get; init; }
    public float KrabbeSchub { get; init; }
    public float KrabbePause { get; init; }
    public float KrabbeSchneidet { get; init; }
    public int KrabbeSchnitte { get; init; }
    public float KrabbeReichweite { get; init; }
    public float QualleAn { get; init; }
    public float QualleAus { get; init; }
    public float QualleWarnung { get; init; }
    public float QualleFeld { get; init; }
    public float QualleSchub { get; init; }
    public float MineRadius { get; init; }
    public float GreifWeite { get; init; }
    public float WurfTempo { get; init; }
    public float WurfWeite { get; init; }
    /// <summary>Ohne Maus und ohne Stoerer in der Zielhilfe landet eine Mine so weit vor dem Boot auf dem Kabel, aber nie ausserhalb des Bildes.</summary>
    public float WurfVoraus { get; init; }
    /// <summary>So weit reicht der Knall einer geworfenen Mine, und nach dieser Pause gehen die Minen daneben hoch.</summary>
    public float KnallWeite { get; init; }
    public float KnallPause { get; init; }
    /// <summary>Halbe Breite und Hoehe eines Treibnetzes, wie viel Fahrt dem Boot darin bleibt (0 bis 1) und wie lange der Greifarm schneidet.</summary>
    public float NetzBreite { get; init; }
    public float NetzHoehe { get; init; }
    public float NetzFahrt { get; init; }
    public float NetzDauer { get; init; }
    /// <summary>Schleppanker: so weit vor dem linken Bildrand haengt er, und so hoch ueber dem Kabel, solange das Schiff ihn oben haelt.</summary>
    public float AnkerVorn { get; init; }
    public float AnkerHoch { get; init; }
    /// <summary>Wie lange er oben bleibt, vorher rasselt, faellt und dann schleift; alle so viele Meter reisst er dabei einen Bruch.</summary>
    public float AnkerPause { get; init; }
    public float AnkerWarnung { get; init; }
    public float AnkerSenkt { get; init; }
    public float AnkerSchleift { get; init; }
    public float AnkerReisst { get; init; }
    /// <summary>So oft setzt er oefter auf, als er gelbe Glieder hat; dann faehrt das Schiff weiter.</summary>
    public int AnkerGeduld { get; init; }
    /// <summary>So viele Schallringe haelt ein gelbes Kettenglied aus.</summary>
    public int GliedTreffer { get; init; }
    public float KistenRadius { get; init; }
    public float BruchAbstand { get; init; }
    /// <summary>So lange leuchtet ein verdeckter Bruch nach einem Schallring.</summary>
    public float EcholotZeigt { get; init; }
    public float EcholotSicht { get; init; }
    public int PunkteBruch { get; init; }
    public int PunkteGegner { get; init; }
    public int PunkteNetz { get; init; }
    public int PunkteAnker { get; init; }
    public int PunkteKiste { get; init; }
    public int PunkteBalken { get; init; }

    public static Werte Lesen(string json) => Daten.Lesen<Werte>(json);
}

/// <summary>Etwas, das an einer Stelle des Kabels vorkommt: „bei Meter 120 ein Bruch, bei 135 eine Krabbe“.</summary>
public sealed record Vorkommen
{
    public float Meter { get; init; }
    /// <summary><c>bruch</c>, <c>krabbe</c>, <c>qualle</c>, <c>mine</c>, <c>kiste</c>, <c>netz</c>, <c>anker</c> (kommt, sobald der Meter ins Bild rueckt), <c>tang</c> (dichter Bueschel ohne Bruch) oder <c>hinweis</c>.</summary>
    public string Art { get; init; } = "";
    /// <summary>Hoehe ueber dem Kabel (Qualle, Mine, Kiste, Mitte eines Netzes).</summary>
    public float Hoehe { get; init; }
    /// <summary>Nur Bruch: liegt unter dichtem Tang, erst das Echolot laesst ihn leuchten.</summary>
    public bool Verdeckt { get; init; }
    /// <summary>Nur Krabbe: gepanzert, erst eine Magnetmine vertreibt sie.</summary>
    public bool Panzer { get; init; }
    /// <summary>Nur Anker: welche Kettenglieder gelb und schwach sind, vom Anker aus gezaehlt (0 bis <see cref="Anker.OberstesGlied"/>).</summary>
    public int[] Glieder { get; init; } = [];
    /// <summary>Schluessel des Textes (Hinweis).</summary>
    public string Text { get; init; } = "";
}

/// <summary>Eine Mission (ein Abschnitt der Reise, am Tag oder bei Nacht) als Liste aus dem Paket (<c>abschnitte/01_riff.json</c>). Jede Datei dort steht auf der Starttafel.</summary>
public sealed record Abschnitt
{
    public int Nummer { get; init; }
    public string Name { get; init; } = "";
    /// <summary><c>tag</c> oder <c>nacht</c> (dunkel, mit Scheinwerfer).</summary>
    public string Licht { get; init; } = "tag";
    /// <summary>Schluessel des Textes „Schon gewusst?“ nach dem Schaffen.</summary>
    public string Wissen { get; init; } = "wissen";
    /// <summary>Kennung des Erfolgs fuer das Schaffen (muss in <c>arkade.json</c> stehen) oder leer.</summary>
    public string Erfolg { get; init; } = "";
    /// <summary>Der Knall einer Mine trifft alles in der Naehe und zuendet Nachbarminen (ab „Wrackfeld“); sonst nur einen am Ziel.</summary>
    public bool Kettenknall { get; init; }
    /// <summary>Laenge des Kabels: dort ist das Signal am Ziel.</summary>
    public float Laenge { get; init; }
    public float TempoRuhig { get; init; }
    public float TempoNormal { get; init; }
    /// <summary>Wellen des Kabels: Hoehe und Laenge der grossen und der kleinen Welle.</summary>
    public float[] Wellen { get; init; } = [];
    public IReadOnlyList<Vorkommen> Vorkommen { get; init; } = [];
    public Kulissenplan Kulisse { get; init; } = new();

    public static readonly IReadOnlySet<string> Arten = new HashSet<string>(StringComparer.Ordinal) { "bruch", "krabbe", "qualle", "mine", "kiste", "netz", "anker", "tang", "hinweis" };

    public bool Nacht => Licht == "nacht";

    /// <summary>Hoehe des Kabels an einem Meter.</summary>
    public float KabelHoehe(float meter) =>
        (Wellen[0] * MathF.Sin(meter * MathF.Tau / Wellen[1])) + (Wellen[2] * MathF.Sin((meter * MathF.Tau / Wellen[3]) + 1.3f));

    /// <summary>Liest und prueft: ein fehlerhaftes Paket ist ein klarer Fehler, nie ein halber Abschnitt.</summary>
    public static Abschnitt Lesen(string json)
    {
        var a = Daten.Lesen<Abschnitt>(json);
        if (a.Laenge <= 0 || a.TempoRuhig <= 0 || a.TempoNormal <= 0 || a.Wellen.Length != 4 || a.Wellen[1] <= 0 || a.Wellen[3] <= 0)
        {
            throw new InvalidDataException("Abschnitt: Laenge, Tempo oder Wellen fehlen");
        }
        if (a.Licht is not ("tag" or "nacht"))
        {
            throw new InvalidDataException($"Abschnitt: unbekanntes Licht „{a.Licht}“");
        }
        foreach (var v in a.Vorkommen)
        {
            if (!Arten.Contains(v.Art) || v.Meter < 0 || v.Meter > a.Laenge)
            {
                throw new InvalidDataException($"Abschnitt: unbekannte Art „{v.Art}“ oder Meter {v.Meter} ausserhalb");
            }
            if (v.Art == "anker" ? v.Glieder.Length == 0 || v.Glieder.Distinct().Count() != v.Glieder.Length || v.Glieder.Any(g => g is < 0 or > Anker.OberstesGlied) : v.Glieder.Length > 0)
            {
                throw new InvalidDataException($"Abschnitt: gelbe Glieder bei Meter {v.Meter} passen nicht (nur beim Anker, jedes einmal, 0 bis {Anker.OberstesGlied})");
            }
        }
        return a;
    }
}

/// <summary>Was nur Kulisse ist: Dichte je 100 Meter und feste Stuecke.</summary>
public sealed record Kulissenplan
{
    public int Zufall { get; init; } = 1;
    /// <summary>Farben von Wasser und Sand; ohne Angabe die des Riffs.</summary>
    public string Wasser { get; init; } = "";
    public string Sand { get; init; } = "#e0d6a4";
    public IReadOnlyDictionary<string, float> Dichte { get; init; } = new Dictionary<string, float>();
    public IReadOnlyList<Stueck> Stuecke { get; init; } = [];
}

/// <summary>Festes Kulissenstueck (Container, Fass, Wrack) mit Ort, Drehung in Grad und Farbe.</summary>
public sealed record Stueck
{
    public string Modell { get; init; } = "";
    public float Meter { get; init; }
    public float Tiefe { get; init; }
    public float Drehung { get; init; }
    /// <summary>Steht auf dem vorigen Stueck der Liste statt auf dem Boden.</summary>
    public bool Darauf { get; init; }
    /// <summary>Hoeher oder tiefer als sein Untergrund und zur Seite gekippt, in Metern und Grad.</summary>
    public float Hoehe { get; init; }
    public float Kippen { get; init; }
    public string Farbe { get; init; } = "#ffffff";
}

internal static class Daten
{
    private static readonly JsonSerializerOptions Wie = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
    };

    public static T Lesen<T>(string json) => JsonSerializer.Deserialize<T>(json, Wie) ?? throw new InvalidDataException(typeof(T).Name + " ist leer");
}
