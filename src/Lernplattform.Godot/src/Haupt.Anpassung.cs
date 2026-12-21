using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L5): „Grafik an Waerme und Last anpassen“ wie <c>StadtFlaeche.Grafik.cs</c> der App. Je Bild
/// gehen Abstand und Grafikkarten-Zeit in die <see cref="Lastanpassung"/> der Engine; Bilder mit Laden (Aufbau, Vorwaermen, Tausch der
/// Stadt) zaehlen nicht. Das Ergebnis setzt die Aufloesung des 3D-Bilds (<c>Scaling3DScale</c>) und die Bildbremse
/// (<c>Engine.MaxFps</c>). Waerme meldet Godot nicht (Android <c>PowerManager</c> fehlt im Godot-Teil): sie bleibt hier aus.
/// </summary>
public partial class Haupt
{
    private readonly Lastanpassung _anpassung = new() { An = false };
    private bool _anpassungGeprueft;
    private int _anpassungBilder = -1;

    /// <summary>Werte der Anpassung (Proben).</summary>
    internal Lastanpassung Anpassung => _anpassung;

    private void AnpassungTakt(double jetztMs, double abstandMs, double gpuMs)
    {
        if (!_anpassungGeprueft)
        {
            if (_kern?.Spiel is null)
            {
                return;
            }
            _anpassungGeprueft = true;
            _anpassung.An = AnpassungGodot.Erlaubt(_uebergabe is not null, _messlauf || BilderprobeAn || _messPhase >= 0,
                Lastanpassung.Lesen(EinstellungWerte()));
            GD.Print("ANPASSUNG an=" + _anpassung.An);
        }
        var eigene = _uebergabe?.Werte;
        var grund = eigene ?? AnpassungGodot.Grund(BewegtWerte(), _g.Aufloesung);
        var jetzt = jetztMs / 1000.0;
        if (!_anpassung.An)
        {
            // A 1.67.0 (GU-45b Punkt 3): Einzelwerte der App (Aufloesung, Bilder hoechstens) gelten auch ohne Anpassung
            if (eigene is not null)
            {
                AnpassungSetzen(jetzt, grund);
            }
            return;
        }
        if (abstandMs <= 0)
        {
            return;
        }
        var laden = !LadenFertig() || _vorwaermen >= 0 || TauschLaeuft;
        _anpassung.Bild(jetzt, abstandMs, AnpassungGodot.SollMs(Math.Max(0, _anpassungBilder), DisplayServer.ScreenGetRefreshRate()), laden);
        if (gpuMs > 0)
        {
            _anpassung.Gpu(jetzt, gpuMs, laden);
        }
        AnpassungSetzen(jetzt, _anpassung.Anwenden(grund));
    }

    /// <summary>Aufloesung und Bildbremse setzen (nur bei Aenderung, mit Protokollzeile ANPASSUNG).</summary>
    private void AnpassungSetzen(double jetzt, Grafikwerte w)
    {
        var vp = GetViewport();
        var skala = w.Aufloesung / 100f;
        if (vp.Scaling3DScale != skala || w.BilderHoechstens != _anpassungBilder)
        {
            vp.Scaling3DScale = skala;
            Engine.MaxFps = w.BilderHoechstens;
            _anpassungBilder = w.BilderHoechstens;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"ANPASSUNG {jetzt:0.0} s aufloesung {w.Aufloesung} % bilder {w.BilderHoechstens}"));
        }
    }
}
