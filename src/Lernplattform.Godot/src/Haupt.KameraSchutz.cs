using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.58.1 (Weisung P12-814 Punkt 2 und P12-815, Sammelliste 575, Nico 19:35 MEZ „Kamera darf nie in Fahrzeuge“, Frage 1 = a
/// „Kamera springt nach hinten“): liegt das Auge der Ich-Sicht in einem Fahrzeug (Zugwagen, Bus, Auto des Verkehrs, nach seiner
/// Lage in diesem Bild), zeigt die Kamera fuer diese Zeit die normale Sicht hinter der Figur (<see cref="Kamera.IchGesperrt"/>) und
/// danach wieder die Ich-Sicht. Spielregeln, Bewegung, Verkehr und der Knopf der Ich-Sicht bleiben gleich. Gegenprobe
/// <c>--ich-schutz-aus</c> (wie bis A 1.58.0).
/// </summary>
public partial class Haupt
{
    private readonly Dictionary<Netz, FahrzeugKasten> _kaesten = [];
    private readonly bool _ichSchutzAus = OS.GetCmdlineUserArgs().Contains("--ich-schutz-aus");

    /// <summary>Wie oft (Bilder) der Schutz in dieser Runde die Ich-Sicht gesperrt hat (Bericht, Probe).</summary>
    private long _ichGesperrtBilder;

    /// <summary>Vor dem Setzen der Kamera: Ich-Sicht sperren, solange ihr Auge in einem Fahrzeug laege.</summary>
    private void KameraSchutz(KameraFuehrung f)
    {
        var k = f.Aktuell;
        var sperren = !_ichSchutzAus && k.IchAnteil > 0f && !f.Spiel.ImInnenraum && AugeImFahrzeug(k.AugeIch);
        if (sperren)
        {
            _ichGesperrtBilder++;
        }
        k.IchGesperrt = sperren;
    }

    /// <summary>Liegt <paramref name="auge"/> (Welt) in einem Zugwagen, Bus oder Auto, wie sie in diesem Bild stehen?</summary>
    private bool AugeImFahrzeug(System.Numerics.Vector3 auge)
    {
        if (_zugAnsicht is { } zug)
        {
            var lagen = zug.WagenLagen;
            for (var i = 0; i < lagen.Length; i++)
            {
                if (Kasten(zug.Wagen[i]).Drin(auge, lagen[i]))
                {
                    return true;
                }
            }
        }
        if (_busAnsicht is { } bus)
        {
            for (var i = 0; i < bus.Anzahl; i++)
            {
                if (bus.Kasten.Drin(auge, bus.Lagen[i]))
                {
                    return true;
                }
            }
        }
        if (_verkehrAnsicht is { } verkehr)
        {
            foreach (var e in verkehr.Eintraege)
            {
                if (e.Anzahl == 0)
                {
                    continue;
                }
                var kasten = Kasten(e.Netz);
                for (var i = 0; i < e.Anzahl; i++)
                {
                    if (kasten.Drin(auge, e.Lagen[i]))
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private FahrzeugKasten Kasten(Netz netz)
    {
        if (!_kaesten.TryGetValue(netz, out var k))
        {
            k = FahrzeugKasten.Von(netz);
            _kaesten[netz] = k;
        }
        return k;
    }
}
