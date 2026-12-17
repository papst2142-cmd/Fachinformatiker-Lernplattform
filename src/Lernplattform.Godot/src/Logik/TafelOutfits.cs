using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using static Lernplattform.Core.Spiel.SpielDaten;
using static Lernplattform.GodotTeil.TafelModell.Bau;

namespace Lernplattform.GodotTeil.TafelModell;

/// <summary>
/// A 1.64.0 (Weisungen P12-879/880/912, Kurzplan B2P-42, Chat P12-919): Outfits im Kaufhaus (Modell ansehen als drehende Figur,
/// Farbe je Teil waehlen: Vorwahl und drei Farbspuren wie die freie Haarfarbe, kaufen) und am Kleiderschrank die Liste „Deine
/// Kleidung“ (Modell mit Farbfeldern und Farbnamen daneben, anziehen; keine Farbwahl am Schrank).
/// </summary>
public sealed partial class Tafel
{
    /// <summary>
    /// Kennzeichen (Weisung P12-928, Nico 14.12.2026 13:38, ersetzt P12-920 Frage 5): die alten Einzelstuecke mit Form bietet das
    /// Kaufhaus zum alten Preis an; gekauft haengen sie als Outfit in ihrer Farbe im Schrank (<see cref="Outfits.AlteStuecke"/>).
    /// A 1.65.0 (Weisung P12-961 Frage 4 = a): die Karte „Einzelteile“ ersetzt die alten Einzelstuecke im Kaufhaus; alte Kaeufe bleiben
    /// Besitz in ihrer Farbe.
    /// </summary>
    private const bool AlteEinzelstueckeImKaufhaus = false;

    private string? _outfitModell;
    private PyObjekt _outfitFarben = new();
    private string _outfitGruppe = "";

    /// <summary>Aussehen der Figur mit dem Modell und den Farben (Vorschau).</summary>
    private PyObjekt MitOutfit(string modell, PyObjekt farben)
    {
        var a = Aussehen.Normalisieren(Stand.Profil?["aussehen"]);
        Py.Setzen(a, "kleidung", modell);
        a.RemoveAll(kv => kv.Key == Outfits.FarbenTeil);
        if (farben.Count > 0) { a.Add(Outfits.FarbenTeil, Py.Flach(farben)); }
        return a;
    }

    private IEnumerable<Control?> OutfitKarten(Spielstand stand)
    {
        var koerper = Outfits.Koerper(stand);
        if (_teilModell is { } tm && _teilStelle is { } ts && Outfits.Finden(koerper, tm) is { } mt)
        {
            yield return TeilAnsicht(stand, mt, ts);
            yield break;
        }
        _teilModell = null;
        if (_outfitModell is { } id && Outfits.Finden(koerper, id) is { } m)
        {
            yield return OutfitAnsicht(stand, m);
            yield break;
        }
        _outfitModell = null;
        var zeilen = new List<Control?>();
        var grund = Charakter.KaufGrund(stand);
        if (grund.Length > 0)
        {
            zeilen.Add(Flaeche(T(grund, 13, "text"), "card_alt", "orange", innen: new Thickness(12, 8)));
        }
        foreach (var mo in Outfits.Modelle(koerper))
        {
            var text = Stapel(2, [T(mo.Name, 14, "text", true), T(Euro(mo.Preis), 12, "text_dim")]);
            var modell = mo;
            zeilen.Add(Flaeche(Zeile(text, Knopf(Outfits.KnopfAnsehen, () =>
            {
                _outfitModell = modell.Id;
                _outfitFarben = Outfits.VorwahlFarben(modell);
                _outfitGruppe = modell.Gruppen.Count > 0 ? modell.Gruppen[0].Gruppe : "";
                Neu();
            }, "ghost", 36)), "card_alt", "border", innen: new Thickness(12, 8)));
        }
        yield return Karte(Outfits.Ueberschrift, zeilen, "pink", Outfits.FuerDieFigur);
        yield return EinzelteileKarte(stand);
        if (AlteEinzelstueckeImKaufhaus && _s.Geschaefte is { } g)
        {
            yield return KleidungKarte(stand, g);
        }
    }

