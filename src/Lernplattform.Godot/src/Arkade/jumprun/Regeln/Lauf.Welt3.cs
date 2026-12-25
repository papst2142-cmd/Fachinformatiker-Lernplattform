namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Ablauf des Wachkolosses: schläft, wacht auf, geht und schießt aus der Kanzel, hebt ein Bein, stampft, kniet mit lahmen Beinen, schüttelt sich nach einem Treffer.
/// </summary>
public enum Koloss
{
    Schlaeft, Erwacht, Geht, Hebt, Kniet, Schuettelt,
}

/// <summary>Ablauf des Greifarms von NULL: weg, zielt (sein Schatten steht), schlägt zu, steckt fest (man kann daraufspringen), hebt sich.</summary>
public enum Greifarm
{
    Weg, Zielt, Schlaegt, Steckt, Hebt,
}

/// <summary>Stoßwelle, die nach dem Stampfen des Wachkolosses ueber den Boden laeuft.</summary>
public sealed class Welle
{
    public float X, Y, Von, Bis;
    public int Richtung;

    public Welle Kopie() => (Welle)MemberwiseClone();
}

/// <summary>Die dritte Welt und das Finale: Dampf, Stoersignal, Wachkoloss und NULL.</summary>
public sealed partial class Lauf
{
    // ---------- Dampf und Stoersignal ----------

    private void Dampfen()
    {
        foreach (var d in Level.Daempfe)
        {
            if (Math.Abs(d.X - X) > 14)
            {
                continue;
            }
            if (d.Warnt(Zeit) && !d.Warnt(Zeit - Dt))
            {
                Melden(Was.Dampf, d.X, d.Y);
            }
            if (d.Heiss(Zeit) && Math.Abs(d.X - X) < Dampf.Halb + Halb && Y < d.Y + d.Hoehe && Y + Hoehe > d.Y)
            {
                Treffen();
            }
        }
    }

    private bool[] _stoerungAus = [];

    /// <summary>NULL ruft: Ping faengt nichts ab.</summary>
    public bool PingGestoert { get; private set; }

    /// <summary>Dieses Stoersignal des Levels ist noch an.</summary>
    public bool StoertNoch(int nr) => !_stoerungAus[nr];

    /// <summary>Im Stoersignal sind Pings Ladungen weg, und sie laden nicht nach; danach ist er sofort wieder ganz da.</summary>
    private void PingStoeren()
    {
        var jetzt = false;
        for (var i = 0; i < _stoerungAus.Length; i++)
        {
            jetzt |= !_stoerungAus[i] && X > Level.Stoerungen[i].Von && X < Level.Stoerungen[i].Bis;
        }
        if (PingDa && jetzt != PingGestoert)
        {
            PingLadung = PingMax;
            Melden(jetzt ? Was.PingGestoert : Was.PingFrei, PingX, PingY);
        }
        PingGestoert = jetzt;
        if (jetzt)
        {
            PingLadung = 0;
        }
    }

    // ---------- Wachkoloss ----------

    /// <summary>Hoehe seiner Kanone (vorn an der Kanzel) und so hoch reichen die Beine, beides stehend.</summary>
    public const float KolossKanone = 3.7f, KolossBeinHoch = 3;

    /// <summary>Naeher kommt er der Figur nicht: er draengt niemanden an die Wand.</summary>
    private const float KolossNah = 5.5f;

    /// <summary>Halbe Breite und Hoehe einer Stoßwelle.</summary>
    public const float WelleHalb = 0.35f, WelleHoch = 0.75f;

    public List<Welle> Wellen { get; private set; } = [];

