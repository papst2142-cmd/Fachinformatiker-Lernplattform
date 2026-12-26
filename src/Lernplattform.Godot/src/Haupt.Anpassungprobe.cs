using System.Globalization;
using System.Text.RegularExpressions;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.67.10 (Weisung GU-45bv Punkt 1): Probe im echten Godot-Prozess, dass jede Umschaltung der Lastanpassung im Bericht des Spiels
/// steht: <c>--spieltest &lt;ordner&gt; --anpassungprobe [--anpassungprobe-ohne-bericht]</c>. Nach Teil 1 des Spieltests laeuft die
/// Anpassung (sonst nur im Spiel aus der App) 20 s lang unter echter Last (ohne Grafikkarte ist jedes Bild zu spaet); danach muss
/// der Bericht (<see cref="GodotBildLog"/>) jede Umschaltung als Ereignis "Anpassung: ..." tragen, die Zeile "Wechsel n" muss
/// genau so viele nennen, und die Zeile "Einstellungen im Spiel" muss die Werte zeigen, die Godot gerade nutzt. Ergebnis
/// <c>ANPASSUNGPROBE OK ...</c> oder <c>ANPASSUNGPROBE FEHLER ...</c>. Gegenprobe <c>--anpassungprobe-ohne-bericht</c> (ohne die
/// Meldung je Umschaltung, Stand bis A 1.67.9) muss FEHLER sein.
/// </summary>
public partial class Haupt
{
    private bool _testAnpassung;
    private double _apAb = -1;

    private static bool AnpassungprobeAn => AlleArgs().Contains("--anpassungprobe");

    private void AnpassungprobeSchritt()
    {
        if (!_anpassungGeprueft || _kern?.Spiel is null)
        {
            return;
        }
        var jetzt = _uhr.Elapsed.TotalSeconds;
        if (_apAb < 0)
        {
            _apAb = jetzt;
            // nur fuer die Probe: Anpassung an wie im Spiel aus der App (sonst aus, weil ohne App gestartet)
            _anpassung.An = true;
            _anpassungAusGrund = SpielGrafikZeile.AusGrund.Keiner;
            if (AlleArgs().Contains("--anpassungprobe-ohne-bericht"))
            {
                _anpassung.BeiWechsel = null;
            }
            return;
        }
        if (jetzt - _apAb < 20)
        {
            return;
        }
        _bildLog.Einstellungen = AnpassungBerichtZeile();
        _bildLog.Anpassung = _anpassung.Text();
        var text = _bildLog.Text();
        var ereignisse = Regex.Matches(text, @"Anpassung: (Last|Wärme)[^;|\n]*").Count;
        var wechsel = Regex.Match(_bildLog.Anpassung, @"; Wechsel (\d+)") is { Success: true } w ? int.Parse(w.Groups[1].Value, CultureInfo.InvariantCulture) : -1;
        var erwartet = SpielGrafikZeile.Zeile(_uebergabe?.Stufe, GetViewport().Scaling3DScale, Engine.MaxFps, _anpassungOption, true,
            SpielGrafikZeile.AusGrund.Keiner);
        var fehler = new List<string>();
        if (wechsel < 1)
        {
            fehler.Add("keine Umschaltung unter Last (Wechsel " + wechsel + ")");
        }
        if (ereignisse != wechsel)
        {
            fehler.Add($"{ereignisse} Ereignisse 'Anpassung:' im Bericht, aber Wechsel {wechsel}");
        }
        if (!text.Contains(erwartet, StringComparison.Ordinal))
        {
            fehler.Add("Zeile Einstellungen fehlt oder zeigt andere Werte als Godot (" + erwartet + ")");
        }
        var zeile = string.Create(CultureInfo.InvariantCulture,
            $"Wechsel {wechsel}, Ereignisse {ereignisse}, Godot jetzt Aufloesung {GetViewport().Scaling3DScale * 100:0} %, Bilder hoechstens {Engine.MaxFps} | {_bildLog.Anpassung}");
        GD.Print("ANPASSUNGPROBE " + (fehler.Count == 0 ? "OK " : "FEHLER " + string.Join("; ", fehler) + " | ") + zeile);
        SpieltestEnde((fehler.Count == 0 ? "OK " : "FEHLER ") + _testErster + " | Anpassung " + zeile);
    }
}