    private Control OutfitAnsicht(Spielstand stand, Outfits.Modell m)
    {
        var zeilen = new List<Control?>();
        var vorschau = new ContentControl { Content = new FigurDreh(MitOutfit(m.Id, _outfitFarben), vornPendeln: true), HorizontalAlignment = HorizontalAlignment.Center };
        zeilen.Add(vorschau);
        zeilen.Add(T(Euro(m.Preis), 14, "text", true));
        if (m.Gruppen.Count > 0)
        {
            zeilen.Add(Pillen(m.Gruppen.Select(g => (g.Gruppe, g.Name)), _outfitGruppe, g => { _outfitGruppe = g; Neu(); }));
            var hex = _outfitFarben[_outfitGruppe] as string ?? "#808080";
            zeilen.Add(Zeile(T(Outfits.FarbName(hex), 13, "text"), null, vorne: Strich(hex, 28, 22)));
            zeilen.AddRange(FarbWahl(hex, farbe => { Py.Setzen(_outfitFarben, _outfitGruppe, farbe); Neu(); }));
        }
        else
        {
            zeilen.Add(T("Dieses Outfit gibt es nur in seinen eigenen Farben.", 13, "text_dim"));
        }
        var grund = Charakter.KaufGrund(stand);
        if (grund.Length > 0)
        {
            zeilen.Add(Flaeche(T(grund, 13, "text"), "card_alt", "orange", innen: new Thickness(12, 8)));
        }
        var frei = grund.Length == 0 && stand.Geld >= m.Preis;
        zeilen.Add(Reihe(Knopf(Outfits.KnopfKaufen, () => OutfitKaufen(m), "primary", 46, frei), Knopf(Outfits.KnopfZurueck, () => { _outfitModell = null; Neu(); }, "ghost")));
        return Karte(m.Name, zeilen, "pink", Outfits.FuerDieFigur);
    }

    /// <summary>Vorwahl und drei Farbspuren (Farbton, Saettigung, Helligkeit) wie die freie Haarfarbe der Anlage.</summary>
    private static IEnumerable<Control?> FarbWahl(string hex, Action<string> setzen)
    {
        var name = Outfits.Vorwahl.FirstOrDefault(v => string.Equals(v.Hex, hex, StringComparison.OrdinalIgnoreCase)).Name ?? "";
        yield return Pillen(Outfits.Vorwahl.Select(v => (v.Name, v.Name)), name, n => setzen(Outfits.Vorwahl.First(v => v.Name == n).Hex.ToLowerInvariant()));
        var (h, sa, l) = Haarfarben.Hsl(hex);
        foreach (var (id, kanal, min, max) in Haarfarben.Kanaele)
        {
            var wert = id switch { "h" => h, "s" => sa, _ => l };
            yield return T(kanal + ": " + wert.ToString(System.Globalization.CultureInfo.InvariantCulture), 12, "muted");
            var k = id;
            yield return new Schieber
            {
                Min = min,
                Max = max,
                Wert = wert,
                Spur = [.. Haarfarben.Spur(k, hex).Select(s => s.Hex)],
                Name = kanal,
                Height = 34,
                Margin = new Thickness(0, 0, 0, 8),
                Geaendert = w => setzen(Haarfarben.Mit(k, hex, w)),
            };
        }
    }

    private void OutfitKaufen(Outfits.Modell m)
    {
        var farben = Py.Flach(_outfitFarben);
        if (Tun(a => a.OutfitKaufen(_s.Stadt, _laden!, m.Id, farben)) is null)
        {
            return;
        }
        Hinweisen(PyFormat.Prozent("Gekauft: %s. Es hängt jetzt in deinem Kleiderschrank.", m.Name), "green");
        _outfitModell = null;
        Gekauft();
    }

    private string? _teilModell;
    private string? _teilStelle;
    private PyObjekt _teilFarben = new();
    private string _teilGruppe = "";

