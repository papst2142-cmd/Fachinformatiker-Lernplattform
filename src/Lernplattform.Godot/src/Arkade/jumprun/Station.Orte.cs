using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Aussehen der Orte: je Art eine eigene Einrichtung hinter dem Weg (Nico 24.12.2026: Orte wie in einem echten Spiel statt ueberall dieselbe Wand).
/// Alles davon ist fest und landet in denselben Netzen; ein Ort kostet keinen Zeichenaufruf. Der Weg selbst liegt zwischen z = -2 und 2.
/// </summary>
internal sealed partial class Station
{
    /// <summary>Schichten ohne Textur (siehe Shader <c>station</c>): Lampe, die nur mit Strom brennt, und Notlicht, das nur ohne brennt.</summary>
    private const int Lampe = -3, Notlicht = -4;

    /// <summary>Abstand der Lampen in einem Ort; der Shader rechnet die Lichtflecken mit derselben Zahl.</summary>
    private const float Lampenabstand = 8;

    /// <summary>So weit geht die Station an beiden Enden ueber das Level hinaus.</summary>
    private const float Ueberstand = 20;

    private readonly IReadOnlyList<Ort> _orte = [];
    private readonly IReadOnlyList<Boden> _boeden = [];
    private Color _ton = Colors.White;
    private float _lampe = Netzsammler.OhneLampe;

    /// <summary>Fußboden des Ortes: darueber wird die Rueckwand nach unten hin dunkler.</summary>
    private float _grund;

    /// <summary>So klar ist die Luft hier: 1 = klar, darunter versinkt alles weiter hinten im Nebel (Alpha der Eckenfarbe, Shader <c>station</c>).</summary>
    private float _klar = 1;
    private readonly bool _bewuchs;

    private static readonly Color Dunkel = new("1d2436"), Stahl = new("5a6684"), Hell = new("aab6d2"), Gelb = new("d8a21e"), Rot = new("a8433a"), Gruen = new("3f8f6c"), Blau = new("3c6bb0"), Rost = new("a4683a");
    private static readonly Color[] Bunt = [Blau, Rost, new("7d8794"), Gruen, Rot, Gelb];

    /// <summary>Grundton von Waenden und Boden und Hoehe der Lampenreihe ueber dem Boden (0 = keine).</summary>
    private static (Color Ton, float Lampen) Stimmung(string art) => art switch
    {
        "schleuse" => (new("a9b7c9"), 4.6f),
        "gang" => (new("8794b4"), 4.4f),
        "halle" => (new("8b9fcb"), 9),
        "schacht" => (new("76b3ac"), 6),
        "kran" => (new("b3ab9c"), 0),
        "kanzel" => (new("a79fdc"), 5.6f),
        "lager" => (new("c3a886"), 5),
        "werkstatt" => (new("d2b795"), 3.6f),
        "band" => (new("a9ae90"), 5.4f),
        "verlade" => (new("9aa0b4"), 9),
        "glashaus" => (new("a8c4a4"), 6.4f),
        "beete" => (new("b9b2c6"), 3.6f),
        "wurzel" => (new("a08f78"), 5),
        "tank" => (new("86aab8"), 7),
        "nebel" => (new("6b9079"), 6.6f),
        "roehre" => (new("7d99a6"), 7.4f),
        "kuppel" => (new("a9c0a0"), 9),
        "reaktorgang" => (new("a08a92"), 4.6f),
        "meiler" => (new("8f7f90"), 9),
        "stollen" => (new("9a7f6c"), 5),
        "kuehl" => (new("86a4bc"), 7),
        "torhalle" => (new("94828a"), 9),
        "kern" => (new("8a7a90"), 10.5f),
        "kantine" => (new("d9c6a4"), 6),
        "zimmer_falk" or "zimmer_tarek" or "zimmer_mira" or "zimmer_n" => (new("c9c2b6"), 6.4f),
        "kapseln" => (new("a3aec4"), 10),
        "leitstand" => (new("9c9ccf"), 5.6f),
        "aufzugschacht" => (new("b9a46a"), 5),
        "kabelschacht" => (new("7fa39a"), 4.5f),
        "sortieranlage" => (new("c9a06a"), 5.4f),
        "wurzelgrund" => (new("a8865e"), 2.7f),
        "bewaesserung" => (new("6fa2c0"), 7),
        "samenspeicher" => (new("c8d8e8"), 6),
        "leitwarte" => (new("3a4258"), 0),
        "rechenkern" => (new("8c98b0"), 4),
        "a_arm" => (new("a8b0c4"), 0),
        "a_solar" => (new("9fb4d8"), 0),
        "a_antenne" => (new("b4b8c4"), 0),
        "a_kapsel" => (new("b9c4d6"), 0),
        "a_bahn" => (new("b0a890"), 0),
        "a_meteor" => (new("a09aa8"), 0),
        "a_schleuse" or "a_spazier" => (new("bac6da"), 0),
        "k_bits" => (new("56689a"), 0),
        "k_kopie" => (new("7a62a4"), 0),
        "k_strom" => (new("4a7a9c"), 0),
        "k_mauer" => (new("9a6250"), 0),
        "k_kopf" => (new("8a9ab8"), 0),
        "k_schleife" => (new("a89a80"), 0),
        "k_start" => (new("d2b795"), 3.6f),
        _ => throw new FormatException("Unbekannter Ort: " + art),
    };

