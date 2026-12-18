using System.Globalization;
using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Knopf = Lernplattform.Core.Spiel.KnopfAnordnung.Knopf;
using Platz = Lernplattform.Core.Spiel.KnopfAnordnung.Platz;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Luecke L4 Teil 2 (Umstieg Godot, Weisungen GU-01/GU-02): eine Sitzung „Knöpfe anordnen“ im Godot-Spiel, dieselben Regeln wie der
/// Bearbeiten-Modus der alten Spielseite (<c>SpielSeite.Anordnen.cs</c>, Welle A 1.9.0 und A 1.23.0, Sammelliste 450/481): Knoepfe
/// und Sticks ziehen (Raster rastet ein, an ungueltiger Stelle rot und beim Loslassen zurueck), Groesse 50 bis 150 %, Pfeile,
/// aus- und einblenden, „Standard“; hoch und quer je eigene Anordnung. Reines C# (ohne Godot), damit die Tests es pruefen.
/// <para>Der Godot-Teil schreibt nie in einstellungen.json: das Ergebnis (<see cref="Ergebnis"/>) geht in der Rueckgabe an die
/// App, die es mit <see cref="Anwenden"/> in <c>Einstellungen.Aendern</c> setzt (wie der Umbau-Hinweis, L9).</para>
/// </summary>
public sealed class AnordnenSitzung
{
    public AnordnenSitzung(IReadOnlyDictionary<string, Dictionary<Knopf, KnopfAnordnung.Gemerkt>> gespeichert, IReadOnlySet<Knopf> aus, bool raster)
    {
        foreach (var (ausrichtung, gemerkt) in gespeichert)
        {
            Entwurf[ausrichtung] = new Dictionary<Knopf, KnopfAnordnung.Gemerkt>(gemerkt);
        }
        Aus = [.. aus];
        Raster = raster;
    }

    /// <summary>Mit dem, was die Optionen gerade gespeichert haben (<see cref="KnopfAnordnung.Gespeichert"/>).</summary>
    public static AnordnenSitzung AusGespeichertem() =>
        new(KnopfAnordnung.Gespeichert, KnopfAnordnung.Ausgeblendet, KnopfAnordnung.RasterAn);

    /// <summary>Entwurf je Ausrichtung (null = Standard); nur geaenderte Ausrichtungen gehen in das Ergebnis.</summary>
    public Dictionary<string, Dictionary<Knopf, KnopfAnordnung.Gemerkt>?> Entwurf { get; } = [];

    public HashSet<string> Geaendert { get; } = [];

    public string Ausrichtung { get; private set; } = "";

    public Sticks.Bereich Bereich { get; private set; }

    public (double L, double O, double R, double U) Sicher { get; private set; }

    public Dictionary<Knopf, Platz> Lagen { get; private set; } = [];

    public Knopf? Gewaehlt { get; private set; }

    /// <summary>Wird gerade gezogen (Finger oder Maus unten auf einem Knopf)?</summary>
    public bool Zieht { get; private set; }

    private (double X, double Y) _versatz;

    private Platz _letzteGute;

    public KnopfAnordnung.Fehler Fehler { get; private set; }

    /// <summary>Knopf, der gerade rot ist (Ziehen an eine ungueltige Stelle oder zu gross).</summary>
    public Knopf? Rot { get; private set; }

    /// <summary>Grund, warum <see cref="Rot"/> rot ist (Groesse oder Pfeil ohne Ziehen).</summary>
    public KnopfAnordnung.Fehler RotFehler { get; private set; }

    private bool _gezogen;

    /// <summary>Ausgeblendete Knoepfe und Sticks dieser Sitzung (gilt hoch und quer zusammen, Nico 5a).</summary>
    public HashSet<Knopf> Aus { get; }

    public bool AusGeaendert { get; private set; }

    /// <summary>Raster an? Wirkt sofort; die App merkt ihn auch bei „Abbrechen“ (wie die alte Spielseite, die ihn gleich speicherte).</summary>
    public bool Raster { get; private set; }

    public bool RasterGeaendert { get; private set; }

    /// <summary>Knopf, der obenauf liegt (A10): der rote, sonst der gewaehlte (auch beim Ziehen); null = keiner.</summary>
    public Knopf? Oben => Rot ?? Gewaehlt;

