using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Stadtbau.Core;

/// <summary>Teil von <see cref="AussenAblauf"/> (aus <c>KartenFlaeche.cs</c>, Weisung P12-995 Schritt 0).</summary>
public sealed partial class AussenAblauf
{
    /// <summary>Doppeltipp auf ein Haus mit Innenraum.</summary>
    public event Action<string>? OrtGewaehlt;

    public event Action? AuswahlGeaendert;

    public event Action<string>? Gemeldet;

    public AussenStelle? Auswahl { get; private set; }

    /// <summary>Stueck aus dem Katalog, das beim naechsten Tipp gesetzt wird (null = waehlen).</summary>
    public AussenArt? SetzenArt
    {
        get => _setzenArt;
        set
        {
            if (_setzenArt == value)
            {
                return;
            }
            _setzenArt = value;
            if (value is not null)
            {
                // S 0.27.0: Setzen beendet das Massband; S 0.28.0 auch das Tuer-Setzen
                MassbandAn = false;
                // S 0.55.0: und die Stadtteil-Namen
                AndereBeenden();
                TuerSetzenBeenden();
            }
            ZiehZuruecksetzen();
            ReiheZuruecksetzen();
            if (value is not null)
            {
                // S 0.30.0: Setzen beendet „Mehrere wählen“
                MehrereWaehlen = false;
            }
            SetzenGeaendert?.Invoke();
        }
    }

    private AussenArt? _setzenArt;

    /// <summary>S 0.9.1 (Weisung P12-53 Teil A): das Setzen beginnt oder endet (Markierung des Knopfs links,
    /// Knopf "Setzen beenden", Schatten in 3D).</summary>
    public event Action? SetzenGeaendert;

    /// <summary>
    /// S 0.9.1 (Weisung P12-53 Teil A, Nico: "Man kann Strassen oder Fluesse nicht wieder abwaehlen"): das Setzen
    /// beenden, ohne etwas zu setzen. Kein Schritt im Verlauf, die Karte bleibt, wie sie ist. Vorher ging das nur mit
    /// Escape (am Tablet gar nicht), sonst endete das Setzen erst mit dem naechsten gesetzten Stueck.
    /// </summary>
    public void SetzenBeenden()
    {
        ZiehZuruecksetzen();
        SetzenBlueprint = null;
        SetzenModell = null;
        SetzenArt = null;
        Neuzeichnen();
    }

    /// <summary>
    /// Nachbesserung S 0.5.1 (Weisung P12-40 Punkt 4): Vierteldrehungen fuer das naechste gesetzte Stueck (Strasse
    /// waagerecht oder senkrecht, Park und Katalog-Stueck in 90-Grad-Schritten). Bleibt stehen, bis es wieder geaendert
    /// wird (mehrere senkrechte Strassen hintereinander). Knopf "Drehen" beim Setzen und Taste R.
    /// </summary>
    public int SetzenDreh { get; set; }

    /// <summary>Kann das Spiel dieses Stueck gedreht zeigen (Strasse, Park, Katalog-Stueck)?</summary>
    public static bool DrehbarBeimSetzen(AussenArt? art) => art is AussenArt.Strasse or AussenArt.Kurve or AussenArt.Park or AussenArt.Katalog or AussenArt.Fluss or AussenArt.Bahn
        or AussenArt.Teich or AussenArt.Steg or AussenArt.Gebaeude or AussenArt.Blueprint;

    /// <summary>Beim Setzen um 90 Grad weiterdrehen (Knopf und Taste R).</summary>
    public void SetzenDrehen(bool rueckwaerts = false)
    {
        if (DrehbarBeimSetzen(SetzenArt))
        {
            SetzenDreh = (SetzenDreh + (rueckwaerts ? 3 : 1)) % 4;
            AuswahlGeaendert?.Invoke();
        }
    }

    /// <summary>Modell fuer ein neues Haus ohne Ort; bei einer Kurve ihre Kennung (<see cref="Strassenkurve.Kennung"/>).</summary>
    public string? SetzenModell { get; set; }

    /// <summary>Welle K1 (Weisung P12-55): wird die naechste Kurve gespiegelt gesetzt?</summary>
    public bool SetzenGespiegelt => SetzenArt == AussenArt.Kurve && Strassenkurve.Lesen(SetzenModell) is { Gespiegelt: true };

