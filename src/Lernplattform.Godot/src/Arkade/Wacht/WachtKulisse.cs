using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Kulisse als Bilder statt Dreiecke (Nico 28.12., Weisung ARK-104/107): Nischen, Fenster, Gewoelbegaenge, Ranken, Bruchsteine, Gras und die Seiten von
/// Sarg, Regal, Altar und Truhe. Alle Bilder liegen in zwei Ebenen des Bildstapels der Halle und kosten darum keinen Aufruf. Nie fuer Held und Gegner.
/// Die Bilder sind aus der Richtung der festen Spielkamera aufgenommen (werkzeug/neu/erzeuge_kulisse.py): Tiefe und Verdeckung stimmen, obwohl es nur
/// zwei Dreiecke sind. An der Westwand steht dasselbe Bild gespiegelt.
/// </summary>
public static class WachtKulisse
{
    /// <summary>Ein Bild: Ebene in <see cref="WachtNetz"/>, Ausschnitt im Bildstapel (Anteile) und Groesse in Metern.</summary>
    public readonly record struct Stueck(int Ebene, Rect2 Ort, float Breit, float Hoch)
    {
        /// <summary>Ausschnitt, Anteile von links und von unten.</summary>
        public Stueck Teil(float links, float rechts, float unten, float oben) => new(Ebene,
            new Rect2(Ort.Position.X + (Ort.Size.X * links), Ort.Position.Y + (Ort.Size.Y * (1 - oben)), Ort.Size.X * (rechts - links), Ort.Size.Y * (oben - unten)),
            Breit * (rechts - links), Hoch * (oben - unten));
    }

    /// <summary>Nur zum Pruefen: <c>--wacht-ohne-kulisse</c> laesst Nischen, Gaenge und die Bilder auf den Dingen weg.</summary>
    public static readonly bool Aus = OS.GetCmdlineUserArgs().Contains("--wacht-ohne-kulisse");

    private static readonly Dictionary<(string Name, int Abschnitt), Stueck> Alle = [];

    private static readonly string[][] AnDerMauer = [["k_nische", "k_fenster"], ["g_grabnische", "g_loewe"], ["s_nische", "s_gitter"]];

    /// <summary>Liest daten/wacht_kulisse.json (schreibt packe_kulisse.py): je Bild und Abschnitt Ebene und Ausschnitt.</summary>
    public static void Lesen(string json)
    {
        Alle.Clear();
        using var d = JsonDocument.Parse(json);
        foreach (var s in d.RootElement.EnumerateObject())
        {
            var masse = s.Value.GetProperty("masse");
            foreach (var a in s.Value.EnumerateObject().Where(a => a.Name != "masse"))
            {
                var z = a.Value.EnumerateArray().Select(q => q.GetSingle()).ToArray();
                // Stapel-Ebene 3 und 4 heissen im Netz 5 und 6 (3 und 4 sind dort einfarbig und Glut)
                Alle[(s.Name, a.Name[0] - '0')] = new Stueck((int)z[0] + 2, new Rect2(z[1], z[2], z[3], z[4]), masse[0].GetSingle(), masse[1].GetSingle());
            }
        }
    }

    /// <summary>Bild, das es nur in einem Abschnitt gibt (k_ Kloster, g_ Gruft, s_ Glutschlund).</summary>
    public static Stueck Bild(string name) => Alle[(name, "kgs".IndexOf(name[0]))];

    /// <summary>Bild, das es je Abschnitt gibt: Gang, Haufen an der Mauer und Schutt mitten im Raum.</summary>
    public static Stueck Bild(string art, int abschnitt) => Alle[("kgs"[abschnitt] + "_" + art, abschnitt)];

    /// <summary>
    /// Wo eine Nische oder ein Fenster steht: an hohen Mauern ohne Tuer, nichts davor, nicht auf dem Podest, nie zwei nebeneinander. Eigene Zufallsreihe, damit
    /// Ranken und Gras stehen bleiben, wo sie waren.
    /// </summary>
    public static Dictionary<(int I, int J, WachtSeite Seite), string> Nischen(WachtPlan p)
    {
        var aus = new Dictionary<(int, int, WachtSeite), string>();
        if (Aus) { return aus; }
        var w = new Random((p.Breite * 15485863) ^ (p.Tiefe * 32452843) ^ (p.Stufe * 131) ^ p.Dinge.Count);
        bool Frei(int i, int j) => p.Innen(i, j) && !p.Grube.Contains((i, j)) && !p.Treppe.Contains((i, j)) && !p.Innenwand.Contains((i, j)) && !p.Hoch.Contains((i, j))
            && !p.Tueren.Any(t => t.I == i && t.J == j) && !p.Dinge.Any(d => d.I == i && d.J == j && d.Art is not ("aschling" or "fresser" or "boss")) && !p.Saeulen.Any(s => s.I == i && s.J == j);
        var nr = w.Next(2);
        for (var i = 0; i < p.Breite; i++)
        {
            for (var j = 0; j < p.Tiefe; j++)
            {
                if (!Frei(i, j)) { continue; }
                foreach (var (offen, seite, davor) in new[] { (!p.Innen(i, j - 1), WachtSeite.N, (i - 1, j, WachtSeite.N)), (!p.Innen(i - 1, j), WachtSeite.W, (i, j - 1, WachtSeite.W)) })
                {
                    if (!offen || aus.ContainsKey(davor) || w.NextSingle() > 0.6f) { continue; }
                    aus[(i, j, seite)] = AnDerMauer[p.Abschnitt][nr++ % 2];
                }
            }
        }
        return aus;
    }

