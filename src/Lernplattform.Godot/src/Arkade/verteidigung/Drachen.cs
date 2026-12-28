using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>Was gerade offen ist. <see cref="Spiel"/> = das Feld ist frei (auch in der Pause), alles andere sind Tafeln.</summary>
public enum DrSeite
{
    /// <summary>Die eine Tafel mit der Bedienung beim allerersten Start.</summary>
    Start,
    Karte,
    Spiel,
    Menue,
    Bedienung,
    Chronik,
    Listen,
    Ende,
}

/// <summary>
/// Arkade-Spiel „Die Drachen“ (Aeterna Teil B, Weisung AE-63): Obelisk-Verteidigung. Hier liegt der Ablauf und was jede Eingabe bewirkt; die Regeln
/// rechnet <see cref="DrSim"/>, das Bild machen <see cref="DrFeld"/> und <see cref="DrInsel"/>, Kamera und Eingabegeraete <see cref="DrSteuerung"/>,
/// Anzeige und Tafeln <see cref="DrAnzeige"/>. Maus, Controller und Finger enden alle in <see cref="Druck"/>, <see cref="Zurueck"/> und <see cref="Taste"/>.
/// </summary>
public partial class Drachen : ArkadeSpiel
{
    /// <summary>Laengeres Bild als das zaehlt nicht voll: nach einem Haenger springt das Spiel nicht vor.</summary>
    private const float LaengstesBild = 0.1f;

    /// <summary>So lange sieht man nach dem Ende noch auf das Feld, bevor die Endetafel kommt.</summary>
    private const float EndeNach = 1.6f;

    private readonly HashSet<string> _nutzung = [];
    private readonly HashSet<int> _gesehen = [];
    private readonly Stack<DrSeite> _davor = new();
    private DrAnzeige _tafeln = null!;
    private DrTon _ton = null!;
    private DrInsel? _insel;
    private DrBild? _bild;
    private DrGeraeusch _geraeusch = null!;
    private float _rest;
    private float _endeIn;
    private bool _gezaehlt;
    private bool _fertig;

    // ---------------- Zustand (die Anzeige liest ihn)
    public DrWerte Werte { get; private set; } = null!;
    public DrStand Stand { get; private set; } = null!;
    public DrMaler Anzeige { get; private set; } = null!;
    public DrSteuerung Steuerung { get; private set; } = null!;
    public DrSim? Sim { get; private set; }
    public DrFeld? Feld { get; private set; }
    public DrInsel? Insel => _insel;
    public ArkadeGeraet.Art Hand => Geraet.Jetzt;

    public DrSeite Seite { get; private set; }

    /// <summary>Angehalten, aber man darf bauen und sich umsehen.</summary>
    public bool Pause { get; private set; }

    /// <summary>Schritte je Schritt: 1 oder 2. Die Spielzeit laeuft mit, die Bestzeit aendert sich dadurch nicht.</summary>
    public int Tempo { get; private set; } = 1;

    /// <summary>Gewaehlter Sockel, -1 = keiner.</summary>
    public int Sockel { get; private set; } = -1;

    /// <summary>Turm, dessen Werte die Bautafel zeigt.</summary>
    public string Bauart { get; private set; } = "";

    public bool DracheGewaehlt { get; private set; }

    /// <summary>Der Drachenruf wartet auf sein Ziel.</summary>
    public bool Zielen { get; private set; }

    /// <summary>Wesen, dessen Werte unten stehen.</summary>
    public DrWesen? Betrachtet { get; private set; }

    public string Mission { get; private set; } = "";
    public string Kommandant { get; private set; } = "";
    public DrPunkt Punkt { get; private set; } = null!;

    /// <summary>Seite der Chronik oder der Bestenlisten.</summary>
    public int Blatt { get; private set; }

    public (ArkadeErgebnis Mission, ArkadeErgebnis? Durchlauf)? Ergebnis { get; private set; }

