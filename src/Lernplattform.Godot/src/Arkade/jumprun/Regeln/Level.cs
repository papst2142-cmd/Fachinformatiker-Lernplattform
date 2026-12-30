using System.Text.Json;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Ein Level aus dem Paket. Maße in Metern, x nach rechts, y nach oben.</summary>
public sealed record Level
{
    public required string Name { get; init; }

    /// <summary>Orte von links nach rechts: jeder hat sein eigenes Aussehen und seinen eigenen Zweck.</summary>
    public IReadOnlyList<Ort> Orte { get; init; } = [];
    public required float StartX { get; init; }
    public required float StartY { get; init; }

    /// <summary>Unter dieser Hoehe ist man abgestuerzt.</summary>
    public required float Abgrund { get; init; }

    /// <summary>Fester Boden von <c>Von</c> bis <c>Bis</c>, Oberkante <c>Y</c>, nach unten offen.</summary>
    public required IReadOnlyList<Boden> Boeden { get; init; }

    /// <summary>Schwebende Platten: von unten durchspringbar, von oben fest.</summary>
    public IReadOnlyList<Platte> Platten { get; init; } = [];

    /// <summary>Feste Kisten von je einem Meter, <c>X</c>/<c>Y</c> = linke untere Ecke.</summary>
    public IReadOnlyList<Kisten> Kisten { get; init; } = [];

    /// <summary>Feste Hindernisse, die im Weg stehen; Tore, morsche Waende und morsche Boeden lassen sich oeffnen.</summary>
    public IReadOnlyList<Sperre> Sperren { get; init; } = [];

    /// <summary>Bewegliche Plattformen: von unten durchspringbar, von oben fest, wer darauf steht, faehrt mit.</summary>
    public IReadOnlyList<Bahn> Bahnen { get; init; } = [];

    /// <summary>Foerderbaender auf dem Boden.</summary>
    public IReadOnlyList<Band> Baender { get; init; } = [];
    public IReadOnlyList<Presse> Pressen { get; init; } = [];

    public IReadOnlyList<Luefter> Luefter { get; init; } = [];
    public IReadOnlyList<Wind> Winde { get; init; } = [];

    /// <summary>Dampf aus undichten Rohren.</summary>
    public IReadOnlyList<Dampf> Daempfe { get; init; } = [];

    /// <summary>Hier ruft NULL ueber sein Stoersignal: Ping faellt aus.</summary>
    public IReadOnlyList<Stoerung> Stoerungen { get; init; } = [];
    public IReadOnlyList<GegnerAngabe> Gegner { get; init; } = [];
    public IReadOnlyList<Ding> Dinge { get; init; } = [];
    public IReadOnlyList<Zellen> Zellen { get; init; } = [];
    public IReadOnlyList<Spruch> Sprueche { get; init; } = [];
    public IReadOnlyList<Schild> Schilder { get; init; } = [];

    /// <summary>Waffen, die man schon mitbringt (Nummern aus <c>werte.json</c>).</summary>
    public IReadOnlyList<int> Waffen { get; init; } = [];

    /// <summary>Ping ist von Anfang an dabei.</summary>
    public bool Ping { get; init; }

    /// <summary>Welt 2: Pflanzen haben die Station ueberwuchert (nur Bild).</summary>
    public bool Bewuchs { get; init; }

    /// <summary>Grundlicht: leer = Station, <c>reaktor</c> = dunkler und roetlich, <c>erinnerung</c> = von Anfang an alles hell und warm, <c>dunkel</c> = Notbetrieb der Leitwarte (nur Bild).</summary>
    public string Stimmung { get; init; } = "";

    /// <summary>So stark zieht es die Figur nach unten, 1 = wie in der Station; auf der Huelle weniger: gleicher Absprung, hoeher, weiter und langsamer.</summary>
    public float Schwere { get; init; } = 1;

    /// <summary>Solarstuerme, die in Lichtbahnen ueber das Feld ziehen.</summary>
    public IReadOnlyList<Sturm> Stuerme { get; init; } = [];
    public IReadOnlyList<Meteor> Meteore { get; init; } = [];

    /// <summary>Bloecke, die bei jedem Absprung zwischen 1 (traegt) und 0 (durchlaessig) wechseln.</summary>
    public IReadOnlyList<Bit> Bits { get; init; } = [];

