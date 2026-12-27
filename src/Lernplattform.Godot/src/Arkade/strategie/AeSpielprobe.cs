using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Proben im ECHTEN Spiel (Nico TP1, 27.12.2026: "im echten Spiel pruefen, nicht nur in der Probe"): das Spiel laeuft wie beim Spieler
/// (Uhr, <c>_Process</c>, Steuerung), Befehle kommen nur als Maus-, Tasten- oder Controller-Ereignisse ueber <c>Input.ParseInputEvent</c>.
/// Aufruf nach <c>--</c>: <c>--spielprobe riss|arbeiter|geisterachse [--gegenprobe]</c>. Zeilen beginnen mit <c>SPIELPROBE</c> oder <c>FEHLER:</c>.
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

    private async void Ablauf()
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
        var ende = Sim.S.Zeit + sekunden;
        while (!fertig() && Sim.S.Zeit < ende && !Sim.S.Niederlage)
        {
            await Bilder(1);
        }
        return fertig();
    }

    // ---------------- echte Eingaben
    private Vector2 Schirm(Vector3 p, float hoehe = 0.9f) => _spiel.Bild.Kamera.UnprojectPosition(p + new Vector3(0, hoehe, 0));

    private async Task Schauen(Vector3 p, float abstand = 26)
    {
        _spiel.Steuerung.Schauen(p, abstand);
        await Bilder(3);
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
        for (var i = 0; i < 4; i++)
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
        for (var i = 0; i < 4; i++)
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
