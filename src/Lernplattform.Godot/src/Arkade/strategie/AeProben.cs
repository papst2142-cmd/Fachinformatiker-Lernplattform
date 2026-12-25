using System.Diagnostics;
using System.Globalization;
using Godot;
using FileAccess = Godot.FileAccess;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Proben und Messungen des Prototyps (Plan AEA-7 Abschnitt 4). Ein Skript-Spieler spielt das Level schnell vorgespult mit denselben
/// Befehlen, die ein Mensch gibt (nur ueber die oeffentlichen Befehle von <see cref="AeSim"/>), bis der Obelisk erwacht.
/// Unterwegs: Pruefungen mit Gegenprobe, Messpunkte M1-M6 und Spielbilder. Aufruf nach <c>--</c>:
/// <c>--probe [--aus ordner] [--ohne-bruecke | --ohne-leuchtfeuer] [--ohne-bilder]</c>. Jede Zeile beginnt mit <c>PROBE</c>, <c>MESS</c> oder <c>FEHLER:</c>.
/// </summary>
public sealed partial class AeProben : Node
{
    private readonly Aeterna _spiel;
    private AeSim _sim = null!;
    private AeBild _bild = null!;
    private string _aus = "/tmp/aeterna_probe";
    private bool _ohneBruecke, _ohneLeuchtfeuer, _ohneBilder;
    private float _lagerMin = float.MaxValue;
    private bool _haelt, _fertig;
    private int _fehler;
    private readonly Stopwatch _uhr = new();
    private readonly List<double> _schrittMs = [];
    private double _schrittMax;
    private int _schrittMaxFiguren;
    private readonly HashSet<string> _erledigt = [];
    private readonly Dictionary<int, int> _huetten = []; // Gebaeude -> Arbeiter
    private int _spaehNr;
    private int _maxWesen, _maxLeute;
    private int _steckt, _steckProben;
    private readonly List<string> _steckFunde = [];
    private string _stufe = "mittel";
    private bool _wegeNach;
    private int _wegeStand;
    private readonly bool _ausfuehrlich = OS.GetCmdlineUserArgs().Contains("--ausfuehrlich");

    public AeProben(Aeterna spiel) => _spiel = spiel;

    public AeProben() : this(null!) { }

    public override void _Ready()
    {
        _sim = _spiel.Sim;
        _bild = _spiel.Bild;
        var a = OS.GetCmdlineUserArgs();
        for (var i = 0; i < a.Length; i++)
        {
            if (a[i] == "--aus" && i + 1 < a.Length)
            {
                _aus = a[i + 1];
            }
            if (a[i] == "--grafik" && i + 1 < a.Length)
            {
                _stufe = a[i + 1];
            }
        }
        _ohneBruecke = a.Contains("--ohne-bruecke");
        _ohneLeuchtfeuer = a.Contains("--ohne-leuchtfeuer");
        _ohneBilder = a.Contains("--ohne-bilder") || ((_ohneBruecke || _ohneLeuchtfeuer) && !a.Contains("--mit-bildern"));
        DirAccess.MakeDirRecursiveAbsolute(_aus);
        // Werte des Prototyps als Datei fuer das Paket (arkade/arkade_aeterna_a/werte.json, dort aenderbar)
        using (var w = FileAccess.Open($"{_aus}/werte.json", FileAccess.ModeFlags.Write))
        {
            w?.StoreString(_sim.W.Text());
        }
        if (_ohneBilder)
        {
            _spiel.StarttafelWeg();
        }
        Zeile($"PROBE Start Stufe {_stufe} ohne-bruecke {_ohneBruecke} ohne-leuchtfeuer {_ohneLeuchtfeuer} Ausgabe {_aus}");
        Ablauf();
    }

    private void Zeile(string t)
    {
        GD.Print(t);
        if (t.StartsWith("FEHLER", StringComparison.Ordinal))
        {
            _fehler++;
        }
    }

    // ---------------- Ablauf: erst Bild-Pruefungen am Anfang, dann der Durchlauf
    private async void Ablauf()
    {
        await Bilder(3);
        if (!_ohneBilder)
        {
            // die eine Starttafel in der Welt, von vorn und aus der Spielansicht (ganz sichtbar, Maussymbole statt Tasten)
            await Aufnahme("M0_Starttafel_nah", AeKarte.Landestelle + new Vector3(6, 0, -2), 12, 0, 30);
            // genau die Kamera beim Start (AeSteuerung: Fokus Landestelle - 8 m, Abstand 34, Neigung 54)
            await Aufnahme("M0_Starttafel_Spielansicht", AeKarte.Landestelle + new Vector3(0, 0, -8), 34, 0, 54, mess: true);
            _spiel.StarttafelWeg();
            await Bilder(2);
            await Feindfarbe();
            await Aufnahme("M1_Ankunft", AeKarte.Landestelle + new Vector3(0, 0, -10), 40, 0, 54, mess: true);
        }
        while (!_sim.Wege.Bereit)
        {
            await Bilder(1);
        }
        WegePruefen(0);
        _uhr.Start();
        while (!_fertig)
        {
            var budget = Stopwatch.StartNew();
            while (!_haelt && !_fertig && budget.ElapsedMilliseconds < (_ohneBilder ? 400 : 40) && _sim.Wege.Bereit)
            {
                EinSchritt();
            }
            if (_wegeNach && _sim.Wege.Bereit)
            {
                _wegeNach = false;
                WegePruefen(_wegeStand);
            }
            if (_haelt)
            {
                await Zwischenhalt();
            }
            await Bilder(1);
        }
        await Schluss();
    }

    private Task _zwischenhalt = Task.CompletedTask;
    private Func<Task>? _naechsterHalt;

