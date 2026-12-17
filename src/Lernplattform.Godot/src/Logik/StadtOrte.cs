using System.Security.Cryptography;
using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L2, Sammelliste 596): freigespielte Orte im Godot-Spiel. Bis A 1.65.0 rechnete das
/// Godot-Spiel die Stadt immer mit einem neuen Spielstand: freigespielte Orte (etwa nach einer Quest) und Modellteile mit Bedingung
/// (neue Wohnung nach dem Umzug) fehlten, auch nach einem Neustart. Das alte Spiel der App baut die Szene mit dem Spielstand des
/// Spielers und baut sie neu, sobald sich ihre Signatur aendert (<see cref="StadtSzene.SignaturFuer"/>). Hier dieselbe Regel: die
/// Kennung der gezeigten Stadt wird mit der Kennung des Spielstands verglichen; weichen sie ab, rechnet das Spiel die Stadt mit einer
/// Kopie des Spielstands im Hintergrund und tauscht sie aus (ohne Ladebild). Reine Logik ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public static class StadtOrte
{
    /// <summary>Kennung der Orte und Modellteile einer Stadt fuer einen Spielstand (null = neuer Stand): SHA-256 der Signatur
    /// ohne Fest (das Fest steht schon im Schluessel des Zwischenspeichers), hex, 16 Zeichen.</summary>
    public static string Kennung(IStadtSicht stadt, ISpielSicht? stand) => Kennung(StadtSzene.SignaturFuer(stadt, stand, null));

    /// <summary>Kennung zu einer Signatur.</summary>
    public static string Kennung(string signatur) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(signatur)))[..16].ToLowerInvariant();

    /// <summary>Was das Spiel tun muss: nichts (die gezeigte Stadt passt), die Stadt des neuen Spielstands zeigen (Schluessel ohne
    /// Orte, schneller Start fuer neue Spieler) oder die Stadt mit den Orten des Spielers rechnen.</summary>
    public enum Schritt
    {
        /// <summary>Die gezeigte Stadt passt zum Spielstand.</summary>
        Passt,

        /// <summary>Der Spielstand zeigt dieselben Orte wie ein neuer: die Stadt des neuen Stands (Grund-Schluessel).</summary>
        NeuerStand,

        /// <summary>Andere Orte: die Stadt mit dem Spielstand des Spielers rechnen (Schluessel mit Kennung und Spieltag).</summary>
        MitOrten,
    }

    /// <summary>Vergleich der Kennungen: <paramref name="gezeigt"/> = Stadt im Bild, <paramref name="soll"/> = Spielstand,
    /// <paramref name="neu"/> = neuer Stand.</summary>
    public static Schritt Pruefen(string gezeigt, string soll, string neu) =>
        gezeigt == soll ? Schritt.Passt : soll == neu ? Schritt.NeuerStand : Schritt.MitOrten;

    /// <summary>Zusaetzliche Eingaben des Schluessels einer Stadt mit Orten: Kennung und Spieltag (geparkte Autos je Spieltag,
    /// <c>StadtSzene.Bauen</c>).</summary>
    public static string[] SchluesselTeile(string kennung, long spieltag) =>
        ["orte=" + kennung, "spieltag=" + spieltag.ToString(System.Globalization.CultureInfo.InvariantCulture)];

    /// <summary>Spieltag, mit dem die Szene geparkte Autos zieht (wie <c>StadtSzene.Bauen</c>).</summary>
    public static long Spieltag(Stadt stadt, Spielstand stand) => stadt.VerkehrTag ?? stand.Tag;

    /// <summary>Der neue Spielstand, mit dem das Spiel die Stadt bis A 1.65.0 immer rechnete (Profil "Probe", keine Ereignisse;
    /// <c>StadtRechnen.Rechnen</c> ohne Stand).</summary>
    public static Spielstand NeuerStand(Stadt stadt)
    {
        var ablauf = new Spielablauf(stadt.Inhalt);
        ablauf.Profil("Probe", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
        return ablauf.Stand;
    }

    /// <summary>Gegenprobe: so rechnete das Spiel bis A 1.65.0 (immer der neue Stand, nie ein Tausch).</summary>
    public static Schritt AlterWeg(string gezeigt, string soll, string neu) => Schritt.Passt;
}