    /// <summary>Welle K1: beim Setzen einer Kurve links und rechts tauschen (Knopf „Spiegeln“ und Taste M).</summary>
    public void SetzenSpiegeln()
    {
        if (SetzenArt == AussenArt.Kurve && Strassenkurve.Lesen(SetzenModell) is { } k)
        {
            SetzenModell = Strassenkurve.Kennung(k.Form, k.Winkel, k.Radius, !k.Gespiegelt);
            AuswahlGeaendert?.Invoke();
        }
    }

    /// <summary>Welle K1: die gewaehlte Kurve spiegeln (ein Schritt im Verlauf).</summary>
    public void Spiegeln()
    {
        if (_projekt is null || _projekt.NurLesen || Auswahl is not { } s)
        {
            return;
        }
        if (AussenBearbeitung.SpiegelnNicht(_projekt.AussenStand, s) is { } grund)
        {
            Gemeldet?.Invoke(grund);
            return;
        }
        _projekt.AussenAendern(Texte.Spiegeln, a => AussenBearbeitung.Spiegeln(a, s));
        Gemeldet?.Invoke(Texte.KurveGespiegelt);
        Waehlen(s);
    }

    /// <summary>Phase 13 Welle 4c: der Blueprint, der beim naechsten Tippen gesetzt wird (mit <see cref="AussenArt.Blueprint"/>).</summary>
    public Blueprint? SetzenBlueprint { get; set; }

    /// <summary>Raster 0,5 (aus: 0,1 fuer Gruen, Laternen und Paketplatz).</summary>
    public bool Raster { get; set; } = true;

    public List<StadtbauFund> Funde { get; set; } = [];

    public Projekt? Projekt => _projekt;

    /// <summary>Was gerade von Punkt zu Punkt gezogen wird (null = kein Ziehen gewaehlt).</summary>
    public ZiehArt? ZiehArtAktiv => SetzenArt == AussenArt.Ziehen ? AussenBearbeitung.ZiehArtVon(SetzenModell) : null;

    /// <summary>Anfang (wie angetippt, Weltpunkt) nach dem ersten Tipp, sonst null.</summary>
    public Punkt? ZiehAnfang { get; private set; }

    /// <summary>Wo das Ende gerade laege (Zeiger, Finger), fuer die Vorschau.</summary>
    public Punkt? ZiehZiel { get; private set; }

    /// <summary>Grund der letzten Vorschau ohne Verbindung (null = sie passt).</summary>
    public string? ZiehGrund { get; private set; }

    /// <summary>Anfang oder Vorschau geaendert (Hinweis links, 3D-Schatten).</summary>
    public event Action? ZiehenGeaendert;

    public void ZiehZuruecksetzen()
    {
        if (ZiehAnfang is null && ZiehZiel is null)
        {
            return;
        }
        ZiehAnfang = null;
        ZiehZiel = null;
        ZiehGrund = null;
        ZugPlanNeu();
        ZiehenGeaendert?.Invoke();
        Neuzeichnen();
    }

    /// <summary>Ein eben erst in dieser Geste begonnener Anfang faellt weg (zweiter Finger in der 3D-Ansicht), ohne Meldung.</summary>
    public void ZiehAnfangVerwerfen() => ZiehZuruecksetzen();

    /// <summary>Den Anfang setzen (erster Tipp, auch aus der 3D-Ansicht).</summary>
    public void ZiehAnfangSetzen(double x, double y)
    {
        if (ZiehArtAktiv is null || _projekt is null || _projekt.NurLesen)
        {
            return;
        }
        ZiehAnfang = new Punkt(x, y);
        ZiehZiel = null;
        ZiehGrund = null;
        ZugPlanNeu();
        ZiehenGeaendert?.Invoke();
        Neuzeichnen();
    }

    /// <summary>Vorschau bis (x, y) (Zeiger schwebt, Finger zieht).</summary>
    public void ZiehZielSetzen(double x, double y)
    {
        ZiehZiel = new Punkt(x, y);
        if (ZiehAnfang is { } a && ZiehArtAktiv is { } art && Stand is { } stand)
        {
            ZiehGrund = AussenBearbeitung.ZiehPlan(stand, art, a.X, a.Y, x, y, Raster).Plan.Grund;
        }
        ZugPlanNeu();
        ZiehenGeaendert?.Invoke();
        Neuzeichnen();
    }

    /// <summary>Abbrechen (Escape, Rechtsklick): true = es gab einen Anfang, er ist verworfen; das Ziehen bleibt gewaehlt.</summary>
    public bool ZiehAbbrechen()
    {
        if (ZiehAnfang is null)
        {
            return false;
        }
        ZiehZuruecksetzen();
        Gemeldet?.Invoke(Texte.ZiehenAbgebrochen);
        return true;
    }