    /// <summary>Kurze Meldung oben und wie lange sie noch steht.</summary>
    public (string Text, float Noch) Meldung { get; private set; } = ("", 0);

    /// <summary>Vor so vielen Sekunden wurde der Obelisk getroffen.</summary>
    public float SeitTreffer { get; private set; } = 99;

    public bool FeldFrei => Seite == DrSeite.Spiel && Sim is not null;

    /// <summary>Man fliegt den Drachen gerade selbst.</summary>
    public bool Fliegt => FeldFrei && Steuerung.Direkt && !Pause;

    /// <summary>Was schon benutzt wurde, je Geraet (Proben: keine Zeile der Tabelle AEB-23 darf fehlen).</summary>
    public IReadOnlyCollection<string> Nutzung => _nutzung;

    /// <summary>Gegenprobe der Knopfprobe: diese Kennungen bleiben ohne Wirkung, wie ein vergessener Fall.</summary>
    public Func<string, bool>? TaubFuerProbe { get; set; }

    public DrTon Ton => _ton;

    /// <summary>Verlorenes Fenster haelt an (Proben ohne echtes Fenster schalten es aus).</summary>
    public bool FokusHaelt { get; set; } = true;

    public string[] Wesenarten => [.. Werte.Wesen.Keys];

    // ---------------- Start und Ende
    protected override void Beginnen()
    {
        if (OS.GetCmdlineUserArgs().Contains("--regelprobe"))
        {
            GetTree().Quit(Regelprobe() ? 0 : 1);
            return;
        }
        Werte = DrWerte.Lesen(DrBild.Text("werte.json"));
        if (Angabe("--mission") is { } bild)
        {
            Pruefbild(Werte, bild);
            return;
        }
        ArkadeEingabe.Einrichten(Kontext.Tasten);
        Belegen();
        Stand = new DrStand(Kontext, Werte);
        AddChild(_ton = new DrTon(Kontext.Ton));
        AddChild(Steuerung = new DrSteuerung(this, Geraet));
        AddChild(Anzeige = new DrMaler());
        AddChild(_tafeln = new DrAnzeige(this));
        _geraeusch = new DrGeraeusch(_ton);
        Seite = Stand.BedienungGesehen ? DrSeite.Karte : DrSeite.Start;
        ZurKarte();
        if (Angabe("--spielprobe") is { } probe)
        {
            AddChild(new DrSpielprobe(this, probe, OS.GetCmdlineUserArgs().Contains("--gegenprobe")));
        }
    }

    /// <summary>Tasten und Knoepfe dieses Spiels nach der Tabelle AEB-23.</summary>
    private static void Belegen()
    {
        ArkadeEingabe.Taste(ArkadeBelegung.Pause, "Space");
        ArkadeEingabe.Taste(ArkadeBelegung.Handeln, "");
        ArkadeEingabe.Taste(ArkadeBelegung.Waffe, "");
        ArkadeEingabe.Taste(ArkadeBelegung.Kraft3, "");
        ArkadeEingabe.Knopf(ArkadeBelegung.Kraft1, "X");
        ArkadeEingabe.Knopf(ArkadeBelegung.Kraft2, "RS");
        ArkadeEingabe.Knopf(ArkadeBelegung.Kraft3, "LB");
        ArkadeEingabe.MausTaste(ArkadeBelegung.Schiessen, MouseButton.Left);
    }

    public override void _ExitTree()
    {
        if (Stand is null)
        {
            return;
        }
        Abbrechen();
        Stand.Schreiben();
        ArkadeEingabe.Aufraeumen();
    }

    public override void _Notification(int was)
    {
        if (was == NotificationApplicationFocusOut && FokusHaelt && FeldFrei && !Sim!.Vorbei)
        {
            Pause = true;
        }
    }

