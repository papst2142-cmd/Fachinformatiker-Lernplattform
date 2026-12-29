using System.Diagnostics;
using System.Globalization;
using Godot;
using Lernplattform.Core.Diagnose;
using Update = Lernplattform.Aktualisierung.Aktualisierung;

namespace Lernplattform.Programm;

/// <summary>
/// Eine Engine U4 (EE-W34): Leistungsmessung (BE7) im Godot-Teil mit denselben Aufrufen wie <c>Diagnosedienst</c> der App
/// (<see cref="Starten"/>, <see cref="Verbinden"/>, <see cref="Schalten"/>, <see cref="Seite"/>, <see cref="Darstellung"/>,
/// <see cref="Beenden"/>, <see cref="NachDemAbgleich"/>). Godot-Mittel statt Avalonia: Schreib-Uhr ist ein Godot-<see cref="Godot.Timer"/>,
/// die Fenstergroesse kommt aus dem Signal <c>size_changed</c> des Hauptfensters, die Elemente zaehlt der Baum
/// (<see cref="SceneTree.GetNodeCount"/>). Herzschlag und Antworten auf einen zweiten Start macht schon der
/// <c>StarterDienst</c>; er meldet eine Verspaetung hier (<see cref="Blockiert"/>).
/// Ist die Messung aus, haengt nichts am Programm: kein Zeitgeber, keine Bindung, keine Datei. Nichts davon zeigt je einen Fehler.
/// </summary>
public static class Diagnosedienst
{
    private static readonly bool Pc = !OperatingSystem.IsAndroid();

    /// <summary>RESIZE_END_MS: so lange ohne neue Groesse = Zug mit der Maus zu Ende.</summary>
    public const int GroesseEndeMs = 600;

    private static Leistungsmessung? _messung;
    private static Godot.Timer? _schreibUhr;
    private static Window? _fenster;
    private static Groessenzug? _zug;
    private static Vector2I? _groesse;
    private static bool _gebunden;

    /// <summary>true, sobald das Programm schliesst.</summary>
    public static bool Schliesst { get; private set; }

    /// <summary>Messdatei-Schreiber; vor <see cref="Starten"/> eine ausgeschaltete Messung.</summary>
    public static Leistungsmessung Messung => _messung ??= Neu(false);

    private static Leistungsmessung Neu(bool aktiv)
    {
        string pfad;
        try
        {
            pfad = Leistungsmessung.StandardPfad();
        }
        catch (Exception)
        {
            pfad = Leistungsmessung.DateiName;
            aktiv = false;
        }
        var messung = new Leistungsmessung(Update.Anzeige, Pc ? "PC" : "Handy", pfad, aktiv, Pc ? Toolkit() : "");
        if (Pc)
        {
            messung.Vorgangsquelle = () => Haenger.Aktuell().Vorgang;
        }
        return messung;
    }

