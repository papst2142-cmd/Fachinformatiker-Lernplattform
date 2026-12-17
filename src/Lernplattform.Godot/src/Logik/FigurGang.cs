using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.62.0 (Weisung P12-861 Schritt E2, Nicos Antworten zu B2P-31): Tempo der 3D-Spielfigur im Godot-Spiel.
/// <list type="bullet">
/// <item>F1 = a: Hoechsttempo 3,0 m/s (Joggen langsamer abgespielt); F2 = a: Gehen und Joggen stufenlos gemischt, Fuss-Halt nur
/// solange der Fuss steht; F3 = b: die Spieluhr zaehlt den Weg, ein Spieltag dauert
/// bei 3,0 m/s 24 Minuten (Weisung P12-876: Stadt 1 Fassung 8, Uhr 65 je 144, Test GodotP3GehzeitTests); F4 = b: PC Pfeile/WASD = Gehen, mit Umschalttaste
/// Joggen. Joystick stufenlos von 0 bis Hoechsttempo (P12-860 F2).</item>
/// <item>Der Kern fuehrt die Figur mit <see cref="StadtSpiel.Tempo"/> mal <see cref="StadtSpiel.TempoFaktor"/>; hier steht der
/// Faktor. Drinnen ist 1 m = <see cref="Innenraum.Meter"/> Einheiten, draussen <see cref="StadtSzene.Meter"/>. Drinnen geht die
/// Figur hoechstens so schnell wie bisher (Faktor hoechstens 1, 2,1 m/s; Befund B2P-32a).</item>
/// </list>
/// Reine Logik ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public static class FigurGang
{
    /// <summary>
    /// Hoechsttempo der Figur in m/s = Jogg-Tempo (Stick ganz, Umschalttaste, angetippte Wege). A 1.63.0: 6,0 m/s (Weisung
    /// P12-904/905, Nico 13.12.2026 "doppelt", vorlaeufig bis zu seinem naechsten Test; bis A 1.62.0 3,0 m/s, B2P-31 F1 = a).
    /// EINZIGE Stelle des Jogg-Tempos: Beine (<see cref="Mischung"/>), Wege und Kamera folgen diesem Wert.
    /// </summary>
    public const float HoechstMs = 6.0f;

    /// <summary>So schnell aendert die Figur ihr Tempo (m/s je Sekunde): von Gehen auf Joggen in rund einer halben Sekunde.</summary>
    public const float Beschleunigung = 4f;

    /// <summary>So schnell bremst die Figur beim Loslassen (m/s je Sekunde): aus dem Joggen in rund einer halben Sekunde.</summary>
    public const float Bremsen = 6f;

    /// <summary>Tempo beim Anlaufen und am Ende des Auslaufs (m/s).</summary>
    public const float Anlauf = 0.3f;

    /// <summary>So lange laeuft die Figur nach dem Loslassen hoechstens aus (s), dann steht sie.</summary>
    public const float AuslaufHoechstens = 1.2f;

    /// <summary>
    /// Ein Bild Auslauf nach dem Loslassen (Fuss-Halt beim Anhalten): langsamer werden und erst stehen bleiben, wenn der schwingende Fuss
    /// neben dem stehenden ist (<paramref name="kannStehen"/>), hoechstens <see cref="AuslaufHoechstens"/> Sekunden. Rueckgabe: neues Tempo
    /// (0 = steht) und Auslauf-Zeit. Gleiche Rechnung im Spiel (Haupt.Spiel) und in der Pruefung der Uebergaenge.
    /// </summary>
    public static (float Ms, float Auslauf) Auslauf(float gehMs, float auslauf, float dt, bool kannStehen)
    {
        if (gehMs <= 0f || auslauf >= AuslaufHoechstens) { return (0f, 0f); }
        auslauf += dt;
        gehMs = Math.Max(Anlauf, Naeher(gehMs, 0f, dt * Bremsen / Beschleunigung));
        return gehMs <= Anlauf + 1e-3f && kannStehen ? (0f, auslauf) : (gehMs, auslauf);
    }

    /// <summary>Unter diesem Anteil der Eingabe (Stick, Tasten) steht die Figur.</summary>
    public const float Totzone = 0.1f;

    /// <summary>Einheiten der Welt je Meter (drinnen der Massstab der Innenraeume).</summary>
    public static float EinheitenJeMeter(bool innen) => innen ? Innenraum.Meter : StadtSzene.Meter;

    /// <summary>Tempo des Kerns ohne Faktor in m/s (draussen 17,5, drinnen 2,1).</summary>
    public static float KernMs(bool innen) => StadtSpiel.Tempo / EinheitenJeMeter(innen);

    /// <summary>
    /// Wunschtempo in m/s: Tasten (Laenge <paramref name="tasten"/> 0 oder 1) gehen im Gehtempo <paramref name="gehMs"/>, mit
    /// Umschalttaste im Hoechsttempo; der Stick (Laenge 0..1) stufenlos bis zum Hoechsttempo. Tasten und Stick zugleich: das groessere.
    /// </summary>
    public static float Wunsch(float tasten, float stick, bool umschalt, float gehMs)
    {
        var t = tasten >= Totzone ? (umschalt ? HoechstMs : gehMs) : 0f;
        var s = stick >= Totzone ? Math.Clamp(stick, 0f, 1f) * HoechstMs : 0f;
        return Math.Max(t, s);
    }

    /// <summary>Tempo zum naechsten Bild: hoechstens <see cref="Beschleunigung"/> mal <paramref name="dt"/> naeher an den Wunsch.</summary>
    public static float Naeher(float jetzt, float wunsch, float dt)
    {
        var schritt = Beschleunigung * Math.Max(0f, dt);
        return wunsch > jetzt ? Math.Min(wunsch, jetzt + schritt) : Math.Max(wunsch, jetzt - schritt);
    }

    /// <summary>Faktor auf das Tempo des Kerns fuer <paramref name="ms"/> m/s (drinnen hoechstens 1).</summary>
    public static double Faktor(float ms, bool innen)
    {
        var f = ms / KernMs(innen);
        return innen ? Math.Min(1f, f) : f;
    }

    /// <summary>Faktor fuer angetippte Wege: Joggen im Hoechsttempo (sonst ginge die Figur mit 1 m/s quer durch die Stadt).</summary>
    public static double WegFaktor(bool innen) => Faktor(HoechstMs, innen);

    /// <summary>
    /// Ruhiger Laufschritt (Weisung P12-885, Nico B2P-34a F1 = b): bei <see cref="RuhigMs"/> 60 % Joggen und 40 % Gehen gemischt.
    /// Seit A 1.63.0 die halbe Stick-Stellung, nicht mehr das Hoechsttempo.
    /// </summary>
    public const float RuhigMs = 3.0f, RuhigMischung = 0.6f;

    /// <summary>
    /// Mischung der Beine zum Tempo <paramref name="ms"/> (A 1.63.0, P12-902 Punkt 2b): 0 = Gehen, 1 = Joggen, 2 = Rennen
    /// (<c>Sprint_Loop</c>, B2P-39 Frage 3 a). Stufenlos zwischen festen Punkten: Gehtempo -> 0, <see cref="RuhigMs"/> ->
    /// <see cref="RuhigMischung"/>, eigenes Tempo des Joggens <paramref name="joggMs"/> -> 1, eigenes Tempo des Rennens
    /// <paramref name="rennMs"/> -> 2 (darueber 2). So spielt jede Mischung nahe ihrem eigenen Takt, der Standfuss legt genau den
    /// Weg zurueck (kein Rutschen), und die Beine folgen jedem Wert von <see cref="HoechstMs"/> ohne Umbau.
    /// </summary>
    public static float Mischung(float ms, float gehMs, float joggMs, float rennMs)
    {
        (float V, float M)[] punkte = [(gehMs, 0f), (RuhigMs, RuhigMischung), (Math.Max(joggMs, RuhigMs + 0.01f), 1f), (Math.Max(rennMs, Math.Max(joggMs, RuhigMs + 0.01f) + 0.01f), 2f)];
        if (ms <= punkte[0].V) { return 0f; }
        for (var i = 1; i < punkte.Length; i++)
        {
            if (ms <= punkte[i].V)
            {
                var (v0, m0) = punkte[i - 1];
                var (v1, m1) = punkte[i];
                return m0 + ((m1 - m0) * (ms - v0) / Math.Max(1e-4f, v1 - v0));
            }
        }
        return 2f;
    }
}

