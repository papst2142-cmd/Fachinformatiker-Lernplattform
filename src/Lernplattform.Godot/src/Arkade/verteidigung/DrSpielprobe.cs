using System.Globalization;
using Godot;
using Lernplattform.GodotEngine;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Proben im echten Programm (Weisungen ARK-93, AE-64, ARK-86): das Spiel laeuft wie beim Spieler, alles kommt als Eingabe-Ereignis aus einer
/// <see cref="DrHand"/>. Aufruf nach <c>--</c>: <c>--spielprobe maus|controller|finger|knoepfe|tafeln|bilder|video|nebel [--gegenprobe]</c>, ohne Bild mit
/// <c>--headless --fixed-fps 30</c>. <c>maus</c> spielt alle Missionen und muss Platz 1 jeder Liste schaffen; <c>controller</c> und <c>finger</c>
/// spielen Mission 1 und muessen jede Zeile der Tabelle AEB-23 benutzen; <c>knoepfe</c> drueckt jeden Knopf in jeder Lage mit allen drei
/// Geraeten; <c>tafeln</c> prueft, dass jeder Text in seine feste Tafel passt; <c>bilder</c> legt mit <c>--ziel ordner</c> Bilder ab.
/// Mit Bild wird bei jedem zehnten Bild (<c>--zaehlen n</c>) gezaehlt, ob die Grenze haelt. Zeilen beginnen mit <c>SPIELPROBE</c> oder <c>FEHLER:</c>.
/// </summary>
public sealed partial class DrSpielprobe : Node
{
    public const int GrenzeDreiecke = 80_000, GrenzeAufrufe = 32;

    /// <summary>Womit die schnellste Zeit der Regelprobe entstand: Drache und bei wie vielen Wesen auf dem Feld die naechste Welle gerufen wird.</summary>
    private static readonly Dictionary<string, (string Drache, int RufenBei)> Schnell = new() { ["prolog"] = ("aris", 18), ["wilds_1"] = ("veyra", 18), ["wilds_2"] = ("veyra", 19) };

    /// <summary>Zeilen der Tabelle AEB-23; „Zeiger“ hat nur der Controller, „Karte wechseln“ gibt es mit der Maus nicht (sie zeigt direkt).</summary>
    private static readonly string[] Tabelle =
    [
        "Kamera schieben", "Zoom", "Waehlen", "Bauen", "Ausbauen", "Verkaufen", "Wesen ansehen", "Drachen waehlen", "Drachen schicken", "Drachenruf", "Drachenruf zielen",
        "Welle rufen", "Tempo", "Pause", "Abbrechen", "Menue", "Blaettern", "Mission waehlen", "Mission starten", "Umschalten", "Selbst fliegen", "Selbst zielen", "Selbst angreifen", "Selbst rufen",
    ];

    private readonly Drachen _s = null!;
    private readonly string _was = "";
    private readonly bool _gegen;
    private int _fehler;
    private int _bildNr;
    private bool _zuEnde;
    private (int Dreiecke, int Aufrufe, int Gemessen) _hoechst;
    private int _besiegtDirekt;

    public DrSpielprobe()
    {
    }

    public DrSpielprobe(Drachen spiel, string was, bool gegen)
    {
        (_s, _was, _gegen) = (spiel, was, gegen);
        Name = "Spielprobe";
        ProcessMode = ProcessModeEnum.Always;
    }

    private static bool OhneBild => DisplayServer.GetName() == "headless";

    public override void _Ready() => Ablauf();

