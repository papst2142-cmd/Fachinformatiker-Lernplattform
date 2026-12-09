using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 1.51.0 (Weisung P12-640, Nico/Chat-Funde Filiale 1 und 2, Zuhause Zweizimmer und Loft): um eine selbst gezeichnete Tuer
/// ist nur Wand zu sehen. Bis dahin blieben Teile einer Modell-Tuer an derselben Stelle stehen (Tuerloch, Oberlicht, Rahmen, Griff,
/// Glas eines Schaufensters, angeschnittene Fensterrahmen), weil nur Tueren daneben und Glas weggenommen wurden. Jetzt wird das
/// Tuerfeld (Tuer samt Rahmen plus <see cref="Rand"/> zu jeder Seite und darueber) von vorn abgetastet: ist dort etwas anderes zu
/// sehen als die glatte Fassade, waechst das Feld, bis es an jeder Seite auf glatte Fassade trifft (hoechstens
/// <see cref="Wachsen"/>), und eine Platte in Wand- und Sockelfarbe deckt es ab. Die Tuer sitzt dann vorn auf dieser Platte.
/// Nur Darstellung.
/// </summary>
public static class Tuerfeld
{
    /// <summary>
    /// Ergebnisse von <see cref="Stelle"/>, <see cref="Enden"/>, <see cref="EckVersatz"/> und <see cref="Abdeckbar"/> je Grafik und Eingabe
    /// (Modelle samt Lage des Hauses, Wandpunkt, Richtung, Hoehe, Schalter der Gegenproben): sie haengen nur davon ab, und jeder Bau der
    /// Stadt (Stufe, Jahreszeit, Rueckkehr) fragt dieselben Tueren wieder (A 1.51.0, Lauf 1447: Abtasten = 3/4 der Bauzeit). Hoechstens
    /// <see cref="MerkerGrenze"/> Eintraege je Grafik, dann von vorn (das Werkzeug aendert Haeuser laufend).
    /// </summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GrafikBibliothek, System.Collections.Concurrent.ConcurrentDictionary<string, object?>> Merker = new();

    private const int MerkerGrenze = 4096;

    /// <summary>Nur fuer Tests: ohne Merker rechnen (Gegenprobe: gemerkt = gerechnet).</summary>
    public static bool MerkerAusFuerTests { get => MerkerAus.Value; set => MerkerAus.Value = value; }
    private static readonly AsyncLocal<bool> MerkerAus = new();

    private static T Gemerkt<T>(string art, IReadOnlyList<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Vector2 wand, Vector2 aussen,
        float hoehe, Func<T> rechnen)
    {
        if (MerkerAus.Value)
        {
            return rechnen();
        }
        var sb = new System.Text.StringBuilder(art.Length + 64 + ((bis - von) * 96));
        sb.Append(art).Append(Alt.Value ? '1' : '0').Append(SockelAlt.Value ? '1' : '0');
        void Zahl(float f) => sb.Append('|').Append(BitConverter.SingleToInt32Bits(f));
        Zahl(wand.X); Zahl(wand.Y); Zahl(aussen.X); Zahl(aussen.Y); Zahl(hoehe);
        for (var i = von; i < bis; i++)
        {
            var (name, l) = (stuecke[i].Name, stuecke[i].Lage);
            sb.Append('#').Append(name);
            foreach (var f in (ReadOnlySpan<float>)[l.M11, l.M12, l.M13, l.M14, l.M21, l.M22, l.M23, l.M24, l.M31, l.M32, l.M33, l.M34, l.M41, l.M42, l.M43, l.M44])
            {
                Zahl(f);
            }
        }
        var namen = new List<string>(bis - von);
        for (var i = von; i < bis; i++)
        {
            namen.Add(stuecke[i].Name);
        }
        var merker = Merker.GetValue(grafik.MerkerTraeger(namen), _ => new());
        var schluessel = sb.ToString();
        if (merker.TryGetValue(schluessel, out var da))
        {
            return (T)da!;
        }
        var wert = rechnen();
        if (merker.Count >= MerkerGrenze)
        {
            merker.Clear();
        }
        merker[schluessel] = wert;
        return wert;
    }

    /// <summary>So weit reicht das Tuerfeld seitlich und oben ueber Tuer und Rahmen hinaus (Weisung P12-640: "oder daneben").</summary>
    public const float Rand = 0.15f;

    /// <summary>
    /// So weit darf das Feld zu jeder Seite und nach oben wachsen, bis es auf glatte Fassade trifft (ein angeschnittener Rahmen, ein
    /// Tuerloch samt Oberlicht). Reicht das nicht (Schaufenster, Fensterband), sucht <see cref="Stelle"/> eine Stelle daneben.
    /// </summary>
    public const float Wachsen = 0.25f;

    /// <summary>So weit darf die Tuer hoechstens von Nicos Punkt wegruecken, um auf glatter Wand zu sitzen (sonst bleibt sie dort).</summary>
    public const float MaxVersatz = 0.8f;

    /// <summary>Ragt etwas mehr als so weit vor die Fassade (Vordach, Pfeiler, Markise), gehoert es nicht zur Tuer und bleibt stehen.</summary>
    public const float WeitVor = 0.12f;

    /// <summary>Gegenprobe Runde 4: Sockelfarbe auch von Teilen weit vor der Fassade (wie vorher; nur Tests, je Ablauf).</summary>
    public static bool SockelAltFuerTests { get => SockelAlt.Value; set => SockelAlt.Value = value; }
    private static readonly AsyncLocal<bool> SockelAlt = new();

    /// <summary>Glatte Fassade: Abstand zur Fassadenebene hoechstens so viel.</summary>
    public const float Glatt = 0.012f;

    private const float Schritt = 0.025f;

    /// <summary>Ende der Fassade: dort liegt das, was man von vorn sieht, mehr als so weit vor oder hinter ihr (Tuerloch 0,48 zaehlt noch).</summary>
    public const float EndeTiefe = 0.6f;

    /// <summary>Ende der sichtbaren Fassade zu beiden Seiten des Wandpunkts (wie <see cref="Abtaster.Ende"/>), null ohne Fassade.</summary>
    public static (float Links, float Rechts)? Enden(IReadOnlyList<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Vector2 wand, Vector2 aussen, float hoehe)
        => Gemerkt("Enden", stuecke, von, bis, grafik, wand, aussen, hoehe, () => EndenRechnen(stuecke, von, bis, grafik, wand, aussen, hoehe));

    private static (float Links, float Rechts)? EndenRechnen(IReadOnlyList<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Vector2 wand, Vector2 aussen, float hoehe)
    {
        if (bis <= von)
        {
            return null;
        }
        var abtaster = new Abtaster(stuecke, von, bis, grafik, i => null, wand, aussen, hoehe);
        return abtaster.Fassade is { } fassade ? (abtaster.Ende(fassade, -1f, hoehe), abtaster.Ende(fassade, 1f, hoehe)) : null;
    }

