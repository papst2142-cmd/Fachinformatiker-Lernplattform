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

    /// <summary>So weit sieht man von einem tieferen Boden zur Seite: stuende dort ein Umriss, hingen seine Pfosten ueber einem in der Luft.</summary>
    private const float VornSicht = 14;

    private void Vordergrund(Level level)
    {
        _vorn = true;
        foreach (var b in level.Boeden)
        {
            for (var von = b.Von + 2.5f + (2.5f * Wuerfel(b.Von, 31)); von < b.Bis - 6.5f;)
            {
                var bis = Math.Min(von + 7 + (6 * Wuerfel(von, 32)), b.Bis - 2.5f);
                bool Nah(float l, float r) => r > von - 4 && l < bis + 4;
                bool Darunter(float y) => y < b.Y - 0.1f && y > b.Y - VornFrei;
                var ort = Unter((von + bis) / 2);
                // im Kernraum gehoert das ganze Bild dem Kampf
                var frei = ort.Art != "kern" && !level.Boeden.Any(u => (Nah(u.Von, u.Bis) || (u.Y < b.Y - 1 && u.Bis > von - VornSicht && u.Von < bis + VornSicht)) && Darunter(u.Y)) && !level.Platten.Any(p => Nah(p.X - (p.Breite / 2), p.X + (p.Breite / 2)) && Darunter(p.Y))
                    && !level.Bahnen.Any(p => Nah(Math.Min(p.X, p.X + p.Dx) - (p.Breite / 2), Math.Max(p.X, p.X + p.Dx) + (p.Breite / 2)) && Darunter(Math.Min(p.Y, p.Y + p.Dy)));
                if (frei)
                {
                    var art = (int)(Wuerfel(von, 33) * 3);
                    if (_bewuchs)
                    {
                        Dickicht(von, bis, b.Y);
                    }
                    else if (Gedanken(ort.Art))
                    {
                        Ziffern(von, bis, b.Y);
                    }
                    else if (Aussen(ort.Art))
                    {
                        Aufbauten(von, bis, b.Y, art);
                    }
                    else
                    {
                        Leitungen(von, bis, b.Y, art, ort.Art is "reaktorgang" or "meiler" or "stollen" or "kuehl" or "torhalle" ? 1.4f : 1);
                    }
                }
                von = bis + 3 + (4 * Wuerfel(von, 34));
            }
        }
        _vorn = false;
    }

    /// <summary>So weit vor dem Weg steht der Vordergrund: die Kamera ist 27 m und mehr entfernt, er zieht also gut ein Drittel schneller vorbei.</summary>
    private const float VornZ = 7;

    /// <summary>Pfosten bis unter den Bildrand; an ihm endet alles, was laengs laeuft.</summary>
    private void Pfosten(float x, float y, float oben, float dick)
    {
        Quader(new(x - dick, y - 4, VornZ - dick), new(x + dick, y + oben, VornZ + dick), Stahl);
        Quader(new(x - dick - 0.07f, y + oben - 0.12f, VornZ - dick - 0.07f), new(x + dick + 0.07f, y + oben, VornZ + dick + 0.07f), Stahl);
    }

    /// <summary>Farne, Graeser, bemooste Steine und Wurzeln dicht vor der Kamera.</summary>
    private void Dickicht(float von, float bis, float y)
    {
        foreach (var (x, _, nr) in Felder(von, bis, 1.9f))
        {
            var w = Wuerfel(x, 35);
            if (w < 0.55f)
            {
                Farn(x, y - 1.1f, VornZ - (0.3f * (nr % 2)), 1.4f + (0.3f * Wuerfel(x, 36)));
            }
            else if (w < 0.8f)
            {
                Gras(x, y - 0.8f, VornZ, 1 + (0.3f * Wuerfel(x, 36)));
                Gras(x + 0.7f, y - 0.9f, VornZ, 1.1f);
            }
            else
            {
                Fels(x, y - 0.75f, VornZ, 0.9f + (0.3f * Wuerfel(x, 36)));
            }
        }
        var l = bis - von;
        Wurzel(0.34f, new(von - 1, y - 1.6f, VornZ - 0.5f), new(von + (l * 0.2f), y - 0.1f, VornZ - 0.5f), new(von + (l * 0.45f), y + 0.05f, VornZ - 0.5f), new(von + (l * 0.7f), y - 0.4f, VornZ - 0.5f), new(bis, y - 1.8f, VornZ - 0.5f));
    }

    /// <summary>Nullen und Einsen, dunkel gegen das Licht der Gedankenwelt.</summary>
    private void Ziffern(float von, float bis, float y)
    {
        foreach (var (x, _, _) in Felder(von, bis, 1.15f))
        {
            var h = 1 + (0.6f * Wuerfel(x, 36));
            Ziffer(Wuerfel(x, 37) < 0.5f ? 0 : 1, new(x, y + 0.85f - (h / 2) - (0.7f * Wuerfel(x, 38)), VornZ), h, Hell, Vorn);
        }
    }

    /// <summary>Aufbauten auf der Aussenhaut: Gittertraeger oder Rohre zwischen Pfosten, manchmal mit einer kleinen Schuessel.</summary>
    private void Aufbauten(float von, float bis, float y, int art)
    {
        if (art == 0)
        {
            Rohr(von, bis, y + 0.3f, VornZ, 0.17f, Stahl);
            Rohr(von, bis, y - 0.2f, VornZ, 0.11f, Stahl);
        }
        else
        {
            Traeger(von, bis, y - 0.35f, VornZ, 0.85f, Stahl);
        }
        Pfosten(von, y, 0.75f, 0.17f);
        Pfosten(bis, y, 0.75f, 0.17f);
        if (art == 2)
        {
            Schuessel(new((von + bis) / 2, y - 2, VornZ - 0.8f), 1.35f, 0.8f, -30, Wuerfel(von, 36) < 0.5f ? 35 : -35, Huelle);
        }
    }

    /// <summary>Rohre mit Handraedern, durchhaengende Kabel oder ein Gelaender, immer zwischen Pfosten; in der Welt des Reaktors dicker.</summary>
    private void Leitungen(float von, float bis, float y, int art, float dick)
    {
        Pfosten(von, y, 0.8f, 0.15f * dick);
        Pfosten(bis, y, 0.8f, 0.15f * dick);
        switch (art)
        {
            case 0:
                Rohr(von, bis, y + 0.05f, VornZ - 0.3f, 0.24f * dick, Stahl);
                Rohr(von, bis, y - 0.55f, VornZ - 0.3f, 0.14f * dick, Stahl);
                foreach (var (x, _, _) in Felder(von, bis, 6))
                {
                    Stab(new(x, y, VornZ - 0.3f), new(x, y + 0.42f, VornZ + 0.1f), 0.08f, Stahl);
                    Form(new TorusMesh { InnerRadius = 0.32f, OuterRadius = 0.41f, Rings = 20, RingSegments = 6 }, new(Basis.FromEuler(new(Mathf.Pi / 2.4f, 0, 0)), new(x, y + 0.42f, VornZ + 0.1f)), Rot);
                    for (var i = 0; i < 3; i++)
                    {
                        Schraeg(new(x, y + 0.42f, VornZ + 0.1f), new(0.72f, 0.07f, 0.05f), -15, i * 60, Rot);
                    }
                }
                break;
            case 1:
                foreach (var (x, breit, nr) in Felder(von, bis, 4.5f))
                {
                    if (nr > 0)
                    {
                        Pfosten(x - (breit / 2), y, 0.8f, 0.12f * dick);
                    }
                    for (var k = 0; k < 3; k++)
                    {
                        Kette(0.05f * dick, 0.05f * dick, Stahl, [.. Enumerable.Range(0, 9).Select(i => new Vector3(x + ((i - 4) * breit / 8), y + 0.62f - (0.26f * k) - ((0.45f + (0.2f * k)) * (1 - MathF.Pow((i - 4) / 4f, 2))), VornZ))]);
                    }
                }
                break;
            default:
                foreach (var hoch in new[] { 0.62f, 0.16f })
                {
                    Quader(new(von, y + hoch, VornZ - 0.05f), new(bis, y + hoch + 0.1f, VornZ + 0.05f), Gelb);
                }
                foreach (var (x, breit, nr) in Felder(von, bis, 2.2f))
                {
                    if (nr > 0)
                    {
                        Quader(new(x - (breit / 2) - 0.06f, y - 4, VornZ - 0.06f), new(x - (breit / 2) + 0.06f, y + 0.62f, VornZ + 0.06f), Stahl);
                    }
                }
                break;
        }
    }
}
