using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel.Ton;
using Stadtbau.Core;
using Stadtbau.Oberflaeche;
using B = Stadtbau.Bausteine;
using Lernplattform.GodotEngine;

namespace Stadtbau.GodotWerkzeug.Flaeche;

/// <summary>
/// S 0.84.0 (Weisung GU-45p): das ganze Werkzeug in einem Godot-Fenster. Richtet Ordner, Quelldateien, Fenstergroesse und
/// Vollbild ein und zeigt die Hauptansicht auf der <see cref="Buehne"/>. Kreuz, Zurueck-Taste und „Werkzeug beenden“ laufen
/// ueber dieselbe Rueckfrage.
/// </summary>
internal sealed partial class Fenster(string[] argumente) : Node, Messung.IFenster
{
    private static readonly Vector2I Vorgabe = new(1440, 810), Kleinstes = new(900, 600);

    private Buehne _buehne = null!;
    private DreiAnsicht _drei = null!;

    public Hauptansicht Ansicht { get; private set; } = null!;

    private bool Schalter(string schalter) => argumente.Contains(schalter);

    private string? Wert(string schalter)
    {
        var i = Array.IndexOf(argumente, schalter);
        return i >= 0 && i + 1 < argumente.Length ? argumente[i + 1] : null;
    }

    public override void _Ready()
    {
        GetTree().AutoAcceptQuit = false;
        GetTree().QuitOnGoBack = false;
        // Nur zeichnen, wenn sich etwas geaendert hat (sonst rechnet der PC auch bei stehendem Bild ununterbrochen)
        OS.LowProcessorUsageMode = true;
        if (Wert("--daten") is { } ordner)
        {
            StadtbauApp.Ordner = new Werkzeugordner(ordner);
        }
        var startTest = System.Environment.GetEnvironmentVariable("LERNPLATTFORM_MESSUNG_TEIL") == "stadtbau";
        if (startTest)
        {
            Messung.StadtbauMessung.Einrichten();
        }
        else if (Updatestarter() is { } starter)
        {
            Aktualisierung.Pruefen = () => UpdateBote.PruefenAsync(starter, () => B.Dispatcher.UIThread.Post(() => _ = BeendenAsync()));
        }
        StadtbauApp.Quelle = Quelle.Lesen;
        if (!startTest)
        {
            // Teil T7: am Tablet Update, Geraeteangaben und Beenden ueber die Start-Activity (Fenster.Tablet.cs)
            TabletEinrichten();
        }
        if (SynchronizationContext.Current is { } kontext and not Buehne.FehlerKontext)
        {
            SynchronizationContext.SetSynchronizationContext(new Buehne.FehlerKontext(kontext));
        }
        B.Dispatcher.UIThread.Uhr = () => Time.GetTicksUsec() / 1000.0;
        B.Schrift.Finger = OS.HasFeature("mobile") || argumente.Contains("--finger");
        StadtbauApp.Einrichten();
        B.Plattform.Aktuell = new GodotPlattform();
        _buehne = new Buehne();
        AddChild(_buehne);
        FensterEinrichten();
        _drei = new DreiAnsicht(_buehne);
        AddChild(_drei);
        StadtbauApp.Drei = _drei;
        Ansicht = new Hauptansicht(StadtbauApp.Ordner);
        Ansicht.Schliessen = () => _ = BeendenAsync();
        _buehne.Wurzel.Inhalt = Ansicht;
        StadtbauApp.VollbildBeimStart();
        GD.Print("STADTBAU_GODOT fenster bereit " + Werkzeug.Kennzeile);
        if (startTest)
        {
            Messung.StadtbauMessung.Starten(Ansicht, this);
        }
    }

    // ---- Start-Test ---------------------------------------------------------------------------------

    void Messung.IFenster.GroesseSetzen(double breite, double hoehe)
    {
        var fenster = GetWindow();
        fenster.MinSize = Vector2I.Zero;
        fenster.Size = new Vector2I((int)Math.Round(breite * _buehne.Skala), (int)Math.Round(hoehe * _buehne.Skala));
    }

    bool Messung.IFenster.IstVollbild => GetWindow().Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen;

    B.Color[] Messung.IFenster.Bild(out int breite)
    {
        using var bild = GetViewport().GetTexture().GetImage();
        if (Math.Abs(_buehne.Skala - 1) > 0.001)
        {
            bild.Resize((int)Math.Round(bild.GetWidth() / _buehne.Skala), (int)Math.Round(bild.GetHeight() / _buehne.Skala));
        }
        bild.Convert(Image.Format.Rgba8);
        breite = bild.GetWidth();
        var roh = bild.GetData();
        var farben = new B.Color[roh.Length / 4];
        for (var i = 0; i < farben.Length; i++)
        {
            farben[i] = B.Color.FromArgb(roh[(i * 4) + 3], roh[i * 4], roh[(i * 4) + 1], roh[(i * 4) + 2]);
        }
        return farben;
    }

    void Messung.IFenster.Beenden(int rueckgabe)
    {
        _beendet = true;
        GodotEnde.Beenden(GetTree(), rueckgabe);
    }