    private void AufraeumenFeld()
    {
        foreach (var n in new Node?[] { Feld, _bild, _insel })
        {
            if (n is not null)
            {
                RemoveChild(n);
                n.QueueFree();
            }
        }
        (Feld, _bild, _insel, Sim) = (null, null, null, null);
        Meldung = ("", 0);   // eine Meldung gehoert zu ihrem Feld; auf der Missionskarte liefe sie in die Tafel rechts
        Anzeige.Knoepfe.Clear();   // die der alten Seite duerfen bis zum naechsten Malen keinen Druck mehr nehmen
    }

    /// <summary>Zurueck auf die Missionskarte; gewaehlt ist die naechste offene Mission.</summary>
    private void ZurKarte()
    {
        Abbrechen();
        AufraeumenFeld();
        AddChild(_insel = new DrInsel(Werte, Kontext.Grafik));
        Steuerung.Karte();
        var ziel = Stand.Reihe.FirstOrDefault(m => Stand.Frei(m) && Stand.Sterne(m) == 0) ?? Mission;
        PunktWaehlen(_insel.Punkte.FirstOrDefault(p => p.Mission == ziel) ?? _insel.Punkte.First(p => p.Mission == Stand.Reihe[0]));
        _davor.Clear();
        Seite = Seite == DrSeite.Start ? DrSeite.Start : DrSeite.Karte;
    }

    private void PunktWaehlen(DrPunkt p)
    {
        Punkt = p;
        if (p.Mission.Length > 0)
        {
            var wahl = Werte.Missionen[p.Mission].Drachen;
            Kommandant = wahl.Contains(Stand.Drache) ? Stand.Drache : wahl[0];
        }
    }

    public void Starten(string mission, string drache)
    {
        Abbrechen();
        AufraeumenFeld();
        (Mission, Kommandant) = (mission, drache);
        AddChild(_bild = new DrBild(Werte.Missionen[mission].Karte, Kontext.Grafik));
        Sim = new DrSim(Werte, _bild.Karte, mission, drache);
        AddChild(Feld = new DrFeld(_bild, Sim, drache, Kontext.Grafik));
        (Pause, Tempo, _rest, _endeIn, _gezaehlt, Ergebnis) = (false, 1, 0, EndeNach, false, null);
        _gesehen.Clear();
        Loslassen();
        _davor.Clear();
        Seite = DrSeite.Spiel;
        Stand.Anfangen(mission);
        Steuerung.Anfangen();
        SanftAnfangen();
        Kontext.Protokoll?.Invoke($"Mission {mission} mit {drache}");
    }

    /// <summary>Die Mission endet, ohne geschafft zu sein: ihre Zeit zaehlt mit (ARK-39).</summary>
    private void Abbrechen()
    {
        if (Sim is not null && !_gezaehlt)
        {
            _gezaehlt = true;
            Stand.Versuch(Mission, Sim.Zeit);
        }
    }

    private void Schluss()
    {
        _gezaehlt = true;
        if (Sim!.Phase == DrPhase.Sieg)
        {
            Ergebnis = Stand.Geschafft(Mission, Sim.Sterne, Sim.Zeit);
            if (Stand.Reihe.All(m => Stand.Sterne(m) > 0))
            {
                Erfolg("arkade_aeterna_b_geschafft");
            }
        }
        else
        {
            Stand.Versuch(Mission, Sim.Zeit);
        }
        Steuerung.Umschalten(false);
        Loslassen();
        (Seite, Pause) = (DrSeite.Ende, false);
        Kontext.Protokoll?.Invoke($"{Mission} {Sim.Phase}, {Sim.Sterne} Sterne, {Sim.Zeit:0.0} s");
    }

