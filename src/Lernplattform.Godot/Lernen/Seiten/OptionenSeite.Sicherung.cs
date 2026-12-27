using System.Globalization;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Hilfe;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;
using Update = Lernplattform.Aktualisierung.Aktualisierung;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Karte "Sicherung" wie MainView.BaueSicherung der App (Abstand 8): Hilfe, [Sicherung erstellen] [Sicherung einspielen],
/// Zustandszeile, "Lernstand übernehmen" mit Grund (rot, wenn der Lernstand nur lesbar ist), [Alte Sicherung pruefen] [Ergebnis kopieren],
/// zwei Hinweise, Zustand und das Ergebnisfeld (nur lesbar, mindestens 160 hoch). Die Ablaeufe sind die von RuecksicherungTeil,
/// EinspielenTeil und UebernahmeTeil der App; sie rufen nur den Kern (Ruecksicherung, Sicherungsinhalt, Uebernahme, Wiederherstellung,
/// SicherungsPruefung), dessen Dateien hier nicht geaendert werden. Dateiwahl ueber <see cref="DateiWahl"/>.
/// </summary>
internal sealed partial class OptionenSeite
{
    private static readonly bool Handy = OperatingSystem.IsAndroid();

    private Label? _sicherungZustand;
    private Label? _pruefZustand;
    private TextEdit? _ergebnis;
    private Button? _erstellen;
    private Button? _einspielen;
    private Button? _uebernehmen;
    private Label? _uebernahmeGrund;
    private bool _sicherungLaeuft;
    private bool _vergleichLaeuft;