    /// <summary>
    /// Weisung P12-640 (Chat-Fund Kaufhaus: Tuer an der Hausecke ohne Wandstueck daneben; Talheim Nord): Verschiebung laengs der Wand,
    /// damit der Rahmen mindestens <see cref="Rand"/> vom Ende der sichtbaren Fassade (auch einem Pfeiler davor) bleibt. 0, wenn er das
    /// schon tut oder die Fassade dafuer zu schmal ist.
    /// </summary>
    public static float EckVersatz(IReadOnlyList<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Vector2 wand, Vector2 aussen, float hoehe)
        => Gemerkt("EckVersatz", stuecke, von, bis, grafik, wand, aussen, hoehe, () => EckVersatzRechnen(stuecke, von, bis, grafik, wand, aussen, hoehe));

    private static float EckVersatzRechnen(IReadOnlyList<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Vector2 wand, Vector2 aussen, float hoehe)
    {
        if (Alt.Value || Enden(stuecke, von, bis, grafik, wand, aussen, hoehe) is not { } e)
        {
            return 0f;
        }
        var min = StadtTueren.HalbRahmen + Rand;
        return e.Links + e.Rechts < 2 * min ? 0f : Math.Clamp(0f, min - e.Links, e.Rechts - min);
    }

    /// <summary>Gegenprobe P12-640: kein Tuerfeld (wie A 1.51.0 vor P12-640; nur Tests, je Ablauf).</summary>
    public static bool AltFuerTests { get => Alt.Value; set => Alt.Value = value; }
    private static readonly AsyncLocal<bool> Alt = new();

    /// <summary>Ist die Gegenprobe P12-640 an (fuer die anderen Teile der Welle: Eckrand, Weg vor der Tuer, gedehnte Modell-Tuer)?</summary>
    public static bool IstAlt => Alt.Value;

    /// <summary>Ergebnis: Tiefe der Plattenvorderseite hinter dem Wandpunkt und das abgedeckte Feld (seitlich, Hoehe).</summary>
    public readonly record struct Feld(float Vorn, float Q1, float Q2, float Oben, float Fassade)
    {
        /// <summary>
        /// A 1.56.1 (Weisung GP-71, Nico-Fund Kaufhaus/Stellwerk): Abtastpunkte unter der Platte ausserhalb von Tuer samt Rahmen und
        /// <see cref="Rand"/>, an denen ein Fenster (Glas) zu sehen war. Soll 0 sein.
        /// </summary>
        public int Fenster { get; init; }

        /// <summary>A 1.56.1 (GP-71): Abtastpunkte der Platte ueber der Unterkante des Obergeschosses (Deckel). Soll 0 sein.</summary>
        public int UeberObergeschoss { get; init; }

        /// <summary>
        /// GP-74 Fund T1: so weit steht die Oberkante der Platte vor der Fassade (darauf liegt im Winter Schnee). Endet die Platte nicht im
        /// Obergeschoss, hoechstens <see cref="KanteHoechstens"/>.
        /// </summary>
        public float Kante { get; init; }

        /// <summary>GP-74: die Platte endet in der Unterkante des Obergeschosses (dessen Vorderseite verdeckt ihre Oberkante).</summary>
        public bool AmObergeschoss { get; init; }

        /// <summary>GP-74 Fund T1: die Platte reicht in ein Band zwischen den Geschossen hinein (schneidet es an). Soll false sein.</summary>
        public bool BandAngeschnitten { get; init; }

        /// <summary>
        /// GP-74 Fund T1: die Platte endet unter einem Band zwischen den Geschossen (das Band laeuft ueber ihr durch); dann darf ihre
        /// Oberkante hoechstens <see cref="KanteHoechstens"/> vorstehen (sonst weisse Schneekante zwischen Platte und Band).
        /// </summary>
        public bool UnterBand { get; init; }

        /// <summary>
        /// GP-81 Fund T1b (Talheim-Nord): Abtastpunkte unter der Platte ausserhalb von Tuer samt Rahmen (<see cref="StadtTueren.HalbRahmen"/>),
        /// an denen ohne Platte ein Fenster zu sehen ist: Glas oder sein Rahmen (vom Glas aus nach aussen hin nicht glatte Punkte bis an das
        /// Glas). Soll 0 sein (strenger als <see cref="Fenster"/>, das erst ab <see cref="Rand"/> zaehlte und den Rahmen nicht kannte).
        /// </summary>
        public int Rahmen { get; init; }

        /// <summary>
        /// GP-81 Fund T3: so weit reicht der untere, tiefere Teil der Platte seitlich ueber das Vordach hinaus (seine Stufe ist dort von vorn
        /// zu sehen). Soll 0 sein.
        /// </summary>
        public float StufeNeben { get; init; }

        /// <summary>
        /// GP-81 Fund L-c (Loft): Abstand der Oberkante der Platte ueber dem hoechsten vorstehenden Punkt des Modells unter ihr (liegen beide
        /// gleich hoch, wechselt der Strich oben die Farbe: Schnee auf dem Modell, Wand auf der Platte). Nur fuer Platten, die nicht im
        /// Obergeschoss und nicht unter einem Band enden; soll mindestens <see cref="UeberModellMindestens"/> sein.
        /// </summary>
        public float UeberModell { get; init; } = float.MaxValue;

        /// <summary>
        /// Alle Fehlerarten der Tuerplatte (GP-71, GP-74, GP-81) in einer Zeile: Fenster oder Fensterrahmen darunter, im Obergeschoss, Band
        /// angeschnitten, Schneekante unter einem Band, Stufe neben dem Vordach, Oberkante gleich hoch wie das Modell. Genutzt von
        /// <c>TuerplatteTests</c> und der Pruefzeile des Godot-Teils.
        /// </summary>
        public bool Fehlerhaft => Fenster > 0 || UeberObergeschoss > 0 || BandAngeschnitten || (UnterBand && !AmObergeschoss && Kante > KanteHoechstens)
            || Rahmen > 0 || StufeNeben > 0.001f || UeberModell < UeberModellMindestens;
    }

    /// <summary>GP-81 Fund L-c: so weit endet die Platte mindestens ueber dem hoechsten Punkt des Modells, den sie deckt.</summary>
    public const float UeberModellMindestens = 0.003f;

    /// <summary>GP-81 Fund L-c: so weit hebt das Spiel die Oberkante ueber den hoechsten gedeckten Punkt des Modells.</summary>
    public const float UeberModellAbstand = 0.006f;

    /// <summary>Gegenprobe GP-81 T1b: Platte darf wie bis Kopf fb67c45 ueber Fensterrahmen reichen (nur Tests, je Ablauf).</summary>
    public static bool RahmenAltFuerProbe { get => RahmenAlt.Value; set => RahmenAlt.Value = value; }
    private static readonly AsyncLocal<bool> RahmenAlt = new();

    /// <summary>Gegenprobe GP-81 T3: unterer Teil der Platte ueber die ganze Breite wie bis Kopf fb67c45 (nur Tests, je Ablauf).</summary>
    public static bool StufeBreitAltFuerProbe { get => StufeBreitAlt.Value; set => StufeBreitAlt.Value = value; }
    private static readonly AsyncLocal<bool> StufeBreitAlt = new();