/// <summary>
/// A 1.62.0 (Weisung P12-861, B2P-30 Abschnitt 2, F4 = a): welche Figurteile zu einem Aussehen gehoeren. Koerper "offen"
/// (alter Spielstand vor der Frage) zeigt den Mann. Reine Logik ohne Godot.
/// </summary>
public static class FigurWahl
{
    public static string Koerper(PyObjekt? aussehen) => Aussehen.Wert(Aussehen.Normalisieren(aussehen), "koerper") == "frau" ? "frau" : "mann";

    /// <remarks>A 1.64.0: ein Outfit, das es fuer diesen Koerper nicht gibt (nur bei kaputten Daten), zeigt Alltag.</remarks>
    public static string Kleidung(PyObjekt? aussehen)
    {
        var a = Aussehen.Normalisieren(aussehen);
        var kl = Aussehen.Wert(a, "kleidung");
        var k = Koerper(aussehen);
        if (!FigurTabelle.KleidungenVon(k).Contains(kl)) { return "alltag"; }
        // A 1.65.0 (Weisung P12-958): gemischte Stuecke (kleidung_teile) ergeben die Kennung der Kombination
        if (a[Lernplattform.Core.Spiel.Kleidungsteile.TeileTeil] is null) { return kl; }
        var w = Lernplattform.Core.Spiel.Kleidungsteile.Traegt(k, a);
        var kennung = Lernplattform.Core.Spiel.Kleidungsteile.Kennung(w);
        var (o, u, s) = FigurMischung.Teile(kennung);
        var m = FigurMischung.Mischbar(k);
        return m.Contains(o) && m.Contains(u) && m.Contains(s) ? kennung : kl;
    }

