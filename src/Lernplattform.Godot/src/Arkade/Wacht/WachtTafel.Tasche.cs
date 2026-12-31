using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Tasche (Schritt 5 und 6, Weisung ARK-31 Fund 1, Vorbild „wie Diablo“): links die Figur mit ihren Plaetzen (Kopf, Brust, Haende, Beine, Klinge mit
/// zwei Fassungen, Laterne mit zwei Fassungen, Ring), in der Mitte 8 Faecher als gleich grosse Kaestchen und darunter die Zaehler, rechts die Werte
/// dessen, worauf die Maus zeigt oder was der Controller gewaehlt hat. Linke Maustaste (Controller A) tut das Erste, rechte (Controller Y, Taste Entf)
/// das Zweite; was es jeweils tut, steht rechts mit dem Maus-Zeichen. Der Finger waehlt nur aus, und rechts liegen beide Handlungen als Knoepfe: er hat
/// keine zweite Taste, und die Werte will man lesen, bevor etwas geschieht (ARK-86a). Am Wachfeuer kommt die Reihe „Staerken mit Asche“ dazu.
/// Jede Handlung baut die Tafel neu; der Fokus bleibt auf demselben Kaestchen.
/// </summary>
public sealed partial class WachtTafel
{
    /// <summary>Was rechts steht: Name, Werte, und was linke und rechte Maustaste tun (leer = nichts).</summary>
    private readonly record struct Wert(string Titel, string[] Zeilen, string Links = "", string Rechts = "")
    {
        public Action? TunLinks { get; init; }

        public Action? TunRechts { get; init; }
    }

    private string _fokus = "";

    /// <summary>Grundwerte ohne Funde (aus <c>wacht_zahlen.json</c>): Schaden der alten Klinge, Heilung der alten Laterne, Leben.</summary>
    public readonly record struct Grund(int Schaden, int Heilt, int Leben);

    /// <summary>Setzt den Fokus (wie Maus darueber oder Controller) auf ein Kaestchen, z. B. <c>platz_Waffe</c>, <c>fach_2</c>, <c>staerke_Klinge</c>.</summary>
    public void FokusAuf(string schluessel) { _fokus = schluessel; _neu?.Invoke(); }

    /// <summary>Kaestchen der offenen Tasche (fuer die Truheprobe: dorthin zeigt die Maus wie ein Spieler).</summary>
    private Dictionary<string, Button> _kaestchen = [];

    /// <summary>Mitte eines Kaestchens der offenen Tasche im Fenster, null = gibt es nicht.</summary>
    public Vector2? Mitte(string schluessel) => _kaestchen.TryGetValue(schluessel, out var k) && k.IsInsideTree() ? k.GetGlobalRect().GetCenter() : null;

    /// <summary>Alle Kaestchen der offenen Tasche mit ihrem Schluessel (fuer die Knopfprobe).</summary>
    public IReadOnlyDictionary<string, Button> Alle => _kaestchen;

    /// <summary>Welche Handlungen (links, rechts) rechts gerade angeboten werden; die Knopfprobe prueft, dass genau diese etwas tun.</summary>
    public (bool Links, bool Rechts) Angebot { get; private set; }

    /// <summary>Welches Kaestchen gerade gewaehlt ist (Maus darueber oder Controller).</summary>
    public string Fokus => _fokus;

    private StyleBoxEmpty Feld(Color grund, Color rand, float dick) => Kasten(grund, rand, dick, 4, 4);

    /// <summary>Ein Kaestchen: Bild, kleine Zahl darunter, Klick und Rechtsklick (Controller A und Y, Taste Entf).</summary>
    private Button Kaestchen(Dictionary<string, Button> alle, string schluessel, Texture2D? bild, string unten, Wert wert, Action<Wert> zeigen, Action? links, Action? rechts, float groesse = 84, bool hell = false)
    {
        var k = new Button
        {
            Icon = bild, ExpandIcon = true, IconAlignment = HorizontalAlignment.Center, VerticalIconAlignment = VerticalAlignment.Top,
            CustomMinimumSize = new Vector2(G(groesse), G(groesse)), Size = new Vector2(G(groesse), G(groesse)), MouseDefaultCursorShape = CursorShape.Arrow,
        };
        // die Schrift liegt fuer sich, damit alle Bilder der Tasche hintereinander kommen
        if (unten.Length > 0)
        {
            var l = Text(unten, _schrift.Fett, groesse > 60 ? 17 : 13, Knochen);
            (l.HorizontalAlignment, l.VerticalAlignment, l.TextOverrunBehavior, l.MouseFilter) = (HorizontalAlignment.Center, bild is null ? VerticalAlignment.Center : VerticalAlignment.Bottom, TextServer.OverrunBehavior.TrimChar, MouseFilterEnum.Ignore);
            l.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, margin: G(4));
            k.AddChild(l);
        }
        k.AddThemeConstantOverride("icon_max_width", G(groesse * 0.62f));
        var grund = hell ? new Color("2a2418") : new Color("121820");
        k.AddThemeStyleboxOverride("normal", Feld(grund, hell ? Gold : new Color("6d5630"), 2));
        foreach (var z in new[] { "hover", "focus", "pressed", "hover_pressed" }) { k.AddThemeStyleboxOverride(z, Feld(new Color("1f2a38"), Gold, 3)); }
        k.MouseEntered += () => k.GrabFocus();
        wert = wert with { TunLinks = links, TunRechts = rechts };
        k.FocusEntered += () => { _fokus = schluessel; zeigen(wert); };
        if (links is not null) { k.Pressed += () => { if (!Finger()) { links(); } }; }
        if (rechts is not null)
        {
            k.GuiInput += e =>
            {
                if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } or InputEventJoypadButton { ButtonIndex: JoyButton.Y, Pressed: true } or InputEventKey { Keycode: Key.Delete, Pressed: true })
                {
                    k.AcceptEvent();
                    rechts();
                }
            };
        }
        alle[schluessel] = k;
        return k;
    }

    /// <summary>Handlung als Knopf fuer den Finger, so breit wie die Spalte rechts.</summary>
    private Button Handlung(string text, Action tun, string name)
    {
        var k = Knopf(text, tun, true);
        k.Name = "Handlung" + name;
        k.CustomMinimumSize = new Vector2(G(330), G(64));
        k.AddThemeFontSizeOverride("font_size", G(24));
        foreach (var (zustand, farbe) in new[] { ("normal", "dc9f3c"), ("hover", "f5c268"), ("pressed", "c98a2c") }) { k.AddThemeStyleboxOverride(zustand, Kasten(new Color(farbe), Messing, 0, 12, 8)); }
        // die Auswahl bleibt auf dem Kaestchen, sonst wechselten die Werte unter dem Finger
        k.FocusMode = FocusModeEnum.None;
        return k;
    }

    /// <summary>Kurzer Name eines Fundstuecks mit seinem Wert, z. B. „Brust (schwer) · Schutz 3“.</summary>
    public static string FundName(WachtFund f, Func<string, string> t) => $"{FundTitel(f, t)} · {FundWert(f, t)}";

    /// <summary>Name ohne Wert fuer die Ueberschrift rechts (der Wert steht dort in der ersten Zeile darunter).</summary>
    private static string FundTitel(WachtFund f, Func<string, string> t)
    {
        var platz = t("platz_" + f.Platz.ToString().ToLowerInvariant());
        var name = f.Abschnitt == 0 ? platz : string.Format(CultureInfo.InvariantCulture, t("fund_abschnitt_" + (f.Abschnitt + 1)), platz);
        return f.Gewicht is { } g ? $"{name} ({t("gewicht_" + g.ToString().ToLowerInvariant())})" : name;
    }

    /// <summary>Zeile der Gabe (ab der Gruft), leer bei Funden aus dem Kloster.</summary>
    private static string FundGabe(WachtFund f, Func<string, string> t) => f.Gabe == WachtGabe.Keine ? "" : string.Format(CultureInfo.InvariantCulture, t("gabe_" + f.Gabe.ToString().ToLowerInvariant()), f.GabeWert);

    private static string FundWert(WachtFund f, Func<string, string> t) =>
        string.Format(CultureInfo.InvariantCulture, t(f.Ruestung ? "wert_schutz" : "wert_" + f.Platz.ToString().ToLowerInvariant()), f.Staerke);

    /// <summary>Sechs Kaestchen am Wachfeuer sind so breit wie die Reihe der Zaehler darueber.</summary>
    private const float FeuerKaestchen = 68;

    private static string Bildname(WachtPlatz p) => p switch { WachtPlatz.Waffe => "schwert", WachtPlatz.Laterne => "laterne", _ => p.ToString().ToLowerInvariant() };

    private static string Steinbild(WachtStein s) => "stein_" + s.ToString().ToLowerInvariant();

    public void Tasche(WachtBesitz b, bool amFeuer, Grund grund, Action geaendert, Action zu)
    {
        var t = _t;
        string F(string schluessel, params object[] werte) => string.Format(CultureInfo.InvariantCulture, t(schluessel), werte);
        string S(WachtStein s) => t("stein_" + s.ToString().ToLowerInvariant());
        void Tun(Func<bool> was) { if (was()) { geaendert(); } _neu?.Invoke(); }
        _fokus = "";
        _neu = () =>
        {
            var v = Rahmen(0);
            Titel(v, t(amFeuer ? "tasche_feuer" : "tasche"));
            var alle = new Dictionary<string, Button>();
            _kaestchen = alle;
            var h = Abstand(new HBoxContainer(), "separation", G(34));
            v.AddChild(h);

            // rechts: Werte des gewaehlten Kaestchens (Maus und Controller gleich)
            var info = Abstand(new VBoxContainer { CustomMinimumSize = new Vector2(G(330), G(300)) }, "separation", G(8));
            void Zeigen(Wert w)
            {
                Angebot = (w.Links.Length > 0, w.Rechts.Length > 0);
                foreach (var c in info.GetChildren()) { info.RemoveChild(c); c.QueueFree(); }
                var kopf = Text(w.Titel, _schrift.Titel, 26, Knochen);
                (kopf.AutowrapMode, kopf.CustomMinimumSize) = (TextServer.AutowrapMode.WordSmart, new Vector2(G(330), 0));
                info.AddChild(kopf);
                foreach (var z in w.Zeilen.Where(z => z.Length > 0))
                {
                    var l = Text(z, _schrift.Text, 20, Matt);
                    (l.AutowrapMode, l.CustomMinimumSize) = (TextServer.AutowrapMode.WordSmart, new Vector2(G(330), 0));
                    info.AddChild(l);
                }
                foreach (var (was, tun, maus, knopf) in new[] { (w.Links, w.TunLinks, "maus_links", "A"), (w.Rechts, w.TunRechts, "maus_rechts", "Y") })
                {
                    if (was.Length == 0) { continue; }
                    if (Finger() && tun is not null)
                    {
                        info.AddChild(Handlung(was, tun, knopf));
                        continue;
                    }
                    var zeile = Abstand(new HBoxContainer(), "separation", G(10));
                    zeile.AddChild(Controller() ? Kappe(knopf, 22, true) : new TextureRect { Texture = _zeichen.Bild(maus, _f * 0.55f), StretchMode = TextureRect.StretchModeEnum.KeepCentered });
                    var l = Text(was, _schrift.Text, 20, Gold);
                    (l.AutowrapMode, l.CustomMinimumSize) = (TextServer.AutowrapMode.WordSmart, new Vector2(G(280), 0));
                    zeile.AddChild(l);
                    info.AddChild(zeile);
                }
            }

            string Klammer(WachtAnteile a, int g) => string.Join(", ", a.Teile(g).Select(x => F(x.Schluessel, x.Wert)));
            IEnumerable<string> Gesamt(WachtPlatz p) => p switch
            {
                WachtPlatz.Waffe => [F("info_schaden", grund.Schaden + b.MehrSchaden, Klammer(b.SchadenAnteile, grund.Schaden))],
                WachtPlatz.Laterne => [F("info_heilung", grund.Heilt + b.MehrHeilung, Klammer(b.HeilungAnteile, grund.Heilt))],
                WachtPlatz.Ring => [F("info_leben", grund.Leben + b.MehrLeben, Klammer(b.LebenAnteile, grund.Leben))],
                _ => [F("last", t("gewicht_" + b.Last.ToString().ToLowerInvariant()), b.Gewicht, (int)MathF.Round(b.Tempo * 100), b.Schutz, (int)MathF.Round(b.Abgehalten * 100))],
            };

            // links: die Figur mit ihren Plaetzen
            var figur = new Control { CustomMinimumSize = new Vector2(G(360), G(400)) };
            // die Umrissfigur liegt unter den Kaestchen, darum kommt sie mit in deren Netz
            var umriss = new Control { Position = new Vector2(G(80), G(50)), Size = _zeichen.Bild("figur", _f).GetSize(), MouseFilter = MouseFilterEnum.Ignore };
            _grundbild = (umriss.GetInstanceId(), "figur");
            figur.AddChild(umriss);
            void Platz(WachtPlatz p, float x, float y)
            {
                var name = t("platz_" + p.ToString().ToLowerInvariant());
                Button k;
                if (b.Getragen.TryGetValue(p, out var f))
                {
                    var zeilen = new List<string> { FundWert(f, t) };
                    if (f.Gewicht is { } g) { zeilen.Add(F("info_gewicht", t("gewicht_" + g.ToString().ToLowerInvariant()), (int)g)); }
                    zeilen.Add(FundGabe(f, t));
                    zeilen.AddRange(Gesamt(p));
                    // Ablegen braucht ein freies Fach: bei voller Tasche steht der Grund da statt einer Handlung, die nichts tut
                    var frei = b.Fach.Contains(null) || WieMeldung23;
                    if (!frei) { zeilen.Add(t("ablegen_voll")); }
                    k = Kaestchen(alle, "platz_" + p, _zeichen.Bild(Bildname(p), _f), $"+{f.Staerke}", new Wert(FundTitel(f, t), [.. zeilen], frei ? t("ablegen") : ""), Zeigen, () => Tun(() => b.Ablegen(p)), null, hell: true);
                }
                else
                {
                    // Klinge und Laterne ohne Fund: die alte, mit der jede Wacht beginnt (ARK-31 Fund 2: eine Quelle fuer Platz und Fassungen)
                    var alt = p is WachtPlatz.Waffe or WachtPlatz.Laterne;
                    var titel = alt ? t(p == WachtPlatz.Waffe ? "alte_klinge" : "alte_laterne") : name;
                    k = Kaestchen(alle, "platz_" + p, alt ? _zeichen.Bild(Bildname(p), _f) : null, alt ? "" : name, new Wert(titel, [.. (alt ? Gesamt(p) : [t("platz_leer")])]), Zeigen, null, null);
                    if (!alt) { k.Modulate = new Color(1, 1, 1, 0.6f); }
                }
                k.Position = new Vector2(G(x), G(y));
                figur.AddChild(k);
            }
            Platz(WachtPlatz.Kopf, 138, 0);
            Platz(WachtPlatz.Waffe, 8, 40);
            Platz(WachtPlatz.Laterne, 268, 40);
            Platz(WachtPlatz.Brust, 138, 110);
            Platz(WachtPlatz.Haende, 8, 190);
            Platz(WachtPlatz.Ring, 268, 190);
            Platz(WachtPlatz.Beine, 138, 300);
            // Fassungen direkt unter Klinge und Laterne
            foreach (var (schwert, x) in new[] { (true, 8f), (false, 268f) })
            {
                var fassung = schwert ? b.SchwertFassung : b.LaternenFassung;
                for (var i = 0; i < fassung.Length; i++)
                {
                    var platz = i;
                    var ziel = t(schwert ? "fassung_schwert" : "fassung_laterne");
                    Button k;
                    if (fassung[i] is { } s)
                    {
                        var wert = schwert ? F("wert_waffe", WachtBesitz.SchwertStein(s)) : F("wert_laterne", WachtBesitz.LaternenStein(s));
                        k = Kaestchen(alle, $"fassung_{schwert}_{i}", _zeichen.Bild(Steinbild(s), _f * 0.6f), "", new Wert(F("stein_in", S(s), ziel), [wert, amFeuer ? "" : t("nur_am_feuer")], amFeuer ? t("heraus") : ""), Zeigen,
                            amFeuer ? () => Tun(() => b.Herausnehmen(schwert, platz, true)) : null, null, 40, true);
                    }
                    else { k = Kaestchen(alle, $"fassung_{schwert}_{i}", _zeichen.Bild("fassung", _f * 0.6f), "", new Wert(F("fassung_frei", ziel), [t("fassung_wie")]), Zeigen, null, null, 40); }
                    k.Position = new Vector2(G(x + (i * 44)), G(130));
                    figur.AddChild(k);
                }
                // die kleinen Fassungen liegen dicht beisammen, Godots Suche liesse die mittleren aus: ihre Reihe und die Plaetze darueber und darunter stehen fest
                var (oben, unten) = schwert ? (alle["platz_Waffe"], alle["platz_Haende"]) : (alle["platz_Laterne"], alle["platz_Ring"]);
                var reihe = Enumerable.Range(0, fassung.Length).Select(i => alle[$"fassung_{schwert}_{i}"]).ToArray();
                for (var i = 0; i < reihe.Length; i++)
                {
                    (reihe[i].FocusNeighborTop, reihe[i].FocusNeighborBottom) = (reihe[i].GetPathTo(oben), reihe[i].GetPathTo(unten));
                    if (i > 0) { reihe[i].FocusNeighborLeft = reihe[i].GetPathTo(reihe[i - 1]); }
                    if (i < reihe.Length - 1) { reihe[i].FocusNeighborRight = reihe[i].GetPathTo(reihe[i + 1]); }
                }
                if (reihe.Length > 0) { (oben.FocusNeighborBottom, unten.FocusNeighborTop) = (oben.GetPathTo(reihe[0]), unten.GetPathTo(reihe[0])); }
            }
            h.AddChild(figur);

            // Mitte: 8 Faecher und die Zaehler
            var mitte = Abstand(new VBoxContainer(), "separation", G(10));
            mitte.AddChild(Text(t("faecher"), _schrift.Titel, 26, Knochen));
            var raster = Abstand(Abstand(new GridContainer { Columns = 4 }, "h_separation", G(8)), "v_separation", G(8));
            for (var i = 0; i < WachtBesitz.Faecher; i++)
            {
                var fach = i;
                if (b.Fach[i] is { } f)
                {
                    var zeilen = new List<string> { FundWert(f, t) };
                    if (f.Gewicht is { } g) { zeilen.Add(F("info_gewicht", t("gewicht_" + g.ToString().ToLowerInvariant()), (int)g)); }
                    zeilen.Add(FundGabe(f, t));
                    if (b.Getragen.TryGetValue(f.Platz, out var an)) { zeilen.Add(F("info_getragen", FundWert(an, t))); }
                    raster.AddChild(Kaestchen(alle, "fach_" + i, _zeichen.Bild(Bildname(f.Platz), _f), $"+{f.Staerke}", new Wert(FundTitel(f, t), [.. zeilen], t("anlegen"), F("zu_asche", f.Asche)), Zeigen,
                        () => Tun(() => b.Anlegen(fach)), () => Tun(() => b.ZuAsche(fach) > 0)));
                }
                else { raster.AddChild(Kaestchen(alle, "fach_" + i, null, "", new Wert(t("fach_leer"), [t("fach_wie")]), Zeigen, null, null)); }
            }
            mitte.AddChild(raster);
            mitte.AddChild(Text(t("zaehler_titel"), _schrift.Titel, 22, Knochen));
            var zaehler = Abstand(new HBoxContainer(), "separation", G(8));
            zaehler.AddChild(Kaestchen(alle, "asche", _zeichen.Bild("asche", _f), b.Asche.ToString(CultureInfo.InvariantCulture), new Wert(t("asche_titel"), [F("asche_info", b.Asche)]), Zeigen, null, null));
            foreach (var s in Enum.GetValues<WachtStein>())
            {
                var n = b.Steine(s);
                var (schwertFrei, laterneFrei) = (n > 0 && b.SchwertFassung.Contains(null), n > 0 && b.LaternenFassung.Contains(null));
                zaehler.AddChild(Kaestchen(alle, "stein_" + s, _zeichen.Bild(Steinbild(s), _f), n.ToString(CultureInfo.InvariantCulture),
                    new Wert(F("stein_titel", S(s)), [F("stein_info", WachtBesitz.SchwertStein(s), WachtBesitz.LaternenStein(s))], schwertFrei ? t("in_schwert") : "", laterneFrei ? t("in_laterne") : ""), Zeigen,
                    // was gerade nicht geht, ist keine Handlung: dann schliesst Y die Tasche wie auf jedem anderen Kaestchen ohne zweite Handlung
                    schwertFrei || WieMeldung23 ? () => Tun(() => b.Einsetzen(s, true)) : null, laterneFrei || WieMeldung23 ? () => Tun(() => b.Einsetzen(s, false)) : null));
            }
            mitte.AddChild(zaehler);
            if (amFeuer)
            {
                mitte.AddChild(Text(t("wachfeuer"), _schrift.Titel, 22, Knochen));
                var feuer = Abstand(new HBoxContainer(), "separation", G(8));
                foreach (var (art, bild) in new[] { (WachtStaerkung.Art.Klinge, "schwert"), (WachtStaerkung.Art.Leben, "herz"), (WachtStaerkung.Art.Laterne, "laterne") })
                {
                    var stufe = b.Staerkung.Stufe(art);
                    var name = t("staerke_" + art.ToString().ToLowerInvariant());
                    var voll = stufe >= b.HoechsteStaerkung;
                    var preis = WachtBesitz.Preis(stufe);
                    var je = F(art switch { WachtStaerkung.Art.Klinge => "wert_waffe", WachtStaerkung.Art.Leben => "wert_ring", _ => "wert_laterne" }, WachtBesitz.JeStufe(art, stufe + 1));
                    string[] zeilen = voll ? [F("staerke_voll", name, stufe), b.HoechsteStaerkung < WachtBesitz.Staerkungen[^1] ? t("staerke_tiefer") : ""] : [F("staerke_stufe", stufe, b.HoechsteStaerkung), F("staerke_je", je), F("staerke_preis", preis, b.Asche)];
                    feuer.AddChild(Kaestchen(alle, "staerke_" + art, _zeichen.Bild(bild, _f), F("stufe_kurz", stufe), new Wert(F("staerke_titel", name), zeilen, !voll && b.Asche >= preis ? F("staerken_tun", preis) : ""), Zeigen,
                        () => Tun(() => b.Staerken(art, true)), null, FeuerKaestchen));
                }
                foreach (var s in Enum.GetValues<WachtStein>().Where(s => s < b.GroessterStein))
                {
                    feuer.AddChild(Kaestchen(alle, "verschmelzen_" + s, _zeichen.Bild(Steinbild(s + 1), _f), "3 zu 1", new Wert(F("verschmelzen", S(s), S(s + 1)), [F("verschmelzen_info", b.Steine(s))], b.Steine(s) >= WachtBesitz.ZumVerschmelzen ? t("verschmelzen_tun") : ""), Zeigen,
                        () => Tun(() => b.Verschmelzen(s, true)), null, FeuerKaestchen));
                }
                mitte.AddChild(feuer);
            }
            else
            {
                var l = Text(t("nur_am_feuer"), _schrift.Text, 17, new Color("8a8270"));
                (l.AutowrapMode, l.CustomMinimumSize) = (TextServer.AutowrapMode.WordSmart, new Vector2(G(360), 0));
                mitte.AddChild(l);
            }
            h.AddChild(mitte);
            h.AddChild(Strich());
            h.AddChild(info);

            var zurueck = Knopf(t("zurueck"), zu, true);
            zurueck.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            v.AddChild(zurueck);
            var fokus = alle.TryGetValue(_fokus, out var war) ? war : alle["fach_0"];
            fokus.GrabFocus();
            fokus.EmitSignal(Control.SignalName.FocusEntered);
        };
        _neu();
    }

    /// <summary>Ein Story-Schnipsel (Schritt 7): Titel, Text der Tafel, darunter „Hast du schon gewusst?“.</summary>
    public void Schnipsel(string titel, string text, string gewusst, string weiter, Action tun)
    {
        _neu = () =>
        {
            var v = Rahmen(0);
            Titel(v, titel);
            foreach (var (inhalt, gross, farbe) in new[] { (text, 26f, Knochen), (gewusst, 22f, Matt) })
            {
                if (inhalt.Length == 0) { continue; }
                var l = Text(inhalt, _schrift.Text, gross, farbe);
                (l.AutowrapMode, l.CustomMinimumSize) = (TextServer.AutowrapMode.WordSmart, new Vector2(G(820), 0));
                v.AddChild(l);
            }
            var k = Knopf(weiter, tun, true);
            k.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            v.AddChild(k);
            k.GrabFocus();
        };
        _neu();
    }
}
