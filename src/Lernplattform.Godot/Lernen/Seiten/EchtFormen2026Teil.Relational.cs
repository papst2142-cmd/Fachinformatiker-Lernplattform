using System.Globalization;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Views;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// Antwortform "relational" (Format 7, Nico L-24 Frage 3 b) wie EchtRelationalTeil der App: Formular je Tabelle, ein Feld je Attribut
/// mit Kaestchen PK und FK, bei FK die Zieltabelle waehlen. Gespeichert wird die Schreibweise der Pruefung, je Zeile eine Tabelle
/// <c>Tier(TierNr [PK], Name, HalterNr [FK Tierhalter])</c> (Lesen: <see cref="EchtRelationalSchreibweise"/> der App, verlinkt); die
/// Vorgabe steht schon da. Darunter zeigt das Programm, wie es das Modell versteht, und Hinweise (ohne Punkte).
/// </summary>
internal sealed partial class EchtRelationalTeil : VBoxContainer, IEchtEingabe2026
{
    private sealed record AttributFelder(LineEdit Name, CheckBox Pk, CheckBox Fk, OptionButton Ziel);

    private sealed record TabellenFelder(LineEdit Name, List<AttributFelder> Attribute);

    /// <summary>Stand des Formulars beim Umbau (FK-Kaestchen und Zieltabelle getrennt, damit nichts verloren geht).</summary>
    private sealed record AttributStand(string Name, bool Pk, bool Fk, string Ziel);

    private sealed record TabellenStand(string Name, IReadOnlyList<AttributStand> Attribute);

    private readonly Palette _p;
    private readonly bool _bearbeitbar;
    private readonly Action _geaendert;
    private readonly VBoxContainer _karten = AppStil.Stapel(8);
    private readonly VBoxContainer _vorschau = AppStil.Stapel(4);
    private readonly List<TabellenFelder> _tabellen = [];
    private bool _baut;

    public EchtRelationalTeil(Palette p, IReadOnlyList<EchtRelTabelle> vorgabe, string text, bool bearbeitbar, Action geaendert)
    {
        (_p, _bearbeitbar, _geaendert) = (p, bearbeitbar, geaendert);
        AddThemeConstantOverride("separation", 8);
        var fehler = new List<string>();
        var anfang = (text.Trim().Length > 0 ? Lesen(text, fehler) : vorgabe)
            .Select(t => new TabellenStand(t.Name, t.Attribute.Select(a => new AttributStand(a.Name, a.Pk, a.Fk.Length > 0, a.Fk)).ToList())).ToList();
        AddChild(Eingabe2026.Hinweis(p, EchtFormen2026Texte.RelHinweis));
        AddChild(_karten);
        if (bearbeitbar)
        {
            AddChild(Eingabe2026.KnopfRand(Eingabe2026.Knopf(p, EchtFormen2026Texte.TabelleAnfuegen,
                () => Umbauen(t => t.Add(new TabellenStand("", [new AttributStand("", false, false, "")]))))));
        }
        AddChild(LernTeile.Beschriftung(EchtFormen2026Texte.SoVersteht, p));
        AddChild(_vorschau);
        Aufbauen(anfang);
    }

    /// <summary>Das Modell aus den Feldern (leere Attribute fallen weg).</summary>
    public IReadOnlyList<EchtRelTabelle> Tabellen => _tabellen.Select(t => new EchtRelTabelle((t.Name.Text ?? "").Trim(), t.Attribute
        .Where(a => (a.Name.Text ?? "").Trim().Length > 0)
        .Select(a => new EchtRelAttribut((a.Name.Text ?? "").Trim(), a.Pk.ButtonPressed, a.Fk.ButtonPressed ? Ziel(a.Ziel) : "")).ToList()))
        .Where(t => t.Name.Length > 0 || t.Attribute.Count > 0).ToList();

    private static string Ziel(OptionButton c) => Eingabe2026.Gewaehlt(c);

    /// <summary>Stand aus der Schreibweise der Pruefung setzen (Tests, Fotos), wie beim Oeffnen.</summary>
    public void Setzen(string text)
    {
        Aufbauen(Lesen(text, []).Select(t => new TabellenStand(t.Name, t.Attribute.Select(a => new AttributStand(a.Name, a.Pk, a.Fk.Length > 0, a.Fk)).ToList())).ToList());
        _geaendert();
    }

    public string Json => string.Join("\n", Tabellen.Select(EchtFormen2026.Darstellung));

