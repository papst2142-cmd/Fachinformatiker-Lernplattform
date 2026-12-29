using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Texte;
using Lernplattform.Core.Update;
using Lernplattform.Programm;
using Aktuell = Lernplattform.Aktualisierung.Aktualisierung;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U6 (EE-W34): Fenster "Update verfügbar" wie <c>UpdateFenster</c> der App, ein Aufbau fuer PC und Handy: installierte Version,
/// Ueberschrift, Neuerungen (Text im Bildlauf, hoechstens 180 hoch), Zeile fuer den Zustand, Hinweis mobile Daten, Passwort-Hinweis
/// (Mac), Balken, Hinweis zum Schutzprogramm. PC: "Jetzt aktualisieren" (Fortschritt, dann Ende) bzw. "Zur Download-Seite", dazu
/// "Später". Handy: "Herunterladen"/"Jetzt aktualisieren" und "Später". Der Ablauf (Laden, Pruefen, Installieren) ist der des Kerns
/// ueber <see cref="UpdateDienst"/>; hier nur die Oberflaeche mit Godot-Bausteinen (Dialoge, ProgressBar, OS.ShellOpen).
/// </summary>
public sealed class UpdateFenster
{
    /// <summary>Knoten, an dem die Dialoge haengen (gesetzt vom Lernteil beim Start).</summary>
    public static Node? Wirt { get; set; }

    private readonly bool Pc;
    private readonly UpdateAngebot _angebot;
    private readonly bool _installierbar;
    private readonly Label _zustand;
    private readonly ProgressBar _balken;
    private readonly Palette _p;
    private bool _zurSeite;
    private IReadOnlyList<Button> _knoepfe = [];
    private bool _laeuft;
    private long _geladen;
    private long _gesamt = 1;
    private Godot.Timer? _takt;

    public Control Inhalt { get; }

    /// <summary>Text der Neuerungen (Proben).</summary>
    internal Label Neuerungen { get; }

