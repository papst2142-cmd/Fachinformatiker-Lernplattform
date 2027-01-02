using System.Globalization;

namespace Lernplattform.GodotTeil;

/// <summary>Welcher Teil des einen Programms gerade vorn ist: die Lernplattform (Start, Lernen, Pruefungen, Rechner, Optionen, alle
/// Lernseiten) oder ein Spiel (Stadt, Arkade).</summary>
public enum Bereich
{
    Lernen,
    Spiel,
}

/// <summary>Rechteck in Bildpunkten des Bildschirms (links, oben, Breite, Hoehe).</summary>
public readonly record struct Flaeche(double X, double Y, double B, double H)
{
    public bool Schneidet(Flaeche o) => B > 0 && H > 0 && o.B > 0 && o.H > 0
        && X < o.X + o.B && o.X < X + B && Y < o.Y + o.H && o.Y < Y + H;

    /// <summary>Auf ganze Bildpunkte gerundet (jede Kante fuer sich): Godot zeichnet nur ganze Bildpunkte; ein Teil, das rechnerisch
    /// bei 1852,0001 endet, beruehrt eine Leiste ab 1852 nur (Lauf 52513240831, Regel Vergleiche nach Bildpunkt-Rundung).</summary>
    public Flaeche Gerundet()
    {
        double l = Math.Round(X), o = Math.Round(Y), r = Math.Round(X + B), u = Math.Round(Y + H);
        return new Flaeche(l, o, r - l, u - o);
    }

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{X:0},{Y:0},{B:0},{H:0}");
}

/// <summary>
/// A 1.68.2 (Weisungen EE-W49/EE-W49a, Nico 29.12.2026 12:12/12:16: "die Lern-App ... ist immer am Handy in Hochformat gewesen";
/// Ursache Meldung EE-34a): Ausrichtung und Systemleisten je Bereich, 1:1 wie die Activity der alten App
/// (<c>src/Lernplattform.Android/MainActivity.cs</c>, <c>Vollbild.Geraet</c>, bis A 1.67.x):
/// <list type="bullet">
/// <item>Lernplattform am Handy: <c>RequestedOrientation = Unspecified</c> (folgt dem Geraet, hochgehalten Hochformat), Systemleisten
/// sichtbar (ausser mit dem Schalter "Vollbild" der Optionen), nichts unter der Kamera-Aussparung.</item>
/// <item>Spiel (Stadt, Arkade): <c>SensorLandscape</c>, Systemleisten aus, Bild bis in die Aussparung (Spielseite haelt ihre Knoepfe
/// selbst im sicheren Bereich).</item>
/// <item>Tablet: Lernplattform quer wie der PC (Weisung EE-W49 Punkt 2 "Tablet: wie heute", EE-W49a Punkt 2 "Tablet = genau wie PC
/// (quer)").</item>
/// </list>
/// Bis A 1.68.1 stand fuer das ganze Programm <c>window/handheld/orientation=4</c> (nur quer) und Vollbild in <c>project.godot</c>; das
/// galt seit A 1.55.0 nur fuer das Spiel und wurde mit A 1.68.0 nicht angepasst. Reines C#, damit <c>GodotAusrichtungTests</c> es prueft.
/// </summary>
public static class GeraetAnsicht
{
    /// <summary>Android <c>ActivityInfo.SCREEN_ORIENTATION_UNSPECIFIED</c> (die alte App im Lernteil).</summary>
    public const int Unspecified = -1;

    /// <summary>Android <c>ActivityInfo.SCREEN_ORIENTATION_SENSOR_LANDSCAPE</c> (die alte App im Spiel).</summary>
    public const int SensorLandscape = 6;

    /// <summary>
    /// Ab dieser kleinsten Breite (in Punkten, dp = Bildpunkte / Dichte * 160) ist das Geraet ein Tablet. Die groessten Handys haben
    /// rund 480 dp (Galaxy S24 Ultra 384 dp), die kleinsten Tablets (7 Zoll, 1280 x 800) ab rund 533 dp; die Grenze liegt dazwischen,
    /// damit Nicos Lenovo TB311FU (1280 x 800) sicher als Tablet gilt, auch wenn Android dort mit 1,5-facher Dichte rechnet.
    /// </summary>
    public const double TabletAbDp = 520;

    /// <summary>Kleinste Breite des Bildschirms in dp (Android rechnet mit dpi / 160).</summary>
    public static double KleinsteDp(int breitePx, int hoehePx, int dpi) => Math.Min(breitePx, hoehePx) / (dpi > 0 ? dpi / 160.0 : 1);

    public static bool IstTablet(int breitePx, int hoehePx, int dpi) => KleinsteDp(breitePx, hoehePx, dpi) >= TabletAbDp;

    /// <summary>Gewuenschte Ausrichtung der Activity: Lernplattform am Handy folgt dem Geraet, sonst fest quer.</summary>
    public static int Ausrichtung(Bereich bereich, bool tablet) => bereich == Bereich.Lernen && !tablet ? Unspecified : SensorLandscape;

