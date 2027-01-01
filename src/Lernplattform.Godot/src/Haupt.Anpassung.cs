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
    // A 1.69.1 (EE-39a F3, EE-W62i F3 a): weich, nur die Aufloesung gleitet, der Takt bleibt voll
    private readonly Lastanpassung _anpassung = new() { An = false, Weich = true };
    private bool _anpassungGeprueft;
    private int _anpassungBilder = -1;
    private bool _anpassungOption = true;
    private SpielGrafikZeile.AusGrund _anpassungAusGrund;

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
            var ausDerApp = _uebergabe is not null;
            var messung = _messlauf || BilderprobeAn || _messPhase >= 0;
            _anpassungOption = Lastanpassung.Lesen(EinstellungWerte());
            _anpassungAusGrund = !ausDerApp ? SpielGrafikZeile.AusGrund.OhneApp
                : messung ? SpielGrafikZeile.AusGrund.Messung : SpielGrafikZeile.AusGrund.Keiner;
            _anpassung.An = AnpassungGodot.Erlaubt(ausDerApp, messung, _anpassungOption);
            // A 1.67.10 (Weisung GU-45bv Punkt 1): jede Umschaltung als Ereignis in den Bericht (nur beim Wechsel, nie je Bild)
            _anpassung.BeiWechsel = (_, grund) => BerichtEreignis("Anpassung: " + grund);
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

    /// <summary>
    /// A 1.67.10 (Weisung GU-45bv Punkt 10): Zeile "Einstellungen im Spiel" mit den Werten, die jetzt gelten (Aufloesung des 3D-Bilds,
    /// Bildbremse, Anpassung); null vor dem ersten Bild der Stadt. Nur beim Schreiben des Berichts (alle 10 s).
    /// </summary>
    private string? AnpassungBerichtZeile() => !_anpassungGeprueft ? null
        : SpielGrafikZeile.Zeile(_uebergabe?.Stufe, GetViewport().Scaling3DScale, Engine.MaxFps, _anpassungOption, _anpassung.An,
            _anpassungAusGrund);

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
