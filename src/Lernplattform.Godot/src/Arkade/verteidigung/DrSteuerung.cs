using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>Was unter dem Zeiger auf dem Feld liegt; <paramref name="Sockel"/> -1 = keiner.</summary>
public readonly record struct DrTreffer(Vector2 Boden, int Sockel, bool Drache, DrWesen? Wesen);

/// <summary>
/// Kamera und Eingabe nach der Tabelle AEB-23 (Weisungen ARK-86, ARK-86a, AE-63): Maus, Controller und Finger koennen dasselbe. Alle drei
/// enden in <see cref="Drachen.Druck"/>, <see cref="Drachen.Zurueck"/> und <see cref="Drachen.Taste"/>, darum gibt es jede Wirkung nur einmal.
/// Zwei Ansichten: die Uebersicht und die direkte Steuerung („als waere man selber der Drache“, Nico 28.12.2026).
/// </summary>
public sealed partial class DrSteuerung : Node
{
    public const float Nah = 18, Weit = 44;
    private const float Neigung = 52 * Mathf.Pi / 180, Oeffnung = 40, OeffnungDirekt = 60;
    private const float DirektAbstand = 7.5f, DirektHoch = 1.5f, ZielhilfeWinkel = 10 * Mathf.Pi / 180;

    /// <summary>Hoehe des Fadenkreuzes im Bild (Anteil von oben): ueber dem Drachen, damit er das Ziel nicht verdeckt.</summary>
    private const float KreuzHoehe = 0.4f;

    /// <summary>Aufgabe der Belegung und der Knopf der Anzeige, den sie ersetzt.</summary>
    public static readonly (string Aufgabe, string Knopf)[] Tasten =
        [(ArkadeBelegung.Pause, "pause"), (ArkadeBelegung.Welle, "welle"), (ArkadeBelegung.Tempo, "tempo"), (ArkadeBelegung.Kraft1, "ruf"), (ArkadeBelegung.Kraft2, "direkt")];

    private readonly Drachen _spiel = null!;
    private readonly ArkadeGeraet _geraet = null!;
    private readonly ArkadeTouchSticks _sticks = null!;
    private readonly Dictionary<int, Vector2> _finger = [];
    private Vector2 _fingerStart;
    private bool _gezogen;
    private bool _mitte;
    private int _geblaettert;
    private int _angriffFinger = -1;
    private float _zielAbstand = 34;
    private float _dreh;
    private float _neig;
    private float _direktAbstand = DirektAbstand;
    private float _wechsel = 1;
    private Transform3D _von;
    private float _vonOeffnung;

    public DrSteuerung()
    {
    }

    public DrSteuerung(Drachen spiel, ArkadeGeraet geraet)
    {
        (_spiel, _geraet) = (spiel, geraet);
        Name = "Steuerung";
        ProcessMode = ProcessModeEnum.Always;
        AddChild(Kamera = new Camera3D { Fov = Oeffnung, Far = 400, Current = true });
        // am Bildschirm greift der gezogene rechte Stick zugleich an: fuer den Abzug fehlt der Finger
        AddChild(_sticks = new ArkadeTouchSticks(geraet) { ZiehenLoestAus = ArkadeBelegung.Schiessen });
    }

    public Camera3D Kamera { get; } = null!;

    /// <summary>Sticks auf dem Bildschirm (Proben).</summary>
    public ArkadeTouchSticks Sticks => _sticks;

    /// <summary>Zeiger des Controllers in Bildpunkten.</summary>
    public Vector2 Zeiger { get; set; }

    public Vector2 Fokus { get; private set; }
    public float Abstand { get; private set; } = 34;

    /// <summary>Man ist gerade selbst der Drache.</summary>
    public bool Direkt { get; private set; }

    /// <summary>Bildrand schiebt die Karte (Proben schalten es aus).</summary>
    public bool Rand { get; set; } = true;

    public Vector2 Kreuz => Gross * new Vector2(0.5f, KreuzHoehe);

