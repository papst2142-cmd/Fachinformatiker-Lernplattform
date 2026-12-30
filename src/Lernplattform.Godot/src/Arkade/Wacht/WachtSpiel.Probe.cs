using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Lernplattform.GodotSpiel.Arkade.Rpg;
using Lernplattform.GodotTeil.Arkade.Wacht;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur zum Pruefen. <c>--wacht-protokoll datei</c> schreibt je gezeichnetes Bild eine Zeile: Lage der Figur und wohin Kopf, Brust und Huefte im Bild zeigen, gelesen
/// aus den Knochen, mit denen gezeichnet wurde, dazu Zeichenlast und Spielstand; bewegt und geklickt wird von aussen mit der echten Maus.
/// <c>--wacht-ohne-drehung</c> ist die Gegenprobe dazu, <c>--wacht-ohne-gegner</c>, <c>--wacht-startzahl n</c> und <c>--wacht-ohne-pause</c> (Fensterwechsel) halten den Ablauf gleich.
/// </summary>
public sealed partial class WachtSpiel
{
    private static readonly string[] Angaben = OS.GetCmdlineUserArgs();

    private StreamWriter? _protokoll;

    private static bool Hat(string name) => Array.IndexOf(Angaben, name) >= 0;

    private static string? Angabe(string name) => Array.IndexOf(Angaben, name) is >= 0 and var i && i + 1 < Angaben.Length ? Angaben[i + 1] : null;

    private static bool OhneGegner => Hat("--wacht-ohne-gegner");

    /// <summary>Gegenprobe zur Klangprobe: ohne Trefferpause und Stoss der Kamera, wie bis Testprogramm 6.</summary>
    private static bool OhneWucht => Hat("--wacht-klangprobe-alt");

    private static bool OhnePause => Hat("--wacht-ohne-pause");