    /// <summary>Zeilen lesen; nicht lesbare Zeilen kommen in <paramref name="fehler"/>.</summary>
    public static IReadOnlyList<EchtRelTabelle> Lesen(string text, List<string> fehler) => EchtRelationalSchreibweise.Lesen(text, fehler);

    private void Umbauen(Action<List<TabellenStand>> aenderung)
    {
        var jetzt = _tabellen.Select(t => new TabellenStand(t.Name.Text ?? "", t.Attribute.Select(a => new AttributStand(a.Name.Text ?? "",
            a.Pk.ButtonPressed, a.Fk.ButtonPressed, Ziel(a.Ziel))).ToList())).ToList();
        aenderung(jetzt);
        Aufbauen(jetzt);
        _geaendert();
    }

    private void Aufbauen(IReadOnlyList<TabellenStand> tabellen)
    {
        _baut = true;
        _tabellen.Clear();   // vor dem Abbau: ein Feld, das dabei den Fokus verliert, sieht keine alten Tabellen mehr
        Eingabe2026.Leeren(_karten);
        var namen = tabellen.Select(t => t.Name.Trim()).Where(n => n.Length > 0).ToList();
        for (var ti = 0; ti < tabellen.Count; ti++)
        {
            var t = tabellen[ti];
            var nr = ti;
            // Breite nach Platz (hoechstens 320): bei grosser Schrift am Handy ragte ein festes, mitwachsendes Feld aus der Karte
            var name = Eingabe2026.Feld(_p, t.Name, EchtFormen2026Texte.Tabelle + " " + (ti + 1).ToString(CultureInfo.InvariantCulture) + EchtFormen2026Texte.TabelleName,
                _bearbeitbar, Neu);
            name.PlaceholderText = EchtFormen2026Texte.Tabellenname;
            name.FocusExited += Zielnamen;
            var felder = new TabellenFelder(name, []);
            _tabellen.Add(felder);
            var inhalt = AppStil.Stapel(6);
            var kopf = new HBoxContainer();
            kopf.AddThemeConstantOverride("separation", 0);
            var titel = Eingabe2026.Einzeilig(new LernText(EchtFormen2026Texte.Tabelle, AppStil.Normal, true, AppStil.F(_p, "accent")));
            kopf.AddChild(Eingabe2026.Rand(titel, 0, 8, 0, mittig: true));
            kopf.AddChild(new MittigBegrenzt(name, 320));
            inhalt.AddChild(kopf);
            for (var ai = 0; ai < t.Attribute.Count; ai++)
            {
                var a = t.Attribute[ai];
                var anr = ai;
                // Name fuer Screenreader und Start-Test: Tabellenname, bei neuer Tabelle ohne Namen "Tabelle <Nr>"
                var wo = (t.Name.Trim().Length > 0 ? t.Name.Trim() : EchtFormen2026Texte.Tabelle + " " + (ti + 1).ToString(CultureInfo.InvariantCulture))
                    + EchtFormen2026Texte.AttributNr + (ai + 1).ToString(CultureInfo.InvariantCulture);
                var feld = Eingabe2026.Feld(_p, a.Name, wo, _bearbeitbar, Neu, 130);
                feld.PlaceholderText = EchtFormen2026Texte.Attribut;
                var pk = Kaestchen(EchtFormen2026Texte.Pk, wo + EchtFormen2026Texte.Primaerschluessel, a.Pk);
                var fk = Kaestchen(EchtFormen2026Texte.Fk, wo + EchtFormen2026Texte.Fremdschluessel, a.Fk);
                var auswahl = Eingabe2026.Auswahl(_p, namen, wo + EchtFormen2026Texte.ZeigtAuf, namen.IndexOf(a.Ziel), _bearbeitbar, Neu);
                Eingabe2026.Platzhalter(auswahl, EchtFormen2026Texte.TabelleWaehlen);
                felder.Attribute.Add(new AttributFelder(feld, pk, fk, auswahl));
                var zeile = Eingabe2026.Reihe();
                foreach (var c in new Control[] { feld, pk, fk })
                {
                    zeile.AddChild(Eingabe2026.Rand(c, 0, 10, 4, mittig: true));
                }
                if (_bearbeitbar)
                {
                    var weg = Eingabe2026.Knopf(_p, EchtFormen2026Texte.Weg, () => Umbauen(l => l[nr] = l[nr] with { Attribute = l[nr].Attribute.Where((_, k) => k != anr).ToList() }));
                    weg.AccessibilityName = wo + EchtFormen2026Texte.Loeschen;
                    zeile.AddChild(Eingabe2026.Rand(weg, 0, 10, 4, mittig: true));
                }
                var zielRand = Eingabe2026.Rand(auswahl, 0, 10, 4, mittig: true);
                zielRand.Visible = a.Fk;
                fk.Toggled += an =>
                {
                    zielRand.Visible = an;
                    Neu();
                };
                zeile.AddChild(zielRand);
                inhalt.AddChild(zeile);
            }
            if (_bearbeitbar)
            {
                var unten = Eingabe2026.Reihe();
                var neu = Eingabe2026.Knopf(_p, EchtFormen2026Texte.AttributAnfuegen, () => Umbauen(l => l[nr] = l[nr] with
                {
                    Attribute = [.. l[nr].Attribute, new AttributStand("", false, false, "")],
                }));
                unten.AddChild(Eingabe2026.Rand(neu, 0, 8, 4));
                unten.AddChild(Eingabe2026.KnopfRand(Eingabe2026.Knopf(_p, EchtFormen2026Texte.TabelleLoeschen, () => Umbauen(l => l.RemoveAt(nr)))));
                inhalt.AddChild(unten);
            }
            _karten.AddChild(Eingabe2026.Karte(_p, inhalt));
        }
        _baut = false;
        Vorschau();
    }

