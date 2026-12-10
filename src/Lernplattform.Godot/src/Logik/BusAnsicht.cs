using System.Numerics;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 3 Welle 3a T2 (Teil P3-B, Plan P3 Abschnitt 1 "Bus"): Lagen der Busse fuer den Godot-Teil, genau wie die App sie zeichnet
/// (<c>StadtFlaeche.AutoLagenRechnen</c>): je Bus der Linie (Nummer ab <see cref="Buslinie.ErsteNummer"/>) Ort aus
/// <see cref="Verkehr.Auto.Lage"/>, Blick aus <see cref="Verkehr.Auto.Blick"/> (Achse Heck-Front, Sammelliste 493), Modell
/// <see cref="Buslinie.Modell"/> mal Meter × 1,1 auf Strassenhoehe. Faehrt die Figur mit "Mit dem Bus" im Zeitraffer
/// (<see cref="StadtSpiel.ImBus"/>), steht der erste Bus der Linie an ihrer Stelle und in ihrer Richtung (Welle A 0.67.0, Nico 5a);
/// danach steht er wieder auf seinem Umlauf. Sitzt sie selbst im Bus (<see cref="StadtSpiel.SitztImBus"/>, Mitfahrt) oder faehrt sie
/// im Zeitraffer, wird die Figur nicht gezeichnet (<see cref="FaehrtFigur"/>). Godot rechnet nichts selbst: die Lagen kommen aus Engine
/// und Kern (<see cref="BewegtTakt"/>). Reine Logik ohne Godot (Tests GodotP3BusTests); je Bild keine neuen Objekte.
/// </summary>
public sealed class BusAnsicht(GrafikModell modell)
{
    /// <summary>
    /// So viele Busse zeichnet eine Gruppe hoechstens (die Linie hat einen, ab <see cref="Buslinie.ZweiBusseAb"/> Haltestellen zwei;
    /// mit Reserve, falls eine Linie spaeter mehr bekommt). Mehr als das wird nicht gezeichnet (Test: nie mehr Busse als hier).
    /// </summary>
    public const int Hoechstens = 4;

    private readonly Vector3 _anker = new((modell.Min.X + modell.Max.X) / 2, modell.Min.Y, (modell.Min.Z + modell.Max.Z) / 2);

    /// <summary>A 1.58.1 (Sammelliste 575): Kasten des Busmodells (Raum des Modells, wie <see cref="Lagen"/>) fuer den Kamera-Schutz.</summary>
    public FahrzeugKasten Kasten { get; } = new(modell.Min, modell.Max);

    /// <summary>Lagen des letzten <see cref="Rechnen"/> (Matrix der Engine), die ersten <see cref="Anzahl"/> gelten.</summary>
    public Matrix4x4[] Lagen { get; } = new Matrix4x4[Hoechstens];

    /// <summary>Zahl der Busse im letzten <see cref="Rechnen"/>.</summary>
    public int Anzahl { get; private set; }

    /// <summary>
    /// Die Figur ist im Bus und wird nicht gezeichnet (wie <c>StadtFlaeche._busMitFigur</c>): sie sitzt im Bus (Mitfahrt) oder der erste
    /// Bus der Linie faehrt sie im Zeitraffer und wurde gezeichnet.
    /// </summary>
    public bool FaehrtFigur { get; private set; }

    /// <summary>Ist das Fahrzeug ein Bus der Linie?</summary>
    public static bool IstBus(Verkehr.Auto a) => a.Nummer >= Buslinie.ErsteNummer;

    /// <summary>
    /// Grafikwerte der Stufe des Godot-Teils (0 Niedrig, 1 Mittel, 2 Hoch wie <c>Grafik.StufenNamen</c> und die Uebergabe der App;
    /// "eigene" und Unbekanntes = Mittel). Busse zeichnet jede Stufe (auch bei "nur jedes zweite Auto"), nur die Fernform haengt
    /// an der Stufe.
    /// </summary>
    public static Grafikwerte Werte(int stufe) => BewegtTakt.StufeWerte(null, stufe);

    /// <summary>
    /// Lagen der Busse aus dem Verkehr <paramref name="verkehr"/> rechnen (Reihenfolge wie im Verkehr). <paramref name="spiel"/> = das
    /// Spiel (Zeitraffer, Mitfahrt; null = nur ansehen). Fahren Festgestalten (Verkehr des Festsatzes, <see cref="FestVerkehr.VerkehrFuer"/>),
    /// hat der Verkehr keinen Bus (wie die App: an Festabenden faehrt kein Bus). Rueckgabe: <see cref="Anzahl"/>.
    /// </summary>
    public int Rechnen(Verkehr verkehr, StadtSpiel? spiel)
    {
        Anzahl = 0;
        var zeitraffer = spiel?.ImBus == true;
        var gezeichnetImZeitraffer = false;
        var autos = verkehr.Autos;
        for (var i = 0; i < autos.Count && Anzahl < Hoechstens; i++)
        {
            var auto = autos[i];
            if (!IstBus(auto))
            {
                continue;
            }
            var (ort, richtung) = (auto.Lage(auto.Weg).Ort, auto.Blick(auto.Weg));
            if (zeitraffer && auto.Nummer == Buslinie.ErsteNummer)
            {
                // Welle A 0.67.0 (Sammelliste 302, Nico 5a): der erste Bus der Linie faehrt die Figur im Zeitraffer
                var winkel = spiel!.FigurRichtung * MathF.PI / 180f;
                (ort, richtung) = (new Vector2(spiel.FigurX, spiel.FigurZ), new Vector2(MathF.Sin(winkel), MathF.Cos(winkel)));
                gezeichnetImZeitraffer = true;
            }
            Lagen[Anzahl++] = StadtSzene.Lage(modell, _anker, new Vector3(StadtSzene.Meter * 1.1f), new Vector3(ort.X, StadtSzene.Hoehe.Strasse, ort.Y), richtung);
        }
        FaehrtFigur = spiel?.SitztImBus == true || gezeichnetImZeitraffer;
        return Anzahl;
    }
}
