using Godot;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// Die 3D-Ansicht als Teil des Werkzeugs (<see cref="Flaeche.DreiAnsicht"/>): sie bekommt das offene <see cref="Projekt"/> statt einer
/// Datei, meldet in die Meldezeile des Werkzeugs und laesst Oeffnen, Speichern und Beenden dessen Fenster.
/// </summary>
public partial class Ansicht
{
    /// <summary>Was das Werkzeug mitgibt.</summary>
    internal sealed record Teil(Werkzeugordner Ordner, double Skala, Action<string> Melden, AussenAblauf Aussen, Func<string, InnenAblauf> Innen);

    private Teil? _teil;

    /// <summary>Es ist schon eine Stadt oder ein Gebaeude zu sehen.</summary>
    internal bool Steht => _d is not null && _k is not null;
    private bool _ruht;

    /// <summary>Vor dem Einhaengen setzen.</summary>
    internal void AlsTeil(Teil teil)
    {
        _teil = teil;
        _ablauf = teil.Aussen;
    }

    /// <summary>Je Ablauf des Werkzeugs eine Auswertung (sie haengt an seinen Ereignissen).</summary>
    private readonly Dictionary<InnenAblauf, InnenDreiAblauf> _innenDreiJe = [];

    private InnenDreiAblauf InnenDreiFuer(InnenAblauf grund)
    {
        if (!_innenDreiJe.TryGetValue(grund, out var d))
        {
            _innenDreiJe[grund] = d = new InnenDreiAblauf(grund, this) { Zurueck = a => Callable.From(a).CallDeferred() };
        }
        return d;
    }

    internal void KameraSchritt(DreiKamera schritt)
    {
        if (_entwurfDrei is { } e)
        {
            switch (schritt)
            {
                case DreiKamera.Ganz:
                    e.GanzZeigen();
                    break;
                case DreiKamera.Naeher or DreiKamera.Weiter:
                    e.Zoomen(schritt == DreiKamera.Naeher ? 1.25f : 0.8f);
                    break;
                default:
                    e.Kippen(schritt == DreiKamera.Steiler ? 8 : -8);
                    break;
            }
            return;
        }
        switch (schritt)
        {
            case DreiKamera.Ganz when InnenOffen:
                InnenGanz();
                break;
            case DreiKamera.Ganz:
                _drei.GanzeStadt();
                break;
            case DreiKamera.Naeher or DreiKamera.Weiter:
                var f = schritt == DreiKamera.Naeher ? 1.25f : 0.8f;
                if (InnenOffen)
                {
                    _innenDrei?.Zoomen(f);
                }
                else
                {
                    _drei.Zoomen(f);
                }
                break;
            default:
                var grad = schritt == DreiKamera.Steiler ? 8 : -8;
                if (InnenOffen)
                {
                    _innenDrei?.Kippen(grad);
                }
                else
                {
                    _drei.Kippen(grad);
                }
                break;
        }
    }

    /// <summary>Stelle, auf die die Kamera zeigt, sobald die Stadt steht.</summary>
    private (float X, float Y)? _hin;

    internal void Hinfahren(double x, double y)
    {
        _hin = ((float)x, (float)y);
        HinfahrenPruefen();
    }

    /// <summary>Wohin die Kamera der Stadt schaut (Punkt der Karte).</summary>
    internal (double X, double Y)? Mitte => _k is { } k && !InnenOffen && !EntwurfOffen ? (k.ZielX, k.ZielZ) : null;

    private void HinfahrenPruefen()
    {
        if (_hin is not { } h || _k is not { } k || InnenOffen || EntwurfOffen)
        {
            return;
        }
        _hin = null;
        k.Setzen(h.X, h.Y);
        k.ZielY = _szene?.Gelaende is null ? 0f : _szene.BodenHoehe(h.X, h.Y);
        if (k.Abstand > 30)
        {
            k.Zoomen(k.Abstand / 30);
        }
    }

    /// <summary>Tasten fuer Stadt und Innenraum; „Gebäude entwerfen“ bekommt sie ueber den Platz.</summary>
    internal bool Taste(string taste, bool strg, bool umschalt) =>
        !EntwurfOffen && _k is not null && (InnenOffen ? InnenTaste(taste, strg, umschalt) : _drei.Taste(taste, strg, umschalt));

    internal DreiVorschau Vorschau
    {
        get => new(_minute == Nacht, _jahreszeit, _fest);
        set
        {
            if (value.Nacht != (_minute == Nacht))
            {
                _lichtWahl.Select(value.Nacht ? 1 : 0);
                _minute = value.Nacht ? Nacht : Tag;
                LichtSetzen();
            }
            _jahrWahl.Select(GodotAnsicht.Jahreszeiten.Select(j => j.Wert).ToList().IndexOf(value.Jahreszeit));
            _festWahl.Select(GodotAnsicht.Feste.Select(f => f.Wert).ToList().IndexOf(value.Fest));
            VorschauNeu();
        }
    }

    internal event Action? VorschauGeaendert;

    /// <summary>Alle Leisten stehen im Fenster des Werkzeugs (<see cref="KlappenLegen"/> zeigt hier keine).</summary>
    private void TeilEinrichten() => _meldung.Visible = false;

    /// <summary>Die Ansicht ist zu sehen (falsch) oder nicht (wahr). Aenderungen dazwischen rechnet sie einmal, wenn sie wieder zu sehen ist.</summary>
    internal bool Ruht
    {
        get => _ruht;
        set
        {
            _ruht = value;
            if (!value && _neubauNoetig)
            {
                NeubauAnstossen();
            }
        }
    }

    /// <summary>Stadt des Projekts (ohne: die geltende Stadt 1) zeigen und an die Stelle <paramref name="ziel"/> gehen.</summary>
    internal void Zeigen(Projekt? projekt, string? ziel)
    {
        var gleich = projekt is null ? _projekt is null && _fassung is not null : ReferenceEquals(projekt, _projekt);
        if (!gleich)
        {
            // eine Rechnung fuer die vorige Stadt laeuft zu Ende und wird vergessen
            _rechnen = null;
            EntwurfSchliessen();
            InnenSchliessen();
            StadtSchliessen();
            if (projekt is not null)
            {
                ProjektZeigen(projekt);
            }
            else
            {
                FassungOeffnen(GodotAnsicht.Fassungen(Quelle.Lesen)[^1]);
            }
        }
        else if (ziel != GodotAnsicht.ZielEntwurf && EntwurfOffen)
        {
            // das Fenster hat vorher gefragt
            EntwurfSchliessen();
        }
        else if (InnenOffen && GodotAnsicht.InnenAus(ziel) is null)
        {
            InnenSchliessen();
        }
        ModelleUndBlueprintsZeigen();
        _ziel = ziel;
    }
}
