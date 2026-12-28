using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Regelprobe ohne Bild (Plan AEB-21 Abschnitt 6), Aufruf <c>--headless -- --kennung arkade_aeterna_b --regelprobe</c>. Ein fester Bauplan muss jede
/// Mission mit jedem erlaubten Drachen schaffen; ohne Tuerme muss sie verloren gehen (Gegenprobe). Dazu die einzelnen Regeln, jede mit einem Fall,
/// der anders ausgehen muss. Zeilen beginnen mit <c>REGEL</c> oder <c>FEHLER:</c>.
/// </summary>
public sealed class DrRegelprobe(DrWerte werte, Func<string, DrKarte> karte)
{
    /// <summary>
    /// Wie der Probespieler spielt: Bauplan der Reihe nach, sobald das Geld reicht (Sockel, Turm, Stufe ab 1). <paramref name="Fuehren"/> = er schickt
    /// den Drachen zu den Wesen und nutzt den Drachenruf; <paramref name="RufenBei"/> = er ruft die naechste Welle, sobald hoechstens so viele Wesen
    /// auf dem Feld sind (-1 = er wartet, bis sie von selbst kommt).
    /// </summary>
    public sealed record Plan((int Sockel, string Art, int Stufe)[] Bauen, bool Fuehren = true, int RufenBei = -1);

    private static readonly (int, string, int)[] Prolog =
        [(2, "kristall", 1), (0, "bogen", 1), (4, "kristall", 1), (2, "kristall", 2), (3, "kanone", 1), (4, "kristall", 2), (2, "kristall", 3)];

    private static readonly (int, string, int)[] Wilds1 =
        [(6, "kristall", 1), (3, "gift", 1), (11, "gift", 1), (8, "kristall", 1), (6, "kristall", 2), (9, "bogen", 1), (3, "gift", 2), (11, "gift", 2), (8, "kristall", 2), (6, "kristall", 3), (0, "bogen", 1), (9, "bogen", 2), (1, "kristall", 1)];

    private static readonly (int, string, int)[] Wilds2 =
        [(6, "kristall", 1), (3, "gift", 1), (8, "wache", 1), (11, "gift", 1), (9, "kristall", 1), (6, "kristall", 2), (3, "gift", 2), (11, "gift", 2), (9, "kristall", 2), (6, "kristall", 3), (0, "bogen", 1), (10, "bogen", 1), (8, "wache", 2), (1, "kristall", 1)];

    private int _fehler;

    public static (int Sockel, string Art, int Stufe)[] Bauplan(string mission) => mission switch
    {
        "prolog" => Prolog,
        "wilds_1" => Wilds1,
        "wilds_2" => Wilds2,
        _ => throw new ArgumentException($"kein Bauplan fuer {mission}"),
    };

