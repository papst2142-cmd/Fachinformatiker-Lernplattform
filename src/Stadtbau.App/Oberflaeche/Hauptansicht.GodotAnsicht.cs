using Avalonia.Controls;
using Lernplattform.Views;
using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Das 3D-Fenster des Werkzeugs (Godot, seit S 0.82.0 zur Wahl, seit S 0.84.0 die einzige 3D-Ansicht): „3D-Ansicht“, „In 3D bauen“,
/// „Räume des Spiels“ in 3D und „Gebäude entwerfen“ oeffnen es mit dem offenen Projekt gleich an der richtigen Stelle. Vorher wird
/// gespeichert; solange das Fenster offen ist, wartet das Werkzeug (nie zwei Programme, die dieselbe Projektdatei schreiben) und
/// nimmt keine Eingaben an; danach laedt es das Projekt neu. Weisung P12-964: das Fenster bekommt die Skalierung mit.
/// </summary>
public partial class Hauptansicht
{
    private bool _godotLaeuft;

    /// <summary>Nur Start-Test: Argumente des letzten Starts.</summary>
    internal IReadOnlyList<string>? GodotArgumenteFuerTests { get; private set; }

    /// <summary>3D-Fenster mit dem offenen Projekt starten und warten; danach das Projekt neu laden. <paramref name="ziel"/>:
    /// <see cref="GodotAnsicht.ZielSchalter"/>. Ohne Projekt nur fuer „Gebäude entwerfen“.</summary>
    public async Task GodotAnsichtAsync(string? ziel = null)
    {
        if (_godotLaeuft || (_projekt is null && ziel != GodotAnsicht.ZielEntwurf))
        {
            return;
        }
        if (GodotAnsicht.Starter is not { } starter)
        {
            Melden(Texte.Ansicht3DFehlt);
            return;
        }
        _godotLaeuft = true;
        var datei = _projekt?.Datei;
        try
        {
            if (_projekt is { NurLesen: false } p)
            {
                p.Speichern(vonHand: false);
            }
            Melden(Texte.AnsichtGodotLaeuft);
            var argumente = GodotAnsicht.Argumente(_ordner, datei, null, TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0, ziel);
            GodotArgumenteFuerTests = argumente;
            int rueck;
            using (Dialog.Warten(Texte.AnsichtGodotLaeuft))
            {
                rueck = await starter(argumente);
            }
            if (rueck != 0)
            {
                _ordner.Fehler("3D-Fenster endete mit " + rueck);
            }
            NachDemFenster(datei, ziel);
            Melden(Texte.AnsichtGodotFertig);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            _ordner.Fehler("3D-Fenster: " + e.Message);
            Melden(Texte.AnsichtGodotFehler);
        }
        finally
        {
            _godotLaeuft = false;
        }
    }

    /// <summary>Das Projekt neu laden; aus dem Grundriss oder einem Raum des Spiels gestartet, steht man danach wieder dort.</summary>
    private void NachDemFenster(string? datei, string? ziel)
    {
        if (datei is null)
        {
            return;
        }
        if (_projekt is { NurLesen: false })
        {
            ProjektLaden(datei);
        }
        if (GodotAnsicht.InnenAus(ziel) is not { } ort)
        {
            return;
        }
        if (SpielRaeume.Ist(ort))
        {
            SpielRaeumeZeigen(ort);
        }
        else
        {
            OrtOeffnen(ort);
        }
    }
}
