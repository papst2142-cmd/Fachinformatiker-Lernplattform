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
    /// </summary>
    private const bool AlteEinzelstueckeImKaufhaus = true;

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

    /// <summary>Kleiderschrank: alles im Besitz (Modell, Farbfelder mit Namen), anziehen; keine Farbwahl.</summary>
    private Control OutfitSchrankKarte(Spielstand stand)
    {
        var koerper = Outfits.Koerper(stand);
        var (traegt, traegtFarben) = Outfits.Traegt(Aussehen.Normalisieren(stand.Profil?["aussehen"]));
        var zeilen = new List<Control?> { T(Outfits.SchrankHinweis, 12, "muted") };
        foreach (var st in Outfits.Besitz(stand))
        {
            if (Outfits.Finden(koerper, st.Modell) is not { } m) { continue; }
            var farben = new List<Control?>();
            foreach (var (gruppe, gname, vorwahl) in m.Gruppen)
            {
                var hex = st.Farben[gruppe] as string ?? vorwahl;
                farben.Add(Zeile(T(gname + ": " + Outfits.FarbName(hex), 12, "text_dim"), null, abstand: 6, vorne: Strich(hex, 18, 14)));
            }
            var an = st.Modell == traegt && Py.Gleich(st.Farben, traegtFarben);
            var stueck = st;
            Control rechts = an ? T(Outfits.Getragen, 12, "accent", true) : Knopf(Outfits.KnopfAnziehen, () => OutfitAnziehen(stueck), "ghost", 36);
            // A 1.64.0 (Fund Bilder-Thread 14.12.): ein altes Einzelstueck steht mit seinem Namen da, nicht nur als Outfit
            var titel = st.AltName is { } alt ? $"{alt} ({m.Name})" : m.Name;
            zeilen.Add(Flaeche(Zeile(Stapel(2, [T(titel, 14, "text", true), .. farben]), rechts), "card_alt", an ? "accent" : "border", innen: new Thickness(12, 8)));
        }
        return Karte(Outfits.SchrankUeberschrift, zeilen, "pink");
    }

    private void OutfitAnziehen(Outfits.Stueck st)
    {
        if (Tun(a => a.OutfitAnziehen(st.Modell, st.Farben)) is null)
        {
            return;
        }
        _entwurf.Clear();
        Fortschritt();
    }
}