    /// <summary>Alle Pruefungen; gibt die Zahl der Fehler zurueck.</summary>
    public int Alle()
    {
        foreach (var (name, m) in werte.Missionen)
        {
            Tabellen(name, m);
            var (mit, ohneReihen) = (Zwischenraum(name, false), Zwischenraum(name, true));
            Pruefen($"{name}: kein Wesen laeuft durch ein anderes", mit > -Streifen, $"engste Stelle {mit:0.00} m");
            Pruefen($"{name}: Gegenprobe ohne Reihen stecken sie ineinander", ohneReihen < 2 * -Streifen, $"{ohneReihen:0.00} m");
            var beste = float.MaxValue;
            var wie = "";
            foreach (var d in m.Drachen)
            {
                var ruhig = Spielen(name, d, new Plan(Bauplan(name)));
                Pruefen($"{name} {d}: Bauplan gewinnt", ruhig.Phase == DrPhase.Sieg && ruhig.Sterne >= 2, Text(ruhig));
                var nochmal = Spielen(name, d, new Plan(Bauplan(name)));
                Pruefen($"{name} {d}: gleiche Eingaben, gleiches Ergebnis", (ruhig.Zeit, ruhig.Leben, ruhig.Kristalle) == (nochmal.Zeit, nochmal.Leben, nochmal.Kristalle), Text(nochmal));
                var ohne = Spielen(name, d, new Plan([]));
                Pruefen($"{name} {d}: Gegenprobe ohne Tuerme verliert, auch mit gefuehrtem Drachen", ohne.Phase == DrPhase.Niederlage, Text(ohne));
                var nichts = Spielen(name, d, new Plan([], Fuehren: false));
                Pruefen($"{name} {d}: Gegenprobe wer nichts tut, verliert", nichts.Phase == DrPhase.Niederlage, Text(nichts));
                var halb = Spielen(name, d, new Plan(Bauplan(name)[..2], Fuehren: false));
                Pruefen($"{name} {d}: zwei Tuerme und ein wartender Drache reichen nicht", halb.Phase == DrPhase.Niederlage, Text(halb));
                // frueh rufen spart Zeit und bringt Bonus, macht es aber schwerer: die schnellste gewonnene Fassung zaehlt
                foreach (var (bei, eilig) in Enumerable.Range(0, 20).Select(bei => (bei, Spielen(name, d, new Plan(Bauplan(name), RufenBei: bei)))).Where(e => e.Item2.Phase == DrPhase.Sieg))
                {
                    if (eilig.Zeit < beste)
                    {
                        (beste, wie) = (eilig.Zeit, $"{d}, ruft bei {bei} Wesen: {Text(eilig)}");
                    }
                }
                Pruefen($"{name} {d}: frueher rufen geht und ist schneller", beste < ruhig.Zeit, $"{beste:0.0} statt {ruhig.Zeit:0.0} s");
            }
            Pruefen($"{name}: Bestwert ist die beste Zeit des Probespielers", m.Bestwert == (int)Math.Ceiling(beste), $"Tabelle {m.Bestwert} s, Probespieler {beste:0.0} s, {wie}");
        }
        // die Schlange hat keine Fuesse: bei ihr gleitet der ganze Koerper durch eine stehende Welle
        foreach (var art in werte.Wesen.Keys.Where(a => a != "schleicher"))
        {
            var (gut, falsch) = (Rutschen(art, DrWesenNetz.Umlauf(art)), Rutschen(art, DrWesenNetz.Umlauf(art) * 1.2f));
            Pruefen($"{art}: die Fuesse stehen beim Auftreten fest", gut < Rutscht, $"hoechstens {gut * 100:0.0} cm je Meter Weg");
            var tief = Tiefste(art);
            Pruefen($"{art}: nichts taucht in den Boden", tief > -0.02f, $"tiefste Stelle {tief * 100:0.0} cm");
            Pruefen($"{art}: Gegenprobe bei falscher Schrittlaenge rutschen sie", falsch > 2 * Rutscht, $"{falsch * 100:0.0} cm je Meter Weg");
        }
        // die Reihen liegen so weit auseinander: dort muessen Beine, Bauch und schwingender Schwanz aneinander vorbeipassen
        var (platz, seite, gleich) = (DrSim.ReiheAussen, Nebeneinander("laeufer", "schatten"), Nebeneinander("schatten", "schatten"));
        Pruefen("Laeufer und Echse passen beim Ueberholen nebeneinander", seite < platz, $"zusammen {seite:0.00} von {platz:0.00} m");
        Pruefen("Gegenprobe zwei Echsen passen nicht in benachbarte Reihen", gleich > platz, $"zusammen {gleich:0.00} m");
        Regeln();
        GD.Print($"REGEL Ende: {_fehler} Fehler");
        return _fehler;
    }

    private void Pruefen(string was, bool gut, string wert)
    {
        GD.Print(gut ? $"REGEL {was}: gruen ({wert})" : $"FEHLER: {was} ({wert})");
        _fehler += gut ? 0 : 1;
    }

    private static string Text(DrSim s) => $"{s.Phase} Welle {s.Welle}/{s.Mission.Wellen} Leben {s.Leben} Sterne {s.Sterne} Zeit {s.Zeit:0.0} Kristalle {s.Kristalle}";

    private void Tabellen(string name, DrMission m)
    {
        var budgets = Enumerable.Range(0, m.Wellen).Select(w => werte.Welle(m, w)).ToArray();
        var staerke = budgets.Select(g => g.Sum(x => x.Anzahl * werte.Wesen[x.Art].Leben)).ToArray();
        Pruefen($"{name}: Wellen werden nie leichter", staerke.Zip(staerke.Skip(1)).All(p => p.First <= p.Second), string.Join(" ", staerke));
        Pruefen($"{name}: neue Wesen kommen in Welle 1, nie allein", m.Karte == "prolog" || m.Neu.All(n => budgets[0].Any(g => g.Art == n) && budgets[0].Count > 1),
            string.Join(", ", budgets[0].Select(g => $"{g.Anzahl} {g.Art}")));
        Pruefen($"{name}: alle Kennungen bekannt", m.Tuerme.All(werte.Tuerme.ContainsKey) && m.Drachen.All(werte.Drachen.ContainsKey) && budgets[0].All(g => werte.Wesen.ContainsKey(g.Art) && werte.Chronik.Texte.ContainsKey(g.Art)), m.Titel);
    }

