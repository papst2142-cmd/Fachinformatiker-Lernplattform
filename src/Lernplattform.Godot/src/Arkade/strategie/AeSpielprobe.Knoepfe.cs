using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Weisung AE-64 (Nico 28.12.2026: „Bauen“ bei angeklicktem Haus nahm den Knopf weg und zeigte kein Menue; solche Fehler duerfen gar nicht erst
/// zu ihm kommen). Drueckt JEDEN sichtbaren Knopf in JEDEM Auswahlzustand und bei jeder offenen Tafel, dazu alle Tasten bzw. Controllerknoepfe,
/// und prueft die erwartete Wirkung. Ein Knopf ohne Eintrag in <see cref="Erwartung"/> ist rot, neue Knoepfe koennen also nicht vergessen werden.
/// Danach wird jeder Zustand aus jedem anderen heraus gewaehlt, mit offenem und mit geschlossenem Baumenue.
/// <c>--weg maus|controller|finger</c> (finger zusammen mit <c>--touch</c>), mit <c>--fixed-fps 60</c> starten.
/// Das Spiel steht dabei (Pause): so aendert sich nur, was der Knopf aendert.
/// </summary>
public sealed partial class AeSpielprobe
{
    private enum Wahl { Nichts, Arbeiter, Truppe, Mehrere, Forschende, Huette, Baustelle, Mauer, Lager, Riss, Wesen }

    private enum Tafel { Zu, Baumenue, Feldbuch, Uebersicht, FeldbuchAusUebersicht, BaumenueFeldbuch, BaumenueUebersicht, Setzen, SetzenMauer }

    private static readonly string Eingabeweg = OS.GetCmdlineUserArgs() is var a && Array.IndexOf(a, "--weg") is >= 0 and var i && i + 1 < a.Length ? a[i + 1] : "maus";

    private static readonly string[] Teile = OS.GetCmdlineUserArgs() is var a && Array.IndexOf(a, "--teil") is >= 0 and var i && i + 1 < a.Length ? a[i + 1].Split(',') : [];

    private readonly SortedDictionary<string, (int Zahl, string Erster)> _funde = [];
    private readonly Dictionary<Wahl, Vector3> _stelle = [];
    private readonly Dictionary<Wahl, int> _haus = [];
    private readonly Dictionary<Wahl, List<int>> _leuteDazu = [];
    private List<(Person Wer, Vector3 Ort, float Leben)> _aufgestellt = [];
    private AeStand? _aufgestelltIn;
    private int _wesenId, _gedrueckt, _zustaende, _wechsel;
    private bool _verlassen;
    private const string Leer = "(noch nichts gemeldet)";

    private AeOberflaeche Ob => _spiel.Oberflaeche;

    private async Task KnoepfeProbe()
    {
        Ob.AltesBaumenueFuerProbe = _gegen;
        if (Eingabeweg == "controller")
        {
            ArkadeEingabe.EchtesGamepadFuerProbe = _ => true;
            for (var achse = JoyAxis.LeftX; achse <= JoyAxis.TriggerRight; achse++)
            {
                ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = achse, AxisValue = 0 });
            }
        }
        Ob.Verlassen = () => _verlassen = true;
        await Aufstellen();
        if (Teile is ["bilder"])
        {
            await KnopfBilder();
            return;
        }
        GetViewport().Disable3D = true; // geprueft werden Knoepfe und Zustaende, nicht das 3D-Bild
        var wahlen = Enum.GetValues<Wahl>();
        // Teile laufen einzeln nebeneinander: 0-10 = Knoepfe je Auswahl, wechselzu / wechseloffen, ende; ohne --teil alles nacheinander
        bool Dran(string teil) => Teile.Length == 0 || Teile.Contains(teil);
        foreach (var w in wahlen.Where(w => Dran($"{(int)w}")))
        {
            await JederKnopf(w);
        }
        foreach (var offen in new[] { false, true }.Where(o => Dran(o ? "wechseloffen" : "wechselzu")))
        {
            foreach (var von in wahlen)
            {
                Zeile($"SPIELPROBE {Time.GetTicksMsec() / 1000} s: Wechsel von {von}, Baumenue {(offen ? "offen" : "zu")}, {_funde.Count} Funde");
                foreach (var nach in wahlen)
                {
                    await Wechsel(von, nach, offen);
                }
            }
        }
        if (Dran("ende"))
        {
            // spaeter im Spiel: Holzlager, Golem besiegt, ein Forschender umgefallen
            (Sim.Lager!.Art, Sim.S.GolemBesiegt) = (GebArt.Lager2, true);
            Sim.HeldVon(Beruf.Techniker)!.Umgefallen = true;
            foreach (var w in new[] { Wahl.Nichts, Wahl.Lager })
            {
                await JederKnopf(w);
            }
            Sim.HeldVon(Beruf.Techniker)!.Umgefallen = false;
            await EndeTafel();
        }
        foreach (var (was, (zahl, erster)) in _funde)
        {
            Zeile($"SPIELPROBE Fund ({zahl}-mal): {was}; zuerst bei {erster}");
        }
        Pruefen($"Knoepfe mit {Eingabeweg}{(Teile.Length > 0 ? $" (Teil {string.Join(',', Teile)})" : "")}: jeder wirkt in jedem Zustand", _funde.Count == 0, $"{_gedrueckt} Knopfdruecke in {_zustaende} Zustaenden, {_wechsel} Wechsel der Auswahl, {_funde.Count} Funde");
        if (_gegen)
        {
            Pruefen("Gegenprobe findet den Fehler aus TP2", _funde.Keys.Any(f => f.StartsWith("„Bauen“", StringComparison.Ordinal)), string.Join("; ", _funde.Keys), immer: true);
        }
    }

    // ---------------- Vorbereiten
    private async Task Aufstellen()
    {
        Engine.TimeScale = 20;
        Sim.Aufdecken(AeKarte.Lager, 34);
        var truppe = await Anwerben(Beruf.Speer, 1);
        Engine.TimeScale = 1;
        _spiel.Pausiert = true;
        Sim.S.BrueckePlan = true;
        foreach (var r in Sim.S.Risse)
        {
            Sim.Aufdecken(r.Pos, 10);
        }
        // alles einzeln stellen, damit jeder Klick eindeutig ist
        var belegt = Sim.S.Gebaeude.Select(g => g.Pos).ToList();
        Vector3 Frei()
        {
            for (var radius = 6f; radius < 34; radius += 1.5f)
            {
                for (var w = 0f; w < 6.2f; w += 0.3f)
                {
                    var q = Sim.Karte.Auf(AeKarte.Lager + (new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w)) * radius));
                    if (Sim.Bauverbot(GebArt.Holzfaeller, q) is null && belegt.All(b => AeSim.Flach(b, q) > 6.5f))
                    {
                        belegt.Add(q);
                        return q;
                    }
                }
            }
            throw new InvalidOperationException("kein freier Platz zum Aufstellen");
        }
        var arbeiter = Sim.S.Leute.Where(p => p.Beruf == Beruf.Arbeiter).ToList();
        _leuteDazu[Wahl.Arbeiter] = [arbeiter[0].Id];
        _leuteDazu[Wahl.Truppe] = [.. truppe.Select(p => p.Id)];
        _leuteDazu[Wahl.Mehrere] = [arbeiter[1].Id, arbeiter[2].Id];
        _leuteDazu[Wahl.Forschende] = [Sim.HeldVon(Beruf.Kartografin)!.Id];
        var gestellt = new HashSet<int>();
        foreach (var (w, ids) in _leuteDazu)
        {
            _stelle[w] = Frei();
            for (var i = 0; i < ids.Count; i++)
            {
                Hinstellen(Sim.S.Leute.First(p => p.Id == ids[i]), _stelle[w] + new Vector3(1.5f * i, 0, 0));
                gestellt.Add(ids[i]);
            }
        }
        var rest = Frei();
        foreach (var p in Sim.S.Leute.Where(p => !gestellt.Contains(p.Id)))
        {
            Hinstellen(p, rest);
        }
        foreach (var w in new[] { Wahl.Nichts, Wahl.Huette, Wahl.Baustelle, Wahl.Mauer, Wahl.Wesen })
        {
            _stelle[w] = Frei();
        }
        _stelle[Wahl.Lager] = Sim.Lager!.Pos;
        _stelle[Wahl.Riss] = Sim.S.Risse.First(r => !r.Versiegelt).Pos;
        _wesenId = 90001;
        Sim.S.Wesen.Add(new Wesen { Id = _wesenId, Art = WesenArt.Echse, Pos = _stelle[Wahl.Wesen], Leben = 5000 });
        _aufgestelltIn = Sim.S;
        _aufgestellt = [.. Sim.S.Leute.Select(p => (p, p.Pos, p.Leben))];
        await Bilder(3);
    }

    /// <summary>
    /// Leute und Echse wieder an ihren Platz, gesund und ohne Auftrag. Knoepfe wie „Weiter“ lassen das Spiel kurz laufen; in der langen Probe
    /// kommen so ueber zehn Spielsekunden zusammen, in denen die Leute weggingen, mit der Echse kaempften und einer fiel. Danach fand die
    /// Probe sie nicht mehr. Nach „Am letzten Morgen“ gilt ein anderer Stand, dort wird nichts gestellt.
    /// </summary>
    private void Zurueckstellen()
    {
        if (!ReferenceEquals(Sim.S, _aufgestelltIn))
        {
            return;
        }
        foreach (var (p, ort, leben) in _aufgestellt)
        {
            if (!Sim.S.Leute.Contains(p))
            {
                Sim.S.Leute.Add(p);
            }
            Hinstellen(p, ort);
            (p.Leben, p.Mut, p.Tun, p.Ziel, p.Huette, p.Laeuft, p.Weg, p.WegNr) = (leben, 100, Tun.Steht, -1, -1, false, [], 0);
        }
        var echse = Sim.S.Wesen.First(w => w.Id == _wesenId);
        (echse.Pos, echse.Leben, echse.Ziel, echse.ZielIstGebaeude, echse.Weg, echse.WegNr) = (Sim.Karte.Auf(_stelle[Wahl.Wesen]), 5000, -1, false, [], 0);
    }

    private void Hinstellen(Person p, Vector3 ort)
    {
        p.Pos = p.Halten = Sim.Karte.Auf(ort);
    }

    /// <summary>Haus des Zustands, neu gebaut, falls der letzte Knopf es abgerissen hat.</summary>
    private Gebaeude Haus(Wahl w)
    {
        if (w == Wahl.Lager)
        {
            var l = Sim.Lager!;
            (l.Fertig, l.Fortschritt) = (true, 1);
            return l;
        }
        var g = _haus.TryGetValue(w, out var id) ? Sim.Geb(id) : null;
        if (g is null)
        {
            var art = w switch { Wahl.Huette => GebArt.Holzfaeller, Wahl.Mauer => GebArt.Palisade, _ => GebArt.Zelt };
            g = Sim.Bauplan(art, _stelle[w], 0, pruefen: false)!;
            _haus[w] = g.Id;
            if (w != Wahl.Baustelle)
            {
                g.Fortschritt = 1;
                Sim.FertigFuerProbe(g);
            }
        }
        if (w == Wahl.Huette)
        {
            (g.Arbeiter, g.Gesperrt) = (_leuteDazu[Wahl.Mehrere][0], false);
        }
        return g;
    }

    private static bool IstHaus(Wahl w) => w is Wahl.Huette or Wahl.Baustelle or Wahl.Mauer or Wahl.Lager;

    /// <summary>Alles zu, Vorrat voll, Wartezeiten weg, dann genau dieser Zustand (Vorbereitung; ob er sich waehlen laesst, prueft <see cref="Wechsel"/>).</summary>
    private async Task Herstellen(Wahl w, Tafel t)
    {
        await Loslassen();
        for (var i = 0; i < 3 && Ob.FeldbuchOffen; i++)
        {
            Ob.FeldbuchZeigen();
        }
        Ob.Weiter!();
        Ob.Bauen!((GebArt)(-1));
        Ob.BauOffen = false;
        Ob.BauGruppe = 0;
        _spiel.Steuerung.Mehrere = false;
        _spiel.Pausiert = true;
        _verlassen = false;
        Sim.S.Rueckrufe = 0;
        Sim.S.Ausbildung.Clear();
        Sim.S.Gebaeude.RemoveAll(g => g.Art == GebArt.Bruecke);
        for (var i = 0; i < AeWerte.Waren; i++)
        {
            Sim.S.Vorrat[i] = 2000;
        }
        foreach (var p in Sim.S.Leute)
        {
            (p.Faehigkeit, p.Rueckruf) = (0, -1);
        }
        Zurueckstellen();
        foreach (var h in new[] { Wahl.Huette, Wahl.Baustelle, Wahl.Mauer, Wahl.Lager })
        {
            Haus(h);
        }
        _spiel.Bild.Auswahl.Clear();
        _spiel.Bild.GewaehltesGebaeude = IstHaus(w) ? Haus(w).Id : -1;
        _spiel.Bild.GewaehltesWesen = w == Wahl.Wesen ? _wesenId : -1;
        if (_leuteDazu.TryGetValue(w, out var ids))
        {
            _spiel.Bild.Auswahl.UnionWith(ids);
        }
        if (t is Tafel.Baumenue or Tafel.BaumenueFeldbuch or Tafel.BaumenueUebersicht)
        {
            Ob.BauOffen = true;
        }
        if (t is Tafel.Uebersicht or Tafel.FeldbuchAusUebersicht or Tafel.BaumenueUebersicht)
        {
            Ob.Menue!();
        }
        if (t is Tafel.Feldbuch or Tafel.FeldbuchAusUebersicht or Tafel.BaumenueFeldbuch)
        {
            Ob.FeldbuchZeigen();
        }
        if (t is Tafel.Setzen or Tafel.SetzenMauer)
        {
            Ob.Bauen!(t == Tafel.Setzen ? GebArt.Zelt : GebArt.Palisade);
        }
        _spiel.MeldenFuerProbe(Leer);
        await Bilder(3);
    }

    private async Task Loslassen()
    {
        if (Eingabeweg == "maus")
        {
            // Zeiger weg von allen Knoepfen
            Input.WarpMouse(new Vector2(640, 250));
        }
        await Bilder(1);
    }

    // ---------------- Druecken
    private static PanelContainer? Rahmen(Control k)
    {
        for (var n = k.GetParent(); n is not null; n = n.GetParent())
        {
            if (n is PanelContainer p)
            {
                return p;
            }
        }
        return null;
    }

    /// <summary>Grosse Tafeln in der Bildmitte (Feldbuch, Pause), in der Reihenfolge, in der sie gezeichnet werden.</summary>
    private List<(string Name, PanelContainer Tafel)> Grosse() =>
        [.. Ob.FindChildren("*", "Label", true, false).Cast<Label>().Where(l => l.IsVisibleInTree() && l.Text is "Feldbuch" or "Pause").Select(l => (l.Text, Rahmen(l)!))];

    private static string NameVon(Button k, List<(string Name, PanelContainer Tafel)> grosse) => grosse.FirstOrDefault(g => g.Tafel == Rahmen(k)).Name is { } n ? $"{n}/{k.Text}" : k.Text;

    private async Task Anfassen(Vector2 wo)
    {
        switch (Eingabeweg)
        {
            case "controller":
                if (!await Hin(wo))
                {
                    Fund($"Controller-Zeiger kommt nicht hin", $"{wo}");
                }
                await Knopf(JoyButton.A);
                break;
            case "finger":
                await Tippen(wo);
                break;
            default:
                await Maus(MouseButton.Left, wo);
                break;
        }
        await Bilder(2);
    }

    private void Fund(string was, string wo)
    {
        if (!_funde.TryGetValue(was, out var f))
        {
            Zeile($"SPIELPROBE neuer Fund: {was}; {wo}");
            f = (0, wo);
        }
        _funde[was] = (f.Zahl + 1, f.Erster);
    }

    private async Task JederKnopf(Wahl w)
    {
        foreach (var t in Enum.GetValues<Tafel>())
        {
            Zeile($"SPIELPROBE {Time.GetTicksMsec() / 1000} s, Bild {Engine.GetFramesDrawn()}: {w}, {t}, {_gedrueckt} gedrueckt, {_funde.Count} Funde");
            await Herstellen(w, t);
            if (IstHaus(w) && t is Tafel.Baumenue or Tafel.BaumenueFeldbuch or Tafel.BaumenueUebersicht && _spiel.Bild.GewaehltesGebaeude < 0)
            {
                continue; // das Baumenue hebt die Wahl des Hauses auf: derselbe Zustand wie ohne Auswahl
            }
            _zustaende++;
            var wo = $"{w}, {t}";
            Wohl(wo);
            var gruppen = t == Tafel.Baumenue ? AeOberflaeche.BauGruppen.Count : 1;
            for (var gr = 0; gr < gruppen; gr++)
            {
                if (gr > 0)
                {
                    await Herstellen(w, t);
                    Ob.BauGruppe = gr;
                    Ob.BauOffen = true; // zeichnet die Tafel sofort neu
                    await Bilder(2);
                    Wohl($"{wo}, {AeOberflaeche.BauGruppen[gr].Name}");
                }
                var gross = Grosse();
                // „Am letzten Morgen“ laedt den alten Stand: eigener Abschnitt am Ende
                var alle = Knoepfe().Where(k => !k.Disabled && !k.Text.StartsWith("Am letzten Morgen", StringComparison.Ordinal)).Select(k => NameVon(k, gross)).ToList();
                foreach (var name in alle)
                {
                    await Herstellen(w, t);
                    if (gr > 0)
                    {
                        Ob.BauGruppe = gr;
                        Ob.BauOffen = true;
                        await Bilder(2);
                    }
                    gross = Grosse();
                    var k = Knoepfe().FirstOrDefault(k => !k.Disabled && NameVon(k, gross) == name);
                    if (k is null)
                    {
                        Fund($"„{name}“ ist beim zweiten Mal weg", wo);
                        continue;
                    }
                    var mitte = k.GetGlobalRect().GetCenter();
                    var eigene = gross.FindIndex(g => g.Tafel == Rahmen(k));
                    if (gross.Skip(eigene + 1).Any(g => g.Tafel.GetGlobalRect().HasPoint(mitte)))
                    {
                        if (eigene >= 0)
                        {
                            Fund($"„{name}“ liegt unter der Tafel „{gross[^1].Name}“", wo);
                        }
                        continue; // von einer grossen Tafel verdeckt: nicht zu druecken
                    }
                    var pruefen = Erwartung(name);
                    if (pruefen is null)
                    {
                        Fund($"„{name}“ hat keine Erwartung in der Probe", wo);
                        continue;
                    }
                    await Anfassen(mitte);
                    _gedrueckt++;
                    if (pruefen() is { } falsch)
                    {
                        Fund($"„{name}“: {falsch}", wo);
                    }
                    Wohl($"{wo}, nach „{name}“");
                }
            }
            foreach (var (name, druecken, erwartung) in Tasten())
            {
                await Herstellen(w, t);
                var pruefen = erwartung();
                await druecken();
                _gedrueckt++;
                if (pruefen() is { } falsch)
                {
                    Fund($"{name}: {falsch}", wo);
                }
                Wohl($"{wo}, nach {name}");
            }
        }
    }

    private static string? Soll(bool gut, string sonst) => gut ? null : sonst;

    private bool MenueZuSehen()
    {
        var da = Knoepfe().Select(k => k.Text).ToHashSet();
        return Ob.BauOffen && AeOberflaeche.BauGruppen.All(g => da.Contains(g.Name));
    }

    /// <summary>Was der Knopf bewirken muss: Rueckgabe null = Knopf unbekannt, sonst eine Pruefung nach dem Druck (null = richtig).</summary>
    private Func<string?>? Erwartung(string name)
    {
        var (pausiert, uebersicht, buch, mehrere) = (_spiel.Pausiert, Ob.PauseOffen, Ob.FeldbuchOffen, _spiel.Steuerung.Mehrere);
        var (ausbildung, haeuser) = (Sim.S.Ausbildung.Count, Sim.S.Gebaeude.Count);
        var haus = _spiel.Bild.GewaehltesGebaeude;
        switch (name)
        {
            case "Bauen":
                return () => Soll(MenueZuSehen(), "Baumenue ist nicht zu sehen");
            case "Feldbuch" or "Pause/Feldbuch":
                return () => Soll(Ob.FeldbuchOffen != buch && (buch || Grosse() is [.., ("Feldbuch", _)]), "Feldbuch geht nicht auf bzw. zu");
            case "Feldbuch/Schließen":
                return () => Soll(!Ob.FeldbuchOffen, "Feldbuch bleibt offen");
            case "Schließen":
                return () => Soll(!Ob.BauOffen, "Baumenue bleibt offen");
            case "Pause":
                return () => Soll(_spiel.Pausiert != pausiert, "Pause schaltet nicht um");
            case "Übersicht":
                return () => Soll(Ob.PauseOffen && _spiel.Pausiert && Grosse() is [.., ("Pause", _)], "Uebersicht ist nicht zu sehen");
            case "Pause/Weiter":
                return () => Soll(!Ob.PauseOffen && !_spiel.Pausiert, "Spiel geht nicht weiter");
            case "Pause/Spiel verlassen":
                return () => Soll(_verlassen, "Spiel wird nicht verlassen");
            case "Alle ins Licht":
                return () => Soll(Letzte == "Alle gehen ins Licht", $"Meldung „{Letzte}“");
            case "Dazu wählen" or "Mehrere setzen":
                return () => Soll(_spiel.Steuerung.Mehrere != mehrere && Knoepfe().Any(k => k.Text == name && k.ButtonPressed != mehrere), "schaltet nicht um");
            case "Auswahl aufheben":
                return () => Soll(_spiel.Bild.Auswahl.Count == 0 && !_spiel.Steuerung.Mehrere, "Auswahl bleibt");
            case "Abbrechen":
                return () => Soll(!_spiel.Steuerung.TippenWaehlt, "es wird weiter gebaut");
            case "Abbrechen (Vorrat zurück)" or "Abreißen (halbes Material zurück)":
                return () => Soll(Sim.Geb(haus) is null, "Gebaeude steht noch");
            case "Arbeiter freigeben":
                return () => Soll(Sim.Geb(haus)!.Arbeiter < 0, "Arbeiter bleibt zugeteilt");
            case "Spähen":
                return () => Soll(Sim.HeldVon(Beruf.Kartografin)!.Faehigkeit > 0, $"spaeht nicht, Meldung „{Letzte}“");
            case "Reparieren":
                return () => Soll(Sim.HeldVon(Beruf.Techniker)!.Faehigkeit > 0 || Letzte != Leer, "nichts geschieht");
            case "Zum Obelisken":
                return () => Soll(AeSim.Flach(Sim.HeldVon(Beruf.Professor)!.Halten, AeKarte.Obelisk) < 6, "Professor geht nicht los");
        }
        if (name.StartsWith("Zurückrufen", StringComparison.Ordinal))
        {
            return () => Soll(Sim.HeldVon(Beruf.Techniker)!.Rueckruf >= 0, $"kein Rueckruf, Meldung „{Letzte}“");
        }
        if (name.StartsWith("Ausbauen zum Holzlager", StringComparison.Ordinal))
        {
            return () =>
            {
                var l = Sim.Lager!;
                var gut = l.Art == GebArt.Lager2;
                l.Art = GebArt.Lager1; // fuer die naechsten Knoepfe wieder das Zeltlager
                return Soll(gut, $"kein Ausbau, Meldung „{Letzte}“");
            };
        }
        if (AeOberflaeche.BauGruppen.ToList().FindIndex(g => g.Name == name) is >= 0 and var nr)
        {
            return () => Soll(Ob.BauGruppe == nr && MenueZuSehen() && AeOberflaeche.BauGruppen[nr].Arten.All(a => Knoepfe().Any(k => k.Text.StartsWith(AeOberflaeche.GebName(a) + " (", StringComparison.Ordinal))), "Gruppe zeigt nicht ihre Gebaeude");
        }
        foreach (var art in AeOberflaeche.BauGruppen.SelectMany(g => g.Arten))
        {
            if (name.StartsWith(AeOberflaeche.GebName(art) + " (", StringComparison.Ordinal))
            {
                return art == GebArt.Bruecke
                    ? () => Soll(Sim.S.Gebaeude.Count == haeuser + 1 && !Ob.BauOffen, $"Bruecke nicht geplant, Meldung „{Letzte}“")
                    : () => Soll(_spiel.Steuerung.TippenWaehlt && !Ob.BauOffen && Knoepfe().Any(k => k.Text == "Abbrechen"), "laesst sich nicht setzen");
            }
        }
        foreach (var b in new[] { Beruf.Arbeiter, Beruf.Traeger, Beruf.Speer, Beruf.Armbrust, Beruf.Laterne })
        {
            if (name.StartsWith(AeSim.Name(b) + (AeSim.Wache(b) ? " (3): " : ": "), StringComparison.Ordinal))
            {
                return () => Soll(Sim.S.Ausbildung.Count == ausbildung + (AeSim.Wache(b) ? 3 : 1) && Sim.S.Ausbildung.All(x => x.Item1 == b), $"niemand in Ausbildung, Meldung „{Letzte}“");
            }
        }
        return null;
    }

    /// <summary>Tasten der Tastatur bzw. Knoepfe des Controllers, jeweils mit der erwarteten Wirkung.</summary>
    private IEnumerable<(string Name, Func<Task> Druecken, Func<Func<string?>> Erwartung)> Tasten()
    {
        Func<string?> Oberste()
        {
            // schliesst immer nur das, was obenauf liegt
            var (buch, setzt, menue, uebersicht) = (Ob.FeldbuchOffen, _spiel.Steuerung.TippenWaehlt, Ob.BauOffen, Ob.PauseOffen);
            return () => buch ? Soll(!Ob.FeldbuchOffen, "Feldbuch bleibt offen")
                : uebersicht ? Soll(!Ob.PauseOffen, "Uebersicht bleibt offen")
                : setzt ? Soll(!_spiel.Steuerung.TippenWaehlt, "es wird weiter gebaut")
                : menue ? Soll(!Ob.BauOffen, "Baumenue bleibt offen") : null;
        }
        Func<string?> OberstePause()
        {
            var nichtsOffen = !Ob.FeldbuchOffen && !_spiel.Steuerung.TippenWaehlt && !Ob.BauOffen && !Ob.PauseOffen;
            return nichtsOffen ? () => Soll(Ob.PauseOffen && _spiel.Pausiert, "Uebersicht geht nicht auf") : Oberste();
        }
        Func<string?> Baumenue()
        {
            var (setzt, menue, gross) = (_spiel.Steuerung.TippenWaehlt, Ob.BauOffen, Grosse().Count > 0);
            return () => setzt ? Soll(!_spiel.Steuerung.TippenWaehlt, "es wird weiter gebaut")
                : menue && !gross ? Soll(!Ob.BauOffen, "Baumenue bleibt offen") : Soll(MenueZuSehen() && Grosse().Count == 0, "Baumenue ist nicht zu sehen");
        }
        Func<string?> Karte()
        {
            var weit = _spiel.Steuerung.ZielAbstand > 80;
            return () =>
            {
                var gut = _spiel.Steuerung.ZielAbstand > 80 != weit;
                _spiel.Steuerung.Schauen(AeKarte.Lager, 26);
                return Soll(gut, "ganze Karte schaltet nicht um");
            };
        }
        Func<string?> SpaehenPruefen() => () => Soll(Sim.HeldVon(Beruf.Kartografin)!.Faehigkeit > 0 || Letzte != Leer, "nichts geschieht");
        Func<string?> ReparierenPruefen() => () => Soll(Sim.HeldVon(Beruf.Techniker)!.Faehigkeit > 0 || Letzte != Leer, "nichts geschieht");
        if (Eingabeweg == "controller")
        {
            return
            [
                ("Start", () => Knopf(JoyButton.Start), OberstePause),
                ("Controller B", () => Knopf(JoyButton.B), Oberste),
                ("Steuerkreuz oben", () => Knopf(JoyButton.DpadUp), Baumenue),
                ("Steuerkreuz rechts", () => Knopf(JoyButton.DpadRight), () => Erwartung("Feldbuch")!),
                ("Steuerkreuz unten", () => Knopf(JoyButton.DpadDown), () => Erwartung("Alle ins Licht")!),
                ("RB", () => Knopf(JoyButton.RightShoulder), SpaehenPruefen),
                ("Y", () => Knopf(JoyButton.Y), ReparierenPruefen),
                ("Back", () => Knopf(JoyButton.Back), () => Erwartung("Pause")!),
                ("LS", () => Knopf(JoyButton.LeftStick), Karte),
            ];
        }
        return Eingabeweg == "finger" ? [] :
        [
            ("Taste Esc", () => TasteTippen(Key.Escape), OberstePause),
            ("Taste B", () => TasteTippen(Key.B), Baumenue),
            ("Taste I", () => TasteTippen(Key.I), () => Erwartung("Feldbuch")!),
            ("Taste E", () => TasteTippen(Key.E), () => Erwartung("Alle ins Licht")!),
            ("Taste Q", () => TasteTippen(Key.Q), SpaehenPruefen),
            ("Taste R", () => TasteTippen(Key.R), ReparierenPruefen),
            ("Leertaste", () => TasteTippen(Key.Space), () => Erwartung("Pause")!),
            ("Taste Tab", () => TasteTippen(Key.Tab), Karte),
        ];
    }

    private async Task TasteTippen(Key k)
    {
        ArkadeFesthalten.Senden(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true });
        await Bilder(2);
        ArkadeFesthalten.Senden(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = false });
        await Bilder(2);
    }

    // ---------------- was immer gelten muss
    private void Wohl(string wo)
    {
        var da = Knoepfe().ToList();
        var texte = da.Select(k => k.Text).ToHashSet();
        var gross = Grosse();
        if (Ob.EndeOffen)
        {
            var fremd = da.Where(k => !k.Text.StartsWith("Am letzten Morgen weiter", StringComparison.Ordinal) && k.Text is not ("Spiel verlassen" or "Zurück zur Arkadehalle")).Select(k => k.Text).ToList();
            if (fremd.Count > 0 || gross.Count > 0)
            {
                Fund("neben der Ende-Tafel stehen noch Knoepfe des Spiels", $"{wo}: {string.Join(", ", fremd)}");
            }
        }
        else
        {
            if (gross.Count > 0)
            {
                // eine grosse Tafel darf andere ganz ausblenden; sie selbst muss dann zu schliessen sein
                if (da.All(k => NameVon(k, gross) is not ("Feldbuch/Schließen" or "Pause/Weiter")))
                {
                    Fund("grosse Tafel laesst sich nicht schliessen", wo);
                }
            }
            else if (_spiel.Steuerung.TippenWaehlt)
            {
                if (!texte.Contains("Abbrechen"))
                {
                    Fund("beim Setzen fehlt „Abbrechen“", wo);
                }
            }
            else if (Ob.BauOffen ? !MenueZuSehen() : !texte.Contains("Bauen"))
            {
                Fund(Ob.BauOffen ? "Baumenue gilt als offen, ist aber nicht zu sehen" : "Knopf „Bauen“ fehlt", wo);
            }
            if (gross.Count == 0 && da.All(k => k.Text != "Feldbuch"))
            {
                Fund("Knopf „Feldbuch“ fehlt", wo);
            }
            if (Ob.PauseOffen && !_spiel.Pausiert)
            {
                Fund("Uebersicht offen, aber das Spiel laeuft dahinter weiter", wo);
            }
            if (gross.Count > 1)
            {
                Fund("Feldbuch und Uebersicht liegen uebereinander", wo);
            }
        }
        var schirm = GetViewport().GetVisibleRect();
        foreach (var k in da.Where(k => !schirm.Encloses(k.GetGlobalRect())))
        {
            Fund($"„{k.Text}“ ragt aus dem Bild", $"{wo}: {k.GetGlobalRect()} in {schirm.Size}");
        }
        if (!Ob.EndeOffen)
        {
            foreach (var u in Ob.Ueberdeckt())
            {
                Fund("zwei Tafeln ueberdecken sich", $"{wo}: {u}");
            }
        }
    }

    // ---------------- jeden Zustand aus jedem anderen heraus wirklich waehlen
    private async Task Wechsel(Wahl von, Wahl nach, bool offen)
    {
        await Herstellen(von, Tafel.Zu);
        var wo = $"{von} -> {nach}, Baumenue {(offen ? "offen" : "zu")}";
        if (offen)
        {
            if (Knoepfe().FirstOrDefault(k => k.Text == "Bauen") is not { } bauen)
            {
                Fund("Knopf „Bauen“ fehlt", wo);
                return;
            }
            await Anfassen(bauen.GetGlobalRect().GetCenter());
        }
        if (Eingabeweg == "finger" && _spiel.Bild.Auswahl.Count > 0 && !_leuteDazu.ContainsKey(nach))
        {
            // mit dem Finger waere der naechste Tipp ein Befehl an die Auswahl
            if (Knoepfe().FirstOrDefault(k => k.Text == "Auswahl aufheben") is not { } auf)
            {
                Fund("Knopf „Auswahl aufheben“ fehlt", wo);
                return;
            }
            await Anfassen(auf.GetGlobalRect().GetCenter());
        }
        var ziel = _stelle[nach];
        await Schauen(ziel, 26);
        if (nach == Wahl.Mehrere)
        {
            var punkte = _leuteDazu[nach].Select(id => Schirm(Sim.S.Leute.First(p => p.Id == id).Pos)).ToList();
            var r = new Rect2(punkte[0], Vector2.Zero).Expand(punkte[1]).Grow(40);
            await RahmenZiehen(r);
        }
        else
        {
            await Anfassen(Schirm(ziel, nach switch { Wahl.Arbeiter or Wahl.Truppe or Wahl.Forschende => 0.9f, Wahl.Wesen => 0.8f, Wahl.Riss => 0.3f, _ => 0 }));
        }
        _wechsel++;
        var b = _spiel.Bild;
        var gut = nach switch
        {
            Wahl.Nichts => b.Auswahl.Count == 0 && b.GewaehltesGebaeude < 0 && b.GewaehltesWesen < 0,
            Wahl.Riss => Letzte.StartsWith("Schattenriss", StringComparison.Ordinal),
            Wahl.Wesen => b.GewaehltesWesen == _wesenId,
            _ when IstHaus(nach) => b.GewaehltesGebaeude == Haus(nach).Id && Knoepfe().Any(k => k.Text.StartsWith(nach switch { Wahl.Lager => "Arbeiter: ", Wahl.Baustelle => "Abbrechen (", _ => "Abreißen (" }, StringComparison.Ordinal)),
            _ => b.Auswahl.SetEquals(_leuteDazu[nach]) && Knoepfe().Any(k => k.Text == "Alle ins Licht"),
        };
        if (!gut)
        {
            Fund($"{nach} laesst sich nicht waehlen", $"{wo}: {b.Auswahl.Count} Leute, Haus {b.GewaehltesGebaeude}, Wesen {b.GewaehltesWesen}, Meldung „{Letzte}“");
        }
        Wohl(wo);
    }

    private async Task RahmenZiehen(Rect2 r)
    {
        switch (Eingabeweg)
        {
            case "controller":
                await Hin(r.Position);
                await Knopf(JoyButton.A, true);
                await Hin(r.End);
                await Knopf(JoyButton.A, false);
                break;
            case "finger":
                await Tipp(0, r.Position, true);
                await Bilder(35); // lange halten
                await Ziehen((r.Position, r.End));
                await Tipp(0, r.End, false);
                break;
            default:
                await Rahmen([.. _leuteDazu[Wahl.Mehrere].Select(id => Sim.S.Leute.First(p => p.Id == id))]);
                break;
        }
        await Bilder(2);
    }

    // ---------------- Ende-Tafel und „Am letzten Morgen“: laden bzw. beenden den Stand, darum zuletzt
    private async Task EndeTafel()
    {
        foreach (var t in new[] { Tafel.Zu, Tafel.Baumenue, Tafel.Feldbuch, Tafel.Setzen })
        {
            await Herstellen(Wahl.Arbeiter, t);
            _spiel.Pausiert = false;
            Sim.S.Niederlage = true;
            await Bilder(4);
            _zustaende++;
            if (!Ob.EndeOffen)
            {
                Fund("Ende-Tafel fehlt nach der Niederlage", $"{t}");
            }
            Wohl($"Niederlage, {t}");
            if (Knoepfe().FirstOrDefault(k => k.Text == "Spiel verlassen" && Grosse().All(g => g.Tafel != Rahmen(k))) is { } raus)
            {
                _verlassen = false;
                await Anfassen(raus.GetGlobalRect().GetCenter());
                _gedrueckt++;
                if (!_verlassen)
                {
                    Fund("Ende/„Spiel verlassen“ wirkt nicht", $"{t}");
                }
            }
            if (Knoepfe().FirstOrDefault(k => k.Text == "Am letzten Morgen weiter") is { } weiter)
            {
                await Anfassen(weiter.GetGlobalRect().GetCenter());
                _gedrueckt++;
            }
            if (Ob.EndeOffen || Sim.S.Niederlage)
            {
                Fund("„Am letzten Morgen weiter“ wirkt nicht", $"{t}: Morgen vorhanden {Sim.Morgen is not null}");
                Sim.S.Niederlage = false;
            }
            Wohl($"nach der Niederlage weiter, {t}");
        }
        if (Eingabeweg == "finger")
        {
            await Herstellen(Wahl.Arbeiter, Tafel.Zu);
            foreach (var text in new[] { "Dazu wählen", "Bauen", "Leute", "Zelt (" })
            {
                await TippKnopf(text);
                _gedrueckt++;
            }
            if (!_spiel.Steuerung.TippenWaehlt || _spiel.Steuerung.Mehrere)
            {
                Fund("„Dazu wählen“ schaltet beim Bauen „Mehrere setzen“ mit ein", $"setzt {_spiel.Steuerung.TippenWaehlt}, mehrere {_spiel.Steuerung.Mehrere}");
            }
        }
        // Uebersicht: „Am letzten Morgen neu beginnen“, auch mitten in einer Auswahl
        _spiel.Bild.Auswahl.UnionWith(Sim.S.Leute.Take(1).Select(p => p.Id));
        _spiel.Bild.GewaehltesGebaeude = Sim.Lager?.Id ?? -1;
        Ob.Menue!();
        await Bilder(3);
        if (Knoepfe().FirstOrDefault(k => k.Text.StartsWith("Am letzten Morgen neu", StringComparison.Ordinal)) is { } neu)
        {
            await Anfassen(neu.GetGlobalRect().GetCenter());
            _gedrueckt++;
        }
        if (Ob.PauseOffen || _spiel.Pausiert || _spiel.Bild.Auswahl.Count > 0 || _spiel.Bild.GewaehltesGebaeude >= 0)
        {
            Fund("nach „Am letzten Morgen neu beginnen“ gilt noch die alte Auswahl oder Tafel", $"Uebersicht {Ob.PauseOffen}, Pause {_spiel.Pausiert}, {_spiel.Bild.Auswahl.Count} Leute, Haus {_spiel.Bild.GewaehltesGebaeude}");
        }
        Wohl("nach „Am letzten Morgen neu beginnen“");
        // Sieg
        _spiel.BestenlisteFuerProbe = $"{(_aus.Length > 0 ? _aus : OS.GetUserDataDir())}/bestenliste_knoepfe.json";
        Ob.BauOffen = true;
        Sim.S.Sieg = true;
        await Bilder(4);
        _zustaende++;
        Wohl("Sieg");
        _verlassen = false;
        if (Knoepfe().FirstOrDefault(k => k.Text == "Zurück zur Arkadehalle") is { } halle)
        {
            await Anfassen(halle.GetGlobalRect().GetCenter());
            _gedrueckt++;
        }
        if (!_verlassen)
        {
            Fund("„Zurück zur Arkadehalle“ wirkt nicht", "Sieg");
        }
    }

    /// <summary>Belegbilder (<c>--teil bilder --aus ORDNER</c>): dieselben Handgriffe, einmal im alten und einmal im neuen Stand.</summary>
    private async Task KnopfBilder()
    {
        async Task Druck(string name)
        {
            var gross = Grosse();
            if (Knoepfe().FirstOrDefault(k => NameVon(k, gross) == name) is { } k)
            {
                await Anfassen(k.GetGlobalRect().GetCenter());
            }
            await Loslassen();
            await Bilder(40);
        }
        async Task Hinsehen(Wahl w)
        {
            await Herstellen(w, Tafel.Zu);
            await Schauen(_stelle[w], 26);
        }
        await Hinsehen(Wahl.Lager);
        await Bilder(40);
        await Bild("1_Lager_gewaehlt");
        await Druck("Bauen");
        await Bild("2_Lager_dann_Bauen");
        await Hinsehen(Wahl.Arbeiter);
        await Druck("Übersicht");
        Ob.Menue!();
        await Bilder(3);
        await Druck("Pause/Feldbuch");
        await Bild("3_Uebersicht_dann_Feldbuch");
        await Hinsehen(Wahl.Truppe);
        await Anfassen(Schirm(_stelle[Wahl.Truppe]));
        await Loslassen();
        await Bilder(40);
        await Bild("4_eine_Wache_angeklickt");
        await Hinsehen(Wahl.Nichts);
        _spiel.BestenlisteFuerProbe = $"{(_aus.Length > 0 ? _aus : OS.GetUserDataDir())}/bestenliste_knoepfe.json";
        _spiel.ZeitFuerProbe(1500);
        _spiel.Pausiert = false;
        Sim.S.Sieg = true;
        await Bilder(40);
        await Bild("5_Ende");
    }
}