    public bool ZeigerSichtbar => _geraet.Jetzt == ArkadeGeraet.Art.Controller && !Fliegt;

    /// <summary>Wo gerade gezeigt wird; null = nirgends (Finger liegt nicht auf, oder man fliegt selbst).</summary>
    public Vector2? ZeigerOrt => Fliegt ? null : _geraet.Jetzt switch
    {
        ArkadeGeraet.Art.Controller => Zeiger,
        ArkadeGeraet.Art.Finger => null,
        _ => GetViewport().GetMousePosition(),
    };

    private Vector2 Gross => GetViewport().GetVisibleRect().Size;

    /// <summary>Direkte Steuerung, keine Tafel offen und keine Pause.</summary>
    private bool Fliegt => _spiel.Fliegt;

    private DrSim Sim => _spiel.Sim!;

    // ---------------- Ansichten
    /// <summary>Neue Mission: Uebersicht mit Blick auf den Obelisken und seinen Weg.</summary>
    public void Anfangen()
    {
        Direkt = false;
        _wechsel = 1;
        (Abstand, _zielAbstand) = (40, 40);
        Fokus = Sim.Karte.Obelisk * 0.35f;
        Kamera.Fov = Oeffnung;
        Zeiger = Gross / 2;
        Stellen(0);
    }

    /// <summary>Die Missionskarte hat ihren festen Blick.</summary>
    public void Karte()
    {
        Direkt = false;
        _wechsel = 1;
        Kamera.Fov = 43;
        KarteEinpassen();
        Zeiger = Gross / 2;
        MausFrei();
    }

    /// <summary>Rueckt die Insel in den Platz links neben der Missionstafel, auf jedem Bildschirm ganz sichtbar.</summary>
    public void KarteEinpassen()
    {
        const float InselHalb = 39;
        var halb = Mathf.Tan(Mathf.DegToRad(Kamera.Fov / 2));
        var tafel = DrAnzeige.MissionstafelBreite * _spiel.Anzeige.Mass / Gross.X;   // Anteil des Bilds, den die Tafel nimmt
        var weit = Math.Max(78, InselHalb / ((1 - tafel) * halb * Gross.Aspect()));
        var ziel = new Vector3(tafel * weit * halb * Gross.Aspect(), 0, 3);
        Kamera.LookAtFromPosition(ziel + (new Vector3(0, 0.82f, 0.572f) * weit), ziel);
    }

    public void Schauen(Vector2 ort) => Fokus = Begrenzen(ort);

    public void Umschalten(bool direkt)
    {
        if (direkt == Direkt)
        {
            return;
        }
        (_von, _vonOeffnung, _wechsel) = (Kamera.Transform, Kamera.Fov, 0);
        Direkt = direkt;
        if (direkt)
        {
            _dreh = Mathf.Atan2(-Sim.DracheBlick.X, -Sim.DracheBlick.Y);
            _neig = -0.3f;
            _direktAbstand = DirektAbstand;
            Sim.Schicken(Sim.DracheOrt);
        }
        else
        {
            Schauen(Sim.DracheOrt);
        }
        (Sim.Direkt, Sim.DirektZiel, Sim.DirektBewegung) = (direkt, null, Vector2.Zero);
        AllesLos();
        MausFrei();
    }

    /// <summary>Der Finger auf dem Angriffsknopf ist weg (Tafel offen, Ansicht gewechselt).</summary>
    private void AllesLos()
    {
        if (_angriffFinger >= 0)
        {
            _angriffFinger = -1;
            ArkadeEingabe.FingerLaesst(ArkadeBelegung.Schiessen);
        }
        _finger.Clear();
        _mitte = false;
    }

    /// <summary>Beim Selbstfliegen dreht die Maus die Kamera und ist gefangen, sonst ist sie frei; der Controller hat seinen eigenen Zeiger.</summary>
    private void MausFrei()
    {
        var soll = Fliegt ? Input.MouseModeEnum.Captured : ZeigerSichtbar ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;
        if (Input.MouseMode != soll)
        {
            Input.MouseMode = soll;
        }
    }

