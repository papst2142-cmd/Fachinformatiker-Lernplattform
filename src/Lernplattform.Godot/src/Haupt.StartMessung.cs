using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.GodotTeil;
using Tafel = Lernplattform.GodotTeil.TafelModell.Tafel;
using M = Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Umstieg Godot (GU-01 Frage 3a, GU-08 Punkt 3, Luecke L11): Start-Test des Godot-Spiels im echten Godot-Prozess, nur mit
/// <c>--startmessung &lt;bericht.txt&gt;</c> (nie aus der App). Laeuft wie aus der App (Austausch-Ordner, leerer Datenordner) und
/// bedient die echte Tafel: Platzwahl "Starten", Figur anlegen "Los geht's", dann jede Hauptseite (Uebersicht, Reise, Firma,
/// Schalter, Elektromarkt, Moebelhaus, Kaufhaus), Tafel zu, Gehen zum fernsten Ort und zurueck nach Hause, Betreten, Verlassen. Je Schritt
/// ein Messpunkt (ms ab der Handlung bis das Bild mit dem Ergebnis gezeichnet ist) und je Tafelseite die Layoutpruefung
/// (<see cref="StartMessung.Layout"/>); beim Gehen jede Bildzeit. Dazu die Startzeiten (Stadt gerechnet, erstes Stadtbild,
/// vorgewaermt). Am Ende schreibt der Lauf den Bericht und endet wie "Zurueck".
/// </summary>
public partial class Haupt
{
    private StartMessung? _sm;
    private readonly Queue<(string Name, Action Tun, Func<bool> Fertig)> _smSchritte = new();
    private (string Name, Func<bool> Fertig, double Ab, bool Seite)? _smJetzt;
    private bool _smAngekommen, _smGestartet, _smFertig;
    private string? _smZiel;
    private readonly List<string> _smZerlegung = [];
    private double _smFigurAb = -1;
    private readonly List<Zeitbuch.Bild> _smFigurBilder = [];
    private double _smLetztesBild = -1;
    private int _smGehenMitPruefzeilen;
    private readonly MonitorVerlauf _smMonitore = new();

    // GU-16 Punkt 1: Zerlegung je Schritt (Bilder mit Abschnitten, Zeitbuch)
    private readonly List<Zeitbuch.Bild> _smBilder = [];
    private Zeitbuch.Bild? _zbLetztesBild;
    private double _zbAb = -1;
    private long _zbPipelines = -1;

    // Patch 2 Teil 1 (Weisung GU-45au): Summe der Shader-Uebersetzungen an der einen Stelle (Monitore), gleiche fuenf Arten wie bisher
    private static long ZbPipelines() => Monitore.Uebersetzungen();

    /// <summary>Am Anfang jedes _Process: das vorige Bild (Abstand der Bildanfaenge, Abschnitte, neue Shader) abschliessen.</summary>
    private void ZeitbuchBildAnfang()
    {
        if (!Zeitbuch.An)
        {
            // A 1.66.1 (Weisung GU-29 Punkt 2): auch im echten Spiel (aus der App) die ersten 30 s ab dem ersten Stadtbild
            if (StartmessungDatei() is null && (!AusApp || _zeitbuchStart.Fertig))
            {
                return;
            }
            Zeitbuch.An = true;
        }
        var jetzt = SmJetzt();
        var p = ZbPipelines();
        var teile = Zeitbuch.BildNehmen();
        _zbLetztesBild = _zbAb > 0 ? new Zeitbuch.Bild(jetzt - _zbAb, teile, _zbPipelines >= 0 ? p - _zbPipelines : 0) : null;
        _zbAb = jetzt;
        _zbPipelines = p;
        if (_zbLetztesBild is { } b && _ersteBildMs >= 0 && !_zeitbuchStart.Fertig)
        {
            var ticks = Time.GetTicksMsec();
            if (!_zeitbuchStart.Bild(ticks / 1000.0, (ticks - _ersteBildMs) / 1000.0, b) && StartmessungDatei() is null)
            {
                Zeitbuch.An = false;
            }
        }
    }

    /// <summary>A 1.66.1 (Weisung GU-29 Punkt 2): langsame Bilder der ersten 30 s im Spiel, zerlegt fuer den Bericht.</summary>
    private readonly ZeitbuchStart _zeitbuchStart = new();