    public static string? Frisur(PyObjekt? aussehen) => FigurTabelle.FrisurZu(Aussehen.Wert(Aussehen.Normalisieren(aussehen), "frisur"));

    public static bool Bart(PyObjekt? aussehen) => FigurTabelle.MitBart(Aussehen.Wert(Aussehen.Normalisieren(aussehen), "bart"));

    /// <summary>
    /// A 1.63.0 (Weisung P12-900 Punkt 2, Lenovo-Bericht A 1.62.0: 16-21 KB neuer Speicher je Bild, laufend Speicherbereinigung):
    /// merkt sich den Schluessel zum zuletzt gesehenen Aussehen. Ist es dasselbe Objekt mit denselben Eintraegen (Schluessel und
    /// Werte, ohne neuen Speicher verglichen), gilt der gemerkte Schluessel; sonst wird er neu gerechnet (auch wenn das Aussehen an
    /// derselben Stelle geaendert wurde). Vorher rechnete die Spielfigur den Schluessel je Bild neu (rund 10 KB je Bild).
    /// </summary>
    public sealed class SchluesselMerker
    {
        private PyObjekt? _quelle;
        private KeyValuePair<string, object?>[] _werte = [];
        private string? _schluessel;

        /// <summary>Wie oft wirklich gerechnet wurde (Tests).</summary>
        public int Gerechnet { get; private set; }

