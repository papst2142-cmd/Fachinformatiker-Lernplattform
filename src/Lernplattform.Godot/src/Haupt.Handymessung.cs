using System.Diagnostics;
using System.Globalization;
using System.Text;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.67.10 (Weisung GU-45bv Punkt 9): Messung "Spiel-Handy auf und zu" im echten Godot-Prozess, Teil des Spieltests:
/// <c>--spieltest &lt;ordner&gt; --handymessung [runden]</c>. Nach Teil 1 des Spieltests oeffnet sie das Handy je Runde in jedem Reiter
/// und schliesst es wieder; gemessen wird je Schritt die Zeit des Aufrufs (Bauen bzw. Schliessen) und in den 4 Bildern danach der
/// laengste Bildabstand, die Rechenzeit des Spiels und die CPU-Zeit des Zeichnens (wie der Bericht). Zum Vergleich je Runde die
/// Mitte der ruhigen Bilder dazwischen. Ausgabe je Messung eine Zeile <c>HANDYMESSUNG auf|zu ...</c>, am Ende
/// <c>HANDYMESSUNG ENDE</c> mit Mitte, 95 % und Hoechstwert ueber ALLE Messungen. Misst nur, prueft keine Grenze.
/// </summary>
public partial class Haupt
{
    private bool _testHandyMessung;
    private int _hmBild, _hmRunde, _hmReiter, _hmWarte, _hmNach = -1;
    private string _hmArt = "", _hmReiterName = "", _hmTeile = "";
    private double _hmAufrufMs, _hmMaxAbstand, _hmMaxCpu, _hmMaxProzess;
    private ulong _hmVorher;
    private long _hmShaderVorher;
    private double _hmKnotenVorher;
    private readonly List<double> _hmRuhig = [];
    private readonly Dictionary<string, List<(double Aufruf, double Abstand, double Cpu, double Prozess)>> _hmWerte = new(StringComparer.Ordinal);
    private readonly StringBuilder _hmZeilen = new();

    private static bool HandymessungAn => AlleArgs().Contains("--handymessung");

    private static int HandymessungRunden()
    {
        var a = AlleArgs();
        var i = Array.IndexOf(a, "--handymessung");
        return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n > 0 ? n : 8;
    }

    private void HandymessungSchritt()
    {
        _hmBild++;
        var jetzt = Time.GetTicksUsec();
        var abstand = _hmVorher > 0 ? (jetzt - _hmVorher) / 1000.0 : 0;
        _hmVorher = jetzt;
        var cpu = RenderingServer.ViewportGetMeasuredRenderTimeCpu(GetViewport().GetViewportRid());
        var prozess = Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000;
        if (_hmBild < 120 || _kern?.Spiel is null || _hudWurzel is null)
        {
            if (_hmBild > 3000) { SpieltestEnde("FEHLER Handy-Messung: kein Spiel nach 3000 Bildern"); }
            return;
        }
        if (_dialogEbene is { } d && GodotObject.IsInstanceValid(d))
        {
            d.QueueFree();
            _dialogEbene = null;
            return;
        }
        if (_hmNach >= 0)
        {
            // die 4 Bilder nach dem Schritt: laengster Abstand, CPU Zeichnen und Rechenzeit
            _hmMaxAbstand = Math.Max(_hmMaxAbstand, abstand);
            _hmMaxCpu = Math.Max(_hmMaxCpu, cpu);
            _hmMaxProzess = Math.Max(_hmMaxProzess, prozess);
            if (++_hmNach < 4)
            {
                return;
            }
            _hmNach = -1;
            if (!_hmWerte.TryGetValue(_hmArt, out var liste)) { _hmWerte[_hmArt] = liste = []; }
            liste.Add((_hmAufrufMs, _hmMaxAbstand, _hmMaxCpu, _hmMaxProzess));
            var shader = Lernplattform.GodotEngine.Monitore.Uebersetzungen() - _hmShaderVorher;
            var knoten = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount) - _hmKnotenVorher;
            var zeile = string.Create(CultureInfo.InvariantCulture,
                $"HANDYMESSUNG {_hmArt} runde {_hmRunde} {_hmReiterName}: Aufruf {_hmAufrufMs:0.0} ms, danach laengstes Bild {_hmMaxAbstand:0.0} ms, CPU Zeichnen {_hmMaxCpu:0.0} ms, Rechenzeit {_hmMaxProzess:0.0} ms, Shader-Uebersetzungen {shader}, Knoten {knoten:+0;-0;0}{_hmTeile}");
            GD.Print(zeile);
            _hmZeilen.Append(zeile).Append('\n');
            _hmWarte = 30;
            return;
        }
        if (_hmWarte > 0)
        {
            _hmWarte--;
            if (_hmWarte < 20 && abstand > 0) { _hmRuhig.Add(abstand); }
            return;
        }
        var reiter = ReiterListe();
        if (_hmRunde >= HandymessungRunden())
        {
            HandymessungEnde();
            return;
        }
        _hmShaderVorher = Lernplattform.GodotEngine.Monitore.Uebersetzungen();
        _hmKnotenVorher = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount);
        _hmReiterName = reiter[_hmReiter % reiter.Count].ToString();
        var uhr = Stopwatch.StartNew();
        if (!HudHandyOffen)
        {
            HudHandyZeigen(reiter[_hmReiter % reiter.Count]);
            _hmArt = "auf";
            _hmTeile = _hudHandySeite.TryGetValue(_hudReiter, out var seite)
                ? string.Create(CultureInfo.InvariantCulture, $", Teile neu gebaut {seite.ZuletztGebaut}, behalten {seite.ZuletztBehalten}") : "";
        }
        else
        {
            HudHandyZu();
            _hmArt = "zu";
            _hmTeile = "";
            if (++_hmReiter >= reiter.Count) { _hmReiter = 0; _hmRunde++; }
        }
        _hmAufrufMs = uhr.Elapsed.TotalMilliseconds;
        (_hmMaxAbstand, _hmMaxCpu, _hmMaxProzess, _hmNach) = (0, 0, 0, 0);
    }

    private void HandymessungEnde()
    {
        static string Werte(IEnumerable<double> w)
        {
            var s = w.Order().ToArray();
            return s.Length == 0 ? "keine" : string.Create(CultureInfo.InvariantCulture,
                $"Mitte {s[s.Length / 2]:0.0}, 95 % {s[(int)Math.Ceiling(s.Length * 0.95) - 1]:0.0}, hoechstens {s[^1]:0.0} ({s.Length} Messungen)");
        }
        var text = new StringBuilder("HANDYMESSUNG ENDE ruhige Bilder: " + Werte(_hmRuhig));
        foreach (var (art, w) in _hmWerte.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            text.Append(" | ").Append(art).Append(": Aufruf ").Append(Werte(w.Select(x => x.Aufruf)))
                .Append("; laengstes Bild ").Append(Werte(w.Select(x => x.Abstand)))
                .Append("; CPU Zeichnen ").Append(Werte(w.Select(x => x.Cpu)))
                .Append("; Rechenzeit ").Append(Werte(w.Select(x => x.Prozess)));
        }
        GD.Print(text.ToString());
        SpieltestEnde("OK " + _testErster + " | Handy-Messung " + _hmWerte.Sum(x => x.Value.Count) + " Messungen");
    }
}
