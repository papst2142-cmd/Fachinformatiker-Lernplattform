using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.67.0 (Weisung GU-45b Punkt 1 = a, Abnahme „jede Paket-Stadt per Zug hin und zurueck“): <c>--zugreise-probe &lt;kennung&gt;
/// &lt;bildordner&gt;</c> faehrt in einer Runde aus der App (echter Spielstand, echter Fahrplan der Uebergabe) ueber den echten Weg:
/// zum Bahnhof gehen, „Zug nach …“ (Handlung des Kerns), Ankunft in der Paket-Stadt (Bild), „Zug nach Stadt 1“, Ankunft in Stadt 1
/// (Bild), dann endet die Runde. Zeilen <c>ZUGREISE_PROBE …</c>, am Ende <c>ZUGREISE_PROBE OK</c> oder <c>ZUGREISE_PROBE FEHLER</c>.
/// Nur fuer Proben (nie ohne das Argument).
/// </summary>
public partial class Haupt
{
    private int _zpSchritt;
    private int _zpBilder;
    private double _zpSeit;

    private (string Kennung, string Ordner)? ZugreiseProbeArgs()
    {
        var a = AlleArgs();
        var i = Array.IndexOf(a, "--zugreise-probe");
        return i >= 0 && i + 2 < a.Length ? (a[i + 1], a[i + 2]) : null;
    }

    private void ZugreiseProbeTakt(StadtSpiel spiel)
    {
        if (ZugreiseProbeArgs() is not { } p || _zpSchritt < 0)
        {
            return;
        }
        _zpBilder++;
        _zpSeit += GetProcessDeltaTime();
        if (_zpSeit > 240)
        {
            ZugreiseProbeEnde($"FEHLER Zeit abgelaufen in Schritt {_zpSchritt} (Stadt {spiel.Stadt.Kennung ?? "Stadt 1"}, Ort {spiel.Jetzt.Ort}, Zeile {spiel.Zeile.Replace('\n', '|')})");
            return;
        }
        if (spiel.ZugszeneAktiv || _zugWechsel || _zugVorrat is not null || _zugUmsteigen is not null || spiel.Geht || TafelOffen)
        {
            return;
        }
        switch (_zpSchritt)
        {
            case 0 or 3:
                // zum Bahnhof gehen (in Stadt 1 bzw. in der Paket-Stadt steht die Figur nach der Ankunft schon dort)
                var hin = _zpSchritt == 0;
                if ((spiel.Stadt.Kennung == (hin ? null : p.Kennung)) && !spiel.AmBahnhof)
                {
                    if (spiel.ImInnenraum)
                    {
                        spiel.Verlassen();
                        return;
                    }
                    var g = spiel.GeheZu(Stadt.Bahnhof);
                    GD.Print($"ZUGREISE_PROBE gehe zum Bahnhof: {g}");
                    if (g != StadtGrund.Ok && g != StadtGrund.SchonDa)
                    {
                        ZugreiseProbeEnde("FEHLER kein Weg zum Bahnhof: " + g);
                    }
                    return;
                }
                var aktion = StadtSpiel.AktionZug + (hin ? p.Kennung : StadtSpiel.ZugStadt1);
                var knoepfe = string.Join(", ", spiel.Knoepfe.Select(k => k.Aktion));
                GD.Print($"ZUGREISE_PROBE am Bahnhof ({spiel.Stadt.Kennung ?? "Stadt 1"}), Knoepfe: {knoepfe}");
                if (!spiel.Handeln(aktion))
                {
                    ZugreiseProbeEnde($"FEHLER Handlung {aktion} nicht da (Zeile {spiel.Zeile.Replace('\n', '|')})");
                    return;
                }
                _zpSchritt++;
                _zpBilder = 0;
                return;
            case 1 or 4:
                // nach der Ankunft: die Stadt muss stimmen, dann ein paar Bilder warten und ein Bild festhalten
                var soll = _zpSchritt == 1 ? p.Kennung : null;
                if (spiel.Stadt.Kennung != soll)
                {
                    ZugreiseProbeEnde($"FEHLER nach der Fahrt in {spiel.Stadt.Kennung ?? "Stadt 1"} statt {soll ?? "Stadt 1"} (Zeile {spiel.Zeile.Replace('\n', '|')})");
                    return;
                }
                if (_zpBilder < 30)
                {
                    return;
                }
                Directory.CreateDirectory(p.Ordner);
                var datei = Path.Combine(p.Ordner, (_zpSchritt == 1 ? "1_ankunft_" + p.Kennung : "2_zurueck_stadt1") + ".png");
                GetViewport().GetTexture().GetImage().SavePng(datei);
                GD.Print($"ZUGREISE_PROBE angekommen in {soll ?? "Stadt 1"} (Ort {spiel.Jetzt.Ort}, Bild {datei}, Bild-Stadt {_bildStadt ?? "Stadt 1"})");
                _zpSchritt = _zpSchritt == 1 ? 3 : 5;
                if (_zpSchritt == 5)
                {
                    ZugreiseProbeEnde("OK hin und zurueck");
                }
                return;
        }
    }

    private void ZugreiseProbeEnde(string text)
    {
        _zpSchritt = -1;
        GD.Print("ZUGREISE_PROBE " + text);
        AustauschEnde("zurueck");
        GodotEnde.Beenden(GetTree(), text.StartsWith("OK", StringComparison.Ordinal) ? 0 : 1);
    }
}
