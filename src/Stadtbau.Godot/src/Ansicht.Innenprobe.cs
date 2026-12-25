using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Lernplattform.GodotEngine;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.83.0 Schritt 3 (WG-08 Abschnitt 3, "Bild nach Aenderung = Bild nach frischem Oeffnen"): Probe des Innenraums in 3D im echten Godot.
/// <c>--innenprobe &lt;ordner&gt;</c> ohne <c>--projekt</c>: legt im Datenordner ein neues Projekt aus Stadt 1 an, oeffnet den ersten
/// Innenraum, der sich in 3D oeffnen und bearbeiten laesst (kein Spiel-Raum), speichert das Bild <c>i0_vorher.png</c>, waehlt das erste
/// Stueck des Katalogs und setzt es mit einem Mausklick ueber <see cref="InnenDreiAblauf"/> (wie ein Mensch) auf die erste freie Stelle
/// am Boden, wartet auf den Neubau des Raums (<c>i1_nach_aenderung.png</c>) und speichert das Projekt. Mit
/// <c>--projekt &lt;datei&gt; --innenprobe &lt;ordner&gt; --innenprobe-frisch</c>: derselbe Raum frisch geoeffnet (<c>i2_frisch.png</c>).
/// Bild 1 und 2 muessen gleich sein (0 Bildpunkte), Bild 0 anders. Gegenprobe <c>--innenprobe-ohne-neubau</c>: nach dem Klick baut der
/// Raum nicht neu (Bild 1 zeigt den alten Stand, rot). Die Bilder zeigen nur die Bildflaeche (ohne Leisten).
/// Mit <c>--innenprobe-zweimal</c> danach zurueck zur Stadt und derselbe Raum noch einmal ganz neu (Zeile „zweites Oeffnen“),
/// dann das Moebel verschieben, drehen und loeschen (Zeilen „Moebel …“).
/// Mit <c>--innenprobe-leisten</c> danach ein Bild mit Leisten und Auswahl fuer Chat (<c>i3_leisten.png</c>).
/// S 0.84.0: <c>--innenprobe-spielraeume</c> oeffnet statt dessen jeden Raum des Spiels einmal (Bilder <c>s00_….png</c>); Fehler =
/// ein Raum baut nicht, zeigt keine Waende oder laesst sich hier bearbeiten.
/// </summary>
public partial class Ansicht
{
    private static bool InnenprobeSpielraeume => AlleArgs().Contains("--innenprobe-spielraeume");

    private List<SpielRaeume.Raum>? _ipRaeume;
    private int _ipRaum;

    private static string? InnenprobeOrdner => Wert("--innenprobe");

    private static bool InnenprobeFrisch => AlleArgs().Contains("--innenprobe-frisch");

    private int _ip = -1, _ipWarte;
    private int _ipSchritte;
    private Stelle? _ipStelle;

    private static double InnenprobeTakt(double delta) => InnenprobeOrdner is null ? delta : 1.0 / 60;

    /// <summary>Raum gebaut, kein Bau mehr offen?</summary>
    private bool InnenRuhig => _innenOrt is not null && _innenBau is null && _innenGebaut == _innenWunsch && _innenAnsicht is not null;

    private bool IpGewartet(int bilder) => ++_ipWarte >= bilder;

    private void IpWeiter()
    {
        _ip++;
        _ipWarte = 0;
    }

