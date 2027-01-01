using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Wacht;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Laternenwacht, Schritt 1 (Konzept AR-7): eine Halle, die Maus fuehrt. Setzt Regeln (<see cref="WachtWelt"/>), Bild, Leiste, Tafeln und Ton zusammen.
/// Angaben nur zum Pruefen stehen in <c>WachtSpiel.Probe.cs</c>.
/// </summary>
public sealed partial class WachtSpiel : ArkadeSpiel
{
    private string _ordner = "";
    private Dictionary<string, string> _texte = [];
    private WachtZahlen _zahlen = null!;
    private WachtRaum _raum = null!;
    private WachtWege _wege = null!;
    private WachtWelt _welt = null!;
    private WachtBild _bild = null!;
    private WachtAnzeige _anzeige = null!;
    private WachtTafel _tafel = null!;
    private WachtZeichen _zeichen = null!;
    private WachtZeiger _zeiger = null!;
    private WachtTon _ton = null!;
    private SubViewportContainer _rahmen = null!;
    private SubViewport _fenster = null!;
    private WachtEingabe _tipps;
    private Vector2? _klickOrt;
    private bool _laeuft, _ende, _haelt;
    private float _rest, _nachEnde;
    private int _startzahl;
    private WachtBesitz _besitz = null!;
    private WachtGeschichte _geschichte = null!;
    private WachtGeschichte.Schnipsel? _lesen;
    private bool _verwittert;

    /// <summary>Was in welchem Raum des Dungeons schon geoeffnet oder aufgehoben ist (Raum zu Nummern in <see cref="WachtRaum.Dinge"/>).</summary>
    private readonly Dictionary<int, HashSet<int>> _erledigt = [];

    private string T(string name) => _texte[name];

    protected override void Beginnen()
    {
        _ordner = $"res://arkade/{Kontext.Kennung}/";
        _texte = JsonSerializer.Deserialize<Dictionary<string, string>>(Datei("daten/wacht_texte.json"))!;
        _zahlen = WachtZahlen.Lesen(Datei("daten/wacht_zahlen.json"));
        _bausteine = WachtBausteine.Lesen(Datei("daten/wacht_bausteine.json"));
        WachtKulisse.Lesen(Datei("daten/wacht_kulisse.json"));
        _startzahl = Startzahl();
        _geschichte = WachtGeschichte.Lesen(Datei("daten/wacht_schnipsel.json"));
        _zeiten = WachtZeiten.Lesen(Datei("daten/wacht_bestwerte.json"));
        _besten = ArkadeBestenTafel.Laden(Kontext);
        LaufBeginnt();
        DungeonBeginnen(0, 1);

        _rahmen = new SubViewportContainer { Stretch = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        _rahmen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_rahmen);
        _fenster = new SubViewport { OwnWorld3D = true, HandleInputLocally = false, AudioListenerEnable3D = false };
        _rahmen.AddChild(_fenster);

        ArkadeEingabe.Einrichten(Kontext.Tasten);
        _belegung = WachtBelegung.Lesen(Lesen("tasten.json"));
        Belegen();
        // Controller-Knoepfe nur dieses Spiels (ARK-37 Nr. 3: Tasche auf Y); die alten kommen beim Verlassen zurueck
        // (--wacht-truheprobe-alt ist die Gegenprobe ohne diese Knoepfe: dort muss die Truheprobe mit dem Controller anschlagen)
        if (!Hat("--wacht-truheprobe-alt")) { foreach (var (aufgabe, knopf) in WachtSteuerung.Knoepfe) { ArkadeEingabe.Knopf(aufgabe, knopf); } }
        _frau = Lesen("figur.txt")?.Trim() == "frau";
        _dauerhaft = WachtStaerkung.Lesen(Lesen("staerke.json"));
        _besitz = new WachtBesitz(_dauerhaft);
        _stand = StandErlaubt ? WachtSpielstand.Lesen(Lesen("stand.json")) : WachtSpielstand.Leer;
        AddChild(_zeiger = new WachtZeiger(Kontext.Touch));
        AddChild(_ton = new WachtTon());
        _ton.Beginnen(_ordner, Kontext.Ton, Kontext.Musik, _zahlen);

        _welt = NeueWelt();
        _bild = new WachtBild();
        _fenster.AddChild(_bild);
        _bild.Aufbauen(_ordner, _welt, () => WachtFigur.Bauen(_frau));
        _zeichen = new WachtZeichen(Datei("daten/wacht_zeichen.json"));
        var schrift = new WachtSchrift(_ordner);
        var ebene = new CanvasLayer { Layer = 5 };
        AddChild(ebene);
        ebene.AddChild(_anzeige = new WachtAnzeige { Visible = false, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps });
        _anzeige.Beginnen(_zeichen, schrift, T, _bild.Bildpunkt, _welt);
        _anzeige.WarnungIn = r => _bild.WarnungIn(r);
        FingerEinrichten(ebene);
        ebene.AddChild(_tafel = new WachtTafel { TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps, Finger = () => Finger, Controller = () => Controller });
        _tafel.Beginnen(_zeichen, schrift);
        _tafel.Texte(T);
        Geraet.Gewechselt += _tafel.GeraetGewechselt;
        // die Karte weicht jeder offenen Tafel (ARK-46 Fund 6): beim Oeffnen und Schliessen zeichnet sich die Anzeige neu, auch in der Pause
        _anzeige.TafelOffen = () => _tafel.Visible;
        _tafel.VisibilityChanged += _anzeige.QueueRedraw;
        _anzeige.Tasten = Leistenzeichen;
        LageZeigen();
        _anzeige.Titel();

        GrafikStellen();
        GetTree().Root.SizeChanged += Masse;
        Masse();
        _bild.Zeigen(1, 0);
        Figurwahl();
        ProbeBeginnen();
    }