    /// <summary>
    /// Vom Anfang bis (x, y) ziehen: ein Schritt im Verlauf (einrasten, verbinden, setzen). Passt keine Verbindung, bleibt
    /// alles, wie es ist, und die Meldung nennt den Grund (der Anfang bleibt fuer einen neuen Versuch). Das Ziehen bleibt
    /// gewaehlt, der naechste Tipp ist wieder ein Anfang (mehrere Strecken hintereinander).
    /// </summary>
    public AussenStelle? ZiehenBis(double x, double y)
    {
        if (_projekt is null || _projekt.NurLesen || ZiehArtAktiv is not { } art || ZiehAnfang is not { } a)
        {
            return null;
        }
        if (ZugAktiv)
        {
            return ZugZiehenBis(a, x, y);
        }
        var raster = Raster;
        var (_, _, plan) = AussenBearbeitung.ZiehPlan(_projekt.AussenStand, art, a.X, a.Y, x, y, raster);
        if (!plan.Gefunden)
        {
            ZiehGrund = plan.Grund;
            ZiehenGeaendert?.Invoke();
            Gemeldet?.Invoke(plan.Grund!);
            Neuzeichnen();
            return null;
        }
        var stuecke = art == ZiehArt.Strasse ? Verbindung.Stuecke(plan).Count : 1;
        var neu = _projekt.AussenAendern(AussenBearbeitung.ZiehName(art) + " " + Texte.Gezogen, st => AussenBearbeitung.Ziehen(st, art, a.X, a.Y, x, y, raster, out _));
        ZiehAnfang = null;
        ZiehZiel = null;
        ZiehGrund = null;
        ZiehenGeaendert?.Invoke();
        Gemeldet?.Invoke(Texte.ZiehenGesetzt(AussenBearbeitung.ZiehName(art), stuecke));
        Waehlen(neu);
        return neu;
    }

    public void Waehlen(AussenStelle? s)
    {
        if (s != TuerFuer)
        {
            // S 0.28.0: ein anderes Stueck gewaehlt = Tuer-Setzen endet
            TuerSetzenBeenden();
        }
        Auswahl = s;
        _gruppe = [];
        AuswahlGeaendert?.Invoke();
        // Sammelliste 277: die Fassade fuer „Tür setzen“ schon jetzt im Hintergrund rechnen
        FassadeVorrechnen(s);
        Neuzeichnen();
    }

    /// <summary>S 0.7.0: waehlen wie ein Tipp in der Draufsicht (mit Beschreibung in der Meldezeile), auch aus der 3D-Ansicht.</summary>
    public void WaehlenMitMeldung(AussenStelle? s)
    {
        Waehlen(s);
        if (s is not null && Stand is { } a)
        {
            Gemeldet?.Invoke(AussenBearbeitung.Beschreibung(a, s, OrtName));
        }
    }

    /// <summary>S 0.7.0: Innenraum des Hauses oeffnen wie ein Doppeltipp (true = es hat einen).</summary>
    public bool InnenOeffnen(AussenStelle s)
    {
        if (_projekt?.InnenortVon(s) is not { } innenort)
        {
            return false;
        }
        OrtGewaehlt?.Invoke(innenort);
        return true;
    }

    /// <summary>Stueck aus dem Katalog an diese Stelle setzen (Start-Test und Tipp).</summary>
    public AussenStelle? SetzenAn(double x, double y)
    {
        if (_projekt is null || _projekt.NurLesen || SetzenArt is not { } art)
        {
            return null;
        }
        var modell = SetzenModell;
        var raster = Raster;
        if (art == AussenArt.Blueprint)
        {
            return BlueprintSetzen(x, y);
        }
        var dreh = DrehbarBeimSetzen(art) ? SetzenDreh : 0;
        // gedreht setzen und einrasten ist ein einziger Schritt im Verlauf (Welle E: gleicher Weg wie die Vorschau in 3D)
        var neu = _projekt.AussenAendern("Setzen", a => AussenBearbeitung.SetzenUndDrehen(a, art, x, y, raster, modell, dreh));
        SetzenArt = null;
        if (neu is not null && art == AussenArt.Huegel && AussenBearbeitung.HuegelVerdeckt(_projekt.AussenStand, neu))
        {
            // S 0.52.0 (Sammelliste 336): der Huegel steht, man sieht ihn aber nicht; das sagt das Werkzeug gleich
            Gemeldet?.Invoke(Texte.HuegelVerdeckt);
        }
        else if (neu is not null)
        {
            Gemeldet?.Invoke((art == AussenArt.Katalog ? KatalogPruefung.Name(Katalog.Aktiv, Katalog.Praefix + SetzenModell)
                : art == AussenArt.Kurve && Strassenkurve.Lesen(modell) is { } k ? Strassenkurve.Name(k.Form, k.Winkel, k.Radius)
                : art == AussenArt.Kreisverkehr && AussenBearbeitung.KreisverkehrRadius(modell) is { } kr ? Texte.KreisverkehrName(kr) : ArtName(art)) + " gesetzt");
        }
        else if (art == AussenArt.Zebrastreifen)
        {
            Gemeldet?.Invoke(Texte.ZebraKeineStrasse);
        }
        else if (art == AussenArt.Ampel)
        {
            Gemeldet?.Invoke(Texte.AmpelKeineKreuzung);
        }
        else if (art is AussenArt.Haltestelle or AussenArt.Parkplatz)
        {
            Gemeldet?.Invoke(Texte.HaltKeineStrasse);
        }
        Waehlen(neu);
        return neu;
    }

