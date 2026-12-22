using Avalonia.Controls;
using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// S 0.82.0 (Weisung P12-959, Plan P456-03 Stufe W1, Nico 2a, WG-01 Frage 4a): Wahl "Ansicht: bisher / Godot (Test)" im Menue
/// Einstellungen (nur waehlbar, wo das Godot-Werkzeug im Paket liegt, <see cref="GodotAnsicht.Verfuegbar"/>; sonst ausgegraut
/// "nicht verfügbar", WG-01 Frage 5a, Weisung P12-962) und der Start des
/// Godot-Werkzeugs am Knopf "3D-Ansicht": vorher speichern, dann im eigenen Fenster mit dem offenen Projekt starten und warten
/// (nie zwei Programme, die dieselbe Projektdatei schreiben), danach das Projekt neu laden. Mit "bisher" bleibt alles wie heute.
/// Weisung P12-964: das Godot-Werkzeug bekommt die Vorschau (Tag/Nacht, Jahreszeit, Fest) und die Skalierung dieses Fensters mit.
/// </summary>
public partial class Hauptansicht
{
    private Button? _ansichtEintrag;
    private bool _godotLaeuft;

    private void AnsichtEintragBauen(Button eintrag)
    {
        _ansichtEintrag = eintrag;
        eintrag.IsEnabled = GodotAnsicht.Verfuegbar;
        AnsichtTextSetzen();
    }

    private void AnsichtTextSetzen()
    {
        if (_ansichtEintrag?.Content is TextBlock t)
        {
            t.Text = GodotAnsicht.Verfuegbar ? Texte.AnsichtText(WerkzeugEinstellungen.AnsichtGodot(_ordner)) : Texte.AnsichtNichtVerfuegbar;
        }
    }

    private void AnsichtUmschalten()
    {
        try
        {
            WerkzeugEinstellungen.AnsichtGodotSetzen(_ordner, !WerkzeugEinstellungen.AnsichtGodot(_ordner));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _ordner.Fehler("Ansicht merken: " + e.Message);
        }
        AnsichtTextSetzen();
    }

    /// <summary>Godot-Werkzeug mit dem offenen Projekt starten und warten; danach das Projekt neu laden. <paramref name="ziel"/>:
    /// <see cref="GodotAnsicht.ZielSchalter"/>.</summary>
    internal async Task GodotAnsichtAsync(string? ziel = null)
    {
        if (_projekt is null || _godotLaeuft || GodotAnsicht.Starter is not { } starter)
        {
            return;
        }
        _godotLaeuft = true;
        var datei = _projekt.Datei;
        try
        {
            if (!_projekt.NurLesen)
            {
                _projekt.Speichern(vonHand: false);
            }
            Melden(Texte.AnsichtGodotLaeuft);
            var rueck = await starter(GodotAnsicht.Argumente(_ordner, _projekt.NurLesen ? null : datei, _einstellung, TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0, ziel));
            if (rueck != 0)
            {
                _ordner.Fehler("Godot-Ansicht endete mit " + rueck);
            }
            if (!_projekt.NurLesen)
            {
                ProjektLaden(datei);
            }
            Melden(Texte.AnsichtGodotFertig);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            _ordner.Fehler("Godot-Ansicht: " + e.Message);
            Melden(Texte.AnsichtGodotFehler);
        }
        finally
        {
            _godotLaeuft = false;
        }
    }
}