    /// <summary>Gegenprobe GP-81 L-c: Oberkante gleich hoch wie das Modell wie bis Kopf fb67c45 (nur Tests, je Ablauf).</summary>
    public static bool ObenAltFuerProbe { get => ObenAlt.Value; set => ObenAlt.Value = value; }
    private static readonly AsyncLocal<bool> ObenAlt = new();

    /// <summary>GP-81 T3: halbe Breite des Vordachs ueber der selbst gezeichneten Tuer (wie <see cref="StadtTueren"/> es baut).</summary>
    public static float VordachHalb => (StadtSzene.TuerBreite / 2) + 0.12f;

    /// <summary>GP-74: Abstand der oberen Platte vor der Fassade (gegen Flimmern), wenn ueber der Tuer nichts vorsteht.</summary>
    public const float ObenVor = 0.004f;

    /// <summary>GP-74 Fund T1: breiter darf die Oberkante einer Platte unter einem Band nicht vorstehen (Schneekante).</summary>
    public const float KanteHoechstens = 2 * ObenVor;

    /// <summary>Gegenprobe GP-74 Fund T1: Platte ohne Stufe wie im Entwurf GP-64 (ganz so weit vor wie unten an der Tuer). Nur Tests, je Ablauf.</summary>
    public static bool StufeAltFuerProbe { get => StufeAlt.Value; set => StufeAlt.Value = value; }
    private static readonly AsyncLocal<bool> StufeAlt = new();

    /// <summary>Gegenprobe GP-71: Platte wie bis A 1.55.4 (waechst ueber Fenster und ins Obergeschoss). Nur Tests und Pruefwerkzeug, je Ablauf.</summary>
    public static bool PlatteAltFuerProbe { get => PlatteAlt.Value; set => PlatteAlt.Value = value; }
    private static readonly AsyncLocal<bool> PlatteAlt = new();

    /// <summary>
    /// Tastet das Tuerfeld an <paramref name="wand"/> (Punkt auf der Kastenwand, Richtung <paramref name="aussen"/>) ab und legt, wenn noetig,
    /// die Platten an. Zurueck: das Feld, oder null, wenn um die Tuer schon nur glatte Fassade zu sehen ist (dann bleibt alles wie bisher).
    /// </summary>
    public static Feld? Bauen(List<Teil> teile, IReadOnlyList<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik,
        Func<int, GrafikModell?> gezeichnet, Vector2 wand, Vector2 aussen, float hoehe)
    {
        if (Alt.Value || bis <= von)
        {
            return null;
        }
        var abtaster = new Abtaster(stuecke, von, bis, grafik, gezeichnet, wand, aussen, hoehe);
        if (abtaster.Fassade is not { } fassade)
        {
            return null;
        }
        var sockel = abtaster.SockelOben(fassade, hoehe);
        var enden = (abtaster.Ende(fassade, -1f, hoehe), abtaster.Ende(fassade, 1f, hoehe));
        var (sauber, _, q1, q2, oben) = Auswerten(abtaster, fassade, sockel, 0f, hoehe, enden, begrenzt: !PlatteAlt.Value);
        if (sauber)
        {
            return null;
        }
        // vorderste Stelle im Feld (ohne Vordach, Pfeiler u. a. weit davor): dort liegt die Platte
        var vornWand = fassade;
        var vornSockel = fassade;
        for (var y = 0.02f; y <= oben; y += Schritt)
        {
            for (var q = q1; q <= q2 + 0.0001f; q += Schritt)
            {
                if (abtaster.Blick(q, y) is { } b && b.Tiefe >= fassade - WeitVor && !b.Dach)
                {
                    if (y >= sockel + 0.01f)
                    {
                        vornWand = MathF.Min(vornWand, b.Tiefe);
                    }
                    vornSockel = MathF.Min(vornSockel, b.Tiefe);
                }
            }
        }
        vornWand -= 0.006f;
        vornSockel = MathF.Min(vornSockel - 0.006f, vornWand);
        // Bildpruefung P12-640 Runde 3: Farbe der glatten Fassade neben dem Feld (Farbverlauf der Modelle als eine Farbe gezaehlt);
        // sieht man daneben keine glatte Fassade (Gewerbehof Stufe 1: das ganze kleine Haus ist Feld), die Farbe der Waende des Hauses
        var (wandFarbe, sockelFarbe) = abtaster.Farben(q1, q2, fassade, sockel, hoehe);
        var amObergeschoss = false;
        var unterBand = false;
        if (!PlatteAlt.Value && Deckel(abtaster, fassade, 0f, hoehe, -enden.Item1, enden.Item2) is var deckel && deckel < float.MaxValue && oben >= deckel - 0.001f)
        {
            amObergeschoss = true;
            // A 1.56.1 (GP-71, Test TuerenNicoStadt am Kaufhaus): endet die Platte am Obergeschoss, reicht sie 0,01 hinein (wie Entwurf
            // P12-673 Fund 3), sonst bleibt zwischen Platte und Obergeschoss ein Streifen der Modell-Tuer (Glas) sichtbar
            oben = deckel + 0.01f;
        }
        if (!PlatteAlt.Value)
        {
            // A 1.56.1 (GP-71, Bildpruefung Stellwerk Talheim-Nord): die schmalere Platte schneidet weder ein Band zwischen den Geschossen
            // noch einen farbigen Sockel an, die neben ihr weiterlaufen (bis A 1.55.4 deckte die breite Platte beides ganz ab)
            if (abtaster.Band(fassade, wandFarbe, hoehe + 0.06f, oben, q1, q2) is { } band)
            {
                oben = band;
                unterBand = true;
            }
            if (sockel <= 0.005f && abtaster.FarbSockel(fassade, wandFarbe, q1, q2) is { } fs)
            {
                sockel = fs.Hoehe;
                sockelFarbe = fs.Farbe;
                vornSockel = vornWand;
            }
        }
        // GP-81 L-c (Loft): die Oberkante endet nie gleich hoch wie ein gedecktes Teil des Modells (sonst Strich zweifarbig: Schnee auf
        // dem Modell, Wand auf der Platte), sondern knapp darueber
        var ueberModell = float.MaxValue;
        if (!PlatteAlt.Value && !amObergeschoss && !unterBand)
        {
            bool ModellZeile(float y)
            {
                for (var q = q1; q <= q2 + 0.0001f; q += 0.01f)
                {
                    if (abtaster.Blick(q, y) is { } b && !b.Dach && b.Tiefe < fassade - Glatt && b.Tiefe >= fassade - WeitVor)
                    {
                        return true;
                    }
                }
                return false;
            }
            var modellOben = float.MinValue;
            for (var y = oben - 0.05f; y <= oben + 0.002f; y += 0.0025f)
            {
                if (ModellZeile(y))
                {
                    modellOben = y;
                }
            }
            // reicht das Modell ohne Luecke noch hoeher (schraege Vorderkante eines Vordachs), zaehlt auch das
            while (modellOben > float.MinValue && modellOben < oben + 0.03f && ModellZeile(modellOben + 0.0025f))
            {
                modellOben += 0.0025f;
            }
            if (modellOben > float.MinValue)
            {
                if (!ObenAlt.Value && oben < modellOben + UeberModellAbstand)
                {
                    oben = modellOben + UeberModellAbstand;
                }
                ueberModell = oben - modellOben;
            }
        }
        var (fenster, ueber, rahmen) = Unterdeckt(abtaster, fassade, sockel, hoehe, enden, q1, q2, oben);
        var angeschnitten = !amObergeschoss && abtaster.Band(fassade, wandFarbe, hoehe + 0.06f, oben + 0.05f, q1, q2) is { } bandPruef && oben > bandPruef + 0.006f;
        var quer = new Vector2(-aussen.Y, aussen.X);
        void Platte(float y1, float y2, float vorn, Vector3 farbe, float? von = null, float? bis = null)
        {
            // von vorn bis in die Wand (hinter die Fassade), quer ueber das ganze Feld (GP-81 T3: oder nur von..bis)
            var p1 = wand + (quer * (von ?? q1)) - (aussen * vorn);
            var p2 = wand + (quer * (bis ?? q2)) - (aussen * (fassade + 0.03f));
            teile.Add(new Teil(TeilArt.Quader, MathF.Min(p1.X, p2.X), y1, MathF.Min(p1.Y, p2.Y), MathF.Max(p1.X, p2.X), y2, MathF.Max(p1.Y, p2.Y), farbe));
        }
        if (sockel > 0.005f)
        {
            Platte(0f, sockel, vornSockel, sockelFarbe);
        }
        // GP-74 Fund T1 (Talheim-Nord): ueber Tuer und Rahmen steht die Platte nur so weit vor, wie es dort noetig ist; sonst liegt auf
        // ihrer Oberkante eine breite Schneekante unter dem Band (die Tiefe unten kommt von Resten der Modell-Tuer auf Tuerhoehe)
        var stufe = hoehe + 0.05f;
        var vornOben = fassade;
        // GP-81 T3: der untere, tiefere Teil reicht nur so weit wie das Vordach (seine Stufe liegt dann ganz darunter); daneben steht die
        // Platte bis zum Sockel nur so weit vor wie oben, muss dort aber auch alle Reste der Modell-Tuer decken
        var vd = VordachHalb;
        var schmal = !StufeBreitAlt.Value && (q1 < -vd || q2 > vd);
        if (!PlatteAlt.Value && !StufeAlt.Value && oben > stufe + 0.02f)
        {
            for (var y = schmal ? sockel + 0.01f : stufe + 0.01f; y <= oben; y += 0.01f)
            {
                for (var q = q1; q <= q2 + 0.0001f; q += Schritt)
                {
                    if ((y > stufe || q < -vd || q > vd) && abtaster.Blick(q, y) is { } b && b.Tiefe >= fassade - WeitVor && !b.Dach)
                    {
                        vornOben = MathF.Min(vornOben, b.Tiefe);
                    }
                }
            }
            vornOben -= ObenVor;
        }
        var stufeNeben = 0f;
        if (!PlatteAlt.Value && !StufeAlt.Value && oben > stufe + 0.02f && vornOben > vornWand + 0.002f)
        {
            if (schmal)
            {
                Platte(sockel, oben, vornOben, wandFarbe);
                Platte(sockel, stufe, vornWand, wandFarbe, MathF.Max(q1, -vd), MathF.Min(q2, vd));
            }
            else
            {
                Platte(sockel, stufe, vornWand, wandFarbe);
                Platte(stufe, oben, vornOben, wandFarbe);
                stufeNeben = MathF.Max(0f, MathF.Max(-vd - q1, q2 - vd));
            }
        }
        else
        {
            vornOben = vornWand;
            Platte(sockel, oben, vornWand, wandFarbe);
        }
        return new Feld(vornWand, q1, q2, oben, fassade)
        {
            Fenster = fenster, UeberObergeschoss = ueber, Kante = fassade - vornOben, BandAngeschnitten = angeschnitten, AmObergeschoss = amObergeschoss,
            UnterBand = unterBand, Rahmen = rahmen, StufeNeben = stufeNeben, UeberModell = ueberModell,
        };
    }

