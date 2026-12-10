using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// P3 Welle 3a (Weisung P12-790 C Frage 2 = a): Licht des Godot-Spiels nach der Spieluhr wie die App
/// (<c>StadtFlaeche.AktuellesLicht</c>): draussen <see cref="Tageslicht.Fuer"/> zur Uhr des Spiels (oder
/// <see cref="Tageslicht.FesteUhr"/>) und der Jahreszeit der Stadt, innen immer <see cref="Tageslicht.Tag"/>. Die Uhr wird wie in der
/// App nur nach einer Aenderung des Spiels (<see cref="StadtSpiel.Geaendert"/>) neu gelesen, nicht je Bild; aendert sie sich, blendet das
/// Licht in <see cref="Tageslicht.Ueberblenden"/> ueber. Wechsel zwischen innen und aussen und eine feste Uhr gelten sofort.
/// Reine Logik ohne Godot (Tests); je Bild keine neuen Objekte. <see cref="Loesen"/> beim Wegwerfen (Ereignis abmelden).
/// </summary>
public sealed class LichtUhr
{
    private readonly StadtSpiel _spiel;
    private Tageslicht.Licht _von, _ziel;
    private double _seit = double.MinValue;
    private bool _neu = true, _innen;
    private long? _fest;

    public LichtUhr(StadtSpiel spiel)
    {
        _spiel = spiel;
        spiel.Geaendert += Neu;
    }

    /// <summary>Zielwert der letzten Aenderung (ohne Ueberblenden).</summary>
    public Tageslicht.Licht Ziel => _ziel;

    /// <summary>Licht zur Zeit <paramref name="jetzt"/> (Sekunden einer fortlaufenden Uhr).</summary>
    public Tageslicht.Licht Takt(double jetzt)
    {
        var innen = _spiel.ImInnenraum;
        var fest = Tageslicht.FesteUhr;
        if (_neu || innen != _innen || fest != _fest)
        {
            var ziel = innen ? Tageslicht.Tag : Tageslicht.Fuer(fest ?? _spiel.Jetzt.Uhr, _spiel.Szene.Jahreszeit);
            var sofort = innen != _innen || fest != _fest || _seit == double.MinValue;
            if (ziel != _ziel || sofort)
            {
                _von = sofort ? ziel : Bei(jetzt);
                _ziel = ziel;
                _seit = jetzt;
            }
            _neu = false;
            _innen = innen;
            _fest = fest;
        }
        return Bei(jetzt);
    }

    /// <summary>Ereignis abmelden (anderer Spielstand, andere Szene, Ende).</summary>
    public void Loesen() => _spiel.Geaendert -= Neu;

    private void Neu() => _neu = true;

    private Tageslicht.Licht Bei(double jetzt) =>
        Tageslicht.Mischen(_von, _ziel, (float)((jetzt - _seit) / Tageslicht.Ueberblenden.TotalSeconds));

    /// <summary>In eine Reihe der Godot-Lichttabelle schreiben (Hell, Ton R/G/B, Nacht, Himmel R/G/B wie <c>Stadtdaten.Tageslicht</c>).</summary>
    public static void Schreiben(Tageslicht.Licht l, float[] ziel)
    {
        ziel[0] = l.Hell;
        ziel[1] = l.Ton.X;
        ziel[2] = l.Ton.Y;
        ziel[3] = l.Ton.Z;
        ziel[4] = l.Nacht;
        ziel[5] = l.Himmel.X;
        ziel[6] = l.Himmel.Y;
        ziel[7] = l.Himmel.Z;
    }
}