    /// <summary>So weit steht die Kamera weg: in großen Raeumen weiter, damit man sie sieht.</summary>
    public float Abstand(float x) => OrtBei(x).Art switch { "halle" or "kran" or "verlade" or "tank" or "kuppel" or "meiler" or "torhalle" or "kern" or "kapseln" => 30.5f, var art when Aussen(art) => 30.5f, _ => 27 };

    private Ort OrtBei(float x) => _orte.FirstOrDefault(o => x < o.Bis) ?? _orte[^1];

    /// <summary>Ab hier gelten Ton und Lampen des Ortes bei x.</summary>
    private Ort Unter(float x)
    {
        var o = OrtBei(x);
        (_ton, var lampen) = Stimmung(o.Art);
        _lampe = lampen > 0 ? o.Boden + lampen : Aussen(o.Art) || o.Art == "kran" ? Netzsammler.ImFreien : Netzsammler.OhneLampe;
        _grund = o.Boden;
        _klar = o.Art switch { "nebel" => 0.12f, "tank" or "kuppel" => 0.72f, "glashaus" => 0.8f, _ => 1 };
        return o;
    }

    /// <summary>Gleich breite Felder von etwa <paramref name="etwa"/> Metern: Mitte und Breite.</summary>
    private static IEnumerable<(float X, float Breit, int Nr)> Felder(float von, float bis, float etwa = 4)
    {
        var n = Math.Max(1, (int)MathF.Round((bis - von) / etwa));
        var b = (bis - von) / n;
        return Enumerable.Range(0, n).Select(i => (von + ((i + 0.5f) * b), b, i));
    }

    /// <summary>Immer dieselbe Zahl zwischen 0 und 1 zu einer Stelle, damit ein Ort bei jedem Start gleich aussieht.</summary>
    private static float Wuerfel(float a, float b = 0) => MathF.Abs(MathF.Sin((a * 12.9f) + (b * 78.2f)) * 43.7f) % 1;

    // ---------- Weg ----------

    private void Deck(Boden b, IReadOnlyList<Luefter> luefter)
    {
        foreach (var (x, breit, _) in Felder(b.Von, b.Bis))
        {
            var o = Unter(x);
            Teil("Platform_Squares", x, b.Y, 0, breite: breit / 4);
            for (var y = 1; y <= 4; y++)
            {
                // nach unten hin dunkler: der Schnitt durch den Boden tritt zurueck
                Teil("ShortWall_DarkMetal2_Straight", x, b.Y - (y * 2), 4, 90, breite: breit / 4, ton: _ton.Darkened(0.12f * y));
            }
            if (o.Art != "kran")
            {
                Teil("Platform_DarkPlates", x, b.Y - 0.03f, -4, breite: breit / 4);
            }
        }
        // jede Stirnseite im Licht des Ortes, in dem sie steht
        Unter(b.Von + 0.1f);
        Quader(new(b.Von, b.Y - 8, -2), new(b.Von + 0.02f, b.Y - 0.01f, 2), new("232c42"));
        Unter(b.Bis - 0.1f);
        Quader(new(b.Bis - 0.02f, b.Y - 8, -2), new(b.Bis, b.Y - 0.01f, 2), new("232c42"));
        Schnitt(b);
        Leiste(new(b.Von, b.Y - 0.13f, 1.98f), new(b.Bis, b.Y - 0.01f, 2.06f));
    }

    /// <summary>Rahmen zwischen zwei Orten: Pfosten und Sturz hinter dem Weg, damit man durch eine Tuer in den naechsten Raum kommt.</summary>
    private void Durchgang(Ort links, Ort rechts)
    {
        if (Aussen(links.Art) && Aussen(rechts.Art))
        {
            // draussen gibt es keine Tueren
            return;
        }
        var x = rechts.Von;
        Unter(x + 0.1f);
        var unten = Math.Min(links.Boden, rechts.Boden) - 1;
        var oben = Math.Max(links.Boden, rechts.Boden) + 5.2f;
        var weit = links.Art == "kran" || rechts.Art == "kran" ? -5.4f : -13.2f;
        Quader(new(x - 0.45f, oben, weit), new(x + 0.45f, oben + 11, -2.1f), Stahl.Darkened(0.35f));
        Quader(new(x - 0.45f, unten, weit), new(x + 0.45f, oben, -4.6f), Stahl.Darkened(0.45f));
        Quader(new(x - 0.6f, unten, -4.7f), new(x + 0.6f, oben + 0.3f, -4.3f), Stahl);
        Quader(new(x - 0.6f, oben - 0.1f, -4.5f), new(x + 0.6f, oben + 0.5f, -2.05f), Stahl);
        Leiste(new(x - 0.62f, oben + 0.1f, -2.06f), new(x + 0.62f, oben + 0.24f, -2));
        Leiste(new(x - 0.1f, unten + 1.3f, -4.31f), new(x + 0.1f, oben - 0.3f, -4.25f));
    }

