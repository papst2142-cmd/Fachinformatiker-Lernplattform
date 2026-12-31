namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisungen ARK-40/42 (Nico 25.12.2026): die drei neuen Gegner.
/// <list type="bullet">
/// <item><c>laeufer</c>: zweibeiniger Roboter, laeuft schnell auf seiner Strecke, springt ueber Kisten und Luecken, schiesst langsam in Laufrichtung;
/// Sieg durch Draufspringen oder Schuesse.</item>
/// <item><c>schilddrohne</c>: schuetzt einen anderen Gegner mit einer Kuppel, an der Schuesse abprallen, und haelt vorn eine Schildplatte; selbst greift
/// sie nicht an. Sieg von hinten oder durch Draufspringen, dann faellt die Kuppel.</item>
/// <item><c>spaeher</c> (Suchdrohne): faehrt eine Strecke ab und wirft einen Lichtkegel nach unten, der am ersten Festen endet; Kisten werfen Schatten.
/// Wer im Licht steht, wird gesehen: sie schiesst eine Salve und ruft die gehenden Gegner in der Naehe.</item>
/// </list>
/// Alles ohne Zufall und ohne Godot, damit Tests und gespeicherte Laeufe es genau nachrechnen.
/// </summary>
public sealed partial class Lauf
{
    /// <summary>Alles Feste des Levels, wie es die Pruefung sieht (<see cref="Umriss.Feste"/>): darin steckt nie ein Laeufer.</summary>
    private (string Was, float L, float R, float U, float O)[]? _umrissFeste;

    private (string Was, float L, float R, float U, float O)[] UmrissFeste => _umrissFeste ??= [.. Umriss.Feste(Level)];

    /// <summary>Laeufer: Schwerkraft und Absprung (1,9 m hoch), im Sprung so viel schneller als beim Laufen.</summary>
    public const float LaeuferSchwere = 20, LaeuferSchwung = 1.7f;

    private float LaeuferAbsprung => MathF.Sqrt(2 * LaeuferSchwere * Werte.LaeuferSprung);

    /// <summary>Steht <paramref name="g"/> gerade unter der Kuppel einer Schilddrohne?</summary>
    public bool Geschuetzt(Gegner g) => Gegner.Any(d => d is { IstSchilddrohne: true, Aus: false } && d.Schuetzling >= 0 && Gegner[d.Schuetzling] == g);

    /// <summary>Schilddrohne: der naechste Gegner zu Fuss (Krabbler oder Laeufer) bei Beginn, gerechnet nach den Angaben des Levels.</summary>
    private int SchuetzlingVon(GegnerAngabe a)
    {
        var mitte = (a.Von + a.Bis) / 2;
        var beste = -1;
        for (var i = 0; i < Level.Gegner.Count; i++)
        {
            var k = Level.Gegner[i];
            if (k.Art is "krabbler" or "laeufer" && (beste < 0 || Math.Abs(((k.Von + k.Bis) / 2) - mitte) < Math.Abs(((Level.Gegner[beste].Von + Level.Gegner[beste].Bis) / 2) - mitte)))
            {
                beste = i;
            }
        }
        return beste;
    }

    // ---------- Laeufer ----------

    private bool LaeuferFrei(float x, float y, float halb) => !UmrissFeste.Any(f => x + halb > f.L + Eps && x - halb < f.R - Eps && y + Jumprun.Gegner.LaeuferUmrissHoch > f.U + Eps && y < f.O - Eps);

    /// <summary>Oberkante, auf der ein Laeufer bei <paramref name="x"/> stehen kann, hoechstens <paramref name="bis"/> hoch; null = da ist nichts.</summary>
    private float? LaeuferBoden(float x, float halb, float bis) =>
        UmrissFeste.Where(f => x + halb > f.L + Eps && x - halb < f.R - Eps && f.O <= bis + Eps).Select(f => (float?)f.O).Max();

    /// <summary>Abgeschaltet in der Luft: faellt senkrecht, bis er auf etwas Festem steht.</summary>
    private void LaeuferFaellt(Gegner g)
    {
        g.Vy -= LaeuferSchwere * Dt;
        var ny = g.Y + (g.Vy * Dt);
        if (LaeuferFrei(g.X, ny, g.UmrissHalb))
        {
            g.Y = ny;
        }
        else if (g.Vy < 0)
        {
            g.Y = LaeuferBoden(g.X, g.UmrissHalb, g.Y) ?? g.Y;
            (g.Vy, g.AmBoden) = (0, true);
        }
        else
        {
            g.Vy = 0;
        }
    }