    private Control SicherungKarte()
    {
        var panel = AppStil.Stapel(8);
        panel.AddChild(AppStil.Text(SicherungTexte.Hilfe + " " + SicherungTexte.HilfeAlteApp, AppStil.Normal, false, AppStil.F(_p, "text_dim")));
        _sicherungZustand = AppStil.Text("", AppStil.Normal, false, AppStil.F(_p, "text_dim"));
        _sicherungZustand.Visible = false;
        _erstellen = LernTeile.Knopf(RuecksicherungTexte.Knopf, true, _p);
        _erstellen.Pressed += () => _ = SicherungAblaufAsync(_erstellen, ErstellenAsync, RuecksicherungFehlerAsync);
        _einspielen = LernTeile.Knopf(SicherungTexte.KnopfEinspielen, false, _p);
        _einspielen.Pressed += () => _ = SicherungAblaufAsync(_einspielen, EinspielenAsync, EinspielenFehlerAsync);
        var reihe = AppStil.Umbruch();
        reihe.AddChild(_erstellen);
        reihe.AddChild(_einspielen);
        panel.AddChild(MitAbstandOben(MitAbstandUnten(reihe, 8), 4));   // Knopf-Rand unten 8 wie Schrift.Knopf der App
        panel.AddChild(_sicherungZustand);

        // Phase 2, L5: Lernstand uebernehmen (Sicherung, Abgleich-Datei)
        var uebernahme = AppStil.Stapel(4);
        _uebernehmen = LernTeile.Knopf(UebernahmeTexte.Knopf, false, _p);
        _uebernehmen.Pressed += () => _ = SicherungAblaufAsync(_uebernehmen, UebernehmenAsync, UebernahmeFehlerAsync);
        var uReihe = AppStil.Umbruch();
        uReihe.AddChild(_uebernehmen);
        uebernahme.AddChild(MitAbstandUnten(uReihe, 8));
        _uebernahmeGrund = AppStil.Text("", AppStil.Normal, false, AppStil.F(_p, "red"));
        _uebernahmeGrund.Visible = false;
        uebernahme.AddChild(_uebernahmeGrund);
        panel.AddChild(uebernahme);
        panel.VisibilityChanged += UebernahmeGrundZeigen;   // Sammelliste 543: auch beim Zeigen der Seite
        panel.TreeEntered += UebernahmeGrundZeigen;

        var pruefen = EinfacherKnopf("Alte Sicherung pruefen");
        pruefen.Pressed += () => _ = AlteSicherungPruefenAsync();
        var kopieren = EinfacherKnopf("Ergebnis kopieren");
        kopieren.Pressed += () =>
        {
            DisplayServer.ClipboardSet(_ergebnis!.Text);
            _pruefZustand!.Text = "Ergebnis kopiert.";
        };
        var pReihe = AppStil.Umbruch(0, 0);
        pReihe.AddChild(pruefen);
        pReihe.AddChild(kopieren);
        panel.AddChild(pReihe);
        panel.AddChild(AppStil.Text("\"Alte Sicherung pruefen\" liest eine Kopie einer Sicherung (.fisisicherung) nur lesend. Die Datei bleibt auf "
            + "diesem Geraet; im Ergebnis stehen nur Zaehlwerte und Pruefsummen, keine Inhalte, kein Dateiname.", AppStil.Normal, false, AppStil.F(_p, "text")));
        panel.AddChild(AppStil.Text("Linux: Zeigt das Fenster Bildfehler (z. B. ueber eine VNC-Konsole), das Programm mit --software starten (oder "
            + "LERNPLATTFORM_SOFTWARE=1). Haengt das Tippen, mit --ohne-eingabemethode starten (oder LERNPLATTFORM_IME=0).", AppStil.Normal, false,
            AppStil.F(_p, "text")));
        _pruefZustand = AppStil.Text("", AppStil.Normal, false, AppStil.F(_p, "text"));
        panel.AddChild(_pruefZustand);
        _ergebnis = new TextEdit
        {
            Editable = false, WrapMode = TextEdit.LineWrappingMode.Boundary, CustomMinimumSize = new Vector2(0, 160),
            SizeFlagsHorizontal = SizeFlags.ExpandFill, AccessibilityName = VorleseTexte.SicherungErgebnis,
            ScrollFitContentHeight = true,   // waechst mit dem Text wie die TextBox der App (MinHeight 160)
        };
        AppStil.Schrift(_ergebnis, AppStil.Normal, false);
        _ergebnis.AddThemeColorOverride("font_readonly_color", AppStil.F(_p, "text"));
        var flaeche = AppStil.Kasten(AppStil.F(_p, "card"), _p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f), 1, 4, 10, 5);
        _ergebnis.AddThemeStyleboxOverride("normal", flaeche);
        _ergebnis.AddThemeStyleboxOverride("read_only", flaeche);
        _ergebnis.AddThemeStyleboxOverride("focus", flaeche);
        _ergebnis.Text = BerichtText();
        panel.AddChild(_ergebnis);
        return panel;
    }

    /// <summary>Schlichter Knopf wie ein Button der App ohne Stil (Fluent: Flaeche card_alt, Ecken 4, Innenrand 8/5/8/6, Schrift 14).</summary>
    private Button EinfacherKnopf(string text)
    {
        var knopf = new Button { Text = text, FocusMode = FocusModeEnum.All, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        AppStil.Schrift(knopf, AppStil.Normal, false);
        AppStil.SchriftFarbe(knopf, AppStil.F(_p, "text"), AppStil.F(_p, "muted"));
        foreach (var (zustand, faktor) in (ReadOnlySpan<(string, float)>)[("normal", 0f), ("hover", 0.06f), ("pressed", 0.12f), ("disabled", 0f), ("focus", 0f)])
        {
            var flaeche = AppStil.Kasten(AppStil.F(_p, "card_alt").Lerp(AppStil.F(_p, "text"), faktor), new Color(0, 0, 0, 0), 0, 4, 8, 5);
            flaeche.ContentMarginBottom = 6;
            if (zustand == "focus")
            {
                flaeche.DrawCenter = false;
                flaeche.BorderColor = AppStil.F(_p, "text");
                flaeche.SetBorderWidthAll(2);
            }
            knopf.AddThemeStyleboxOverride(zustand, flaeche);
        }
        return knopf;
    }

    private static MarginContainer MitAbstandUnten(Control c, int unten)
    {
        var rand = new MarginContainer();
        rand.AddThemeConstantOverride("margin_bottom", unten);
        rand.AddChild(c);
        return rand;
    }

    private void SicherungZeigen(string text)
    {
        _sicherungZustand!.Text = text;
        _sicherungZustand.Visible = text.Length > 0;
    }

    private void UebernahmeGrundZeigen()
    {
        if (_uebernehmen is null || !IsInstanceValid(_uebernehmen))
        {
            return;
        }
        var grund = Zustand.Lernstand.NurLesenGrund;
        _uebernehmen.Disabled = grund is not null || _sicherungLaeuft;
        _uebernahmeGrund!.Visible = grund is not null;
        _uebernahmeGrund.Text = grund is null ? "" : UebernahmeTexte.NurLesenText(grund);
    }

    private Task Hinweis(string titel, string text) => Dialoge.Zeigen(this, _p, titel, text, [Dialoge.Ok]);

    /// <summary>Ein Ablauf zur Zeit; Knopf gesperrt, solange er laeuft; jeder Fehler endet in einem Hinweis, nie in einem Systemtext.</summary>
    private async Task SicherungAblaufAsync(Button knopf, Func<Task> ablauf, Func<Exception, Task> fehler)
    {
        if (_sicherungLaeuft)
        {
            return;
        }
        _sicherungLaeuft = true;
        knopf.Disabled = true;
        try
        {
            await ablauf();
        }
        catch (Exception e)
        {
            await fehler(e);
        }
        finally
        {
            _sicherungLaeuft = false;
            if (IsInstanceValid(knopf))
            {
                knopf.Disabled = false;
            }
            UebernahmeGrundZeigen();
        }
    }

    private async Task RuecksicherungFehlerAsync(Exception e)
    {
        var art = e is RuecksicherungAusnahme r ? r.Fehler : RuecksicherungFehler.Unbekannt;
        if (e is not RuecksicherungAusnahme)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(e);
        }
        SicherungZeigen("");
        var (titel, text) = RuecksicherungTexte.Fehler(art);
        await Hinweis(titel, text);
    }

    private async Task EinspielenFehlerAsync(Exception e)
    {
        Core.Diagnose.Fehlerprotokoll.Schreiben(e);
        SicherungZeigen("");
        await Hinweis(SicherungTexte.Titel, SicherungTexte.EinspielenGescheitert);
    }

    private async Task UebernahmeFehlerAsync(Exception e)
    {
        Core.Diagnose.Fehlerprotokoll.Schreiben(e);
        await Hinweis(UebernahmeTexte.Titel, UebernahmeTexte.DateiNichtLesbar);
    }

    /// <summary>RuecksicherungTeil.AblaufInnenAsync: Speichern-Dialog, Datei erstellen, PC atomar am Ort, Handy ueber die Arbeitsdatei mit Zuruecklesen.</summary>
    private async Task ErstellenAsync()
    {
        SicherungZeigen("");
        Core.Spiel.Spielschlange.AlleLeeren();   // Weisung P7-17: Spielschritte zuerst fertig schreiben
        if (Vorgaenge.Belegt)
        {
            await Hinweis(RuecksicherungTexte.Knopf, AbgleichTexte.Belegt);
            return;
        }
        Zustand.EingabenSpeichern();
        var vorschlag = Ruecksicherung.DateiName(DateTime.Now);
        var pfad = await DateiWahl.SpeichernAsync(this, RuecksicherungTexte.Knopf, vorschlag,
            ["*" + Ruecksicherung.Endung + ";" + RuecksicherungTexte.DateiTyp]);
        if (pfad is null)
        {
            return;
        }
        if (DateiWahl.Lokal(pfad) && Path.GetExtension(pfad).Length == 0)
        {
            pfad += Ruecksicherung.Endung;   // DefaultExtension der App
        }
        SicherungZeigen(RuecksicherungTexte.Warten);
        var lernstand = Zustand.Lernstand;
        var einstellungen = Zustand.Einstellungen;
        var geraet = AbgleichDienst.Geraet();
        var bytes = await Task.Run(() => Ruecksicherung.Erstellen(lernstand, einstellungen, Update.Anzeige, geraet, DateTime.Now));
        if (DateiWahl.Lokal(pfad))
        {
            await Task.Run(() => Ruecksicherung.Speichern(pfad, bytes));
        }
        else
        {
            var arbeitsdatei = Path.Combine(Ablage.Datenordner(), "ruecksicherung" + Ruecksicherung.Endung);
            var ziel = pfad;
            await Ruecksicherung.SpeichernUeberAsync(arbeitsdatei, bytes, () => Task.FromResult(DateiWahl.Schreibstrom(ziel)));
            // Phase 5 BE1 (Sammelliste 26): die Kopie am gewaehlten Ort zuruecklesen, erst dann "Gespeichert"
            await Ruecksicherung.ZuruecklesenAsync(bytes, () => Task.Run<Stream>(() => new MemoryStream(DateiWahl.Lesen(ziel))));
        }
        SicherungZeigen(RuecksicherungTexte.Erfolg(Uri.UnescapeDataString(Path.GetFileName(pfad))));
        await AusbildungVergleichenAsync();   // W4: Vergleich des Merkers wie nach Abgleich und Uebernahme
    }

    private static IReadOnlyList<string> Dateifilter() =>
        [.. Geraetetexte.UebernahmeDateifilter(!Handy).Select(f => f.Muster + ";" + f.Name)];

    /// <summary>EinspielenTeil.AblaufInnenAsync: Datei waehlen, lesen, Vorschau (Zusammenfuehren, Ersetzen, Abbrechen).</summary>
    private async Task EinspielenAsync()
    {
        Core.Spiel.Spielschlange.AlleLeeren();
        if (Vorgaenge.Belegt)
        {
            await Hinweis(SicherungTexte.Titel, AbgleichTexte.Belegt);
            return;
        }
        var lernstand = Zustand.Lernstand;
        if (lernstand.NurLesenGrund is { } grund)
        {
            await Hinweis(SicherungTexte.Titel, SicherungTexte.NurLesenText(grund));
            return;
        }
        var pfad = await DateiWahl.OeffnenAsync(this, SicherungTexte.KnopfEinspielen, Dateifilter());
        if (pfad is null)
        {
            return;
        }
        Sicherungsinhalt sicherung;
        try
        {
            var roh = await Task.Run(() => DateiWahl.Lesen(pfad));
            sicherung = await Task.Run(() => Sicherungsinhalt.Lesen(roh));
        }
        catch (UebernahmeAusnahme fehler)
        {
            await Hinweis(SicherungTexte.Titel, SicherungTexte.LesenFehler(fehler));
            return;
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException or NotSupportedException or InvalidOperationException)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            await Hinweis(SicherungTexte.Titel, UebernahmeTexte.DateiNichtLesbar);
            return;
        }
        Zustand.EingabenSpeichern();
        switch (await Dialoge.Zeigen(this, _p, SicherungTexte.Titel, VorschauInhalt(sicherung),
                    [SicherungTexte.Zusammenfuehren, SicherungTexte.Ersetzen, SicherungTexte.Abbrechen]))
        {
            case 0:
                await ZusammenfuehrenAsync(lernstand, sicherung);
                break;
            case 1:
                await ErsetzenAsync(lernstand, sicherung);
                break;
        }
    }

    private Control VorschauInhalt(Sicherungsinhalt sicherung)
    {
        var panel = AppStil.Stapel(2);
        foreach (var zeile in sicherung.Zeilen)
        {
            panel.AddChild(AppStil.Text(zeile, AppStil.Normal, false, AppStil.F(_p, "text")));
        }
        panel.AddChild(MitAbstandOben(AppStil.Text(SicherungTexte.VorschauHinweis, AppStil.Normal, false, AppStil.F(_p, "text_dim")), 10));
        return panel;
    }

    private Task MeldungMitDatei(string text) =>
        Dialoge.Zeigen(this, _p, SicherungTexte.Titel, new LernText(text, AppStil.Normal, false, AppStil.F(_p, "text")), [Dialoge.Ok]);

    private async Task ZusammenfuehrenAsync(Lernstand lernstand, Sicherungsinhalt sicherung)
    {
        Core.Spiel.Spielschlange.AlleLeeren();
        if (Vorgaenge.Belegt)
        {
            await Hinweis(SicherungTexte.Titel, AbgleichTexte.Belegt);
            return;
        }
        UebernahmeBericht bericht;
        try
        {
            bericht = await Task.Run(() => UebernehmenGeschuetzt(lernstand, sicherung.Daten));
        }
        catch (UebernahmeAusnahme fehler)
        {
            await Hinweis(SicherungTexte.Titel, SicherungTexte.ZusammenfuehrenFehler(fehler.Fehler, lernstand.NurLesenGrund));
            return;
        }
        DatenNachher();
        await MeldungMitDatei(SicherungTexte.Zusammengefuehrt(bericht,
            bericht.Sicherungsdatei is { } datei ? Geraetetexte.KopieName(Path.GetFileName(datei), !Handy) : null));
        await NurProtokollAsync(AusbildungVergleichenAsync);
    }

    private async Task ErsetzenAsync(Lernstand lernstand, Sicherungsinhalt sicherung)
    {
        if (await Dialoge.Zeigen(this, _p, SicherungTexte.ErsetzenTitel, SicherungTexte.ErsetzenFrage(sicherung), [TrainerTexte.Ja, TrainerTexte.Nein]) != 0
            || await Dialoge.Zeigen(this, _p, SicherungTexte.RueckfrageTitel, SicherungTexte.Rueckfrage, [TrainerTexte.Ja, TrainerTexte.Nein]) != 0)
        {
            return;
        }
        Core.Spiel.Spielschlange.AlleLeeren();
        if (Vorgaenge.Belegt)
        {
            await Hinweis(SicherungTexte.Titel, AbgleichTexte.Belegt);
            return;
        }
        ErsetzenErgebnis? ergebnis = null;
        string? fehlerText = null;
        using (Dialoge.Warten(this, _p, SicherungTexte.WartenErsetzen))
        {
            try
            {
                var einstellungen = Zustand.Einstellungen;
                var geraet = AbgleichDienst.Geraet();
                ergebnis = await Task.Run(() => Wiederherstellung.Ersetzen(lernstand, sicherung, einstellungen, Update.Anzeige, geraet));
            }
            catch (WiederherstellungAusnahme fehler)
            {
                fehlerText = SicherungTexte.ErsetzenFehler(fehler, lernstand.NurLesenGrund);
            }
            if (ergebnis is not null)
            {
                NurProtokoll(Zustand.EinstellungenNeuLesen);
                DatenNachher();
            }
        }
        if (ergebnis is null)
        {
            await Hinweis(SicherungTexte.Titel, fehlerText ?? SicherungTexte.EinspielenGescheitert);
            return;
        }
        await MeldungMitDatei(SicherungTexte.ErsetztMeldung(sicherung, Geraetetexte.KopieName(Path.GetFileName(ergebnis.Kopie), !Handy),
            ergebnis.TageszielUebernommen));
        await NurProtokollAsync(AusbildungVergleichenAsync);
    }

    private static UebernahmeBericht UebernehmenGeschuetzt(Lernstand lernstand, Austausch daten)
    {
        try
        {
            return Uebernahme.Uebernehmen(lernstand, daten);
        }
        catch (Exception fehler) when (fehler is not UebernahmeAusnahme)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            throw new UebernahmeAusnahme(UebernahmeFehler.SchreibenGescheitert);
        }
    }

    /// <summary>UebernahmeTeil.AblaufInnenAsync: Datei waehlen, erkennen, Vorschau, Zusammenfuehren.</summary>
    private async Task UebernehmenAsync()
    {
        Core.Spiel.Spielschlange.AlleLeeren();
        if (Vorgaenge.Belegt)
        {
            await Hinweis(UebernahmeTexte.Titel, AbgleichTexte.Belegt);
            return;
        }
        UebernahmeAblauf.Aufraeumen(Ablage.Datenordner());
        var lernstand = Zustand.Lernstand;
        if (lernstand.NurLesenGrund is not null)
        {
            await Hinweis(UebernahmeTexte.Titel, UebernahmeTexte.NurLesenText(lernstand.NurLesenGrund));
            return;
        }
        var pfad = await DateiWahl.OeffnenAsync(this, UebernahmeTexte.DateiwahlTitel, Dateifilter());
        if (pfad is null)
        {
            return;
        }
        byte[] inhalt;
        try
        {
            inhalt = await Task.Run(() => DateiWahl.Lesen(pfad));
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            await Hinweis(UebernahmeTexte.Titel, UebernahmeTexte.DateiNichtLesbar);
            return;
        }
        Zustand.EingabenSpeichern();
        var quelle = UebernahmeAblauf.Erkennen(inhalt);
        var lokal = DateiWahl.Lokal(pfad) ? pfad : null;
        Austausch daten;
        UebernahmeBericht vorschau;
        try
        {
            daten = await Task.Run(() => UebernahmeAblauf.Lesen(inhalt, lokal));
            vorschau = await Task.Run(() =>
            {
                try
                {
                    return Uebernahme.Vorschau(lernstand, daten);
                }
                catch (Exception fehler) when (fehler is not UebernahmeAusnahme)
                {
                    Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
                    throw new UebernahmeAusnahme(UebernahmeFehler.SchreibenGescheitert);
                }
            });
        }
        catch (UebernahmeAusnahme fehler)
        {
            await Hinweis(UebernahmeTexte.Titel, UebernahmeTexte.Fehler(fehler.Fehler, fehler.Version, lernstand.NurLesenGrund, true, quelle));
            return;
        }
        if (await Dialoge.Zeigen(this, _p, UebernahmeTexte.Titel, UebernahmeVorschau(vorschau, quelle == UebernahmeQuelle.Sicherung ? inhalt : null),
                [UebernahmeTexte.Zusammenfuehren, UebernahmeTexte.Abbrechen]) != 0)
        {
            return;
        }
        try
        {
            var bericht = await Task.Run(() => UebernehmenGeschuetzt(lernstand, daten));
            await Hinweis(UebernahmeTexte.Titel, UebernahmeTexte.Ergebnis(bericht,
                bericht.Sicherungsdatei is { } datei ? Geraetetexte.KopieName(Path.GetFileName(datei), !Handy) : null));
            await AusbildungVergleichenAsync();   // W4: Fachrichtung kann mit der Uebernahme gekommen sein
        }
        catch (UebernahmeAusnahme fehler)
        {
            await Hinweis(UebernahmeTexte.Titel, UebernahmeTexte.Fehler(fehler.Fehler, fehler.Version, lernstand.NurLesenGrund, false, quelle));
        }
    }

    private Control UebernahmeVorschau(UebernahmeBericht vorschau, byte[]? sicherung)
    {
        var panel = AppStil.Stapel(6);
        panel.AddChild(AppStil.Text(UebernahmeTexte.Vorschau, AppStil.Mittel, true, AppStil.F(_p, "text")));
        panel.AddChild(AppStil.Text(UebernahmeTexte.QuelleZeile(vorschau.Quelle), AppStil.Normal, true, AppStil.F(_p, "text")));
        if (sicherung is not null)
        {
            foreach (var zeile in UebernahmeAblauf.SicherungsZeilen(sicherung))
            {
                panel.AddChild(AppStil.Text(zeile, AppStil.Normal, false, AppStil.F(_p, "text_dim")));
            }
        }
        var zahlen = AppStil.Stapel(2);
        foreach (var zeile in UebernahmeTexte.Zahlzeilen(vorschau))
        {
            zahlen.AddChild(AppStil.Text(zeile, AppStil.Normal, false, AppStil.F(_p, "text")));
        }
        var rand = new MarginContainer();
        rand.AddThemeConstantOverride("margin_top", 6);
        rand.AddThemeConstantOverride("margin_bottom", 6);
        rand.AddChild(zahlen);
        panel.AddChild(rand);
        foreach (var satz in new[] { UebernahmeTexte.HinweisDoppelt, UebernahmeTexte.HinweisNichts, UebernahmeTexte.HinweisKopie })
        {
            panel.AddChild(AppStil.Text(satz, AppStil.Normal, false, AppStil.F(_p, "text_dim")));
        }
        return panel;
    }

    /// <summary>
    /// "Alte Sicherung pruefen" (Spike C, Auflage A3): Datei nur in den Speicher lesen, ausgegeben wird nur, was SicherungsPruefung
    /// liefert; kein Dateiname, kein Pfad, kein Fehlertext.
    /// </summary>
    private async Task AlteSicherungPruefenAsync()
    {
        var pfad = await DateiWahl.OeffnenAsync(this, "Kopie der alten Sicherung (.fisisicherung) waehlen", []);
        if (pfad is null)
        {
            return;
        }
        IReadOnlyList<string> zeilen;
        try
        {
            var roh = await Task.Run(() => DateiWahl.Lesen(pfad));
            zeilen = SicherungsPruefung.Pruefe(roh);
        }
        catch (Exception)
        {
            zeilen = ["FEHLER C0 (Datei nicht lesbar)"];
        }
        Messwerte.Notiere("ALTE SICHERUNG (nur Zaehlwerte):");
        foreach (var z in zeilen)
        {
            Messwerte.Notiere("  " + z);
        }
        _pruefZustand!.Text = "Alte Sicherung geprueft. Jetzt \"Ergebnis kopieren\".";
        _ergebnis!.Text = BerichtText();
    }

    /// <summary>Bericht wie MainView.BerichtText der App (Kopf, System, Anzeige, Zeitpunkt, Speicher, notierte Zeilen, Version, Updater, Probe).</summary>
    private string BerichtText()
    {
        string probe;
        try
        {
            probe = Ablage.UpdateProbe(Update.PaketVersion);
        }
        catch (Exception fehler)
        {
            probe = "nicht lesbar (" + fehler.GetType().Name + ")";
        }
        var inv = CultureInfo.InvariantCulture;
        var sb = new System.Text.StringBuilder();
        using var prozess = System.Diagnostics.Process.GetCurrentProcess();
        prozess.Refresh();
        sb.AppendLine("ERGEBNIS (Phase 0) - bitte komplett kopieren und senden");
        sb.AppendLine("Programm: A " + typeof(OptionenSeite).Assembly.GetName().Version?.ToString(3));
        sb.AppendLine("System: " + System.Runtime.InteropServices.RuntimeInformation.OSDescription + " / "
            + System.Runtime.InteropServices.RuntimeInformation.OSArchitecture + " / .NET " + System.Environment.Version + " / Kerne " + System.Environment.ProcessorCount);
        var fenster = DisplayServer.WindowGetSize();
        var skala = DisplayServer.ScreenGetScale();
        sb.AppendLine(string.Create(inv, $"Anzeige: {fenster.X / skala:F0}x{fenster.Y / skala:F0} Punkte, Skalierung {skala:F2}"));
        sb.AppendLine(string.Create(inv, $"Zeitpunkt (UTC): {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}"));
        var spitze = prozess.PeakWorkingSet64 > 0 ? string.Create(inv, $"{prozess.PeakWorkingSet64 / 1048576.0:F0} MB") : "nicht lesbar";
        sb.AppendLine(string.Create(inv,
            $"Arbeitsspeicher: {prozess.WorkingSet64 / 1048576.0:F0} MB (Hoechstwert {spitze}), verwalteter Speicher {GC.GetTotalMemory(false) / 1048576.0:F0} MB"));
        foreach (var z in Messwerte.Zeilen)
        {
            sb.AppendLine(z);
        }
        sb.AppendLine("Grenze: 400 ms (Abbruch ab 1000 ms)");
        return sb + "Version: " + Update.Anzeige + " (Paketversion " + Update.PaketVersion + ")" + System.Environment.NewLine
            + "Updater: " + (Update.Zustand?.Invoke() ?? "keiner (Android: Update ueber neue APK)") + System.Environment.NewLine
            + "Datenordner-Probe: " + probe + System.Environment.NewLine;
    }

    /// <summary>
    /// Nach Einspielen oder Zusammenfuehren (NachAbgleich der App fuer die Optionen): Werte dieser Seite neu lesen, Abgleich danach.
    /// Andere Seiten lesen ihre Werte beim naechsten Zeigen neu.
    /// </summary>
    private void DatenNachher()
    {
        NurProtokoll(() =>
        {
            _ = ZaehlteilAsync();
            if (_fachrichtung.Count > 0)
            {
                Zuruecksetzen(_fachrichtung, Core.Pruefung.Ausbildung.Aktuell(Zustand.Schreiber));
            }
            RahmenplanNeu();
            _tageszielNeu?.Invoke();
        });
        NurProtokoll(AbgleichDienst.NachDemLernen);
    }

    /// <summary>
    /// AusbildungTeil.VergleichenAsync der App: Fachrichtung von anderswo (Ruecksicherung, Einspielen, Uebernahme): weicht der Merker ab,
    /// wird er gesetzt und einmal der Warnhinweis gezeigt, wenn noetig. Laesst sich der Merker nicht speichern, kommt kein Hinweis.
    /// </summary>
    private async Task AusbildungVergleichenAsync()
    {
        if (_vergleichLaeuft || Zustand.Einstellungen.NurAnzeige)
        {
            return;
        }
        _vergleichLaeuft = true;
        try
        {
            var gespeichert = await Task.Run(() => Core.Pruefung.Ausbildung.Gespeichert(Zustand.Schreiber));
            if (gespeichert is null || !AusbildungFrage.VonAnderswo(gespeichert, Zustand.Werte)
                || !Zustand.Aendere(w => AusbildungFrage.Merken(w, gespeichert)))
            {
                return;
            }
            if (AusbildungFrage.WarnungNoetig(gespeichert, Zustand.Werte))
            {
                var antwort = await Dialoge.Zeigen(this, _p, RundgangTexte.WarnungTitel,
                    new LernText(AusbildungFrage.WarnungText(gespeichert), AppStil.Normal, false, AppStil.F(_p, "text")), [RundgangTexte.Ja, RundgangTexte.Nein]);
                if (AusbildungFrage.WarnungAntwort(antwort, gespeichert) is { } aenderung && !Zustand.Aendere(aenderung))
                {
                    await Dialoge.Zeigen(this, _p, Optionen.SpeichernFehlgeschlagenTitel, Optionen.SpeichernFehlgeschlagen, [Dialoge.Ok]);
                }
            }
            RahmenplanNeu();
        }
        finally
        {
            _vergleichLaeuft = false;
        }
    }

    private static void NurProtokoll(Action schritt)
    {
        try
        {
            schritt();
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
    }

    private static async Task NurProtokollAsync(Func<Task> schritt)
    {
        try
        {
            await schritt();
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
    }
}
