using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Design;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): "Eigene Farben" wie Views/EigeneFarbenTeil der App: drei Regler-Gruppen (Akzent 1, Akzent 2, Hintergrund), Vorschau,
/// Kontrast-Warnung und Zustandszeile. Die Regler aendern nur die Vorschau; gespeichert wird erst mit "Speichern". Ein Klick auf eine
/// Vorlage setzt nur die Regler, wenn eigene Farben gespeichert oder Regler bewegt sind. Alle Rechnungen aus Core.Design.EigeneFarben.
/// Nach dem Speichern meldet <see cref="Angewandt"/>, dass die Oberflaeche mit der neuen Farbwelt neu gebaut werden muss.
/// </summary>
internal sealed class EigeneFarbenTeil
{
    private readonly Palette _p;
    private readonly Func<bool, bool> _ergebnis;
    private readonly Dictionary<(string Teil, string Kanal), (FarbRegler Regler, Label Wert)> _regler = [];
    private readonly Dictionary<string, Panel> _muster = [];
    private Label _zustand = null!;
    private Label _warnung = null!;
    private PanelContainer _vorschau = null!, _vorschauKarte = null!;
    private Button _vKnopf = null!;
    private Label _vTitel = null!, _vText = null!, _vNeben = null!, _vLink = null!;
    private Label? _kachelHinweis;
    private Verlauf? _vKnopfVerlauf;
    private string _darstellung = Farbwelt.Dunkel, _grund = Farbwelt.StandardGrundfarbe, _hinter = Farbwelt.StandardHintergrund;
    private EigeneWerte? _gespeichert;
    private EigeneWerte _werte = EigeneFarben.Start(Farbwelt.Dunkel, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund);
    private (string Grund, string Hinter)? _welt;

    public EigeneFarbenTeil(Palette p, Func<bool, bool> ergebnis) => (_p, _ergebnis) = (p, ergebnis);

    /// <summary>Gespeichert: die Farbwelt hat sich geaendert (Oberflaeche neu bauen wie Zustand.DesignAnwenden der App).</summary>
    public event Action? Angewandt;

    /// <summary>Hintergrund-Kacheln, deren Name von der Darstellung abhaengt.</summary>
    public List<(Farbwelt.Hintergrund Hintergrund, Label Name)> Hintergrundnamen { get; } = [];

