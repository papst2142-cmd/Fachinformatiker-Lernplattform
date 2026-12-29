using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotEngine;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Karte "Steuerung" der Gruppe SPIEL wie OptionenSeite.Ton/Spiel der App: oben "Antippen zum Gehen" mit den Saetzen,
/// "Umsehen umkehren" (zwei Schalter), "Kamera wackelt", Blickfeld (60 bis 110 Grad), Empfindlichkeit (Maus, Sticks), am Handy die
/// Sticks "immer sichtbar" und "Knöpfe anordnen"; dann die Tasten (Knopf je Aufgabe, naechste Taste wird die neue, Escape bricht
/// ab; Namen wie die App ueber <see cref="KameraTasten.Name"/>), Meldung, Standard und die Controller-Zeilen. Regler speichern 500 ms
/// nach dem letzten Schieben; das Spiel liest die Werte wie in der App ueber die statischen Bedienungen.
/// </summary>
internal sealed partial class OptionenSeite
{
    private const int GruppenAbstand = 10;
    private readonly Dictionary<string, Button> _tastenKnoepfe = new(StringComparer.Ordinal);
    private readonly List<(Empfindlichkeit Art, HSlider Regler)> _empfindlich = [];
    private readonly List<(KnopfAnordnung.Knopf Art, Schalter Schalter)> _sticksSchalter = [];
    private string? _wartetAuf;
    private LernText? _tastenMeldung;
    private VBoxContainer? _controllerZeilen;
    private HSlider? _blickfeld;
    private Godot.Timer? _blickfeldSpeichern;
    private Godot.Timer? _empfindlichSpeichern;

    /// <summary>Am Handy: "Knöpfe anordnen" (die Ebene dafuer gehoert dem Spiel).</summary>
    public static Action? KnoepfeAnordnen { get; set; }

    private Control Tasten()
    {
        var panel = AppStil.Stapel(6);
        AntippenSchalterAnhaengen(panel);
        foreach (var (aufgabe, text, _) in Tastenbelegung.Aufgaben)
        {
            var zeile = new HBoxContainer();
            zeile.AddThemeConstantOverride("separation", 12);
            var titel = new LernText(text, AppStil.Normal, false, AppStil.F(_p, "text")) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var knopf = LernTeile.Knopf(Tastenbelegung.Aktuell.AnzeigeFuer(aufgabe), false, _p);
            knopf.CustomMinimumSize = new Vector2((float)(150 * AppStil.Faktor), knopf.CustomMinimumSize.Y);
            knopf.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            knopf.AccessibilityName = text;
            knopf.Pressed += () => TasteWarten(aufgabe);
            knopf.GuiInput += e =>
            {
                if (_wartetAuf == aufgabe && e is InputEventKey { Pressed: true, Echo: false } k)
                {
                    knopf.AcceptEvent();
                    TasteNehmen(k.Keycode == Key.Escape ? Tastenbelegung.Abbrechen : KameraTasten.Name(OS.GetKeycodeString(k.Keycode)) ?? OS.GetKeycodeString(k.Keycode));
                }
            };
            knopf.FocusExited += () =>
            {
                if (_wartetAuf == aufgabe)
                {
                    TastenWartenEnde();
                }
            };
            _tastenKnoepfe[aufgabe] = knopf;
            zeile.AddChild(titel);
            zeile.AddChild(knopf);
            panel.AddChild(zeile);
        }
        _tastenMeldung = new LernText("", AppStil.Klein, false, AppStil.F(_p, "red")) { Visible = false };
        panel.AddChild(_tastenMeldung);
        panel.AddChild(new LernText(TonTexte.TastenSatz, AppStil.Klein, false, AppStil.F(_p, "muted")));
        var standard = LernTeile.Knopf(TonTexte.Standard, false, _p);
        standard.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        standard.Pressed += () => TastenStandard();
        panel.AddChild(standard);
        ControllerAnhaengen(panel);
        return panel;
    }

    private static Control MitAbstand(Control c, int oben = GruppenAbstand)
    {
        var rand = new MarginContainer();
        rand.AddThemeConstantOverride("margin_top", oben);
        rand.AddChild(c);
        return rand;
    }

    private Schalter SchalterBauen(string text, bool an) => new(_p, AppStil.Text(text, AppStil.Normal, false, AppStil.F(_p, "text")), text, an);

    /// <summary>Schalter mit gespeichertem Wert: bei Fehlschlag zeigt er wieder, was gilt (nie still verloren).</summary>
    private Schalter Gespeichert(string text, Func<bool> lesen, Action<System.Text.Json.Nodes.JsonObject, bool> schreiben, Action<bool> gilt)
    {
        var schalter = SchalterBauen(text, lesen());
        schalter.Geschaltet += an =>
        {
            if (_setzen)
            {
                return;
            }
            if (Ergebnis(Zustand.Aendere(w => schreiben(w, an))))
            {
                gilt(an);
            }
            else
            {
                _setzen = true;
                schalter.An = lesen();
                _setzen = false;
            }
        };
        return schalter;
    }