    private CheckBox Kaestchen(string text, string name, bool an)
    {
        var k = PruefTeile.Haken(_p, text, AppStil.Normal, "text", an);
        k.AutowrapMode = TextServer.AutowrapMode.Off;
        k.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        k.CustomMinimumSize = new Vector2(0, 40);
        k.Disabled = !_bearbeitbar;
        k.AccessibilityName = name;
        k.Toggled += _ => Neu();
        return k;
    }

    /// <summary>Nach dem Umbenennen einer Tabelle: Auswahl der Zieltabellen neu fuellen (gewaehlter Name bleibt, wenn es ihn noch gibt).</summary>
    private void Zielnamen()
    {
        var namen = _tabellen.Select(t => (t.Name.Text ?? "").Trim()).Where(n => n.Length > 0).ToList();
        var baute = _baut;
        _baut = true;
        foreach (var a in _tabellen.SelectMany(t => t.Attribute))
        {
            var war = Ziel(a.Ziel);
            if (!Enumerable.Range(0, a.Ziel.ItemCount).Select(i => a.Ziel.GetItemText(i)).SequenceEqual(namen))
            {
                Eingabe2026.Eintraege(a.Ziel, namen, namen.IndexOf(war));
            }
        }
        _baut = baute;
    }

    private void Neu()
    {
        if (_baut)
        {
            return;
        }
        Vorschau();
        _geaendert();
    }

    private void Vorschau()
    {
        Eingabe2026.Leeren(_vorschau);
        var fehler = new List<string>();
        var tabellen = Tabellen;
        Label Teil(string text, bool fett, string farbe, bool unterstrichen = false)
        {
            var l = unterstrichen ? new UnterstrichenText { Text = text } : AppStil.Text(text, AppStil.Normal, fett, AppStil.F(_p, farbe));
            if (unterstrichen)
            {
                AppStil.Schrift(l, AppStil.Normal, fett);
                l.AddThemeColorOverride("font_color", AppStil.F(_p, farbe));
            }
            l.VerticalAlignment = VerticalAlignment.Top;
            return Eingabe2026.Einzeilig(l);
        }
        foreach (var t in tabellen)
        {
            var zeile = Eingabe2026.Reihe();
            zeile.AddChild(Teil(t.Name + " ( ", true, "text"));
            for (var i = 0; i < t.Attribute.Count; i++)
            {
                var a = t.Attribute[i];
                // nur der Name ist unterstrichen, nicht das Komma danach
                zeile.AddChild(Teil((a.Fk.Length > 0 ? "↑" : "") + a.Name, false, a.Fk.Length > 0 ? "accent" : "text", a.Pk));
                if (i < t.Attribute.Count - 1)
                {
                    zeile.AddChild(Teil(", ", false, "text"));
                }
            }
            zeile.AddChild(Teil(" )", true, "text"));
            _vorschau.AddChild(zeile);
        }
        foreach (var h in fehler.Concat(EchtFormen2026.Hinweise(tabellen)))
        {
            _vorschau.AddChild(new LernText(EchtFormen2026Texte.RelHinweisVorsatz + h, AppStil.Klein, false, AppStil.F(_p, "yellow")));
        }
        _vorschau.AddChild(Eingabe2026.Hinweis(_p, EchtFormen2026Texte.RelLegende));
    }
}
