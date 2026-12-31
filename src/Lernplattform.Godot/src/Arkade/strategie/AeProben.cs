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
    private AeAufrufwacht _wacht = null!;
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
        _wacht = new AeAufrufwacht(() => $"Tag {_sim.Tag} {(_sim.IstNacht ? "Nacht" : "Tag")}, {_sim.S.Leute.Count} Leute, {_sim.S.Wesen.Count} Wesen, {_sim.S.Gebaeude.Count} Gebaeude");
        AddChild(_wacht);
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
            // Weisung AE-33 Fund 6: Blick auf einen Punkt 3,5 m hinter der Tafel, so steht sie ganz unter der Anzeige oben (vorher Blick auf die Tafel aus 12 m, „Wählen“ halb verdeckt)
            await Aufnahme("M0_Starttafel_nah", AeKarte.Landestelle + new Vector3(6, 0, -5.5f), 15, 0, 30, frei: false);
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
        UferPruefen();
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
        // mehrere Halte im selben Schritt nacheinander (vorher ersetzte der zweite den ersten)
        var vorher = _naechsterHalt;
        _naechsterHalt = vorher is null ? f : async () =>
        {
            await vorher();
            await f();
        };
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

    private Person? _rueckrufHeld;

    /// <summary>Belege nach Weisung AE-33: Feldbuch offen, Rueckruf am Lagerfeuer, Riss und Golem bei Nacht (je ein Spielbild).</summary>
    private void Belege()
    {
        var s = _sim.S;
        // nur im Durchlauf mit Bildern (die Gegenproben spielen wie bisher, ohne Rueckruf)
        if (_ohneBilder || _ohneBruecke || _ohneLeuchtfeuer)
        {
            return;
        }
        // Rueckruf: faellt ein Forschender, ruft der Skript-Spieler ihn sofort zurueck (wie ein Mensch ueber den Knopf links)
        if (s.Leute.FirstOrDefault(p => AeSim.Held(p.Beruf) && p.Umgefallen && p.Rueckruf < 0) is { } gefallen && Einmal("rueckruf"))
        {
            var grund = _sim.Zurueckrufen(gefallen);
            Zeile(grund is null ? $"PROBE Rueckruf {AeSim.Name(gefallen.Beruf)} Tag {_sim.Tag} Zeit {s.Zeit:0}" : $"FEHLER: Rueckruf {AeSim.Name(gefallen.Beruf)} geht nicht: {grund}");
            _rueckrufHeld = gefallen;
        }
        // faellt bis nach dem Golem keiner von selbst, laesst die Probe den Techniker umfallen (nur fuer das Bild; der Professor geht weiter zum Obelisken)
        if (s.GolemBesiegt && !_erledigt.Contains("rueckruf") && Held(Beruf.Techniker) is { } tech && Einmal("rueckruf_erzwungen"))
        {
            Zeile("PROBE Rueckruf: kein Forschender ist von selbst umgefallen; die Probe setzt das Leben des Technikers auf 0 (nur fuer den Beleg)");
            tech.Leben = 0;
        }
        if (_rueckrufHeld is { Rueckruf: >= 0 } h && h.Rueckruf < _sim.W.RueckrufSekunden * 0.5f && Einmal("rueckruf_bild"))
        {
            // die Meldung beim Umfallen steht nur 3,5 s; fuer die Kontrast-Pruefung bei Tag wird sie zur Aufnahme noch einmal gezeigt
            Halten(() => Aufnahme("Rueckruf_am_Lagerfeuer", AeKarte.Lager + new Vector3(0, 0, -6), 24, 0, 50, mess: true, meldung: "Ein Forschender ist umgefallen: am Lagerfeuer zurückrufen"));
        }
        if (_rueckrufHeld is { Umgefallen: false } && Einmal("rueckruf_zurueck"))
        {
            Halten(() => Aufnahme("Rueckruf_zurueck", AeKarte.Lager + new Vector3(0, 0, -6), 20, 0, 46, mess: true));
        }
        if (_sim.Tag == 2 && !_sim.IstNacht && _sim.ImZyklus > 280 && s.BrueckePlan && Einmal("feldbuch"))
        {
            Halten(async () =>
            {
                var o = _spiel.Oberflaeche;
                o.FeldbuchZeigen();
                await Aufnahme("Feldbuch_offen", AeKarte.Lager + new Vector3(0, 0, -10), 36, 0, 52, frei: false);
                o.FeldbuchZeigen();
            });
        }
        // Nacht 1: beide Risse sind noch offen (nach einer bewachten Nacht sind sie versiegelt), der Golem steht am Pass
        if (_sim.IstNacht && s.Nacht == 1 && _sim.ImZyklus - _sim.W.TagSekunden > 75 && Einmal("riss_nacht"))
        {
            Halten(() => Aufnahme("Nacht1_Riss_Ost", AeKarte.RissOst + new Vector3(-4, 0, 3), 24, 300, 48, mess: true));
        }
        if (_sim.IstNacht && s.Nacht == 1 && _sim.ImZyklus - _sim.W.TagSekunden > 80 && s.Wesen.Find(w => w.Art == WesenArt.Golem) is { } golem && Einmal("golem_nacht"))
        {
            Halten(() => Aufnahme("Nacht1_Golem_am_Pass", golem.Pos + new Vector3(0, 0, 3), 22, 0, 46, mess: true));
        }
    }

    private void Spieler()
    {
        var s = _sim.S;
        Belege();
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
            // Nahbild der Stelle aus Weisung AE-44 Fund 2 (unteres Ufer rechts in Bild 4/6, dort lagen die Schattenstufen auf dem Wasser)
            Halten(() => Aufnahme("Nah_Ufer", new Vector3(16, 0, AeKarte.Fluss(16) + 2.5f), 14, 25, 45));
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
            // mit der Meldung vom Einbruch der Nacht: Kontrast-Pruefung des Meldetexts auch auf dem Nachtboden (Weisung AE-44 Fund 1)
            Halten(() => Aufnahme("Nacht1_Lager", AeKarte.Lager + new Vector3(4, 0, -4), 34, 20, 52, mess: true, meldung: "Die Nacht bricht an. Bleibt im Licht!"));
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
        foreach (var g in s.Gebaeude.Where(g => g.Art != GebArt.Bruecke))
        {
            foreach (var q in s.Quellen.Where(q => q.Art == QuelleArt.Busch && AeSim.Flach(q.Pos, g.Pos) < _sim.W.Gebaeude[g.Art].Radius))
            {
                funde.Add($"Busch#{q.Id} steht in {g.Art}#{g.Id}");
            }
        }
        var dinge = s.Leute.Where(p => !p.Umgefallen).Select(p => ($"{p.Beruf}#{p.Id} ({p.Tun}, Weg {p.WegNr}/{p.Weg.Length}, Pos {p.Pos.X:0.0},{p.Pos.Z:0.0})", p.Pos, false))
            .Concat(s.Wesen.Select(w => ($"{w.Art}#{w.Id}", w.Pos, _sim.W.Wesen[w.Art].Fliegt)));
        foreach (var (name, pos, fliegt) in dinge)
        {
            foreach (var g in s.Gebaeude)
            {
                var (mitte, r) = _sim.Grundriss(g);
                if (_sim.Abstand(g, pos) < -0.1f && (!fliegt || pos.Y < g.Pos.Y + Mathf.Min(AeGrundriss.Bis, _sim.Umrisse[g.Art].Hoehe)))
                {
                    funde.Add($"{name} steckt in einem Teil von {g.Art}#{g.Id} ({-_sim.Abstand(g, pos):0.00} m tief)");
                }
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
            if (fliegt && pos.Y < AeKarte.WasserHoehe - 0.01f)
            {
                funde.Add($"{name} fliegt unter Wasser ({pos.Y:0.00} < {AeKarte.WasserHoehe:0.00})");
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
    private async Task Aufnahme(string name, Vector3 fokus, float abstand, float dreh, float neigung, bool mess = false, bool frei = true, string? meldung = null)
    {
        if (meldung is not null)
        {
            _spiel.MeldenFuerProbe(meldung);
        }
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
        // Meldung im Bild gleich merken: sie steht nur 3,5 s, die Pruefungen danach brauchen laenger (sonst fiel sie aus der Kontrast-Pruefung)
        var meldungImBild = _spiel.Oberflaeche.MeldungRahmen;
        TexteSammeln(_spiel.Oberflaeche);
        if (frei)
        {
            await FreiPruefen(name);
        }
        if (_sim.Dunkel > 0.9f)
        {
            await LichtPruefen(name, img);
        }
        if (_sim.Dunkel < 0.1f)
        {
            await WasserPruefen(name, img);
        }
        if (meldungImBild is { } mr)
        {
            await KontrastPruefen(name, img, mr);
        }
        var s = _sim.S;
        var lage = $"Tag {_sim.Tag} {(_sim.IstNacht ? "Nacht" : "Tag")}, Leute {s.Leute.Count(p => !p.Umgefallen)}, Wesen {s.Wesen.Count}, Leuchtfeuer {s.Gebaeude.Count(g => g.Art == GebArt.Leuchtfeuer && g.Fertig)}, Gebaeude {s.Gebaeude.Count}";
        if (mess)
        {
            var d = werte.Max(w => w.D);
            var a = werte.Max(w => w.A + w.S);
            Zeile($"MESS {name} Stufe {_stufe}: {lage}; Dreiecke max {d}, Aufrufe mit Schatten max {a} (sichtbar {werte.Max(w => w.A)} + Schatten {werte.Max(w => w.S)}), Godot gesamt {werte.Max(w => w.G)}; einzeln D {string.Join(" ", werte.Select(w => w.D))} | A {string.Join(" ", werte.Select(w => w.A + w.S))}");
            if (d > 125000 || a > 32)
            {
                Zeile($"FEHLER: {name} Stufe {_stufe}: Dreiecke {d} (Grenze 125 000), Aufrufe {a} (Grenze 32)");
            }
        }
        else
        {
            Zeile($"PROBE Bild {name}: {lage}");
        }
    }

    // ---------------- Uferlinie (Weisung AE-33 Fund 5)
    /// <summary>
    /// Die Wasserflaeche endet an der glatten Kurve |z - Fluss(x)| = <see cref="AeBild.Ufer"/>. Glatt ist die Kante nur, wenn das Gelaendenetz
    /// dort ueberall unter dem Wasser liegt (sonst schneidet es die Flaeche und zeichnet wieder seine Treppe). Geprueft alle 0,1 m auf beiden
    /// Ufern von x = -48 bis 48 (dahinter steigt der Kartenrand an). Gegenprobe: die alte Kante (4,4 m) muss das Gelaende schneiden.
    /// </summary>
    private void UferPruefen()
    {
        var stellen = 0;
        var orte = new List<string>();
        int Schnitte(float abstand)
        {
            var n = 0;
            stellen = 0;
            orte.Clear();
            for (var x = -48f; x <= 48f; x += 0.1f)
            {
                foreach (var seite in new[] { -1f, 1f })
                {
                    stellen++;
                    if (_sim.Karte.Boden(x, AeKarte.Fluss(x) + (seite * abstand)) > AeKarte.WasserHoehe - 0.02f)
                    {
                        n++;
                        orte.Add($"x {x:0.0} {(seite < 0 ? "Nord" : "Sued")}");
                    }
                }
            }
            return n;
        }
        var neu = Schnitte(AeBild.Ufer);
        var neuOrte = string.Join(", ", orte.Take(12));
        var alt = Schnitte(4.4f);
        // groesste Kante ohne Schnitt (nur zur Auskunft)
        var frei = 3f;
        while (frei < 4.4f && Schnitte(frei + 0.05f) == 0)
        {
            frei += 0.05f;
        }
        Zeile($"PROBE Uferlinie: groesste glatte Kante ohne Schnitt {frei:0.00} m (gewaehlt {AeBild.Ufer} m)");
        Zeile(neu == 0 ? $"PROBE Uferlinie: Wasserkante {AeBild.Ufer} m liegt an allen {stellen} Stellen ueber dem Gelaende (glatte Kurve) gruen" : $"FEHLER: Uferlinie: an {neu} Stellen schneidet das Gelaende die Wasserkante: {neuOrte}");
        Zeile(alt > 0 ? $"PROBE Gegenprobe Uferlinie (alte Kante 4,4 m): Gelaende schneidet an {alt} Stellen, rot wie verlangt" : "FEHLER: Gegenprobe Uferlinie bleibt gruen");
    }

    // ---------------- Umlaute (Weisung AE-33 Fund 4)
    private readonly HashSet<string> _texte = [];

    private void TexteSammeln(Node n)
    {
        switch (n)
        {
            case Label l when l.Text.Length > 0:
                _texte.Add(l.Text);
                break;
            case Button b when b.Text.Length > 0:
                _texte.Add(b.Text);
                break;
        }
        foreach (var c in n.GetChildren())
        {
            TexteSammeln(c);
        }
    }

    // ae/oe/ue, die echte Buchstabenfolgen sind (Feuer, neue, Mauer, Quelle, aktuell ...), und Woerter mit ss statt ß
    private static readonly System.Text.RegularExpressions.Regex Erlaubt = new("(eue|aue|äue|que|uell)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    private static readonly System.Text.RegularExpressions.Regex Ersatz = new("(ae|oe|ue)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    private static readonly System.Text.RegularExpressions.Regex Eszett = new("(gross|schliess|heiss|reiss|fuss|weiss|aussen|strasse|spass|stoss|fliess|giess|gemaess|massen)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    public static List<string> UmlautFunde(IEnumerable<string> texte)
    {
        var funde = new List<string>();
        foreach (var t in texte)
        {
            foreach (System.Text.RegularExpressions.Match w in System.Text.RegularExpressions.Regex.Matches(t, @"\p{L}+"))
            {
                var wort = w.Value;
                var ersatz = Ersatz.Matches(wort).Any(m => !Erlaubt.IsMatch(wort));
                if (ersatz || Eszett.IsMatch(wort))
                {
                    funde.Add(wort);
                }
            }
        }
        return [.. funde.Distinct()];
    }

    // ---------------- Feldbuch ohne nackte Zahlen in Klammern (Weisung AE-44 Fund 4)
    private static readonly System.Text.RegularExpressions.Regex NackteZahl = new(@"\(\d+\)");

    /// <summary>Kein Feldbuch-Eintrag enthaelt eine Zahl in Klammern wie „(0)“. Gegenprobe: der alte Morgen-Eintrag muss rot sein.</summary>
    private void ZahlenPruefen()
    {
        var funde = _sim.S.Feldbuch.Where(t => NackteZahl.IsMatch(t)).Distinct().ToList();
        Zeile(funde.Count == 0 ? $"PROBE Feldbuch: {_sim.S.Feldbuch.Count} Eintraege ohne Zahl in Klammern gruen; Morgen-Eintraege: {string.Join(" | ", _sim.S.Feldbuch.Where(t => t.Contains("Morgen.")))}"
            : $"FEHLER: Feldbuch mit Zahl in Klammern: {string.Join(" | ", funde)}");
        Zeile(NackteZahl.IsMatch("Tag 2: Morgen. Die Wesen zerfallen im ersten Licht (0).") ? "PROBE Gegenprobe Feldbuch: alter Eintrag „... im ersten Licht (0).“ rot wie verlangt" : "FEHLER: Gegenprobe Feldbuch bleibt gruen");
    }

    private void UmlautePruefen()
    {
        var s = _sim.S;
        var alle = new List<string>(_texte);
        alle.AddRange(_spiel.Oberflaeche.Gemeldet);
        alle.AddRange(s.Feldbuch);
        alle.Add(AeTexte.Balkenbruecke);
        alle.Add(AeOberflaeche.Uebersicht(true));
        alle.Add(AeOberflaeche.Uebersicht(false));
        foreach (var touch in new[] { true, false })
        {
            alle.AddRange(Aeterna.StartZeilen(touch).SelectMany(z => new[] { z.Text, z.Klein }));
        }
        alle.AddRange(Enum.GetValues<GebArt>().Select(AeOberflaeche.GebName));
        alle.AddRange(Enum.GetValues<WesenArt>().SelectMany(a => new[] { AeOberflaeche.WesenName(a), AeOberflaeche.WesenInfo(a, true), AeOberflaeche.WesenInfo(a, false) }));
        alle.AddRange(Enum.GetValues<Beruf>().Select(AeSim.Name));
        // jedes Zeichen der Starttafel auf jedem Geraet: nie eine Kennung aus dem Programm (Fund 28.12.: am Tablet stand „arkade_laterne“)
        List<string> Kennungen() => [.. Enum.GetValues<ArkadeGeraet.Art>().SelectMany(g => Aeterna.StartZeilen(g == ArkadeGeraet.Art.Finger).SelectMany(z => z.Aufgaben)
            .SelectMany(a => ArkadeEingabe.Zeichen(a, g))).Select(z => z.Text).Where(t => t.Contains('_') || t.Length == 0).Distinct()];
        var kennungen = Kennungen();
        Zeile(kennungen.Count == 0 ? "PROBE Starttafel: Tasten und Knoepfe auf allen Geraeten mit Namen gruen" : $"FEHLER: Starttafel zeigt Kennungen: {string.Join(", ", kennungen)}");
        var namen = ArkadeEingabe.FingerNamenJetzt;
        ArkadeEingabe.FingerNamen(new Dictionary<string, string>());
        var ohne = Kennungen();
        ArkadeEingabe.FingerNamen(namen);
        Zeile(ohne.Count > 0 ? $"PROBE Gegenprobe Starttafel: ohne Fingernamen rot ({string.Join(", ", ohne)}), wie verlangt" : "FEHLER: Gegenprobe Starttafel bleibt gruen");
        var funde = UmlautFunde(alle);
        Zeile(funde.Count == 0 ? $"PROBE Umlaute: {alle.Count} Spieltexte (Anzeigen, Knoepfe, Meldungen, Feldbuch, Starttafel, Ende, Namen) ohne ae/oe/ue/ss als Ersatz gruen"
            : $"FEHLER: Umlaute: Ersatz in {string.Join(", ", funde)}");
        var gegen = UmlautFunde(["Wählen", "Waehlen", "Holzfaeller", "Uebersicht", "fuer", "Schliessen", "Feuer", "Mauer", "aktuell"]);
        Zeile(gegen.SequenceEqual(["Waehlen", "Holzfaeller", "Uebersicht", "fuer", "Schliessen"]) ? "PROBE Gegenprobe Umlaute: Waehlen, Holzfaeller, Uebersicht, fuer, Schliessen rot, Wählen, Feuer, Mauer, aktuell gruen, wie verlangt"
            : $"FEHLER: Gegenprobe Umlaute findet {string.Join(", ", gegen)}");
    }

    // ---------------- Nichts Wichtiges unter einer Anzeige (Weisung AE-33 Fund 1)
    private int _freiBilder, _freiGegenRot, _leuteVerdeckt, _leuteGesehen;

    /// <summary>
    /// Wichtiges im Bild = die drei Forschenden, das Lager (Mitte und vier Ecken), der Drache und der Obelisk. Kein Punkt davon, der im Bild ist,
    /// darf unter einer Anzeige liegen (Tafel oben, unten, Forschende links, Meldung, Tafel am Wesen). Die uebrigen Leute werden gezaehlt und
    /// gemeldet. Gegenprobe: dasselbe Bild mit offenem Baumenue (Stand AEA-8) muss in mindestens einem Bild rot sein.
    /// </summary>
    private async Task FreiPruefen(string name)
    {
        var (funde, leute, verdeckt) = Verdeckt();
        _freiBilder++;
        _leuteGesehen += leute;
        _leuteVerdeckt += verdeckt;
        var o = _spiel.Oberflaeche;
        var offen = o.BauOffen;
        o.BauOffen = true;
        await Bilder(2);
        var (gegen, _, _) = Verdeckt();
        o.BauOffen = offen;
        await Bilder(2);
        if (gegen.Count > funde.Count)
        {
            _freiGegenRot++;
        }
        Zeile(funde.Count == 0
            ? $"PROBE Frei {name}: nichts Wichtiges unter einer Anzeige; uebrige Leute {verdeckt} von {leute} unter einer Anzeige; mit offenem Baumenue verdeckt: {(gegen.Count == 0 ? "nichts" : string.Join(", ", gegen))}"
            : $"FEHLER: Frei {name}: unter einer Anzeige: {string.Join(", ", funde)}");
    }

    private (List<string> Funde, int Leute, int Verdeckt) Verdeckt()
    {
        var kamera = _bild.Kamera;
        var groesse = GetViewport().GetVisibleRect().Size;
        var anzeigen = _spiel.Oberflaeche.Anzeigen().ToList();
        string? Unter(Vector3 p)
        {
            if (kamera.IsPositionBehind(p))
            {
                return null;
            }
            var q = kamera.UnprojectPosition(p);
            if (q.X < 0 || q.Y < 0 || q.X > groesse.X || q.Y > groesse.Y)
            {
                return null;
            }
            return anzeigen.FirstOrDefault(a => a.Rahmen.HasPoint(q)).Name;
        }
        var funde = new List<string>();
        int leute = 0, verdeckt = 0;
        foreach (var p in _sim.S.Leute.Where(p => !p.Umgefallen))
        {
            var unter = Unter(p.Pos + new Vector3(0, 1.0f, 0)) ?? Unter(p.Pos + new Vector3(0, 1.7f, 0));
            var imBild = !kamera.IsPositionBehind(p.Pos) && new Rect2(Vector2.Zero, groesse).HasPoint(kamera.UnprojectPosition(p.Pos + new Vector3(0, 1.0f, 0)));
            if (!imBild)
            {
                continue;
            }
            if (AeSim.Held(p.Beruf))
            {
                if (unter is not null)
                {
                    funde.Add($"{AeSim.Name(p.Beruf)} unter {unter}");
                }
            }
            else
            {
                leute++;
                verdeckt += unter is null ? 0 : 1;
            }
        }
        if (_sim.Lager is { } lager)
        {
            var (mitte, r) = _sim.Grundriss(lager);
            foreach (var d in new[] { Vector3.Zero, new Vector3(r * 0.7f, 0, 0), new Vector3(-r * 0.7f, 0, 0), new Vector3(0, 0, r * 0.7f), new Vector3(0, 0, -r * 0.7f) })
            {
                if (Unter(_sim.Karte.Auf(mitte + d) + new Vector3(0, 1.5f, 0)) is { } u)
                {
                    funde.Add($"Lager unter {u}");
                    break;
                }
            }
        }
        if (_bild.DrachePos is { } dr && Unter(dr + new Vector3(0, 2, 0)) is { } ud)
        {
            funde.Add($"Drache unter {ud}");
        }
        if (_sim.S.Sieg && Unter(_sim.Karte.Auf(AeKarte.Obelisk) + new Vector3(0, 3, 0)) is { } uo)
        {
            funde.Add($"Obelisk unter {uo}");
        }
        return (funde, leute, verdeckt);
    }

    // ---------------- Licht im Lichtkreis (Weisung AE-33 Fund 2)
    private int _lichtBilder, _lichtGegenRot;

    /// <summary>
    /// Keine Flaeche im Lichtkreis bleibt nachts schwarz: Jeder Bildpunkt eines Modells (Gebaeude, Baum, Mensch, Wesen) im Lichtkreis zeigt
    /// mindestens 25 % der Helligkeit seiner eigenen Farbe (Vergleichsbild: Farbe ohne Licht). Hoechstens 3 % der Bildpunkte duerfen darunter
    /// liegen (Kanten, Fugen). Gegenprobe: dasselbe Bild ohne die Fuellung im Kreis (Stand AEA-8) muss rot sein.
    /// </summary>
    private async Task LichtPruefen(string name, Image spiel)
    {
        _bild.LichtPruefung = 1;
        await Bilder(2);
        var maske = GetViewport().GetTexture().GetImage();
        _bild.LichtPruefung = 2;
        await Bilder(2);
        var farbe = GetViewport().GetTexture().GetImage();
        _bild.LichtPruefung = 0;
        var fuellung = _bild.Fuellung;
        _bild.Fuellung = 0;
        await Bilder(2);
        var alt = GetViewport().GetTexture().GetImage();
        _bild.Fuellung = fuellung;
        await Bilder(2);
        if (_ausfuehrlich)
        {
            maske.SavePng($"{_aus}/{name}_{_stufe}_lichtmaske.png");
            alt.SavePng($"{_aus}/{name}_{_stufe}_ohne_fuellung.png");
        }
        var (n, dunkel) = Dunkel(maske, farbe, spiel);
        var (_, dunkelAlt) = Dunkel(maske, farbe, alt);
        if (n == 0)
        {
            Zeile($"PROBE Licht im Kreis {name}: kein Modell im Lichtkreis zu sehen, nichts zu pruefen");
            return;
        }
        _lichtBilder++;
        var anteil = n == 0 ? 0 : (float)dunkel / n;
        var anteilAlt = n == 0 ? 0 : (float)dunkelAlt / n;
        if (anteilAlt > 0.03f)
        {
            _lichtGegenRot++;
        }
        Zeile(anteil <= 0.03f
            ? $"PROBE Licht im Kreis {name}: {n} Bildpunkte von Modellen im Lichtkreis, zu dunkel {anteil * 100:0.0} % (Grenze 3 %) gruen; ohne Fuellung {anteilAlt * 100:0.0} %"
            : $"FEHLER: Licht im Kreis {name}: {n} Bildpunkte, zu dunkel {anteil * 100:0.0} % (Grenze 3 %); ohne Fuellung {anteilAlt * 100:0.0} %");
    }

    private static (int N, int Dunkel) Dunkel(Image maske, Image farbe, Image bild)
    {
        static byte[] Daten(Image i)
        {
            var k = (Image)i.Duplicate();
            k.Convert(Image.Format.Rgb8);
            return k.GetData();
        }
        var m = Daten(maske);
        var f = Daten(farbe);
        var b = Daten(bild);
        int n = 0, d = 0;
        for (var i = 0; i + 2 < m.Length; i += 3)
        {
            // Modell im Kreis: kraeftig gruen in der Maske (eine Tafel der Oberflaeche darueber dunkelt es ab und faellt heraus)
            if (m[i + 1] < 150 || m[i] > 80 || m[i + 2] > 100)
            {
                continue;
            }
            var lf = (0.2126f * f[i]) + (0.7152f * f[i + 1]) + (0.0722f * f[i + 2]);
            if (lf < 10)
            {
                continue; // fast schwarze eigene Farbe: nicht zu beurteilen
            }
            n++;
            var lb = (0.2126f * b[i]) + (0.7152f * b[i + 1]) + (0.0722f * b[i + 2]);
            if (lb < 0.25f * lf)
            {
                d++;
            }
        }
        return (n, d);
    }

    // ---------------- Wasser ohne Schattenstufen (Weisung AE-44 Fund 2)
    private int _wasserBilder, _wasserGegenRot;

    /// <summary>
    /// Bei Tag keine harten Kanten auf dem Wasser: das Wasser selbst ist glatt (Farbverlauf, sanfte Wellen), Schattenstufen haben dagegen
    /// harte Raender. Gezaehlt werden Wasser-Bildpunkte (Maske, 3 Bildpunkte vom Rand der Wasserflaeche weg), deren Helligkeit sich zum
    /// Nachbarn rechts oder unten um mehr als 12 von 255 aendert; hoechstens 0,1 % duerfen es sein. Gegenprobe: dasselbe Bild mit dem
    /// alten Wasser, das Schatten annimmt (Stand AEA-8a), muss mit Schatten (mittel, hoch) in mindestens einem Bild darueber liegen.
    /// </summary>
    private async Task WasserPruefen(string name, Image spiel)
    {
        _bild.WasserPruefung = 1;
        await Bilder(2);
        var maske = GetViewport().GetTexture().GetImage();
        _bild.WasserPruefung = 2;
        await Bilder(2);
        var alt = GetViewport().GetTexture().GetImage();
        _bild.WasserPruefung = 0;
        await Bilder(2);
        var (n, kanten) = WasserKanten(maske, spiel);
        if (n < 2000)
        {
            return; // kaum Wasser im Bild
        }
        if (_ausfuehrlich)
        {
            maske.SavePng($"{_aus}/{name}_{_stufe}_wassermaske.png");
            alt.SavePng($"{_aus}/{name}_{_stufe}_wasser_mit_schatten.png");
        }
        var (_, kantenAlt) = WasserKanten(maske, alt);
        _wasserBilder++;
        var anteil = (float)kanten / n;
        var anteilAlt = (float)kantenAlt / n;
        if (anteilAlt > 0.001f)
        {
            _wasserGegenRot++;
        }
        Zeile(anteil <= 0.001f
            ? $"PROBE Wasser {name}: {n} Bildpunkte Wasser, harte Kanten {anteil * 100:0.000} % (Grenze 0,1 %) gruen; altes Wasser mit Schatten {anteilAlt * 100:0.000} %"
            : $"FEHLER: Wasser {name}: {n} Bildpunkte, harte Kanten {anteil * 100:0.000} % (Grenze 0,1 %); altes Wasser {anteilAlt * 100:0.000} %");
    }

    private static (int N, int Kanten) WasserKanten(Image maske, Image bild)
    {
        static byte[] Daten(Image i)
        {
            var k = (Image)i.Duplicate();
            k.Convert(Image.Format.Rgb8);
            return k.GetData();
        }
        var m = Daten(maske);
        var b = Daten(bild);
        var w = maske.GetWidth();
        var h = maske.GetHeight();
        // Wasser: kraeftig rot in der Maske (eine Tafel der Oberflaeche darueber dunkelt es ab und faellt heraus)
        var wasser = new bool[w * h];
        for (var i = 0; i < w * h; i++)
        {
            wasser[i] = m[i * 3] > 200 && m[(i * 3) + 1] < 60 && m[(i * 3) + 2] < 60;
        }
        float L(int i) => (0.2126f * b[i * 3]) + (0.7152f * b[(i * 3) + 1]) + (0.0722f * b[(i * 3) + 2]);
        bool Innen(int x, int y)
        {
            for (var dy = -3; dy <= 3; dy++)
            {
                for (var dx = -3; dx <= 3; dx++)
                {
                    var (xx, yy) = (x + dx, y + dy);
                    if (xx < 0 || yy < 0 || xx >= w || yy >= h || !wasser[(yy * w) + xx])
                    {
                        return false;
                    }
                }
            }
            return true;
        }
        int n = 0, k = 0;
        for (var y = 0; y < h - 1; y++)
        {
            for (var x = 0; x < w - 1; x++)
            {
                var i = (y * w) + x;
                if (!wasser[i] || !Innen(x, y))
                {
                    continue;
                }
                n++;
                var l = L(i);
                if (Math.Abs(l - L(i + 1)) > 12 || Math.Abs(l - L(i + w)) > 12)
                {
                    k++;
                }
            }
        }
        return (n, k);
    }

    // ---------------- Meldetext lesbar (Weisung AE-44 Fund 1)
    private int _kontrastBilder, _kontrastGegenRot;
    private float _kontrastMin = float.MaxValue;

    /// <summary>
    /// Jede Meldung ist auf Tag- und Nachtboden lesbar: Kontrast (WCAG, relative Leuchtdichte) zwischen der goldenen Schrift und dem Grund
    /// direkt um die Schrift (Streifen oben und unten in der Meldungsflaeche, wo nie Schrift steht) mindestens 4,5 : 1 (WCAG AA fuer Text).
    /// Gegenprobe: dasselbe Bild ohne die Platte (Stand AEA-8a, Schrift frei auf dem Boden) muss bei Tag rot sein.
    /// </summary>
    private async Task KontrastPruefen(string name, Image spiel, Rect2 r)
    {
        var o = _spiel.Oberflaeche;
        // die Meldung steht 3,5 s; die Pruefungen davor brauchen laenger: fuer das Vergleichsbild dieselbe Meldung noch einmal zeigen
        _spiel.MeldenFuerProbe(o.MeldungText);
        o.MeldungOhnePlatte = true;
        await Bilder(2);
        var alt = GetViewport().GetTexture().GetImage();
        o.MeldungOhnePlatte = false;
        await Bilder(2);
        if (_ausfuehrlich)
        {
            alt.SavePng($"{_aus}/{name}_{_stufe}_meldung_ohne_platte.png");
        }
        var (k, schrift, grund) = Kontrast(spiel, r);
        var (kAlt, _, grundAlt) = Kontrast(alt, r);
        if (schrift < 30)
        {
            Zeile($"FEHLER: Meldetext {name}: nur {schrift} Bildpunkte goldene Schrift in der Meldung gefunden");
            return;
        }
        _kontrastBilder++;
        _kontrastMin = Math.Min(_kontrastMin, k);
        if (kAlt < 4.5f)
        {
            _kontrastGegenRot++;
        }
        var lage = _sim.IstNacht ? "Nacht" : "Tag";
        Zeile(k >= 4.5f
            ? $"PROBE Meldetext {name} ({lage}): Kontrast Schrift zu Grund {k:0.0} : 1 (verlangt mindestens 4,5) gruen, Leuchtdichte Grund {grund:0.000}; ohne Platte {kAlt:0.0} : 1, Grund {grundAlt:0.000}"
            : $"FEHLER: Meldetext {name} ({lage}): Kontrast {k:0.0} : 1 (verlangt mindestens 4,5), Grund {grund:0.000}; ohne Platte {kAlt:0.0} : 1");
    }

    private static float Leucht(byte r, byte g, byte b)
    {
        static float Lin(byte c)
        {
            var v = c / 255f;
            return v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f);
        }
        return (0.2126f * Lin(r)) + (0.7152f * Lin(g)) + (0.0722f * Lin(b));
    }

    private static (float Kontrast, int Schrift, float Grund) Kontrast(Image bild, Rect2 r)
    {
        var k = (Image)bild.Duplicate();
        k.Convert(Image.Format.Rgb8);
        var d = k.GetData();
        var w = k.GetWidth();
        var h = k.GetHeight();
        var gold = AeOberflaeche.Gold;
        var (gr, gg, gb) = ((int)(gold.R * 255), (int)(gold.G * 255), (int)(gold.B * 255));
        int x0 = Math.Max(0, (int)r.Position.X), x1 = Math.Min(w - 1, (int)r.End.X), y0 = Math.Max(0, (int)r.Position.Y), y1 = Math.Min(h - 1, (int)r.End.Y);
        var schrift = new List<float>();
        var grund = new List<float>();
        for (var y = y0; y <= y1; y++)
        {
            // Streifen 3-6 Bildpunkte innerhalb des oberen und unteren Rands: dort steht nie Schrift (Innenabstand 8)
            var streifen = (y >= y0 + 3 && y <= y0 + 6) || (y <= y1 - 3 && y >= y1 - 6);
            for (var x = x0 + 8; x <= x1 - 8; x++)
            {
                var i = ((y * w) + x) * 3;
                var (pr, pg, pb) = (d[i], d[i + 1], d[i + 2]);
                if (streifen)
                {
                    grund.Add(Leucht(pr, pg, pb));
                }
                else if (Math.Abs(pr - gr) + Math.Abs(pg - gg) + Math.Abs(pb - gb) < 40)
                {
                    schrift.Add(Leucht(pr, pg, pb));
                }
            }
        }
        if (schrift.Count == 0 || grund.Count == 0)
        {
            return (0, schrift.Count, 0);
        }
        schrift.Sort();
        grund.Sort();
        var ls = schrift[schrift.Count / 2];
        // der hellste Teil des Grundes zaehlt (90 %-Wert): ein einzelner heller Fleck hinter der Schrift macht sie schon unleserlich
        var lg = grund[(int)(grund.Count * 0.9f)];
        var (hell, dunkel) = ls > lg ? (ls, lg) : (lg, ls);
        return ((hell + 0.05f) / (dunkel + 0.05f), schrift.Count, lg);
    }

    // ---------------- Drache ganz im Bild (Weisung AE-44 Fund 5)

    /// <summary>
    /// Blick fuer die Bilder nach dem Sieg: Drache und Obelisk zusammen. Von nah nach weit und reihum (ab 180 Grad) der erste Blick, in dem
    /// der Drache ganz im Bild ist (alle 8 Ecken seiner Huelle und die Mitte), nichts davon unter einer Anzeige oder hinter einer Baumkrone,
    /// und der Obelisk (Fuss und Spitze) auch im Bild ist.
    /// </summary>
    private (Vector3 Fokus, float Abstand, float Dreh) DracheBlick()
    {
        var st = _spiel.Steuerung;
        var mitte = (AeKarte.Obelisk + _bild.DracheLandeplatz) / 2;
        // mit grosser Tafel in der Mitte (Ende): Drache und Obelisk seitlich davon, dafuer den Blickpunkt zur Seite schieben
        foreach (var abstand in new[] { 30f, 34f, 38f, 44f, 50f })
        foreach (var seite in new[] { 0f, -8f, 8f, -12f, 12f, -16f, 16f })
        {
            for (var i = 0; i < 24; i++)
            {
                var dreh = (180 + (i * 15)) % 360;
                var rechts = new Vector3(Mathf.Cos(Mathf.DegToRad(dreh)), 0, -Mathf.Sin(Mathf.DegToRad(dreh)));
                var fokus = mitte + (rechts * seite);
                (st.Dreh, st.Neigung) = (dreh, 40);
                st.Schauen(fokus, abstand);
                // dazu nichts Wichtiges (Forschende, Lager) unter einer Anzeige, wie in jedem Spielbild (Pruefung Frei)
                if (DracheSicht(_bild.DracheEcken().ToList()).Count == 0 && Verdeckt().Funde.Count == 0)
                {
                    Zeile($"PROBE Drache: Landeplatz ({_bild.DracheLandeplatz.X:0.0}, {_bild.DracheLandeplatz.Z:0.0}), {AeBild.FreiRaum(_sim, _bild.DracheLandeplatz):0.0} m bis zur naechsten Baumkrone oder Hauswand; Blick {dreh} Grad aus {abstand} m, {seite} m zur Seite");
                    return (fokus, abstand, dreh);
                }
            }
        }
        Zeile("FEHLER: Drache: kein Blick gefunden, in dem Drache und Obelisk ganz zu sehen sind");
        return (mitte, 34, 200);
    }

    /// <summary>Was am Drachen nicht zu sehen ist (leer = ganz im Bild und frei), fuer die gegebenen Ecken und den aktuellen Blick.</summary>
    private List<string> DracheSicht(List<Vector3> ecken)
    {
        var kamera = _bild.Kamera;
        var groesse = GetViewport().GetVisibleRect().Size;
        var bild = new Rect2(new Vector2(4, 4), groesse - new Vector2(8, 8));
        var anzeigen = _spiel.Oberflaeche.Anzeigen().ToList();
        var mitte = ecken.Aggregate(Vector3.Zero, (a, b) => a + b) / ecken.Count;
        var punkte = ecken.Append(mitte).ToList();
        var funde = new List<string>();
        foreach (var p in punkte)
        {
            if (kamera.IsPositionBehind(p) || !bild.HasPoint(kamera.UnprojectPosition(p)))
            {
                funde.Add("ausserhalb");
            }
            else if (anzeigen.FirstOrDefault(a => a.Rahmen.HasPoint(kamera.UnprojectPosition(p))).Name is { } n)
            {
                funde.Add($"unter {n}");
            }
            else if (HinterBaum(kamera.GlobalPosition, p))
            {
                funde.Add("hinter Baum");
            }
            else if (HinterObelisk(kamera.GlobalPosition, p))
            {
                funde.Add("hinter dem Obelisken");
            }
        }
        var ob = _sim.Karte.Auf(AeKarte.Obelisk);
        foreach (var p in new[] { ob, ob + new Vector3(0, 7, 0) })
        {
            if (kamera.IsPositionBehind(p) || !bild.HasPoint(kamera.UnprojectPosition(p)))
            {
                funde.Add("Obelisk ausserhalb");
            }
        }
        return funde;
    }

    /// <summary>Liegt der Obelisk (Plattform Radius 3,2 m bis 1,6 m hoch, Kristall Radius 1,2 m bis 9 m hoch) zwischen Kamera und Punkt?</summary>
    private bool HinterObelisk(Vector3 von, Vector3 nach)
    {
        var o = _sim.Karte.Auf(AeKarte.Obelisk);
        for (var i = 1; i < 80; i++)
        {
            var p = von.Lerp(nach, i / 80f);
            var r = new Vector2(p.X - o.X, p.Z - o.Z).Length();
            var y = p.Y - o.Y;
            if ((r < 3.2f && y < 1.6f && y > -0.5f) || (r < 1.2f && y < 9f && y > -0.5f))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Liegt eine Baumkrone (Zylinder: Radius 1,35 x Groesse, Hoehe 1,1-3,6 x Groesse ueber dem Boden) zwischen Kamera und Punkt?</summary>
    private bool HinterBaum(Vector3 von, Vector3 nach)
    {
        var baeume = _sim.S.Quellen.Where(q => q.Art == QuelleArt.Baum && q.Menge > 0).ToList();
        for (var i = 1; i < 60; i++)
        {
            var p = von.Lerp(nach, i / 60f);
            foreach (var q in baeume)
            {
                var g = q.Groesse;
                if (new Vector2(p.X - q.Pos.X, p.Z - q.Pos.Z).Length() < 1.35f * g && p.Y > q.Pos.Y + (1.1f * g) && p.Y < q.Pos.Y + (3.6f * g))
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>
    /// Pruefung „Drache ganz im Bild“ im aktuellen Blick. Gegenprobe: alter Landeplatz (Obelisk + (-14, 0, -8), Drehung 2,6) mit altem
    /// Blick (Fokus Obelisk + (-4, 0, 2), 34 m, 200 Grad, Stand AEA-8a) muss rot sein.
    /// </summary>
    private void DracheGanzPruefen(string name, bool gegenprobe)
    {
        var funde = DracheSicht(_bild.DracheEcken().ToList());
        Zeile(funde.Count == 0 ? $"PROBE Drache ganz im Bild {name}: alle 8 Ecken und die Mitte im Bild, frei von Anzeigen und Baumkronen, Obelisk im Bild gruen"
            : $"FEHLER: Drache {name}: {string.Join(", ", funde.Distinct())}");
        if (!gegenprobe)
        {
            return;
        }
        var st = _spiel.Steuerung;
        var (d0, n0, f0, a0) = (st.Dreh, st.Neigung, st.Fokus, st.Abstand);
        (st.Dreh, st.Neigung) = (200, 40);
        st.Schauen(AeKarte.Obelisk + new Vector3(-4, 0, 2), 34);
        var altT = new Transform3D(new Basis(Vector3.Up, 2.6f).Scaled(Vector3.One * 1.6f), _sim.Karte.Auf(AeKarte.Obelisk + new Vector3(-14, 0, -8)));
        var alt = _bild.DracheEcken().Select(e => altT * (_bild.DracheTransform.AffineInverse() * e)).ToList();
        var gegen = DracheSicht(alt);
        (st.Dreh, st.Neigung) = (d0, n0);
        st.Schauen(f0, a0);
        Zeile(gegen.Count > 0 ? $"PROBE Gegenprobe Drache (alter Landeplatz und Blick, Stand AEA-8a): {string.Join(", ", gegen.Distinct())}, rot wie verlangt; Abstand alter Platz zur naechsten Baumkrone {AeBild.FreiRaum(_sim, AeKarte.Obelisk + new Vector3(-14, 0, -8)):0.0} m"
            : "FEHLER: Gegenprobe Drache bleibt gruen");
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
            await Bilder(2);
            var blick = DracheBlick();
            await Aufnahme("M5_Obelisk_erwacht", blick.Fokus, blick.Abstand, blick.Dreh, 40, mess: true);
            DracheGanzPruefen("M5_Obelisk_erwacht", gegenprobe: true);
        }
        // M6: Zeit je Spielschritt und Backzeiten
        var l = _schrittMs.OrderBy(x => x).ToList();
        if (l.Count > 0)
        {
            Zeile($"MESS M6 Schritt (0,1 s Spielzeit) Stufe {_stufe}: {l.Count} Schritte, Mittel {l.Average():0.000} ms, Median {l[l.Count / 2]:0.000} ms, 99 % {l[(int)(l.Count * 0.99)]:0.000} ms, laengster {_schrittMax:0.00} ms bei {_schrittMaxFiguren} Figuren; hoechstens {_maxLeute} Leute und {_maxWesen} Wesen gleichzeitig");
        }
        var b = _sim.Wege.BackZeiten;
        Zeile($"MESS M6 Wegnetz backen: {b.Count} mal, Mittel {(b.Count > 0 ? b.Average() : 0):0.0} ms, laengstes {(b.Count > 0 ? b.Max() : 0):0.0} ms; einzeln {string.Join(" ", b.Select(x => x.ToString("0.0", CultureInfo.InvariantCulture)))}");
        if (!_ohneBilder)
        {
            Zeile(_freiGegenRot > 0 ? $"PROBE Gegenprobe Frei (Baumenue immer offen, Stand AEA-8): rot in {_freiGegenRot} von {_freiBilder} Bildern, wie verlangt; uebrige Leute unter einer Anzeige insgesamt {_leuteVerdeckt} von {_leuteGesehen}"
                : $"FEHLER: Gegenprobe Frei bleibt in allen {_freiBilder} Bildern gruen");
            Zeile(_lichtBilder == 0 ? "FEHLER: Licht im Kreis: kein Nachtbild geprueft"
                : _lichtGegenRot > 0 ? $"PROBE Gegenprobe Licht im Kreis (ohne Fuellung, Stand AEA-8): rot in {_lichtGegenRot} von {_lichtBilder} Nachtbildern, wie verlangt"
                : $"FEHLER: Gegenprobe Licht im Kreis bleibt in allen {_lichtBilder} Nachtbildern gruen");
            Zeile(_wasserBilder == 0 ? "FEHLER: Wasser: kein Tagbild mit Wasser geprueft"
                : _stufe == "niedrig" ? $"PROBE Gegenprobe Wasser: Stufe niedrig ohne Schatten, altes Wasser rot in {_wasserGegenRot} von {_wasserBilder} Bildern (ohne Schatten gibt es keine Stufen, Gegenprobe gilt fuer mittel und hoch)"
                : _wasserGegenRot > 0 ? $"PROBE Gegenprobe Wasser (altes Wasser mit Schatten, Stand AEA-8a): rot in {_wasserGegenRot} von {_wasserBilder} Tagbildern, wie verlangt"
                : $"FEHLER: Gegenprobe Wasser bleibt in allen {_wasserBilder} Tagbildern gruen");
            Zeile(_kontrastBilder == 0 ? "FEHLER: Meldetext: kein Bild mit Meldung geprueft"
                : _kontrastGegenRot > 0 ? $"PROBE Gegenprobe Meldetext (ohne Platte, Stand AEA-8a): rot in {_kontrastGegenRot} von {_kontrastBilder} Bildern mit Meldung, wie verlangt; kleinster Kontrast mit Platte {_kontrastMin:0.0} : 1"
                : $"FEHLER: Gegenprobe Meldetext bleibt in allen {_kontrastBilder} Bildern gruen");
        }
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
        // Ende-Tafel wie im Spiel (ARK-39: Zeit, Bestzeit, Platz), dann alle Texte auf Umlaute pruefen
        if (s.Sieg || s.Niederlage)
        {
            // frische Liste wie beim ersten Spiel: 10 ausgedachte Plaetze, dazu dieser Lauf
            _spiel.BestenlisteFuerProbe = $"{_aus}/bestenliste.json";
            DirAccess.RemoveAbsolute(_spiel.BestenlisteFuerProbe);
            _spiel.EndeFuerProbe();
            await Bilder(3);
            if (!_ohneBilder)
            {
                if (s.Sieg)
                {
                    var blick = DracheBlick();
                    await Aufnahme("Ende_Tafel", blick.Fokus, blick.Abstand, blick.Dreh, 40, frei: false);
                    DracheGanzPruefen("Ende_Tafel", gegenprobe: false);
                }
                else
                {
                    await Aufnahme("Ende_Tafel_Niederlage", AeKarte.Obelisk + new Vector3(-4, 0, 2), 34, 200, 40, frei: false);
                }
            }
            TexteSammeln(_spiel.Oberflaeche);
        }
        UmlautePruefen();
        ZahlenPruefen();
        // die Grenzen gelten in der Stufe niedrig (Grundstellung); hoehere Stufen melden nur ihren Wert
        foreach (var (name, (gut, text)) in new[] { ("Aufrufe mit Oberflaeche", _wacht.Ergebnis()), ("Dreiecke", _wacht.ErgebnisDreiecke()) })
        {
            Zeile($"{(gut || _stufe != "niedrig" ? "PROBE" : "FEHLER:")} {name} in jedem Bild (Stufe {_stufe}) {(gut ? "gruen" : "ueber der Grenze")}: {text}");
        }
        Zeile($"PROBE Ende: {_fehler} Fehler");
        GodotEnde.Beenden(GetTree(), _fehler == 0 ? 0 : 1);
    }
}