    /// <summary>
    /// Feld um eine Tuer bei <paramref name="versatz"/> (quer zum Wandpunkt des Abtasters): schon sauber (nur glatte Fassade), mit einer
    /// Platte sauber zu bekommen (das Feld trifft nach hoechstens <see cref="Wachsen"/> an jeder Seite und oben auf glatte Fassade), und
    /// das Feld selbst (seitlich relativ zur Tuer, Oberkante).
    /// </summary>
    private static (bool Sauber, bool Ok, float Q1, float Q2, float Oben) Auswerten(Abtaster abtaster, float fassade, float sockel, float versatz, float hoehe,
        (float Links, float Rechts) enden, bool begrenzt = false)
    {
        var halb = StadtTueren.HalbRahmen + Rand;
        // Bildpruefung P12-640 Runde 2 (Kaufhaus, Gewerbehof Stufe 1): das Feld endet an der Hausecke, nie daneben in der Luft
        var links = -enden.Links - versatz;
        var rechts = enden.Rechts - versatz;
        var q1 = MathF.Max(-halb, links);
        var q2 = MathF.Min(halb, rechts);
        var oben0 = hoehe + 0.05f + Rand;
        var unten = MathF.Max(sockel + 0.02f, 0.04f);
        // A 1.56.1 (Weisung GP-71, Nico: "nur so gross, wie die Tuer samt Rahmen braucht, und endet unter dem Obergeschoss"; Loesung wie
        // Entwurf P12-665/P12-682 Frage 1 = a): das Feld endet an der Unterkante des Obergeschosses und waechst nie ueber ein Fenster
        var deckel = begrenzt ? Deckel(abtaster, fassade, versatz, hoehe, links, rechts) : float.MaxValue;
        oben0 = MathF.Min(oben0, deckel);
        var oben = oben0;
        // glatt: Fassade, weit davor (Vordach, Pfeiler) oder schon das Ende der Wand (Ecke, ueber der Traufe nichts, Dach; Bildpruefung
        // Runde 3, Gewerbehof Stufe 1: die Platte ragte ueber die Traufe ins Dach)
        bool Glatt(float q, float y) => q <= links || q >= rechts || y >= deckel || abtaster.Blick(versatz + q, y) is not { } b
            || MathF.Abs(b.Tiefe - fassade) <= Tuerfeld.Glatt || b.Tiefe < fassade - WeitVor || b.Tiefe > fassade + EndeTiefe || (b.Dach && y > hoehe);
        bool Spalte(float q)
        {
            for (var y = unten; y <= oben; y += Schritt)
            {
                if (!Glatt(q, y))
                {
                    return false;
                }
            }
            return true;
        }
        bool Zeile(float y)
        {
            for (var q = q1; q <= q2 + 0.0001f; q += Schritt)
            {
                if (!Glatt(q, y))
                {
                    return false;
                }
            }
            return true;
        }
        // A 1.56.1 (GP-71): Fenster (Glas) in einer Spalte bzw. Zeile ausserhalb von Tuer samt Rahmen
        bool Glas(float q, float y) => abtaster.Blick(versatz + q, y) is { } g && !g.Dach && StadtTueren.IstGlas(g.Farbe)
            && g.Tiefe >= fassade - WeitVor && g.Tiefe <= fassade + EndeTiefe;
        bool GlasSpalte(float q)
        {
            for (var y = unten; y <= oben; y += Schritt)
            {
                if (Glas(q, y))
                {
                    return true;
                }
            }
            return false;
        }
        bool GlasZeile(float y)
        {
            for (var q = q1; q <= q2 + 0.0001f; q += Schritt)
            {
                if (Glas(q, y))
                {
                    return true;
                }
            }
            return false;
        }
        bool GlasZwischen(float a, float b)
        {
            for (var q = a + 0.01f; q < b; q += Schritt)
            {
                if (GlasSpalte(q))
                {
                    return true;
                }
            }
            return false;
        }
        // ist im Feld etwas anderes als glatte Fassade zu sehen (auch vor der Tuer: Griff, Fluegel)?
        var sauber = true;
        for (var y = unten; y <= oben && sauber; y += Schritt)
        {
            for (var q = q1; q <= q2 + 0.0001f && sauber; q += Schritt)
            {
                sauber = Glatt(q, y);
            }
        }
        if (sauber)
        {
            return (true, true, q1, q2, oben);
        }
        for (var runde = 0; runde < 3; runde++)
        {
            var vorher = (q1, q2, oben);
            while (q1 > MathF.Max(-halb - Wachsen, links) && !Spalte(q1 - 0.01f) && !(begrenzt && GlasSpalte(q1 - 0.02f)))
            {
                q1 = MathF.Max(q1 - 0.02f, links);
            }
            while (q2 < MathF.Min(halb + Wachsen, rechts) && !Spalte(q2 + 0.01f) && !(begrenzt && GlasSpalte(q2 + 0.02f)))
            {
                q2 = MathF.Min(q2 + 0.02f, rechts);
            }
            while (oben < MathF.Min(oben0 + Wachsen, deckel) && !Zeile(oben + 0.01f) && !(begrenzt && GlasZeile(oben + 0.02f)))
            {
                oben += 0.02f;
            }
            if (vorher == (q1, q2, oben))
            {
                break;
            }
        }
        // kein schmaler Streifen zwischen Feld und Hausecke (Bildpruefung Runde 2, Talheim Nord: Reste eines Fensterrahmens)
        if (q1 - links < Rand && !Spalte(q1 - 0.01f) && !(begrenzt && GlasZwischen(links, q1)))
        {
            q1 = links;
        }
        if (rechts - q2 < Rand && !Spalte(q2 + 0.01f) && !(begrenzt && GlasZwischen(q2, rechts)))
        {
            q2 = rechts;
        }
        // GP-81 Fund T1b (Talheim-Nord): neben Tuer samt Rahmen endet die Platte vor einem Fenster samt seinem Rahmen
        if (begrenzt && !RahmenAlt.Value)
        {
            for (var q = StadtTueren.HalbRahmen + 0.01f; q <= q2 + 0.0001f; q += 0.01f)
            {
                if (FensterSpalte(abtaster, fassade, versatz, q, 1f, unten, oben))
                {
                    q2 = MathF.Max(StadtTueren.HalbRahmen, q - 0.01f);
                    break;
                }
            }
            for (var q = -StadtTueren.HalbRahmen - 0.01f; q >= q1 - 0.0001f; q -= 0.01f)
            {
                if (FensterSpalte(abtaster, fassade, versatz, q, -1f, unten, oben))
                {
                    q1 = MathF.Min(-StadtTueren.HalbRahmen, q + 0.01f);
                    break;
                }
            }
        }
        var ok = Spalte(q1 - 0.01f) && Spalte(q2 + 0.01f) && Zeile(oben + 0.01f);
        return (false, ok, q1, q2, oben);
    }

