using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.83.0 Schritt 2: Probe des Editors „Gebäude entwerfen“ im echten Godot (<c>--entwurfprobe &lt;ordner&gt;</c>, Stadt egal).
/// Oeffnet den Editor, setzt mit einem Mausklick ueber <see cref="EntwurfDreiAblauf"/> eine Tuer (als Eingang) (wie ein Mensch), wartet auf die
/// neue Vorschau (<c>e1_nach_aenderung.png</c>), speichert den Entwurf als Blueprint, geht zurueck zur Stadt, oeffnet den Blueprint
/// frisch (<c>e2_frisch.png</c>). Beide Bilder muessen gleich sein (0 Bildpunkte), das leere Raster (<c>e0_leer.png</c>) anders.
/// Gegenprobe <c>--entwurfprobe-ohne-neubau</c>: nach dem Klick baut die Vorschau nicht neu (Bild 1 zeigt das leere Raster, rot).
/// Mit <c>--entwurfprobe-farbe</c> danach (Weisung P12-1008): Wand neben die Tuer (<c>e6a_wand.png</c>), Fassade rot, Bild <c>e6_farbe.png</c>, als Blueprint gespeichert und frisch
/// geoeffnet <c>e7_farbe_frisch.png</c>: gleich (0 Bildpunkte), e6 anders als e2; Gegenprobe <c>--entwurfprobe-farbe-ohne-neubau</c>
/// (Vorschau baut nach der Farbe nicht neu, wie das bisherige Werkzeug): e6 gleich e6a, e6 gegen e7 rot.
/// Mit <c>--entwurfprobe-leisten</c> danach Bilder mit Leisten fuer Chat (Schatten, Auswahl, Nacht).
/// </summary>
public partial class Ansicht
{
    private static string? EntwurfprobeOrdner => Wert("--entwurfprobe");

    private int _ep = -1, _epWarte;
    private string? _epTeil;
    private bool _epGanz;

    private static double EntwurfprobeTakt(double delta) => EntwurfprobeOrdner is null ? delta : 1.0 / 60;

    /// <summary>Vorschau fertig gebaut und kein Bau mehr offen?</summary>
    private bool EntwurfRuhig => _entwurf is not null && _entwurfBau is null && _entwurfGebaut == _entwurfStand && _k is not null;

    private bool Gewartet(int bilder) => ++_epWarte >= bilder;

