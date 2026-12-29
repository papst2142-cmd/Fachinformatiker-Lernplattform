using Godot;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Texte;
using Lernplattform.GodotTeil;
using Lernplattform.Programm;
using Update = Lernplattform.Aktualisierung.Aktualisierung;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W34): Karte "Diagnose und Werkzeuge" wie <c>DiagnoseTeil</c> der App (Abstand 10, je Abschnitt Kopf in Grossschrift):
/// Problem melden (Hilfe, Bericht nur lesbar in Festbreite, hoechstens 320 hoch, [Bericht kopieren] [Bericht speichern] [Ordner öffnen]
/// (nur PC) [Bericht senden] (befristet bis 1.0), Hinweis), Leistungsmessung (Hilfe, Schalter, Zustand, [Messdatei zeigen] [Messdatei
/// löschen], Verweis auf die Karte "Grafik") und Hänger-Diagnose (nur PC: Hilfe, Zustand, unter Linux/Mac Signal-Befehl mit Kopieren).
/// Der Bericht wird nur nach einer Aenderung der Dateien neu gebaut, im Hintergrund. Alles Rechnen im Kern (Problembericht,
/// BerichtVersand, Leistungsmessung, Haenger); hier nur die Oberflaeche mit Godot-Bausteinen (TextEdit, DateiWahl, Zwischenablage,
/// OS.ShellShowInFileManager).
/// </summary>
internal sealed partial class OptionenSeite
{
    private TextEdit? _bericht;
    private Schalter? _messSchalter;
    private Label? _messZustand;
    private Label? _haengerZustand;
    private string? _berichtSchluessel;
    private bool _berichtBaut;
    private bool _messSetzen;
    private static bool _berichtTeileGesetzt;

    /// <summary>Laufendes bzw. letztes Eintragen des Berichts (Proben warten darauf).</summary>
    public Task BerichtFertig { get; private set; } = Task.CompletedTask;

    /// <summary>Knopf "Bericht senden" (Proben).</summary>
    public Button? SendenKnopf { get; private set; }

    /// <summary>Verweis auf die Karte "Grafik" (Proben).</summary>
    public Control? AnzeigeVerweis { get; private set; }

    private static void BerichtTeileSetzen()
    {
        if (_berichtTeileGesetzt)
        {
            return;
        }
        _berichtTeileGesetzt = true;
        // Abweichung zur App: die Ton-Zeile nennt das Ausgabegeraet von Godot (die App nannte die Oeffnungszeit ihres eigenen Geraets)
        Problembericht.TonZeile = () => _tonZeile;
        Problembericht.HardwareZeilen = HardwareDienst.Zeilen;
        Problembericht.GodotZeilen = () =>
        {
            var daten = Core.Daten.Ablage.Datenordner();
            return GodotBerichtTeil.Zeilen(Austausch.Ordner(daten), GodotBerichtTeil.GrafikwegZeile(daten));
        };
    }

    private static string _tonZeile = "Ton: Spiel noch nicht geöffnet";

    /// <summary>Im Oberflaechen-Faden: was der Bericht im Hintergrund liest (Bildschirm, Tonausgabe).</summary>
    private static void BerichtWerteMerken()
    {
        HardwareDienst.BildschirmMerken();
        try
        {
            _tonZeile = "Ton: Godot-Ausgabe " + AudioServer.OutputDevice + ", "
                + ((int)AudioServer.GetMixRate()).ToString(System.Globalization.CultureInfo.InvariantCulture) + " Hz";
        }
        catch (Exception)
        {
        }
    }