    private string Datei(string pfad) => Godot.FileAccess.GetFileAsString(_ordner + pfad) is { Length: > 0 } t ? t : throw new InvalidOperationException("Datei fehlt: " + pfad);

    private void GrafikStellen()
    {
        var g = Kontext.Grafik;
        _fenster.Msaa3D = g switch { ArkadeGrafik.Hoch => Viewport.Msaa.Msaa4X, ArkadeGrafik.Mittel => Viewport.Msaa.Msaa2X, _ => Viewport.Msaa.Disabled };
        _fenster.Scaling3DScale = g == ArkadeGrafik.Niedrig ? 0.75f : 1;
        _fenster.PositionalShadowAtlasSize = g == ArkadeGrafik.Hoch ? 2048 : 0;
        _bild.Grafik(g);
        _hallenbilder = 3;
    }

    /// <summary>So viele Bilder der Halle fehlen noch, bis eine offene Tafel sie anhalten darf (neuer Raum, neue Fenstergroesse).</summary>
    private int _hallenbilder;
    /// <summary>So viele Bilder haben die Figuren der Wahl schon vor der Halle gezeichnet (Fund F3).</summary>
    private int _vorschauBilder;
    /// <summary>Figuren der Wahl und Halle haben je ein fertiges Bild (ARK-123: bis dahin bleibt das Ladebild).</summary>
    private bool _figurwahlSteht;
    /// <summary>So oft lief <see cref="HalleZeichnen"/> schon (ab dem zweiten Mal ist das, was vorher eingestellt war, einmal gezeichnet).</summary>
    private int _zeichenRunden;

    /// <summary>
    /// ARK-123: das Ladebild des Wirts bleibt, bis Figuren und Halle je ein Bild gezeichnet haben (nie beide im selben Bild, Aufrufe). Gegenprobe
    /// <c>--wacht-ladebild-alt</c>: das Spiel meldet sofort wie vorher, hinter der Figurwahl ist der Grund dann noch eine Weile schwarz.
    /// </summary>
    protected override bool MeldetErstesBild => !Hat("--wacht-ladebild-alt");

    /// <summary>Nur Proben, die allein Tafeln pruefen: die Halle bleibt immer stehen.</summary>
    private bool _ohneHalle;

    /// <summary>
    /// Hinter einer offenen Tafel steht das Spiel: Godot zeichnet die Halle dann nicht in jedem Bild neu, ihr letztes Bild bleibt stehen. Das spart am
    /// Tablet Strom, und in der Figurwahl kaemen sonst zwei Figuren zur ganzen Halle dazu (54 statt hoechstens 32 Aufrufe).
    /// </summary>
    private void HalleZeichnen()
    {
        // Fund F3 (AR-29/AR-30): die Figuren der Wahl zuerst, die Halle danach. Godot baut beim allerersten Zeichnen die Grafik-Programme
        // (Vulkan Software 2 bis 3 s je Bild, gemessen); warteten die Figuren auf drei Bilder der Halle, stand die Tafel so lange mit zwei
        // schwarzen Kaesten da. Zuerst gezeichnet steht bis zu ihrem ersten Bild noch das Startbild des Wirts, die Kaesten sind nie leer.
        // Gegenprobe: --wacht-figurwahl-alt laesst die Figuren wie vorher auf die Halle warten.
        var erst = _vorschau.Count > 0 && _vorschauBilder < 2 && !_ohneHalle && !Hat("--wacht-figurwahl-alt");
        if (erst) { _vorschauBilder++; }
        var an = !erst && !_ohneHalle && (_laeuft || !_tafel.Visible || _hallenbilder > 0);
        if (_hallenbilder > 0 && !erst) { _hallenbilder--; }
        // ARK-123: das erste Mal, dass die Halle nach den Figuren wieder anhaelt, haben Figuren und Halle je ein fertiges Bild (das letzte Bild
        // ist gezeichnet, bevor _Process wieder laeuft); erst dann darf das Ladebild weg
        // Ohne Figuren (Proben raeumen sie gleich nach dem Start weg) reicht ein fertiges Bild der Halle, ohne Halle (_ohneHalle) eines der Tafeln;
        // so meldet das Spiel immer, und das Ladebild des Wirts liegt nie ueber einer Probe
        _zeichenRunden++;
        var ohneFiguren = _zeichenRunden >= 2 && (_ohneHalle || (_vorschau.Count == 0 && _fenster.RenderTargetUpdateMode != SubViewport.UpdateMode.Disabled));
        if (!_figurwahlSteht && (ohneFiguren || (_vorschauBilder >= 2 && !an && _fenster.RenderTargetUpdateMode != SubViewport.UpdateMode.Disabled)))
        {
            _figurwahlSteht = true;
            Kontext.Protokoll?.Invoke("Figuren und Halle stehen");
            ErstesBildFertig();
        }
        var soll = an ? SubViewport.UpdateMode.WhenVisible : SubViewport.UpdateMode.Disabled;
        if (_fenster.RenderTargetUpdateMode != soll) { _fenster.RenderTargetUpdateMode = soll; }
        // Figuren und Halle nie im selben Bild (Aufrufe)
        soll = an && !Hat("--wacht-startaufrufe-alt") ? SubViewport.UpdateMode.Disabled : SubViewport.UpdateMode.Always;
        foreach (var v in _vorschau) { if (!_ohneHalle && v.Bild.RenderTargetUpdateMode != soll) { v.Bild.RenderTargetUpdateMode = soll; } }
    }