    private DrSim Neu(string mission, string drache) => new(werte, karte(werte.Missionen[mission].Karte), mission, drache);

    /// <summary>Spielstand des Probespielers nach <paramref name="bis"/> Sekunden, fuer Bilder und Messungen des Spielfelds.</summary>
    public DrSim Stand(string mission, string drache, float bis) => Spielen(mission, drache, new Plan(Bauplan(mission)), bis);

    /// <summary>Kleinster Zwischenraum zweier Wesen in einem ganzen Spiel; unter 0 steckt eines im anderen.</summary>
    private float Zwischenraum(string mission, bool ohneReihen)
    {
        var eng = float.MaxValue;
        // schwer gemacht: keine Tuerme halten die Wesen auf und jede Welle kommt so frueh wie moeglich
        var s = Neu(mission, werte.Missionen[mission].Drachen[0]);
        s.OhneReihenFuerProbe = ohneReihen;
        while (!s.Vorbei && s.Zeit < 400)
        {
            s.WelleRufen();
            if (s.FaehigkeitRest <= 0 && s.Wesen.Count > 3)
            {
                s.Rufen(s.Wesen[1].Ort);
            }
            s.Schritt();
            s.Ereignisse.Clear();
            for (var i = 0; i < s.Wesen.Count; i++)
            {
                for (var k = 0; k < i; k++)
                {
                    var (a, b) = (s.Wesen[i], s.Wesen[k]);
                    if (a.Ort.DistanceTo(b.Ort) < 5)
                    {
                        eng = Math.Min(eng, DrSim.Zwischenraum(a, b));
                    }
                }
            }
        }
        return eng;
    }

    private const float Rutscht = 0.05f;    // Meter je Meter Weg, um die ein Fuss am Boden weiterrutschen darf

    /// <summary>Wie weit die Ecken, die gerade auf dem Boden stehen, je Meter Weg ueber den Boden rutschen: gerechnet wie im Shader.</summary>
    private static float Rutschen(string art, float umlauf)
    {
        var bild = DrBild.Bewegung(art).GetImage();
        var phasen = bild.GetHeight() / 2;
        var weit = 0f;
        var steht = 0;
        for (var p = 0; p < phasen; p++)
        {
            for (var i = 0; i < bild.GetWidth(); i++)
            {
                var (a, b) = (bild.GetPixel(i, p), bild.GetPixel(i, (p + 1) % phasen));
                if (Math.Max(a.G, b.G) * DrWesenNetz.Groesse < 0.01f)
                {
                    steht++;
                    // nach vorn ist -z: der Koerper rueckt je Phase um umlauf / phasen vor, der Fuss muss im Koerper ebenso weit zurueck
                    var rutsch = new Vector2(b.R - a.R, b.B - a.B) * DrWesenNetz.Groesse;
                    weit = Math.Max(weit, (rutsch - new Vector2(0, umlauf / phasen)).Length() * phasen / umlauf);
                }
            }
        }
        return steht > 0 ? weit : float.MaxValue;
    }

    private static float Tiefste(string art) => Ecken(art).Min(e => e.G) * DrWesenNetz.Groesse;

    /// <summary>Halbe Breite des einen und des anderen zusammen, dort wo es am engsten ist: je 10 cm Hoehe, ueber den ganzen Umlauf der Bewegung.</summary>
    private static float Nebeneinander(string a, string b)
    {
        Dictionary<int, float> Breite(string art) => Ecken(art).GroupBy(e => (int)(e.G * 10)).ToDictionary(g => g.Key, g => g.Max(e => Math.Abs(e.R)) * DrWesenNetz.Groesse);
        var andere = Breite(b);
        return Breite(a).Where(s => andere.ContainsKey(s.Key)).Max(s => s.Value + andere[s.Key]);
    }

    private static IEnumerable<Color> Ecken(string art)
    {
        var bild = DrBild.Bewegung(art).GetImage();
        return Enumerable.Range(0, bild.GetHeight() / 2).SelectMany(p => Enumerable.Range(0, bild.GetWidth()).Select(i => bild.GetPixel(i, p)));
    }

    private const float Streifen = 0.2f;   // so weit darf in einer engen Kurve eine Schwanzspitze ein anderes Wesen streifen

