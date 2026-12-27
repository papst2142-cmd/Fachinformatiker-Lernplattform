namespace Lernplattform.GodotEngine;

/// <summary>
/// Meldung GU-93: wie lange <see cref="GodotEnde"/> den Tonfaden noch mischen laesst, bevor es ihn ein Bild lang anhaelt (reine Rechnung,
/// getestet in <c>GodotEndeTonTests</c>). Godot gibt einen weggenommenen Ton erst frei, nachdem der Tonfaden ihn ausgeblendet hat; dafuer
/// reichen <see cref="Mischungen"/> neue Mischungen (die erste kann schon vor dem Wegnehmen begonnen haben). Ist schon alles frei, nicht
/// warten; mischt seit <see cref="OhneMischungSekunden"/> niemand, gibt es keinen Tonfaden, auf den man warten koennte.
/// </summary>
public sealed class TonWarten(double letzteMischung)
{
    public const int AusblendMischungen = 2;
    public const double OhneMischungSekunden = 1.0;
    private double _zuletzt = letzteMischung;

    /// <summary>Gezaehlte neue Mischungen seit dem Beginn.</summary>
    public int Mischungen { get; private set; }

    /// <summary>Ein Bild: <paramref name="offen"/> Toene noch nicht frei, Zeitpunkt der letzten Mischung, Sekunden seit ihr.</summary>
    public bool Weiter(int offen, double letzteMischung, double seitMischung)
    {
        if (letzteMischung > _zuletzt + 0.002)
        {
            Mischungen++;
        }
        _zuletzt = letzteMischung;
        return offen > 0 && Mischungen < AusblendMischungen && seitMischung < OhneMischungSekunden;
    }
}