    /// <summary>
    /// A 1.68.3 (Weisung EE-W51 Fund 1): Fenster durchscheinend wie die Activity der alten App (Thema "MyTheme.Main" mit
    /// windowIsTranslucent): in der Lernplattform ja (Taskleiste am Tablet schwarz, Streifen neben der Kamera-Aussparung wie alt), im
    /// Spiel nein (die alte App startete das Spiel in einer eigenen, deckenden Activity).
    /// </summary>
    public static bool Durchscheinend(Bereich bereich) => bereich == Bereich.Lernen;

    /// <summary>Systemleisten aus: im Spiel immer, in der Lernplattform nur mit dem Schalter "Vollbild" (wie <c>Vollbild.Setzen</c>).</summary>
    public static bool LeistenAus(Bereich bereich, bool vollbildSchalter) => bereich == Bereich.Spiel || vollbildSchalter;

    /// <summary>
    /// Raender (links, oben, rechts, unten), um die die Lernplattform von der sicheren Flaeche wegbleibt: im Vollbild (Leisten aus)
    /// liefert Godot die Flaeche ohne Kamera-Aussparung (<c>DisplayServer.GetDisplaySafeArea</c>); seit A 1.69.1 (Export
    /// <c>edge_to_edge=true</c>, EE-39a F1) mit sichtbaren Leisten die Flaeche ohne Leisten und Aussparung. Im Spiel nie (die Stadt
    /// zeichnet bis an den Rand wie die alte App).
    /// </summary>
    public static (double Links, double Oben, double Rechts, double Unten) Raender(Bereich bereich, Flaeche fenster, Flaeche sicher)
    {
        if (bereich == Bereich.Spiel || sicher.B <= 0 || sicher.H <= 0)
        {
            return (0, 0, 0, 0);
        }
        return (Math.Max(0, sicher.X - fenster.X), Math.Max(0, sicher.Y - fenster.Y),
            Math.Max(0, fenster.X + fenster.B - (sicher.X + sicher.B)), Math.Max(0, fenster.Y + fenster.H - (sicher.Y + sicher.H)));
    }

    /// <summary>
    /// Sperrflaechen des Bildschirms: jede Kamera-Aussparung und jede sichtbare Systemleiste (als Band am Rand, Breite = Einsatz).
    /// </summary>
    public static List<Flaeche> Sperrflaechen(Flaeche bildschirm, IEnumerable<Flaeche> aussparungen, double links, double oben, double rechts, double unten)
    {
        var liste = aussparungen.Where(a => a.B > 0 && a.H > 0).ToList();
        if (oben > 0)
        {
            liste.Add(new Flaeche(bildschirm.X, bildschirm.Y, bildschirm.B, oben));
        }
        if (unten > 0)
        {
            liste.Add(new Flaeche(bildschirm.X, bildschirm.Y + bildschirm.H - unten, bildschirm.B, unten));
        }
        if (links > 0)
        {
            liste.Add(new Flaeche(bildschirm.X, bildschirm.Y, links, bildschirm.H));
        }
        if (rechts > 0)
        {
            liste.Add(new Flaeche(bildschirm.X + bildschirm.B - rechts, bildschirm.Y, rechts, bildschirm.H));
        }
        return liste;
    }

    /// <summary>
    /// Waechter "kein Text und kein Knopf unter Kamera-Aussparung oder Systemleisten": alle Teile der Oberflaeche (ausser dem
    /// Hintergrund, der das ganze Fenster fuellt), die eine Sperrflaeche schneiden.
    /// </summary>
    public static List<(string Name, Flaeche Teil)> Schnitte(IEnumerable<(string Name, Flaeche Teil)> teile, IReadOnlyList<Flaeche> sperr, Flaeche fenster)
    {
        var funde = new List<(string, Flaeche)>();
        foreach (var (name, teil) in teile)
        {
            if (teil.B >= fenster.B - 0.5 && teil.H >= fenster.H - 0.5)
            {
                continue;   // Hintergrund des ganzen Fensters
            }
            var punkte = teil.Gerundet();
            if (sperr.Any(f => punkte.Schneidet(f.Gerundet())))
            {
                funde.Add((name, teil));
            }
        }
        return funde;
    }

    /// <summary>
    /// Liest die Zeile des Android-Plugins (<c>LernUpdate.flaeche</c>): Schluessel=Wert durch Leerzeichen getrennt, Rechtecke
    /// "x,y,b,h", mehrere durch ";".
    /// </summary>
    public static Dictionary<string, string> Lesen(string zeile)
    {
        var werte = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var teil in zeile.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var i = teil.IndexOf('=', StringComparison.Ordinal);
            if (i > 0)
            {
                werte[teil[..i]] = teil[(i + 1)..];
            }
        }
        return werte;
    }

    public static List<Flaeche> Rechtecke(string? wert)
    {
        var liste = new List<Flaeche>();
        foreach (var r in (wert ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var z = r.Split(',');
            if (z.Length == 4 && z.All(s => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out _)))
            {
                liste.Add(new Flaeche(D(z[0]), D(z[1]), D(z[2]), D(z[3])));
            }
        }
        return liste;
    }

    public static double Zahl(Dictionary<string, string> werte, string schluessel)
        => werte.TryGetValue(schluessel, out var s) && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0;

    private static double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);
}
