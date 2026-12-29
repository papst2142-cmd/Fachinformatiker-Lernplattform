using Godot;
using FileAccess = Godot.FileAccess;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// "Pfade von Aeterna", Teil A: Aufbau-Echtzeit-Strategie. Prototyp "Flussschlucht" (Weisung AE-26): ein ganzes Level mit 3 Tagen und
/// 2 Naechten, von der Ankunft bis zum erwachten Obelisken der Wurzeln. Spielablauf in <see cref="AeSim"/>, Bild in <see cref="AeBild"/>,
/// Eingabe in <see cref="AeSteuerung"/>, Oberflaeche in <see cref="AeOberflaeche"/>, Proben und Messungen in <see cref="AeProben"/>.
/// </summary>
public partial class Aeterna : ArkadeSpiel
{
    public const string Pfad = "res://arkade/arkade_aeterna_a/";
    public AeSim Sim { get; private set; } = null!;
    public AeBild Bild { get; private set; } = null!;
    public AeSteuerung Steuerung { get; private set; } = null!;
    public AeOberflaeche Oberflaeche { get; private set; } = null!;
    private AeTon _ton = null!;
    public bool Pausiert { get; set; }
    public double Spielzeit { get; private set; }
    private double _rest, _jetzt;
    private GebArt? _baut;
    private Vector3? _palisadeAnfang;
    private float _bauDreh;
    private ArkadeSchild? _starttafel;
    private bool _ende;
    public bool Probe { get; private set; }
    public double Bestwert { get; set; } = 2400;

    /// <summary>
    /// Kleinstes Fenster am PC: die Oberflaeche ist fuer mindestens so viel Platz gebaut. Im kleineren Fenster lagen Knoepfe unter dem Rand
    /// („Spiel verlassen“ war bei 640 x 360 nicht zu erreichen, gefunden auf echtem Windows).
    /// </summary>
    public static readonly Vector2I KleinstesFenster = new(1280, 720);
    private Vector2I? _fensterVorher;