    public override void _ExitTree()
    {
        AllesLos();
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    // ---------------- je Bild
    /// <summary>Wertet die gehaltenen Tasten und Sticks aus und stellt die Kamera; <paramref name="dauer"/> in echten Sekunden.</summary>
    public void Laufen(float dauer)
    {
        MausFrei();
        StickLage();
        _sticks.An = Fliegt;
        if (!Fliegt)
        {
            if (_angriffFinger >= 0)
            {
                AllesLos();
            }
            ZeigerFuehren(dauer);
        }
        Knoepfe();
        // auf den Tafeln blaettert der linke Stick, je Ausschlag eine Seite
        var stick = _spiel.FeldFrei || _geraet.Jetzt != ArkadeGeraet.Art.Controller ? Vector2.Zero : ArkadeEingabe.Richtung();
        var seite = Math.Abs(stick.X) > 0.6f ? Math.Sign(stick.X) : Math.Abs(stick.Y) > 0.6f ? -Math.Sign(stick.Y) : 0;
        if (seite != 0 && _geblaettert == 0)
        {
            _spiel.Blaettern(seite);
        }
        _geblaettert = seite;
        if (_spiel.Sim is null || !_spiel.FeldFrei)
        {
            return;
        }
        if (Fliegt)
        {
            Fliegen(dauer);
        }
        else if (!Direkt)
        {
            Uebersicht(dauer);
        }
        Stellen(dauer);
    }

    private void StickLage()
    {
        var m = _spiel.Anzeige.Mass;
        var g = Gross;
        var halb = new Vector2(g.X * 0.42f, g.Y * 0.62f);
        _sticks.Legen(new Rect2(0, g.Y - halb.Y, halb), new Vector2(130 * m, g.Y - (210 * m)), new Rect2(g.X - halb.X, g.Y - halb.Y, halb), new Vector2(g.X - (150 * m), g.Y - (170 * m)), 150 * m);
    }

    private void Knoepfe()
    {
        var controller = _geraet.Jetzt == ArkadeGeraet.Art.Controller;
        if (controller && !Fliegt && (Input.IsActionJustPressed(ArkadeBelegung.Handeln) || Input.IsActionJustPressed(ArkadeBelegung.Schiessen)))
        {
            _spiel.Druck(Zeiger);
        }
        if (Input.IsActionJustPressed(ArkadeBelegung.Zurueck))
        {
            _spiel.Zurueck();
        }
        foreach (var (aufgabe, id) in Tasten)
        {
            if (Input.IsActionJustPressed(aufgabe))
            {
                _spiel.Taste(id);
            }
        }
        if (!Fliegt && Input.IsActionJustPressed(ArkadeBelegung.Waffe))
        {
            Springen(1);
        }
        if (!Fliegt && Input.IsActionJustPressed(ArkadeBelegung.Kraft3))
        {
            Springen(-1);
        }
    }

    /// <summary>LB und RB setzen den Zeiger auf den vorigen oder naechsten Knopf der offenen Tafel.</summary>
    private void Springen(int schritt)
    {
        var orte = _spiel.Springbar.Select(k => k.Ort.GetCenter() * _spiel.Anzeige.Mass).ToList();
        if (orte.Count == 0)
        {
            return;
        }
        var hier = orte.FindIndex(o => o.DistanceTo(Zeiger) < 6);
        Zeiger = orte[hier < 0 ? (schritt > 0 ? 0 : orte.Count - 1) : (hier + schritt + orte.Count) % orte.Count];
        _spiel.Merken("Karte wechseln");
    }

    private void ZeigerFuehren(float dauer)
    {
        if (_geraet.Jetzt != ArkadeGeraet.Art.Controller)
        {
            return;
        }
        var stick = ArkadeEingabe.Ziel();
        var m = _spiel.Anzeige.Mass;
        if (stick != Vector2.Zero)
        {
            // wenig Ausschlag = langsam und genau, voller Ausschlag = schnell
            Zeiger = (Zeiger + (new Vector2(stick.X, -stick.Y) * stick.Length() * 1000 * m * dauer)).Clamp(Vector2.Zero, Gross - Vector2.One);
            _spiel.Merken("Zeiger");
            return;
        }
        // losgelassen: rastet auf das Naechste ein, was man waehlen kann
        if (_spiel.Rastet(Zeiger, 34 * m) is { } ort)
        {
            Zeiger = Zeiger.MoveToward(ort, 260 * m * dauer);
        }
    }

    private void Uebersicht(float dauer)
    {
        var schub = ArkadeEingabe.Richtung() * new Vector2(1, -1);
        var (gross, maus) = (Gross, GetViewport().GetMousePosition());
        if (Rand && _geraet.Maus && _finger.Count == 0 && DisplayServer.WindowIsFocused() && new Rect2(Vector2.Zero, gross).HasPoint(maus))
        {
            schub += new Vector2((maus.X > gross.X - 5 ? 1 : 0) - (maus.X < 4 ? 1 : 0), (maus.Y > gross.Y - 5 ? 1 : 0) - (maus.Y < 4 ? 1 : 0));
        }
        if (schub != Vector2.Zero)
        {
            Fokus += schub.LimitLength(1) * Abstand * 0.75f * dauer;
            _spiel.Merken("Kamera schieben");
        }
        var zoom = Input.GetActionStrength(ArkadeBelegung.ZoomRaus) - Input.GetActionStrength(ArkadeBelegung.ZoomRein);
        if (zoom != 0)
        {
            Zoomen(1 + (zoom * dauer * 1.3f));
        }
        Abstand = Mathf.Lerp(Abstand, Math.Min(_zielAbstand, Hoechstens()), Math.Min(1, dauer * 10));
        Fokus = Begrenzen(Fokus);
    }

    private void Zoomen(float mal)
    {
        _zielAbstand = Mathf.Clamp(_zielAbstand * mal, Nah, Math.Min(Weit, Hoechstens()));
        _spiel.Merken("Zoom");
    }

    // ---------------- Grenzen der Uebersicht: der Rand der Karte bleibt ausserhalb des Bilds
    /// <summary>Was das Bild je Meter Kameraabstand zeigt: Meter ueber und unter dem Fokus und halbe Breite am oberen Rand.</summary>
    private (float Oben, float Unten, float Breit) Sicht()
    {
        var halb = Mathf.DegToRad(Oeffnung / 2);
        var (hoch, zurueck) = (Mathf.Sin(Neigung), Mathf.Cos(Neigung));
        return ((hoch / Mathf.Tan(Neigung - halb)) - zurueck, zurueck - (hoch / Mathf.Tan(Neigung + halb)), hoch / Mathf.Sin(Neigung - halb) * Mathf.Sin(halb) * Gross.Aspect());
    }

    private float Hoechstens() => Math.Min(Weit, Sim.Karte.Bereich.Size.X / 2 / Sicht().Breit);

    private Vector2 Begrenzen(Vector2 p)
    {
        var (oben, unten, breit) = Sicht();
        var b = Sim.Karte.Bereich;
        float Klemmen(float w, float von, float bis) => von > bis ? (von + bis) / 2 : Mathf.Clamp(w, von, bis);
        return new(Klemmen(p.X, b.Position.X + (breit * Abstand), b.End.X - (breit * Abstand)), Klemmen(p.Y, b.Position.Y + (oben * Abstand), b.End.Y - (unten * Abstand)));
    }

    // ---------------- direkte Steuerung
    private Vector2 Blick => new(-Mathf.Sin(_dreh), -Mathf.Cos(_dreh));

    private void Drehen(Vector2 um)
    {
        _dreh = Mathf.Wrap(_dreh - um.X, -Mathf.Pi, Mathf.Pi);
        _neig = Mathf.Clamp(_neig - um.Y, -0.95f, 0.12f);
        _spiel.Merken("Selbst zielen");
    }

    private void Fliegen(float dauer)
    {
        if (_geraet.Jetzt != ArkadeGeraet.Art.Tastatur && ArkadeEingabe.Ziel() is var z && z != Vector2.Zero)
        {
            Drehen(new Vector2(z.X, -z.Y * 0.6f) * z.Length() * 2.8f * dauer);
        }
        var geh = ArkadeEingabe.Richtung().LimitLength(1);
        Sim.DirektBewegung = (Blick * geh.Y) + (new Vector2(-Blick.Y, Blick.X) * geh.X);
        Sim.DirektBlick = Blick;
        if (geh != Vector2.Zero)
        {
            _spiel.Merken("Selbst fliegen");
        }
        var feuert = Input.IsActionPressed(ArkadeBelegung.Schiessen);
        Sim.DirektZiel = feuert ? Gezielt() : null;
        if (feuert)
        {
            _spiel.Merken("Selbst angreifen");
        }
    }

    /// <summary>Punkt am Boden unter dem Fadenkreuz; Controller und Finger bekommen eine kleine Zielhilfe, die Maus nicht.</summary>
    public Vector2 Gezielt()
    {
        var von = Sim.DracheOrt;
        var weite = Sim.Werte.Direkt.SchussWeite;
        if (_geraet.Jetzt != ArkadeGeraet.Art.Tastatur
            && Sim.Wesen.Where(w => w.Sichtbar && w.Ort.DistanceTo(von) <= weite && Math.Abs(Blick.AngleTo(w.Ort - von)) < ZielhilfeWinkel).MinBy(w => w.Ort.DistanceTo(von)) is { } wesen)
        {
            return wesen.Ort;
        }
        // Kamera, Drache und Fadenkreuz liegen in einer Ebene: es zaehlt nur, wie weit vor dem Drachen das Kreuz den Boden trifft
        var weit = Boden(Kreuz) is { } b ? (new Vector2(b.X, b.Z) - von).Dot(Blick) : weite;
        return von + (Blick * Mathf.Clamp(weit, 1.5f, weite));
    }

    private void Stellen(float dauer)
    {
        Transform3D soll;
        if (Direkt)
        {
            var drache = _spiel.Feld!.DracheOrt;
            var drehpunkt = new Vector3(drache.X, Sim.Karte.Hoehe(new Vector2(drache.X, drache.Z)) + DrSim.FlugHoehe + DirektHoch, drache.Z);
            var dreh = new Basis(Vector3.Up, _dreh) * new Basis(Vector3.Right, _neig);
            var frei = Frei(drehpunkt, dreh.Z);
            _direktAbstand = frei < _direktAbstand ? frei : Mathf.MoveToward(_direktAbstand, frei, dauer * 6);
            // je naeher sie heran muss, desto hoeher: der Drache verdeckt sonst den Blick
            soll = new Transform3D(dreh, drehpunkt + (dreh.Z * _direktAbstand) + (Vector3.Up * (DirektAbstand - _direktAbstand) * 0.22f));
        }
        else
        {
            var ziel = new Vector3(Fokus.X, 0, Fokus.Y);
            soll = new Transform3D(Basis.Identity, ziel + (new Vector3(0, Mathf.Sin(Neigung), Mathf.Cos(Neigung)) * Abstand)).LookingAt(ziel);
        }
        _wechsel = Math.Min(1, _wechsel + (dauer * 2.5f));
        var t = Mathf.SmoothStep(0, 1, _wechsel);
        Kamera.Transform = t < 1 ? _von.InterpolateWith(soll, t) : soll;
        Kamera.Fov = Mathf.Lerp(_wechsel < 1 ? _vonOeffnung : 0, Direkt ? OeffnungDirekt : Oeffnung, t);
    }

    /// <summary>So weit darf die Kamera hinter den Drachen, ohne in Baum, Fels, Turm oder Boden zu stecken.</summary>
    private float Frei(Vector3 von, Vector3 richtung)
    {
        var karte = Sim.Karte;
        for (var weit = 1f; weit < DirektAbstand; weit += 0.25f)
        {
            var p = von + (richtung * (weit + 0.4f));
            var flach = new Vector2(p.X, p.Z);
            var boden = karte.Hoehe(flach);
            if (p.Y < boden + 0.7f
                || karte.Hindernisse.Any(h => h.Ort.DistanceTo(flach) < h.Radius && p.Y < boden + h.Hoehe)
                || (karte.Obelisk.DistanceTo(flach) is var o && (o < 1.7f || (o < 3.6f && p.Y < boden + 1.8f)))
                || Sim.Tuerme.Any(t => t is not null && t.Ort.DistanceTo(flach) < 1.6f && p.Y < boden + 5.5f))
            {
                return weit;
            }
        }
        return DirektAbstand;
    }

    // ---------------- Zeiger in die Welt
    /// <summary>Punkt der Landschaft unter einem Bildpunkt; null = Himmel oder weiter als 80 m.</summary>
    public Vector3? Boden(Vector2 bild)
    {
        var (a, r) = (Kamera.ProjectRayOrigin(bild), Kamera.ProjectRayNormal(bild));
        float Ueber(float t) => (a + (r * t)) is var p ? p.Y - Sim.Karte.Hoehe(new Vector2(p.X, p.Z)) : 0;
        for (var t = 0f; t < 80; t += 0.5f)
        {
            if (Ueber(t) > 0)
            {
                continue;
            }
            var (von, bis) = (Math.Max(0, t - 0.5f), t);
            for (var i = 0; i < 8; i++)
            {
                var m = (von + bis) / 2;
                (von, bis) = Ueber(m) > 0 ? (m, bis) : (von, m);
            }
            return a + (r * bis);
        }
        return null;
    }

    public Vector2 Schirm(Vector2 ort, float hoch) => Kamera.UnprojectPosition(Sim.Karte.Stand(ort, hoch));

    public DrTreffer Unter(Vector2 bild)
    {
        var boden = Boden(bild) is { } b ? new Vector2(b.X, b.Z) : Fokus;
        var m = _spiel.Anzeige.Mass * 34 / Abstand;
        var (sockel, nah) = (-1, 30 * m);
        for (var i = 0; i < Sim.Karte.Sockel.Length; i++)
        {
            var ort = Sim.Karte.Sockel[i];
            var weit = Geometry2D.GetClosestPointToSegment(bild, Schirm(ort, 0.2f), Schirm(ort, Sim.Tuerme[i] is null ? 0.5f : 3.2f)).DistanceTo(bild);
            if (weit < nah)
            {
                (sockel, nah) = (i, weit);
            }
        }
        var zumDrachen = Kamera.UnprojectPosition(_spiel.Feld!.DracheOrt + (Vector3.Up * 0.8f)).DistanceTo(bild);
        var drache = zumDrachen < 34 * m && zumDrachen < nah;
        var wesen = Sim.Wesen.Where(w => w.Sichtbar).Select(w => (W: w, Weit: Schirm(w.Ort, 0.5f).DistanceTo(bild))).Where(w => w.Weit < 26 * m).OrderBy(w => w.Weit).Select(w => w.W).FirstOrDefault();
        return new(boden, drache ? -1 : sockel, drache, wesen);
    }

    // ---------------- Ereignisse
    /// <summary>
    /// Beim Selbstfliegen liegen Knoepfe ueber den Sticks auf dem Bildschirm: sie nehmen den Finger zuerst, sonst bewegte er auch den Stick darunter.
    /// </summary>
    public override void _Input(InputEvent e)
    {
        if (!Fliegt || !_sticks.Visible || e is not InputEventScreenTouch t)
        {
            return;
        }
        if (!t.Pressed && t.Index == _angriffFinger)
        {
            AllesLos();
            GetViewport().SetInputAsHandled();
        }
        else if (t.Pressed && _spiel.Anzeige.KnopfBei(t.Position) is { } k)
        {
            if (k.Id == "angriff")
            {
                _angriffFinger = t.Index;
                ArkadeEingabe.FingerDrueckt(ArkadeBelegung.Schiessen);
            }
            else
            {
                _spiel.Druck(t.Position);
            }
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        switch (e)
        {
            // aus Fingern erzeugte Mausereignisse: der Finger selbst ist schon ausgewertet
            case InputEventMouse { Device: (int)InputEvent.DeviceIdEmulation }:
                break;
            case InputEventMouseMotion m when Fliegt:
                Drehen(m.Relative * 0.0028f);
                break;
            case InputEventMouseMotion m when _mitte && _spiel.FeldFrei:
                Ziehen(m.Position - m.Relative, m.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } m when !Fliegt:
                _spiel.Druck(m.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }:
                _spiel.Zurueck(menue: false);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Middle } m:
                _mitte = m.Pressed && !Direkt;
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } m:
                Rad(m.ButtonIndex == MouseButton.WheelUp ? -1 : 1);
                break;
            case InputEventKey { Pressed: true, Echo: false } k when (int)(k.Keycode is >= Key.Kp1 and <= Key.Kp5 ? k.Keycode - Key.Kp1 : k.Keycode - Key.Key1) is >= 0 and < 5 and var nr:
                _spiel.TurmTaste(nr);
                break;
            case InputEventScreenTouch t when !Fliegt:
                Finger(t);
                break;
            case InputEventScreenDrag d when !Fliegt:
                FingerZieht(d);
                break;
        }
    }

