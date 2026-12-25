using System;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Tasche (Schritt 5 und 6, Plan AR-9 Bild 4/5): Zaehler fuer Asche und Glutsteine, 8 Faecher, getragene Teile mit Last und Schutz, die Fassungen von
/// Schwert und Laterne, am Wachfeuer dazu Staerken, Verschmelzen und Herausnehmen. Jede Handlung baut die Tafel neu, damit sie gleich stimmt.
/// </summary>
public sealed partial class WachtTafel
{
    private Button Klein(string text, Action tun, bool an = true)
    {
        var k = Knopf(text, tun, false);
        k.AddThemeFontOverride("font", _schrift.Text);
        k.AddThemeFontSizeOverride("font_size", G(19));
        k.Disabled = !an;
        k.AddThemeColorOverride("font_disabled_color", new Color("6a6254"));
        k.AddThemeStyleboxOverride("disabled", Kasten(new Color(0, 0, 0, 0), Messing, 0, 0, 6));
        return k;
    }

    private Label Satz(string text, float groesse = 21, Color? farbe = null) => Text(text, _schrift.Text, groesse, farbe ?? Matt);

    /// <summary>Kurzer Name eines Fundstuecks mit seinem Wert, z. B. „Brust (schwer) · Schutz 3“.</summary>
    public static string FundName(WachtFund f, Func<string, string> t)
    {
        var platz = t("platz_" + f.Platz.ToString().ToLowerInvariant());
        var gewicht = f.Gewicht is { } g ? $" ({t("gewicht_" + g.ToString().ToLowerInvariant())})" : "";
        var wert = string.Format(CultureInfo.InvariantCulture, t(f.Ruestung ? "wert_schutz" : "wert_" + f.Platz.ToString().ToLowerInvariant()), f.Staerke);
        return $"{platz}{gewicht} · {wert}";
    }

