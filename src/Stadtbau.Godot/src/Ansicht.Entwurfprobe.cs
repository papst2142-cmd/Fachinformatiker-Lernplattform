using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.GodotSpiel;
using Stadtbau.Core;
using Lernplattform.GodotEngine;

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
/// Weisung P12-1010: vorher eine Wand neben die Tuer (zwei Teile); der Schatten liegt schraeg vor der Tuer ganz frei und rot, seine
/// Farbe wird gegen das Rot der Schatten gemessen (N3, Gegenprobe <c>--entwurfprobe-schatten-alt</c>: alter Platz unter der rechten
/// Leiste, rot); der Umriss der Tuer = Kasten der Tuer und kleiner als das ganze Gebaeude (N1).
/// </summary>
public partial class Ansicht
{
    private static string? EntwurfprobeOrdner => Wert("--entwurfprobe");

    private int _ep = -1, _epWarte;
    private string? _epTeil;
    private bool _epGanz;

    private static double EntwurfprobeTakt(double delta) => EntwurfprobeOrdner is null ? delta : 1.0 / 60;

    /// <summary>Vorschau fertig gebaut und kein Bau mehr offen?</summary>
    private bool EntwurfRuhig => _entwurf is not null && _entwurfBau is null && _entwurfGebaut == _entwurfStand && _k is not null && _entwurfBytes.Count == 0;

    private bool Gewartet(int bilder) => ++_epWarte >= bilder;

