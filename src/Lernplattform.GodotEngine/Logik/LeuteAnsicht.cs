using System.Numerics;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotEngine;

/// <summary>
/// Phase 3 Welle 3a T4 "Leute" (Plan P3 Abschnitt 1, Nico 2a: ohne Fussgaenger): wo und wie die Leute des alten Spiels stehen, gerechnet
/// genau wie die bisherige Spielseite (<c>StadtFlaeche.Rechnen</c>, <c>StadtFlaeche.Vorladen</c>). Godot zeichnet nur diese Lagen.
/// <list type="bullet">
/// <item>Personen drinnen (<see cref="InnenPerson"/>): echte Figur (<c>Figur.Netz</c>
/// mit ihrem Aussehen) statt Kapsel; auf einem Schreibtischstuhl sitzend (Sitzbild, Gesicht zum Tisch), sonst stehend mit Blick zur
/// Spielfigur; Auftrag = Ausruf 0,25 ueber dem Kopf.</item>
/// <item>Wartende an Haltestellen (<see cref="Verkehr.Wartende"/>): Modell <see cref="FestVerkehr.WartendModell"/> so hoch wie die
/// Spielfigur, nur solange sie dastehen (<see cref="Verkehr.Sichtbar"/>: steigen in den Bus, kommen nach 25 s wieder); im alten Spiel
/// im Aufruf der Autos nach den Fahrzeugen, zusammen hoechstens <see cref="AutosHoechstens"/> (die Auswahl gilt hier genauso).</item>
/// </list>
/// Reine Logik ohne Godot (Tests <c>GodotP3LeuteTests</c>); je Bild keine neuen Objekte (Mono unter Android).
/// </summary>
public static class LeuteAnsicht
{
    /// <summary>Hoechstzahl der Fahrzeuge plus Wartenden im einen Aufruf der Autos der App (<c>StadtFlaeche.AutosHoechstens</c>, Test).</summary>
    public const int AutosHoechstens = 16;

    /// <summary>So hoch ueber dem Kopf steht der Ausruf einer Person mit Auftrag (wie die App).</summary>
    public const float AusrufUeberKopf = 0.25f;

    /// <summary>
    /// Netz einer Person (Figur der Hoehe 1): sitzend das Sitzbild, sonst das vorbereitete Netz des Raums oder die stehende Figur
    /// (wie <c>StadtFlaeche.Vorladen</c>).
    /// </summary>
    public static Netz PersonNetz(Innenraum raum, InnenPerson p) => raum.Sitz(p) is not null
        ? Figur.Netz(raum.Grafik, p.Aussehen, 1f, null, Figur.Sitzen, 0)
        : raum.PersonNetz(p.Id, p.Aussehen) ?? Figur.Netz(raum.Grafik, p.Aussehen, 1f);

    /// <summary>
    /// Lage einer Person im Raum (Koordinaten des Kerns, Boden y = 0) wie <c>StadtFlaeche.PersonenRechnen</c>: Groesse
    /// <see cref="Innenraum.FigurHoehe"/>, sitzend auf dem Stuhl mit dem Gesicht zum Tisch, sonst mit Blick zur Spielfigur.
    /// </summary>
    public static Matrix4x4 PersonLage(Innenraum raum, InnenPerson p, float figurX, float figurZ)
    {
        var groesse = Innenraum.FigurHoehe;
        if (raum.Sitz(p) is { } sitz)
        {
            return Matrix4x4.CreateScale(groesse) * Matrix4x4.CreateRotationY(sitz.Blick) * Matrix4x4.CreateTranslation(sitz.X, 0, sitz.Z);
        }
        var blick = MathF.Atan2(figurX - p.X, figurZ - p.Z);
        return Matrix4x4.CreateScale(groesse) * Matrix4x4.CreateRotationY(blick) * Matrix4x4.CreateTranslation(p.X, 0, p.Z);
    }

