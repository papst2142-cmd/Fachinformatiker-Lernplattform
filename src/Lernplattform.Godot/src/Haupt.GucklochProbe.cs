using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.67.0 (Weisung GU-45f Punkt 3, Optik zuerst): <c>--guckloch-probe &lt;bildordner&gt;</c> macht in einer Runde aus der App die
/// Entwurfsbilder der Durchsicht mit der echten Regel des Spiels (kein erzwungenes Haus): die Figur steht direkt hinter dem Haus,
/// das ihrer Startstelle am naechsten ist (Spielstand neu: das Zuhause), die Kamera blickt aus 4 Richtungen (0, 90,
/// 180, 270 Grad), nah und fern (Rest-Zoom des Spiels, SpielKamera.AbstandMin/Max), Neigung wie im Spiel,
/// Tag (12 Uhr) und Nacht (22 Uhr). Weg, Kreisgroesse und Rand kommen von aussen (<c>--durch-weg</c>, <c>--loch-radius</c>,
/// <c>--loch-hart</c>), je Satz eine Runde. Zeilen <c>GUCKLOCH_PROBE …</c>, am Ende <c>GUCKLOCH_PROBE OK</c> oder
/// <c>… FEHLER</c>. Nur fuer Proben (nie ohne das Argument).
/// </summary>
public partial class Haupt
{
    private static readonly float[] GpDrehungen = [0f, 90f, 180f, 270f];
    private static readonly (string Name, float Abstand)[] GpAbstaende = [("nah", Lernplattform.Core.Spiel.SpielKamera.AbstandMin), ("fern", Lernplattform.Core.Spiel.SpielKamera.AbstandMax)];
    private static readonly (string Name, long Uhr)[] GpZeiten = [("tag", 720), ("nacht", 1320)];

    private int _gpNr, _gpPhase, _gpWarte;
    private string? _gpHaus;
    private Aabb _gpBox;

