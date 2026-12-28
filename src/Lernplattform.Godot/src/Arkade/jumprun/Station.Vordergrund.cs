using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Vordergrund: dunkle Umrisse zwischen Kamera und Weg, die beim Laufen schneller vorbeiziehen und dem Bild Tiefe geben. Sie stehen vor dem Schnitt durch
/// den Boden und bleiben immer unter der Laufflaeche: nichts davon darf je die Figur, einen Gegner oder einen Fund verdecken (Probe <c>--steckprobe</c>).
/// </summary>
internal sealed partial class Station
{
    /// <summary>Schicht im Shader <c>station</c>: Umriss im Gegenlicht, nur die Oberkanten fangen etwas Licht.</summary>
    public const int Vorn = -7;

    /// <summary>Solange an, wird alles als <see cref="Vorn"/> gebaut (Leuchtendes bleibt leuchtend).</summary>
    private bool _vorn;

    /// <summary>So weit unter einem Boden darf kein anderer liegen: von dort unten gesehen stuende der Umriss vor dem oberen Weg.</summary>
    private const float VornFrei = 16;

    private void Vordergrund(Level level)
    {
        _vorn = true;
        foreach (var b in level.Boeden)
        {
            for (var x = b.Von + 5 + (4 * Wuerfel(b.Von, 31)); x < b.Bis - 4; x += 10 + (7 * Wuerfel(x, 32)))
            {
                bool Nah(float von, float bis) => bis > x - 7 && von < x + 7;
                bool Darunter(float y) => y < b.Y - 0.1f && y > b.Y - VornFrei;
                var ort = Unter(x);
                // im Kernraum gehoert das ganze Bild dem Kampf
                if (ort.Art == "kern" || level.Boeden.Any(u => Nah(u.Von, u.Bis) && Darunter(u.Y)) || level.Platten.Any(p => Nah(p.X - (p.Breite / 2), p.X + (p.Breite / 2)) && Darunter(p.Y))
                    || level.Bahnen.Any(p => Nah(Math.Min(p.X, p.X + p.Dx) - (p.Breite / 2), Math.Max(p.X, p.X + p.Dx) + (p.Breite / 2)) && Darunter(Math.Min(p.Y, p.Y + p.Dy))))
                {
                    continue;
                }
                var (art, z) = ((int)(Wuerfel(x, 33) * 3), 4.8f + (1.2f * Wuerfel(x, 34)));
                if (_bewuchs)
                {
                    Dickicht(x, b.Y, z, art);
                }
                else if (Gedanken(ort.Art))
                {
                    Ziffern(x, b.Y, z);
                }
                else if (Aussen(ort.Art))
                {
                    Aufbauten(x, b.Y, z, art);
                }
                else
                {
                    Leitungen(x, b.Y, z, art, ort.Art is "reaktorgang" or "meiler" or "stollen" or "kuehl" or "torhalle" ? 1.45f : 1);
                }
            }
        }
        _vorn = false;
    }

    /// <summary>Farne, Graeser und bemooste Steine dicht vor der Kamera.</summary>
    private void Dickicht(float x, float y, float z, int art)
    {
        Farn(x, y - 1.3f, z, 1.5f + (0.25f * Wuerfel(x, 35)));
        switch (art)
        {
            case 0:
                Fels(x + 1.7f, y - 1.2f, z - 0.2f, 1);
                Gras(x + 2.7f, y - 1, z, 1.1f);
                break;
            case 1:
                Farn(x + 1.6f, y - 1.4f, z + 0.3f, 1.35f);
                Gras(x - 1.4f, y - 1.1f, z, 1.2f);
                break;
            default:
                Wurzel(0.3f, new(x - 3.4f, y - 1.6f, z), new(x - 2.2f, y - 0.5f, z), new(x - 0.6f, y - 0.35f, z), new(x + 1.2f, y - 0.9f, z), new(x + 2.4f, y - 1.8f, z));
                break;
        }
    }