    /// <summary>Spalte "toolkit" der Startzeile am PC: hier die Godot-Version (die App schrieb "Avalonia x.y.z").</summary>
    private static string Toolkit()
    {
        var v = Engine.GetVersionInfo();
        return "Godot " + v["major"].AsInt32().ToString(CultureInfo.InvariantCulture) + "." + v["minor"].AsInt32().ToString(CultureInfo.InvariantCulture)
            + "." + v["patch"].AsInt32().ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Beim Start nach den Einstellungen: Messung nach dem gespeicherten Schalter.</summary>
    public static void Starten(System.Text.Json.Nodes.JsonObject werte) => _messung = Neu(Leistungsmessung.Eingeschaltet(werte));

    /// <summary>Mit dem ersten Bild des Lernteils: Startzeile der Messung (mit Elementen) und Bindung an das Hauptfenster.</summary>
    public static void Verbinden(Node knoten)
    {
        if (_fenster is not null || knoten.GetTree()?.Root is not { } fenster)
        {
            return;
        }
        _fenster = fenster;
        if (Messung.Aktiv)
        {
            Einschalten();
            Messung.Aufzeichnen(Leistungsmessung.EreignisStart, elemente: Elemente());
            _ = Zustand.AlleInhalte.ContinueWith(_ =>
            {
                if (Zustand.InhalteLadenMs is { } ms && Messung.Aktiv)
                {
                    Messung.Aufzeichnen(Leistungsmessung.EreignisInhalte, nach: "inhalte", dauerMs: ms);
                }
            }, TaskScheduler.Default);
        }
    }

    /// <summary>Vor dem Ende: Messung schreiben.</summary>
    public static void Beenden()
    {
        if (Schliesst)
        {
            return;
        }
        Schliesst = true;
        _schreibUhr?.Stop();
        try
        {
            Messung.Schreiben();
        }
        catch (Exception)
        {
        }
    }

    /// <summary>Nach dem Schliessen des Lernstands (dump_on_close): lebt der Prozess 5 s danach noch, eine Zeile in haenger.log.</summary>
    public static void NachDemAbgleich()
    {
        try
        {
            if (Haenger.Eingerichtet)
            {
                Haenger.BeimSchliessen();
            }
        }
        catch (Exception)
        {
        }
    }

    /// <summary>_toggle_perf: Messung ein- oder ausschalten (der Schalter ist schon gespeichert).</summary>
    public static void Schalten(bool an)
    {
        if (an == Messung.Aktiv)
        {
            return;
        }
        if (!an)
        {
            Ausschalten();
        }
        Messung.AktivSetzen(an);
        if (an)
        {
            Einschalten();
        }
    }

    private static void Einschalten()
    {
        if (_fenster is not { } fenster)
        {
            return;
        }
        if (_schreibUhr is null)
        {
            _schreibUhr = new Godot.Timer { WaitTime = Leistungsmessung.PufferSekunden, ProcessMode = Node.ProcessModeEnum.Always };
            _schreibUhr.Timeout += () => Messung.Schreiben();
            fenster.AddChild(_schreibUhr);
        }
        _schreibUhr.Start();
        if (!_gebunden)
        {
            fenster.SizeChanged += GroesseGeaendert;
            _gebunden = true;
            _groesse = fenster.Size;
        }
    }

    private static void Ausschalten()
    {
        if (_zug is not null)
        {
            ZugBeenden();
        }
        _schreibUhr?.Stop();
        if (_fenster is { } fenster && _gebunden)
        {
            fenster.SizeChanged -= GroesseGeaendert;
            _gebunden = false;
        }
    }

    /// <summary>count_widgets: Knoten im Baum (nur bei eingeschalteter Messung gezaehlt).</summary>
    private static int? Elemente() => _fenster?.GetTree() is { } baum ? baum.GetNodeCount() : null;

    // -- Messstellen ----------------------------------------------------------

    /// <summary>Seitenwechsel bis die Seite gezeichnet ist (messart 2).</summary>
    public static void Seite(string von, string nach, double ms)
    {
        if (!Messung.Aktiv || von == nach)
        {
            return;
        }
        Messung.Aufzeichnen(Leistungsmessung.EreignisSeite, von, nach, ms, elemente: Elemente(), messart: Pc ? Leistungsmessung.MessartGezeichnet : null);
    }

    /// <summary>Darstellungs- oder Schriftwechsel (theme): Dauer des Neuaufbaus, danach sofort schreiben.</summary>
    public static void Darstellung(string von, string nach, Action wechsel, string vorgang = "darstellung")
    {
        var vorher = Haenger.Vorgang(vorgang);
        var uhr = Stopwatch.StartNew();
        try
        {
            wechsel();
        }
        finally
        {
            Haenger.Vorgang(vorher);
        }
        if (!Messung.Aktiv)
        {
            return;
        }
        Messung.Aufzeichnen(Leistungsmessung.EreignisDarstellung, von, nach, uhr.Elapsed.TotalMilliseconds, elemente: Elemente());
        Messung.Schreiben();
    }

    /// <summary>Vom Herzschlag des StarterDienstes: eine Verspaetung ab 2 s geht als "blockiert" in die Messung (wie _heartbeat).</summary>
    public static void Blockiert(double verspaetung)
    {
        try
        {
            if (verspaetung >= Haenger.MessSekunden && Messung.Aktiv)
            {
                Messung.Aufzeichnen(Leistungsmessung.EreignisBlockiert, nach: Haenger.Aktuell().Seite, dauerMs: verspaetung * 1000.0,
                    vorgang: Haenger.Kuerzlich(Haenger.Jetzt() - verspaetung - 1.0));
            }
        }
        catch (Exception)
        {
        }
    }

    // -- Fenstergroesse (je Zug mit der Maus eine Zeile) ------------------------

    private sealed class Groessenzug
    {
        public Vector2I Von;
        public int Schritte;
        public readonly List<double> Verzoegerungen = [];
        public long? Offen;
        public double Rest;
    }

    private static void GroesseGeaendert()
    {
        if (_fenster is not { } fenster)
        {
            return;
        }
        var groesse = fenster.Size;
        if (_groesse is not { } alt || alt.X <= 1)
        {
            _groesse = groesse;
            return;
        }
        if (groesse == alt)
        {
            return;
        }
        var neu = _zug is null;
        var zug = _zug ??= new Groessenzug { Von = alt };
        _groesse = groesse;
        zug.Schritte++;
        zug.Rest = GroesseEndeMs;
        if (zug.Offen is null)
        {
            zug.Offen = Stopwatch.GetTimestamp();
            // bis das naechste Bild gezeichnet ist (RequestAnimationFrame der App)
            RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(BildNachGroesse), (uint)GodotObject.ConnectFlags.OneShot);
        }
        if (neu)
        {
            // Ende des Zugs: 600 ms ohne neue Groesse (je Bild heruntergezaehlt)
            fenster.GetTree().ProcessFrame += ZugTakt;
        }
    }