    private void AntippenSchalterAnhaengen(VBoxContainer panel)
    {
        panel.AddChild(Gespeichert(SpielProbeTexte.AntippenGehen, () => Gehbedienung.Lesen(Zustand.Werte), Gehbedienung.Wert, an => Gehbedienung.AntippenAn = an));
        panel.AddChild(new LernText(SpielProbeTexte.AntippenGehenSatz, AppStil.Klein, false, AppStil.F(_p, "muted")));
        panel.AddChild(new LernText(SpielProbeTexte.SticksSatz, AppStil.Klein, false, AppStil.F(_p, "muted")));
        panel.AddChild(MitAbstand(Gespeichert(SpielProbeTexte.UmsehenLinksRechts, () => Umsehbedienung.Lesen(Zustand.Werte, Umsehbedienung.SchluesselLinksRechts),
            (w, an) => Umsehbedienung.Wert(w, Umsehbedienung.SchluesselLinksRechts, an), an => Umsehbedienung.LinksRechts = an)));
        panel.AddChild(Gespeichert(SpielProbeTexte.UmsehenObenUnten, () => Umsehbedienung.Lesen(Zustand.Werte, Umsehbedienung.SchluesselObenUnten),
            (w, an) => Umsehbedienung.Wert(w, Umsehbedienung.SchluesselObenUnten, an), an => Umsehbedienung.ObenUnten = an));
        panel.AddChild(new LernText(SpielProbeTexte.UmsehenSatz, AppStil.Klein, false, AppStil.F(_p, "muted")));
        panel.AddChild(MitAbstand(Gespeichert(SpielProbeTexte.IchWackeln, () => Ichwackeln.WackeltAn(Zustand.Werte), Ichwackeln.Wert, an => Ichwackeln.Ruhig = !an)));
        panel.AddChild(new LernText(SpielProbeTexte.IchWackelnSatz, AppStil.Klein, false, AppStil.F(_p, "muted")));
        BlickfeldAnhaengen(panel);
        _empfindlich.Clear();
        EmpfindlichkeitAnhaengen(panel, Empfindlichkeit.Maus, SpielProbeTexte.EmpfindlichkeitMaus);
        EmpfindlichkeitAnhaengen(panel, Empfindlichkeit.StickLinks, SpielProbeTexte.EmpfindlichkeitStickLinks);
        EmpfindlichkeitAnhaengen(panel, Empfindlichkeit.StickRechts, SpielProbeTexte.EmpfindlichkeitStickRechts);
        panel.AddChild(new LernText(SpielProbeTexte.EmpfindlichkeitSatz, AppStil.Klein, false, AppStil.F(_p, "muted")));
        if (!Pc)
        {
            KnoepfeAnordnenAnhaengen(panel);
        }
    }

