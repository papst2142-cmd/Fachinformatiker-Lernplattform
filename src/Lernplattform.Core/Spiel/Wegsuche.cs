namespace Lernplattform.Core.Spiel;

/// <summary>
/// Wegsuche auf einem Raster wie fisi_game.walk_path (Python 0.63.2, Z. 11680): Breitensuche
/// ueber 8 Nachbarn (diagonal nur, wenn beide Nachbarzellen frei sind), danach Glaetten,
/// solange die gerade Strecke nur ueber freie Zellen geht. Zellen sind (Spalte, Zeile),
/// Punkte in Karteneinheiten. Phase 7 W1 (Stichprobe) nutzt sie fuer Stadt und Innenraum;
/// der Vergleich mit Python (G48) folgt in W2. Offen fuer G48: Python waehlt bei gleich
/// weiten naechsten freien Zellen die erste in der Reihenfolge seiner Menge (set); hier
/// gewinnt die kleinste (Spalte, Zeile).
/// </summary>
public sealed class Wegsuche
{
    private static readonly (int Dx, int Dy)[] Nachbarn =
        [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];

    // Weisung P7-16: Raster als Feld statt Menge, Suche mit wiederverwendeten Puffern (keine neuen
    // Listen je Schritt). Ergebnis wie vorher: gleiche Nachbar-Reihenfolge, gleiche Breitensuche.
    private readonly bool[] _frei;
    private readonly int _spalte0, _zeile0, _spalten, _zeilen;
    private readonly int[] _vorher, _marke, _reihe;
    private int _runde;
    private readonly object _sperre = new();

    /// <summary>
    /// Patch A 0.75.1 (Sammelliste 342): feine Sperre fuer das Glaetten und den Zielpunkt (nur das Laufraster der Stadt, sonst
    /// null = wie bisher, G48 unveraendert). true = an dieser Stelle darf die Mitte der Figur nicht sein (Fahrbahn neben einem
    /// Uebergang): eine Zelle gilt als frei, wenn ihre Mitte frei ist, ihr Rand kann aber in die Fahrbahn ragen; gerade Strecken
    /// des Glaettens und ein Ziel in so einer Zelle pruefen darum zusaetzlich alle <see cref="FeinSchritt"/>.
    /// </summary>
    private readonly Func<double, double, bool>? _feinGesperrt;

    /// <summary>Abstand der Proben der feinen Sperre auf einer geraden Strecke.</summary>
    public double FeinSchritt { get; }

    public Wegsuche(IEnumerable<(int Spalte, int Zeile)> frei, double schritt, Func<double, double, bool>? feinGesperrt = null, double feinSchritt = 0.02)
    {
        _feinGesperrt = feinGesperrt;
        FeinSchritt = feinSchritt;
        var liste = frei.ToList();
        Schritt = schritt;
        if (liste.Count == 0)
        {
            _frei = [];
            _vorher = _marke = _reihe = [];
            return;
        }
        // Welle Nachladen A 0.82.0 (grosse Karten): Grenzen in einem Durchgang, Anzahl der verschiedenen Zellen = gesetzte
        // Felder (gleiches Ergebnis wie Distinct, ohne Menge ueber Millionen Zellen)
        var (s0, s1, z0, z1) = (int.MaxValue, int.MinValue, int.MaxValue, int.MinValue);
        foreach (var (spalte, zeile) in liste)
        {
            s0 = Math.Min(s0, spalte);
            s1 = Math.Max(s1, spalte);
            z0 = Math.Min(z0, zeile);
            z1 = Math.Max(z1, zeile);
        }
        _spalte0 = s0;
        _zeile0 = z0;
        _spalten = s1 - _spalte0 + 1;
        _zeilen = z1 - _zeile0 + 1;
        _frei = new bool[_spalten * _zeilen];
        var anzahl = 0;
        foreach (var (spalte, zeile) in liste)
        {
            ref var f = ref _frei[Index(spalte, zeile)];
            if (!f)
            {
                f = true;
                anzahl++;
            }
        }
        AnzahlFrei = anzahl;
        _vorher = new int[_frei.Length];
        _marke = new int[_frei.Length];
        _reihe = new int[_frei.Length];
    }

    /// <summary>Kantenlaenge einer Zelle in Karteneinheiten (WALK_STEP).</summary>
    public double Schritt { get; }

