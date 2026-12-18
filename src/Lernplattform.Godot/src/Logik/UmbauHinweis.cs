using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L9): Umbau-Hinweis „Karton“ wie das alte Spiel der App (<c>SpielSeite.Umbau.cs</c>, Welle
/// A 1.10.0, Nico 3c mit Hinweis 1a). Nach einem Umbau der Wohnung im Werkzeug stehen Moebel ohne passenden Platz im Karton
/// (<see cref="Wohnung.Umgebaut"/>); beim ersten Betreten der Wohnung danach steht einmal der Hinweis ueber dem Kartonstapel, ein Tipp
/// schliesst ihn, beim Verlassen verschwindet er. Gemerkt wird er in einstellungen.json (<see cref="Wohnung.Merker"/>). Diese Datei
/// schreibt der Godot-Teil nie (<c>TafelSitzung</c>: die App haelt ihre Werte im Speicher): das Spiel merkt den gezeigten Hinweis fuer
/// diese Runde selbst (<see cref="Gesehen"/>) und gibt ihn in der Rueckgabe an die App (<c>Rueckgabe.UmbauGesehen</c>), die ihn dann
/// wie bisher ueber <c>Einstellungen.Aendern</c> merkt. Reine Logik ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public sealed class UmbauHinweis
{
    private bool _geprueft;

    /// <summary>Was das Spiel in diesem Bild tun soll.</summary>
    public enum Schritt
    {
        /// <summary>Nichts aendern.</summary>
        Bleibt,

        /// <summary>Hinweis zeigen (<see cref="Text"/>).</summary>
        Zeigen,

        /// <summary>Hinweis weg (Wohnung verlassen).</summary>
        Weg,
    }

    /// <summary>Kennung des in dieser Runde gezeigten Umbaus (fuer die Rueckgabe an die App); null = keiner.</summary>
    public string? Gesehen { get; private set; }

    /// <summary>Satz unter dem Titel (wie <see cref="Wohnung.UmbauText"/>), gesetzt mit <see cref="Schritt.Zeigen"/>.</summary>
    public string Text { get; private set; } = "";

    /// <summary>Je Bild: <paramref name="zuhause"/> = in der eigenen Wohnung; <paramref name="werte"/> = einstellungen.json (nur gelesen,
    /// nur beim Betreten abgefragt).</summary>
    public Schritt Takt(bool zuhause, Spielstand stand, Func<JsonObject> werte)
    {
        if (!zuhause)
        {
            var warDa = _geprueft;
            _geprueft = false;
            return warDa ? Schritt.Weg : Schritt.Bleibt;
        }
        if (_geprueft)
        {
            return Schritt.Bleibt;
        }
        _geprueft = true;
        // wie die App: offen laut einstellungen.json; dazu einmal je Runde (die App merkt ihn erst nach der Runde)
        if (!Wohnung.UmbauHinweisOffen(stand, werte()) || Wohnung.UmbauKennung(stand) is not { } kennung || kennung == Gesehen
            || Wohnung.UmbauText(stand) is not { } text)
        {
            return Schritt.Bleibt;
        }
        Gesehen = kennung;
        Text = text;
        return Schritt.Zeigen;
    }
}
