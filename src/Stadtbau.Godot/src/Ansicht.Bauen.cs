using System.Diagnostics;
using System.Globalization;
using Godot;
using Lernplattform.Core.Stadtbau;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotSpiel;
using Stadtbau.Core;
using N = System.Numerics;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.83.0 Schritt 1 (Weisung P12-994/996/999, WG-08 Abschnitt 2): Bauen in 3D im Godot-Werkzeug. Maus und Finger gehen an
/// <see cref="DreiAblauf"/> (Stadtbau.Core, dieselbe Auswertung wie die bisherige 3D-Ansicht); jeder Schritt am Projekt laeuft ueber
/// <see cref="AussenAblauf"/> (dieselben Schritte wie die Draufsicht). Nach jeder Aenderung rechnet das Werkzeug die Stadt im Hintergrund
/// neu (dieselbe Rechnung wie beim Oeffnen, <see cref="StadtRechnen"/>) und baut sie dann in einem Bild neu auf
/// (<see cref="StadtBild.StadtAbbauen"/> + <see cref="StadtBild.Aufbauen"/>): das Bild gleicht dem Bild nach frischem Oeffnen der Datei;
/// die Kamera bleibt. Keine Figur (Nico 17.12.2026, P12-996): freie Kamera ueberall.
/// </summary>
public partial class Ansicht : IDreiBild
{
    /// <summary>
    /// S 0.83.0 (Weisung P12-1008, Fund der Farb-Probe des Entwurfs): Stuecke aus dem Katalog, die noch nicht ins Spiel eingebaut sind,
    /// und selbst gebaute Gebaeude zeichnet das Godot-Werkzeug wie die bisherige 3D-Ansicht (dieselben zwei Schritte wie
    /// <see cref="Ansicht3D.Bauen"/>); vorher zeigte es dafuer nur einen schlichten Block, Farben des Entwurfs waren nicht zu sehen.
    /// </summary>
    internal static Func<GrafikBibliothek, GrafikBibliothek> GrafikDazu(StadtFassung stand) =>
        g => Ansicht3D.MitGebaeuden(Katalog.Aktiv?.MitStuecken(g, stand) ?? g, stand) ?? g;

    private AussenAblauf _ablauf = new();

    /// <summary>S 0.83.0 (Weisung P12-1012): Vorrat zwischen den Rechnungen der Stadt dieses Projekts (Oeffnen und jede Aenderung).</summary>
    private StadtRechnen.Teilbau _teilbau = new();
    private DreiAblauf _drei = null!;
    private Zeichenflaeche _zeichen = null!;
    private Task<(Stadtdaten Daten, StadtSzene Szene)>? _neubau;
    private bool _neubauNoetig;
    private int _neubauJahreszeit = 1;
    private Stopwatch? _neubauUhr;

    /// <summary>Zeit vom letzten Schritt bis zum neu aufgebauten Bild in ms (Messung „3D nach Änderung“).</summary>
    private double _neubauMs = -1;

    /// <summary>P12-1012: Uhr des letzten Neubaus bis zum ersten gezeichneten Bild danach.</summary>
    private Stopwatch? _bildUhr;

    /// <summary>Anzahl Neubauten seit dem Oeffnen (Bauprobe).</summary>
    private int _neubauten;

    Kamera? IDreiBild.Kamera => _k;

    float IDreiBild.Breite => GetViewport().GetVisibleRect().Size.X;

    float IDreiBild.Hoehe => GetViewport().GetVisibleRect().Size.Y;

    IReadOnlyList<(N.Vector3 Min, N.Vector3 Max)>? IDreiBild.Haeuser => _szene?.Haeuser.Select(h => (h.Min, h.Max)).ToList();

    StadtSzene? IDreiBild.Szene => _szene;

    void IDreiBild.AnfordernBild()
    {
    }

    void IDreiBild.NeuZeichnen() => _zeichen?.QueueRedraw();

    void IDreiBild.FigurTippen(double x, double y)
    {
        // P12-996: im Godot-Werkzeug gibt es keine Figur ("Figur laufen lassen" ist die feste Ausnahme der Gegenliste)
    }