    /// <summary>Phase 13 Welle 4c: den gewaehlten Blueprint setzen (ein Schritt im Verlauf, danach ein normales Gebaeude).</summary>
    private AussenStelle? BlueprintSetzen(double x, double y)
    {
        var b = SetzenBlueprint;
        SetzenArt = null;
        SetzenBlueprint = null;
        if (b is null || _projekt is null)
        {
            return null;
        }
        string? grund = null;
        var (raster, dreh) = (Raster, SetzenDreh);
        var neu = _projekt.AussenAendern(Texte.BlueprintSetzen + " „" + b.Name + "“", a => b.SetzenUndDrehen(a, x, y, raster, dreh, out grund));
        Gemeldet?.Invoke(neu is null ? grund ?? Texte.BlueprintAusserhalb : Texte.BlueprintGesetzt + ": „" + b.Name + "“");
        Waehlen(neu);
        return neu;
    }

    private static string ArtName(AussenArt art) => art switch
    {
        AussenArt.Strasse => Texte.Strasse,
        AussenArt.Kurve => Texte.Kurve90,
        AussenArt.Kreisverkehr => Texte.KreisverkehrKlein,
        AussenArt.Haus => Texte.Haus,
        AussenArt.Gebaeude => Texte.HausOhneOrt,
        AussenArt.Baum => Texte.Baum,
        AussenArt.Park => Texte.Park,
        AussenArt.Beet => Texte.Beet,
        AussenArt.Laterne => Texte.Laterne,
        AussenArt.Katalog => Texte.VollerKatalog,
        AussenArt.Blueprint => Texte.BlueprintSetzen,
        AussenArt.Fluss => Texte.Fluss,
        AussenArt.Bahn => Texte.Bahn,
        AussenArt.Teich => Texte.Teich,
        AussenArt.Steg => Texte.Steg,
        AussenArt.Zebrastreifen => Texte.Zebrastreifen,
        AussenArt.Notiz => Texte.Notiz,
        AussenArt.Ampel => Texte.Ampel,
        AussenArt.Haltestelle => Texte.Haltestelle,
        AussenArt.Parkplatz => Texte.Parkplatz,
        AussenArt.Huegel => Texte.Huegel,
        AussenArt.Hoehe => Texte.GemalteHoehen,
        _ => Texte.Paketplatz,
    };

    /// <summary>Ausgewaehltes Stueck um (dx, dy) verschieben (Verlauf, automatisch gespeichert).</summary>
    public void Verschieben(double dx, double dy)
    {
        if (GruppeAktiv)
        {
            GruppeVerschieben(dx, dy);
            return;
        }
        if (_projekt is null || _projekt.NurLesen || Auswahl is not { } s)
        {
            return;
        }
        var raster = Raster;
        _projekt.AussenAendern("Verschieben", a => AussenBearbeitung.Verschieben(a, s, dx, dy, raster));
        Gemeldet?.Invoke(ArtName(s.Art) + " verschoben");
        Waehlen(AussenBearbeitung.Gueltig(_projekt.AussenStand, s) ? s : null);
    }

    /// <summary>S 0.8.0: Eckpunkt dazu (Teich, Fluss), der neue Punkt ist danach gewaehlt.</summary>
    public void EckpunktDazu()
    {
        if (_projekt is null || _projekt.NurLesen || Auswahl is not { } s || !AussenBearbeitung.MitEckpunkten(s.Art))
        {
            return;
        }
        var neu = _projekt.AussenAendern(Texte.EckpunktDazu, a => AussenBearbeitung.EckpunktDazu(a, s));
        Gemeldet?.Invoke(Texte.EckpunktDazu);
        Waehlen(neu ?? s);
    }

