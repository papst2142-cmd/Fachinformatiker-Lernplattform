using System.Text.Json;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Automatenspiel „Lichtleiter“ (Weisungen ARK-1/ARK-2, Konzept Fassung 3): ein kleines Reparatur-U-Boot flickt ein Internetkabel vor dem
/// laufenden Signal. Dieses Skript verbindet <see cref="Regeln"/> (rechnen),
/// <see cref="Meereswelt"/> (zeichnen), <see cref="Anzeige"/> und <see cref="Klang"/>; Zahlen, Texte und Modelle kommen aus dem Paket.
/// Zum Pruefen: <c>--wiedergabe &lt;datei&gt;</c> spielt aufgezeichnete Eingaben ab (<c>--ab &lt;sekunde&gt;</c> springt vor), <c>--zaehlen</c> meldet Dreiecke und Zeichenaufrufe (dazu SCHILDER, EISFINGER und TAFEL, Gegenproben <c>--schild-falsch</c>, <c>--eis-falsch</c> und <c>--tafel-einspaltig</c>),
/// <c>--mission &lt;datei ohne .json&gt;</c> waehlt die Mission, <c>--geisterachse</c> prueft einen ausgeschalteten Controller (ARK-80), <c>--zielprobe</c> Maus, Controller und Finger (ARK-86), <c>--alles-offen</c> gibt die ganze Seekarte frei.
/// </summary>
public partial class LichtleiterSpiel : ArkadeSpiel
{
    private const string Ordner = "res://arkade/arkade_lichtleiter/";

    private IReadOnlyDictionary<string, string> _texte = null!;
    private Werte _werte = null!;
    private Dictionary<string, Schildtext> _schilder = null!;
    /// <summary>Erst wenn die Welt vorbereitet ist, werden Welt und Anzeige sichtbar und das Spiel laeuft.</summary>
    private bool _bereit;
    private Startbild? _start;
    /// <summary>Alle Missionen des Pakets nach Dateiname: eine neue Mission braucht nur eine Datei im Paket.</summary>
    private List<(string Datei, Abschnitt Abschnitt)> _missionen = [];
    private int _mission;
    private Meereswelt _welt = null!;
    private Anzeige _anzeige = null!;
    private Klang _klang = null!;
    private Regeln? _regeln;
    private Eingabe[]? _wiedergabe;
    private int _schritt;
    private double _rest;
    private bool _laeuft;
    private double _endeIn = -1;
    private bool _zaehlen;
    private bool _hinweisFalsch;
    private SchilderPruefung? _pruefung;
    /// <summary>Liest jede Tafel einmal nach dem Malen zurueck und schreibt das Ergebnis in den Arkade-Bericht (Weisung ARK-157 F2).</summary>
    private TafelSelbstpruefung? _selbst;
    private double _zaehlZeit;
    private (ulong Dreiecke, ulong Aufrufe, ulong Davon3D) _hoechstens;
    private Viewport.Msaa _kantenVorher;
    private readonly ArkadeFadenkreuz _kreuz = new();
    private const ulong MausRuht = 6000;
    private ulong _mausZuletzt;
    /// <summary>Bleibt in der Pause stehen, dort gibt es kein Fadenkreuz.</summary>
    private (float X, float Y)? _ziel;