    private string? StartmessungDatei()
    {
        var a = AlleArgs();
        var i = Array.IndexOf(a, "--startmessung");
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    private static double SmJetzt() => Time.GetTicksUsec() / 1000.0;

    /// <summary>Tafel zeigt den neuesten Stand (kein Neuzeichnen offen, kein Kern im Wechsel).</summary>
    private bool SmTafelGezeichnet() => _spielTafel is { } t && !_kernNeuOeffnen && !_tafelNeuZeichnen && _tafelGezeichnet == t.Fassung;

    /// <summary>Je Bild aus <see cref="SpielBildTakt"/> (nach dem Zeichnen der Tafel des letzten Bilds).</summary>
    private void StartmessungTakt()
    {
        if (_smFertig || StartmessungDatei() is null || _spielTafel is not { } t)
        {
            return;
        }
        var jetzt = SmJetzt();
        if (_sm is null)
        {
            _sm = new StartMessung();
            SmPlan(t);
            _smMonitore.Aufnehmen(_uhr.Elapsed.TotalSeconds, Monitore.Lesen());
        }
        // Bildreihe beim Gehen (Abstand der Bilder)
        if (_smJetzt is { Name: "Gehen zum fernsten Ort" or "Gehen nach Hause" } && _smLetztesBild > 0)
        {
            _sm.Bild("Gehen", jetzt - _smLetztesBild);
            if (_pruefzeilenAktiv)
            {
                _smGehenMitPruefzeilen++;
            }
        }
        _smLetztesBild = jetzt;
        // GU-16: ehrlicher Endpunkt nach "Los geht's": erst wenn auch Verkehr, Bus, Zug und Leute gebaut sind (diese Teile baut das
        // Spiel je Bild einen nach dem Tafelbild, Haupt.Bewegt.cs); Zusatz-Messpunkt, der Tafel-Messpunkt bleibt wie er war
        // GU-19 Punkt 3: Zerlegung auch dieses Endpunkts (alle Bilder ab "Los geht's", Schritte der Tafel eingeschlossen)
        if (_smFigurAb > 0 && _zbLetztesBild is { } fb)
        {
            _smFigurBilder.Add(fb);
        }
        if (_smFigurAb > 0 && _bewegt is not null && _bewegtAufbau >= BewegtTeile)
        {
            _sm.Punkt("Figur anlegen bis alles Bewegte gebaut", jetzt - _smFigurAb);
            _smZerlegung.Add(Zeitbuch.Zerlegung("Figur anlegen bis alles Bewegte gebaut", _smFigurBilder));
            _smFigurBilder.Clear();
            _smFigurAb = -1;
        }
        if (_smJetzt is not null && _zbLetztesBild is { } zb)
        {
            _smBilder.Add(zb);
        }
        if (!_smGestartet)
        {
            // erst wenn Stadt, Vorwaermen und erste Tafel da sind
            if (!_startZeiten.Hat("vorgewaermt") || !SmTafelGezeichnet() || !t.Offen)
            {
                if (jetzt > StartMessung.SchrittLimitMs * 5)
                {
                    SmEnde("Start: Tafel oder Vorwaermen nicht fertig");
                }
                return;
            }
            _smGestartet = true;
            foreach (var n in new[] { "Stadt gerechnet", "aufgebaut", "erstes Stadtbild", "vorgewaermt" })
            {
                if (_startZeiten.Ms(n) is { } ms)
                {
                    _sm.Punkt("Start bis " + n, ms);
                }
                else
                {
                    _sm.Fehlt("Startzeit fehlt: " + n);
                }
            }
            _sm.Punkt("Start bis erste Tafel", jetzt);
            SmLayout("Platzwahl");
        }
        if (_smJetzt is { Name: "Durchsicht" })
        {
            SmDurchsichtTakt(jetzt);   // A 1.66.1 (GU-28 Punkt 3, Haupt.DurchsichtProbe.cs)
        }
        if (_smJetzt is { } da && da.Name.StartsWith("Durchsicht Abstand", StringComparison.Ordinal))
        {
            SmDurchsichtAbstandTakt(jetzt);   // A 1.67.0 (GU-45a, Haupt.DurchsichtAbstand.cs)
        }
        if (_smJetzt is { } s)
        {
            if (!_smAngekommen)
            {
                if (s.Fertig())
                {
                    _smAngekommen = true;   // im naechsten Bild ist dieses Bild gezeichnet
                }
                else if (jetzt - s.Ab > StartMessung.SchrittLimitMs)
                {
                    SmEnde(s.Name + ": nach " + StartMessung.SchrittLimitMs.ToString(CultureInfo.InvariantCulture) + " ms nicht angekommen");
                }
                return;
            }
            _sm.Punkt(s.Name, jetzt - s.Ab);
            // beim Gehen nur die langen Bilder (ab 100 ms) zerlegen, sonst waeren es ueber tausend Eintraege
            var z = s.Name.StartsWith("Gehen", StringComparison.Ordinal)
                ? Zeitbuch.Zerlegung(s.Name + " (nur Bilder ab 100 ms)", _smBilder.Where(b => b.Ms >= 100).ToList())
                : Zeitbuch.Zerlegung(s.Name, _smBilder);
            _smZerlegung.Add(z);
            GD.Print(z);
            _smBilder.Clear();
            if (s.Seite)
            {
                SmLayout(s.Name);
            }
            _smJetzt = null;
            _smAngekommen = false;
            return;   // ein ruhiges Bild zwischen zwei Schritten
        }
        if (_smSchritte.Count == 0)
        {
            SmEnde(null);
            return;
        }
        var (name, tun, fertig) = _smSchritte.Dequeue();
        try
        {
            using (Zeitbuch.Abschnitt("Logik/Handlung"))
            {
                tun();
                TafelBedient();
            }
            _smBilder.Clear();
            _smJetzt = (name, fertig, SmJetzt(), name.StartsWith("Tafel", StringComparison.Ordinal));
            if (name == "Tafel Figur anlegen: Los geht's")
            {
                _smFigurAb = _smJetzt.Value.Ab;
            }
        }
        catch (Exception f)
        {
            SmEnde(name + ": " + f.GetType().Name + " " + f.Message);
        }
    }

    private void SmPlan(Tafel t)
    {
        void Seite(string name, Action tun) => _smSchritte.Enqueue(("Tafel " + name, tun, () => SmTafelGezeichnet() && t.Offen));
        _smSchritte.Enqueue(("Tafel Platzwahl: Starten", () => SmKlick(t, "Starten"), () => SmTafelGezeichnet() && M.Baum.Knopf(t.Teile, "Los geht's") is not null));
        _smSchritte.Enqueue(("Name eintippen", () =>
        {
            var feld = t.Teile.SelectMany(M.Baum.Alle).OfType<M.TextBox>().FirstOrDefault() ?? throw new InvalidOperationException("kein Namensfeld");
            feld.Eintippen("Messlauf");
        }, SmTafelGezeichnet));
        _smSchritte.Enqueue(("Tafel Figur anlegen: Los geht's", () => SmKlick(t, "Los geht's"),
            () => _kern?.Spiel is not null && _spielTafel is { } neu && neu != t || (_kern?.Spiel is not null && SmTafelGezeichnet())));
        // A 1.66.1 (GU-28 Punkt 3): Runde nur fuer die Durchsicht (Weg wie am Lenovo, startmessung.sh "durchsicht_mali")
        if (Arg("--nur-durchsicht"))
        {
            _smSchritte.Enqueue(("Tafel schliessen", () => _spielTafel!.AllesSchliessen(), () => SmTafelGezeichnet() && !_spielTafel!.Offen));
            _smSchritte.Enqueue(("Durchsicht", SmDurchsichtStarten, SmDurchsichtFertig));
            // A 1.67.0 (Weisung GU-45a): mit --durchsicht-abstand dieselbe Durchsicht aus festen Abstaenden, fern bis ganz nah
            // (Haupt.DurchsichtAbstand.cs, nur Messung)
            for (var nr = 0; Arg("--durchsicht-abstand") && nr < DaAbstaende.Length; nr++)
            {
                var n = nr;
                _smSchritte.Enqueue((string.Create(CultureInfo.InvariantCulture, $"Durchsicht Abstand {DaAbstaende[n]:0.0} m"),
                    () => SmDurchsichtAbstandStarten(n), SmDurchsichtAbstandFertig));
            }
            return;
        }
        // nach dem neuen Kern ist _spielTafel eine neue Tafel: die Seiten nehmen immer die aktuelle
        Seite("Uebersicht", () => _spielTafel!.UebersichtOeffnen());
        Seite("Reise", () => _spielTafel!.ReiseOeffnen());
        Seite("Firma", () => _spielTafel!.FirmaOeffnen());
        Seite("Schalter", () => _spielTafel!.SchalterOeffnen());
        Seite("Elektromarkt", () => _spielTafel!.GeschaeftOeffnen("elektromarkt"));
        Seite("Moebelhaus", () => _spielTafel!.GeschaeftOeffnen("moebelhaus"));
        Seite("Kaufhaus", () => _spielTafel!.GeschaeftOeffnen(Kleidung.Laden));
        _smSchritte.Enqueue(("Tafel schliessen", () => _spielTafel!.AllesSchliessen(), () => SmTafelGezeichnet() && !_spielTafel!.Offen));
        bool Angekommen() => _kern?.Spiel is { Geht: false } sp && sp.Jetzt.Ort == _smZiel;
        _smSchritte.Enqueue(("Gehen zum fernsten Ort", () => SmGehen(null), Angekommen));
        _smSchritte.Enqueue(("Gehen nach Hause", () => SmGehen(SpielDaten.OrtZuhause), Angekommen));
        // A 1.66.1 (GU-28 Punkt 3): erstes Durchsicht-Bild und Bilder/s mit und ohne Durchsicht (Haupt.DurchsichtProbe.cs)
        _smSchritte.Enqueue(("Durchsicht", SmDurchsichtStarten, SmDurchsichtFertig));
        _smSchritte.Enqueue(("Innenraum betreten", () =>
        {
            if (_kern?.Spiel is not { KannBetreten: true } sp || !sp.Betreten())
            {
                throw new InvalidOperationException("Betreten nicht moeglich in " + _kern?.Spiel?.Jetzt.Ort + " (" + (_kern?.Spiel is { } s2 ? s2.Stadt.Betreten(s2.Ablauf.Stand) : "kein Spiel") + ")");
            }
        }, () => _kern?.Spiel is { ImInnenraum: true } && _warDrinnen));
        _smSchritte.Enqueue(("Innenraum verlassen", () => _kern!.Spiel!.Verlassen(), () => _kern?.Spiel is { ImInnenraum: false } && !_warDrinnen));
    }

    private static void SmKlick(Tafel t, string text)
    {
        if (M.Baum.Knopf(t.Teile, text) is not { Klick: { } k, IsEnabled: true })
        {
            throw new InvalidOperationException("Knopf fehlt: " + text);
        }
        k();
    }

    /// <summary>Gehen zum fernsten Ort vom jetzigen (Luftlinie der Stehplaetze; <paramref name="ziel"/> = fest, z. B. nach Hause).</summary>
    private void SmGehen(string? ziel)
    {
        var sp = _kern?.Spiel ?? throw new InvalidOperationException("kein Spiel");
        var hier = sp.Szene.Ort(sp.Jetzt.Ort) ?? throw new InvalidOperationException("Ort unbekannt: " + sp.Jetzt.Ort);
        _smZiel = ziel ?? sp.Szene.Orte.Where(o => o.Id != sp.Jetzt.Ort)
            .OrderByDescending(o => ((o.StehX - hier.StehX) * (o.StehX - hier.StehX)) + ((o.StehZ - hier.StehZ) * (o.StehZ - hier.StehZ)))
            .First().Id;
        if (sp.GeheZu(_smZiel) != StadtGrund.Ok)
        {
            throw new InvalidOperationException("kein Weg nach " + _smZiel);
        }
        GD.Print("STARTMESSUNG gehen " + hier.Id + " -> " + _smZiel);
    }

    /// <summary>Layoutpruefung der gezeichneten Tafelseite: jedes sichtbare Text-Teil in der Spalte.</summary>
    private void SmLayout(string seite)
    {
        if (_tafelRolle is not { } rolle || _tafelSpalte is not { } spalte || _sm is null)
        {
            return;
        }
        var r = rolle.GetGlobalRect();
        // Rahmen = Spalte (hoechstens Tafel.Breite, mittig) innerhalb des sichtbaren Bereichs der Rolle. Gegenprobe
        // (--startmessung-gegenprobe): Rahmen rechts 200 Punkte schmaler, die Pruefung muss Texte ueber dem Rand finden
        var sr = spalte.GetGlobalRect();
        var links = Math.Max(r.Position.X, sr.Position.X);
        var rechts = Math.Min(r.End.X, sr.End.X) - (Arg("--startmessung-gegenprobe") ? 200f : 0f);
        var vb = rolle.GetVScrollBar();
        (float, float, float, float)? leiste = vb.IsVisibleInTree() && vb.GetGlobalRect() is var lr
            ? (lr.Position.X, lr.Position.Y, lr.End.X, lr.End.Y) : null;
        var teile = new List<StartMessung.Teil>();
        void Sammeln(Node n)
        {
            foreach (var k in n.GetChildren())
            {
                if (k is not Godot.Control c || !c.IsVisibleInTree())
                {
                    continue;
                }
                var g = c.GetGlobalRect();
                // nur, was im sichtbaren Bereich der Rolle liegt (darunter/darueber: rollt)
                if (g.End.Y > r.Position.Y && g.Position.Y < r.End.Y && c is Godot.Label l && l.Text.Length > 0)
                {
                    var breite = l.AutowrapMode == TextServer.AutowrapMode.Off && !l.Text.Contains('\n')
                        ? l.GetThemeFont("font").GetStringSize(l.Text, Godot.HorizontalAlignment.Left, -1, l.GetThemeFontSize("font_size")).X
                        : 0f;
                    teile.Add(new StartMessung.Teil("Text", l.Text, g.Position.X, g.Position.Y, g.End.X, g.End.Y, links, rechts, breite));
                }
                Sammeln(c);
            }
        }
        Sammeln(spalte);
        var funde = _sm.Layout(seite, teile, leiste);
        GD.Print($"STARTMESSUNG layout {seite}: {teile.Count} Texte, Funde {funde.Count}");
    }

    private void SmEnde(string? fehler)
    {
        _smFertig = true;
        if (fehler is not null)
        {
            _sm?.Fehlt(fehler);
        }
        // GU-17: Nicos Grenzen (Start 2 s / erste Tafel 6 s, Gehen 400/100 ms); Gegenprobe --startmessung-grenzen-gegenprobe =
        // Grenzen auf ein Hundertstel, jede muss rot werden
        // GU-23 (F2 = a): Runde mit laufenden Pruefzeilen (--pruefzeilen-dauernd, Stadt frisch gerechnet): nur die Gehen-Grenzen, und
        // die Pruefzeilen muessen wirklich waehrend des Gehens gerechnet haben (sonst belegt die Runde nichts)
        var dauernd = Arg("--pruefzeilen-dauernd");
        if (dauernd)
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"PRUEFZEILEN DAUERND: fertige Laeufe {_pruefzeilenLaeufe}, Gehen-Bilder mit laufenden Pruefzeilen {_smGehenMitPruefzeilen}"));
            if (_smGehenMitPruefzeilen == 0)
            {
                _sm?.Fehlt("Pruefzeilen liefen nie waehrend des Gehens (Runde belegt nichts)");
            }
        }
        _sm?.GrenzenPruefen("", true, "Gehen", fehler is null && !Arg("--nur-durchsicht"), Arg("--startmessung-grenzen-gegenprobe") ? 0.01 : 1,
            nurGehen: dauernd || Arg("--nur-durchsicht"));
        var bericht = (_sm ?? new StartMessung()).Bericht();
        // GU-16: Zerlegung nur als Angabe hinter dem Ergebnis (kein Messpunkt, aendert gruen/rot nicht)
        if (_smZerlegung.Count > 0)
        {
            bericht += string.Join('\n', _smZerlegung) + "\n" + string.Create(CultureInfo.InvariantCulture, $"ZERLEGUNG Spielkern oeffnen (Hintergrund, zuletzt): {_kernOeffnenMs:0} ms\n");
        }
        // Patch 2 Teil 1 (Weisung GU-45au): Godot-Monitore Anfang -> Ende der Messrunde (nur Angabe, aendert gruen/rot nicht)
        _smMonitore.Aufnehmen(_uhr.Elapsed.TotalSeconds, Monitore.Lesen());
        if (_smMonitore.StartTestZeile() is { } mon)
        {
            bericht += mon + "\n";
        }
        GD.Print(bericht);
        File.WriteAllText(StartmessungDatei()!, bericht);
        CallDeferred(nameof(TafelZurueckZurApp));
    }
}
