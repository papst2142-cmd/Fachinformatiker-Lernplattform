namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Die vierte Welt, draussen auf der Huelle (Weisung ARK-89): Sonnensturm, Meteore, Schienenwagen, Haftlaeufer und der große Greifarm der Werft.</summary>
public sealed partial class Lauf
{
    /// <summary>Ein Haftlaeufer haengt an der Unterkante der gezeichneten Platte.</summary>
    private const float HaftDicke = Umriss.PlatteUnten;

    // ---------- Sonnensturm und Meteore ----------

    /// <summary>Steht die Figur unter einer Platte im Schatten?</summary>
    public bool ImSchatten => Level.Platten.Any(p => Math.Abs(X - p.X) < p.Breite / 2 && Y + Hoehe < p.Y + Eps);

    private void Stuermen()
    {
        foreach (var s in Level.Stuerme)
        {
            if (s.Warnt(Zeit) && !s.Warnt(ZeitDavor) && X > s.Von - 14 && X < s.Bis + 14)
            {
                Melden(Was.Sonnensturm, s.Von, s.Unten);
            }
            if (s.Bahn(Zeit) is { } b && X + Halb > b.L && X - Halb < b.R && Y >= s.Unten - 1 && !ImSchatten)
            {
                Treffen();
            }
        }
        foreach (var m in Level.Meteore)
        {
            if (Math.Abs(m.X - X) > 16 || !m.Schlaegt(Zeit, ZeitDavor))
            {
                continue;
            }
            Melden(Was.Meteor, m.X, m.Y);
            if (Math.Abs(m.X - X) < Meteor.Radius + Halb && Y < m.Y + Meteor.Hoch && Y + Hoehe > m.Y)
            {
                Treffen();
            }
        }
    }

    // ---------- Wagen und Pakete ----------

    /// <summary>Je Bahn, die zerfaellt: so lange (s) traegt sie noch; darunter, bis -<see cref="Bahn.Weg0"/>, ist sie weg. 0 = unberuehrt.</summary>
    private float[] _bahnRest;

    /// <summary>Traegt diese Bahn (oder ist das Paket gerade zerfallen)?</summary>
    public bool BahnDa(int i) => _bahnRest[i] >= 0;

    /// <summary>0 = ganz, bis 1 = zerfaellt gleich (nur Bild).</summary>
    public float BahnZerfall(int i) => _bahnRest[i] > 0 ? 1 - (_bahnRest[i] / Level.Bahnen[i].Zerfaellt) : 0;

    /// <summary>In diesem Schritt ist ein Paket vom Ende an den Anfang gesprungen: niemand faehrt mit.</summary>
    private bool BahnVorn(int i) => Level.Bahnen[i].Art == "paket" && Math.Abs(BahnOrt(i).X - BahnOrt(i, 1).X) + Math.Abs(BahnOrt(i).Y - BahnOrt(i, 1).Y) > 1;

    private void BahnBetreten()
    {
        if (_traeger >= 0 && _bahnAb[_traeger] < 0 && Level.Bahnen[_traeger].Nach == "auf")
        {
            _bahnAb[_traeger] = Schritte;
            Melden(Was.WagenAb, X, Y, _traeger);
        }
        for (var i = 0; i < _bahnRest.Length; i++)
        {
            if (_bahnRest[i] < 0)
            {
                _bahnRest[i] = Math.Min(0, _bahnRest[i] + Dt);
            }
            else if (_bahnRest[i] > 0 && (_bahnRest[i] -= Dt) <= 0)
            {
                _bahnRest[i] = -Bahn.Weg0;
                Melden(Was.PaketZerfaellt, BahnOrt(i).X, BahnOrt(i).Y, i);
            }
            else if (_bahnRest[i] == 0 && i == _traeger)
            {
                _bahnRest[i] = Level.Bahnen[i].Zerfaellt;
            }
        }
    }

    // ---------- Haftlaeufer ----------

    /// <summary>Laeuft oben auf seiner Platte bis zur Kante, um sie herum und kopfueber darunter zurueck. Kopfueber schiesst er auf den, der unter ihm geht.</summary>
    private void HaftlaeuferBewegen(Gegner g)
    {
        if (g.Laedt > 0)
        {
            if ((g.Laedt -= Dt) <= 0)
            {
                g.Laedt = 0;
                g.SalveRest = 1;
                SalveWeiter(g);
            }
        }
        else if (g.Wende > 0)
        {
            // auf halbem Weg um die Kante wechselt er die Seite
            var davor = g.Wende;
            g.Wende -= Dt;
            if (davor > Werte.HaftWende / 2 && g.Wende <= Werte.HaftWende / 2)
            {
                g.Kopfunter = !g.Kopfunter;
                g.Y = g.Angabe.Y - (g.Kopfunter ? HaftDicke : 0);
                g.Richtung = -g.Richtung;
            }
        }
        else
        {
            g.Pause -= Dt;
            if (g.Angabe.Schiesst && g.Kopfunter && g.Pause <= 0 && Math.Abs(X - g.X) < 5 && Y + Hoehe < g.Unten && g.Y - Y < 9)
            {
                g.Laedt = Werte.Ankuendigung;
                (g.ZielX, g.ZielY) = (X, Y + 0.9f);
                Melden(Was.GegnerLaedt, g.X, g.Unten, Gegner.IndexOf(g));
            }
            else
            {
                g.X += g.Richtung * Werte.HaftTempo * Dt;
                if (g.X <= g.Angabe.Von || g.X >= g.Angabe.Bis)
                {
                    g.X = Math.Clamp(g.X, g.Angabe.Von, g.Angabe.Bis);
                    g.Wende = Werte.HaftWende;
                }
            }
        }
        Beruehren(g);
    }

