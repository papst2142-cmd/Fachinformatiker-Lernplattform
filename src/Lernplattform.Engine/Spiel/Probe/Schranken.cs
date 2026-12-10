using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 1.58.0 (Plan P3 T3, Nico 3b und P12-777: "Drehen etwa 2 s, Blinken ab Zugannaeherung, Autos halten davor, nachts bei
/// offener Schranke dunkle Lichter"): die Schranken der Bahnuebergaenge bewegen sich mit dem Zug. Je Ausstattung
/// (<see cref="Bahnuebergang.Kreuz"/> mit <see cref="Bahnuebergang.Kreuz.Beweglich"/>) eine <see cref="Stelle"/> mit dem Bereich
/// der Strasse auf der Linie des Zugs (<see cref="Zugbahn"/>). Kommt der Zug (er erreicht den Bereich in hoechstens
/// <see cref="Vorlauf"/> Sekunden) oder steht er darin, blinken die Lichter; nach <see cref="Vorwarnen"/> Sekunden senkt sich der Baum
/// in <see cref="DrehSekunden"/>, bleibt unten, bis der letzte Wagen den Bereich verlassen hat, und hebt sich dann in derselben Zeit;
/// die Lichter blinken, bis er ganz offen ist. <see cref="Verkehr"/> haelt Autos vor der Schranke, solange sie nicht ganz offen ist
/// (wie vor einer roten Ampel). Nur Darstellung: kein Einfluss auf Spielstand, Spielzeit oder Fingerabdruecke. Kein Zufall: gleiche
/// Schritte und gleiche Zuglagen geben gleiche Zustaende.
/// </summary>
public sealed class Schranken
{
    /// <summary>So lange blinken die Lichter, bevor sich der Baum senkt (Autos, die schon ueber der Haltelinie sind, raeumen den Bereich; E1).</summary>
    public const double Vorwarnen = 3;

    /// <summary>Senken und Heben (Nico P12-777: etwa 2 s).</summary>
    public const double DrehSekunden = 2;

    /// <summary>So viele Sekunden vor dem Zug ist der Baum ganz unten (Reserve).</summary>
    public const double Reserve = 1;

    /// <summary>Vorlauf: der Zug erreicht den Bereich in hoechstens so vielen Sekunden = Blinken beginnt.</summary>
    public const double Vorlauf = Vorwarnen + DrehSekunden + Reserve;

    /// <summary>Steht der Zug naeher als so weit am Bereich und faehrt nicht weg (z. B. am Bahnsteig), bleibt die Schranke zu.</summary>
    public const float Nah = 1f;

    /// <summary>Blinktakt der Lichter (Sekunden je Takt, die erste Haelfte an).</summary>
    public const double Blinktakt = 1;

    /// <summary>Ein Auto haelt, wenn seine Front so weit vor der Linie der Schranke ist (von, bis; wie die Haltelinie der Ampel).</summary>
    public const float HalteVon = 0.05f, HalteBis = 0.6f;

    /// <summary>Hoechstens so weit liegt die Mitte eines Uebergangs von der Linie des Zugs (sonst gehoert er zu einem anderen Gleis).</summary>
    public const float GleisNah = 1f;

    /// <summary>Eine Ausstattung mit ihrem Zustand.</summary>
    public sealed class Stelle
    {
        internal Stelle(Bahnuebergang.Kreuz kreuz, float von, float bis, bool amZug)
        {
            Kreuz = kreuz;
            Von = von;
            Bis = bis;
            AmZug = amZug;
        }

        /// <summary>Die Ausstattung (Lage, Baum, Strassenpunkt).</summary>
        public Bahnuebergang.Kreuz Kreuz { get; }

        /// <summary>Bereich der Strasse auf der Linie des Zugs (Weg von, bis).</summary>
        public float Von { get; }

        /// <summary>Ende des Bereichs.</summary>
        public float Bis { get; }

        /// <summary>Liegt der Uebergang an der Linie des Zugs? Sonst bleibt die Schranke immer offen.</summary>
        public bool AmZug { get; }

        /// <summary>0 = offen (Baum senkrecht) bis 1 = zu (waagrecht).</summary>
        public float Zu { get; internal set; }

        /// <summary>Blinklicht an (Zug kommt, Baum nicht ganz offen).</summary>
        public bool Warnt { get; internal set; }

        /// <summary>Sekunden seit Beginn des Blinkens.</summary>
        public double WarnZeit { get; internal set; }

        /// <summary>Ganz offen und kein Blinken: Autos fahren.</summary>
        public bool Offen => Zu <= 0f && !Warnt;

        /// <summary>Leuchten die Lichter gerade (Blinken: erste Haelfte jedes <see cref="Blinktakt"/>)? Bei offener Schranke dunkel.</summary>
        public bool LichtAn => Warnt && WarnZeit % Blinktakt < Blinktakt / 2;
    }

    private readonly Zugbahn? _bahn;
    private readonly List<Stelle> _stellen;
    private float? _letzteFront;

    private Schranken(Zugbahn? bahn, List<Stelle> stellen)
    {
        _bahn = bahn;
        _stellen = stellen;
    }

    /// <summary>Alle beweglichen Ausstattungen der Stadt.</summary>
    public IReadOnlyList<Stelle> Stellen => _stellen;

    /// <summary>Ist irgendeine Schranke nicht ganz offen (dann braucht die Darstellung jedes Bild)?</summary>
    public bool Bewegt
    {
        get
        {
            foreach (var s in _stellen)
            {
                if (!s.Offen)
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// Die Schranken der Szene (nur bewegliche Ausstattungen, <see cref="Bahnuebergang.Neu"/>); null ohne eine. Je Uebergang gehoeren
    /// zwei Ausstattungen zusammen (gegenueber, Blick entgegengesetzt); die Mitte zwischen ihren Strassenpunkten ist die Mitte des
    /// Uebergangs, der Bereich auf der Linie reicht zu beiden Seiten so weit wie die Strasse mit Gehweg (Mast) quer zum Gleis.
    /// </summary>
    public static Schranken? Fuer(StadtSzene szene)
    {
        var kreuze = szene.Andreaskreuze.Where(k => k.Beweglich).ToList();
        if (kreuze.Count == 0)
        {
            return null;
        }
        var bahn = szene.Zug;
        var stellen = new List<Stelle>(kreuze.Count);
        foreach (var k in kreuze)
        {
            var mitte = k.Strassenpunkt;
            Bahnuebergang.Kreuz? partner = null;
            var bester = 4f;
            foreach (var j in kreuze)
            {
                var a = Vector2.Distance(j.Strassenpunkt, k.Strassenpunkt);
                if (!ReferenceEquals(j, k) && Vector2.Dot(j.Blick, k.Blick) < -0.9f && a < bester)
                {
                    (partner, bester) = (j, a);
                }
            }
            if (partner is not null)
            {
                mitte = (k.Strassenpunkt + partner.Strassenpunkt) / 2;
            }
            if (bahn is null)
            {
                stellen.Add(new Stelle(k, 0, 0, false));
                continue;
            }
            var (weg, abstand) = bahn.WegBei(mitte);
            var (_, richtung) = bahn.Punkt(weg);
            var sinus = MathF.Max(MathF.Abs((richtung.X * k.Blick.Y) - (richtung.Y * k.Blick.X)), 0.2f);
            var halb = (k.Achse + 0.2f) / sinus;
            stellen.Add(new Stelle(k, weg - halb, weg + halb, abstand < GleisNah));
        }
        return new Schranken(bahn, stellen);
    }

    /// <summary>
    /// Alle Schranken um <paramref name="sekunden"/> weiter; <paramref name="zugVorne"/> = Weg der Front des Zugs auf
    /// <see cref="StadtSzene.Zug"/> (null = kein Zug zu sehen). Das Tempo des Zugs kommt aus dem Unterschied zur letzten Lage.
    /// </summary>
    public void Weiter(double sekunden, float? zugVorne)
    {
        if (sekunden <= 0)
        {
            return;
        }
        var tempo = zugVorne is { } f0 && _letzteFront is { } l0 ? (float)((f0 - l0) / sekunden) : 0f;
        _letzteFront = zugVorne;
        var laenge = _bahn?.Laenge ?? 0f;
        var dreh = (float)(sekunden / DrehSekunden);
        foreach (var s in _stellen)
        {
            if (!s.AmZug)
            {
                continue;
            }
            var belegt = false;
            var kommt = false;
            if (zugVorne is { } front)
            {
                var hinten = front - laenge;
                belegt = front >= s.Von && hinten <= s.Bis;
                if (!belegt)
                {
                    // vor dem Bereich (Front naht von unten) oder dahinter (Ende naht von oben)
                    var davor = front < s.Von;
                    var abstand = davor ? s.Von - front : hinten - s.Bis;
                    var hin = davor ? tempo > 1e-4f : tempo < -1e-4f;
                    var weg = davor ? tempo < -1e-4f : tempo > 1e-4f;
                    kommt = (hin && abstand / MathF.Abs(tempo) < Vorlauf) || (abstand < Nah && !weg);
                }
            }
            if (belegt || kommt)
            {
                if (!s.Warnt)
                {
                    s.Warnt = true;
                    s.WarnZeit = 0;
                }
                else
                {
                    s.WarnZeit += sekunden;
                }
                // Sicherung: steht ein Wagen im Bereich, ist die Schranke zu (sonst nur, wenn der Zug ploetzlich nah erscheint)
                s.Zu = belegt ? 1f : s.WarnZeit >= Vorwarnen ? MathF.Min(1f, s.Zu + dreh) : s.Zu;
                continue;
            }
            if (s.Warnt)
            {
                s.WarnZeit += sekunden;
            }
            s.Zu = MathF.Max(0f, s.Zu - dreh);
            if (s.Zu <= 0f)
            {
                s.Warnt = false;
                s.WarnZeit = 0;
            }
        }
    }

    /// <summary>
    /// Muss ein Auto mit der Front bei <paramref name="ort"/> in Fahrtrichtung <paramref name="richtung"/> vor einer Schranke halten,
    /// die nicht ganz offen ist (Front zwischen <see cref="HalteVon"/> und <see cref="HalteBis"/> vor der Linie der Schranke, auf
    /// ihrer Strasse, in der Richtung, die sie sperrt)?
    /// </summary>
    public bool Sperrt(Vector2 ort, Vector2 richtung)
    {
        foreach (var s in _stellen)
        {
            if (s.Offen)
            {
                continue;
            }
            var k = s.Kreuz;
            if (Vector2.Dot(richtung, k.Gesperrt) < 0.7f)
            {
                continue;
            }
            var zur = k.Strassenpunkt - ort;
            var voraus = Vector2.Dot(zur, richtung);
            if (voraus < HalteVon || voraus > HalteBis)
            {
                continue;
            }
            if (MathF.Abs((zur.X * richtung.Y) - (zur.Y * richtung.X)) < 0.45f)
            {
                return true;
            }
        }
        return false;
    }
}
