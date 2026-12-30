using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur zum Pruefen (Nico 28.12.: weiterspielen, wo man war): <c>--wacht-standprobe datei</c>, dreimal nacheinander gestartet. Erster Start: losspielen, durch
/// zwei Tueren, verlassen. Zweiter Start: weiterspielen, dann fallen und das Fenster schliessen lassen. Dritter Start: derselbe Dungeon von vorn, dann einen
/// anderen waehlen. Gedrueckt wird nur mit echten Tasten; was der eine Start gesehen hat, steht fuer den naechsten in <c>datei.soll</c>.
/// </summary>
public sealed partial class WachtSpiel
{
    private string Lage() => FormattableString.Invariant($"{_startzahl};{_dungeon.Abschnitt};{_dungeon.Nummer};{_raumNr};{_eingang};{string.Join(',', _besucht.Order())};{string.Join(',', _geraeumt.Order())};{_welt.Leben};{_welt.Seelenvorrat};{_welt.Besiegt};{_besitz.Asche};{_besitz.Getragen.Count}");

    private async Task Waehle(string text)
    {
        var k = Tafelknoepfe().FirstOrDefault(b => b.Text == text);
        Belegt($"Knopf „{text}“ ist da", k is not null);
        if (k is null) { return; }
        k.GrabFocus();
        await Bilderlang(2);
        await Taste(Key.Enter);
        await Bilderlang(6);
    }

    private async void Standprobe(string datei)
    {
        _probeAus = new StreamWriter(datei) { AutoFlush = true };
        await Bilderlang(5);
        var (soll, start) = (datei + ".soll", _stand.Anfaenge.Count == 0 ? 1 : _stand.Anfaenge.ContainsKey("1_02") ? 3 : 2);
        await Waehle(T("weiter"));
        switch (start)
        {
            case 1:
                Belegt("erster Start: gleich die Starttafel", Steht(T("steuerung")) || Tafelknoepfe() is [{ } los] && los.Text == T("los"));
                await Waehle(T("los"));
                for (var i = 0; i < 2; i++) { Wechseln(_dungeon.Raeume[_raumNr].Tueren.FindIndex(t => t.Ziel >= 0 && !_besucht.Contains(t.Ziel))); await Bilderlang(3); }
                _besitz.AscheDazu(321);
                _besitz.Aufnehmen(new WachtFund(WachtPlatz.Kopf, 2, 5, WachtGewicht.Leicht));
                _besitz.Anlegen(0);
                await Taste(Key.Escape);
                await Bilderlang(3);
                File.WriteAllText(soll, Lage());
                _stattEnde = ProbeFertig;
                await Waehle(T("verlassen"));
                break;
            case 2:
                Belegt("zweiter Start: Weiterspielen steht da", Tafelknoepfe().Any(b => b.Text == T("weiterspielen")));
                await Waehle(T("weiterspielen"));
                Belegt($"derselbe Stand: {Lage()}", File.ReadAllText(soll) == Lage());
                await Waehle(T("los"));
                // in den zweiten Dungeon und dort fallen
                _welt.HeldAuffuellen();
                RaumBetreten(_dungeon.Hauptweg[^1], 0);
                Wechseln(_dungeon.Raeume[_raumNr].Tueren.Count);
                await Bilderlang(3);
                await Waehle(T("weiter"));
                File.WriteAllText(soll, Lage());
                _besitz.AscheDazu(50);
                Wechseln(_dungeon.Raeume[_raumNr].Tueren.FindIndex(t => t.Ziel >= 0));
                _welt.SchadenFuerProbe = 100000;
                for (var i = 0; i < 900 && !_tafel.Visible; i++) { await Bilderlang(1); }
                Belegt("gefallen: den Dungeon noch einmal steht da", Tafelknoepfe().Any(b => b.Text.Contains("2", StringComparison.Ordinal)));
                await _ton.Verstummen();
                ProbeFertig();
                break;
            default:
                await Waehle(T("weiterspielen"));
                Belegt($"nach dem Fallen derselbe Dungeon wie beim Betreten: {Lage()}", File.ReadAllText(soll) == Lage());
                await Waehle(T("los"));
                await Taste(Key.Escape);
                await Waehle(T("waehlen"));
                Belegt("genau die zwei erreichten Dungeons sind waehlbar", Tafelknoepfe().Count == 3);
                await Waehle("1");
                Belegt("gewaehlt: Dungeon 1 laeuft von vorn", _laeuft && (_dungeon.Nummer, _raumNr, _besucht.Count) == (1, 0, 1) && _besitz.Asche == 0);
                await Taste(Key.Escape);
                await Waehle(T("befreien"));
                Belegt("Befreien: das Spiel laeuft, der Held steht an einer Tuer", _laeuft && _raum.Plan!.Tueren.Any(t => (WachtRaum.HinterDerTuer(t) - _welt.Ort).Length() < 0.4f));
                ProbeFertig();
                break;
        }
    }
}