    private void BauenEinrichten()
    {
        if (_teil is null)
        {
            // Rueckruf aus dem Hintergrund (Pruefung des Schattens, Fassade der Tuer) auf den Faden der Oberflaeche
            _ablauf.Zurueck = a => Callable.From(a).CallDeferred();
            _ablauf.Gemeldet += Melden;
        }
        _drei = new DreiAblauf(_ablauf, this);
        // S 0.84.0 (GU-45j): das Vorrechnen der Fassade laeuft nie neben dem Neubau der Stadt
        _ablauf.VorrechnenNach = () => _neubau;
        _zeichen = new Zeichenflaeche { Zeichner = Zeichnen, MouseFilter = Control.MouseFilterEnum.Ignore };
        _zeichen.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var ebene = new CanvasLayer { Layer = 1 };
        AddChild(ebene);
        ebene.AddChild(_zeichen);
    }

    /// <summary>Ein Projekt ist offen: der Ablauf zeigt es, jede Aenderung baut die Stadt neu.</summary>
    private void BauenMitProjekt(Projekt p)
    {
        if (_teil is null)
        {
            _ablauf.Zeigen(p.NurLesen ? null : p);
        }
        if (!p.NurLesen)
        {
            p.Geaendert += NeubauAnstossen;
            p.Geaendert += InnenProjektGeaendert;
        }
        OrteFuellen();
        // S 0.84.0 (Fund der Fingerprobe): die Leisten sofort zeigen, nicht erst nach dem ersten Tipp in die Stadt
        LeistenZeigen();
    }

    /// <summary>Die offene Stadt: das Projekt mit allen Aenderungen oder die Fassung von Stadt 1 (nur ansehen).</summary>
    private StadtFassung StadtJetzt() => _projekt is { } p ? GodotAnsicht.Stadt(p) : GodotAnsicht.Fassung(Quelle.Lesen, _fassung!.Value);

    /// <summary>Eine Aenderung am Projekt: die Stadt im Hintergrund neu rechnen (laeuft schon eine Rechnung, danach noch einmal).</summary>
    private void NeubauAnstossen()
    {
        _neubauUhr ??= Stopwatch.StartNew();
        _drei.StandGeaendert();
        LeistenZeigen();
        if (_projekt?.SpeicherFehler is { } fehler)
        {
            Melden(Texte.AutoSpeichernFehler + fehler);
        }
        if (_ruht || _neubau is not null || _rechnen is not null || _d is null || (_projekt is null && _fassung is null))
        {
            _neubauNoetig = true;
            return;
        }
        _neubauNoetig = false;
        var fassung = StadtJetzt();
        var fest = Fest();
        var jahreszeit = Jahreszeit();
        var vorrat = _teilbau;
        _neubauJahreszeit = (int)jahreszeit;
        _neubau = Task.Run(() =>
        {
            StadtSzene? szene = null;
            Stadtdaten d;
            lock (vorrat)
            {
                // P12-1012: nach einer Aenderung ohne die Pruefzeilen des Spiels (die rechnet das Oeffnen)
                vorrat.Pruefen = BauprobeOhneTeilbau;
                // P12-1024 B5 Gegenprobe der Teilbauprobe: der Inhalt behaelt die Karte der ersten Rechnung (Bytes muessen ungleich werden)
                vorrat.KarteAltFuerProbe = AlleArgs().Contains("--teilbau-karte-alt");
                // P12-1026 Gegenproben der Schere bitgleich: ohne Schnitt-Vorrat (alles neu geschnitten) und falscher Vorrat (Bytes muessen ungleich werden)
                Schere.SchnitteAusFuerProbe = AlleArgs().Contains("--schnitte-aus");
                Schere.SchnittVorrat.FalschFuerProbe = AlleArgs().Contains("--schnitte-falsch");
                // P12-1049 Gegenproben: falscher Flaechen-Vorrat (Bytes muessen ungleich werden), Laternen-Rahmen ohne Vorrat (Bytes gleich)
                Schere.FlaechenVorrat.FalschFuerProbe = AlleArgs().Contains("--flaechen-falsch");
                StadtSzene.LaterneVorratAusFuerTests = AlleArgs().Contains("--laternen-vorrat-aus");
                d = StadtRechnen.Rechnen(Quelle.Lesen, _ => { }, true, true, fest, jahreszeit, fassung, s => szene = s, alleOrte: true, grafikDazu: GrafikDazu(fassung),
                    teilbau: BauprobeOhneTeilbau ? null : vorrat);
            }
            return (d, szene ?? throw new InvalidOperationException("keine Szene"));
        });
        _ablauf.VorrechnenErneuern();
    }