    public int AnzahlFrei { get; }

    private int Index(int spalte, int zeile) => ((spalte - _spalte0) * _zeilen) + (zeile - _zeile0);

    private bool Frei(int spalte, int zeile) =>
        (uint)(spalte - _spalte0) < (uint)_spalten && (uint)(zeile - _zeile0) < (uint)_zeilen && _frei[Index(spalte, zeile)];

    public (int Spalte, int Zeile) Zelle(double x, double y) => ((int)(x / Schritt), (int)(y / Schritt));

    public (double X, double Y) Mitte((int Spalte, int Zeile) zelle) => ((zelle.Spalte + 0.5) * Schritt, (zelle.Zeile + 0.5) * Schritt);

    public bool IstFrei((int, int) zelle) => Frei(zelle.Item1, zelle.Item2);

    public bool KannStehen(double x, double y)
    {
        var (spalte, zeile) = Zelle(x, y);
        return Frei(spalte, zeile);
    }

    public (int Spalte, int Zeile)? NaechsteFreie(double x, double y)
    {
        var start = Zelle(x, y);
        if (Frei(start.Spalte, start.Zeile))
        {
            return start;
        }
        return NaechsteAltFuerTests ? NaechsteFreieAlt(start) : NaechsteFreieRinge(start);
    }

    /// <summary>Gegenprobe V3b (nur Tests, je Ablauf): naechste freie Zelle ueber das ganze Raster wie bis A 1.27.0.</summary>
    public static bool NaechsteAltFuerTests { get => NaechsteAlt.Value; set => NaechsteAlt.Value = value; }
    private static readonly AsyncLocal<bool> NaechsteAlt = new();

    /// <summary>
    /// V3b (Weisung P12-481): dieselbe Zelle wie <see cref="NaechsteFreieAlt"/>, gesucht in Ringen um die Stelle: Ring r enthaelt
    /// die Zellen mit dem groessten Abstand r je Achse; jede Zelle ausserhalb der Ringe 0..r hat einen Abstand im Quadrat von
    /// mindestens (r + 1)^2. Gleicher Abstand: die kleinste (Spalte, Zeile) wie bisher.
    /// </summary>
    private (int Spalte, int Zeile)? NaechsteFreieRinge((int Spalte, int Zeile) start)
    {
        if (_frei.Length == 0)
        {
            return null;
        }
        (int Spalte, int Zeile)? beste = null;
        var besteWeite = long.MaxValue;
        // groesster noetiger Ring: bis jede Zelle des Rasters erfasst ist
        var weiteste = Math.Max(Math.Max(Math.Abs((long)_spalte0 - start.Spalte), Math.Abs((long)_spalte0 + _spalten - 1 - start.Spalte)),
            Math.Max(Math.Abs((long)_zeile0 - start.Zeile), Math.Abs((long)_zeile0 + _zeilen - 1 - start.Zeile)));
        for (long r = 0; r <= weiteste; r++)
        {
            if (beste is not null && r * r > besteWeite)
            {
                break;
            }
            for (var ds = -r; ds <= r; ds++)
            {
                var spalte = start.Spalte + ds;
                if (spalte < _spalte0 || spalte >= _spalte0 + _spalten)
                {
                    continue;
                }
                var rand = Math.Abs(ds) == r;
                for (var dz = -r; dz <= r; dz += rand ? 1 : 2 * r)
                {
                    var zeile = start.Zeile + dz;
                    if (zeile >= _zeile0 && zeile < _zeile0 + _zeilen && _frei[Index((int)spalte, (int)zeile)])
                    {
                        var weite = checked((ds * ds) + (dz * dz));
                        if (weite < besteWeite || (weite == besteWeite && ((int)spalte, (int)zeile).CompareTo(beste!.Value) < 0))
                        {
                            beste = ((int)spalte, (int)zeile);
                            besteWeite = weite;
                        }
                    }
                    if (r == 0)
                    {
                        break;
                    }
                }
            }
        }
        return beste;
    }