    /// <summary>S 0.8.0: gewaehlten Eckpunkt weg; danach ist das ganze Stueck gewaehlt.</summary>
    public void EckpunktWeg()
    {
        if (_projekt is null || _projekt.NurLesen || Auswahl is not { } s || AussenBearbeitung.EckpunktWegNicht(_projekt.AussenStand, s) is { } grund)
        {
            if (Auswahl is not null && _projekt is not null)
            {
                Gemeldet?.Invoke(AussenBearbeitung.EckpunktWegNicht(_projekt.AussenStand, Auswahl) ?? "");
            }
            return;
        }
        _projekt.AussenAendern(Texte.EckpunktWeg, a => AussenBearbeitung.EckpunktWeg(a, s));
        Gemeldet?.Invoke(Texte.EckpunktWeg);
        Waehlen(AussenBearbeitung.Ganz(s));
    }

    /// <summary>Welle E: ein Drehschritt (Linien 15 Grad, sonst 90; Knopf „Drehen“, Taste R, Umschalt+R rueckwaerts).</summary>
    public void Drehen(bool rueckwaerts = false)
    {
        if (GruppeAktiv)
        {
            GruppeDrehen(rueckwaerts);
            return;
        }
        if (Auswahl is { } s)
        {
            DrehenUm((rueckwaerts ? -1 : 1) * AussenBearbeitung.DrehSchritt(s.Art));
        }
    }

    /// <summary>Welle E: um so viele Grad drehen (Drehgriff), ein Schritt im Verlauf.</summary>
    public void DrehenUm(int grad)
    {
        if (_projekt is null || _projekt.NurLesen || Auswahl is not { } s || grad % 360 == 0)
        {
            return;
        }
        if (Stand is { } stand && AussenBearbeitung.DrehenNicht(stand, s) is { } grund)
        {
            Gemeldet?.Invoke(grund);
            return;
        }
        var raster = Raster;
        _projekt.AussenAendern("Drehen", a =>
        {
            AussenBearbeitung.Drehen(a, s, grad);
            // ein Haus legt sich nach dem Drehen wieder an den Gehweg (nur mit "Einrasten")
            if (raster && s.Art is AussenArt.Haus or AussenArt.Gebaeude)
            {
                AussenBearbeitung.HausAnGehweg(a, s);
            }
        });
        Gemeldet?.Invoke(ArtName(s.Art) + " gedreht (" + grad.ToString(CultureInfo.InvariantCulture) + " Grad)");
        Waehlen(s);
    }

    /// <summary>Welle E: Feld „Winkel“ (1 Grad) einer Linie setzen.</summary>
    public void WinkelSetzen(int grad)
    {
        if (_projekt is null || _projekt.NurLesen || Auswahl is not { } s || !AussenBearbeitung.MitWinkel(_projekt.AussenStand, s))
        {
            return;
        }
        _projekt.AussenAendern(Texte.Winkel, a => AussenBearbeitung.WinkelSetzen(a, s, grad));
        Gemeldet?.Invoke(Texte.Winkel + " " + grad.ToString(CultureInfo.InvariantCulture) + " Grad");
        Waehlen(s);
    }

    public void Kopieren()
    {
        if (GruppeAktiv)
        {
            GruppeKopieren();
            return;
        }
        if (_projekt is null || _projekt.NurLesen || Auswahl is not { } s)
        {
            return;
        }
        var neu = _projekt.AussenAendern("Kopie", a => AussenBearbeitung.Kopieren(a, s));
        Gemeldet?.Invoke(neu is null ? Texte.KopieNicht : ArtName(s.Art) + " kopiert");
        Waehlen(neu ?? s);
    }

    public void Loeschen()
    {
        if (GruppeAktiv)
        {
            GruppeLoeschen();
            return;
        }
        if (_projekt is null || _projekt.NurLesen || Auswahl is not { } s)
        {
            return;
        }
        if (AussenBearbeitung.LoeschenNicht(s) is { } grund)
        {
            Gemeldet?.Invoke(grund);
            return;
        }
        _projekt.AussenAendern("Löschen", a => AussenBearbeitung.Loeschen(a, s));
        Gemeldet?.Invoke(ArtName(s.Art) + " gelöscht");
        Waehlen(null);
    }
}