    /// <summary>Bild flach an der Mauer ueber eine ganze Zelle.</summary>
    public static void AnMauer(WachtNetz n, Stueck s, Vector3 eck, Vector3 laengs, Vector3 vorn) => n.Bild(s, eck + (vorn * 0.02f), laengs * s.Breit, Vector3.Up * s.Hoch, vorn);

    /// <summary>
    /// Haufen an der Mauer: aufgenommen auf einer stehenden Ebene an seiner vorderen Kante, gelegt auf die schraege Flaeche von dort zur Mauer hinauf. Jeder
    /// Bildpunkt rueckt dabei nur laengs der Blickrichtung, das Bild bleibt also gleich, aber der Held verdeckt den Haufen, wo er wirklich davor steht.
    /// </summary>
    /// <param name="tief">Tiefe des Haufens im Bild (vor der Verkleinerung), <paramref name="berg"/> seine Hoehe an der Mauer.</param>
    public static void Angelehnt(WachtNetz n, Stueck s, Vector3 mitte, Vector3 laengs, Vector3 vorn, float tief, float berg, float mass)
    {
        var (a, b) = (MathF.Cos(Neigung) * MathF.Sqrt(0.5f), MathF.Sin(Neigung));
        var flach = tief / berg;
        // Weg von der stehenden Ebene bis zur schraegen, je Meter Bildhoehe
        var weg = flach / (a + (flach * b));
        var hoch = (Vector3.Up * (1 - (weg * b))) - (laengs * (weg * a)) - (vorn * (weg * a));
        // im Bild steht der Haufen links der Mitte (Aufnahme: breit / 2 - tief * 0,45)
        var links = mitte - (laengs * (mass * ((s.Breit / 2) - (tief * 0.45f)))) + (vorn * (mass * tief));
        n.Bild(s, links + (Vector3.Up * 0.004f), laengs * (s.Breit * mass), hoch * (s.Hoch * mass), vorn);
    }

    /// <summary>
    /// Haufen mitten im Raum: quer zur Kamera aufgenommen, gelegt auf eine flache Schraege von seiner vorderen Kante zum hinteren Rand. Wer darin steht,
    /// verschwindet nur bis zum Knoechel, wer davor steht, verdeckt ihn.
    /// </summary>
    private static void Liegend(WachtNetz n, Stueck s, Vector3 o, float mass, bool gespiegelt)
    {
        const float Tief = 0.92f, Berg = 0.28f;
        var vorn = new Vector3(1, 0, 1).Normalized();
        var laengs = new Vector3(1, 0, -1).Normalized() * (gespiegelt ? -1 : 1);
        var weg = Tief / Berg / (MathF.Cos(Neigung) + (Tief / Berg * MathF.Sin(Neigung)));
        var hoch = (Vector3.Up * (1 - (weg * MathF.Sin(Neigung)))) - (vorn * (weg * MathF.Cos(Neigung)));
        n.Bild(s, o - (laengs * (s.Breit / 2 * mass)) + (vorn * (Tief / 2 * mass)) + (Vector3.Up * 0.004f), laengs * (s.Breit * mass), hoch * (s.Hoch * mass), vorn);
    }

    /// <summary>Stehendes Bild (Gras, Farn) mit dem Fuss der Pflanze bei <paramref name="o"/>, wahlweise gespiegelt wie an der Westwand.</summary>
    public static void Stehend(WachtNetz n, Stueck s, Vector3 o, float mass, bool gespiegelt)
    {
        // Aufnahme: Fuss der Pflanze 0,28 m von links und 0,13 m hinter der Ebene
        var (laengs, vorn) = gespiegelt ? (Vector3.Back, Vector3.Right) : (Vector3.Right, Vector3.Back);
        n.Bild(s, o - (laengs * (0.28f * mass)) + (vorn * (0.13f * mass)), laengs * (s.Breit * mass), Vector3.Up * (s.Hoch * mass), vorn);
    }