    /// <summary>Leiste, Tafeln und Zeiger zur Fenstergroesse; die Skizzen rechnen mit 1920 x 1080.</summary>
    private void Masse()
    {
        var g = _rahmen.GetViewportRect().Size;
        var f = MathF.Max(0.4f, MathF.Min(g.Y / 1080, g.X / 1300));
        _zeichen.Vorrat(f);
        _anzeige.Mass(f);
        _tafel.Mass(f);
        FingerLegen(g, f);
        _hallenbilder = 3;
        _zeiger.Bilder(_zeichen, Math.Clamp(f, 0.55f, 2));
    }

    // ---------- Steuerung: Leiste, Starttafel und Pause aus der einen Liste (WachtSteuerung) ----------

    private WachtBelegung _belegung = null!;
    private bool _frau;
    private readonly List<(SubViewport Bild, WachtHeld Held)> _vorschau = [];

    private string? Lesen(string datei) => Godot.FileAccess.FileExists(Kontext.Speicherort + datei) ? Godot.FileAccess.GetFileAsString(Kontext.Speicherort + datei) : null;

    private void Speichern(string datei, string text)
    {
        using var f = Godot.FileAccess.Open(Kontext.Speicherort + datei, Godot.FileAccess.ModeFlags.Write);
        f?.StoreString(text);
    }

    /// <summary>Die Belegung des Spielers in Godots Eingabe; Controller-Knoepfe bleiben, wie Godot sie ab Werk hat.</summary>
    private void Belegen()
    {
        foreach (var e in WachtSteuerung.Liste) { ArkadeEingabe.Belegen(e.Aufgabe, _belegung.Womit(e.Aufgabe)); }
    }

    private bool Controller => Geraet.Jetzt == ArkadeGeraet.Art.Controller;

    /// <summary>Womit eine Aufgabe ausgeloest wird, aus Godots echter Belegung gelesen (nie aus einer zweiten Liste).</summary>
    private static WachtTafel.Womit Womit(string aufgabe)
    {
        if (ArkadeEingabe.Zeichen(aufgabe, ArkadeGeraet.Art.Tastatur) is not { Count: > 0 } z) { return new("", ""); }
        return z[0].Form switch
        {
            ArkadeZeichenForm.MausLinks => new("maus_links", "Maus links"),
            ArkadeZeichenForm.MausRechts => new("maus_rechts", "Maus rechts"),
            _ => new("", z[0].Text),
        };
    }

    private static string Knopf(string aufgabe) => ArkadeEingabe.Zeichen(aufgabe, ArkadeGeraet.Art.Controller) is { Count: > 0 } z ? z[0].Text : "";

    /// <summary>Alle Zeilen ausser den vier Gehrichtungen (die stehen zusammen im Fuss der Tafel); mit dem Finger mit den Namen seiner Knoepfe.</summary>
    private IReadOnlyList<WachtTafel.Zeile> Zeilen(bool nurUmbelegbar = false) => Finger && !nurUmbelegbar ? FingerZeilen() :
        [.. WachtSteuerung.Liste.Where(e => nurUmbelegbar ? WachtSteuerung.Umbelegbar(e) : !e.Gehen).Select(e => new WachtTafel.Zeile(T(e.Text), Womit(e.Aufgabe), e.Feld, nurUmbelegbar ? "" : Knopf(e.Aufgabe), e.Aufgabe))];

    private string Fuss() => Finger ? T("fuss_finger") : string.Format(CultureInfo.InvariantCulture, T("fuss"), string.Join(" ", new[] { ArkadeBelegung.Hoch, ArkadeBelegung.Links, ArkadeBelegung.Runter, ArkadeBelegung.Rechts }.Select(a => Womit(a).Text)));

    /// <summary>Zeichen unter einem Feld der Leiste: Maus-Zeichen, Tastenname oder mit Controller der Knopf.</summary>
    private (string Maus, string Text, bool Knopf) Leistenzeichen(int feld)
    {
        var aufgabe = WachtSteuerung.Leiste[feld].Aufgabe;
        if (Controller) { return ("", Knopf(aufgabe), true); }
        // mit dem Finger tragen die Knoepfe am Rand dieselben Bilder wie die Felder, ein Tastenname waere falsch
        if (Finger) { return ("", "", false); }
        var w = Womit(aufgabe);
        return (w.Maus, w.Text, false);
    }