    /// <summary>
    /// A 1.65.0 (Weisung P12-958 Punkt 2): Einzelteile im Kaufhaus: jedes Stueck der mischbaren Outfits (Oberteil, Hose oder Rock,
    /// Schuhe) einzeln, Preis anteilig (<see cref="Kleidungsteile.Preis"/>). Die ganzen Outfits bleiben zu unveraenderten Preisen.
    /// </summary>
    private Control EinzelteileKarte(Spielstand stand)
    {
        var koerper = Outfits.Koerper(stand);
        var zeilen = new List<Control?>();
        foreach (var (stelle, stelleName) in Kleidungsteile.Stellen)
        {
            zeilen.Add(Label(stelleName));
            foreach (var mo in Outfits.Modelle(koerper).Where(x => Kleidungsteile.Mischbar(x.Id) && Kleidungsteile.StellenVon(x.Id).Contains(stelle)))
            {
                var name = Kleidungsteile.Name(koerper, mo.Id, stelle);
                var text = Stapel(2, [T($"{name} ({mo.Name})", 14, "text", true), T(Euro(Kleidungsteile.Preis(koerper, mo.Id, stelle)), 12, "text_dim")]);
                var (modell, st) = (mo, stelle);
                zeilen.Add(Flaeche(Zeile(text, Knopf(Outfits.KnopfAnsehen, () =>
                {
                    _teilModell = modell.Id;
                    _teilStelle = st;
                    _teilFarben = Kleidungsteile.FarbenAus(koerper, modell.Id, st, Outfits.VorwahlFarben(modell));
                    _teilGruppe = Kleidungsteile.Gruppen(koerper, modell.Id, st).FirstOrDefault() ?? "";
                    Neu();
                }, "ghost", 36)), "card_alt", "border", innen: new Thickness(12, 8)));
            }
        }
        return Karte(Kleidungsteile.KaufUeberschrift, zeilen, "pink", Kleidungsteile.KaufHinweis);
    }

    /// <summary>
    /// Ein Stueck ansehen: die Figur traegt es zu ihrer Kleidung (passt die Kombination noch nicht zusammen, zu den anderen Stuecken
    /// seines Outfits), Farbe je Gruppe waehlen wie beim Outfit, kaufen.
    /// </summary>
    private Control TeilAnsicht(Spielstand stand, Outfits.Modell m, string stelle)
    {
        var koerper = Outfits.Koerper(stand);
        var aussehen = Aussehen.Normalisieren(stand.Profil?["aussehen"]);
        var teil = new Kleidungsteile.Teil(m.Id, stelle, Py.Flach(_teilFarben));
        var wahl = new Dictionary<string, Kleidungsteile.Teil>(Kleidungsteile.Traegt(koerper, aussehen), StringComparer.Ordinal) { [stelle] = teil };
        foreach (var (st, _) in Kleidungsteile.Stellen.Skip(1))
        {
            if (Kleidungsteile.Deckt(wahl[Kleidungsteile.Oberteil].Modell).Contains(st)) { wahl.Remove(st); }
            else if (!wahl.ContainsKey(st)) { wahl[st] = new Kleidungsteile.Teil(m.Id, st, Kleidungsteile.FarbenAus(koerper, m.Id, st, null)); }
        }
        if (Kleidungsteile.Deckt(wahl[Kleidungsteile.Oberteil].Modell).Count > 2 || Kleidungsteile.Gesperrt(koerper, Kleidungsteile.Kennung(wahl)) is not null
            || wahl.Values.Any(t => !Kleidungsteile.StellenVon(t.Modell).Contains(t.Stelle)))
        {
            wahl = Kleidungsteile.TeileVon(koerper, m.Id, new PyObjekt()).ToDictionary(t => t.Stelle, t => t.Stelle == stelle ? teil : t, StringComparer.Ordinal);
        }
        var zeilen = new List<Control?>
        {
            new ContentControl { Content = new FigurDreh(Kleidungsteile.MitWahl(aussehen, koerper, wahl), vornPendeln: true), HorizontalAlignment = HorizontalAlignment.Center },
            T(Euro(Kleidungsteile.Preis(koerper, m.Id, stelle)), 14, "text", true),
        };
        var gruppen = Kleidungsteile.Gruppen(koerper, m.Id, stelle);
        if (gruppen.Count > 0)
        {
            zeilen.Add(Pillen(gruppen.Select(g => (g, m.Gruppen.FirstOrDefault(x => x.Gruppe == g).Name ?? g)), _teilGruppe, g => { _teilGruppe = g; Neu(); }));
            var hex = _teilFarben[_teilGruppe] as string ?? "#808080";
            zeilen.Add(Zeile(T(Outfits.FarbName(hex), 13, "text"), null, vorne: Strich(hex, 28, 22)));
            zeilen.AddRange(FarbWahl(hex, farbe => { Py.Setzen(_teilFarben, _teilGruppe, farbe); Neu(); }));
        }
        else
        {
            zeilen.Add(T("Dieses Stück gibt es nur in seinen eigenen Farben.", 13, "text_dim"));
            if (Kleidungsteile.FesteFarbe(koerper, m.Id, stelle) is { } fest)
            {
                zeilen.Add(Zeile(T(Outfits.FarbName(fest) + Kleidungsteile.FestZusatz, 13, "text"), null, vorne: Strich(fest, 28, 22)));
            }
        }
        var grund = Charakter.KaufGrund(stand);
        if (grund.Length > 0)
        {
            zeilen.Add(Flaeche(T(grund, 13, "text"), "card_alt", "orange", innen: new Thickness(12, 8)));
        }
        var frei = grund.Length == 0 && stand.Geld >= Kleidungsteile.Preis(koerper, m.Id, stelle);
        zeilen.Add(Reihe(Knopf(Outfits.KnopfKaufen, () => TeilKaufen(m, stelle), "primary", 46, frei), Knopf(Outfits.KnopfZurueck, () => { _teilModell = null; Neu(); }, "ghost")));
        return Karte($"{Kleidungsteile.Name(koerper, m.Id, stelle)} ({m.Name})", zeilen, "pink", Kleidungsteile.KaufHinweis);
    }