    protected override void Beginnen()
    {
        // am Tablet und Handy bestimmt das Geraet die Groesse
        if (!OS.HasFeature("mobile"))
        {
            _fensterVorher = GetWindow().MinSize;
            GetWindow().MinSize = KleinstesFenster;
        }
        var args = OS.GetCmdlineUserArgs();
        Probe = args.Any(a => a.StartsWith("--probe", StringComparison.Ordinal) || a == "--bild" || a == "--messen");
        ArkadeEingabe.Einrichten(Kontext.Tasten);
        // eigene Tasten dieses Spiels (gelten nur, solange es laeuft)
        ArkadeEingabe.Taste(ArkadeBelegung.Ausweichen, "PageDown");
        ArkadeEingabe.Taste(ArkadeBelegung.Schiessen, "PageUp");
        ArkadeEingabe.Taste(ArkadeBelegung.Kraefte, "B");
        ArkadeEingabe.Taste(ArkadeBelegung.Kraft2, "E");
        ArkadeEingabe.Knopf(ArkadeBelegung.Springen, "Back");
        ArkadeEingabe.Knopf(ArkadeBelegung.Karte, "LS");
        // Controller wie die Maus (ARK-86): Steuerkreuz fuer Baumenue, Feldbuch und „ins Licht“, LB = Umschalt, rechter Stick gedrueckt = drehen
        ArkadeEingabe.Knopf(ArkadeBelegung.Kraefte, "Hoch");
        ArkadeEingabe.Knopf(ArkadeBelegung.Kraft2, "Runter");
        ArkadeEingabe.Knopf(ArkadeBelegung.Ausruestung, "Rechts");
        ArkadeEingabe.Knopf(ArkadeBelegung.Stehen, "LB");
        ArkadeEingabe.Knopf(ArkadeBelegung.Waffe, "RS");
        // Maus: links waehlen, rechts Befehl (die Steuerung liest die Maus selbst und nimmt bei diesen Aufgaben nur Controller-Knoepfe;
        // hier stehen sie, damit die Starttafel die echte Belegung zeigt: Maussymbol statt Taste F)
        ArkadeEingabe.MausTaste(ArkadeBelegung.Handeln, MouseButton.Left);
        ArkadeEingabe.MausTaste(ArkadeBelegung.Laterne, MouseButton.Right);
        // am Tablet heissen die Zeichen der Starttafel wie die Knoepfe auf dem Bildschirm (ohne sie standen dort Kennungen wie arkade_laterne)
        ArkadeEingabe.FingerNamen(new Dictionary<string, string>
        {
            [ArkadeBelegung.Handeln] = "Tippen",
            [ArkadeBelegung.Laterne] = "Tippen",
            [ArkadeBelegung.Kraefte] = "Bauen",
            [ArkadeBelegung.Springen] = "Pause",
            [ArkadeBelegung.Pause] = "Übersicht",
        });
        var werte = AeWerte.Laden(FileAccess.FileExists(Pfad + "werte.json") ? FileAccess.GetFileAsString(Pfad + "werte.json") : null);
        // Bestwert B steht in werte.json (nur .json kommt ins Paket, eine .txt fehlte dort)
        if (werte.Bestwert > 0)
        {
            Bestwert = werte.Bestwert;
        }
        var karte = new AeKarte();
        AeKulisse.Einfach = Kontext.Grafik == ArkadeGrafik.Niedrig; // vor dem Aufbau: danach stehen die Shader fest
        Bild = new AeBild { Name = "Bild" };
        AddChild(Bild);
        var lib = GD.Load<MeshLibrary>(Pfad + "modelle.res");
        var wege = new AeWege(karte, Bild.GetWorld3D());
        Sim = new AeSim(werte, karte, wege) { Protokoll = Kontext.Protokoll, AlterGrundrissFuerProbe = OS.GetCmdlineUserArgs().Contains("--alter-grundriss") };
        Bild.Aufbauen(Sim, lib);
        var fels = Bild.Modell("fels").GetAabb();
        Sim.FelsRadius = Mathf.Max(Mathf.Max(-fels.Position.X, fels.End.X), Mathf.Max(-fels.Position.Z, fels.End.Z));
        foreach (var art in Enum.GetValues<GebArt>())
        {
            // die Bruecke hat ihren eigenen Belag im Wegnetz, durch das Tor geht man hindurch, Mauern sperrt das Netz als ganze Stuecke
            if (art is not (GebArt.Bruecke or GebArt.Tor) && !AeSim.Mauer(art))
            {
                Sim.Umrisse[art] = Bild.Grundriss(art);
            }
        }
        Sim.Neu();
        Steuerung = new AeSteuerung { Name = "Steuerung" };
        AddChild(Steuerung);
        Steuerung.Einrichten(Sim, Bild);
        Steuerung.Geraet = Geraet;
        Oberflaeche = new AeOberflaeche { Name = "Oberflaeche" };
        AddChild(Oberflaeche);
        Oberflaeche.Aufbauen(Sim, Bild, Kontext.Touch);
        _ton = new AeTon(Kontext.Ton) { Name = "Ton" };
        AddChild(_ton);
        Verbinden();
        Starttafel();
        Bild.Schatten = Kontext.Grafik != ArkadeGrafik.Niedrig;
        // Stufen ohne mehr Aufrufe (Grenze 125 000 / 32 gilt auf allen): niedrig ohne Schatten, mittel Schatten 2048, hoch Schatten 4096
        // mit weichem Rand und Kantenglaettung (MSAA 2x)
        RenderingServer.DirectionalShadowAtlasSetSize(Kontext.Grafik == ArkadeGrafik.Hoch ? 4096 : 2048, true);
        RenderingServer.DirectionalSoftShadowFilterSetQuality(Kontext.Grafik == ArkadeGrafik.Hoch ? RenderingServer.ShadowQuality.SoftLow : RenderingServer.ShadowQuality.Hard);
        GetViewport().Msaa3D = Kontext.Grafik == ArkadeGrafik.Hoch ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled;
        Kontext.Protokoll?.Invoke("AETERNA bereit");
        if (System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--spielprobe") is var sp and >= 0 && sp + 1 < OS.GetCmdlineUserArgs().Length)
        {
            AddChild(new AeSpielprobe(this, OS.GetCmdlineUserArgs()[sp + 1], OS.GetCmdlineUserArgs().Contains("--gegenprobe")));
        }
        if (Probe)
        {
            var p = new AeProben(this) { Name = "Proben" };
            AddChild(p);
            Steuerung.Rand = false;
        }
        SanftAnfangen();
    }

    private void Verbinden()
    {
        Steuerung.Klick += Klick;
        Steuerung.Befehl += Befehl;
        Steuerung.RahmenFertig += r =>
        {
            var l = Steuerung.ImRahmen(r);
            Bild.Auswahl.Clear();
            foreach (var p in l)
            {
                Bild.Auswahl.Add(p.Id);
            }
            Bild.GewaehltesGebaeude = -1;
            Bild.GewaehltesWesen = -1;
        };
        Steuerung.Abbruch += () => ObersteSchliessen();
        Oberflaeche.Bauen = a =>
        {
            if ((int)a < 0)
            {
                Abbrechen();
                return;
            }
            if (a == GebArt.Lager2)
            {
                if (Sim.Bauverbot(a, AeKarte.Lager) is { } grund)
                {
                    Melden(grund);
                }
                else if (Sim.Bauplan(a, AeKarte.Lager, 0) is not null)
                {
                    _ton.Spielen("bauplan");
                }
                return;
            }
            if (a == GebArt.Bruecke)
            {
                if (Sim.Bauverbot(a, Vector3.Zero) is { } grund)
                {
                    Melden(grund);
                    return;
                }
                Sim.Bauplan(a, Vector3.Zero, 0);
                _ton.Spielen("bauplan");
                return;
            }
            _baut = a;
            _palisadeAnfang = null;
            Steuerung.TippenWaehlt = true;
            // „Dazu waehlen“ gilt den Leuten, nicht dem Setzen: sonst baute der Finger ungefragt mehrere
            Steuerung.Mehrere = false;
        };
        Oberflaeche.Faehigkeit = Faehigkeit;
        Oberflaeche.Mehrere = an =>
        {
            Steuerung.Mehrere = an ?? Steuerung.Mehrere;
            return Steuerung.Mehrere;
        };
        Oberflaeche.Pausieren = PauseUmschalten;
        Oberflaeche.Menue = () => PauseMenue(true);
        Oberflaeche.AuswahlWeg = AuswahlWeg;
        Oberflaeche.Weiter = () => PauseMenue(false);
        Oberflaeche.AmMorgen = () =>
        {
            AmMorgenNeu();
            PauseMenue(false);
            Melden("Zurück am letzten Morgen");
        };
        Oberflaeche.Verlassen = Verlassen;
    }

    private void Starttafel()
    {
        // die eine Tafel mit Funktion und Tasten, in der Welt an der Landestelle (Nico: keine eingeblendeten Hinweise)
        _starttafel = new ArkadeSchild(Geraet, StartZeilen(Kontext.Touch), breite: 5.6f, unterkante: 0.4f);
        AddChild(_starttafel);
        // rechts neben der Landestelle: mitten im Startbild, und die Leute stehen nicht vor der Schrift
        var ort = Sim.Karte.Auf(AeKarte.Landestelle + new Vector3(6, 0, -2));
        _starttafel.Position = ort;
        _starttafel.Rotation = new Vector3(Mathf.DegToRad(-30), 0, 0);
    }

    /// <summary>Zeilen der Starttafel (auch fuer die Umlaut-Probe).</summary>
    public static IReadOnlyList<ArkadeSchild.Zeile> StartZeilen(bool touch) =>
    [
        new("Führe die Expedition zum Obelisken", [], "Lager bauen, sammeln, Brücke bauen, nachts ins Licht"),
        new("Wählen", [ArkadeBelegung.Handeln], touch ? "lange halten und ziehen für mehrere" : "ziehen für mehrere"),
        new("Befehl", [ArkadeBelegung.Laterne], touch ? "nach dem Wählen: gehen, fällen, bauen, angreifen" : "auf Boden, Baum, Baustelle oder Wesen"),
        new("Baumenü", [ArkadeBelegung.Kraefte]),
        new("Pause", [ArkadeBelegung.Springen], "Befehle gehen auch in der Pause"),
        new("Übersicht", [ArkadeBelegung.Pause]),
    ];

    /// <summary>Gegenprobe AE-60: zeichnet wie TP1 nur die fertigen Rechenschritte.</summary>
    public bool RuckelnFuerProbe { get; set; }

    /// <summary>Hoechstens so viele Schritte je Bild (die Spielprobe erhoeht es, um im echten Ablauf schneller vorzuspulen).</summary>
    public int SchritteJeBild { get; set; } = 8;

    public override void _Process(double delta)
    {
        _jetzt += delta;
        if (!_ende && !Pausiert && !Probe)
        {
            Spielzeit += delta;
            _rest += delta;
            var n = 0;
            while (_rest >= AeSim.Schritt && n < SchritteJeBild)
            {
                Sim.Schritt1();
                _rest -= AeSim.Schritt;
                n++;
            }
        }
        Ereignisse();
        Vorschau();
        // die Durchlauf-Probe rechnet selbst weiter und zeichnet nur fertige Schritte
        Bild.Anteil = Probe || RuckelnFuerProbe ? 1 : Mathf.Clamp((float)(_rest / AeSim.Schritt), 0, 1);
        Bild.Zeichnen(_jetzt);
        var auswahl = Sim.S.Leute.Where(p => Bild.Auswahl.Contains(p.Id)).ToList();
        Oberflaeche.Zeichnen(_jetzt, Pausiert, auswahl, Sim.Geb(Bild.GewaehltesGebaeude), Sim.Wes(Bild.GewaehltesWesen), _baut);
        if (_starttafel is not null && Spielzeit > 240)
        {
            _starttafel.QueueFree();
            _starttafel = null;
        }
        if (!_ende && (Sim.S.Sieg || Sim.S.Niederlage) && !Probe)
        {
            Ende();
        }
    }

    public void StarttafelWeg()
    {
        _starttafel?.QueueFree();
        _starttafel = null;
    }

    private void Ereignisse()
    {
        foreach (var e in Sim.Ereignisse)
        {
            _ton.Spielen(e.Was);
            switch (e.Was)
            {
                case "nacht":
                    Melden("Die Nacht bricht an. Bleibt im Licht!");
                    break;
                case "morgen":
                    Melden($"Morgen, Tag {Sim.Tag}. Gespeichert.");
                    break;
                case "bauplan_frei":
                    Melden("Neuer Bauplan: Holzbrücke (im Baumenü)");
                    break;
                case "held_faellt":
                    Melden("Ein Forschender ist umgefallen: am Lagerfeuer zurückrufen");
                    break;
                case "versiegelt":
                    Melden("Ein Schattenriss ist versiegelt");
                    break;
                case "zurueck":
                    Melden("Zurück am Lagerfeuer: wieder auf den Beinen");
                    break;
            }
        }
        Sim.Ereignisse.Clear();
    }

    private void Melden(string t) => Oberflaeche.Melden(t, _jetzt);

    /// <summary>Nur fuer die Probe: eine Meldung zeigen, wie das Spiel sie zeigt (Kontrast-Pruefung bei Nacht, Weisung AE-44 Fund 1).</summary>
    public void MeldenFuerProbe(string t) => Melden(t);

    public override void _UnhandledInput(InputEvent e)
    {
        if (_ende)
        {
            return;
        }
        if (e.IsActionPressed(ArkadeBelegung.Pause))
        {
            if (!ObersteSchliessen())
            {
                PauseMenue(true);
            }
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e.IsActionPressed(ArkadeBelegung.Springen) && !e.IsEcho())
        {
            PauseUmschalten();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e is InputEventKey or InputEventJoypadButton)
        {
            if (e.IsActionPressed(ArkadeBelegung.Kraft1))
            {
                Faehigkeit("spaehen");
            }
            else if (e.IsActionPressed(ArkadeBelegung.Kraft2))
            {
                Faehigkeit("licht");
            }
            else if (e.IsActionPressed(ArkadeBelegung.Kraft3))
            {
                Faehigkeit("reparieren");
            }
            else if (e.IsActionPressed(ArkadeBelegung.Ausruestung))
            {
                Oberflaeche.FeldbuchZeigen();
            }
            else if (e.IsActionPressed(ArkadeBelegung.Kraefte))
            {
                if (_baut is not null)
                {
                    Abbrechen();
                }
                else
                {
                    // liegt eine grosse Tafel davor, holt die Taste das Baumenue nach vorn
                    Oberflaeche.BauOffen = !Oberflaeche.BauOffen || Oberflaeche.FeldbuchOffen || Oberflaeche.PauseOffen;
                }
            }
            else if (e.IsActionPressed(ArkadeBelegung.Karte))
            {
                Steuerung.ZielAbstand = Steuerung.ZielAbstand > 80 ? 34 : 105;
                if (Steuerung.ZielAbstand > 80)
                {
                    Steuerung.Fokus = new Vector3(2, 0, -6);
                }
            }
        }
    }

    private void PauseMenue(bool an)
    {
        Oberflaeche.PauseZeigen(an);
        Pausiert = an;
    }

    /// <summary>Pause an/aus. Aus der Uebersicht heraus geht sie mit zu: sonst liefe das Spiel hinter ihr weiter.</summary>
    private void PauseUmschalten()
    {
        if (Oberflaeche.PauseOffen)
        {
            PauseMenue(false);
        }
        else
        {
            Pausiert = !Pausiert;
        }
    }

    /// <summary>Esc bzw. Start und B am Controller: schliesst das, was obenauf liegt; falsch, wenn nichts offen war.</summary>
    private bool ObersteSchliessen()
    {
        if (_ende)
        {
            return false;
        }
        if (Oberflaeche.FeldbuchOffen)
        {
            Oberflaeche.FeldbuchZeigen();
        }
        else if (Oberflaeche.PauseOffen)
        {
            PauseMenue(false);
        }
        else if (_baut is not null)
        {
            Abbrechen();
        }
        else if (Oberflaeche.BauOffen)
        {
            Oberflaeche.BauOffen = false;
        }
        else
        {
            return false;
        }
        return true;
    }

    private void AuswahlWeg()
    {
        Bild.Auswahl.Clear();
        Bild.GewaehltesGebaeude = Bild.GewaehltesWesen = -1;
        Steuerung.Mehrere = false;
    }

    /// <summary>Der Stand vom letzten Morgen: was gewaehlt war oder gerade gesetzt wurde, gibt es dort vielleicht noch nicht.</summary>
    private void AmMorgenNeu()
    {
        AuswahlWeg();
        Abbrechen();
        Oberflaeche.BauOffen = false;
        Sim.AmMorgenNeu();
    }

    private void Abbrechen()
    {
        _baut = null;
        _palisadeAnfang = null;
        Steuerung.TippenWaehlt = false;
        Steuerung.Mehrere = false;
        Bild.Vorschau(null, Vector3.Zero, 0, false);
    }

    private void Vorschau()
    {
        if (_baut is not { } a)
        {
            return;
        }
        if (Steuerung.Boden(Steuerung.ZeigerJetzt) is not { } p)
        {
            return;
        }
        if (AeSim.Mauer(a) && _palisadeAnfang is { } s)
        {
            var d = p - s;
            _bauDreh = Mathf.Atan2(-d.Z, d.X);
        }
        Bild.Vorschau(a, p, _bauDreh, Sim.Bauverbot(a, p) is null);
    }

    private void Klick(Treffer t, bool dazu)
    {
        if (_ende)
        {
            return;
        }
        if (_baut is { } a)
        {
            if (AeSim.Mauer(a))
            {
                if (_palisadeAnfang is not { } s)
                {
                    _palisadeAnfang = t.Boden;
                    return;
                }
                var n = Sim.PalisadenLinie(s, t.Boden, a);
                Melden(n > 0 ? $"{n} Stücke {AeOberflaeche.GebName(a)} geplant" : $"Hier kann keine {AeOberflaeche.GebName(a)} stehen");
                _ton.Spielen("bauplan");
                Abbrechen();
                return;
            }
            if (Sim.Bauverbot(a, t.Boden) is { } grund)
            {
                Melden(grund);
                return;
            }
            Sim.Bauplan(a, t.Boden, _bauDreh);
            _ton.Spielen("bauplan");
            if (!Steuerung.Dazu)
            {
                Abbrechen();
            }
            return;
        }
        Bild.GewaehltesGebaeude = -1;
        Bild.GewaehltesWesen = -1;
        if (!dazu)
        {
            Bild.Auswahl.Clear();
        }
        if (t.Person is { } p)
        {
            // Wachen werden als Trupp gewaehlt
            foreach (var q in Sim.S.Leute.Where(q => q.Id == p.Id || (p.Gruppe >= 0 && q.Gruppe == p.Gruppe)))
            {
                Bild.Auswahl.Add(q.Id);
            }
            _ton.Spielen("waehlen");
        }
        else if (t.Wesen is { } w)
        {
            Bild.GewaehltesWesen = w.Id;
        }
        else if (t.Gebaeude is { } g)
        {
            Bild.GewaehltesGebaeude = g.Id;
            // das Haus zeigt seine Knoepfe an derselben Stelle wie das Baumenue
            Oberflaeche.BauOffen = false;
        }
        else if (Sim.RissBei(t.Boden) is { } r)
        {
            // Nico TP1: zeigen, dass der Riss zu zerstoeren ist und wie weit
            Melden($"Schattenriss im {(r.Name == "Ost" ? "Osten" : "Westen")}: noch {Sim.RissStufe(r) * 10} % offen. Kämpfer hinschicken, um ihn zu zerstören.");
        }
    }

    private void Befehl(Treffer t)
    {
        if (_ende)
        {
            return;
        }
        if (_baut is not null)
        {
            Abbrechen();
            return;
        }
        var leute = Sim.S.Leute.Where(p => Bild.Auswahl.Contains(p.Id)).ToList();
        if (leute.Count == 0)
        {
            Klick(t, false);
            return;
        }
        if (t.Obelisk && Sim.S.GolemBesiegt)
        {
            Sim.ObeliskBefehl(leute);
        }
        else
        {
            var riss = t.Wesen is null ? Sim.RissBei(t.Boden) : null;
            Sim.Befehl(leute, t.Boden, t.Quelle, t.Gebaeude, t.Wesen, t.Fund, riss);
            // Nico TP1: nie still nichts tun, sondern sagen, was fehlt
            if (riss is not null)
            {
                var kaempfer = leute.Where(p => AeSim.Kaempfer(p.Beruf) && !p.Umgefallen).ToList();
                Melden(kaempfer.Count == 0 ? "Arbeiter und Träger können keinen Riss angreifen: Wachen anwerben"
                    : !Sim.Wege.Erreichbar(kaempfer[0].Pos, riss.Pos, 6) ? (Sim.S.Gebaeude.Any(g => g.Art == GebArt.Bruecke && g.Fertig)
                        ? "Kein Weg zu diesem Riss" : "Kein Weg über den Fluss: Für diesen Riss braucht ihr zuerst die Holzbrücke. Den Bauplan verrät der Runenstein.")
                    : $"{kaempfer.Count} greifen den Schattenriss an");
            }
            else if (t.Wesen is { Art: WesenArt.Golem } gol && !Sim.Verwundbar(gol))
            {
                Melden(Sim.S.Risse.Count(r => !r.Versiegelt) == 1 ? "Der Golem ist unverwundbar: Ein Schattenriss ist noch offen" : "Der Golem ist unverwundbar: Beide Schattenrisse sind noch offen");
            }
        }
        _ton.Spielen("befehl");
    }

    private void Faehigkeit(string was)
    {
        string? grund = null;
        var teile = was.Split(':');
        switch (teile[0])
        {
            case "spaehen":
                // ueber den Knopf ausgeloest: dorthin, wo die Ansicht steht (unter dem Knopf selbst liegt kein gemeinter Ort)
                var ziel = GetViewport().GuiGetHoveredControl() is BaseButton ? Steuerung.Fokus : Steuerung.Boden(Steuerung.ZeigerJetzt) ?? Steuerung.Fokus;
                grund = Sim.Spaehen(ziel);
                break;
            case "reparieren":
                grund = Sim.Reparieren();
                break;
            case "licht":
                Sim.AlleInsLicht();
                Melden("Alle gehen ins Licht");
                break;
            case "obelisk":
                if (Sim.HeldVon(Beruf.Professor) is { } prof)
                {
                    Sim.ObeliskBefehl([prof]);
                }
                break;
            case "rueckruf":
                if (Sim.HeldVon((Beruf)int.Parse(teile[1], System.Globalization.CultureInfo.InvariantCulture)) is { } held)
                {
                    grund = Sim.Zurueckrufen(held);
                }
                break;
            case "anwerben":
                grund = Sim.Anwerben((Beruf)int.Parse(teile[1], System.Globalization.CultureInfo.InvariantCulture));
                break;
            case "abreissen":
                if (Sim.Geb(int.Parse(teile[1], System.Globalization.CultureInfo.InvariantCulture)) is { } ab)
                {
                    Sim.Abreissen(ab);
                    Bild.GewaehltesGebaeude = -1;
                    Melden($"{AeOberflaeche.GebName(ab.Art)} abgerissen, die Hälfte des Materials ist zurück");
                }
                break;
            case "freigeben":
                if (Sim.Geb(int.Parse(teile[1], System.Globalization.CultureInfo.InvariantCulture)) is { } frei)
                {
                    Sim.Freigeben(frei);
                }
                break;
            case "abbrechen":
                if (Sim.Geb(int.Parse(teile[1], System.Globalization.CultureInfo.InvariantCulture)) is { } g)
                {
                    Sim.Abbrechen(g);
                    Bild.GewaehltesGebaeude = -1;
                }
                break;
        }
        if (grund is not null)
        {
            Melden(grund);
        }
        else
        {
            _ton.Spielen("befehl");
        }
    }

    // ---------------- Ende, Zeit und Bestenliste (ARK-39)
    /// <summary>Nur fuer die Probe: die Ende-Tafel zeigen wie im Spiel (Weisung AE-33: Beleg Zeit, Bestzeit, Platz).</summary>
    public void EndeFuerProbe() => Ende();

    /// <summary>Nur fuer die Probe: eigene Bestenliste im Ausgabeordner (sonst sammelten sich die Probe-Laeufe in der echten Liste).</summary>
    public string? BestenlisteFuerProbe { get; set; }

    private void Ende()
    {
        _ende = true;
        Abbrechen();
        if (Sim.S.Niederlage)
        {
            Oberflaeche.EndeZeigen("Das Lager ist gefallen.\nDer Abschnitt beginnt am letzten Morgen neu; die Zeit läuft weiter.",
            [
                ("Am letzten Morgen weiter", () => { Oberflaeche.EndeWeg(); AmMorgenNeu(); _ende = false; }),
                ("Spiel verlassen", () => Oberflaeche.Verlassen?.Invoke()),
            ]);
            return;
        }
        Erfolg("arkade_aeterna_a_geschafft");
        var pfad = BestenlisteFuerProbe ?? (Kontext.Speicherort.TrimEnd('/') + "/bestenliste.json");
        var liste = AeBestenliste.Laden(pfad, Bestwert);
        var alteBest = liste.Bestzeit;
        var platz = liste.Eintragen("Du", Spielzeit);
        liste.Speichern(pfad);
        Oberflaeche.EndeZeigen(
            $"Der Obelisk der Wurzeln ist erwacht!\nIn der Ferne landet ein Drache.\n\nAbschnitt Flussschlucht: {AeBestenliste.Uhr(Spielzeit)}" +
            $"{(Sim.Neustarts > 0 ? $" (mit {Sim.Neustarts} Neustarts)" : "")}\nBestzeit: {AeBestenliste.Uhr(Math.Min(alteBest ?? double.MaxValue, Spielzeit))}   Platz {platz}",
            [("Zurück zur Arkadehalle", () => Oberflaeche.Verlassen?.Invoke())],
            liste.Liste.Take(10).Select(e => (e.Wer, AeBestenliste.Uhr(e.Sekunden))));
    }

    private void Verlassen()
    {
        ArkadeEingabe.Aufraeumen();
        Beenden(Sim.S.Sieg ? 1 : 0);
    }

    public void ZeitFuerProbe(double s) => Spielzeit = s;

    public override void _ExitTree()
    {
        Sim?.Wege.Dispose();
        if (_fensterVorher is { } kleinstes)
        {
            GetWindow().MinSize = kleinstes;
        }
        // Schatten und Kantenglaettung gelten fuer das ganze Programm: zurueck auf die Einstellungen des Projekts
        RenderingServer.DirectionalShadowAtlasSetSize((int)ProjectSettings.GetSetting("rendering/lights_and_shadows/directional_shadow/size", 4096), true);
        RenderingServer.DirectionalSoftShadowFilterSetQuality((RenderingServer.ShadowQuality)(int)ProjectSettings.GetSetting("rendering/lights_and_shadows/directional_shadow/soft_shadow_filter_quality", 2));
        if (GetViewport() is { } v)
        {
            v.Msaa3D = (Viewport.Msaa)(int)ProjectSettings.GetSetting("rendering/anti_aliasing/quality/msaa_3d", 0);
        }
    }
}
