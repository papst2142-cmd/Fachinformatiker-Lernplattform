using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.TafelModell;
using M = Lernplattform.GodotTeil.TafelModell;

using KastenFeld = Lernplattform.GodotSpiel.Kasten;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2 Teil P2-C (Weisung GP-59 Antworten 4b und 1b): die Tafel des alten Spiels im Godot-Teil. Die Seiten selbst stehen ohne
/// Godot in <c>Logik/Tafel*.cs</c> (Zeile fuer Zeile die der App); hier liegt die Tafel als eigene Ebene ueber der Stadt: Kopf mit
/// Krumen, Geld und „Zurück“ fest oben, darunter der Bildlauf mit der Spalte (hoechstens 720 Punkte breit, Abstand 14). Ohne
/// gewaehlten Platz die Platzwahl, ohne Figur die Figur-Anlage (wie das alte Spiel); danach ist die Tafel zu und die Stadt frei.
/// Nach jeder Bedienung baut sich die Tafel aus dem Modell neu (wie render() der App).
/// </summary>
public partial class Haupt
{
    // ---------- Haken fuer den Zusatz-Teil P2-C2 (Kopfzeile oben, Ort-Handlungen, Spiel-Handy; Uebergabe_GP_P2-C2.md) ----------

    /// <summary>Sobald ein Kern offen und spielbar ist (mit Figur; nach Figur-Anlage oder Platzwechsel erneut mit dem neuen Kern).</summary>
    partial void HudGeoeffnet(SpielAnbindung kern);

    /// <summary>Je Bild nach der Tafel.</summary>
    partial void HudTakt(double dt);

    /// <summary>Nach der Tafel, vor Karte und Welt.</summary>
    partial void HudEingabe(InputEvent e, ref bool verbraucht);

    // ---------- Tafel ----------

    private Tafel? _spielTafel;
    private TafelSitzung? _tafelSitzung;
    private CanvasLayer? _tafelEbeneSpiel;
    private Godot.Control? _tafelWurzel;
    private ScrollContainer? _tafelRolle;
    private VBoxContainer? _tafelSpalte;
    private Godot.Label? _tafelKrumen;
    private HBoxContainer? _tafelRechts;
    private int _tafelGezeichnet = -1;
    private bool _tafelNeuZeichnen;

    /// <summary>Liegt die Tafel ueber der Stadt (dann geht keine Eingabe an Stadt, Karte oder Welt)?</summary>
    private bool TafelOffen => _spielTafel?.Offen == true && !BilderprobeOhneTafel;

    /// <summary>Eine Handlung des Orts ausfuehren (wie <c>SpielTafel.AktionAusfuehren</c> der App).</summary>
    private void TafelAktion(string aktion) => _spielTafel?.AktionAusfuehren(aktion);

    /// <summary>Die Uebersicht oeffnen (Spiel-Handy, Taste).</summary>
    private void TafelUebersichtOeffnen() => _spielTafel?.UebersichtOeffnen();