    /// <summary>So viele Sekunden spaeter macht die rote Kopie alles nach, 0 = keine.</summary>
    public float Kopie { get; init; }

    /// <summary>Bodenschalter fuer Figur und Kopie.</summary>
    public IReadOnlyList<Knopf> Knoepfe { get; init; } = [];

    /// <summary>Platten, die Pings Schild faerben: damit kommt man durch die Feuertore derselben Farbe.</summary>
    public IReadOnlyList<Farbplatte> Farben { get; init; } = [];

    /// <summary>Hier zieht die Schwerkraft nach oben.</summary>
    public IReadOnlyList<Umkehr> Umkehrungen { get; init; } = [];

    /// <summary>Flure, die immer wieder von vorn beginnen, bis man die Blume gefunden hat.</summary>
    public IReadOnlyList<Schleife> Schleifen { get; init; } = [];

    /// <summary>Bonuslevel: diese Zeit (s) gilt es zu schlagen; 0 = keine.</summary>
    public float Zielzeit { get; init; }

    /// <summary>Hier kann die Figur schon rutschen und stampfen.</summary>
    public bool Rutschen { get; init; }
    public bool Stampfen { get; init; }

    public static Level Lesen(string json) => JsonSerializer.Deserialize<Level>(json, Json.Art) ?? throw new FormatException("Level ist leer");
}

/// <param name="Art">Welches Aussehen <c>Station</c> dafuer baut, z. B. <c>schleuse</c>, <c>gang</c>, <c>halle</c>, <c>kran</c>.</param>
/// <param name="Boden">Fußhoehe der Rueckwand.</param>
/// <param name="Decke">Unterkante der Decke, 0 = keine zu sehen. Nur Bild: sie liegt immer hoeher, als man springen kann.</param>
public sealed record Ort(string Art, float Von, float Bis, float Boden = 0, float Decke = 0);

public sealed record Boden(float Von, float Bis, float Y);

/// <param name="Art">Nur Bild: leer = Schwebeplatte, <c>solar</c> = Solartafel, <c>dach</c> = Schutzdach.</param>
public sealed record Platte(float X, float Y, float Breite, string Art = "");

/// <summary>Faehrt zwischen (X, Y) und (X + Dx, Y + Dy) hin und her und wartet an jedem Ende; Y = Oberkante, X = Mitte.</summary>
/// <param name="Nach">
/// Leer = faehrt immer; <c>auf</c> = faehrt los, sobald die Figur darauf steht, und steht nach einem Absturz wieder am Anfang; sonst faehrt sie nach
/// diesem Ereignis (z. B. <c>pult2</c>) einmal hinueber und bleibt dort.
/// </param>
/// <param name="Art">
/// <c>platte</c>, <c>container</c> (haengt am Kran), <c>wagen</c> (faehrt gleichmaessig auf Schienen) oder <c>paket</c>: laeuft gleichmaessig nur in eine
/// Richtung und beginnt dann wieder vorn.
/// </param>
/// <param name="Zerfaellt">So lange (s) traegt es noch, nachdem die Figur darauf steht; danach fehlt es <see cref="Weg0"/> Sekunden. 0 = traegt immer.</param>
public sealed record Bahn(float X, float Y, float Breite, float Dx, float Dy, float Dauer, float Pause = 0.8f, float Start = 0, string Nach = "", string Art = "platte", float Zerfaellt = 0)
{
    /// <summary>So lange (s) ist ein zerfallenes Paket weg.</summary>
    public const float Weg0 = 2.5f;

    /// <summary>Wie weit sie nach <paramref name="zeit"/> Sekunden ist, 0 bis 1.</summary>
    public float Weg(float zeit)
    {
        var t = zeit + Start;
        if (Art == "paket")
        {
            return t % Dauer / Dauer;
        }
        if (Art == "wagen")
        {
            // eine Sekunde Anfahren und Bremsen, dazwischen gleiches Tempo
            t = Math.Clamp(t, 0, Dauer);
            var ende = Dauer - 1;
            return (t < 1 ? t * t / 2 : t > ende ? ende - ((Dauer - t) * (Dauer - t) / 2) : t - 0.5f) / ende;
        }
        if (Nach.Length == 0)
        {
            t = (t % (2 * (Dauer + Pause))) - Pause;
            t = t > Dauer + Pause ? (2 * Dauer) + Pause - t : t;
        }
        t = Math.Clamp(t / Dauer, 0, 1);
        return t * t * (3 - (2 * t));
    }
}

