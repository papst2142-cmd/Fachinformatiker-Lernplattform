using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 1.22.0 V2 „Zug sichtbar“ (Weisung P12-463, Entwurf P12-293 mit Nicos Bild-OK, Antworten 1c 2a 3a 5b): der Zug am
/// Bahnhof faehrt sichtbar. Die Szene baut die drei Wagen wie bisher als Stuecke (<see cref="StueckeVon"/> bis vor
/// <see cref="StueckeBis"/>, Lage am Bahnsteig unveraendert), zeichnet sie aber nicht mehr im festen Netz der Stadt, sondern
/// einzeln (<see cref="Lagen"/>) entlang der geglaetteten Gleislinie <see cref="Gleis"/>. Lage im Gleis ist der Weg
/// <c>vorne</c> der Front des ersten Wagens ab dem Anfang der Linie; <see cref="HaltVorne"/> = Halt am Bahnsteig (heutige Lage).
/// Jeder Wagen steht mit Front und Ende auf der Linie (auch im Bogen). Nur Darstellung: nichts davon geht in den Spielstand.
/// </summary>
public sealed class Zugbahn
{
    /// <summary>Einfahrt bis zum Halt (Nico 2a: 4 s).</summary>
    public const double EinfahrtSekunden = 4;

    /// <summary>Einsteigen (Nico 2a: 2 s).</summary>
    public const double EinsteigenSekunden = 2;

    /// <summary>Abblenden (Nico 2a: Ab- und Aufblenden zusammen 2 s).</summary>
    public const double AbblendenSekunden = 1;

    /// <summary>Aufblenden am Ziel-Bahnsteig.</summary>
    public const double AufblendenSekunden = 1;

    /// <summary>Ausfahrt sichtbar (Nico 2a: 2 s), danach darf man gleich gehen; der Zug faehrt weiter, bis er weg ist.</summary>
    public const double AusfahrtSekunden = 2;

    /// <summary>Hoechstens so weit vor dem Halt beginnt die Einfahrt (E1: 24 = 120 m, Anfangstempo 12 je Sekunde).</summary>
    public const float EinfahrWeg = 24f;

    /// <summary>So weit faehrt der Zug in den <see cref="AusfahrtSekunden"/> der Ausfahrt (gleichmaessig schneller).</summary>
    public const float AusfahrWeg = 6f;

    /// <summary>Nach so vielen Sekunden Ausfahrt ist der Zug in jedem Fall weg (Sicherung, die Linie endet vorher).</summary>
    public const double AusfahrtHoechstens = 30;

    private readonly float[] _weg;

    internal Zugbahn(IReadOnlyList<Vector2> gleis, float haltVorne, IReadOnlyList<GrafikModell> wagen, float skala, int stueckeVon, Vector2? bahnsteig)
    {
        Gleis = gleis;
        _weg = new float[gleis.Count];
        for (var i = 1; i < gleis.Count; i++)
        {
            _weg[i] = _weg[i - 1] + Vector2.Distance(gleis[i - 1], gleis[i]);
        }
        GleisLaenge = _weg[^1];
        HaltVorne = haltVorne;
        Wagen = wagen;
        Skala = skala;
        WagenLang = [.. wagen.Select(w => (w.Max.Z - w.Min.Z) * skala)];
        Laenge = WagenLang.Sum();
        StueckeVon = stueckeVon;
        StueckeBis = stueckeVon + wagen.Count;
        var (vorn, _) = Punkt(haltVorne);
        var (hinten, _) = Punkt(haltVorne - Laenge);
        Richtung = Vector2.Normalize(vorn - hinten);
        Mitte = (vorn + hinten) / 2;
        // Seite des Bahnsteigs: zum verknuepften Bahnsteig, sonst links der Fahrtrichtung (wie im Entwurf)
        var n = (bahnsteig ?? Mitte) - Mitte;
        n -= Richtung * Vector2.Dot(n, Richtung);
        Seite = n.Length() < 1e-4f ? new Vector2(-Richtung.Y, Richtung.X) : Vector2.Normalize(n);
    }

    /// <summary>Geglaettete Gleislinie, ausgerichtet in Fahrtrichtung des Zugs (Kopf vorne).</summary>
    public IReadOnlyList<Vector2> Gleis { get; }

    /// <summary>Laenge der Gleislinie.</summary>
    public float GleisLaenge { get; }

