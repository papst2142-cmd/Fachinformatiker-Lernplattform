using System.Numerics;

namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>
/// Spielt die Laternenwacht ohne Grafik mit denselben Regeln und Eingaben wie ein Mensch durch (Weisungen ARK-39 und ARK-81 L1): geht durch die
/// Tueren, kaempft, weicht Warnungen aus, heilt sich, oeffnet jede Truhe, hebt jede Tafel auf, legt Gefundenes an und staerkt sich am Wachfeuer.
/// Belegt, dass man vom ersten Raum bis zum letzten Boss durchkommt, und liefert die Bestwerte fuer die Bestenliste. Mit <c>--wacht-durchlauf</c> spielt er
/// das echte Programm (Weisung ARK-93). Er sieht nur, was ein Mensch sieht, und nicht schneller: eine Warnung erst nach <see cref="Reaktion"/>, einen neuen
/// Raum erst nach <see cref="Umschauen"/>.
/// </summary>
internal sealed class WachtDurchspieler(WachtZahlen zahlen, WachtBausteine bausteine, long startzahl, bool alles = true)
{
    /// <summary>So lange braucht ein Mensch, bis er auf etwas Neues im Bild antwortet, und bis er sich in einem neuen Raum zurechtfindet (Sekunden).</summary>
    public const float Reaktion = 0.25f, Umschauen = 0.5f;

    private WachtBesitz _besitz = new();
    private WachtWelt.Mitnahme? _mit;

    /// <summary>Spielt einen Dungeon; Ergebnis Spielzeit in Sekunden, oder null mit Grund in <see cref="Woran"/>.</summary>
    public double? Dungeon(int abschnitt, int nummer)
    {
        var d = WachtGenerator.Dungeon(startzahl, abschnitt, nummer, bausteine);
        Knapp = 1;
        var besucht = new HashSet<int>();
        var erledigt = new Dictionary<int, HashSet<int>>();
        var geraeumt = new HashSet<int>();
        var (raumNr, eingang, takte) = (0, 0, 0L);
        while (true)
        {
            besucht.Add(raumNr);
            var raum = WachtRaum.AusPlan(d.Raeume[raumNr], eingang);
            var weg = new RasterWege(raum, zahlen.Held.Radius);
            var offen = erledigt.TryGetValue(raumNr, out var e) ? e : erledigt[raumNr] = [];
            var w = new WachtWelt(zahlen, raum, weg, (int)startzahl + raumNr, geraeumt.Contains(raumNr), _mit, d.Schwierigkeit, _besitz, offen);
            var tuer = -1;
            var imRaum = 0;
            while (tuer < 0)
            {
                w.Schritt(Eingabe(w, _besitz, d, raumNr, besucht));
                takte++;
                Knapp = Math.Min(Knapp, (float)w.Leben / w.LebenVoll);
                if (!w.Lebt) { Woran = $"gefallen in {abschnitt + 1}/{nummer} Raum {raumNr}"; return null; }
                if (++imRaum > 60 * 240 || takte > 60 * 1200) { Woran = $"kommt nicht weiter in {abschnitt + 1}/{nummer} Raum {raumNr} bei {w.Ort}, Gegner {w.Gegner.Count}, offen {w.Offen.Count}, tut {w.Tun}, Ziel {w.Gehziel}, nach {takte / 60} s, besucht {string.Join(",", besucht)}, {d.Raeume[raumNr].Signatur}" + Karte(w, raum); return null; }
                foreach (var x in w.Ereignisse)
                {
                    if (x.Art is WachtArt.Truhe or WachtArt.Schnipsel) { offen.Add(x.Nr); }
                    // das Eingangstor des Dungeons ist zu, das Spiel laesst einen dort stehen
                    if (x.Art == WachtArt.Tuer && (x.Nr == d.Raeume[raumNr].Tueren.Count || d.Raeume[raumNr].Tueren[x.Nr].Ziel >= 0)) { tuer = x.Nr; }
                }
            }
            _mit = w.Stand;
            if (w.Gegner.Count == 0) { geraeumt.Add(raumNr); }
            if (tuer == d.Raeume[raumNr].Tueren.Count) { return takte * (double)WachtWelt.Takt; }
            var ziel = d.Raeume[raumNr].Tueren[tuer].Ziel;
            eingang = d.Raeume[ziel].Tueren.FindIndex(t => t.Ziel == raumNr);
            raumNr = ziel;
        }
    }