    /// <summary>
    /// Bereich und sicheren Rand fuer dieses Bild setzen (wie der Anfang von <c>AnordnenLegen</c>): gedreht = diese Ausrichtung
    /// merken und die andere zeigen; andere Groesse in derselben Ausrichtung = einpassen. true = etwas hat sich geaendert.
    /// </summary>
    public bool Legen(Sticks.Bereich b, (double L, double O, double R, double U) sicher)
    {
        if (b.Breite <= 1 || b.Hoehe <= 1)
        {
            return false;
        }
        var ausrichtung = KnopfAnordnung.Ausrichtung(b);
        if (ausrichtung != Ausrichtung)
        {
            if (Ausrichtung.Length > 0)
            {
                Entwurf[Ausrichtung] = Merken();
            }
            Ausrichtung = ausrichtung;
            Lagen = (Entwurf.GetValueOrDefault(ausrichtung) is { } g ? KnopfAnordnung.Einpassen(g, b, sicher, out _) : null) ?? KnopfAnordnung.Standard(b);
            Gewaehlt = null;
            Zieht = false;
            Rot = null;
        }
        else if (b != Bereich || sicher != Sicher)
        {
            var g = Merken();
            Lagen = (g is not null ? KnopfAnordnung.Einpassen(g, b, sicher, out _) : null) ?? KnopfAnordnung.Standard(b);
        }
        else
        {
            return false;
        }
        Bereich = b;
        Sicher = sicher;
        return true;
    }

    /// <summary>Lagen der aktuellen Ausrichtung zum Speichern (null = Standard oder nicht alle sechs Knoepfe da).</summary>
    private Dictionary<Knopf, KnopfAnordnung.Gemerkt>? Merken()
    {
        if (!KnopfAnordnung.Alle.All(Lagen.ContainsKey) || KnopfAnordnung.IstStandard(Lagen, Bereich))
        {
            return null;
        }
        return Lagen.Keys.ToDictionary(k => k, k => KnopfAnordnung.Merken(Lagen[k], Bereich, Sicher));
    }

    /// <summary>„Standard“ (nach der Rueckfrage): alle Knoepfe dieser Ausrichtung zurueck, alle ausgeblendeten wieder da (Nico 5a).</summary>
    public void StandardSetzen()
    {
        Lagen = KnopfAnordnung.Standard(Bereich);
        Entwurf[Ausrichtung] = null;
        Geaendert.Add(Ausrichtung);
        if (Aus.Count > 0)
        {
            Aus.Clear();
            AusGeaendert = true;
        }
        Gewaehlt = null;
        Rot = null;
        Fehler = KnopfAnordnung.Fehler.Keiner;
    }

    /// <summary>Knopf waehlen (Bildschirmleser, Tests).</summary>
    public void Waehlen(Knopf? k)
    {
        Gewaehlt = k is { } w && Lagen.ContainsKey(w) ? w : null;
        Rot = null;
    }

    /// <summary>Ziehen beginnen an (x, y) in Punkten der Spielflaeche; true = ein Knopf liegt dort (Trefferflaeche mindestens 40).</summary>
    public bool Druecken(double x, double y)
    {
        Knopf? treffer = null;
        var bester = double.MaxValue;
        foreach (var (k, platz) in Lagen)
        {
            var t = KnopfAnordnung.Treffer(KnopfAnordnung.Durchmesser(k, Bereich, platz.Prozent)) / 2;
            var weg = Math.Sqrt(((x - platz.X) * (x - platz.X)) + ((y - platz.Y) * (y - platz.Y)));
            // ein ausgeblendeter Knopf gibt seinen Platz frei; liegt dort ein sichtbarer, gewinnt der sichtbare
            var wert = weg + (Aus.Contains(k) ? 10_000 : 0);
            if (weg <= t && wert < bester)
            {
                bester = wert;
                treffer = k;
            }
        }
        Rot = null;
        if (treffer is not { } knopf)
        {
            Gewaehlt = null;
            return false;
        }
        Gewaehlt = knopf;
        Zieht = true;
        var mitte = Lagen[knopf];
        _versatz = (x - mitte.X, y - mitte.Y);
        _letzteGute = mitte;
        _gezogen = false;
        Fehler = KnopfAnordnung.Fehler.Keiner;
        return true;
    }

    /// <summary>Finger bewegt: der Knopf folgt, rastet ein (Raster an) und wird rot an ungueltiger Stelle.</summary>
    public void Ziehen(double x, double y)
    {
        if (!Zieht || Gewaehlt is not { } k)
        {
            return;
        }
        var wunsch = new Platz(x - _versatz.X, y - _versatz.Y, Lagen[k].Prozent);
        if (Raster)
        {
            wunsch = KnopfAnordnung.Einrasten(wunsch);
        }
        Fehler = KnopfAnordnung.PruefenEiner(Lagen, k, wunsch, Bereich, Sicher, aus: AusOhne(k));
        Lagen[k] = wunsch;
        Rot = Fehler == KnopfAnordnung.Fehler.Keiner ? null : k;
        if (Fehler == KnopfAnordnung.Fehler.Keiner)
        {
            _letzteGute = wunsch;
        }
        _gezogen = true;
    }