    private void TeilKaufen(Outfits.Modell m, string stelle)
    {
        var koerper = Outfits.Koerper(Stand);
        var farben = Py.Flach(_teilFarben);
        if (Tun(a => a.TeilKaufenKleidung(_s.Stadt, _laden!, m.Id, stelle, farben)) is null)
        {
            return;
        }
        Hinweisen(PyFormat.Prozent("Gekauft: %s. Es hängt jetzt in deinem Kleiderschrank.", Kleidungsteile.Name(koerper, m.Id, stelle)), "green");
        _teilModell = null;
        Gekauft();
    }

    /// <summary>Wahl am Kleiderschrank je Stelle (null = was die Figur traegt).</summary>
    private Dictionary<string, Kleidungsteile.Teil>? _schrankWahl;

    /// <summary>
    /// A 1.65.0 (Weisung P12-958 Punkte 1 und 5): Kleiderschrank „Deine Kleidung“: je Stelle (Oberteil, Hose oder Rock, Schuhe) ein
    /// Stueck aus dem Besitz waehlen, Vorschau als drehende Figur (von vorn), dann anziehen. Ersetzt die Liste der ganzen Outfits
    /// (A 1.64.0) und den alten Teile-Waehler (nur noch ein Weg). Bauer und Waldlaeufer decken als ganzes Outfit alle Stellen; das
    /// Kleid deckt das Unterteil. Kombinationen auf der Sperrliste sind nicht waehlbar (Grund steht da).
    /// </summary>
    private Control SchrankKarte(Spielstand stand)
    {
        var koerper = Outfits.Koerper(stand);
        var aussehen = Aussehen.Normalisieren(stand.Profil?["aussehen"]);
        var traegt = Kleidungsteile.Traegt(koerper, aussehen);
        var wahl = _schrankWahl ??= new Dictionary<string, Kleidungsteile.Teil>(traegt, StringComparer.Ordinal);
        var besitz = Kleidungsteile.Besitz(stand);
        var ober = wahl[Kleidungsteile.Oberteil];
        var deckt = Kleidungsteile.Deckt(ober.Modell);
        // gedeckte Stellen fallen weg; eine frei gewordene Stelle bekommt das Stueck, das die Figur traegt, sonst das des Oberteil-Modells
        foreach (var (stelle, _) in Kleidungsteile.Stellen.Skip(1))
        {
            if (deckt.Contains(stelle)) { wahl.Remove(stelle); continue; }
            if (wahl.ContainsKey(stelle)) { continue; }
            var t = traegt.GetValueOrDefault(stelle) ?? besitz.FirstOrDefault(b => b.Stelle == stelle && b.Modell == ober.Modell) ?? besitz.FirstOrDefault(b => b.Stelle == stelle);
            if (t is not null) { wahl[stelle] = t; }
        }
        var zeilen = new List<Control?> { T(Kleidungsteile.SchrankHinweis, 12, "muted") };
        var vorschauAus = Kleidungsteile.Stellen.All(st => deckt.Contains(st.Id) && st.Id != Kleidungsteile.Oberteil || wahl.ContainsKey(st.Id))
            ? Kleidungsteile.MitWahl(aussehen, koerper, wahl) : aussehen;
        zeilen.Add(new ContentControl { Content = new FigurDreh(vorschauAus, vornPendeln: true), HorizontalAlignment = HorizontalAlignment.Center });
        foreach (var (stelle, stelleName) in Kleidungsteile.Stellen)
        {
            if (stelle != Kleidungsteile.Oberteil && deckt.Contains(stelle))
            {
                continue;
            }
            zeilen.Add(Label(stelleName));
            foreach (var t in besitz.Where(b => b.Stelle == stelle))
            {
                if (Outfits.Finden(koerper, t.Modell) is not { } m) { continue; }
                var farben = new List<Control?>();
                foreach (var g in Kleidungsteile.Gruppen(koerper, t.Modell, stelle))
                {
                    var gname = m.Gruppen.FirstOrDefault(x => x.Gruppe == g).Name ?? g;
                    if (t.Farben[g] is not string hex)
                    {
                        // Pullover der Startkleidung: Farbe der Anlage (Aussehen "oberteil"), mit Farbfeld wie alle (P12-965 S2)
                        var anlage = Aussehen.WahlFuer("oberteil").FirstOrDefault(x => x.Kennung == Aussehen.Wert(aussehen, "oberteil")).Name ?? "";
                        farben.Add(Zeile(T(gname + ": " + anlage, 12, "text_dim"), null, abstand: 6, vorne: Strich(FigurAnlageFarben.Kapsel(aussehen).Koerper, 18, 14)));
                        continue;
                    }
                    farben.Add(Zeile(T(gname + ": " + Outfits.FarbName(hex), 12, "text_dim"), null, abstand: 6, vorne: Strich(hex, 18, 14)));
                }
                // A 1.65.0 (Weisung P12-965 S2): Stuecke ohne Farbwahl (Alltag Hose/Jeans, Turnschuhe) zeigen ihre feste Farbe ebenso
                if (farben.Count == 0 && Kleidungsteile.FesteFarbe(koerper, t.Modell, stelle) is { } fest)
                {
                    farben.Add(Zeile(T(Kleidungsteile.Name(koerper, t.Modell, stelle) + ": " + Outfits.FarbName(fest) + Kleidungsteile.FestZusatz, 12, "text_dim"), null, abstand: 6, vorne: Strich(fest, 18, 14)));
                }
                var stueckName = Kleidungsteile.Name(koerper, t.Modell, stelle);
                var titel = t.AltName is { } alt ? $"{stueckName} ({alt})" : $"{stueckName} ({m.Name})";
                if (Kleidungsteile.Deckt(t.Modell).Count > 1 && stelle == Kleidungsteile.Oberteil && t.Modell != "kleid") { titel = m.Name + " (" + Kleidungsteile.GanzesOutfit + ")"; }
                var gewaehlt = wahl.TryGetValue(stelle, out var w) && w.Gleich(t);
                var stueck = t;
                Control rechts = gewaehlt ? T(Kleidungsteile.Gewaehlt, 12, "accent", true) : Knopf(Kleidungsteile.KnopfWaehlen, () => { wahl[stelle] = stueck; Neu(); }, "ghost", 36);
                zeilen.Add(Flaeche(Zeile(Stapel(2, [T(titel, 14, "text", true), .. farben]), rechts), "card_alt", gewaehlt ? "accent" : "border", innen: new Thickness(12, 8)));
            }
        }
        // Sperre und Knoepfe gehoeren zur Wahl je Stelle, darum direkt unter ihr (A 1.65.0, Weisung P12-965 S3: unter "Ganze Outfits"
        // stand sonst ein verwaister Text "Trägst du"); traegt die Figur die Wahl schon, sind beide Knoepfe aus
        var vollstaendig = Kleidungsteile.Stellen.All(st => st.Id != Kleidungsteile.Oberteil && deckt.Contains(st.Id) || wahl.ContainsKey(st.Id));
        var sperre = vollstaendig ? Kleidungsteile.Gesperrt(koerper, Kleidungsteile.Kennung(wahl)) : null;
        var gleich = traegt.Count == wahl.Count && traegt.All(kv => wahl.TryGetValue(kv.Key, out var x) && x.Gleich(kv.Value));
        if (sperre is not null)
        {
            zeilen.Add(Flaeche(T(PyFormat.Prozent(Kleidungsteile.SperrHinweis, sperre), 13, "text"), "card_alt", "orange", innen: new Thickness(12, 8)));
        }
        zeilen.Add(Reihe(Knopf(Kleidungsteile.KnopfAnziehen, () => SchrankAnziehen(wahl), "primary", 46, !gleich && vollstaendig && sperre is null),
            Knopf(Kleidungsteile.KnopfZuruecksetzen, () => { _schrankWahl = null; Neu(); }, "ghost", 46, !gleich)));
        // A 1.65.0 (Weisung P12-961 Zusatz): je Outfit im Besitz ein Knopf, der alle Stellen auf dieses Outfit setzt und es anzieht
        var ganze = Outfits.Besitz(stand).Where(o => Outfits.Finden(koerper, o.Modell) is not null).ToList();
        if (ganze.Count > 0)
        {
            zeilen.Add(Label(Kleidungsteile.GanzeOutfits));
            foreach (var o in ganze)
            {
                var m = Outfits.Finden(koerper, o.Modell)!;
                var teile = Kleidungsteile.TeileVon(koerper, o.Modell, o.Farben).ToDictionary(t => t.Stelle, t => t, StringComparer.Ordinal);
                var traegtEs = traegt.Count == teile.Count && traegt.All(kv => teile.TryGetValue(kv.Key, out var x) && x.Gleich(kv.Value));
                var farbText = string.Join(", ", m.Gruppen.Where(g => o.Farben[g.Gruppe] is string).Select(g => g.Name + ": " + Outfits.FarbName((string)o.Farben[g.Gruppe]!)));
                var titel = o.AltName is { } alt ? $"{alt} ({m.Name})" : m.Name;
                Control rechts = traegtEs ? T(Kleidungsteile.Getragen, 12, "accent", true) : Knopf(Kleidungsteile.KnopfGanzesOutfit, () => SchrankAnziehen(teile), "ghost", 36);
                zeilen.Add(Flaeche(Zeile(Stapel(2, [T(titel, 14, "text", true), farbText.Length > 0 ? T(farbText, 12, "text_dim") : null]), rechts), "card_alt", traegtEs ? "accent" : "border", innen: new Thickness(12, 8)));
            }
        }
        return Karte(Kleidungsteile.Ueberschrift, zeilen, "pink");
    }

    private void SchrankAnziehen(Dictionary<string, Kleidungsteile.Teil> wahl)
    {
        if (Tun(a => a.KleidungMischen(wahl)) is null)
        {
            return;
        }
        _schrankWahl = null;
        _entwurf.Clear();
        Fortschritt();
    }
}
