using System.Numerics;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 3 Welle 3a T3 (Plan P3, Teil P3-Z): was der Godot-Teil vom Zug und von den Bahnuebergaengen zeichnet, ohne Godot (Tests in
/// Lernplattform.Tests). Godot rechnet nichts selbst: die Lagen kommen aus Engine und Kern ueber <see cref="BewegtTakt"/>.
/// <list type="bullet">
/// <item><b>Zug</b> wie die App (<c>StadtFlaeche.Zug.cs</c>, <c>StadtFlaeche.Rechnen.cs</c> ZugRechnen): die Wagen aus
/// <see cref="StadtSzene.ZugNetze"/> (mit Zuglicht nachts und Faerbung der Jahreszeit), Lage je Wagen aus
/// <see cref="Zugbahn.Lagen"/> an der Front <see cref="BewegtTakt.ZugVorne"/>; drinnen oder ohne Front kein Zug.</item>
/// <item><b>Schranke</b> (Nico P12-777, Bilder <c>A1.59.0_P3_Schranke_v2</c>): je Stelle der Baum <see cref="Bahnuebergang.BaumNetz"/>
/// an <see cref="Bahnuebergang.Kreuz.BaumLage"/>(Zu) und die zwei Lichter <see cref="Bahnuebergang.LichterNetz"/> an
/// <see cref="Bahnuebergang.Kreuz.Lage"/>. Leuchten die Lichter (<see cref="Schranken.Stelle.LichtAn"/>), zeigt die Stelle tags das
/// hellrote Netz <see cref="LichterAnTag"/> (<see cref="TagRot"/> ohne Marke) und nachts <see cref="LichterAnNacht"/> (Farbe
/// <see cref="Bahnuebergang.Licht"/> mit Nachtmarke: rot leuchtend wie heute), wie im Entwurf v2; sonst das dunkle
/// <see cref="LichterAus"/> (dunkelrot ohne Marke: tags dunkelrot, nachts dunkel, auch bei offener Schranke).</item>
/// </list>
/// Je Bild keine neuen Objekte (alle Felder beim Anlegen, Mono unter Android).
/// </summary>
public sealed class ZugAnsicht
{
    /// <summary>Ecken eines Quaders im Netz (sechs Seiten je vier Ecken).</summary>
    public const int QuaderEcken = 24;

    private readonly Matrix4x4[] _wagenLagen;
    private readonly Matrix4x4[][] _baumLagen;
    private readonly int[] _baumAnzahl;
    private readonly int[] _baumGruppe;
    private readonly Matrix4x4[] _anLagen;
    private readonly Matrix4x4[] _ausLagen;

    /// <summary>
    /// Ansicht fuer die Stadt <paramref name="szene"/>. Die Stellen der Schranken sind die beweglichen Ausstattungen der Stadt in ihrer
    /// Reihenfolge (wie <see cref="Schranken.Fuer"/>; gleich fuer jeden Verkehr der Szene, auch die Festgestalten).
    /// </summary>
    public ZugAnsicht(StadtSzene szene)
    {
        Szene = szene;
        // A 1.58.3 (Sammelliste 572): ohne verdeckte Flaechen gleicher Ebene (keine Streifen; das Netz der App bleibt)
        var roh = szene.Zug is null ? [] : szene.ZugNetze();
        var paare = 0;
        Wagen = [.. roh.Select(n =>
        {
            var ohne = ZugEbenen.OhneVerdeckte(n, out var p);
            paare += p;
            return ohne;
        })];
        EbenenPaareVorher = paare;
        _wagenLagen = new Matrix4x4[Math.Max(1, szene.Zug?.Wagen.Count ?? 0)];
        var stellen = szene.Andreaskreuze.Where(k => k.Beweglich).ToList();
        // je Laenge des Baums ein Netz (alle Stellen einer Stadt haben meist dieselbe Laenge)
        var laengen = new List<float>();
        _baumGruppe = new int[stellen.Count];
        for (var i = 0; i < stellen.Count; i++)
        {
            var baum = stellen[i].Baum;
            var g = laengen.IndexOf(baum);
            if (g < 0)
            {
                g = laengen.Count;
                laengen.Add(baum);
            }
            _baumGruppe[i] = g;
        }
        BaumLaengen = laengen;
        Baeume = [.. laengen.Select(Bahnuebergang.BaumNetz)];
        _baumLagen = [.. laengen.Select((_, g) => new Matrix4x4[_baumGruppe.Count(x => x == g)])];
        _baumAnzahl = new int[laengen.Count];
        _anLagen = new Matrix4x4[stellen.Count];
        _ausLagen = new Matrix4x4[stellen.Count];
        LichterAus = Bahnuebergang.LichterNetz();
        LichterAnTag = Umgefaerbt(LichterAus, TagRot, false);
        LichterAnNacht = Umgefaerbt(LichterAus, Bahnuebergang.Licht, true);
    }

    /// <summary>Die Stadt.</summary>
    public StadtSzene Szene { get; }

    /// <summary>Netz je Wagen (Raum des Modells, wie die App), leer ohne Zug.</summary>
    public IReadOnlyList<Netz> Wagen { get; }

    /// <summary>Paare verdeckter Dreiecke gleicher Ebene in allen Wagen vor dem Entfernen (A 1.58.3, Sammelliste 572).</summary>
    public int EbenenPaareVorher { get; }

    /// <summary>Netz je Laenge des Baums (<see cref="BaumLaengen"/>).</summary>
    public IReadOnlyList<Netz> Baeume { get; }

    /// <summary>Die verschiedenen Laengen der Baeume dieser Stadt.</summary>
    public IReadOnlyList<float> BaumLaengen { get; }

    /// <summary>Die zwei Lichter dunkel (<see cref="Bahnuebergang.Licht"/>, ohne Marke).</summary>
    public Netz LichterAus { get; }

    /// <summary>Hellrot der blinkenden Lichter am Tag (Entwurf v2, Nico P12-777: "tags hellrot").</summary>
    public static readonly Vector3 TagRot = new(1.0f, 0.16f, 0.10f);

    /// <summary>Ab diesem Nachtanteil (uNacht des Lichts) zeigen leuchtende Lichter das Nacht-Netz.</summary>
    public const float NachtAb = 0.5f;

    /// <summary>Die zwei Lichter leuchtend am Tag (<see cref="TagRot"/> ohne Marke), gleiche Form wie <see cref="LichterAus"/>.</summary>
    public Netz LichterAnTag { get; }

    /// <summary>Die zwei Lichter leuchtend in der Nacht (<see cref="Bahnuebergang.Licht"/> mit <see cref="Nachtlicht.Marke"/>), gleiche Form.</summary>
    public Netz LichterAnNacht { get; }

    /// <summary>Zahl der sichtbaren Wagen nach <see cref="Rechnen"/> (0 = kein Zug).</summary>
    public int WagenZahl { get; private set; }

    /// <summary>Lagen der Wagen (die ersten <see cref="WagenZahl"/>), Matrix der Engine.</summary>
    public ReadOnlySpan<Matrix4x4> WagenLagen => _wagenLagen.AsSpan(0, WagenZahl);

    /// <summary>Zahl der Baeume der Gruppe <paramref name="g"/> (Laenge <see cref="BaumLaengen"/>[g]).</summary>
    public int BaumZahl(int g) => _baumAnzahl[g];

    /// <summary>Lagen der Baeume der Gruppe <paramref name="g"/>.</summary>
    public ReadOnlySpan<Matrix4x4> BaumLagen(int g) => _baumLagen[g].AsSpan(0, _baumAnzahl[g]);

    /// <summary>Zahl der Stellen mit leuchtenden Lichtern.</summary>
    public int AnZahl { get; private set; }

    /// <summary>Lagen der leuchtenden Lichter.</summary>
    public ReadOnlySpan<Matrix4x4> AnLagen => _anLagen.AsSpan(0, AnZahl);

    /// <summary>Zahl der Stellen mit dunklen Lichtern.</summary>
    public int AusZahl { get; private set; }

    /// <summary>Lagen der dunklen Lichter.</summary>
    public ReadOnlySpan<Matrix4x4> AusLagen => _ausLagen.AsSpan(0, AusZahl);

    /// <summary>Die Hoechstzahl je Netz (fuer die Gruppen): Baeume der Gruppe <paramref name="g"/>.</summary>
    public int BaumHoechstens(int g) => _baumLagen[g].Length;

    /// <summary>Hoechstzahl der Lichter (je Netz eine je Stelle).</summary>
    public int LichterHoechstens => _anLagen.Length;

    /// <summary>
    /// Lagen nach dem letzten Schritt des Takts: Zug an der Front <paramref name="zugVorne"/> (null = kein Zug), Baeume und Lichter
    /// aus den Stellen von <paramref name="schranken"/> (null = keine). <paramref name="draussen"/> = nein: nichts (drinnen sieht man
    /// die Stadt nicht, wie die App).
    /// </summary>
    public void Rechnen(float? zugVorne, Schranken? schranken, bool draussen)
    {
        WagenZahl = 0;
        AnZahl = 0;
        AusZahl = 0;
        Array.Clear(_baumAnzahl);
        if (!draussen)
        {
            return;
        }
        if (zugVorne is { } vorne && Szene.Zug is { } bahn && Wagen.Count == bahn.Wagen.Count)
        {
            bahn.Lagen(Szene, vorne, _wagenLagen);
            WagenZahl = bahn.Wagen.Count;
        }
        if (schranken is null || schranken.Stellen.Count != _baumGruppe.Length)
        {
            return;
        }
        var stellen = schranken.Stellen;
        for (var i = 0; i < stellen.Count; i++)
        {
            var s = stellen[i];
            var k = s.Kreuz;
            var g = _baumGruppe[i];
            _baumLagen[g][_baumAnzahl[g]++] = k.BaumLage(s.Zu);
            if (s.LichtAn)
            {
                _anLagen[AnZahl++] = k.Lage;
            }
            else
            {
                _ausLagen[AusZahl++] = k.Lage;
            }
        }
    }

    /// <summary>Lagen aus dem Takt (nach <see cref="BewegtTakt.Weiter"/>).</summary>
    public void Rechnen(BewegtTakt takt) => Rechnen(takt.ZugVorne, takt.Schranken, takt.Spiel?.ImInnenraum != true);

    /// <summary>
    /// Dieselben Quader wie <paramref name="aus"/> (gleiche Ecken, gleiche Reihenfolge) in der Farbe <paramref name="farbe"/>, mit
    /// <paramref name="marke"/> zusaetzlich mit der Nachtmarke (der Shader laesst dann genau die Farbe <see cref="Bahnuebergang.Licht"/>
    /// nachts rot leuchten).
    /// </summary>
    public static Netz Umgefaerbt(Netz aus, Vector3 farbe, bool marke)
    {
        var an = new Netz();
        for (var q = 0; q + QuaderEcken <= aus.AnzahlEcken; q += QuaderEcken)
        {
            var min = new Vector3(float.MaxValue);
            var max = new Vector3(float.MinValue);
            for (var e = q; e < q + QuaderEcken; e++)
            {
                min = Vector3.Min(min, aus.Ort(e));
                max = Vector3.Max(max, aus.Ort(e));
            }
            an.Hinzu(new Teil(TeilArt.Quader, min.X, min.Y, min.Z, max.X, max.Y, max.Z, farbe));
        }
        if (marke)
        {
            an.Leuchten(0, an.AnzahlEcken);
        }
        return an;
    }
}
