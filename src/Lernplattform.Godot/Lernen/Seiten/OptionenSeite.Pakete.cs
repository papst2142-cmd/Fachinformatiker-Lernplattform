using Godot;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Karte "Inhaltspakete" wie OptionenSeite.Pakete der App (Abstand 6): Satz, [Nach Paketen suchen], Zustandszeile, je Paket
/// eine Karte (card_alt, Innenrand 12/10) mit Name und Groesse, Text, Zustand (Farbe nach Zustand) und Knoepfen; beim Laden Balken
/// (10 hoch, purple auf ring_bg) mit [Abbrechen]. Suchen, Laden und Entfernen ueber <see cref="PaketDienst"/> wie in der App.
/// </summary>
internal sealed partial class OptionenSeite
{
    private VBoxContainer? _paketListe;
    private LernText? _paketStatus;
    private Button? _paketSuchen;
    private CancellationTokenSource? _paketAbbruch;
    private readonly Dictionary<string, Dictionary<PaketKnopf, Button>> _paketKnoepfe = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Control> _paketKarten = new(StringComparer.Ordinal);

    internal bool PaketLaedt => _paketAbbruch is not null;

    private Control PaketeKarte()
    {
        var panel = AppStil.Stapel(6);
        panel.AddChild(new LernText(PaketTexte.Satz, AppStil.Klein, false, AppStil.F(_p, "text_dim")));
        _paketSuchen = LernTeile.Knopf(PaketTexte.Suchen, false, _p);
        _paketSuchen.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _paketSuchen.Pressed += () => _ = PaketeSuchenAsync();
        panel.AddChild(MitAbstandUnten(_paketSuchen, 8));   // Knopf-Rand unten 8 wie Schrift.Knopf der App
        _paketStatus = new LernText("", AppStil.Klein, false, AppStil.F(_p, "muted")) { Visible = false };
        panel.AddChild(_paketStatus);
        _paketListe = AppStil.Stapel(6);
        panel.AddChild(_paketListe);
        PaketeNeu();
        // Rueckfrage "mobile Daten" (PaketDienst.MobilFrage) als Dialog dieses Teils; ohne ihn laedt das Handy nie ueber mobile Daten
        PaketDienst.Dialog = (titel, text, ja, nein) => Dialoge.Zeigen(this, _p, titel, text, [ja, nein]);
        return panel;
    }

    private void PaketStatusSetzen(string text, string farbe)
    {
        if (_paketStatus is null || !IsInstanceValid(_paketStatus))
        {
            return;
        }
        _paketStatus.Text = text;
        _paketStatus.AddThemeColorOverride("font_color", AppStil.F(_p, farbe));
        _paketStatus.Visible = text.Length > 0;
    }

