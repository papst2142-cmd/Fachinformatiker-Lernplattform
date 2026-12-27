using Godot;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3 (GU 73): Wege der Pruefungsteile wie MainView der App (A 1.15.0, A 1.17.0, A 1.19.0): „Prüfung“ zeigt die zuletzt gewaehlte
/// Haelfte AP1 oder AP2, die Bereiche B1, B2 und WiSo oeffnen AP2 › Üben bei ihrer Karte. Pruefungstrainer und Szenarien erscheinen
/// eingebettet in AP1 bzw. AP2: oben der Rahmen (Segment-Leiste AP1 | AP2, Üben | Prüfen, Zurück-Zeile), darunter die Seite; die
/// Leisten markieren die Herkunft (Teil bzw. Haelfte), die Brotkrumen nennen die Haelfte.
/// </summary>
internal sealed partial class Seitenwahl
{
    /// <summary>Kennungen der Seiten, die eingebettet erscheinen koennen (Seiten.Trainer, Ap1Szenarien, Ap2Szenarien der App).</summary>
    private const string Trainer = "quiz", Ap1Szenarien = "ap1scenarios", Ap2Szenarien = "scenarios";

    /// <summary>A 1.17.0: zuletzt gezeigte Haelfte der Pruefung (AP1 oder AP2), dorthin fuehrt „Prüfung“ in den Leisten.</summary>
    public string LetzteHaelfte { get; private set; } = Pruefungsteile.Teil1;

    private string? _reiterBeimZeigen;
    private string? _bereichBeimZeigen;
    private string? _herkunft;
    private string? _herkunftSeite;
    private (string Haelfte, string Reiter, string Titel, Action Zurueck)? _einbettung;
    private PanelContainer? _huelle;
    private VBoxContainer? _huelleInhalt;

    /// <summary>Rahmen der eingebetteten Seite (null = keine eingebettet); fuer die Proben.</summary>
    internal Control? RahmenKopf { get; private set; }

    /// <summary>Eingebettet zeigt gerade AP1 bzw. AP2 (null = keine eingebettete Seite).</summary>
    internal string? RahmenHaelfte => _einbettung?.Haelfte;

    private static Fachrichtung Fr => Fachrichtung.Nach(Zustand.Sicht);

    private static string HaelfteVon(string teil) => teil == Pruefungsteile.Teil1 ? Pruefungsteile.Teil1 : Pruefungsteile.Teil2;

    private static string ZurueckTitel(string teil, string ziel) => Beschriftungen.Einsetzen(Pruefungsteile.ZurueckTitel, teil, ziel);

    /// <summary>ZeigeAsync der App: „Prüfung“ = letzte Haelfte, Bereich = AP2 › Üben bei diesem Bereich, AP1/AP2 merken.</summary>
    private string PruefungZiel(string id)
    {
        if (id == Pruefungsteile.Pruefung)
        {
            return LetzteHaelfte;
        }
        if (id is Pruefungsteile.B1 or Pruefungsteile.B2 or Pruefungsteile.Wiso)
        {
            // A 1.19.0 (Nico 4a): die Bereiche haben keine eigene Seite; ihr Unterpunkt oeffnet AP2 › Üben bei diesem Bereich
            _bereichBeimZeigen = id;
            _reiterBeimZeigen ??= Pruefungsteile.Ueben;
            LetzteHaelfte = Pruefungsteile.Teil2;
            return Pruefungsteile.Teil2;
        }
        if (id is Pruefungsteile.Teil1 or Pruefungsteile.Teil2)
        {
            LetzteHaelfte = id;
        }
        return id;
    }

