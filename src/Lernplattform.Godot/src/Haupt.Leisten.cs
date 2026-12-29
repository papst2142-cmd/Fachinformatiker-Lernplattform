using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Weisung GU-45cp Frage 1 a (Nico GP-56: im Spiel keine Systemleisten): Beleg "Systemleisten aus" im einen Programm. Frueher pruefte
/// das die Activity <c>Spiel.java</c> der alten App im Prozess ":spiel"; heute blendet Godot selbst die Leisten aus
/// (seit A 1.68.2 je Bereich ueber <c>LernGeraet.Setzen</c>: im Spiel Vollbild; bis A 1.68.1 fest <c>window/size/mode.android=3</c> und <c>screen/immersive_mode=true</c>). Dieser Teil liest am Handy, was Android wirklich
/// zeigt (<c>WindowInsets.isVisible</c> der Navigations- und Statusleiste ueber Godots Bruecke <c>AndroidRuntime</c>), und schreibt je
/// Anlass eine Zeile <c>LEISTEN nach=&lt;anlass&gt; sichtbar=ja|nein status=ja|nein [gegenprobe=ja] runde=&lt;r&gt; pid=&lt;p&gt;</c>:
/// <c>startbild</c> (Stadt geoeffnet, Startbild vorn), <c>stadt</c> (fertig geladen), <c>fokus</c> (zurueck in den Vordergrund, z. B.
/// nach den Benachrichtigungen). Die Emulator-Probe <c>werkzeuge/godot/programm_emulator.sh</c> wertet die Zeilen aus.
/// Gegenprobe (<c>--leisten-gegenprobe</c>, nur Probe): Fenstermodus statt Vollbild, Godot zeigt die Leisten; die Probe muss sie
/// dann als sichtbar erkennen. Nur Android; liest nur, aendert ausser in der Gegenprobe nichts.
/// </summary>
public partial class Haupt
{
    /// <summary>Gegenprobe der Emulator-Probe: Systemleisten an (Fenstermodus), die Zeilen muessen "sichtbar=ja" melden.</summary>
    public const string LeistenGegenprobeSchalter = "--leisten-gegenprobe";

    // Android: WindowInsets.Type.statusBars() = 1 << 0, navigationBars() = 1 << 1 (feste Werte der Android-API ab 30)
    private const int LeisteStatus = 1;
    private const int LeisteNavigation = 2;

    /// <summary>Schalter aus der Befehlszeile oder, am Handy, aus dem Start-Zusatz <c>ee_args</c> (Godot 4.8 entfernt
    /// <c>command_line_params</c>, <see cref="GodotLernen.ProbeArgumente"/>).</summary>
    private static bool ProbeArg(string s) => Arg(s) || GodotLernen.ProbeArgumente.Lesen().Contains(s);

    private static bool LeistenGegenprobe => OS.GetName() == "Android" && ProbeArg(LeistenGegenprobeSchalter);

    /// <summary>Einmal je Stadt in <see cref="_Ready"/>: in der Gegenprobe die Leisten zeigen, dann Anlass "startbild".</summary>
    private void LeistenStart()
    {
        if (OS.GetName() != "Android")
        {
            return;
        }
        if (LeistenGegenprobe)
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            GD.Print("LEISTEN gegenprobe: Systemleisten an (Fenstermodus)");
        }
        LeistenPruefen("startbild");
    }

    /// <summary>Nach 500 ms (Android setzt die Leisten nicht im selben Bild) eine Zeile <c>LEISTEN</c> schreiben.</summary>
    private void LeistenPruefen(string anlass)
    {
        if (OS.GetName() != "Android" || !Engine.HasSingleton("AndroidRuntime"))
        {
            return;
        }
        var runde = StadtImProzess.Runden;
        var gegen = LeistenGegenprobe;
        GetTree().CreateTimer(0.5, processAlways: true).Timeout += () =>
        {
            var (nav, status, quelle) = LeistenLesen();
            GD.Print($"LEISTEN nach={anlass} sichtbar={nav} status={status}" + (gegen ? " gegenprobe=ja" : "") + $" runde={runde} pid={OS.GetProcessId()} {quelle}");
        };
    }

    /// <summary>
    /// Was Android gerade zeigt: Navigations- und Statusleiste je "ja", "nein" oder "?", dazu die Quelle der Einsaetze.
    /// Lauf 52309903602: ueber <c>getWindow().peekDecorView()</c> kam immer "?" (die DecorView ist eine versteckte Klasse von Android,
    /// Godots Bruecke findet ihre Methoden nicht). Darum zuerst die Sicht mit dem Fokus (Godots eigene, oeffentliche Zeichenflaeche),
    /// dann der Inhalt der Activity; jede Stufe, die fehlt, steht in der Zeile (fehlt=...).
    /// </summary>
    private static (string Navigation, string Status, string Quelle) LeistenLesen()
    {
        var aktivitaet = Engine.GetSingleton("AndroidRuntime").Call("getActivity").AsGodotObject();
        if (aktivitaet is null)
        {
            return ("?", "?", "fehlt=activity");
        }
        var fehlt = new List<string>();
        foreach (var (name, holen) in new (string, Func<GodotObject?>)[]
                 {
                     ("fokus", () => aktivitaet.Call("getCurrentFocus").AsGodotObject()),
                     ("inhalt", () => aktivitaet.Call("findViewById", 16908290).AsGodotObject()),   // android.R.id.content
                 })
        {
            var sicht = holen();
            var einsaetze = sicht?.Call("getRootWindowInsets").AsGodotObject();
            if (einsaetze is null)
            {
                fehlt.Add(name + (sicht is null ? "_sicht" : "_einsaetze"));
                continue;
            }
            // Lauf 52315585204: isVisible(int) kam ueber Godots Bruecke nicht als Wahrheitswert zurueck (immer "?"). Darum zaehlen die
            // Einsaetze der Systemleisten in Bildpunkten (seit Android 5 da): eine sichtbare Leiste belegt Rand (oben Status, unten oder
            // seitlich Navigation), eine ausgeblendete 0. Die rohen Werte und der Typ von isVisible stehen mit in der Zeile.
            static int Zahl(Variant v) => v.VariantType == Variant.Type.Int ? v.AsInt32() : -1;
            int oben = Zahl(einsaetze.Call("getSystemWindowInsetTop")), unten = Zahl(einsaetze.Call("getSystemWindowInsetBottom")),
                links = Zahl(einsaetze.Call("getSystemWindowInsetLeft")), rechts = Zahl(einsaetze.Call("getSystemWindowInsetRight"));
            var sichtbar = einsaetze.Call("isVisible", LeisteNavigation);
            var roh = $" einsatz={oben},{unten},{links},{rechts} isvisible={sichtbar.VariantType}";
            if (oben < 0 || unten < 0 || links < 0 || rechts < 0)
            {
                return ("?", "?", "quelle=" + name + roh);
            }
            return (unten > 0 || links > 0 || rechts > 0 ? "ja" : "nein", oben > 0 ? "ja" : "nein", "quelle=" + name + roh);
        }
        return ("?", "?", "fehlt=" + string.Join(",", fehlt));
    }
}