    private void InnenprobeSchritt()
    {
        if (InnenprobeOrdner is not { } ordner || _d is null || _projekt is not { } p)
        {
            return;
        }
        _zeit = 0;
        if (_ip < 0)
        {
            Directory.CreateDirectory(ordner);
            _ip = 0;
            _ipWarte = 0;
        }
        if (InnenprobeSpielraeume)
        {
            SpielraeumeSchritt(ordner, p);
            return;
        }
        var leisten = _ip >= 4;
        _oberflaeche.Visible = leisten;
        _zeichen.Visible = leisten;
        var ortDatei = Path.Combine(ordner, "ort.txt");
        switch (_ip)
        {
            case 0 when _k is not null && _neubau is null && IpGewartet(120):
                var ort = InnenprobeFrisch && File.Exists(ortDatei)
                    ? File.ReadAllText(ortDatei).Trim()
                    : p.Innenorte.FirstOrDefault(o => Innen3D.Nicht(o) is null && !SpielRaeume.Ist(o));
                if (ort is null)
                {
                    InnenFehler("kein Innenraum zum Bearbeiten");
                    return;
                }
                File.WriteAllText(ortDatei, ort);
                InnenOeffnen(ort);
                GD.Print("INNENPROBE Ort " + ort);
                IpWeiter();
                return;
            case 1 when InnenRuhig && IpGewartet(120):
                if (InnenprobeFrisch)
                {
                    Speichern(ordner, "i2_frisch.png");
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"INNENPROBE OK frisch, Raum {InnenMs:0} ms"));
                    GodotEnde.Beenden(GetTree(), 0);
                    return;
                }
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"INNENPROBE erstes Oeffnen {InnenMs:0} ms"));
                Speichern(ordner, "i0_vorher.png");
                if (!InnenSetzenPerKlick(p))
                {
                    return;
                }
                IpWeiter();
                return;
            case 2 when InnenRuhig && IpGewartet(120):
                Speichern(ordner, "i1_nach_aenderung.png");
                p.Speichern(vonHand: true);
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"INNENPROBE OK Projekt {p.Datei}, Raum nach Aenderung {InnenMs:0} ms"));
                if (AlleArgs().Contains("--innenprobe-zweimal"))
                {
                    // Messung: derselbe Raum noch einmal ganz neu (zurueck zur Stadt, wieder oeffnen, ohne gebauten Stand)
                    var ortJetzt = _innenOrt!;
                    InnenSchliessen();
                    InnenOeffnen(ortJetzt);
                    _ip = 10;
                    _ipWarte = 0;
                    return;
                }
                if (!AlleArgs().Contains("--innenprobe-leisten"))
                {
                    GodotEnde.Beenden(GetTree(), 0);
                    return;
                }
                IpWeiter();
                return;
            case 10 when InnenRuhig && IpGewartet(30):
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"INNENPROBE zweites Oeffnen {InnenMs:0} ms"));
                IpMoebel(p, g => g.VerschiebenUm(0.5, 0));
                return;
            case 11 or 12 or 13 when InnenRuhig && IpGewartet(30):
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"INNENPROBE Moebel {(_ip == 11 ? "verschieben" : _ip == 12 ? "drehen" : "loeschen")} {InnenMs:0} ms"));
                if (_ip == 13)
                {
                    GodotEnde.Beenden(GetTree(), 0);
                    return;
                }
                IpMoebel(p, _ip == 11 ? g => g.Drehen() : g => g.Loeschen());
                return;
            case 3 when IpGewartet(30):
                // die gesetzte Stelle wieder waehlen (Auswahl rechts, Kasten im Bild)
                _innenGrund?.Waehlen(_ipStelle);
                IpWeiter();
                return;
            case 4 when IpGewartet(60):
                Speichern(ordner, "i3_leisten.png");
                GD.Print("INNENPROBE Bilder mit Leisten fertig");
                GodotEnde.Beenden(GetTree(), 0);
                return;
        }
    }

    /// <summary>Das gesetzte Moebel waehlen und aendern (S 0.84.0: verschieben, drehen, loeschen wie bis S 0.83.0 im Start-Test); ohne
    /// neuen Schritt im Verlauf ist die Probe rot.</summary>
    private void IpMoebel(Projekt p, Action<InnenAblauf> aendern)
    {
        var vorher = p.SchritteZurueck;
        if (_innenGrund is { } g)
        {
            g.Waehlen(_ipStelle);
            aendern(g);
        }
        if (p.SchritteZurueck != vorher + 1)
        {
            InnenFehler(string.Create(CultureInfo.InvariantCulture, $"Moebel nicht geaendert (Schritt {_ip}), Auswahl {_innenGrund?.Auswahl}"));
            return;
        }
        _ipStelle = _innenGrund!.Auswahl ?? _ipStelle;
        IpWeiter();
    }

    /// <summary>Je Raum des Spiels: oeffnen, warten bis er steht, Bild mit Leisten, zurueck zur Stadt.</summary>
    private void SpielraeumeSchritt(string ordner, Projekt p)
    {
        _ipRaeume ??= p.SpielRaeumeListe();
        if (_ip == 0)
        {
            if (_k is null || _neubau is not null || !IpGewartet(_ipRaum == 0 ? 120 : 5))
            {
                return;
            }
            if (_ipRaum >= _ipRaeume.Count)
            {
                GD.Print($"INNENPROBE OK {_ipRaeume.Count} Raeume des Spiels");
                GodotEnde.Beenden(GetTree(), _ipRaeume.Count > 0 ? 0 : 1);
                return;
            }
            InnenOeffnen(_ipRaeume[_ipRaum].Schluessel);
            if (!InnenOffen)
            {
                InnenFehler("Raum des Spiels nicht offen: " + _ipRaeume[_ipRaum].Schluessel);
                return;
            }
            IpWeiter();
            return;
        }
        if (!InnenRuhig)
        {
            if (++_ipWarte > 6000)
            {
                InnenFehler("Raum des Spiels nicht gebaut: " + _innenOrt + " " + _innenStatus.Text);
            }
            return;
        }
        if (++_ipSchritte < 30)
        {
            return;
        }
        var raum = _ipRaeume[_ipRaum];
        if (_innenWaende.Count == 0 || _innenLinks.Visible || _innenRechts.Visible || !_innenKamera.Visible || _innenBedienung.Text != Texte.SpielRaum3DTipp)
        {
            InnenFehler($"Raum des Spiels {raum.Schluessel}: Waende {_innenWaende.Count}, Katalog {_innenLinks.Visible}, Auswahl {_innenRechts.Visible}");
            return;
        }
        Speichern(ordner, string.Create(CultureInfo.InvariantCulture, $"s{_ipRaum:00}_{string.Join("_", raum.Schluessel.Split(':', '@', '/'))}.png"));
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"INNENPROBE Raum {raum.Schluessel} ({raum.Gruppe}: {raum.Name}) {InnenMs:0} ms, Waende {_innenWaende.Count}"));
        InnenSchliessen();
        _ipRaum++;
        _ipSchritte = 0;
        _ip = 0;
        _ipWarte = 0;
    }

    /// <summary>Erstes Stueck des Katalogs per Klick auf die erste freie Stelle am Boden (Raster 12 Bildpunkte) setzen.</summary>
    private bool InnenSetzenPerKlick(Projekt p)
    {
        if (_innenGrund is not { } g || _innenDrei is not { } d || _kInnen is not { } k || _innenOrt is not { } ort)
        {
            InnenFehler("Innenraum nicht offen");
            return false;
        }
        // Weisung P12-1009 F6: ein kleines Stueck (Pflanze) an die freie Bodenstelle, die der Bildmitte am naechsten liegt und um die
        // herum (+-40 Bildpunkte) kein Moebel getroffen wird; vorher lag das 3 m lange Absperrband ueber dem Bett am Bildrand
        var typ = InnenKatalog.Teile.FirstOrDefault(t => t.Typ == "pflanze")?.Typ ?? InnenKatalog.Teile[0].Typ;
        var groesse = GetViewport().GetVisibleRect().Size;
        _ipSchritte = p.SchritteZurueck;
        var gesetzt = false;
        var punkte = new List<Vector2>();
        for (var y = 100f; y < groesse.Y - 100; y += 12)
        {
            for (var x = 340f; x < groesse.X - 340; x += 12)
            {
                punkte.Add(new Vector2(x, y));
            }
        }
        var mitte = groesse / 2;
        foreach (var pt in punkte.OrderBy(q => q.DistanceSquaredTo(mitte)))
        {
            if (gesetzt)
            {
                break;
            }
            var (x, y) = (pt.X, pt.Y);
            {
                var frei = true;
                for (var dy = -40; dy <= 40 && frei; dy += 20)
                {
                    for (var dx = -40; dx <= 40 && frei; dx += 20)
                    {
                        frei = d.TrefferAn(new Punkt(x + dx, y + dy)) is null
                            && k.Boden(x + dx, y + dy, groesse.X, groesse.Y) is { } b
                            && Bearbeitung.BereichBei(p.Grundriss(ort), b.X, b.Y) is not null;
                    }
                }
                if (!frei)
                {
                    continue;
                }
                InnenSetzenWaehlen(typ);
                d.Bewegen(1, x, y, true);
                d.Druecken(new DreiAblauf.Druck(1, x, y, true));
                d.Loslassen(1);
                if (p.SchritteZurueck != _ipSchritte)
                {
                    gesetzt = true;
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"INNENPROBE {typ} gesetzt bei {x:0} {y:0}"));
                }
            }
        }
        InnenSetzenWaehlen(null);
        if (!gesetzt)
        {
            InnenFehler("keine freie Stelle fuer " + typ);
            return false;
        }
        _ipStelle = g.Auswahl;
        g.Waehlen(null);
        if (AlleArgs().Contains("--innenprobe-ohne-neubau"))
        {
            // Gegenprobe: der Raum baut nicht neu
            _innenBau = null;
            _innenGebaut = _innenWunsch;
        }
        return true;
    }

    private void InnenFehler(string text)
    {
        GD.PrintErr("INNENPROBE FEHLER " + text);
        GodotEnde.Beenden(GetTree(), 1);
    }
}