    /// <summary>Kern offen (Haken aus Haupt.Spiel.cs): Tafel ueber diesem Kern anlegen (auch ohne Figur: Figur-Anlage).</summary>
    partial void SpielKernGeoeffnet(SpielAnbindung kern)
    {
        if (kern.NurAnsehen is { } grund && grund != SpielAnbindung.GrundOhneFigur)
        {
            return;   // andere Fachrichtung, Paket-Stadt: folgt mit Teil P2-A (nur ansehen)
        }
        var daten = _spielDaten ??= SpielGrundlage.Laden(Quelle.Lesen);
        var gewaehlt = _tafelSitzung?.PlatzGewaehlt ?? !PlatzwahlBeimStart;
        _tafelSitzung = new TafelSitzung(kern, daten, Datenordner()) { PlatzGewaehlt = gewaehlt };
        _tafelSitzung.OptionenAnwenden();
        _tafelSitzung.NeuOeffnen += () =>
        {
            // bis der neue Kern offen ist, ist nichts zu bedienen (nie zwei Schreiber, keine alte Seite)
            _kernNeuOeffnen = true;
            if (_tafelEbeneSpiel is not null)
            {
                _tafelEbeneSpiel.Visible = false;
            }
        };
        _spielTafel = new Tafel(_tafelSitzung, TafelVerlassen, LernWege());
        _spielTafel.Gezeichnet += () => _tafelNeuZeichnen = true;
        // Patch 2a (GU-45ax): Tafel „Controller“ speichert ueber den Wunsch an die App
        _spielTafel.ControllerSpeichern = ControllerSpeichern;
        if (kern.Spiel is { } spiel)
        {
            // A 1.67.0 (GU-45b Punkt 1): Knoepfe des Fahrplans (Zug, Paket laden, suchen) zuerst, alles andere wie bisher die Tafel
            var tafel = _spielTafel;
            spiel.Aktion += a =>
            {
                if (!ZugAktion(a))
                {
                    tafel.AktionAusfuehren(a);
                }
            };
            ZugreiseAnhaengen(spiel);
        }
        Dialog.Anzeige = DialogZeigen;
        M.Kurzhinweis.Gezeigt -= KurzhinweisZeigen;
        M.Kurzhinweis.Gezeigt += KurzhinweisZeigen;
        TafelEbeneBauen();
        _spielTafel.Gezeigt();
        FigurAnlageGeoeffnet(kern);
        if (kern.Spiel is not null)
        {
            HudGeoeffnet(kern);
            // A 1.67.10 (GU-45bv Punkt 9): das Spiel-Handy fuer diesen Spielstand einmal bauen (beim Start hinter dem Startbild)
            HudHandyVorbauen();
            // A 1.62.0 (P12-861): alter Spielstand ohne Koerper der 3D-Figur: einmal "Mann oder Frau?" (nicht in Fotos und Bilderprobe)
            if (!Arg("--foto") && !Arg("--bilderprobe"))
            {
                _ = _spielTafel.KoerperFragen();
            }
        }
    }

    private SpielGrundlage.Daten? _spielDaten;
    private bool _kernNeuOeffnen;

    /// <summary>Ohne Wahl in diesem Lauf zuerst die Platzwahl (app.slot_chosen wie das alte Spiel); --ohne-platzwahl fuer Fotos.</summary>
    private bool PlatzwahlBeimStart => !Arg("--ohne-platzwahl");

    /// <summary>Verlassen aus der Grundansicht (Platzwahl/Figur-Anlage ohne Seite): wie „Zurück“ des Godot-Teils.</summary>
    private void TafelVerlassen()
    {
        CallDeferred(nameof(TafelZurueckZurApp));
    }

    private void TafelZurueckZurApp() => Zurueck();

    private string? Datenordner() =>
        AustauschOrdner() is { } ordner ? Path.GetDirectoryName(Path.GetFullPath(ordner).TrimEnd(Path.DirectorySeparatorChar)) : null;

    /// <summary>Je Bild (Haken): neu oeffnen nach Figur/Platz, Tafel neu zeichnen, wenn sich das Modell geaendert hat.</summary>
    partial void SpielBildTakt(double dt)
    {
        ZugreiseTakt();
        if (_kernNeuOeffnen)
        {
            _kernNeuOeffnen = false;
            using (Zeitbuch.Abschnitt("Logik/Haken/Bildtakt/Kern neu oeffnen"))
            {
                SpielKernNeuOeffnen();
            }
        }
        if (_spielTafel is { } t && (_tafelNeuZeichnen || t.Fassung != _tafelGezeichnet))
        {
            _tafelNeuZeichnen = false;
            using (Zeitbuch.Abschnitt("Logik/Haken/Bildtakt/Tafel zeichnen"))
            {
                TafelNeuZeichnen();
            }
        }
        KurzhinweisTakt(dt);
        TafelSchrittTakt(dt);
        _spielTafel?.ControllerTakt(Time.GetTicksMsec() / 1000.0);
        // Umstieg Godot (L11): Start-Test des Godot-Spiels (nur mit --startmessung, Haupt.StartMessung.cs)
        StartmessungTakt();
        KnopfZeitTakt();
        using (Zeitbuch.Abschnitt("Logik/Haken/Bildtakt/Hud"))
        {
            HudTakt(dt);
        }
    }

