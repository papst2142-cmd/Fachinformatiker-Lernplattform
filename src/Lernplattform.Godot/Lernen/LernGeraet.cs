using System.Globalization;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotLernen;

/// <summary>
/// A 1.68.2 (Weisungen EE-W49/EE-W49a, Ursache Meldung EE-34a): Ausrichtung, Systemleisten und sichere Flaeche je Bereich am Handy und
/// Tablet, 1:1 wie die Activity der alten App (<c>MainActivity.cs</c>, <c>Vollbild.Geraet</c>). Die Regeln stehen rein in C# in
/// <see cref="GeraetAnsicht"/>; hier nur das Anwenden am Geraet (Plugin <c>LernUpdate</c>: <c>ausrichtung</c>, <c>flaeche</c>; Godot:
/// <see cref="DisplayServer.WindowSetMode"/> blendet die Leisten aus oder ein, <see cref="DisplayServer.GetDisplaySafeArea"/> nennt die
/// Flaeche ohne Kamera-Aussparung) und der Waechter "kein Text und kein Knopf unter Kamera-Aussparung oder Systemleisten" (Zeile
/// <c>AUSSPARUNG ...</c>, ausgewertet von <c>werkzeuge/godot/handy_emulator.sh</c>).
/// <para>Godot bietet: Fenstermodus, Zeichnen bis an den Rand (<c>screen/edge_to_edge=true</c> im Export, seit A 1.69.1) und die
/// sichere Flaeche (<c>GetDisplaySafeArea</c> = ohne Leisten und Aussparung, Godot <c>GodotIO.getDisplaySafeArea</c>). A 1.69.1 (EE-39a F1,
/// EE-W62a): bis A 1.69.0 stand <c>edge_to_edge=false</c>, Godot polsterte den DecorView, und der Streifen neben der Aussparung zeigte
/// den weissen Fenstergrund. Jetzt zeichnet Godot bis an den Rand (Grund = Loeschfarbe = Hintergrund der App), und
/// <see cref="RandSetzen"/> haelt die Lernplattform allein aus der sicheren Flaeche (eine Stelle fuer alle Seiten). Godot bietet nicht: die Ausrichtung "Unspecified" der alten App
/// (Godots <c>ScreenSetOrientation</c> macht aus SENSOR "fullUser" und aus SENSOR_LANDSCAPE "userLandscape"); darum ruft das Plugin
/// <c>setRequestedOrientation</c> mit genau den Werten der alten App.</para>
/// Gegenproben (nur Probe): <c>--ausrichtung-gegenprobe</c> = Lernplattform fest quer wie bis A 1.68.1; <c>--aussparung-gegenprobe</c> =
/// Lernplattform im Vollbild ohne sicheren Rand wie bis A 1.68.1. Beide muss die Emulator-Probe als rot erkennen.
/// </summary>
internal static class LernGeraet
{
    public const string AusrichtungGegenprobe = "--ausrichtung-gegenprobe";
    public const string AussparungGegenprobe = "--aussparung-gegenprobe";
    /// <summary>A 1.68.3 (EE-W51 Fund 1): Gegenprobe Fenster deckend wie bis A 1.68.2 (Taskleiste hell).</summary>
    public const string LeistenAltGegenprobe = "--leisten-alt";

    /// <summary>Der Bereich, der gerade vorn ist.</summary>
    public static Bereich Aktuell { get; private set; } = Bereich.Lernen;

    private static Control? _wurzel;
    private static bool? _tablet;
    private static int _pruefung;
    private static Rect2I _sicher;
    private static int _bilder;
    private static bool _beobachtet;
    private static bool? _randNurGroesse;
    private static string _randZeile = "";

    private static bool Android => OS.GetName() == "Android";

    private static bool Arg(string s) => ProbeArgumente.Lesen().Contains(s) || OS.GetCmdlineArgs().Contains(s);

    private static GodotObject? Plugin => Engine.HasSingleton(Programm.HandyGeraet.PluginName) ? Engine.GetSingleton(Programm.HandyGeraet.PluginName) : null;

    /// <summary>Tablet nach der kleinsten Breite (einmal je Prozess; das Drehen aendert sie nicht).</summary>
    public static bool Tablet
    {
        get
        {
            if (_tablet is null)
            {
                var g = DisplayServer.ScreenGetSize();
                _tablet = GeraetAnsicht.IstTablet(g.X, g.Y, DisplayServer.ScreenGetDpi());
            }
            return _tablet.Value;
        }
    }