    private (int Spalte, int Zeile)? NaechsteFreieAlt((int Spalte, int Zeile) start)
    {
        // naechste freie Zelle; bei gleichem Abstand die kleinste (Spalte, Zeile): Spalten und Zeilen
        // aufsteigend, nur ein echt kleinerer Abstand ersetzt
        (int, int)? beste = null;
        long besteWeite = long.MaxValue;
        for (var s = 0; s < _spalten; s++)
        {
            long dx = s + _spalte0 - start.Spalte;
            for (var z = 0; z < _zeilen; z++)
            {
                if (!_frei[(s * _zeilen) + z])
                {
                    continue;
                }
                long dy = z + _zeile0 - start.Zeile;
                var weite = checked((dx * dx) + (dy * dy));
                if (weite < besteWeite)
                {
                    beste = (s + _spalte0, z + _zeile0);
                    besteWeite = weite;
                }
            }
        }
        return beste;
    }

    /// <summary>Geht die gerade Strecke a -> b nur ueber freie Zellen? (_line_free)</summary>
    public bool StreckeFrei((double X, double Y) a, (double X, double Y) b) => StreckeFrei(a, b, true);

    /// <summary>Wie <see cref="StreckeFrei((double X, double Y), (double X, double Y))"/>; <paramref name="mitPfosten"/> = false prueft ohne die Pfosten.</summary>
    private bool StreckeFrei((double X, double Y) a, (double X, double Y) b, bool mitPfosten)
    {
        var schritte = (int)(Math.Max(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y)) / (Schritt / 3.0)) + 1;
        for (var i = 0; i <= schritte; i++)
        {
            var t = i / (double)schritte;
            if (!KannStehen(a.X + ((b.X - a.X) * t), a.Y + ((b.Y - a.Y) * t)))
            {
                return false;
            }
        }
        if (_feinGesperrt is not null || _pfosten.Length > 0)
        {
            var proben = (int)(Math.Max(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y)) / FeinSchritt) + 1;
            for (var i = 0; i <= proben; i++)
            {
                var t = i / (double)proben;
                double x = a.X + ((b.X - a.X) * t), y = a.Y + ((b.Y - a.Y) * t);
                if (_feinGesperrt?.Invoke(x, y) == true || (mitPfosten && ImPfosten(x, y)))
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>Patch A 0.75.1: liegt der Punkt in der feinen Sperre (ohne feine Sperre nie)?</summary>
    public bool FeinGesperrt(double x, double y) => _feinGesperrt?.Invoke(x, y) == true || ImPfosten(x, y);

    /// <summary>
    /// Welle A 1.38.0 (Sammelliste 497): Pfosten (Mast einer Laterne, Stamm eines Baums) als Kreise, in deren Innerem die Mitte
    /// der Figur nicht sein darf (Radius = Pfosten plus Figur). Sie gehoeren zur feinen Sperre (<see cref="FeinGesperrt"/>, Gehen
    /// mit dem Stick, Glaetten und Zielpunkt); die Breitensuche meidet Schritte von Zellmitte zu Zellmitte, die einen Pfosten
    /// schneiden, und nimmt sie nur, wenn es sonst keinen Weg gibt (Erreichbarkeit wie ohne Pfosten). Die freien Zellen
    /// (<see cref="IstFrei"/>) bleiben gleich.
    /// Einmal setzen, bevor das Raster benutzt wird.
    /// </summary>
    public void PfostenSetzen(IEnumerable<(double X, double Y, double R)> kreise)
    {
        var liste = kreise.Where(k => k.R > 0).ToArray();
        var felder = new Dictionary<(int, int), List<int>>();
        for (var i = 0; i < liste.Length; i++)
        {
            var (x, y, r) = liste[i];
            for (var s = (int)Math.Floor((x - r) / PfostenFeld); s <= (int)Math.Floor((x + r) / PfostenFeld); s++)
            {
                for (var z = (int)Math.Floor((y - r) / PfostenFeld); z <= (int)Math.Floor((y + r) / PfostenFeld); z++)
                {
                    if (!felder.TryGetValue((s, z), out var l))
                    {
                        felder[(s, z)] = l = [];
                    }
                    l.Add(i);
                }
            }
        }
        _pfosten = liste;
        _pfostenFelder = felder;
        if (liste.Length == 0 || _frei.Length == 0)
        {
            _pfostenZelle = null;
            return;
        }
        // Zellen, von deren Mitte ein Schritt (hoechstens eine Diagonale) einen Pfosten erreichen kann
        var zellen = new bool[_frei.Length];
        var eine = false;
        var diagonale = Schritt * Math.Sqrt(2);
        for (var i = 0; i < _frei.Length; i++)
        {
            if (_frei[i])
            {
                var (mx, my) = Mitte(((i / _zeilen) + _spalte0, (i % _zeilen) + _zeile0));
                foreach (var (px, py, r) in liste)
                {
                    if (Math.Abs(mx - px) <= r + diagonale && Math.Abs(my - py) <= r + diagonale)
                    {
                        eine = zellen[i] = true;
                        break;
                    }
                }
            }
        }
        _pfostenZelle = eine ? zellen : null;
    }

    /// <summary>Welle A 1.38.0 (Sammelliste 497): schneidet die Strecke a-b einen Pfosten (kleinster Abstand zur Mitte unter dem Radius)?</summary>
    public bool StreckeImPfosten((double X, double Y) a, (double X, double Y) b)
    {
        if (_pfostenFelder is not { } felder)
        {
            return false;
        }
        for (var s = (int)Math.Floor(Math.Min(a.X, b.X) / PfostenFeld); s <= (int)Math.Floor(Math.Max(a.X, b.X) / PfostenFeld); s++)
        {
            for (var z = (int)Math.Floor(Math.Min(a.Y, b.Y) / PfostenFeld); z <= (int)Math.Floor(Math.Max(a.Y, b.Y) / PfostenFeld); z++)
            {
                if (!felder.TryGetValue((s, z), out var nahe))
                {
                    continue;
                }
                foreach (var i in nahe)
                {
                    var (px, py, r) = _pfosten[i];
                    double dx = b.X - a.X, dy = b.Y - a.Y, lang = (dx * dx) + (dy * dy);
                    var t = lang <= 0 ? 0 : Math.Clamp((((px - a.X) * dx) + ((py - a.Y) * dy)) / lang, 0, 1);
                    double qx = a.X + (dx * t) - px, qy = a.Y + (dy * t) - py;
                    if ((qx * qx) + (qy * qy) < r * r)
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    /// <summary>Darf die Breitensuche beim Meiden von Zelle i nach n gehen (Schritt ohne Pfosten; ins Ziel immer)?</summary>
    private bool SchrittOhnePfosten(bool[] nahe, int i, int n, int spalte, int zeile, int ns, int nz) =>
        !nahe[i] || !StreckeImPfosten(Mitte((spalte, zeile)), Mitte((ns, nz)));

    /// <summary>Welle A 1.38.0 (Sammelliste 497): liegt der Punkt in einem Pfosten (Kreis aus <see cref="PfostenSetzen"/>)?</summary>
    public bool ImPfosten(double x, double y)
    {
        if (_pfostenFelder is not { } felder || !felder.TryGetValue(((int)Math.Floor(x / PfostenFeld), (int)Math.Floor(y / PfostenFeld)), out var nahe))
        {
            return false;
        }
        foreach (var i in nahe)
        {
            var (px, py, r) = _pfosten[i];
            if (((x - px) * (x - px)) + ((y - py) * (y - py)) < r * r)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Die gesetzten Pfosten (Tests, Pruefungen).</summary>
    public IReadOnlyList<(double X, double Y, double R)> Pfosten => _pfosten;

    private const double PfostenFeld = 0.5;
    private (double X, double Y, double R)[] _pfosten = [];
    private Dictionary<(int, int), List<int>>? _pfostenFelder;
    private bool[]? _pfostenZelle;

    /// <summary>
    /// Weg von <paramref name="start"/> zu <paramref name="ziel"/> als Punkte ohne den Startpunkt.
    /// Leer = schon da oder nicht erreichbar.
    /// </summary>
    public IReadOnlyList<(double X, double Y)> Weg((double X, double Y) start, (double X, double Y) ziel)
    {
        var beginn = NaechsteFreie(start.X, start.Y);
        var zielZelle = NaechsteFreie(ziel.X, ziel.Y);
        if (beginn is not { } von || zielZelle is not { } nach || von == nach)
        {
            return [];
        }
        List<(double X, double Y)> punkte;
        lock (_sperre)
        {
            int anfang = Index(von.Item1, von.Item2), ende = Index(nach.Item1, nach.Item2);
            // Welle A 1.38.0 (Sammelliste 497): erst ohne Schritte durch einen Pfosten, gibt es so keinen Weg, wie bisher
            var gefunden = (_pfostenZelle is { } pfosten && Suchen(anfang, ende, pfosten)) || Suchen(anfang, ende, null);
            if (!gefunden)
            {
                return [];
            }
            var anzahl = 0;
            for (var i = ende; i >= 0; i = _vorher[i])
            {
                anzahl++;
            }
            var feld = new (double X, double Y)[anzahl];
            var k = anzahl;
            for (var i = ende; i >= 0; i = _vorher[i])
            {
                feld[--k] = Mitte(((i / _zeilen) + _spalte0, (i % _zeilen) + _zeile0));
            }
            punkte = [.. feld];
        }
        return Glaetten(punkte, ziel);
    }

    /// <summary>Breitensuche von anfang nach ende in den Puffern (unter _sperre); meiden = Zellen nahe einem Pfosten (Schritte pruefen).</summary>
    private bool Suchen(int anfang, int ende, bool[]? meiden)
    {
        if (++_runde == int.MaxValue)
        {
            Array.Clear(_marke);
            _runde = 1;
        }
        _marke[anfang] = _runde;
        _vorher[anfang] = -1;
        _reihe[0] = anfang;
        int lesen = 0, schreiben = 1;
        while (lesen < schreiben)   // Breitensuche
        {
            var i = _reihe[lesen++];
            if (i == ende)
            {
                return true;
            }
            int spalte = (i / _zeilen) + _spalte0, zeile = (i % _zeilen) + _zeile0;
            foreach (var (dx, dy) in Nachbarn)
            {
                int ns = spalte + dx, nz = zeile + dy;
                if (!Frei(ns, nz))
                {
                    continue;
                }
                var n = Index(ns, nz);
                if (_marke[n] == _runde || (meiden is not null && n != ende && !SchrittOhnePfosten(meiden, i, n, spalte, zeile, ns, nz)))
                {
                    continue;
                }
                // diagonal nur, wenn beide Nachbarn frei sind (keine Ecken schneiden)
                if (dx != 0 && dy != 0 && (!Frei(spalte + dx, zeile) || !Frei(spalte, zeile + dy)))
                {
                    continue;
                }
                _marke[n] = _runde;
                _vorher[n] = i;
                _reihe[schreiben++] = n;
            }
        }
        return false;
    }

    /// <summary>
    /// V3b (Weisung P12-481): Wege von EINEM Start zu mehreren Zielen mit einer Breitensuche (eigene Puffer, darf neben
    /// anderen Suchen laufen). Ergebnis i ist genau <see cref="Weg"/>(start, ziele[i]): die Breitensuche setzt den Vorgaenger
    /// jeder Zelle beim ersten Erreichen, unabhaengig davon, wann sie endet; sie endet, wenn jedes Ziel erreicht ist.
    /// </summary>
    public IReadOnlyList<(double X, double Y)>[] Wege((double X, double Y) start, IReadOnlyList<(double X, double Y)> ziele)
    {
        var meiden = _pfostenZelle;
        var ergebnis = new IReadOnlyList<(double X, double Y)>[ziele.Count];
        var beginn = NaechsteFreie(start.X, start.Y);
        var enden = new int[ziele.Count];
        var offen = new HashSet<int>();
        for (var z = 0; z < ziele.Count; z++)
        {
            ergebnis[z] = [];
            enden[z] = -1;
            if (beginn is { } von && NaechsteFreie(ziele[z].X, ziele[z].Y) is { } nach && von != nach)
            {
                enden[z] = Index(nach.Item1, nach.Item2);
                offen.Add(enden[z]);
            }
        }
        if (offen.Count == 0)
        {
            return ergebnis;
        }
        var marke = new bool[_frei.Length];
        var vorher = new int[_frei.Length];
        var reihe = new int[_frei.Length];
        var anfang = Index(beginn!.Value.Item1, beginn.Value.Item2);
        marke[anfang] = true;
        vorher[anfang] = -1;
        reihe[0] = anfang;
        offen.Remove(anfang);
        var zielVorher = new Dictionary<int, int>();
        int lesen = 0, schreiben = 1;
        while (lesen < schreiben && offen.Count > 0)   // Breitensuche wie in Weg
        {
            var i = reihe[lesen++];
            int spalte = (i / _zeilen) + _spalte0, zeile = (i % _zeilen) + _zeile0;
            foreach (var (dx, dy) in Nachbarn)
            {
                int ns = spalte + dx, nz = zeile + dy;
                if (!Frei(ns, nz))
                {
                    continue;
                }
                var n = Index(ns, nz);
                if (marke[n])
                {
                    continue;
                }
                if (dx != 0 && dy != 0 && (!Frei(spalte + dx, zeile) || !Frei(spalte, zeile + dy)))
                {
                    continue;
                }
                // Welle A 1.38.0 (Sammelliste 497): ins Ziel darf der Schritt immer (wie in Weg, das am Ziel endet: der erste
                // Schritt dorthin bestimmt den Vorgaenger); sonst Schritte durch einen Pfosten meiden wie Weg
                if (offen.Remove(n))
                {
                    zielVorher[n] = i;
                }
                if (meiden is not null && !SchrittOhnePfosten(meiden, i, n, spalte, zeile, ns, nz))
                {
                    continue;
                }
                marke[n] = true;
                vorher[n] = i;
                reihe[schreiben++] = n;
            }
        }
        for (var z = 0; z < ziele.Count; z++)
        {
            var ende = enden[z];
            if (ende < 0)
            {
                continue;
            }
            if (!zielVorher.TryGetValue(ende, out var letzter))
            {
                if (meiden is not null)
                {
                    // Welle A 1.38.0 (Sammelliste 497): ohne Weg um die Pfosten wie Weg (zweite Suche ohne Meiden)
                    ergebnis[z] = Weg(start, ziele[z]);
                }
                continue;
            }
            var anzahl = 1;
            for (var i = letzter; i >= 0; i = vorher[i])
            {
                anzahl++;
            }
            var feld = new (double X, double Y)[anzahl];
            var k = anzahl;
            feld[--k] = Mitte(((ende / _zeilen) + _spalte0, (ende % _zeilen) + _zeile0));
            for (var i = letzter; i >= 0; i = vorher[i])
            {
                feld[--k] = Mitte(((i / _zeilen) + _spalte0, (i % _zeilen) + _zeile0));
            }
            ergebnis[z] = Glaetten([.. feld], ziele[z]);
        }
        return ergebnis;
    }

    /// <summary>Zielpunkt setzen und glaetten (gemeinsamer Schluss von <see cref="Weg"/> und <see cref="Wege"/>).</summary>
    private List<(double X, double Y)> Glaetten(List<(double X, double Y)> punkte, (double X, double Y) ziel)
    {
        if (KannStehen(ziel.X, ziel.Y) && !FeinGesperrt(ziel.X, ziel.Y))
        {
            punkte[^1] = ziel;
        }
        // Glaetten: Zwischenpunkte weglassen, solange die gerade Strecke frei ist
        var glatt = new List<(double X, double Y)>();
        var index = 0;
        while (index < punkte.Count - 1)
        {
            var weiter = punkte.Count - 1;
            while (weiter > index + 1 && !StreckeFrei(punkte[index], punkte[weiter]))
            {
                weiter--;
            }
            glatt.Add(punkte[weiter]);
            index = weiter;
        }
        if (_pfosten.Length > 0 && punkte.Count > 0)
        {
            Nachziehen(punkte[0], glatt);
        }
        return glatt;
    }

    /// <summary>
    /// Welle A 1.38.0 (Sammelliste 497): ein Zwischenpunkt, den es nur wegen eines Pfostens gibt (ohne Pfosten waere die gerade
    /// Strecke vom Punkt davor zum Punkt danach frei), liegt auf der Mitte einer Zelle und damit oft weit neben dem Pfosten; die
    /// Figur macht dort einen Haken. Der Punkt wird darum zu einer Stelle knapp neben dem Pfosten (Radius plus ein feiner Schritt,
    /// auf seiner Seite der Strecke) hin gezogen, so weit beide Teilstrecken frei bleiben (Halbieren, 16 Schritte): die Figur geht
    /// knapp am Pfosten vorbei. Andere Zwischenpunkte bleiben, wie sie sind.
    /// </summary>
    private void Nachziehen((double X, double Y) anfang, List<(double X, double Y)> glatt)
    {
        for (var i = 0; i < glatt.Count - 1; i++)
        {
            var a = i == 0 ? anfang : glatt[i - 1];
            var b = glatt[i + 1];
            var p = glatt[i];
            if (StreckeFrei(a, b) || !StreckeFrei(a, b, false))
            {
                continue;
            }
            double dx = b.X - a.X, dy = b.Y - a.Y, laenge2 = (dx * dx) + (dy * dy);
            if (laenge2 < 1e-12)
            {
                continue;
            }
            // Ziel des Ziehens: knapp neben dem Pfosten, der der geraden Strecke am naechsten liegt, auf der Seite des Punkts
            var seite = Math.Sign((dx * (p.Y - a.Y)) - (dy * (p.X - a.X)));
            (double X, double Y)? q = null;
            var bester = double.MaxValue;
            foreach (var (px, py, r) in _pfosten)
            {
                var t = Math.Clamp((((px - a.X) * dx) + ((py - a.Y) * dy)) / laenge2, 0, 1);
                double fx = a.X + (dx * t), fy = a.Y + (dy * t);
                var abstand = Math.Sqrt(((px - fx) * (px - fx)) + ((py - fy) * (py - fy)));
                if (abstand >= r || abstand >= bester)
                {
                    continue;
                }
                bester = abstand;
                var laenge = Math.Sqrt(laenge2);
                double nx = -dy / laenge * seite, ny = dx / laenge * seite;
                // Fusspunkt des Pfostens auf der Strecke, um Radius plus einen feinen Schritt zur Seite des Punkts geschoben
                var weg = r + FeinSchritt;
                var quer = ((px - fx) * nx) + ((py - fy) * ny);
                q = (fx + (nx * (quer + weg)), fy + (ny * (quer + weg)));
            }
            if (q is not { } ziel)
            {
                continue;
            }
            var qq = ziel;
            double gut = 0, schlecht = 1;
            for (var schritt = 0; schritt < 16; schritt++)
            {
                var mitte = (gut + schlecht) / 2;
                var neu = (p.X + ((qq.X - p.X) * mitte), p.Y + ((qq.Y - p.Y) * mitte));
                if (KannStehen(neu.Item1, neu.Item2) && StreckeFrei(a, neu) && StreckeFrei(neu, b))
                {
                    gut = mitte;
                }
                else
                {
                    schlecht = mitte;
                }
            }
            glatt[i] = (p.X + ((qq.X - p.X) * gut), p.Y + ((qq.Y - p.Y) * gut));
        }
    }

    /// <summary>Laenge eines Wegs ab <paramref name="start"/> in Karteneinheiten.</summary>
    public static double Laenge((double X, double Y) start, IReadOnlyList<(double X, double Y)> weg)
    {
        var summe = 0.0;
        var von = start;
        foreach (var p in weg)
        {
            summe += Math.Sqrt(((p.X - von.X) * (p.X - von.X)) + ((p.Y - von.Y) * (p.Y - von.Y)));
            von = p;
        }
        return summe;
    }

    /// <summary>
    /// Freie Zellen eines Rasters <paramref name="breite"/> x <paramref name="hoehe"/>: frei ist eine
    /// Zelle, deren Mitte mindestens <paramref name="koerper"/> von jedem Hindernis entfernt ist
    /// (wie _base_grid mit BODY_RADIUS).
    /// </summary>
    public static IEnumerable<(int, int)> FreieZellen(double breite, double hoehe, double schritt, double koerper,
        IReadOnlyList<(double X1, double Y1, double X2, double Y2)> hindernisse)
    {
        var spalten = (int)(breite / schritt);
        var zeilen = (int)(hoehe / schritt);
        for (var s = 0; s < spalten; s++)
        {
            var cx = (s + 0.5) * schritt;
            for (var z = 0; z < zeilen; z++)
            {
                var cy = (z + 0.5) * schritt;
                var frei = true;
                foreach (var (x1, y1, x2, y2) in hindernisse)
                {
                    var dx = Math.Max(Math.Max(x1 - cx, 0), cx - x2);
                    var dy = Math.Max(Math.Max(y1 - cy, 0), cy - y2);
                    if ((dx * dx) + (dy * dy) < koerper * koerper)
                    {
                        frei = false;
                        break;
                    }
                }
                if (frei)
                {
                    yield return (s, z);
                }
            }
        }
    }
}