    protected override void Beginnen()
    {
        _texte = JsonSerializer.Deserialize<Dictionary<string, string>>(Lesen("texte.json"))!;
        // vom ersten Bild an sichtbar, nicht erst nach dem Laden (ARK-112)
        _start = new Startbild(_texte["titel"], _texte["untertitel"], _texte["vorbereiten"]);
        AddChild(_start);
        _werte = Werte.Lesen(Lesen("werte.json"));
        _ausbau = new Ausbau(Lesen("ausbau.json"), Lesen("werte.json"));
        _schilder = Schilder(Lesen("schilder.json"));
        _missionen = [.. DirAccess.GetFilesAt(Ordner + "abschnitte").Where(d => d.EndsWith(".json", StringComparison.Ordinal)).Order(StringComparer.Ordinal)
            .Select(d => (d[..^5], Abschnitt.Lesen(Lesen("abschnitte/" + d))))];
        if (_missionen.Count == 0)
        {
            throw new FileNotFoundException(Ordner + "abschnitte");
        }
        // glatte Kanten nur auf den staerkeren Stufen; beim Verlassen gilt wieder die Einstellung der App
        _kantenVorher = GetViewport().Msaa3D;
        GetViewport().Msaa3D = Kontext.Grafik switch { ArkadeGrafik.Hoch => Viewport.Msaa.Msaa4X, ArkadeGrafik.Mittel => Viewport.Msaa.Msaa2X, _ => Viewport.Msaa.Disabled };
        _klang = new Klang(Kontext.Ton, Kontext.Musik);
        AddChild(_klang);
        _anzeige = new Anzeige(_texte, Geraet) { Finger = Kontext.Touch };
        _anzeige.PauseGedrueckt += Pausieren;
        AddChild(_anzeige);
        // das gemeinsame Fadenkreuz haelt den Zeiger fest; gezeichnet wird es mit der Anzeige, das spart seine Zeichenaufrufe
        _kreuz.Modulate = Colors.Transparent;
        _anzeige.AddChild(_kreuz);
        if (!Kontext.Touch)
        {
            // am Bildschirm macht Godot aus jedem Finger auch einen Mausklick, dort darf er nichts ausloesen
            ArkadeEingabe.MausTaste(Tasten.Echolot, MouseButton.Left);
            ArkadeEingabe.MausTaste(Tasten.Greifarm, MouseButton.Right);
        }
        Tasten.Abzuege();
        Input.JoyConnectionChanged += ControllerWechsel;
        // auf den Schildern steht, was auf den Bildschirmknoepfen dieses Spiels steht
        ArkadeEingabe.FingerNamen(Tasten.Schweben.Select(a => (a, "linker Stick")).Append((Tasten.Echolot, _texte["echolot"])).Append((Tasten.Greifarm, _texte["greifarm"])).ToDictionary(n => n.Item1, n => n.Item2));
        var angaben = OS.GetCmdlineUserArgs();
        MitschriftBeginnen(angaben);
        _allesOffen = angaben.Contains("--alles-offen");
        _helligkeit = Math.Clamp(Holen(Vorlieben, t => JsonSerializer.Deserialize<Dictionary<string, int>>(t) ?? [])?.GetValueOrDefault("helligkeit") ?? 0, 0, Helligkeiten.Length - 1);
        // ohne Angabe steht die Karte dort, wo es weitergeht
        MissionWaehlen(Array.IndexOf(angaben, "--mission") is >= 0 and var n && n + 1 < angaben.Length ? _missionen.FindIndex(m => m.Datei == angaben[n + 1])
            : _missionen.FindIndex(m => m.Abschnitt.Nummer == Math.Min(Erreicht(), Reise.Stationen)));
        _zaehlen = angaben.Contains("--zaehlen");
        _selbst = new TafelSelbstpruefung(Kontext.Protokoll ?? (z => GD.Print(z)));
        // ARK-159: jede fuer eine neue Bildgroesse neu gebaute Tafel steht mit Lage und Ergebnis im Arkade-Bericht (nur bei einem Groessenwechsel, nie je Bild)
        _anzeige.Nachgebaut += Kontext.Protokoll ?? (z => GD.Print(z));
        _anzeige.NieNachbauen = angaben.Contains("--tafel-nie-neu");
        _pruefung = _zaehlen ? new SchilderPruefung(ArkadeFesthalten.Laden<Mesh>(Ordner + "modelle/boot.res").GetFaces()) : null;
        if (_zaehlen)
        {
            var doppelt = ArkadeBelegung.Doppelt([("Schweben", Tasten.Schweben.SelectMany(ArkadeEingabe.Womit)), ("Echolot", ArkadeEingabe.Womit(Tasten.Echolot)), ("Greifarm", ArkadeEingabe.Womit(Tasten.Greifarm)), ("Pause", ArkadeEingabe.Womit(Tasten.Pause))]);
            GD.Print("TASTEN doppelt belegt: " + (doppelt.Count == 0 ? "keine" : string.Join(", ", doppelt)));
        }
        _welt.Schilder.Falsch = angaben.Contains("--schild-falsch");
        _welt.EisFalsch = angaben.Contains("--eis-falsch");
        _hinweisFalsch = angaben.Contains("--hinweis-falsch");
        _anzeige.Einspaltig = angaben.Contains("--tafel-einspaltig");
        if (_zaehlen)
        {
            _anzeige.TafelOffen += TafelPruefen;
        }
        Bereitmachen();
        BestenLaden(!angaben.Contains("--wiedergabe") && !angaben.Contains("--geisterachse") && !angaben.Contains("--geisterachse-ohne") && !angaben.Contains("--zielprobe"));
        GeisterachseBeginnen(angaben);
        ZielprobeBeginnen(angaben);
        if (_geist || _zielprobe)
        {
            return;
        }
        KnopfprobeBeginnen(angaben);
        if (Array.IndexOf(angaben, "--wiedergabe") is >= 0 and var i && i + 1 < angaben.Length)
        {
            var zeilen = File.ReadAllLines(angaben[i + 1]);
            _wiedergabe = [.. zeilen.Skip(1).Select(Aufzeichnung.Lesen)];
            Neu(zeilen[0] == "ruhig");
            // --ab <sekunde>: bis dahin nur rechnen, nicht zeigen
            var ab = Array.IndexOf(angaben, "--ab") is >= 0 and var j && j + 1 < angaben.Length ? int.Parse(angaben[j + 1], System.Globalization.CultureInfo.InvariantCulture) * 60 : 0;
            // Neu() hat die Regeln eben angelegt; ohne sie gibt es nichts vorzurechnen
            while (_regeln is { Ausgang: Ausgang.Laeuft } r && _schritt < ab)
            {
                r.Schritt(_wiedergabe[_schritt++]);
            }
            return;
        }
        StartTafel();
    }