    public void Tasche(WachtBesitz b, bool amFeuer, Action geaendert, Action zu)
    {
        var t = _t;
        string S(WachtStein s) => t("stein_" + s.ToString().ToLowerInvariant());
        void Tun(Func<bool> was) { if (was()) { geaendert(); } _neu?.Invoke(); }
        _neu = () =>
        {
            var v = Rahmen(0);
            Titel(v, t(amFeuer ? "tasche_feuer" : "tasche"));
            v.AddChild(Satz(string.Format(CultureInfo.InvariantCulture, t("zaehler"), b.Asche, b.Steine(WachtStein.Klein), b.Steine(WachtStein.Mittel), b.Steine(WachtStein.Gross)), 24, Gold));

            var h = Abstand(new HBoxContainer(), "separation", G(40));
            v.AddChild(h);

            // links: die 8 Faecher
            var links = Abstand(new VBoxContainer(), "separation", G(8));
            links.AddChild(Text(t("faecher"), _schrift.Titel, 28, Knochen));
            var raster = new GridContainer { Columns = 2 };
            Abstand(raster, "h_separation", G(18));
            Abstand(raster, "v_separation", G(6));
            for (var i = 0; i < WachtBesitz.Faecher; i++)
            {
                var fach = i;
                var feld = Abstand(new VBoxContainer(), "separation", G(2));
                feld.CustomMinimumSize = new Vector2(G(300), 0);
                if (b.Fach[i] is { } f)
                {
                    feld.AddChild(Satz(FundName(f, t), 19, Knochen));
                    var knoepfe = Abstand(new HBoxContainer(), "separation", G(14));
                    knoepfe.AddChild(Klein(t("anlegen"), () => Tun(() => b.Anlegen(fach))));
                    knoepfe.AddChild(Klein(string.Format(CultureInfo.InvariantCulture, t("zu_asche"), f.Asche), () => Tun(() => b.ZuAsche(fach) > 0)));
                    feld.AddChild(knoepfe);
                }
                else { feld.AddChild(Satz(t("leer"), 19, new Color("6a6254"))); }
                raster.AddChild(feld);
            }
            links.AddChild(raster);
            h.AddChild(links);
            h.AddChild(new ColorRect { Color = new Color("4a3a22"), CustomMinimumSize = new Vector2(Math.Max(1, G(2)), 0) });

            // rechts: getragen, Last, Fassungen, Wachfeuer
            var rechts = Abstand(new VBoxContainer(), "separation", G(6));
            rechts.AddChild(Text(t("getragen"), _schrift.Titel, 28, Knochen));
            foreach (var platz in Enum.GetValues<WachtPlatz>())
            {
                var zeile = Abstand(new HBoxContainer(), "separation", G(12));
                var was = b.Getragen.TryGetValue(platz, out var f) ? FundName(f, t) : t("platz_" + platz.ToString().ToLowerInvariant()) + " · " + t("nichts");
                zeile.AddChild(Satz(was, 19, f is null ? new Color("8a8270") : Knochen));
                if (f is not null) { zeile.AddChild(Klein(t("ablegen"), () => Tun(() => b.Ablegen(platz)))); }
                rechts.AddChild(zeile);
            }
            rechts.AddChild(Satz(string.Format(CultureInfo.InvariantCulture, t("last"), t("gewicht_" + b.Last.ToString().ToLowerInvariant()), b.Gewicht, (int)MathF.Round(b.Tempo * 100), b.Schutz, (int)MathF.Round(MathF.Min(0.6f, b.Schutz * 0.04f) * 100)), 19, Gold));

            foreach (var schwert in new[] { true, false })
            {
                var fassung = schwert ? b.SchwertFassung : b.LaternenFassung;
                var zeile = Abstand(new HBoxContainer(), "separation", G(10));
                zeile.AddChild(Satz(t(schwert ? "fassung_schwert" : "fassung_laterne"), 21, Knochen));
                for (var k = 0; k < fassung.Length; k++)
                {
                    var platz = k;
                    if (fassung[k] is { } s)
                    {
                        var wert = schwert ? WachtBesitz.SchwertStein(s) : WachtBesitz.LaternenStein(s);
                        var text = $"[{S(s)} +{wert}]";
                        if (amFeuer) { zeile.AddChild(Klein(text + " " + t("heraus"), () => Tun(() => b.Herausnehmen(schwert, platz, true)))); }
                        else { zeile.AddChild(Satz(text, 19, Gold)); }
                    }
                    else { zeile.AddChild(Satz("[" + t("frei") + "]", 19, new Color("8a8270"))); }
                }
                rechts.AddChild(zeile);
                var setzen = Abstand(new HBoxContainer(), "separation", G(10));
                foreach (var s in Enum.GetValues<WachtStein>())
                {
                    setzen.AddChild(Klein(string.Format(CultureInfo.InvariantCulture, t("einsetzen"), S(s)), () => Tun(() => b.Einsetzen(s, schwert)), b.Steine(s) > 0 && fassung.Contains(null)));
                }
                rechts.AddChild(setzen);
            }
            if (!amFeuer) { rechts.AddChild(Satz(t("nur_am_feuer"), 17, new Color("8a8270"))); }
            else
            {
                rechts.AddChild(Text(t("wachfeuer"), _schrift.Titel, 28, Knochen));
                foreach (var art in Enum.GetValues<WachtStaerkung.Art>())
                {
                    var stufe = b.Staerkung.Stufe(art);
                    var text = stufe >= WachtBesitz.HoechsteStaerkung
                        ? string.Format(CultureInfo.InvariantCulture, t("staerke_voll"), t("staerke_" + art.ToString().ToLowerInvariant()), stufe)
                        : string.Format(CultureInfo.InvariantCulture, t("staerken"), t("staerke_" + art.ToString().ToLowerInvariant()), stufe, stufe + 1, WachtBesitz.Preis(stufe));
                    rechts.AddChild(Klein(text, () => Tun(() => b.Staerken(art, true)), stufe < WachtBesitz.HoechsteStaerkung && b.Asche >= WachtBesitz.Preis(stufe)));
                }
                foreach (var s in new[] { WachtStein.Klein, WachtStein.Mittel })
                {
                    rechts.AddChild(Klein(string.Format(CultureInfo.InvariantCulture, t("verschmelzen"), S(s), S(s + 1)), () => Tun(() => b.Verschmelzen(s, true)), b.Steine(s) >= WachtBesitz.ZumVerschmelzen));
                }
            }
            h.AddChild(rechts);
            var zurueck = Knopf(t("zurueck"), zu, true);
            zurueck.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            v.AddChild(zurueck);
            Erster?.GrabFocus();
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
