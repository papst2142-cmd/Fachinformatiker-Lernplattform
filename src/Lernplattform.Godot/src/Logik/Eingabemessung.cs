using System.Globalization;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.67.2 (Weisung GU-45al Punkt 2, Nico 23.12.2026 11:06 MEZ: "Ich konnte mich null mehr bewegen ... Die Tasten haben nicht mehr
/// reagiert"): Eingabe-Messung des Godot-Spiels fuer den Bericht, wie die "Wartezeit der Eingabe" im Lernteil. Je Stick die Zeit vom
/// Erscheinen bis zum ersten Bild mit Wirkung (Figur geht bzw. Kamera dreht), Stoesse ohne jede Wirkung, der Ausschlag; Knoepfe
/// gedrueckt und getippt; verlorene Loslassen mit Grund; die laengste Zeit, in der ein Finger gemerkt war, ohne Stick zu sein (ein
/// haengender Finger sperrte bis A 1.67.1 alle Sticks); Wechsel der Ich-Sicht. Reine Logik ohne Godot; je Bild nur Additionen und
/// Vergleiche, keine Speicheranforderung (das Spiel wird nicht langsamer).
/// </summary>
public sealed class Eingabemessung
{
    /// <summary>Warum ein Finger geloest wurde, ohne dass sein Loslassen bei der Kamera ankam.</summary>
    public enum Grund
    {
        /// <summary>Das Spiel verlor den Fokus oder ging in den Hintergrund (Systemgeste, Hinweis, anderes Fenster).</summary>
        Fokus,

        /// <summary>Tafel, Laden oder Anordnen lag darueber und nahm das Loslassen.</summary>
        Verdeckt,

        /// <summary>Das System hat die Beruehrung abgebrochen (Canceled).</summary>
        Abgebrochen,
    }

    /// <summary>Haeufigkeit der Zeiten bis zur Wirkung in Schritten von 1 ms bis 2000 ms (alles darueber zaehlt als 2000 ms).</summary>
    public const int Bis = 2000;

    /// <summary>Ab diesem Ausschlag (0 bis 1) zaehlt ein Stick als gedrueckt (ueber der Totzone der Steuerung).</summary>
    public const double AusschlagAb = 0.3;

    private sealed class StickZahlen
    {
        public readonly long[] Fach = new long[Bis + 1];

        /// <summary>A 1.69.1 (EE-W62i F3 a): Zeit vom ersten Bild mit Ausschlag ab <see cref="AusschlagAb"/> bis zur Wirkung (der Teil
        /// des Programms; die Zeit davor ist der Weg des Daumens bis zum Ausschlag).</summary>
        public readonly long[] FachProgramm = new long[Bis + 1];
        public long Stoesse, OhneWirkung, Bilder;
        public double AbMs = -1, AusschlagMs = -1, SummeAusschlag, MaxAusschlag;
        public bool Gewirkt, Gedrueckt;

        public void Bild(double jetztMs, bool aktiv, double ausschlag, bool wirkung)
        {
            if (!aktiv)
            {
                if (AbMs >= 0 && Gedrueckt && !Gewirkt)
                {
                    OhneWirkung++;
                }
                (AbMs, AusschlagMs, Gewirkt, Gedrueckt) = (-1, -1, false, false);
                return;
            }
            if (AbMs < 0)
            {
                (AbMs, AusschlagMs, Gewirkt, Gedrueckt) = (jetztMs, -1, false, false);
                Stoesse++;
            }
            if (AusschlagMs < 0 && ausschlag >= AusschlagAb)
            {
                AusschlagMs = jetztMs;
            }
            Bilder++;
            SummeAusschlag += ausschlag;
            MaxAusschlag = Math.Max(MaxAusschlag, ausschlag);
            Gedrueckt |= ausschlag >= AusschlagAb;
            if (!Gewirkt && ausschlag >= AusschlagAb && wirkung)
            {
                Gewirkt = true;
                Fach[(int)Math.Clamp(Math.Round(jetztMs - AbMs), 0, Bis)]++;
                FachProgramm[(int)Math.Clamp(Math.Round(jetztMs - AusschlagMs), 0, Bis)]++;
            }
        }

        public string Zeile(string name)
        {
            long n = 0;
            foreach (var x in Fach)
            {
                n += x;
            }
            var zeiten = n == 0 ? "-" : Anteil(Fach, 0.5, n) + "/" + Anteil(Fach, 0.95, n) + "/" + Anteil(Fach, 1, n);
            var programm = n == 0 ? "-" : Anteil(FachProgramm, 0.5, n) + "/" + Anteil(FachProgramm, 0.95, n) + "/" + Anteil(FachProgramm, 1, n);
            return string.Create(CultureInfo.InvariantCulture,
                $"  {name}: {Stoesse} mal, bis Wirkung {zeiten} ms ({n} mit Wirkung; davon Programm ab Ausschlag {AusschlagAb:0.0} {programm} ms), ganz ohne Wirkung {OhneWirkung} mal, Ausschlag Mittel {(Bilder > 0 ? SummeAusschlag / Bilder : 0):0.00} hoechster {MaxAusschlag:0.00}");
        }

        private static string Anteil(long[] fach, double anteil, long n)
        {
            var ziel = Math.Max(1, (long)Math.Ceiling(n * anteil));
            long summe = 0;
            for (var i = 0; i < fach.Length; i++)
            {
                summe += fach[i];
                if (summe >= ziel)
                {
                    return i.ToString(CultureInfo.InvariantCulture);
                }
            }
            return Bis.ToString(CultureInfo.InvariantCulture);
        }
    }

    private readonly StickZahlen _links = new(), _rechts = new();
    private readonly int[] _verloren = new int[3];
    private long _knopfGedrueckt, _knopfGetippt, _ichAn, _ichAus;
    private double _fingerAb = -1, _fingerLaengsteMs;
    private bool? _ichVorher;

    /// <summary>Ein Finger wurde geloest, weil sein Loslassen nicht ankam (<paramref name="grund"/>).</summary>
    public void Verloren(Grund grund) => _verloren[(int)grund]++;

    /// <summary>Zahl der Loesungen aus diesem Grund.</summary>
    public int VerlorenZahl(Grund grund) => _verloren[(int)grund];

    /// <summary>Ein runder Knopf wurde gedrueckt (<paramref name="getippt"/> = false) bzw. hat getippt (true).</summary>
    public void Knopf(bool getippt)
    {
        if (getippt)
        {
            _knopfGetippt++;
        }
        else
        {
            _knopfGedrueckt++;
        }
    }

    /// <summary>
    /// Je Bild: Sticks (aktiv, Ausschlag 0 bis 1) und ob in diesem Bild die Figur ging bzw. die Kamera drehte; Zahl der Finger, die
    /// gemerkt sind, ohne Stick zu sein; Ich-Sicht an oder aus.
    /// </summary>
    public void Bild(double jetztMs, bool linksAktiv, double linksAusschlag, bool figurGing, bool rechtsAktiv, double rechtsAusschlag,
        bool kameraDrehte, int fingerOhneStick, bool ich)
    {
        _links.Bild(jetztMs, linksAktiv, linksAusschlag, figurGing);
        _rechts.Bild(jetztMs, rechtsAktiv, rechtsAusschlag, kameraDrehte);
        if (fingerOhneStick > 0)
        {
            if (_fingerAb < 0)
            {
                _fingerAb = jetztMs;
            }
            _fingerLaengsteMs = Math.Max(_fingerLaengsteMs, jetztMs - _fingerAb);
        }
        else
        {
            _fingerAb = -1;
        }
        if (_ichVorher is { } vorher && vorher != ich)
        {
            if (ich)
            {
                _ichAn++;
            }
            else
            {
                _ichAus++;
            }
        }
        _ichVorher = ich;
    }

    /// <summary>Zeilen fuer den Bericht; <paramref name="nummerNeu"/> = Finger, die erst ein neuer Druck mit derselben Nummer loeste
    /// (<see cref="KameraFuehrung.VerloreneLoslassen"/>).</summary>
    public IReadOnlyList<string> Zeilen(int nummerNeu) =>
    [
        "Eingabe im Spiel (Zeit bis Wirkung = Stick erscheint bis erstes Bild, in dem die Figur geht bzw. die Kamera dreht; Programm = ab dem ersten Bild mit Ausschlag bis zur Wirkung, der Rest ist der Weg des Daumens; Mitte/95 %/hoechste in ms; ohne Wirkung = Stick gedrueckt, aber nichts bewegte sich):",
        _links.Zeile("Stick links (gehen)"),
        _rechts.Zeile("Stick rechts (umsehen)"),
        string.Create(CultureInfo.InvariantCulture, $"  Runde Knoepfe: gedrueckt {_knopfGedrueckt}, getippt {_knopfGetippt}"),
        string.Create(CultureInfo.InvariantCulture,
            $"  Verlorenes Loslassen (Finger geloest): Fokus/Hintergrund {_verloren[0]}, Tafel/Laden darueber {_verloren[1]}, vom System abgebrochen {_verloren[2]}, Nummer neu vergeben {nummerNeu}"),
        string.Create(CultureInfo.InvariantCulture,
            $"  Laengste Zeit mit gemerktem Finger ohne Stick: {_fingerLaengsteMs / 1000:0.0} s; Ich-Sicht an {_ichAn} mal, aus {_ichAus} mal"),
    ];
}