    public override void _ExitTree()
    {
        _selbst?.Dispose();
        _selbst = null;
        if (_anzeige is not null)
        {
            Input.JoyConnectionChanged -= ControllerWechsel;
            ArkadeEingabe.Umbelegt -= SchilderZeigen;
            _mitschrift?.Dispose();
            if (_pruefung is not null)
            {
                GD.Print(_pruefung.Ergebnis());
                GD.Print(_welt.EisErgebnis());
            }
            GetViewport().Msaa3D = _kantenVorher;
            if (_welt.GetParent() is null)
            {
                // waehrend des Schlussbilds und waehrend die anderen Meere vorbereitet werden haengt die Meereswelt nicht im Baum: niemand sonst gibt
                // sie frei, und Godot stuerzte beim Beenden ab
                _welt.Free();
            }
        }
    }

    /// <summary>Das Fenster wird geschlossen (Weisung ARK-141).</summary>
    private bool _schliesst;

    /// <summary>
    /// Ob die Vorbereitung weitergehen darf. Nach dem X nicht mehr: sonst liesse ein letztes Bild den Treiber noch ein Programm bauen, und erst danach ginge das
    /// Fenster zu (gemessen 8,7 s bei zwei Spielen zugleich). Beim Beenden kann das Spiel schon freigegeben sein, waehrend ein Schritt noch wartet.
    /// </summary>
    private bool DarfVorbereiten => !_schliesst && IsInstanceValid(this) && IsInsideTree();

