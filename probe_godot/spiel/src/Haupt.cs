using System.Diagnostics;
using System.Globalization;
using System.Text;
using Godot;

namespace GodotProbe;

/// <summary>
/// Godot-Probe Stufe 0 (Weisung GP-01): Stadt 1 aus unserer Engine (fertige Netze, bytegleich), Shader des Spiels als
/// Godot-Shader, Winter, Tag/Nacht mit Laternenlicht, Figur geht frei, Kamera wie im Spiel (Abstand 8, Neigung 52 Grad,
/// Sichtfeld 40 Grad), Messung und "Bericht senden". Renderer "Mobile" (Vulkan) oder "Compatibility" (OpenGL ES 3) waehlbar.
/// </summary>
public partial class Haupt : Node3D
{
    private const float Abstand = 8f, NeigungStart = 52f, Sichtfeld = 40f, Tempo = 1.0f;
    private const int Tag = 720, Nacht = 1260;
    private static readonly string[] StufenNamen = ["niedrig", "mittel", "hoch"];

    private Stadtdaten? _d;
    private readonly List<ShaderMaterial> _materialien = [];
    private MeshInstance3D? _gruen;
    private Camera3D _kamera = null!;
    private MeshInstance3D _figur = null!;
    private WorldEnvironment _umgebung = null!;
    private Label _anzeige = null!;
    private Label _status = null!;
    private Vector3 _ort;
    private float _drehung, _neigung = NeigungStart;
    private int _minute = Tag;
    private int _stufe = 1;
    private double _zeit;
    private readonly Stopwatch _uhr = Stopwatch.StartNew();
    private double _letztes;
    private Messung _laufend = new();
    private readonly List<Messung.Ergebnis> _ergebnisse = [];
    private string _ladeZeilen = "";
    private double _ersteBildMs = -1;
    private Vector2 _stick, _stickStart;
    private int _stickFinger = -1, _drehFinger = -1;
    private float _drehStartX;
    private bool _messlauf;
    private int _abschnitt;
    private double _abschnittAb;
    private string _letzterBericht = "";