    /// <summary>Weg der Front beim Halt am Bahnsteig.</summary>
    public float HaltVorne { get; }

    /// <summary>Die drei Wagen (a, b, c) in Fahrtrichtung.</summary>
    public IReadOnlyList<GrafikModell> Wagen { get; }

    /// <summary>Massstab der Wagen (Breite = <see cref="StadtSzene.ZugBreite"/>).</summary>
    public float Skala { get; }

    /// <summary>Laenge jedes Wagens.</summary>
    public IReadOnlyList<float> WagenLang { get; }

    /// <summary>Laenge des ganzen Zugs.</summary>
    public float Laenge { get; }

    /// <summary>Erstes Stueck des Zugs in <see cref="StadtSzene.Stuecke"/>.</summary>
    public int StueckeVon { get; }

    /// <summary>Erstes Stueck nach dem Zug.</summary>
    public int StueckeBis { get; }

    /// <summary>Mitte des haltenden Zugs (Gleismitte).</summary>
    public Vector2 Mitte { get; }

    /// <summary>Fahrtrichtung beim Halt.</summary>
    public Vector2 Richtung { get; }

    /// <summary>Quer vom Gleis zum Bahnsteig.</summary>
    public Vector2 Seite { get; }

    /// <summary>Gleis hinter dem haltenden Zug (bis zum Anfang der Linie).</summary>
    public float RaumHinten => HaltVorne - Laenge;

    /// <summary>Gleis vor dem haltenden Zug (bis zum Ende der Linie).</summary>
    public float RaumVorn => GleisLaenge - HaltVorne;

    /// <summary>Durchgangsbahnhof: auf beiden Seiten mindestens eine Zuglaenge Gleis.</summary>
    public bool Durchgehend => RaumHinten >= Laenge && RaumVorn >= Laenge;

    /// <summary>Einfahrt von hinten (Weg waechst); sonst kommt der Zug vom Ende der Linie zurueck (Kopfgleis, E1).</summary>
    public bool EinfahrtVonHinten => Durchgehend || RaumHinten >= RaumVorn;

    /// <summary>Ausfahrt nach vorn (Weg waechst); am Kopfgleis faehrt der Zug dorthin zurueck, woher er kam.</summary>
    public bool AusfahrtNachVorn => Durchgehend || RaumVorn > RaumHinten;

    /// <summary>Wo die Figur auf den Zug wartet (Entwurf 01: auf dem Bahnsteig, etwas vor der Mitte).</summary>
    public Vector2 Warteplatz => Mitte + (Seite * ((StadtSzene.ZugBreite / 2) + (1.6f * StadtSzene.Meter))) + (Richtung * (0.15f * Laenge));

    /// <summary>Tuer des mittleren Wagens auf der Seite des Bahnsteigs (Entwurf 02).</summary>
    public Vector2 Tuer => Mitte + (Seite * ((StadtSzene.ZugBreite / 2) + (0.45f * StadtSzene.Meter)));

    /// <summary>Wo die Figur nach der Ankunft steht (Entwurf 04: auf dem Bahnsteig, etwas hinter der Mitte).</summary>
    public Vector2 Ausstieg => Mitte + (Seite * ((StadtSzene.ZugBreite / 2) + (1.2f * StadtSzene.Meter))) - (Richtung * (0.2f * Laenge));

    /// <summary>Punkt und Richtung der Linie beim Weg <paramref name="s"/>; vor dem Anfang und nach dem Ende geradeaus weiter.</summary>
    public (Vector2 Punkt, Vector2 Richtung) Punkt(float s)
    {
        var n = Gleis.Count;
        if (s <= 0)
        {
            var d0 = Vector2.Normalize(Gleis[1] - Gleis[0]);
            return (Gleis[0] + (d0 * s), d0);
        }
        if (s >= GleisLaenge)
        {
            var d1 = Vector2.Normalize(Gleis[n - 1] - Gleis[n - 2]);
            return (Gleis[n - 1] + (d1 * (s - GleisLaenge)), d1);
        }
        var i = Array.BinarySearch(_weg, s);
        i = i >= 0 ? Math.Min(i, n - 2) : Math.Max(0, ~i - 1);
        while (i < n - 2 && _weg[i + 1] - _weg[i] < 1e-6f)
        {
            i++;
        }
        var lang = _weg[i + 1] - _weg[i];
        var d = (Gleis[i + 1] - Gleis[i]) / MathF.Max(lang, 1e-6f);
        return (Gleis[i] + (d * (s - _weg[i])), lang < 1e-6f ? Vector2.UnitX : d);
    }