    private void LaeuferBewegen(Gegner g)
    {
        var (dx, dy) = (X - g.X, Y + 0.9f - (g.Y + 1.2f));
        var halb = g.UmrissHalb;
        if (!g.AmBoden)
        {
            // im Sprung: erst waagerecht, dann senkrecht; wo es fest ist, geht es nicht weiter
            var nx = g.X + (g.Richtung * Werte.LaeuferTempo * LaeuferSchwung * Dt);
            if (LaeuferFrei(nx, g.Y, halb))
            {
                g.X = nx;
            }
            g.Vy -= LaeuferSchwere * Dt;
            var ny = g.Y + (g.Vy * Dt);
            if (LaeuferFrei(g.X, ny, halb))
            {
                g.Y = ny;
            }
            else if (g.Vy < 0)
            {
                g.Y = LaeuferBoden(g.X, halb, g.Y) ?? g.Y;
                (g.Vy, g.AmBoden) = (0, true);
                if (Math.Abs(g.X - g.SprungVon) < 0.3f)
                {
                    // zu hoch: er kam nicht hinueber und kehrt um
                    g.Richtung = -g.Richtung;
                }
                Melden(Was.Landung, g.X, g.Y, Gegner.IndexOf(g));
            }
            else
            {
                g.Vy = 0;
            }
            if (g.Y < Level.Abgrund)
            {
                g.Aus = true;
            }
            Beruehren(g);
            return;
        }
        var sieht = g.Angabe.Schiesst && Math.Abs(dx) < Werte.Sicht && Math.Abs(dy) < 3 && Math.Sign(dx) == g.Richtung;
        if (g.Laedt > 0)
        {
            if ((g.Laedt -= Dt) <= 0)
            {
                g.Laedt = 0;
                g.SalveRest = 1;
                SalveWeiter(g);
                g.Pause = Werte.LaeuferPause;
            }
        }
        else
        {
            g.Pause -= Dt;
            if (sieht && g.Pause <= 0)
            {
                // er schiesst nur nach vorn: wer hinter ihm ist, wird nicht beschossen
                g.Laedt = Werte.Ankuendigung;
                Melden(Was.GegnerLaedt, g.X, g.Y, Gegner.IndexOf(g));
            }
            else
            {
                if (g.Alarm > 0 && Math.Abs(dx) > 0.5f)
                {
                    g.Richtung = dx < 0 ? -1 : 1;
                }
                var nx = g.X + (g.Richtung * Werte.LaeuferTempo * Dt);
                var vorn = g.X + (g.Richtung * (halb + 0.25f));
                var drunter = LaeuferBoden(vorn, 0.05f, g.Y);
                if (nx <= g.Links || nx >= g.Rechts)
                {
                    g.X = Math.Clamp(nx, g.Links, g.Rechts);
                    g.Richtung = g.X <= g.Links ? 1 : -1;
                }
                else if (!LaeuferFrei(nx, g.Y, halb) || drunter is null || drunter < g.Y - 0.05f)
                {
                    // Kiste oder Luecke vor ihm: Sprung
                    (g.Vy, g.AmBoden, g.SprungVon) = (LaeuferAbsprung, false, g.X);
                    Melden(Was.Sprung, g.X, g.Y, Gegner.IndexOf(g));
                }
                else
                {
                    g.X = nx;
                }
            }
        }
        g.Alarm = Math.Max(0, g.Alarm - Dt);
        Beruehren(g);
    }

    // ---------- Schilddrohne ----------

    private void SchilddrohneBewegen(Gegner g)
    {
        var dx = X - g.X;
        // sie dreht sich zur Figur, aber erst, wenn die eine Weile hinter ihr ist: so lange trifft man sie von hinten
        if (Math.Sign(dx) != g.Richtung && Math.Abs(dx) > 0.3f)
        {
            if ((g.Wende += Dt) >= Werte.SchildWende)
            {
                (g.Richtung, g.Wende) = (-g.Richtung, 0);
                Melden(Was.Bemerkt, g.X, g.Oben, Gegner.IndexOf(g));
            }
        }
        else
        {
            g.Wende = 0;
        }
        if (g.Schuetzling >= 0 && Gegner[g.Schuetzling] is { Aus: false } s)
        {
            // sie bleibt ueber ihrem Schuetzling, so weit ihre Strecke reicht
            var soll = Math.Clamp(s.X + g.Abstand, g.Links, g.Rechts);
            g.X += Math.Clamp(soll - g.X, -Werte.SchildTempo * Dt, Werte.SchildTempo * Dt);
        }
        Beruehren(g);
    }

    /// <summary>
    /// Prallt ein eigener Schuss (in der Hoehe des Gegners) ab? An der Kuppel um einen Geschuetzten immer; an der Schilddrohne, wenn er die Schildplatte vor
    /// ihr trifft oder von vorn auf ihren Koerper kommt. Von hinten trifft er.
    /// </summary>
    private bool Prallt(Gegner g, Schuss s)
    {
        var dx = s.X - g.X;
        if (Geschuetzt(g))
        {
            return Math.Abs(dx) < g.Halb + 0.1f;
        }
        if (!g.IstSchilddrohne)
        {
            return false;
        }
        var vorn = dx * g.Richtung;
        return (vorn > g.Halb && vorn < g.UmrissHalb) || (Math.Abs(dx) < g.Halb + 0.1f && VonVorn(g, s));
    }