    /// <summary>Finger los: an ungueltiger Stelle springt der Knopf an die letzte erlaubte zurueck.</summary>
    public void Loslassen()
    {
        if (!Zieht)
        {
            return;
        }
        if (Gewaehlt is { } k && Fehler != KnopfAnordnung.Fehler.Keiner)
        {
            Lagen[k] = _letzteGute;
        }
        if (_gezogen)
        {
            Geaendert.Add(Ausrichtung);
        }
        Zieht = false;
        Fehler = KnopfAnordnung.Fehler.Keiner;
        Rot = null;
    }

    /// <summary>
    /// Groesse des gewaehlten Knopfs (50 bis 150 %). Ragt er dann ueber den Rand, rueckt er nach innen; wuerde er einen anderen
    /// Knopf beruehren, wird er rot und bleibt bei der letzten passenden Groesse. true = gesetzt.
    /// </summary>
    public bool Groesse(int prozent)
    {
        if (Gewaehlt is not { } k)
        {
            return false;
        }
        var neu = Lagen[k] with { Prozent = KnopfAnordnung.GroesseBegrenzen(prozent) };
        var fehler = KnopfAnordnung.PruefenEiner(Lagen, k, neu, Bereich, Sicher, aus: AusOhne(k));
        if (fehler == KnopfAnordnung.Fehler.Aussen)
        {
            var t = KnopfAnordnung.Treffer(KnopfAnordnung.Durchmesser(k, Bereich, neu.Prozent)) / 2;
            var (x1, y1, x2, y2) = KnopfAnordnung.Erlaubt(Bereich, Sicher);
            if (x2 - x1 >= 2 * t && y2 - y1 >= 2 * t)
            {
                neu = neu with { X = Math.Clamp(neu.X, x1 + t, x2 - t), Y = Math.Clamp(neu.Y, y1 + t, y2 - t) };
                fehler = KnopfAnordnung.PruefenEiner(Lagen, k, neu, Bereich, Sicher, aus: AusOhne(k));
            }
        }
        if (fehler != KnopfAnordnung.Fehler.Keiner)
        {
            Rot = k;
            RotFehler = fehler;
            return false;
        }
        Lagen[k] = neu;
        Rot = null;
        Geaendert.Add(Ausrichtung);
        return true;
    }

    /// <summary>Pfeil: den gewaehlten Knopf um einen Rasterschritt verschieben (nur an eine erlaubte Stelle). true = verschoben.</summary>
    public bool Schritt(int dx, int dy)
    {
        if (Gewaehlt is not { } k)
        {
            return false;
        }
        var p = Lagen[k];
        var neu = p with { X = p.X + (dx * KnopfAnordnung.Raster), Y = p.Y + (dy * KnopfAnordnung.Raster) };
        if (Raster)
        {
            neu = KnopfAnordnung.Einrasten(neu);
        }
        var fehler = KnopfAnordnung.PruefenEiner(Lagen, k, neu, Bereich, Sicher, aus: AusOhne(k));
        if (fehler != KnopfAnordnung.Fehler.Keiner)
        {
            Rot = k;
            RotFehler = fehler;
            return false;
        }
        Lagen[k] = neu;
        Rot = null;
        Geaendert.Add(Ausrichtung);
        return true;
    }

    public void RasterSetzen(bool an)
    {
        if (an != Raster)
        {
            Raster = an;
            RasterGeaendert = true;
        }
    }

    /// <summary>Ausgeblendete ohne <paramref name="k"/>: der gezogene wird wie ein sichtbarer geprueft, die anderen geben ihren Platz frei.</summary>
    private HashSet<Knopf> AusOhne(Knopf k) => [.. Aus.Where(a => a != k)];

    /// <summary>Gewaehlten Knopf oder Stick aus- oder einblenden (beim Einblenden an die naechste freie Stelle). true = umgeschaltet.</summary>
    public bool AusblendenUmschalten()
    {
        if (Gewaehlt is not { } k)
        {
            return false;
        }
        if (!Aus.Contains(k))
        {
            Aus.Add(k);
        }
        else if (!Einblenden(k))
        {
            Rot = k;
            RotFehler = KnopfAnordnung.Fehler.Ueberlappt;
            return false;
        }
        AusGeaendert = true;
        Rot = null;
        return true;
    }