    private string? GucklochProbeOrdner()
    {
        var a = AlleArgs();
        var i = Array.IndexOf(a, "--guckloch-probe");
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    /// <summary>Je Bild aus dem Spiel-Haken (nach der Bilderprobe).</summary>
    private void GucklochProbeTakt()
    {
        if (_gpNr < 0 || GucklochProbeOrdner() is not { } ordner || _kern?.Spiel is not { } sp || _kameraFuehrung is not { } f
            || _d is null || sp.ImInnenraum)
        {
            return;
        }
        // auch mit --ohne-durchsicht (Vergleichsbilder ohne Durchsicht): Netze je Haus selbst bestimmen
        _netzeJeHaus ??= Lernplattform.GodotTeil.KameraDurchsicht.NetzeJeHaus([.. _d.Netze.Select(n => n.Name)]);
        // nur das Stadtbild (wie die Bilderprobe): Tafel und Bedienelemente aus
        if (_tafelEbeneSpiel is not null)
        {
            _tafelEbeneSpiel.Visible = false;
        }
        // --guckloch-probe-anzeige: die Anzeige der Mess-Fassung (A 1.67.0) bleibt sichtbar (Bilder der Anzeige fuer die Meldung)
        var anzeige = AlleArgs().Contains("--guckloch-probe-anzeige");
        foreach (var ebene in GetChildren().OfType<CanvasLayer>())
        {
            ebene.Visible = anzeige && ebene.Name == "DurchsichtMessungEbene";
        }
        var zahl = GpDrehungen.Length * GpAbstaende.Length * GpZeiten.Length;
        if (_gpNr >= zahl)
        {
            GucklochProbeEnde("OK " + zahl + " Bilder");
            return;
        }
        if (_gpHaus is null)
        {
            if (++_gpWarte < 120)
            {
                return;
            }
            _gpHaus = GpHausNahe(new Vector3(sp.FigurX, 0, sp.FigurZ));
            if (_gpHaus is null || DaHausKasten(_gpHaus) is not { } box)
            {
                GucklochProbeEnde("FEHLER kein Haus nahe der Figur");
                return;
            }
            _gpBox = box;
            GD.Print("GUCKLOCH_PROBE Haus " + _gpHaus + " Kasten " + box);
            (_gpPhase, _gpWarte) = (0, 0);
        }
        var dreh = GpDrehungen[_gpNr % GpDrehungen.Length];
        var (abstName, abst) = GpAbstaende[_gpNr / GpDrehungen.Length % GpAbstaende.Length];
        var (zeitName, uhr) = GpZeiten[_gpNr / (GpDrehungen.Length * GpAbstaende.Length)];
        var k = f.Aktuell;
        var mitte = _gpBox.GetCenter();
        Tageslicht.FesteUhr = uhr;
        k.Drehung = dreh;
        if (Math.Abs(k.Abstand - abst) > 0.01f)
        {
            k.Zoomen(k.Abstand / abst);
        }
        switch (_gpPhase)
        {
            case 0:
                // Kamera erst auf die Hausmitte, um ihre Blickrichtung fuer diese Drehung zu lesen
                k.Setzen(mitte.X, mitte.Z);
                if (++_gpWarte >= 3)
                {
                    var vor = -_kamera.GlobalTransform.Basis.Z;
                    vor.Y = 0;
                    vor = vor.LengthSquared() > 1e-6f ? vor.Normalized() : Vector3.Forward;
                    var halb = _gpBox.Size * 0.5f;
                    var wand = Math.Min(Math.Abs(vor.X) > 1e-4f ? halb.X / Math.Abs(vor.X) : float.MaxValue,
                        Math.Abs(vor.Z) > 1e-4f ? halb.Z / Math.Abs(vor.Z) : float.MaxValue);
                    var ziel = mitte + vor * (wand + 0.3f);
                    sp.HinstellenFuerTests(ziel.X, ziel.Z);
                    (_gpPhase, _gpWarte) = (1, 0);
                }
                return;
            default:
                k.Setzen(sp.FigurX, sp.FigurZ);
                if (++_gpWarte < 60)
                {
                    return;
                }
                Directory.CreateDirectory(ordner);
                var name = string.Create(CultureInfo.InvariantCulture, $"{_gpNr + 1:00}_{zeitName}_{abstName}_{dreh:0}");
                GetViewport().GetTexture().GetImage().SavePng(Path.Combine(ordner, name + ".png"));
                GD.Print(string.Create(CultureInfo.InvariantCulture,
                    $"GUCKLOCH_PROBE {name} durch {DurchsichtZahl} weg {(_durchWege is { } w ? w.Aktuell + 1 + " " + w.Jetzt.Name : "-")} loch {_lochMitte.X:0.000} {_lochMitte.Y:0.000} r {_lochR:0.00} weich {_lochWeich} anteil {DurchBildAnteil():0.00} figur {sp.FigurX:0.0} {sp.FigurZ:0.0}"));
                (_gpNr, _gpPhase, _gpWarte) = (_gpNr + 1, 0, 0);
                return;
        }
    }

    /// <summary>Haus, dessen Kasten der Stelle <paramref name="p"/> (Boden) am naechsten ist.</summary>
    private string? GpHausNahe(Vector3 p)
    {
        (string Id, float Abstand)? beste = null;
        foreach (var id in _netzeJeHaus!.Keys)
        {
            if (DaHausKasten(id) is not { } b)
            {
                continue;
            }
            if (b.Size.Y < 1f)
            {
                continue;
            }
            var m = b.GetCenter();
            var a = new Vector2(m.X - p.X, m.Z - p.Z).Length();
            if (beste is null || a < beste.Value.Abstand)
            {
                beste = (id, a);
            }
        }
        return beste?.Id;
    }

    private void GucklochProbeEnde(string text)
    {
        _gpNr = -1;
        GD.Print("GUCKLOCH_PROBE " + text);
        AustauschEnde("zurueck");
        GodotEnde.Beenden(GetTree(), text.StartsWith("OK", StringComparison.Ordinal) ? 0 : 1);
    }
}
