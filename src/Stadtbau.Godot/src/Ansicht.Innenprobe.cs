using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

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
/// Mit <c>--innenprobe-zweimal</c> danach zurueck zur Stadt und derselbe Raum noch einmal ganz neu (Zeile „zweites Oeffnen“).
/// Mit <c>--innenprobe-leisten</c> danach ein Bild mit Leisten und Auswahl fuer Chat (<c>i3_leisten.png</c>).
/// </summary>
public partial class Ansicht
{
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
                    GetTree().Quit(0);
                    return;
                }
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
                    GetTree().Quit(0);
                    return;
                }
                IpWeiter();
                return;
            case 10 when InnenRuhig && IpGewartet(30):
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"INNENPROBE zweites Oeffnen {InnenMs:0} ms"));
                GetTree().Quit(0);
                return;
            case 3 when IpGewartet(30):
                // die gesetzte Stelle wieder waehlen (Auswahl rechts, Kasten im Bild)
                _innenGrund?.Waehlen(_ipStelle);
                IpWeiter();
                return;
            case 4 when IpGewartet(60):
                Speichern(ordner, "i3_leisten.png");
                GD.Print("INNENPROBE Bilder mit Leisten fertig");
                GetTree().Quit(0);
                return;
        }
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
        GetTree().Quit(1);
    }
}