    // ---------------- je Bild
    public override void _Process(double delta)
    {
        if (_kamera is not null)
        {
            Laufen(_angehalten ? 0 : (float)delta);
            return;
        }
        if (Stand is null || _fertig)
        {
            return;
        }
        var echt = Math.Min((float)delta, LaengstesBild);
        Meldung = (Meldung.Text, Math.Max(0, Meldung.Noch - echt));
        SeitTreffer += echt;
        Steuerung.Laufen(echt);
        if (Sim is not null && Feld is not null)
        {
            var dauer = FeldFrei && !Pause ? echt * Tempo : 0;
            for (_rest += dauer; _rest >= Sim.SchrittDauer; _rest -= Sim.SchrittDauer)
            {
                Sim.Schritt();
                Vorfaelle();
            }
            Vorfaelle();   // Bauen geht auch in der Pause
            Feld.Zeigen(_rest / Sim.SchrittDauer, dauer, -Steuerung.Kamera.GlobalBasis.Z);
            Betrachten();
            _bild!.Ringe(Ringe());
            if (FeldFrei && Sim.Vorbei && (_endeIn -= echt) <= 0)
            {
                Schluss();
            }
        }
        if (_insel is not null)
        {
            Steuerung.KarteEinpassen();
        }
        _insel?.Zeigen(Stand, Punkt, Kommandant, echt);
        _tafeln.Malen();
    }

    private void Vorfaelle()
    {
        foreach (var e in Sim!.Ereignisse)
        {
            Feld!.Vorfall(e);
            _geraeusch.Vorfall(e);
            switch (e.Was)
            {
                case DrVorfall.WelleBeginnt:
                    Melden(Sim.Welle == Sim.Mission.Wellen ? "Letzte Welle" : $"Welle {Sim.Welle}");
                    break;
                case DrVorfall.AmObelisken:
                    SeitTreffer = 0;
                    break;
            }
        }
        Sim.Ereignisse.Clear();
        foreach (var w in Sim.Wesen)
        {
            if (w.Sichtbar && _gesehen.Add(w.Nr) && Stand.Begegnen(w.Art))
            {
                Melden($"{Werte.Chronik.Hinweis}: {w.Daten.Name}");
                _ton.Spielen("chronik");
            }
        }
    }

    public void Melden(string text) => Meldung = (text, 2.6f);

    /// <summary>Wesen unter dem Zeiger; mit dem Finger bleibt das angetippte stehen, bis es weg ist.</summary>
    private void Betrachten()
    {
        if (Steuerung.ZeigerOrt is { } z && Hand != ArkadeGeraet.Art.Finger)
        {
            Betrachtet = FeldFrei && Anzeige.KnopfBei(z) is null ? Steuerung.Unter(z).Wesen : null;
            if (Betrachtet is not null)
            {
                Merken("Wesen ansehen");
            }
        }
        if (Betrachtet is { Da: false } or { Sichtbar: false } || Fliegt)
        {
            Betrachtet = null;
        }
    }

    // ---------------- Ringe am Boden
    private List<(Vector2 Ort, float Radius, bool Flaeche, Color Farbe)> Ringe()
    {
        List<(Vector2, float, bool, Color)> r = [];
        if (!FeldFrei || Sim is not { } s)
        {
            return r;
        }
        var ruf = s.Drache.Faehigkeit;
        if (Zielen)
        {
            r.Add((s.DracheOrt, ruf.Weite, false, new Color(0.5f, 0.8f, 1, 0.55f)));
            if (Steuerung.ZeigerOrt is { } z && Steuerung.Boden(z) is { } b)
            {
                r.Add((RufZiel(new Vector2(b.X, b.Z)), ruf.Radius, true, DrAnzeige.Elementfarbe(s.Drache.Element) with { A = 0.9f }));
            }
        }
        else if (Fliegt)
        {
            r.Add((Steuerung.Gezielt(), 0.7f, true, DrAnzeige.Elementfarbe(s.Drache.Element) with { A = 0.7f }));
        }
        else if (DracheGewaehlt)
        {
            r.Add((s.DracheOrt, s.Drache.Reichweite, false, new Color(0.5f, 0.8f, 1, 0.6f)));
            if (s.DracheOrt.DistanceTo(s.DracheZiel) > 0.3f)
            {
                r.Add((s.DracheZiel, 0.9f, true, new Color(0.5f, 0.8f, 1, 0.8f)));
            }
        }
        if (Sockel >= 0)
        {
            var ort = s.Karte.Sockel[Sockel];
            r.Add((ort, 1.6f, false, new Color(1, 0.85f, 0.4f, 0.9f)));
            var weite = s.Tuerme[Sockel] is { } t ? t.Reichweite : Bauart.Length > 0 ? Werte.Tuerme[Bauart].Stufen[0].Reichweite : 0;
            if (weite > 0)
            {
                r.Add((ort, weite, false, new Color(1, 0.95f, 0.75f, 0.6f)));
            }
        }
        return r;
    }

