using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Godot;
using Lernplattform.GodotSpiel;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// Weisung GU-45n (Emulator-Probe Android, nur mit den Schaltern, sonst ohne Wirkung):
/// <c>--fingerprobe</c>: eine Aenderung mit echten Fingern. Das Fenster nennt im Protokoll nacheinander, wohin getippt werden soll
/// („STADTBAU_GODOT finger &lt;n&gt; &lt;x&gt; &lt;y&gt; was=…“): Knopf „Baum“, eine freie Stelle auf dem Boden (bei rot die naechste, hoechstens 9),
/// Knopf „Speichern“ (auf dem kleinen Schirm vorher der Knopf, der die Leiste aufklappt), danach „zurueck“ (Zurueck-Taste). Getippt wird von aussen (<c>adb shell input tap</c>, ansicht_emulator.sh);
/// das Fenster sieht nur seine eigenen Knoepfe und das Projekt an, es setzt nichts selbst.
/// <c>--rechenprobe</c>: wenn die Stadt steht, Laufzeit und Rechner nennen, eine feste Rechnung messen und dieselbe Stadt noch einmal ohne
/// Vorrat rechnen (warm). So laesst sich derselbe Bau auf dem PC und im Emulator vergleichen.
/// </summary>
public partial class Ansicht
{
    private static readonly bool FingerprobeAn = AlleArgs().Contains("--fingerprobe");

    /// <summary>Emulator-Probe B2: Zeile fuer die App (finger.txt im Austausch-Ordner; GD.Print liest sie nicht).</summary>
    private static void FingerMelden(string zeile)
    {
        GD.Print("STADTBAU_GODOT finger_" + zeile.Replace(" ", "=", StringComparison.Ordinal));
        if (Wert(GodotAnsicht.AustauschSchalter) is { } ordner)
        {
            File.AppendAllLines(Path.Combine(ordner, "finger.txt"), [zeile]);
        }
    }

    /// <summary>Baeume im Projekt (Emulator-Probe B2).</summary>
    private static int Baeume(Projekt p) => AussenBearbeitung.Alle(p.AussenStand).Count(z => z.Stelle.Art == AussenArt.Baum);

    private int _fingerSchritt;
    private int _fingerNummer;
    private int _fingerVersuch;
    private int _fingerVorher;
    private bool _fingerGespeichert;
    private (string Text, LeistenKlappen.Teil Teil)? _fingerDanach;
    private ulong _fingerSeit;
    private Task? _rechenprobe;
    private bool _rechenprobeFertig = !AlleArgs().Contains("--rechenprobe");