    /// <summary>
    /// Zeige der App fuer den Rahmen: eingebettet die Huelle [Rahmen-Kopf, Seite], sonst die Seite allein. Liefert, was der Rahmen
    /// zeigt, die Kennung fuer Kopf und Markierung und die Herkunft fuer die Markierung.
    /// </summary>
    private (Control Zeigen, string Kopf, string Markiert, string? Eltern) Einbetten(string ziel, Control seite)
    {
        if (ziel != _herkunftSeite)
        {
            _herkunft = null;
        }
        if (ziel != _herkunftSeite || ziel is not (Trainer or Ap1Szenarien or Ap2Szenarien))
        {
            _einbettung = null;
        }
        if (seite.GetParent() is { } eltern && eltern == _huelleInhalt)
        {
            _huelleInhalt.RemoveChild(seite);
        }
        if (RahmenKopf is { } alt)
        {
            alt.GetParent()?.RemoveChild(alt);
            alt.QueueFree();
            RahmenKopf = null;
        }
        if (seite is TrainerSeite trainer)
        {
            trainer.Eingebettet(_einbettung is not null);
        }
        var markiert = _bereichBeimZeigen ?? ziel;
        if (_einbettung is not { } r)
        {
            return (seite, ziel, markiert, _herkunft);
        }
        if (_huelle is null || _huelleInhalt is null || !GodotObject.IsInstanceValid(_huelle))
        {
            // Flaeche "bg" wie hinter jeder Seite (der Rahmen-Kopf steht ausserhalb der rollenden Seite, wie DockPanel.Top der App)
            _huelle = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
            _huelle.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = AppStil.F(_p, "bg") });
            _huelleInhalt = new VBoxContainer();
            _huelleInhalt.AddThemeConstantOverride("separation", 0);
            _huelle.AddChild(_huelleInhalt);
        }
        // A 1.19.0 (Nico 1): die Seite erscheint in AP1 bzw. AP2 unter AP1 | AP2, Üben | Prüfen und der Zurück-Zeile
        var kopf = PruefungsteilSeite.RahmenKopf(_p, r.Haelfte, r.Reiter, r.Titel, ZeigeTeil, r.Zurueck);
        _huelleInhalt.AddChild(kopf);
        seite.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _huelleInhalt.AddChild(seite);
        RahmenKopf = kopf;
        return (_huelle, r.Haelfte, markiert, _herkunft);
    }

    /// <summary>Nach dem Zeigen wie die App: Pruefungsteil mit Reiter (aus Leiste immer zuerst „Üben“) und Sprung zur Bereichskarte.</summary>
    private void PruefungGezeigt(Control seite, bool gebaut)
    {
        if (gebaut && seite is PruefungsteilSeite teil)
        {
            teil.Gezeigt(_reiterBeimZeigen ?? Pruefungsteile.Ueben, _bereichBeimZeigen);
        }
        else if (seite is PruefungsteilSeite neu && _bereichBeimZeigen is { } bereich)
        {
            _ = NachLadenAsync(neu, bereich);
        }
        _reiterBeimZeigen = null;
        _bereichBeimZeigen = null;
    }

    private static async Task NachLadenAsync(PruefungsteilSeite neu, string bereich)
    {
        await neu.Geladen;
        if (GodotObject.IsInstanceValid(neu))
        {
            neu.Gezeigt(Pruefungsteile.Ueben, bereich);
        }
    }

    /// <summary>Seite AP1/AP2 bauen wie die App (Wege, lesend gebaute Einzelaufgabe aus dem echten Format des Pruefungstrainers).</summary>
    private PruefungsteilSeite TeilBauen(string id) => new(_p, id, Wege())
    {
        EinzelaufgabeBauen = (satz, n, loesung) =>
            (Holen(Trainer, out _) as TrainerSeite)?.Klausur?.Echt.Einzelaufgabe(satz, n, loesung) ?? [],
    };

    /// <summary>Seite eines Pruefungsteils mit gewaehltem Reiter zeigen (ZeigeTeilAsync der App).</summary>
    private void ZeigeTeil(string id, string? reiter)
    {
        _reiterBeimZeigen = reiter;
        Zeige(id);
        if (reiter is not null && _seiten.GetValueOrDefault(id) is PruefungsteilSeite teil && teil.Reiter != reiter)
        {
            teil.Gezeigt(reiter);
        }
    }

    /// <summary><paramref name="ziel"/> eingebettet in <paramref name="haelfte"/> zeigen (EingebettetAsync der App).</summary>
    private void Eingebettet(string ziel, string haelfte, string reiter, string titel, Action zurueck, string herkunft)
    {
        _einbettung = (haelfte, reiter, titel, zurueck);
        LetzteHaelfte = haelfte;
        _herkunft = herkunft;
        _herkunftSeite = ziel;
        Zeige(ziel);
    }

    /// <summary>A 1.19.0 (Nico 5a): Pruefungstrainer eingebettet in die zuletzt gewaehlte Haelfte (Suche, Notizblock, Fortschritt).</summary>
    private TrainerSeite? TrainerEingebettet(string titel, Action zurueck)
    {
        Eingebettet(Trainer, LetzteHaelfte, Pruefungsteile.Ueben, titel, zurueck, LetzteHaelfte);
        return _seiten.GetValueOrDefault(Trainer) as TrainerSeite;
    }

    /// <summary>
    /// A 1.19.0 (Nico 5a): Szenarien einer Quelle eingebettet in AP1 bzw. AP2, ganze Liste dieser Quelle; gehoert das gesuchte
    /// Szenario zu den AP1-Fallaufgaben unter AP2 › WiSo (Weisung P12-442, Nico 2b), erscheint es in AP2.
    /// </summary>
    private async Task<SzenarioSeite?> SzenarienEingebettetAsync(string quelle, string titel, Action zurueck,
        Func<Core.Inhalte.Lerninhalt, bool>? passt = null)
    {
        var haelfte = quelle == Core.Lernen.Quellen.Ap1 ? Pruefungsteile.Teil1 : Pruefungsteile.Teil2;
        if (quelle == Core.Lernen.Quellen.Ap1 && passt is not null
            && await Views.PruefungsteilDaten.Fuer(Zustand.Sicht, Zustand.Inhalte) is { } daten
            && daten.Teile.TryGetValue(Pruefungsteile.Wiso, out var wiso)
            && wiso.SzenarienQuelle == Core.Lernen.Quellen.Ap1 && wiso.Szenarien.Any(passt))
        {
            haelfte = Pruefungsteile.Teil2;
        }
        var ziel = quelle == Core.Lernen.Quellen.Ap1 ? Ap1Szenarien : Ap2Szenarien;
        Eingebettet(ziel, haelfte, Pruefungsteile.Ueben, titel, zurueck, haelfte);
        var seite = _seiten.GetValueOrDefault(ziel) as SzenarioSeite;
        seite?.AlleZeigen();
        return seite;
    }

    private PruefungsteilWege Wege() => new(
        TeilFragen,
        TeilSzenarien,
        (seite, satz) => TeilPruefen(seite, Pruefungsteile.PruefungZeile, k => k.Echt.SatzStartenAsync(Fr, Pruefungsteile.Rolle(seite), satz)),
        ZeigeTeil,
        () => TeilPruefen(Pruefungsteile.B1, EchtTexte.AmStueckKnopf, k => k.Echt.AmStueckStartenAsync(Fr)),
        TeilUebung,
        (seite, pool) => TeilPruefen(seite, Pruefungsteile.ProbeklausurZeile, k => k.Echt.ProbeStartenAsync(Fr, Pruefungsteile.Rolle(seite), pool)));

    /// <summary>U525 U0: eine Übungsaufgabe im Format 2026 im Pruefungstrainer, eingebettet unter „Üben“; Zurück fuehrt zur Liste.</summary>
    private void TeilUebung(string seite, Core.Pruefung.Echt.Uebungsaufgabe aufgabe)
    {
        var haelfte = HaelfteVon(seite);
        void ZurListe()
        {
            ZeigeTeil(haelfte, Pruefungsteile.Ueben);
            (_seiten.GetValueOrDefault(haelfte) as PruefungsteilSeite)?.UebungListeZeigen(seite);
        }
        Eingebettet(Trainer, haelfte, Pruefungsteile.Ueben, ZurueckTitel(Pruefungsteile.BereichKurz(seite), Pruefungsteile.Szenarien), ZurListe, seite);
        (_seiten.GetValueOrDefault(Trainer) as TrainerSeite)?.Pruefen(k => k.Echt.UebungStartenAsync(aufgabe, ZurListe));
    }

    private void TeilFragen(string seite, IReadOnlyList<string> fragen)
    {
        var haelfte = HaelfteVon(seite);
        Eingebettet(Trainer, haelfte, Pruefungsteile.Ueben, ZurueckTitel(Pruefungsteile.BereichKurz(seite), Pruefungsteile.Pruefungsfragen),
            () => ZeigeTeil(haelfte, Pruefungsteile.Ueben), seite);
        (_seiten.GetValueOrDefault(Trainer) as TrainerSeite)?.Ueben(fragen);
    }

    private void TeilSzenarien(string seite, string quelle, IReadOnlyList<Core.Inhalte.Lerninhalt> eintraege)
    {
        var ziel = quelle == Core.Lernen.Quellen.Ap1 ? Ap1Szenarien : Ap2Szenarien;
        var haelfte = HaelfteVon(seite);
        Eingebettet(ziel, haelfte, Pruefungsteile.Ueben, ZurueckTitel(Pruefungsteile.BereichKurz(seite), Pruefungsteile.Szenarien),
            () => ZeigeTeil(haelfte, Pruefungsteile.Ueben), seite);
        var name = seite == Pruefungsteile.Teil1 ? Pruefungsteile.Teil1Titel : Pruefungsteile.Deckblattname(Fr, Pruefungsteile.Rolle(seite));
        (_seiten.GetValueOrDefault(ziel) as SzenarioSeite)?.NurTeil(eintraege, name);
    }

    private void TeilPruefen(string seite, string was, Func<KlausurTeil, Task> starten)
    {
        var haelfte = HaelfteVon(seite);
        Eingebettet(Trainer, haelfte, Pruefungsteile.Pruefen, ZurueckTitel(Pruefungsteile.BereichKurz(seite), was),
            () => ZeigeTeil(haelfte, Pruefungsteile.Pruefen), seite);
        (_seiten.GetValueOrDefault(Trainer) as TrainerSeite)?.Pruefen(starten, () => ZeigeTeil(haelfte, Pruefungsteile.Pruefen));
    }
}