    /// <summary>Regler ohne Namen davor (Titel steht darueber): Schieber und Zahl rechts (fett, Mindestbreite x Faktor).</summary>
    private (Control Zeile, HSlider Regler) ReglerZeile(double min, double max, double schritt, int wert, Func<int, string> text, int zahlBreite, Action<int> geaendert)
    {
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 12);
        var regler = new HSlider
        {
            MinValue = min, MaxValue = max, Step = schritt, Value = wert, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(0, 50),
        };
        ReglerStil(regler, AppStil.F(_p, Optionen.Farbe(Optionen.Tasten)));
        var zahl = AppStil.Text(text(wert), AppStil.Normal, true, AppStil.F(_p, "text"));
        zahl.CustomMinimumSize = new Vector2((float)(zahlBreite * AppStil.Faktor), 0);
        zahl.HorizontalAlignment = HorizontalAlignment.Right;
        regler.ValueChanged += v =>
        {
            zahl.Text = text((int)Math.Round(v));
            if (!_setzen)
            {
                geaendert((int)Math.Round(v));
            }
        };
        zeile.AddChild(regler);
        zeile.AddChild(zahl);
        return (zeile, regler);
    }

    private Godot.Timer Spaeter(Action tun)
    {
        var t = new Godot.Timer { WaitTime = 0.5, OneShot = true };
        t.Timeout += tun;
        AddChild(t);
        return t;
    }

    private void BlickfeldAnhaengen(VBoxContainer panel)
    {
        panel.AddChild(MitAbstand(new LernText(SpielProbeTexte.Blickfeld, AppStil.Normal, false, AppStil.F(_p, "text"))));
        var (zeile, regler) = ReglerZeile(Blickfeldbedienung.Min, Blickfeldbedienung.Max, Blickfeldbedienung.Schritt, Blickfeldbedienung.Lesen(Zustand.Werte),
            g => string.Format(SpielProbeTexte.BlickfeldGrad, Blickfeldbedienung.Begrenzen(g)), 48, g =>
            {
                Blickfeldbedienung.Grad = Blickfeldbedienung.Begrenzen(g);   // das Bild folgt sofort, geschrieben wird, wenn der Regler ruht
                (_blickfeldSpeichern ??= Spaeter(() => BlickfeldSpeichern())).Start();
            });
        regler.AccessibilityName = SpielProbeTexte.Blickfeld;
        _blickfeld = regler;
        panel.AddChild(zeile);
        panel.AddChild(new LernText(SpielProbeTexte.BlickfeldSatz, AppStil.Klein, false, AppStil.F(_p, "muted")));
    }

    public bool BlickfeldSpeichern()
    {
        _blickfeldSpeichern?.Stop();
        if (_blickfeld is null)
        {
            return true;
        }
        var grad = Blickfeldbedienung.Begrenzen((int)Math.Round(_blickfeld.Value));
        if (Ergebnis(Zustand.Aendere(w => Blickfeldbedienung.Wert(w, grad))))
        {
            Blickfeldbedienung.Grad = grad;
            return true;
        }
        var gilt = Blickfeldbedienung.Lesen(Zustand.Werte);
        Blickfeldbedienung.Grad = gilt;
        _setzen = true;
        _blickfeld.Value = gilt;
        _setzen = false;
        return false;
    }

    private void EmpfindlichkeitAnhaengen(VBoxContainer panel, Empfindlichkeit art, string name)
    {
        panel.AddChild(MitAbstand(new LernText(name, AppStil.Normal, false, AppStil.F(_p, "text"))));
        var (zeile, regler) = ReglerZeile(Empfindlichkeit.Min, Empfindlichkeit.Max, Empfindlichkeit.Schritt, art.Lesen(Zustand.Werte),
            p => string.Format(SpielProbeTexte.EmpfindlichkeitProzent, Empfindlichkeit.Begrenzen(p)), 64, p =>
            {
                art.Prozent = Empfindlichkeit.Begrenzen(p);   // das Spiel folgt sofort, geschrieben wird, wenn der Regler ruht
                (_empfindlichSpeichern ??= Spaeter(() => EmpfindlichkeitSpeichern())).Start();
            });
        regler.AccessibilityName = name;
        _empfindlich.Add((art, regler));
        panel.AddChild(zeile);
    }

    public bool EmpfindlichkeitSpeichern()
    {
        _empfindlichSpeichern?.Stop();
        if (_empfindlich.Count == 0)
        {
            return true;
        }
        var werte = _empfindlich.Select(e => (e.Art, P: Empfindlichkeit.Begrenzen((int)Math.Round(e.Regler.Value)))).ToList();
        if (Ergebnis(Zustand.Aendere(w =>
        {
            foreach (var (art, p) in werte)
            {
                art.Wert(w, p);
            }
        })))
        {
            foreach (var (art, p) in werte)
            {
                art.Prozent = p;
            }
            return true;
        }
        _setzen = true;
        foreach (var (art, regler) in _empfindlich)
        {
            var gilt = art.Lesen(Zustand.Werte);
            art.Prozent = gilt;
            regler.Value = gilt;
        }
        _setzen = false;
        return false;
    }

    private void KnoepfeAnordnenAnhaengen(VBoxContainer panel)
    {
        var erster = true;
        foreach (var (art, name) in new[] { (KnopfAnordnung.Knopf.StickLinks, SpielProbeTexte.StickGehenSichtbar), (KnopfAnordnung.Knopf.StickRechts, SpielProbeTexte.StickDrehenSichtbar) })
        {
            var sch = SchalterBauen(name, KnopfAnordnung.StickSichtbar(art));
            var a0 = art;
            sch.Geschaltet += an =>
            {
                if (_setzen)
                {
                    return;
                }
                var neu = KnopfAnordnung.Ausgeblendet.Where(k => k != a0).ToHashSet();
                if (!an)
                {
                    neu.Add(a0);
                }
                if (Ergebnis(Zustand.Aendere(w => KnopfAnordnung.AusWert(w, neu))))
                {
                    KnopfAnordnung.Uebernehmen(Zustand.Werte);
                }
                else
                {
                    SticksSchalterAuffrischen();
                }
            };
            _sticksSchalter.Add((art, sch));
            panel.AddChild(erster ? MitAbstand(sch) : sch);
            erster = false;
        }
        panel.AddChild(new LernText(SpielProbeTexte.SticksSichtbarSatz, AppStil.Klein, false, AppStil.F(_p, "muted")));
        panel.AddChild(MitAbstand(new LernText(SpielProbeTexte.KnoepfeAnordnen, AppStil.Normal, false, AppStil.F(_p, "text"))));
        var knopf = LernTeile.Knopf(SpielProbeTexte.KnoepfeAnordnen, false, _p);
        knopf.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        knopf.Pressed += () => KnoepfeAnordnen?.Invoke();
        panel.AddChild(knopf);
        panel.AddChild(new LernText(SpielProbeTexte.KnoepfeAnordnenSatzNeu, AppStil.Klein, false, AppStil.F(_p, "muted")));
    }

    private void SticksSchalterAuffrischen()
    {
        _setzen = true;
        foreach (var (art, sch) in _sticksSchalter)
        {
            sch.An = KnopfAnordnung.StickSichtbar(art);
        }
        _setzen = false;
    }

    private void ControllerAnhaengen(VBoxContainer panel)
    {
        panel.AddChild(MitAbstand(new LernText(TonTexte.ControllerTitel, AppStil.Normal, true, AppStil.F(_p, "text"))));
        panel.AddChild(new LernText(TonTexte.ControllerSatz, AppStil.Klein, false, AppStil.F(_p, "muted")));
        _controllerZeilen = AppStil.Stapel(2);
        panel.AddChild(_controllerZeilen);
        ControllerZeilenNeu();
        var zurueck = LernTeile.Knopf(TonTexte.ControllerStandard, false, _p);
        zurueck.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        zurueck.Pressed += () => ControllerStandard();
        panel.AddChild(zurueck);
    }

    private void ControllerZeilenNeu()
    {
        if (_controllerZeilen is null)
        {
            return;
        }
        foreach (var k in _controllerZeilen.GetChildren())
        {
            _controllerZeilen.RemoveChild(k);
            k.QueueFree();
        }
        foreach (var zeile in Controllerbelegung.Aktuell.Zeilen())
        {
            _controllerZeilen.AddChild(new LernText(zeile, AppStil.Klein, false, AppStil.F(_p, "text_dim")));
        }
    }

    public bool ControllerStandard()
    {
        var neu = new Controllerbelegung();
        if (!Ergebnis(Zustand.Aendere(neu.Schreiben)))
        {
            return false;
        }
        Controllerbelegung.Aktuell = neu;
        ControllerZeilenNeu();
        return true;
    }

    public void TasteWarten(string aufgabe)
    {
        TastenWartenEnde();
        _wartetAuf = aufgabe;
        if (_tastenKnoepfe.TryGetValue(aufgabe, out var knopf))
        {
            knopf.Text = TonTexte.TasteDruecken;
            knopf.GrabFocus();
        }
    }

    public Tastenbelegung.Ergebnis? TasteNehmen(string taste)
    {
        if (_wartetAuf is not { } aufgabe)
        {
            return null;
        }
        if (taste == Tastenbelegung.Abbrechen)
        {
            TastenWartenEnde();
            return null;
        }
        var neu = Tastenbelegung.Aktuell.Kopie();
        var ergebnis = neu.Setzen(aufgabe, taste, out var andere);
        if (ergebnis == Tastenbelegung.Ergebnis.Ok)
        {
            if (!Ergebnis(Zustand.Aendere(neu.Schreiben)))
            {
                TastenWartenEnde();
                return ergebnis;
            }
            Tastenbelegung.Aktuell = neu;
            TastenMeldung(null);
        }
        else
        {
            TastenMeldung(ergebnis == Tastenbelegung.Ergebnis.Doppelt
                ? Tastenbelegung.DoppeltText(taste, andere!)
                : string.Format(TonTexte.Gesperrt, Tastenbelegung.Anzeige(taste)));
        }
        TastenWartenEnde();
        return ergebnis;
    }

    private void TastenMeldung(string? text)
    {
        if (_tastenMeldung is null)
        {
            return;
        }
        _tastenMeldung.Text = text ?? "";
        _tastenMeldung.Visible = text is not null;
    }

    private void TastenWartenEnde()
    {
        _wartetAuf = null;
        foreach (var (aufgabe, knopf) in _tastenKnoepfe)
        {
            knopf.Text = Tastenbelegung.Aktuell.AnzeigeFuer(aufgabe);
        }
    }

    public bool TastenStandard()
    {
        var neu = new Tastenbelegung();
        if (!Ergebnis(Zustand.Aendere(neu.Schreiben)))
        {
            return false;
        }
        Tastenbelegung.Aktuell = neu;
        TastenMeldung(null);
        TastenWartenEnde();
        return true;
    }
}