        public string Schluessel(PyObjekt? aussehen)
        {
            if (_schluessel is not null && ReferenceEquals(aussehen, _quelle) && Gleich(aussehen))
            {
                return _schluessel;
            }
            Gerechnet++;
            _schluessel = FigurWahl.Schluessel(aussehen);
            _quelle = aussehen;
            _werte = aussehen is null ? [] : [.. aussehen.Select(kv => kv.Value is PyObjekt t ? new KeyValuePair<string, object?>(kv.Key, Kopie(t)) : kv)];
            return _schluessel;
        }

        private bool Gleich(PyObjekt? a) => a is null ? _werte.Length == 0 : GleichListe(a, _werte);

        /// <remarks>
        /// A 1.65.0 (Fund Pruefbilder P12-931): verschachtelte Eintraege (Farben des Outfits) werden nach Inhalt verglichen und als
        /// Kopie gemerkt; vorher galt eine an derselben Stelle umgefaerbte Farbliste als unveraendert.
        /// </remarks>
        private static bool GleichListe(IReadOnlyList<KeyValuePair<string, object?>> a, IReadOnlyList<KeyValuePair<string, object?>> b)
        {
            if (a.Count != b.Count) { return false; }
            for (var i = 0; i < a.Count; i++)
            {
                if (!string.Equals(a[i].Key, b[i].Key, StringComparison.Ordinal)) { return false; }
                var gleich = (a[i].Value, b[i].Value) switch
                {
                    (PyObjekt x, PyObjekt y) => GleichListe(x, y),
                    var (x, y) => Equals(x, y),
                };
                if (!gleich) { return false; }
            }
            return true;
        }

        private static PyObjekt Kopie(PyObjekt t)
        {
            var k = new PyObjekt();
            foreach (var kv in t) { k.Add(kv.Key, kv.Value is PyObjekt u ? Kopie(u) : kv.Value); }
            return k;
        }
    }

    /// <summary>Muss der Spielstand noch "Mann oder Frau?" beantworten (B2P-30 F1 = a)?</summary>
    public static bool KoerperOffen(PyObjekt? aussehen) => Aussehen.Wert(Aussehen.Normalisieren(aussehen), "koerper") == "offen";

    /// <summary>Schluessel der Teile (gleicher Schluessel = gleiche Figur, kein Neubau).</summary>
    /// <remarks>
    /// A 1.65.0 (Fund Pruefbilder P12-931): mit den Farben des getragenen Outfits je Gruppe (sortiert); vorher blieb ein
    /// umgefaerbtes Outfit in der alten Farbe, weil der Schluessel gleich war und die Figur nicht neu eingefaerbt wurde.
    /// </remarks>
    public static string Schluessel(PyObjekt? aussehen)
    {
        var (o, h, r) = FigurAnlageFarben.Kapsel(aussehen);
        var farben = Aussehen.Normalisieren(aussehen)[Aussehen.KleidungsfarbenTeil] is PyObjekt f && f.Count > 0
            ? string.Join(',', f.Select(kv => kv.Key + "=" + Py.Str(kv.Value)).Order(StringComparer.Ordinal))
            : "-";
        // A 1.65.0: Farben der gemischten Stuecke gehoeren zum Schluessel (andere Farbe = andere Figur)
        var teile = Aussehen.Normalisieren(aussehen)[Lernplattform.Core.Spiel.Kleidungsteile.TeileTeil] is Lernplattform.Core.Daten.PyObjekt t
            ? string.Join(';', t.Select(x => x.Key + "=" + (x.Value is Lernplattform.Core.Daten.PyObjekt w ? w["modell"] + ":" + string.Join(',', ((w["farben"] as Lernplattform.Core.Daten.PyObjekt) ?? []).Select(f => f.Key + f.Value)) : "")))
            : "-";
        return string.Join('|', Koerper(aussehen), Kleidung(aussehen), Frisur(aussehen) ?? "-", Bart(aussehen) ? "bart" : "-", o, h, r, farben, teile);
    }
}