    /// <summary>
    /// Lage jedes Wagens, wenn die Front beim Weg <paramref name="vorne"/> steht: Front und Ende jedes Wagens auf der Linie,
    /// Hoehe wie beim stehenden Zug (Schiene, Gelaende). Genau beim Halt die Lage der Stuecke der Szene (bildgleich wie bisher).
    /// </summary>
    public void Lagen(StadtSzene szene, float vorne, Span<Matrix4x4> ziel)
    {
        if (vorne == HaltVorne)
        {
            for (var k = 0; k < Wagen.Count; k++)
            {
                ziel[k] = szene.Stuecke[StueckeVon + k].Lage;
            }
            return;
        }
        var s = vorne;
        for (var k = 0; k < Wagen.Count; k++)
        {
            var w = Wagen[k];
            var (front, _) = Punkt(s);
            var (ende, _) = Punkt(s - WagenLang[k]);
            var anker = new Vector3((w.Min.X + w.Max.X) / 2, w.Min.Y, w.Max.Z);
            var lage = StadtSzene.Lage(w, anker, new Vector3(Skala), new Vector3(front.X, StadtSzene.Hoehe.Schiene - 0.015f, front.Y), front - ende);
            var h = szene.BodenHoehe(lage.M41, lage.M43);
            if (h > 0f)
            {
                lage.M42 += h;
            }
            ziel[k] = lage;
            s -= WagenLang[k];
        }
    }

    /// <summary>Weg der Front waehrend der Einfahrt nach <paramref name="sekunden"/> (gleichmaessig gebremst bis zum Halt).</summary>
    public float Einfahrt(double sekunden)
    {
        var u = (float)Math.Clamp(1 - (sekunden / EinfahrtSekunden), 0, 1);
        var raum = (EinfahrtVonHinten ? RaumHinten : RaumVorn) + Laenge;
        var weg = MathF.Min(EinfahrWeg, MathF.Max(raum, 0f)) * u * u;
        return HaltVorne + (EinfahrtVonHinten ? -weg : weg);
    }

    /// <summary>Weg der Front waehrend der Ausfahrt nach <paramref name="sekunden"/> (gleichmaessig schneller); null = weg.</summary>
    public float? Ausfahrt(double sekunden)
    {
        if (sekunden >= AusfahrtHoechstens)
        {
            return null;
        }
        var u = (float)(sekunden / AusfahrtSekunden);
        var weg = AusfahrWeg * u * u;
        var s = HaltVorne + (AusfahrtNachVorn ? weg : -weg);
        return Weg(s) ? null : s;
    }

    /// <summary>
    /// Durchfahrt (Weisung P12-466, Nico 1c): so viele Sekunden echter Zeit nach dem letzten Zug faehrt der naechste durch (nur im
    /// Spiel, nur Darstellung).
    /// </summary>
    public const double DurchfahrtAbstand = 360;

    /// <summary>Durchfahrt (Nico 2a): so lange haelt der durchfahrende Zug am Bahnsteig, dann faehrt er weiter.</summary>
    public const double DurchfahrtHalt = 4;

    /// <summary>„Zug nach …“ waehrend einer Durchfahrt (Nico 3a): so lange braucht der durchfahrende Zug, bis er aus dem Bild ist.</summary>
    public const double RaeumenSekunden = 2;

    /// <summary>
    /// Weg der Front, wenn ein durchfahrender Zug von <paramref name="start"/> aus zuegig das Bild verlaesst (gleichmaessig schneller,
    /// nach <see cref="RaeumenSekunden"/> ganz weg, in der Richtung der Ausfahrt); null = weg.
    /// </summary>
    public float? Raeumen(float start, double sekunden)
    {
        if (sekunden >= RaeumenSekunden)
        {
            return null;
        }
        var u = (float)(sekunden / RaeumenSekunden);
        var bis = AusfahrtNachVorn ? GleisLaenge + Laenge + 0.6f - start : start + 0.6f;
        var s = start + ((AusfahrtNachVorn ? 1f : -1f) * MathF.Max(bis, 0f) * u * u);
        return Weg(s) ? null : s;
    }