    private void KolossBewegen(Gegner g)
    {
        var (dx, nr, dran) = (X - g.X, Gegner.IndexOf(g), RieseGetroffen(g));
        g.TutNoch -= Dt;
        switch (g.Macht)
        {
            case Koloss.Schlaeft when X > g.Angabe.Von + 4 && X < g.Angabe.Bis && Math.Abs(Y - g.Y) < 1.5f:
                Tun(Koloss.Erwacht, 1.6f, Was.RieseWach);
                break;
            case Koloss.Erwacht or Koloss.Schuettelt or Koloss.Kniet when g.TutNoch <= 0:
                g.Beine = Werte.KolossBeine;
                Gehen();
                break;
            case Koloss.Geht:
                Schießen();
                if (!g.Feuert)
                {
                    g.Richtung = dx < 0 ? -1 : 1;
                    // je mehr die Beine abbekommen haben, desto langsamer geht er
                    var tempo = Werte.KolossTempo * (0.35f + (0.65f * g.Beine / Werte.KolossBeine));
                    g.X = Math.Clamp(g.X + (Math.Abs(dx) > KolossNah ? g.Richtung * tempo * Dt : 0), g.Angabe.Von + g.Halb, g.Angabe.Bis - g.Halb);
                    if (g.TutNoch <= 0)
                    {
                        g.StampfRest = dran;
                        Tun(Koloss.Hebt, 0.85f, Was.KolossHebt);
                    }
                }
                break;
            case Koloss.Hebt when g.TutNoch <= 0:
                Melden(Was.KolossStampft, g.X, g.Y, nr);
                foreach (var seite in (int[])[-1, 1])
                {
                    Wellen.Add(new Welle { X = g.X + (seite * g.Halb), Y = g.Y, Von = g.Angabe.Von, Bis = g.Angabe.Bis, Richtung = seite });
                }
                if (g.StampfRest-- > 0)
                {
                    Tun(Koloss.Hebt, 0.85f, Was.KolossHebt);
                }
                else
                {
                    Gehen();
                }
                break;
        }
        if (!Beruehrt(g))
        {
            return;
        }
        if (Vy < -0.5f && Y > g.Oben - 0.6f)
        {
            // die Kanzel gibt nur unter einem Stampfer nach
            DraufSpringen(g, Stampft && g.Macht == Koloss.Kniet, () => (g.Macht, g.TutNoch) = (Koloss.Schuettelt, 1.2f));
        }
        else if (g.Macht is not (Koloss.Schlaeft or Koloss.Erwacht or Koloss.Schuettelt))
        {
            Treffen();
        }

        void Gehen()
        {
            Tun(Koloss.Geht, 2.8f - (0.3f * dran));
            g.Pause = 0.5f;
        }

        void Tun(Koloss was, float sekunden, Was? melden = null)
        {
            (g.Macht, g.TutNoch) = (was, sekunden);
            if (melden is { } m)
            {
                Melden(m, g.X, g.Y, nr);
            }
        }

        void Schießen() => Zielschießen(g, nr);
    }

    /// <summary>Eine Salve je Runde auf die Stelle, an der die Figur beim Aufleuchten stand; true = sie ist heraus.</summary>
    private bool Zielschießen(Gegner g, int nr)
    {
        if (g.Laedt > 0)
        {
            if ((g.Laedt -= Dt) > 0)
            {
                return false;
            }
            (g.Laedt, g.SalveRest) = (0, g.Angabe.Salve);
        }
        else if (g.SalveRest == 0)
        {
            if ((g.Pause -= Dt) <= 0)
            {
                g.Laedt = Werte.Ankuendigung;
                g.Richtung = X < g.X ? -1 : 1;
                (g.ZielX, g.ZielY) = (X, Y + 0.9f);
                Melden(Was.GegnerLaedt, g.X, g.Y, nr);
            }
            return false;
        }
        else if ((g.SalveZeit -= Dt) > 0)
        {
            return false;
        }
        SalveWeiter(g);
        g.Pause = 99;
        return g.SalveRest == 0;
    }

    /// <summary>Nur das Maschinengewehr legt die Beine lahm; an der Kanzel prallt alles ab.</summary>
    private void KolossTreffen(Gegner g, Schuss s)
    {
        var nr = Gegner.IndexOf(g);
        if (!s.Bremst || s.Y > g.Y + KolossBeinHoch || g.Macht is not (Koloss.Geht or Koloss.Hebt))
        {
            Melden(Was.Abprall, s.X, s.Y, nr);
            return;
        }
        Melden(Was.BeinTreffer, s.X, s.Y, nr);
        if (--g.Beine > 0)
        {
            return;
        }
        (g.Macht, g.TutNoch, g.Laedt, g.SalveRest) = (Koloss.Kniet, Werte.KolossKniet, 0, 0);
        Melden(Was.KolossKniet, g.X, g.Y, nr);
    }

    private void WellenBewegen()
    {
        for (var i = Wellen.Count - 1; i >= 0; i--)
        {
            var w = Wellen[i];
            w.X += w.Richtung * Werte.WellenTempo * Dt;
            if (w.X < w.Von || w.X > w.Bis)
            {
                Wellen.RemoveAt(i);
            }
            else if (Math.Abs(w.X - X) < WelleHalb + Halb && Y < w.Y + WelleHoch && Y + Hoehe > w.Y)
            {
                Treffen();
            }
        }
    }

    // ---------- NULL ----------

    /// <summary>Halbe Breite und Hoehe der Hand, auf die man springen kann, solange sie feststeckt.</summary>
    public const float ArmHalb = 0.95f, ArmHoch = 2.3f;

    /// <summary>So lange faellt und hebt sich der Arm.</summary>
    public const float ArmFall = 0.14f, ArmHebt = 0.6f;

    /// <summary>Der Greifarm: was er tut, wie lange noch, wo er aufschlaegt.</summary>
    public (Greifarm Tut, float Noch, float X, float Y) Arm { get; private set; }