    private double _umbauBildMs, _umbauAltesBildMs;
    private long _umbauBildAnfang = Stopwatch.GetTimestamp();
    private long _umbauBildEnde;

    /// <summary>Je Bild: waehrend des Umbaus auf einem schwachen Geraet Bilder auslassen (<see cref="Stadtbau.Core.UmbauVorrang"/>); Eingaben
    /// laufen weiter. Gegenprobe <c>--umbau-ohne-vorrang</c>.</summary>
    private void UmbauVorrang()
    {
        var jetzt = Stopwatch.GetTimestamp();
        if (RenderingServer.RenderLoopEnabled)
        {
            _umbauBildMs = Stopwatch.GetElapsedTime(_umbauBildAnfang, jetzt).TotalMilliseconds;
            _umbauBildEnde = jetzt;
        }
        var auslassen = Stadtbau.Core.UmbauVorrang.Auslassen(_neubau is { IsCompleted: false }, _umbauBildMs,
            Stopwatch.GetElapsedTime(_umbauBildEnde, jetzt).TotalMilliseconds) && !AlleArgs().Contains("--umbau-ohne-vorrang");
        RenderingServer.RenderLoopEnabled = !auslassen;
        if (auslassen)
        {
            OS.DelayMsec(4);
        }
        else
        {
            _umbauBildAnfang = jetzt;
        }
    }

