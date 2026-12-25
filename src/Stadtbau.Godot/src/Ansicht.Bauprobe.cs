using System.Globalization;
using Godot;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Lernplattform.GodotEngine;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.83.0 Schritt 1 (WG-08 Abschnitt 3, "Bild nach Aenderung = Bild nach frischem Oeffnen"): Probe im echten Godot.
/// <c>--bauprobe &lt;ordner&gt;</c> ohne <c>--projekt</c>: legt im Datenordner ein neues Projekt aus Stadt 1 an, oeffnet es, setzt mit
/// einem Mausklick in der Bildmitte einen Baum (ueber <see cref="DreiAblauf"/> wie ein Mensch), wartet auf den Neubau und speichert
/// das Bild <c>1_nach_aenderung.png</c> und das Projekt. Mit <c>--projekt &lt;datei&gt; --bauprobe &lt;ordner&gt; --bauprobe-frisch</c>:
/// dieselbe Datei frisch geoeffnet, Bild <c>2_frisch.png</c>. Beide Bilder muessen gleich sein (0 Bildpunkte). Gegenprobe
/// <c>--bauprobe-ohne-neubau</c>: die Stadt wird nach dem Klick nicht neu gebaut (Bild 1 zeigt den alten Stand, rot).
/// Die Bilder zeigen nur die Bildflaeche (ohne Leisten und Anzeigen), die Uhr der Shader steht (Wasser bewegt sich nicht).
/// </summary>
public partial class Ansicht
{
    private const int BauVorlauf = 300;

    private static string? BauprobeOrdner => Wert("--bauprobe");

    private static bool BauprobeFrisch => AlleArgs().Contains("--bauprobe-frisch");

    private static bool BauprobeOhneNeubau => AlleArgs().Contains("--bauprobe-ohne-neubau");

    /// <summary>Gegenprobe P12-1012: jede Rechnung ganz ohne Vorrat (wie bis S 0.83.0 Schritt 3; Neubau ueber der Grenze).</summary>
    private static bool BauprobeOhneTeilbau => AlleArgs().Contains("--ohne-teilbau");

    private int _bauBild = -1;
    private int _bauSchritt;
    private int _bauVersuch;
    private int _bauWarte;

    /// <summary>Vor dem Oeffnen: neues Projekt fuer die Probe anlegen (nur ohne <c>--projekt</c>); gibt die Datei zurueck.</summary>
    private string? BauprobeProjektAnlegen()
    {
        if (((BauprobeOrdner ?? InnenprobeOrdner ?? EntwurfprobeOrdner) is null && !FingerprobeAn) || Wert("--projekt") is not null)
        {
            return null;
        }
        // Teil T7: auch die Fingerprobe (B2) legt ihr Projekt selbst an; bis S 0.83.0 tat das das alte Fenster der App
        var p = Projekt.Neu(FingerprobeAn ? "Fingerprobe" : "Bauprobe", _vorrat.Aktiv, _ordner, leer: TeilbauLeer ? (60, 40) : null);
        p.Speichern(vonHand: true);
        if (FingerprobeAn)
        {
            FingerMelden("projekt " + p.Datei);
            FingerMelden("vorher " + Baeume(p));
        }
        else
        {
            GD.Print("BAUPROBE Projekt " + p.Datei);
        }
        return p.Datei;
    }

    private static double BauprobeTakt(double delta) => BauprobeOrdner is null ? delta : 1.0 / 60;

