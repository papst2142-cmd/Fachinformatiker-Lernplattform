using System.Text.Json;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Automatenspiel „Lichtleiter“ (Weisungen ARK-1/ARK-2, Konzept Fassung 3): ein kleines Reparatur-U-Boot flickt ein Internetkabel vor dem
/// laufenden Signal. Stufe 1 des Konzepts: bisher „Riff“ (am Tag und bei Nacht), „Tangwald“, „Wrackfeld“, „Netzgrund“ und „Ankerplatz“. Dieses Skript verbindet <see cref="Regeln"/> (rechnen),
/// <see cref="Meereswelt"/> (zeichnen), <see cref="Anzeige"/> und <see cref="Klang"/>; Zahlen, Texte und Modelle kommen aus dem Paket.
/// Zum Pruefen: <c>--wiedergabe &lt;datei&gt;</c> spielt aufgezeichnete Eingaben ab (<c>--ab &lt;sekunde&gt;</c> springt vor), <c>--zaehlen</c> meldet Dreiecke und Zeichenaufrufe,
/// <c>--mission &lt;datei ohne .json&gt;</c> waehlt die Mission.
/// </summary>
public partial class LichtleiterSpiel : ArkadeSpiel
{
    private const string Ordner = "res://arkade/arkade_lichtleiter/";
    private const string Bestwerte = "bestwerte.json";