    /// <summary>Bilder auf den Seiten von Sarg, Grab, Regal, Altar und Truhe, dazu der Schutt; der Kasten darunter bleibt (Schatten, Kanten).</summary>
    public static void Ding(WachtNetz n, WachtRaum.Ding d, float hoehe, int abschnitt)
    {
        if (Aus) { return; }
        var dreh = new Basis(Vector3.Up, d.Drehung);
        var o = new Vector3(d.Ort[0], hoehe, d.Ort[1]);
        Stueck S(string name) => Alle[("d_" + name, abschnitt)];
        // Seite eines Kastens: Richtung nach aussen, Abstand von der Mitte, Breite, von und bis (Hoehe)
        void Seite(Stueck s, Vector3 aus, float weit, float breit, float von, float bis)
        {
            var rechts = Vector3.Up.Cross(aus);
            n.Bild(s, o + (dreh * ((aus * (weit + 0.004f)) - (rechts * (breit / 2)) + (Vector3.Up * von))), dreh * rechts * breit, Vector3.Up * (bis - von), dreh * aus);
        }
        void Oben(Stueck s, float y, float breit, float lang) => n.Bild(s, o + (dreh * new Vector3(-breit / 2, y + 0.004f, lang / 2)), dreh * Vector3.Right * breit, dreh * Vector3.Forward * lang, Vector3.Up);
        switch (d.Teil)
        {
            case "sarg":
                Oben(S("sargdeckel"), 0.68f, 1.0f, 2.0f);
                foreach (var s in new[] { 1f, -1f })
                {
                    Seite(S("sargseite"), Vector3.Right * s, 0.45f, 1.9f, 0, 0.55f);
                    // Kopf und Fuss: die mittleren drei Boegen
                    Seite(S("sargseite").Teil(0.2f, 0.8f, 0, 1), Vector3.Back * s, 0.95f, 0.9f, 0, 0.55f);
                }
                break;
            case "regal":
                // steht frei im Raum: Buecher auf beiden Seiten
                foreach (var s in new[] { 1f, -1f }) { Seite(S("regal"), Vector3.Back * s, 0.25f, 1.6f, 0, 2.0f); }
                break;
            case "altar":
                Oben(S("altartuch"), 1.02f, 1.7f, 1.2f);
                foreach (var s in new[] { 1f, -1f })
                {
                    Seite(S("altarseite"), Vector3.Back * s, 0.5f, 1.5f, 0, 0.9f);
                    Seite(S("altarseite").Teil(0.03f, 0.655f, 0, 1), Vector3.Right * s, 0.75f, 1.0f, 0, 0.9f);
                }
                break;
            case "grab_a":
                // Platte vor dem Stein, dann die Vorderseite des Steins in seiner schiefen Lage
                var grab = new Transform3D(dreh, o);
                n.Bild(S("grabplatte").Teil(0.03f, 0.97f, 0.03f, 0.97f), grab * new Vector3(-0.435f, WachtHalle.GrabPlatte + 0.004f, 0.675f), dreh * Vector3.Right * 0.87f, dreh * Vector3.Forward * 0.9f, Vector3.Up);
                var stein = WachtHalle.Grabstein(grab);
                n.Bild(S("grabstein"), stein * new Vector3(-WachtHalle.SteinHalb, 0, WachtHalle.SteinDick + 0.004f), stein.Basis * Vector3.Right * (WachtHalle.SteinHalb * 2), stein.Basis * Vector3.Up * (WachtHalle.SteinGerade + WachtHalle.SteinHalb), stein.Basis * Vector3.Back);
                break;
            case "schutt":
                Liegend(n, Bild("schutt", abschnitt), o, 1.05f, ((int)(d.Ort[0] + (d.Ort[1] * 3)) & 2) == 0);
                break;
            case "truhe":
                Oben(S("truhe_oben").Teil(0.05f, 0.95f, 0.05f, 0.95f), 0.55f, 0.88f, 0.60f);
                foreach (var s in new[] { 1f, -1f })
                {
                    Seite(S("truhe_vorn").Teil(0.05f, 0.95f, 0, 1), Vector3.Back * s, 0.30f, 0.88f, 0, 0.55f);
                    Seite(S("truhe_seite").Teil(0.05f, 0.95f, 0, 1), Vector3.Right * s, 0.44f, 0.60f, 0, 0.55f);
                }
                break;
            case "truhe_offen":
                foreach (var s in new[] { 1f, -1f })
                {
                    Seite(S("truhe_vorn").Teil(0.05f, 0.95f, 0, 0.76f), Vector3.Back * s, 0.28f, 0.84f, 0, 0.42f);
                    Seite(S("truhe_seite").Teil(0.05f, 0.95f, 0, 0.76f), Vector3.Right * s, 0.42f, 0.56f, 0, 0.42f);
                }
                // der hochgeklappte Deckel behaelt sein Bild, von vorn und von hinten
                Seite(S("truhe_oben").Teil(0.05f, 0.95f, 0.05f, 0.95f), Vector3.Back, -0.28f, 0.88f, 0.42f, 0.98f);
                Seite(S("truhe_oben").Teil(0.05f, 0.95f, 0.05f, 0.95f), Vector3.Forward, 0.40f, 0.88f, 0.42f, 0.98f);
                break;
            default:
                break;
        }
    }

    /// <summary>Neigung der Spielkamera (WachtBild), aus der die Bilder aufgenommen sind.</summary>
    private const float Neigung = 46 * MathF.PI / 180;
}