    /// <summary>„Alle einblenden“; false = mindestens einer passte nicht (er bleibt ausgeblendet und wird rot).</summary>
    public bool AlleEinblenden()
    {
        var alle = true;
        foreach (var k in KnopfAnordnung.MitSticks.Where(Aus.Contains).ToList())
        {
            if (Einblenden(k))
            {
                AusGeaendert = true;
            }
            else
            {
                alle = false;
                Rot = k;
                RotFehler = KnopfAnordnung.Fehler.Ueberlappt;
            }
        }
        if (alle)
        {
            Rot = null;
        }
        return alle;
    }

    private bool Einblenden(Knopf k)
    {
        if (!Lagen.TryGetValue(k, out var platz))
        {
            Aus.Remove(k);
            return true;
        }
        if (KnopfAnordnung.NaechsteErlaubte(Lagen, k, platz, Bereich, Sicher, ohneStick: false, aus: AusOhne(k)) is not { } neu)
        {
            return false;
        }
        Lagen[k] = neu;
        Aus.Remove(k);
        Geaendert.Add(Ausrichtung);
        return true;
    }

    // ---------------------------------------------------------------- Texte

    /// <summary>Namen der Knoepfe in der Leiste (wie die alte Spielseite).</summary>
    public static string Name(Knopf k) => k switch
    {
        Knopf.Springen => SpielProbeTexte.KnopfSpringen,
        Knopf.Knien => SpielProbeTexte.KnopfHinknien,
        Knopf.Liegen => SpielProbeTexte.KnopfHinlegen,
        Knopf.Handlung => SpielProbeTexte.KnopfHandlung,
        Knopf.Ich => SpielProbeTexte.IchSichtKnopf,
        Knopf.Telefon => SpielProbeTexte.KnopfTelefon,
        Knopf.StickLinks => SpielProbeTexte.StickGehen,
        _ => SpielProbeTexte.StickDrehen,
    };

    private static string AusFolge(Knopf k) => k switch
    {
        Knopf.Springen => SpielProbeTexte.AusFolgeSpringen,
        Knopf.Knien => SpielProbeTexte.AusFolgeKnien,
        Knopf.Liegen => SpielProbeTexte.AusFolgeLiegen,
        Knopf.Handlung => SpielProbeTexte.AusFolgeHandlung,
        Knopf.Ich => SpielProbeTexte.AusFolgeIch,
        Knopf.Telefon => SpielProbeTexte.AusFolgeTelefon,
        _ => SpielProbeTexte.AusFolgeStick,
    };

    public static string FehlerText(KnopfAnordnung.Fehler f) => f switch
    {
        KnopfAnordnung.Fehler.Aussen => SpielProbeTexte.AnordnenAussen,
        KnopfAnordnung.Fehler.Leiste => SpielProbeTexte.AnordnenLeiste,
        KnopfAnordnung.Fehler.Ueberlappt => SpielProbeTexte.AnordnenUeberlappt,
        KnopfAnordnung.Fehler.StickPlatz => SpielProbeTexte.AnordnenStickPlatz,
        _ => "",
    };