    // ---------- Orte ----------

    private void Einrichten(Ort o, int nr)
    {
        Unter((o.Von + o.Bis) / 2);
        // die aeussersten Orte gehen ueber den Rand des Bildes hinaus weiter
        var (von, bis) = (nr == 0 ? o.Von - Ueberstand : o.Von, nr == _orte.Count - 1 ? o.Bis + Ueberstand : o.Bis);
        switch (o.Art)
        {
            case "schleuse":
                Schleuse(o, von, bis, nr == 0);
                break;
            case "gang":
                Gang(o, von, bis);
                break;
            case "halle":
                Halle(o, von, bis);
                break;
            case "schacht":
                Schacht(o, von, bis);
                break;
            case "kran":
                Kran(o, von, bis);
                break;
            case "kanzel":
                Kanzel(o, von, bis);
                break;
            case "lager":
                Lager(o, von, bis);
                break;
            case "werkstatt":
                Werkstatt(o, von, bis);
                break;
            case "band":
                Bandhalle(o, von, bis);
                break;
            case "verlade":
                Verladehalle(o, von, bis);
                break;
            case "glashaus":
                Glashaus(o, von, bis);
                break;
            case "beete":
                Beete(o, von, bis);
                break;
            case "wurzel":
                Wurzelkeller(o, von, bis);
                break;
            case "tank":
                Speicher(o, von, bis);
                break;
            case "nebel":
                Nebelhaus(o, von, bis);
                break;
            case "roehre":
                Windroehre(o, von, bis);
                break;
            case "kuppel":
                Kuppel(o, von, bis);
                break;
            case "reaktorgang":
                Reaktorgang(o, von, bis);
                break;
            case "meiler":
                Meilerhalle(o, von, bis);
                break;
            case "stollen":
                Stollen(o, von, bis);
                break;
            case "kuehl":
                Kuehlkreis(o, von, bis);
                break;
            case "torhalle":
                Torhalle(o, von, bis);
                break;
            case "kern":
                Kernraum(o, von, bis);
                break;
            case "kantine":
                Kantine(o, von, bis);
                break;
            case "zimmer_falk" or "zimmer_tarek" or "zimmer_mira" or "zimmer_n":
                Zimmer(o, von, bis);
                break;
            case "kapseln":
                Kapselhalle(o, von, bis);
                break;
            case "leitstand":
                Leitstand(o, von, bis);
                break;
            case "aufzugschacht" or "kabelschacht" or "sortieranlage" or "wurzelgrund" or "bewaesserung" or "samenspeicher" or "leitwarte" or "rechenkern":
                NeuerOrt(o, von, bis);
                break;
            case ['a', '_', ..]:
                AussenOrt(o, von, bis);
                break;
            case ['k', '_', ..]:
                GedankenOrt(o, von, bis);
                break;
        }
        if (o.Decke > 0)
        {
            Decke(o, von, bis);
        }
        Lampen(o, von, bis);
        if (_bewuchs && o.Art is "kanzel" or "schacht" or "halle" or "gang")
        {
            // Orte aus der ersten Welt, inzwischen zugewachsen
            foreach (var (x, _, feld) in Felder(von, bis, 3))
            {
                Ranke(x, o.Boden + 8.6f, -4.4f, 1.5f + (3 * Wuerfel(x)));
                if (feld % 2 == 0)
                {
                    Farn(x + 1.2f, o.Boden, -3.6f, 1.6f + Wuerfel(x, 1));
                }
            }
        }
    }

    private void Decke(Ort o, float von, float bis)
    {
        var y = o.Boden + o.Decke;
        foreach (var (x, breit, _) in Felder(von, bis))
        {
            for (var i = 0; i < 4; i++)
            {
                Flaeche(x, y + (i * 2), 1.9f, breit, 2, _ton.Darkened(0.3f + (0.15f * i)));
            }
            // hinter der Spielebene: beim Springen kaeme der Kopf sonst in den Traeger
            Quader(new(x - 0.25f, y - 0.35f, -5), new(x + 0.25f, y, -0.9f), Stahl.Darkened(0.2f));
        }
        Quader(new(von, y, -6.5f), new(bis, y + 0.05f, 1.9f), Stahl.Darkened(0.5f));
        Quader(new(von, y, 1.88f), new(bis, y + 0.22f, 2), Stahl);
    }