    private Control DiagnoseKarte(OptionenBereich bereich)
    {
        BerichtTeileSetzen();
        var panel = AppStil.Stapel(10);
        _bericht = new TextEdit
        {
            Editable = false, WrapMode = TextEdit.LineWrappingMode.Boundary, CustomMinimumSize = new Vector2(0, AppStil.M(320) + 2),   // Bildlauf hoechstens 320 plus Rand 1 wie BerichtAnzeige
            SizeFlagsHorizontal = SizeFlags.ExpandFill, AccessibilityName = DiagnoseTexte.Titel,
        };
        _bericht.AddThemeFontOverride("font", RechnerTeile.Festbreite);
        _bericht.AddThemeFontSizeOverride("font_size", AppStil.G(AppStil.Normal));
        _bericht.AddThemeConstantOverride("line_spacing", -1);   // Zeilenabstand 19 bei 14 wie SelectableTextBlock der App
        _bericht.AddThemeColorOverride("font_readonly_color", AppStil.F(_p, "text"));
        var flaeche = AppStil.Kasten(AppStil.F(_p, "card"), _p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f), 1, 4, 10, 6);
        _bericht.AddThemeStyleboxOverride("normal", flaeche);
        _bericht.AddThemeStyleboxOverride("read_only", flaeche);
        _bericht.AddThemeStyleboxOverride("focus", flaeche);
        _messZustand = AppStil.Text("", AppStil.Klein, false, AppStil.F(_p, "muted"));
        var erster = true;
        foreach (var abschnitt in Geraetetexte.OptionenAbschnitte(bereich, Pc))
        {
            var kopf = Abschnitt(abschnitt.Titel);
            panel.AddChild(erster ? kopf : MitAbstandOben(kopf, 14));
            erster = false;
            switch (abschnitt.Id)
            {
                case Optionen.AbschnittProblem:
                    panel.AddChild(DiagnoseHilfe(DiagnoseTexte.Hilfe));
                    panel.AddChild(_bericht);
                    var reihe = AppStil.Umbruch(10, 6);
                    foreach (var text in DiagnoseTexte.Knoepfe(Pc))
                    {
                        var knopf = LernTeile.Knopf(text, text == DiagnoseTexte.Kopieren, _p);
                        knopf.Pressed += () => _ = ProblemKnopfAsync(text);
                        reihe.AddChild(knopf);
                    }
                    // BEFRISTET bis 1.0 (Weisung P11-29): Bericht senden
                    var senden = LernTeile.Knopf(BerichtSendenTexte.Knopf, false, _p);
                    senden.Pressed += () => _ = SendenAsync();
                    reihe.AddChild(senden);
                    SendenKnopf = senden;
                    panel.AddChild(reihe);
                    panel.AddChild(DiagnoseHilfe(BerichtSendenTexte.Hinweis));
                    break;
                case Optionen.AbschnittLeistung:
                    panel.AddChild(DiagnoseHilfe(LeistungTexte.Hilfe));
                    _messSchalter = new Schalter(_p, AppStil.Text(LeistungTexte.Schalter, AppStil.Normal, false, AppStil.F(_p, "text")), LeistungTexte.Schalter,
                        Diagnosedienst.Messung.Aktiv);
                    _messSchalter.Geschaltet += MessungSchalten;
                    panel.AddChild(_messSchalter);
                    panel.AddChild(_messZustand);
                    var zeigen = LernTeile.Knopf(LeistungTexte.Zeigen, true, _p);
                    zeigen.Pressed += () => _ = MessdateiZeigenAsync();
                    var loeschen = LernTeile.Knopf(LeistungTexte.Loeschen, false, _p);
                    loeschen.Pressed += MessdateiLoeschen;
                    var mReihe = AppStil.Umbruch(10, 6);
                    mReihe.AddChild(zeigen);
                    mReihe.AddChild(loeschen);
                    panel.AddChild(mReihe);
                    // Welle Grafik G1: der Schalter der Leistungsanzeige steht in der Karte "Grafik"; hier nur der Verweis
                    var verweis = DiagnoseHilfe(Core.Spiel.Probe.GrafikTexte.AnzeigeVerweis);
                    AnzeigeVerweis = verweis;
                    panel.AddChild(MitAbstandOben(verweis, 10));
                    break;
                case Optionen.AbschnittHaenger:
                    panel.AddChild(DiagnoseHilfe(HaengerTexte.Hilfe));
                    _haengerZustand = AppStil.Text("", AppStil.Klein, false, AppStil.F(_p, "muted"));
                    panel.AddChild(_haengerZustand);
                    if (HaengerTexte.SignalBlock(OperatingSystem.IsLinux(), OperatingSystem.IsMacOS()) is var (satz, befehlText))
                    {
                        panel.AddChild(MitAbstandOben(AppStil.Text(satz, AppStil.Klein, false, AppStil.F(_p, "muted")), 6));
                        var befehl = AppStil.Text(befehlText, AppStil.Klein, false, AppStil.F(_p, "text_dim"));
                        befehl.AddThemeFontOverride("font", RechnerTeile.Festbreite);
                        befehl.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                        var kopieren = LernTeile.Knopf(HaengerTexte.BefehlKopieren, false, _p);
                        kopieren.Pressed += () =>
                        {
                            DisplayServer.ClipboardSet(befehlText);
                            Kurzhinweis.Zeigen(this, _p, HaengerTexte.BefehlKopiert);
                        };
                        var bReihe = AppStil.Umbruch(16, 6);
                        bReihe.AddChild(befehl);
                        bReihe.AddChild(kopieren);
                        panel.AddChild(bReihe);
                    }
                    break;
            }
        }
        DiagnoseNeu();
        return panel;
    }

    private LernText DiagnoseHilfe(string text) => new(text, AppStil.Klein, false, AppStil.F(_p, "text_dim"));

    /// <summary>on_show/prepare: Bericht (nur nach einer Aenderung), Zustand der Messung und der Hänger.</summary>
    private void DiagnoseNeu()
    {
        if (_bericht is null)
        {
            return;
        }
        _messZustand!.Text = Diagnosedienst.Messung.ZustandText();
        if (_haengerZustand is { } haenger)
        {
            haenger.Text = Haenger.ZustandText();
        }
        BerichtFertig = BerichtZeigenAsync();
    }

    private static string ProblemberichtText() =>
        Problembericht.Bauen(Zustand.Lernstand, Update.Anzeige, Hardware.GeraetArt(Pc), Zustand.Werte, DateTime.Now);

    /// <summary>_show_report: Schluessel aus Groesse und Zeit der Protokolle und der Datenbank, nur bei Aenderung neu bauen.</summary>
    private async Task BerichtZeigenAsync()
    {
        if (_berichtBaut)
        {
            return;
        }
        _berichtBaut = true;
        BerichtWerteMerken();
        try
        {
            var bisher = _berichtSchluessel;
            var (schluessel, text) = await Task.Run(() =>
            {
                var s = BerichtSchluessel();
                return (s, s == bisher ? null : ProblemberichtText());
            });
            if (text is not null && GodotObject.IsInstanceValid(_bericht))
            {
                // wie die App (Weisung L-49): erst nach dem naechsten Bild einsetzen, das Bild mit der Seite wartet nicht auf den Text
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                _berichtSchluessel = schluessel;
                _bericht!.Text = text;
            }
        }
        catch (Exception fehler)
        {
            Fehlerprotokoll.Schreiben(fehler);
        }
        finally
        {
            _berichtBaut = false;
        }
    }

    /// <summary>Wie Schluessel() der App (seitenwechsel.log gehoert bewusst nicht dazu, Sammelliste 545).</summary>
    private static string BerichtSchluessel()
    {
        var ordner = Core.Daten.Ablage.Datenordner();
        var teile = new List<string>();
        var db = Zustand.Lernstand.Pfad;
        foreach (var pfad in new[]
        {
            Path.Combine(ordner, Fehlerprotokoll.DateiName), Path.Combine(ordner, Problembericht.UpdateName),
            Path.Combine(ordner, Problembericht.HaengerName), Path.Combine(ordner, Problembericht.InfoName),
            Path.Combine(ordner, Core.Spiel.Probe.BildZeiten.DateiName), Path.Combine(ordner, ScrollBildZeiten.DateiName),
            db, db + "-wal", db + "-journal",
        })
        {
            try
            {
                var info = new FileInfo(pfad);
                teile.Add(info.Exists ? info.Length + "@" + info.LastWriteTimeUtc.Ticks : "-");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                teile.Add("?");
            }
        }
        teile.Add(Zustand.Werte.ToJsonString());
        teile.Add(HardwareDienst.Bildschirm ?? "-");
        return string.Join("|", teile);
    }

    private async Task SendenAsync()
    {
        try
        {
            BerichtWerteMerken();
            if (!BerichtVersand.Verfuegbar)
            {
                await Dialoge.Zeigen(this, _p, BerichtSendenTexte.RueckfrageTitel, BerichtSendenTexte.NichtVerfuegbar, [Dialoge.Ok]);
                return;
            }
            // Rueckfrage wie BerichtSenden.Rueckfrage der App: Satz, Beschriftung, Feld (96 bis 260 hoch), Hinweis
            var feld = new TextEdit
            {
                WrapMode = TextEdit.LineWrappingMode.Boundary, CustomMinimumSize = new Vector2(0, AppStil.M(96)), ScrollFitContentHeight = true,
                SizeFlagsHorizontal = SizeFlags.ExpandFill, AccessibilityName = BerichtSendenTexte.Feld,
            };
            AppStil.Schrift(feld, AppStil.Normal, false);
            feld.AddThemeColorOverride("font_color", AppStil.F(_p, "text"));
            var feldFlaeche = AppStil.Kasten(AppStil.F(_p, "card_alt"), _p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f), 1, 4, 10, 6);
            feld.AddThemeStyleboxOverride("normal", feldFlaeche);
            feld.AddThemeStyleboxOverride("focus", feldFlaeche);
            feld.TextChanged += () =>
            {
                if (feld.Text.Length > BerichtSendenTexte.FeldHoechst)
                {
                    feld.Text = feld.Text[..BerichtSendenTexte.FeldHoechst];
                    feld.SetCaretLine(feld.GetLineCount() - 1);
                    feld.SetCaretColumn(feld.GetLine(feld.GetLineCount() - 1).Length);
                }
                feld.CustomMinimumSize = new Vector2(0, Math.Min(AppStil.M(260), Math.Max(AppStil.M(96), feld.GetLineCount() * feld.GetLineHeight() + 12)));
                feld.ScrollFitContentHeight = feld.CustomMinimumSize.Y < AppStil.M(260);
            };
            var inhalt = AppStil.Stapel(8);
            inhalt.AddChild(new LernText(BerichtSendenTexte.Rueckfrage, AppStil.Normal, false, AppStil.F(_p, "text")));
            inhalt.AddChild(AppStil.Text(BerichtSendenTexte.Feld, AppStil.Normal, true, AppStil.F(_p, "text")));
            inhalt.AddChild(feld);
            inhalt.AddChild(new LernText(BerichtSendenTexte.FeldHinweis, AppStil.Klein, false, AppStil.F(_p, "muted")));
            if (await Dialoge.Zeigen(this, _p, BerichtSendenTexte.RueckfrageTitel, inhalt, [BerichtSendenTexte.Senden, BerichtSendenTexte.Abbrechen]) != 0)
            {
                return;
            }
            var beschreibung = feld.Text;
            var zeit = DateTime.Now;
            var geraet = Hardware.GeraetArt(Pc);
            VersandErgebnis ergebnis;
            using (Dialoge.Warten(this, _p, BerichtSendenTexte.Sendet))
            {
                ergebnis = await Task.Run(() => BerichtVersand.Senden(BerichtVersand.Inhalt(ProblemberichtText(), beschreibung), zeit, geraet, Update.Anzeige));
            }
            var (titel, text) = BerichtVersand.Rueckmeldung(ergebnis);
            await Dialoge.Zeigen(this, _p, titel, text, [Dialoge.Ok]);
        }
        catch (Exception fehler)
        {
            Fehlerprotokoll.Schreiben(fehler);
        }
    }

    private async Task ProblemKnopfAsync(string knopf)
    {
        try
        {
            switch (knopf)
            {
                case DiagnoseTexte.Kopieren:
                    BerichtWerteMerken();
                    DisplayServer.ClipboardSet(await Task.Run(ProblemberichtText));
                    Kurzhinweis.Zeigen(this, _p, DiagnoseTexte.Kopiert);
                    break;
                case DiagnoseTexte.Speichern:
                    BerichtWerteMerken();
                    var text = await Task.Run(ProblemberichtText);
                    await DiagnoseSpeichernAsync(DiagnoseTexte.Speichern, Problembericht.StandardName(DateTime.Now), Problembericht.Endung,
                        DiagnoseTexte.Dateityp, System.Text.Encoding.UTF8.GetBytes(Zeilenenden(text + "\n")));
                    break;
                case DiagnoseTexte.OrdnerOeffnen:
                    var ordner = Path.GetDirectoryName(Path.GetFullPath(Zustand.Lernstand.Pfad))!;
                    if (!OrdnerOeffnen(ordner, null))
                    {
                        await Dialoge.Zeigen(this, _p, DiagnoseTexte.OrdnerOeffnen,
                            Beschriftungen.Einsetzen(DiagnoseTexte.OrdnerFehler, DiagnoseW2Texte.GrundImProtokoll), [Dialoge.Ok]);
                    }
                    break;
            }
        }
        catch (Exception fehler)
        {
            Fehlerprotokoll.Schreiben(fehler);
        }
    }

    /// <summary>Python schreibt im Textmodus: unter Windows CRLF, sonst LF.</summary>
    private static string Zeilenenden(string text) => OperatingSystem.IsWindows() ? text.Replace("\n", "\r\n", StringComparison.Ordinal) : text;

    /// <summary>
    /// save_report / save_file: Speicherort waehlen und schreiben (DateiWahl: am Handy content://), danach zuruecklesen; erst bei
    /// gleichem Inhalt "Gespeichert: …".
    /// </summary>
    private async Task DiagnoseSpeichernAsync(string titel, string vorschlag, string endung, string typ, byte[] daten)
    {
        var pfad = await DateiWahl.SpeichernAsync(this, titel, vorschlag, ["*" + endung + ";" + typ]);
        if (pfad is null)
        {
            return;
        }
        if (DateiWahl.Lokal(pfad) && Path.GetExtension(pfad).Length == 0)
        {
            pfad += endung;   // DefaultExtension der App
        }
        try
        {
            DateiWahl.Schreiben(pfad, daten);
            if (!DateiWahl.Lesen(pfad).AsSpan().SequenceEqual(daten))
            {
                throw new IOException("Zurueckgelesene Datei weicht ab");
            }
        }
        catch (Exception fehler)
        {
            Fehlerprotokoll.Schreiben(fehler);
            await Dialoge.Zeigen(this, _p, RuecksicherungTexte.SpeichernTitel, ProjektTexte.DateiNichtGespeichert, [Dialoge.Ok]);
            return;
        }
        var name = DateiWahl.Lokal(pfad) ? Path.GetFileName(pfad) : Uri.UnescapeDataString(pfad[(pfad.LastIndexOf('/') + 1)..]);
        Kurzhinweis.Zeigen(this, _p, Beschriftungen.Einsetzen(ProjektTexte.Gespeichert, name));
    }

    /// <summary>open_data_folder: Ordner im Dateimanager; mit markierter Datei, wo das System es kann (Godot: Windows und Mac).</summary>
    private static bool OrdnerOeffnen(string ordner, string? markieren)
    {
        try
        {
            var ziel = markieren is not null && File.Exists(markieren) ? markieren : ordner;
            if (OS.ShellShowInFileManager(ziel, true) == Error.Ok)
            {
                return true;
            }
            Fehlerprotokoll.Schreiben("Ordner oeffnen: das System hat keinen Dateimanager gestartet");
        }
        catch (Exception fehler)
        {
            Fehlerprotokoll.Schreiben(fehler);
        }
        return false;
    }

    // -- Leistungsmessung -------------------------------------------------------

    /// <summary>_toggle_perf: Schalter erst speichern (nur einstellungen.json), dann schalten.</summary>
    private void MessungSchalten(bool an)
    {
        if (_messSetzen)
        {
            return;
        }
        if (!Ergebnis(Zustand.Setze(Leistungsmessung.Schluessel, an)))
        {
            _messSetzen = true;
            _messSchalter!.An = Diagnosedienst.Messung.Aktiv;
            _messSetzen = false;
            return;
        }
        Diagnosedienst.Schalten(an);
        _messZustand!.Text = Diagnosedienst.Messung.ZustandText();
    }

    /// <summary>show_perf_file: PC Datenordner (mit markierter Datei), Handy die Datei speichern.</summary>
    private async Task MessdateiZeigenAsync()
    {
        var messung = Diagnosedienst.Messung;
        try
        {
            if (Pc)
            {
                messung.Schreiben();
                var ordner = Path.GetDirectoryName(Path.GetFullPath(messung.Pfad))!;
                if (!OrdnerOeffnen(ordner, messung.Pfad))
                {
                    await Dialoge.Zeigen(this, _p, LeistungTexte.Zeigen,
                        Beschriftungen.Einsetzen(LeistungTexte.ZeigenFehler, DiagnoseW2Texte.GrundImProtokoll), [Dialoge.Ok]);
                }
            }
            else if (messung.Info() is null)
            {
                Kurzhinweis.Zeigen(this, _p, LeistungTexte.KeineDatei);
            }
            else
            {
                byte[] daten;
                try
                {
                    daten = messung.Lesen();
                }
                catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
                {
                    Fehlerprotokoll.Schreiben(fehler);
                    Kurzhinweis.Zeigen(this, _p, Beschriftungen.Einsetzen(LeistungTexte.ZeigenFehler, DiagnoseW2Texte.GrundImProtokoll));
                    return;
                }
                await DiagnoseSpeichernAsync(LeistungTexte.Zeigen, Leistungsmessung.DateiName, ".csv", "CSV", daten);
            }
        }
        catch (Exception fehler)
        {
            Fehlerprotokoll.Schreiben(fehler);
        }
        _messZustand!.Text = messung.ZustandText();
    }

    private void MessdateiLoeschen()
    {
        if (Diagnosedienst.Messung.Loeschen())
        {
            Kurzhinweis.Zeigen(this, _p, LeistungTexte.Geloescht);
        }
        _messZustand!.Text = Diagnosedienst.Messung.ZustandText();
    }
}