    public override void _Ready()
    {
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        _umgebung = new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, TonemapMode = Godot.Environment.ToneMapper.Linear } };
        AddChild(_umgebung);
        _kamera = new Camera3D { Fov = Sichtfeld, Near = Math.Max(0.3f, Abstand * 0.3f), Far = 200f, Current = true };
        AddChild(_kamera);
        OberflaecheBauen();
        Wechsel.Bereit();
        Laden();
        if (OS.GetCmdlineUserArgs().Contains("--messlauf"))
        {
            MesslaufStarten();
        }
    }

    private void Laden()
    {
        var uhr = Stopwatch.StartNew();
        var datei = Godot.FileAccess.GetFileAsBytes("res://daten/stadt1.gpn");
        if (datei.Length == 0)
        {
            _status.Text = "daten/stadt1.gpn fehlt (Ausleser laufen lassen)";
            return;
        }
        var lesenMs = uhr.Elapsed.TotalMilliseconds;
        var d = Stadtdaten.Lesen(datei);
        var pruefMs = uhr.Elapsed.TotalMilliseconds - lesenMs;
        _d = d;
        var farbe = GD.Load<TextureLayered>("res://daten/texturen_farbe.png");
        var normal = GD.Load<TextureLayered>("res://daten/texturen_normal.png");
        var stadtShader = GD.Load<Shader>("res://daten/stadt.gdshader");
        var instanzShader = GD.Load<Shader>("res://daten/instanz.gdshader");
        var texMs = uhr.Elapsed.TotalMilliseconds - lesenMs - pruefMs;
        ImageTexture? schatten = null;
        if (d.LichtRg is { } rg)
        {
            schatten = ImageTexture.CreateFromImage(Image.CreateFromData(d.LichtBreite, d.LichtHoehe, false, Image.Format.Rg8, rg));
        }
        var lampen = new Vector4[22];
        for (var i = 0; i < lampen.Length; i++)
        {
            lampen[i] = i < d.Lampen.Count ? new Vector4(d.Lampen[i].X, d.Lampen[i].Y, d.Lampen[i].Z, 1f) : new Vector4(0f, -100f, 0f, 0f);
        }
        ShaderMaterial Material(Shader s)
        {
            var m = new ShaderMaterial { Shader = s };
            m.SetShaderParameter("uTexFarbe", farbe);
            m.SetShaderParameter("uTexTiefe", normal);
            m.SetShaderParameter("uTexAn", farbe is null ? 0f : 1f);
            m.SetShaderParameter("uMeter", d.Meter);
            m.SetShaderParameter("uDurch", 0f);
            m.SetShaderParameter("uDunst", 0f);
            m.SetShaderParameter("uKarteAn", 0f);
            m.SetShaderParameter("uWasserAn", 1f);
            m.SetShaderParameter("uLampen", lampen);
            m.SetShaderParameter("uSchattenAn", schatten is null ? 0f : 1f);
            if (schatten is not null)
            {
                m.SetShaderParameter("uSchatten", schatten);
                m.SetShaderParameter("uSchattenRahmen", new Vector4(d.LichtX, d.LichtZ, d.LichtBreite * d.LichtZelle, d.LichtHoehe * d.LichtZelle));
            }
            _materialien.Add(m);
            return m;
        }
        var stadtMaterial = Material(stadtShader);
        var meshes = new ArrayMesh?[d.Netze.Count];
        long dreiecke = 0;
        for (var i = 0; i < d.Netze.Count; i++)
        {
            var n = d.Netze[i];
            meshes[i] = Netz(n);
            dreiecke += n.Indizes.Length / 3;
            if (n.Art != 5 && meshes[i] is { } mesh)
            {
                var mi = new MeshInstance3D { Mesh = mesh, MaterialOverride = stadtMaterial, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                AddChild(mi);
                if (n.Art == 2)
                {
                    _gruen = mi;
                }
            }
        }
        var instanzen = 0;
        foreach (var s in d.Saetze)
        {
            if (meshes[s.Netz] is not { } mesh)
            {
                continue;
            }
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = s.Lagen.Length / 16 };
            for (var k = 0; k < mm.InstanceCount; k++)
            {
                var m = s.Lagen.AsSpan(k * 16, 16);
                mm.SetInstanceTransform(k, new Transform3D(new Basis(new Vector3(m[0], m[1], m[2]), new Vector3(m[4], m[5], m[6]), new Vector3(m[8], m[9], m[10])), new Vector3(m[12], m[13], m[14])));
            }
            instanzen += mm.InstanceCount;
            var mat = Material(instanzShader);
            mat.SetShaderParameter("uTanneAn", s.TanneAn);
            mat.SetShaderParameter("uTanneSaat", s.TanneSaat);
            mat.SetShaderParameter("uTanneB", s.TanneB);
            mat.SetShaderParameter("uTanneH", s.TanneH);
            mat.SetShaderParameter("uTanneFuss", s.TanneFuss);
            mat.SetShaderParameter("uLaubH", s.LaubH);
            AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        // Figur: einfache Kapsel (1,8 m = 0,36 Einheiten), wie die Weisung erlaubt
        var figurMat = new StandardMaterial3D { AlbedoColor = new Color(0.1f, 0.65f, 0.75f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        _figur = new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.06f, Height = 0.36f }, MaterialOverride = figurMat };
        AddChild(_figur);
        _ort = new Vector3(d.StartX, d.BodenAn(d.StartX, d.StartZ), d.StartZ);
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"Start {_ort.X:R} {_ort.Y:R} {_ort.Z:R}"));
        var gesamt = uhr.Elapsed.TotalMilliseconds;
        _ladeZeilen = string.Create(CultureInfo.InvariantCulture,
            $"Laden (ms): Datei {lesenMs:0}, Netze lesen + Pruefsummen {pruefMs:0}, Texturen + Shader {texMs:0}, Szene bauen {gesamt - lesenMs - pruefMs - texMs:0}, zusammen {gesamt:0}\n"
            + $"{d.Titel}\nNetze {d.Netze.Count}, davon bytegleich (SHA-256) {d.PruefsummenGleich}, Dreiecke {dreiecke}, Instanz-Saetze {d.Saetze.Count} mit {instanzen} Stuecken, Laternen {d.Lampen.Count}");
        GD.Print(_ladeZeilen);
        StufeSetzen(_stufe);
        LichtSetzen();
    }

    private static ArrayMesh? Netz(Stadtdaten.NetzDaten n)
    {
        var anzahl = n.Ecken.Length / 9;
        if (anzahl == 0 || n.Indizes.Length == 0)
        {
            return null;
        }
        var lage = new Vector3[anzahl];
        var normale = new Vector3[anzahl];
        var farbe = new float[anzahl * 3];
        for (var e = 0; e < anzahl; e++)
        {
            var o = e * 9;
            lage[e] = new Vector3(n.Ecken[o], n.Ecken[o + 1], n.Ecken[o + 2]);
            var nv = new Vector3(n.Ecken[o + 3], n.Ecken[o + 4], n.Ecken[o + 5]);
            normale[e] = nv.LengthSquared() > 1e-12f ? nv.Normalized() : Vector3.Up;
            farbe[e * 3] = n.Ecken[o + 6];
            farbe[(e * 3) + 1] = n.Ecken[o + 7];
            farbe[(e * 3) + 2] = n.Ecken[o + 8];
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = lage;
        arrays[(int)Mesh.ArrayType.Normal] = normale;
        arrays[(int)Mesh.ArrayType.Custom0] = farbe;
        arrays[(int)Mesh.ArrayType.Index] = n.Indizes;
        var mesh = new ArrayMesh();
        var format = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, null, null, format);
        return mesh;
    }

    private void StufeSetzen(int stufe)
    {
        _stufe = stufe;
        // wie Grafikstufen der Engine: niedrig ohne Kleingruen, Anisotropie 1/2/8; Normal-Maps wie am Handy an
        if (_gruen is not null)
        {
            _gruen.Visible = stufe > 0;
        }
        ProjectSettings.SetSetting("rendering/textures/default_filters/anisotropic_filtering_level", stufe switch { 0 => 0, 1 => 1, _ => 3 });
        foreach (var m in _materialien)
        {
            m.SetShaderParameter("uTiefeAn", 1f);
        }
    }

    private void LichtSetzen()
    {
        if (_d is null)
        {
            return;
        }
        var l = _d.LichtUm(_minute);
        foreach (var m in _materialien)
        {
            m.SetShaderParameter("uHell", l[0]);
            m.SetShaderParameter("uTag", l[0]);
            m.SetShaderParameter("uTonR", l[1]);
            m.SetShaderParameter("uTonG", l[2]);
            m.SetShaderParameter("uTonB", l[3]);
            m.SetShaderParameter("uNacht", l[4]);
        }
        _umgebung.Environment.BackgroundColor = new Color(l[5], l[6], l[7]);
    }

    public override void _Process(double delta)
    {
        var jetzt = _uhr.Elapsed.TotalMilliseconds;
        var abstand = _letztes > 0 ? jetzt - _letztes : 0;
        _letztes = jetzt;
        if (_ersteBildMs < 0 && _d is not null)
        {
            _ersteBildMs = Time.GetTicksMsec();
        }
        _zeit += delta;
        Bewegen((float)delta);
        KameraSetzen();
        var rid = GetViewport().GetViewportRid();
        var gpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid);
        var cpu = RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid) + RenderingServer.GetFrameSetupTimeCpu();
        var dreiecke = (long)Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame);
        var aufrufe = (long)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        foreach (var m in _materialien)
        {
            m.SetShaderParameter("uAugeX", _kamera.GlobalPosition.X);
            m.SetShaderParameter("uAugeY", _kamera.GlobalPosition.Y);
            m.SetShaderParameter("uAugeZ", _kamera.GlobalPosition.Z);
            m.SetShaderParameter("uZeit", _stufe == 0 ? 0f : (float)(_zeit % 3600.0));
        }
        if (abstand > 0)
        {
            _laufend.Bild(abstand, gpu, cpu, dreiecke, aufrufe);
        }
        FotoSchritt();
        if (_d is not null && Wechsel.Bild(jetzt))
        {
            GetTree().Quit();
        }
        if (_messlauf)
        {
            MesslaufSchritt(jetzt);
        }
        else if (_laufend.Anzahl >= 120)
        {
            var e = _laufend.Fertig("laufend");
            _anzeige.Text = Kopf() + "\n" + Messung.Zeile(e);
            _laufend = new Messung();
        }
    }

    private string Kopf() => string.Create(CultureInfo.InvariantCulture,
        $"{Renderer()} | {RenderingServer.GetVideoAdapterName()} | {GetViewport().GetVisibleRect().Size.X:0}x{GetViewport().GetVisibleRect().Size.Y:0} | Stufe {StufenNamen[_stufe]} | {(_minute >= Nacht ? "Nacht" : "Tag")}");

    private static string Renderer() =>
        RenderingServer.GetCurrentRenderingMethod() switch { "mobile" => "Mobile (Vulkan)", "gl_compatibility" => "Compatibility (OpenGL)", var x => x }
        + " " + RenderingServer.GetCurrentRenderingDriverName();

    private void Bewegen(float dt)
    {
        if (_d is null || _messlauf)
        {
            return;
        }
        var ein = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        if (Input.IsKeyPressed(Key.A)) { ein.X -= 1; }
        if (Input.IsKeyPressed(Key.D)) { ein.X += 1; }
        if (Input.IsKeyPressed(Key.W)) { ein.Y -= 1; }
        if (Input.IsKeyPressed(Key.S)) { ein.Y += 1; }
        if (Input.IsKeyPressed(Key.Q)) { _drehung += 90f * dt; }
        if (Input.IsKeyPressed(Key.E)) { _drehung -= 90f * dt; }
        ein += _stick;
        if (ein.LengthSquared() < 0.01f)
        {
            return;
        }
        ein = ein.LimitLength(1f);
        var d = Mathf.DegToRad(_drehung);
        // vorwaerts = von der Kamera weg (Kamera steht bei Drehung 0 auf +Z)
        var vor = new Vector3(-Mathf.Sin(d), 0, -Mathf.Cos(d));
        var rechts = new Vector3(Mathf.Cos(d), 0, -Mathf.Sin(d));
        var schritt = ((vor * -ein.Y) + (rechts * ein.X)) * Tempo * dt;
        var neu = _ort + schritt;
        if (_d.KannStehen(neu.X, neu.Z))
        {
            _ort = new Vector3(neu.X, _d.BodenAn(neu.X, neu.Z), neu.Z);
        }
        else if (_d.KannStehen(neu.X, _ort.Z))
        {
            _ort = new Vector3(neu.X, _d.BodenAn(neu.X, _ort.Z), _ort.Z);
        }
        else if (_d.KannStehen(_ort.X, neu.Z))
        {
            _ort = new Vector3(_ort.X, _d.BodenAn(_ort.X, neu.Z), neu.Z);
        }
    }

    private void KameraSetzen()
    {
        if (_figur is null)
        {
            return;
        }
        _figur.Position = _ort + new Vector3(0, 0.18f, 0);
        // wie Kamera.AugeNormal der Engine: Ziel + (sin d * w, Abstand * sin n, cos d * w), w = Abstand * cos n
        var n = Mathf.DegToRad(_neigung);
        var d = Mathf.DegToRad(_drehung);
        var w = Abstand * Mathf.Cos(n);
        var auge = _ort + new Vector3(Mathf.Sin(d) * w, Abstand * Mathf.Sin(n), Mathf.Cos(d) * w);
        _kamera.Position = auge;
        _kamera.LookAt(_ort, Vector3.Up);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        var breite = GetViewport().GetVisibleRect().Size.X;
        switch (e)
        {
            case InputEventScreenTouch t when t.Pressed && t.Position.X < breite / 2 && _stickFinger < 0:
                _stickFinger = t.Index;
                _stickStart = t.Position;
                break;
            case InputEventScreenTouch t when t.Pressed && t.Position.X >= breite / 2 && _drehFinger < 0:
                _drehFinger = t.Index;
                _drehStartX = t.Position.X;
                break;
            case InputEventScreenTouch t when !t.Pressed:
                if (t.Index == _stickFinger) { _stickFinger = -1; _stick = Vector2.Zero; }
                if (t.Index == _drehFinger) { _drehFinger = -1; }
                break;
            case InputEventScreenDrag g when g.Index == _stickFinger:
                _stick = ((g.Position - _stickStart) / 120f).LimitLength(1f);
                break;
            case InputEventScreenDrag g when g.Index == _drehFinger:
                _drehung -= (g.Position.X - _drehStartX) * 0.3f;
                _drehStartX = g.Position.X;
                break;
            case InputEventMouseMotion m when (m.ButtonMask & MouseButtonMask.Right) != 0:
                _drehung -= m.Relative.X * 0.3f;
                _neigung = Math.Clamp(_neigung + (m.Relative.Y * 0.25f), 35f, 70f);
                break;
        }
    }

    // ---------- Oberflaeche ----------

    private void OberflaecheBauen()
    {
        var ebene = new CanvasLayer();
        AddChild(ebene);
        // Vergleichsbilder ohne Bedienelemente (Pixelvergleich nur auf der Bildflaeche)
        ebene.Visible = !OS.GetCmdlineUserArgs().Contains("--foto");
        var kasten = new VBoxContainer { Position = new Vector2(12, 12) };
        ebene.AddChild(kasten);
        _anzeige = new Label { Text = "Godot-Probe: lädt …" };
        _anzeige.AddThemeColorOverride("font_color", Colors.White);
        _anzeige.AddThemeColorOverride("font_outline_color", Colors.Black);
        _anzeige.AddThemeConstantOverride("outline_size", 6);
        kasten.AddChild(_anzeige);
        var reihe = new HBoxContainer();
        kasten.AddChild(reihe);
        Knopf(reihe, "Tag/Nacht", () => { _minute = _minute >= Nacht ? Tag : Nacht; LichtSetzen(); });
        Knopf(reihe, "Stufe", () => StufeSetzen((_stufe + 1) % 3));
        Knopf(reihe, "Renderer wechseln", RendererWechseln);
        Knopf(reihe, "Messlauf", MesslaufStarten);
        Knopf(reihe, "Bericht senden", BerichtSenden);
        _status = new Label { Text = "" };
        _status.AddThemeColorOverride("font_color", Colors.Yellow);
        _status.AddThemeColorOverride("font_outline_color", Colors.Black);
        _status.AddThemeConstantOverride("outline_size", 6);
        kasten.AddChild(_status);
    }

    private static void Knopf(Container c, string text, Action wenn)
    {
        var k = new Button { Text = text, CustomMinimumSize = new Vector2(150, 64), FocusMode = Control.FocusModeEnum.None };
        k.Pressed += wenn;
        c.AddChild(k);
    }

    /// <summary>Renderer fuer den naechsten Start in user://renderer.cfg (project_settings_override), dann Neustart.</summary>
    private void RendererWechseln()
    {
        var jetzt = RenderingServer.GetCurrentRenderingMethod();
        var neu = jetzt == "mobile" ? "gl_compatibility" : "mobile";
        var cfg = new ConfigFile();
        cfg.SetValue("rendering", "renderer/rendering_method", neu);
        cfg.SetValue("rendering", "renderer/rendering_method.mobile", neu);
        cfg.Save("user://renderer.cfg");
        _status.Text = "Renderer beim nächsten Start: " + (neu == "mobile" ? "Mobile (Vulkan)" : "Compatibility (OpenGL)") + ". Startet neu …";
        OS.SetRestartOnExit(true, OS.GetCmdlineArgs());
        GetTree().Quit();
    }

    // ---------- Messlauf: 4 Blickwinkel x Tag/Nacht, je 1 s Einschwingen + 5 s Messen ----------

    private static readonly (string Name, float Drehung, int Minute)[] Abschnitte =
    [
        ("Tag Blick 1", 0f, Tag), ("Tag Blick 2", 90f, Tag), ("Tag Blick 3", 180f, Tag), ("Tag Blick 4", 270f, Tag),
        ("Nacht Blick 1", 0f, Nacht), ("Nacht Blick 2", 90f, Nacht), ("Nacht Blick 3", 180f, Nacht), ("Nacht Blick 4", 270f, Nacht),
    ];

    private void MesslaufStarten()
    {
        if (_d is null)
        {
            return;
        }
        _ergebnisse.Clear();
        _messlauf = true;
        _abschnitt = -1;
        _abschnittAb = 0;
        _status.Text = "Messlauf läuft …";
    }

    private void MesslaufSchritt(double jetzt)
    {
        if (_abschnitt < 0 || jetzt - _abschnittAb >= 6000)
        {
            if (_abschnitt >= 0)
            {
                _ergebnisse.Add(_laufend.Fertig(Abschnitte[_abschnitt].Name));
            }
            _abschnitt++;
            if (_abschnitt >= Abschnitte.Length)
            {
                _messlauf = false;
                _letzterBericht = BerichtText();
                var pfad = "user://bericht_godotprobe.md";
                using (var f = Godot.FileAccess.Open(pfad, Godot.FileAccess.ModeFlags.Write))
                {
                    f.StoreString(_letzterBericht);
                }
                _status.Text = "Messlauf fertig. Bericht gespeichert: " + ProjectSettings.GlobalizePath(pfad);
                _anzeige.Text = _letzterBericht;
                GD.Print(_letzterBericht);
                if (OS.GetCmdlineUserArgs().Contains("--messlauf"))
                {
                    GetTree().Quit();
                }
                return;
            }
            var a = Abschnitte[_abschnitt];
            _drehung = a.Drehung;
            _minute = a.Minute;
            _ort = new Vector3(_d!.StartX, _d.BodenAn(_d.StartX, _d.StartZ), _d.StartZ);
            LichtSetzen();
            _abschnittAb = jetzt;
            _laufend = new Messung();
            _status.Text = "Messlauf: " + a.Name;
        }
        else if (jetzt - _abschnittAb < 1000)
        {
            _laufend = new Messung();
        }
    }

    // ---------- Fotos fuer die Vergleichsbilder: --foto <ordner> nimmt 4 Blickwinkel x Tag/Nacht auf ----------

    private int _fotoNr = -1, _fotoWarten;

    private void FotoSchritt()
    {
        var args = OS.GetCmdlineUserArgs();
        var i = Array.IndexOf(args, "--foto");
        if (i < 0 || i + 1 >= args.Length || _d is null)
        {
            return;
        }
        if (_fotoNr < 0)
        {
            _fotoNr = 0;
            _fotoWarten = 0;
        }
        if (_fotoNr >= Abschnitte.Length)
        {
            return;
        }
        var a = Abschnitte[_fotoNr];
        if (_fotoWarten == 0)
        {
            _drehung = a.Drehung;
            _minute = a.Minute;
            LichtSetzen();
        }
        // nach dem Setzen einige Bilder warten (Shader, Texturen da), dann aufnehmen
        if (++_fotoWarten < 30)
        {
            return;
        }
        var bild = GetViewport().GetTexture().GetImage();
        var name = string.Create(CultureInfo.InvariantCulture, $"{args[i + 1]}/{_fotoNr + 1}_{(a.Minute >= Nacht ? "nacht" : "tag")}_blick{(_fotoNr % 4) + 1}.png");
        bild.SavePng(name);
        GD.Print("Foto " + name);
        _fotoNr++;
        _fotoWarten = 0;
        if (_fotoNr >= Abschnitte.Length)
        {
            GetTree().Quit();
        }
    }

    private string BerichtText()
    {
        var s = new StringBuilder();
        s.Append("Godot-Probe Stadt 1 (Stufe 0, Weisung GP-01) - Bericht\n");
        s.Append("Zeit: ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append('\n');
        s.Append("Godot: ").Append(Engine.GetVersionInfo()["string"]).Append(", .NET ").Append(System.Environment.Version).Append('\n');
        s.Append("Geraet: ").Append(OS.GetModelName()).Append(", ").Append(OS.GetName()).Append(' ').Append(OS.GetVersion()).Append('\n');
        s.Append("Grafikchip: ").Append(RenderingServer.GetVideoAdapterName()).Append(" (").Append(RenderingServer.GetVideoAdapterVendor()).Append("), API ").Append(RenderingServer.GetVideoAdapterApiVersion()).Append('\n');
        s.Append("Renderer: ").Append(Renderer()).Append('\n');
        var g = GetViewport().GetVisibleRect().Size;
        s.Append(string.Create(CultureInfo.InvariantCulture, $"Aufloesung: {g.X:0}x{g.Y:0} (volle Aufloesung, Skalierung 1,0), Bildschirm {DisplayServer.ScreenGetSize()}, Bildwiederholrate {DisplayServer.ScreenGetRefreshRate():0.#} Hz\n"));
        s.Append("Grafikstufe: ").Append(StufenNamen[_stufe]).Append(", VSync ").Append(DisplayServer.WindowGetVsyncMode()).Append('\n');
        s.Append(string.Create(CultureInfo.InvariantCulture, $"Start bis erstes Stadtbild: {_ersteBildMs:0} ms (ab Start der Engine)\n"));
        s.Append(_ladeZeilen).Append('\n');
        s.Append("Kamera: Abstand 8, Neigung 52 Grad, Sichtfeld 40 Grad, Startpunkt der Figur; je Abschnitt 1 s Einschwingen, 5 s Messen\n");
        foreach (var e in _ergebnisse)
        {
            s.Append(Messung.Zeile(e)).Append('\n');
        }
        if (_ergebnisse.Count > 0)
        {
            s.Append(string.Create(CultureInfo.InvariantCulture,
                $"Zusammen: schlechteste Bilder/s {_ergebnisse.Min(e => e.BilderJeS):0.0}, hoechste GPU-Mitte {_ergebnisse.Max(e => e.GpuMitte):0.00} ms, Halbtakt-Bilder {_ergebnisse.Sum(e => e.Halbtakt)}\n"));
        }
        return s.ToString();
    }

    private void BerichtSenden()
    {
        var text = _letzterBericht.Length > 0 ? _letzterBericht : BerichtText();
        _status.Text = "Bericht wird gesendet …";
        var geraet = OS.GetModelName();
        Task.Run(async () =>
        {
            var antwort = await Bericht.Senden(text, geraet).ConfigureAwait(false);
            Callable.From(() => _status.Text = antwort).CallDeferred();
        });
    }
}
