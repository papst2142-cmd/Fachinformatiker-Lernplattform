using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Proben im ECHTEN Spiel (Nico TP1, 27.12.2026: "im echten Spiel pruefen, nicht nur in der Probe"): das Spiel laeuft wie beim Spieler
/// (Uhr, <c>_Process</c>, Steuerung), Befehle kommen nur als Maus-, Tasten- oder Controller-Ereignisse ueber <c>Input.ParseInputEvent</c>.
/// Aufruf nach <c>--</c>: <c>--spielprobe riss|arbeiter|bauten|ruckeln|controller|finger|geisterachse|aufrufe|kulisse|rechenzeit|speicher_wege|speicher_bild|speicher_netze|speicher_eingaben|film|bestzeit|knoepfe [--gegenprobe]</c>. Zeilen beginnen mit <c>SPIELPROBE</c> oder <c>FEHLER:</c>.
/// Nur das Vorbereiten (Vorrat, Anwerben) geht direkt an die Simulation, nie das Gepruefte.
/// </summary>
public sealed partial class AeSpielprobe : Node
{
    private readonly Aeterna _spiel;
    private readonly string _was;
    private readonly bool _gegen;
    private int _fehler;

    public AeSpielprobe(Aeterna spiel, string was, bool gegen)
    {
        (_spiel, _was, _gegen) = (spiel, was, gegen);
        Name = "Spielprobe";
        ProcessMode = ProcessModeEnum.Always;
    }

    public AeSpielprobe() : this(null!, "", false) { }

    private AeSim Sim => _spiel.Sim;
    private string Letzte => _spiel.Oberflaeche.LetzteMeldung;

    public override void _Ready() => Ablauf();

    private void Zeile(string t)
    {
        GD.Print(t);
        if (t.StartsWith("FEHLER", StringComparison.Ordinal))
        {
            _fehler++;
        }
    }

    /// <summary>Wahr = verlangt, sonst FEHLER (in der Gegenprobe umgekehrt: dort muss der alte Stand rot sein).</summary>
    private void Pruefen(string was, bool gut, string wert, bool immer = false)
    {
        if (_gegen && !immer)
        {
            Zeile(gut ? $"FEHLER: Gegenprobe {was}: gruen, obwohl der alte Stand rot sein muss ({wert})" : $"SPIELPROBE Gegenprobe {was}: rot wie verlangt ({wert})");
        }
        else
        {
            Zeile(gut ? $"SPIELPROBE {was}: gruen ({wert})" : $"FEHLER: {was} ({wert})");
        }
    }

    /// <summary>Ein Fehler in der Probe selbst ist rot und beendet sie (sonst liefe das Spiel ohne Probe weiter).</summary>
    private async void Ablauf()
    {
        try
        {
            await Ablauf1();
        }
        catch (Exception e)
        {
            Zeile($"FEHLER: Probe abgebrochen: {e.Message}");
            Zeile($"SPIELPROBE Ende: {_fehler} Fehler");
            GodotEnde.Beenden(GetTree(), 1);
        }
    }

    /// <summary>Raeumt ohne Pause auf: was C# nicht festhaelt, waehrend Godot es liest, faellt sofort auf statt einmal in vielen Laeufen.</summary>
    private static void SpeicherDruck() => new System.Threading.Thread(() =>
    {
        while (true)
        {
            GC.Collect(0);
            GC.WaitForPendingFinalizers();
        }
    }) { IsBackground = true, Name = "GC-Druck" }.Start();

    private async Task Ablauf1()
    {
        if (OS.GetCmdlineUserArgs().Contains("--speicherdruck"))
        {
            SpeicherDruck();
        }
        _wacht = new AeAufrufwacht(Lage);
        AddChild(_wacht);
        await Bilder(3);
        while (!Sim.Wege.Bereit)
        {
            await Bilder(1);
        }
        _spiel.StarttafelWeg();
        _spiel.Steuerung.Rand = false;
        // schneller vorspulen, aber durch denselben Ablauf wie beim Spieler (_Process der Szene)
        _spiel.SchritteJeBild = 200;
        // die Bestzeit-Probe bekommt nichts geschenkt: dort bauen die Leute auch das Zeltlager selbst
        if (_was != "bestzeit" && Sim.Lager is { Fertig: false } lager)
        {
            lager.Fortschritt = 1;
            Sim.FertigFuerProbe(lager);
        }
        Zeile($"SPIELPROBE Start {_was}{(_gegen ? " Gegenprobe" : "")}");
        switch (_was)
        {
            case "riss":
                await Risse();
                break;
            case "arbeiter":
                await Arbeiter();
                break;
            case "bauten":
                await Bauten();
                break;
            case "ruckeln":
                await Ruckeln();
                break;
            case "controller":
                await Controller();
                break;
            case "finger":
                await Finger();
                break;
            case "speicher_wege":
                await SpeicherWege();
                break;
            case "speicher_bild":
                await SpeicherBild();
                break;
            case "grundriss":
                Grundrisse();
                break;
            case "film":
                await Film();
                break;
            case "speicher_netze":
                await SpeicherNetze();
                break;
            case "speicher_eingaben":
                await SpeicherEingaben();
                break;
            case "bestzeit":
                await Bestzeit();
                break;
            case "knoepfe":
                await KnoepfeProbe();
                break;
            case "aufrufe":
                await Aufrufe();
                break;
            case "kulisse":
                await Kulisse();
                break;
            case "rechenzeit":
                await Rechenzeit();
                break;
            case "verlassen":
                await Verlassen();
                break;
            case "geisterachse":
                await Geisterachse();
                break;
            default:
                Zeile($"FEHLER: unbekannte Spielprobe {_was}");
                break;
        }
        var (gut, text) = _wacht.Ergebnis();
        Pruefen($"hoechstens {AeAufrufwacht.Grenze} Aufrufe in jedem Bild, mit Oberflaeche", gut, text, immer: true);
        (gut, text) = _wacht.ErgebnisDreiecke();
        Pruefen($"hoechstens {AeAufrufwacht.GrenzeDreiecke} Dreiecke in jedem Bild", gut, text, immer: true);
        Zeile($"SPIELPROBE Ende: {_fehler} Fehler");
        Engine.TimeScale = 1;
        GodotEnde.Beenden(GetTree(), _fehler == 0 ? 0 : 1);
    }