    /// <summary>Welle A 1.59.0 (Nico P12-736): Tempo des Stundenzugs ohne Halt (Einheiten je Sekunde; 4 = 20 m/s).</summary>
    public const float StundenzugTempo = 4f;

    /// <summary>
    /// Welle A 1.59.0 (Nico P12-736 "jede volle Spielstunde ein Zug", ohne Halt): Weg der Front <paramref name="sekunden"/> nach dem
    /// Start. Der Zug kommt von ausserhalb (Front <see cref="StundenzugAnlauf"/> vor dem Anfang der Linie, geradeaus verlaengert),
    /// damit die Schranke eines Uebergangs nahe am Anfang rechtzeitig unten ist, und faehrt mit festem Tempo
    /// <see cref="StundenzugTempo"/> ueber die ganze Linie, bis er hinter dem Ende weg ist (null). Nur an einem Durchgangsbahnhof
    /// (<see cref="Durchgehend"/>); sonst null (der Aufrufer nimmt die Durchfahrt mit Halt). Nur Darstellung.
    /// </summary>
    public float? Durchzug(double sekunden)
    {
        if (!Durchgehend || sekunden < 0)
        {
            return null;
        }
        var s = (float)(sekunden * StundenzugTempo) - StundenzugAnlauf;
        return s - Laenge > GleisLaenge + 0.5f ? null : s;
    }

    /// <summary>Anlauf des Stundenzugs vor dem Anfang der Linie: so weit, wie er in der Vorlaufzeit der Schranken faehrt, plus 1.</summary>
    public const float StundenzugAnlauf = (float)(Schranken.Vorlauf * StundenzugTempo) + 1f;

    /// <summary>
    /// Welle A 1.59.0: Weg auf der Linie am Lot von <paramref name="p"/> und der Abstand dorthin (z. B. fuer einen Bahnuebergang).
    /// </summary>
    public (float Weg, float Abstand) WegBei(Vector2 p)
    {
        float s = 0, bester = float.MaxValue;
        for (var i = 0; i + 1 < Gleis.Count; i++)
        {
            var d = Gleis[i + 1] - Gleis[i];
            var l = _weg[i + 1] - _weg[i];
            if (l < 1e-6f)
            {
                continue;
            }
            var t = Math.Clamp(Vector2.Dot(p - Gleis[i], d) / (l * l), 0, 1);
            var a = Vector2.Distance(p, Gleis[i] + (d * t));
            if (a < bester)
            {
                bester = a;
                s = _weg[i] + (t * l);
            }
        }
        return (s, bester);
    }

    /// <summary>Ist der Zug mit der Front beim Weg <paramref name="vorne"/> ganz hinter einem Ende der Linie (nicht mehr da)?</summary>
    public bool Weg(float vorne) => vorne - Laenge > GleisLaenge + 0.5f || vorne < -0.5f;

    /// <summary>
    /// Die Bahn aus der Gleislinie <paramref name="gleis"/> und der Front <paramref name="vorne"/> mit Richtung
    /// <paramref name="richtung"/> des stehenden Zugs (beim Bau der Szene); null bei zu kurzer Linie.
    /// </summary>
    internal static Zugbahn? Aus(IReadOnlyList<Vector2> gleis, Vector2 vorne, Vector2 richtung, IReadOnlyList<GrafikModell> wagen, float skala, int stueckeVon, Vector2? bahnsteig)
    {
        if (gleis.Count < 2)
        {
            return null;
        }
        // Lot der Front auf die Linie und Richtung des Stuecks dort
        float s = 0, bester = float.MaxValue, weg = 0;
        var dort = Vector2.Zero;
        for (var i = 0; i + 1 < gleis.Count; i++)
        {
            var d = gleis[i + 1] - gleis[i];
            var l = d.Length();
            if (l < 1e-6f)
            {
                continue;
            }
            var t = Math.Clamp(Vector2.Dot(vorne - gleis[i], d) / (l * l), 0, 1);
            var a = Vector2.Distance(vorne, gleis[i] + (d * t));
            if (a < bester)
            {
                bester = a;
                s = weg + (t * l);
                dort = d / l;
            }
            weg += l;
        }
        if (Vector2.Dot(dort, richtung) < 0)
        {
            gleis = [.. gleis.Reverse()];
            s = weg - s;
        }
        return new Zugbahn(gleis, s, wagen, skala, stueckeVon, bahnsteig);
    }
}