    private DrSim Spielen(string mission, string drache, Plan plan, float bis = 1200)
    {
        var s = Neu(mission, drache);
        var naechster = 0;
        while (!s.Vorbei && s.Zeit < bis)
        {
            while (naechster < plan.Bauen.Length && plan.Bauen[naechster] is var (sockel, art, stufe) && (stufe == 1 ? s.Bauen(sockel, art) : s.Ausbauen(sockel)))
            {
                naechster++;
            }
            if (s.Phase == DrPhase.Bauzeit || (s.WelleRufbar && s.Wesen.Count <= plan.RufenBei))
            {
                s.WelleRufen();
            }
            // wie ein Mensch: hoechstens zweimal je Sekunde neu entscheiden
            if (plan.Fuehren && (int)Math.Round(s.Zeit * werte.SchrittJeSekunde) % (werte.SchrittJeSekunde / 2) == 0)
            {
                Fuehren(s);
            }
            s.Schritt();
            s.Ereignisse.Clear();
        }
        return s;
    }

    private static void Fuehren(DrSim s)
    {
        if (s.Wesen.Where(w => w.Sichtbar).MinBy(w => w.Rest) is not { } vorn)
        {
            return;
        }
        s.Schicken(vorn.Ort + (vorn.Richtung * 3));
        var f = s.Drache.Faehigkeit;
        if (s.FaehigkeitRest <= 0 && s.Wesen.Where(w => w.Sichtbar && w.Ort.DistanceTo(s.DracheOrt) <= f.Weite)
            .MaxBy(w => s.Wesen.Count(n => n.Ort.DistanceTo(w.Ort) <= f.Radius)) is { } mitte && s.Wesen.Count(n => n.Ort.DistanceTo(mitte.Ort) <= f.Radius) >= 3)
        {
            s.Rufen(mitte.Ort);
        }
    }

    // ---------------- einzelne Regeln
    private void Regeln()
    {
        var geld = Neu("prolog", "aris");
        Pruefen("Bauen kostet den Preis der Tabelle", geld.Bauen(0, "kristall") && geld.Kristalle == geld.Mission.Kristalle - werte.Tuerme["kristall"].Stufen[0].Preis, $"{geld.Kristalle}");
        Pruefen("Belegter Sockel, fremder Turm und leere Kasse werden abgelehnt",
            !geld.Bauen(0, "bogen") && !geld.Bauen(1, "gift") && geld.Bauen(1, "kanone") && !geld.Bauen(2, "bogen"), $"Kasse {geld.Kristalle}");
        var vor = geld.Kristalle;
        Pruefen("Verkauf bringt den halben Preis", geld.Verkaufen(1) && geld.Kristalle - vor == werte.Tuerme["kanone"].Stufen[0].Preis / 2, $"+{geld.Kristalle - vor}");

        Pruefen("Schwaeche und Resistenz", werte.Faktor("kristall", werte.Wesen["schatten"]) == 2 && werte.Faktor("gift", werte.Wesen["schatten"]) == 1
            && werte.Faktor("feuer", werte.Wesen["schleicher"]) == 0.5f && werte.Faktor("", werte.Wesen["schatten"]) == 1, "x2, x1, x0,5, x1");

        var m2 = Neu("wilds_2", "veyra");
        m2.Bauen(3, "gift");
        m2.Bauen(8, "bogen");
        var ohneRing = m2.Tuerme[8]!.Reichweite;
        var ohneBund = m2.Tuerme[3]!.ImGiftbund;
        var giftOhne = m2.Tuerme[3]!.Reichweite;
        m2.Bauen(10, "wache");
        var wache = m2.Tuerme[10]!;
        Pruefen("Wachposten gibt Tuermen im Ring mehr Reichweite, den anderen nicht",
            Mathf.IsEqualApprox(m2.Tuerme[8]!.Reichweite, ohneRing * (1 + wache.Werte.MehrReichweite)) && m2.Tuerme[3]!.Reichweite == giftOhne && m2.Tuerme[3]!.Ort.DistanceTo(wache.Ort) > wache.Reichweite,
            $"{ohneRing:0.0} auf {m2.Tuerme[8]!.Reichweite:0.0} m, ausserhalb {giftOhne:0.0} m");
        m2.Verkaufen(10);
        Pruefen("Ohne Wachposten wieder die alte Reichweite", m2.Tuerme[8]!.Reichweite == ohneRing, $"{m2.Tuerme[8]!.Reichweite:0.0} m");

        var bund = Neu("wilds_1", "veyra");
        bund.Bauen(3, "gift");
        var allein = bund.Tuerme[3]!.ImGiftbund;
        bund.Bauen(1, "gift");
        Pruefen("Zwei Giftkelche in Reichweite bilden den Giftbund, einer allein nicht", !ohneBund && !allein && bund.Tuerme[3]!.ImGiftbund && bund.Tuerme[1]!.ImGiftbund, "");
        Schaden("Giftbund macht je Wolke 1,5-mal so viel Schaden, 6 statt 4 s", bund);

        Unsichtbar();
        Wand();
        Direkt();
    }

