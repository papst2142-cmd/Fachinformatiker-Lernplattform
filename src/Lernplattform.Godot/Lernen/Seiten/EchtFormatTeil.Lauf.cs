using System.Globalization;
using System.Text.Json.Nodes;
using Godot;
using Json = Lernplattform.Core.Pruefung.Json;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>U3 (GU 72): Lauf der Pruefung im echten Format wie der Abschnitt "Lauf" von Views/EchtFormatTeil der App.</summary>
internal sealed partial class EchtFormatTeil
{
    private void LaufZeigen()
    {
        _leeren();
        Aktiv = true;
        var satz = _a.Satz!;
        _uhr = Text("", 30, true, "accent");
        var verbleibend = Text(PruefungTexte.Verbleibend, AppStil.Klein, false, "muted");
        verbleibend.AutowrapMode = TextServer.AutowrapMode.Off;
        var abgeben = Knopf(Uebung ? EchtTexte.UebungAuswerten : PruefungTexte.Abgeben, true);
        abgeben.Pressed += () => _ = AbgebenAsync(auto: false);
        var abbrechen = Knopf(Uebung ? EchtTexte.UebungZurListe : PruefungTexte.Abbrechen, false);
        abbrechen.Pressed += () =>
        {
            if (Uebung)
            {
                UebungZurListe();
            }
            else
            {
                _ = AbbrechenAsync();
            }
        };
        _fortschritt = Text("", AppStil.Klein, false, "muted");
        var reihe = AppStil.Umbruch();
        var uhrZeile = new HBoxContainer();
        uhrZeile.AddThemeConstantOverride("separation", 0);
        _uhr.AutowrapMode = TextServer.AutowrapMode.Off;
        uhrZeile.AddChild(_uhr);
        var unten = new MarginContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkEnd };
        unten.AddThemeConstantOverride("margin_left", 10);
        unten.AddThemeConstantOverride("margin_bottom", 6);
        unten.AddChild(verbleibend);
        uhrZeile.AddChild(unten);
        var uhrRand = new MarginContainer();
        uhrRand.AddThemeConstantOverride("margin_right", 16);
        uhrRand.AddThemeConstantOverride("margin_bottom", 8);
        uhrRand.AddChild(uhrZeile);
        reihe.AddChild(uhrRand);
        reihe.AddChild(abgeben);
        reihe.AddChild(abbrechen);
        var kopf = AppStil.Stapel(6);
        if (AmStueckFuerLauf() is { } amStueck)
        {
            var fr = Fachrichtung.Nach(Json.Text(amStueck["fachrichtung"]) ?? Zustand.Sicht);
            var wiso = fr.Bereich(EchtAmStueck.Wiso).Minuten;
            var banner = EchtAmStueck.Teil(amStueck) == 0
                ? Beschriftungen.Einsetzen(EchtTexte.AmStueckBanner1, fr.Bereich(EchtSaetze.B2).Minuten, wiso)
                : Beschriftungen.Einsetzen(EchtTexte.AmStueckBanner2, wiso);
            var bannerRand = new MarginContainer();
            bannerRand.AddThemeConstantOverride("margin_bottom", 6);
            bannerRand.AddChild(Kasten(Lern(banner, AppStil.Klein, true, "text"), 8, 10, 6, rand: false));
            kopf.AddChild(bannerRand);
        }
        kopf.AddChild(reihe);
        kopf.AddChild(_fortschritt);
        if (Uebung)
        {
            // U525 U0: ohne Uhr und ohne Zeitfrage; „Auswerten“ und „Zurück zur Liste“
            uhrRand.Visible = false;
            _uhr = null;
        }
        _koerper.AddChild(Kopf(Uebung ? EchtTexte.UebungKopf : BereichName, satz.Firma, kopf));
        _reiterPillen = new PillenReihe(_p, Reiter(satz, mitZeitfrage: !Uebung && (!ProbeLauf || satz.Zeitfrage.Text.Length > 0), ausgang: true), _reiter, w =>
        {
            Festhalten();
            _reiter = w;
            LaufMalen();
            Oben();
        });
        _koerper.AddChild(_reiterPillen);
        _umschalter = new PillenReihe(_p, [("a", EchtTexte.AufgabeUmschalter), ("n", UmschalterText(satz, satz.Aufgaben[0]))], _anlagen ? "n" : "a", w =>
        {
            Festhalten();
            _anlagen = w == "n";
            LaufMalen();
        });
        _koerper.AddChild(_umschalter);
        _inhalt = AppStil.Stapel(14);
        _koerper.AddChild(_inhalt);
        LaufMalen();
        Ticken();
        if (_a.ImLauf && !_a.Probe && !Uebung)
        {
            _takt.Start();
        }
    }

    /// <summary>BringIntoView der ersten Karte: an den Anfang des Koerpers rollen.</summary>
    private void Oben()
    {
        for (Node? n = _koerper; n is not null; n = n.GetParent())
        {
            if (n is ScrollContainer rollen)
            {
                rollen.ScrollVertical = Math.Min(rollen.ScrollVertical, (int)_koerper.GetGlobalRect().Position.Y - (int)rollen.GetGlobalRect().Position.Y + rollen.ScrollVertical);
                return;
            }
        }
    }

    private static IEnumerable<(string, string)> Reiter(EchtSatz satz, bool mitZeitfrage, bool ausgang = false)
    {
        if (mitZeitfrage || ausgang)
        {
            yield return (Ausgang, EchtTexte.Ausgangssituation);
        }
        for (var n = 0; n < satz.Aufgaben.Count; n++)
        {
            yield return (Nummer(n + 1), Beschriftungen.Einsetzen(EchtTexte.AufgabeKurz, n + 1, satz.Aufgaben[n].Punkte));
        }
        if (mitZeitfrage)
        {
            yield return (Zeit, EchtTexte.Zeitfrage);
        }
    }

    private static void Leeren(Container c)
    {
        foreach (var k in c.GetChildren())
        {
            c.RemoveChild(k);
            k.QueueFree();
        }
    }

    private void LaufMalen()
    {
        var satz = _a.Satz!;
        var zustand = _a.Zustand!;
        Leeren(_inhalt!);
        _felder.Clear();
        _zweiSpalten = ZweiSpalten;
        var aufgabeReiter = _reiter is not (Ausgang or Zeit);
        var mitAnlagen = aufgabeReiter && satz.Aufgaben[int.Parse(_reiter, CultureInfo.InvariantCulture) - 1].Teile.Any(t => t.Anlagen.Count > 0);
        var mitBaukasten = aufgabeReiter && _a.ImLauf && EchtAnlagenAnzeige.VolleBreite(satz.Aufgaben[int.Parse(_reiter, CultureInfo.InvariantCulture) - 1]);
        var ohneAnlage = Uebung && satz.Anlagen.Count == 0;
        if (ohneAnlage)
        {
            _anlagen = false;
        }
        _umschalter!.Visible = aufgabeReiter && !ohneAnlage && !(_zweiSpalten && mitAnlagen && !mitBaukasten);
        if (_reiter == Ausgang)
        {
            var text = AppStil.Stapel(8);
            foreach (var zeile in satz.Ausgangssituation)
            {
                text.AddChild(Lern(zeile, AppStil.Normal, false, "text_soft"));
            }
            text.AddChild(Abstand(Lern(EchtTexte.Regeln, AppStil.Klein, false, "muted"), 6));
            _inhalt!.AddChild(Kopf(EchtTexte.Ausgangssituation, satz.Firma, text));
        }
        else if (_reiter == Zeit)
        {
            var liste = AppStil.Stapel(6);
            liste.AddChild(Lern(satz.Zeitfrage.Text, AppStil.Normal, true, "text"));
            var gruppe = new ButtonGroup { AllowUnpress = false };
            for (var i = 0; i < satz.Zeitfrage.Optionen.Count; i++)
            {
                var nr = i;
                liste.AddChild(Option(satz.Zeitfrage.Optionen[i], gruppe, _a.ZeitfrageWahl == i, an =>
                {
                    if (an)
                    {
                        _a.Zeitfrage(nr);
                    }
                }));
            }
            _inhalt!.AddChild(Kopf(EchtTexte.Zeitfrage, EchtTexte.ZeitfrageUntertitel, liste));
        }
        else
        {
            var n = int.Parse(_reiter, CultureInfo.InvariantCulture);
            var aufgabe = satz.Aufgaben[n - 1];
            _umschalter.Beschriften("n", UmschalterText(satz, aufgabe));
            PanelContainer AufgabeKarte()
            {
                var inhalt = AppStil.Stapel(6);
                foreach (var zeile in aufgabe.Einleitung)
                {
                    inhalt.AddChild(Tab(zeile, AppStil.Normal, "text_soft"));
                }
                foreach (var teil in aufgabe.Teile)
                {
                    inhalt.AddChild(Abstand(Teilkopf(teil), 14));
                    inhalt.AddChild(Antwortfelder(n, teil, zustand));
                }
                return Kopf(Beschriftungen.Einsetzen(EchtTexte.AufgabeTitel, n, aufgabe.Titel), EchtTexte.PunkteText(aufgabe.Punkte), inhalt);
            }
            if (_zweiSpalten && mitAnlagen && mitBaukasten && !_anlagen)
            {
                _inhalt!.AddChild(AufgabeKarte());
                foreach (var anlage in AnlagenVon(satz, aufgabe))
                {
                    _inhalt.AddChild(LaufAnlage(anlage));
                }
            }
            else if (_zweiSpalten && mitAnlagen)
            {
                // breiter PC: links die Aufgabe (11 Teile), rechts ihre Anlagen (9 Teile), 14 dazwischen
                var spalten = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                spalten.AddThemeConstantOverride("separation", 14);
                var links = AufgabeKarte();
                links.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                links.SizeFlagsStretchRatio = 11;
                links.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
                var rechts = AppStil.Stapel(14);
                rechts.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                rechts.SizeFlagsStretchRatio = 9;
                foreach (var anlage in AnlagenVon(satz, aufgabe))
                {
                    rechts.AddChild(LaufAnlage(anlage));
                }
                spalten.AddChild(links);
                spalten.AddChild(rechts);
                _inhalt!.AddChild(spalten);
            }
            else if (_anlagen)
            {
                foreach (var anlage in AnlagenVon(satz, aufgabe))
                {
                    _inhalt!.AddChild(LaufAnlage(anlage));
                }
            }
            else
            {
                _inhalt!.AddChild(AufgabeKarte());
            }
        }
        FortschrittZeigen();
    }

    /// <summary>
    /// „Einzelne Aufgabe im echten Format“ (Pruefungsteile): Aufgabe n zum Lesen ohne Uhr und Note; mit <paramref name="loesung"/>
    /// unter jedem Teil die Musterloesung, danach die Anlagen der Aufgabe. Nichts wird gespeichert.
    /// </summary>
    internal IEnumerable<Control> Einzelaufgabe(EchtSatz satz, int n, bool loesung)
    {
        var ausgang = AppStil.Stapel(8);
        foreach (var zeile in satz.Ausgangssituation)
        {
            ausgang.AddChild(Lern(zeile, AppStil.Normal, false, "text_soft"));
        }
        yield return Kopf(EchtTexte.Ausgangssituation, satz.Firma, ausgang);
        var aufgabe = satz.Aufgaben[n - 1];
        var inhalt = AppStil.Stapel(6);
        foreach (var zeile in aufgabe.Einleitung)
        {
            inhalt.AddChild(Tab(zeile, AppStil.Normal, "text_soft"));
        }
        foreach (var teil in aufgabe.Teile)
        {
            inhalt.AddChild(Abstand(Teilkopf(teil), 14));
            if (!loesung)
            {
                continue;
            }
            inhalt.AddChild(Abstand(LernTeile.Beschriftung(EchtTexte.Loesung, _p), 8));
            foreach (var zeile in teil.Loesung)
            {
                inhalt.AddChild(Tab(zeile, AppStil.Klein, "text_soft"));
            }
            if (teil.Antwort.Struktogramm is not null || teil.Antwort.Muster is not null)
            {
                inhalt.AddChild(Abstand(LernTeile.Beschriftung(EchtTexte.Musterbild, _p), 8));
                inhalt.AddChild(Folgt(EchtTexte.Musterbild));
            }
        }
        yield return Kopf(Beschriftungen.Einsetzen(EchtTexte.AufgabeTitel, n, aufgabe.Titel), EchtTexte.PunkteText(aufgabe.Punkte), inhalt);
        foreach (var anlage in AnlagenVon(satz, aufgabe))
        {
            yield return AnlageKarte(anlage, false);
        }
    }

    private static IReadOnlyList<EchtAnlage> AnlagenVon(EchtSatz satz, EchtAufgabe aufgabe) => EchtAnlagenAnzeige.Von(satz, aufgabe);

    internal static string UmschalterText(EchtSatz satz, EchtAufgabe aufgabe) =>
        Beschriftungen.Einsetzen(EchtTexte.Anlagen, EchtAnlagenAnzeige.UmschalterZahl(satz, aufgabe));

    private PanelContainer LaufAnlage(EchtAnlage anlage) => AnlageKarte(anlage, false);

    /// <summary>Anlage als Karte: Text, Tabelle und Code wie die App; Bilder, Ausgabe und Datenauszug folgen (Hinweis).</summary>
    private PanelContainer AnlageKarte(EchtAnlage anlage, bool alsText)
    {
        var titel = Beschriftungen.Einsetzen(EchtTexte.Anlage, anlage.Nr, anlage.Titel);
        var inhalt = AppStil.Stapel(6);
        if (anlage.Datenbank is not null || anlage.Notation == EchtZeichnung.Epk || anlage.Sequenz is not null || anlage.Diagramm is not null
            || anlage.Art is EchtDaten.Ausgabe or EchtDaten.Daten || anlage.Netzplan is not null || anlage.Monitor is not null)
        {
            inhalt.AddChild(Folgt(titel));
            return Kopf(titel, null, inhalt);
        }
        switch (anlage.Art)
        {
            case "code":
                inhalt.AddChild(new Tabellenkasten(_p, string.Join("\n", anlage.Zeilen), AppStil.Klein, false, "text"));
                break;
            case "tabelle":
                inhalt.AddChild(new Tabellenkasten(_p, Tabelle(anlage.Spalten, anlage.Tabelle), AppStil.Klein, false, "text"));
                break;
            default:
                foreach (var zeile in anlage.Zeilen)
                {
                    inhalt.AddChild(Lern(zeile, AppStil.Normal, false, "text_soft"));
                }
                break;
        }
        return Kopf(titel, null, inhalt);
    }

    /// <summary>Tabelle in fester Zeichenbreite: Spalten mit " | " getrennt, Kopf unterstrichen.</summary>
    internal static string Tabelle(IReadOnlyList<string> spalten, IReadOnlyList<IReadOnlyList<string>> zeilen)
    {
        var breite = spalten.Select((s, i) => Math.Max(s.Length, zeilen.Max(z => z[i].Length))).ToList();
        string Reihe(IReadOnlyList<string> zellen) => string.Join(" | ", zellen.Select((z, i) => z.PadRight(breite[i]))).TrimEnd();
        var strich = string.Join("-+-", breite.Select(b => new string('-', b)));
        return string.Join("\n", new[] { Reihe(spalten), strich }.Concat(zeilen.Select(Reihe)));
    }

    private VBoxContainer Teilkopf(EchtTeil teil)
    {
        var kopf = AppStil.Stapel(4);
        kopf.AddChild(Text(Beschriftungen.Einsetzen(EchtTexte.HinweisPunkte, Beschriftungen.Einsetzen(EchtTexte.Teil, teil.Nr),
            EchtTexte.PunkteText(teil.Punkte)), AppStil.Normal, true, "accent"));
        foreach (var zeile in teil.Text)
        {
            kopf.AddChild(Tab(zeile, AppStil.Normal, "text"));
        }
        if (teil.ErsatzText is { } ersatz)
        {
            kopf.AddChild(Lern(ersatz, AppStil.Klein, false, "muted"));
        }
        if (teil.Englisch)
        {
            kopf.AddChild(Lern(EchtTexte.Englisch, AppStil.Klein, false, "muted"));
        }
        if (teil.Antwort.Form == EchtSaetze.FormAngaben && teil.Operator == "nennen")
        {
            kopf.AddChild(Lern(Beschriftungen.Einsetzen(EchtTexte.NurErste, Nummer(teil.Angaben)), AppStil.Klein, false, "muted"));
        }
        if (teil.Antwort.Form == EchtSaetze.FormAuswahl)
        {
            kopf.AddChild(Lern(EchtTexte.Mehrfach, AppStil.Klein, false, "muted"));
        }
        return kopf;
    }

    private VBoxContainer Antwortfelder(int n, EchtTeil teil, JsonObject zustand)
    {
        var a = teil.Antwort;
        var feld = AppStil.Stapel(6);
        switch (a.Form)
        {
            case EchtSaetze.FormZeilen:
                feld.AddChild(Eingabe(EchtBewertung.Feld(n, teil.Nr, EchtBewertung.Text), EchtTexte.Antwort, zustand, a.Zeilen));
                break;
            case EchtSaetze.FormAngaben:
                for (var i = 1; i <= teil.Angaben; i++)
                {
                    var name = Beschriftungen.Einsetzen(EchtTexte.AngabeFeld, i);
                    feld.AddChild(LernTeile.Beschriftung(name, _p));
                    feld.AddChild(Eingabe(EchtBewertung.Feld(n, teil.Nr, EchtBewertung.Angabe(i)), name, zustand, teil.Operator == "nennen" ? 1 : 2));
                }
                break;
            case EchtSaetze.FormRechnen:
                feld.AddChild(LernTeile.Beschriftung(EchtTexte.Rechenweg, _p));
                feld.AddChild(Eingabe(EchtBewertung.Feld(n, teil.Nr, EchtBewertung.Weg), EchtTexte.Rechenweg, zustand, 4));
                feld.AddChild(new FeldZeile(Text(ErgebnisName(a), AppStil.Normal, true, "text"),
                    Kurzfeld(EchtBewertung.Feld(n, teil.Nr, EchtBewertung.Ergebnis), ErgebnisName(a), zustand, 180)));
                break;
            case EchtSaetze.FormTabelle:
                for (var z = 0; z < a.Tabelle.Count; z++)
                {
                    var block = AppStil.Stapel(4);
                    for (var s = 0; s < a.Tabelle[z].Count; s++)
                    {
                        var zelle = a.Tabelle[z][s];
                        var spalte = Text(a.Spalten[s], AppStil.Klein, true, "muted");
                        block.AddChild(zelle.Offen
                            ? new FeldZeile(spalte, Kurzfeld(EchtBewertung.Feld(n, teil.Nr, EchtBewertung.Zelle(z, s)), a.Spalten[s] + " " + Nummer(z + 1), zustand, 200))
                            : new FeldZeile(spalte, Text(zelle.Fest!, AppStil.Normal, false, "text_soft")));
                    }
                    feld.AddChild(Zeile(block));
                }
                break;
            case EchtSaetze.FormLuecke:
                for (var f = 0; f < a.Felder.Count; f++)
                {
                    var name = a.Felder[f].Name;
                    feld.AddChild(new FeldZeile(Text(name, AppStil.Normal, true, "text"), Kurzfeld(EchtBewertung.Feld(n, teil.Nr, EchtBewertung.Luecke(f)), name, zustand, 200)));
                }
                break;
            case EchtSaetze.FormAuswahl:
                var gewaehlt = EchtBewertung.Gewaehlt(zustand, n, teil.Nr);
                for (var i = 0; i < a.Optionen.Count; i++)
                {
                    var nr = i;
                    feld.AddChild(Option(a.Optionen[i], null, gewaehlt.Contains(i), an =>
                    {
                        var neu = EchtBewertung.Gewaehlt(_a.Zustand!, n, teil.Nr);
                        neu.Remove(nr);
                        if (an)
                        {
                            neu.Add(nr);
                        }
                        _a.Festhalten([(EchtBewertung.Feld(n, teil.Nr, EchtBewertung.Wahl), string.Join(",", neu.Order()))]);
                        FortschrittZeigen();
                    }));
                }
                break;
            case EchtSaetze.FormZeichnen when a.SequenzVorgabe is null && a.Sequenz is null:
                feld.AddChild(Lern(EchtTexte.ZeichnenHinweis, AppStil.Klein, false, "muted"));
                if (a.Vorgabe is not null)
                {
                    feld.AddChild(LernTeile.Beschriftung(EchtTexte.Vorgabe, _p));
                    feld.AddChild(Folgt(EchtTexte.Vorgabe));
                }
                var schluessel = EchtBewertung.Feld(n, teil.Nr, Papier);
                feld.AddChild(Option(EchtTexte.Gezeichnet, null, EchtBewertung.Antwort(zustand, schluessel).Length > 0, an =>
                {
                    _a.Festhalten([(schluessel, an ? TrainerTexte.Ja : "")]);
                    FortschrittZeigen();
                }));
                if (_a.ImLauf)
                {
                    feld.AddChild(Folgt(EchtTexte.BaukastenOeffnen));
                }
                break;
            default:
                // Schreibtischtest und die Formen 2026 (SQL, Netzplan, relational, Achsen, Skizze, Sequenz)
                feld.AddChild(Folgt(a.Form));
                break;
        }
        return feld;
    }

    private static string ErgebnisName(EchtAntwort a) => a.Einheit.Length > 0 ? EchtTexte.ErgebnisFeld + " (" + a.Einheit + ")" : EchtTexte.ErgebnisFeld;

    /// <summary>TextBox der App (AcceptsReturn ab 2 Zeilen, MinHeight 28 + 24 je Zeile, MaxHeight 420), Text aus dem Lauf.</summary>
    private Control Eingabe(string schluessel, string name, JsonObject zustand, int zeilen)
    {
        var text = EchtBewertung.Antwort(zustand, schluessel);
        if (zeilen <= 1)
        {
            var kurz = LernTeile.Feld(_p, "", 0, 100000);
            kurz.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            kurz.CustomMinimumSize = new Vector2(0, 32);
            kurz.Text = text;
            return Merken(kurz, schluessel, name);
        }
        var feld = PruefTeile.Mitwachsend(_p, name, text, 28 + 24 * zeilen, 420);
        return Merken(feld, schluessel, name);
    }

    private Control Kurzfeld(string schluessel, string name, JsonObject zustand, float breite)
    {
        var feld = LernTeile.Feld(_p, "", (int)(breite * AppStil.Faktor), (int)(breite * AppStil.Faktor));
        feld.Text = EchtBewertung.Antwort(zustand, schluessel);
        feld.CustomMinimumSize = new Vector2((float)(breite * AppStil.Faktor), 32);
        return Merken(feld, schluessel, name);
    }

    private Control Merken(Control feld, string schluessel, string name)
    {
        feld.AccessibilityName = name;
        switch (feld)
        {
            case LineEdit l:
                l.Editable = _a.ImLauf;
                l.TextChanged += _ => _speichern.Start();
                _felder[schluessel] = () => l.Text;
                break;
            case TextEdit t:
                t.Editable = _a.ImLauf;
                t.TextChanged += () => _speichern.Start();
                _felder[schluessel] = () => t.Text;
                break;
        }
        return feld;
    }

    /// <summary>Option der App: Kasten card_alt (Ecken 12, Rand 1, innen 10/4) mit Auswahlkreis (Gruppe) oder Kaestchen.</summary>
    private PanelContainer Option(string text, ButtonGroup? gruppe, bool gewaehlt, Action<bool> gewechselt)
    {
        CheckBox wahl;
        if (gruppe is not null)
        {
            wahl = new CheckBox
            {
                Text = text, ButtonGroup = gruppe, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AccessibilityName = text, CustomMinimumSize = new Vector2(0, 32), ButtonPressed = gewaehlt,
            };
            AppStil.Flaechen(wahl, new StyleBoxEmpty());
            AppStil.SchriftFarbe(wahl, F("text_soft"));
            AppStil.Schrift(wahl, AppStil.Normal, false);
            wahl.AddThemeConstantOverride("h_separation", 8);
            foreach (var (n, an) in (ReadOnlySpan<(string, bool)>)[("radio_unchecked", false), ("radio_checked", true), ("radio_unchecked_disabled", false), ("radio_checked_disabled", true)])
            {
                wahl.AddThemeIconOverride(n, AppStil.Auswahlkreis(_p, an));
            }
        }
        else
        {
            wahl = PruefTeile.Haken(_p, text, AppStil.Normal, "text_soft", gewaehlt);
        }
        wahl.Toggled += an => gewechselt(an);
        return Kasten(wahl, 12, 10, 4);
    }

    private void Ticken()
    {
        if (_a.Zustand is null || _uhr is null)
        {
            _takt.Stop();
            return;
        }
        var rest = _a.Rest;
        _uhr.Text = Klausur.Zeittext(rest);
        _uhr.AddThemeColorOverride("font_color", F(rest < 300 ? "red" : "accent"));
        if (rest <= 0 && _a.ImLauf && !_a.Probe && !_abgeben)
        {
            _takt.Stop();
            _ = AbgebenAsync(auto: true);
        }
    }

    private void FortschrittZeigen()
    {
        if (_fortschritt is not null)
        {
            _fortschritt.Text = _a.Fortschritt();
        }
    }

    private void Festhalten()
    {
        _speichern.Stop();
        if (_felder.Count > 0 && _a.Festhalten(_felder.Select(f => (f.Key, (string?)f.Value())).ToList()))
        {
            FortschrittZeigen();
        }
    }

    private async Task AbbrechenAsync()
    {
        var zustand = _a.Zustand;
        if (await Frage(PruefungTexte.AbbrechenTitel, PruefungTexte.AbbrechenFrage, TrainerTexte.Ja, TrainerTexte.Nein) != 0
            || _a.Zustand != zustand || !_a.ImLauf)
        {
            return;
        }
        _speichern.Stop();
        if (AmStueckFuerLauf() is not null)
        {
            _amStueck.Loeschen();
        }
        await SchrittAsync(_a.Abbrechen());
    }

    private async Task AbgebenAsync(bool auto)
    {
        if (_abgeben || _a.Zustand is not { } zustand || !_a.ImLauf)
        {
            return;
        }
        _abgeben = true;
        try
        {
            var nein = !auto && (Uebung
                ? await Frage(EchtTexte.UebungAuswerten, EchtTexte.UebungAuswertenFrage, TrainerTexte.Ja, TrainerTexte.Nein) != 0
                : await Frage(PruefungTexte.AbgebenTitel, PruefungTexte.AbgebenFrage, TrainerTexte.Ja, TrainerTexte.Nein) != 0);
            if (_a.Zustand != zustand || !_a.ImLauf)
            {
                return;
            }
            auto = auto || (!Uebung && _a.Rest <= 0);
            if (nein && !auto)
            {
                return;
            }
            Festhalten();
            _takt.Stop();
            var schritt = _a.Abgeben(auto);
            if (AmStueckFuerLauf() is { } stand && _a.Zustand is { } fertig)
            {
                if (EchtAmStueck.Weiter(stand, fertig) && _amStueck.Speichern(stand))
                {
                    _a.Abbrechen();
                    if (schritt.Hinweis is { } zeit)
                    {
                        await Frage(schritt.HinweisTitel!, zeit, Dialoge.Ok);
                    }
                    await AmStueckWeiterAsync(stand);
                    return;
                }
            }
            await SchrittAsync(schritt);
        }
        finally
        {
            _abgeben = false;
        }
    }
}