/// <param name="Tempo">Meter je Sekunde, nach rechts positiv.</param>
public sealed record Band(float Von, float Bis, float Y, float Tempo);

/// <summary>Presse, die von <c>Y + Hoch</c> bis auf <c>Y</c> herunterfaehrt; sie ruettelt, bevor sie kommt.</summary>
/// <param name="Takt">Sekunden von einem Schlag zum naechsten.</param>
public sealed record Presse(float Von, float Bis, float Y, float Hoch, float Takt, float Start = 0)
{
    public const float Warnung = 0.6f, Fallen = 0.12f, Liegen = 0.5f, Heben = 0.7f;

    private float Phase(float zeit) => (zeit + Start) % Takt;

    public bool Warnt(float zeit) => Phase(zeit) > Takt - Warnung;

    /// <summary>Unterkante des Stempels.</summary>
    public float Unterkante(float zeit)
    {
        var t = Phase(zeit);
        return Y + (Hoch * (t < Fallen ? 1 - (t / Fallen) : t < Fallen + Liegen ? 0 : Math.Min(1, (t - Fallen - Liegen) / Heben)));
    }
}

public sealed record Kisten(float X, float Y, int Breit, int Hoch);

/// <summary>Seitenwind in einem Kasten: schiebt in der Luft voll, am Boden halb, und wer flach rutscht, den trifft er kaum.</summary>
/// <param name="Tempo">Meter je Sekunde, nach rechts positiv.</param>
/// <param name="Takt">Sekunden von einem Stoß zum naechsten, 0 = weht immer.</param>
/// <param name="An">So lange weht er je Takt.</param>
public sealed record Wind(float Von, float Bis, float Unten, float Oben, float Tempo, float Takt = 0, float An = 0, float Start = 0)
{
    /// <summary>So lange (s) schwillt ein Stoß an und ab: man sieht und hoert ihn kommen.</summary>
    public const float Anlauf = 0.5f;

    /// <summary>0 = still, 1 = voll.</summary>
    public float Staerke(float zeit)
    {
        if (Takt <= 0)
        {
            return 1;
        }
        var t = (zeit + Start) % Takt;
        return Math.Clamp(Math.Min(t, An - t) / Anlauf, 0, 1);
    }
}

/// <summary>Dampfstrahl aus einem undichten Rohr: zischt erst, dann ist er so lange an und kostet ein Herz.</summary>
/// <param name="Y">Unterkante des Strahls.</param>
/// <param name="VonOben">Kommt von oben statt aus dem Boden (nur Bild).</param>
public sealed record Dampf(float X, float Y, float Hoehe, float Takt, float An, float Start = 0, bool VonOben = false)
{
    public const float Halb = 0.4f, Warnung = 0.7f;

    private float Phase(float zeit) => (zeit + Start) % Takt;

    public bool Heiss(float zeit) => Phase(zeit) < An;

    public bool Warnt(float zeit) => Phase(zeit) > Takt - Warnung;
}

/// <param name="Endet">Nach diesem Ereignis (z. B. <c>pult2</c>) ist es fuer immer vorbei, leer = nie.</param>
public sealed record Stoerung(float Von, float Bis, string Endet = "");

/// <param name="Takt">Sekunden von einem Einschalten zum naechsten, 0 = laeuft immer.</param>
/// <param name="An">So lange traegt er je Takt.</param>
/// <param name="Art">Nur Bild: leer = Luefter, <c>funk</c> = Funkstrahl.</param>
public sealed record Luefter(float X, float Y, float Hoehe, float Halb, float Tempo, float Takt = 0, float An = 0, float Start = 0, string Art = "")
{
    /// <summary>So lange (s) flimmert es, bevor er angeht oder ausgeht.</summary>
    public const float Warnung = 0.6f;

    private float Phase(float zeit) => (zeit + Start) % Takt;

    public bool Laeuft(float zeit) => Takt <= 0 || Phase(zeit) < An;

    /// <summary>Gleich geht er an oder aus.</summary>
    public bool Warnt(float zeit) => Takt > 0 && (Phase(zeit) > Takt - Warnung || (Phase(zeit) < An && Phase(zeit) > An - Warnung));
}