    /// <summary>Je Bild: ist die neue Stadt fertig, sie in diesem Bild abbauen und neu aufbauen (Kamera bleibt).</summary>
    private void NeubauPruefen()
    {
        if (_bildUhr is { } bild)
        {
            _neubauMs = bild.Elapsed.TotalMilliseconds;
            _bildUhr = null;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"NEUBAU {_neubauten} Bild gezeichnet nach {_neubauMs:0} ms (dieses Bild {_umbauBildMs:0} ms, letztes altes Bild {_umbauAltesBildMs:0} ms)"));
        }
        if (_neubau is not { IsCompleted: true } t)
        {
            return;
        }
        _neubau = null;
        if (t.IsFaulted)
        {
            Melden(Texte.Ansicht3DFehler);
            GD.PrintErr("STADTBAU_GODOT_FEHLER Stadt neu rechnen: " + t.Exception?.GetBaseException());
        }
        else if (!_neubauNoetig)
        {
            var (d, szene) = t.Result;
            var aufbauUhr = Stopwatch.StartNew();
            StadtAbbauen();
            _szene = szene;
            _shaderJahreszeit = _neubauJahreszeit;
            Aufbauen(d);
            // die neuen Materialien brauchen Auge und Uhr der Shader (sonst setzt AugeUndZeitSetzen sie erst bei der naechsten Bewegung)
            _augeGesetzt = false;
            _neubauten++;
            // P12-1012: die Zeit zaehlt bis das neue Bild gezeichnet ist (naechster Aufruf nach dem Zeichnen, NeubauPruefen oben)
            _bildUhr = _neubauUhr;
            _umbauAltesBildMs = _umbauBildMs;
            _neubauUhr = null;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"NEUBAU {_neubauten} aufgebaut nach {_bildUhr?.Elapsed.TotalMilliseconds ?? -1:0} ms (Inhalt {d.LadenMs} ms, Bauen {d.BauenMs} ms, Schere {d.SchereMs} ms, Rechnen {d.GesamtMs} ms, Aufbau {aufbauUhr.Elapsed.TotalMilliseconds:0} ms; Teilbau: Stadtteile neu {_teilbau.Szene.KachelnNeu}, Hausnetze neu {_teilbau.Szene.KachelHaeuserNeu}, Schere neu {_teilbau.Schere.Neu} von {_teilbau.Schere.Neu + _teilbau.Schere.Uebernommen}, Bodenstuecke neu {_teilbau.Schere.BodenNeu} von {_teilbau.Schere.BodenNeu + _teilbau.Schere.BodenUebernommen}, Schnitte neu {_teilbau.Schere.SchnitteNeu} von {_teilbau.Schere.SchnitteNeu + _teilbau.Schere.SchnitteUebernommen}, Flaechen-Teil aus dem Vorrat {_teilbau.Schere.FlaechenUebernommen})"));
            _drei.StandGeaendert();
        }
        if (_neubauNoetig)
        {
            NeubauAnstossen();
        }
    }

    // ---- Eingabe ------------------------------------------------------------------------------------

    private readonly HashSet<long> _finger = [];

    /// <summary>S 0.84.0: Tasten draussen wie bisher in 3D (Fund beim Entfernen der alten 3D-Ansicht: das Fenster kannte hier keine);
    /// die der Fensterleiste hier, alles andere wertet <see cref="DreiAblauf.Taste"/> aus.</summary>
    private bool DreiTaste(string taste, bool strg, bool umschalt)
    {
        switch (taste)
        {
            case "Z" when strg:
                _projekt?.Rueckgaengig();
                return true;
            case "Y" when strg:
                _projekt?.Wiederholen();
                return true;
            case "S" when strg:
                Speichern();
                return true;
            case "L" when !strg:
                _ablauf.MassbandAn = !_ablauf.MassbandAn;
                return true;
            case "E" when !strg:
                _ablauf.Raster = !_ablauf.Raster;
                Melden(Texte.Einrasten + (_ablauf.Raster ? ": an" : ": aus"));
                return true;
            default:
                return _drei.Taste(taste, strg, umschalt);
        }
    }

    /// <summary>Maus und Finger an <see cref="DreiAblauf"/> (Bildpunkte der Bildflaeche). Aus Fingern nachgemachte Mausereignisse
    /// (Godot fuer die Knoepfe) zaehlen nicht doppelt.</summary>
    private void EingabeAnDrei(InputEvent e)
    {
        const long MausId = 1;
        switch (e)
        {
            case InputEventKey { Pressed: true } t:
                if (DreiTaste(AussenAblauf.TasteAusGodot(t.Keycode.ToString()), t.CtrlPressed || t.MetaPressed, t.ShiftPressed))
                {
                    LeistenZeigen();
                    GetViewport().SetInputAsHandled();
                }
                return;
            case InputEventMouse em when em.Device == (int)InputEvent.DeviceIdEmulation:
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } rad:
                _drei.Rad((rad.ButtonIndex == MouseButton.WheelUp ? 1 : -1) * (rad.Factor > 0 ? rad.Factor : 1f));
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle } m when m.Pressed:
                _drei.Druecken(new DreiAblauf.Druck(MausId, m.Position.X, m.Position.Y, true, m.ButtonIndex == MouseButton.Left,
                    m.ButtonIndex == MouseButton.Right, m.ButtonIndex == MouseButton.Middle, m.ShiftPressed, Input.IsKeyPressed(Key.Space), m.DoubleClick ? 2 : 1));
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle } m:
                _drei.Loslassen(MausId, m.Position.X, m.Position.Y);
                return;
            case InputEventMouseMotion mm:
                _drei.Bewegen(MausId, mm.Position.X, mm.Position.Y, true);
                return;
            case InputEventScreenTouch t when t.Pressed:
                _finger.Add(t.Index + 100);
                _drei.Druecken(new DreiAblauf.Druck(t.Index + 100, t.Position.X, t.Position.Y, false, Klicks: t.DoubleTap ? 2 : 1));
                return;
            case InputEventScreenTouch t:
                if (t.Canceled)
                {
                    _drei.Verloren(t.Index + 100);
                }
                else
                {
                    _drei.Loslassen(t.Index + 100, t.Position.X, t.Position.Y);
                }
                _finger.Remove(t.Index + 100);
                return;
            case InputEventScreenDrag d when _finger.Contains(d.Index + 100):
                _drei.Bewegen(d.Index + 100, d.Position.X, d.Position.Y, false);
                return;
        }
    }

    // ---- Zeichnen -----------------------------------------------------------------------------------

    private static readonly Color Gruen = new(0x34 / 255f, 0xD3 / 255f, 0x99 / 255f, 0.5f);
    private static readonly Color Rot = new(0xF8 / 255f, 0x71 / 255f, 0x71 / 255f, 0.55f);
    private static readonly Color Grau = new(0x9C / 255f, 0xA3 / 255f, 0xAF / 255f, 0.45f);
    private static readonly Color Dunkel = new(0x11 / 255f, 0x18 / 255f, 0x27 / 255f);
    private static readonly Color Akzent = new(0x3B / 255f, 0x82 / 255f, 0xF6 / 255f);

    private Vector2[]? Bild(N.Vector2[] vieleck)
    {
        var punkte = new Vector2[vieleck.Length];
        for (var i = 0; i < vieleck.Length; i++)
        {
            if (_drei.Bildpunkt(vieleck[i].X, vieleck[i].Y) is not { } b)
            {
                return null;
            }
            punkte[i] = new Vector2((float)b.X, (float)b.Y);
        }
        return punkte.Length >= 3 ? punkte : null;
    }

    private static void Rand(Control c, Vector2[] p, Color farbe, float breite)
    {
        var zu = new Vector2[p.Length + 1];
        p.CopyTo(zu, 0);
        zu[^1] = p[0];
        c.DrawPolyline(zu, farbe, breite, true);
    }

    private void Schild(Control c, string text, Vector2 ort, Color grund)
    {
        var schrift = c.GetThemeDefaultFont();
        var groesse = (int)Math.Round(15 * Skalierung());
        var g = schrift.GetStringSize(text, HorizontalAlignment.Left, -1, groesse);
        c.DrawRect(new Rect2(ort - new Vector2(8, g.Y + 2), g + new Vector2(16, 10)), grund);
        c.DrawString(schrift, ort, text, HorizontalAlignment.Left, -1, groesse, Colors.White);
    }

    /// <summary>Alles, was die alte 3D-Ebene zeichnet: Gruppe, Auswahl, Schatten gruen/rot mit Text, Rahmen, Reihe, Anfang des Ziehens,
    /// Massband, Pinselkreis, Tuer und Drehgriff (gleiche Farben).</summary>
    private void Zeichnen(Control c)
    {
        if (_k is null || _d is null)
        {
            return;
        }
        if (EntwurfOffen)
        {
            EntwurfZeichnen(c);
            return;
        }
        if (InnenOffen)
        {
            InnenZeichnen(c);
            return;
        }
        var hoehe = GetViewport().GetVisibleRect().Size.Y;
        if (_ablauf.Projekt is { } proj)
        {
            var stand = proj.AussenStand;
            if (_ablauf.GruppeAktiv && !_drei.ZiehtStueck)
            {
                foreach (var s in _ablauf.Gruppe.Where(s => AussenBearbeitung.Gueltig(stand, s)))
                {
                    foreach (var v in Bauen3D.Umriss(stand, s))
                    {
                        if (Bild(v) is { } p)
                        {
                            Rand(c, p, Colors.White, 3);
                            Rand(c, p, Akzent, 2);
                        }
                    }
                }
            }
            if (_ablauf.Auswahl is { } a && !_drei.ZiehtStueck && AussenBearbeitung.Gueltig(stand, a))
            {
                foreach (var v in Bauen3D.Umriss(stand, a))
                {
                    if (Bild(v) is { } p)
                    {
                        Rand(c, p, Colors.White, 3);
                        Rand(c, p, Dunkel, 1.5f);
                    }
                }
            }
        }
        foreach (var (v, frei) in _drei.ReiheStuecke())
        {
            if (Bild(v) is { } p)
            {
                c.DrawColoredPolygon(p, frei ? Gruen : Rot);
                Rand(c, p, Dunkel, 1.5f);
            }
        }
        if (_drei.SchattenText is { } text)
        {
            var farbe = _drei.Passt switch { true => Gruen, false => Rot, null => Grau };
            foreach (var v in _drei.SchattenUmriss)
            {
                if (Bild(v) is { } p)
                {
                    c.DrawColoredPolygon(p, farbe);
                    Rand(c, p, Dunkel, 1.5f);
                }
            }
            // Schild rechts neben der linken Leiste und ueber der Kamera-Leiste (sonst lag es unter den Leisten, Bildpruefung WG-10)
            Schild(c, text, SchildStelle(hoehe), _drei.Passt == false ? new Color(0x7F / 255f, 0x1D / 255f, 0x1D / 255f, 0.9f) : new Color(Dunkel, 0.8f));
        }
        if (_drei.MehrRahmen is { } r)
        {
            var rect = new Rect2(new Vector2((float)Math.Min(r.Start.X, r.Ende.X), (float)Math.Min(r.Start.Y, r.Ende.Y)),
                new Vector2((float)Math.Abs(r.Ende.X - r.Start.X), (float)Math.Abs(r.Ende.Y - r.Start.Y)));
            c.DrawRect(rect, new Color(Akzent, 0.12f));
            c.DrawRect(rect, Akzent, false, 2);
        }
        foreach (var punkt in new[] { _ablauf.ZiehAnfang, _ablauf.ReiheAktiv ? _ablauf.ReiheAnfang : null })
        {
            if (punkt is { } z && _drei.Bildpunkt(z.X, z.Y) is { } zb)
            {
                c.DrawCircle(new Vector2((float)zb.X, (float)zb.Y), 8, Dunkel);
                c.DrawCircle(new Vector2((float)zb.X, (float)zb.Y), 6.5f, Colors.White);
            }
        }
        MassbandZeichnen(c);
        foreach (var kreis in _drei.PinselKreise())
        {
            var p = kreis.Select(q => new Vector2((float)q.X, (float)q.Y)).ToArray();
            c.DrawColoredPolygon(p, new Color(0x6D / 255f, 0x4C / 255f, 0x9F / 255f, 0.3f));
            Rand(c, p, new Color(0x4A / 255f, 0x2F / 255f, 0x75 / 255f), 1.5f);
        }
        if (_drei.TuerStrich() is { } t)
        {
            Vector2 V(Punkt q) => new((float)q.X, (float)q.Y);
            c.DrawLine(V(t.A), V(t.B), Colors.White, 8);
            c.DrawLine(V(t.A), V(t.B), new Color(0xE0 / 255f, 0x8A / 255f, 0), 5);
            c.DrawLine(V(t.Mitte), V(t.Vor), new Color(0xE0 / 255f, 0x8A / 255f, 0), 5);
        }
        if (_drei.GriffMitte is { } m)
        {
            var mv = new Vector2((float)m.X, (float)m.Y);
            var (gx, gy) = Drehgriff.Lage(m.X, m.Y);
            var gv = new Vector2((float)gx, (float)gy);
            c.DrawDashedLine(mv, gv, Akzent, 1.5f, 3);
            c.DrawCircle(gv, (float)Drehgriff.Halbmesser, Colors.White);
            c.DrawArc(gv, (float)Drehgriff.Halbmesser, 0, MathF.Tau, 24, Akzent, 2);
            if (_drei.DrehGrad is { } grad)
            {
                var w = (-90 + grad) * Math.PI / 180;
                c.DrawLine(mv, mv + new Vector2((float)(Drehgriff.Abstand * Math.Cos(w)), (float)(Drehgriff.Abstand * Math.Sin(w))), Akzent, 3);
                Schild(c, (grad > 0 ? "+" : "") + grad.ToString(CultureInfo.InvariantCulture) + "°", gv + new Vector2(22, 0), new Color(Dunkel, 0.8f));
            }
        }
    }

    private void MassbandZeichnen(Control c)
    {
        var mb = _ablauf.Massband;
        if (!_ablauf.MassbandAn || mb.Anfang is not { } a || _drei.Bildpunkt(a.X, a.Y) is not { } pa)
        {
            return;
        }
        var av = new Vector2((float)pa.X, (float)pa.Y);
        c.DrawCircle(av, 5, Dunkel);
        if ((mb.Ende ?? mb.Schwebe) is { } e && _drei.Bildpunkt(e.X, e.Y) is { } pe)
        {
            var ev = new Vector2((float)pe.X, (float)pe.Y);
            c.DrawLine(av, ev, Colors.White, 4);
            c.DrawLine(av, ev, Dunkel, 2);
            c.DrawCircle(ev, 5, Dunkel);
            if (_ablauf.MassbandText is { } l)
            {
                Schild(c, l, ((av + ev) / 2) + new Vector2(10, -8), new Color(Dunkel, 0.85f));
            }
        }
    }

    /// <summary>Durchsichtige Flaeche ueber dem Bild, die die Anzeigen der 3D-Teile zeichnet (nimmt keine Maus an).</summary>
    private sealed partial class Zeichenflaeche : Control
    {
        public Action<Control>? Zeichner { get; set; }

        public override void _Draw() => Zeichner?.Invoke(this);
    }

    /// <summary>Ort des Schildes zum Schatten: frei von linker Leiste und Kamera-Leiste.</summary>
    private Vector2 SchildStelle(float hoehe)
    {
        var x = (_links is { Visible: true } ? _links.Size.X : 0) + 16;
        var unten = _teil is not null ? 60 * Skalierung() : _kameraLeiste is { Visible: true } ? _kameraLeiste.Size.Y + 8 : 0;
        return new Vector2(x, hoehe - 32 - unten);
    }
}
