using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2 Welle 1 (Kurzplan GP-44 A1/A2, "Spieltests im Godot-Prozess"): <c>--spieltest &lt;ordner&gt;</c> prueft den Spielkern
/// im echten Godot-Prozess (SQLite, Kern, Schlange mit den Bibliotheken des Godot-Pakets): neuer Spielstand mit Figur im leeren
/// Ordner, Weg zu einem Ort je Bild ueber <see cref="SpielAnbindung.Takt"/>, Ende schreibt alles, ein neuer Leser findet Ort und
/// Uhr wieder. Ergebnis als Zeile <c>SPIELTEST OK ...</c> oder <c>SPIELTEST FEHLER ...</c> und Exit-Code 0/1. Nichts davon
/// laeuft aus der App.
/// </summary>
public partial class Haupt
{
    private SpielAnbindung? _test;
    private string _testZiel = "";
    private int _testBilder;

    private string? SpieltestOrdner()
    {
        var a = AlleArgs();
        var i = Array.IndexOf(a, "--spieltest");
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    /// <summary>Beginn nach dem Aufbau der Stadt (Figur anlegen, Weg setzen).</summary>
    private void SpieltestStarten()
    {
        if (SpieltestOrdner() is not { } ordner)
        {
            return;
        }
        try
        {
            Directory.CreateDirectory(ordner);
            var g = SpielGrundlage.Laden(Quelle.Lesen);
            var anlegen = SpielAnbindung.Oeffnen(ordner, "PC", g, Festzeit.Heute, Jahreszeiten.Heute);
            if (anlegen.NurAnsehen != SpielAnbindung.GrundOhneFigur)
            {
                throw new InvalidOperationException("Ordner nicht leer: " + anlegen.NurAnsehen);
            }
            anlegen.Verwaltung.NeuerLauf(1);
            anlegen.Verwaltung.Ablauf!.Profil("Spieltest", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "schwarz" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
            anlegen.Beenden();
            _test = SpielAnbindung.Oeffnen(ordner, "PC", g, Festzeit.Heute, Jahreszeiten.Heute);
            var spiel = _test.Spiel ?? throw new InvalidOperationException("kein Spiel: " + _test.NurAnsehen);
            _testZiel = spiel.Szene.Orte.First(o => o.Id != spiel.Jetzt.Ort && spiel.HatInnenraum(o.Id)).Id;
            GD.Print("SPIELTEST start " + spiel.Jetzt.Ort + " | " + spiel.Kopfzeile + " -> " + _testZiel);
            if (spiel.GeheZu(_testZiel) != StadtGrund.Ok)
            {
                throw new InvalidOperationException("kein Weg nach " + _testZiel);
            }
        }
        catch (Exception f)
        {
            SpieltestEnde("FEHLER " + f.GetType().Name + " " + f.Message);
        }
    }

    /// <summary>Je Bild: der Weg laeuft ueber den Takt wie im Spiel; am Ziel Ende und neu lesen.</summary>
    private void SpieltestSchritt(double dt)
    {
        if (_test?.Spiel is not { } spiel)
        {
            return;
        }
        _testBilder++;
        if (_test.Takt(Math.Min(dt, 0.1), 0, 0, 0) && _testBilder < 20000)
        {
            return;
        }
        try
        {
            var lage = spiel.Jetzt.Ort + " | " + spiel.Kopfzeile;
            _test.Beenden();
            var neu = SpielAnbindung.Oeffnen(SpieltestOrdner()!, "PC", SpielGrundlage.Laden(Quelle.Lesen), Festzeit.Heute, Jahreszeiten.Heute);
            var lageNeu = neu.Spiel is { } n ? n.Jetzt.Ort + " | " + n.Kopfzeile : "kein Spiel";
            _test = null;
            SpieltestEnde(spiel.Jetzt.Ort == _testZiel && lage == lageNeu && neu.Schreibfehler == 0
                ? $"OK {lage} nach {_testBilder} Bildern, neu gelesen gleich"
                : $"FEHLER Ziel {_testZiel}, vorher '{lage}', neu gelesen '{lageNeu}'");
        }
        catch (Exception f)
        {
            SpieltestEnde("FEHLER " + f.GetType().Name + " " + f.Message);
        }
    }

    private void SpieltestEnde(string text)
    {
        _test = null;
        GD.Print("SPIELTEST " + text);
        GetTree().Quit(text.StartsWith("OK", StringComparison.Ordinal) ? 0 : 1);
    }
}