    private void Figurwahl()
    {
        var groesse = new Vector2I(340, 420);
        _vorschauBilder = 0;
        (string, Texture2D)[] wahl = [(T("waechter"), Bild(false)), (T("waechterin"), Bild(true))];
        Texture2D Bild(bool frau)
        {
            var v = _bild.Vorschau(WachtFigur.Bauen(frau), groesse);
            AddChild(v.Bild);
            _vorschau.Add(v);
            return v.Bild.GetTexture();
        }
        _tafel.Figurwahl(T("wer"), T("gleich"), wahl, _frau ? 1 : 0, T("weiter"), nr =>
        {
            foreach (var v in _vorschau) { v.Bild.QueueFree(); }
            _vorschau.Clear();
            if ((nr == 1) != _frau)
            {
                _frau = nr == 1;
                Speichern("figur.txt", _frau ? "frau" : "mann");
                _bild.Runde(_welt);
            }
            if (_stand.Jetzt is null && _stand.Anfaenge.Count == 0) { Starttafel(); } else { Weitertafel(); }
        }, Ausgang);
    }

    private void Starttafel() => _tafel.Start(T("tafel"), () => Zeilen(), Fuss, T("los"), Los, Ausgang);

    /// <summary>
    /// Weisung ARK-154: Figurwahl, Starttafel und Weitertafel kommen vor dem ersten Lauf, dort gibt es noch keine Pause; am PC fehlte darum jeder
    /// Weg aus dem Spiel (Escape tut dort nichts, die Zurueck-Geste der App gibt es nur am Handy und Tablet). Jetzt hat jede dieser Tafeln
    /// „Verlassen“, derselbe Weg wie in der Pause (<see cref="Verlassen"/> -> <see cref="ArkadeSpiel.Beenden"/> -> Signal Beendet -> die App
    /// zeigt wieder die Arkade-Liste). Vor dem ersten Lauf wird dabei nichts gespeichert und kein Versuch gezaehlt. Gegenprobe
    /// <c>--wacht-ohne-ausgang</c>: der Stand vor ARK-154 (kein Knopf).
    /// </summary>
    private (string, Action)? Ausgang => Hat("--wacht-ohne-ausgang") ? null : (T("verlassen"), Verlassen);

    private void Tastentafel()
    {
        _tafel.Belegen(T("tasten"), () => Zeilen(true), T("tasten_fuss"), (aufgabe, womit) =>
        {
            if (_belegung.Belegen(aufgabe, womit)) { Belegen(); Speichern("tasten.json", _belegung.Schreiben()); }
            Tastentafel();
        }, (T("vorgabe"), () => { _belegung.Zuruecksetzen(); Belegen(); Speichern("tasten.json", _belegung.Schreiben()); Tastentafel(); }), (T("zurueck"), Pausetafel));
    }

    // ---------- Ablauf ----------

    // ---------- Dungeon: immer nur ein Raum gleichzeitig ----------

    private WachtBausteine _bausteine = null!;
    private WachtDungeon _dungeon = null!;
    private int _raumNr;
    private readonly HashSet<int> _geraeumt = [];

    /// <summary>Dungeon wuerfeln (gleiche Startzahl = gleicher Dungeon) und in seinen ersten Raum gehen.</summary>
    private readonly HashSet<int> _besucht = [];
    private readonly Dictionary<int, int> _uebrig = [];

    private void DungeonBeginnen(int abschnitt, int nummer)
    {
        _dungeon = WachtGenerator.Dungeon(_startzahl, abschnitt, nummer, _bausteine);
        _geraeumt.Clear();
        _erledigt.Clear();
        _besucht.Clear();
        _uebrig.Clear();
        _dungeonZeit = 0;
        RaumBetreten(_dungeon.Hauptweg[0], 0);
        _anzeige?.Titel();
    }

    private void RaumBetreten(int nr, int eingang)
    {
        (_raumNr, _eingang) = (nr, eingang);
        _besucht.Add(nr);
        _wege?.Dispose();
        _raum = WachtRaum.AusPlan(_dungeon.Raeume[nr], eingang);
        _wege = new WachtWege(_raum);
    }