    /// <summary>
    /// GP-81 Fund T1b: ist an (q, y) ein Fenster zu sehen, Glas oder sein Rahmen? Rahmen = nicht glatte Punkte, von denen aus nach aussen
    /// (<paramref name="richtung"/> weg von der Tuer) ohne glatte Stelle dazwischen bis <see cref="RahmenBreite"/> Glas kommt.
    /// </summary>
    private static bool FensterPunkt(Abtaster abtaster, float fassade, float versatz, float q, float richtung, float y)
    {
        for (var d = 0f; d <= RahmenBreite + 0.0001f; d += 0.01f)
        {
            if (abtaster.Blick(versatz + q + (richtung * d), y) is not { } b || b.Dach || b.Tiefe < fassade - WeitVor || b.Tiefe > fassade + EndeTiefe)
            {
                return false;
            }
            if (StadtTueren.IstGlas(b.Farbe))
            {
                return true;
            }
            if (MathF.Abs(b.Tiefe - fassade) <= Glatt)
            {
                return false;
            }
        }
        return false;
    }

    private static bool FensterSpalte(Abtaster abtaster, float fassade, float versatz, float q, float richtung, float unten, float oben)
    {
        for (var y = unten; y <= oben; y += Schritt)
        {
            if (FensterPunkt(abtaster, fassade, versatz, q, richtung, y))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>GP-81 Fund T1b: so breit darf ein Fensterrahmen hoechstens sein, damit er zum Glas daneben gezaehlt wird.</summary>
    public const float RahmenBreite = 0.12f;

    /// <summary>
    /// A 1.56.1 (Weisung GP-71, wie Entwurf P12-665): Unterkante des Obergeschosses ueber der Tuer: erste Hoehe ueber der Tuer, in der
    /// ueber mindestens 90 % der Feldbreite etwas knapp vor der Fassade steht (Gesims, Band, auskragendes Geschoss); sonst kein Deckel.
    /// </summary>
    private static float Deckel(Abtaster abtaster, float fassade, float versatz, float hoehe, float links, float rechts)
    {
        // GP-74 Fund T2 (Loft): ein Vordach der alten Modell-Tuer steht nur ueber der Tuer vor der Fassade und ist kein Obergeschoss;
        // die Unterkante des Obergeschosses laeuft ueber die ganze Fassade (bis 1,2 zu jeder Seite)
        for (var y = hoehe + 0.02f; y <= hoehe + 0.05f + Rand + Wachsen; y += 0.01f)
        {
            int alle = 0, vorn = 0;
            for (var q = MathF.Max(-1.2f, links + 0.01f); q <= MathF.Min(1.2f, rechts - 0.01f) + 0.0001f; q += Schritt)
            {
                alle++;
                if (abtaster.Blick(versatz + q, y) is { } b && !b.Dach && b.Tiefe < fassade - Glatt && b.Tiefe >= fassade - WeitVor)
                {
                    vorn++;
                }
            }
            if (alle > 0 && vorn >= alle * 0.9f)
            {
                return y - 0.005f;
            }
        }
        return float.MaxValue;
    }

    /// <summary>
    /// A 1.56.1 (Weisung GP-71/GP-72 Punkt 4, Pruefung "Tuerplatte deckt Fenster"): zaehlt unter der Platte (q1..q2, Sockel..oben) die
    /// Abtastpunkte ausserhalb von Tuer samt Rahmen und <see cref="Rand"/>, an denen ohne Platte ein Fenster (Glas) zu sehen ist, und die
    /// Punkte ueber der Unterkante des Obergeschosses.
    /// </summary>
    private static (int Fenster, int Ueber, int Rahmen) Unterdeckt(Abtaster abtaster, float fassade, float sockel, float hoehe, (float Links, float Rechts) enden,
        float q1, float q2, float oben)
    {
        var rahmen = 0;
        var halb = StadtTueren.HalbRahmen + Rand + Schritt;
        var kernOben = hoehe + 0.05f + Rand + Schritt;
        var deckel = Deckel(abtaster, fassade, 0f, hoehe, -enden.Links, enden.Rechts);
        int fenster = 0, ueber = 0;
        for (var y = MathF.Max(sockel + 0.02f, 0.04f); y <= oben; y += Schritt)
        {
            for (var q = q1; q <= q2 + 0.0001f; q += Schritt)
            {
                if (y > deckel + 0.01f)
                {
                    ueber++;
                }
                if ((MathF.Abs(q) > halb || y > kernOben) && abtaster.Blick(q, y) is { } g && !g.Dach && StadtTueren.IstGlas(g.Farbe)
                    && g.Tiefe >= fassade - WeitVor && g.Tiefe <= fassade + EndeTiefe)
                {
                    fenster++;
                }
                // GP-81 T1b: auch Glas und Fensterrahmen gleich neben Tuer samt Rahmen
                if (MathF.Abs(q) > StadtTueren.HalbRahmen + 0.005f && y <= kernOben && FensterPunkt(abtaster, fassade, 0f, q, MathF.Sign(q), y))
                {
                    rahmen++;
                }
            }
        }
        return (fenster, ueber, rahmen);
    }

    /// <summary>
    /// Bildpruefung P12-640 Runde 2 (Filiale Stufe 2): ist um eine Tuer an <paramref name="wand"/> nur glatte Fassade zu sehen, oder
    /// deckt eine Platte das Feld so ab, dass sie an jeder Seite auf glatte Fassade oder die Hausecke trifft? Ohne Fassade true.
    /// </summary>
    public static bool Abdeckbar(IReadOnlyList<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Vector2 wand, Vector2 aussen, float hoehe)
        => Gemerkt("Abdeckbar", stuecke, von, bis, grafik, wand, aussen, hoehe, () => AbdeckbarRechnen(stuecke, von, bis, grafik, wand, aussen, hoehe));

    private static bool AbdeckbarRechnen(IReadOnlyList<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Vector2 wand, Vector2 aussen, float hoehe)
    {
        if (Alt.Value || bis <= von)
        {
            return true;
        }
        var abtaster = new Abtaster(stuecke, von, bis, grafik, i => null, wand, aussen, hoehe);
        if (abtaster.Fassade is not { } fassade)
        {
            return true;
        }
        var enden = (abtaster.Ende(fassade, -1f, hoehe), abtaster.Ende(fassade, 1f, hoehe));
        return Auswerten(abtaster, fassade, abtaster.SockelOben(fassade, hoehe), 0f, hoehe, enden).Ok;
    }

    /// <summary>
    /// Weisung P12-640: Verschiebung laengs der Wand fuer eine selbst gezeichnete Tuer. 0, wenn an Nicos Punkt das Tuerfeld sauber ist
    /// oder mit einer Platte sauber wird und der Rahmen mindestens <see cref="Rand"/> von Ecke und Pfeiler bleibt. Sonst die naechste
    /// Stelle (bis <see cref="MaxVersatz"/>), an der beides gilt (Chat-Funde Filiale Stufe 2 und Zuhause Zweizimmer: Tuer im
    /// Schaufenster bzw. zwischen Saeule und Fensterrahmen). Gibt es keine, nur so weit, dass sie von der Ecke wegkommt.
    /// </summary>
    public static float Stelle(IReadOnlyList<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Vector2 wand, Vector2 aussen, float hoehe)
        => Gemerkt("Stelle", stuecke, von, bis, grafik, wand, aussen, hoehe, () => StelleRechnen(stuecke, von, bis, grafik, wand, aussen, hoehe));

    private static float StelleRechnen(IReadOnlyList<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Vector2 wand, Vector2 aussen, float hoehe)
    {
        if (Alt.Value || bis <= von)
        {
            return 0f;
        }
        var abtaster = new Abtaster(stuecke, von, bis, grafik, i => null, wand, aussen, hoehe);
        if (abtaster.Fassade is not { } fassade)
        {
            return 0f;
        }
        var links = abtaster.Ende(fassade, -1f, hoehe);
        var rechts = abtaster.Ende(fassade, 1f, hoehe);
        var min = StadtTueren.HalbRahmen + Rand;
        if (links + rechts < 2 * min)
        {
            return 0f;
        }
        var ecke = Math.Clamp(0f, min - links, rechts - min);
        var sockel = abtaster.SockelOben(fassade, hoehe);
        for (var i = 0; i <= (int)MathF.Round(MaxVersatz / 0.02f) * 2; i++)
        {
            // 0, +0,02, -0,02, +0,04, ... (gleich weit: zuerst zur Seite der Ecken-Verschiebung)
            var schritt = ((i + 1) / 2) * 0.02f;
            var s = i == 0 ? ecke : ecke + ((i % 2 == 1) == (ecke >= 0f) ? schritt : -schritt);
            if (s < min - links - 0.0001f || s > rechts - min + 0.0001f || MathF.Abs(s) > MaxVersatz + 0.0001f)
            {
                continue;
            }
            if (Auswerten(abtaster, fassade, sockel, s, hoehe, (links, rechts)).Ok)
            {
                return s;
            }
        }
        return ecke;
    }

    /// <summary>Tastet die Fassade eines Hauses von vorn ab (Strahlen quer zur Wand); seitlich q, Hoehe y, Tiefe hinter dem Wandpunkt.</summary>
    public sealed class Abtaster
    {
        private readonly List<(Vector2 A, Vector2 B, Vector2 C, float Da, float Db, float Dc, Vector3 Farbe, bool Dach)> _dreiecke = [];

        /// <summary>Haeufigste Tiefe der Fassade (Mitte der Tuerhoehe, 1,4 zu jeder Seite), null ohne Treffer.</summary>
        public float? Fassade { get; }

        /// <summary>
        /// Farbe der Waende des Hauses: wie <see cref="Netz.HausMarkieren"/> die Fassade fuer die Wandtextur bestimmt (Flaeche je Farbe,
        /// auf 1/50 gerundet, mit allen Farben bis 0,13 daneben), ohne Glas und Leuchten; null ohne Wand.
        /// </summary>
        public Vector3? Wandfarbe { get; }

        public Abtaster(IReadOnlyList<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Func<int, GrafikModell?> gezeichnet,
            Vector2 wand, Vector2 aussen, float hoehe)
        {
            var quer = new Vector2(-aussen.Y, aussen.X);
            var histogramm = new Dictionary<Vector3, float>();
            static float Hell(Vector3 f) => (0.2126f * f.X) + (0.7152f * f.Y) + (0.0722f * f.Z);
            for (var i = von; i < bis; i++)
            {
                if (grafik.Modell(stuecke[i].Name) is not { } gm)
                {
                    continue;
                }
                var farben = gezeichnet(i) ?? gm;
                for (var d = 0; d < gm.Dreiecke; d++)
                {
                    var (a, b, c) = StadtTueren.Ecken(gm, d, stuecke[i].Lage);
                    var n = Vector3.Cross(b - a, c - a);
                    var f = farben.Farbe(d);
                    if (n.Length() > 1e-9f && MathF.Abs(n.Y / n.Length()) < 0.3f && f.X < 1.5f && f.Y < 1.5f && Hell(f) >= 0.1f && !StadtTueren.IstGlas(f))
                    {
                        var k = new Vector3(MathF.Round(f.X * 50) / 50, MathF.Round(f.Y * 50) / 50, MathF.Round(f.Z * 50) / 50);
                        histogramm[k] = histogramm.GetValueOrDefault(k) + (n.Length() / 2);
                    }
                    (Vector2 P, float D) L(Vector3 p)
                    {
                        var r = new Vector2(p.X, p.Z) - wand;
                        return (new Vector2(Vector2.Dot(r, quer), p.Y), -Vector2.Dot(r, aussen));
                    }
                    var (la, da) = L(a);
                    var (lb, db) = L(b);
                    var (lc, dc) = L(c);
                    var qMin = MathF.Min(la.X, MathF.Min(lb.X, lc.X));
                    var qMax = MathF.Max(la.X, MathF.Max(lb.X, lc.X));
                    var yMin = MathF.Min(la.Y, MathF.Min(lb.Y, lc.Y));
                    var dMin = MathF.Min(da, MathF.Min(db, dc));
                    var dMax = MathF.Max(da, MathF.Max(db, dc));
                    if (qMax < -2.2f || qMin > 2.2f || yMin > hoehe + 1.4f || dMax < -1.5f || dMin > 1.5f)
                    {
                        continue;
                    }
                    // schraeg oder liegend (Dach, Traufe): gehoert nicht zur Fassade
                    _dreiecke.Add((la, lb, lc, da, db, dc, farben.Farbe(d), n.Length() > 1e-9f && MathF.Abs(n.Y / n.Length()) >= 0.3f));
                }
            }
            var tiefen = new Dictionary<int, int>();
            for (var q = -1.4f; q <= 1.4f; q += 0.05f)
            {
                if (Blick(q, hoehe * 0.6f) is { } b)
                {
                    var k = (int)MathF.Round(b.Tiefe * 100);
                    tiefen[k] = tiefen.GetValueOrDefault(k) + 1;
                }
            }
            Fassade = tiefen.Count > 0 ? tiefen.OrderByDescending(k => k.Value).ThenBy(k => k.Key).First().Key / 100f : null;
            Wandfarbe = histogramm.Count == 0 ? null
                : histogramm.Keys.OrderByDescending(k => histogramm.Where(h => Vector3.Distance(h.Key, k) <= 0.13f).Sum(h => (double)h.Value))
                    .ThenBy(k => k.X).ThenBy(k => k.Y).ThenBy(k => k.Z).First();
        }

        /// <summary>Erster Treffer von vorn an (q, y): Tiefe hinter dem Wandpunkt und Farbe, wie gezeichnet.</summary>
        public (float Tiefe, Vector3 Farbe, bool Dach)? Blick(float q, float y)
        {
            (float, Vector3, bool)? best = null;
            var p = new Vector2(q, y);
            foreach (var (a, b, c, da, db, dc, farbe, dach) in _dreiecke)
            {
                var v0 = b - a;
                var v1 = c - a;
                var v2 = p - a;
                var den = (v0.X * v1.Y) - (v1.X * v0.Y);
                if (MathF.Abs(den) < 1e-10f)
                {
                    continue;
                }
                var u = ((v2.X * v1.Y) - (v1.X * v2.Y)) / den;
                var w = ((v0.X * v2.Y) - (v2.X * v0.Y)) / den;
                if (u < -1e-5f || w < -1e-5f || u + w > 1.00001f)
                {
                    continue;
                }
                var d = da + (u * (db - da)) + (w * (dc - da));
                if (d >= -1.5f && (best is null || d < best.Value.Item1))
                {
                    best = (d, farbe, dach);
                }
            }
            return best;
        }

        /// <summary>
        /// Abstand vom Wandpunkt laengs der Fassade bis zu ihrem Ende in Richtung <paramref name="richtung"/> (+1 oder -1 quer): dort
        /// trifft der Blick von vorn auf 0,3 und 0,6 der Tuerhoehe nichts mehr oder nur etwas weit hinter der Fassade (Hausecke) oder
        /// mehr als <see cref="WeitVor"/> vor ihr (Vorbau, Pfeiler, Saeule). Hoechstens <paramref name="weit"/>.
        /// </summary>
        public float Ende(float fassade, float richtung, float hoehe, float weit = 3f)
        {
            // Ende auch, wo etwas weit vor der Fassade steht (Pfeiler, Saeule; Chat-Fund Zuhause Zweizimmer: Tuer klebt an der Saeule)
            bool Fassadenteil(float q, float y) => Blick(q, y) is { } b && b.Tiefe <= fassade + EndeTiefe && b.Tiefe >= fassade - WeitVor;
            for (var s = 0f; s <= weit; s += 0.01f)
            {
                if (!Fassadenteil(richtung * s, hoehe * 0.3f) && !Fassadenteil(richtung * s, hoehe * 0.6f))
                {
                    return s;
                }
            }
            return weit;
        }

        /// <summary>
        /// Oberkante des Sockels (Band unten, das nicht auf der Fassade liegt): je Spalte der Fassade bis 1,5 neben der Tuer, die auf
        /// halber Hoehe glatt ist, die Hoehe, ab der sie von unten an glatt ist; der Mittelwert dieser Spalten (Median). 0 ohne Sockel.
        /// </summary>
        /// <summary>
        /// A 1.56.1 (GP-71): unterste Hoehe zwischen <paramref name="von"/> und <paramref name="bis"/>, in der neben dem Feld (bis 1,5 zu
        /// jeder Seite) mindestens 80 % der getroffenen Stellen kein Glas sind und eine andere Farbe als die Wand haben (Band zwischen den
        /// Geschossen, Gesims); dort endet die Platte knapp darunter. Null, wenn es kein solches Band gibt.
        /// </summary>
        public float? Band(float fassade, Vector3 wand, float von, float bis, float q1, float q2)
        {
            for (var y = von; y <= bis; y += 0.01f)
            {
                int alle = 0, anders = 0;
                for (var q = q1 - 1.5f; q <= q2 + 1.5f; q += 0.05f)
                {
                    if (q > q1 - 0.05f && q < q2 + 0.05f)
                    {
                        continue;
                    }
                    if (Blick(q, y) is { } b && !b.Dach && b.Tiefe >= fassade - WeitVor && b.Tiefe <= fassade + EndeTiefe)
                    {
                        alle++;
                        if (!StadtTueren.IstGlas(b.Farbe) && Vector3.Distance(b.Farbe, wand) > 0.1f)
                        {
                            anders++;
                        }
                    }
                }
                if (alle >= 6 && anders >= alle * 0.8f)
                {
                    return y - 0.005f;
                }
            }
            return null;
        }

        /// <summary>
        /// A 1.56.1 (GP-71): Sockel, der nur durch die Farbe (nicht durch die Tiefe) von der Wand abgesetzt ist: Hoehe (Mittel der Spalten
        /// neben dem Feld, ab der die Wandfarbe beginnt) und seine Farbe. Null ohne solchen Sockel.
        /// </summary>
        public (float Hoehe, Vector3 Farbe)? FarbSockel(float fassade, Vector3 wand, float q1, float q2)
        {
            var hoehen = new List<float>();
            var farben = new Dictionary<Vector3, int>();
            for (var q = q1 - 1.5f; q <= q2 + 1.5f; q += 0.05f)
            {
                if (q > q1 - 0.05f && q < q2 + 0.05f || Blick(q, 0.01f) is not { } unten || unten.Dach || MathF.Abs(unten.Tiefe - fassade) > WeitVor
                    || StadtTueren.IstGlas(unten.Farbe))
                {
                    continue;
                }
                var y = 0.01f;
                while (y <= 0.35f && !(Blick(q, y) is { } b && Vector3.Distance(b.Farbe, wand) <= 0.1f))
                {
                    y += 0.01f;
                }
                if (y <= 0.35f)
                {
                    hoehen.Add(y - 0.005f);
                    var k = new Vector3(MathF.Round(unten.Farbe.X * 50) / 50, MathF.Round(unten.Farbe.Y * 50) / 50, MathF.Round(unten.Farbe.Z * 50) / 50);
                    farben[k] = farben.GetValueOrDefault(k) + 1;
                }
            }
            if (hoehen.Count < 4)
            {
                return null;
            }
            hoehen.Sort();
            var mitte = hoehen[hoehen.Count / 2];
            return mitte < 0.015f ? null : (mitte, farben.OrderByDescending(f => f.Value).ThenBy(f => f.Key.X).ThenBy(f => f.Key.Y).ThenBy(f => f.Key.Z).First().Key);
        }

        public float SockelOben(float fassade, float hoehe)
        {
            var werte = new List<float>();
            for (var q = -1.5f; q <= 1.5f; q += 0.1f)
            {
                if (MathF.Abs(q) < StadtTueren.HalbRahmen + Rand || Blick(q, hoehe * 0.6f) is not { } m || MathF.Abs(m.Tiefe - fassade) > Glatt)
                {
                    continue;
                }
                var y = 0.01f;
                while (y <= 0.35f && !(Blick(q, y) is { } b && MathF.Abs(b.Tiefe - fassade) <= Glatt))
                {
                    y += 0.01f;
                }
                if (y <= 0.35f)
                {
                    werte.Add(y - 0.01f);
                }
            }
            if (werte.Count == 0)
            {
                return 0f;
            }
            werte.Sort();
            var mitte = werte[werte.Count / 2];
            return mitte < 0.015f ? 0f : mitte;
        }

        /// <summary>
        /// Farbe der glatten Fassade (haeufigste Farbe aller glatten Stellen bis 1,5 neben dem Feld, ueber dem Sockel) und des Sockels
        /// (haeufigste Farbe unten an denselben Spalten).
        /// </summary>
        public (Vector3 Wand, Vector3 Sockel) Farben(float q1, float q2, float fassade, float sockel, float hoehe)
        {
            var zaehler = new Dictionary<Vector3, int>();
            var sockelZaehler = new Dictionary<Vector3, int>();
            var sockelLinks = new List<Vector3>();
            var sockelRechts = new List<Vector3>();
            static Vector3 Runden(Vector3 f) => new(MathF.Round(f.X * 50) / 50, MathF.Round(f.Y * 50) / 50, MathF.Round(f.Z * 50) / 50);
            static float Hell(Vector3 f) => (0.2126f * f.X) + (0.7152f * f.Y) + (0.0722f * f.Z);
            static bool Wandartig(Vector3 f) => f.X < 1.5f && f.Y < 1.5f && Hell(f) >= 0.1f && !StadtTueren.IstGlas(f);
            for (var q = q1 - 1.5f; q <= q2 + 1.5f; q += 0.05f)
            {
                if (q > q1 - 0.02f && q < q2 + 0.02f)
                {
                    continue;
                }
                for (var y = sockel + 0.03f; y <= hoehe + 0.2f; y += 0.04f)
                {
                    if (Blick(q, y) is { } b && MathF.Abs(b.Tiefe - fassade) <= Glatt && Wandartig(b.Farbe))
                    {
                        zaehler[Runden(b.Farbe)] = zaehler.GetValueOrDefault(Runden(b.Farbe)) + 1;
                    }
                }
                if (sockel > 0.005f && Blick(q, sockel / 2) is { } s && Blick(q, sockel + 0.03f) is { } o && MathF.Abs(o.Tiefe - fassade) <= Glatt
                    && Wandartig(s.Farbe))
                {
                    sockelZaehler[Runden(s.Farbe)] = sockelZaehler.GetValueOrDefault(Runden(s.Farbe)) + 1;
                    if (MathF.Abs(s.Tiefe - fassade) <= WeitVor)
                    {
                        (q < q1 ? sockelLinks : sockelRechts).Add(Runden(s.Farbe));
                    }
                }
            }
            // wie Netz.HausMarkieren: die Farbe mit den meisten Treffern bis 0,13 daneben (Farbverlauf eines Modells zaehlt zusammen)
            static Vector3? Haeufigste(Dictionary<Vector3, int> z) => z.Count == 0 ? null
                : z.Keys.OrderByDescending(k => z.Where(h => Vector3.Distance(h.Key, k) <= 0.13f).Sum(h => h.Value))
                    .ThenBy(k => k.X).ThenBy(k => k.Y).ThenBy(k => k.Z).First();
            var wandFarbe = Haeufigste(zaehler) ?? Wandfarbe ?? new Vector3(0.56f, 0.57f, 0.6f);
            // Bildpruefung P12-640 Runde 4 (Zuhause Loft: dunkle Sockelplatte neben der Tuer in der Farbe des Pflanzkastens davor): ein
            // Sockel laeuft an der Fassade entlang; seine Farbe zaehlt nur, wenn man sie links und rechts neben dem Feld hoechstens
            // WeitVor vor oder hinter der Fassade sieht
            var sockelFarbe = Haeufigste(sockelZaehler);
            if (!SockelAlt.Value && sockelFarbe is { } sf
                && !(sockelLinks.Any(f => Vector3.Distance(f, sf) <= 0.13f) && sockelRechts.Any(f => Vector3.Distance(f, sf) <= 0.13f)))
            {
                sockelFarbe = null;
            }
            return (wandFarbe, sockelFarbe ?? wandFarbe);
        }
    }
}