    /// <summary>
    /// Bereich wechseln: Ausrichtung und Leisten wie die alte App; in der Lernplattform den sicheren Rand setzen und danach pruefen.
    /// <paramref name="wurzel"/> = die Lernplattform (LernStart), null aus der Stadt.
    /// </summary>
    public static void Setzen(Bereich bereich, Control? wurzel)
    {
        Aktuell = bereich;
        if (wurzel is not null && _wurzel != wurzel)
        {
            _wurzel = wurzel;
            wurzel.GetViewport().SizeChanged += () => Callable.From(Nachfuehren).CallDeferred();
            if (!_beobachtet)
            {
                _beobachtet = true;
                wurzel.GetTree().ProcessFrame += Beobachten;
            }
        }
        if (!Android)
        {
            return;
        }
        var lernen = bereich == Bereich.Lernen;
        var ausrichtung = lernen && Arg(AusrichtungGegenprobe) ? GeraetAnsicht.SensorLandscape : GeraetAnsicht.Ausrichtung(bereich, Tablet);
        Plugin?.Call("ausrichtung", ausrichtung);
        // A 1.68.3 (EE-W51 Fund 1): in der Lernplattform durchscheinend wie die Activity der alten App (Taskleiste am Tablet schwarz,
        // Streifen neben der Aussparung wie alt), im Spiel deckend; Gegenprobe --leisten-alt = deckend wie bis A 1.68.2
        Plugin?.Call("durchscheinend", GeraetAnsicht.Durchscheinend(bereich) && !Arg(LeistenAltGegenprobe));
        var aus = GeraetAnsicht.LeistenAus(bereich, LernVollbild.Dauerhaft) || (lernen && Arg(AussparungGegenprobe));
        DisplayServer.WindowSetMode(aus ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
        var g = DisplayServer.ScreenGetSize();
        GD.Print("GERAET bereich=" + (lernen ? "lernen" : "spiel") + " tablet=" + (Tablet ? "ja" : "nein")
            + " kleinste_dp=" + GeraetAnsicht.KleinsteDp(g.X, g.Y, DisplayServer.ScreenGetDpi()).ToString("0", CultureInfo.InvariantCulture)
            + " ausrichtung=" + ausrichtung + " leisten=" + (aus ? "aus" : "an") + (Plugin is null ? " plugin=fehlt" : "")
            + (Arg(AusrichtungGegenprobe) ? " gegenprobe=ausrichtung" : "") + (Arg(AussparungGegenprobe) ? " gegenprobe=aussparung" : ""));
        Nachfuehren();
    }

    /// <summary>
    /// A 1.69.1 (Fund Lauf 53192966531, S24 gedreht: Seite 54 Bildpunkte unter der Navigationsleiste): seit <c>edge_to_edge=true</c>
    /// (F1) polstert Godot den DecorView nicht mehr bei jeder Aenderung der Einsaetze (Godot.kt <c>enableEdgeToEdge(true)</c>: der
    /// Einsatz-Lauscher setzt nur noch die Tastaturhoehe). Android meldet die Leisten nach dem Drehen erst nach der neuen Fenstergroesse,
    /// darum reichte <c>SizeChanged</c> allein nicht. Hier folgt der Rand der sicheren Flaeche selbst: alle 10 Bilder (nur Android, nur
    /// Lernplattform) ein Blick auf <see cref="DisplayServer.GetDisplaySafeArea"/>, bei Aenderung <see cref="Nachfuehren"/>.
    /// Gegenprobe (nur Probe) <c>--rand-nur-groesse</c>: Rand nur bei neuer Fenstergroesse wie bis 15b2932.
    /// </summary>
    private static void Beobachten()
    {
        if (!Android || Aktuell != Bereich.Lernen || ++_bilder % 10 != 0 || _wurzel is null || !GodotObject.IsInstanceValid(_wurzel)
            || (_randNurGroesse ??= Arg(RandNurGroesseGegenprobe)))
        {
            return;
        }
        if (DisplayServer.GetDisplaySafeArea() != _sicher)
        {
            Nachfuehren();
        }
    }

    public const string RandNurGroesseGegenprobe = "--rand-nur-groesse";

    /// <summary>Nach Drehen, Leisten-Wechsel oder neuem Fenster: Rand neu setzen, dann (verzoegert) pruefen.</summary>
    private static void Nachfuehren()
    {
        if (_wurzel is not { } w || !GodotObject.IsInstanceValid(w))
        {
            return;
        }
        RandSetzen(w);
        if (!Android || !w.IsInsideTree())
        {
            return;
        }
        // Android setzt Drehung und Leisten nicht im selben Bild; nur die letzte Anforderung prueft (wie LeistenPruefen der Stadt)
        var nr = ++_pruefung;
        w.GetTree().CreateTimer(1.5, processAlways: true).Timeout += () =>
        {
            if (nr == _pruefung && GodotObject.IsInstanceValid(w))
            {
                RandSetzen(w);
                // die Container ordnen ihre Kinder erst im naechsten Bild neu: erst danach pruefen (sonst misst der Waechter die alte Lage)
                PruefenNachBild(w, nr);
            }
        };
    }

    private static async void PruefenNachBild(Control w, int nr)
    {
        var baum = w.GetTree();
        await w.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
        await w.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
        if (nr == _pruefung && GodotObject.IsInstanceValid(w) && w.IsInsideTree())
        {
            Pruefen(w, "nachgefuehrt");
        }
    }

    /// <summary>Sicherer Rand der Lernplattform (nur Lernen; im Spiel 0, damit Stadt und Arkade bis an den Rand reichen).</summary>
    private static void RandSetzen(Control w)
    {
        var (l, o, r, u) = (0.0, 0.0, 0.0, 0.0);
        if (Android && !Arg(AussparungGegenprobe))
        {
            var fenster = DisplayServer.WindowGetSize();
            var s = DisplayServer.GetDisplaySafeArea();
            _sicher = s;
            (l, o, r, u) = GeraetAnsicht.Raender(Aktuell, new Flaeche(0, 0, fenster.X, fenster.Y), new Flaeche(s.Position.X, s.Position.Y, s.Size.X, s.Size.Y));
            // A 1.69.1 (Lauf 53198656082, S24 quer: Seite 14 statt 68 Bildpunkte ueber dem Fensterende, Navigationsleiste 68): jede neue
            // Lage als Zeile, damit die Probe Fenster, sichere Flaeche und Rand vergleichen kann (nur bei Aenderung, nur Android)
            var text = "RAND fenster=" + fenster.X + "x" + fenster.Y + " sicher=" + s.Position.X + "," + s.Position.Y + "," + s.Size.X + "," + s.Size.Y
                + " rand=" + l + "," + o + "," + r + "," + u + " bereich=" + (Aktuell == Bereich.Lernen ? "lernen" : "spiel");
            if (text != _randZeile)
            {
                _randZeile = text;
                GD.Print(text);
            }
        }
        var k = Math.Max(0.01f, w.GetWindow().ContentScaleFactor);
        w.OffsetLeft = (float)(l / k);
        w.OffsetTop = (float)(o / k);
        w.OffsetRight = -(float)(r / k);
        w.OffsetBottom = -(float)(u / k);
    }

    /// <summary>
    /// A 1.68.3 (EE-W50a Fund 2): Lage des Godot-Fensters auf dem Bildschirm in Bildpunkten (Feld <c>ansicht</c> des Plugins). Am Handy
    /// liegt das Fenster unter der Statusleiste (S24: y = 136), <c>DisplayServer.WindowGetPosition</c> meldet auf Android immer 0 0;
    /// ohne diese Lage tippte die Emulator-Probe (Lauf 52633285943) in die Statusleiste statt auf die Lupe. Ohne Plugin 0 0.
    /// </summary>
    public static (int X, int Y) FensterLage()
    {
        if (!Android || Plugin is not { } plugin)
        {
            return (0, 0);
        }
        var w = GeraetAnsicht.Lesen(plugin.Call("flaeche").AsString());
        var a = GeraetAnsicht.Rechtecke(w.GetValueOrDefault("ansicht")).FirstOrDefault();
        return ((int)Math.Round(a.X), (int)Math.Round(a.Y));
    }

    /// <summary>
    /// Waechter (EE-W49a Punkt 4): alle sichtbaren Teile der Lernplattform (auf ihre sichtbare Flaeche beschnitten) gegen Kamera-Aussparung
    /// und sichtbare Systemleisten. Zeile <c>AUSSPARUNG anlass=... schnitt=&lt;n&gt; geprueft=&lt;m&gt; hoch=ja|nein ...</c>.
    /// A 1.69.1 (EE-39a Plan 1, EE-W62a): derselbe Waechter auch fuer Stadt und Arkade (<paramref name="spiel"/> = true: die Bedienelemente
    /// der Stadt bzw. die Tafeln des Arkade-Spiels); bis A 1.69.0 pruefte er nur die Lernplattform. Die Zeile nennt dann <c>bereich=spiel</c>.
    /// </summary>
    public static void Pruefen(Control wurzel, string anlass, bool spiel = false)
    {
        if (!Android || (!spiel && Aktuell != Bereich.Lernen) || Plugin is not { } plugin || !GodotObject.IsInstanceValid(wurzel) || !wurzel.IsInsideTree())
        {
            return;
        }
        var zeile = plugin.Call("flaeche").AsString();
        var w = GeraetAnsicht.Lesen(zeile);
        var bild = GeraetAnsicht.Rechtecke(w.GetValueOrDefault("bildschirm")).FirstOrDefault();
        var ansicht = GeraetAnsicht.Rechtecke(w.GetValueOrDefault("ansicht")).FirstOrDefault();
        var leisten = GeraetAnsicht.Rechtecke(w.GetValueOrDefault("leisten")).FirstOrDefault();
        var sperr = GeraetAnsicht.Sperrflaechen(bild, GeraetAnsicht.Rechtecke(w.GetValueOrDefault("aussparung")),
            leisten.X, leisten.Y, leisten.B, leisten.H);
        var k = wurzel.GetWindow().ContentScaleFactor;
        var fenster = wurzel.GetViewport().GetVisibleRect();
        var teile = new List<(string, Flaeche)>();
        Sammeln(wurzel, fenster, teile, ansicht, k);
        var funde = GeraetAnsicht.Schnitte(teile, sperr, new Flaeche(ansicht.X, ansicht.Y, fenster.Size.X * k, fenster.Size.Y * k));
        GD.Print("AUSSPARUNG anlass=" + anlass + (spiel ? " bereich=spiel" : "") + " schnitt=" + funde.Count + " geprueft=" + teile.Count
            + " hoch=" + (bild.H > bild.B ? "ja" : "nein") + " tablet=" + (Tablet ? "ja" : "nein") + " sperr=" + string.Join(";", sperr)
            + " " + zeile + " sicher_godot=" + SicherText() + " " + _randZeile.Replace("RAND ", "").Replace("fenster=", "rand_fenster=").Replace("sicher=", "rand_sicher=").Replace("rand=", "rand_werte=").Replace("bereich=", "rand_bereich=") + string.Concat(funde.Take(5).Select(f => " fund=" + f.Name + "@" + f.Teil)));
    }

    private static string SicherText()
    {
        var s = DisplayServer.GetDisplaySafeArea();
        return s.Position.X + "," + s.Position.Y + "," + s.Size.X + "," + s.Size.Y;
    }

    /// <summary>Sichtbare Teile in Bildpunkten des Bildschirms, beschnitten auf Eltern mit ClipContents und das Fenster.</summary>
    private static void Sammeln(Control c, Rect2 sichtbar, List<(string, Flaeche)> teile, Flaeche ansicht, float k)
    {
        if (!c.IsVisibleInTree())
        {
            return;
        }
        var r = c.GetGlobalRect().Intersection(sichtbar);
        if (r.Size.X <= 0.5f || r.Size.Y <= 0.5f)
        {
            if (c.ClipContents)
            {
                return;
            }
        }
        else
        {
            var name = c.GetType().Name + (c is Label l ? ":" + Kurz(l.Text) : c is Button b ? ":" + Kurz(b.Text) : "");
            teile.Add((name, new Flaeche(ansicht.X + r.Position.X * k, ansicht.Y + r.Position.Y * k, r.Size.X * k, r.Size.Y * k)));
        }
        var innen = c.ClipContents ? r : sichtbar;
        foreach (var kind in c.GetChildren())
        {
            if (kind is Control k2)
            {
                Sammeln(k2, innen, teile, ansicht, k);
            }
        }
    }

    private static string Kurz(string s) => new string(s.Where(ch => !char.IsWhiteSpace(ch)).Take(16).ToArray());
}