    /// <summary>Raum als Text (nur fuer die Fehlermeldung): # zu, ^ oben, . Boden, T Truhe/Tafel, H Held, G Gegner, Z Wegpunkte.</summary>
    private static string Karte(WachtWelt w, WachtRaum raum)
    {
        const float F = WachtLaufweg.Feld;
        var t = new System.Text.StringBuilder($"\nAbgang {string.Join('/', raum.Abgang ?? [])} Tueren {string.Join(' ', Enumerable.Range(0, raum.Plan!.Tueren.Count).Select(raum.TuerOrt))} Feuer {string.Join('/', raum.Dinge.FirstOrDefault(x => x.Teil == "wachfeuer")?.Ort ?? [])}\n");
        for (var y = F / 2; y < raum.Tiefe; y += F)
        {
            for (var x = F / 2; x < raum.Breite; x += F)
            {
                var p = new Vector2(x, y);
                t.Append(Vector2.Distance(p, w.Ort) < 0.15f ? 'H' : w.Gegner.Any(g => Vector2.Distance(g.Ort, p) < 0.15f) ? 'G' : w.Offen.Any(k => Vector2.Distance(WachtRaum.Punkt(raum.Dinge[k].Ort), p) < 0.15f) ? 'T'
                    : raum.Frei(p, 0.36f) ? raum.Hoehe(p) > 0 ? '^' : '.' : '#');
            }
            t.Append('\n');
        }
        return t.ToString();
    }

    public string Woran { get; private set; } = "";

    /// <summary>Der kleinste Anteil Leben im letzten Dungeon: wie knapp es war.</summary>
    public float Knapp { get; private set; }

    private static void Anlegen(WachtBesitz besitz, bool amFeuer)
    {
        for (var f = 0; f < WachtBesitz.Faecher; f++)
        {
            if (besitz.Fach[f] is not { } neu) { continue; }
            if (!besitz.Getragen.TryGetValue(neu.Platz, out var alt) || neu.Staerke > alt.Staerke) { besitz.Anlegen(f); }
            besitz.ZuAsche(f);
        }
        if (amFeuer)
        {
            // alle Steine heraus, je drei verschmelzen, die besten wieder hinein
            for (var p = 0; p < WachtBesitz.Fassungen; p++) { besitz.Herausnehmen(true, p, true); besitz.Herausnehmen(false, p, true); }
            foreach (var s in Enum.GetValues<WachtStein>()) { while (besitz.Verschmelzen(s, true)) { } }
        }
        foreach (var s in Enum.GetValues<WachtStein>().Reverse()) { while (besitz.Einsetzen(s, true) || besitz.Einsetzen(s, false)) { } }
        if (!amFeuer) { return; }
        while (besitz.Staerken(WachtStaerkung.Art.Leben, true) | besitz.Staerken(WachtStaerkung.Art.Klinge, true) | besitz.Staerken(WachtStaerkung.Art.Laterne, true)) { }
    }