    /// <summary>Eingabe (Haken): ist die Tafel offen, nimmt sie alles (Escape = Zurück); sonst P2-C2.</summary>
    partial void EingabeVorherTafel(InputEvent e, ref bool verbraucht)
    {
        if (TafelOffen)
        {
            if (e is InputEventKey { Pressed: true, Keycode: Key.Escape })
            {
                _spielTafel!.Zurueck();
            }
            verbraucht = true;
            return;
        }
        HudEingabe(e, ref verbraucht);
    }

    /// <summary>
    /// Zurueck-Taste des Handys (NotificationWMGoBackRequest): ist die Tafel offen, geht sie eine Seite zurueck wie Escape, und
    /// die Taste ist verbraucht (true). Sonst false: dann gilt die Taste wie bisher (zurueck in die App). Aufruf durch GP-P2 in
    /// Haupt.Austausch vor dem Ende (Wunsch in Meldung GP-50).
    /// </summary>
    internal bool TafelZurueckTaste()
    {
        if (!TafelOffen)
        {
            return false;
        }
        _spielTafel!.Zurueck();
        return true;
    }

    // ---------- Ebene ----------

    private void TafelEbeneBauen()
    {
        if (_tafelEbeneSpiel is not null)
        {
            return;
        }
        _tafelEbeneSpiel = new CanvasLayer { Layer = 6, Visible = false };
        AddChild(_tafelEbeneSpiel);
        _tafelWurzel = new Godot.Control { MouseFilter = Godot.Control.MouseFilterEnum.Stop };
        _tafelWurzel.SetAnchorsPreset(Godot.Control.LayoutPreset.FullRect);
        _tafelEbeneSpiel.AddChild(_tafelWurzel);
        var hinten = new ColorRect { MouseFilter = Godot.Control.MouseFilterEnum.Ignore };
        hinten.SetAnchorsPreset(Godot.Control.LayoutPreset.FullRect);
        hinten.Name = "Hinten";
        _tafelWurzel.AddChild(hinten);
        var raster = new VBoxContainer();
        raster.SetAnchorsPreset(Godot.Control.LayoutPreset.FullRect);
        raster.AddThemeConstantOverride("separation", 0);
        _tafelWurzel.AddChild(raster);
        // Kopf fest ueber dem Bildlauf (Welle A 0.81.0): Rand 16/12/16, Abstand 4 + 14 zum Inhalt
        var kopfRand = Mitte(new MarginContainer(), 12, 4);
        raster.AddChild(kopfRand);
        _tafelKrumen = new Godot.Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Godot.Control.SizeFlags.ExpandFill };
        _tafelRechts = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        kopfRand.AddChild(new KopfZeileGodot(_tafelKrumen, _tafelRechts, 10, () => TafelMassstab));
        _tafelRolle = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = Godot.Control.SizeFlags.ExpandFill,
            // Patch 2a (SL 631): das mit dem Controller gewaehlte Feld rollt ins Bild
            FollowFocus = true,
        };
        LeisteStil(_tafelRolle);
        _tafelRolle.GetVScrollBar().VisibilityChanged += () => { if (_spaltenRand is { } r) { MitteSetzen(r); } };
        raster.AddChild(_tafelRolle);
        var spaltenRand = Mitte(new MarginContainer(), 14, 24);
        _spaltenRand = spaltenRand;
        spaltenRand.SizeFlagsHorizontal = Godot.Control.SizeFlags.ExpandFill;
        _tafelRolle.AddChild(spaltenRand);
        _tafelSpalte = new VBoxContainer();
        spaltenRand.AddChild(_tafelSpalte);
    }

    /// <summary>Rand links/rechts so, dass die Spalte hoechstens <see cref="Tafel.Breite"/> breit und mittig ist.</summary>
    private MarginContainer? _spaltenRand;

    private MarginContainer Mitte(MarginContainer rand, float oben, float unten)
    {
        rand.AddThemeConstantOverride("margin_top", (int)MathF.Round(oben * TafelMassstab));
        rand.AddThemeConstantOverride("margin_bottom", (int)MathF.Round(unten * TafelMassstab));
        rand.Resized += () => MitteSetzen(rand);
        rand.Ready += () => MitteSetzen(rand);
        return rand;
    }

    private void MitteSetzen(MarginContainer rand)
    {
        var s = TafelMassstab;
        var breite = GetViewport().GetVisibleRect().Size.X;
        var seite = Math.Max(16 * s, (breite - (float)(Tafel.Breite * s)) / 2);
        var wert = (int)MathF.Round(seite);
        // GP-61 Fund C4: die Scrollleiste der App liegt ueber dem Inhalt, Godot zieht ihre Breite vom Inhalt ab; darum rechts
        // um ihre Breite weniger Rand, damit die Spalte gleich breit bleibt wie in der App (gleiche Umbrueche)
        var leiste = rand.GetParent() is ScrollContainer rolle && rolle.GetVScrollBar() is { Visible: true } vb ? vb.Size.X : 0;
        var rechts = (int)MathF.Round(Math.Max(0, seite - leiste));
        if (rand.GetThemeConstant("margin_left") != wert || rand.GetThemeConstant("margin_right") != rechts)
        {
            rand.AddThemeConstantOverride("margin_left", wert);
            rand.AddThemeConstantOverride("margin_right", rechts);
        }
    }

    /// <summary>Punkte der App -> Bildpunkte: PC nach DPI (96 = 1), Android nach Dichte (160 = 1); --tafel-massstab fuer Fotos.</summary>
    private float TafelMassstab => _tafelMassstab ??= TafelMassstabRechnen();

    private float? _tafelMassstab;

    private float TafelMassstabRechnen()
    {
        var args = OS.GetCmdlineUserArgs();
        var i = Array.IndexOf(args, "--tafel-massstab");
        if (i >= 0 && i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var fest))
        {
            return fest;
        }
        var dpi = DisplayServer.ScreenGetDpi();
        return OS.GetName() == "Android" ? Math.Max(1f, dpi / 160f) : Math.Max(1f, DisplayServer.ScreenGetScale());
    }

    private void TafelNeuZeichnen()
    {
        var t = _spielTafel!;
        _tafelGezeichnet = t.Fassung;
        _tafelEbeneSpiel!.Visible = t.Offen;
        if (!t.Offen)
        {
            return;
        }
        ((ColorRect)_tafelWurzel!.GetNode("Hinten")).Color = TafelFarbe("bg");
        // Patch 2a (SL 631): sichtbare Wahl (Controller/Tastatur) merken und nach dem Neubau an dieselbe Stelle setzen
        KastenFeld.WahlFarbe = TafelFarbe("accent");
        var wahl = TafelWahlStelle();
        var s = TafelMassstab;
        SchriftSetzen(_tafelKrumen!, 11, "muted", true);
        _tafelKrumen!.Text = t.KrumenText;
        foreach (var kind in _tafelRechts!.GetChildren())
        {
            kind.QueueFree();
        }
        _tafelRechts.AddThemeConstantOverride("separation", (int)MathF.Round(12 * s));
        if (t.Geld is { } geld)
        {
            var g = new VBoxContainer();
            g.AddThemeConstantOverride("separation", 0);
            var titel = new Godot.Label { Text = Tafel.GeldTitel };
            SchriftSetzen(titel, 11, "muted", true);
            var wert = new Godot.Label { Text = geld.Text };
            SchriftSetzen(wert, 14, geld.Farbe, true);
            g.AddChild(titel);
            g.AddChild(wert);
            _tafelRechts.AddChild(g);
        }
        _tafelRechts.AddChild(TafelZeichnen(Bau.Knopf(Core.Texte.KartenTexte.Zurueck, () => t.Zurueck(), "ghost", 38)));
        var stelle = _tafelRolle!.ScrollVertical;
        foreach (var kind in _tafelSpalte!.GetChildren())
        {
            _tafelSpalte.RemoveChild(kind);
            kind.QueueFree();
        }
        _tafelSpalte.AddThemeConstantOverride("separation", (int)MathF.Round(14 * s));
        foreach (var teil in t.Teile)
        {
            if (TafelZeichnen(teil) is { } c)
            {
                _tafelSpalte.AddChild(c);
            }
        }
        if (t.NachOben)
        {
            t.NachOben = false;
            stelle = 0;
        }
        // nach dem Anordnen die Stelle im Bildlauf wieder setzen (gleiche Seite, neuer Stand)
        Callable.From(() => _tafelRolle.ScrollVertical = stelle).CallDeferred();
        if (wahl.Stelle >= 0)
        {
            Callable.From(() => TafelWahlSetzen(wahl)).CallDeferred();
        }
    }

    /// <summary>Waehlbare Felder unter <paramref name="wurzel"/> in Reihenfolge (ohne Felder, die gerade verschwinden).</summary>
    private static List<KastenFeld> TafelWaehlbar(Godot.Node? wurzel) =>
        wurzel is null ? [] : [.. Nachfahren(wurzel).OfType<KastenFeld>().Where(k => k.Klick is not null && !k.IsQueuedForDeletion())];

    /// <summary>Waehlbare Felder im Kopf (fest oben, z. B. „Zurück“): alle der Tafel ausser denen im Bildlauf.</summary>
    private List<KastenFeld> TafelWaehlbarKopf()
    {
        var spalte = TafelWaehlbar(_tafelRolle).ToHashSet();
        return [.. TafelWaehlbar(_tafelWurzel).Where(k => !spalte.Contains(k))];
    }

    /// <summary>
    /// Stelle der sichtbaren Wahl (Controller/Tastatur): getrennt nach Kopf und Bildlauf gezaehlt, weil beim Neuzeichnen Kopf und
    /// Spalte neu entstehen und eine gemeinsame Zaehlung sich dabei verschiebt (Fund GU-85-Bilder: Wahl sprang auf „Zurück“).
    /// </summary>
    private (bool Kopf, int Stelle) TafelWahlStelle()
    {
        var spalte = TafelWaehlbar(_tafelRolle).FindIndex(k => k.HasFocus(true));
        return spalte >= 0 ? (false, spalte) : (true, TafelWaehlbarKopf().FindIndex(k => k.HasFocus(true)));
    }

    private void TafelWahlSetzen((bool Kopf, int Stelle) wahl)
    {
        var alle = wahl.Kopf ? TafelWaehlbarKopf() : TafelWaehlbar(_tafelRolle);
        if (alle.Count > 0 && _tafelRolle is { } rolle)
        {
            // Bildlauf bleibt, wo er war (eben neu gesetzt): Folgen erst nach dem Setzen wieder an, sonst rechnet die Rolle mit der
            // noch nicht angeordneten neuen Spalte und springt ans Ende (Fund GU-85-Bilder)
            rolle.FollowFocus = false;
            alle[Math.Min(wahl.Stelle, alle.Count - 1)].GrabFocus();
            Callable.From(() => rolle.FollowFocus = true).CallDeferred();
        }
    }

    /// <summary>Nach einer Bedienung (Klick in der Tafel): Modell neu lesen und zeichnen (wie render()).</summary>
    private void TafelBedient() => _tafelNeuZeichnen = true;

    // ---------- Kurzhinweis (app.toast) ----------

    private PanelContainer? _hinweisKasten;
    private double _hinweisRest;

    private void KurzhinweisZeigen(string text, string farbe)
    {
        if (_tafelWurzel is null)
        {
            return;
        }
        _hinweisKasten?.QueueFree();
        // wie Kurzhinweis.Zeigen der App: Pinsel.card_hi, Rand in der Farbe, Schrift "Klein" (12) fett,
        // Innen 18x10, Ecken 18, unten 24 Abstand, mittig, hoechstens 560 breit, 4 s
        var s = TafelMassstab;
        var l = new Godot.Label { Text = text.Replace("_", "_\u200B", StringComparison.Ordinal), AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = Godot.HorizontalAlignment.Center };
        SchriftSetzen(l, 12, "text", true);
        var stil = new StyleBoxFlat { BgColor = TafelFarbe(Bau.Hex("card_hi")), BorderColor = TafelFarbe(Bau.Hex(farbe)) };
        stil.SetBorderWidthAll((int)MathF.Ceiling(1 * s));
        stil.SetCornerRadiusAll((int)MathF.Round(18 * s));
        stil.ContentMarginLeft = stil.ContentMarginRight = 18 * s;
        stil.ContentMarginTop = stil.ContentMarginBottom = 10 * s;
        _hinweisKasten = new PanelContainer { MouseFilter = Godot.Control.MouseFilterEnum.Stop };
        _hinweisKasten.AddThemeStyleboxOverride("panel", stil);
        _hinweisKasten.AddChild(l);
        _hinweisKasten.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true })
            {
                _hinweisRest = 0;
            }
        };
        var ebene = _tafelEbeneSpiel!;
        if (!ebene.Visible)
        {
            // Tafel zu: der Hinweis liegt trotzdem ueber der Stadt (eigene Ebene)
            ebene = _hinweisEbene ??= NeueHinweisEbene();
        }
        ebene.AddChild(_hinweisKasten);
        var bild = GetViewport().GetVisibleRect().Size;
        var hoechstens = Math.Min(bild.X - (32 * s), 560 * s);
        var innen = 36 * s;
        // natuerliche Breite des Textes (eine Zeile), hoechstens die Grenze; dann umbrechen
        var schrift = l.GetThemeFont("font");
        var groesse = l.GetThemeFontSize("font_size");
        var textBreite = schrift.GetStringSize(l.Text, Godot.HorizontalAlignment.Left, -1, groesse).X;
        var breite = Math.Min(hoechstens, textBreite + innen + 2);
        // Hoehe selbst rechnen: ein Label mit Umbruch kennt vor dem ersten Layout seine Breite nicht
        var textHoehe = schrift.GetMultilineStringSize(l.Text, Godot.HorizontalAlignment.Center, breite - innen, groesse).Y;
        if (textBreite + innen + 2 <= hoechstens)
        {
            l.AutowrapMode = TextServer.AutowrapMode.Off;
        }
        l.CustomMinimumSize = new Vector2(breite - innen, textHoehe);
        var groesseKasten = new Vector2(breite, textHoehe + (20 * s));
        _hinweisKasten.Size = groesseKasten;
        _hinweisKasten.Position = new Vector2((bild.X - breite) / 2, bild.Y - (24 * s) - groesseKasten.Y);
        _hinweisRest = 4.0;
        // wie Kurzhinweis.Zeigen der App (Phase 11 W2): der Bildschirmleser liest den Hinweis (Umstieg Godot GU-02, L5)
        HudVorlesen(text);
    }

    private CanvasLayer? _hinweisEbene;

    private CanvasLayer NeueHinweisEbene()
    {
        var e = new CanvasLayer { Layer = 7 };
        AddChild(e);
        return e;
    }

    private void KurzhinweisTakt(double dt)
    {
        if (_hinweisKasten is null)
        {
            return;
        }
        _hinweisRest -= dt;
        if (_hinweisRest <= 0)
        {
            _hinweisKasten.QueueFree();
            _hinweisKasten = null;
        }
    }
}
