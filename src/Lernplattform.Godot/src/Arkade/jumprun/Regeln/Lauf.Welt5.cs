namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Was die Kopie nachmacht: Ort und Haltung der Figur in einem Schritt.</summary>
public readonly record struct Spur(float X, float Y, float Vx, float Vy, int Blick, bool AmBoden, bool Rutscht);

/// <summary>Die fuenfte Welt, in den Gedanken von NULL (Weisung ARK-89): Bits, Sicherungskopie, Feuertore, Umkehrung und Endlosschleife.</summary>
public sealed partial class Lauf
{
    // ---------- Nullen und Einsen ----------

    /// <summary>Die Bloecke stehen gerade andersherum als am Anfang.</summary>
    public bool Getauscht { get; private set; }

    /// <summary>Dieser Block ist gerade eine 1.</summary>
    public bool BitTraegt(int i) => Level.Bits[i].Eins != Getauscht;

    private void BitsWechseln()
    {
        if (Level.Bits.Count > 0)
        {
            Getauscht = !Getauscht;
            Melden(Was.BitWechsel, X, Y);
        }
    }

    // ---------- Sicherungskopie ----------

    /// <summary>Ringspeicher: was die Figur in den letzten Schritten tat; der aelteste Eintrag ist die Kopie.</summary>
    private Spur[] _spur;

    /// <summary>Die rote Kopie, null = in diesem Level gibt es keine.</summary>
    public Spur? Doppel => _spur.Length > 0 ? _spur[Schritte % _spur.Length] : null;

    private Spur Jetzt => new(X, Y, Vx, Vy, Blick, AmBoden, Rutscht);

    private void SpurLeeren() => Array.Fill(_spur, Jetzt);

    private void KopieFolgen()
    {
        if (_spur.Length > 0)
        {
            // hier stand der aelteste Schritt; der naechste ist jetzt der aelteste
            _spur[(Schritte + _spur.Length - 1) % _spur.Length] = Jetzt;
        }
        for (var i = 0; i < Level.Knoepfe.Count; i++)
        {
            var gruppe = Level.Knoepfe[i].Gruppe;
            if (KnopfGedrueckt(i) && Level.Knoepfe.Select((k, j) => k.Gruppe != gruppe || KnopfGedrueckt(j)).All(ja => ja))
            {
                SchleuseAuf(gruppe);
            }
        }
    }

    /// <summary>Steht jemand darauf, die Figur oder ihre Kopie?</summary>
    public bool KnopfGedrueckt(int i)
    {
        var k = Level.Knoepfe[i];
        return Drauf(Jetzt) || (Doppel is { } d && Drauf(d));
        bool Drauf(Spur s) => s.AmBoden && Math.Abs(s.X - k.X) < Knopf.Halb && Math.Abs(s.Y - k.Y) < 0.2f;
    }

    private void SchleuseAuf(string gruppe)
    {
        for (var i = 0; i < Level.Sperren.Count; i++)
        {
            var s = Level.Sperren[i];
            if (s.Art == "schleuse" && s.Gruppe == gruppe && !SperreOffen[i])
            {
                SperreOffen[i] = true;
                Melden(Was.Knopf, X, Y);
                Melden(Was.TorAuf, s.Von, s.Unten, i);
            }
        }
    }

    // ---------- Brandmauer ----------

    /// <summary>Farbe des Schilds, leer = keine.</summary>
    public string Farbe { get; private set; } = "";

    /// <summary>Steht diese Sperre im Weg? Ein Feuertor nicht, wenn der Schild seine Farbe hat.</summary>
    public bool SperreZu(int i) => !SperreOffen[i] && !(Farbe.Length > 0 && Level.Sperren[i] is { Art: "feuer" } s && s.Gruppe == Farbe);

    private void FarbeNehmen()
    {
        foreach (var f in Level.Farben)
        {
            if (Farbe != f.Farbe && AmBoden && Math.Abs(X - f.X) < Farbplatte.Halb && Math.Abs(Y - f.Y) < 0.2f)
            {
                Farbe = f.Farbe;
                Melden(Was.Farbe, f.X, f.Y);
            }
        }
    }

    // ---------- Umkehrung ----------

    /// <summary>Darueber faellt man in einer Umkehrung ins Leere.</summary>
    public const float Himmel = 40;

    /// <summary>Hier zieht die Schwerkraft nach oben: die Figur laeuft an der Decke, <see cref="Y"/> ist dann ihr Kopf.</summary>
    public bool Kopfueber { get; private set; }

    private bool _gespiegelt;

    /// <summary>Hoehe, in der die Figur die Waffe haelt (beim steilen Zielen der Frau tiefer, <see cref="Drehpunkt"/>).</summary>
    private float AnschlagY => Drehpunkt(Zielwinkel()).Y;

    private void Gespiegelt(Action tun)
    {
        Umdrehen();
        _gespiegelt = true;
        tun();
        _gespiegelt = false;
        Umdrehen();

        void Umdrehen() => (Y, Vy) = (-Y - Hoehe, -Vy);
    }

    private void UmkehrPruefen()
    {
        var jetzt = Level.Umkehrungen.Any(u => X > u.Von && X < u.Bis);
        if (jetzt == Kopfueber)
        {
            return;
        }
        Kopfueber = jetzt;
        // mitten im Rutschen oder Stampfen dreht sich alles: sie faellt einfach
        Stampft = false;
        AmBoden = false;
        Melden(Was.Umkehr, X, Y);
    }

    // ---------- Endlosschleife ----------

    /// <summary>Je Schleife ein Bit: ihre Blume ist gefunden, der Flur geht weiter.</summary>
    public int SchleifenOffen { get; private set; }

    /// <summary>So oft ist die Figur schon wieder von vorn losgelaufen (in der laufenden Schleife).</summary>
    public int Runde { get; private set; }

    private void SchleifenPruefen()
    {
        for (var i = 0; i < Level.Schleifen.Count; i++)
        {
            var s = Level.Schleifen[i];
            if ((SchleifenOffen & (1 << i)) != 0 || X < s.Bis || X > s.Bis + 1)
            {
                continue;
            }
            var weit = s.Bis - s.Von;
            X -= weit;
            _sicherX = Math.Min(_sicherX, X);
            foreach (var schuss in Schuesse)
            {
                schuss.X -= weit;
            }
            Runde++;
            Melden(Was.Schleife, X, Y, i);
            Ausloesen("runde" + Runde);
        }
    }
}