    /// <summary>Was er in diesem Takt drueckt. Zwischendurch oeffnet er die Tasche (die Zeit steht dabei) und legt Gefundenes an.</summary>
    public WachtEingabe Eingabe(WachtWelt w, WachtBesitz besitz, WachtDungeon d, int raumNr, IReadOnlySet<int> besucht)
    {
        if (!ReferenceEquals(w, _welt)) { (_welt, _ding) = (w, -1); }
        if (w.Ereignisse.Any(x => x.Art is WachtArt.Truhe or WachtArt.Schnipsel or WachtArt.Wachfeuer)) { Anlegen(besitz, w.AmFeuer || w.Ereignisse.Any(x => x.Art == WachtArt.Wachfeuer)); }
        if (w.Uhr < Umschauen) { return default; }
        // klemmt er und das Raster kennt keinen Weg, geht er wie mit WASD oder Stick heraus (jede Richtung eine halbe Sekunde)
        _steht = Vector2.Distance(w.Ort, _letzter) < 0.01f && w.Tun is HeldTun.Steht or HeldTun.Geht ? _steht + 1 : Math.Min(_steht, 0);
        _letzter = w.Ort;
        if (_steht > 90) { _steht = -30; _raus++; }
        if (_steht < 0) { _steht++; var a = _raus * 2.4f; return new WachtEingabe(Gehen: new Vector2(MathF.Cos(a), MathF.Sin(a))); }
        var heilt = w.Leben < w.LebenVoll * 0.55f && w.Seelenvorrat >= zahlen.Laterne.Seelen;
        // 1. aus einer Warnung hinaus, bevor sie trifft
        if (w.Gefahren.Where(g => g.Schaden > 0 && g.Alter > Reaktion && Droht(g, w.Ort)).MinBy(g => g.Warnung - g.Alter) is { } gefahr)
        {
            var hin = Fluchtweg(w);
            return new WachtEingabe(Gehen: hin, Richtung: hin, Laterne: heilt, Ausweichen: gefahr.Alter > gefahr.Warnung - 0.35f);
        }
        // 2. Gegner in der Naehe schlagen
        var nah = w.Gegner.Where(g => !g.Unverwundbar && (alles || g.Tun != AschlingTun.Wartet || g.Boss)).OrderBy(g => Vector2.DistanceSquared(g.Ort, w.Ort)).FirstOrDefault(g => alles || g.Boss || Vector2.Distance(g.Ort, w.Ort) < 1.8f);
        if (nah is not null)
        {
            var viele = w.Gegner.Count(g => Vector2.Distance(g.Ort, w.Ort) < zahlen.Seelenhieb.Radius);
            var schlaegtZu = w.Gegner.Any(g => g.Tun == AschlingTun.HoltAus && !g.Boss && g.Zeit > 0.28f && Vector2.Distance(g.Ort, w.Ort) < 1.9f);
            if (schlaegtZu && w.Leben < w.LebenVoll * 0.4f)
            {
                var hin = Fluchtweg(w);
                return new WachtEingabe(Gehen: hin, Richtung: hin, Laterne: heilt, Ausweichen: true);
            }
            return new WachtEingabe(Zeiger: nah.Ort, Gegner: nah.Nr, Klick: w.Ziel != nah.Nr, Halten: true, Laterne: heilt, Seelenhieb: viele >= 2 && w.Seelenvorrat >= 5,
                Eisenhaut: nah.Boss && w.Eisen <= 0 && w.Seelenvorrat >= 9);
        }
        // 2b. der Boss ist in der Luft (dann trifft ihn nichts): im Raum bleiben und abwarten, nie zur Tuer, sonst beginnt der Kampf von vorn
        // (Fund AR-25: Startzahl 16 ging mitten im Kampf hinaus, der Boss hatte beim Wiederkommen sein volles Leben)
        if (w.Gegner.Any(g => g.Boss)) { return new WachtEingabe(Zeiger: w.Ort, Klick: w.Gehziel is not null, Laterne: heilt); }
        // 3. Truhen und Tafeln, dann das Wachfeuer, dann die naechste Tuer
        var raum = d.Raeume[raumNr];
        Vector2? ziel = null;
        // wie ein Mensch: auf die Truhe selbst klicken, das Spiel geht davor
        if (alles && w.Offen.Count > 0)
        {
            // beim einmal gewaehlten Ding bleiben, sonst pendelt er zwischen zwei gleich weiten
            if (!w.Offen.Contains(_ding)) { _ding = w.Offen.MinBy(k => Vector2.DistanceSquared(WachtRaum.Punkt(w.Raum.Dinge[k].Ort), w.Ort)); }
            ziel = WachtRaum.Punkt(w.Raum.Dinge[_ding].Ort);
        }
        if (ziel is null && w.Raum.Abgang is { } ab)
        {
            var feuer = w.Raum.Dinge.Where(x => x.Teil == "wachfeuer").Select(x => WachtRaum.Punkt(x.Ort)).FirstOrDefault();
            if (!_warAmFeuer) { ziel = feuer; _warAmFeuer = w.AmFeuer; }
            else { ziel = WachtRaum.Punkt(ab); }
        }
        if (w.Raum.Abgang is null) { _warAmFeuer = false; }
        if (ziel is null)
        {
            ziel = w.Raum.TuerOrt(NaechsteTuer(d, raumNr, besucht));
        }
        return new WachtEingabe(Zeiger: ziel, Klick: w.Gehziel is null, Halten: true, Laterne: heilt, Ausweichen: Vector2.Distance(ziel.Value, w.Ort) > 4 && w.Raum.FreieLinie(w.Ort, ziel.Value, zahlen.Held.Radius));
    }

    private WachtWelt? _welt;
    private bool _warAmFeuer;
    private int _ding = -1, _steht, _raus;
    private Vector2 _letzter;