    private void Schaden(string was, DrSim s)
    {
        s.WelleRufen();
        while (s.Wolken.Count == 0 && s.Zeit < 60)
        {
            s.Schritt();
        }
        var w = s.Wolken.FirstOrDefault();
        var stufe = werte.Tuerme["gift"].Stufen[0];
        Pruefen(was, w is { Bund: true } && Mathf.IsEqualApprox(w.Schaden, stufe.Schaden * 1.5f) && Mathf.IsEqualApprox(w.Bis - w.Von, 6) && stufe.Dauer == 4, $"{w?.Schaden} je s, {w?.Bis - w?.Von} s");
    }

    /// <summary>Schleicher: ohne Wachposten trifft ihn kein Turm, mit Wachposten schon.</summary>
    private void Unsichtbar()
    {
        int Getroffen(bool wache)
        {
            var s = Neu("wilds_2", "aris");
            s.Bauen(6, "kristall");
            s.Bauen(3, "kristall");
            if (wache)
            {
                s.Bauen(11, "wache");
            }
            s.WelleRufen();
            var n = 0;
            while (!s.Vorbei && s.Zeit < 90)
            {
                s.Schritt();
                n += s.Ereignisse.Count(e => e.Was == DrVorfall.Treffer && e.Art == "schleicher");
                s.Ereignisse.Clear();
            }
            return n;
        }
        var (ohne, mit) = (Getroffen(false), Getroffen(true));
        Pruefen("Schleicher wird nur im Ring eines Wachpostens getroffen", ohne == 0 && mit > 0, $"Treffer ohne {ohne}, mit {mit}");
    }

    private void Wand()
    {
        float Meter(bool rufen)
        {
            var s = Neu("prolog", "aris");
            s.WelleRufen();
            // so weit weg, dass der Drache nicht angreift, aber rufen kann
            var (ort, richtung) = s.Karte.Wege[0].Bei(11);
            s.Schicken(ort + (richtung.Orthogonal() * 10));
            for (var i = 0; i < 30 * 12; i++)
            {
                if (i == 30 * 8 && rufen && !s.Rufen(s.Wesen[0].Ort))
                {
                    return -1;
                }
                s.Schritt();
            }
            return s.Wesen.Count > 0 ? s.Wesen[0].Meter : -2;
        }
        var (frei, wand) = (Meter(false), Meter(true));
        var tempo = werte.TempoSockel + (werte.TempoJePunkt * werte.Wesen["schatten"].Tempo);
        Pruefen("Kristallwand haelt eine Gruppe 3 s auf", wand > 0 && Math.Abs(frei - wand - (3 * tempo)) < 0.2f, $"ohne {frei:0.0} m, mit {wand:0.0} m");
    }

    /// <summary>Direkte Steuerung: der Schuss trifft, was auf der Linie liegt, und nichts bei falscher Richtung; Hindernisse halten den Drachen auf.</summary>
    private void Direkt()
    {
        int Treffer(bool richtig)
        {
            var s = Neu("prolog", "aris");
            s.WelleRufen();
            s.Schicken(s.Karte.Wege[0].Bei(20).Ort);
            var n = 0;
            for (var i = 0; i < 30 * 10; i++)
            {
                if (i > 30 * 5)
                {
                    s.Direkt = true;
                    s.DirektZiel = s.Wesen.Count == 0 ? null : richtig ? s.Wesen[0].Ort : (2 * s.DracheOrt) - s.Wesen[0].Ort;
                }
                s.Schritt();
                n += s.Ereignisse.Count(e => e.Was == DrVorfall.Treffer);
                s.Ereignisse.Clear();
            }
            return n;
        }
        var (hin, weg) = (Treffer(true), Treffer(false));
        Pruefen("Direkt gesteuert trifft der Drache, worauf man zielt", hin > 0 && weg == 0, $"Treffer hin {hin}, weg {weg}");

        var h = Neu("prolog", "aris");
        h.Direkt = true;
        h.DirektBewegung = (h.Karte.Obelisk - h.DracheOrt).Normalized();
        var naechste = float.MaxValue;
        for (var i = 0; i < 300; i++)
        {
            h.Schritt();
            naechste = Math.Min(naechste, h.DracheOrt.DistanceTo(h.Karte.Obelisk));
        }
        Pruefen("Direkt gesteuert fliegt der Drache nicht in den Obelisken", naechste >= 3.2f + werte.Direkt.AbstandHindernis - 0.01f, $"naechster Abstand {naechste:0.00} m");
    }
}