    private async void Bereitmachen()
    {
        (_welt.Visible, _anzeige.Visible) = (false, false);
        Geraet.Gewechselt += SchilderZeigen;
        ArkadeEingabe.Umbelegt += SchilderZeigen;
        // ein X, das waehrend des Ladens kam, erfaehrt das Spiel erst im naechsten Bild: vorher weder Schilder malen noch die Welt aufbauen, sonst wartet das Ende darauf
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!DarfVorbereiten)
        {
            return;
        }
        // das erste Bild mit einer 3D-Ansicht kostet allein schon viel (Software-Grafik rund 0,8 s): es bekommt nichts dazu
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (!DarfVorbereiten)
        {
            return;
        }
        if (await WeltVorbereiten() && DarfVorbereiten)
        {
            await AndereMeereVorbereiten();
        }
        if (!DarfVorbereiten)
        {
            return;
        }
        // Welt und Anzeige sind unter dem Startbild schon einmal gezeichnet: es geht im selben Schritt, in dem das Spiel bereit ist. Bliebe es ein Bild
        // laenger liegen, fingen seine Flaeche Klicks ab (Knopf-Probe mit angehaltenem Zeichnen: jeder Mausklick und Finger ging ins Leere).
        _start?.QueueFree();
        _start = null;
        (_welt.Visible, _anzeige.Visible, _bereit) = (true, true, true);
        _anzeige.Bereit();
        GD.Print($"START spielbar nach {Time.GetTicksMsec()} ms");
    }

    /// <summary>Ein Bild unter dieser Dauer (ms) zeigt: die Programme lagen schon im Vorrat, beim naechsten Mal doppelt so viele neue Programme.</summary>
    private const ulong SchnellesBild = 250;

    /// <summary>
    /// Ab dieser Dauer je neuem Programm (ms, im Mittel) musste der Treiber es erst bauen, sein Vorrat war leer. Gemessen auf Software-Grafik mit Vorboten: 210 bis 340 ms
    /// je Programm mit leerem Vorrat, hoechstens 30 ms mit vollem.
    /// </summary>
    private const ulong LangesProgramm = 100;

    /// <summary>
    /// Dieselbe Grenze fuer OpenGL (ms je Programm in einem Bild): Dort gibt es keine Vorboten, die Zeit enthaelt das Zeichnen des ganzen Bildes. Mit der kleinen
    /// Grenze hielte ein langsamer Rechner jeden Start fuer den ersten und bereitete jedes Mal alle Meere vor (gemessen 10,2 statt 5,9 s).
    /// </summary>
    private const ulong LangesProgrammOpenGl = 1000;

    /// <summary>Programme (Shader), die Godot in diesem Spiel schon einmal gezeichnet hat.</summary>
    private readonly HashSet<Programm> _gezeichnet = [];

    /// <summary>Programme, die schon ein Vorbote angefordert hat (ein einzelnes Modell kann ausserhalb des Scheinwerfers liegen, eine Schar nie).</summary>
    private readonly HashSet<(Programm Was, bool Einzeln)> _angefordert = [];

    /// <summary>Was ein Grafik-Programm ausmacht: der Shader, der Aufbau des Netzes und was jedes Stueck einer Schar mitbringt und ob es den Scheinwerfer gibt.</summary>
    private readonly record struct Programm(ulong Shader, long Netz, int Stueck, bool Scheinwerfer);

    /// <summary>
    /// Weisung ARK-112: Beim allerersten Start muss der Grafiktreiber im ersten Bild mit der Welt die Programme aller Stoffe bauen. Vorher geschah das in
    /// EINEM Bild (Software-Grafik rund 26 s, das Fenster stand so lange hellblau und reagierte nicht). Jetzt: die Welt wird einmal aufgebaut, Godot bekommt
    /// alle Stoffe auf einmal zum Vorbereiten (Kamera sieht noch nichts), dann wird sie Teil fuer Teil hinter dem Startbild aufgedeckt. Jedes Bild baut nur
    /// EIN Programm, das Fenster bleibt dazwischen bedienbar und der Balken waechst. Ab dem zweiten Start liegen die Programme im Vorrat des
    /// Treibers, dann sind es wenige Bilder.
    /// </summary>
    private async Task<bool> WeltVorbereiten()
    {
        var t0 = Time.GetTicksMsec();
        _tafel = 0;
        // auch wenn schon eine Tafel offen ist: hinter dem Startbild sieht sie niemand, und ihr Grafik-Programm wird jetzt mit gebaut
        _welt.Schilder.Verdeckt = false;
        var kalt = await Aufdecken(_welt, _regeln!, 0, Anteil);
        if (!DarfVorbereiten)
        {
            return false;
        }
        // die Anzeige unter dem Startbild einmal zeichnen
        _anzeige.Visible = true;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (!DarfVorbereiten)
        {
            return false;
        }
        _start?.Fortschritt(kalt ? Anteil : 1);
        GD.Print($"START Welt vorbereitet in {Time.GetTicksMsec() - t0} ms, Vorrat {(kalt ? "leer" : "da")}");
        return kalt;
    }

    /// <summary>Die naechste Hinweistafel, die noch beschriftet werden muss.</summary>
    private int _tafel = int.MaxValue;

    /// <summary>Beschriftet eine Tafel (rund 40 ms). Je Bild nur eine, damit ein X dazwischen wirkt, und solange Godots Hilfsstraenge ohnehin die Programme bauen.</summary>
    private void TafelMalen()
    {
        if (_tafel < _welt.Schilder.Anzahl)
        {
            // nur hier, beim Laden hinter dem Startbild, prueft die Selbstpruefung: nie waehrend des Spiels
            _selbst?.An = true;
            _welt.Schilder.Beschriften(_tafel++, Geraet.Jetzt);
            _selbst?.An = false;
        }
    }

    /// <summary>Anteil des Balkens fuer die erste Welt; der Rest gehoert den anderen Meeren, wenn sie vorbereitet werden.</summary>
    private const float Anteil = 0.3f;

    /// <summary>
    /// Fand der erste Abschnitt den Vorrat des Treibers leer (allererster Start, ein Programm ab <see cref="LangesProgramm"/>), stuende beim ersten Wechsel in ein anderes Meer wieder ein langes
    /// Bild an (gemessen auf Software-Grafik: Nordmeer 5,5 s in einem Bild). Darum hier, noch hinter dem Startbild, je Landschaft, Fernsicht und
    /// Tageszeit einen Abschnitt einmal aufbauen und zeichnen. Ab dem zweiten Start ist der Vorrat da, dann entfaellt dieser Schritt.
    /// </summary>
    private async Task AndereMeereVorbereiten()
    {
        var t0 = Time.GetTicksMsec();
        var a = _regeln!.Abschnitt;
        var vertreter = _missionen.Select(m => m.Abschnitt).GroupBy(x => (x.Kulisse.Landschaft, x.Kulisse.Ferne, x.Nacht))
            .Where(g => g.Key != (a.Kulisse.Landschaft, a.Kulisse.Ferne, a.Nacht)).Select(g => g.First()).ToList();
        var eigene = _welt;
        // die eigene Welt geht kurz aus dem Baum: je Bild darf nur eine Kamera und eine Umgebung gelten (_ExitTree gibt sie frei, falls das Spiel jetzt endet)
        RemoveChild(eigene);
        for (var i = 0; i < vertreter.Count && DarfVorbereiten; i++)
        {
            var probe = new Meereswelt(vertreter[i], Kontext.Grafik, _schilder) { Finger = Kontext.Touch, Helligkeit = _helligkeit };
            AddChild(probe);
            await Aufdecken(probe, new Regeln(vertreter[i], _werte, true), Anteil + ((1 - Anteil) * i / vertreter.Count), Anteil + ((1 - Anteil) * (i + 1) / vertreter.Count), true);
            if (!DarfVorbereiten)
            {
                // das Ende raeumt die Probewelt mit dem Spiel ab
                return;
            }
            RemoveChild(probe);
            probe.QueueFree();
        }
        if (!DarfVorbereiten)
        {
            return;
        }
        AddChild(eigene);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (!DarfVorbereiten)
        {
            return;
        }
        _start?.Fortschritt(1);
        GD.Print($"START andere Meere vorbereitet in {Time.GetTicksMsec() - t0} ms, {vertreter.Count} Welten");
    }

    /// <summary>
    /// Baut eine Welt einmal auf und deckt sie Teil fuer Teil auf; Rueckgabe: ob Programme im Vorrat des Treibers fehlten (<paramref name="kalt"/>: das ist schon bekannt).
    /// Weisung ARK-141: der Treiber baut ein Programm erst, wenn es zum ersten Mal zeichnet (Software-Grafik rund 4 s), und solange wirkt kein X. Darum zeigt
    /// jedes Bild hoechstens ein neues Programm, dazu alle Teile, deren Programme schon liefen. Nur mit vollem Vorrat werden es jedes Mal doppelt so viele.
    /// Weisung ARK-147, gemessen: Godot zeichnet einen Stoff sonst zuerst mit einer Fassung fuer alle Lagen (jede Art Licht, Schatten, Umgebung), waehrend es die
    /// passende baut; auf Software-Grafik kostet die erste 1,5 bis 4 s am Stueck, die passende 0,2 s. <see cref="Vorboten"/> fordern die passende vorher an.
    /// </summary>
    private async Task<bool> Aufdecken(Meereswelt welt, Regeln regeln, float von, float bis, bool kalt = false)
    {
        welt.Zeigen(regeln, 0, 0, _ziel);
        welt.Visible = true;
        // Stoffe ohne Lichtrechnung zuerst: ihre Programme sind am schnellsten gebaut
        List<GeometryInstance3D> teile = [.. welt.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>().Where(k => k.IsVisibleInTree()).OrderBy(MitLicht)];
        // zuerst stehen nur die Vorboten: Godot baut damit alle Programme im Hintergrund, gezeichnet wird nichts (Weisung ARK-147).
        // Auch die Scharen, die gerade leer sind, bekommen einen: ihre Modelle kommen erst im Lauf des Spiels.
        var boten = Vorboten.Stellen([.. welt.FindChildren("*", nameof(MultiMeshInstance3D), true, false).OfType<MultiMeshInstance3D>().Where(k => k.Multimesh is { Mesh: not null, InstanceCount: > 0 })
            .Where(k => Programme(k, welt.MitScheinwerfer).Count(p => _angefordert.Add((p, k is Einzeln))) > 0)]);
        foreach (var t in teile)
        {
            t.Visible = false;
        }
        var darf = await Vorboten.Abwarten(boten, () => DarfVorbereiten, TafelMalen);
        foreach (var b in boten.Where(IsInstanceValid))
        {
            b.QueueFree();
        }
        if (!darf)
        {
            return kalt;
        }
        while (_tafel < _welt.Schilder.Anzahl)
        {
            TafelMalen();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!DarfVorbereiten)
            {
                return kalt;
            }
        }
        var (bekannt, zeit, zahl) = (kalt, 0UL, 0UL);
        for (var (i, schub) = (0, 1); i < teile.Count;)
        {
            var (anfang, neue) = (i, 0);
            for (; i < teile.Count; i++)
            {
                var programme = Programme(teile[i], welt.MitScheinwerfer).Where(p => !_gezeichnet.Contains(p)).ToList();
                if (neue > 0 && neue + programme.Count > schub)
                {
                    break;
                }
                neue += programme.Count;
                _gezeichnet.UnionWith(programme);
                teile[i].Visible = true;
            }
            var t1 = Time.GetTicksMsec();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (!DarfVorbereiten)
            {
                return kalt;
            }
            var dauer = Time.GetTicksMsec() - t1;
            GD.Print($"START {regeln.Abschnitt.Nummer}: Teile {anfang + 1} bis {i} von {teile.Count}, {neue} neue Programme: {dauer} ms");
            // mit Vorboten im Mittel ueber alle bisherigen Programme: ein einzelnes zaehes Bild heisst noch nicht, dass der Vorrat leer ist
            (zeit, zahl) = neue > 0 ? (zeit + dauer, zahl + (ulong)neue) : (zeit, zahl);
            kalt = Vorboten.Moeglich ? bekannt || (zahl > 0 && zeit >= LangesProgramm * zahl) : kalt || (neue > 0 && dauer >= LangesProgrammOpenGl * (ulong)neue);
            schub = !kalt && dauer < SchnellesBild ? schub * 2 : 1;
            _start?.Fortschritt(von + ((bis - von) * i / teile.Count));
        }
        return kalt;
    }

    /// <summary>Womit ein Teil gezeichnet wird: je Flaeche der Shader seines Stoffs, bei Godots eigenen Stoffen der Stoff selbst.</summary>
    private static HashSet<Programm> Programme(GeometryInstance3D teil, bool scheinwerfer)
    {
        var schar = (teil as MultiMeshInstance3D)?.Multimesh;
        var netz = schar?.Mesh ?? (teil as MeshInstance3D)?.Mesh;
        return [.. Stoffe(teil).Select((s, i) => new Programm(s is ShaderMaterial { Shader: { } p } ? p.GetInstanceId() : s?.GetInstanceId() ?? 0,
            netz is ArrayMesh a ? (long)a.SurfaceGetFormat(i) : 0, schar is null ? 0 : 1 + (schar.UseColors ? 1 : 0) + (schar.UseCustomData ? 2 : 0), scheinwerfer))];
    }

    private static bool MitLicht(GeometryInstance3D teil) => Stoffe(teil).Any(s => s switch
    {
        ShaderMaterial { Shader: { } p } => !p.Code.Contains("render_mode unshaded", StringComparison.Ordinal),
        BaseMaterial3D b => b.ShadingMode != BaseMaterial3D.ShadingModeEnum.Unshaded,
        _ => true,
    });

    private static IEnumerable<Material?> Stoffe(GeometryInstance3D teil)
    {
        var netz = teil switch { MeshInstance3D m => m.Mesh, MultiMeshInstance3D m => m.Multimesh?.Mesh, _ => null };
        return Enumerable.Range(0, netz?.GetSurfaceCount() ?? 0).Select(i => teil.MaterialOverride ?? (teil as MeshInstance3D)?.GetSurfaceOverrideMaterial(i) ?? netz!.SurfaceGetMaterial(i));
    }

    private void SchilderZeigen() => _welt.Schilder.Beschriften(Geraet.Jetzt);

    private static string Lesen(string datei) => Godot.FileAccess.GetFileAsString(Ordner + datei) is { Length: > 0 } t ? t : throw new FileNotFoundException(Ordner + datei);

    /// <summary>Hinweistafeln aus dem Paket: je Schluessel zwei Zeilen mit Text und Aufgaben (<c>schweben</c>, <c>echolot</c>, <c>greifarm</c>) und Breite.</summary>
    private static Dictionary<string, Schildtext> Schilder(string json)
    {
        using var d = JsonDocument.Parse(json);
        return d.RootElement.EnumerateObject().ToDictionary(s => s.Name, s => new Schildtext(
            [.. s.Value.GetProperty("zeilen").EnumerateArray().Select(z => new ArkadeSchild.Zeile(z.GetProperty("text").GetString()!, [.. z.GetProperty("tasten").EnumerateArray().SelectMany(t => Tasten.Aufgaben(t.GetString()!))]))],
            s.Value.GetProperty("breite").GetSingle()));
    }

    // ---------- Ablauf ----------

    private void MissionWaehlen(int welche)
    {
        _mission = welche;
        WeltBauen(_missionen[welche].Abschnitt);
    }

    /// <summary>Baut die Welt eines Abschnitts auf; sie ist auch die Vorschau hinter der Starttafel.</summary>
    private void WeltBauen(Abschnitt a)
    {
        KuesteWeg();
        if (_welt is not null)
        {
            if (_welt.IsInsideTree())
            {
                RemoveChild(_welt);
            }
            _welt.QueueFree();
        }
        _welt = new Meereswelt(a, Kontext.Grafik, _schilder) { Finger = Kontext.Touch, Helligkeit = _helligkeit };
        AddChild(_welt);
        if (_bereit)
        {
            SchilderZeigen();
        }
        _anzeige.Etappe = _etappe;
        _anzeige.Abschnitt = a;
        _regeln = new Regeln(a, _werte, true);
    }

    private void Neu(bool ruhig)
    {
        // ein abgebrochener Versuch zaehlt bei Zeit und Reise mit
        VersuchZaehlen();
        var a = _regeln!.Abschnitt;
        if (_kueste is not null)
        {
            WeltBauen(a);
        }
        // die Anbauten der eingebauten Teile sitzen sichtbar am Boot; das zuletzt gewaehlte leuchtet zu Beginn einmal auf
        _welt.Ausbauen(_lauf.Teile, _neuerAnbau);
        _neuerAnbau = "";
        _regeln = new Regeln(a, _ausbau.Werte(Eingebaut), ruhig, _mit is { } m && _etappe > 1 ? m : null);
        _gezaehlt = false;
        SpielMitschreiben(ruhig);
        _klang.Gegner(a.Vorkommen.FirstOrDefault(v => v.Art == "boss")?.Sorte);
        (_laeuft, _rest, _schritt, _endeIn) = (true, 0, 0, -1);
        if (_etappe <= 1)
        {
            _klang.Neu();
            SanftAnfangen();
        }
        _anzeige.TafelWeg();
    }

    private void Pausieren() => Pausieren("");

    private void Pausieren(string grund)
    {
        if (!_laeuft || _wiedergabe is not null || _geist)
        {
            return;
        }
        _laeuft = false;
        _klang.Flicken(false);
        PauseTafel(grund);
    }

    private void Weiter()
    {
        _laeuft = true;
        _anzeige.TafelWeg();
    }

    private void Verlassen()
    {
        VersuchZaehlen();
        EndlosMerken();
        if (_knopfprobe && !_knopfHalle)
        {
            // die Knopfprobe zaehlt mit und prueft weiter; ganz am Ende verlaesst sie das Spiel wirklich
            _verlassen++;
            return;
        }
        Beenden(_regeln?.Punkte ?? 0);
    }

    // ---------- Jedes Bild ----------

    public override void _Process(double delta)
    {
        if (_geist && _bereit && _laeuft)
        {
            // vor allem anderen: die Probe kann den Abschnitt eben neu angefangen haben
            GeistBild(Math.Min(delta, 0.25));
        }
        if (_zielprobe && _bereit)
        {
            ZielprobeBild();
        }
        if (_regeln is not { } r)
        {
            return;
        }
        if (!_bereit)
        {
            Zaehlen(delta);
            return;
        }
        _klang.Mischen(_laeuft || _endeIn >= 0 || _kueste is not null, r.Zeit > 0 && _kueste is null, r.Knaeuel is { Da: true } || r.AlleAnker.Any(a => a.Haengt) || r.Boss is { Zustand: BossZustand.Kommt or BossZustand.Kampf }, (float)delta);
        if (KuesteLaeuft())
        {
            Zaehlen(delta);
            return;
        }
        // nach einem Haenger hoechstens eine Viertelsekunde nachholen
        var dt = Math.Min(delta, 0.25);
        if (_laeuft)
        {
            _rest += dt;
            while (_rest >= Regeln.Takt && _laeuft)
            {
                _rest -= Regeln.Takt;
                Rechnen(r);
            }
        }
        if (_endeIn >= 0 && (_endeIn -= dt) < 0)
        {
            if (r.Abschnitt.Kueste && r.Ausgang == Ausgang.Geschafft)
            {
                KuesteZeigen();
                return;
            }
            EndeTafel(r);
        }
        _anzeige.Fadenkreuz = _kreuz.An = _laeuft && Geraet.Maus;
        // --hinweis-falsch: Gegenprobe der Pruefung, die Hinweise bleiben wie vor ARK-66 hinter der Tafel stehen
        _welt.Schilder.Verdeckt = _anzeige.TafelSichtbar && !_hinweisFalsch;
        _welt.Zeigen(r, (float)dt, _laeuft ? (float)(_rest / Regeln.Takt) : 0f, _laeuft ? _ziel = Zielpunkt(r) : _ziel);
        // zielt ein Stick, steht das Fadenkreuz am Zielpunkt
        _anzeige.StickKreuz = _laeuft && _stickZielt && _ziel is { } z ? _welt.Kamera.UnprojectPosition(new Vector3(z.X, z.Y, 0)) : null;
        _anzeige.Zeigen(r, _welt.Kamera);
        BildMitschreiben();
        Zaehlen(delta);
        _pruefung?.Bild(_schilder, _anzeige.LeistenGross, _welt.Schilder, _welt.Kamera, _welt.Boot, _welt.AnkerPunkte, _anzeige.Felder(), dt);
    }

    private bool _stickZielt;
    /// <summary>Mit dem Finger gezogene Richtung fuer die Mine am Arm: der Daumen muss den Stick loslassen, um den Wurf zu druecken.</summary>
    private Vector2? _wurfRichtung;

    /// <summary>
    /// Wohin gerade gezielt wird: der Zielstick (Controller oder Bildschirm, ARK-86) geht vor, sonst die Maus; null = niemand zielt, dann hilft das Spiel.
    /// </summary>
    private (float X, float Y)? Zielpunkt(Regeln r)
    {
        var stick = ArkadeEingabe.ZielRichtung() is null ? (Vector2?)null : ArkadeEingabe.Ziel();
        if (r.AmArm is null || Geraet.Jetzt != ArkadeGeraet.Art.Finger)
        {
            _wurfRichtung = null;
        }
        else if (stick is not null)
        {
            _wurfRichtung = stick;
        }
        _stickZielt = (stick ??= _wurfRichtung) is not null;
        return stick is { } s ? r.StickZiel(s.X, s.Y) : MausZiel();
    }

    /// <summary>Am PC faehrt W A S D, die Maus zielt (Nico 24.12.2026): der Punkt der Spielebene unter dem Zeiger, sonst null.</summary>
    private (float X, float Y)? MausZiel()
    {
        if (!_kreuz.An)
        {
            return null;
        }
        var (kamera, maus) = (_welt.Kamera, GetViewport().GetMousePosition());
        return new Plane(Vector3.Back, 0).IntersectsRay(kamera.ProjectRayOrigin(maus), kamera.ProjectRayNormal(maus)) is { } p ? (p.X, p.Y) : null;
    }

    /// <summary>
    /// Solange das Fadenkreuz zu sehen ist, gilt es, auch wenn die Taste F wirft. Wer nur mit Tasten spielt und die Maus laenger liegen laesst, bekommt
    /// wieder die Zielhilfe, dann verschwindet das Fadenkreuz.
    /// </summary>
    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouse)
        {
            _mausZuletzt = Time.GetTicksMsec();
        }
        else if (Time.GetTicksMsec() - _mausZuletzt > MausRuht && e is InputEventKey && (e.IsActionPressed(Tasten.Echolot) || e.IsActionPressed(Tasten.Greifarm)))
        {
            Geraet.MausAus();
        }
    }

    private void Rechnen(Regeln r)
    {
        var e = _wiedergabe is { } w ? (_schritt < w.Length ? w[_schritt] : default) : Tasten.Lesen(Zielpunkt(r)) is var t && r.AmArm is not null && _anzeige.NurGezogen ? t with { Echolot = false } : t;
        _schritt++;
        _mitschrift?.WriteLine("E " + Aufzeichnung.Schreiben(e));
        foreach (var m in r.Schritt(e))
        {
            _welt.Aufblitzen(m);
            _klang.Spielen(m.Art, m.Text == "fern");
            if (_zaehlen && m.Art is (Ereignis.MineGeworfen or Ereignis.MineKnall))
            {
                GD.Print($"WURF {m.Art} {m.X:0.00} {m.Y:0.00}" + (m.Art == Ereignis.MineGeworfen && e.Ziel is { } z ? $" Zeiger bei {GetViewport().GetMousePosition()} zeigt auf {z.X:0.00} {z.Y:0.00}" : ""));
            }
        }
        GeistSchritt(r, e);
        _klang.Flicken(r.AmBruch is not null);
        if (r.Ausgang != Ausgang.Laeuft)
        {
            GD.Print($"LICHTLEITER {r.Ausgang} Zeit {r.Zeit:0.00} Punkte {r.Punkte} Balken {r.Balken}");
            if (_geist)
            {
                // die Probe faehrt weiter, bis ihre 60 Sekunden um sind (GeistBild faengt den Abschnitt neu an)
                return;
            }
            // das letzte Aufblitzen noch zeigen, dann die Tafel
            (_laeuft, _endeIn) = (false, 1.2);
        }
    }

    /// <summary>Je Sekunde die hoechsten Werte aller Bilder dieser Sekunde, damit keine volle Stelle zwischen zwei Messungen faellt.</summary>
    private void Zaehlen(double delta)
    {
        if (!_zaehlen)
        {
            return;
        }
        var jetzt = (RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame), RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),
            (ulong)GetViewport().GetRenderInfo(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.DrawCallsInFrame));
        _hoechstens = (Math.Max(_hoechstens.Dreiecke, jetzt.Item1), Math.Max(_hoechstens.Aufrufe, jetzt.Item2), Math.Max(_hoechstens.Davon3D, jetzt.Item3));
        if ((_zaehlZeit += delta) < 1)
        {
            return;
        }
        GD.Print($"ZAEHLEN Meter {_regeln!.Signal:0} Dreiecke {_hoechstens.Dreiecke} Aufrufe {_hoechstens.Aufrufe} davon 3D {_hoechstens.Davon3D}");
        (_zaehlZeit, _hoechstens) = (0, default);
    }

    // ---------- Pause ----------

    public override void _UnhandledInput(InputEvent e)
    {
        if (_regeln is null || e.IsEcho())
        {
            return;
        }
        if (_kueste is not null && !_anzeige.Visible)
        {
            // wer weiter will, muss nicht zusehen
            if (_kueste.Zeit > 1 && (e.IsPressed() && e is InputEventScreenTouch or InputEventMouseButton { Pressed: true } || e.IsActionPressed(Tasten.Echolot) || e.IsActionPressed(Tasten.Greifarm) || e.IsActionPressed(Tasten.Pause) || e.IsActionPressed("ui_accept")))
            {
                _kueste.Vorspringen();
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (_laeuft && e.IsActionPressed(Tasten.Pause))
        {
            Pausieren();
            GetViewport().SetInputAsHandled();
        }
        else if (!_laeuft && _regeln.Zeit > 0 && _regeln.Ausgang == Ausgang.Laeuft && (e.IsActionPressed(Tasten.Pause) || e.IsActionPressed(Tasten.Zurueck)))
        {
            Weiter();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Notification(int was)
    {
        // App verlassen oder Fenster ohne Fokus: sofort anhalten (Konzept Abschnitt 4)
        if (was == NotificationApplicationPaused || was == NotificationApplicationFocusOut || was == NotificationWMGoBackRequest)
        {
            Pausieren();
        }
        else if (was == NotificationWMCloseRequest)
        {
            _schliesst = true;
            if (!_bereit)
            {
                // was gerade aufgedeckt, aber noch nicht gezeichnet ist, soll auch das letzte Bild nicht mehr zeichnen; davor liegt das Startbild
                foreach (var welt in GetChildren().OfType<Meereswelt>())
                {
                    welt.Visible = false;
                }
            }
        }
    }

    private void ControllerWechsel(long geraet, bool verbunden)
    {
        if (!verbunden)
        {
            Pausieren(_texte["controller_weg"]);
        }
    }
}