    /// <summary>Durch eine Tuer: der alte Raum verschwindet ganz, der neue wird gebaut; Leben und Seelen kommen mit, geraeumte Raeume bleiben leer.</summary>
    private void Wechseln(int tuer)
    {
        if (_welt.Gegner.Count == 0) { _geraeumt.Add(_raumNr); }
        _uebrig[_raumNr] = _welt.Gegner.Count;
        var (mit, neuerDungeon) = (_welt.Stand, false);
        if (tuer == _dungeon.Raeume[_raumNr].Tueren.Count)
        {
            // Treppe hinab: naechster Dungeon, nach Dungeon 10 (Boss) der naechste Abschnitt, nach dem dritten Boss ist die Wacht vollbracht
            DungeonGeschafft();
            var (a, n) = _dungeon.Nummer == 10 ? (_dungeon.Abschnitt + 1, 1) : (_dungeon.Abschnitt, _dungeon.Nummer + 1);
            if (a > 2) { Sieg(); return; }
            DungeonBeginnen(a, n);
            neuerDungeon = true;
        }
        else
        {
            var ziel = _dungeon.Raeume[_raumNr].Tueren[tuer].Ziel;
            if (ziel < 0) { return; }
            var von = _raumNr;
            RaumBetreten(ziel, _dungeon.Raeume[ziel].Tueren.FindIndex(t => t.Ziel == von));
        }
        _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl + _raumNr, OhneGegner || _geraeumt.Contains(_raumNr), mit, _dungeon.Schwierigkeit, _besitz, Erledigt());
        BildNeu();
        _anzeige.Runde(_welt);
        LageZeigen();
        _klickOrt = null;
        (_tipps, _haelt) = (default, false);
        StandMerken(neuerDungeon);
        if (_geschafft is not null) { GeschafftTafel(); }
    }

    // ---------- Zeiten und Bestenlisten (Weisung ARK-39) ----------

    private WachtZeiten _zeiten = null!;
    private ArkadeBestenstand _besten = new();

    /// <summary>Spielzeit im laufenden Dungeon (Sekunden, ohne Pause und Tafeln).</summary>
    private double _dungeonZeit;

    private (string Titel, string Zeile, ArkadeBestenliste Liste, int Platz)? _geschafft;

    private void LaufBeginnt() => _besten = _zeiten.LaufBeginnt(_besten);

    private void BestenSichern()
    {
        // spielt die Probe, bleibt die Liste des Menschen unberuehrt
        if (_spieler is null && !ArkadeBestenTafel.Speichern(Kontext, _besten)) { Kontext.Protokoll?.Invoke("Bestenliste nicht gespeichert"); }
    }

    /// <summary>Gefallen, neu begonnen oder verlassen: die Zeit zaehlt als Fehlversuch dieses Dungeons.</summary>
    private void VersuchZaehlen()
    {
        if (_dungeonZeit <= 0) { return; }
        _besten = _zeiten.Gefallen(_besten, _dungeon.Abschnitt, _dungeon.Nummer, _dungeonZeit);
        _dungeonZeit = 0;
        BestenSichern();
    }

    private void DungeonGeschafft()
    {
        (_besten, var e) = _zeiten.Geschafft(_besten, _dungeon.Abschnitt, _dungeon.Nummer, _dungeonZeit, ArkadeBestenTafel.Heute());
        _dungeonZeit = 0;
        BestenSichern();
        var k = WachtZeiten.Schluessel(_dungeon.Abschnitt, _dungeon.Nummer);
        _geschafft = e.Durchlauf is { } d
            ? (T("sieg"), Zeitzeile(d), Liste(ArkadeBestenstand.DurchlaufSchluessel), d.Platz)
            : (string.Format(CultureInfo.InvariantCulture, T("dungeon_geschafft"), Dungeonname(k)), Zeitzeile(e.Dungeon), Liste(k), e.Dungeon.Platz);
    }

    private void GeschafftTafel()
    {
        var g = _geschafft!.Value;
        _geschafft = null;
        _laeuft = false;
        _ton.Leise(true);
        _zeiger.Ueber(false);
        _tafel.Geschafft(g.Titel, g.Zeile, g.Liste, g.Platz, (T("weiter"), Spielen));
    }

    private ArkadeBestenliste Liste(string schluessel) => _besten.Liste(schluessel, schluessel == ArkadeBestenstand.DurchlaufSchluessel ? _zeiten.Durchlauf : _zeiten.Von(schluessel), ArkadeWertung.Zeit);

    private string Zeitzeile(ArkadeErgebnis e) => string.Format(CultureInfo.InvariantCulture, T(e.NeueBestzeit ? "zeit_neu" : "zeit_alt"), ArkadeBestenliste.Text(e.Wert, ArkadeWertung.Zeit), ArkadeBestenliste.Text(e.Bestwert, ArkadeWertung.Zeit))
        + (e.Platz > 0 ? string.Format(CultureInfo.InvariantCulture, T("zeit_platz"), e.Platz) : T("zeit_kein_platz"));

    private string Dungeonname(string schluessel) => schluessel == ArkadeBestenstand.DurchlaufSchluessel ? T("durchlauf")
        : $"{WachtGenerator.Abschnitte[schluessel[0] - '1']} {int.Parse(schluessel[2..], CultureInfo.InvariantCulture)}";

    private void Bestentafel() => _tafel.Bestenlisten(T("bestenliste"), T("durchlauf"),
        [.. WachtGenerator.Abschnitte.Select((a, i) => (a, (IReadOnlyList<string>)[.. Enumerable.Range(1, 10).Select(n => WachtZeiten.Schluessel(i, n))]))], Liste, Dungeonname, T("zurueck"), Pausetafel);

    private void BildNeu()
    {
        _fenster.RemoveChild(_bild);
        _bild.QueueFree();
        _bild = new WachtBild();
        _fenster.AddChild(_bild);
        _bild.Aufbauen(_ordner, _welt, () => WachtFigur.Bauen(_frau));
        _bild.Grafik(Kontext.Grafik);
        _anzeige.Bildpunkt = _bild.Bildpunkt;
        _bild.Zeigen(1, 0);
        _hallenbilder = 3;
    }

    private WachtWelt NeueWelt() => new(_zahlen, _raum, _wege, _startzahl, OhneGegner, null, _dungeon.Schwierigkeit, _besitz, Erledigt());

    private HashSet<int> Erledigt() => _erledigt.TryGetValue(_raumNr, out var e) ? e : _erledigt[_raumNr] = [];

    private void LageZeigen() => _anzeige.Lage = new WachtLage(_dungeon, _raumNr, _besucht, _uebrig);

    /// <summary>Der Lauf ist zu Ende (Sieg oder Verlassen): Escape und Controller B fuehren nicht mehr in die alte Welt zurueck.</summary>
    private bool _vorbei;

    private void Sieg()
    {
        (_laeuft, _vorbei) = (false, !WachtTafel.WieMeldung23);
        _ton.Leise(true);
        var g = _geschafft!.Value;
        _geschafft = null;
        StandVorbei();
        _tafel.Geschafft(g.Titel, g.Zeile, g.Liste, g.Platz, (T("noch_einmal"), Neu), (T("verlassen"), Verlassen));
    }

    private void Los()
    {
        SanftAnfangen();
        Spielen();
        if (!_begonnen) { _begonnen = true; StandMerken(true); }
    }

    private void Spielen()
    {
        _inTasche = false;
        _tafel.Schliessen();
        _anzeige.Visible = true;
        (_tipps, _haelt, _laeuft) = (default, false, true);
        _ton.Leise(false);
    }

    private void Pause()
    {
        if (!_laeuft || _ende) { return; }
        _laeuft = false;
        _ton.Leise(true);
        _zeiger.Ueber(false);
        StandMerken(false);
        Pausetafel();
    }

    private void Pausetafel() => _tafel.Pause(T("pause"), T("steuerung"), () => Zeilen(), Fuss, () =>
        [(T("weiter"), Spielen), (T("befreien"), Befreien), (T("waehlen"), () => Dungeonwahl(Pausetafel)), (T("bestenliste"), Bestentafel), .. Finger ? [] : new (string, Action)[] { (T("tasten"), Tastentafel) }, (T("neu"), Neu), (T("verlassen"), Verlassen)]);

    private void Neu()
    {
        VersuchZaehlen();
        LaufBeginnt();
        _startzahl++;
        // neuer Lauf: leere Tasche, aber die Staerkungen vom Wachfeuer bleiben (dauerhaft, Nico 25.12. 07:56)
        _besitz = new WachtBesitz(_besitz.Staerkung.Hoechste(_dauerhaft));
        _geschichte.Neu();
        DungeonBeginnen(0, 1);
        _welt = NeueWelt();
        (_rest, _nachEnde, _ende, _vorbei, _begonnen) = (0, 0, false, false, true);
        BildNeu();
        _anzeige.Runde(_welt);
        LageZeigen();
        StandMerken(true);
        Spielen();
    }

    private async void Verlassen()
    {
        // der Lauf bleibt gespeichert, mit seiner Zeit; nur ohne Stand zaehlt sie wie bisher als Versuch
        if (!StandMerken(false)) { VersuchZaehlen(); }
        (_laeuft, _vorbei) = (false, !WachtTafel.WieMeldung23);
        // waehrend der Ton ausklingt, tut die Tafel nichts mehr
        GetViewport().GuiDisableInput = _vorbei;
        await _ton.Verstummen();
        if (_stattEnde is { } statt) { statt(); return; }
        Beenden(_welt.Besiegt);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_welt is null || e.IsEcho()) { return; }
        if (e.IsActionReleased(ArkadeBelegung.Schiessen)) { _haelt = false; }
        if (!_laeuft)
        {
            if (_welt.Uhr > 0 && !_ende && !_vorbei && (e.IsActionPressed(ArkadeBelegung.Pause) || e.IsActionPressed(ArkadeBelegung.Zurueck) || (_inTasche && e.IsActionPressed(ArkadeBelegung.Ausruestung)))) { Spielen(); GetViewport().SetInputAsHandled(); }
            return;
        }
        if (e.IsActionPressed(ArkadeBelegung.Pause)) { Pause(); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed(ArkadeBelegung.Karte)) { _anzeige.Karte = !_anzeige.Karte; GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed(ArkadeBelegung.Ausruestung)) { Tasche(); GetViewport().SetInputAsHandled(); return; }
        // Tastendruck bis zum naechsten Takt merken, damit kein kurzer Klick zwischen zwei Bildern verloren geht
        if (e.IsActionPressed(ArkadeBelegung.Schiessen)) 
        {
            (_haelt, _tipps) = (true, _tipps with { Klick = true });
            // der Klick gilt dort, wo geklickt wurde, auch wenn die Maus bis zum naechsten Bild schon weiter ist
            _klickOrt = e is InputEventMouseButton m ? m.GlobalPosition - _rahmen.GlobalPosition : null;
        }
        if (e.IsActionPressed(ArkadeBelegung.Kraft1)) { _tipps = _tipps with { Seelenhieb = true }; }
        if (e.IsActionPressed(ArkadeBelegung.Kraft2)) { _tipps = _tipps with { Eisenhaut = true }; }
        if (e.IsActionPressed(ArkadeBelegung.Laterne)) { _tipps = _tipps with { Laterne = true }; }
        if (e.IsActionPressed(ArkadeBelegung.Ausweichen)) { _tipps = _tipps with { Ausweichen = true }; }
    }

    public override void _Notification(int was)
    {
        if (_welt is null) { return; }
        if (was == NotificationWMCloseRequest) { StandMerken(false); _laeuft = false; _ton.SofortVerstummen(); }
        else if (was == NotificationApplicationFocusOut || was == NotificationApplicationPaused) { if (!OhnePause) { Pause(); } }
        else if (was == NotificationWMGoBackRequest) { if (_laeuft) { Pause(); } else if (!_ende && !_vorbei && _welt.Uhr > 0) { Spielen(); } }
    }

    /// <summary>Bildschirmrichtung (x nach rechts, y nach oben) in der Halle; die Kamera schaut um 45 Grad gedreht.</summary>
    private static NVec Halle(Vector2 r) => new NVec(r.X - r.Y, -r.X - r.Y) * MathF.Sqrt(0.5f);

    private WachtEingabe Eingabe()
    {
        if (_spieler is { } spieler) { return spieler(); }
        var e = _tipps with { Gehen = Halle(ArkadeEingabe.Richtung()), Halten = _haelt };
        if (_zeiger.Maus)
        {
            return Mauseingabe(e.Klick && _klickOrt is { } k ? k : _rahmen.GetLocalMousePosition(), e.Klick) with
            {
                Gehen = e.Gehen, Halten = e.Halten, Seelenhieb = e.Seelenhieb, Eisenhaut = e.Eisenhaut, Laterne = e.Laterne, Ausweichen = e.Ausweichen,
            };
        }
        var ziel = OhneZielstick ? Vector2.Zero : ArkadeEingabe.Ziel();
        // der Bildschirm-Stick drueckt die Aufgabe ohne Ereignis, darum hier der Zustand statt _haelt
        var schlag = _haelt || e.Klick || (Finger && Input.IsActionPressed(ArkadeBelegung.Schiessen));
        return e with { Klick = false, Halten = false, Schlag = schlag, Richtung = ziel.Length() > 0.3f ? Zielrichtung(ziel) : schlag && ImVisier(2.4f, 70) is { } g ? g.Ort - _welt.Ort : null };
    }

    /// <summary>Was die Maus an diesem Bildpunkt meint: Gegner, Tuer oder Boden. Beim Zuschlagen im Stehen zaehlt nur die Richtung, da ist eine Tuer keine.</summary>
    private WachtEingabe Mauseingabe(Vector2 bildpunkt, bool klick)
    {
        var (boden, gegner) = _bild.Unter(bildpunkt);
        var schlag = (_haelt || klick) && Input.IsActionPressed(ArkadeBelegung.Stehen);
        if (gegner == 0 && !schlag && !TuerNurBoden && _bild.TuerUnter(bildpunkt) is { } t) { boden = _raum.TuerOrt(t); }
        return new WachtEingabe(Zeiger: boden, Gegner: gegner, Klick: klick, Schlag: schlag);
    }

    /// <summary>
    /// Rechter Stick (x nach rechts, y nach oben): die Richtung am Boden, die im Bild genau so aussieht wie der Stick steht. Die Kamera schaut schraeg
    /// herab und staucht das Bild in der Hoehe, ohne Ausgleich zielte man bei schraegem Stick am Gegner vorbei (Weisung ARK-86).
    /// </summary>
    private NVec Zielrichtung(Vector2 stick) => Halle(new Vector2(stick.X, stick.Y / _bild.Stauchung));

    /// <summary>Der naechste Gegner vor dem Helden (Meter, Grad zu jeder Seite des Blicks): den schlaegt er ohne rechten Stick, und dessen Leben zeigt die Anzeige.</summary>
    private Aschling? ImVisier(float weit, float winkel) => _welt.Gegner
        .Where(g => NVec.Distance(g.Ort, _welt.Ort) is > 0.01f and var d && d < weit && NVec.Dot(NVec.Normalize(g.Ort - _welt.Ort), _welt.Blick) > MathF.Cos(Mathf.DegToRad(winkel)))
        .MinBy(g => NVec.DistanceSquared(g.Ort, _welt.Ort));

    public override void _Process(double delta)
    {
        if (_welt is null) { return; }
        FingerZeigen();
        HalleZeichnen();
        StartaufrufeMessen();
        var zeit = MathF.Min((float)delta, 0.1f);
        _ton.Stimmung(WachtKlang.Stimmung(_welt));
        // die beiden Figuren der Wahl stehen wie im Spiel, leicht zur Seite gedreht
        foreach (var v in _vorschau) { v.Held.Zeigen(_welt, new NVec(0.3f, 1), Vector3.Zero, zeit); }
        if (_laeuft)
        {
            // Trefferpause: Figuren und Regeln stehen fuer Augenblicke still, der Ruck der Kamera laeuft weiter; die Spielzeit zaehlt sie nicht
            (var echt, zeit) = (zeit, MathF.Max(0, zeit - _halt));
            _halt = MathF.Max(0, _halt - echt);
            _echt = echt;
            _rest += zeit;
            while (_rest >= WachtWelt.Takt && _laeuft) { _rest -= WachtWelt.Takt; Takt(); }
            if (_ende && (_nachEnde += zeit) > 2.2f)
            {
                _laeuft = false;
                _ton.Leise(true);
                VersuchZaehlen();
                GefallenTafel();
            }
        }
        if (!_laeuft) { return; }
        var unter = _zeiger.Maus && !_ende ? _bild.Unter(_rahmen.GetLocalMousePosition()).Gegner : 0;
        _zeiger.Ueber(unter != 0);
        _bild.Markiert = _anzeige.Gegner = unter != 0 ? unter : _zeiger.Maus ? _welt.Ziel : ImVisier(6, 25)?.Nr ?? 0;
        _bild.Zeigen(Math.Clamp(_rest / WachtWelt.Takt, 0, 1), zeit, _zeiger.Maus ? _rahmen.GetLocalMousePosition() : null, _echt);
        if (_bild.Held.Auftritt) { _ton.Schritt(WachtKlang.Boden(_raum, _welt.Ort), _besitz.Last); }
        _anzeige.Zeigen(zeit);
    }

    /// <summary>Rest der Trefferpause und wirklich vergangene Zeit dieses Bildes (Sekunden).</summary>
    private float _halt, _echt;

    /// <summary>Wucht eines Treffers nach der Waffe in der Hand (Weisung ARK-81 L7): Stoss der Kamera und kurze Pause, beim letzten Schlag laenger.</summary>
    private void Wucht(in WachtEreignis e)
    {
        if (OhneWucht || e.Art is not (WachtArt.Treffer or WachtArt.Zerfallen)) { return; }
        var w = _welt.Waffe.Wucht;
        _halt = MathF.Max(_halt, e.Art == WachtArt.Zerfallen ? w.HaltTod : w.Halt);
        var hin = e.Ort - _welt.Ort;
        _bild.Stossen(hin.Length() < 0.01f ? _welt.Blick : NVec.Normalize(hin), w.Ruck);
    }

    private void Takt()
    {
        var e = Eingabe();
        _tipps = default;
        _bild.Merken();
        _welt.Schritt(e);
        if (!_ende) { _dungeonZeit += WachtWelt.Takt; }
        if (e.Klick && e.Gegner == 0 && !e.Schlag && _welt.Gehziel is { } z) { _bild.Klickring(z); }
        foreach (var was in _welt.Ereignisse)
        {
            _bild.Ereignis(was);
            _anzeige.Ereignis(was);
            _ton.Ereignis(was, _besitz.Waffenart, was.Art == WachtArt.Treffer && _welt.Finden(was.Nr)?.Boss == true);
            Wucht(was);
            _ende |= was.Art == WachtArt.HeldGefallen;
            if (was.Art is WachtArt.Truhe or WachtArt.Schnipsel) { Erledigt().Add(was.Nr); }
            if (was.Art == WachtArt.Schnipsel) { Schnipsel(); }
            if (was.Art == WachtArt.Tuer) { Wechseln(was.Nr); return; }
        }
    }

    // ---------- Tasche, Wachfeuer, Schnipsel ----------

    private bool _inTasche;

    /// <summary>Tasche oeffnen (das Spiel haelt an); am Wachfeuer mit Staerken, Verschmelzen und Herausnehmen.</summary>
    private void Tasche() => Tasche(_welt.AmFeuer);

    private void Tasche(bool amFeuer)
    {
        if (!_laeuft || _ende) { return; }
        (_laeuft, _inTasche) = (false, true);
        _ton.Leise(true);
        _zeiger.Ueber(false);
        _tafel.Tasche(_besitz, amFeuer, new WachtTafel.Grund(_zahlen.Schwert.Schaden, _zahlen.Laterne.Heilt, _zahlen.Held.Leben), () => { Speichern("staerke.json", (_dauerhaft = _dauerhaft.Hoechste(_besitz.Staerkung)).Schreiben()); _anzeige.Runde(_welt); }, Spielen);
    }

    /// <summary>Schnipsel aufgehoben: den naechsten der Geschichte zeigen; ist hier noch keiner dran, ist er verwittert und gibt ein wenig Asche.</summary>
    private void Schnipsel()
    {
        _lesen = _geschichte.Naechster(_dungeon.Abschnitt, WachtGeschichte.Fortschritt(_dungeon.Nummer, _besucht.Count, _dungeon.Raeume.Count));
        _verwittert = _lesen is null;
        if (_verwittert) { _besitz.AscheDazu(5); }
        _laeuft = false;
        _ton.Leise(true);
        _zeiger.Ueber(false);
        if (_lesen is { } s) { _tafel.Schnipsel(s.Titel, s.Text, string.Format(CultureInfo.InvariantCulture, T("gewusst"), s.Gewusst), T("schnipsel_weiter"), Spielen); }
        else { _tafel.Schnipsel(T("karte"), string.Format(CultureInfo.InvariantCulture, T("schnipsel_verwittert"), 5), "", T("schnipsel_weiter"), Spielen); }
    }

    public override void _ExitTree()
    {
        if (_welt is null) { return; }
        GetTree().Root.SizeChanged -= Masse;
        GetViewport().GuiDisableInput = false;
        ArkadeEingabe.Aufraeumen();
        Input.EmulateMouseFromTouch = _mausAusFinger;
        _wege.Dispose();
        ProbeEnde();
    }
}