    /// <summary>Tuer auf dem kuerzesten Weg zum naechsten Raum, den er noch nicht kennt (Kammern vor dem Hauptweg), sonst zum letzten.</summary>
    private int NaechsteTuer(WachtDungeon d, int raumNr, IReadOnlySet<int> besucht)
    {
        var von = new Dictionary<int, int> { [raumNr] = -1 };
        var q = new Queue<int>([raumNr]);
        int? ziel = null;
        while (q.Count > 0 && ziel is null)
        {
            var r = q.Dequeue();
            if (r != raumNr && (!besucht.Contains(r) || r == d.Hauptweg[^1])) { ziel = r; break; }
            foreach (var n in d.Raeume[r].Tueren.Select(t => t.Ziel).Where(n => n >= 0 && !von.ContainsKey(n) && (alles || d.Hauptweg.Contains(n))).OrderBy(n => d.Hauptweg.Contains(n) ? 1 : 0)) { von[n] = r; q.Enqueue(n); }
        }
        var schritt = ziel ?? throw new InvalidOperationException("kein Raum mehr uebrig");
        while (von[schritt] != raumNr) { schritt = von[schritt]; }
        return d.Raeume[raumNr].Tueren.FindIndex(t => t.Ziel == schritt);
    }

    private static bool Droht(WachtGefahr g, Vector2 p) => g.Form switch
    {
        WachtGefahrForm.Kreis => Vector2.Distance(p, g.Ort) < g.Radius + 0.5f,
        WachtGefahrForm.Linie => Vector2.Distance(p, Naechster(p, g.Ort, g.Bis)) < (g.Breite / 2) + 0.6f,
        // der Ring laeuft ueber einen hinweg: erst kurz vorher hindurchrollen
        WachtGefahrForm.Welle => g.Scharf && Vector2.Distance(p, g.Ort) - g.Ring is > -0.4f and < 1.3f,
        _ => Vector2.Distance(p, g.Ort) < g.Radius && !ImFreien(g, p),
    };

    private static bool ImFreien(WachtGefahr g, Vector2 p) => !new WachtGefahrProbe(g).Trifft(p);

    private readonly record struct WachtGefahrProbe(WachtGefahr G)
    {
        public bool Trifft(Vector2 p) => G.Trifft(p, 0.5f) || (!G.Scharf && WachtGefahr.Winkel(p - G.Ort, G.Bis - G.Ort) > G.Breite - 6);
    }

    private static Vector2 Naechster(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        return a + (ab * Math.Clamp(Vector2.Dot(p - a, ab) / MathF.Max(1e-6f, ab.LengthSquared()), 0, 1));
    }

    /// <summary>Die Richtung, in der man am schnellsten frei von allen Warnungen ist und nicht vor eine Mauer laeuft.</summary>
    private Vector2 Fluchtweg(WachtWelt w)
    {
        var (beste, wert) = (Vector2.UnitY, float.MaxValue);
        for (var k = 0; k < 24; k++)
        {
            var r = new Vector2(MathF.Cos(k * MathF.Tau / 24), MathF.Sin(k * MathF.Tau / 24));
            for (var s = 1; s <= 8; s++)
            {
                var p = w.Ort + (r * (s * 0.45f));
                if (!w.Raum.Frei(p, zahlen.Held.Radius)) { break; }
                if (w.Gefahren.Any(g => g.Schaden > 0 && Droht(g, p))) { continue; }
                var eng = w.Gegner.Count(g => Vector2.Distance(g.Ort, p) < 1.7f);
                // nicht aus Versehen durch eine Tuer: im anderen Raum finge der Kampf von vorn an
                var tuer = Enumerable.Range(0, w.Raum.Plan!.Tueren.Count).Any(t => Vector2.Distance(w.Raum.TuerOrt(t), p) < 1.4f) ? 60 : 0;
                var kosten = s + (eng * 2) + tuer;
                if (kosten < wert) { (beste, wert) = (r, kosten); }
                break;
            }
        }
        return beste;
    }

    /// <summary>Wege auf dem Raster des Laufweg-Pruefers (<see cref="WachtLaufweg.Feld"/>) ueber die Spielflaeche (im Spiel rechnet sie Godots Navigation).</summary>
    private sealed class RasterWege : IWachtWege
    {
        private const float F = WachtLaufweg.Feld;
        private readonly WachtRaum _raum;
        private readonly float _r;
        private readonly int _b, _t;
        private readonly bool[] _frei;
        private readonly int[] _von;

        public RasterWege(WachtRaum raum, float radius)
        {
            (_raum, _r, _b, _t) = (raum, radius, (int)(raum.Breite / F) + 1, (int)(raum.Tiefe / F) + 1);
            _frei = new bool[_b * _t];
            _von = new int[_b * _t];
            for (var i = 0; i < _frei.Length; i++) { _frei[i] = raum.Frei(P(i), radius); }
        }