    private void Rad(int richtung)
    {
        if (!_spiel.FeldFrei)
        {
            _spiel.Blaettern(richtung);
        }
        else if (!Direkt)
        {
            Zoomen(richtung < 0 ? 0.88f : 1.14f);
        }
    }

    private void Finger(InputEventScreenTouch t)
    {
        if (t.Pressed)
        {
            _finger[t.Index] = t.Position;
            (_fingerStart, _gezogen) = _finger.Count == 1 ? (t.Position, false) : (_fingerStart, true);
            return;
        }
        if (_finger.Remove(t.Index) && _finger.Count == 0 && !_gezogen && !t.Canceled)
        {
            _spiel.Druck(t.Position);
        }
    }

    private void FingerZieht(InputEventScreenDrag d)
    {
        if (!_finger.TryGetValue(d.Index, out var vorher))
        {
            return;
        }
        // ein ruhender Finger zittert: erst ab 14 Einheiten ist es ein Zug und kein Tippen mehr
        _gezogen |= d.Position.DistanceTo(_fingerStart) > 14 * _spiel.Anzeige.Mass;
        var zweiter = _finger.Where(f => f.Key != d.Index).Select(f => (Vector2?)f.Value).FirstOrDefault();
        if (!_gezogen && zweiter is null)
        {
            return;
        }
        _finger[d.Index] = d.Position;
        if (!_spiel.FeldFrei)
        {
            // Tafeln blaettern beim Wischen, je Zug einmal
            if (Math.Abs(d.Position.X - _fingerStart.X) > 60 * _spiel.Anzeige.Mass)
            {
                _spiel.Blaettern(d.Position.X < _fingerStart.X ? 1 : -1);
                _fingerStart = d.Position;
            }
            return;
        }
        if (zweiter is { } z)
        {
            Zoomen(Mathf.Clamp(vorher.DistanceTo(z) / Math.Max(20, d.Position.DistanceTo(z)), 0.7f, 1.4f));
            Ziehen((vorher + z) / 2, (d.Position + z) / 2);
        }
        else
        {
            Ziehen(vorher, d.Position);
        }
    }

    /// <summary>Schiebt die Karte so, dass der gefasste Punkt unter Finger oder Maus bleibt.</summary>
    private void Ziehen(Vector2 von, Vector2 nach)
    {
        var ebene = new Plane(Vector3.Up, 0);
        Vector3? Auf(Vector2 p) => ebene.IntersectsRay(Kamera.ProjectRayOrigin(p), Kamera.ProjectRayNormal(p));
        if (Auf(von) is { } a && Auf(nach) is { } b)
        {
            Fokus = Begrenzen(Fokus + new Vector2(a.X - b.X, a.Z - b.Z));
            _spiel.Merken("Kamera schieben");
        }
    }
}