/// <summary>Sonnensturm: je Takt zieht eine Lichtbahn von <paramref name="Von"/> nach <paramref name="Bis"/>. Unter einer Platte ist Schatten.</summary>
/// <param name="Unten">So tief reicht das Licht (Boden).</param>
/// <param name="Breite">Breite der Lichtbahn.</param>
/// <param name="Tempo">Meter je Sekunde; <paramref name="Takt"/> ist lang genug, dass sie ganz hinuebergezogen ist.</param>
public sealed record Sturm(float Von, float Bis, float Unten, float Breite, float Tempo, float Takt, float Start = 0)
{
    /// <summary>So lange (s) glimmt der Rand des Feldes, bevor die Bahn kommt.</summary>
    public const float Warnung = 1.2f;

    private float Phase(float zeit) => (zeit + Start) % Takt;

    public bool Warnt(float zeit) => Phase(zeit) > Takt - Warnung;

    /// <summary>Linker und rechter Rand der Lichtbahn, null = gerade keine.</summary>
    public (float L, float R)? Bahn(float zeit)
    {
        var r = Von + (Phase(zeit) * Tempo);
        return r - Breite >= Bis ? null : (Math.Max(Von, r - Breite), Math.Min(Bis, r));
    }
}

/// <summary>Meteor, der im Takt immer an derselben Stelle einschlaegt; ein roter Kreis zeigt sie vorher.</summary>
/// <param name="Y">Hier schlaegt er auf: Boden oder Oberkante eines Dachs. Wer darunter steht, den trifft er nicht.</param>
public sealed record Meteor(float X, float Y, float Takt, float Start = 0)
{
    public const float Warnung = 1.4f, Radius = 1.2f, Hoch = 1.6f;

    private float Phase(float zeit) => (zeit + Start) % Takt;

    /// <summary>0 = kein Kreis, sonst wie nah der Einschlag ist (bis 1).</summary>
    public float Naht(float zeit) => Math.Max(0, 1 - ((Takt - Phase(zeit)) / Warnung));

    public bool Schlaegt(float zeit, float davor) => davor > 0 && Phase(zeit) < Phase(davor);
}

/// <param name="X">Mitte.</param>
/// <param name="Y">Oberkante.</param>
/// <param name="Eins">Traegt am Anfang.</param>
public sealed record Bit(float X, float Y, bool Eins, float Breite = 2.2f);

/// <summary>Bodenschalter: sind alle einer Gruppe zugleich gedrueckt, geht das Tor <c>schleuse</c> derselben Gruppe auf und bleibt offen.</summary>
public sealed record Knopf(float X, float Y, string Gruppe)
{
    public const float Halb = 0.95f;
}

/// <param name="Farbe"><c>blau</c>, <c>gruen</c> oder <c>gelb</c>.</param>
public sealed record Farbplatte(float X, float Y, string Farbe)
{
    public const float Halb = 0.9f;
}

public sealed record Umkehr(float Von, float Bis);

/// <summary>Wer <paramref name="Bis"/> erreicht, ist wieder bei <paramref name="Von"/>, solange <paramref name="Endet"/> nicht geschehen ist.</summary>
/// <param name="Endet">Ereignis, z. B. <c>blume1</c>.</param>
public sealed record Schleife(float Von, float Bis, string Endet);

/// <param name="Art">
/// <c>balken</c> bleibt immer; <c>tor</c> geht auf, wenn alle Sicherungen seiner <paramref name="Gruppe"/> aus sind; <c>wand</c> bricht nur durch eine
/// Waffe mit <see cref="Waffe.Bricht"/>; <c>boden</c> bricht nur durch Stampfen; <c>schott</c> geht nach dem Ereignis auf, das <paramref name="Gruppe"/> nennt
/// (z. B. <c>pult1</c> oder <c>riese</c>); <c>schleuse</c> geht auf, wenn alle Knoepfe der <paramref name="Gruppe"/> gedrueckt sind; <c>feuer</c> laesst nur
/// durch, wessen Schild die Farbe <paramref name="Gruppe"/> hat; <c>decke</c> bleibt immer, an ihr laeuft man in einer Umkehrung.
/// </param>
public sealed record Sperre(string Art, float Von, float Bis, float Unten, float Oben, string Gruppe = "");