    private void EntwurfprobeSchritt()
    {
        if (EntwurfprobeOrdner is not { } ordner || _d is null)
        {
            return;
        }
        _zeit = 0;
        EntwurfBytesAbholen();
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
                    EntwurfprobeEnde();
                    return;
                }
                // Weisung P12-1010 N1: eine Wand neben die Tuer, damit das Gebaeude aus zwei Teilen besteht (sonst ist der Umriss des
                // gewaehlten Teils zugleich der Umriss des ganzen Gebaeudes)
                var wandL = EntwurfAblauf.TeileNachGruppen().First(g => g.Name == Texte.EntwurfGruppeWaende).Teile[0].Id;
                _entwurf!.TeilSetzen(wandL);
                var tuerL = _entwurf.Entwurf.Teile[0];
                if (_entwurf.SetzenAn(tuerL.X + 1, tuerL.Y) < 0)
                {
                    Fehler("keine Wand neben der Tuer gesetzt");
                    return;
                }
                _entwurf.TeilSetzen(null);
                // P12-1020 (selbst gefunden): eigene Nummer 30; vorher 22 wie der letzte Schritt der Farbprobe, darum lief
                // --entwurfprobe-farbe nach e6 in die Leisten-Bilder und e7 (frisch geoeffnet) wurde nie verglichen
                _ep = 30;
                _epWarte = 0;
                return;
            case 30 when EntwurfRuhig && Gewartet(120):
            {
                // Weisung P12-1010 N3: Schatten einer Tuer schraeg links vor der Tuer (Maus schwebt): geht nicht (rot) und liegt ganz
                // frei; Gegenprobe --entwurfprobe-schatten-alt: das bisherige Feld rechts (zur Haelfte unter der rechten Leiste, rot)
                _epOhneSchatten = GetViewport().GetTexture().GetImage();
                EntwurfTeilWaehlen(_epTeil);
                var tuerS = _entwurf!.Entwurf.Teile[0];
                var (fx, fy) = AlleArgs().Contains("--entwurfprobe-schatten-alt") ? (5.5f, 3.5f) : (tuerS.X - 0.5f, tuerS.Y + 1.5f);
                var feld = new System.Numerics.Vector3(EntwurfAnsicht3D.Rand + (fx * Bauteile.Feld(false)), 0, EntwurfAnsicht3D.Rand + (fy * Bauteile.Feld(false)));
                var gr = GetViewport().GetVisibleRect().Size;
                if (_k!.Bildpunkt(feld, gr.X, gr.Y) is { } s)
                {
                    _entwurfDrei!.Bewegen(1, s.X, s.Y, true);
                }
                _ep = 6;
                _epWarte = 0;
                return;
            }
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
                EntwurfprobeEnde();
                return;
            case 6 when Gewartet(60):
                Speichern(ordner, "e3_schatten.png");
                GD.Print("ENTWURFPROBE Schatten " + _entwurfDrei!.SchattenText);
                if (SchattenPruefen() is { } schattenFehler)
                {
                    Fehler(schattenFehler);
                    return;
                }
                EntwurfTeilWaehlen(null);
                _entwurf!.Waehlen(0);
                Weiter();
                return;
            case 7 when Gewartet(60):
                Speichern(ordner, "e4_auswahl.png");
                if (UmrissPruefen() is { } umrissFehler)
                {
                    Fehler(umrissFehler);
                    return;
                }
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
                    GodotEnde.Beenden(GetTree(), 1);
                    return;
                }
                GD.Print("ENTWURFPROBE Bilder mit Leisten fertig");
                EntwurfprobeEnde();
                return;
        }
    }

    // ---- P12-1020 B4: Bytes der Vorschau gegen eine frische Rechnung ------------------------------------

    private readonly List<Task<string>> _entwurfBytes = [];
    private StadtFassung? _entwurfVorige;
    private int _entwurfBytesGleich, _entwurfBytesUngleich;

    /// <summary>Gegenprobe <c>--entwurfprobe-bytes-gegenprobe</c>: vergleicht mit der frischen Rechnung des VORIGEN Stands (so saehe
    /// ein Vorrat aus, der die Aenderung verpasst): muss ungleich sein, sonst sieht der Vergleich nichts.</summary>
    private static bool EntwurfBytesGegenprobe => AlleArgs().Contains("--entwurfprobe-bytes-gegenprobe");

    /// <summary>In der Entwurfprobe nach jedem Bau der Vorschau: dieselbe Entwurfs-Stadt frisch ohne Vorrat rechnen (eigene Rechnung,
    /// nie derselbe Vorrat) und Netze, Saetze, Licht, Stadtteile und Laufraster vergleichen (Zeile <c>ENTWURF BYTES</c>).</summary>
    private void EntwurfBytesPruefen(Stadtdaten d, StadtFassung fassung)
    {
        var vorige = _entwurfVorige;
        _entwurfVorige = fassung;
        if (EntwurfprobeOrdner is null || (EntwurfBytesGegenprobe ? vorige : fassung) is not { } gegen)
        {
            return;
        }
        _entwurfBytes.Add(Task.Run(() =>
        {
            var frisch = StadtRechnen.Rechnen(Quelle.Lesen, _ => { }, true, true, null, Lernplattform.Core.Spiel.Jahreszeit.Sommer, gegen, _ => { }, grafikDazu: GrafikDazu(gegen));
            return Unterschied(d, frisch);
        }));
    }

    private void EntwurfBytesAbholen()
    {
        // in der Reihenfolge der Bauten (jeder Bau bekommt seinen Vergleich, auch wenn der vorige noch rechnet)
        while (_entwurfBytes.Count > 0 && _entwurfBytes[0].IsCompleted)
        {
            var t = _entwurfBytes[0];
            _entwurfBytes.RemoveAt(0);
            EntwurfBytesZeile(t);
        }
    }

    private void EntwurfBytesZeile(Task<string> t)
    {
        var u = t.IsFaulted ? "Fehler " + t.Exception?.GetBaseException().Message : t.Result;
        if (u.Length == 0)
        {
            _entwurfBytesGleich++;
        }
        else
        {
            _entwurfBytesUngleich++;
        }
        GD.Print("ENTWURF BYTES " + (u.Length == 0 ? "gleich" : "UNGLEICH: " + u) + (EntwurfBytesGegenprobe ? " (Gegenprobe gegen den vorigen Stand)" : ""));
    }

    /// <summary>Ende der Entwurfprobe: Zusammenfassung der Bytes; ungleich = rot (Gegenprobe: alle gleich = rot).</summary>
    private void EntwurfprobeEnde()
    {
        var rot = EntwurfBytesGegenprobe ? _entwurfBytesUngleich == 0 : _entwurfBytesUngleich > 0 || _entwurfBytesGleich == 0;
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"ENTWURF BYTES ERGEBNIS {_entwurfBytesGleich + _entwurfBytesUngleich} Vergleiche, gleich {_entwurfBytesGleich}, ungleich {_entwurfBytesUngleich}{(EntwurfOhneVorrat ? " (ohne Vorrat)" : "")}{(rot ? " ROT" : "")}"));
        GodotEnde.Beenden(GetTree(), rot ? 1 : 0);
    }

    private void Weiter()
    {
        _ep++;
        _epWarte = 0;
    }

    private void Fehler(string text)
    {
        GD.PrintErr("ENTWURFPROBE FEHLER " + text);
        GodotEnde.Beenden(GetTree(), 1);
    }

    private Image? _epTagBild, _epOhneSchatten;

    /// <summary>Rechteck um Bildpunkte (links, oben, rechts, unten).</summary>
    private static Rect2 Rechteck(IEnumerable<Punkt> punkte)
    {
        var l = punkte.ToList();
        float x0 = (float)l.Min(p => p.X), y0 = (float)l.Min(p => p.Y), x1 = (float)l.Max(p => p.X), y1 = (float)l.Max(p => p.Y);
        return new Rect2(x0, y0, x1 - x0, y1 - y0);
    }

    private static string R(Rect2 r) => string.Create(CultureInfo.InvariantCulture, $"x {r.Position.X:0}-{r.End.X:0} y {r.Position.Y:0}-{r.End.Y:0}");

    /// <summary>Rechteck des Kastens eines Teils bzw. aller Teile im Bild (wie <see cref="EntwurfDreiAblauf.AuswahlKanten"/>).</summary>
    private Rect2? KastenRechteck(IEnumerable<Bauteile.Teil> teile)
    {
        var gr = GetViewport().GetVisibleRect().Size;
        var p = new List<Punkt>();
        foreach (var t in teile)
        {
            var (min, max) = EntwurfAnsicht3D.Kasten(t, _entwurf!.Entwurf.Halle);
            for (var i = 0; i < 8; i++)
            {
                var v = new System.Numerics.Vector3((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z);
                if (_k!.Bildpunkt(v, gr.X, gr.Y) is not { } b)
                {
                    return null;
                }
                p.Add(new Punkt(b.X, b.Y));
            }
        }
        return Rechteck(p);
    }

    /// <summary>
    /// Weisung P12-1010 N1: der weisse Umriss umrahmt nur das gewaehlte Teil. Gemessen: Rechteck der Umriss-Kanten = Rechteck des
    /// Kastens des Teils (auf 1 Bildpunkt), und bei mehr als einem Teil kleiner als das Rechteck des ganzen Gebaeudes. null = in Ordnung.
    /// </summary>
    private string? UmrissPruefen()
    {
        var kanten = _entwurfDrei!.AuswahlKanten();
        if (kanten.Count == 0 || _entwurf!.Auswahl < 0)
        {
            return "kein Umriss";
        }
        var umriss = Rechteck(kanten.SelectMany(k => new[] { k.A, k.B }));
        var teil = KastenRechteck([_entwurf.Entwurf.Teile[_entwurf.Auswahl]]);
        var ganz = KastenRechteck(_entwurf.Entwurf.Teile);
        if (teil is not { } t || ganz is not { } g)
        {
            return "Kasten nicht im Bild";
        }
        GD.Print($"ENTWURFPROBE UMRISS {R(umriss)}; Teil {_entwurf.Entwurf.Teile[_entwurf.Auswahl].Name} {R(t)}; ganzes Gebaeude ({_entwurf.Entwurf.Teile.Count} Teile) {R(g)}");
        if (Math.Abs(umriss.Position.X - t.Position.X) > 1 || Math.Abs(umriss.Position.Y - t.Position.Y) > 1 || Math.Abs(umriss.End.X - t.End.X) > 1
            || Math.Abs(umriss.End.Y - t.End.Y) > 1)
        {
            return "Umriss ist nicht das Rechteck des gewaehlten Teils";
        }
        if (_entwurf.Entwurf.Teile.Count > 1 && umriss.Size.X >= g.Size.X - 1)
        {
            return "Umriss umrahmt das ganze Gebaeude";
        }
        return null;
    }

    /// <summary>
    /// Weisung P12-1010 N3: der Schatten liegt ganz frei (keine Ecke unter einer Leiste), und seine Farbe ist das Rot der Schatten
    /// (#F87171 zu 55 %, wie Bauen und das bisherige Werkzeug) ueber dem Bild ohne Schatten (je Kanal hoechstens 3 daneben). null = in Ordnung.
    /// </summary>
    private string? SchattenPruefen()
    {
        if (_entwurfDrei!.SchattenVieleck() is not { } ecken || _epOhneSchatten is null)
        {
            return "kein Schatten";
        }
        var r = Rechteck(ecken);
        foreach (var l in new Control[] { _kopf, _entwurfLinks, _entwurfOben, _entwurfRechts, _entwurfKamera })
        {
            if (l.Visible && l.GetGlobalRect().Intersects(r))
            {
                return $"Schatten {R(r)} liegt unter einer Leiste ({l.Name} {R(l.GetGlobalRect())})";
            }
        }
        if (_entwurfDrei.Passt != false)
        {
            return "Schatten ist nicht rot";
        }
        // Mitte des Schattens: Bild mit Schatten gegen Rot ueber dem Bild ohne Schatten
        var mx = (int)(ecken.Average(p => p.X));
        var my = (int)(ecken.Average(p => p.Y));
        var mit = GetViewport().GetTexture().GetImage().GetPixel(mx, my);
        var ohne = _epOhneSchatten.GetPixel(mx, my);
        var soll = new Color((Rot.R * Rot.A) + (ohne.R * (1 - Rot.A)), (Rot.G * Rot.A) + (ohne.G * (1 - Rot.A)), (Rot.B * Rot.A) + (ohne.B * (1 - Rot.A)));
        static string F(Color c) => $"({c.R8},{c.G8},{c.B8})";
        GD.Print($"ENTWURFPROBE SCHATTEN {R(r)} frei; Mitte {mx} {my}: Bild {F(mit)}, darunter {F(ohne)}, Rot #F87171 zu 55 % darueber {F(soll)}");
        if (Math.Abs(mit.R8 - soll.R8) > 3 || Math.Abs(mit.G8 - soll.G8) > 3 || Math.Abs(mit.B8 - soll.B8) > 3)
        {
            return "Schattenfarbe ist nicht das Rot der Schatten";
        }
        return null;
    }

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