    /// <summary>Kommt der Schuss von vorn (gegen ihre Blickrichtung)?</summary>
    private static bool VonVorn(Gegner d, Schuss s) => s.Vx * d.Richtung < -0.3f * MathF.Sqrt((s.Vx * s.Vx) + (s.Vy * s.Vy));

    // ---------- Suchdrohne ----------

    /// <summary>Mitte der Lampe unter der Mitte der Suchdrohne (dort beginnt der Kegel) und ihr Rand (dort beginnt ein Schuss), wie gezeichnet.</summary>
    public const float SpaeherLampeTief = 0.45f, SpaeherLampeRand = 0.4f;

    /// <summary>
    /// Der Lichtkegel einer Suchdrohne: Lampe (x, y), die Flaeche, auf der er endet (Oberkante), und wie weit er dort reicht (links, rechts). Er endet am
    /// hoechsten Festen unter der Lampe; was daneben hoeher aufragt (Kiste, Sperre), wirft Schatten: dahinter ist es dunkel.
    /// </summary>
    public (float X, float Y, float Flaeche, float L, float R) Kegel(Gegner g)
    {
        var (lx, ly) = (g.X, g.Y - SpaeherLampeTief);
        (string Was, float L, float R, float U, float O) unter = ("", lx - 50, lx + 50, -100, Level.Abgrund);
        foreach (var f in UmrissFeste.Where(f => lx > f.L && lx < f.R && f.O < ly - 0.3f && f.O > unter.O))
        {
            unter = f;
        }
        var weit = 0.15f + ((ly - unter.O) * Werte.KegelBreite);
        var (l, r) = (Math.Max(lx - weit, unter.L), Math.Min(lx + weit, unter.R));
        foreach (var f in UmrissFeste.Where(f => f.O > unter.O + 0.05f && f.U < ly && f.R > l && f.L < r))
        {
            if (f.R <= lx)
            {
                l = Math.Max(l, f.R);
            }
            else if (f.L >= lx)
            {
                r = Math.Min(r, f.L);
            }
        }
        return (lx, ly, unter.O, l, r);
    }

    /// <summary>Steht die Figur im Licht? Ihre Mitte liegt im Kegel zwischen Lampe und beleuchteter Flaeche.</summary>
    public bool ImLicht(Gegner g)
    {
        var (lx, ly, fl, l, r) = Kegel(g);
        var py = Y + (Hoehe / 2);
        if (py > ly || py < fl - 0.1f)
        {
            return false;
        }
        var t = (ly - py) / Math.Max(0.1f, ly - fl);
        return X > lx + ((l - lx) * t) - 0.15f && X < lx + ((r - lx) * t) + 0.15f;
    }

    private void SpaeherBewegen(Gegner g)
    {
        g.Sieht = ImLicht(g);
        if (g.Laedt > 0)
        {
            if ((g.Laedt -= Dt) <= 0)
            {
                g.Laedt = 0;
                g.SalveRest = g.Angabe.Salve;
                SalveWeiter(g);
            }
        }
        else if (g.SalveRest > 0)
        {
            if ((g.SalveZeit -= Dt) <= 0)
            {
                SalveWeiter(g);
            }
        }
        else
        {
            g.Pause -= Dt;
            if (g.Sieht && g.Pause <= 0)
            {
                // gesehen: sie bleibt stehen, ruft die gehenden Gegner in der Naehe und kuendigt eine Salve an
                g.Laedt = Werte.Ankuendigung;
                (g.ZielX, g.ZielY) = (X, Y + 0.9f);
                Melden(Was.Bemerkt, g.X, g.Oben, Gegner.IndexOf(g));
                Melden(Was.GegnerLaedt, g.X, g.Y, Gegner.IndexOf(g));
                foreach (var k in Gegner.Where(k => !k.Aus && k.Angabe.Art is "krabbler" or "laeufer" && Math.Abs(k.X - g.X) < Werte.AlarmWeite))
                {
                    k.Alarm = Werte.AlarmZeit;
                }
            }
            else
            {
                g.X += g.Richtung * Werte.SpaeherTempo * Dt;
                if (g.X <= g.Links || g.X >= g.Rechts)
                {
                    g.X = Math.Clamp(g.X, g.Links, g.Rechts);
                    g.Richtung = g.X <= g.Links ? 1 : -1;
                }
            }
        }
        Beruehren(g);
    }
}
