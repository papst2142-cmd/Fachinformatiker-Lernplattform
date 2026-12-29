using Godot;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Karte "Musik und Geräusche" der Gruppe SPIEL wie OptionenSeite.Ton der App: drei Regler (Gesamt, Musik, Umgebung,
/// 0 bis 100 in Fuenferschritten, gespeichert 500 ms nach dem letzten Schieben), eigene Lieder (Liste, Hinzufuegen ueber den
/// Dateidialog des Systems, Entfernen mit Rueckfrage; Ordner <c>musik</c> im Datenordner ueber <see cref="EigeneLieder"/>) und
/// "Eigene Lieder spielen". Die Stadt liest die Regler jede Sekunde aus einstellungen.json (Haupt.Ton), darum wirkt das Speichern
/// dort ohne eigene Bruecke. Hoerprobe beim Schieben: der Lernteil hat ausserhalb der Stadt keinen Ton (Abweichungsliste).
/// </summary>
internal sealed partial class OptionenSeite
{
    private readonly Dictionary<string, HSlider> _tonRegler = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CheckBox> _orte = new(StringComparer.Ordinal);
    private VBoxContainer? _liedListe;
    private Godot.Timer? _tonSpeichern;
    private EigeneLieder? _lieder;

    private EigeneLieder? Lieder => _lieder ??= Core.Daten.Ablage.Datenordner() is { } ordner ? new EigeneLieder(ordner) : null;

    private Control Ton()
    {
        var panel = AppStil.Stapel(8);
        var werte = TonEinstellungen.Lesen(Zustand.Werte);
        foreach (var (schluessel, name, wert) in new[]
                 {
                     (TonEinstellungen.Gesamt, TonTexte.Gesamt, werte.Gesamt),
                     (TonEinstellungen.Musik, TonTexte.Musik, werte.Musik),
                     (TonEinstellungen.Umgebung, TonTexte.Umgebung, werte.Umgebung),
                 })
        {
            panel.AddChild(Regler(schluessel, name, wert));
        }
        panel.AddChild(new LernText(TonTexte.ReglerSatz, AppStil.Klein, false, AppStil.F(_p, "muted")));

        panel.AddChild(Abschnitt(TonTexte.Lieder));
        panel.AddChild(new LernText(TonTexte.LiederSatz, AppStil.Klein, false, AppStil.F(_p, "text_dim")));
        _liedListe = AppStil.Stapel(4);
        panel.AddChild(_liedListe);
        LiederNeu();
        var hinzu = LernTeile.Knopf(TonTexte.LiedHinzufuegen, false, _p);
        hinzu.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        hinzu.Pressed += LiedHinzufuegen;
        panel.AddChild(hinzu);

        panel.AddChild(AppStil.Text(TonTexte.OrteTitel, AppStil.Normal, true, AppStil.F(_p, "text")));
        var orte = AppStil.Stapel(2);
        var gruppe = new ButtonGroup { AllowUnpress = false };
        foreach (var wert in TonEinstellungen.Orte)
        {
            var knopf = OptionenTeile.Auswahl(_p, TonTexte.Ort(wert), gruppe, werte.MusikOrte == wert);
            knopf.SetMeta("wert", wert);
            knopf.Toggled += an =>
            {
                if (_setzen || !an)
                {
                    return;
                }
                if (!Ergebnis(Zustand.Aendere(w => TonEinstellungen.OrteWert(w, wert))))
                {
                    Zuruecksetzen([.. _orte.Values], TonEinstellungen.Lesen(Zustand.Werte).MusikOrte);
                }
            };
            _orte[wert] = knopf;
            orte.AddChild(knopf);
        }
        panel.AddChild(orte);
        return panel;
    }

    /// <summary>Regler der App: Name (mindestens 90 x Faktor), Schieber in der Farbe der Karte, Prozent rechts (fett, mindestens 48 x Faktor).</summary>
    private Control Regler(string schluessel, string name, int wert)
    {
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 12);
        var titel = AppStil.Text(name, AppStil.Normal, false, AppStil.F(_p, "text"));
        titel.CustomMinimumSize = new Vector2((float)(90 * AppStil.Faktor), 0);
        var farbe = AppStil.F(_p, Optionen.Farbe(Optionen.Ton));
        var regler = new HSlider
        {
            MinValue = 0, MaxValue = 100, Step = 5, Value = wert, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter, AccessibilityName = name, CustomMinimumSize = new Vector2(0, 50),
        };
        ReglerStil(regler, farbe);
        var zahl = AppStil.Text(string.Format(TonTexte.Prozent, wert), AppStil.Normal, true, AppStil.F(_p, "text"));
        zahl.CustomMinimumSize = new Vector2((float)(48 * AppStil.Faktor), 0);
        zahl.HorizontalAlignment = HorizontalAlignment.Right;
        regler.ValueChanged += v =>
        {
            zahl.Text = string.Format(TonTexte.Prozent, (int)v);
            if (_setzen)
            {
                return;
            }
            if (_tonSpeichern is null)
            {
                _tonSpeichern = new Godot.Timer { WaitTime = 0.5, OneShot = true };
                _tonSpeichern.Timeout += () => TonSpeichern();
                AddChild(_tonSpeichern);
            }
            _tonSpeichern.Start();
        };
        _tonRegler[schluessel] = regler;
        zeile.AddChild(titel);
        zeile.AddChild(regler);
        zeile.AddChild(zahl);
        return zeile;
    }

    /// <summary>
    /// Fluent-Slider der App (am Bild app_settings_auf_ton gemessen): Zeile 50 hoch, Spur 2 hoch (hell 40 % Schwarz), gefuellter Teil
    /// und Knopf (Kreis 20, voll) in der Kartenfarbe.
    /// </summary>
    private void ReglerStil(HSlider regler, Color farbe)
    {
        var spur = new StyleBoxFlat { BgColor = _p.Hell ? new Color(0, 0, 0, 0.4f) : new Color(1, 1, 1, 0.55f), ContentMarginTop = 1, ContentMarginBottom = 1 };
        spur.SetCornerRadiusAll(1);
        var voll = (StyleBoxFlat)spur.Duplicate();
        voll.BgColor = farbe;
        regler.AddThemeStyleboxOverride("slider", spur);
        regler.AddThemeStyleboxOverride("grabber_area", voll);
        regler.AddThemeStyleboxOverride("grabber_area_highlight", voll);
        var f = farbe.ToHtml(false);
        var svg = $"<svg xmlns='http://www.w3.org/2000/svg' width='20' height='20' viewBox='0 0 20 20'><circle cx='10' cy='10' r='10' fill='#{f}'/></svg>";
        var svgHover = svg;
        regler.AddThemeIconOverride("grabber", LernSymbol.AusSvg(svg, "regler" + f));
        regler.AddThemeIconOverride("grabber_highlight", LernSymbol.AusSvg(svgHover, "reglerh" + f));
    }

    private TonWerte TonAktuell()
    {
        int Wert(string s, int vorgabe) => _tonRegler.TryGetValue(s, out var r) ? (int)Math.Round(r.Value) : vorgabe;
        var gespeichert = TonEinstellungen.Lesen(Zustand.Werte);
        return gespeichert with
        {
            Gesamt = Wert(TonEinstellungen.Gesamt, gespeichert.Gesamt),
            Musik = Wert(TonEinstellungen.Musik, gespeichert.Musik),
            Umgebung = Wert(TonEinstellungen.Umgebung, gespeichert.Umgebung),
        };
    }

    /// <summary>Regler speichern (500 ms nach dem letzten Schieben; auch beim Verlassen der Seite).</summary>
    public bool TonSpeichern()
    {
        _tonSpeichern?.Stop();
        var werte = TonAktuell();
        return Ergebnis(Zustand.Aendere(w =>
        {
            TonEinstellungen.Wert(w, TonEinstellungen.Gesamt, werte.Gesamt);
            TonEinstellungen.Wert(w, TonEinstellungen.Musik, werte.Musik);
            TonEinstellungen.Wert(w, TonEinstellungen.Umgebung, werte.Umgebung);
        }));
    }

    public void LiederNeu()
    {
        if (_liedListe is null)
        {
            return;
        }
        foreach (var k in _liedListe.GetChildren())
        {
            k.QueueFree();
            _liedListe.RemoveChild(k);
        }
        var lieder = Lieder?.Liste() ?? [];
        if (lieder.Count == 0)
        {
            _liedListe.AddChild(AppStil.Text(TonTexte.KeineLieder, AppStil.Klein, false, AppStil.F(_p, "muted")));
            return;
        }
        foreach (var name in lieder)
        {
            var zeile = new HBoxContainer();
            zeile.AddThemeConstantOverride("separation", 12);
            var text = AppStil.Text(name, AppStil.Normal, false, AppStil.F(_p, "text"));
            text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var weg = LernTeile.Knopf(TonTexte.Entfernen, false, _p);
            weg.AccessibilityName = TonTexte.Entfernen + " " + name;
            weg.Pressed += () => _ = LiedEntfernenAsync(name);
            zeile.AddChild(text);
            zeile.AddChild(weg);
            _liedListe.AddChild(zeile);
        }
    }

    /// <summary>Dateidialog des Systems (Godot: DisplayServer, am PC und am Handy), Endungen wie <see cref="Tondekoder.Endungen"/>.</summary>
    private void LiedHinzufuegen()
    {
        if (Lieder is not { } lieder)
        {
            return;
        }
        var filter = string.Join(",", Tondekoder.Endungen.Select(e => "*" + e)) + ";" + TonTexte.Dateiart + ";audio/*";
        DisplayServer.FileDialogShow(TonTexte.LiedWaehlen, "", "", false, DisplayServer.FileDialogMode.OpenFile, [filter],
            Callable.From((bool ok, string[] pfade, long filterNr) => Callable.From(() => { _ = LiedUebernehmenAsync(ok, pfade, lieder); }).CallDeferred()));
    }

    private async Task LiedUebernehmenAsync(bool ok, string[] pfade, EigeneLieder lieder)
    {
        if (!ok || pfade.Length == 0)
        {
            return;
        }
        try
        {
            var pfad = pfade[0];
            var name = Path.GetFileName(pfad);
            await Task.Run(() =>
            {
                // Android liefert einen content://-Pfad, den nur Godots FileAccess oeffnet
                using var datei = Godot.FileAccess.Open(pfad, Godot.FileAccess.ModeFlags.Read) ?? throw new IOException("nicht lesbar");
                using var lesen = new MemoryStream(datei.GetBuffer((long)datei.GetLength()));
                lieder.Hinzufuegen(lesen, name);
            });
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException or NotSupportedException or InvalidOperationException)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben("Ton: Lied nicht hinzugefügt: " + fehler.GetType().Name);
            await Dialoge.Zeigen(this, _p, TonTexte.LiedHinzufuegen, TonTexte.NichtHinzugefuegt, [Dialoge.Ok]);
            return;
        }
        LiederNeu();
    }

    private async Task LiedEntfernenAsync(string name)
    {
        if (await Dialoge.Zeigen(this, _p, TonTexte.EntfernenTitel, string.Format(TonTexte.EntfernenFrage, name), [TrainerTexte.Ja, TrainerTexte.Nein]) != 0)
        {
            return;
        }
        try
        {
            Lieder?.Entfernen(name);
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben("Ton: Lied nicht entfernt: " + fehler.GetType().Name);
        }
        LiederNeu();
    }
}