    private Vector2 RufZiel(Vector2 p) => Sim!.DracheOrt + (p - Sim.DracheOrt).LimitLength(Sim.Drache.Faehigkeit.Weite - 0.01f);

    // ---------------- Eingaben
    /// <summary>Hier wurde geklickt, A gedrueckt oder getippt (Bildpunkte).</summary>
    public void Druck(Vector2 ort)
    {
        if (Anzeige.KnopfBei(ort) is { } k)
        {
            if (!k.Aktiv)
            {
                Nein(Warum(k.Id));
            }
            else if (k.Id.Length > 0)
            {
                Ausloesen(k.Id);
            }
            return;
        }
        if (!FeldFrei)
        {
            // neben die Tafel: zurueck, wo es etwas gibt
            if (Seite is DrSeite.Menue or DrSeite.Bedienung or DrSeite.Chronik or DrSeite.Listen)
            {
                Zurueck();
            }
            return;
        }
        if (Steuerung.Direkt || Sim!.Vorbei)
        {
            return;
        }
        var t = Steuerung.Unter(ort);
        if (Zielen)
        {
            Rufen(t.Boden);
        }
        else if (t.Drache)
        {
            DracheWaehlen(!DracheGewaehlt);
        }
        else if (t.Sockel >= 0 && t.Sockel != Sockel)
        {
            SockelWaehlen(t.Sockel);
        }
        else
        {
            Betrachtet = t.Wesen;
            if (t.Wesen is not null)
            {
                Merken("Wesen ansehen");
            }
            if (DracheGewaehlt)
            {
                Sim.Schicken(t.Boden);
                _ton.Spielen("knopf");
                Merken("Drachen schicken");
            }
            else if (Sockel >= 0)
            {
                Merken("Abbrechen");
            }
            SockelWaehlen(-1);
        }
    }

    /// <summary>Rechtsklick, Esc oder B: nimmt immer nur das Letzte zurueck. <paramref name="menue"/> = ist nichts mehr offen, kommt das Menue.</summary>
    public void Zurueck(bool menue = true)
    {
        Merken("Abbrechen");
        switch (Seite)
        {
            case DrSeite.Start:
                Ausloesen("los");
                return;
            case DrSeite.Menue:
                Ausloesen("weiter");
                return;
            case DrSeite.Bedienung or DrSeite.Chronik or DrSeite.Listen:
                Ausloesen("schliessen");
                return;
            case DrSeite.Ende:
                Ausloesen("karte");
                return;
            case DrSeite.Karte:
                return;
        }
        if (Zielen)
        {
            Zielen = false;
        }
        else if (Sockel >= 0)
        {
            SockelWaehlen(-1);
        }
        else if (DracheGewaehlt)
        {
            DracheWaehlen(false);
        }
        else if (Steuerung.Direkt)
        {
            Ausloesen("direkt");
        }
        else if (menue)
        {
            Ausloesen("menue");
        }
    }