    private void FingerprobeSchritt()
    {
        if (!FingerprobeAn || _fingerSchritt > 4 || _d is null || _k is null || _projekt is not { } p)
        {
            return;
        }
        var jetzt = Time.GetTicksMsec();
        if (_fingerSchritt == 0)
        {
            // drei Sekunden Ruhe nach dem Aufbau, dann der erste Tipp
            _fingerSeit = _fingerSeit == 0 ? jetzt : _fingerSeit;
            if (jetzt - _fingerSeit < 3000)
            {
                return;
            }
            GD.Print("STADTBAU_GODOT stadt_steht ms=" + jetzt.ToString(CultureInfo.InvariantCulture));
            _fingerVorher = p.SchritteZurueck;
            _speichern.Pressed += () => _fingerGespeichert = true;
            FingerMitschreiben();
            KnopfZeigen(Texte.Baum, LeistenKlappen.Teil.Links);
            _fingerSchritt = 1;
            return;
        }
        // die Leiste ist aufgeklappt: jetzt der Knopf darin
        if (_fingerDanach is { } danach && _klappen.Offen == danach.Teil)
        {
            _fingerDanach = null;
            KnopfZeigen(danach.Text, danach.Teil);
            return;
        }
        if (_fingerSchritt == 1 && _ablauf.SetzenArt == AussenArt.Baum)
        {
            BodenZeigen();
            _fingerSchritt = 2;
            return;
        }
        if (_fingerSchritt == 2)
        {
            if (p.SchritteZurueck > _fingerVorher)
            {
                GD.Print("STADTBAU_GODOT finger_gesetzt schritte=" + (p.SchritteZurueck - _fingerVorher) + " versuch=" + (_fingerVersuch + 1));
                KnopfZeigen(Texte.Speichern, LeistenKlappen.Teil.Menue);
                _fingerSchritt = 3;
            }
            else if (jetzt - _fingerSeit > 8000 && _fingerVersuch < 8)
            {
                // die Stelle war rot (oder der Tipp kam nicht an): daneben noch einmal
                GD.Print("STADTBAU_GODOT finger_versuch " + _fingerNummer + " nichts gesetzt, art=" + _ablauf.SetzenArt + " passt=" + (_drei.Passt?.ToString() ?? "offen")
                    + " text=" + (_drei.SchattenText ?? "keiner"));
                _fingerVersuch++;
                BodenZeigen();
            }
            return;
        }
        // „Speichern“ gedrueckt und der Neubau nach dem Setzen gezeichnet: zurueck ins Werkzeug
        if (_fingerSchritt == 3 && _fingerGespeichert && !p.Ungespeichert && _neubau is null && !_neubauNoetig)
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"STADTBAU_GODOT finger_gespeichert neubau_ms={_neubauMs:0} {p.Datei}: {GodotAnsicht.DateiKurz(p.Datei, p.Daten, _ordner)}"));
            GD.Print("STADTBAU_GODOT finger " + (++_fingerNummer) + " 0 0 was=zurueck");
            _fingerSchritt = 5;
        }
    }

    /// <summary>Lauf 1712: nach dem ersten Knopf kam kein Tipp mehr an, das Protokoll sagte nicht warum. Darum steht jeder Finger, den das
    /// Fenster bekommt, und jeder Wechsel nach vorn oder hinten im Protokoll (nur mit <c>--fingerprobe</c>).</summary>
    private void FingerMitschreiben()
    {
        var w = GetWindow();
        w.WindowInput += e =>
        {
            if (e is InputEventScreenTouch t)
            {
                GD.Print(string.Create(CultureInfo.InvariantCulture,
                    $"STADTBAU_GODOT finger_kam {(t.Canceled ? "abgebrochen" : t.Pressed ? "unten" : "oben")} {t.Position.X:0} {t.Position.Y:0}"));
            }
        };
        w.FocusExited += () => GD.Print("STADTBAU_GODOT finger_fenster hinten");
        w.FocusEntered += () => GD.Print("STADTBAU_GODOT finger_fenster vorn");
        GD.Print("STADTBAU_GODOT finger_fenster groesse=" + GetViewport().GetVisibleRect().Size);
    }

    private void BodenZeigen()
    {
        var groesse = GetViewport().GetVisibleRect().Size;
        FingerZeile(new Vector2((groesse.X / 2) + (((_fingerVersuch % 3) - 1) * 60), (groesse.Y / 2) + (((_fingerVersuch / 3) - 1) * 60)), "boden");
    }

    private void KnopfZeigen(string text, LeistenKlappen.Teil teil)
    {
        if (_klappen.Klein && _klappen.Offen != teil)
        {
            _fingerDanach = (text, teil);
            var klappe = teil == LeistenKlappen.Teil.Links ? _klappLinks : _klappMenue;
            FingerZeile(klappe.GetGlobalRect().GetCenter(), "knopf " + klappe.Text);
            return;
        }
        if (KnopfMit(_oberflaeche, text) is not { } k)
        {
            GD.PrintErr("STADTBAU_GODOT_FEHLER Fingerprobe: Knopf fehlt: " + text);
            _fingerSchritt = 5;
            return;
        }
        for (var c = k.GetParent(); c is not null; c = c.GetParent())
        {
            (c as ScrollContainer)?.EnsureControlVisible(k);
        }
        // erst nach dem naechsten Bild liegt der gerollte Knopf an seiner Stelle
        GetTree().CreateTimer(0.5).Timeout += () => FingerZeile(k.GetGlobalRect().GetCenter(), "knopf " + text);
    }

    private static Button? KnopfMit(Node n, string text)
    {
        if (n is Button { Disabled: false } b && b.IsVisibleInTree() && b.Text == text)
        {
            return b;
        }
        return n.GetChildren().Select(k => KnopfMit(k, text)).FirstOrDefault(k => k is not null);
    }

    private void FingerZeile(Vector2 p, string was)
    {
        _fingerSeit = Time.GetTicksMsec();
        var b = GetViewport().GetScreenTransform() * p;
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"STADTBAU_GODOT finger {++_fingerNummer} {b.X:0} {b.Y:0} was={was}"));
    }

    /// <summary>true = die Rechenprobe ist fertig (oder nicht verlangt).</summary>
    private bool RechenprobeFertig()
    {
        if (_rechenprobeFertig)
        {
            return true;
        }
        var fassung = GodotAnsicht.Fassung(Quelle.Lesen, _fassung ?? 0);
        var (fest, jahreszeit) = (Fest(), Jahreszeit());
        _rechenprobe ??= Task.Run(() =>
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture,
                $"STADTBAU_GODOT rechner laufzeit={RuntimeInformation.FrameworkDescription} mono={Type.GetType("Mono.RuntimeStructs") is not null} architektur={RuntimeInformation.ProcessArchitecture} kerne={System.Environment.ProcessorCount}"));
            for (var r = 1; r <= 3; r++)
            {
                var uhr = Stopwatch.StartNew();
                var s = 0.0;
                for (var i = 1; i <= 50_000_000; i++)
                {
                    s += 1.0 / i;
                }
                var zahlenMs = uhr.ElapsedMilliseconds;
                uhr.Restart();
                var w = new Dictionary<(int, int), List<int>>();
                for (var i = 0; i < 1_000_000; i++)
                {
                    var k = (i % 997, i % 1009);
                    if (!w.TryGetValue(k, out var l))
                    {
                        w[k] = l = [];
                    }
                    l.Add(i);
                }
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"STADTBAU_GODOT feste_rechnung {r}: Zahlen {zahlenMs} ms, Listen {uhr.ElapsedMilliseconds} ms ({s:0.000} {w.Count})"));
            }
            for (var r = 1; r <= 2; r++)
            {
                StadtRechnen.Rechnen(Quelle.Lesen, GD.Print, true, true, fest, jahreszeit, fassung, null, alleOrte: true, grafikDazu: GrafikDazu(fassung));
                GD.Print("STADTBAU_GODOT stadt_nochmal " + r);
            }
        });
        if (!_rechenprobe.IsCompleted)
        {
            return false;
        }
        if (_rechenprobe.Exception is { } f)
        {
            GD.PrintErr("STADTBAU_GODOT_FEHLER Rechenprobe: " + f.GetBaseException());
        }
        return _rechenprobeFertig = true;
    }
}
