
namespace Lernplattform.GodotEngine;

/// <summary>
/// Die fertige Stadt fuer Godot (gerechnet beim Start von <see cref="StadtRechnen"/>, wie die Datei des Auslesers der Probe).
/// Ecke = 9 Zahlen: Lage (3), Normale (3), Farbe mit Marken (3) wie <c>Netz.Zahlen</c> der Engine.
/// </summary>
public sealed class Stadtdaten
{
    public sealed record NetzDaten(string Name, int Art, float[] Ecken, int[] Indizes, bool PruefsummeGleich);

    public sealed record Satz(int Netz, float TanneAn, float TanneSaat, float TanneB, float TanneH, float TanneFuss, float LaubH, float[] Lagen);

    /// <summary>Stadtteil wie Stadtteile.Kachel der Engine (GP-10): Rechteck, Kugel fuer den Sichtkegel, Bereich in den
    /// Fernkaesten, festes Netz mit/ohne Kleingruen und Hausnetze (Nummern in <see cref="Netze"/>).</summary>
    public sealed record Kachel(int Spalte, int Reihe, float MinX, float MinZ, float MaxX, float MaxZ, float KugelX, float KugelY, float KugelZ, float Halb,
        int FernStart, int FernAnzahl, int FestMit, int FestOhne, int[] HausMit, int[] HausOhne)
    {
        /// <summary>Abstand eines Punkts zum Rechteck (wie Stadtteile.Kachel.Abstand).</summary>
        public float Abstand(float x, float z)
        {
            var dx = MathF.Max(MathF.Max(MinX - x, 0f), x - MaxX);
            var dz = MathF.Max(MathF.Max(MinZ - z, 0f), z - MaxZ);
            return MathF.Sqrt((dx * dx) + (dz * dz));
        }
    }

    public int Format;
    public readonly List<Kachel> Kacheln = [];
    public readonly List<bool> SatzGruen = [];
    public float Nah = 24f, NahWeg = 28f;
    public string Titel = "";
    public float Breite, Tiefe, Meter;
    public readonly List<NetzDaten> Netze = [];
    public readonly List<Satz> Saetze = [];
    public readonly List<(float X, float Y, float Z)> Lampen = [];
    public byte[]? LichtRg;
    public int LichtBreite, LichtHoehe;
    public float LichtX, LichtZ, LichtZelle;
    public double Schritt;
    public int Spalten, Zeilen;
    public byte[] Frei = [];
    public float[] Boden = [];
    public float StartX, StartZ;
    public readonly List<float[]> Tageslicht = [];
    /// <summary>Zeiten des Rechnens beim Start (Inhalt laden, Stadt bauen, zusammen; ms).</summary>
    public long LadenMs, BauenMs, GesamtMs, SchereMs;

    /// <summary>GP-33: Pruefzeile der Schere (Laternen, Ampelmasten, Haltestellen soll/ist abgesenkt), leer ohne Schere.</summary>
    public string Abgesenkt = "";

    /// <summary>A 1.56.1 (GP-71): Pruefzeile "Tuerplatten" (Tueren, mit Platte, deckt Fenster).</summary>
    public string Tuerplatten = "";

    /// <summary>GP-56 Fund 2: Pruefzeile "Tuerwege" (Tueren, mit Fehler, Pflasterstuecke am Boden), leer ohne Schere.</summary>
    public string Tuerwege = "";

    /// <summary>GP-72: Pruefzeile "Wege-Stoss" (Stossstellen, mit Strich, Spalt, Stufe), leer ohne Schere.</summary>
    public string WegeStoss = "";

    /// <summary>A 1.57.1 (Sammelliste 561): Pruefzeile "Modelle" (Modell-Dreiecke im Band, davon geschnitten), leer ohne Schere.</summary>
    public string Modelle = "";

    /// <summary>A 1.58.2 (Sammelliste 567): Pruefzeile "Bodenflicken" (Stadtteile mit Flicken, Flaeche des Lochs im Boden und
    /// aller Flicken), leer ohne Schere.</summary>
    public string Bodenflicken = "";

    /// <summary>GU-15 Schritt 2 (Nachladen): Probe "jeder Stadtteil einzeln mit Nachbarn = ganze Stadt" (<see cref="Schere.TeilbauPruefen"/>),
    /// nur mit <c>--stadtteile-pruefen</c>, sonst leer; nicht im Zwischenspeicher.</summary>
    public string Teilbau = "";

    /// <summary>A 1.58.3 (Sammelliste 580): Pruefzeile "Parks" (Parkflaechen, davon ueber dem Boden, Seitenflaechen), leer ohne
    /// Schere.</summary>
    public string Parks = "";

    public int PruefsummenGleich => Netze.Count(n => n.PruefsummeGleich);

    /// <summary>Darf die Figur hier stehen (Laufraster der Engine, Zelle frei)?</summary>
    public bool KannStehen(float x, float z)
    {
        if (x < 0 || z < 0)
        {
            return false;
        }
        var sx = (int)(x / Schritt);
        var sz = (int)(z / Schritt);
        if (sx >= Spalten || sz >= Zeilen)
        {
            return false;
        }
        var i = (sz * Spalten) + sx;
        return (Frei[i / 8] & (1 << (i % 8))) != 0;
    }

    /// <summary>Naechste Stelle, an der die Figur stehen darf (Mitte einer freien Zelle), Suche in Ringen.</summary>
    public (float X, float Z) NaechsteFrei(float x, float z)
    {
        for (var r = 0; r < 200; r++)
        {
            (float X, float Z)? best = null;
            var bestD = float.MaxValue;
            for (var dz = -r; dz <= r; dz++)
            {
                for (var dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r)
                    {
                        continue;
                    }
                    var px = (float)((((int)(x / Schritt)) + dx + 0.5) * Schritt);
                    var pz = (float)((((int)(z / Schritt)) + dz + 0.5) * Schritt);
                    var d = ((px - x) * (px - x)) + ((pz - z) * (pz - z));
                    if (KannStehen(px, pz) && d < bestD)
                    {
                        (best, bestD) = ((px, pz), d);
                    }
                }
            }
            if (best is { } b)
            {
                return b;
            }
        }
        return (x, z);
    }

    /// <summary>Bodenhoehe (Gelaende) an der Zelle.</summary>
    public float BodenAn(float x, float z)
    {
        var sx = Math.Clamp((int)(x / Schritt), 0, Spalten - 1);
        var sz = Math.Clamp((int)(z / Schritt), 0, Zeilen - 1);
        return Boden[(sz * Spalten) + sx];
    }

    /// <summary>Licht der Engine (Tageslicht.Fuer, Winter) zur Spielminute, je 10 Minuten.</summary>
    public float[] LichtUm(int minute) => Tageslicht[Math.Clamp(minute / 10, 0, Tageslicht.Count - 1)];
}