    /// <summary>Lampen alle acht Meter: mit Strom weiß, ohne rotes Notlicht darunter. </summary>
    private void Lampen(Ort o, float von, float bis)
    {
        if (Stimmung(o.Art).Lampen is not (> 0 and var hoch))
        {
            return;
        }
        var y = o.Boden + hoch;
        // ohne Decke tragen sie ein durchgehender Balken oder das Rohr der Bewaesserung
        var stange = o.Decke > 0 ? o.Decke - hoch : o.Art == "nebel" ? 3 : 6;
        if (o.Decke <= 0 && o.Art != "nebel")
        {
            Quader(new(von, y + stange, -4.45f), new(bis, y + stange + 0.3f, -4.05f), Stahl.Darkened(0.3f));
        }
        for (var x = (MathF.Ceiling((von - (Lampenabstand / 2)) / Lampenabstand) * Lampenabstand) + (Lampenabstand / 2); x < bis; x += Lampenabstand)
        {
            Quader(new(x - 0.7f, y + 0.1f, -4.6f), new(x + 0.7f, y + 0.28f, -3.8f), Dunkel);
            Kasten(Lampe, Colors.White, new(x - 0.6f, y, -4.5f), new(x + 0.6f, y + 0.12f, -3.75f));
            Kasten(Notlicht, Colors.White, new(x - 0.16f, y - 0.22f, -4.3f), new(x + 0.16f, y, -3.9f));
            Quader(new(x - 0.04f, y + 0.28f, -4.3f), new(x + 0.04f, y + stange, -4.2f), Dunkel);
        }
    }