    internal async Task PaketeSuchenAsync()
    {
        if (_paketSuchen is null || PaketLaedt)
        {
            return;
        }
        _paketSuchen.Disabled = true;
        PaketStatusSetzen(PaketTexte.Sucht, "muted");
        var v = PaketDienst.Verwaltung;
        try
        {
            await Task.Run(() => v.SuchenAsync());
        }
        finally
        {
            _paketSuchen.Disabled = false;
        }
        if (v.SuchFehler is { } fehler)
        {
            PaketStatusSetzen(fehler, "red");
        }
        else
        {
            PaketStatusSetzen(v.Angebote.Count == 0 ? PaketTexte.KeineAngebote
                : PaketTexte.Format(PaketTexte.Gesucht, v.Gesucht!.Value.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)), "muted");
        }
        PaketeNeu();
    }

    internal void PaketeNeu()
    {
        if (_paketListe is null)
        {
            return;
        }
        foreach (var kind in _paketListe.GetChildren())
        {
            _paketListe.RemoveChild(kind);
            kind.QueueFree();
        }
        _paketKnoepfe.Clear();
        _paketKarten.Clear();
        var zeilen = PaketDienst.Verwaltung.Zeilen();
        if (zeilen.Count == 0)
        {
            _paketListe.AddChild(new LernText(PaketTexte.Keine, AppStil.Klein, false, AppStil.F(_p, "muted")));
            return;
        }
        foreach (var zeile in zeilen)
        {
            var karte = PaketKarte(zeile, null);
            _paketKarten[zeile.Kennung] = karte;
            _paketListe.AddChild(karte);
        }
    }

    private static string ZustandFarbe(PaketZustand z) => z switch
    {
        PaketZustand.Geladen => "green",
        PaketZustand.NeuerStand => "accent",
        PaketZustand.Fehlerhaft => "red",
        _ => "muted",
    };

    private Control PaketKarte(PaketZeile zeile, (long Geladen, long Gesamt)? laden)
    {
        var inhalt = AppStil.Stapel(2);
        inhalt.AddChild(new LernText(zeile.Groesse > 0 ? zeile.Name + " · " + PaketTexte.Mb(zeile.Groesse) + " MB" : zeile.Name, AppStil.Normal, true,
            AppStil.F(_p, "text")));
        if (zeile.Text.Length > 0)
        {
            inhalt.AddChild(new LernText(zeile.Text, AppStil.Klein, false, AppStil.F(_p, "text_dim")));
        }
        if (laden is { } l)
        {
            var satz = PaketTexte.Format(PaketTexte.LaedtMb, PaketTexte.Mb(l.Geladen), PaketTexte.Mb(l.Gesamt));
            inhalt.AddChild(new LernText(satz, AppStil.Klein, false, AppStil.F(_p, "text_dim")));
            var balken = new ProgressBar
            {
                MinValue = 0, MaxValue = 1, Step = 0, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 10),
                Value = l.Gesamt > 0 ? (double)l.Geladen / l.Gesamt : 0, AccessibilityName = satz,
            };
            balken.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = AppStil.F(_p, "ring_bg") });
            balken.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = AppStil.F(_p, "purple") });
            var rand = new MarginContainer();
            rand.AddThemeConstantOverride("margin_top", 4);
            rand.AddThemeConstantOverride("margin_bottom", 4);
            rand.AddChild(balken);
            inhalt.AddChild(rand);
            var abbrechen = LernTeile.Knopf(PaketTexte.Abbrechen, false, _p);
            abbrechen.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            abbrechen.AccessibilityName = PaketTexte.Abbrechen + ": " + zeile.Name;
            abbrechen.Pressed += () => _paketAbbruch?.Cancel();
            inhalt.AddChild(MitAbstandUnten(abbrechen, 8));
        }
        else
        {
            var zustand = new LernText(zeile.ZustandText, AppStil.Klein, zeile.Zustand == PaketZustand.Fehlerhaft, AppStil.F(_p, ZustandFarbe(zeile.Zustand)));
            inhalt.AddChild(zustand);
            var reihe = AppStil.Umbruch(6, 4);
            var knoepfe = new Dictionary<PaketKnopf, Button>();
            foreach (var art in zeile.Knoepfe)
            {
                var knopf = LernTeile.Knopf(PaketZeile.KnopfText(art), art != PaketKnopf.Entfernen, _p);
                knopf.AccessibilityName = PaketZeile.KnopfText(art) + ": " + zeile.Name;
                knopf.Disabled = PaketLaedt;
                knopf.Pressed += () => _ = art == PaketKnopf.Entfernen ? PaketEntfernenAsync(zeile) : PaketLadenAsync(zeile);
                knoepfe[art] = knopf;
                reihe.AddChild(knopf);
            }
            _paketKnoepfe[zeile.Kennung] = knoepfe;
            // die Reihe steht auch ohne Knoepfe da (Rand oben 4 wie WrapPanel der App)
            inhalt.AddChild(MitAbstandOben(knoepfe.Count > 0 ? MitAbstandUnten(reihe, 4) : reihe, 4));
        }
        var karte = AppStil.Karte(inhalt, _p, "card_alt");
        if (karte.GetThemeStylebox("panel") is StyleBox kasten)
        {
            kasten.ContentMarginLeft = kasten.ContentMarginRight = 12;
            kasten.ContentMarginTop = kasten.ContentMarginBottom = 10;
        }
        return karte;
    }

    internal async Task PaketLadenAsync(PaketZeile zeile)
    {
        if (zeile.Angebot is not { } angebot || PaketLaedt)
        {
            return;
        }
        if (PaketDienst.MobilFrage(zeile) is { } frage && !await frage)
        {
            return;
        }
        using var abbruch = new CancellationTokenSource();
        _paketAbbruch = abbruch;
        foreach (var k in _paketKnoepfe.Values.SelectMany(k => k.Values))
        {
            k.Disabled = true;
        }
        if (_paketSuchen is not null)
        {
            _paketSuchen.Disabled = true;
        }
        void Zeigen(long geladen)
        {
            if (_paketListe is null || !IsInstanceValid(_paketListe) || !_paketKarten.TryGetValue(zeile.Kennung, out var alt))
            {
                return;
            }
            var neu = PaketKarte(zeile, (geladen, Math.Max(angebot.Groesse, geladen)));
            var i = alt.GetIndex();
            _paketListe.AddChild(neu);
            _paketListe.MoveChild(neu, i);
            _paketListe.RemoveChild(alt);
            alt.QueueFree();
            _paketKarten[zeile.Kennung] = neu;
        }
        Zeigen(0);
        PaketStatusSetzen("", "muted");
        var fortschritt = new Progress<long>(Zeigen);
        string? grund;
        try
        {
            grund = await Task.Run(() => PaketDienst.Verwaltung.LadenAsync(angebot, fortschritt, abbruch.Token));
        }
        finally
        {
            _paketAbbruch = null;
            if (_paketSuchen is not null)
            {
                _paketSuchen.Disabled = false;
            }
        }
        PaketStatusSetzen(grund ?? PaketTexte.Format(PaketTexte.Geladen, zeile.Name), grund is null || grund == PaketTexte.Abgebrochen ? "muted" : "red");
        PaketeNeu();
        if (grund is null && FachrichtungsPaket.FachrichtungAus(zeile.Kennung) is { } fr)
        {
            await Zustand.PaketeNeu(fr);
        }
    }

    internal async Task PaketEntfernenAsync(PaketZeile zeile)
    {
        if (PaketDienst.Verwaltung.EntfernenGesperrt(zeile.Kennung) is { } gesperrt)
        {
            PaketStatusSetzen(gesperrt, "red");
            return;
        }
        if (PaketLaedt || await Dialoge.Zeigen(this, _p, PaketTexte.EntfernenTitel, EntfernenFrage(zeile), [TrainerTexte.Ja, TrainerTexte.Nein]) != 0)
        {
            return;
        }
        var ok = PaketDienst.Verwaltung.Entfernen(zeile.Kennung);
        PaketStatusSetzen(ok ? PaketTexte.Format(PaketTexte.Entfernt, zeile.Name) : PaketTexte.Format(PaketTexte.Speichern, zeile.Name), ok ? "muted" : "red");
        PaketeNeu();
        if (ok && FachrichtungsPaket.FachrichtungAus(zeile.Kennung) is { } fr)
        {
            await Zustand.PaketeNeu(fr);
        }
    }

    private static string EntfernenFrage(PaketZeile zeile) => FachrichtungsPaket.FachrichtungAus(zeile.Kennung) is { } fr
        ? PaketTexte.Format(Zustand.Eingebaut.HatPlatzhalter(fr) ? PaketTexte.FrEntfernenFrageOhne : PaketTexte.FrEntfernenFrage, PaketTexte.Fr(fr))
        : PaketTexte.Format(PaketTexte.EntfernenFrage, zeile.Name);
}