    /// <summary>Eine Taste, die einen Knopf der Anzeige ersetzt. Gilt nur im Spiel.</summary>
    public void Taste(string id)
    {
        if (Seite == DrSeite.Menue && id == "pause")
        {
            Ausloesen("weiter");
        }
        else if (FeldFrei)
        {
            Ausloesen(id);
        }
    }

    /// <summary>1 bis 5 baut den Turm sofort auf den gewaehlten Sockel.</summary>
    public void TurmTaste(int nr)
    {
        if (FeldFrei && !Steuerung.Direkt && Sockel >= 0 && Sim!.Tuerme[Sockel] is null && nr < Sim.Mission.Tuerme.Length)
        {
            Bauen(Sim.Mission.Tuerme[nr]);
        }
    }

    /// <summary>Rad oder Wischen auf einer Tafel.</summary>
    public void Blaettern(int schritt)
    {
        var anzahl = Seite == DrSeite.Chronik ? Wesenarten.Length : Seite == DrSeite.Listen ? Stand.Reihe.Count + 1 : 0;
        if (anzahl > 0)
        {
            Blatt = (Blatt + schritt + anzahl) % anzahl;
            _ton.Spielen("knopf");
            Merken("Blaettern");
        }
    }

    public void Merken(string was) => _nutzung.Add($"{Hand}: {was}");

    private void Nein(string grund)
    {
        _ton.Spielen("nein");
        if (grund.Length > 0)
        {
            Melden(grund);
        }
    }

    /// <summary>Warum ein grauer Knopf gerade nicht geht.</summary>
    private string Warum(string id) => id switch
    {
        "welle" => Sim!.Vorbei ? "" : Sim.Welle == Sim.Mission.Wellen ? "Das war die letzte Welle" : "Die Welle läuft noch ein",
        "ruf" => Sim!.Phase == DrPhase.Bauzeit ? "Erst eine Welle rufen" : Sim.FaehigkeitRest > 0 ? $"Drachenruf in {Mathf.CeilToInt(Sim.FaehigkeitRest)} s" : "",
        "ausbauen" => Sim!.AusbauPreis(Sockel) is null ? "Der Turm ist fertig ausgebaut" : "Zu wenig Kristalle",
        "bauen" => "Zu wenig Kristalle",
        "starten" => Punkt.Mission.Length == 0 ? "Diese Mission kommt später" : "Erst die Mission davor schaffen",
        _ when id.StartsWith("bau:", StringComparison.Ordinal) => "Zu wenig Kristalle",
        _ => "",
    };