    public UpdateFenster(UpdateAngebot angebot, bool installierbar, bool? pc = null)
    {
        Pc = pc ?? UpdateDienst.Pc;
        _p = Zustand.Palette(Zustand.Werte);   // wie die Seitenwahl: die geltende Darstellung
        _angebot = angebot;
        _installierbar = installierbar;
        var neuerungenText = new LernText(UpdateNotizen.Lesbar(angebot.Notizen) is { Length: > 0 } text ? text : UpdateTexte.KeineBeschreibung,
            AppStil.Normal, false, AppStil.F(_p, "text_dim")) { AccessibilityName = UpdateTexte.Neuerungen };
        Neuerungen = neuerungenText;
        var rand = new MarginContainer();
        rand.AddThemeConstantOverride("margin_left", 10);
        rand.AddThemeConstantOverride("margin_right", 10);
        rand.AddThemeConstantOverride("margin_top", 8);
        rand.AddThemeConstantOverride("margin_bottom", 8);
        rand.AddChild(neuerungenText);
        neuerungenText.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var bild = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        bild.AddChild(rand);
        rand.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        // hoechstens 180 hoch (MaxHeight der App): so hoch wie der Text, darueber Bildlauf
        rand.MinimumSizeChanged += () => bild.CustomMinimumSize = new Vector2(0, Math.Min(AppStil.M(180), rand.GetCombinedMinimumSize().Y));
        var neuerungen = new PanelContainer();
        neuerungen.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(_p, "card_alt"), new Color(0, 0, 0, 0), 0, 4, 0, 0));
        neuerungen.AddChild(bild);
        _zustand = AppStil.Text(Geraetetexte.UpdateHinweis(installierbar, angebot.DateiUrl is not null, Pc)
            .Replace("%s", HandyPruefung.Mb(angebot.Groesse), StringComparison.Ordinal), AppStil.Klein, false, AppStil.F(_p, Pc ? "text_dim" : "accent"));
        _zustand.Visible = !string.IsNullOrEmpty(_zustand.Text);
        string? hinweis = null;
        if (Pc && installierbar)
        {
            try
            {
                hinweis = Aktuell.Quelle?.Invoke().Hinweis;
            }
            catch (Exception e)
            {
                Fehlerprotokoll.Schreiben(e);
            }
        }
        var passwort = AppStil.Text(hinweis ?? "", AppStil.Klein, true, AppStil.F(_p, "text"));
        passwort.Visible = hinweis is not null;
        var mobil = AppStil.Text(UpdateTexte.HandyMobileDaten.Replace("%s", HandyPruefung.Mb(angebot.Groesse), StringComparison.Ordinal),
            AppStil.Klein, true, AppStil.F(_p, "text"));
        mobil.Visible = installierbar && NichtImWlan();
        _balken = new ProgressBar
        {
            MinValue = 0, MaxValue = 1, Step = 0, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 10), Visible = false,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        _balken.AddThemeStyleboxOverride("background", AppStil.Kasten(AppStil.F(_p, "ring_bg"), new Color(0, 0, 0, 0), 0, 5, 0, 0));
        _balken.AddThemeStyleboxOverride("fill", AppStil.Kasten(AppStil.F(_p, "purple"), new Color(0, 0, 0, 0), 0, 5, 0, 0));
        var stapel = AppStil.Stapel(8);
        stapel.AddChild(new LernText(Beschriftungen.Einsetzen(UpdateTexte.Installiertes, Aktuell.Anzeige), AppStil.Klein, false, AppStil.F(_p, "muted")));
        stapel.AddChild(new LernText(Beschriftungen.Einsetzen(UpdateTexte.Ueberschrift, angebot.Version), AppStil.Mittel, true, AppStil.F(_p, "text")));
        stapel.AddChild(AppStil.Text(Beschriftungen.Gross(UpdateTexte.Neuerungen), AppStil.Klein, true, AppStil.F(_p, "muted")));
        stapel.AddChild(neuerungen);
        stapel.AddChild(_zustand);
        stapel.AddChild(mobil);
        stapel.AddChild(passwort);
        stapel.AddChild(_balken);
        stapel.AddChild(new LernText(Geraetetexte.UpdateSchutz(Pc), AppStil.Klein, false, AppStil.F(_p, "muted")));
        Inhalt = stapel;
    }

    public async Task ZeigenAsync()
    {
        try
        {
            if (Wirt is not { } wirt || !GodotObject.IsInstanceValid(wirt))
            {
                return;
            }
            await Dialoge.Zeigen(wirt, _p, UpdateTexte.FensterTitel, Inhalt, [Geraetetexte.UpdateKnopf(_installierbar, Pc), UpdateTexte.Spaeter],
                knoepfe => _knoepfe = knoepfe, Gewaehlt);
        }
        finally
        {
            _takt?.QueueFree();
            UpdateDienst.Fenster = null;
            if (!Pc)
            {
                UpdateDienst.Abgelehnt(_angebot.Version);
            }
        }
    }

    /// <summary>Knopf 0 ("Jetzt aktualisieren", "Zur Download-Seite") bleibt im Fenster; "Herunterladen", "Später" und Escape schliessen.</summary>
    private bool Gewaehlt(int nummer)
    {
        if (_laeuft)
        {
            return true;    // waehrend Laden und Installieren schliesst auch Escape nicht
        }
        if (nummer != 0)
        {
            return false;
        }
        if (_zurSeite)
        {
            SeiteOeffnen(_angebot.Seite);
            return false;
        }
        if (_installierbar)
        {
            _ = AktualisierenAsync();
            return true;
        }
        SeiteOeffnen(_angebot.DateiUrl ?? _angebot.Seite);
        return Pc;
    }

    private static void SeiteOeffnen(string adresse)
    {
        try
        {
            if (OS.ShellOpen(adresse) != Error.Ok)
            {
                Fehlerprotokoll.Schreiben("Update: Seite nicht geoeffnet");
            }
        }
        catch (Exception e)
        {
            Fehlerprotokoll.Schreiben(e);
        }
    }

    private async Task AktualisierenAsync()
    {
        if (_laeuft)
        {
            return;
        }
        _laeuft = true;
        Sperren(true);
        if (Aktuell.Handy is { } geraet && !await ErlaubnisAsync(geraet))
        {
            _laeuft = false;
            HandyFehler(UpdateTexte.KeineErlaubnis);
            return;
        }
        _balken.Value = 0;
        _balken.Visible = true;
        Zeile(UpdateTexte.Laedt, "text_dim");
        _gesamt = Math.Max(1, _angebot.Groesse);
        _takt = new Godot.Timer { WaitTime = 0.2, ProcessMode = Node.ProcessModeEnum.Always };
        _takt.Timeout += Fortschritt;
        Inhalt.AddChild(_takt);
        _takt.Start();
        try
        {
            var text = await UpdateDienst.AktualisierenAsync(_angebot, (geladen, gesamt) =>
            {
                // im Hintergrund aufgerufen: nur Zahlen merken
                Interlocked.Exchange(ref _geladen, geladen);
                Interlocked.Exchange(ref _gesamt, Math.Max(1, gesamt));
            }, () => Callable.From(() =>
            {
                _takt?.Stop();
                _balken.Value = 1;
                Zeile(UpdateTexte.Installiere, "text_dim");
            }).CallDeferred());
            _takt.Stop();
            Zeile(text, "green");
            if (Aktuell.Handy is not null)
            {
                // Android uebernimmt; "Später" schliesst das Fenster, ein Fehler kommt spaeter (HandyFehler)
                _laeuft = false;
                if (_knoepfe.Count == 2)
                {
                    _knoepfe[1].Disabled = false;
                }
                return;
            }
            // Programm schliessen, damit der Updater ersetzen kann; die 1,5 s sind zum Lesen der Meldung
            await Task.Delay(1500);
            UpdateDienst.Schliessen();
        }
        catch (Exception e)
        {
            _takt.Stop();
            Zeile(e is UpdateFehler ? e.Message : UpdateAblauf.Unerwartet(e), "red");
            if (e is not UpdateFehler)
            {
                Fehlerprotokoll.Schreiben(e);
            }
            _balken.Visible = false;
            _laeuft = false;
            if (Aktuell.Handy is not null)
            {
                HandyFehler(_zustand.Text);
                return;
            }
            if (_knoepfe.Count == 2)
            {
                _knoepfe[0].Text = UpdateTexte.Erneut;
            }
            Sperren(false);
        }
    }

    internal void HandyFehler(string text)
    {
        Zeile(text, "red");
        _balken.Visible = false;
        _zurSeite = true;
        if (_knoepfe.Count == 2)
        {
            _knoepfe[0].Text = UpdateTexte.ZurSeite;
        }
        Sperren(false);
    }

    private void Sperren(bool aus)
    {
        foreach (var knopf in _knoepfe)
        {
            knopf.Disabled = aus;
        }
    }

    private async Task<bool> ErlaubnisAsync(IHandyGeraet geraet)
    {
        if (geraet.DarfInstallieren)
        {
            return true;
        }
        Updateprotokoll.Schreiben("Erlaubnis „Unbekannte Apps installieren“ fehlt, Erklärung gezeigt.");
        if (Wirt is not { } wirt
            || await Dialoge.Zeigen(wirt, _p, UpdateTexte.ErlaubnisTitel, UpdateTexte.ErlaubnisText, [UpdateTexte.ZurEinstellung, UpdateTexte.Abbrechen]) != 0)
        {
            return false;
        }
        var erteilt = await geraet.ErlaubnisHolenAsync();
        Updateprotokoll.Schreiben(erteilt ? "Erlaubnis „Unbekannte Apps installieren“ erteilt." : "Erlaubnis „Unbekannte Apps installieren“ nicht erteilt.");
        return erteilt;
    }

    private static bool NichtImWlan()
    {
        try
        {
            return Aktuell.Handy?.ImWlan == false;
        }
        catch (Exception e)
        {
            Fehlerprotokoll.Schreiben(e);
            return false;
        }
    }

    private void Fortschritt()
    {
        var geladen = Interlocked.Read(ref _geladen);
        var gesamt = Interlocked.Read(ref _gesamt);
        _balken.Value = Math.Min(1, (double)geladen / gesamt);
        if (Aktuell.Handy is not null && geladen >= gesamt)
        {
            Zeile(UpdateTexte.HandyPruefe, "text_dim");
            return;
        }
        Zeile(Beschriftungen.Einsetzen(UpdateTexte.LaedtMb, Core.Rechner.Zahlen.DeZahl(geladen / 1048576.0, 1), Core.Rechner.Zahlen.DeZahl(gesamt / 1048576.0, 1)), "text_dim");
    }

    private void Zeile(string text, string farbe)
    {
        _zustand.Text = text;
        _zustand.Visible = true;
        _zustand.AddThemeColorOverride("font_color", AppStil.F(_p, farbe));
    }
}
