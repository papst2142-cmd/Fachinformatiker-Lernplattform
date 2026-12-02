using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Core.Stadtbau;

/// <summary>
/// Welle D2 (Weisung P12-157, Kurzplan P12-97 Punkt c): Dreiecke und Aufrufe eines Bilds draussen OHNE Grafikkarte, mit
/// denselben Regeln wie das Zeichnen in <c>StadtFlaeche</c>: Netz der Stadt (fern ab <see cref="StadtSzene.FernAb"/> die
/// Fernform), Kleingruen bis <see cref="StadtSzene.GruenBis"/>, Paket-Netz nah/fern (seit Welle 327 nur die Zellen im
/// Sichtkegel, aufeinanderfolgende in einem Aufruf: <see cref="Netz.Laeufe"/>), je Satz des Instancing die Stuecke im
/// Sichtkegel (ein Aufruf je Satz mit Stuecken im Bild), die Lampen der Ampeln (ein Aufruf, seit A 0.60.0), je Haus im Sichtkegel ein Aufruf (fern die Fernform). Das ist
/// der feste Teil (<see cref="Bild"/>); dazu kommt, was sich bewegt (<see cref="Bewegt"/>: Autos oder Festgestalten,
/// Figur zweimal, Kreis, Zielmarke, Pakete vor der Tuer). Der Start-Test vergleicht beides mit dem gezeichneten Bild.
/// </summary>
public static partial class StadtbauGrenzen
{
    /// <summary>Die Groessen der Netze einer Szene (einmal je Bau gemerkt), rechnet je Kamera nur noch Sichtkegel.</summary>
    public sealed class Draussen
    {
        private readonly long _stadt;
        private readonly long _stadtFern;
        private readonly long? _gruen;
        private readonly Netz? _paketNah;
        private readonly Netz? _paketFern;
        private readonly List<(Vector3 Mitte, float Halb, long Nah, long Fern, Huelle Huelle)> _haeuser = [];
        private readonly IReadOnlyList<InstanzSatz> _saetze;
        private readonly long? _ampelLichter;

        public Draussen(StadtSzene szene, StadtSzene.Fertig f)
        {
            _stadt = f.Stadt.Indizes.Count / 3;
            _stadtFern = (f.StadtFern ?? f.Stadt).Indizes.Count / 3;
            _gruen = f.Gruen is { } g ? g.Indizes.Count / 3 : null;
            if (f.PaketNah is { } pn && f.PaketFern is { } pf)
            {
                (_paketNah, _paketFern) = (pn, pf);
            }
            foreach (var haus in szene.Haeuser)
            {
                var nah = f.Haeuser[haus];
                var (mitte, halb) = nah.Kugel();
                var fern = f.HaeuserFern?.GetValueOrDefault(haus) ?? nah;
                var huelle = Huelle.Fuer(nah);
                Huellen[haus] = huelle;
                _haeuser.Add((mitte, halb, nah.Indizes.Count / 3, fern.Indizes.Count / 3, huelle));
            }
            _saetze = f.Instanzen?.Saetze ?? [];
            // Welle A 0.60.0: die Lampen der Ampeln (ein Aufruf, alle Gruppen, auch die gerade dunklen)
            _ampelLichter = f.AmpelLichter?.Sum(n => (long)n.Indizes.Count / 3);
        }

        /// <summary>Welle Grafik G3a: Huelle je Haus (nahes Netz), die Verdecker der Zaehlung mit Verdeckung.</summary>
        public Dictionary<StadtHaus, Huelle> Huellen { get; } = [];

        /// <summary>
        /// Welle Grafik G3a (Weisung P12-578): das Tiefenbild fuer Kamera <paramref name="sichtProj"/> mit Auge <paramref name="auge"/>
        /// wie im Spiel (alle Haeuser ausser den halb durchsichtigen <paramref name="durchsichtig"/>, innere Kaesten jetzt gerechnet);
        /// null = nichts verdeckt. Nur zur Info: die Grenzen zaehlen ohne Verdeckung (Nico P12-573 Antwort 2a).
        /// </summary>
        public Tiefenbild? Tiefe(Matrix4x4 sichtProj, Vector3 auge, ISet<StadtHaus>? durchsichtig = null, Tiefenbild? ziel = null) =>
            (ziel ?? new Tiefenbild()).Fuellen(sichtProj, auge, Huellen, durchsichtig, warten: true);