    private void EntwurfprobeSchritt()
    {
        if (EntwurfprobeOrdner is not { } ordner || _d is null)
        {
            return;
        }
        _zeit = 0;
        if (_ep < 0)
        {
            Directory.CreateDirectory(ordner);
            _ep = 0;
            _epWarte = 0;
        }
        var leisten = _ep is >= 6 and < 19;
        _oberflaeche.Visible = leisten;
        _zeichen.Visible = leisten;
        switch (_ep)
        {
            case 0 when _k is not null && Gewartet(120):
                EntwurfOeffnen(null);
                Weiter();
                return;
            case 1 when EntwurfRuhig && Gewartet(120):
                Speichern(ordner, "e0_leer.png");
                // erste Tuer der Gruppe Türen, Klick auf die Mitte des Felds (3, 3) im Bild
                _epTeil = EntwurfAblauf.TeileNachGruppen().First(g => g.Name == Texte.EntwurfGruppeTueren).Teile[0].Id;
                EntwurfTeilWaehlen(_epTeil);
                var mitte = new System.Numerics.Vector3(EntwurfAnsicht3D.Rand + (3.5f * Bauteile.Feld(false)), 0, EntwurfAnsicht3D.Rand + (3.5f * Bauteile.Feld(false)));
                var g = GetViewport().GetVisibleRect().Size;
                if (_k!.Bildpunkt(mitte, g.X, g.Y) is not { } b)
                {
                    Fehler("Feld nicht im Bild");
                    return;
                }
                var vorher = _entwurf!.Entwurf.Teile.Count;
                _entwurfDrei!.Bewegen(1, b.X, b.Y, true);
                _entwurfDrei.Druecken(new DreiAblauf.Druck(1, b.X, b.Y, true));
                _entwurfDrei.Loslassen(1);
                if (_entwurf.Entwurf.Teile.Count != vorher + 1)
                {
                    Fehler("keine Tuer gesetzt");
                    return;
                }
                // die Tuer als Eingang (ohne Eingang laesst sich das Gebaeude nicht speichern)
                _entwurf.EingangFestlegen(_entwurf.Auswahl);
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"ENTWURFPROBE Tuer {_epTeil} gesetzt bei {b.X:0} {b.Y:0}, Eingang {_entwurf.Entwurf.Eingaenge.Count}"));
                if (AlleArgs().Contains("--entwurfprobe-ohne-neubau"))
                {
                    // Gegenprobe: die Vorschau baut nicht neu
                    _entwurfBau = null;
                    _entwurfGebaut = _entwurfStand;
                }
                EntwurfTeilWaehlen(null);
                Weiter();
                return;
            case 2 when EntwurfRuhig && Gewartet(60):
                _entwurfDrei!.GanzZeigen();
                Weiter();
                return;
            case 3 when Gewartet(120):
                Speichern(ordner, "e1_nach_aenderung.png");
                if (EntwurfSpeichern("Entwurfprobe") is { } grund)
                {
                    Fehler("Speichern: " + grund);
                    return;
                }
                EntwurfSchliessen();
                Weiter();
                return;
            case 4 when Gewartet(60):
                var bp = EntwurfAblauf.EigeneBlueprints(_ordner).FirstOrDefault(x => x.Name == "Entwurfprobe");
                if (bp is null)
                {
                    Fehler("Blueprint nicht gefunden");
                    return;
                }
                EntwurfOeffnen(bp);
                Weiter();
                return;
            case 5 when EntwurfRuhig && Gewartet(180):
                Speichern(ordner, "e2_frisch.png");
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"ENTWURFPROBE OK Teile {_entwurf!.Entwurf.Teile.Count}, Vorschau {EntwurfMs:0} ms"));
                if (AlleArgs().Contains("--entwurfprobe-farbe"))
                {
                    // P12-1008: die Vorschau uebernimmt eine Farbaenderung. Die Fassade faerbt nur Wandteile: erst eine Wand neben die Tuer
                    var wand = EntwurfAblauf.TeileNachGruppen().First(g => g.Name == Texte.EntwurfGruppeWaende).Teile[0].Id;
                    _entwurf!.TeilSetzen(wand);
                    var feldTuer = _entwurf.Entwurf.Teile[0];
                    if (_entwurf.SetzenAn(feldTuer.X + 1, feldTuer.Y) < 0)
                    {
                        Fehler("keine Wand gesetzt");
                        return;
                    }
                    _entwurf.TeilSetzen(null);
                    _ep = 19;
                    _epWarte = 0;
                    return;
                }
                if (!AlleArgs().Contains("--entwurfprobe-leisten"))
                {
                    GetTree().Quit(0);
                    return;
                }
                // Schatten einer Tuer neben der gesetzten (Maus schwebt)
                EntwurfTeilWaehlen(_epTeil);
                var feld = new System.Numerics.Vector3(EntwurfAnsicht3D.Rand + (5.5f * Bauteile.Feld(false)), 0, EntwurfAnsicht3D.Rand + (3.5f * Bauteile.Feld(false)));
                var gr = GetViewport().GetVisibleRect().Size;
                if (_k!.Bildpunkt(feld, gr.X, gr.Y) is { } s)
                {
                    _entwurfDrei!.Bewegen(1, s.X, s.Y, true);
                }
                Weiter();
                return;
            case 19 when EntwurfRuhig && Gewartet(120):
                if (!_epGanz)
                {
                    // dieselbe Kamera wie beim frischen Oeffnen (ganz zeigen)
                    _entwurfDrei!.GanzZeigen();
                    _epGanz = true;
                    _epWarte = 0;
                    return;
                }
                Speichern(ordner, "e6a_wand.png");
                _farbTeil = Gebaeudefarben.Teile[0];
                FarbeWaehlen(Gebaeudefarben.Feste[3].Wert);
                GD.Print("ENTWURFPROBE Farbe gesetzt: " + string.Join(", ", _entwurf!.Entwurf.Farben.Select(f => f.Key + "=" + f.Value)));
                if (AlleArgs().Contains("--entwurfprobe-farbe-ohne-neubau"))
                {
                    // Gegenprobe: die Vorschau baut nach der Farbaenderung nicht neu (wie das bisherige Werkzeug)
                    _entwurfBau = null;
                    _entwurfGebaut = _entwurfStand;
                }
                Weiter();
                return;
            case 20 when EntwurfRuhig && Gewartet(120):
                Speichern(ordner, "e6_farbe.png");
                if (EntwurfSpeichern("Entwurfprobe Farbe") is { } grundFarbe)
                {
                    Fehler("Speichern mit Farbe: " + grundFarbe);
                    return;
                }
                EntwurfSchliessen();
                Weiter();
                return;
            case 21 when Gewartet(60):
                if (EntwurfAblauf.EigeneBlueprints(_ordner).FirstOrDefault(x => x.Name == "Entwurfprobe Farbe") is not { } bpFarbe)
                {
                    Fehler("Blueprint mit Farbe nicht gefunden");
                    return;
                }
                EntwurfOeffnen(bpFarbe);
                Weiter();
                return;
            case 22 when EntwurfRuhig && Gewartet(180):
                Speichern(ordner, "e7_farbe_frisch.png");
                GD.Print("ENTWURFPROBE OK Farbe");
                GetTree().Quit(0);
                return;
            case 6 when Gewartet(60):
                Speichern(ordner, "e3_schatten.png");
                GD.Print("ENTWURFPROBE Schatten " + _entwurfDrei!.SchattenText);
                EntwurfTeilWaehlen(null);
                _entwurf!.Waehlen(0);
                Weiter();
                return;
            case 7 when Gewartet(60):
                Speichern(ordner, "e4_auswahl.png");
                _epTagBild = GetViewport().GetTexture().GetImage();
                _entwurfNachtKnopf.ButtonPressed = true;
                Weiter();
                return;
            case 8 when Gewartet(60):
                Speichern(ordner, "e5_nacht.png");
                // Weisung P12-1009 F4: die Leisten haengen nicht vom Szenenlicht ab (Tag = Nacht in allen Leisten, nur der
                // Nacht-Haken selbst darf sich aendern). Gegenprobe: mit --leisten-durchsichtig (Standard-Thema) rot.
                var leistenAnders = LeistenUnterschied(_epTagBild!, GetViewport().GetTexture().GetImage(),
                    [_kopf, _entwurfLinks, _entwurfOben, _entwurfRechts, _entwurfKamera], _entwurfNachtKnopf);
                GD.Print($"ENTWURFPROBE LEISTEN Tag=Nacht {leistenAnders} Bildpunkte verschieden");
                if (leistenAnders != 0)
                {
                    GD.PrintErr("ENTWURFPROBE FEHLER: Leisten aendern sich mit dem Szenenlicht");
                    GetTree().Quit(1);
                    return;
                }
                GD.Print("ENTWURFPROBE Bilder mit Leisten fertig");
                GetTree().Quit(0);
                return;
        }
    }

    private void Weiter()
    {
        _ep++;
        _epWarte = 0;
    }

    private void Fehler(string text)
    {
        GD.PrintErr("ENTWURFPROBE FEHLER " + text);
        GetTree().Quit(1);
    }

    private Image? _epTagBild;

    /// <summary>Bildpunkte, die sich in den Rechtecken der Leisten zwischen zwei Bildern unterscheiden (ohne das Rechteck
    /// <paramref name="ausser"/>).</summary>
    private static int LeistenUnterschied(Image a, Image b, Control[] leisten, Control ausser)
    {
        var weg = ausser.GetGlobalRect();
        var n = 0;
        foreach (var l in leisten)
        {
            if (!l.Visible)
            {
                continue;
            }
            var r = l.GetGlobalRect();
            var x1 = Math.Min((int)r.End.X, a.GetWidth());
            var y1 = Math.Min((int)r.End.Y, a.GetHeight());
            for (var y = Math.Max(0, (int)r.Position.Y); y < y1; y++)
            {
                for (var x = Math.Max(0, (int)r.Position.X); x < x1; x++)
                {
                    if (!weg.HasPoint(new Vector2(x + 0.5f, y + 0.5f)) && a.GetPixel(x, y) != b.GetPixel(x, y))
                    {
                        n++;
                    }
                }
            }
        }
        return n;
    }
}