    // ---------- Der große Greifarm ----------

    /// <summary>Hoehe, in der die offene Hand vor dem Zuschlagen haengt.</summary>
    public const float GreiferHoch = 7;

    /// <summary>
    /// Wandert ueber der Figur mit, haelt kurz still, schnappt zu. Mit jedem verlorenen Drittel schnappt er einmal oefter hintereinander; erst nach dem
    /// letzten Mal stecken die Finger lange im Boden, und nur dann ist das Auge in der Hand offen.
    /// </summary>
    private void GreiferBewegen(Gegner g)
    {
        var nr = Gegner.IndexOf(g);
        g.TutNoch -= Dt;
        if (g.Tut == Riese.Schlaeft)
        {
            if (X > g.Angabe.Von + 4 && X < g.Angabe.Bis && Math.Abs(Y - g.Angabe.Y) < 1.5f)
            {
                (g.Tut, g.TutNoch) = (Riese.Erwacht, 1.6f);
                Melden(Was.RieseWach, g.X, g.Y, nr);
            }
            return;
        }
        if (g.Tut == Riese.Erwacht && g.TutNoch <= 0)
        {
            (g.Tut, g.Schnappt) = (Riese.Geht, 0);
            Zielen(2.4f);
        }
        if (g.Tut != Riese.Geht)
        {
            return;
        }
        var (tut, dran) = (Arm.Tut, Werte.RieseLeben - g.Leben);
        if (tut == Greifarm.Zielt && Arm.Noch > 0.45f)
        {
            // er wandert mit, bis er kurz vor dem Schlag stillhaelt: dann steht auch sein Schatten
            var x = Math.Clamp(Arm.X + Math.Clamp(X - Arm.X, -Werte.GreiferTempo * Dt, Werte.GreiferTempo * Dt), g.Angabe.Von + 1.5f, g.Angabe.Bis - 1.5f);
            Arm = Arm with { X = x, Y = BodenUnter(x, g.Angabe.Y + 4) };
        }
        ArmBewegen();
        if (tut == Greifarm.Schlaegt && Arm.Tut == Greifarm.Steckt && g.Schnappt < dran)
        {
            Arm = Arm with { Noch = 0.4f };
        }
        else if (tut == Greifarm.Schlaegt && Arm.Tut == Greifarm.Steckt)
        {
            Arm = Arm with { Noch = Werte.GreiferSteckt };
        }
        if (tut == Greifarm.Hebt && Arm.Tut == Greifarm.Weg)
        {
            g.Schnappt = g.Schnappt < dran ? g.Schnappt + 1 : 0;
            Zielen(g.Schnappt > 0 ? 0.95f : 1.7f);
        }
        g.X = Arm.X;
        g.Y = ArmLiegt ? Arm.Y : g.Angabe.Y;

        void Zielen(float sekunden)
        {
            Arm = (Greifarm.Zielt, sekunden, g.X, BodenUnter(g.X, g.Angabe.Y + 4));
            Melden(Was.ArmZielt, g.X, Arm.Y, nr);
        }
    }

    /// <summary>Stecken seine Finger lange im Boden, ist das Auge offen.</summary>
    public bool GreiferOffen(Gegner g) => ArmLiegt && g.Schnappt >= Werte.RieseLeben - g.Leben;

    private void GreiferTreffen(Gegner g, Schuss s)
    {
        var nr = Gegner.IndexOf(g);
        if (!GreiferOffen(g))
        {
            Melden(Was.Abprall, s.X, s.Y, nr);
            return;
        }
        Melden(Was.GreiferTreffer, s.X, s.Y, nr);
        if ((g.Klappe -= Math.Max(1, s.Schaden)) > 0)
        {
            return;
        }
        // ein Drittel geschafft: er reisst sich los
        g.Leben--;
        g.Klappe = Werte.GreiferAuge;
        g.Schnappt = 99;
        Arm = Arm with { Tut = Greifarm.Hebt, Noch = ArmHebt };
        Melden(Was.RieseTreffer, g.X, g.Oben, nr);
        if (g.Leben > 0)
        {
            return;
        }
        g.Aus = true;
        Arm = default;
        Abgeschaltet++;
        Schuesse.RemoveAll(k => !k.Eigen);
        Melden(Was.RieseAus, g.X, g.Y, nr);
        Ausloesen("riese");
    }

    /// <summary>Nach einem Absturz oder am Pult: Wagen stehen wieder am Anfang, Pakete sind ganz, die Bloecke wie zu Beginn.</summary>
    private void Zuruecksetzen4()
    {
        for (var i = 0; i < _bahnAb.Length; i++)
        {
            _bahnAb[i] = Level.Bahnen[i].Nach == "auf" ? -1 : _bahnAb[i];
        }
        Array.Clear(_bahnRest);
        _traeger = -1;
        Getauscht = false;
        SpurLeeren();
        foreach (var g in Gegner.Where(g => g is { IstGreifer: true, Aus: false }))
        {
            (g.Tut, g.Schnappt) = (Riese.Schlaeft, 0);
        }
    }
}