    // ---------------- was ein Knopf bewirkt
    /// <summary>Alles, was es an Knoepfen gibt, geht hier durch: egal, ob Taste, Maus, Controller oder Finger.</summary>
    public void Ausloesen(string id)
    {
        var (was, wert) = id.Split(':', 2) is [var a, var b] ? (a, b) : (id, "");
        if ((FeldFrei && Sim!.Vorbei && was != "menue") || TaubFuerProbe?.Invoke(id) == true)
        {
            return;
        }
        switch (was)
        {
            // im Spiel
            case "pause":
                Pause = !Pause;
                Knopfton("Pause");
                break;
            case "tempo":
                Tempo = 3 - Tempo;
                Knopfton("Tempo");
                break;
            case "welle":
                if (Sim!.WelleRufen())
                {
                    Pause = false;
                    Merken("Welle rufen");
                }
                else
                {
                    Nein(Warum(was));
                }
                break;
            case "drache":
                DracheWaehlen(!DracheGewaehlt);
                Steuerung.Schauen(Sim!.DracheOrt);
                break;
            case "ruf":
                RufDruecken();
                break;
            case "direkt":
                Loslassen();
                Steuerung.Umschalten(!Steuerung.Direkt);
                Knopfton("Umschalten");
                break;
            case "bau":
                Bauart = wert;
                if (Hand == ArkadeGeraet.Art.Finger)
                {
                    Knopfton("Karte wechseln");   // erst ansehen, gebaut wird mit dem Knopf der Tafel
                }
                else
                {
                    Bauen(wert);
                }
                break;
            case "bauen":
                Bauen(Bauart);
                break;
            case "ausbauen":
                if (Sim!.Ausbauen(Sockel))
                {
                    Merken("Ausbauen");
                }
                else
                {
                    Nein(Warum(was));
                }
                break;
            case "verkaufen":
                if (Sim!.Verkaufen(Sockel))
                {
                    Bauart = Sim.Mission.Tuerme[0];
                    Merken("Verkaufen");
                }
                break;
            case "sockel_zu":
                SockelWaehlen(-1);
                Knopfton("Abbrechen");
                break;
            // Tafeln
            case "menue":
                Steuerung.Umschalten(false);
                Loslassen();
                Oeffnen(DrSeite.Menue);
                break;
            case "weiter" or "schliessen":
                Seite = _davor.TryPop(out var s) ? s : Sim is null ? DrSeite.Karte : DrSeite.Spiel;
                if (Seite == DrSeite.Spiel)
                {
                    Pause = false;
                }
                Knopfton("Menue");
                break;
            case "los":
                Stand.BedienungZeigen();
                Seite = DrSeite.Karte;
                Knopfton("Menue");
                break;
            case "bedienung":
                Oeffnen(DrSeite.Bedienung);
                break;
            case "chronik":
                Blatt = 0;
                Oeffnen(DrSeite.Chronik);
                break;
            case "listen":
                Blatt = Math.Max(0, Stand.Reihe.ToList().IndexOf(Punkt.Mission));
                Oeffnen(DrSeite.Listen);
                break;
            case "blatt":
                Blatt = int.Parse(wert, System.Globalization.CultureInfo.InvariantCulture);
                Knopfton("Blaettern");
                break;
            case "punkt":
                PunktWaehlen(_insel!.Punkte[int.Parse(wert, System.Globalization.CultureInfo.InvariantCulture)]);
                Knopfton("Mission waehlen");
                break;
            case "kommandant":
                Stand.Drache = Kommandant = wert;
                Knopfton("Kommandant waehlen");
                break;
            case "starten":
                Knopfton("Mission starten");
                Starten(Punkt.Mission, Kommandant);
                break;
            case "neu":
                Knopfton("Mission starten");
                Starten(Mission, Kommandant);
                break;
            case "naechste":
                var naechste = Stand.Reihe[Stand.Reihe.ToList().IndexOf(Mission) + 1];
                Seite = DrSeite.Karte;
                ZurKarte();
                PunktWaehlen(_insel!.Punkte.First(p => p.Mission == naechste));
                Knopfton("Menue");
                break;
            case "karte":
                Seite = DrSeite.Karte;
                ZurKarte();
                Knopfton("Menue");
                break;
            case "beenden":
                _fertig = true;
                Beenden(Stand.AlleSterne);
                break;
        }
    }

    private void Knopfton(string was)
    {
        _ton.Spielen("knopf");
        Merken(was);
    }

    private void Oeffnen(DrSeite s)
    {
        _davor.Push(Seite);
        Seite = s;
        Knopfton("Menue");
    }

    private void Loslassen() => (Sockel, Bauart, DracheGewaehlt, Zielen, Betrachtet) = (-1, "", false, false, null);

    private void SockelWaehlen(int nr)
    {
        if (nr >= 0)
        {
            Bauart = Sim!.Mission.Tuerme[0];
            Knopfton("Waehlen");
        }
        Sockel = nr;
    }

    private void DracheWaehlen(bool an)
    {
        DracheGewaehlt = an;
        SockelWaehlen(-1);
        Knopfton("Drachen waehlen");
    }

    private void Bauen(string art)
    {
        Bauart = art;
        if (Sim!.Bauen(Sockel, art))
        {
            Merken("Bauen");
        }
        else
        {
            Nein("Zu wenig Kristalle");
        }
    }