    private async Task Bilder(int n)
    {
        for (var i = 0; i < n; i++)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        }
    }

    /// <summary>Wartet, bis die Bedingung gilt oder so viele Sekunden Spielzeit vergangen sind; gibt zurueck, ob sie gilt.</summary>
    private async Task<bool> Warten(Func<bool> fertig, float sekunden)
    {
        // Beim Warten wird nichts aus dem 3D-Bild geprueft: ohne es laeuft derselbe Spielablauf ohne Grafikchip viel schneller
        var ende = Sim.S.Zeit + sekunden;
        GetViewport().Disable3D = true;
        while (!fertig() && Sim.S.Zeit < ende && !Sim.S.Niederlage)
        {
            await Bilder(1);
        }
        GetViewport().Disable3D = false;
        return fertig();
    }

    // ---------------- echte Eingaben
    private Vector2 Schirm(Vector3 p, float hoehe = 0.9f) => _spiel.Bild.Kamera.UnprojectPosition(p + new Vector3(0, hoehe, 0));

    private async Task Schauen(Vector3 p, float abstand = 26)
    {
        _spiel.Steuerung.Schauen(p, abstand);
        await Bilder(2);
        // warten, bis die Kamera steht (sie faehrt weich): sonst liegt der Klickpunkt noch woanders, vielleicht unter einer Anzeige
        var vor = Transform3D.Identity;
        for (var i = 0; i < 60 && !vor.IsEqualApprox(_spiel.Bild.Kamera.GlobalTransform); i++)
        {
            vor = _spiel.Bild.Kamera.GlobalTransform;
            await Bilder(1);
        }
    }

    private async Task Maus(MouseButton taste, Vector2 wo)
    {
        Input.WarpMouse(wo);
        await Bilder(1);
        ArkadeFesthalten.Senden(new InputEventMouseButton { ButtonIndex = taste, Pressed = true, Position = wo, GlobalPosition = wo });
        await Bilder(1);
        ArkadeFesthalten.Senden(new InputEventMouseButton { ButtonIndex = taste, Pressed = false, Position = wo, GlobalPosition = wo });
        await Bilder(2);
    }

    private async Task<List<Person>> Anwerben(Beruf b, int trupps)
    {
        var vorher = Sim.S.Leute.Where(p => p.Beruf == b).Select(p => p.Id).ToHashSet();
        for (var i = 0; i < AeWerte.Waren; i++)
        {
            Sim.S.Vorrat[i] += 200;
        }
        // Platz im Lager: Zelte fertig hinstellen (nur Vorbereitung)
        for (var k = 0; k < trupps * 2; k++)
        {
            if (Sim.Bauplan(GebArt.Zelt, AeKarte.Lager + new Vector3(-14 + (k * 4.5f), 0, 9), 0) is { } z)
            {
                z.Geliefert = [.. Sim.W.Gebaeude[GebArt.Zelt].Kosten];
                z.Fortschritt = 1;
                Sim.FertigFuerProbe(z);
            }
        }
        for (var t = 0; t < trupps; t++)
        {
            if (Sim.Anwerben(b) is { } grund)
            {
                Zeile($"FEHLER: Vorbereitung Anwerben {b}: {grund}");
            }
        }
        await Warten(() => Sim.S.Ausbildung.Count == 0, 200);
        return [.. Sim.S.Leute.Where(p => p.Beruf == b && !vorher.Contains(p.Id))];
    }

    // ---------------- Nico 1: Schattenrisse zerstoeren, dann den Golem
    private async Task Risse()
    {
        Engine.TimeScale = 20;
        if (_gegen)
        {
            Sim.RissAngriffAusFuerProbe = true;
        }
        var speere = await Anwerben(Beruf.Speer, 3);
        var armbrust = await Anwerben(Beruf.Armbrust, 1);
        var trupp = speere.Concat(armbrust).ToList();
        Zeile($"SPIELPROBE {trupp.Count} Kaempfer bereit (Tag {Sim.Tag}, Zeit {Sim.S.Zeit:0})");
        foreach (var riss in Sim.S.Risse.ToList())
        {
            if (riss.Name == "West")
            {
                // der Riss im Westen liegt noerdlich des Flusses: ohne Bruecke sagt das Spiel es, mit Bruecke geht es
                await Schauen(Mitte(trupp), 30);
                await Rahmen(trupp);
                await Schauen(riss.Pos, 26);
                await Maus(MouseButton.Right, Schirm(riss.Pos, 0.3f));
                Pruefen("ohne Bruecke sagt das Spiel, was fehlt", Letzte.Contains("brücke", StringComparison.OrdinalIgnoreCase), Letzte, immer: true);
                var br = Sim.Bauplan(GebArt.Bruecke, Vector3.Zero, 0, pruefen: false)!;
                br.Fortschritt = 1;
                Sim.FertigFuerProbe(br);
                await Bilder(3);
                while (!Sim.Wege.Bereit)
                {
                    await Bilder(1);
                }
                await Bilder(3);
            }
            // waehlen: Rahmen um den Trupp ziehen (linke Maustaste gedrueckt halten), wie ein Spieler
            await Schauen(Mitte(trupp), 30);
            await Rahmen(trupp);
            var gewaehlt = trupp.Count(p => _spiel.Bild.Auswahl.Contains(p.Id));
            Pruefen($"Trupp gewaehlt fuer Riss {riss.Name}", gewaehlt == trupp.Count(p => !p.Umgefallen), $"{gewaehlt} von {trupp.Count(p => !p.Umgefallen)}", immer: true);
            // Befehl: rechte Maustaste auf den Riss
            await Schauen(riss.Pos, 26);
            await Maus(MouseButton.Right, Schirm(riss.Pos, 0.3f));
            Zeile($"SPIELPROBE Befehl Riss {riss.Name}: {string.Join(" ", trupp.GroupBy(p => p.Tun).Select(g => $"{g.Key}={g.Count()}"))}, Meldung „{Letzte}“");
            var zu = await Warten(() => riss.Versiegelt, 240);
            Pruefen($"Riss {riss.Name} zerstoert", zu, $"Leben {riss.Leben:0} von {Sim.W.RissLeben:0}, Zeit {Sim.S.Zeit:0}, Kaempfer stehen {trupp.Count(p => !p.Umgefallen)}");
            await Bilder(2);
            _spiel.Bild.Auswahl.Clear();
            // wer umgefallen ist, kommt nach dem Rueckruf am Lagerfeuer wieder
            await Warten(() => trupp.All(p => !p.Umgefallen), 60);
        }
        var golem = Sim.S.Wesen.Find(w => w.Art == WesenArt.Golem);
        Pruefen("Golem verwundbar nach beiden Rissen", golem is not null && Sim.Verwundbar(golem), $"Tag {Sim.Tag}");
        if (golem is null)
        {
            return;
        }
        var helden = Sim.S.Leute.Where(p => AeSim.Held(p.Beruf)).ToList();
        var alle = trupp.Concat(helden).ToList();
        await Schauen(Mitte(alle), 34);
        await Rahmen(alle);
        await Schauen(golem.Pos, 26);
        var vorher = golem.Leben;
        await Maus(MouseButton.Right, Schirm(golem.Pos, 2));
        var besiegt = await Warten(() => Sim.S.GolemBesiegt, 240);
        Pruefen("Golem besiegt", besiegt, $"Leben {golem.Leben:0} von {vorher:0}");
    }

    /// <summary>Bauplan am naechsten erlaubten Platz um den Ort.</summary>
    private Gebaeude Setzen(GebArt art, Vector3 ort)
    {
        for (var r = 0f; r < 20; r += 1)
        {
            for (var w = 0f; w < 6.2f; w += 0.6f)
            {
                var q = ort + (new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w)) * r);
                if (Sim.Bauverbot(art, q) is null)
                {
                    return Sim.Bauplan(art, q, 0)!;
                }
            }
        }
        throw new InvalidOperationException($"kein Platz fuer {art}");
    }

    private static Vector3 Mitte(List<Person> l)
    {
        var s = Vector3.Zero;
        foreach (var p in l)
        {
            s += p.Pos;
        }
        return s / Math.Max(1, l.Count);
    }

    private async Task Rahmen(List<Person> l)
    {
        var punkte = l.Where(p => !p.Umgefallen).Select(p => Schirm(p.Pos)).ToList();
        if (punkte.Count == 0)
        {
            return;
        }
        var a = new Vector2(punkte.Min(p => p.X) - 30, punkte.Min(p => p.Y) - 30);
        var b = new Vector2(punkte.Max(p => p.X) + 30, punkte.Max(p => p.Y) + 30);
        Input.WarpMouse(a);
        await Bilder(1);
        ArkadeFesthalten.Senden(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = a, GlobalPosition = a });
        await Bilder(1);
        for (var k = 1; k <= 6; k++)
        {
            var z = a.Lerp(b, k / 6f);
            Input.WarpMouse(z);
            ArkadeFesthalten.Senden(new InputEventMouseMotion { Position = z, GlobalPosition = z, Relative = (b - a) / 6 });
            await Bilder(1);
        }
        ArkadeFesthalten.Senden(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = b, GlobalPosition = b });
        await Bilder(2);
    }

    // ---------------- Nico 3: feste Arbeiter bleiben an ihrer Huette, auch wenn gebaut wird
    private async Task Arbeiter()
    {
        if (_gegen)
        {
            Sim.HuetteLoesenFuerProbe = true;
        }
        await Warten(() => Sim.S.Leute.Count > 0, 5);
        for (var i = 0; i < AeWerte.Waren; i++)
        {
            Sim.S.Vorrat[i] += 300;
        }
        // Holzfaeller und Steinbruch fertig hinstellen und je einen Arbeiter per Maus zuteilen (waehlen, rechte Maustaste auf die Huette)
        var huetten = new List<Gebaeude>();
        foreach (var (art, ort) in new[] { (GebArt.Holzfaeller, new Vector3(-11, 0, 21)), (GebArt.Steinbruch, new Vector3(-10, 0, 14)) })
        {
            var g = Setzen(art, ort);
            g.Geliefert = [.. Sim.W.Gebaeude[art].Kosten];
            g.Fortschritt = 1;
            Sim.FertigFuerProbe(g);
            huetten.Add(g);
        }
        await Bilder(4);
        foreach (var g in huetten)
        {
            if (g.Arbeiter >= 0)
            {
                Zeile($"SPIELPROBE {g.Art} hat sich selbst einen Arbeiter geholt (#{g.Arbeiter})");
                continue;
            }
            var p = Sim.S.Leute.Where(p => p.Beruf == Beruf.Arbeiter && p.Huette < 0).OrderBy(p => AeSim.Flach(p.Pos, g.Pos)).First();
            await Schauen(p.Pos, 22);
            await Maus(MouseButton.Left, Schirm(p.Pos));
            await Schauen(g.Pos, 22);
            await Maus(MouseButton.Right, Schirm(g.Pos, 0.5f));
            Zeile($"SPIELPROBE {g.Art}: Arbeiter #{g.Arbeiter} zugeteilt");
        }
        var fest = huetten.Select(g => (g, g.Arbeiter)).ToList();
        // jetzt viel bauen: drei Baustellen mit allem Material; dazu alle Arbeiter waehlen und per Maus auf eine Baustelle schicken
        var baustellen = new List<Gebaeude>();
        for (var k = 0; k < 3; k++)
        {
            var b = Setzen(GebArt.Vorrat, AeKarte.Lager + new Vector3(-10 + (k * 6), 0, 9));
            b.Geliefert = [.. Sim.W.Gebaeude[GebArt.Vorrat].Kosten];
            baustellen.Add(b);
        }
        var arbeiter = Sim.S.Leute.Where(p => p.Beruf == Beruf.Arbeiter).ToList();
        await Schauen(Mitte(arbeiter), 50);
        await Rahmen(arbeiter);
        await Schauen(baustellen[0].Pos, 22);
        await Maus(MouseButton.Right, Schirm(baustellen[0].Pos, 0.3f));
        Zeile($"SPIELPROBE Befehl Bauen an {arbeiter.Count(p => _spiel.Bild.Auswahl.Contains(p.Id))} von {arbeiter.Count} Arbeitern: {string.Join(" ", arbeiter.GroupBy(p => p.Tun).Select(g => $"{g.Key}={g.Count()}"))}");
        Engine.TimeScale = 10;
        var weg = new List<string>();
        var ende = Sim.S.Zeit + 240;
        var schritte = 0;
        while (Sim.S.Zeit < ende)
        {
            await Bilder(1);
            schritte++;
            foreach (var (g, pid) in fest)
            {
                if (Sim.Leut(pid) is { } p && (p.Huette != g.Id || p.Tun is Tun.Baut or Tun.Traegt))
                {
                    weg.Add($"#{pid} {p.Tun} Huette {p.Huette} Zeit {Sim.S.Zeit:0}");
                }
            }
        }
        var gebaut = baustellen.Count(b => b.Fertig);
        Zeile($"SPIELPROBE Baustellen fertig {gebaut} von {baustellen.Count}, Bilder {schritte}");
        Pruefen("feste Arbeiter bleiben an der Huette (240 s Spielzeit, Befehl Bauen fuer alle)", weg.Count == 0, weg.Count == 0 ? "0 Abweichungen" : $"{weg.Count} Bilder weg, erstes {weg[0]}");
        Pruefen("Baustellen werden trotzdem fertig (freie Arbeiter bauen)", gebaut == baustellen.Count, $"{gebaut} von {baustellen.Count}", immer: true);
    }

    // ---------------- Nico 2: viel mehr zu bauen; jedes neue Gebaeude ueber das echte Baumenue setzen, danach seine Wirkung messen
    private static readonly (GebArt Art, Vector3 Ort)[] Neue =
    [
        (GebArt.Saegewerk, new(-12, 0, 8)), (GebArt.Schmiede, new(-6, 0, 10)), (GebArt.Acker, new(10, 0, 8)), (GebArt.Foerster, new(-16, 0, 14)),
        (GebArt.Uebungsplatz, new(9, 0, 1)), (GebArt.Heilerzelt, new(3, 0, 10)), (GebArt.Werkstatt, new(-11, 0, 1)), (GebArt.Blockhaus, new(0, 0, -9)),
        (GebArt.Laternenpfahl, new(13, 0, -6)), (GebArt.Balliste, new(-8, 0, -9)), (GebArt.Kristallgrube, Vector3.Inf),
    ];

    /// <summary>Die Gegenprobe reisst die Gebaeude nach dem Setzen wieder ab: dann darf keine Wirkung mehr da sein.</summary>
    private async Task Bauten()
    {
        // Fund 28.12.2026: auf leer gepflueckten Bueschen liess sich bauen, danach wuchs der Busch durch das Haus
        var buesche = Sim.S.Quellen.Where(q => q.Art == QuelleArt.Busch).ToList();
        var mengen = buesche.ConvertAll(q => q.Menge);
        buesche.ForEach(q => q.Menge = 0);
        var bebaubar = buesche.Count(q => Sim.Bauverbot(GebArt.Zelt, q.Pos) is null);
        Pruefen("auf einem leer gepflueckten Busch laesst sich nicht bauen", buesche.Count > 5 && bebaubar == 0, $"{bebaubar} von {buesche.Count} bebaubar", immer: true);
        for (var i = 0; i < buesche.Count; i++)
        {
            buesche[i].Menge = mengen[i];
        }
        Engine.TimeScale = 1;
        for (var i = 0; i < AeWerte.Waren; i++)
        {
            Sim.S.Vorrat[i] = 2000;
        }
        var ob = _spiel.Oberflaeche;
        // Kristallader liegt noerdlich der Schlucht: Bruecke steht, Gegend erkundet (sonst sagt das Spiel "Noch nicht erkundet")
        var br = Sim.Bauplan(GebArt.Bruecke, Vector3.Zero, 0, pruefen: false)!;
        br.Fortschritt = 1;
        Sim.FertigFuerProbe(br);
        Sim.Aufdecken(AeKarte.Ader, 14);
        Sim.Aufdecken(AeKarte.Lager, 34); // Platz fuer alle Gebaeude
        // Holzlager: Voraussetzung fuer die Balliste
        Sim.Bauplan(GebArt.Lager2, Sim.Lager!.Pos, 0, pruefen: false);
        Sim.Lager!.Fortschritt = 1;
        Sim.FertigFuerProbe(Sim.Lager);
        await Bilder(3);
        var im = AeOberflaeche.BauGruppen.SelectMany(g => g.Arten).ToList();
        var fehlt = Enum.GetValues<GebArt>().Where(a => a is not (GebArt.Lager1 or GebArt.Lager2) && !im.Contains(a)).ToList();
        Pruefen("jedes Gebaeude steht im Baumenue", fehlt.Count == 0 && im.Count == im.Distinct().Count(), $"{im.Count} Gebaeude in {AeOberflaeche.BauGruppen.Count} Gruppen", immer: true);
        var gesetzt = new Dictionary<GebArt, Gebaeude>();
        foreach (var (art, wo) in Neue)
        {
            var ort = float.IsFinite(wo.X) ? AeKarte.Lager + wo : Sim.S.Quellen.First(q => q.Art == QuelleArt.Ader).Pos;
            var platz = Platz(art, ort);
            if (_gegen)
            {
                // die Gegenprobe prueft nur die Wirkung, das Setzen mit der Maus prueft der normale Lauf
                var d = Sim.Bauplan(art, platz, 0)!;
                d.Geliefert = [.. Sim.W.Gebaeude[art].Kosten];
                d.Fortschritt = 1;
                Sim.FertigFuerProbe(d);
                gesetzt[art] = d;
                continue;
            }
            await Schauen(platz, 24);
            if (!await Waehlen(art))
            {
                continue;
            }
            var vorher = Sim.S.Gebaeude.Count;
            var klick = Schirm(platz, 0);
            Pruefen($"Klickpunkt {AeOberflaeche.GebName(art)} frei", !ob.Anzeigen().Any(f => f.Rahmen.HasPoint(klick)), $"{klick}", immer: true);
            await Maus(MouseButton.Left, Schirm(platz, 0));
            var g = Sim.S.Gebaeude.LastOrDefault();
            Pruefen($"{AeOberflaeche.GebName(art)} ueber das Baumenue gesetzt", Sim.S.Gebaeude.Count == vorher + 1 && g!.Art == art, $"{g?.Art}, Meldung „{Letzte}“", immer: true);
            if (g?.Art == art)
            {
                gesetzt[art] = g;
                // Bauen selbst zeigt die Probe "arbeiter"; hier gleich fertig
                g.Geliefert = [.. Sim.W.Gebaeude[art].Kosten];
                g.Fortschritt = 1;
                Sim.FertigFuerProbe(g);
            }
        }
        // Steinmauer: Anfang und Ende anklicken
        // (freie Strecke von 8 m suchen: die zwei Mauerstuecke stehen 2 m und 6 m hinter dem Anfang)
        var a0 = Platz(GebArt.Steinmauer, AeKarte.Lager + new Vector3(-6, 0, -15), 2, 6);
        if (!_gegen)
        {
            await Schauen(a0 + new Vector3(4, 0, 0), 26);
        }
        if (!_gegen && await Waehlen(GebArt.Steinmauer))
        {
            await Maus(MouseButton.Left, Schirm(a0, 0));
            await Maus(MouseButton.Left, Schirm(Sim.Karte.Auf(a0 + new Vector3(8, 0, 0)), 0));
            var stuecke = Sim.S.Gebaeude.Where(g => g.Art == GebArt.Steinmauer).ToList();
            Pruefen("Steinmauer als Linie gesetzt", stuecke.Count >= 2, $"{stuecke.Count} Stuecke, Meldung „{Letzte}“", immer: true);
            foreach (var g in stuecke)
            {
                g.Geliefert = [.. Sim.W.Gebaeude[g.Art].Kosten];
                g.Fortschritt = 1;
                Sim.FertigFuerProbe(g);
            }
            Pruefen("Steinmauer haelt mehr als doppelt so viel wie die Palisade", Sim.W.Gebaeude[GebArt.Steinmauer].Leben > 2 * Sim.W.Gebaeude[GebArt.Palisade].Leben, $"{Sim.W.Gebaeude[GebArt.Steinmauer].Leben:0} gegen {Sim.W.Gebaeude[GebArt.Palisade].Leben:0}", immer: true);
        }
        ob.BauOffen = false;
        await Schauen(AeKarte.Lager + new Vector3(0, 0, 4), 40);
        await Bilder(3);
        var m = _spiel.Bild.Messen();
        Pruefen("Lager mit allen Gebaeuden haelt die Grenzen (125 000 Dreiecke, 32 Aufrufe)", m.Dreiecke <= 125000 && m.Aufrufe + m.Schattenaufrufe <= 32, $"{m.Dreiecke} Dreiecke, {m.Aufrufe} + {m.Schattenaufrufe} Schatten-Aufrufe", immer: true);
        await Bild("Tag");
        await Einzeln(gesetzt, "Tag");
        var orte = gesetzt.ToDictionary(x => x.Key, x => x.Value.Pos);
        if (_gegen)
        {
            foreach (var g in gesetzt.Values)
            {
                Sim.Abreissen(g);
            }
            var rest = gesetzt.Values.Count(g => Sim.S.Gebaeude.Contains(g));
            Zeile(rest == 0 ? "SPIELPROBE Gegenprobe: alle neuen Gebaeude abgerissen" : $"FEHLER: Gegenprobe Vorbereitung: {rest} Gebaeude stehen noch");
        }
        // Wirkung: Blockhaus, Laterne sofort; der Rest ueber Spielzeit
        Pruefen("Blockhaus gibt 8 Schlafplaetze", Sim.S.Gebaeude.Where(g => g.Fertig && g.Art == GebArt.Blockhaus).Sum(g => Sim.W.Gebaeude[g.Art].Plaetze) == 8, $"{Sim.Plaetze} insgesamt");
        Pruefen("Laternenpfahl gibt Licht", Sim.ImLicht(orte[GebArt.Laternenpfahl] + new Vector3(3, 0, 0)), "3 m daneben");
        var krank = Sim.HeldVon(Beruf.Professor)!; // kein Arbeiter: der koennte schon fest an einem Haus sein
        for (var i = 0; i < AeWerte.Waren; i++)
        {
            Sim.S.Vorrat[i] = 200;
        }
        Sim.S.Vorrat[(int)Gut.Bretter] = Sim.S.Vorrat[(int)Gut.Werkzeug] = Sim.S.Vorrat[(int)Gut.Kristall] = 0;
        var kaputt = Sim.Lager!;
        kaputt.Leben = Sim.W.Gebaeude[kaputt.Art].Leben * 0.5f;
        var (kl, baeume) = (kaputt.Leben, Sim.S.Quellen.Count(q => q.Art == QuelleArt.Baum));
        krank.Leben = 5;
        krank.Huette = -1;
        (krank.Pos, krank.Halten, krank.Tun, krank.Ziel) = (orte[GebArt.Heilerzelt] + new Vector3(3.2f, 0, 0), orte[GebArt.Heilerzelt] + new Vector3(3.2f, 0, 0), Tun.Steht, -1);
        Sim.Statistik.Clear();
        var geheilt = 0f;
        // Uebungsplatz: eine Wache anwerben
        var speer = await Anwerben(Beruf.Speer, 1);
        geheilt = krank.Leben;
        // das Anwerben fuellt den Vorrat; ueber der Obergrenze ruhen Saegewerk und Schmiede (so soll es sein)
        Sim.S.Vorrat[(int)Gut.Bretter] = Sim.S.Vorrat[(int)Gut.Werkzeug] = Sim.S.Vorrat[(int)Gut.Kristall] = 0;
        Sim.Statistik.Clear();
        // genug Arbeiter fuer alle Werkstaetten
        var mehr = await Anwerben(Beruf.Arbeiter, 6);
        Sim.S.Vorrat[(int)Gut.Bretter] = Sim.S.Vorrat[(int)Gut.Werkzeug] = Sim.S.Vorrat[(int)Gut.Kristall] = 0;
        Zeile($"SPIELPROBE {mehr.Count} Arbeiter dazu, Werkstaetten besetzt: {string.Join(" ", Sim.S.Gebaeude.Where(g => AeSim.Huette(g.Art)).Select(g => $"{g.Art}={(g.Arbeiter >= 0 ? "ja" : "nein")}"))}");
        Pruefen("Uebungsplatz macht Wachen staerker", speer.Count > 0 && speer.All(p => p.Geuebt && p.Leben > Sim.W.Leute[Beruf.Speer].Leben), $"{speer.Count} Speerwachen mit Leben {speer.FirstOrDefault()?.Leben:0} (Grundwert {Sim.W.Leute[Beruf.Speer].Leben:0})");
        Engine.TimeScale = 10;
        await Warten(() => false, 90);
        float St(GebArt a) => Sim.Statistik.GetValueOrDefault($"Werkstueck {a}");
        Pruefen("Heilerzelt heilt", Mathf.Max(krank.Leben, geheilt) > 30, $"Leben 5 -> {krank.Leben:0}");
        Pruefen("Werkstatt repariert", kaputt.Leben > kl + 50, $"Lager {kl:0} -> {kaputt.Leben:0}");
        Pruefen("Saegewerk macht Bretter", St(GebArt.Saegewerk) > 0, $"{St(GebArt.Saegewerk)} mal, Vorrat {Sim.S.Vorrat[(int)Gut.Bretter]}");
        Pruefen("Schmiede macht Werkzeug", St(GebArt.Schmiede) > 0, $"{St(GebArt.Schmiede)} mal, Vorrat {Sim.S.Vorrat[(int)Gut.Werkzeug]}");
        Pruefen("Acker bringt Nahrung", St(GebArt.Acker) > 0, $"{St(GebArt.Acker)} Ernten");
        Pruefen("Foerster pflanzt", St(GebArt.Foerster) > 0, $"{St(GebArt.Foerster)} Baeume, vorher {baeume}");
        await Warten(() => Sim.S.Vorrat[(int)Gut.Kristall] > 0, 120);
        Pruefen("Kristallgrube foerdert Lichtkristall", Sim.S.Vorrat[(int)Gut.Kristall] > 0, $"{Sim.S.Vorrat[(int)Gut.Kristall]}");
        // Balliste: eine Echse 18 m entfernt, kein Kaempfer in der Naehe
        foreach (var p in Sim.S.Leute.Where(p => AeSim.Wache(p.Beruf)))
        {
            p.Pos = p.Halten = AeKarte.Lager + new Vector3(8, 0, 14);
        }
        var bo = orte[GebArt.Balliste];
        // Startplatz, der wirklich etwa 20 m entfernt auf dem Wegnetz liegt (Richtung Norden rueckt der Fluss ihn naeher heran)
        var start = Enumerable.Range(0, 24).Select(k => Sim.Wege.Naechster(Sim.Karte.Auf(bo + (new Vector3(Mathf.Cos(k * 0.262f), 0, Mathf.Sin(k * 0.262f)) * 20)))).OrderBy(q => Mathf.Abs(AeSim.Flach(q, bo) - 20)).First();
        var echse = new Wesen { Id = 90001, Art = WesenArt.Echse, Pos = start, Leben = 1000 };
        Sim.S.Wesen.Add(echse);
        Sim.Statistik.Clear();
        await Warten(() => Sim.Statistik.ContainsKey("Schuss Balliste"), 12);
        var weit = Sim.Statistik.GetValueOrDefault("Weite Balliste"); // im Rechenschritt des Schusses gemessen, das Bild danach ist schon Schritte weiter
        Pruefen("Balliste schiesst weiter als der Wachturm (15 m)", weit > 15.5f && echse.Leben <= 1000 - Sim.W.BallisteSchaden, $"erster Schuss auf {weit:0.0} m, Leben 1000 -> {echse.Leben:0}");
        Sim.S.Wesen.Remove(echse);
        Engine.TimeScale = 1;
        if (!_gegen && _aus.Length > 0)
        {
            // Nacht abwarten fuer die Nahaufnahmen im Dunkeln
            Engine.TimeScale = 20;
            await Warten(() => Sim.IstNacht, 900);
            await Warten(() => false, 15);
            Engine.TimeScale = 0.05f;
            await Bild("Nacht");
            await Einzeln(gesetzt, "Nacht");
        }
    }

    private readonly string _aus = OS.GetCmdlineUserArgs() is var a && Array.IndexOf(a, "--aus") is >= 0 and var i && i + 1 < a.Length ? a[i + 1] : "";

    private async Task Einzeln(Dictionary<GebArt, Gebaeude> l, string zeit)
    {
        if (_aus.Length == 0 || _gegen)
        {
            return;
        }
        var ob = _spiel.Oberflaeche;
        ob.Visible = false;
        _spiel.Bild.Auswahl.Clear();
        foreach (var (art, g) in l)
        {
            await Schauen(g.Pos, 13);
            await Bilder(6);
            await Bild($"{zeit}_{art}");
        }
        ob.Visible = true;
    }

    private async Task Bild(string name)
    {
        if (_aus.Length == 0 || _gegen)
        {
            return;
        }
        await Bilder(2);
        using var img = GetViewport().GetTexture().GetImage();
        if (img.SavePng($"{_aus}/bauten_{name}.png") is var e && e != Error.Ok)
        {
            Pruefen("Bild gespeichert", false, $"{_aus}/bauten_{name}.png: {e}", immer: true);
        }
    }

    /// <summary>Baumenue oeffnen, Gruppe und Gebaeude mit der Maus anklicken.</summary>
    private async Task<bool> Waehlen(GebArt art)
    {
        var name = AeOberflaeche.GebName(art);
        if (!_spiel.Oberflaeche.BauOffen && !await Druecken("Bauen", genau: true))
        {
            return false;
        }
        var gruppe = AeOberflaeche.BauGruppen.First(g => g.Arten.Contains(art)).Name;
        if (!await Druecken(gruppe, genau: true))
        {
            return false;
        }
        if (art is GebArt.Saegewerk or GebArt.Acker or GebArt.Blockhaus or GebArt.Laternenpfahl or GebArt.Balliste)
        {
            await Bild($"Menue_{gruppe.Replace(' ', '_')}");
        }
        MenuePruefen(gruppe);
        return await Druecken(name + " (", genau: false);
    }

    private readonly HashSet<string> _menue = [];

    /// <summary>Kein Knopf und kein Text des Baumenues ragt aus dem Bild oder ueber einen anderen Knopf.</summary>
    private void MenuePruefen(string gruppe)
    {
        if (!_menue.Add(gruppe))
        {
            return;
        }
        var schirm = _spiel.Oberflaeche.GetViewport().GetVisibleRect();
        var knoepfe = Knoepfe().ToList();
        var raus = knoepfe.Where(k => !schirm.Encloses(k.GetGlobalRect())).Select(k => k.Text).ToList();
        var ueber = (from x in knoepfe from y in knoepfe where x.GetInstanceId() < y.GetInstanceId() && x.GetGlobalRect().Grow(-1).Intersects(y.GetGlobalRect().Grow(-1)) select $"{x.Text}/{y.Text}").ToList();
        var texte = _spiel.Oberflaeche.FindChildren("*", "Label", true, false).Cast<Label>().Where(l => l.IsVisibleInTree() && l.Text.Length > 0 && !schirm.Encloses(l.GetGlobalRect())).Select(l => l.Text).ToList();
        raus.AddRange(_spiel.Oberflaeche.Anzeigen().Where(f => !schirm.Grow(-3).Encloses(f.Rahmen)).Select(f => $"Tafel {f.Name} {f.Rahmen}"));
        Pruefen($"Baumenue {gruppe}: nichts abgeschnitten, nichts uebereinander", raus.Count + ueber.Count + texte.Count == 0, $"{knoepfe.Count} Knoepfe; {string.Join(", ", raus.Concat(ueber).Concat(texte))}", immer: true);
    }

    private IEnumerable<Button> Knoepfe() => _spiel.Oberflaeche.FindChildren("*", "Button", true, false).Cast<Button>().Where(k => k.IsVisibleInTree() && k.Text.Length > 0);

    private async Task<bool> Druecken(string text, bool genau)
    {
        await Bilder(2);
        var k = Knoepfe().FirstOrDefault(k => genau ? k.Text == text : k.Text.StartsWith(text, StringComparison.Ordinal));
        if (k is null || k.Disabled)
        {
            Zeile($"FEHLER: Knopf „{text}“ {(k is null ? "fehlt" : "ist gesperrt")}; sichtbar: {string.Join(", ", Knoepfe().Select(k => k.Text))}");
            return false;
        }
        await Maus(MouseButton.Left, k.GetGlobalRect().GetCenter());
        await Bilder(1);
        return true;
    }

    /// <summary>Naechster erlaubter Platz um den Ort.</summary>
    private Vector3 Platz(GebArt art, Vector3 ort, params float[] dazu)
    {
        for (var r = 0f; r < 22; r += 1)
        {
            for (var w = 0f; w < 6.2f; w += 0.4f)
            {
                var q = Sim.Karte.Auf(ort + (new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w)) * r));
                if (Sim.Bauverbot(art, q) is null && dazu.All(d => Sim.Bauverbot(art, Sim.Karte.Auf(q + new Vector3(d, 0, 0))) is null))
                {
                    return q;
                }
            }
        }
        var warum = new Dictionary<string, int>();
        for (var x = -22; x <= 22; x += 2)
        {
            for (var z = -22; z <= 22; z += 2)
            {
                var g = Sim.Bauverbot(art, Sim.Karte.Auf(ort + new Vector3(x, 0, z))) ?? "frei";
                warum[g] = warum.GetValueOrDefault(g) + 1;
            }
        }
        throw new InvalidOperationException($"kein Platz fuer {art}: {string.Join(", ", warum.Select(x => $"{x.Key} {x.Value}"))}");
    }

    // ---------------- AE-60: Figuren ruckeln (mit --fixed-fps 60 starten, dann ist jedes Bild genau 1/60 s)
    /// <summary>Misst am gezeichneten Bild (Stellung in der MultiMesh), wie weit laufende Figuren je Bild springen; erst glatt, dann wie TP1.</summary>
    private async Task Ruckeln()
    {
        Engine.TimeScale = 1;
        var alle = Sim.S.Leute.Where(p => !p.Umgefallen).ToList();
        var ort = AeKarte.Lager + new Vector3(0, 0, 8);
        await Schauen(ort, 26);
        var echse = new Wesen { Id = 90001, Art = WesenArt.Echse, Pos = Sim.Wege.Naechster(Sim.Karte.Auf(AeKarte.Lager + new Vector3(18, 0, 6))), Leben = 5000 };
        Sim.S.Wesen.Add(echse);
        var werte = new List<(float Stehen, float Sprung)>();
        GetViewport().Disable3D = true; // gemessen wird die Stellung in der MultiMesh, nicht das Bild
        foreach (var alt in new[] { false, true })
        {
            _spiel.RuckelnFuerProbe = alt;
            Sim.Befehl(alle, ort + new Vector3(alt ? -14 : 12, 0, 2), null, null, null, null);
            await Bilder(20);
            var vor = new Dictionary<int, Vector3>();
            var schritte = new List<float>();
            var dreh = new List<float>();
            for (var b = 0; b < 120; b++)
            {
                await Bilder(1);
                var mm = _spiel.Bild.LeuteBild;
                var sicht = Sim.S.Leute.Where(p => !p.Umgefallen).ToList();
                for (var i = 0; i < sicht.Count; i++)
                {
                    var p = sicht[i];
                    var o = mm.GetInstanceTransform(i).Origin with { Y = 0 };
                    if (vor.TryGetValue(p.Id, out var v) && p.Laeuft)
                    {
                        schritte.Add(o.DistanceTo(v));
                    }
                    if (p.Laeuft)
                    {
                        vor[p.Id] = o;
                    }
                    else
                    {
                        vor.Remove(p.Id);
                    }
                }
            }
            if (schritte.Count < 200)
            {
                Zeile($"FEHLER: Ruckeln: nur {schritte.Count} Messwerte");
                return;
            }
            var mittel = schritte.Average();
            var steht = schritte.Count(x => x < mittel * 0.2f) * 100f / schritte.Count;
            var sprung = schritte.Max() / mittel;
            werte.Add((steht, sprung));
            Zeile($"MESS Ruckeln {(alt ? "alter Stand (TP1)" : "neu")}: {schritte.Count} Bilder-Schritte, je Bild im Mittel {mittel * 100:0.0} cm, groesster {schritte.Max() * 100:0.0} cm ({sprung:0.0}-faches), Bilder ohne Bewegung {steht:0} %");
        }
        Zeile($"SPIELPROBE Bildtakt {1 / GetProcessDeltaTime():0} je Sekunde");
        Pruefen("Figuren laufen gleichmaessig", werte[0].Stehen < 5 && werte[0].Sprung < 2, $"ohne Bewegung {werte[0].Stehen:0} %, groesster Sprung {werte[0].Sprung:0.0}-fach", immer: true);
        Zeile(werte[1].Stehen > 50 && werte[1].Sprung > 4 ? $"SPIELPROBE Gegenprobe alter Stand: rot wie verlangt (ohne Bewegung {werte[1].Stehen:0} %, Sprung {werte[1].Sprung:0.0}-fach)" : "FEHLER: Gegenprobe Ruckeln: alter Stand gruen");
    }

    // ---------------- ARK-86: alles, was die Maus kann, mit nachgestelltem Controller (mit --fixed-fps 60 starten)
    private static void Stick(JoyAxis x, JoyAxis y, Vector2 v)
    {
        ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = x, AxisValue = v.X });
        ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = y, AxisValue = v.Y });
    }

    private async Task Knopf(JoyButton k, bool? nur = null)
    {
        if (nur != false)
        {
            ArkadeFesthalten.Senden(new InputEventJoypadButton { Device = 0, ButtonIndex = k, Pressed = true });
            await Bilder(2);
        }
        if (nur != true)
        {
            ArkadeFesthalten.Senden(new InputEventJoypadButton { Device = 0, ButtonIndex = k, Pressed = false });
            await Bilder(2);
        }
    }

    /// <summary>Fuehrt den Zeiger nur mit dem linken Stick an den Ort.</summary>
    private async Task<bool> Hin(Vector2 ziel)
    {
        for (var i = 0; i < 400; i++)
        {
            var d = ziel - _spiel.Steuerung.Zeiger;
            if (d.Length() < 3)
            {
                break;
            }
            var stark = Mathf.Clamp(Mathf.Sqrt(d.Length() / 60), 0.18f, 1);
            Stick(JoyAxis.LeftX, JoyAxis.LeftY, d.Normalized() * 1 * (0.2f + (0.8f * stark)));
            await Bilder(1);
        }
        Stick(JoyAxis.LeftX, JoyAxis.LeftY, Vector2.Zero);
        await Bilder(2);
        return _spiel.Steuerung.Zeiger.DistanceTo(ziel) < 8;
    }

    private async Task<bool> KnopfPerZeiger(string text)
    {
        await Bilder(2);
        var k = Knoepfe().FirstOrDefault(k => k.Text.StartsWith(text, StringComparison.Ordinal) && !k.Disabled);
        if (k is null || !await Hin(k.GetGlobalRect().GetCenter()))
        {
            return false;
        }
        await Knopf(JoyButton.A);
        return true;
    }

    private async Task Controller()
    {
        var st = _spiel.Steuerung;
        st.AlterControllerFuerProbe = _gegen;
        if (_gegen)
        {
            // Stand TP1: Baumenue und Feldbuch hatten keinen Controllerknopf
            foreach (var aufgabe in new[] { ArkadeBelegung.Kraefte, ArkadeBelegung.Ausruestung })
            {
                foreach (var e in InputMap.ActionGetEvents(aufgabe).Where(e => e is InputEventJoypadButton))
                {
                    InputMap.ActionEraseEvent(aufgabe, e);
                }
            }
        }
        // mit --touch wie am Tablet: ein Modell, das Godot auf Android nicht beim Namen kennt (ARK-86a)
        var tablet = OS.GetCmdlineUserArgs().Contains("--touch");
        ArkadeEingabe.EchtesGamepadFuerProbe = _ => !tablet;
        ArkadeEingabe.AndroidFuerProbe = tablet;
        for (var achse = JoyAxis.LeftX; achse <= JoyAxis.TriggerRight; achse++)
        {
            // ein echter Controller meldet seine Achsen zuerst in Ruhe
            ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = achse, AxisValue = 0 });
        }
        Engine.TimeScale = 1;
        for (var i = 0; i < AeWerte.Waren; i++)
        {
            Sim.S.Vorrat[i] = 500;
        }
        Sim.Aufdecken(AeKarte.Lager, 30);
        if (_aus.Length == 0)
        {
            GetViewport().Disable3D = true;
        }
        // 1. Zeiger: sichtbar, acht Richtungen, auch genau hoch und runter
        var falsch = new List<string>();
        for (var k = 0; k < 24; k++)
        {
            await Hin(new Vector2(640, 360));
            var soll = Vector2.FromAngle(k * Mathf.Pi / 12);
            var vor = st.Zeiger;
            Stick(JoyAxis.LeftX, JoyAxis.LeftY, soll);
            await Bilder(12);
            Stick(JoyAxis.LeftX, JoyAxis.LeftY, Vector2.Zero);
            await Bilder(2);
            var ist = st.Zeiger - vor;
            if (ist.Length() < 60 || Mathf.Abs(Mathf.RadToDeg(ist.AngleTo(soll))) > 2)
            {
                falsch.Add($"{k * 15} Grad: {ist}");
            }
        }
        Pruefen("Zeiger geht rundum (24 Richtungen), auch genau hoch und runter", falsch.Count == 0, falsch.Count == 0 ? "Abweichung unter 2 Grad" : string.Join(", ", falsch), immer: true);
        Pruefen("Zeiger ist zu sehen", st.ZeigerRahmen is { } zr && zr.Position.DistanceTo(st.Zeiger) < 1, $"{st.ZeigerRahmen}");
        var geraet = _spiel.GetNode<ArkadeGeraet>("Geraet");
        Pruefen("Spiel bleibt auf Controller", geraet.Jetzt == ArkadeGeraet.Art.Controller, $"{geraet.Jetzt}", immer: true);
        // 2. waehlen, dazu waehlen, Rahmen ziehen
        var leute = Sim.S.Leute.Where(p => p.Beruf == Beruf.Arbeiter).Take(2).ToList();
        _spiel.Pausiert = true;
        for (var i = 0; i < leute.Count; i++)
        {
            leute[i].Pos = Sim.Karte.Auf(AeKarte.Lager + new Vector3(-3 + (i * 6), 0, 7));
            leute[i].Halten = leute[i].Pos;
        }
        await Schauen(AeKarte.Lager + new Vector3(0, 0, 8), 24);
        await Hin(Schirm(leute[0].Pos));
        await Knopf(JoyButton.A);
        Pruefen("A waehlt eine Person", _spiel.Bild.Auswahl.SetEquals([leute[0].Id]), string.Join(",", _spiel.Bild.Auswahl), immer: true);
        await Hin(Schirm(leute[1].Pos));
        await Knopf(JoyButton.LeftShoulder, true);
        await Knopf(JoyButton.A);
        await Knopf(JoyButton.LeftShoulder, false);
        Pruefen("LB + A waehlt dazu", _spiel.Bild.Auswahl.IsSupersetOf(leute.Select(p => p.Id)), string.Join(",", _spiel.Bild.Auswahl));
        _spiel.Bild.Auswahl.Clear();
        var (a, b) = (Schirm(leute[0].Pos), Schirm(leute[1].Pos));
        await Hin(new Vector2(Mathf.Min(a.X, b.X) - 40, Mathf.Min(a.Y, b.Y) - 40));
        await Knopf(JoyButton.A, true);
        await Hin(new Vector2(Mathf.Max(a.X, b.X) + 40, Mathf.Max(a.Y, b.Y) + 40));
        await Bild("Rahmen");
        await Knopf(JoyButton.A, false);
        Pruefen("A halten und ziehen waehlt mehrere", _spiel.Bild.Auswahl.IsSupersetOf(leute.Select(p => p.Id)), $"{_spiel.Bild.Auswahl.Count} gewaehlt");
        // 3. Befehl
        _spiel.Bild.Auswahl.Clear();
        _spiel.Bild.Auswahl.Add(leute[0].Id);
        var wohin = Sim.Karte.Auf(AeKarte.Lager + new Vector3(2, 0, 12));
        await Hin(Schirm(wohin, 0));
        await Knopf(JoyButton.X);
        Pruefen("X gibt den Befehl", leute[0].Tun == Tun.Geht && AeSim.Flach(leute[0].ZielPos, wohin) < 2, $"{leute[0].Tun}, {AeSim.Flach(leute[0].ZielPos, wohin):0.0} m daneben", immer: true);
        // 4. Karte: schieben, drehen, neigen, zoomen, ganze Karte
        var (f, dr, ne, ab) = (st.Fokus, st.Dreh, st.Neigung, st.ZielAbstand);
        Stick(JoyAxis.RightX, JoyAxis.RightY, new Vector2(0, 1));
        await Bilder(20);
        Stick(JoyAxis.RightX, JoyAxis.RightY, Vector2.Zero);
        await Bilder(2);
        Pruefen("rechter Stick schiebt die Karte gerade", st.Fokus.Z - f.Z > 2 && Mathf.Abs(st.Fokus.X - f.X) < 0.1f, $"{st.Fokus - f}", immer: true);
        await Knopf(JoyButton.RightStick, true);
        Stick(JoyAxis.RightX, JoyAxis.RightY, new Vector2(0.8f, -0.8f));
        await Bilder(20);
        Stick(JoyAxis.RightX, JoyAxis.RightY, Vector2.Zero);
        await Knopf(JoyButton.RightStick, false);
        Pruefen("rechter Stick gedrueckt dreht und neigt", Mathf.Abs(st.Dreh - dr) > 10 && Mathf.Abs(st.Neigung - ne) > 3, $"Dreh {dr:0} -> {st.Dreh:0}, Neigung {ne:0} -> {st.Neigung:0}");
        (st.Dreh, st.Neigung) = (dr, ne);
        foreach (var (achse, wort) in new[] { (JoyAxis.TriggerLeft, "LT weiter weg"), (JoyAxis.TriggerRight, "RT naeher") })
        {
            var z0 = st.ZielAbstand;
            ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = achse, AxisValue = 1 });
            await Bilder(15);
            ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = achse, AxisValue = 0 });
            await Bilder(2);
            Pruefen(wort, achse == JoyAxis.TriggerLeft ? st.ZielAbstand > z0 + 2 : st.ZielAbstand < z0 - 2, $"{z0:0} -> {st.ZielAbstand:0}", immer: true);
        }
        await Knopf(JoyButton.LeftStick);
        Pruefen("LS zeigt die ganze Karte", st.ZielAbstand > 80, $"{st.ZielAbstand:0}", immer: true);
        await Knopf(JoyButton.LeftStick);
        // 5. Baumenue: Steuerkreuz oben, Gruppe, Gebaeude mit dem Zeiger, setzen; B bricht ab; Mauer als Linie; LB baut mehrere
        _spiel.Bild.Auswahl.Clear();
        await Knopf(JoyButton.DpadUp);
        Pruefen("Steuerkreuz oben oeffnet das Baumenue", _spiel.Oberflaeche.BauOffen, $"{_spiel.Oberflaeche.BauOffen}");
        _spiel.Oberflaeche.BauOffen = true;
        await Bilder(2);
        var platz = Platz(GebArt.Saegewerk, AeKarte.Lager + new Vector3(-9, 0, 8));
        await Schauen(platz, 26);
        var menue = await KnopfPerZeiger("Handwerk") && await KnopfPerZeiger("Sägewerk (");
        await Hin(Schirm(platz, 0));
        await Bild("Setzen");
        await Knopf(JoyButton.A);
        Pruefen("Gebaeude mit dem Zeiger waehlen und setzen", menue && Sim.S.Gebaeude.Any(g => g.Art == GebArt.Saegewerk), $"Menue {menue}", immer: true);
        _spiel.Oberflaeche.BauOffen = true;
        await Bilder(2);
        await KnopfPerZeiger("Leute");
        await KnopfPerZeiger("Zelt (");
        await Knopf(JoyButton.LeftShoulder, true);
        foreach (var k in new[] { 0, 1 })
        {
            var q = Platz(GebArt.Zelt, AeKarte.Lager + new Vector3(8 + (k * 5), 0, 9));
            await Schauen(q, 26);
            await Hin(Schirm(q, 0));
            await Knopf(JoyButton.A);
        }
        await Knopf(JoyButton.LeftShoulder, false);
        var zelte = Sim.S.Gebaeude.Count(g => g.Art == GebArt.Zelt);
        Pruefen("LB gehalten baut mehrere hintereinander", zelte == 2, $"{zelte} Zelte");
        await Knopf(JoyButton.B);
        var vorB = Sim.S.Gebaeude.Count;
        await Hin(new Vector2(700, 300));
        await Knopf(JoyButton.A);
        Pruefen("B bricht das Setzen ab", Sim.S.Gebaeude.Count == vorB, $"{Sim.S.Gebaeude.Count - vorB} danach gesetzt", immer: true);
        _spiel.Oberflaeche.BauOffen = true;
        await Bilder(2);
        await KnopfPerZeiger("Schutz");
        await KnopfPerZeiger("Palisade (");
        var m0 = Platz(GebArt.Palisade, AeKarte.Lager + new Vector3(-6, 0, 16), 2, 6);
        await Schauen(m0 + new Vector3(4, 0, 0), 26);
        await Hin(Schirm(m0, 0));
        await Knopf(JoyButton.A);
        await Hin(Schirm(Sim.Karte.Auf(m0 + new Vector3(8, 0, 0)), 0));
        await Knopf(JoyButton.A);
        Pruefen("Mauer als Linie", Sim.S.Gebaeude.Count(g => g.Art == GebArt.Palisade) >= 2, $"{Sim.S.Gebaeude.Count(g => g.Art == GebArt.Palisade)} Stuecke", immer: true);
        // 6. Knoepfe am Gebaeude, Tipp unter dem Zeiger, Feldbuch, Faehigkeiten, Pause, Uebersicht
        await Schauen(Sim.Lager!.Pos, 26);
        await Hin(Schirm(Sim.Lager.Pos, 1));
        await Knopf(JoyButton.A);
        var ausb = Sim.S.Ausbildung.Count;
        await KnopfPerZeiger("Arbeiter");
        Pruefen("Lager waehlen und anwerben", Sim.S.Ausbildung.Count > ausb, $"{Sim.S.Ausbildung.Count} in Ausbildung", immer: true);
        await Knopf(JoyButton.DpadRight);
        Pruefen("Steuerkreuz rechts oeffnet das Feldbuch", _spiel.Oberflaeche.FeldbuchOffen, $"{_spiel.Oberflaeche.FeldbuchOffen}");
        if (_spiel.Oberflaeche.FeldbuchOffen)
        {
            await KnopfPerZeiger("Schließen");
            Pruefen("Feldbuch mit dem Zeiger schliessen", !_spiel.Oberflaeche.FeldbuchOffen, "", immer: true);
        }
        var held = Sim.HeldVon(Beruf.Kartografin)!;
        await Hin(new Vector2(800, 300));
        await Knopf(JoyButton.RightShoulder);
        Pruefen("RB spaeht", held.Faehigkeit > 0, $"Wartezeit {held.Faehigkeit:0}", immer: true);
        var pause = _spiel.Pausiert;
        await Knopf(JoyButton.Back);
        Pruefen("Back schaltet die Pause um", _spiel.Pausiert != pause, "", immer: true);
        await Knopf(JoyButton.Start);
        var offen = _spiel.Oberflaeche.PauseOffen;
        await Bild("Pause");
        await KnopfPerZeiger("Weiter");
        Pruefen("Start oeffnet die Uebersicht, „Weiter“ mit dem Zeiger schliesst sie", offen && !_spiel.Oberflaeche.PauseOffen, $"offen {offen}, danach {_spiel.Oberflaeche.PauseOffen}", immer: true);
        // 7. zurueck zur Maus: Zeiger weg
        ArkadeFesthalten.Senden(new InputEventMouseMotion { Position = new Vector2(500, 300), GlobalPosition = new Vector2(500, 300), Relative = new Vector2(5, 0) });
        await Bilder(3);
        Pruefen("Maus bewegt: Controller-Zeiger verschwindet", st.ZeigerRahmen is null && !st.ControllerZeiger, "", immer: true);
    }

    // ---------------- ARK-86a: alles, was die Maus kann, nur mit Fingern (mit --touch und --fixed-fps 60 starten)
    private async Task Tipp(int nr, Vector2 ort, bool unten)
    {
        ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = nr, Position = ort, Pressed = unten });
        await Bilder(2);
    }

    private async Task Tippen(Vector2 ort)
    {
        await Tipp(0, ort, true);
        await Tipp(0, ort, false);
        await Bilder(2);
    }

    /// <summary>Finger liegen schon; jeder zieht von seinem Ort zu seinem Ziel.</summary>
    private async Task Ziehen(params (Vector2 Von, Vector2 Nach)[] wege)
    {
        const int schritte = 12;
        for (var i = 1; i <= schritte; i++)
        {
            for (var f = 0; f < wege.Length; f++)
            {
                var (von, nach) = wege[f];
                ArkadeFesthalten.Senden(new InputEventScreenDrag { Index = f, Position = von.Lerp(nach, i / (float)schritte), Relative = (nach - von) / schritte });
            }
            await Bilder(1);
        }
    }

    private async Task Zwei((Vector2 Von, Vector2 Nach) a, (Vector2 Von, Vector2 Nach) b)
    {
        await Tipp(0, a.Von, true);
        await Tipp(1, b.Von, true);
        await Ziehen(a, b);
        await Tipp(1, b.Nach, false);
        await Tipp(0, a.Nach, false);
    }

    private async Task<bool> TippKnopf(string text)
    {
        await Bilder(2);
        var k = Knoepfe().FirstOrDefault(k => k.Text.StartsWith(text, StringComparison.Ordinal) && !k.Disabled);
        if (k is null)
        {
            return false;
        }
        var flaeche = GetViewport().GetVisibleRect();
        if (!flaeche.Encloses(k.GetGlobalRect()))
        {
            Zeile($"FEHLER: Knopf „{text}“ ragt aus dem Bild: {k.GetGlobalRect()} in {flaeche.Size}");
        }
        if (!_spiel.Oberflaeche.PauseOffen && !_spiel.Oberflaeche.FeldbuchOffen)
        {
            foreach (var u in _spiel.Oberflaeche.Ueberdeckt())
            {
                Zeile($"FEHLER: vor „{text}“ liegen zwei Tafeln uebereinander: {u}");
            }
        }
        await Tippen(k.GetGlobalRect().GetCenter());
        await Bilder(2);
        return true;
    }

    private async Task Finger()
    {
        var st = _spiel.Steuerung;
        st.AlterFingerFuerProbe = _gegen;
        Engine.TimeScale = 1;
        for (var i = 0; i < AeWerte.Waren; i++)
        {
            Sim.S.Vorrat[i] = 500;
        }
        Sim.Aufdecken(AeKarte.Lager, 30);
        if (_aus.Length == 0)
        {
            GetViewport().Disable3D = true;
        }
        _spiel.Pausiert = true;
        var leute = Sim.S.Leute.Where(p => p.Beruf == Beruf.Arbeiter).Take(2).ToList();
        for (var i = 0; i < leute.Count; i++)
        {
            leute[i].Pos = Sim.Karte.Auf(AeKarte.Lager + new Vector3(-3 + (i * 6), 0, 7));
            leute[i].Halten = leute[i].Pos;
        }
        var mitte = AeKarte.Lager + new Vector3(0, 0, 8);
        await Schauen(mitte, 24);
        // 1. waehlen, Befehl, dazu waehlen, aufheben, Rahmen
        await Tippen(Schirm(leute[0].Pos));
        Pruefen("Tippen waehlt eine Person", _spiel.Bild.Auswahl.SetEquals([leute[0].Id]), string.Join(",", _spiel.Bild.Auswahl), immer: true);
        var wohin = Sim.Karte.Auf(AeKarte.Lager + new Vector3(2, 0, 12));
        await Tippen(Schirm(wohin, 0));
        Pruefen("danach Tippen gibt den Befehl, Auswahl bleibt", leute[0].Tun == Tun.Geht && AeSim.Flach(leute[0].ZielPos, wohin) < 2 && _spiel.Bild.Auswahl.Count == 1, $"{leute[0].Tun}, {_spiel.Bild.Auswahl.Count} gewaehlt");
        _spiel.Bild.Auswahl.Clear();
        await Tippen(Schirm(leute[0].Pos));
        var dazu = await TippKnopf("Dazu wählen");
        await Bild("Finger_Auswahl");
        await Tippen(Schirm(leute[1].Pos));
        Pruefen("„Dazu waehlen“ nimmt eine zweite Person dazu", dazu && _spiel.Bild.Auswahl.IsSupersetOf(leute.Select(p => p.Id)), string.Join(",", _spiel.Bild.Auswahl));
        var weg = await TippKnopf("Auswahl aufheben");
        Pruefen("„Auswahl aufheben“", weg && _spiel.Bild.Auswahl.Count == 0, $"Knopf {weg}, {_spiel.Bild.Auswahl.Count} gewaehlt", immer: true);
        var (a, b) = (Schirm(leute[0].Pos), Schirm(leute[1].Pos));
        var r = new Rect2(a, Vector2.Zero).Expand(b).Grow(40);
        _spiel.Bild.Auswahl.Clear();
        await Tipp(0, r.Position, true);
        await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout);
        await Ziehen((r.Position, r.End));
        await Tipp(0, r.End, false);
        Pruefen("lange halten und ziehen waehlt mehrere", _spiel.Bild.Auswahl.IsSupersetOf(leute.Select(p => p.Id)), $"{_spiel.Bild.Auswahl.Count} gewaehlt", immer: true);
        // 2. Karte
        await TippKnopf("Auswahl aufheben");
        await Schauen(mitte, 24);
        var m = GetViewport().GetVisibleRect().Size / 2;
        var f = st.Fokus;
        await Tipp(0, m, true);
        await Ziehen((m, m + new Vector2(-150, 0)));
        await Tipp(0, m + new Vector2(-150, 0), false);
        Pruefen("ein Finger schiebt die Karte", st.Fokus.X - f.X > 2, $"{st.Fokus - f}", immer: true);
        var z0 = st.ZielAbstand;
        await Zwei((m + new Vector2(-50, 0), m + new Vector2(-150, 0)), (m + new Vector2(50, 0), m + new Vector2(150, 0)));
        Pruefen("zwei Finger auseinander: naeher", st.ZielAbstand < z0 - 5, $"{z0:0} -> {st.ZielAbstand:0}", immer: true);
        for (var i = 0; i < 2; i++)
        {
            await Zwei((m + new Vector2(-240, 0), m + new Vector2(-50, 0)), (m + new Vector2(240, 0), m + new Vector2(50, 0)));
        }
        Pruefen("zwei Finger zusammen: bis zur ganzen Karte", st.ZielAbstand > 80, $"{st.ZielAbstand:0}", immer: true);
        var (dr, ne) = (st.Dreh, st.Neigung);
        await Zwei((m + new Vector2(-100, 0), m + new Vector2(-70, -70)), (m + new Vector2(100, 0), m + new Vector2(70, 70)));
        Pruefen("zwei Finger verdrehen: Karte dreht", Mathf.Abs(st.Dreh - dr) > 30, $"{dr:0} -> {st.Dreh:0}");
        await Zwei((m + new Vector2(-100, 0), m + new Vector2(-100, -100)), (m + new Vector2(100, 0), m + new Vector2(100, -100)));
        Pruefen("zwei Finger gemeinsam hoch: Karte neigt", Mathf.Abs(st.Neigung - ne) > 10, $"{ne:0} -> {st.Neigung:0}");
        (st.Dreh, st.Neigung) = (dr, ne);
        // 3. bauen
        var bauen = await TippKnopf("Bauen") && await TippKnopf("Handwerk") && await TippKnopf("Sägewerk (");
        var platz = Platz(GebArt.Saegewerk, AeKarte.Lager + new Vector3(-9, 0, 8));
        await Schauen(platz, 26);
        await Tipp(0, m + new Vector2(150, 60), true);
        await Ziehen((m + new Vector2(150, 60), Schirm(platz, 0)));
        var nochNicht = Sim.S.Gebaeude.All(g => g.Art != GebArt.Saegewerk);
        await Bild("Finger_Setzen");
        await Tipp(0, Schirm(platz, 0), false);
        var werk = Sim.S.Gebaeude.FirstOrDefault(g => g.Art == GebArt.Saegewerk);
        Pruefen("Vorschau mit dem Finger ziehen, Loslassen setzt", bauen && nochNicht && werk is not null && AeSim.Flach(werk.Pos, platz) < 1, $"Menue {bauen}, vorher nichts {nochNicht}, {(werk is null ? "nichts gesetzt" : $"{AeSim.Flach(werk.Pos, platz):0.0} m daneben")}");
        await TippKnopf("Abbrechen");
        if (Knoepfe().All(k => !k.Text.StartsWith("Leute", StringComparison.Ordinal)))
        {
            await TippKnopf("Bauen");
        }
        await TippKnopf("Leute");
        await TippKnopf("Zelt (");
        await TippKnopf("Mehrere setzen");
        for (var k = 0; k < 2; k++)
        {
            var q = Platz(GebArt.Zelt, AeKarte.Lager + new Vector3(8 + (k * 5), 0, 9));
            await Schauen(q, 26);
            await Tippen(Schirm(q, 0));
        }
        var zelte = Sim.S.Gebaeude.Count(g => g.Art == GebArt.Zelt);
        Pruefen("„Mehrere setzen“ baut hintereinander", zelte == 2, $"{zelte} Zelte", immer: true);
        var ab = await TippKnopf("Abbrechen");
        Pruefen("„Abbrechen“ beendet das Setzen", ab && !st.TippenWaehlt, $"{ab}", immer: true);
        if (Knoepfe().All(k => !k.Text.StartsWith("Schutz", StringComparison.Ordinal)))
        {
            await TippKnopf("Bauen");
        }
        await TippKnopf("Schutz");
        await TippKnopf("Palisade (");
        var m0 = Platz(GebArt.Palisade, AeKarte.Lager + new Vector3(-6, 0, 16), 2, 6);
        await Schauen(m0 + new Vector3(4, 0, 0), 26);
        await Tippen(Schirm(m0, 0));
        await Tippen(Schirm(Sim.Karte.Auf(m0 + new Vector3(8, 0, 0)), 0));
        var stuecke = Sim.S.Gebaeude.Count(g => g.Art == GebArt.Palisade);
        Pruefen("Mauer als Linie", stuecke >= 2, $"{stuecke} Stuecke");
        // 4. Knoepfe
        await TippKnopf("Schließen");
        await Schauen(Sim.Lager!.Pos, 26);
        await Tippen(Schirm(Sim.Lager.Pos, 1));
        var n = Sim.S.Ausbildung.Count;
        await Bild("Finger_Lager");
        await TippKnopf("Arbeiter");
        Pruefen("Lager antippen und anwerben", Sim.S.Ausbildung.Count > n, $"{Sim.S.Ausbildung.Count} in Ausbildung", immer: true);
        Pruefen("Tippen auf einen Knopf trifft nicht die Karte", _spiel.Bild.GewaehltesGebaeude == Sim.Lager.Id, $"{_spiel.Bild.GewaehltesGebaeude}", immer: true);
        await TippKnopf("Feldbuch");
        var buch = _spiel.Oberflaeche.FeldbuchOffen;
        await TippKnopf("Schließen");
        Pruefen("Feldbuch auf und zu", buch && !_spiel.Oberflaeche.FeldbuchOffen, $"{buch}", immer: true);
        var held = Sim.HeldVon(Beruf.Kartografin)!;
        await TippKnopf("Spähen");
        Pruefen("Spaehen", held.Faehigkeit > 0, $"Wartezeit {held.Faehigkeit:0}", immer: true);
        var pause = _spiel.Pausiert;
        await TippKnopf("Pause");
        Pruefen("Pause-Knopf", _spiel.Pausiert != pause, "", immer: true);
        await TippKnopf("Übersicht");
        var offen = _spiel.Oberflaeche.PauseOffen;
        await Bild("Finger_Uebersicht");
        await TippKnopf("Weiter");
        Pruefen("Uebersicht auf und mit „Weiter“ zu", offen && !_spiel.Oberflaeche.PauseOffen, $"{offen}", immer: true);
    }

    // ---------------- Belastung (27.12.2026: ein Durchlauf brach einmal mit "malloc(): unsorted double linked list corrupted" ab). Mit
    // MALLOC_CHECK_=3 und libc_malloc_debug starten; ein Speicherfehler beendet das Programm, bevor "Ende" im Protokoll steht.
    private async Task SpeicherWege()
    {
        var r = new RandomNumberGenerator { Seed = 5 };
        GetViewport().Disable3D = true;
        var (backen, suchen) = (0, 0);
        var t0 = Time.GetTicksMsec();
        while (Time.GetTicksMsec() - t0 < 90000)
        {
            var mitte = Sim.Karte.Auf(AeKarte.Lager + new Vector3(r.RandfRange(-30, 30), 0, r.RandfRange(-20, 20)));
            if (r.Randf() < 0.7f)
            {
                Sim.Wege.Kreis($"belastung{r.RandiRange(0, 30)}", mitte, r.RandfRange(0.6f, 3));
            }
            else
            {
                Sim.Wege.Weg($"belastung{r.RandiRange(0, 30)}");
            }
            Sim.Wege.Backen();
            backen++;
            for (var i = 0; i < 40; i++, suchen++)
            {
                Sim.Wege.Suche(mitte, AeKarte.Lager + new Vector3(r.RandfRange(-40, 40), 0, r.RandfRange(-40, 40)));
            }
            await Bilder(1);
        }
        Pruefen("Wegnetz unter Last", backen > 100, $"{backen} mal gebacken, {suchen} Wege gesucht", immer: true);
    }

    private async Task SpeicherBild()
    {
        var n = 0;
        var t0 = Time.GetTicksMsec();
        while (Time.GetTicksMsec() - t0 < 90000)
        {
            await Bilder(1);
            // wie die Bildpruefungen der Durchlauf-Probe: Bild holen, verdoppeln, nichts selbst freigeben (das macht der Aufraeumer von C#)
            var bild = GetViewport().GetTexture().GetImage();
            var k = (Image)bild.Duplicate();
            k.Resize(320, 180);
            n++;
            if (n % 7 == 0)
            {
                GC.Collect();
            }
        }
        Pruefen("Bilder holen unter Last", n > 50, $"{n} Bilder", immer: true);
    }

    /// <summary>
    /// Baut die Netze der Gebaeude und Kacheln des Wegnetzes 60 s lang immer neu, waehrend ein eigener Strang ohne Pause aufraeumt
    /// (Absturz im Bestzeit-Lauf vom 28.12.2026; Ursache wie Meldung EE-30: Felder an AddSurfaceFromArrays wurden nicht festgehalten).
    /// </summary>
    private async Task SpeicherNetze()
    {
        _spiel.Pausiert = true;
        foreach (var (art, ort) in Neue.Where(n => float.IsFinite(n.Ort.X)))
        {
            var g = Sim.Bauplan(art, AeKarte.Lager + ort, 0, pruefen: false)!;
            g.Fortschritt = 1;
            Sim.FertigFuerProbe(g);
        }
        var br = Sim.Bauplan(GebArt.Bruecke, Vector3.Zero, 0, pruefen: false)!;
        GetViewport().Disable3D = true;
        if (!OS.GetCmdlineUserArgs().Contains("--speicherdruck"))
        {
            SpeicherDruck();
        }
        var n = 0;
        var t0 = Time.GetTicksMsec();
        while (Time.GetTicksMsec() - t0 < 60000)
        {
            // die Bruecke waechst dabei immer wieder: ihr Netz entsteht auf einem eigenen Weg
            br.Fortschritt = 0.1f + (n % 9 * 0.1f);
            Sim.GebaeudeGeaendert = true;
            Sim.Wege.Kreis($"belastung{n % 20}", AeKarte.Lager + new Vector3(n % 13, 0, n % 7), 1.5f);
            Sim.Wege.Backen();
            _spiel.Bild.Zeichnen(n * 0.1);
            n++;
            if (n % 20 == 0)
            {
                await Bilder(1);
            }
        }
        Pruefen("Netze bauen unter Speicherdruck", n > 100, $"{n} mal alle Gebaeude", immer: true);
    }

    /// <summary>
    /// Schickt 40 s lang ohne Pause Eingabe-Ereignisse, waehrend mehrere Straenge ohne Pause aufraeumen (Absturz vom 28.12.2026 in der Belastungsprobe
    /// der Knoepfe). Mit <c>--gegenprobe</c> auf dem alten Weg ohne Festhalten: dann meldet Godot "p_event.is_null()" oder stuerzt ab.
    /// Mit <c>--touch</c> tippt statt der Maus ein Finger auf einen Knopf der Grundlage (<see cref="ArkadeTouchKnoepfe"/>, „AlsEreignis“); jeder Druck
    /// muss als Aktion ankommen. Gegenprobe dazu: derselbe Lauf mit <c>ArkadeTouchKnoepfe.cs</c> von vor JR-35a (Commit f20a9cc).
    /// </summary>
    private async Task SpeicherEingaben()
    {
        var alt = OS.GetCmdlineUserArgs().Contains("--gegenprobe");
        _spiel.Pausiert = true;
        GetViewport().Disable3D = true;
        Input.UseAccumulatedInput = false;
        SpeicherDruck();
        if (OS.GetCmdlineUserArgs().Contains("--touch"))
        {
            await SpeicherFinger();
            return;
        }
        var n = 0;
        var t0 = Time.GetTicksMsec();
        while (Time.GetTicksMsec() - t0 < 40000)
        {
            for (var i = 0; i < 2000; i++, n++)
            {
                var ort = new Vector2(500 + (n % 7), 300);
                if (alt)
                {
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = ort, GlobalPosition = ort });
                }
                else
                {
                    ArkadeFesthalten.Senden(new InputEventMouseMotion { Position = ort, GlobalPosition = ort });
                }
            }
            await Bilder(1);
        }
        Pruefen("Eingaben unter Speicherdruck", n > 20000, $"{n} Ereignisse", immer: true);
    }

    private async Task SpeicherFinger()
    {
        const string Aktion = "aeterna_probe";
        InputMap.AddAction(Aktion);
        var ort = new Vector2(500, 300);
        var schicht = new CanvasLayer { Layer = 100 };
        var zaehler = new AktionsZaehler { Aktion = Aktion };
        AddChild(zaehler);
        AddChild(schicht);
        schicht.AddChild(new ArkadeTouchKnoepfe(() => [new ArkadeKnopf(Aktion, "Probe", ort, 60, AlsEreignis: true)]));
        await Bilder(3);
        var n = 0;
        var t0 = Time.GetTicksMsec();
        while (Time.GetTicksMsec() - t0 < 40000)
        {
            for (var i = 0; i < 1000; i++, n++)
            {
                ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = 0, Position = ort, Pressed = true });
                ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = 0, Position = ort, Pressed = false });
            }
            await Bilder(1);
        }
        await Bilder(3);
        Pruefen("Finger-Knopf unter Speicherdruck: jeder Druck kommt als Aktion an", n > 10000 && zaehler.An == n && zaehler.Aus == n, $"{n} mal getippt, {zaehler.An} gedrueckt, {zaehler.Aus} losgelassen", immer: true);
    }

    /// <summary>Zaehlt, was von einer Aktion wirklich bei den Knoten ankommt.</summary>
    private sealed partial class AktionsZaehler : Node
    {
        public string Aktion { get; init; } = "";

        public int An { get; private set; }

        public int Aus { get; private set; }

        public override void _Input(InputEvent e)
        {
            if (e is InputEventAction a && a.Action == Aktion)
            {
                (An, Aus) = (An + (a.Pressed ? 1 : 0), Aus + (a.Pressed ? 0 : 1));
            }
        }
    }

    private async Task Dauer(ulong ms)
    {
        var t0 = Time.GetTicksMsec();
        while (Time.GetTicksMsec() - t0 < ms)
        {
            await Bilder(1);
        }
    }

    // ---------------- ARK-80: Geisterachse eines ausgeschalteten Controllers
    private async Task Geisterachse()
    {
        var st = _spiel.Steuerung;
        ArkadeEingabe.EchtesGamepadFuerProbe = _ => true;
        ArkadeEingabe.OhneAchsenwache = _gegen;
        await Bilder(5);
        // wie der ausgeschaltete Xbox Elite 2: das Geraet meldet einmal einen Wert und dann nichts mehr; Godot behaelt ihn
        foreach (var (achse, wert) in new[] { (JoyAxis.RightX, 0.45f), (JoyAxis.LeftX, 0.3f), (JoyAxis.TriggerLeft, 0.4f) })
        {
            ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = achse, AxisValue = wert });
        }
        var fokus = st.Fokus;
        var abstand = st.ZielAbstand;
        var start = Time.GetTicksMsec();
        while (Time.GetTicksMsec() - start < 60000)
        {
            await Bilder(1);
        }
        var weg = st.Fokus.DistanceTo(fokus);
        Pruefen("60 s Geisterachse ohne Eingabe: Ansicht steht", weg < 0.01f && Mathf.Abs(st.ZielAbstand - abstand) < 0.01f, $"Ansicht {weg:0.00} m gewandert, Abstand {abstand:0.0} -> {st.ZielAbstand:0.0}");
        // Taste A (links) muss wirken
        var vor = st.Fokus;
        ArkadeFesthalten.Senden(new InputEventKey { Keycode = Key.A, PhysicalKeycode = Key.A, Pressed = true });
        var t0 = Time.GetTicksMsec();
        while (Time.GetTicksMsec() - t0 < 1000)
        {
            await Bilder(1);
        }
        ArkadeFesthalten.Senden(new InputEventKey { Keycode = Key.A, PhysicalKeycode = Key.A, Pressed = false });
        var links = vor.X - st.Fokus.X;
        Pruefen("Taste A schiebt die Ansicht nach links", links > 2, $"{links:0.00} m nach links", immer: true);
        // Pfeiltaste und rechter Stick liegen auf derselben Aufgabe: meldet sich die stehende Achse, waehrend die Taste haelt, schiebt die Taste
        // weiter, und nach dem Loslassen steht die Ansicht (Grundlage 177fb96)
        ArkadeFesthalten.Senden(new InputEventKey { Keycode = Key.Right, PhysicalKeycode = Key.Right, Pressed = true });
        await Bilder(5);
        ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.RightX, AxisValue = 0.45f });
        await Bilder(3);
        vor = st.Fokus;
        await Dauer(1000);
        var rechtsWeg = st.Fokus.X - vor.X;
        Pruefen("gehaltene Pfeiltaste schiebt weiter, wenn sich die stehende Achse meldet", rechtsWeg > 2, $"{rechtsWeg:0.00} m nach rechts", immer: true);
        ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.RightX, AxisValue = 0.45f });
        await Bilder(3);
        ArkadeFesthalten.Senden(new InputEventKey { Keycode = Key.Right, PhysicalKeycode = Key.Right, Pressed = false });
        await Bilder(5);
        vor = st.Fokus;
        await Dauer(1000);
        Pruefen("Pfeiltaste losgelassen: Ansicht steht", st.Fokus.DistanceTo(vor) < 0.01f, $"{st.Fokus.DistanceTo(vor):0.00} m gewandert");
        // derselbe Stick, jetzt wirklich bewegt, muss danach gelten
        var z0 = st.Zeiger;
        Stick(JoyAxis.LeftX, JoyAxis.LeftY, Vector2.Zero);
        await Bilder(3);
        Stick(JoyAxis.LeftX, JoyAxis.LeftY, new Vector2(-1, 0));
        await Bilder(10);
        Stick(JoyAxis.LeftX, JoyAxis.LeftY, Vector2.Zero);
        Pruefen("echter Stick wirkt danach", st.ControllerZeiger && st.Zeiger.X < z0.X - 20, $"{z0.X:0} -> {st.Zeiger.X:0}", immer: true);
    }
}