    private static void BildNachGroesse()
    {
        if (_zug is { Offen: { } seit } offen)
        {
            offen.Verzoegerungen.Add(Stopwatch.GetElapsedTime(seit).TotalMilliseconds);
            offen.Offen = null;
        }
    }

    private static void ZugTakt()
    {
        if (_zug is not { } zug || _fenster is not { } fenster)
        {
            return;
        }
        zug.Rest -= fenster.GetProcessDeltaTime() * 1000.0;
        if (zug.Rest <= 0)
        {
            ZugBeenden();
        }
    }

    private static void ZugBeenden()
    {
        var zug = _zug;
        _zug = null;
        if (_fenster?.GetTree() is { } baum)
        {
            baum.ProcessFrame -= ZugTakt;
        }
        if (zug is null)
        {
            return;
        }
        var verzoegerungen = zug.Verzoegerungen.Count > 0 ? zug.Verzoegerungen : [0.0];
        static string Text(Vector2I g) => g.X.ToString(CultureInfo.InvariantCulture) + "x" + g.Y.ToString(CultureInfo.InvariantCulture);
        var nach = _groesse is { } jetzt ? Text(jetzt) : "";
        if (Pc)
        {
            // Spalte "Ereignisse" (Neuberechnungen des Layouts der App) gibt es in Godot nicht: gezaehlt werden die Groessen-Signale
            Messung.Aufzeichnen(Leistungsmessung.EreignisGroesse, Text(zug.Von), nach,
                verzoegerungen.Average(), verzoegerungen.Max(), zug.Schritte, zug.Schritte, Elemente());
        }
        else
        {
            Messung.Aufzeichnen(Leistungsmessung.EreignisGroesse, Text(zug.Von), nach, anzahl: zug.Schritte, elemente: Elemente());
        }
        Messung.Schreiben();
    }
}