    /// <summary>Das Startprogramm im Paket (Windows): es sucht nach Updates und spielt sie ein; null = nicht aus dem Paket.</summary>
    private static string? Updatestarter()
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }
        var datei = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "..", UpdateBote.Startprogramm));
        return File.Exists(datei) ? datei : null;
    }

    private bool _beendet;

    private async Task BeendenAsync()
    {
        if (!_beendet && await Ansicht.BeendenPruefenAsync())
        {
            _beendet = true;
            if (StadtbauApp.GeraetBeenden is { } geraet)
            {
                geraet();
                return;
            }
            GodotEnde.Beenden(GetTree());
        }
    }

    public override void _Notification(int was)
    {
        if (was == NotificationWMCloseRequest)
        {
            _ = BeendenAsync();
        }
        else if (was == NotificationWMGoBackRequest && !_drei.Zurueck() && !_buehne.Wurzel.TasteAb(B.Key.Escape, B.KeyModifiers.None))
        {
            _ = BeendenAsync();
        }
    }

    // ---- Fenster und Bildschirme --------------------------------------------------------------------

    private void FensterEinrichten()
    {
        var skala = Wert("--skalierung") is { } s ? double.Parse(s, CultureInfo.InvariantCulture) : SkalaDesBildschirms();
        _buehne.Skala = skala;
        if (OS.HasFeature("mobile"))
        {
            // am Tablet meldet Godot keinen DpiChanged: Fenster.Dichte.cs fragt die Dichte selbst ab (Sammelliste 434/435)
            DichteMerken();
            return;
        }
        var fenster = GetWindow();
        fenster.Title = Werkzeug.Kennzeile;
        SymbolSetzen();
        if (!B.Schrift.Finger)
        {
            // mit --finger (Handy am PC ansehen) darf es kleiner sein
            fenster.MinSize = (Vector2I)((Vector2)Kleinstes * (float)skala);
        }
        if (Wert("--resolution") is null && !OS.GetCmdlineArgs().Contains("--resolution"))
        {
            var platz = DisplayServer.ScreenGetUsableRect(fenster.CurrentScreen);
            fenster.Size = ((Vector2I)((Vector2)Vorgabe * (float)skala)).Min(platz.Size);
            fenster.Position = platz.Position + ((platz.Size - fenster.Size) / 2);
        }
        WerkzeugVollbild.Bildschirme = Bildschirme;
        WerkzeugVollbild.Fenster = VollbildSetzen;
        fenster.DpiChanged += () =>
        {
            if (Wert("--skalierung") is null)
            {
                _buehne.Skala = SkalaDesBildschirms();
            }
        };
    }

    /// <summary>S 0.84.0: Fenster und Taskleiste zeigen das Symbol des Werkzeugs (Weisung P12-51) wie bis S 0.83.0 das alte Fenster
    /// (<c>Icon = Symbol()</c>), nicht das Symbol von Godot.</summary>
    private static void SymbolSetzen()
    {
        using var strom = typeof(Fenster).Assembly.GetManifestResourceStream("symbol.png")
            ?? throw new InvalidOperationException("symbol.png fehlt im Werkzeug");
        using var puffer = new MemoryStream();
        strom.CopyTo(puffer);
        var bild = new Image();
        if (bild.LoadPngFromBuffer(puffer.ToArray()) != Error.Ok)
        {
            throw new InvalidOperationException("symbol.png nicht lesbar");
        }
        DisplayServer.SetIcon(bild);
    }

    /// <summary>Bildpunkte je Punkt wie bisher: am PC die Vergroesserung des Bildschirms (96 dpi = 1), am Tablet die Dichte (160 dpi = 1).</summary>
    private double SkalaDesBildschirms()
    {
        var bildschirm = GetWindow().CurrentScreen;
        if (OS.HasFeature("mobile"))
        {
            return Math.Max(1, DisplayServer.ScreenGetDpi(bildschirm) / 160.0);
        }
        return OperatingSystem.IsWindows() ? Math.Clamp(Math.Round(DisplayServer.ScreenGetDpi(bildschirm) / 24.0) / 4, 1, 4) : Math.Max(1, DisplayServer.ScreenGetScale(bildschirm));
    }

    private static List<Bildschirm> Bildschirme()
    {
        var haupt = DisplayServer.GetPrimaryScreen();
        return [.. Enumerable.Range(0, DisplayServer.GetScreenCount()).Select(i =>
        {
            var (lage, groesse) = (DisplayServer.ScreenGetPosition(i), DisplayServer.ScreenGetSize(i));
            return new Bildschirm(lage.X, lage.Y, groesse.X, groesse.Y, i == haupt);
        })];
    }

    private bool _gezeigt;

    private void VollbildSetzen(bool an)
    {
        var fenster = GetWindow();
        if (!an)
        {
            // beim Start ohne Vollbild bleibt das Fenster, wie es ist
            if (_gezeigt && fenster.Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen)
            {
                fenster.Mode = Window.ModeEnum.Windowed;
            }
            _gezeigt = true;
            return;
        }
        if (VollbildZielWahl.Ziel(Bildschirme(), WerkzeugEinstellungen.VollbildBildschirm(StadtbauApp.Ordner), fenster.CurrentScreen, !_gezeigt) is { } ziel)
        {
            // aus dem Vollbild heraus erst zurueck ins Fenster, sonst bleibt das System beim alten Bildschirm
            fenster.Mode = Window.ModeEnum.Windowed;
            fenster.CurrentScreen = ziel;
        }
        fenster.Mode = Window.ModeEnum.Fullscreen;
        _gezeigt = true;
    }
}
