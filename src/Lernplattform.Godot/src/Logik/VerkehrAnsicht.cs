using System.Numerics;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 3 Welle 3a T1 (Plan P3 Abschnitt 1, Teil P3-V): Autos und Festgestalten im Godot-Teil wie das Spiel der App
/// (<c>StadtFlaeche.AutoLagenRechnen</c>, <c>StadtFlaeche.Netze.cs</c>). Godot rechnet nichts selbst: der Verkehr faehrt im
/// <see cref="BewegtTakt"/> (Engine), diese Ansicht liest nur die Lagen und ordnet sie den Modellen zu. Ein Satz (<see cref="FestVerkehr.Satz"/>)
/// = Autos oder die Gestalten einer Festzeit; je Modell eine Gruppe (<see cref="Eintrag"/>, MultiMesh im Godot-Teil), nah und fern getrennt
/// (Fernform ab <see cref="Grafikwerte.Fern"/>), "nur jedes zweite Auto" wie <see cref="FestVerkehr.Gezeigt(Verkehr, bool)"/>.
/// Busse (Nummer ab <see cref="Buslinie.ErsteNummer"/>) zeichnet der Teil P3-B, die Wartenden der Teil P3-L.
/// Ohne Godot (Tests in Lernplattform.Tests). Je Bild (<see cref="LagenSetzen"/>) keine neuen Objekte.
/// </summary>
public sealed class VerkehrAnsicht
{
    /// <summary>Eine Gruppe gleicher Stuecke: Netz der Engine im eigenen Raum, hoechstens so viele, Nah- oder Fernform.</summary>
    public sealed class Eintrag(string name, Netz netz, int hoechstens, bool fern)
    {
        /// <summary>Name der Gruppe (Modell bzw. Gestalt und Schrittbild).</summary>
        public string Name { get; } = name;

        /// <summary>Das Netz (Engine), gezeichnet mit je einer Lage je Stueck.</summary>
        public Netz Netz { get; } = netz;

        /// <summary>Fernform (true) oder nahe Form.</summary>
        public bool Fern { get; } = fern;

        /// <summary>Lagen der Stuecke dieses Bilds (Matrix der Engine), gueltig bis <see cref="Anzahl"/>.</summary>
        public Matrix4x4[] Lagen { get; } = new Matrix4x4[hoechstens];

        /// <summary>Stuecke in diesem Bild.</summary>
        public int Anzahl { get; internal set; }
    }

    private readonly List<Eintrag> _eintraege = [];
    private readonly int[] _autoNah;
    private readonly int[] _autoFern;
    private readonly GrafikModell?[] _autoModell;
    private readonly List<FestVerkehr.Gestalt>? _gestalten;
    private readonly int[] _gestaltNah = [];
    private readonly int[] _gestaltFern = [];