    /// <summary>Zeichnen kostet ohne Grafikchip fast die ganze Zeit: nur jedes zehnte Bild wird gezeichnet und gezaehlt.</summary>
    public override void _Process(double delta)
    {
        if (_zuEnde || OhneBild || _was is "bilder" or "video" or "nebel")
        {
            return;
        }
        // nie ganz ohne Zeichnen: Godot leert seine Auftragslisten nur beim Zeichnen, die Finger-Probe blieb sonst stehen
        var jedes = Math.Clamp(int.Parse(Angabe("--zaehlen", "10"), CultureInfo.InvariantCulture), 2, 100);
        RenderingServer.RenderLoopEnabled = ++_bildNr % jedes == 0;
        if (_bildNr % jedes != 1)
        {
            return;
        }
        var (d, a) = ((int)Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame), (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
        _hoechst = (Math.Max(_hoechst.Dreiecke, d), Math.Max(_hoechst.Aufrufe, a), _hoechst.Gemessen + 1);
        if (d > GrenzeDreiecke || a > GrenzeAufrufe)
        {
            Zeile($"FEHLER: Grenze gerissen: {d} Dreiecke, {a} Aufrufe ({_s.Seite} {_s.Mission} {_s.Sim?.Zeit:0} s)");
        }
    }

    private void Zeile(string t)
    {
        GD.Print(t);
        _fehler += t.StartsWith("FEHLER", StringComparison.Ordinal) ? 1 : 0;
    }

    /// <summary>Wahr = verlangt, sonst FEHLER.</summary>
    private bool Pruefen(string was, bool gut, string wert)
    {
        Zeile(gut ? $"SPIELPROBE {was}: gruen ({wert})" : $"FEHLER: {was} ({wert})");
        return gut;
    }

    private static string Angabe(string name, string sonst) => Array.IndexOf(OS.GetCmdlineUserArgs(), name) is >= 0 and var i ? OS.GetCmdlineUserArgs()[i + 1] : sonst;

    private async void Ablauf()
    {
        try
        {
            _s.FokusHaelt = false;
            _s.Steuerung.Rand = false;
            ArkadeEingabe.EchtesGamepadFuerProbe = _ => true;
            if (OhneBild)
            {
                // ohne Bild meldet Godot ein Fenster von 64x64: Sticks und Knoepfe passen nicht hinein, die Finger-Probe verlor deshalb
                var g = Angabe("--fenster", "1280x720").Split('x').Select(int.Parse).ToArray();
                GetTree().Root.Size = new Vector2I(g[0], g[1]);
            }
            await Bild(20);
            Zeile($"SPIELPROBE Start {_was}{(_gegen ? " Gegenprobe" : "")}, Bildflaeche {GetViewport().GetVisibleRect().Size}");
            switch (_was)
            {
                case "maus":
                    await Bestzeiten(new DrMausHand(_s));
                    break;
                case "controller":
                    ControllerRuht();
                    await Durchspielen(new DrControllerHand(_s, _gegen));
                    break;
                case "finger":
                    await Durchspielen(new DrFingerHand(_s, _gegen));
                    break;
                case "knoepfe":
                    await Knoepfe();
                    break;
                case "beenden":
                    await NurBeenden();
                    return;   // ab hier darf nur noch der Wirt das Programm beenden
                case "nebel":
                    await Nebel();
                    break;
                case "tafeln":
                    await Tafeln();
                    break;
                case "video":
                    await Video();
                    break;
                case "bilder":
                    await Bilder();
                    break;
                default:
                    Zeile($"FEHLER: unbekannte Probe {_was}");
                    break;
            }
        }
        catch (Exception e)
        {
            Zeile($"FEHLER: Probe abgebrochen: {e}");
        }
        Schluss();
    }

    private void Schluss()
    {
        if (_zuEnde)
        {
            return;
        }
        _zuEnde = true;
        if (_hoechst.Gemessen > 0)
        {
            Zeile($"SPIELPROBE Hoechstwerte aus {_hoechst.Gemessen} Bildern: {_hoechst.Dreiecke} Dreiecke, {_hoechst.Aufrufe} Aufrufe");
        }
        // in der Gegenprobe muss etwas rot geworden sein
        Zeile(_gegen ? (_fehler > 0 ? $"SPIELPROBE Gegenprobe rot wie verlangt ({_fehler} Funde)" : "FEHLER: Gegenprobe ist gruen") : $"SPIELPROBE Ende: {_fehler} Fehler");
        GodotEnde.Beenden(GetTree(), (_fehler > 0) == _gegen ? 0 : 1);
    }

    /// <summary>Ein echter Controller meldet sich zuerst in Ruhe; bis dahin zaehlt die Grundlage seine Sticks nicht.</summary>
    private static void ControllerRuht()
    {
        foreach (var a in new[] { JoyAxis.LeftX, JoyAxis.LeftY, JoyAxis.RightX, JoyAxis.RightY, JoyAxis.TriggerRight })
        {
            ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = a, AxisValue = 0 });
        }
    }

    private async Task Bild(int n = 1)
    {
        for (var i = 0; i < n; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    // ---------------- Missionen spielen
    /// <summary>ARK-93: jede Zeit der Bestenlisten ist am echten Programm zu schaffen, Platz 1 in jeder Liste, auch im ganzen Durchlauf.</summary>
    private async Task Bestzeiten(DrHand hand)
    {
        await AusStart(hand);
        // --nur wilds_2: nur diese Mission, damit mehrere Laeufe sich die Arbeit teilen; die davor gelten als geschafft, der ganze Durchlauf entfaellt
        var nur = Angabe("--nur", "");
        foreach (var mission in _s.Stand.Reihe.TakeWhile(m => nur.Length > 0 && m != nur))
        {
            _s.Stand.Geschafft(mission, 3, 900);
        }
        foreach (var mission in _s.Stand.Reihe.Where(m => nur.Length == 0 || m == nur))
        {
            var (drache, bei) = Schnell[mission];
            // Gegenprobe: wer nie frueher ruft, schafft Platz 1 nicht
            await Mission(hand, mission, drache, _gegen ? -1 : bei, alles: false);
            var erster = _s.Stand.Liste(mission) is var l ? l.B * ArkadeBestenliste.Faktoren(ArkadeWertung.Zeit).Erster : 0;
            var e = _s.Ergebnis;
            Pruefen($"{mission}: Platz 1 von Hand", e?.Mission.Platz == 1 && e.Value.Mission.Wert <= erster,
                e is null ? $"{_s.Sim?.Phase} Welle {_s.Sim?.Welle}" : string.Create(CultureInfo.InvariantCulture, $"{e.Value.Mission.Wert:0.0} s, Bestwert {l.B} s, Platz 1 bisher {erster:0.0} s, Leben {_s.Sim!.Leben}"));
            if (e is null)
            {
                return;
            }
        }
        if (nur.Length > 0)
        {
            return;
        }
        var ganz = _s.Ergebnis?.Durchlauf;
        Pruefen("Alle Missionen: Platz 1 von Hand", ganz?.Platz == 1, string.Create(CultureInfo.InvariantCulture, $"{ganz?.Wert:0.0} s, Platz 1 bisher {_s.Stand.Bestwert(ArkadeBestenstand.DurchlaufSchluessel) * 1.25:0.0} s"));
    }

    private async Task AusStart(DrHand hand)
    {
        if (_s.Seite == DrSeite.Start)
        {
            await hand.Knopf("los");
        }
        Pruefen("Starttafel fuehrt zur Missionskarte", _s.Seite == DrSeite.Karte, $"{_s.Seite}");
    }

    private int _geflogen;

    /// <summary>Mission 1 mit allen Handgriffen der Tabelle; der Prolog davor ist als geschafft vermerkt.</summary>
    private async Task Durchspielen(DrHand hand)
    {
        await AusStart(hand);
        if (_fehler > 0)
        {
            return;
        }
        // --nur wilds_2: nur diese Mission ganz spielen, in jeder Welle eine Strecke selbst fliegen (dann stehen am Tablet Sticks und Knoepfe im Bild)
        var nur = Angabe("--nur", "");
        if (nur.Length > 0)
        {
            foreach (var davor in _s.Stand.Reihe.TakeWhile(m => m != nur))
            {
                _s.Stand.Geschafft(davor, 3, 900);
            }
            await Mission(hand, nur, Schnell[nur].Drache, 6, alles: false, jedeWelle: true);   // ruhig rufen: im Flug wird nicht gebaut
            Pruefen($"{hand.Art} schafft {nur}", _s.Ergebnis is not null, $"{_s.Sim?.Phase} Leben {_s.Sim?.Leben} Zeit {_s.Sim?.Zeit:0}");
            Pruefen("In jeder Welle ab der zweiten selbst geflogen", _geflogen >= _s.Sim!.Welle - 1, $"{_geflogen} von {_s.Sim.Welle} Wellen");
            return;
        }
        _s.Stand.Geschafft("prolog", 3, 200);
        await hand.Knopf("chronik");
        await hand.Blaettern();
        await hand.Knopf("schliessen");
        await Mission(hand, "wilds_1", "veyra", 6, alles: true);
        Pruefen($"{hand.Art} schafft Mission 1", _s.Ergebnis is not null, $"{_s.Sim?.Phase} Leben {_s.Sim?.Leben} Zeit {_s.Sim?.Zeit:0}");
        Pruefen("Selbst geflogen Wesen besiegt", _besiegtDirekt > 0, $"{_besiegtDirekt}");
        var tabelle = hand.Art switch { ArkadeGeraet.Art.Controller => Tabelle.Append("Zeiger").Append("Karte wechseln"), ArkadeGeraet.Art.Finger => Tabelle.Append("Karte wechseln"), _ => Tabelle };
        var fehlt = tabelle.Where(t => !_s.Nutzung.Contains($"{hand.Art}: {t}")).ToList();
        Pruefen("Jede Zeile der Tabelle benutzt", fehlt.Count == 0, fehlt.Count == 0 ? $"{tabelle.Count()} Zeilen" : "fehlt: " + string.Join(", ", fehlt));
        var fremd = _s.Nutzung.Where(n => !n.StartsWith($"{hand.Art}:", StringComparison.Ordinal)).ToList();
        Pruefen("Kein anderes Geraet war beteiligt", fremd.Count == 0, string.Join(", ", fremd));
    }

    private async Task Mission(DrHand hand, string mission, string drache, int bei, bool alles, bool jedeWelle = false)
    {
        if (_s.Seite == DrSeite.Ende)
        {
            await hand.Knopf("karte");
        }
        var punkt = _s.Insel!.Punkte.ToList().FindIndex(p => p.Mission == mission);
        await hand.Knopf($"punkt:{punkt}");
        await hand.Knopf($"kommandant:{drache}");
        await hand.Knopf("starten");
        if (!Pruefen($"{mission} startet mit {drache}", _s.FeldFrei && _s.Mission == mission && _s.Kommandant == drache, $"{_s.Seite} {_s.Mission} {_s.Kommandant}"))
        {
            return;
        }
        var sim = _s.Sim!;
        await Bild(3);
        for (var i = 0; i < 3; i++)
        {
            await hand.Zoomen(false);
        }
        if (alles)
        {
            await Handgriffe(hand);
        }
        var plan = DrRegelprobe.Bauplan(mission);
        var naechster = 0;
        var gefuehrt = -1f;
        var selbst = !alles;
        var zuletzt = 1;
        while (_s.FeldFrei && !sim.Vorbei && sim.Zeit < 900)
        {
            var vorher = sim.Zeit;
            if (naechster < plan.Length && plan[naechster] is var (sockel, art, stufe) && (stufe == 1 ? sim.Werte.Tuerme[art].Stufen[0].Preis : sim.AusbauPreis(sockel) ?? 0) <= sim.Kristalle)
            {
                naechster += await Turm(hand, sockel, art, stufe) ? 1 : 0;
            }
            if (sim.Phase == DrPhase.Bauzeit ? naechster >= plan.Length || plan[naechster] is var (so, a, st) && (st == 1 ? sim.Werte.Tuerme[a].Stufen[0].Preis : sim.AusbauPreis(so) ?? 0) > sim.Kristalle : sim.WelleRufbar && sim.Wesen.Count <= bei)
            {
                await hand.Kurz("welle");
            }
            if (alles && !_s.Nutzung.Contains($"{hand.Art}: Wesen ansehen"))
            {
                await Ansehen(hand);
            }
            if (jedeWelle && sim.Welle > zuletzt && sim.Wesen.Count >= 3)
            {
                zuletzt = sim.Welle;
                _geflogen++;
                await Selbst(hand, ruf: false);   // der Drachenruf laedt noch nicht in jeder Welle wieder
            }
            if (!selbst && sim.Welle >= 3 && sim.Wesen.Count >= 3)
            {
                selbst = true;
                await Selbst(hand);
            }
            if (sim.Zeit - gefuehrt >= 0.5f)
            {
                gefuehrt = sim.Zeit;
                await Fuehren(hand);
            }
            if (sim.Zeit == vorher)
            {
                await Bild();
            }
        }
        for (var i = 0; i < 200 && _s.Seite != DrSeite.Ende; i++)
        {
            await Bild();
        }
    }

    /// <summary>Bildpunkt eines Orts am Boden, der frei zu klicken ist (kein Knopf, kein Sockel, nicht der Drache selbst); null = verdeckt oder ausserhalb.</summary>
    private Vector2? Frei(Vector2 ort)
    {
        var b = _s.Steuerung.Schirm(ort, 0);
        return Sichtbar(b) && _s.Steuerung.Unter(b) is { Sockel: < 0, Drache: false } ? b : null;
    }

    private bool Sichtbar(Vector2 b) => GetViewport().GetVisibleRect().Grow(-8).HasPoint(b) && _s.Anzeige.KnopfBei(b) is null;

    /// <summary>Schiebt die Karte, bis ein Sockel frei zu sehen ist.</summary>
    private async Task<Vector2?> SockelImBild(DrHand hand, int sockel)
    {
        for (var i = 0; i < 25; i++)
        {
            var b = _s.Steuerung.Schirm(_s.Sim!.Karte.Sockel[sockel], 0.3f);
            if (Sichtbar(b) && _s.Steuerung.Unter(b).Sockel == sockel)
            {
                return b;
            }
            if (_s.Sockel >= 0 && _s.Anzeige.KnopfBei(b) is not null)
            {
                await hand.Abbrechen();   // die Turm-Tafel liegt davor
                continue;
            }
            var mitte = GetViewport().GetVisibleRect().Size / 2;
            await hand.Schieben((b - mitte).Normalized());
        }
        return null;
    }

    private async Task<bool> Turm(DrHand hand, int sockel, string art, int stufe)
    {
        var sim = _s.Sim!;
        if (_s.Sockel != sockel)
        {
            if (await SockelImBild(hand, sockel) is not { } ort)
            {
                Zeile($"FEHLER: Sockel {sockel} ist nicht zu erreichen");
                return true;
            }
            await hand.Druck(ort);
            await Bild();
        }
        if (_s.Sockel != sockel)
        {
            return false;
        }
        if (stufe == 1)
        {
            await hand.Knopf($"bau:{art}");
            if (hand.Art == ArkadeGeraet.Art.Finger)
            {
                await hand.Knopf("bauen");
            }
            return sim.Tuerme[sockel]?.Art == art;
        }
        await hand.Knopf("ausbauen");
        return sim.Tuerme[sockel]?.Stufe == stufe - 1;
    }

    /// <summary>Zeigt auf das vorderste freie Wesen oder tippt es an.</summary>
    private async Task Ansehen(DrHand hand)
    {
        var ort = _s.Sim!.Wesen.Where(w => w.Sichtbar).Select(w => _s.Steuerung.Schirm(w.Ort, 0.6f)).Where(b => Sichtbar(b) && _s.Steuerung.Unter(b) is { Wesen: not null, Drache: false, Sockel: < 0 }).Select(b => (Vector2?)b).FirstOrDefault();
        if (ort is { } b)
        {
            await (hand.Art == ArkadeGeraet.Art.Finger ? hand.Druck(b) : hand.Hin(b));
        }
    }

    private async Task Fuehren(DrHand hand)
    {
        var s = _s.Sim!;
        if (s.Wesen.Where(w => w.Sichtbar).MinBy(w => w.Rest) is not { } vorn)
        {
            return;
        }
        if (!_s.DracheGewaehlt)
        {
            await hand.Knopf("drache");
        }
        foreach (var vor in new[] { 3f, 4.5f, 1.5f, 6f, 0f })
        {
            if (Frei(vorn.Weg.Bei(vorn.Meter + vor).Ort) is { } b)
            {
                await hand.Druck(b);
                break;
            }
        }
        var f = s.Drache.Faehigkeit;
        if (s.Phase == DrPhase.Laeuft && s.FaehigkeitRest <= 0 && s.Wesen.Where(w => w.Sichtbar && w.Ort.DistanceTo(s.DracheOrt) <= f.Weite)
            .MaxBy(w => s.Wesen.Count(n => n.Ort.DistanceTo(w.Ort) <= f.Radius)) is { } mitte && s.Wesen.Count(n => n.Ort.DistanceTo(mitte.Ort) <= f.Radius) >= 3 && Sichtbar(_s.Steuerung.Schirm(mitte.Ort, 0)))
        {
            await hand.Kurz("ruf");
            await hand.Druck(_s.Steuerung.Schirm(mitte.Ort, 0));
        }
    }

    /// <summary>Alles aus der Tabelle, was beim Spielen nicht von selbst vorkommt.</summary>
    private async Task Handgriffe(DrHand hand)
    {
        var sim = _s.Sim!;
        // Karte schieben und zoomen
        await hand.Zoomen(true);
        await hand.Schieben(Vector2.Right);
        await hand.Schieben(Vector2.Left);
        for (var i = 0; i < 4; i++)
        {
            await hand.Zoomen(false);
        }
        // Turm bauen und verkaufen, Tafel mit Abbrechen schliessen
        var vorher = sim.Kristalle;
        if (hand is DrControllerHand c)
        {
            // Karten mit LB und RB statt mit dem Zeiger: Sockel waehlen, weiterspringen, A
            await c.Druck((await SockelImBild(hand, 0))!.Value);
            await c.Tippen(JoyButton.RightShoulder);
            await c.Tippen(JoyButton.RightShoulder);
            await c.Tippen(JoyButton.LeftShoulder);
            await c.Tippen(JoyButton.A);
            Pruefen("LB und RB wechseln die Karte, A baut", sim.Tuerme[0]?.Art == sim.Mission.Tuerme[0], $"{sim.Tuerme[0]?.Art}");
        }
        else
        {
            await Turm(hand, 0, "bogen", 1);
        }
        await hand.Knopf("verkaufen");
        Pruefen("Bauen und Verkaufen", sim.Tuerme[0] is null && sim.Kristalle < vorher, $"Kristalle {vorher} auf {sim.Kristalle}");
        await hand.Abbrechen();
        Pruefen("Abbrechen schliesst die Turm-Tafel", _s.Sockel < 0, $"{_s.Sockel}");
        // Tempo und Pause (bauen geht in der Pause weiter)
        await hand.Kurz("tempo");
        Pruefen("Tempo x2", _s.Tempo == 2, $"{_s.Tempo}");
        await hand.Kurz("pause");
        Pruefen("Pause", _s.Pause, "");
        await hand.Kurz("pause");
        // Menue und zurueck
        await hand.Knopf("menue");
        Pruefen("Zahnrad oeffnet das Menue", _s.Seite == DrSeite.Menue, $"{_s.Seite}");
        await hand.Knopf("weiter");
        Pruefen("Weiterspielen", _s.FeldFrei && !_s.Pause, $"{_s.Seite}");
    }

    /// <summary>Selbst der Drache sein: umschalten, zu den Wesen fliegen, zielen, angreifen, rufen, zurueck.</summary>
    private async Task Selbst(DrHand hand, bool ruf = true)
    {
        var s = _s.Sim!;
        await hand.Kurz("direkt");
        if (!Pruefen("Direkte Steuerung an", _s.Fliegt && s.Direkt, ""))
        {
            return;
        }
        var ende = s.Zeit + 20;
        var gerufen = false;
        var vorherDa = new HashSet<DrWesen>();
        while (!s.Vorbei && s.Zeit < ende && _s.Fliegt)
        {
            if (s.Wesen.Where(w => w.Sichtbar).MinBy(w => w.Ort.DistanceTo(s.DracheOrt)) is not { } w)
            {
                await hand.Fliegen(Vector2.Zero, 0, false);
                continue;
            }
            var hin = w.Ort - s.DracheOrt;
            // nach rechts drehen ist plus
            var dreh = s.DirektBlick.AngleTo(hin);
            var nah = hin.Length() < 9;
            vorherDa = [.. s.Wesen];
            await hand.Fliegen(new Vector2(0, nah ? 0 : 1), Mathf.Clamp(dreh, -0.12f, 0.12f), nah && Math.Abs(dreh) < 0.2f);
            if (nah && Math.Abs(dreh) < 0.2f)
            {
                _besiegtDirekt += vorherDa.Count(v => !v.Da && v.Rest > 1 && v.GetroffenAb > s.Zeit - 0.1f && v.Ort.DistanceTo(s.DracheOrt) < 12);
            }
            if (!gerufen && nah && s.FaehigkeitRest <= 0 && s.Phase == DrPhase.Laeuft)
            {
                await hand.Kurz("ruf");
                gerufen = s.FaehigkeitRest > 0;
            }
        }
        await hand.Los();
        if (s.Vorbei)
        {
            return;
        }
        await hand.Kurz("direkt");
        Pruefen(ruf ? "Direkte Steuerung aus, Drachenruf unterwegs benutzt" : "Direkte Steuerung aus", !_s.Steuerung.Direkt && !s.Direkt && (gerufen || !ruf), $"gerufen {gerufen}");
    }
}