    public bool ArmLiegt => Arm.Tut == Greifarm.Steckt;

    /// <summary>So viele seiner drei Sicherungen sind heraus.</summary>
    public int NullSicherungen => Gegner.Count(g => g is { IstSicherung: true, Aus: true, Angabe.Gruppe: "null" });

    private void NullBewegen(Gegner g)
    {
        if (g.Blickt == Riesenauge.Schlaeft)
        {
            if (X > g.Angabe.Von + 4 && X < g.Angabe.Bis)
            {
                (g.Blickt, g.Pause) = (Riesenauge.Erwacht, 1.8f);
                Melden(Was.RieseWach, g.X, g.Y, Gegner.IndexOf(g));
            }
            return;
        }
        var raus = NullSicherungen;
        ArmBewegen();
        if (Zielschießen(g, Gegner.IndexOf(g)))
        {
            // mit jeder gezogenen Sicherung wird er schneller
            g.Pause = (Ruhig ? 1.4f : 0) + 2.3f - (0.35f * raus);
            if (raus > 0 && Arm.Tut == Greifarm.Weg)
            {
                // auf den Schuss folgt der Arm, dorthin, wo die Figur jetzt steht
                var x = NebenPlatte(Math.Clamp(X, g.Angabe.Von + 1.5f, g.Angabe.Bis - 1.5f));
                Arm = (Greifarm.Zielt, Werte.ArmZielt - (0.12f * raus), x, BodenUnter(x, Y));
                Melden(Was.ArmZielt, x, Arm.Y);
            }
        }
    }

    /// <summary>Wer unter einer Plattform steht, den trifft der Arm nicht durch sie hindurch: er schlaegt an ihrem naeheren Rand auf.</summary>
    private float NebenPlatte(float x)
    {
        const float frei = ArmHalb + 0.15f;
        foreach (var p in Level.Platten.Where(p => Y < p.Y - 0.1f && Math.Abs(x - p.X) < (p.Breite / 2) + frei))
        {
            return p.X + ((x < p.X ? -1 : 1) * ((p.Breite / 2) + frei));
        }
        return x;
    }

    private void ArmBewegen()
    {
        if (Arm.Tut == Greifarm.Weg)
        {
            return;
        }
        Arm = Arm with { Noch = Arm.Noch - Dt };
        if (Arm.Noch > 0)
        {
            return;
        }
        switch (Arm.Tut)
        {
            case Greifarm.Zielt:
                Arm = Arm with { Tut = Greifarm.Schlaegt, Noch = ArmFall };
                break;
            case Greifarm.Schlaegt:
                Arm = Arm with { Tut = Greifarm.Steckt, Noch = Werte.ArmSteckt };
                Melden(Was.ArmSchlaegt, Arm.X, Arm.Y);
                if (Math.Abs(X - Arm.X) < ArmHalb + Halb && Y < Arm.Y + ArmHoch && Y + Hoehe > Arm.Y)
                {
                    Treffen();
                }
                break;
            case Greifarm.Steckt:
                Arm = Arm with { Tut = Greifarm.Hebt, Noch = ArmHebt };
                break;
            default:
                Arm = default;
                break;
        }
    }

    /// <summary>Sicherungen unter einer Haube: die eine zieht man im Vorbeigehen, die andere braucht einen Stampfer.</summary>
    private void HaubeBeruehren(Gegner g)
    {
        if (!Beruehrt(g))
        {
            return;
        }
        if (g.Angabe.Weg == "ziehen")
        {
            Abschalten(g);
        }
        else if (Vy < -0.5f && Y > g.Oben - 0.6f)
        {
            var stampft = Stampft;
            Y = g.Oben;
            Vy = Werte.Absprung;
            _doppelt = true;
            _aufstieg = Stampft = false;
            if (stampft)
            {
                Abschalten(g);
            }
            else
            {
                Melden(Was.Abprall, X, g.Oben, Gegner.IndexOf(g));
            }
        }
    }

    private void NullVerliertSicherung(Gegner g)
    {
        var raus = NullSicherungen;
        Melden(Was.SicherungAus, g.X, g.Y, raus);
        // gespeichert: ein Fehler danach kostet nicht die Herzen von davor
        Herzen = HerzenMax;
        PingLadung = PingGestoert ? 0 : PingMax;
        if (raus == Gegner.Count(k => k.IstSicherung && k.Angabe.Gruppe == "null"))
        {
            g.Aus = true;
            Abgeschaltet++;
            Arm = default;
            Schuesse.RemoveAll(s => !s.Eigen);
            Melden(Was.NullAus, g.X, g.Y, Gegner.IndexOf(g));
        }
        Ausloesen("sicherung" + raus);
    }
}
