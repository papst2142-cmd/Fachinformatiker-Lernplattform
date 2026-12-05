using System.Collections.Concurrent;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Stadtbau;

namespace Stadtbau.Core;

/// <summary>
/// S 0.78.0 (Weisung P12-612, Nico 03.12.2026 Antwort a auf Meldung P12-370 Frage 2): Spieldaten je Basis-Fassung. Neue Projekte
/// „Stadt 1 überarbeiten“ bauen auf der Fassung auf, die das Spiel zeigt (<see cref="Aktiv"/>, aus aktiv.json); ein Projekt auf
/// einer aelteren Basis oeffnet sich weiter mit genau seiner Fassung und wird nie umgeschrieben. Das Werkzeug sagt dann, welche
/// Fassung neuer ist (<see cref="Texte.AeltereBasis"/>) und bietet ein neues Projekt aus der Fassung des Spiels an.
/// </summary>
public sealed class Spieldatenvorrat(Func<string, byte[]?> lesen)
{
    private readonly ConcurrentDictionary<long, Lazy<Spieldaten>> _je = new();

    /// <summary>Die Spieldaten der Fassung, die das Spiel zeigt (aktiv.json).</summary>
    public Spieldaten Aktiv => _aktiv ??= Fuer(AktivFuerStartTest ?? AktiveFassung.AktiveNummer(lesen));

    /// <summary>
    /// Nur Start-Test des Werkzeugs (Lauf 1448): er baut wie die Tests des Werkzeugs auf <see cref="Spieldaten.FruehereBasis"/>
    /// (feste Erwartungen: Fund 216 im Elektromarkt, Laterne 20); null = die Fassung des Spiels (aktiv.json).
    /// </summary>
    public long? AktivFuerStartTest { get; init; }
    private Spieldaten? _aktiv;

    /// <summary>Nummer der Fassung, die das Spiel zeigt.</summary>
    public long AktiveNummer => Aktiv.Fassung.Nummer;

    /// <summary>Spieldaten genau der Fassung <paramref name="basis"/> von Stadt 1 (einmal geladen, dann gemerkt).</summary>
    public Spieldaten Fuer(long basis) => _je.GetOrAdd(basis, b => new Lazy<Spieldaten>(() => Spieldaten.Laden(lesen, b))).Value;

    /// <summary>Spieldaten fuer eine Projektdatei: ihre Basis (Stadt 1), sonst (leere Stadt, unlesbar) die aktive Fassung.</summary>
    public Spieldaten FuerProjekt(byte[] projektDatei) => Projekt.BasisVon(projektDatei) is { } b && b != AktiveNummer && Vorhanden(b) ? Fuer(b) : Aktiv;

    /// <summary>Spieldaten fuer eine Stadt-Datei (Export): ihre Basis, sonst die aktive Fassung.</summary>
    public Spieldaten FuerStadtDatei(byte[] stadtDatei)
    {
        long? basis;
        try
        {
            basis = StadtFassung.Lesen(stadtDatei).Basis;
        }
        catch (Exception e) when (e is StadtbauFehler or System.Text.Json.JsonException or InvalidDataException)
        {
            basis = null;
        }
        return basis is { } b && b != AktiveNummer && Vorhanden(b) ? Fuer(b) : Aktiv;
    }

    /// <summary>Liegt diese Fassung von Stadt 1 im Programm?</summary>
    public bool Vorhanden(long basis) => lesen(AktiveFassung.Ordner + StadtFassung.Dateiname(AktiveFassung.Stadt1, basis)) is not null;
}