    private IReadOnlyDictionary<string, string> _texte = null!;
    private Werte _werte = null!;
    private Dictionary<string, Schildtext> _schilder = null!;
    private readonly Schilderbuch _buch = new();
    /// <summary>Erst wenn alle Schilder gemalt sind, werden Welt und Anzeige sichtbar und das Spiel laeuft.</summary>
    private bool _bereit;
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
    private SchilderPruefung? _pruefung;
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
        _werte = Werte.Lesen(Lesen("werte.json"));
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
        _klang = new Klang(Kontext.Ton);
        AddChild(_klang);
        _anzeige = new Anzeige(_texte) { Finger = Kontext.Touch };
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
        Input.JoyConnectionChanged += ControllerWechsel;
        // auf den Schildern steht, was auf den Bildschirmknoepfen dieses Spiels steht
        ArkadeEingabe.FingerNamen(Tasten.Schweben.Select(a => (a, "Stick")).Append((Tasten.Echolot, _texte["echolot"])).Append((Tasten.Greifarm, _texte["greifarm"])).ToDictionary(n => n.Item1, n => n.Item2));
        var angaben = OS.GetCmdlineUserArgs();
        MissionWaehlen(Array.IndexOf(angaben, "--mission") is >= 0 and var n && n + 1 < angaben.Length ? _missionen.FindIndex(m => m.Datei == angaben[n + 1]) : 0);
        _zaehlen = angaben.Contains("--zaehlen");
        _pruefung = _zaehlen ? new SchilderPruefung(GD.Load<Mesh>(Ordner + "modelle/boot.res").GetFaces()) : null;
        if (_zaehlen)
        {
            var doppelt = ArkadeBelegung.Doppelt([("Schweben", Tasten.Schweben.SelectMany(ArkadeEingabe.Womit)), ("Echolot", ArkadeEingabe.Womit(Tasten.Echolot)), ("Greifarm", ArkadeEingabe.Womit(Tasten.Greifarm)), ("Pause", ArkadeEingabe.Womit(Tasten.Pause))]);
            GD.Print("TASTEN doppelt belegt: " + (doppelt.Count == 0 ? "keine" : string.Join(", ", doppelt)));
        }
        _welt.Schilder.Falsch = angaben.Contains("--schild-falsch");
        Bereitmachen();
        if (Array.IndexOf(angaben, "--wiedergabe") is >= 0 and var i && i + 1 < angaben.Length)
        {
            var zeilen = File.ReadAllLines(angaben[i + 1]);
            _wiedergabe = [.. zeilen.Skip(1).Select(Aufzeichnung.Lesen)];
            Neu(zeilen[0] == "ruhig");
            // --ab <sekunde>: bis dahin nur rechnen, nicht zeigen
            var ab = Array.IndexOf(angaben, "--ab") is >= 0 and var j && j + 1 < angaben.Length ? int.Parse(angaben[j + 1], System.Globalization.CultureInfo.InvariantCulture) * 60 : 0;
            while (_schritt < ab && _regeln.Ausgang == Ausgang.Laeuft)
            {
                _regeln.Schritt(_wiedergabe[_schritt++]);
            }
            return;
        }
        StartTafel();
    }

    public override void _ExitTree()
    {
        if (_anzeige is not null)
        {
            Input.JoyConnectionChanged -= ControllerWechsel;
            if (_pruefung is not null)
            {
                GD.Print(_pruefung.Ergebnis());
            }
            GetViewport().Msaa3D = _kantenVorher;
        }
    }

    private async void Bereitmachen()
    {
        (_welt.Visible, _anzeige.Visible) = (false, false);
        AddChild(_buch);
        await _buch.Malen(_schilder);
        if (!IsInsideTree())
        {
            return;
        }
        Geraet.Gewechselt += SchilderZeigen;
        SchilderZeigen();
        (_welt.Visible, _anzeige.Visible, _bereit) = (true, true, true);
        _anzeige.Bereit();
    }

    private void SchilderZeigen() => _welt.Schilder.Bebildern(_buch, Geraet.Jetzt);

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

    /// <summary>Baut die Welt der Mission auf; sie ist auch die Vorschau hinter der Starttafel.</summary>
    private void MissionWaehlen(int welche)
    {
        _mission = welche;
        var a = _missionen[welche].Abschnitt;
        if (_welt is not null)
        {
            RemoveChild(_welt);
            _welt.QueueFree();
        }
        _welt = new Meereswelt(a, Kontext.Grafik, _schilder) { Finger = Kontext.Touch };
        AddChild(_welt);
        if (_bereit)
        {
            SchilderZeigen();
        }
        _anzeige.Abschnitt = a;
        _regeln = new Regeln(a, _werte, true);
    }

    private void Neu(bool ruhig)
    {
        _regeln = new Regeln(_missionen[_mission].Abschnitt, _werte, ruhig);
        (_laeuft, _rest, _schritt, _endeIn) = (true, 0, 0, -1);
        _klang.Neu();
        _anzeige.TafelWeg();
    }

    private void StartTafel()
    {
        _anzeige.TafelZeigen(_texte["titel"], [_texte["untertitel"]], false,
            (_texte["ruhig"], () => Neu(true)), (_texte["normal"], () => Neu(false)), (_texte["zurueck"], Verlassen));
        var bestwerte = BestwerteLesen();
        _anzeige.KarteZeigen([.. _missionen.Select(m => m.Abschnitt)], _mission, i => bestwerte.ContainsKey(BestwertName(i, true)) || bestwerte.ContainsKey(BestwertName(i, false)), MissionWaehlen);
    }

    private void Pausieren() => Pausieren("");

    private void Pausieren(string grund)
    {
        if (!_laeuft || _wiedergabe is not null)
        {
            return;
        }
        _laeuft = false;
        _klang.Flicken(false);
        _anzeige.TafelZeigen(_texte["pause"], grund.Length > 0 ? [grund] : [], mitBedienung: !Kontext.Touch,
            (_texte["weiter"], Weiter), (_texte["neu"], () => Neu(_regeln!.Ruhig)), (_texte["zurueck"], Verlassen));
    }

    private void Weiter()
    {
        _laeuft = true;
        _anzeige.TafelWeg();
    }

    private void Verlassen() => Beenden(_regeln?.Punkte ?? 0);

    private void EndeTafel(Regeln r)
    {
        var geschafft = r.Ausgang == Ausgang.Geschafft;
        List<string> zeilen = [string.Format(_texte["punkte"], r.Punkte)];
        zeilen.Add(geschafft ? _texte[r.Abschnitt.Wissen] : _texte["verloren_text"]);
        if (geschafft)
        {
            zeilen.Insert(1, BestwertMerken(r) ? _texte["bestwert_neu"] : string.Format(_texte["bestwert"], Bestwert(r.Ruhig)));
            if (r.Abschnitt.Erfolg.Length > 0)
            {
                Erfolg(r.Abschnitt.Erfolg);
            }
        }
        _anzeige.TafelZeigen(_texte[geschafft ? "geschafft" : "verloren"], zeilen, false,
            (_texte["nochmal"], () => Neu(r.Ruhig)), (_texte["andere_mission"], ZurStarttafel), (_texte["zurueck"], Verlassen));
    }

    private void ZurStarttafel()
    {
        MissionWaehlen(_mission);
        StartTafel();
    }

    // ---------- Bestwert (nur auf dem Geraet, getrennt vom Lernstand) ----------

    private Dictionary<string, int> BestwerteLesen()
    {
        var pfad = Kontext.Speicherort + Bestwerte;
        try
        {
            return Godot.FileAccess.FileExists(pfad) ? JsonSerializer.Deserialize<Dictionary<string, int>>(Godot.FileAccess.GetFileAsString(pfad)) ?? [] : [];
        }
        catch (JsonException e)
        {
            GD.PushWarning("Lichtleiter: Bestwerte unlesbar, sie beginnen neu: " + e.Message);
            return [];
        }
    }

    /// <summary>Je Mission und Stufe; die erste Mission behaelt ihre alten Namen, damit schon erreichte Bestwerte bleiben.</summary>
    private string BestwertName(int mission, bool ruhig) => (mission == 0 ? "" : _missionen[mission].Datei + "_") + (ruhig ? "ruhig" : "normal");

    private int Bestwert(bool ruhig) => BestwerteLesen().GetValueOrDefault(BestwertName(_mission, ruhig));

    /// <summary>true = neuer Bestwert.</summary>
    private bool BestwertMerken(Regeln r)
    {
        var alle = BestwerteLesen();
        var stufe = BestwertName(_mission, r.Ruhig);
        if (r.Punkte <= alle.GetValueOrDefault(stufe))
        {
            return false;
        }
        alle[stufe] = r.Punkte;
        using var d = Godot.FileAccess.Open(Kontext.Speicherort + Bestwerte, Godot.FileAccess.ModeFlags.Write);
        if (d is null)
        {
            GD.PushWarning($"Lichtleiter: Bestwert nicht gespeichert ({Godot.FileAccess.GetOpenError()})");
            return true;
        }
        d.StoreString(JsonSerializer.Serialize(alle));
        return true;
    }

    // ---------- Jedes Bild ----------

    public override void _Process(double delta)
    {
        if (_regeln is not { } r)
        {
            return;
        }
        if (!_bereit)
        {
            Zaehlen(delta);
            return;
        }
        _klang.Brummen(r.Zeit > 0, (float)delta);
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
            EndeTafel(r);
        }
        _anzeige.Fadenkreuz = _kreuz.An = _laeuft && Geraet.Maus;
        _welt.Zeigen(r, (float)dt, _laeuft ? (float)(_rest / Regeln.Takt) : 0f, _laeuft ? _ziel = MausZiel() : _ziel);
        _anzeige.Zeigen(r, _welt.Kamera);
        Zaehlen(delta);
        _pruefung?.Bild(_schilder, _anzeige.LeistenGross, _welt.Schilder, _welt.Kamera, _welt.Boot, _welt.AnkerPunkte, _anzeige.Felder(), dt);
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
        var e = _wiedergabe is { } w ? (_schritt < w.Length ? w[_schritt] : default) : Tasten.Lesen(MausZiel());
        _schritt++;
        foreach (var m in r.Schritt(e))
        {
            _welt.Aufblitzen(m);
            _klang.Spielen(m.Art);
            if (_zaehlen && m.Art is (Ereignis.MineGeworfen or Ereignis.MineKnall))
            {
                GD.Print($"WURF {m.Art} {m.X:0.00} {m.Y:0.00}" + (m.Art == Ereignis.MineGeworfen && e.Ziel is { } z ? $" Zeiger bei {GetViewport().GetMousePosition()} zeigt auf {z.X:0.00} {z.Y:0.00}" : ""));
            }
        }
        _klang.Flicken(r.AmBruch is not null);
        if (r.Ausgang != Ausgang.Laeuft)
        {
            GD.Print($"LICHTLEITER {r.Ausgang} Zeit {r.Zeit:0.00} Punkte {r.Punkte} Balken {r.Balken}");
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
    }

    private void ControllerWechsel(long geraet, bool verbunden)
    {
        if (!verbunden)
        {
            Pausieren(_texte["controller_weg"]);
        }
    }
}