    /// <summary>Ort des Ausrufs (Auftrag) ueber dem Kopf der Person (Koordinaten des Kerns, wie die App).</summary>
    public static Vector3 AusrufOrt(Innenraum raum, InnenPerson p)
    {
        var (x, z) = raum.Sitz(p) is { } sitz ? (sitz.X, sitz.Z) : (p.X, p.Z);
        return new Vector3(x, Innenraum.FigurHoehe + AusrufUeberKopf, z);
    }

    /// <summary>Netz einer wartenden Figur (nah, Modell im eigenen Raum; Lage aus <see cref="WartendeLagen"/>).</summary>
    public static Netz WartendNetz(GrafikBibliothek grafik) => FestVerkehr.WartendNetz(grafik, false);

    /// <summary>
    /// Gezeichnete Fahrzeuge der App (<see cref="FestVerkehr.Gezeigt(Verkehr, bool)"/>) gezaehlt ohne neue Liste: alle oder bei
    /// <paramref name="halb"/> jedes zweite Auto (Stelle 0, 2, 4, ...) und alle Busse.
    /// </summary>
    public static int GezeigteFahrzeuge(Verkehr verkehr, bool halb)
    {
        if (!halb)
        {
            return verkehr.Autos.Count;
        }
        var n = 0;
        for (var i = 0; i < verkehr.Autos.Count; i++)
        {
            if (i % 2 == 0 || verkehr.Autos[i].Nummer >= Buslinie.ErsteNummer)
            {
                n++;
            }
        }
        return n;
    }

    /// <summary>
    /// A 1.62.0 (E3): Stellen (in <see cref="Verkehr.Wartende"/>) der wartenden Figuren, die gerade dastehen, nach derselben Regel wie
    /// <see cref="WartendeLagen"/> (nach den gezeigten Fahrzeugen, zusammen hoechstens <see cref="AutosHoechstens"/>), aber ohne das
    /// alte Modell "figur" (die 3D-Figuren zeichnet Godot selbst). Gibt ihre Zahl zurueck.
    /// </summary>
    public static int WartendeSichtbar(Verkehr verkehr, bool halb, Span<int> stellen)
    {
        var platz = Math.Max(0, AutosHoechstens - GezeigteFahrzeuge(verkehr, halb));
        var bis = Math.Min(verkehr.Wartende.Count, platz);
        var n = 0;
        for (var i = 0; i < bis && n < stellen.Length; i++)
        {
            if (verkehr.Sichtbar(verkehr.Wartende[i]))
            {
                stellen[n++] = i;
            }
        }
        return n;
    }

    /// <summary>
    /// Lagen der wartenden Figuren, die gerade dastehen (wie <c>StadtFlaeche.AutoLagenRechnen</c>: nach den gezeigten Fahrzeugen,
    /// zusammen hoechstens <see cref="AutosHoechstens"/>; <paramref name="halb"/> = Grafikstufe "nur jedes zweite Auto"). Schreibt die
    /// Lagen der sichtbaren nacheinander in <paramref name="lagen"/> und gibt ihre Zahl zurueck (0 ohne Modell "figur").
    /// </summary>
    public static int WartendeLagen(Verkehr verkehr, GrafikBibliothek grafik, bool halb, Span<Matrix4x4> lagen)
    {
        if (grafik.Modell(FestVerkehr.WartendModell) is not { } fm)
        {
            return 0;
        }
        var platz = Math.Max(0, AutosHoechstens - GezeigteFahrzeuge(verkehr, halb));
        var bis = Math.Min(verkehr.Wartende.Count, platz);
        var anker = new Vector3((fm.Min.X + fm.Max.X) / 2, fm.Min.Y, (fm.Min.Z + fm.Max.Z) / 2);
        var mass = new Vector3(FestVerkehr.Massstab(fm));
        var n = 0;
        for (var i = 0; i < bis && n < lagen.Length; i++)
        {
            var w = verkehr.Wartende[i];
            if (!verkehr.Sichtbar(w))
            {
                continue;
            }
            lagen[n++] = StadtSzene.Lage(fm, anker, mass, new Vector3(w.Ort.X, StadtSzene.Hoehe.Gehweg + 0.012f, w.Ort.Y), w.Blick);
        }
        return n;
    }
}