    /// <summary>Text des Hinweises (wie die alte Spielseite): Fehler beim Ziehen, roter Knopf, ausgeblendet, sonst die Anleitung.</summary>
    public string Hinweis =>
        Fehler != KnopfAnordnung.Fehler.Keiner ? FehlerText(Fehler) + (Zieht ? SpielProbeTexte.AnordnenZurueck : "")
        : Rot is not null && RotFehler != KnopfAnordnung.Fehler.Keiner ? FehlerText(RotFehler)
        : Gewaehlt is { } ag && Aus.Contains(ag) ? string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.AusgeblendetHinweis, Name(ag), AusFolge(ag))
        : Raster ? SpielProbeTexte.AnordnenHinweisRaster : SpielProbeTexte.AnordnenHinweis;

    /// <summary>Frage zu „Standard“ fuer diese Ausrichtung.</summary>
    public string StandardFrage
    {
        get
        {
            var quer = Ausrichtung == "quer";
            return string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.AnordnenStandardFrage,
                quer ? SpielProbeTexte.Querformat : SpielProbeTexte.Hochformat, quer ? SpielProbeTexte.Hochformat : SpielProbeTexte.Querformat);
        }
    }

    /// <summary>Stellen „Platz fuer den Stick“: ein ausgeblendeter Stick ohne eigene Lage zeigt, wo er unter dem Daumen erscheint.</summary>
    public IReadOnlyList<(double X, double Y, double R)> StickPlaetze()
    {
        var liste = new List<(double X, double Y, double R)>();
        foreach (var seite in new[] { Sticks.Seite.Links, Sticks.Seite.Rechts })
        {
            var k = KnopfAnordnung.StickVon(seite);
            if (!KnopfAnordnung.StickSichtbar(k, Aus) && !Lagen.ContainsKey(k) && KnopfAnordnung.StickStelle(Lagen, Bereich, seite) is { } m)
            {
                liste.Add(m);
            }
        }
        return liste;
    }

    // ---------------------------------------------------------------- Ergebnis fuer die App

    /// <summary>Schluessel im Ergebnis (Rueckgabe „knoepfe“).</summary>
    public const string SchluesselAnordnung = "anordnung";
    public const string SchluesselAus = "aus";
    public const string SchluesselRaster = "raster";

    /// <summary>
    /// Was die App speichern soll: <paramref name="fertig"/> = „Fertig“ (geaenderte Ausrichtungen, ausgeblendete Knoepfe), sonst
    /// „Abbrechen“ (nur der Raster-Schalter, der wie in der alten Spielseite sofort galt). null = nichts zu speichern.
    /// </summary>
    public JsonObject? Ergebnis(bool fertig)
    {
        var o = new JsonObject();
        if (fertig)
        {
            if (Ausrichtung.Length > 0)
            {
                Entwurf[Ausrichtung] = Merken();
                Geaendert.Add(Ausrichtung);
            }
            var anordnung = new JsonObject();
            foreach (var ausrichtung in Geaendert.Order(StringComparer.Ordinal))
            {
                var hilf = new JsonObject();
                KnopfAnordnung.Wert(hilf, ausrichtung, Entwurf.GetValueOrDefault(ausrichtung));
                anordnung[ausrichtung] = (hilf[KnopfAnordnung.Schluessel] as JsonObject)?[ausrichtung]?.DeepClone();
            }
            if (anordnung.Count > 0)
            {
                o[SchluesselAnordnung] = anordnung;
            }
            if (AusGeaendert)
            {
                var hilf = new JsonObject();
                KnopfAnordnung.AusWert(hilf, Aus);
                o[SchluesselAus] = hilf[KnopfAnordnung.SchluesselAus]?.DeepClone() ?? new JsonArray();
            }
        }
        if (RasterGeaendert)
        {
            o[SchluesselRaster] = Raster;
        }
        return o.Count > 0 ? o : null;
    }

    /// <summary>
    /// App: das Ergebnis in einer Aenderung von einstellungen.json setzen (nur ueber <c>Einstellungen.Aendern</c>). Nur gueltige
    /// Eintraege (bekannte Ausrichtung, alle sechs Knoepfe, Namen wie <see cref="KnopfAnordnung.Name"/>); false = mindestens ein
    /// Eintrag war ungueltig und wurde nicht gesetzt (nie still: die App schreibt es ins Fehlerprotokoll).
    /// </summary>
    public static bool Anwenden(JsonObject werte, JsonObject ergebnis)
    {
        var ok = true;
        if (ergebnis[SchluesselAnordnung] is JsonObject anordnung)
        {
            foreach (var (ausrichtung, wert) in anordnung.ToList())
            {
                if (ausrichtung is not ("quer" or "hoch"))
                {
                    ok = false;
                    continue;
                }
                if (wert is null)
                {
                    KnopfAnordnung.Wert(werte, ausrichtung, null);
                    continue;
                }
                var probe = new JsonObject { [KnopfAnordnung.Schluessel] = new JsonObject { [ausrichtung] = wert.DeepClone() } };
                if (KnopfAnordnung.Lesen(probe).TryGetValue(ausrichtung, out var gemerkt))
                {
                    KnopfAnordnung.Wert(werte, ausrichtung, gemerkt);
                }
                else
                {
                    ok = false;
                }
            }
        }
        else if (ergebnis[SchluesselAnordnung] is not null)
        {
            ok = false;
        }
        if (ergebnis[SchluesselAus] is JsonArray liste)
        {
            var aus = KnopfAnordnung.AusLesen(new JsonObject { [KnopfAnordnung.SchluesselAus] = liste.DeepClone() });
            ok &= aus.Count == liste.Count;
            KnopfAnordnung.AusWert(werte, aus);
        }
        else if (ergebnis[SchluesselAus] is not null)
        {
            ok = false;
        }
        if (ergebnis[SchluesselRaster] is JsonValue r && r.TryGetValue<bool>(out var an))
        {
            KnopfAnordnung.RasterWert(werte, an);
        }
        else if (ergebnis[SchluesselRaster] is not null)
        {
            ok = false;
        }
        return ok;
    }
}