    public Control Bauen()
    {
        var panel = AppStil.Stapel(10);
        panel.AddChild(AppStil.Text(EigeneFarben.Titel, AppStil.Klein, true, AppStil.F(_p, "muted")));
        panel.AddChild(AppStil.Text(EigeneFarben.Hinweis, AppStil.Klein, false, AppStil.F(_p, "text_dim")));
        _kachelHinweis = AppStil.Text(EigeneFarben.KachelHinweis, AppStil.Klein, false, AppStil.F(_p, "text_dim"));
        panel.AddChild(_kachelHinweis);
        _zustand = AppStil.Text("", AppStil.Normal, true, AppStil.F(_p, "text"));
        panel.AddChild(_zustand);
        foreach (var (teil, teilName) in EigeneFarben.Teile)
        {
            var muster = new Panel { CustomMinimumSize = new Vector2(18, 18), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            _muster[teil] = muster;
            var gruppe = AppStil.Stapel(4);
            var kopf = new HBoxContainer();
            kopf.AddThemeConstantOverride("separation", 8);
            kopf.AddChild(muster);
            kopf.AddChild(AppStil.Zeile(teilName, AppStil.Normal, true, AppStil.F(_p, "text")));
            gruppe.AddChild(kopf);
            foreach (var kanal in EigeneFarben.Kanaele)
            {
                var regler = new FarbRegler(_p, kanal);
                var wert = AppStil.Zeile("", AppStil.Klein, false, AppStil.F(_p, "text_dim"));
                wert.CustomMinimumSize = new Vector2(48, 0);
                var name = AppStil.Zeile(kanal.Name, AppStil.Klein, false, AppStil.F(_p, "text_dim"));
                name.CustomMinimumSize = new Vector2(90, 0);
                var zeile = new HBoxContainer();
                zeile.AddThemeConstantOverride("separation", 10);
                zeile.AddChild(name);
                zeile.AddChild(regler);
                zeile.AddChild(wert);
                var (t, k) = (teil, kanal);
                regler.Geaendert += neu =>
                {
                    _werte = Mit(_werte, t, k.Id, neu);
                    Zeichnen();
                };
                _regler[(teil, kanal.Id)] = (regler, wert);
                gruppe.AddChild(zeile);
            }
            panel.AddChild(gruppe);
        }
        // Vorschau: Flaeche bg (Ecken 12, innen 12) mit Karte (Ecken 10, innen 12, Rand 1) wie die App
        _vTitel = AppStil.Text(EigeneFarben.VorschauUeberschrift, AppStil.Mittel, true, Colors.White);
        _vText = AppStil.Text(EigeneFarben.VorschauText, AppStil.Normal, false, Colors.White);
        _vNeben = AppStil.Text(EigeneFarben.VorschauNebentext, AppStil.Normal, false, Colors.White);
        _vLink = AppStil.Zeile(EigeneFarben.VorschauLink, AppStil.Normal, false, Colors.White);
        _vLink.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        _vLink.Draw += () =>
        {
            // unterstrichen wie TextDecorations.Underline der App
            var y = _vLink.Size.Y - 3;
            _vLink.DrawLine(new Vector2(0, y), new Vector2(_vLink.Size.X, y), _vLink.GetThemeColor("font_color"), 1);
        };
        // Knopf der Vorschau (in der App ein Border, nicht bedienbar): Text auf schraegem Verlauf, Ecken 8, innen 14/6
        _vKnopf = new Button { Text = EigeneFarben.VorschauKnopf, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin, MouseFilter = Control.MouseFilterEnum.Ignore, FocusMode = Control.FocusModeEnum.None };
        AppStil.Schrift(_vKnopf, AppStil.Normal, false);
        AppStil.Flaechen(_vKnopf, AppStil.Kasten(Colors.Transparent, Colors.Transparent, 0, 8, 14, 6));
        var karte = AppStil.Stapel(6);
        foreach (var c in (Control[])[_vTitel, _vText, _vNeben, _vLink, _vKnopf])
        {
            karte.AddChild(c);
        }
        _vorschauKarte = new PanelContainer();
        _vorschauKarte.AddChild(karte);
        var vorschau = AppStil.Stapel(6);
        vorschau.AddChild(AppStil.Text(EigeneFarben.Vorschau, AppStil.Klein, true, AppStil.F(_p, "muted")));
        vorschau.AddChild(_vorschauKarte);
        _vorschau = new PanelContainer();
        _vorschau.AddChild(vorschau);
        panel.AddChild(_vorschau);
        _warnung = AppStil.Text("", AppStil.Klein, false, AppStil.F(_p, "green"));
        panel.AddChild(_warnung);
        var speichern = AppStil.Knopf(EigeneFarben.SpeichernText, true, _p);
        speichern.Pressed += Speichern;
        var zurueck = AppStil.Knopf(EigeneFarben.ZuruecksetzenText, false, _p);
        zurueck.Pressed += Zuruecksetzen;
        var knoepfe = AppStil.Umbruch(0, 0);
        knoepfe.AddChild(OptionenTeile.MitRand(speichern, 8, 8));
        knoepfe.AddChild(OptionenTeile.MitRand(zurueck, 8, 8));
        panel.AddChild(knoepfe);
        Neu();
        return panel;
    }

    private static EigeneWerte Mit(EigeneWerte werte, string teil, string kanal, int wert)
    {
        static Regler Setze(Regler r, string kanal, int wert) => kanal switch
        {
            "h" => r with { H = wert },
            "s" => r with { S = wert },
            _ => r with { L = wert },
        };
        return teil switch
        {
            EigeneFarben.TeilAkzent1 => werte with { Akzent1 = Setze(werte.Akzent1, kanal, wert) },
            EigeneFarben.TeilAkzent2 => werte with { Akzent2 = Setze(werte.Akzent2, kanal, wert) },
            _ => werte with { Hintergrund = Setze(werte.Hintergrund, kanal, wert) },
        };
    }

    private static Regler Teil(EigeneWerte werte, string teil) => teil switch
    {
        EigeneFarben.TeilAkzent1 => werte.Akzent1,
        EigeneFarben.TeilAkzent2 => werte.Akzent2,
        _ => werte.Hintergrund,
    };

    /// <summary>Gespeicherten Stand neu lesen (nach Speichern oder Wechsel der Darstellung).</summary>
    public void Neu()
    {
        var w = Zustand.Werte;
        (_darstellung, _grund, _hinter) = (Einstellungen.Darstellung(w), Einstellungen.Grundfarbe(w), Einstellungen.Hintergrund(w));
        _gespeichert = EigeneFarben.Gespeichert(w[EigeneFarben.Schluessel]).TryGetValue(_darstellung, out var e) ? e : null;
        _welt = null;
        if (_kachelHinweis is not null)
        {
            _kachelHinweis.Visible = _gespeichert is not null;
        }
        Zeige(_gespeichert ?? EigeneFarben.Start(_darstellung, _grund, _hinter));
        foreach (var (h, name) in Hintergrundnamen)
        {
            name.Text = FarbenTexte.HintergrundName(h, _darstellung);
        }
    }

    private void Zeige(EigeneWerte werte)
    {
        _werte = werte;
        foreach (var (teil, _) in EigeneFarben.Teile)
        {
            var r = Teil(werte, teil);
            foreach (var kanal in EigeneFarben.Kanaele)
            {
                _regler[(teil, kanal.Id)].Regler.Wert = kanal.Id switch { "h" => r.H, "s" => r.S, _ => r.L };
            }
        }
        Zeichnen();
    }

    private void Zeichnen()
    {
        var (grund, hinter) = _welt ?? (_grund, _hinter);
        var palette = EigeneFarben.WertePalette(_werte, _darstellung, grund, hinter);
        foreach (var (teil, teilName) in EigeneFarben.Teile)
        {
            var r = Teil(_werte, teil);
            var kreis = new StyleBoxFlat { BgColor = Color.FromHtml(EigeneFarben.HslZuHex(r.H, r.S, r.L)), AntiAliasing = true };
            kreis.SetCornerRadiusAll(9);
            _muster[teil].AddThemeStyleboxOverride("panel", kreis);
            var spurWerte = Reglerspur.Werte(r);
            foreach (var kanal in EigeneFarben.Kanaele)
            {
                var (regler, wertText) = _regler[(teil, kanal.Id)];
                regler.Zeichne(spurWerte);
                var wert = kanal.Id switch { "h" => r.H, "s" => r.S, _ => r.L };
                wertText.Text = EigeneFarben.ReglerText(kanal, wert);
                regler.AccessibilityName = EigeneFarben.ReglerBeschriftung(teilName, kanal, wert);
            }
        }
        Color P(string name) => Color.FromHtml(palette.Farben[name]);
        _vorschau.AddThemeStyleboxOverride("panel", LernThema.Kasten(P("bg"), P("bg"), 0, 12, 12));
        _vorschauKarte.AddThemeStyleboxOverride("panel", LernThema.Kasten(P("card"), P("border"), 1, 10, 12));
        _vTitel.AddThemeColorOverride("font_color", P("text"));
        _vText.AddThemeColorOverride("font_color", P("text"));
        _vNeben.AddThemeColorOverride("font_color", P("text_dim"));
        _vLink.AddThemeColorOverride("font_color", P("accent"));
        _vLink.QueueRedraw();
        // Knopf der Vorschau: schraeger Verlauf primary, Ecken 8, innen 14/6
        _vKnopfVerlauf?.QueueFree();
        _vKnopfVerlauf = new Verlauf(palette.Verlaeufe["primary"], waagerecht: false, ecke: 8) { ShowBehindParent = true };
        _vKnopf.AddChild(_vKnopfVerlauf);
        _vKnopfVerlauf.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AppStil.SchriftFarbe(_vKnopf, P("on_accent"));
        _zustand.Text = EigeneFarben.ZustandText(_werte, _gespeichert, _darstellung, _grund, _hinter);
        var zeilen = EigeneFarben.Warnung(palette);
        _warnung.Text = zeilen.Count > 0 ? "⚠ " + string.Join("\n", zeilen) : "✓ " + EigeneFarben.AllesGut;
        _warnung.AddThemeColorOverride("font_color", AppStil.F(_p, zeilen.Count > 0 ? "red" : "green"));
    }

    /// <summary>Klick auf eine Vorlage (Grundfarbe oder Hintergrund).</summary>
    public void Kachel(string? grundfarbe = null, string? hintergrund = null)
    {
        if (EigeneFarben.KachelSetztRegler(_darstellung, _werte, _gespeichert is not null, _welt is not null, _grund, _hinter))
        {
            // nur die Regler auf diese Farbwelt stellen, gespeichert wird mit "Speichern"
            var aktuell = _welt ?? (_grund, _hinter);
            var welt = (grundfarbe ?? aktuell.Item1, hintergrund ?? aktuell.Item2);
            _welt = welt == (_grund, _hinter) ? null : welt;
            var (g, h) = _welt ?? (_grund, _hinter);
            Zeige(EigeneFarben.Start(_darstellung, g, h));
            return;
        }
        var gespeichert = Zustand.Aendere(o =>
        {
            if (grundfarbe is not null)
            {
                o[Einstellungen.GrundfarbeSchluessel] = grundfarbe;
            }
            if (hintergrund is not null)
            {
                o[Einstellungen.HintergrundSchluessel] = hintergrund;
            }
        });
        Neu();
        if (_ergebnis(gespeichert))
        {
            Angewandt?.Invoke();
        }
    }

    private void Speichern() => Ablegen(EigeneFarben.ZuSpeichern(_werte, _darstellung,
        (_welt ?? (_grund, _hinter)).Item1, (_welt ?? (_grund, _hinter)).Item2), _welt);

    private void Zuruecksetzen()
    {
        if (_gespeichert is not null)
        {
            Ablegen(null, null);
            return;
        }
        // noch nichts gespeichert: nur die Regler auf die Farbwelt stellen
        _welt = null;
        Zeige(EigeneFarben.Start(_darstellung, _grund, _hinter));
    }

    private void Ablegen(EigeneWerte? werte, (string Grund, string Hinter)? welt)
    {
        var darstellung = _darstellung;
        var gespeichert = Zustand.Aendere(o =>
        {
            if (welt is { } w)
            {
                o[Einstellungen.GrundfarbeSchluessel] = w.Grund;
                o[Einstellungen.HintergrundSchluessel] = w.Hinter;
            }
            var neu = EigeneFarben.SpeicherWert(o[EigeneFarben.Schluessel], darstellung, werte);
            if (neu is null)
            {
                o.Remove(EigeneFarben.Schluessel);
            }
            else
            {
                o[EigeneFarben.Schluessel] = neu;
            }
        });
        if (_ergebnis(gespeichert))
        {
            Neu();
            Angewandt?.Invoke();
        }
    }
}
