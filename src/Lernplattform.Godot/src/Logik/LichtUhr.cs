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

    /// <summary>
    /// A 1.58.1 (Weisung P12-814 Punkt 1 (2)): ab dieser Abweichung eines Werts (Helligkeit, Ton, Nacht, Himmel; alle 0 bis 1) ist eine
    /// Aenderung sichtbar. Ein halber Farbschritt (1/512): kleinere Aenderungen verschieben eine Farbe um weniger als einen halben
    /// der 255 Schritte des Bildschirms.
    /// </summary>
    public const float SichtbarAb = 1f / 512;

    /// <summary>Weicht ein Wert von <paramref name="a"/> und <paramref name="b"/> um mindestens <see cref="SichtbarAb"/> ab?</summary>
    public static bool Sichtbar(Tageslicht.Licht a, Tageslicht.Licht b) =>
        Math.Abs(a.Hell - b.Hell) >= SichtbarAb || Math.Abs(a.Nacht - b.Nacht) >= SichtbarAb
        || Math.Abs(a.Ton.X - b.Ton.X) >= SichtbarAb || Math.Abs(a.Ton.Y - b.Ton.Y) >= SichtbarAb || Math.Abs(a.Ton.Z - b.Ton.Z) >= SichtbarAb
        || Math.Abs(a.Himmel.X - b.Himmel.X) >= SichtbarAb || Math.Abs(a.Himmel.Y - b.Himmel.Y) >= SichtbarAb
        || Math.Abs(a.Himmel.Z - b.Himmel.Z) >= SichtbarAb;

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