    private void RufDruecken()
    {
        if (Warum("ruf") is { Length: > 0 } grund)
        {
            Nein(grund);
        }
        else if (Steuerung.Direkt)
        {
            Rufen(Steuerung.Gezielt());   // selbst geflogen: sofort dorthin, wohin man zielt
        }
        else
        {
            Zielen = !Zielen;
            SockelWaehlen(-1);
            Knopfton("Drachenruf");
        }
    }

    private void Rufen(Vector2 ziel)
    {
        if (Sim!.Rufen(RufZiel(ziel)))
        {
            Zielen = false;
            Merken(Steuerung.Direkt ? "Selbst rufen" : "Drachenruf zielen");
        }
    }

    // ---------------- Hilfen fuer den Controller-Zeiger
    /// <summary>Knoepfe, die LB und RB der Reihe nach anspringen.</summary>
    public IEnumerable<DrKnopf> Springbar
    {
        get
        {
            var alle = Anzeige.Knoepfe.Where(k => k.Id.Length > 0 && !(k.Id.StartsWith("punkt:", StringComparison.Ordinal) && !k.Aktiv));
            if (FeldFrei && Sockel >= 0)
            {
                return alle.Where(k => k.Id is "ausbauen" or "verkaufen" || k.Id.StartsWith("bau:", StringComparison.Ordinal));
            }
            return Seite == DrSeite.Karte ? alle.Where(k => !k.Id.StartsWith("punkt:", StringComparison.Ordinal) || _insel!.Punkte[int.Parse(k.Id[6..], System.Globalization.CultureInfo.InvariantCulture)].Mission.Length > 0) : alle.OrderBy(k => k.Id == "schliessen" ? 1 : 0);
        }
    }

    /// <summary>Worauf der losgelassene Zeiger einrastet: runder Knopf, Sockel oder Drache in der Naehe (Bildpunkte).</summary>
    public Vector2? Rastet(Vector2 zeiger, float weit)
    {
        if (Anzeige.KnopfBei(zeiger) is { Rund: false })
        {
            return null;
        }
        var orte = Anzeige.Knoepfe.Where(k => k.Rund).Select(k => k.Ort.GetCenter() * Anzeige.Mass);
        if (FeldFrei && !Zielen && Sim is { } s)
        {
            orte = orte.Concat(s.Karte.Sockel.Select(o => Steuerung.Schirm(o, 0.4f)));
        }
        var nah = orte.Select(o => (Ort: o, Weit: o.DistanceTo(zeiger))).Where(o => o.Weit < weit).OrderBy(o => o.Weit).ToList();
        return nah.Count > 0 ? nah[0].Ort : null;
    }
}

/// <summary>Welcher Vorfall wie klingt.</summary>
public sealed class DrGeraeusch(DrTon ton)
{
    public void Vorfall(DrEreignis e)
    {
        var name = e.Was switch
        {
            DrVorfall.WelleBeginnt => "welle",
            DrVorfall.WelleGeschafft => "welle_geschafft",
            DrVorfall.Gebaut => "bauen",
            DrVorfall.Aufgeruestet => "ausbauen",
            DrVorfall.Verkauft => "verkaufen",
            DrVorfall.TurmSchiesst => e.Art switch { "kristall" => "kristall", "kanone" => "kugel", "gift" => "gift", _ => "pfeil" },
            DrVorfall.DracheSchiesst => "atem",
            DrVorfall.Treffer => "treffer",
            DrVorfall.Besiegt => "besiegt",
            DrVorfall.AmObelisken => "obelisk",
            DrVorfall.Faehigkeit => "ruf",
            DrVorfall.Enthuellt => "bereit",
            DrVorfall.Sieg => "sieg",
            DrVorfall.Niederlage => "niederlage",
            _ => "",
        };
        if (name.Length > 0)
        {
            ton.Spielen(name);
        }
    }
}
