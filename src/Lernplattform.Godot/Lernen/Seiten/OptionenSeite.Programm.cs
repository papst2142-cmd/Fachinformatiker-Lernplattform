using System.Text.Json.Nodes;
using Godot;
using Lernplattform.Core.Hilfe;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;
using Update = Lernplattform.Aktualisierung.Aktualisierung;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Gruppe PROGRAMM und Karte "Programm beenden" wie OptionenSeite der App: "Rundgang und Hilfe" (Text, [Rundgang starten]
/// [Hilfe oeffnen], Name hoechstens 520 breit, Start 380), "Über das Programm" (Text, Knoepfe volle Breite: Lizenz, Fremdsoftware,
/// Lizenzen; die Lizenzen je Bestandteil als Klappe, Text erst beim Aufklappen), "Programm beenden" (Satz, Knopf, ohne Rueckfrage).
/// </summary>
internal sealed partial class OptionenSeite
{
    /// <summary>"Rundgang starten" (der Rundgang haengt sich in der Seitenwahl an).</summary>
    public event Action? RundgangStarten;

    /// <summary>"Hilfe oeffnen".</summary>
    public event Action? HilfeOeffnen;

    /// <summary>"Programm beenden" (Handy-Karte; wie der Knopf der Seitenleiste).</summary>
    public event Action? Beenden;

    /// <summary>Start-Test: Knopf "Programm beenden" der Karte (nur am Handy angezeigt).</summary>
    public Button? BeendenKnopf { get; private set; }

    private Control BeendenKarte()
    {
        var knopf = LernTeile.Knopf(Navigation.ProgrammBeenden, true, _p);
        knopf.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        knopf.Pressed += () => Beenden?.Invoke();
        BeendenKnopf = knopf;
        var panel = AppStil.Stapel(8);
        panel.AddChild(new LernText(Navigation.BeendenSatz, AppStil.Normal, false, AppStil.F(_p, "text_dim")));
        panel.AddChild(MitAbstandUnten(knopf, 8));
        return panel;
    }

    private Control RundgangUndHilfe()
    {
        var panel = AppStil.Stapel(8);
        panel.AddChild(new LernText(RundgangTexte.OptionenText, AppStil.Klein, false, AppStil.F(_p, "text_dim")));
        var starten = LernTeile.Knopf(RundgangTexte.RundgangStarten, true, _p);
        starten.Pressed += () => RundgangStarten?.Invoke();
        var hilfe = LernTeile.Knopf(RundgangTexte.HilfeOeffnen, false, _p);
        hilfe.Pressed += () => HilfeOeffnen?.Invoke();
        var reihe = AppStil.Umbruch();
        reihe.AddChild(starten);
        reihe.AddChild(hilfe);
        panel.AddChild(MitAbstandOben(MitAbstandUnten(reihe, 8), 4));   // Knopf-Rand unten 8 wie Schrift.Knopf der App
        panel.AddChild(MitAbstandOben(Abschnitt(RundgangTexte.Name), 10));
        _name = LernTeile.Feld(_p, RundgangTexte.NameZusatz, 0, 520, begrenzt: true);
        _name.Text = Einrichten.NameLesen(Zustand.Werte);
        _name.AccessibilityName = RundgangTexte.Name;
        _name.CustomMinimumSize = new Vector2(0, 32);
        _name.FocusExited += NameSpeichern;
        _name.TextSubmitted += _ => NameSpeichern();
        // FW9 (Sammelliste 192): 380 breit, hoechstens 520 und nie breiter als die Karte (schmal, grosse Schrift)
        panel.AddChild(new Begrenzer(_name, () => 380));
        panel.AddChild(new LernText(HilfeTexte.NameHinweis, AppStil.Klein, false, AppStil.F(_p, "muted")));
        return panel;
    }

    /// <summary>_save_name: bereinigt speichern (nur einstellungen.json), nur wenn er sich aendert; danach rechnet das Dashboard neu.</summary>
    private void NameSpeichern()
    {
        if (_name is null)
        {
            return;
        }
        var text = _name.Text;
        if (Einrichten.NameSetzen((JsonObject)Zustand.Werte.DeepClone(), text)
            && !Ergebnis(Zustand.Aendere(w => Einrichten.NameSetzen(w, text))))
        {
            _name.Text = Einrichten.NameLesen(Zustand.Werte);
            return;
        }
        var name = Einrichten.NameBereinigen(text);
        if (_name.Text != name)
        {
            _name.Text = name;
        }
    }

    // -- Über das Programm ---------------------------------------------------

    private Control Ueber()
    {
        var text = UeberTexte.Programmname + " Version " + Update.Anzeige + "\n" + UeberTexte.Copyright + "\n\n"
            + UeberTexte.Beschreibung + "\n\n" + UeberTexte.Hinweis + "\n\n" + UeberTexte.ClaudeHinweis;
        var panel = AppStil.Stapel(10);
        panel.AddChild(new LernText(text, 13, false, AppStil.F(_p, "text_dim")));
        // A 0.61.0 (Sammelliste 284): Lizenztext als Text im Bildlauf, kein Nur-Lese-Feld
        var anzeigeText = new LernText("", AppStil.Normal, false, AppStil.F(_p, "text")) { AccessibilityName = VorleseTexte.Lizenztext };
        var rand = new MarginContainer();
        foreach (var (seite, wert) in (ReadOnlySpan<(string, int)>)[("left", 10), ("right", 10), ("top", 8), ("bottom", 8)])
        {
            rand.AddThemeConstantOverride("margin_" + seite, wert);
        }
        rand.AddChild(anzeigeText);
        anzeigeText.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rand.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var lauf = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(0, 360) };
        lauf.AddChild(rand);
        var anzeige = new PanelContainer { Visible = false };
        anzeige.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = AppStil.F(_p, "card_alt"), CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
        });
        anzeige.AddChild(lauf);
        // Phase 8 W2 (Sammelliste 74, Nico 5a): volle Lizenztexte, erst beim ersten Klick aufgebaut
        var lizenzen = AppStil.Stapel(10);
        lizenzen.Visible = false;
        var reihe = AppStil.Stapel(10);
        foreach (var (knopfText, datei) in (ReadOnlySpan<(string, string)>)[(UeberTexte.KnopfLizenz, "LICENSE.txt"), (UeberTexte.KnopfFremd, "THIRD_PARTY_NOTICES.txt")])
        {
            var knopf = LernTeile.Knopf(knopfText, false, _p);
            knopf.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            knopf.Pressed += () =>
            {
                anzeigeText.Text = Eingebettet(datei);
                anzeige.Visible = true;
                lizenzen.Visible = false;
                // die Hoehe richtet sich nach dem Text, hoechstens 360 (MaxHeight der App)
                Callable.From(() => lauf.CustomMinimumSize = new Vector2(0, Math.Min(360, rand.GetCombinedMinimumSize().Y))).CallDeferred();
            };
            reihe.AddChild(knopf);
        }
        var lizenzKnopf = LernTeile.Knopf(UeberTexte.KnopfLizenzen, false, _p);
        lizenzKnopf.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        LizenzenOeffnen = () => LizenzenZeigen(lizenzen, anzeige);
        lizenzKnopf.Pressed += () => LizenzenOeffnen();
        reihe.AddChild(lizenzKnopf);
        LizenzenTeil = lizenzen;
        panel.AddChild(reihe);
        panel.AddChild(anzeige);
        panel.AddChild(lizenzen);
        return panel;
    }

    /// <summary>Wie ein Klick auf "Lizenzen" (Proben).</summary>
    internal Action? LizenzenOeffnen { get; private set; }

    internal VBoxContainer? LizenzenTeil { get; private set; }

    /// <summary>"Lizenzen": je Bestandteil eine Klappe (Titel aus THIRD_PARTY_LICENSES.txt); der Text entsteht erst beim Aufklappen.</summary>
    private void LizenzenZeigen(VBoxContainer lizenzen, Control anzeige)
    {
        anzeige.Visible = false;
        lizenzen.Visible = true;
        if (lizenzen.GetChildCount() > 0)
        {
            return;
        }
        var (vorspann, teile) = Lizenztexte.Zerlegen(Eingebettet("THIRD_PARTY_LICENSES.txt"));
        lizenzen.AddChild(new LernText(vorspann.Trim(), AppStil.Klein, false, AppStil.F(_p, "text_dim")));
        foreach (var teil in teile)
        {
            var inhalt = AppStil.Stapel(0);
            var kopf = AppStil.Text(Lizenztexte.Brechbar(teil.Titel), AppStil.Normal, true, AppStil.F(_p, "text"));
            kopf.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            kopf.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var klappe = new Klappe(_p, kopf, inhalt, teil.Titel, "card_alt", 12);
            klappe.Geklappt += auf =>
            {
                if (auf && inhalt.GetChildCount() == 0)
                {
                    foreach (var block in teil.Bloecke)
                    {
                        inhalt.AddChild(new LernText(block, AppStil.Klein, false, AppStil.F(_p, "text_soft")));
                    }
                }
            };
            lizenzen.AddChild(klappe);
        }
    }

    private static string Eingebettet(string datei)
    {
        using var strom = typeof(OptionenSeite).Assembly.GetManifestResourceStream("texte/" + datei);
        return strom is null ? "" : new StreamReader(strom).ReadToEnd();
    }
}