    private VerkehrAnsicht(FestVerkehr.Satz satz, Verkehr verkehr, List<FestVerkehr.Gestalt>? gestalten, GrafikBibliothek grafik, bool halb)
    {
        Satz = satz;
        Verkehr = verkehr;
        Halb = halb;
        _autoNah = new int[verkehr.Autos.Count];
        _autoFern = new int[verkehr.Autos.Count];
        _autoModell = new GrafikModell?[verkehr.Autos.Count];
        Array.Fill(_autoNah, -1);
        Array.Fill(_autoFern, -1);
        if (gestalten is not null)
        {
            // wie StadtFlaeche.AutoLagenRechnen: die gezeigten Gestalten (halb = jede zweite), je Schrittbild eine Gruppe
            _gestalten = FestVerkehr.Gezeigt(gestalten, halb);
            _gestaltNah = new int[_gestalten.Count];
            _gestaltFern = new int[_gestalten.Count];
            for (var i = 0; i < _gestalten.Count; i++)
            {
                var g = _gestalten[i];
                _gestaltNah[i] = _eintraege.Count;
                for (var b = 0; b < g.Bilder.Count; b++)
                {
                    _eintraege.Add(new Eintrag("fest:" + i + ":" + g.Platz.Art + ":" + b, g.Bilder[b], 1, false));
                }
                _gestaltFern[i] = _eintraege.Count;
                _eintraege.Add(new Eintrag("fest:" + i + ":" + g.Platz.Art + ":fern", g.Fern, 1, true));
            }
            return;
        }
        // Autos: je Modell eine Gruppe nah und fern (gleiche Auswahl wie FestVerkehr.Gezeigt: halb = Stelle 0, 2, 4, ...; Busse nie hier)
        var zahl = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < verkehr.Autos.Count; i++)
        {
            if (Gezeigt(verkehr, i, halb))
            {
                zahl[verkehr.Autos[i].Modell] = zahl.GetValueOrDefault(verkehr.Autos[i].Modell) + 1;
            }
        }
        var nah = new Dictionary<string, int>(StringComparer.Ordinal);
        var fernNr = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < verkehr.Autos.Count; i++)
        {
            var a = verkehr.Autos[i];
            if (!Gezeigt(verkehr, i, halb) || grafik.Modell(Fahrzeugmodelle.Zeichnen(a.Modell)) is not { } am)
            {
                continue;
            }
            if (!nah.TryGetValue(a.Modell, out var n))
            {
                n = _eintraege.Count;
                nah[a.Modell] = n;
                _eintraege.Add(new Eintrag("auto:" + a.Modell, FestVerkehr.AutoNetz(grafik, a.Modell, false), zahl[a.Modell], false));
                fernNr[a.Modell] = _eintraege.Count;
                _eintraege.Add(new Eintrag("auto:" + a.Modell + ":fern", FestVerkehr.AutoNetz(grafik, a.Modell, true), zahl[a.Modell], true));
            }
            _autoNah[i] = n;
            _autoFern[i] = fernNr[a.Modell];
            _autoModell[i] = am;
        }
    }

    /// <summary>Der Satz dieser Ansicht.</summary>
    public FestVerkehr.Satz Satz { get; }

    /// <summary>Der Verkehr des Satzes (der Takt bewegt ihn).</summary>
    public Verkehr Verkehr { get; }

    /// <summary>Mit "nur jedes zweite Auto" gebaut (Stufe Niedrig).</summary>
    public bool Halb { get; }

    /// <summary>Alle Gruppen (Reihenfolge fest ab dem Bau).</summary>
    public IReadOnlyList<Eintrag> Eintraege => _eintraege;

    /// <summary>
    /// Ansicht fuer den Satz <paramref name="satz"/> der Szene <paramref name="szene"/>: Verkehr wie <see cref="FestVerkehr.VerkehrFuer"/>
    /// (oder <paramref name="verkehr"/>, z. B. der des Takts), Gestalten aus der Grafik des Spiels. Darf im Hintergrund laufen (nur Engine).
    /// </summary>
    public static VerkehrAnsicht Bauen(StadtSzene szene, FestVerkehr.Satz satz, GrafikBibliothek grafik, bool halb, Verkehr? verkehr = null) =>
        new(satz, verkehr ?? FestVerkehr.VerkehrFuer(szene, satz), satz == FestVerkehr.Satz.Autos ? null : FestVerkehr.Gestalten(grafik, satz), grafik, halb);

    /// <summary>Wird das Fahrzeug an Stelle <paramref name="i"/> hier gezeichnet? (kein Bus; halb = nur Stelle 0, 2, 4, ... wie die App).</summary>
    public static bool Gezeigt(Verkehr verkehr, int i, bool halb) =>
        verkehr.Autos[i].Nummer < Buslinie.ErsteNummer && (!halb || i % 2 == 0);

    /// <summary>Werte der Grafikstufe der App (Uebergabe "niedrig"/"mittel"/"hoch"; sonst Mittel wie die Vorgabe der App).</summary>
    public static Grafikwerte Werte(string? stufe) => stufe switch
    {
        "niedrig" => Grafikstufen.Niedrig,
        "hoch" => Grafikstufen.Hoch,
        _ => Grafikstufen.Mittel,
    };

    /// <summary>Satz der Szene zur Spieluhr <paramref name="uhr"/> (Spielminuten) wie <c>StadtFlaeche.UebergangTakt</c>.</summary>
    public static FestVerkehr.Satz SatzFuer(StadtSzene szene, long uhr) => FestVerkehr.Fuer(szene.Fest, Tageslicht.FesteUhr ?? uhr, szene.Jahreszeit);

    /// <summary>
    /// Lagen dieses Bilds in die Gruppen (wie <c>StadtFlaeche.AutoLagenRechnen</c>): <paramref name="fern"/> = Fernformen. Gestalten
    /// zeigen das Schrittbild nach dem Weg (<see cref="FestVerkehr.Bild"/>), ohne Strecke nichts. Keine neuen Objekte.
    /// </summary>
    public void LagenSetzen(bool fern)
    {
        foreach (var e in _eintraege)
        {
            e.Anzahl = 0;
        }
        var autos = Verkehr.Autos;
        if (_gestalten is not null)
        {
            for (var i = 0; i < _gestalten.Count; i++)
            {
                var g = _gestalten[i];
                Verkehr.Auto? auto = null;
                for (var k = 0; k < autos.Count; k++)
                {
                    if (autos[k].Nummer == g.Platz.Strecke)
                    {
                        auto = autos[k];
                        break;
                    }
                }
                if (auto is null)
                {
                    continue;
                }
                // FestVerkehr.Lage/Lagen: Weg hinter dem Fahrzeug der Strecke, Schrittbild nach dem Weg
                var weg = auto.Weg - g.Platz.Hinten;
                var (ort, richtung) = auto.Lage(weg);
                var e = _eintraege[fern ? _gestaltFern[i] : _gestaltNah[i] + (g.Bilder.Count > 1 ? FestVerkehr.Bild(weg) : 0)];
                e.Lagen[e.Anzahl++] = FestVerkehr.Matrix(g.Platz.Art, i, ort, richtung, weg);
            }
            return;
        }
        var n = Math.Min(autos.Count, _autoNah.Length);
        for (var i = 0; i < n; i++)
        {
            var nr = fern ? _autoFern[i] : _autoNah[i];
            if (nr < 0 || _autoModell[i] is not { } am)
            {
                continue;
            }
            var auto = autos[i];
            // Sammelliste 493: Ort aus Lage, Blick als Achse Heck-Front (wie die App)
            var ort = auto.Lage(auto.Weg).Ort;
            var richtung = auto.Blick(auto.Weg);
            var anker = new Vector3((am.Min.X + am.Max.X) / 2, am.Min.Y, (am.Min.Z + am.Max.Z) / 2);
            var e = _eintraege[nr];
            e.Lagen[e.Anzahl++] = StadtSzene.Lage(am, anker, new Vector3(StadtSzene.Meter * 1.1f), new Vector3(ort.X, StadtSzene.Hoehe.Strasse, ort.Y), richtung);
        }
    }

    /// <summary>
    /// Beim Wechsel des Satzes (Festzeit) behalten die Schranken ihre Stellung: der neue Verkehr <paramref name="neu"/> nimmt die Schranken
    /// des alten <paramref name="alt"/> (gleiche Stadt; sonst stuende ein Zug am Uebergang ploetzlich vor offener Schranke). Nur Godot (in der
    /// App stehen die Schranken offen).
    /// </summary>
    public static void SchrankenUebernehmen(Verkehr alt, Verkehr neu)
    {
        if (alt.Schranken is { } schranken && neu.Schranken is not null)
        {
            neu.Schranken = schranken;
        }
    }

    /// <summary>Nummer der Ampel-Gruppe eines Netzes des Godot-Teils ("ampel:g", Art 4), sonst -1.</summary>
    public static int AmpelGruppe(string name, int art) =>
        art == 4 && name.StartsWith("ampel:", StringComparison.Ordinal) && int.TryParse(name.AsSpan(6), out var g) && g is >= 0 and < Ampeln.Gruppen ? g : -1;

    /// <summary>Leuchtet die Ampel-Gruppe <paramref name="gruppe"/> mit dem Takt des Verkehrs (wie <c>StadtFlaeche.AmpelLichterZeichnen</c>)?</summary>
    public static bool AmpelAn(int gruppe, Verkehr verkehr) => Ampeln.GruppeAn(gruppe, verkehr.Zeit);
}