    private async Task Zwischenhalt()
    {
        var f = _naechsterHalt;
        _naechsterHalt = null;
        if (f is not null)
        {
            await f();
        }
        _haelt = false;
    }

    private void Halten(Func<Task> f)
    {
        if (_ohneBilder)
        {
            return;
        }
        _naechsterHalt = f;
        _haelt = true;
    }

    private async Task Bilder(int n)
    {
        for (var i = 0; i < n; i++)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        }
    }

    private void EinSchritt()
    {
        var t0 = Stopwatch.GetTimestamp();
        _sim.Schritt1();
        var ms = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        _schrittMs.Add(ms);
        var figuren = _sim.S.Leute.Count + _sim.S.Wesen.Count;
        if (ms > _schrittMax)
        {
            (_schrittMax, _schrittMaxFiguren) = (ms, figuren);
        }
        _maxWesen = Math.Max(_maxWesen, _sim.S.Wesen.Count);
        _maxLeute = Math.Max(_maxLeute, _sim.S.Leute.Count);
        if (_sim.Lager is { } lager)
        {
            _lagerMin = Math.Min(_lagerMin, lager.Leben);
        }
        _spiel.ZeitFuerProbe(_sim.S.Zeit);
        var nr = (int)Mathf.Round(_sim.S.Zeit / AeSim.Schritt);
        if (nr % 5 == 0)
        {
            Spieler();
        }
        if (nr % 50 == 0)
        {
            Steckt();
        }
        if (nr % 600 == 0 && _ausfuehrlich)
        {
            var st = _sim.S;
            Zeile($"PROBE Stand Zeit {st.Zeit:0}: Vorrat {string.Join(",", st.Vorrat)}; Tun {string.Join(" ", st.Leute.GroupBy(p => p.Tun).Select(g => $"{g.Key}={g.Count()}"))}; Baustellen {string.Join(" ", st.Gebaeude.Where(g => !g.Fertig).Select(g => $"{g.Art}[{string.Join("/", g.Geliefert)} unterwegs {string.Join("/", g.Unterwegs)} {g.Fortschritt:0.00}]"))}");
        }
        if (_sim.S.Sieg)
        {
            Zeile($"PROBE Sieg nach {_sim.S.Zeit:0.0} s Spielzeit (Tag {_sim.Tag})");
            _fertig = true;
        }
        else if (_sim.S.Niederlage)
        {
            Zeile($"PROBE Niederlage Tag {_sim.Tag} Nacht {_sim.S.Nacht} Zeit {_sim.S.Zeit:0}");
            _fertig = true;
        }
        else if (_sim.Tag >= 5)
        {
            Zeile($"PROBE Zeitende Tag {_sim.Tag} ohne Sieg");
            _fertig = true;
        }
    }

    // ---------------- Skript-Spieler (gibt nur Befehle, die auch ein Mensch geben kann)
    private bool Einmal(string k) => _erledigt.Add(k);

    private Person? Held(Beruf b) => _sim.HeldVon(b) is { Umgefallen: false } p ? p : null;

    private Vector3? Platz(GebArt art, Vector3 nahe, float rmax = 14, float rmin = 0)
    {
        for (var r = rmin; r <= rmax; r += 1.5f)
        {
            var n = Math.Max(1, (int)(r * 2.5f));
            for (var k = 0; k < n; k++)
            {
                var w = (k * Mathf.Tau / n) + (r * 0.37f);
                var p = nahe + new Vector3(Mathf.Cos(w) * r, 0, Mathf.Sin(w) * r);
                if (_sim.Bauverbot(art, p) is null)
                {
                    return p;
                }
            }
        }
        return null;
    }

    private bool Plan(string k, GebArt art, Vector3 nahe, float rmax = 14, float rmin = 0)
    {
        if (_erledigt.Contains(k))
        {
            return true;
        }
        if (art == GebArt.Leuchtfeuer && _ohneLeuchtfeuer)
        {
            return false;
        }
        if (Platz(art, nahe, rmax, rmin) is not { } p || _sim.Bauplan(art, p, 0) is null)
        {
            return false;
        }
        _erledigt.Add(k);
        Zeile($"PROBE Plan {art} bei ({p.X:0},{p.Z:0}) Tag {_sim.Tag} Zeit {_sim.S.Zeit:0}");
        return true;
    }

    private Gebaeude? Fertig(GebArt art) => _sim.S.Gebaeude.Find(g => g.Art == art && g.Fertig);

    private int Anzahl(GebArt art, bool fertig = false) => _sim.S.Gebaeude.Count(g => g.Art == art && (!fertig || g.Fertig));

    private void Spieler()
    {
        var s = _sim.S;
        var prof = Held(Beruf.Professor);
        var karto = Held(Beruf.Kartografin);
        // Tag 1: Runenstein lesen lassen, Gegend aufdecken, Grundversorgung bauen
        if (prof is not null && Einmal("lesen"))
        {
            _sim.Befehl([prof], Vector3.Zero, f: s.Funde.Find(f => f.Name == "Runenstein"));
        }
        Spaehen(karto);
        Plan("holz", GebArt.Holzfaeller, AeKarte.Lager + new Vector3(-12, 0, -4), 10);
        Plan("sammler", GebArt.Sammler, new Vector3(-12, 0, 31), 8);
        Plan("stein", GebArt.Steinbruch, AeKarte.Steinhuegel + new Vector3(4, 0, 2), 8);
        Plan("lf_lager", GebArt.Leuchtfeuer, AeKarte.Lager + new Vector3(7, 0, -2), 6);
        Plan("zelt1", GebArt.Zelt, AeKarte.Lager + new Vector3(-7, 0, 4), 8);
        Plan("fischer", GebArt.Fischer, new Vector3(-4, 0, AeKarte.Fluss(-4) + 7), 6);
        if (_sim.Erkundet(AeKarte.RissOst))
        {
            Plan("lf_ost", GebArt.Leuchtfeuer, AeKarte.RissOst + new Vector3(-6, 0, 0), 3);
        }
        Plan("zelt2", GebArt.Zelt, AeKarte.Lager + new Vector3(7, 0, 5), 8);
        if (s.Vorrat[(int)Gut.Holz] > 30 && Fertig(GebArt.Holzfaeller) is not null)
        {
            Plan("lf_lager2", GebArt.Leuchtfeuer, AeKarte.Lager + new Vector3(-7, 0, -3), 6);
        }
        // Bruecke, sobald der Bauplan da ist
        if (s.BrueckePlan && !_ohneBruecke && Einmal("bruecke"))
        {
            _sim.Bauplan(GebArt.Bruecke, Vector3.Zero, 0);
            Zeile($"PROBE Plan Bruecke Tag {_sim.Tag} Zeit {_sim.S.Zeit:0}");
            if (Held(Beruf.Techniker) is { } tech)
            {
                _sim.Befehl([tech], Vector3.Zero, g: s.Gebaeude.Find(g => g.Art == GebArt.Bruecke));
            }
        }
        // Lager ausbauen, Leute anwerben
        if (Fertig(GebArt.Steinbruch) is not null && s.Vorrat[(int)Gut.Stein] >= 14 && s.Vorrat[(int)Gut.Holz] >= 30 && _sim.Lager is { Art: GebArt.Lager1, Fertig: true } && Einmal("lager2"))
        {
            _sim.Bauplan(GebArt.Lager2, AeKarte.Lager, 0);
            Zeile($"PROBE Plan Lager2 Tag {_sim.Tag} Zeit {_sim.S.Zeit:0}");
        }
        if (Anzahl(GebArt.Zelt) >= 2 && s.Vorrat[(int)Gut.Holz] > 20)
        {
            Plan("zelt3", GebArt.Zelt, AeKarte.Lager + new Vector3(-2, 0, 9), 8);
            Plan("zelt4", GebArt.Zelt, AeKarte.Lager + new Vector3(10, 0, 9), 10);
        }
        if (Anzahl(GebArt.Zelt, true) >= 3 && s.Vorrat[(int)Gut.Holz] > 30)
        {
            Plan("zelt5", GebArt.Zelt, AeKarte.Lager + new Vector3(-12, 0, 9), 10);
            Plan("zelt6", GebArt.Zelt, AeKarte.Lager + new Vector3(12, 0, 0), 10);
        }
        Anwerben();
        Huetten();
        Holzholen();
        // nachts: alle ins Licht, Wachen ans Lager; morgens wieder an die Arbeit
        if (_sim.BisNacht is > 0 and < 15 && Einmal("dunkel" + _sim.Tag))
        {
            _sim.AlleInsLicht();
            _huetten.Clear();
            // Wachen schuetzen das Leuchtfeuer am offenen Riss im Osten (es soll die ganze Nacht brennen)
            var ost = s.Risse.Find(r => r.Name == "Ost")!;
            var wachen = s.Leute.Where(p => AeSim.Wache(p.Beruf) && !p.Umgefallen).ToList();
            if (!ost.Versiegelt && wachen.Count > 0)
            {
                _sim.Befehl(wachen, AeKarte.RissOst + new Vector3(-9, 0, 1));
            }
        }
        if (!_sim.IstNacht && _sim.ImZyklus < 5 && _sim.Tag > 1 && Einmal("morgen" + _sim.Tag))
        {
            Zeile($"PROBE Morgen Tag {_sim.Tag}: Leute {s.Leute.Count}, Vorrat {string.Join(",", s.Vorrat)}, Gebaeude fertig {s.Gebaeude.Count(g => g.Fertig)}, Leuchtfeuer {string.Join(" ", s.Gebaeude.Where(g => g.Art == GebArt.Leuchtfeuer).Select(g => $"({g.Pos.X:0},{g.Pos.Z:0}) {g.Leben:0}"))}, Risse {string.Join(" ", s.Risse.Select(r => $"{r.Name} zu={r.Versiegelt}"))}, Lager Leben {(_sim.Lager?.Leben ?? 0):0} (tiefster Stand seit gestern {_lagerMin:0})");
            _lagerMin = float.MaxValue;
            Zeile($"PROBE Nacht {s.Nacht} Zahlen: {string.Join("; ", _sim.Statistik.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value:0}"))}");
            _sim.Statistik.Clear();
        }
        // nach der Bruecke: Kartografin nach Norden, Vorposten am Ahnenstein, Ader
        var bruecke = Fertig(GebArt.Bruecke);
        if (bruecke is not null && Einmal("bruecke_fertig"))
        {
            (_wegeNach, _wegeStand) = (true, 1);
            Halten(() => Aufnahme("M2_Bruecke_fertig", new Vector3(4, 0, -2), 30, 25, 50, mess: true));
        }
        // Kartografin: erst am Lager (Osten im Blick), nach der Bruecke zum Ahnenstein
        if (karto is not null && karto.Tun == Tun.Steht)
        {
            var platz = bruecke is null ? new Vector3(14, 0, 22) : AeKarte.Ahnenstein + new Vector3(4, 0, 6);
            if (AeSim.Flach(karto.Pos, platz) > 6)
            {
                _sim.Befehl([karto], platz);
            }
        }
        if (bruecke is not null && karto is not null && AeSim.Flach(karto.Pos, AeKarte.Ahnenstein) < 12)
        {
            if (Plan("vorposten", GebArt.Vorposten, AeKarte.Ahnenstein + new Vector3(5, 0, 4), 7))
            {
                Plan("lf_ahnen", GebArt.Leuchtfeuer, AeKarte.Ahnenstein + new Vector3(2, 0, 6), 7);
            }
        }
        // M2: Gewusel am Tag 2 (Bruecke im Bau oder fertig, viele Traeger unterwegs)
        if (_sim.Tag == 2 && _sim.ImZyklus > 200 && !_sim.IstNacht && Einmal("m2"))
        {
            Halten(() => Aufnahme("M2_Gewusel_Tag2", AeKarte.Lager + new Vector3(0, 0, -10), 36, 0, 52, mess: true));
        }
        if (_sim.Tag == 2 && _sim.ImZyklus > 260 && !_sim.IstNacht && Einmal("m4"))
        {
            Halten(() => Aufnahme("M4_ganze_Karte", new Vector3(0, 0, -2), 105, 0, 58, mess: true));
        }
        if (_sim.Tag == 2 && _sim.ImZyklus > 300 && !_sim.IstNacht && Einmal("nah_tag"))
        {
            Halten(() => VierSeiten("Nah_Tag_Lager", AeKarte.Lager, 18));
        }
        // M3: Nacht 2, wenn am meisten los ist
        if (_sim.IstNacht && s.Nacht == 2 && (s.Wesen.Count >= 30 || _sim.ImZyklus - _sim.W.TagSekunden > 110) && Einmal("m3"))
        {
            Halten(() => Aufnahme("M3_Nacht2_Hoechstlast", AeKarte.Lager + new Vector3(6, 0, -6), 36, 30, 52, mess: true));
        }
        if (_sim.IstNacht && s.Nacht == 2 && _sim.ImZyklus - _sim.W.TagSekunden > 120 && Einmal("nah_nacht"))
        {
            Halten(() => VierSeiten("Nah_Nacht_Lager", AeKarte.Lager, 18));
        }
        if (_sim.IstNacht && s.Nacht == 1 && _sim.ImZyklus - _sim.W.TagSekunden > 60 && Einmal("nacht1"))
        {
            Halten(() => Aufnahme("Nacht1_Lager", AeKarte.Lager + new Vector3(4, 0, -4), 34, 20, 52, mess: true));
        }
        // Tag 3: Golem am Pass, dann der Professor zum Obelisken
        var golem = s.Wesen.Find(w => w.Art == WesenArt.Golem);
        if (_sim.Tag >= 3 && !_sim.IstNacht && golem is not null && _sim.Verwundbar(golem))
        {
            if (Einmal("golem"))
            {
                Zeile($"PROBE Golem verwundbar Tag {_sim.Tag} Zeit {s.Zeit:0}");
            }
            var kaempfer = s.Leute.Where(p => !p.Umgefallen && (AeSim.Wache(p.Beruf) || AeSim.Held(p.Beruf)) && p.Tun != Tun.Kaempft).ToList();
            if (kaempfer.Count > 0)
            {
                _sim.Befehl(kaempfer, golem.Pos, w: golem);
            }
        }
        if (s.GolemBesiegt && Einmal("wege_golem"))
        {
            (_wegeNach, _wegeStand) = (true, 2);
        }
        if (s.GolemBesiegt && prof is not null && Einmal("obelisk"))
        {
            Zeile($"PROBE Golem besiegt Tag {_sim.Tag} Zeit {s.Zeit:0}");
            _sim.ObeliskBefehl([prof]);
        }
        if (s.GolemBesiegt && prof is not null && prof.Tun == Tun.Steht && AeSim.Flach(prof.Pos, AeKarte.Obelisk) > 6.5f && (int)(s.Zeit * 10) % 100 == 0)
        {
            _sim.ObeliskBefehl([prof]);
        }
    }

    private static readonly Vector3[] SpaehOrte =
    [
        new(20, 0, 16), AeKarte.RissOst, AeKarte.Steinhuegel, new(4, 0, -2), new(-6, 0, -16), AeKarte.Ahnenstein, AeKarte.Ader, AeKarte.Pass, AeKarte.Obelisk, AeKarte.RissWest,
    ];

    private void Spaehen(Person? karto)
    {
        if (karto is null || _spaehNr >= SpaehOrte.Length)
        {
            return;
        }
        var ziel = SpaehOrte[_spaehNr];
        if (_sim.Erkundet(ziel) && _spaehNr > 0)
        {
            _spaehNr++;
            return;
        }
        if (_sim.Spaehen(ziel) is null)
        {
            Zeile($"PROBE Spaehen ({ziel.X:0},{ziel.Z:0}) Tag {_sim.Tag} Zeit {_sim.S.Zeit:0}");
            _spaehNr++;
        }
    }

    private void Anwerben()
    {
        var s = _sim.S;
        if (_sim.Lager is not { Fertig: true } || _sim.IstNacht)
        {
            return;
        }
        int Zahl(Beruf b) => s.Leute.Count(p => p.Beruf == b) + s.Ausbildung.Count(a => a.Beruf == b);
        var frei = _sim.Plaetze - _sim.Bewohner;
        if (frei <= 0)
        {
            return;
        }
        Beruf? b = Zahl(Beruf.Arbeiter) < 7 ? Beruf.Arbeiter
            : Zahl(Beruf.Traeger) < 4 ? Beruf.Traeger
            : Zahl(Beruf.Speer) < 3 && s.Vorrat[(int)Gut.Nahrung] > 30 ? Beruf.Speer
            : Zahl(Beruf.Armbrust) < 3 && s.Vorrat[(int)Gut.Nahrung] > 30 && s.Vorrat[(int)Gut.Holz] > 25 ? Beruf.Armbrust
            : Zahl(Beruf.Arbeiter) < 11 && s.Vorrat[(int)Gut.Nahrung] > 40 ? Beruf.Arbeiter
            : Zahl(Beruf.Laterne) < 2 && s.Vorrat[(int)Gut.Kristall] > 2 ? Beruf.Laterne
            : Zahl(Beruf.Speer) < 6 && s.Vorrat[(int)Gut.Nahrung] > 45 ? Beruf.Speer
            : Zahl(Beruf.Armbrust) < 6 && s.Vorrat[(int)Gut.Nahrung] > 45 && s.Vorrat[(int)Gut.Holz] > 30 ? Beruf.Armbrust
            : Zahl(Beruf.Traeger) < 6 && s.Vorrat[(int)Gut.Nahrung] > 40 ? Beruf.Traeger
            : null;
        if (b is { } beruf && (!AeSim.Wache(beruf) || frei >= 3) && s.Vorrat[(int)Gut.Nahrung] > 12)
        {
            if (_sim.Anwerben(beruf) is null)
            {
                Zeile($"PROBE Anwerben {beruf} Tag {_sim.Tag} Zeit {s.Zeit:0}");
            }
        }
        // Wachen stehen am Lager Richtung Osten und Norden (tagsueber, sobald der Osten zu ist)
        foreach (var p in s.Leute.Where(p => AeSim.Wache(p.Beruf) && p.Tun == Tun.Steht && AeSim.Flach(p.Pos, p.Halten) < 2 && AeSim.Flach(p.Pos, AeKarte.Lager) > 14
            && (s.Risse[0].Versiegelt || _sim.BisNacht > 120)))
        {
            _sim.Befehl([p], AeKarte.Lager + new Vector3(p.Beruf == Beruf.Speer ? 8 : 3, 0, -6));
        }
        foreach (var p in s.Leute.Where(p => p.Beruf == Beruf.Laterne && p.Tun == Tun.Steht && AeSim.Flach(p.Pos, AeKarte.Lager) > 16))
        {
            _sim.Befehl([p], AeKarte.Lager + new Vector3(-6, 0, 6));
        }
    }

    /// <summary>Arbeiter ohne Huette und ohne Baustelle holen Holz direkt am Waldrand (wie ein Mensch es anordnet).</summary>
    private void Holzholen()
    {
        if (_sim.IstNacht || _sim.BisNacht < 15)
        {
            return;
        }
        var s = _sim.S;
        var holer = s.Leute.Count(p => p.Tun == Tun.Sammelt && p.Huette < 0);
        var grenze = Fertig(GebArt.Holzfaeller) is null ? 3 : 2;
        foreach (var p in s.Leute.Where(p => p.Beruf == Beruf.Arbeiter && p.Tun == Tun.Steht && !p.Umgefallen && !_huetten.ContainsValue(p.Id)))
        {
            if (holer >= grenze)
            {
                return;
            }
            holer++;
            var q = s.Quellen.Where(q => q.Art == QuelleArt.Baum && q.Menge > 0 && q.Pos.Z > AeKarte.Fluss(q.Pos.X) + 3)
                .OrderBy(q => AeSim.Flach(q.Pos, p.Pos)).FirstOrDefault();
            if (q is not null)
            {
                _sim.Befehl([p], q.Pos, q: q);
            }
        }
    }

    private void Huetten()
    {
        if (_sim.IstNacht || _sim.BisNacht < 15)
        {
            return;
        }
        var s = _sim.S;
        foreach (var g in s.Gebaeude.Where(g => g.Fertig && AeSim.Huette(g.Art)))
        {
            if (_huetten.TryGetValue(g.Id, out var pid) && _sim.Leut(pid) is { Umgefallen: false } q && q.Huette == g.Id)
            {
                continue;
            }
            var frei = s.Leute.Where(p => p.Beruf == Beruf.Arbeiter && !p.Umgefallen && !_huetten.ContainsValue(p.Id) && p.Tun is Tun.Steht or Tun.Geht or Tun.Flieht)
                .OrderBy(p => AeSim.Flach(p.Pos, g.Pos)).FirstOrDefault();
            if (frei is null)
            {
                return;
            }
            _sim.Befehl([frei], g.Pos, g: g);
            _huetten[g.Id] = frei.Id;
        }
    }

    // ---------------- Pruefung: nichts steckt in Bauten, Felsen, Boden oder Wasser
    private List<string> SteckFunde()
    {
        var funde = new List<string>();
        var s = _sim.S;
        var dinge = s.Leute.Where(p => !p.Umgefallen).Select(p => ($"{p.Beruf}#{p.Id} ({p.Tun}, Weg {p.WegNr}/{p.Weg.Length}, Pos {p.Pos.X:0.0},{p.Pos.Z:0.0})", p.Pos, false))
            .Concat(s.Wesen.Select(w => ($"{w.Art}#{w.Id}", w.Pos, _sim.W.Wesen[w.Art].Fliegt)));
        foreach (var (name, pos, fliegt) in dinge)
        {
            foreach (var g in s.Gebaeude)
            {
                var (mitte, r) = _sim.Grundriss(g);
                if (!fliegt && r > 0 && AeSim.Flach(pos, mitte) < r - 0.15f)
                {
                    funde.Add($"{name} steckt in {g.Art}#{g.Id} (Abstand {AeSim.Flach(pos, mitte):0.00} < {r - 0.15f:0.00})");
                }
            }
            foreach (var q in s.Quellen.Where(q => q.Art == QuelleArt.Fels && q.Menge > 0))
            {
                if (!fliegt && AeSim.Flach(pos, q.Pos) < _sim.FelsGrund(q) - 0.15f)
                {
                    funde.Add($"{name} steckt in Fels#{q.Id}");
                }
            }
            var boden = _sim.Hoehe(pos);
            if (pos.Y < boden - 0.25f)
            {
                funde.Add($"{name} steckt im Boden ({pos.Y:0.00} < {boden:0.00})");
            }
            var aufBruecke = Fertig(GebArt.Bruecke) is not null && Mathf.Abs(pos.X - AeKarte.BrueckeX) < 2.2f;
            if (!fliegt && _sim.Karte.ImFluss(pos, -1.2f) && !aufBruecke)
            {
                funde.Add($"{name} steht im Fluss bei ({pos.X:0.0},{pos.Z:0.0})");
            }
        }
        return funde;
    }

    private void Steckt()
    {
        _steckProben++;
        var f = SteckFunde();
        if (f.Count > 0)
        {
            _steckt++;
            if (_steckFunde.Count < 30)
            {
                _steckFunde.AddRange(f.Take(4).Select(x => $"Zeit {_sim.S.Zeit:0}: {x}"));
            }
        }
    }

    // ---------------- Pruefung: Wege vor der Bruecke, nach der Bruecke (Golem sperrt den Pass), nach dem Golem
    private static readonly string[] StandName = ["vor der Bruecke", "nach der Bruecke, Golem am Pass", "nach dem Golem"];

    private void WegePruefen(int stand)
    {
        var start = _sim.Wege.Naechster(_sim.Karte.Auf(AeKarte.Lager + new Vector3(0, 0, -6)));
        // Ziel, ab welchem Stand erreichbar
        var ziele = new List<(string Name, Vector3 P, int Ab)>
        {
            ("Obelisk", AeKarte.Obelisk + new Vector3(0, 0, 4), 2),
            ("Ahnenstein", AeKarte.Ahnenstein, 1),
            ("Ader", AeKarte.Ader, 1),
            ("Steinhuegel", AeKarte.Steinhuegel, 0),
            ("Runenstein", AeKarte.Runenstein, 0),
            ("Riss Ost", AeKarte.RissOst, 0),
            ("Riss West", AeKarte.RissWest, 1),
        };
        bool Hin(Vector3 p, float rand) => _sim.Wege.Erreichbar(start, _sim.Karte.Auf(p), rand);
        var falsch = new List<string>();
        foreach (var (name, p, ab) in ziele)
        {
            var ok = Hin(p, 3.5f);
            if (ok != (stand >= ab))
            {
                falsch.Add($"{name} erreichbar={ok}, soll {stand >= ab}");
            }
        }
        var quellen = _sim.S.Quellen.Where(q => q.Menge > 0).ToList();
        var sued = quellen.Where(q => q.Pos.Z >= AeKarte.Fluss(q.Pos.X)).ToList();
        var nord = quellen.Except(sued).ToList();
        float Rand(Quelle q) => 2.5f + (q.Art == QuelleArt.Fels ? _sim.FelsGrund(q) : 0.5f);
        var nichtSued = sued.Where(q => !Hin(q.Pos, Rand(q))).ToList();
        var nichtNord = nord.Where(q => !Hin(q.Pos, Rand(q))).ToList();
        Zeile($"PROBE Wege {StandName[stand]}: Quellen Sued erreichbar {sued.Count - nichtSued.Count}/{sued.Count}, Nord {nord.Count - nichtNord.Count}/{nord.Count}");
        if (nichtSued.Count > 0)
        {
            falsch.Add($"Sued nicht erreichbar: {string.Join(" ", nichtSued.Take(6).Select(q => $"{q.Art}({q.Pos.X:0},{q.Pos.Z:0})"))}");
        }
        if (stand == 0 && nichtNord.Count != nord.Count)
        {
            falsch.Add($"Nord vor der Bruecke erreichbar: {nord.Count - nichtNord.Count}");
        }
        if (stand == 2 && nichtNord.Count > 0)
        {
            falsch.Add($"Nord nicht erreichbar: {string.Join(" ", nichtNord.Take(6).Select(q => $"{q.Art}({q.Pos.X:0},{q.Pos.Z:0})"))}");
        }
        Zeile(falsch.Count == 0 ? $"PROBE Wege {StandName[stand]} gruen" : $"FEHLER: Wege {StandName[stand]}: {string.Join("; ", falsch)}");
        // Gegenprobe: die Erwartung eines anderen Standes muss hier rot sein
        var anderer = stand == 0 ? 2 : 0;
        var gegen = ziele.Count(z => Hin(z.P, 3.5f) != (anderer >= z.Ab));
        Zeile(gegen > 0 ? $"PROBE Gegenprobe Wege (Erwartung {StandName[anderer]}) rot wie verlangt ({gegen} Ziele anders)" : "FEHLER: Gegenprobe Wege bleibt gruen");
    }

    // ---------------- Pruefung: Feindfarbe und Wesen-Tafel, Wesen nah bei Tag
    private async Task Feindfarbe()
    {
        var s = _sim.S;
        var probe = new List<Wesen>();
        var arten = Enum.GetValues<WesenArt>();
        for (var i = 0; i < arten.Length; i++)
        {
            var p = _sim.Karte.Auf(AeKarte.Lager + new Vector3(-10 + (i * 4), 0, 9));
            var w = new Wesen { Id = 90000 + i, Art = arten[i], Pos = p, Leben = 1, Blick = 0.4f };
            probe.Add(w);
        }
        var alt = s.Wesen.ToList();
        s.Wesen.Clear();
        s.Wesen.AddRange(probe);
        _bild.Auswahl.Clear();
        foreach (var w in probe)
        {
            var hoch = w.Art is WesenArt.Golem or WesenArt.Baum ? 2.2f : 1.0f;
            _spiel.Steuerung.Neigung = 28;
            _spiel.Steuerung.Dreh = 0;
            _spiel.Steuerung.Schauen(w.Pos + new Vector3(0, 0, 0), w.Art is WesenArt.Golem or WesenArt.Baum ? 9 : 6);
            _bild.LeuteZeigen = false;
            _bild.WesenZeigen = true;
            _bild.GewaehltesWesen = -1;
            await Bilder(4);
            var mit = GetViewport().GetTexture().GetImage();
            _bild.WesenZeigen = false;
            await Bilder(4);
            var ohne = GetViewport().GetTexture().GetImage();
            _bild.WesenZeigen = true;
            var (anteil, n) = FarbAnteil(mit, ohne);
            var name = AeOberflaeche.WesenName(w.Art);
            Zeile(anteil >= 0.5f && n > 300
                ? $"PROBE Feindfarbe {name}: Anteil {anteil:0.00} (>= 0,50) aus {n} Bildpunkten gruen"
                : $"FEHLER: Feindfarbe {name}: Anteil {anteil:0.00} aus {n} Bildpunkten (Grenze 0,50)");
            mit.SavePng($"{_aus}/feindfarbe_{w.Art}_{_stufe}.png");
            // Tafel am richtigen Wesen, Text passt
            _bild.GewaehltesWesen = w.Id;
            await Bilder(3);
            Tafel(w, probe);
        }
        // Gegenprobe Feindfarbe: dieselbe Messung an den Menschen (keine Feinde) muss rot sein
        _bild.WesenZeigen = false;
        _bild.LeuteZeigen = true;
        _spiel.Steuerung.Neigung = 30;
        _spiel.Steuerung.Schauen(AeKarte.Landestelle, 7);
        await Bilder(4);
        var m2 = GetViewport().GetTexture().GetImage();
        _bild.LeuteZeigen = false;
        await Bilder(4);
        var o2 = GetViewport().GetTexture().GetImage();
        var (a2, n2) = FarbAnteil(m2, o2);
        Zeile(a2 < 0.5f && n2 > 300 ? $"PROBE Gegenprobe Feindfarbe an Menschen: Anteil {a2:0.00} aus {n2} Bildpunkten rot wie verlangt" : $"FEHLER: Gegenprobe Feindfarbe bleibt gruen ({a2:0.00}, {n2})");
        _bild.LeuteZeigen = true;
        _bild.WesenZeigen = true;
        _bild.GewaehltesWesen = -1;
        s.Wesen.Clear();
        s.Wesen.AddRange(alt);
        _spiel.Steuerung.Neigung = 54;
    }

    /// <summary>Anteil der Wesen-Bildpunkte (Unterschied mit/ohne Wesen) mit Farbton 220-300 Grad und Saettigung mindestens 0,25.</summary>
    public static (float Anteil, int Anzahl) FarbAnteil(Image mit, Image ohne)
    {
        int n = 0, feind = 0;
        for (var y = 0; y < mit.GetHeight(); y += 2)
        {
            for (var x = 0; x < mit.GetWidth(); x += 2)
            {
                var a = mit.GetPixel(x, y);
                var b = ohne.GetPixel(x, y);
                if (Mathf.Abs(a.R - b.R) + Mathf.Abs(a.G - b.G) + Mathf.Abs(a.B - b.B) < 0.12f)
                {
                    continue;
                }
                n++;
                var h = a.H * 360;
                if (h is >= 220 and <= 300 && a.S >= 0.25f)
                {
                    feind++;
                }
            }
        }
        return (n == 0 ? 0 : (float)feind / n, n);
    }

    private void Tafel(Wesen w, List<Wesen> alle)
    {
        var o = _spiel.Oberflaeche;
        if (o.WesenTafel(w) is not { } t)
        {
            Zeile($"FEHLER: Tafel {w.Art} nicht sichtbar");
            return;
        }
        var innen = o.WesenTafelInnen;
        bool Passt((Vector2 Anker, Rect2 Tafel, float TextBreite) x, float innenBreite) =>
            x.Anker.X >= x.Tafel.Position.X && x.Anker.X <= x.Tafel.End.X && x.Tafel.End.Y <= x.Anker.Y + 0.5f && x.Anker.Y - x.Tafel.End.Y < 40 && x.TextBreite <= innenBreite + 0.5f
            && x.Tafel.Position.X >= 0 && x.Tafel.End.X <= GetViewport().GetVisibleRect().Size.X;
        var name = AeOberflaeche.WesenName(w.Art);
        var ok = Passt(t, innen.Size.X);
        Zeile(ok ? $"PROBE Tafel {name}: ueber dem Wesen, Text {t.TextBreite:0} von {innen.Size.X:0} px gruen" : $"FEHLER: Tafel {name}: Anker {t.Anker}, Tafel {t.Tafel}, Text {t.TextBreite:0}/{innen.Size.X:0}");
        // Gegenproben: Tafel eines anderen Wesens an diesem Anker, Text doppelt so lang
        var anderes = alle.First(x => x.Id != w.Id);
        var fremd = _spiel.Bild.Kamera.UnprojectPosition(anderes.Pos + new Vector3(0, 1.9f, 0));
        var g1 = Passt((fremd, t.Tafel, t.TextBreite), innen.Size.X);
        var g2 = Passt((t.Anker, t.Tafel, t.TextBreite * 2), innen.Size.X);
        if (g1 || g2)
        {
            Zeile($"FEHLER: Gegenprobe Tafel {name} bleibt gruen (fremder Anker {g1}, langer Text {g2})");
        }
    }

    // ---------------- Aufnahmen und Messungen
    private async Task Aufnahme(string name, Vector3 fokus, float abstand, float dreh, float neigung, bool mess = false)
    {
        var st = _spiel.Steuerung;
        (st.Dreh, st.Neigung) = (dreh, neigung);
        st.Schauen(fokus, abstand);
        _bild.Fokus = fokus;
        await Bilder(6);
        var werte = new List<(int D, int A, int S, int G)>();
        for (var i = 0; i < (mess ? 8 : 1); i++)
        {
            await Bilder(1);
            werte.Add(_bild.Messen());
        }
        var img = GetViewport().GetTexture().GetImage();
        var datei = $"{_aus}/{name}_{_stufe}.png";
        img.SavePng(datei);
        var s = _sim.S;
        var lage = $"Tag {_sim.Tag} {(_sim.IstNacht ? "Nacht" : "Tag")}, Leute {s.Leute.Count(p => !p.Umgefallen)}, Wesen {s.Wesen.Count}, Leuchtfeuer {s.Gebaeude.Count(g => g.Art == GebArt.Leuchtfeuer && g.Fertig)}, Gebaeude {s.Gebaeude.Count}";
        if (mess)
        {
            var d = werte.Max(w => w.D);
            var a = werte.Max(w => w.A + w.S);
            Zeile($"MESS {name} Stufe {_stufe}: {lage}; Dreiecke max {d}, Aufrufe mit Schatten max {a} (sichtbar {werte.Max(w => w.A)} + Schatten {werte.Max(w => w.S)}), Godot gesamt {werte.Max(w => w.G)}; einzeln D {string.Join(" ", werte.Select(w => w.D))} | A {string.Join(" ", werte.Select(w => w.A + w.S))}");
            if (d > 40000 || a > 32)
            {
                Zeile($"FEHLER: {name} Stufe {_stufe}: Dreiecke {d} (Grenze 40 000), Aufrufe {a} (Grenze 32)");
            }
        }
        else
        {
            Zeile($"PROBE Bild {name}: {lage}");
        }
    }

    private async Task VierSeiten(string name, Vector3 fokus, float abstand)
    {
        for (var i = 0; i < 4; i++)
        {
            await Aufnahme($"{name}_{i * 90}", fokus, abstand, i * 90, 40, mess: true);
        }
    }

    private async Task Schluss()
    {
        var s = _sim.S;
        if (s.Sieg && !_ohneBilder)
        {
            await Aufnahme("M5_Obelisk_erwacht", AeKarte.Obelisk + new Vector3(-4, 0, 2), 34, 200, 40, mess: true);
        }
        // M6: Zeit je Spielschritt und Backzeiten
        var l = _schrittMs.OrderBy(x => x).ToList();
        if (l.Count > 0)
        {
            Zeile($"MESS M6 Schritt (0,1 s Spielzeit) Stufe {_stufe}: {l.Count} Schritte, Mittel {l.Average():0.000} ms, Median {l[l.Count / 2]:0.000} ms, 99 % {l[(int)(l.Count * 0.99)]:0.000} ms, laengster {_schrittMax:0.00} ms bei {_schrittMaxFiguren} Figuren; hoechstens {_maxLeute} Leute und {_maxWesen} Wesen gleichzeitig");
        }
        var b = _sim.Wege.BackZeiten;
        Zeile($"MESS M6 Wegnetz backen: {b.Count} mal, Mittel {(b.Count > 0 ? b.Average() : 0):0.0} ms, laengstes {(b.Count > 0 ? b.Max() : 0):0.0} ms; einzeln {string.Join(" ", b.Select(x => x.ToString("0.0", CultureInfo.InvariantCulture)))}");
        // Nichts steckt (ueber den ganzen Durchlauf) und Gegenprobe
        Zeile(_steckt == 0 ? $"PROBE Nichts steckt: {_steckProben} Pruefungen im Durchlauf gruen" : $"FEHLER: Nichts steckt: in {_steckt} von {_steckProben} Pruefungen: {string.Join(" | ", _steckFunde)}");
        if (s.Leute.FirstOrDefault(p => !p.Umgefallen) is { } opfer && s.Gebaeude.FirstOrDefault(g => g.Fertig && g.Art is GebArt.Zelt or GebArt.Holzfaeller or GebArt.Lager1 or GebArt.Lager2) is { } g)
        {
            var alt = opfer.Pos;
            opfer.Pos = _sim.Grundriss(g).Mitte;
            var gegen = SteckFunde().Count;
            opfer.Pos = alt;
            Zeile(gegen > 0 ? "PROBE Gegenprobe Nichts steckt (Figur mitten im Gebaeude) rot wie verlangt" : "FEHLER: Gegenprobe Nichts steckt bleibt gruen");
        }
        if (_ohneBruecke)
        {
            Zeile(s.Sieg ? "FEHLER: Gegenprobe ohne Bruecke: trotzdem Sieg" : "PROBE Gegenprobe ohne Bruecke: kein Sieg, wie verlangt");
        }
        else if (_ohneLeuchtfeuer)
        {
            // Weisung AE-33 Antwort 1a: so, wie das Spiel ist: ohne Leuchtfeuer kein Sieg, das Lager faellt spaetestens in Nacht 3
            Zeile(!s.Sieg && s.Niederlage && s.Nacht <= 3 ? $"PROBE Gegenprobe ohne Leuchtfeuer: kein Sieg, Lager faellt in Nacht {s.Nacht}, wie verlangt" : $"FEHLER: Gegenprobe ohne Leuchtfeuer: Sieg {s.Sieg}, Niederlage {s.Niederlage}, Nacht {s.Nacht} (verlangt: kein Sieg, Lager faellt spaetestens in Nacht 3)");
        }
        else if (s.Sieg)
        {
            Zeile($"PROBE Durchlauf gruen: Bestwert B = {s.Zeit:0.0} s");
            // werte.json mit dem Bestwert: diese Datei kommt so ins Paket (arkade/arkade_aeterna_a/werte.json)
            _sim.W.Bestwert = Math.Round(s.Zeit, 1);
            using var f = FileAccess.Open($"{_aus}/werte.json", FileAccess.ModeFlags.Write);
            f?.StoreString(_sim.W.Text());
        }
        else
        {
            Zeile("FEHLER: Durchlauf ohne Sieg");
        }
        Zeile($"PROBE Ende: {_fehler} Fehler");
        GetTree().Quit(_fehler == 0 ? 0 : 1);
    }
}