    /// <summary>Je Bild nach dem Aufbau (erst nach dem ersten fertigen Bild der Stadt).</summary>
    private void BauprobeSchritt()
    {
        if (BauprobeOrdner is not { } ordner || _d is null || _k is null)
        {
            return;
        }
        // die Uhr der Shader steht (beide Laeufe zeigen dasselbe Wasser)
        _zeit = 0;
        if (_bauBild < 0)
        {
            Directory.CreateDirectory(ordner);
            _oberflaeche.Visible = false;
            _zeichen.Visible = false;
            _bauBild = 0;
        }
        _bauBild++;
        if (_bauBild < BauVorlauf || _neubau is not null)
        {
            return;
        }
        if (BauprobeFrisch)
        {
            Speichern(ordner, "2_frisch.png");
            GD.Print("BAUPROBE OK frisch");
            GodotEnde.Beenden(GetTree(), 0);
            return;
        }
        switch (_bauSchritt)
        {
            case 0:
                Speichern(ordner, "0_vorher.png");
                _bauSchritt = 1;
                return;
            case 1:
            {
                // Baum mit der Maus setzen: Knopf waehlen (SetzenArt), Klick in die Bildmitte (bei rot daneben, hoechstens 9 Versuche)
                var groesse = GetViewport().GetVisibleRect().Size;
                var x = (groesse.X / 2) + ((_bauVersuch % 3) - 1) * 60;
                var y = (groesse.Y / 2) + ((_bauVersuch / 3) - 1) * 60;
                var vorher = _projekt!.Verlauf.Count;
                _ablauf.SetzenArt = AussenArt.Baum;
                _drei.Bewegen(1, x, y, true);
                _drei.Druecken(new DreiAblauf.Druck(1, x, y, true));
                _drei.Loslassen(1, x, y);
                if (_projekt.Verlauf.Count == vorher)
                {
                    _ablauf.SetzenBeenden();
                    if (++_bauVersuch >= 9)
                    {
                        GD.PrintErr("BAUPROBE FEHLER kein Baum gesetzt");
                        GodotEnde.Beenden(GetTree(), 1);
                    }
                    return;
                }
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"BAUPROBE Baum gesetzt bei {x:0} {y:0} (Versuch {_bauVersuch + 1}), Schritte {_projekt.Verlauf.Count}"));
                if (BauprobeOhneNeubau)
                {
                    // Gegenprobe: der Neubau faellt weg
                    _neubau = null;
                    _neubauNoetig = false;
                }
                _bauSchritt = 2;
                _bauWarte = 0;
                return;
            }
            case 2:
                if (++_bauWarte < BauVorlauf)
                {
                    return;
                }
                // P12-1012: weitere Aenderungsarten mit Zeit und Bytes (Ansicht.Teilbauprobe)
                try
                {
                    if (TeilbauFolge && !TeilbauFolgeSchritt())
                    {
                        return;
                    }
                }
                catch (Exception e) when (e is InvalidOperationException or ArgumentException)
                {
                    // sonst wiederholt jedes Bild denselben Fehler bis zur Zeitgrenze
                    GD.PrintErr("TEILBAU FEHLER " + e);
                    GodotEnde.Beenden(GetTree(), 1);
                    return;
                }
                Speichern(ordner, "1_nach_aenderung.png");
                GodotAnsicht.Speichern(_projekt!);
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"BAUPROBE OK nach Aenderung, Neubauten {_neubauten}, Neubau {_neubauMs:0} ms, Datei {_projekt!.Datei}"));
                if (!AlleArgs().Contains("--bauprobe-leisten"))
                {
                    GodotEnde.Beenden(GetTree(), 0);
                    return;
                }
                // nur fuer Bilder an Chat: Leisten und Anzeigen sichtbar, Schatten eines Baums neben dem gesetzten
                _oberflaeche.Visible = true;
                _zeichen.Visible = true;
                _ablauf.SetzenArt = AussenArt.Baum;
                var g = GetViewport().GetVisibleRect().Size;
                _drei.Bewegen(1, (g.X / 2) + 140, g.Y / 2, true);
                _bauSchritt = 3;
                _bauWarte = 0;
                return;
            case 3:
                if (++_bauWarte < 120)
                {
                    return;
                }
                Speichern(ordner, "3_schatten.png");
                GD.Print("BAUPROBE Schatten " + _drei.SchattenText);
                _ablauf.SetzenBeenden();
                var mitte = AussenBearbeitung.Alle(_projekt!.AussenStand).Where(z => z.Stelle.Art == AussenArt.Baum).Last();
                if (_drei.Bildpunkt(mitte.X, mitte.Y) is { } b)
                {
                    _drei.Druecken(new DreiAblauf.Druck(1, b.X, b.Y, true));
                    _drei.Loslassen(1, b.X, b.Y);
                }
                _bauSchritt = 4;
                _bauWarte = 0;
                return;
            case 4:
                if (++_bauWarte < 60)
                {
                    return;
                }
                Speichern(ordner, "4_auswahl.png");
                GD.Print("BAUPROBE Auswahl " + _ablauf.Auswahl);
                if (Jahreszeit() != Ansicht3D.Einstellung.Grenzen.Jahreszeit || Fest() != Ansicht3D.Einstellung.Grenzen.Fest)
                {
                    // „Grenzen messen“ startete hier neu (Winter, Weihnachten): die Probe endet, Bild 5 nur mit --jahreszeit/--fest
                    GD.Print("BAUPROBE Grenzen nur mit Winter und Weihnachten");
                    GodotEnde.Beenden(GetTree(), 0);
                    return;
                }
                _bauSchritt = 5;
                _bauWarte = 0;
                _ = GrenzenMessenAsync();
                return;
            case 5:
                // „Grenzen messen“ fertig, linke Leiste ganz nach unten (Gebaeude, Blueprints)
                if (GrenzenDraussen is null && ++_bauWarte < 600)
                {
                    return;
                }
                if (_links.GetChild(0) is ScrollContainer rollen)
                {
                    rollen.ScrollVertical = 100000;
                }
                _bauSchritt = 6;
                _bauWarte = 0;
                return;
            case 6:
                if (++_bauWarte < 30)
                {
                    return;
                }
                Speichern(ordner, "5_grenzen.png");
                GD.Print("BAUPROBE Grenzen " + GrenzenDraussen + " " + _grenzText.Text);
                GodotEnde.Beenden(GetTree(), ZaehlungPasst() ? 0 : 1);
                return;
        }
    }

    /// <summary>S 0.84.0 (Gegenliste der alten 3D-Ansicht „Zaehlung = Bild“): was das Bild wirklich zeichnet, gegen die Zahl, mit der
    /// die Grenzen auf der Karte rechnen (<see cref="GrenzenLive"/>, Gesamtansicht). Gezeichnet darf nie mehr sein als gezaehlt.</summary>
    private bool ZaehlungPasst()
    {
        if (_projekt is not { } p || GrenzenDraussen is not { } g)
        {
            return true;
        }
        var soll = GrenzenLive.Fuer(p.Stand(), p.Daten).Gesamt;
        var passt = g.Dreiecke <= soll.Dreiecke && g.Aufrufe <= soll.Aufrufe;
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"BAUPROBE Zaehlung: gezeichnet {g.Dreiecke}/{g.Aufrufe}, gezaehlt {soll.Dreiecke}/{soll.Aufrufe}, {(passt ? "passt" : "MEHR GEZEICHNET ALS GEZAEHLT")}"));
        return passt;
    }

    private void Speichern(string ordner, string name) => GetViewport().GetTexture().GetImage().SavePng(Path.Combine(ordner, name));
}