    /// <summary>Nullen und Einsen, dunkel gegen das Licht der Gedankenwelt.</summary>
    private void Ziffern(float x, float y, float z)
    {
        for (var i = 0; i < 4; i++)
        {
            var h = 0.9f + (0.5f * Wuerfel(x, i + 36));
            Ziffer(Wuerfel(x, i + 40) < 0.5f ? 0 : 1, new(x + (i * 1.05f) - 1.6f, y + 0.55f - (h / 2) - (0.5f * Wuerfel(x, i + 44)), z), h, Hell, Vorn);
        }
    }

    /// <summary>Aufbauten auf der Aussenhaut: Gittertraeger, Funkmast, kleine Schuessel.</summary>
    private void Aufbauten(float x, float y, float z, int art)
    {
        switch (art)
        {
            case 0:
                Traeger(x - 3.2f, x + 3.2f, y - 0.8f, z, 0.95f, Stahl);
                Schraeg(new(x + 3.2f, y - 0.9f, z), new(0.22f, 2.6f, 0.22f), 0, 0, Stahl);
                break;
            case 1:
                for (var i = 0; i < 3; i++)
                {
                    var (mx, oben) = (x - 1 + (i * 0.95f), y + 0.65f - (0.35f * i));
                    Stab(new(mx, y - 3, z), new(mx, oben, z), 0.05f, Hell);
                    Stab(new(mx - 0.4f, oben - 0.3f, z), new(mx + 0.4f, oben - 0.3f, z), 0.035f, Hell);
                    Stab(new(mx - 0.28f, oben - 0.55f, z), new(mx + 0.28f, oben - 0.55f, z), 0.035f, Hell);
                }
                break;
            default:
                Schuessel(new(x, y - 2.2f, z), 1.55f, 0.75f, -30, Wuerfel(x, 36) < 0.5f ? 35 : -35, Huelle);
                Rohr(x - 3, x + 3, y - 0.95f, z - 0.3f, 0.16f, Stahl);
                break;
        }
    }

    /// <summary>Rohre mit Handrad, durchhaengende Kabel, Gelaender; in der Welt des Reaktors dicker.</summary>
    private void Leitungen(float x, float y, float z, int art, float dick)
    {
        switch (art)
        {
            case 0:
                Rohr(x - 3.4f, x + 3.4f, y - 0.55f, z - 0.4f, 0.26f * dick, Stahl);
                Stab(new(x + 0.8f, y - 0.55f, z - 0.4f), new(x + 0.8f, y + 0.1f, z), 0.09f, Stahl);
                Form(new TorusMesh { InnerRadius = 0.36f, OuterRadius = 0.46f, Rings = 20, RingSegments = 6 }, new(Basis.FromEuler(new(Mathf.Pi / 2.4f, 0, 0)), new(x + 0.8f, y + 0.12f, z)), Rot);
                for (var i = 0; i < 3; i++)
                {
                    Schraeg(new(x + 0.8f, y + 0.12f, z), new(0.8f, 0.07f, 0.05f), -15, i * 60, Rot);
                }
                break;
            case 1:
                foreach (var s in new[] { -1, 1 })
                {
                    Quader(new(x + (s * 2.6f) - 0.13f, y - 3, z - 0.1f), new(x + (s * 2.6f) + 0.13f, y + 0.55f, z + 0.1f), Stahl);
                }
                for (var k = 0; k < 3; k++)
                {
                    Kette(0.06f * dick, 0.06f * dick, Dunkel.Lightened(0.3f), [.. Enumerable.Range(0, 9).Select(i => new Vector3(x - 2.6f + (i * 0.65f), y + 0.4f - (0.28f * k) - ((0.5f + (0.25f * k)) * (1 - MathF.Pow((i - 4) / 4f, 2))), z))]);
                }
                break;
            default:
                Quader(new(x - 3, y + 0.38f, z - 0.05f), new(x + 3, y + 0.48f, z + 0.05f), Gelb);
                Quader(new(x - 3, y - 0.2f, z - 0.04f), new(x + 3, y - 0.12f, z + 0.04f), Gelb);
                for (var i = 0; i < 4; i++)
                {
                    Quader(new(x - 2.95f + (i * 1.93f), y - 3, z - 0.06f), new(x - 2.83f + (i * 1.93f), y + 0.38f, z + 0.06f), Stahl);
                }
                break;
        }
    }
}
