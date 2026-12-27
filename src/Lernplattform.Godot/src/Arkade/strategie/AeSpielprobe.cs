using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Proben im ECHTEN Spiel (Nico TP1, 27.12.2026: "im echten Spiel pruefen, nicht nur in der Probe"): das Spiel laeuft wie beim Spieler
/// (Uhr, <c>_Process</c>, Steuerung), Befehle kommen nur als Maus-, Tasten- oder Controller-Ereignisse ueber <c>Input.ParseInputEvent</c>.
/// Aufruf nach <c>--</c>: <c>--spielprobe riss|arbeiter|bauten|ruckeln|geisterachse [--gegenprobe]</c>. Zeilen beginnen mit <c>SPIELPROBE</c> oder <c>FEHLER:</c>.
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
            GetTree().Quit(1);
        }
    }

    private async Task Ablauf1()
    {
        await Bilder(3);
        while (!Sim.Wege.Bereit)
        {
            await Bilder(1);
        }
        _spiel.StarttafelWeg();
        _spiel.Steuerung.Rand = false;
        // schneller vorspulen, aber durch denselben Ablauf wie beim Spieler (_Process der Szene)
        _spiel.SchritteJeBild = 200;
        if (Sim.Lager is { Fertig: false } lager)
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
            case "geisterachse":
                await Geisterachse();
                break;
            default:
                Zeile($"FEHLER: unbekannte Spielprobe {_was}");
                break;
        }
        Zeile($"SPIELPROBE Ende: {_fehler} Fehler");
        Engine.TimeScale = 1;
        GetTree().Quit(_fehler == 0 ? 0 : 1);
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
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = taste, Pressed = true, Position = wo, GlobalPosition = wo });
        await Bilder(1);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = taste, Pressed = false, Position = wo, GlobalPosition = wo });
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
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = a, GlobalPosition = a });
        await Bilder(1);
        for (var k = 1; k <= 6; k++)
        {
            var z = a.Lerp(b, k / 6f);
            Input.WarpMouse(z);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = z, GlobalPosition = z, Relative = (b - a) / 6 });
            await Bilder(1);
        }
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = b, GlobalPosition = b });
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
        var echse = new Wesen { Id = 90001, Art = WesenArt.Echse, Pos = Sim.Wege.Naechster(Sim.Karte.Auf(bo + new Vector3(0, 0, -18))), Leben = 1000 };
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
        img.SavePng($"{_aus}/bauten_{name}.png");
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

    // ---------------- ARK-80: Geisterachse eines ausgeschalteten Controllers
    private async Task Geisterachse()
    {
        var st = _spiel.Steuerung;
        await Bilder(5);
        // wie der ausgeschaltete Xbox Elite 2: das Geraet meldet einmal einen Wert und dann nichts mehr; Godot behaelt ihn
        foreach (var (achse, wert) in new[] { (JoyAxis.RightX, 0.45f), (JoyAxis.LeftX, 0.3f), (JoyAxis.TriggerLeft, 0.2f) })
        {
            Input.ParseInputEvent(new InputEventJoypadMotion { Device = 0, Axis = achse, AxisValue = wert });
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
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.A, PhysicalKeycode = Key.A, Pressed = true });
        var t0 = Time.GetTicksMsec();
        while (Time.GetTicksMsec() - t0 < 1000)
        {
            await Bilder(1);
        }
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.A, PhysicalKeycode = Key.A, Pressed = false });
        var links = vor.X - st.Fokus.X;
        Pruefen("Taste A schiebt die Ansicht nach links", links > 2, $"{links:0.00} m nach links");
    }
}