        private Vector2 P(int i) => new(((i % _b) + 0.5f) * F, ((i / _b) + 0.5f) * F);

        /// <summary>Die Felder ringsum, das naechste zuerst: so prueft <see cref="Nah"/> nur wenige freie Linien.</summary>
        private static readonly (int X, int Y)[] Umkreis = [.. from y in Enumerable.Range(-8, 17) from x in Enumerable.Range(-8, 17) orderby (x * x) + (y * y) select (x, y)];

        private int Nah(Vector2 p)
        {
            var (x, y) = ((int)(p.X / F), (int)(p.Y / F));
            var (beste, weit) = (-1, float.MaxValue);
            foreach (var (dx, dy) in Umkreis)
            {
                var (a, b) = (x + dx, y + dy);
                if (a < 0 || b < 0 || a >= _b || b >= _t || !_frei[(b * _b) + a]) { continue; }
                var d = Vector2.DistanceSquared(P((b * _b) + a), p);
                // lieber ein Feld, zu dem es frei hinuebergeht, als eines jenseits einer Kante
                if (d < weit && !_raum.FreieLinie(p, P((b * _b) + a), _r - 0.02f)) { d += 100; }
                if (d < weit) { (beste, weit) = ((b * _b) + a, d); }
            }
            return beste;
        }

        /// <summary>Wie <see cref="Nah"/>, aber nur Felder, die die letzte Suche vom Ziel aus erreicht hat (<c>_von</c> gesetzt).</summary>
        private int NahVerbunden(Vector2 p)
        {
            var (x, y) = ((int)(p.X / F), (int)(p.Y / F));
            var (beste, weit) = (-1, float.MaxValue);
            foreach (var (dx, dy) in Umkreis)
            {
                var (a, b) = (x + dx, y + dy);
                if (a < 0 || b < 0 || a >= _b || b >= _t || _von[(b * _b) + a] < 0) { continue; }
                var d = Vector2.DistanceSquared(P((b * _b) + a), p);
                if (d < weit && !_raum.FreieLinie(p, P((b * _b) + a), _r - 0.02f)) { d += 100; }
                if (d < weit) { (beste, weit) = ((b * _b) + a, d); }
            }
            return beste;
        }

        public IReadOnlyList<Vector2> Weg(Vector2 von, Vector2 nach)
        {
            var (s, z) = (Nah(von), Nah(nach));
            if (s < 0 || z < 0) { return []; }
            Array.Fill(_von, -1);
            _von[z] = z;
            var q = new Queue<int>([z]);
            while (q.Count > 0 && _von[s] < 0)
            {
                var c = q.Dequeue();
                var x = c % _b;
                foreach (var n in new[] { x > 0 ? c - 1 : -1, x < _b - 1 ? c + 1 : -1, c - _b, c + _b })
                {
                    if (n < 0 || n >= _frei.Length || !_frei[n] || _von[n] >= 0) { continue; }
                    _von[n] = c;
                    q.Enqueue(n);
                }
            }
            // steht er in einem Spalt, dessen Felder fuer sich liegen (rechnerisch frei, aber schmaler als der Weg-Abstand), beginnt der Weg am naechsten
            // Feld, das zum Ziel fuehrt, wie Godots Navigation den Anfang auf die naechste Stelle ihres Netzes legt (Fund AR-25: Startzahl 33, Boss 2/10)
            if (_von[s] < 0) { s = NahVerbunden(von); }
            if (s < 0) { return []; }
            var roh = new List<Vector2>();
            for (var c = s; c != z; c = _von[c]) { roh.Add(P(c)); }
            // liegt das Ziel jenseits einer Kante, endet der Weg davor (wie Godots Navigation)
            if (roh.Count == 0 || _raum.FreieLinie(P(z), nach, _r - 0.02f)) { roh.Add(nach); } else { roh.Add(P(z)); }
            // nur die Ecken behalten: von jedem Punkt so weit wie frei geradeaus geht
            var weg = new List<Vector2>();
            var hier = von;
            for (var i = 0; i < roh.Count;)
            {
                var j = i;
                while (j + 1 < roh.Count && _raum.FreieLinie(hier, roh[j + 1], _r)) { j++; }
                weg.Add(roh[j]);
                hier = roh[j];
                i = j + 1;
            }
            return weg;
        }
    }
}