    private static int Startzahl() => int.TryParse(Angabe("--wacht-startzahl"), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : (int)(Time.GetUnixTimeFromSystem() % 100000);

    private void ProbeBeginnen()
    {
        WachtHeld.OhneDrehung = Hat("--wacht-ohne-drehung");
        if (Angabe("--wacht-netzprobe") is { } netze) { Netzprobe(netze); }
        if (Angabe("--wacht-durchlauf") is { } durchlauf) { Durchlaufprobe(durchlauf); }
        if (Angabe("--wacht-speicherprobe") is { } speicher) { Speicherprobe(speicher); }
        if (Angabe("--wacht-raumprobe") is { } ergebnis) { Raumprobe(ergebnis, Angabe("--wacht-raumbilder")); }
        if (Angabe("--wacht-tascheprobe") is { } ordner) { Tascheprobe(ordner); }
        if (Angabe("--wacht-truheprobe") is { } truhe) { Truheprobe(truhe); }
        if (Angabe("--wacht-textprobe") is { } liste) { Textprobe(liste, Hat("--wacht-textprobe-alt")); }
        if (Angabe("--wacht-bossprobe") is { } bossordner) { Bossprobe(bossordner); }
        if (Angabe("--wacht-bestenprobe") is { } besten) { Bestenprobe(besten); }
        if (Angabe("--wacht-geisterprobe") is { } geist) { Geisterprobe(geist); }
        if (Angabe("--wacht-controllerprobe") is { } pad) { Controllerprobe(pad); }
        if (Angabe("--wacht-fingerprobe") is { } finger) { Fingerprobe(finger); }
        if (Angabe("--wacht-knopfprobe") is { } knopf) { Knopfprobe(knopf); }
        if (Angabe("--wacht-kleidprobe") is { } kleid) { Kleidprobe(kleid); }
        if (Angabe("--wacht-laufprobe") is { } laufen) { Laufprobe(laufen); }
        if (Angabe("--wacht-spielprobe") is { } spiel) { Spielprobe(spiel); }
        if (Angabe("--wacht-filmoriginal") is { } original) { Filmoriginal(original); }
        if (Angabe("--wacht-film") is { } film) { Film(film); }
        if (Angabe("--wacht-klangprobe") is { } klang) { Klangprobe(klang); }
        if (Angabe("--wacht-tuerprobe") is { } durch) { Tuerprobe(durch); }
        if (Angabe("--wacht-gangprobe") is { } gang) { Gangprobe(gang); }
        if (Angabe("--wacht-griffprobe") is { } griffe) { Griffprobe(griffe); }
        if (Angabe("--wacht-filmablauf") is { } ablauf) { Filmablauf(ablauf); }
        if (Angabe("--wacht-kulissenprobe") is { } kulisse) { Kulissenprobe(kulisse); }
        if (Angabe("--wacht-standprobe") is { } stand) { Standprobe(stand); }
        if (Angabe("--wacht-handprobe") is { } hand) { Handprobe(hand); }
        if (Angabe("--wacht-zaehlprobe") is { } gezaehlt) { Zaehlprobe(gezaehlt, Angabe("--wacht-zaehlbilder")); }
        if (Angabe("--wacht-protokoll") is not { } datei) { return; }
        _protokoll = new StreamWriter(datei) { AutoFlush = true };
        _protokoll.WriteLine("zeit;breite;hoehe;los_x;los_y;maus;fuss_x;fuss_y;kopf_x;kopf_y;brust_x;brust_y;huefte_x;huefte_y;tun;leben;seelen;gegner;besiegt;aufrufe;dreiecke;figuren;bild_ms;ziele;neigung;schatten_aufrufe;schatten_dreiecke");
        RenderingServer.FramePostDraw += ProbeZeile;
    }

    private void ProbeEnde()
    {
        if (_protokoll is null) { return; }
        RenderingServer.FramePostDraw -= ProbeZeile;
        _protokoll.Dispose();
    }

    private void ProbeZeile()
    {
        if (_protokoll is null || _bild?.Held is null) { return; }
        var fuss = _bild.Held.GlobalPosition;
        var (kopf, brust, huefte) = _bild.Held.Gezeichnet;
        var f = _bild.Bildpunkt(fuss);
        // eine Gerade am Boden bleibt im Bild eine Gerade: die Richtung im Bild haengt nicht von der Laenge ab
        string Hin(float w) => _bild.Bildpunkt(fuss + new Vector3(MathF.Sin(w), 0, MathF.Cos(w))) is var p ? string.Create(CultureInfo.InvariantCulture, $"{p.X - f.X:0.00};{p.Y - f.Y:0.00}") : "";
        int Schatten(Viewport.RenderInfo was) => _fenster.GetRenderInfo(Viewport.RenderInfoType.Shadow, was);
        int Last(Viewport.RenderInfo was) => _fenster.GetRenderInfo(Viewport.RenderInfoType.Visible, was) + Schatten(was);
        var g = _rahmen.Size;
        var los = _tafel.Erster is { } k ? k.GlobalPosition + (k.Size / 2) : -Vector2.One;
        var ziele = string.Join(' ', System.Linq.Enumerable.Select(_welt.Gegner, a => _bild.Figurenort(a.Nr) is { } o && _bild.Bildpunkt(o + new Vector3(0, 0.8f, 0)) is var p ? string.Create(CultureInfo.InvariantCulture, $"{a.Nr},{p.X:0},{p.Y:0},{a.Tun},{System.Numerics.Vector2.Distance(a.Ort, _welt.Ort):0.0}") : ""));
        ziele += "|" + string.Join(' ', System.Linq.Enumerable.Select(_welt.Seelen, s => _bild.Bildpunkt(WachtBild.Welt(s.Ort)) is var p ? string.Create(CultureInfo.InvariantCulture, $"{p.X:0},{p.Y:0}") : ""));
        _protokoll.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{Time.GetTicksMsec()};{g.X:0};{g.Y:0};{los.X:0};{los.Y:0};{(_zeiger.Maus ? 1 : 0)};{f.X:0.0};{f.Y:0.0};{Hin(kopf)};{Hin(brust)};{Hin(huefte)};{_welt.Tun};{_welt.Leben};{_welt.Seelenvorrat};{_welt.Gegner.Count};{_welt.Besiegt};{Last(Viewport.RenderInfo.DrawCallsInFrame)};{Last(Viewport.RenderInfo.PrimitivesInFrame)};{_bild.Figurenzahl};{Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.0};{ziele};{_bild.Held.Neigung:0.0};{Schatten(Viewport.RenderInfo.DrawCallsInFrame)};{Schatten(Viewport.RenderInfo.PrimitivesInFrame)}"));
    }

    /// <summary>
    /// Netzprobe: baut die Halle jedes Raums aller 30 Dungeons (je Startzahl aus <c>--wacht-netzprobe-von</c> bis <c>-bis</c>) und schreibt ihre wahren Dreiecke
    /// neben die Bausteine des Raums, ohne zu zeichnen. Daran sind die Kosten in wacht_bausteine.json geeicht.
    /// </summary>
    private void Netzprobe(string datei)
    {
        using var aus = new StreamWriter(datei);
        aus.WriteLine("startzahl;abschnitt;dungeon;raum;signatur;vorher_aufrufe;vorher_dreiecke;halle;gegner;bausteine");
        for (var s = int.Parse(Angabe("--wacht-netzprobe-von") ?? "1", CultureInfo.InvariantCulture); s <= int.Parse(Angabe("--wacht-netzprobe-bis") ?? "1", CultureInfo.InvariantCulture); s++)
        {
            for (var n = 0; n < 30; n++)
            {
                var d = WachtGenerator.Dungeon(s, n / 10, (n % 10) + 1, _bausteine);
                for (var r = 0; r < d.Raeume.Count; r++)
                {
                    var p = d.Raeume[r];
                    var raum = WachtRaum.AusPlan(p, 0);
                    var stueck = System.Linq.Enumerable.Select(p.Zaehlen(), k => $"{k.Key}={k.Value}");
                    aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{s};{n / 10};{(n % 10) + 1};{r};{p.Signatur};{p.Kosten.Aufrufe};{p.Kosten.Dreiecke};{_bild.HalleDreiecke(raum)};{System.Linq.Enumerable.Count(p.Dinge, x => x.Art is "aschling" or "fresser" or "boss")};{string.Join(',', stueck)}"));
                }
            }
        }
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>
    /// Raumprobe (Nicos Grenze 125 000 / 32, Weisung ARK-77): geht durch alle Raeume einiger Dungeons, betritt jeden durch jede Tuer, und schreibt je Lage die
    /// vorhergesagten Kosten der Bausteine neben die gemessenen (sichtbar + Schatten, hoechster Wert ueber 12 Bilder). Mit
    /// <c>--wacht-raumbilder ordner</c> je Lage ein Bild. Nach den Tueren kommen zwei Kaempfe: alle Gegner des Raums dicht um den Helden, einmal in der Mitte und
    /// einmal neben einer Saeule (dort zeichnet das Licht der Laterne die meisten Schatten). Die Spalten ganz_ zaehlen das ganze Bild mit Leiste, Karte, Titel,
    /// Zahlen und Bildschirmknoepfen (<c>--touch</c>), tafel die Halle samt offener Tasche wie gleich nach einer neuen Fenstergroesse. Danach beendet sich das Spiel.
    /// </summary>
    private async void Raumprobe(string datei, string? bilder)
    {
        using var aus = new StreamWriter(datei) { AutoFlush = true };
        aus.WriteLine("startzahl;abschnitt;dungeon;raum;tuer;art;signatur;vorher_aufrufe;vorher_dreiecke;aufrufe;dreiecke;schatten_aufrufe;schatten_dreiecke;gegner;ganz_welt;ganz_flaeche;ganz;ganz_dreiecke;tafel");
        _tafel.Schliessen();
        // die Bilder der Figurwahl gibt es im Spiel nur, solange die Wahl offen ist
        foreach (var v in _vorschau) { v.Bild.QueueFree(); }
        _vorschau.Clear();
        _anzeige.Visible = true;
        Mengen(datei + ".netze.txt");
        // Godots Fernformen (LOD) haengen von der Groesse des Fensters ab: ohne sie zaehlt die Probe den hoechsten Wert, der auf jedem Bildschirm gilt
        _fenster.MeshLodThreshold = 0;
        // kleine Schattenbilder: gleich viele Aufrufe und Dreiecke, nur schneller gezeichnet
        if (bilder is null)
        {
            RenderingServer.DirectionalShadowAtlasSetSize(256, true);
            _fenster.PositionalShadowAtlasSize = Math.Min(_fenster.PositionalShadowAtlasSize, 256);
        }
        var proben = Angabe("--wacht-raumprobe-dungeons") is { } d ? d.Split(',') : ["1:0:1", "2:0:5", "3:1:3", "4:2:10"];
        foreach (var probe in proben)
        {
            var teile = probe.Split(':');
            (_startzahl, var abschnitt, var nummer) = (int.Parse(teile[0], CultureInfo.InvariantCulture), int.Parse(teile[1], CultureInfo.InvariantCulture), int.Parse(teile[2], CultureInfo.InvariantCulture));
            DungeonBeginnen(abschnitt, nummer);
            for (var r = 0; r < _dungeon.Raeume.Count; r++)
            {
                var plan = _dungeon.Raeume[r];
                for (var t = 0; t < plan.Tueren.Count + 2; t++)
                {
                    RaumBetreten(r, t < plan.Tueren.Count ? t : 0);
                    _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl + r, false, null, _dungeon.Schwierigkeit);
                    if (t >= plan.Tueren.Count) { Umzingeln(t > plan.Tueren.Count); }
                    BildNeu();
                    _anzeige.Runde(_welt);
                    LageZeigen();
                    for (var q = 0; q < _dungeon.Raeume.Count; q++) { _besucht.Add(q); }
                    if (bilder is null) { Anzeigen(true, true, true, true); }
                    _zaehlt = true;
                    var (a, p, sa, sp, ganz) = await Last();
                    _zaehlt = false;
                    // neue Fenstergroesse bei offener Tasche: Halle und Tafel einige Bilder lang zusammen
                    var tafel = 0;
                    if (t >= plan.Tueren.Count && bilder is null)
                    {
                        _laeuft = true;
                        Tasche(true);
                        _hallenbilder = 100;
                        var (_, _, _, _, z) = await Last();
                        tafel = z.Welt + z.Flaeche;
                        _hallenbilder = 0;
                        _tafel.Schliessen();
                        (_inTasche, _laeuft) = (false, false);
                    }
                    aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{_startzahl};{abschnitt};{nummer};{r};{(t < plan.Tueren.Count ? $"{t}" : t == plan.Tueren.Count ? "kampf_mitte" : "kampf_saeule")};{plan.Art};{plan.Signatur};{plan.Kosten.Aufrufe};{plan.Kosten.Dreiecke};{a};{p};{sa};{sp};{_welt.Gegner.Count};{ganz.Welt};{ganz.Flaeche};{ganz.Welt + ganz.Flaeche};{ganz.Dreiecke};{tafel}"));
                    if (bilder is not null)
                    {
                        GetViewport().GetTexture().GetImage().SavePng($"{bilder}/{_startzahl}_{abschnitt}_{nummer}_{r:00}_{plan.Form}_{t}.png");
                    }
                }
            }
        }
        aus.Flush();
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>Welche Netze ein Held und ein Gegner haben (Dreiecke je Netz und ob es Schatten wirft).</summary>
    private void Mengen(string datei) => File.WriteAllLines(datei, System.Linq.Enumerable.Select(System.Linq.Enumerable.OfType<MeshInstance3D>(_bild.FindChildren("*", "MeshInstance3D", true, false)),
        n => $"{_bild.GetPathTo(n)};{System.Linq.Enumerable.Sum(System.Linq.Enumerable.Range(0, n.Mesh.GetSurfaceCount()), i => Dreiecke(n.Mesh, i))};{n.CastShadow}"));

    private static int Dreiecke(Mesh netz, int flaeche)
    {
        using var a = netz.SurfaceGetArrays(flaeche);
        return RpgFelder.Folge(a, a.Hole<Vector3[]>(Mesh.ArrayType.Vertex).Length).Length / 3;
    }

    /// <summary>Alle Gegner des Raums so dicht um den Helden, wie sie im Kampf stehen koennen.</summary>
    private void Umzingeln(bool anSaeule)
    {
        var mitte = new NVec(_raum.Breite / 2, _raum.Tiefe / 2);
        var ort = anSaeule && _raum.Saeulen.Length > 0 ? WachtRaum.Punkt(System.Linq.Enumerable.MinBy(_raum.Saeulen, s => NVec.Distance(WachtRaum.Punkt(s.Ort), mitte))!.Ort) + new NVec(1.1f, 1.1f) : mitte;
        _welt.HinstellenFuerProbe(_raum.FreierPlatz(ort, _zahlen.Held.Radius));
        var da = new System.Collections.Generic.List<Aschling>();
        foreach (var g in _welt.Gegner)
        {
            g.Ort = _raum.FreierPlatz(_welt.Ort, g.Platz, p => NVec.Distance(p, _welt.Ort) > g.Radius + 0.8f && System.Linq.Enumerable.All(da, a => NVec.Distance(a.Ort, p) > a.Platz + g.Platz));
            g.Blick = NVec.Normalize(_welt.Ort - g.Ort);
            da.Add(g);
        }
    }

    /// <summary>Hoechste Last (sichtbar + Schatten, dazu der Schatten allein) ueber 4 Bilder nach 3 Bildern Anlauf. Die Figuren bewegen sich dabei: steht alles still, zeichnet Godot den
    /// Schatten der Laterne nicht neu, und er fehlte in der Zaehlung (so war es bis Testprogramm 6).</summary>
    private async System.Threading.Tasks.Task<(int Aufrufe, int Dreiecke, int SchattenAufrufe, int SchattenDreiecke, (int Welt, int Flaeche, int Dreiecke) Ganz)> Last()
    {
        var (a, p, sa, sp) = (0, 0, 0, 0);
        var ganz = (Welt: 0, Flaeche: 0, Dreiecke: 0);
        for (var b = 0; b < 7; b++)
        {
            _bild.Zeigen(1, WachtWelt.Takt);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (b < 3) { continue; }
            // Godot zaehlt beim Licht der Laterne zwar die Dreiecke des Schattens, aber nicht seine Aufrufe: hier kommen seine sechs Seiten voll dazu (je ein Aufruf)
            int S(Viewport.RenderInfo was) => _fenster.GetRenderInfo(Viewport.RenderInfoType.Shadow, was) + (was == Viewport.RenderInfo.DrawCallsInFrame ? _bild.LaternenAufrufe : 0);
            int L(Viewport.RenderInfo was) => _fenster.GetRenderInfo(Viewport.RenderInfoType.Visible, was) + S(was);
            (a, p, sa, sp) = (Math.Max(a, L(Viewport.RenderInfo.DrawCallsInFrame)), Math.Max(p, L(Viewport.RenderInfo.PrimitivesInFrame)), Math.Max(sa, S(Viewport.RenderInfo.DrawCallsInFrame)), Math.Max(sp, S(Viewport.RenderInfo.PrimitivesInFrame)));
            var z = GanzesBild();
            ganz = (Math.Max(ganz.Welt, z.Welt), Math.Max(ganz.Flaeche, z.Flaeche), Math.Max(ganz.Dreiecke, z.Dreiecke));
        }
        return (a, p, sa, sp, ganz);
    }

    /// <summary>
    /// Tascheprobe (Schritt 5 bis 7): fuellt die Tasche mit Beute wie aus Truhen und macht Bilder der echten Tafeln: Tasche, Gang zum Wachfeuer
    /// (der Held geht wirklich hin, ueber den Weg des Raums), Tasche am Wachfeuer, ein Schnipsel, eine Truhe vor und nach dem Oeffnen. Ohne Gegner.
    /// </summary>
    private async void Tascheprobe(string ordner)
    {
        // ARK-56 Fund 5: das Wachfeuer allein gezaehlt (Dreiecke gegen die Formel, offene Kanten nur unter dem Boden)
        var (fd, fo, fu) = WachtHalle.WachfeuerPruefen();
        File.WriteAllText(ordner + "/wachfeuer_pruefung.txt", string.Create(CultureInfo.InvariantCulture,
            $"{(fd == WachtHalle.WachfeuerDreiecke && fu == 0 ? "ok" : "FEHLER")}: Dreiecke {fd} (Formel {WachtHalle.WachfeuerDreiecke}), offene Kanten des Steinrings {fo}, davon ueber dem Boden {fu}\n"));
        var z = WachtZufall.Aus(_startzahl, 77);
        _besitz.AscheDazu(260);
        _besitz.SteinDazu(WachtStein.Klein, 4);
        _besitz.SteinDazu(WachtStein.Mittel, 3);
        _besitz.SteinDazu(WachtStein.Gross);
        for (var k = 0; k < 6; k++) { _besitz.Aufnehmen(WachtBeute.Fund(z, 6 + k)); }
        _besitz.Anlegen(0);
        _besitz.Anlegen(1);
        _besitz.Einsetzen(WachtStein.Mittel, true);
        async System.Threading.Tasks.Task Bild(string name)
        {
            for (var b = 0; b < 14; b++) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
            GetViewport().GetTexture().GetImage().SavePng($"{ordner}/{name}.png");
        }
        async System.Threading.Tasks.Task Hin(int raum, Func<WachtRaum.Ding, bool> ding, Func<bool> da)
        {
            _laeuft = false;
            RaumBetreten(raum, 0);
            _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl + raum, true, null, _dungeon.Schwierigkeit, _besitz, Erledigt());
            var ziel = WachtRaum.Punkt(System.Linq.Enumerable.First(_raum.Dinge, ding).Ort);
            // Godots Wegekarte des neuen Raums ist erst nach dem naechsten Physik-Schritt fertig
            for (var f = 0; f < 3; f++) { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
            var alle = new System.Collections.Generic.List<WachtEreignis>();
            for (var i = 0; i < 1200 && !da(); i++)
            {
                _welt.Schritt(new WachtEingabe(Zeiger: ziel, Klick: i % 30 == 0, Halten: true));
                alle.AddRange(_welt.Ereignisse);
                foreach (var e in _welt.Ereignisse) { if (e.Art is WachtArt.Truhe or WachtArt.Schnipsel) { Erledigt().Add(e.Nr); } }
            }
            BildNeu();
            _anzeige.Runde(_welt);
            LageZeigen();
            foreach (var e in alle) { _anzeige.Ereignis(e); }
        }
        await Bild("0_start");
        Spielen();
        Tasche();
        _tafel.FokusAuf("platz_Waffe");
        await Bild("1_tasche");
        _tafel.FokusAuf("fach_2");
        await Bild("1b_tasche_fund");
        Spielen();
        var ende = _dungeon.Hauptweg[^1];
        await Hin(ende, d => d.Teil == "wachfeuer", () => _welt.AmFeuer);
        Spielen();
        await Bild("2_am_wachfeuer");
        // Wachfeuer aus der Naehe (ARK-36, ARK-56: alles selbst gebaut): angehalten, die Kamera schaut aus vier Richtungen schraeg von oben darauf
        if (System.Linq.Enumerable.FirstOrDefault(_raum.Dinge, d => d.Teil == "wachfeuer") is { } feuer)
        {
            _laeuft = false;
            _anzeige.Visible = false;
            var alt = _bild.Kamera.GlobalTransform;
            // ARK-56 Fund 5: die Spielkamera schneidet alles naeher als 3 m ab (Near 3, sie steht im Spiel weit weg). Die Nahkamera steht nur 3,3 m vor
            // der Mitte: der vordere Teil des Steinrings lag davor und wurde zu Splittern abgeschnitten. Fuer die Nahbilder darum Near 0,05;
            // --wacht-nah-alte-kamera ist die Gegenprobe mit Near 3 (dort muessen die vorderen Steine wieder fehlen).
            var nahGrenze = _bild.Kamera.Near;
            _bild.Kamera.Near = Hat("--wacht-nah-alte-kamera") ? nahGrenze : 0.05f;
            // der Held steht am Feuer und waere mit der nahen Kamera mitten im Bild: fuer die Nahbilder ausgeblendet
            _bild.Held.Visible = false;
            var mitte = new Vector3(feuer.Ort[0], 0.3f, feuer.Ort[1]);
            foreach (var winkel in new[] { 0, 90, 180, 270 })
            {
                var w = Mathf.DegToRad(winkel + 45);
                _bild.Kamera.GlobalTransform = Transform3D.Identity.Translated(mitte + new Vector3(MathF.Sin(w) * 2.6f, 2.0f, MathF.Cos(w) * 2.6f)).LookingAt(mitte, Vector3.Up);
                await Bild(string.Create(CultureInfo.InvariantCulture, $"2b_wachfeuer_nah_{winkel:000}"));
            }
            // Pruefbild (ARK-56 Fund 4): dieselbe Nahsicht 000 und von steil oben ohne Flammen und Lichthof, nur um Scheite, Glut und Kohlen zu sehen
            _bild.OhneFlammenFuerProbe = true;
            // die Flammen sind Stuecke der Effekte: einmal neu zeichnen, damit sie verschwinden (die Kamera wird danach wieder gesetzt)
            _bild.Zeigen(1, 0);
            foreach (var (name, weit, hoch) in new[] { ("000", 2.6f, 2.0f), ("oben", 1.2f, 2.6f) })
            {
                var w = Mathf.DegToRad(45);
                _bild.Kamera.GlobalTransform = Transform3D.Identity.Translated(mitte + new Vector3(MathF.Sin(w) * weit, hoch, MathF.Cos(w) * weit)).LookingAt(mitte with { Y = 0.1f }, Vector3.Up);
                await Bild("2c_wachfeuer_ohne_flammen_" + name);
            }
            _bild.OhneFlammenFuerProbe = false;
            _bild.Zeigen(1, 0);
            _bild.Kamera.GlobalTransform = alt;
            _bild.Kamera.Near = nahGrenze;
            _bild.Held.Visible = true;
            _anzeige.Visible = true;
            Spielen();
        }
        Tasche();
        _tafel.FokusAuf("staerke_Klinge");
        await Bild("3_tasche_am_feuer");
        Spielen();
        Schnipsel();
        await Bild("4_schnipsel");
        Spielen();
        // erster Raum mit Truhe: davor und offen
        for (var r = 0; r < _dungeon.Raeume.Count; r++)
        {
            if (!System.Linq.Enumerable.Any(_dungeon.Raeume[r].Dinge, d => d.Art == "truhe")) { continue; }
            RaumBetreten(r, 0);
            _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl + r, true, null, _dungeon.Schwierigkeit, _besitz, Erledigt());
            BildNeu();
            _anzeige.Runde(_welt);
            LageZeigen();
            await Bild("5_truhe_zu");
            var nr = Array.FindIndex(_raum.Dinge, d => d.Teil == "truhe");
            await Hin(r, d => d.Teil == "truhe", () => !System.Linq.Enumerable.Contains(_welt.Offen, nr));
            Spielen();
            await Bild("6_truhe_offen");
            break;
        }
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>
    /// Truheprobe (Weisung ARK-37 Nr. 3): volle Tasche, der Held geht an eine Truhe mit Fundstueck, sie bleibt zu. Dann wie ein Spieler, nur mit echten
    /// Eingaben an Godot: Tasche oeffnen, ein Fundstueck zu Asche machen, Tasche schliessen; die Truhe geht ohne Umweg auf. Einmal mit Tastatur und
    /// Maus (I, Maus aufs erste Fach, rechte Maustaste, I) und einmal mit dem Controller (Y, Y auf dem gewaehlten Fach, B). Schreibt je Schritt
    /// <c>ok</c> oder <c>FEHLER:</c> nach <c>ordner/ergebnis.txt</c> und je Schritt ein Bild. Danach beendet sich das Spiel.
    /// </summary>
    private async void Truheprobe(string ordner)
    {
        using var aus = new StreamWriter(ordner + "/ergebnis.txt") { AutoFlush = true };
        var fehler = 0;
        void Pruefen(string was, bool gut) { aus.WriteLine((gut ? "ok: " : "FEHLER: ") + was); if (!gut) { fehler++; } }
        async System.Threading.Tasks.Task Bilder(int zahl) { for (var b = 0; b < zahl; b++) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); } }
        async System.Threading.Tasks.Task Bild(string name) { await Bilder(14); GetViewport().GetTexture().GetImage().SavePng($"{ordner}/{name}.png"); }
        async System.Threading.Tasks.Task Druecken(InputEvent an, InputEvent los) { ArkadeFesthalten.Senden(an); await Bilder(3); ArkadeFesthalten.Senden(los); await Bilder(3); }
        InputEventKey Taste(Key k, bool an) => new() { Keycode = k, PhysicalKeycode = k, Pressed = an };
        InputEventJoypadButton Knopf(JoyButton k, bool an) => new() { ButtonIndex = k, Pressed = an, Device = 0 };
        // eine Truhe mit Fundstueck suchen (dieselbe Rechnung wie die Welt)
        var (raum, truhe) = (-1, -1);
        for (var r = 0; r < _dungeon.Raeume.Count && raum < 0; r++)
        {
            RaumBetreten(r, 0);
            var stufe = new WachtWelt(_zahlen, _raum, _wege, _startzahl + r, true, null, _dungeon.Schwierigkeit, new WachtBesitz(), new System.Collections.Generic.HashSet<int>()).Stufe;
            for (var k = 0; k < _raum.Dinge.Length && raum < 0; k++)
            {
                if (_raum.Dinge[k].Teil == "truhe" && WachtBeute.Truhe(WachtZufall.Aus(_startzahl + r, k, 31), stufe).Fund is not null) { (raum, truhe) = (r, k); }
            }
        }
        Pruefen($"Truhe mit Fundstueck gefunden (Raum {raum}, Ding {truhe})", raum >= 0);
        foreach (var (art, controller) in new[] { ("maus", false), ("controller", true) })
        {
            if (raum < 0) { break; }
            // volle Tasche, der Held geht wie im Spiel ueber den Weg des Raums an die Truhe
            _laeuft = false;
            _besitz = new WachtBesitz();
            var z = WachtZufall.Aus(_startzahl, 78);
            for (var k = 0; k < WachtBesitz.Faecher; k++) { _besitz.Aufnehmen(WachtBeute.Fund(z, 6 + k)); }
            RaumBetreten(raum, 0);
            _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl + raum, true, null, _dungeon.Schwierigkeit, _besitz, new System.Collections.Generic.HashSet<int>());
            for (var f = 0; f < 3; f++) { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
            var ziel = WachtRaum.Punkt(_raum.Dinge[truhe].Ort);
            var alle = new System.Collections.Generic.List<WachtEreignis>();
            var voll = false;
            for (var i = 0; i < 1200 && !voll; i++)
            {
                _welt.Schritt(new WachtEingabe(Zeiger: ziel, Klick: i % 30 == 0, Halten: true));
                alle.AddRange(_welt.Ereignisse);
                voll = alle.Exists(e => e.Art == WachtArt.TascheVoll);
            }
            BildNeu();
            _anzeige.Runde(_welt);
            LageZeigen();
            // erst nach Runde: sie setzt den Satz oben zurueck, der Spieler sieht die Meldung wie im Spiel
            foreach (var e in alle) { _anzeige.Ereignis(e); }
            Spielen();
            await Bilder(20);
            Pruefen($"{art}: Tasche voll, Truhe bleibt zu und meldet es", voll && System.Linq.Enumerable.Contains(_welt.Offen, truhe));
            await Bild($"{art}_1_truhe_zu");
            // Tasche oeffnen
            if (controller) { await Druecken(Knopf(JoyButton.Y, true), Knopf(JoyButton.Y, false)); }
            else { await Druecken(Taste(Key.I, true), Taste(Key.I, false)); }
            Pruefen($"{art}: Tasche geht auf, gewaehlt ist {_tafel.Fokus}", _inTasche && !_laeuft);
            Pruefen($"{art}: Geraet erkannt ({Geraet.Jetzt})", Controller == controller);
            await Bild($"{art}_2_tasche_offen");
            // ein Fundstueck zu Asche: mit der Maus aufs erste Fach zeigen und rechts klicken, mit dem Controller Y auf dem gewaehlten Fach
            var vorher = _besitz.Asche;
            if (controller) { await Druecken(Knopf(JoyButton.Y, true), Knopf(JoyButton.Y, false)); }
            else if (_tafel.Mitte("fach_0") is { } m)
            {
                Input.WarpMouse(m);
                ArkadeFesthalten.Senden(new InputEventMouseMotion { Position = m, GlobalPosition = m, Relative = new Vector2(12, 0) });
                await Bilder(3);
                await Druecken(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true, Position = m, GlobalPosition = m },
                    new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = false, Position = m, GlobalPosition = m });
            }
            var frei = System.Linq.Enumerable.Count(_besitz.Fach, f => f is null);
            Pruefen($"{art}: ein Fundstueck zu Asche (Asche {vorher} -> {_besitz.Asche}, freie Faecher {frei}), Tasche noch offen", frei == 1 && _besitz.Asche > vorher && _inTasche);
            await Bild($"{art}_3_zu_asche");
            // Tasche schliessen: I bzw. B, dann laeuft das Spiel weiter und die Truhe geht auf, ohne dass der Held sich bewegt
            if (controller) { await Druecken(Knopf(JoyButton.B, true), Knopf(JoyButton.B, false)); }
            else { await Druecken(Taste(Key.I, true), Taste(Key.I, false)); }
            Pruefen($"{art}: Tasche zu, Spiel laeuft", !_inTasche && _laeuft);
            for (var i = 0; i < 60 && System.Linq.Enumerable.Contains(_welt.Offen, truhe); i++) { await Bilder(1); }
            frei = System.Linq.Enumerable.Count(_besitz.Fach, f => f is null);
            Pruefen($"{art}: Truhe offen, Fundstueck in der Tasche (freie Faecher {frei})", !System.Linq.Enumerable.Contains(_welt.Offen, truhe) && frei == 0);
            await Bild($"{art}_4_truhe_offen");
        }
        aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"fertig: {fehler} Fehler"));
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>
    /// Textprobe (Weisung ARK-31 Fund 3): zeichnet fuer jeden Raum aller 30 Dungeons Ortstafel, Titeltafel, Karte und einen langen Satz oben und
    /// schreibt jede Stelle, an der ein Text ueber den Rand seiner Tafel ragt, als <c>FEHLER:</c> in die Datei. <c>--wacht-textprobe-alt</c> ist die
    /// Gegenprobe mit den alten festen Breiten: dort muss die Probe anschlagen.
    /// </summary>
    private async void Textprobe(string datei, bool alt)
    {
        using var aus = new StreamWriter(datei) { AutoFlush = true };
        _tafel.Schliessen();
        _anzeige.Visible = true;
        _anzeige.AlteBreiten = alt;
        _anzeige.AlteKarte = alt;
        var fehler = new System.Collections.Generic.HashSet<string>();
        var bilder = 0;
        for (var a = 0; a < 3; a++)
        {
            for (var n = 1; n <= 10; n++)
            {
                DungeonBeginnen(a, n);
                for (var r = 0; r < _dungeon.Raeume.Count; r++)
                {
                    RaumBetreten(r, 0);
                    _besucht.UnionWith(System.Linq.Enumerable.Range(0, _dungeon.Raeume.Count));
                    _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl + r, true, null, _dungeon.Schwierigkeit, _besitz, Erledigt());
                    // ARK-56 Fund 6: fuer die Belegbilder das Bild des Raums neu bauen (sonst bliebe der Raum stehen, mit dem die Probe begann);
                    // die Tafeln pruefen braucht das Bild nicht, deshalb nur dort (spart Zeit)
                    if (Belegbild(r, n)) { BildNeu(); }
                    _anzeige.Runde(_welt);
                    LageZeigen();
                    _anzeige.Karte = true;
                    _anzeige.Titel();
                    _anzeige.Ereignis(new WachtEreignis(WachtArt.TascheVoll, default));
                    var liste = new System.Collections.Generic.List<string>();
                    _anzeige.Pruefung = liste;
                    _anzeige.QueueRedraw();
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    _anzeige.Pruefung = null;
                    bilder++;
                    if (Belegbild(r, n))
                    {
                        // Belegbilder neben der Datei: Titeltafel, Ortstafel und Karte am Anfang von Dungeon 1 und 10 jedes Abschnitts
                        // (Titeltafel und Satz blenden erst ein: die Anzeige laeuft 50 Bilder weiter wie im Spiel)
                        for (var w = 0; w < 50; w++) { _anzeige.Zeigen(1f / 60); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
                        GetViewport().GetTexture().GetImage().SavePng(string.Create(CultureInfo.InvariantCulture, $"{datei}_{(alt ? "alt" : "neu")}_a{a + 1}_d{n}.png"));
                    }
                    foreach (var f in liste) { if (fehler.Add(f)) { aus.WriteLine(f); } }
                }
            }
        }
        // jeder Story-Schnipsel als Tafel (ARK-36: 24 neue in Abschnitt 2 und 3): die Tafel muss ganz ins Bild passen; je Schnipsel ein Bild zum Lesen
        var fenster = GetViewport().GetVisibleRect();
        foreach (var s in _geschichte.Alle)
        {
            _tafel.Schnipsel(s.Titel, s.Text, string.Format(CultureInfo.InvariantCulture, T("gewusst"), s.Gewusst), T("schnipsel_weiter"), () => { });
            _anzeige.QueueRedraw();
            for (var w = 0; w < 3; w++) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
            bilder++;
            var f = _tafel.Flaeche;
            if (f is not { } r || !fenster.Encloses(r))
            {
                var satz = string.Create(CultureInfo.InvariantCulture, $"FEHLER: Schnipsel {s.Id} passt nicht ins Bild ({f}, Fenster {fenster.Size})");
                if (fehler.Add(satz)) { aus.WriteLine(satz); }
            }
            // ARK-46 Fund 6: die Karte ist offen (Tab, wie zuletzt im Raum); Tafel und Karte duerfen sich nie ueberlappen
            if (f is { } r2 && _anzeige.KarteFlaeche is { } k && r2.Intersects(k))
            {
                var satz = string.Create(CultureInfo.InvariantCulture, $"FEHLER: Schnipsel {s.Id} ueberlappt die Karte (Tafel {r2}, Karte {k})");
                if (fehler.Add(satz)) { aus.WriteLine(satz); }
            }
            GetViewport().GetTexture().GetImage().SavePng($"{datei}_schnipsel_{s.Id}.png");
        }
        _tafel.Schliessen();
        aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"fertig: {bilder} Bilder, {fehler.Count} Fehler, alte Breiten {(alt ? "ja" : "nein")}"));
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>Belegbilder der Textprobe: erster Raum von Dungeon 1 und 10 jedes Abschnitts.</summary>
    private static bool Belegbild(int raum, int dungeon) => raum == 0 && dungeon is 1 or 10;

    /// <summary>
    /// Bossprobe (Weisung ARK-36): je Boss ein Bild des Kampfs, je Angriff ein Bild der Warnung und eines vom Treffer, beim Engel dazu Flug und
    /// Erschoepfung, beim Gloeckner der Ruf; dazu Nahbilder jedes Bosses aus vier Blickwinkeln. Schreibt je Bild die gemessene Last neben die
    /// Vorhersage des Raums (<c>messung.csv</c>, Nicos Grenze 32 Aufrufe / 125 000 Dreiecke). Der Held steht still; die Regeln laufen Takt fuer Takt wie im Spiel.
    /// </summary>
    private async void Bossprobe(string ordner)
    {
        using var aus = new StreamWriter(ordner + "/messung.csv") { AutoFlush = true };
        aus.WriteLine("boss;bild;vorher_aufrufe;vorher_dreiecke;aufrufe;dreiecke;gegner");
        // Fund 4 (ARK-46): liegt eine Warnung laenger als 0,25 s unter der Leiste, muss die Leiste durchsichtig sein (Gegenprobe --wacht-bossprobe-alt)
        using var warn = new StreamWriter(ordner + "/warnung.txt") { AutoFlush = true };
        _anzeige.AlteLeiste = Hat("--wacht-bossprobe-alt");
        _anzeige.AlteTafel = Hat("--wacht-tafel-alt");
        var (unterZeit, warnFehler, warnGesehen, aktuell) = (0f, 0, 0, "");
        var (huelleNeu, huelleAlt) = (0, 0);
        _tafel.Schliessen();
        _anzeige.Visible = true;
        // wie in der Raumprobe: ohne Fernformen gilt der Wert fuer jeden Bildschirm
        _fenster.MeshLodThreshold = 0;
        string[][] angriffe = [["glocke", "welle", "ruf"], ["blitz", "sprung"], ["federn", "sturz", "feuerkreis"]];
        for (var a = 0; a < 3; a++)
        {
            DungeonBeginnen(a, 10);
            var nr = _dungeon.Hauptweg[^1];
            RaumBetreten(nr, 0);
            _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl + nr, false, null, _dungeon.Schwierigkeit, _besitz, Erledigt());
            BildNeu();
            _anzeige.Runde(_welt);
            LageZeigen();
            for (var f = 0; f < 3; f++) { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
            var boss = System.Linq.Enumerable.First(_welt.Gegner, g => g.Boss);
            var name = WachtWelt.Schluessel(boss.Art);
            if (Hat("--wacht-bossnah")) { await Nahbilder(); await Nebenraum(); continue; }
            // der Held nahe der Mitte, der Boss rechts neben ihm im Bild (die Kamera schaut um 45 Grad gedreht)
            var mitte = new System.Numerics.Vector2(_raum.Breite / 2, _raum.Tiefe / 2);
            var held = System.Linq.Enumerable.First(System.Linq.Enumerable.Range(0, 300).Select(i => mitte + (new System.Numerics.Vector2((i % 17) - 8, (i / 17) - 8) * 0.6f)),
                p => _raum.Frei(p, 1.2f) && _raum.Frei(p + new System.Numerics.Vector2(2.4f, -2.4f), boss.Platz) && _raum.FreieLinie(p, p + new System.Numerics.Vector2(2.4f, -2.4f), 0.5f));
            void Hinstellen(float weit)
            {
                _welt.HeldNach(held);
                _welt.HeldAuffuellen();
                _welt.BossNach(boss, held + (new System.Numerics.Vector2(1, -1) * (weit / MathF.Sqrt(2))));
                _bild.Merken();
            }
            void Takte(int n)
            {
                for (var i = 0; i < n; i++)
                {
                    _bild.Merken();
                    // nach dem Ruf sollen die Aschlinge auf dem Bild bleiben: der Held wehrt sich nicht
                    _welt.Schritt(default);
                    foreach (var e in _welt.Ereignisse) { _bild.Ereignis(e); _anzeige.Ereignis(e); }
                    _bild.Zeigen(1, WachtWelt.Takt);
                    _anzeige.Zeigen(WachtWelt.Takt);
                    var unter = _bild.WarnungIn(_anzeige.LeisteFlaeche);
                    unterZeit = unter ? unterZeit + WachtWelt.Takt : 0;
                    if (unter) { warnGesehen++; }
                    if (unter && unterZeit > 0.25f && _anzeige.LeisteSicht > 0.3f)
                    {
                        warnFehler++;
                        warn.WriteLine(string.Create(CultureInfo.InvariantCulture, $"FEHLER: {name} {aktuell}: Warnung seit {unterZeit:0.00} s unter der Leiste, Leiste sichtbar {_anzeige.LeisteSicht:0.00}"));
                    }
                }
            }
            async System.Threading.Tasks.Task Bild(string bild)
            {
                var (auf, drei) = (0, 0);
                for (var b = 0; b < 8; b++)
                {
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    // Godot zaehlt beim Licht der Laterne zwar die Dreiecke des Schattens, aber nicht seine Aufrufe: hier kommen seine sechs Seiten voll dazu (je ein Aufruf)
                    int S(Viewport.RenderInfo was) => _fenster.GetRenderInfo(Viewport.RenderInfoType.Shadow, was) + (was == Viewport.RenderInfo.DrawCallsInFrame ? _bild.LaternenAufrufe : 0);
                    int L(Viewport.RenderInfo was) => _fenster.GetRenderInfo(Viewport.RenderInfoType.Visible, was) + S(was);
                    if (b >= 4) { (auf, drei) = (Math.Max(auf, L(Viewport.RenderInfo.DrawCallsInFrame)), Math.Max(drei, L(Viewport.RenderInfo.PrimitivesInFrame))); }
                }
                GetViewport().GetTexture().GetImage().SavePng($"{ordner}/{a + 1}_{name}_{bild}.png");
                LeistePruefen($"{a + 1}_{name}_{bild}");
                var k = _dungeon.Raeume[nr].Kosten;
                aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{name};{bild};{k.Aufrufe};{k.Dreiecke};{auf};{drei};{_welt.Gegner.Count}"));
            }
            Hinstellen(3.4f);
            boss.Tun = AschlingTun.Kommt;
            boss.Bereit = 99;
            // bis die Titeltafel des Dungeons ausgeblendet ist
            Takte(260);
            Hinstellen(3.4f);
            Takte(20);
            await Bild("0_kampf");
            foreach (var angriff in angriffe[a])
            {
                aktuell = angriff;
                Hinstellen(angriff is "glocke" ? 2.4f : 3.4f);
                _welt.Erzwingen(boss, angriff);
                WachtGefahr? g = null;
                for (var i = 0; i < 400 && (g is null || g.Alter < g.Warnung * 0.7f); i++) { Takte(1); g ??= System.Linq.Enumerable.FirstOrDefault(_welt.Gefahren); }
                await Bild($"{angriff}_1_warnung");
                if (angriff == "welle") { for (var i = 0; i < 400 && g!.Ring < 2.6f; i++) { Takte(1); } }
                else { for (var i = 0; i < 400 && g is not null && !(g.Scharf && g.Alter > g.Warnung + 0.07f); i++) { Takte(1); } }
                await Bild($"{angriff}_2_treffer");
                if (angriff == "sturz")
                {
                    for (var i = 0; i < 30; i++) { Takte(1); }
                    await Bild("sturz_3_erschoepft");
                }
                if (angriff == "blitz")
                {
                    var kette = (WachtGefahr?)null;
                    for (var i = 0; i < 200 && (kette is null || !(kette.Scharf && kette.Alter > kette.Warnung + 0.05f)); i++) { Takte(1); kette ??= System.Linq.Enumerable.FirstOrDefault(_welt.Gefahren, x => x.Angriff == "kette"); if (kette is not null && !kette.Scharf && kette.Alter > kette.Warnung * 0.6f && !System.IO.File.Exists($"{ordner}/{a + 1}_{name}_kette_1_warnung.png")) { await Bild("kette_1_warnung"); } }
                    await Bild("kette_2_treffer");
                }
                if (angriff == "ruf") { Takte(50); await Bild("ruf_3_aschlinge"); }
                // bis der Boss wieder geht und alles verschwunden ist
                for (var i = 0; i < 600 && (_welt.Gefahren.Count > 0 || boss.BossTun != WachtBossTun.Geht); i++) { Takte(1); }
                boss.Bereit = 99;
            }
            warn.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{name}: Takte mit Warnung unter der Leiste {warnGesehen}, Fehler bisher {warnFehler}"));
            await Nahbilder();
            await Nebenraum();

            // ARK-56 Fund 6 und 7: je Abschnitt ein Nebenraum (nicht der Bossraum), bevorzugt mit Glutspalt und Feuerschalen; der Held steht daneben.
            // Erst ein Bild OHNE neu gebautes Bild (Gegenprobe: dort steht noch der Bossraum), dann mit BildNeu (der Nebenraum in seinem Stein).
            async System.Threading.Tasks.Task Nebenraum()
            {
                int Wert(int i) => (_dungeon.Raeume[i].Grube.Count > 0 ? 10 : 0) + System.Linq.Enumerable.Count(_dungeon.Raeume[i].Dinge, d => d.Art == "feuerschale");
                var wahl = System.Linq.Enumerable.First(System.Linq.Enumerable.OrderByDescending(System.Linq.Enumerable.Where(System.Linq.Enumerable.Range(0, _dungeon.Raeume.Count), i => i != nr), Wert));
                var plan = _dungeon.Raeume[wahl];
                RaumBetreten(wahl, 0);
                _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl + wahl, true, null, _dungeon.Schwierigkeit, _besitz, Erledigt());
                var ziel = plan.Grube.Count > 0 ? WachtRaum.Mitte(System.Linq.Enumerable.First(plan.Grube).I, System.Linq.Enumerable.First(plan.Grube).J)
                    : System.Linq.Enumerable.FirstOrDefault(plan.Dinge, d => d.Art == "feuerschale") is { } fs ? WachtRaum.Mitte(fs.I, fs.J) : WachtRaum.Punkt(_raum.Start);
                var stand = System.Linq.Enumerable.First(System.Linq.Enumerable.Range(0, 400).Select(i => ziel + (new System.Numerics.Vector2((i % 21) - 10, (i / 21) - 10) * 0.4f)).OrderBy(p => MathF.Abs(System.Numerics.Vector2.Distance(p, ziel) - 2.6f)), p => _raum.Frei(p, 0.6f));
                _welt.HeldNach(stand);
                _anzeige.Runde(_welt);
                LageZeigen();
                for (var b = 0; b < 8; b++) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
                GetViewport().GetTexture().GetImage().SavePng($"{ordner}/{a + 1}_{name}_nebenraum_ohne_neubau.png");
                BildNeu();
                _anzeige.Runde(_welt);
                LageZeigen();
                for (var b = 0; b < 8; b++) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
                GetViewport().GetTexture().GetImage().SavePng($"{ordner}/{a + 1}_{name}_nebenraum_{plan.Form}.png");
                LeistePruefen($"{a + 1}_{name}_nebenraum_{plan.Form}");
                warn.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{name}: Nebenraum {wahl} {plan.Form}, Glutspalt {plan.Grube.Count} Zellen, Feuerschalen {System.Linq.Enumerable.Count(plan.Dinge, d => d.Art == "feuerschale")}"));
            }

            // ARK-63 Fund 6: liegt keine Warnung unter der Leiste, muss sie voll zu sehen sein (sonst FEHLER); mit Warnung darf sie durchsichtig sein
            void LeistePruefen(string bild)
            {
                // ARK-67 F9: die Ortstafel im Bild muss den Abschnitt des Raums nennen (Gegenprobe --wacht-tafel-alt)
                var ort = _anzeige.Lage is { } lage ? _anzeige.OrtSoll(lage) : "";
                var ortOk = _anzeige.GezeichneterOrt == ort;
                warn.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{(ortOk ? "" : "FEHLER: ")}tafel {bild}: gezeichnet \"{_anzeige.GezeichneterOrt}\", soll \"{ort}\""));
                if (!ortOk) { warnFehler++; }
                var unter = _bild.WarnungIn(_anzeige.LeisteFlaeche);
                warn.WriteLine(string.Create(CultureInfo.InvariantCulture, $"leiste {bild}: Warnung darunter {(unter ? "ja" : "nein")}, Sicht {_anzeige.LeisteSicht:0.00}"));
                if (!unter && _anzeige.LeisteSicht < 0.99f) { warnFehler++; warn.WriteLine($"FEHLER: {bild}: Leiste blass ohne Warnung"); }
            }

            // Nahbilder aus vier Blickwinkeln von der Seite und dieselben von schraeg oben wie im Spiel (Neigung der Spielkamera)
            async System.Threading.Tasks.Task Nahbilder()
            {
                // Kampfhaltungen (ARK-56 Fund 1): je Boss zwei Bewegungen aus dem Kampf an der Stelle, an der sie am weitesten ausholen
                (string, string, float)[] haltungen = boss.Art switch
                {
                    WachtBossArt.Gloeckner => [("glocke", WachtAschling.GlockenHieb, 0.45f), ("gehen", WachtAschling.Gang, 0.3f)],
                    WachtBossArt.Donnerfuerst => [("blitz", "Spell_Simple_Shoot", 0.5f), ("gehen", WachtAschling.Gang, 0.3f)],
                    _ => [("federn", "Spell_Simple_Shoot", 0.5f), ("erschoepft", WachtAschling.Erschoepft, 0.5f)],
                };
                var arten = new List<(string Art, float Neigung, (string, float)? Haltung)> { ("nah", 6f, null) };
                arten.AddRange(haltungen.Select(h => ("kampf_" + h.Item1, 6f, ((string, float)?)(h.Item2, h.Item3))));
                foreach (var (art, neigung, haltung) in arten)
                {
                    foreach (var winkel in new[] { 0, 90, 180, 270 })
                    {
                        var v = _bild.BossBild(this, boss.Art, winkel, new Vector2I(700, 900), _zahlen, neigung, haltung);
                        for (var b = 0; b < 6; b++) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
                        v.GetTexture().GetImage().SavePng($"{ordner}/{a + 1}_{name}_{art}_{winkel:000}.png");
                        // ARK-63 Fund 4: liegt die ganze Figur im Bild? Gegenprobe mit der alten festen Kamera
                        var (punkte, alte) = _bild.BossBildHuelle;
                        v.AddChild(alte);
                        int Draussen(Camera3D k) => punkte.Count(p => k.UnprojectPosition(p) is var q && (q.X < 0 || q.Y < 0 || q.X > 700 || q.Y > 900));
                        var (neu, alt) = (Draussen(v.GetCamera3D()), Draussen(alte));
                        huelleNeu += neu; huelleAlt += alt;
                        warn.WriteLine($"huelle {a + 1}_{name}_{art}_{winkel:000}: {punkte.Length} Punkte, ausserhalb des Bildes {neu}, alte Kamera {alt}, Abstand {v.GetCamera3D().Position.Length():0.00} m");
                        if (neu > 0) { warnFehler++; warn.WriteLine($"FEHLER: {a + 1}_{name}_{art}_{winkel:000} ragt aus dem Bild"); }
                        v.QueueFree();
                    }
                }
            }
        }
        warn.WriteLine($"huelle gesamt: ausserhalb des Bildes {huelleNeu} Punkte, alte Kamera (Gegenprobe) {huelleAlt}");
        if (huelleAlt == 0) { warnFehler++; warn.WriteLine("FEHLER: Gegenprobe alte Kamera schneidet nichts ab"); }
        warn.WriteLine(warnFehler == 0 ? "ok: keine Warnung unter sichtbarer Leiste, jede Figur ganz im Bild" : $"Fehler gesamt {warnFehler}");
        ArkadeEnde.Beenden(GetTree());
    }
}
