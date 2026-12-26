using System.Globalization;
using Lernplattform.Core.Stadtbau;
using Lernplattform.Core.Texte;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 0.67.0 (Weisung P12-204, Sammelliste 302, Nico 4a 5a): mit dem Bus von A nach B. Gibt es Haltestellen (Fassung 0:
/// keine), bietet die Ortsliste neben „Hingehen“ den Knopf „Mit dem Bus“, wenn die Fahrt weniger Minuten kostet als zu Fuss
/// (<see cref="Busfahrt"/>). Die Fahrt ist kostenlos und ein einziges Ereignis <see cref="Stadt.Gegangen"/> mit
/// <c>"mit": "bus"</c> (<see cref="Stadt.Bus"/>); danach geht die Figur zur Haltestelle, faehrt im Zeitraffer (hoechstens
/// <see cref="Busfahrt.ZeitrafferSekunden"/>, Antippen ueberspringt) und geht von der Ausstiegs-Haltestelle zum Ziel. Waehrend
/// der Fahrt ist die Figur im Bus (<see cref="ImBus"/>): die Darstellung zeichnet den Bus der Linie an ihrer Stelle.
/// </summary>
public sealed partial class StadtSpiel
{
    /// <summary>Punkte des Wegs vor der Fahrt (zu Fuss zur Haltestelle), danach <see cref="_busPunkte"/> Punkte im Bus.</summary>
    private int _vorBus;

    private int _busPunkte;

    private double _busTempo = Tempo;

    private Buslinie.Linie? _linie;

    private StadtSzene? _linieSzene;

    /// <summary>Die Figur sitzt im Bus (Zeitraffer).</summary>
    public bool ImBus => _vorBus == 0 && _busPunkte > 0;

    /// <summary>Die Figur ist auf dem Weg mit dem Bus (zur Haltestelle, im Bus).</summary>
    public bool MitBusUnterwegs => _busPunkte > 0;

    /// <summary>Die Buslinie der Szene (je Szene einmal gerechnet; ohne Haltestelle null).</summary>
    public Buslinie.Linie? Linie
    {
        get
        {
            if (_linieSzene != Szene)
            {
                _linieSzene = Szene;
                _linie = Szene.Haltestellen.Count == 0 ? null : Buslinie.Anlegen(Szene.Strassen, Szene.Haltestellen);
            }
            return _linie;
        }
    }

    private void WegLeeren()
    {
        _weg.Clear();
        _vorBus = 0;
        _busPunkte = 0;
    }

    /// <summary>Startpunkt fuer Wege draussen: frei die Figur, sonst der Stehplatz vor dem Ort, an dem sie ist.</summary>
    private (double X, double Y)? StartDraussen()
    {
        if (ImFreien && !ImInnenraum)
        {
            return (FigurX, FigurZ);
        }
        return Szene.Ort(Jetzt.Ort) is { } o ? (o.StehX, o.StehZ) : null;
    }

    /// <summary>Minuten zu Fuss zum Ort (wie <see cref="GeheZu(string)"/> rechnet), null = kein Weg oder schon da.</summary>
    public long? MinutenZuFuss(string ziel)
    {
        if (ImFreien && !ImInnenraum && Szene.Ort(ziel) is { } o)
        {
            var weg = Szene.LaufWeg((FigurX, FigurZ), (o.StehX, o.StehZ));
            return weg.Count == 0 ? null : Stadt.Gehminuten(FussVorher, Schritte(weg));
        }
        return Jetzt.Ort != ziel && Stadt.Weg(Jetzt.Ort, ziel) is { } w ? Stadt.Gehminuten(FussVorher, w.Schritte) : null;
    }

    /// <summary>Die beste Busfahrt zum Ort oder null (keine Linie, kein Weg, schon da).</summary>
    public Busfahrt.Plan? BusPlan(string ziel)
    {
        if (Linie is not { } linie || Szene.Ort(ziel) is not { } o || StartDraussen() is not { } start || Jetzt.Ort == ziel && !ImFreien)
        {
            return null;
        }
        return Busfahrt.Planen(linie, Szene.Haltestellen, Szene.Laufraster, start, (o.StehX, o.StehZ), Stadt.Zelle,
            Stadt.Gehuhr, FussVorher, Jetzt.Uhr, Stadt.Beginn);
    }

    /// <summary>Zeiten fuer die Ortsliste: zu Fuss und mit dem Bus, nur wenn der Bus weniger Minuten braucht, sonst null.</summary>
    /// <remarks>
    /// Sammelliste 452 (Weisung P12-370): die Ortsliste fragt nach jeder Ankunft fuer jeden Ort. Vorher rechnete jede Frage die
    /// Wege zu Fuss vom Start zu jeder Haltestelle und von jeder Haltestelle zum Ziel neu (am Mac 110 bis 200 ms je Ankunft).
    /// Jetzt merkt sich <see cref="BusMerker"/> diese Wege wie die Karte „Laufzeiten“ des Werkzeugs; die Wegsuche ist fest, das
    /// Ergebnis bleibt gleich (SpielBusfahrtTests vergleicht es an vielen Stellen mit der Rechnung ohne Merker).
    /// </remarks>
    public (long ZuFuss, long Bus)? BusLohnt(string ziel) => BusLohntAus(BusLageJetzt(), ziel);

    /// <summary>
    /// Welle Ruckeln 2 (Weisung P12-582 Punkt 4): alles, was <see cref="BusLohnt"/> vom Spiel liest, auf einmal (im Oberflaechen-
    /// Faden genommen). Damit rechnet <see cref="BusLohntAus"/> dasselbe auch im Hintergrund: Szene, Laufraster (sperrt sich
    /// selbst), Stadt-Wege und Merker (sperrt sich selbst) aendern sich dabei nicht.
    /// </summary>
    private sealed record BusLage(StadtSzene Szene, Buslinie.Linie? Linie, bool Frei, float X, float Z, string Ort, long Uhr, Busfahrt.Merker? Merker, long Vorher);

    private BusLage BusLageJetzt()
    {
        var frei = ImFreien && !ImInnenraum;
        var linie = Linie;
        Busfahrt.Merker? merker = null;
        if (linie is not null)
        {
            if (frei)
            {
                merker = BusMerker((FigurX, FigurZ));
            }
            else if (Szene.Ort(Jetzt.Ort) is { } hier)
            {
                merker = BusMerker((hier.StehX, hier.StehZ));
            }
        }
        return new BusLage(Szene, linie, frei, FigurX, FigurZ, Jetzt.Ort, Jetzt.Uhr, merker, FussVorher);
    }

    private (long ZuFuss, long Bus)? BusLohntAus(BusLage lage, string ziel)
    {
        if (!lage.Frei)
        {
            // an einem Ort (vor der Tuer oder drinnen): dieselbe Rechnung, die das Werkzeug fuer jeden Weg nutzt
            return lage.Linie is null || lage.Szene.Ort(lage.Ort) is null ? null : BusLohntVon(lage.Szene, lage.Linie, lage.Ort, ziel, lage.Uhr, lage.Merker, lage.Vorher);
        }
        if (lage.Linie is not { } linie || lage.Szene.Ort(ziel) is not { } o)
        {
            return null;
        }
        // wie MinutenZuFuss(ziel) draussen
        var start = ((double)lage.X, (double)lage.Z);
        var weg = lage.Szene.LaufWeg(start, (o.StehX, o.StehZ));
        if (weg.Count == 0)
        {
            return null;
        }
        var schritte = (long)Math.Ceiling((Wegsuche.Laenge(start, weg) / Stadt.Zelle) - 1e-9);
        var fuss = Stadt.Gehminuten(lage.Vorher, schritte);
        // wie BusPlan(ziel), nur mit gemerkten Wegen zu Fuss
        if (Busfahrt.Planen(linie, lage.Szene.Haltestellen, lage.Szene.Laufraster, start, (o.StehX, o.StehZ), Stadt.Zelle,
            Stadt.Gehuhr, lage.Vorher, lage.Uhr, Stadt.Beginn, lage.Merker) is not { } plan
            || plan.Vergleich >= Stadt.Gehuhr.Vergleichswert(schritte, fuss))
        {
            return null;
        }
        return (fuss, plan.Minuten);
    }

    private (BusLage Lage, Task<Dictionary<string, (long ZuFuss, long Bus)?>> Zeiten)? _busVorab;

    /// <summary>Nur Gegenprobe (Ruckeln 2): ohne Zeiten im Voraus (wie bis A 1.47.0, alles beim Antippen von „Karte“).</summary>
    public static bool BusVorabAltFuerTests { get => BusVorabAlt.Value; set => BusVorabAlt.Value = value; }
    private static readonly AsyncLocal<bool> BusVorabAlt = new();

    /// <summary>Wurden die Zeiten zuletzt aus der Rechnung im Voraus genommen? (Tests)</summary>
    internal int BusVorabGenommen { get; private set; }

    /// <summary>
    /// Welle Ruckeln 2 (Weisung P12-582 Punkt 4): beim Oeffnen des Spiel-Handys die Zeiten „zu Fuss / mit dem Bus“ fuer alle Orte
    /// schon im Hintergrund rechnen (dieselbe Rechnung wie <see cref="BusLohnt"/>, gleiche Eingaben, gleiches Ergebnis). Am Tab A9+
    /// kostete der Knopf „Karte“ 91 ms im Oberflaechen-Faden, fast alles fuer diese Wege. Steht die Figur noch so da, nimmt
    /// <see cref="BusLohntVorab"/> das Ergebnis.
    /// </summary>
    public void BusZeitenVorbereiten()
    {
        if (BusVorabAlt.Value || Linie is null || Geht)
        {
            return;
        }
        var lage = BusLageJetzt();
        if (_busVorab is { } v && v.Lage == lage)
        {
            return;
        }
        var ziele = Szene.Orte.Select(o => o.Id).ToList();
        _busVorab = (lage, Task.Run(() => ziele.Distinct(StringComparer.Ordinal).ToDictionary(id => id, id => BusLohntAus(lage, id), StringComparer.Ordinal)));
    }

    /// <summary>
    /// A 1.67.10 (Weisung GU-45bv Punkt 9): true, wenn <see cref="BusLohntVorab"/> fuer die heutige Lage nicht mehr warten muss (Rechnung
    /// fertig, oder es gibt nichts im Voraus zu rechnen). Das Godot-Spiel baut die Seite „Karte“ des Handys erst dann vor.
    /// </summary>
    public bool BusZeitenBereit => BusVorabAlt.Value || Linie is null || Geht
        || (_busVorab is { } v && v.Lage == BusLageJetzt() && v.Zeiten.IsCompleted);

    /// <summary>Wie <see cref="BusLohnt"/>; liegt die Rechnung im Voraus fuer genau diese Lage vor, aus ihr (wartet hoechstens auf ihren Rest).</summary>
    public (long ZuFuss, long Bus)? BusLohntVorab(string ziel)
    {
        if (_busVorab is { } v && v.Lage == BusLageJetzt() && v.Zeiten.GetAwaiter().GetResult().TryGetValue(ziel, out var zeit))
        {
            BusVorabGenommen++;
            return zeit;
        }
        return BusLohnt(ziel);
    }

    /// <summary>So viele verschiedene Startpunkte merkt sich <see cref="BusMerker"/>, danach beginnt er neu (Speicher bleibt klein).</summary>
    internal const int BusMerkerStarts = 64;

    private Busfahrt.Merker? _busMerker;

    private Wegsuche? _busMerkerRaster;

    private (double X, double Y)? _busMerkerStart;

    private int _busMerkerStarts;

    /// <summary>
    /// Sammelliste 452: Merker der Wege zu Fuss fuer die Zeiten der Ortsliste, je Laufraster (neue Szene = neuer Merker). Die Wege
    /// von den Haltestellen zu den Orten bleiben gleich; die vom Startpunkt gelten fuer alle Orte einer Liste. Nach
    /// <see cref="BusMerkerStarts"/> Startpunkten beginnt er neu.
    /// </summary>
    private Busfahrt.Merker BusMerker((double X, double Y) start)
    {
        var raster = Szene.Laufraster;
        if (_busMerker is null || !ReferenceEquals(_busMerkerRaster, raster) || (_busMerkerStarts >= BusMerkerStarts && _busMerkerStart != start))
        {
            _busMerker = new Busfahrt.Merker();
            _busMerkerRaster = raster;
            _busMerkerStart = null;
            _busMerkerStarts = 0;
        }
        if (_busMerkerStart != start)
        {
            _busMerkerStart = start;
            _busMerkerStarts++;
        }
        return _busMerker;
    }

    /// <summary>
    /// Welle A 0.70.0 (Weisung P12-221): Zeiten von Ort <paramref name="von"/> (Tuer) nach Ort <paramref name="ziel"/> um
    /// <paramref name="uhr"/>: zu Fuss (<see cref="Stadt.Weg"/>) und mit dem Bus (<see cref="Busfahrt.Planen"/> ab dem Stehplatz
    /// vor <paramref name="von"/>); Bus nur, wenn er weniger Minuten braucht, sonst null. Die Ortsliste rechnet genau so
    /// (<see cref="BusLohnt"/>, Figur an einem Ort), die Karte „Laufzeiten“ des Werkzeugs auch.
    /// </summary>
    /// <remarks>
    /// Welle A 0.83.0: <paramref name="merker"/> (nur die Karte „Laufzeiten“ des Werkzeugs, je Spiel einer) merkt sich die
    /// Wege zu Fuss zwischen Tuer und Haltestelle; das Ergebnis bleibt gleich.
    /// </remarks>
    /// <remarks>Welle A 1.58.0 (Weisung P12-747): <paramref name="vorher"/> = heute schon gegangene Schritte (Gehuhr ohne Drift;
    /// das Werkzeug rechnet ab Tagesbeginn mit 0).</remarks>
    public (long ZuFuss, long Bus)? BusLohntVon(string von, string ziel, long uhr, Busfahrt.Merker? merker = null, long vorher = 0) =>
        Linie is { } linie ? BusLohntVon(Szene, linie, von, ziel, uhr, merker, vorher) : null;

    private (long ZuFuss, long Bus)? BusLohntVon(StadtSzene szene, Buslinie.Linie linie, string von, string ziel, long uhr, Busfahrt.Merker? merker, long vorher)
    {
        if (von == ziel || Stadt.Weg(von, ziel) is not { } w || szene.Ort(von) is not { } a || szene.Ort(ziel) is not { } b
            || Busfahrt.Planen(linie, szene.Haltestellen, szene.Laufraster, (a.StehX, a.StehZ), (b.StehX, b.StehZ), Stadt.Zelle,
                Stadt.Gehuhr, vorher, uhr, Stadt.Beginn, merker) is not { } plan)
        {
            return null;
        }
        var fuss = Stadt.Gehminuten(vorher, w.Schritte);
        if (plan.Vergleich >= Stadt.Gehuhr.Vergleichswert(w.Schritte, fuss))
        {
            return null;
        }
        return (fuss, plan.Minuten);
    }

    /// <summary>Minuten zu Fuss von Tuer zu Tuer (<see cref="Stadt.Weg"/>), null = kein Weg oder derselbe Ort.</summary>
    public long? MinutenVon(string von, string ziel, long vorher = 0) =>
        von != ziel && Stadt.Weg(von, ziel) is { } w ? Stadt.Gehminuten(vorher, w.Schritte) : null;

    /// <summary>Welle A 1.58.0 (Weisung P12-747): die heute schon gegangenen Fussschritte (fuer die Gehuhr ohne Drift).</summary>
    private long FussVorher => Stadt.SchritteHeute(Ablauf.Stand);

    /// <summary>Mit dem Bus zum Ort: Ereignis schreiben (Uhr springt), dann zur Haltestelle, fahren, zum Ziel gehen.</summary>
    public StadtGrund MitBusZu(string ziel) => Gemessen(() => MitBusZuOrt(ziel));

    private StadtGrund MitBusZuOrt(string ziel)
    {
        if (ErstAussteigen())
        {
            // Welle A 0.73.0: im Bus (selbst gefahren) erst aussteigen
            return StadtGrund.KeinWeg;
        }
        if (Etage > 0)
        {
            Zeile = Etagen.NurUnten;
            Geaendert?.Invoke();
            return StadtGrund.KeinWeg;
        }
        if (Geht)
        {
            Zeile = SpielProbeTexte.BusErstAnkommen;
            Geaendert?.Invoke();
            return StadtGrund.KeinWeg;
        }
        if (BusLohnt(ziel) is null || BusPlan(ziel) is not { } plan)
        {
            Zeile = SpielProbeTexte.BusLohntNicht;
            Geaendert?.Invoke();
            return StadtGrund.KeinWeg;
        }
        if (ImInnenraum)
        {
            Verlassen();
        }
        var ergebnis = Schreiben(() => Stadt.Bus(Ablauf, ziel, plan.Schritte, plan.Minuten));
        if (ergebnis is null)
        {
            return StadtGrund.KeinProfil;
        }
        if (!ergebnis.Ok)
        {
            Zeile = StadtTexte.Grund(ergebnis.Grund);
            Geaendert?.Invoke();
            return ergebnis.Grund;
        }
        WegLeeren();
        Knoepfe = [];
        if (StartDraussen() is { } start && !ImFreien)
        {
            // vom Stehplatz vor dem Ort aus (die Figur steht dort nach dem Verlassen)
            (FigurX, FigurZ) = ((float)start.X, (float)start.Y);
        }
        _weg.AddRange(plan.ZurHaltestelle);
        _vorBus = plan.ZurHaltestelle.Count;
        _busPunkte = plan.Fahrt.Count;
        var einstieg = plan.ZurHaltestelle.Count > 0 ? plan.ZurHaltestelle[^1] : (FigurX, FigurZ);
        _busTempo = Busfahrt.TempoImBus(plan.Fahrt, einstieg, Tempo);
        _weg.AddRange(plan.Fahrt);
        _weg.AddRange(plan.ZumZiel);
        if (Szene.Ort(ziel) is { } o)
        {
            _weg.Add((o.StehX, o.StehZ));
        }
        ImFreien = false;
        _zielOrt = ziel;
        Vorbereiten(ziel);
        Zeile = string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.BusUnterwegs, Name(ziel), plan.MinutenZuFuss, plan.Warten,
            plan.MinutenFahrt, ergebnis.Daten!["minuten"]);
        Geaendert?.Invoke();
        return StadtGrund.Ok;
    }

    /// <summary>Ein Punkt des Wegs erreicht (zu Fuss): true, wenn jetzt die Fahrt beginnt.</summary>
    private bool BusPunktErreicht()
    {
        if (_vorBus > 0)
        {
            _vorBus--;
            return _vorBus == 0 && _busPunkte > 0;
        }
        return false;
    }

    /// <summary>Im Bus weiter (Zeitraffer, ohne Schritte und Schritt-Toene).</summary>
    private bool BusWeiter(double sekunden)
    {
        var rest = sekunden * _busTempo;
        while (rest > 0 && _busPunkte > 0 && _weg.Count > 0)
        {
            var (zx, zz) = _weg[0];
            var dx = zx - FigurX;
            var dz = zz - FigurZ;
            var weite = Math.Sqrt((dx * dx) + (dz * dz));
            if (weite > 1e-6)
            {
                FigurRichtung = (float)(Math.Atan2(dx, dz) * 180 / Math.PI);
            }
            if (weite <= rest)
            {
                (FigurX, FigurZ) = ((float)zx, (float)zz);
                rest -= weite;
                _weg.RemoveAt(0);
                _busPunkte--;
            }
            else
            {
                FigurX += (float)(dx / weite * rest);
                FigurZ += (float)(dz / weite * rest);
                rest = 0;
            }
        }
        if (_weg.Count == 0)
        {
            _busPunkte = 0;
            Ankommen();
        }
        return _weg.Count > 0;
    }

    /// <summary>Antippen waehrend der Fahrt: sofort an der Ausstiegs-Haltestelle (die Uhr steht schon im Ereignis).</summary>
    public void BusUeberspringen()
    {
        while (ImBus && _weg.Count > 0)
        {
            var (zx, zz) = _weg[0];
            var dx = zx - FigurX;
            var dz = zz - FigurZ;
            if ((dx * dx) + (dz * dz) > 1e-12)
            {
                FigurRichtung = (float)(Math.Atan2(dx, dz) * 180 / Math.PI);
            }
            (FigurX, FigurZ) = ((float)zx, (float)zz);
            _weg.RemoveAt(0);
            _busPunkte--;
        }
        if (_weg.Count == 0)
        {
            _busPunkte = 0;
            Ankommen();
        }
        Geaendert?.Invoke();
    }
}