    /// <summary>Andockschleuse: runde Rippen, glatte helle Waende, ganz links das Tor zum eigenen Schiff.</summary>
    private void Schleuse(Ort o, float von, float bis, bool anfang)
    {
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            Teil("WallAstra_Straight", x, o.Boden, -4, 90, breit / 4);
            Teil("TopAstra_Straight", x, o.Boden, -4, 90, breit / 4);
            Flaeche(x, o.Boden + 5, -6, breit, 2.2f, _ton);
            if (nr % 2 == 0)
            {
                // Rippe mit abgeschraegten Ecken
                var r = x - (breit / 2);
                Quader(new(r - 0.35f, o.Boden, -5.6f), new(r + 0.35f, o.Boden + 5.4f, -4.7f), Hell);
                Schraeg(new(r, o.Boden + 6.1f, -4.7f), new(0.7f, 0.5f, 2.4f), -45, 0, Hell);
                Quader(new(r - 0.35f, o.Boden + 6.6f, -4), new(r + 0.35f, o.Boden + 7, 1.6f), Hell);
                Leiste(new(r - 0.06f, o.Boden + 0.4f, -4.7f), new(r + 0.06f, o.Boden + 5, -4.64f));
            }
        }
        Quader(new(von, o.Boden + 1, -5.05f), new(bis, o.Boden + 1.22f, -4.85f), Gelb);
        if (!anfang)
        {
            return;
        }
        // das Tor, durch das man gekommen ist: zwoelfeckiger Ring, dahinter das Schiff
        var tor = new Vector3(o.Von + 1.6f, o.Boden + 2.6f, -3.6f);
        for (var i = 0; i < 12; i++)
        {
            var w = i * 30;
            var ort = tor + new Vector3(MathF.Cos(Mathf.DegToRad(w)) * 2.6f, MathF.Sin(Mathf.DegToRad(w)) * 2.6f, 0);
            Schraeg(ort, new(0.55f, 1.45f, 0.9f), 0, w, i % 3 == 0 ? Gelb : Hell);
        }
        Quader(tor - new Vector3(2.3f, 2.3f, 0.7f), tor + new Vector3(2.3f, 2.3f, -0.5f), new("26304a"));
        Leiste(tor + new Vector3(-0.05f, -2.1f, -0.5f), tor + new Vector3(0.05f, 2.1f, -0.44f));
    }

    /// <summary>Frachtgang: enge dunkle Platten, dicke Rohre und Kabel.</summary>
    private void Gang(Ort o, float von, float bis)
    {
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            for (var i = 0; i < 4; i++)
            {
                Flaeche(x, o.Boden + (i * 1.8f), -3.4f, breit, 1.8f, _ton);
            }
            if (nr % 2 == 0)
            {
                Teil("TopCables_Straight", x, o.Boden + 0.4f, -1.4f, 90, breit / 4);
            }
            Quader(new(x - (breit / 2) - 0.2f, o.Boden, -3.4f), new(x - (breit / 2) + 0.2f, o.Boden + 7, -3), Stahl);
        }
        Rohr(von, bis, o.Boden + 5.6f, -2.9f, 0.32f, Rost);
        Rohr(von, bis, o.Boden + 6.3f, -2.8f, 0.2f, Stahl);
        Rohr(von, bis, o.Boden + 0.5f, -3, 0.24f, Gruen);
    }

    /// <summary>Große Frachthalle: die Rueckwand steht weit hinten, davor Saeulen und gestapelte Container.</summary>
    private void Halle(Ort o, float von, float bis)
    {
        Hinten(o, von, bis, true);
        foreach (var (x, _, nr) in Felder(von, bis, 8))
        {
            Saeule(x - 4, o.Boden, -7.4f, 1, 15);
            var hoch = 1 + (int)(Wuerfel(x) * 3);
            for (var i = 0; i < hoch; i++)
            {
                Fracht(x + (Wuerfel(x, i) - 0.5f), o.Boden + (i * 2.5f), -9 - (Wuerfel(x, 3) * 1.5f), 5.6f, Bunt[(nr + (i * 2)) % Bunt.Length]);
            }
        }
        // Laufsteg quer durch die Halle
        Quader(new(von, o.Boden + 8.2f, -7), new(bis, o.Boden + 8.4f, -5.6f), Stahl);
        Gelaender(von, bis, o.Boden + 8.4f, -5.7f);
    }

    /// <summary>Lueftungsschacht: Kanaele, Lamellen und große Ventilatoren.</summary>
    private void Schacht(Ort o, float von, float bis)
    {
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            for (var i = 0; i < 9; i++)
            {
                Flaeche(x, o.Boden - 1 + (i * 2), -5.6f, breit, 2, _ton);
            }
            Roehre(new(x - (breit / 2), o.Boden + 7.5f, -4.9f), 0.55f, 18, false, nr % 2 == 0 ? Hell : Gruen);
            if (nr % 2 == 1)
            {
                Ventilator(new(x, o.Boden + 8.4f, -5.3f), 1.7f, 0);
            }
            for (var l = 0; l < 5; l++)
            {
                Schraeg(new(x, o.Boden + 3 + (l * 0.36f), -5.2f), new(breit * 0.5f, 0.06f, 0.4f), 35, 0, Hell);
            }
        }
    }

    /// <summary>Kranbahn: keine Rueckwand, dahinter das All; Kranschienen, an denen Container haengen.</summary>
    private void Kran(Ort o, float von, float bis)
    {
        var y = o.Boden + 12.5f;
        foreach (var hoch in new[] { 0f, 1.6f })
        {
            Quader(new(von, y + hoch, -8.4f), new(bis, y + hoch + 0.35f, -7.8f), Gelb);
        }
        foreach (var (x, breit, nr) in Felder(von, bis, 2.5f))
        {
            Schraeg(new(x, y + 0.95f, -8.1f), new(0.16f, 2.1f, 0.16f), 0, nr % 2 == 0 ? 55 : -55, Gelb);
        }
        foreach (var (x, _, nr) in Felder(von, bis, 13))
        {
            // Pfeiler, der weit unten im Dunkeln verschwindet
            Quader(new(x - 6.9f, o.Boden - 16, -8.6f), new(x - 6.1f, y, -7.6f), Stahl);
            Leiste(new(x - 6.55f, o.Boden - 3, -7.6f), new(x - 6.45f, y - 1, -7.55f));
            // Laufkatze mit Container an zwei Seilen, jeder haengt anders tief
            var tief = o.Boden + 1.5f + (Wuerfel(x) * 5);
            Quader(new(x - 1.2f, y - 0.5f, -8.6f), new(x + 1.2f, y, -7.6f), Dunkel);
            foreach (var s in new[] { -1.8f, 1.8f })
            {
                Quader(new(x + s - 0.04f, tief + 2.4f, -8.14f), new(x + s + 0.04f, y - 0.4f, -8.06f), Dunkel);
            }
            // deutlich dunkler als der Container, auf den man springt: diese hier gehoeren zum Hintergrund
            Fracht(x, tief, -8.1f, 5.6f, Bunt[nr % Bunt.Length].Darkened(0.5f));
        }
        foreach (var b in _boeden.Where(b => b.Bis > von && b.Von < bis))
        {
            Gelaender(Math.Max(von, b.Von), Math.Min(bis, b.Bis), b.Y, -1.95f);
        }
    }

    /// <summary>Steuerkanzel: Panoramafenster mit schraegen Streben, davor Pulte.</summary>
    private void Kanzel(Ort o, float von, float bis)
    {
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            Flaeche(x, o.Boden - 1, -5.8f, breit, 2, _ton);
            Quader(new(x - (breit / 2), o.Boden + 0.9f, -5.9f), new(x + (breit / 2), o.Boden + 1.1f, -5.2f), Hell);
            Schraeg(new(x - (breit / 2), o.Boden + 4.4f, -5.6f), new(0.28f, 7, 0.4f), 0, nr % 2 == 0 ? 12 : -12, Hell);
            Teil("TopAstra_Straight", x, o.Boden + 4.4f, -3.8f, 90, breit / 4);
            Flaeche(x, o.Boden + 9.4f, -5.8f, breit, 3, _ton);
            if (nr % 2 == 1)
            {
                // Pultreihe mit Bildschirmen
                Quader(new(x - 1.5f, o.Boden, -4.9f), new(x + 1.5f, o.Boden + 0.85f, -4.1f), Stahl);
                Schraeg(new(x, o.Boden + 1, -4.45f), new(3, 0.08f, 0.8f), 25, 0, Hell);
                for (var i = -1; i <= 1; i++)
                {
                    Kasten(Lampe, new("4f9fe0"), new(x + (i * 0.95f) - 0.36f, o.Boden + 1.3f, -4.85f), new(x + (i * 0.95f) + 0.36f, o.Boden + 1.85f, -4.8f));
                }
            }
        }
        Quader(new(von, o.Boden + 7.6f, -5.9f), new(bis, o.Boden + 8, -5), Hell);
    }

    /// <summary>Lagerregale voller Kisten.</summary>
    private void Lager(Ort o, float von, float bis)
    {
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            for (var i = 0; i < (o.Decke > 0 ? 4 : 6); i++)
            {
                Flaeche(x, o.Boden + (i * 2), -6.6f, breit, 2, _ton.Darkened(0.25f));
            }
            Quader(new(x - (breit / 2) - 0.1f, o.Boden, -6.2f), new(x - (breit / 2) + 0.1f, o.Boden + (o.Decke > 0 ? 7.6f : 10.6f), -4.4f), Blau);
            for (var f = 0; f < (o.Decke > 0 ? 3 : 4); f++)
            {
                var y = o.Boden + 0.3f + (f * 2.45f);
                Quader(new(x - (breit / 2), y, -6.2f), new(x + (breit / 2), y + 0.16f, -4.4f), Gelb);
                if (Wuerfel(x, f) < 0.45f)
                {
                    Teil("Prop_Crate3", x - 0.9f, y + 0.9f, -5.3f, hoehe: 1.45f, breite: 1.45f);
                }
                else
                {
                    Quader(new(x - 1.5f, y + 0.16f, -5.9f), new(x - 0.2f, y + 1.1f + Wuerfel(x, f + 9), -4.7f), Bunt[(nr + f) % Bunt.Length]);
                }
                if (Wuerfel(x, f + 5) < 0.6f)
                {
                    Quader(new(x + 0.3f, y + 0.16f, -5.8f), new(x + 1.5f, y + 1.2f, -4.8f), new Color("9a8464").Darkened(0.3f * Wuerfel(x, f + 7)));
                }
            }
        }
    }

    /// <summary>Werkstatt: Werkbaenke, Werkzeugwand, tief haengende Lampen.</summary>
    private void Werkstatt(Ort o, float von, float bis)
    {
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            Teil("WallAstra_Straight", x, o.Boden, -4.4f, 90, breit / 4);
            Teil("TopCables_Straight", x, o.Boden, -4.4f, 90, breit / 4);
            Flaeche(x, o.Boden + 5, -6.4f, breit, 3, _ton);
            Quader(new(x - 1.6f, o.Boden + 0.95f, -5.2f), new(x + 1.6f, o.Boden + 1.1f, -3.9f), Rost);
            foreach (var s in new[] { -1.5f, 1.4f })
            {
                Quader(new(x + s, o.Boden, -5), new(x + s + 0.1f, o.Boden + 0.95f, -4), Dunkel);
            }
            // Tafel mit Werkzeug
            Quader(new(x - 1.4f, o.Boden + 1.5f, -5.95f), new(x + 1.4f, o.Boden + 2.9f, -5.85f), Gruen.Darkened(0.3f));
            for (var i = 0; i < 6; i++)
            {
                var lang = 0.35f + (0.6f * Wuerfel(x, i));
                Quader(new(x - 1.2f + (i * 0.44f), o.Boden + 2.75f - lang, -5.85f), new(x - 1.08f + (i * 0.44f), o.Boden + 2.75f, -5.78f), i % 2 == 0 ? Hell : Gelb);
            }
            // auf der Bank: Teile von Robotern
            Form(new SphereMesh { Radius = 0.32f, Height = 0.64f, RadialSegments = 24, Rings = 6 }, new(Basis.Identity, new(x - 0.8f + Wuerfel(x), o.Boden + 1.4f, -4.5f)), nr % 2 == 0 ? Hell : Stahl);
            Quader(new(x + 0.6f, o.Boden + 1.1f, -4.8f), new(x + 1.3f, o.Boden + 1.45f, -4.2f), Bunt[nr % Bunt.Length]);
        }
    }

    /// <summary>Foerderbandhalle: ein zweites Band im Hintergrund, Rohre und Zahnraeder.</summary>
    private void Bandhalle(Ort o, float von, float bis)
    {
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            for (var i = 0; i < 5; i++)
            {
                Flaeche(x, o.Boden + (i * 2), -7, breit, 2, _ton.Darkened(0.15f));
            }
            Quader(new(x - (breit / 2) - 0.15f, o.Boden, -7), new(x - (breit / 2) + 0.15f, o.Boden + 10, -6.5f), Stahl);
            // Stuetze und Fracht des hinteren Bandes
            Quader(new(x - 0.12f, o.Boden, -5.4f), new(x + 0.12f, o.Boden + 3, -5.1f), Dunkel);
            if (Wuerfel(x) < 0.7f)
            {
                Teil("Prop_Crate3", x + Wuerfel(x, 2), o.Boden + 3.85f, -5.2f);
            }
            if (nr % 3 == 1)
            {
                Zahnrad(new(x, o.Boden + 6.9f, -6.3f), 1.5f, Rost);
                Zahnrad(new(x + 2.35f, o.Boden + 5.7f, -6.3f), 0.95f, Stahl);
            }
        }
        Quader(new(von, o.Boden + 3, -5.9f), new(bis, o.Boden + 3.35f, -4.5f), Stahl);
        Quader(new(von, o.Boden + 3.08f, -4.5f), new(bis, o.Boden + 3.26f, -4.44f), Gelb);
        Rohr(von, bis, o.Boden + 8.8f, -6, 0.35f, Gruen);
    }

    /// <summary>Verladehalle: riesiges Tor mit Warnstreifen in der Rueckwand.</summary>
    private void Verladehalle(Ort o, float von, float bis)
    {
        Hinten(o, von, bis, false);
        var mitte = (o.Von + o.Bis) / 2;
        const float halb = 10, hoch = 13;
        for (var seite = -1; seite <= 1; seite += 2)
        {
            foreach (var (x, breit, _) in Felder(mitte + (seite > 0 ? 0.1f : -halb), mitte + (seite > 0 ? halb : -0.1f), 3.3f))
            {
                for (var y = 0; y < 4; y++)
                {
                    Quader(new(x - (breit / 2) + 0.1f, o.Boden + (y * hoch / 4) + 0.1f, -12.4f), new(x + (breit / 2) - 0.1f, o.Boden + ((y + 1) * hoch / 4) - 0.1f, -11.9f), y % 2 == 0 ? Stahl : Stahl.Lightened(0.12f));
                }
            }
            Quader(new(mitte + (seite * (halb + 0.6f)) - 0.6f, o.Boden, -12.6f), new(mitte + (seite * (halb + 0.6f)) + 0.6f, o.Boden + hoch + 1, -11), Hell);
        }
        for (var i = 0; i < 16; i++)
        {
            Schraeg(new(mitte - halb + ((i + 0.5f) * 1.25f), o.Boden + 1.1f, -11.8f), new(0.55f, 1.8f, 0.05f), 0, -35, i % 2 == 0 ? Gelb : Dunkel);
        }
        Quader(new(mitte - halb - 1.2f, o.Boden + hoch, -12.6f), new(mitte + halb + 1.2f, o.Boden + hoch + 1.4f, -11), Hell);
        foreach (var x in new[] { o.Von + 3, o.Bis - 4 })
        {
            Fracht(x, o.Boden, -8, 5, Bunt[(int)x & 3]);
            Fracht(x + 0.6f, o.Boden + 2.5f, -8.2f, 5, Bunt[((int)x + 2) & 3]);
        }
    }

    // ---------- Teile der Orte ----------

    /// <summary>Weit entfernte Rueckwand eines großen Raumes, unten Platten, oben Fenster ins All.</summary>
    private void Hinten(Ort o, float von, float bis, bool fenster)
    {
        foreach (var (x, breit, nr) in Felder(von, bis, 6))
        {
            for (var i = 0; i < (fenster ? 4 : 9); i++)
            {
                Flaeche(x, o.Boden + (i * 2), -13, breit, 2, _ton.Darkened(0.2f));
            }
            if (fenster)
            {
                Teil("WallAstra_Straight_Flat_Window", x, o.Boden + 8, -10.8f, 90, breit / 4, 1.5f);
                Flaeche(x, o.Boden + 12.5f, -13, breit, 4, _ton.Darkened(0.2f));
            }
            Quader(new(x - (breit / 2) - 0.25f, o.Boden, -13), new(x - (breit / 2) + 0.25f, o.Boden + 16, -12.5f), Stahl.Darkened(0.2f));
        }
        Quader(new(von, o.Boden - 0.3f, -13), new(bis, o.Boden - 0.04f, -5.9f), Stahl.Darkened(0.5f));
    }

    private void Saeule(float x, float y, float z, float dick, float hoch)
    {
        var h = dick / 2;
        Quader(new(x - h, y, z - h), new(x + h, y + hoch, z + h), Stahl);
        Quader(new(x - h - 0.2f, y, z - h), new(x + h + 0.2f, y + 0.7f, z + h + 0.2f), Gelb);
        Leiste(new(x - 0.07f, y + 1.1f, z + h), new(x + 0.07f, y + 7, z + h + 0.05f));
    }

    /// <summary>Frachtcontainer, Mitte x, Unterkante y.</summary>
    private void Fracht(float x, float y, float z, float lang, Color farbe)
    {
        var (h, hoch, tief) = (lang / 2, 2.4f, 2.4f);
        Quader(new(x - h + 0.08f, y + 0.08f, z - (tief / 2)), new(x + h - 0.08f, y + hoch - 0.08f, z + (tief / 2) - 0.08f), farbe);
        foreach (var (mitte, _, _) in Felder(x - h + 0.2f, x + h - 0.2f, 0.62f))
        {
            Quader(new(mitte - 0.12f, y + 0.2f, z + (tief / 2) - 0.08f), new(mitte + 0.12f, y + hoch - 0.2f, z + (tief / 2) - 0.01f), farbe.Darkened(0.22f));
        }
        foreach (var s in new[] { -1, 1 })
        {
            Quader(new(x + (s * (h - 0.1f)) - 0.1f, y, z - (tief / 2)), new(x + (s * (h - 0.1f)) + 0.1f, y + hoch, z + (tief / 2)), farbe.Darkened(0.4f));
        }
        Quader(new(x - h, y + hoch - 0.16f, z - (tief / 2)), new(x + h, y + hoch, z + (tief / 2)), farbe.Darkened(0.4f));
        Quader(new(x - h, y, z - (tief / 2)), new(x + h, y + 0.16f, z + (tief / 2)), farbe.Darkened(0.4f));
    }

    private void Gelaender(float von, float bis, float y, float z)
    {
        foreach (var hoch in new[] { 0.55f, 1.05f })
        {
            Quader(new(von, y + hoch, z - 0.04f), new(bis, y + hoch + 0.08f, z + 0.04f), Gelb);
        }
        foreach (var (x, _, _) in Felder(von, bis, 2))
        {
            Quader(new(x - 0.05f, y, z - 0.05f), new(x + 0.05f, y + 1.05f, z + 0.05f), Dunkel);
        }
    }

    private void Zahnrad(Vector3 ort, float radius, Color farbe)
    {
        var flach = Basis.FromEuler(new(Mathf.Pi / 2, 0, 0));
        Form(new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = 0.3f, RadialSegments = 36, Rings = 1 }, new(flach, ort), farbe);
        Form(new CylinderMesh { TopRadius = radius * 0.35f, BottomRadius = radius * 0.35f, Height = 0.45f, RadialSegments = 24, Rings = 1 }, new(flach, ort), Dunkel);
        for (var i = 0; i < 10; i++)
        {
            var w = i * Mathf.Tau / 10;
            Schraeg(ort + (new Vector3(MathF.Cos(w), MathF.Sin(w), 0) * (radius + 0.12f)), new(0.36f, 0.34f, 0.3f), 0, i * 36, farbe);
        }
    }

    /// <summary>Waagerechtes Rohr, an den Stueckgrenzen geteilt.</summary>
    private void Rohr(float von, float bis, float y, float z, float dick, Color farbe)
    {
        for (var x = von; x < bis - 0.001f;)
        {
            var ende = Math.Min(bis, (MathF.Floor((x + 0.001f) / Stueck) + 1) * Stueck);
            Form(new CylinderMesh { TopRadius = dick, BottomRadius = dick, Height = ende - x, RadialSegments = 24, Rings = 1, CapTop = false, CapBottom = false }, new(Basis.FromEuler(new(0, 0, Mathf.Pi / 2)), new((x + ende) / 2, y, z)), farbe);
            x = ende;
        }
        foreach (var (x, _, _) in Felder(von, bis, 4))
        {
            Form(new CylinderMesh { TopRadius = dick * 1.25f, BottomRadius = dick * 1.25f, Height = 0.2f, RadialSegments = 24, Rings = 1 }, new(Basis.FromEuler(new(0, 0, Mathf.Pi / 2)), new(x, y, z)), Dunkel);
        }
    }

    /// <summary>Senkrechte Roehre, Mitte bei <paramref name="ort"/>.</summary>
    private void Roehre(Vector3 ort, float dick, float hoch, bool deckel, Color farbe) =>
        Form(new CylinderMesh { TopRadius = dick, BottomRadius = dick, Height = hoch, RadialSegments = 24, Rings = 1, CapTop = deckel, CapBottom = deckel }, new(Basis.Identity, ort), farbe);

    /// <summary>Platte des Baukastens als Flaeche nach vorn; Mitte x, Unterkante y, Vorderseite bei z.</summary>
    private void Flaeche(float x, float y, float z, float breit, float hoch, Color ton) =>
        Teil("ShortWall_DarkMetal2_Straight", x, y, z + 2, 90, breit / 4, hoch / 2, ton.Lightened(0.25f));

    /// <summary>Gedrehter Kasten: um x (nach vorn geneigt) und um z (in der Bildebene).</summary>
    private void Schraeg(Vector3 ort, Vector3 groesse, float gradX, float gradZ, Color farbe) =>
        Koerper(groesse, new(Basis.FromEuler(new(Mathf.DegToRad(gradX), 0, Mathf.DegToRad(gradZ))), ort), farbe);

    private void Form(PrimitiveMesh netz, Transform3D lage, Color farbe, int schicht = -1) => Stelle(lage.Origin.X).Dazu(netz.GetMeshArrays(), lage, schicht, farbe with { A = _klar }, _lampe, _grund);
}