/// <param name="Art">
/// <c>krabbler</c>, <c>auge</c>, <c>mine</c> oder <c>sicherung</c> (die letzten beiden stehen fest bei <paramref name="Von"/>), dazu <c>riese</c>, der
/// Riesenkrabbler: <paramref name="Von"/> und <paramref name="Bis"/> sind die Waende, gegen die er rennt, und <c>riesenauge</c>, das zwischen ihnen schwebt;
/// <c>koloss</c>, der Wachkoloss, und <c>null</c>, dessen Mitte bei <paramref name="Y"/> ueber der Mitte des Kernraums haengt; <c>haftlaeufer</c>, der auf der
/// Platte mit der Oberkante <paramref name="Y"/> und unter ihr laeuft; <c>greifer</c>, der große Greifarm der Werft ueber dem Boden <paramref name="Y"/>.
/// </param>
/// <param name="Schiesst">false = noch ohne Strom in den Kanonen.</param>
/// <param name="Hoch">Krabbler schießt in Kopfhoehe: darunter durchrutschen.</param>
/// <param name="Jagt">Krabbler wartet am Ende seiner Strecke und laeuft auf die Figur zu, sobald er sie sieht (auch in eine Mine).</param>
/// <param name="AufPing">Auge zielt auf Ping statt auf die Figur; trifft es ihn, sind seine Ladungen weg.</param>
/// <param name="Gruppe">Welches Tor diese Sicherung haelt.</param>
/// <param name="Leben">So viel haelt diese Sicherung aus, 0 = wie jede andere.</param>
/// <param name="Weg">Nur Sicherungen von NULL: leer = abschießen, <c>ziehen</c> = hingehen und beruehren, <c>stampfen</c> = der Stampfer bricht ihre Haube.</param>
/// <param name="Salve">So viele Schuesse gibt er nach einer Ankuendigung kurz hintereinander ab.</param>
public sealed record GegnerAngabe(string Art, float Von, float Bis, float Y, bool Schiesst = true, bool Hoch = false, bool Jagt = false, string Gruppe = "", int Salve = 1, bool AufPing = false, int Leben = 0, string Weg = "");

/// <param name="Art"><c>pult</c>, <c>schalter</c> (Ziel), <c>ping</c>, <c>waffe</c>, <c>karte</c> (Geschichts-Tablet), <c>wissen</c> (Wissens-Tablet), <c>truhe</c>, <c>blume</c> (beendet eine Schleife).</param>
/// <param name="Nr">Welche Waffe hier liegt.</param>
/// <param name="Text">Nur Tablets: der Text darauf, kommt aus <see cref="Texte"/>; geht beim Aufheben auf und ist spaeter im Einsatzbuch nachzulesen.</param>
/// <param name="Titel">Nur Wissens-Tablets: die Ueberschrift.</param>
public sealed record Ding(string Art, float X, float Y, int Nr = 0, string Text = "", string Titel = "");

public sealed record Zellen(float X, float Y, int Anzahl, float Dx = 1, float Dy = 0);

/// <param name="Tasten">Aufgaben aus <c>ArkadeBelegung</c>, deren Tasten daneben stehen.</param>
public sealed record SchildZeile(string Text, string[]? Tasten = null, string Klein = "");

/// <summary>Tafel im Hintergrund mit Hinweisen zur Steuerung; <c>Y</c> = Boden, auf dem sie steht.</summary>
/// <param name="Nach">Der Bildschirm bleibt dunkel, bis das naechste Ding dieser Art (z. B. <c>karte</c>) eingesammelt ist.</param>
public sealed record Schild(float X, float Y, SchildZeile[] Zeilen, float Breite = 4.6f, string Nach = "");

/// <summary>Ein kurzer Satz, der beim Vorbeilaufen (<c>X</c>) oder nach einem Ereignis (<c>Nach</c>, z. B. <c>pult1</c>) kommt.</summary>
/// <param name="Holo">Hier (x) steht der Sprecher so lange als Hologramm; null = nur Text.</param>
/// <param name="Wer">Kommt wie <paramref name="Text"/> aus <see cref="Texte"/>, die Level-Datei nennt nur Zeitpunkt und Dauer.</param>
public sealed record Spruch(string Wer, string Text, float Dauer, float? X = null, string Nach = "", float? Holo = null);