        /// <summary>
        /// Fester Teil eines Bilds mit Kamera <paramref name="sichtProj"/> im Abstand <paramref name="abstand"/>;
        /// <paramref name="ohneSparen"/> = wie <c>StadtFlaeche.OhneSparenFuerTests</c> (kein Sichtkegel, keine Fernform).
        /// Welle Grafik G1: <paramref name="werte"/> = Werte der Grafikstufe (null = Mittel, der Stand vor G1).
        /// </summary>
        public (long Dreiecke, int Aufrufe) Bild(Matrix4x4 sichtProj, float abstand, bool ohneSparen = false, Grafikwerte? werte = null) =>
            BildJe(sichtProj, abstand, [werte ?? Grafikstufen.Mittel], ohneSparen)[0];

        /// <summary>
        /// Welle Grafik G1: dasselbe Bild fuer mehrere Grafikstufen auf einmal (der Sichtkegel je Haus und Satz wird nur
        /// einmal gerechnet; das Werkzeug zeigt Niedrig und Hoch neben Mittel).
        /// </summary>
        /// <remarks>
        /// Welle Grafik G3a: mit <paramref name="tiefe"/> (<see cref="Tiefe"/>) zaehlt jede Stufe ohne Fernbild wie das Spiel mit
        /// Verdeckung (Haeuser, Zellen des Paket-Netzes an den Enden der Laeufe, Stuecke des Instancing); nur zur Info.
        /// </remarks>
        public (long Dreiecke, int Aufrufe)[] BildJe(Matrix4x4 sichtProj, float abstand, IReadOnlyList<Grafikwerte> werte, bool ohneSparen = false,
            Tiefenbild? tiefe = null)
        {
            if (ohneSparen)
            {
                tiefe = null;
            }
            // V3b: Sichtkegel einmal je Bild (gleiche Rechnung je Kugel)
            var kegel = new Sichtkegel(sichtProj);
            var n = werte.Count;
            var dreiecke = new long[n];
            var aufrufe = new int[n];
            var fern = new bool[n];
            var gruen = new bool[n];
            var laeufe = new List<(int Start, int Anzahl)>();
            for (var i = 0; i < n; i++)
            {
                fern[i] = werte[i].Fern(abstand) && !ohneSparen;
                gruen[i] = werte[i].Gruen(abstand);
                dreiecke[i] = fern[i] ? _stadtFern : _stadt;
                aufrufe[i] = 1;
                if (_gruen is { } g && gruen[i])
                {
                    dreiecke[i] += g;
                    aufrufe[i]++;
                }
                if (_paketNah is { } pn && _paketFern is { } pf)
                {
                    // Welle 327: nur die Zellen im Bild, aufeinanderfolgende in einem Aufruf (wie StadtFlaeche)
                    var paket = werte[i].Fern(abstand) ? pf : pn;
                    Netz.LaeufeVerdeckt(paket.Zellen, paket.Indizes.Count, kegel, ohneSparen, fern[i] ? null : tiefe, laeufe);
                    foreach (var (_, anzahl) in laeufe)
                    {
                        dreiecke[i] += anzahl / 3;
                        aufrufe[i]++;
                    }
                }
                if (_ampelLichter is { } al)
                {
                    dreiecke[i] += al;
                    aufrufe[i]++;
                }
            }
            foreach (var s in _saetze)
            {
                if (s.Ziel == Instanzen.Gruen && !gruen.Any(x => x))
                {
                    continue;
                }
                var zahl = s.ImBild(kegel, null, alle: ohneSparen);
                var zahlMit = tiefe is null ? zahl : s.ImBild(kegel, null, tiefe, out _);
                if (zahl <= 0)
                {
                    continue;
                }
                for (var i = 0; i < n; i++)
                {
                    if (s.Ziel == Instanzen.Gruen && !gruen[i])
                    {
                        continue;
                    }
                    // Welle G3a: verdeckt nur ohne Fernbild (wie das Spiel)
                    var z = fern[i] ? zahl : zahlMit;
                    if (z <= 0)
                    {
                        continue;
                    }
                    dreiecke[i] += (long)z * (fern[i] && s.Fern is not null ? s.DreieckeFern : s.DreieckeNah);
                    aufrufe[i]++;
                }
            }
            foreach (var (mitte, halb, nah, hausFern, huelle) in _haeuser)
            {
                if (!ohneSparen && (halb < 0 || !kegel.Enthaelt(mitte, halb)))
                {
                    continue;
                }
                var weg = tiefe is not null && tiefe.Verdeckt(huelle.Min, huelle.Max);
                for (var i = 0; i < n; i++)
                {
                    if (weg && !fern[i])
                    {
                        continue;
                    }
                    dreiecke[i] += fern[i] ? hausFern : nah;
                    aufrufe[i]++;
                }
            }
            var ergebnis = new (long, int)[n];
            for (var i = 0; i < n; i++)
            {
                ergebnis[i] = (dreiecke[i], aufrufe[i]);
            }
            return ergebnis;
        }
    }
}
