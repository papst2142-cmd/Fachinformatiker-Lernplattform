// Rock 3 (Nico 17.12.2026 11:11 MEZ: "Huefte/Guertel muss zu sein, da darf man nicht mehr reingucken, durchgucken"): der Guertel bzw.
// Bund von Kleid und Bluse+Rock stand schon in der Ruhelage 1-3 cm vom Oberteil ab (Messung Rock 3: Kleid vorn 2,1 cm, Seite 2,9 cm,
// Bluse+Rock Seite hinten 2,8 cm). Von oben (Kriechen, Hocke, Kamera hoeher als die Huefte) sah man in diesen Spalt: dunkles Band,
// Innenseite des Guertels, Haut, an der Seite sogar durch bis zum Boden (Nico v7 Kleid Kriechen 0:47, Bluse+Rock Kriechen 0:53).
// Weg: das Oberteil, das in Ruhe unter dem Guertel steckt, wird bis knapp an die Innenseite des Guertels nach aussen gelegt (wie eine
// eingesteckte Bluse, die den Bund ausfuellt); darueber laeuft es auf Rampe (m) wieder in seine eigene Form. Nur nach aussen, nur
// Oberteil-Teile (Oberteil, Bluse, Knopfleiste), Guertel und Rock bleiben, wie sie sind. Die gefuellten Ecken bekommen (im selben
// Mass wie die Verschiebung) die Gewichte der naechsten Guertel-Ecke: sie laufen in jeder Bewegung mit dem Guertel (Probe ohne das:
// beim Kriechen stach die weisse Bluse ueber dem Bund durch den Rock). Dreiecke bleiben gleich.
// Schalter B2VBUND=aus nur fuer Vergleichsbilder (Stand v7).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurBund
{
    public static readonly bool An = System.Environment.GetEnvironmentVariable("B2VBUND") != "aus";

    /// <summary>So weit (m) bleibt das gefuellte Oberteil innen vor dem Guertel (Mindestabstand Schicht 0).</summary>
    public static readonly float Abstand = Wert("B2BUNDAB", 0.003f);

    /// <summary>Rock 6: Abstand (m) an der Oberkante des Guertels beim Kleid (unten <see cref="Abstand"/>, dazwischen nach der Hoehe im
    /// Guertel). Mit 3 mm oben stach das Kleid in Bewegung an der Oberkante 0-1 Bildpunkt ueber den Guertel (feine rote Zacken, Stand 5:
    /// 790 Bildpunkte in 79 Rundum-Bildern, v7 5). Mit 4,5 mm: 0; mit 6 mm auch 0, aber mehr Einblick am Bund (Huefte 1946 -> 2706,
    /// 4,5 mm: 2264). Bei Bluse+Rock war die Oberkante schon sauber (0), dort machte der groessere Abstand den Einblick schlechter
    /// (20171 -> 22319), darum gilt er nur fuer das Kleid. B2BUNDABOBEN fuer Vergleiche.</summary>
    public static readonly float AbstandOben = Wert("B2BUNDABOBEN", 0.0045f);

    /// <summary>Abstand oben fuer ein Outfit: <see cref="AbstandOben"/> beim Kleid, sonst <see cref="Abstand"/>.</summary>
    private static float AbstandObenFuer(IList<MeshInstance3D> outfit) => IstKleid(outfit) ? AbstandOben : Abstand;

    private static float AbstandBei(float hoch, float oben) => Mathf.Lerp(Abstand, oben, Math.Clamp(hoch, 0f, 1f));

    private static bool IstKleid(IList<MeshInstance3D> outfit) => outfit.Any(x => x.Name.ToString().Contains("Kleid_Oberteil", StringComparison.Ordinal));

    /// <summary>Ab diesem Anteil der Guertelhoehe (0 = Unterkante, 1 = Oberkante) wird gefuellt; 0 = ganzer Guertel (Probe Rock 4).</summary>
    public static readonly float Von = Wert("B2BUNDVON", 0f);

    /// <summary>Probe Rock 4: Gewichte der Guertel-Ecke auch in der Rampe voll (1) statt im Mass der Verschiebung.</summary>
    /// <summary>Rock 4: Gewichte der Guertel-Ecke mit ihren Rock-Knochen uebernehmen (der Bund haengt zu ~20 % an den Rock-Ketten; ohne
    /// dachte ich, laeuft die gefuellte Bluse nicht mit dem Bund). Probe ohne Wirkung auf das Durchblitzen, darum nur mit B2BUNDROCK=an.</summary>
    public static readonly bool MitRock = System.Environment.GetEnvironmentVariable("B2BUNDROCK") == "an";

    /// <summary>Rock 5: Dreiecke des Oberteils ganz unter dem Guertel (voll gefuellt) bekommen den Stoff des Guertels. Die Fuellung
    /// bleibt (Nico mag das Ausfuellen), sie ist nur nicht mehr weiss: wo der Bund in Bewegung einen Spalt hat, blitzt kein Weiss mehr
    /// durch (Teilbau Bluse+Rock mit geradem Bund, helle Bildpunkte gegen ohne: Hocke 15035 -> 6126, Kriechen 10631 -> 2287; v7 4382
    /// und 2234). Die Rampe ueber dem Guertel bleibt im Stoff des Oberteils. B2BUNDDUNKEL=aus nur fuer Vergleiche.</summary>
    public static readonly bool Dunkel = System.Environment.GetEnvironmentVariable("B2BUNDDUNKEL") != "aus";

    /// <summary>Rock 6: Oberteil auch unter der Unterkante des Guertels (im Rock gesteckt) im Guertel-Stoff, nicht nur im Guertel. Sonst
    /// blieben die Dreiecke an der Unterkante weiss und blitzten in Sitzen und Kriechen durch den offenen Bund (Bluse+Rock, helle
    /// Bildpunkte am Bund Rundum: Sitzen 4192 -> 3749 (v7 3934), Kriechen 3375 -> 2252 (v7 2234)). Form und Bewegung bleiben gleich
    /// (alle anderen Pruefwerte bytegleich). B2BUNDDUNKELUNTEN=aus fuer Vergleiche.</summary>
    public static readonly bool DunkelUnten = System.Environment.GetEnvironmentVariable("B2BUNDDUNKELUNTEN") != "aus";

    /// <summary>Rock 4 (Nico 17.12.2026 17:56 MEZ "Die Kuhle kann auf jeden Fall weg"): hinten kippte der Bund oben bis 5 cm nach innen
    /// (in Ruhe unten 13,9 cm, oben 8,8 cm von der Mitte; das Ausgangsmodell folgte dem Hohlkreuz). Dort blitzte die gefuellte Bluse in
    /// Bewegung durch den Bund. Jetzt wird der Bund vor dem Fuellen senkrecht gestellt: in jedem Winkel-Abschnitt, in dem die obere
    /// Haelfte weiter innen liegt als die untere, wandert jede Bund-Ecke um diesen Unterschied mal ihre Hoehe im Bund (0 unten, 1 oben)
    /// nach aussen; der Unterschied wird ueber 5 Nachbar-Abschnitte geglaettet. Unterkante, Rock und Gewichte bleiben. B2BUNDGERADE=aus
    /// nur fuer Vergleiche.</summary>
    public static readonly bool Gerade = System.Environment.GetEnvironmentVariable("B2BUNDGERADE") != "aus";

    /// <summary>Rock 5 (Nico 17.12.2026 20:54 MEZ: "Du haettest beim Rock die Huefte, da wo der Guertel ist, schmaler werden lassen
    /// muessen ... jetzt ist es ein Rettungsring geworden"): statt den Bund nach aussen zu stellen und das Oberteil bis an ihn
    /// aufzufuellen, wird der Bund auf das Oberteil gezogen. Je Winkel-Abschnitt: Abstand Guertel-Innenseite zum Oberteil unten und
    /// oben im Guertel; jede Guertel-Ecke wandert um diesen Abstand minus <see cref="Abstand"/> (zwischen unten und oben nach ihrer
    /// Hoehe), Rock und Futter darunter auf 8 cm sanft auslaufend mit. Nie naeher als <see cref="Abstand"/> an Oberteil oder Radler.
    /// Ersetzt <see cref="Gerade"/> (die Kuhle verschwindet mit, weil oben und unten je auf das Oberteil gehen). B2BUNDENGER=aus
    /// fuer Vergleiche.</summary>
    public static readonly bool Enger = System.Environment.GetEnvironmentVariable("B2BUNDENGER") != "aus";

    /// <summary>Auslauf (m) unter dem Guertel, auf dem Rock und Futter der Bewegung des Bunds folgen.</summary>
    public static readonly float EngerAuslauf = Wert("B2BUNDAUSLAUF", 0.08f);

    /// <summary>Groesste Bewegung nach innen beim letzten <see cref="Engerstellen"/> (m), fuer die Bau-Meldung.</summary>
    public static float EngerMax;

    private static bool IstFutter(string name) => name.EndsWith("_Futter", StringComparison.Ordinal);

    private static bool IstRadler(string name) => name.EndsWith("_Radler", StringComparison.Ordinal);

    /// <summary>Bund auf das Oberteil ziehen (siehe <see cref="Enger"/>). Rueckgabe: groesste Bewegung nach innen (m).</summary>
    public static float Engerstellen(IList<MeshInstance3D> outfit)
    {
        var abOben = AbstandObenFuer(outfit);
        var rocke = outfit.Where(x => (FigurRock.IstRock(x.Name.ToString()) || IstFutter(x.Name.ToString())) && x.Mesh is ArrayMesh).ToList();
        var alle = new List<Vector3>();
        foreach (var x in rocke.Where(x => FigurRock.IstRock(x.Name.ToString())))
        {
            for (var i = 0; i < x.Mesh.GetSurfaceCount(); i++)
            {
                if (IstGuertel(x.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "")) { alle.AddRange(x.Mesh.SurfaceGetArrays(i)[(int)Mesh.ArrayType.Vertex].AsVector3Array()); }
            }
        }
        if (alle.Count == 0) { return 0f; }
        var cx = alle.Average(v => v.X);
        var cz = alle.Average(v => v.Z);
        const int N = Abschnitte;
        int Ab(Vector3 v) => ((((int)MathF.Floor((MathF.Atan2(v.X - cx, v.Z - cz) + MathF.PI) / Mathf.Tau * N)) % N) + N) % N;
        float R(Vector3 v) => new Vector2(v.X - cx, v.Z - cz).Length();
        var y0 = Enumerable.Repeat(float.MaxValue, N).ToArray();
        var y1 = Enumerable.Repeat(float.MinValue, N).ToArray();
        foreach (var v in alle) { var b = Ab(v); y0[b] = MathF.Min(y0[b], v.Y); y1[b] = MathF.Max(y1[b], v.Y); }
        var ru = Enumerable.Repeat(float.MaxValue, N).ToArray();
        var ro = Enumerable.Repeat(float.MaxValue, N).ToArray();
        foreach (var v in alle)
        {
            var b = Ab(v);
            if (v.Y > (y0[b] + y1[b]) * 0.5f) { ro[b] = MathF.Min(ro[b], R(v)); } else { ru[b] = MathF.Min(ru[b], R(v)); }
        }
        LueckenFuellen(y0, float.MaxValue);
        LueckenFuellen(y1, float.MinValue);
        LueckenFuellen(ro, float.MaxValue);
        LueckenFuellen(ru, float.MaxValue);
        for (var b = 0; b < N; b++) { if (ru[b] == float.MaxValue) { ru[b] = ro[b]; } }
        // Innen-Schichten (Oberteil, Radler): groesster Abstand je Abschnitt und Hoehen-Stufe (1 cm), dazu Oberteil unten/oben im Guertel
        var hMin = y0.Min() - EngerAuslauf - 0.01f;
        const float Stufe = 0.01f;
        var stufen = (int)MathF.Ceiling((y1.Max() + 0.01f - hMin) / Stufe) + 1;
        var innen = new float[N, stufen];
        for (var b = 0; b < N; b++) { for (var k = 0; k < stufen; k++) { innen[b, k] = float.MinValue; } }
        var obU = Enumerable.Repeat(float.MinValue, N).ToArray();
        var obO = Enumerable.Repeat(float.MinValue, N).ToArray();
        foreach (var x in outfit.Where(x => (IstOberteil(x.Name.ToString()) || IstRadler(x.Name.ToString())) && x.Mesh is not null))
        {
            var ob = IstOberteil(x.Name.ToString());
            for (var i = 0; i < x.Mesh.GetSurfaceCount(); i++)
            {
                // Rock 5: Punkte auf den Dreiecken (nicht nur Ecken): die Dreiecke sind bis 3,8 cm gross, viele Abschnitte (5 Grad, gut
                // 1 cm) hatten keine Ecke, dort fehlte die Grenze und der Guertel ging bis 2,8 cm in die Bluse (Stand 3, weisse Flecken)
                var sa = x.Mesh.SurfaceGetArrays(i);
                var sv = sa[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var si = sa[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? Enumerable.Range(0, sv.Length).ToArray() : (int[])sa[(int)Mesh.ArrayType.Index];
                var punkte = new List<Vector3>();
                const int S = 8;
                for (var t = 0; t + 2 < si.Length; t += 3)
                {
                    var (pa, pb, pc) = (sv[si[t]], sv[si[t + 1]], sv[si[t + 2]]);
                    if (MathF.Max(pa.Y, MathF.Max(pb.Y, pc.Y)) < hMin || MathF.Min(pa.Y, MathF.Min(pb.Y, pc.Y)) > y1.Max() + 0.02f) { continue; }
                    for (var u = 0; u <= S; u++) { for (var w = 0; u + w <= S; w++) { punkte.Add(pa + ((pb - pa) * (u / (float)S)) + ((pc - pa) * (w / (float)S))); } }
                }
                foreach (var v in punkte)
                {
                    var b = Ab(v);
                    var r = R(v);
                    var k = (int)MathF.Floor((v.Y - hMin) / Stufe);
                    if (k >= 0 && k < stufen) { innen[b, k] = MathF.Max(innen[b, k], r); }
                    // oben bis eine Rampe ueber den Guertel: dort ist die Bluse/das Kleid oft weiter als im Guertel, sonst steht sie ueber
                    // der Oberkante vor (Stand 4 Kleid: rote Zacken auf dem Guertel)
                    if (!ob || v.Y < y0[b] - 0.005f || v.Y > y1[b] + Rampe) { continue; }
                    if (v.Y <= (y0[b] + y1[b]) * 0.5f) { obU[b] = MathF.Max(obU[b], r); } else { obO[b] = MathF.Max(obO[b], r); }
                }
            }
        }
        LueckenFuellen(obU, float.MinValue);
        LueckenFuellen(obO, float.MinValue);
        if (obU.All(x => x == float.MinValue) && obO.All(x => x == float.MinValue)) { return 0f; }
        for (var b = 0; b < N; b++)
        {
            if (obU[b] == float.MinValue) { obU[b] = obO[b]; }
            if (obO[b] == float.MinValue) { obO[b] = obU[b]; }
        }
        // Verschiebung je Abschnitt (negativ = nach innen), ueber 5 Abschnitte geglaettet; nach aussen hoechstens 1 cm
        var su0 = new float[N];
        var so0 = new float[N];
        for (var b = 0; b < N; b++)
        {
            su0[b] = Math.Clamp(obU[b] + Abstand - ru[b], -0.06f, 0.01f);
            so0[b] = Math.Clamp(obO[b] + abOben - ro[b], -0.06f, 0.01f);
        }
        // geglaettet nur nach der vorsichtigen Seite: je Abschnitt die kleinste Bewegung nach innen der 5 Nachbarn (Mittelwert zog den
        // Guertel in Abschnitten mit wenig Platz zu weit hinein)
        var su = Enumerable.Range(0, N).Select(b => Enumerable.Range(-2, 5).Max(o => su0[(b + o + N) % N])).ToArray();
        var so = Enumerable.Range(0, N).Select(b => Enumerable.Range(-2, 5).Max(o => so0[(b + o + N) % N])).ToArray();
        if (Konvex)
        {
            // Rock 7: der Guertel spannt ueber Mulden des Oberteils (Hohlkreuz hinten), statt hineinzulaufen (siehe Konvex)
            var zu = Enumerable.Range(0, N).Select(b => ru[b] + su[b]).ToArray();
            var zo = Enumerable.Range(0, N).Select(b => ro[b] + so[b]).ToArray();
            KonvexStellen(zu);
            KonvexStellen(zo);
            for (var b = 0; b < N; b++) { su[b] = zu[b] - ru[b]; so[b] = zo[b] - ro[b]; }
        }
        float Innen(int b, float y)
        {
            var k = (int)MathF.Floor((y - hMin) / Stufe);
            var m = float.MinValue;
            for (var q = k - 1; q <= k + 1; q++) { if (q >= 0 && q < stufen) { m = MathF.Max(m, innen[b, q]); } }
            return m;
        }
        var max = 0f;
        foreach (var x in rocke)
        {
            var q = (ArrayMesh)x.Mesh;
            var am = new ArrayMesh();
            for (var i = 0; i < q.GetSurfaceCount(); i++)
            {
                var arr = q.SurfaceGetArrays(i);
                var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                for (var j = 0; j < v.Length; j++)
                {
                    var b = Ab(v[j]);
                    if (v[j].Y < y0[b] - EngerAuslauf || v[j].Y > y1[b] + 0.005f) { continue; }
                    float sh;
                    if (v[j].Y >= y0[b]) { sh = Mathf.Lerp(su[b], so[b], Math.Clamp((v[j].Y - y0[b]) / MathF.Max(1e-4f, y1[b] - y0[b]), 0f, 1f)); }
                    else { sh = su[b] * Mathf.SmoothStep(0f, 1f, 1f - ((y0[b] - v[j].Y) / EngerAuslauf)); }
                    var r = R(v[j]);
                    if (r < 1e-4f || MathF.Abs(sh) < 1e-5f) { continue; }
                    var rn = r + sh;
                    var abH = AbstandBei((v[j].Y - y0[b]) / MathF.Max(1e-4f, y1[b] - y0[b]), abOben);
                    if (sh < 0f && Innen(b, v[j].Y) is var inn && inn > float.MinValue) { rn = MathF.Max(rn, MathF.Min(r, inn + abH)); }
                    max = MathF.Max(max, r - rn);
                    v[j] = new Vector3(cx + ((v[j].X - cx) / r * rn), v[j].Y, cz + ((v[j].Z - cz) / r * rn));
                }
                arr[(int)Mesh.ArrayType.Vertex] = v;
                var st = ((int[])arr[(int)Mesh.ArrayType.Bones]).Length / v.Length;
                am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, FigurNetz.Format(q, i, st));
                am.SurfaceSetMaterial(i, q.SurfaceGetMaterial(i));
                am.SurfaceSetName(i, q.SurfaceGetName(i));
            }
            am.ResourceName = q.ResourceName;
            x.Mesh = am;
        }
        return max;
    }

    /// <summary>Rock 7 Schritt 3 (Nico 18.12.2026 12:37 und 13:23 MEZ: "Knubbel hinten am Po", "geht gerade nach oben wie ein Trichter,
    /// nicht ran an den Koerper"; auch gestern): unter dem Guertel stand der Rock als Wulst ab, darunter lief er wieder ein und erst
    /// ueber dem Po wieder hinaus. Jetzt laeuft der Rock in jedem Winkel-Abschnitt von der Unterkante des Guertels bis zur weitesten
    /// Stelle darunter (Huefte/Po, hoechstens <see cref="GlattLaenge"/>) gerade: was ueber diese Linie hinaussteht, wandert nach innen
    /// (Rock und Futter, nie naeher als <see cref="Abstand"/> an Radler oder Oberteil). Nur nach innen. B2BUNDGLATT=aus fuer Vergleiche.</summary>
    public static readonly bool Glatt = System.Environment.GetEnvironmentVariable("B2BUNDGLATT") != "aus";

    /// <summary>Strecke (m) unter dem Guertel, in der die weiteste Stelle gesucht wird.</summary>
    public static readonly float GlattLaenge = Wert("B2BUNDGLATTL", 0.18f);

    /// <summary>Strecke (m) unter der Unterkante des Guertels, in der ein Wulst nach innen gezogen wird; darunter (Huefte, Po) bleibt alles.</summary>
    public static readonly float GlattAb = Wert("B2BUNDGLATTAB", 0.05f);

    /// <summary>Groesste Bewegung nach innen beim letzten <see cref="Glattstellen"/> (m).</summary>
    public static float GlattMax;

    /// <summary>Rock unter dem Guertel gerade ziehen (siehe <see cref="Glatt"/>). Rueckgabe: groesste Bewegung nach innen (m).</summary>
    public static float Glattstellen(IList<MeshInstance3D> outfit)
    {
        var rocke = outfit.Where(x => (FigurRock.IstRock(x.Name.ToString()) || IstFutter(x.Name.ToString())) && x.Mesh is ArrayMesh).ToList();
        var guertel = new List<Vector3>();
        foreach (var x in rocke.Where(x => FigurRock.IstRock(x.Name.ToString())))
        {
            for (var i = 0; i < x.Mesh.GetSurfaceCount(); i++)
            {
                if (IstGuertel(x.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "")) { guertel.AddRange(x.Mesh.SurfaceGetArrays(i)[(int)Mesh.ArrayType.Vertex].AsVector3Array()); }
            }
        }
        if (guertel.Count == 0) { return 0f; }
        var cx = guertel.Average(v => v.X);
        var cz = guertel.Average(v => v.Z);
        const int N = Abschnitte;
        const float Stufe = 0.01f;
        var K = (int)MathF.Ceiling(GlattLaenge / Stufe);
        int Ab(Vector3 v) => ((((int)MathF.Floor((MathF.Atan2(v.X - cx, v.Z - cz) + MathF.PI) / Mathf.Tau * N)) % N) + N) % N;
        float R(Vector3 v) => new Vector2(v.X - cx, v.Z - cz).Length();
        var y0 = Enumerable.Repeat(float.MaxValue, N).ToArray();
        foreach (var v in guertel) { var b = Ab(v); y0[b] = MathF.Min(y0[b], v.Y); }
        LueckenFuellen(y0, float.MaxValue);
        int Stufe0(int b, float y) => (int)MathF.Floor((y0[b] - y) / Stufe);
        // Umriss des Rocks (ohne Guertel) und innerste erlaubte Lage (Radler, Oberteil) je Abschnitt und Stufe
        var umriss = new float[N, K + 1];
        var innen = new float[N, K + 1];
        for (var b = 0; b < N; b++) { for (var k = 0; k <= K; k++) { umriss[b, k] = float.MinValue; innen[b, k] = float.MinValue; } }
        foreach (var x in rocke.Where(x => FigurRock.IstRock(x.Name.ToString())))
        {
            for (var i = 0; i < x.Mesh.GetSurfaceCount(); i++)
            {
                if (IstGuertel(x.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "")) { continue; }
                foreach (var v in x.Mesh.SurfaceGetArrays(i)[(int)Mesh.ArrayType.Vertex].AsVector3Array())
                {
                    var b = Ab(v);
                    var k = Stufe0(b, v.Y);
                    if (k >= 0 && k <= K) { umriss[b, k] = MathF.Max(umriss[b, k], R(v)); }
                }
            }
        }
        foreach (var x in outfit.Where(x => (IstOberteil(x.Name.ToString()) || IstRadler(x.Name.ToString())) && x.Mesh is not null))
        {
            for (var i = 0; i < x.Mesh.GetSurfaceCount(); i++)
            {
                foreach (var v in x.Mesh.SurfaceGetArrays(i)[(int)Mesh.ArrayType.Vertex].AsVector3Array())
                {
                    var b = Ab(v);
                    var k = Stufe0(b, v.Y);
                    for (var q = k - 1; q <= k + 1; q++) { if (q >= 0 && q <= K) { innen[b, q] = MathF.Max(innen[b, q], R(v)); } }
                }
            }
        }
        // Umriss vorsichtig ueber die Nachbar-Abschnitte (groesster Abstand der 5 Nachbarn; leere Abschnitte zaehlen nicht, das
        // Netz ist duenn). In den ersten GlattAb unter der Unterkante des Guertels (Stufe k0) darf der Rock nicht ueber die steilste
        // gerade Linie von k0 zu einer tieferen Stufe (ab k0 + GlattAb) hinausstehen (obere Huelle); die Linie gilt je Ecke an ihrer
        // genauen Hoehe.
        var ab = Math.Max(1, (int)MathF.Round(GlattAb / Stufe));
        var um5 = new float[N, K + 1];
        for (var b = 0; b < N; b++) { for (var k = 0; k <= K; k++) { um5[b, k] = Enumerable.Range(-2, 5).Max(o => umriss[(b + o + N) % N, k]); } }
        var k0s = new int[N];
        for (var b = 0; b < N; b++) { k0s[b] = Enumerable.Range(0, K + 1).FirstOrDefault(k => um5[b, k] > float.MinValue, -1); }
        float Soll(int b, float t)
        {
            var k0 = k0s[b];
            if (k0 < 0 || t <= k0 || t >= k0 + ab) { return float.MaxValue; }
            var soll = float.MinValue;
            for (var j = k0 + ab; j <= K; j++)
            {
                if (um5[b, j] == float.MinValue) { continue; }
                soll = MathF.Max(soll, Mathf.Lerp(um5[b, k0], um5[b, j], (t - k0) / (j - k0)));
            }
            return soll > float.MinValue ? soll : float.MaxValue;
        }
        if (System.Environment.GetEnvironmentVariable("B2GLATTDIAG") == "1")
        {
            foreach (var b in new[] { 70, 71, 0, 1, 2, 36, 54 })
            {
                GD.Print($"GLATTDIAG b {b} k0 {k0s[b]} um5 {string.Join(" ", Enumerable.Range(0, K + 1).Select(k => um5[b, k] == float.MinValue ? "-" : (um5[b, k] * 100).ToString("F1")))}");
                GD.Print($"GLATTDIAG b {b} soll {string.Join(" ", Enumerable.Range(0, 2 * ab + 2).Select(h => Soll(b, (k0s[b] + (h * 0.5f))) is var q && q < 1e9f ? (q * 100).ToString("F1") : "-"))}");
            }
        }
        var max = 0f;
        foreach (var x in rocke)
        {
            var q = (ArrayMesh)x.Mesh;
            var am = new ArrayMesh();
            for (var i = 0; i < q.GetSurfaceCount(); i++)
            {
                var arr = q.SurfaceGetArrays(i);
                var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                if (!IstGuertel(q.SurfaceGetMaterial(i)?.ResourceName ?? ""))
                {
                    for (var j = 0; j < v.Length; j++)
                    {
                        var b = Ab(v[j]);
                        var t = (y0[b] - v[j].Y) / Stufe;
                        var k = (int)MathF.Floor(t);
                        if (k < 0 || k >= K) { continue; }
                        var r = R(v[j]);
                        var s = Soll(b, t) - r;
                        if (s > -1e-5f) { continue; }
                        var grenze = MathF.Max(innen[b, k], innen[b, k + 1]) + Abstand;
                        var rn = MathF.Max(r + s, MathF.Min(r, grenze));
                        if (rn >= r || r < 1e-4f) { continue; }
                        max = MathF.Max(max, r - rn);
                        v[j] = new Vector3(cx + ((v[j].X - cx) / r * rn), v[j].Y, cz + ((v[j].Z - cz) / r * rn));
                    }
                }
                arr[(int)Mesh.ArrayType.Vertex] = v;
                var st = ((int[])arr[(int)Mesh.ArrayType.Bones]).Length / v.Length;
                am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, FigurNetz.Format(q, i, st));
                am.SurfaceSetMaterial(i, q.SurfaceGetMaterial(i));
                am.SurfaceSetName(i, q.SurfaceGetName(i));
            }
            am.ResourceName = q.ResourceName;
            x.Mesh = am;
        }
        return max;
    }

    /// <summary>Rock 7 (Nico 18.12.2026 10:57 MEZ, Kleid Rennen 0:37 und Bluse+Rock Joggen 0:25 "Kuhle hinten im Ruecken", auch v7):
    /// beim Engerstellen lief der Guertel hinten in das Hohlkreuz des Oberteils hinein; von schraeg oben sah man ihn dort als S-Kurve
    /// (Knick). Gewichte waren nicht die Ursache (Probe Guertel nur am Becken: gleiches Bild). Jetzt wird der Umriss des Guertels
    /// (Soll-Abstand je Winkel-Abschnitt, oben und unten) nach aussen konvex gemacht: er spannt gerade ueber die Mulde, bleibt sonst
    /// eng an der Taille. Nur nach aussen. B2BUNDKONVEX=aus fuer Vergleiche.</summary>
    public static readonly bool Konvex = System.Environment.GetEnvironmentVariable("B2BUNDKONVEX") != "aus";

    /// <summary>Abstaende je Winkel-Abschnitt (Mitte des Abschnitts) nach aussen konvex machen: liegt ein Punkt innerhalb der Strecke
    /// zwischen seinen Nachbarn, wandert er auf sie; wiederholt bis nichts mehr wandert.</summary>
    private static void KonvexStellen(float[] r)
    {
        var n = r.Length;
        Vector2 P(int b, float rr) { var w = ((b + 0.5f) / n * Mathf.Tau) - MathF.PI; return new Vector2(MathF.Sin(w), MathF.Cos(w)) * rr; }
        for (var runde = 0; runde < 4 * n; runde++)
        {
            var geaendert = false;
            for (var b = 0; b < n; b++)
            {
                var a = P((b + n - 1) % n, r[(b + n - 1) % n]);
                var c = P((b + 1) % n, r[(b + 1) % n]);
                var d = P(b, 1f);
                // Strahl t*d trifft Strecke a + u*(c - a)
                var e = c - a;
                var nenner = (d.X * e.Y) - (d.Y * e.X);
                if (MathF.Abs(nenner) < 1e-9f) { continue; }
                var t = ((a.X * e.Y) - (a.Y * e.X)) / nenner;
                if (t > r[b] + 1e-5f) { r[b] = t; geaendert = true; }
            }
            if (!geaendert) { break; }
        }
    }

    /// <summary>Rock 7 (Nico 18.12.2026, Kleid Rennen 0:37 und Joggen 0:25: Guertel knickt hinten, auch in v7): die Guertel-Ecken hingen
    /// zu 2-3 % an den Oberschenkeln (Ausgangsmodell). Beim Rennen schwingt das Bein weit nach hinten, 20 cm ueber dem Hueftgelenk
    /// zieht das den Guertel auf der Seite des hinteren Beins nach unten: Knick. Jetzt haengt der Guertel nur an Becken und
    /// Wirbelsaeule (Anteile der Beine entfernt, Rest auf 1 gerechnet). Probe ohne sichtbare Wirkung, darum nur mit B2BUNDSTEIF=an.</summary>
    public static readonly bool Steif = System.Environment.GetEnvironmentVariable("B2BUNDSTEIF") == "an";

    /// <summary>Probe Rock 7: B2BUNDBECKEN=an haengt den Guertel ganz an das Becken (ohne Wirbelsaeule).</summary>
    public static readonly bool NurBecken = System.Environment.GetEnvironmentVariable("B2BUNDBECKEN") == "an";

    private static bool IstBein(string kn) => kn.StartsWith("thigh", StringComparison.Ordinal) || kn.StartsWith("calf", StringComparison.Ordinal)
        || kn.StartsWith("foot", StringComparison.Ordinal) || kn.StartsWith("ball", StringComparison.Ordinal);

    /// <summary>Beine aus den Gewichten des Guertels nehmen (siehe <see cref="Steif"/>).</summary>
    public static void Steifstellen(Skeleton3D sk, IList<MeshInstance3D> outfit)
    {
        foreach (var x in outfit.Where(x => FigurRock.IstRock(x.Name.ToString()) && x.Mesh is ArrayMesh))
        {
            var q = (ArrayMesh)x.Mesh;
            var bein = Enumerable.Range(0, x.Skin.GetBindCount()).Select(bi => IstBein(FigurNetz.KnochenName(sk, x.Skin, bi))).ToArray();
            var becken = Enumerable.Range(0, x.Skin.GetBindCount()).FirstOrDefault(bi => FigurNetz.KnochenName(sk, x.Skin, bi) == "pelvis", -1);
            var am = new ArrayMesh();
            for (var i = 0; i < q.GetSurfaceCount(); i++)
            {
                var arr = q.SurfaceGetArrays(i);
                var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var bo = (int[])((int[])arr[(int)Mesh.ArrayType.Bones]).Clone();
                var st = bo.Length / v.Length;
                if (IstGuertel(q.SurfaceGetMaterial(i)?.ResourceName ?? ""))
                {
                    var we = (float[])((float[])arr[(int)Mesh.ArrayType.Weights]).Clone();
                    for (var j = 0; j < v.Length; j++)
                    {
                        var rest = 0f;
                        for (var k = 0; k < st; k++)
                        {
                            if (bo[(j * st) + k] < bein.Length && bein[bo[(j * st) + k]]) { we[(j * st) + k] = 0f; } else { rest += we[(j * st) + k]; }
                        }
                        if (NurBecken && becken >= 0)
                        {
                            for (var k = 0; k < st; k++) { bo[(j * st) + k] = k == 0 ? becken : bo[(j * st) + k]; we[(j * st) + k] = k == 0 ? 1f : 0f; }
                            continue;
                        }
                        if (rest <= 1e-6f) { continue; }
                        for (var k = 0; k < st; k++) { we[(j * st) + k] /= rest; }
                    }
                    arr[(int)Mesh.ArrayType.Weights] = we;
                    arr[(int)Mesh.ArrayType.Bones] = bo;
                }
                am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, FigurNetz.Format(q, i, st));
                am.SurfaceSetMaterial(i, q.SurfaceGetMaterial(i));
                am.SurfaceSetName(i, q.SurfaceGetName(i));
            }
            am.ResourceName = q.ResourceName;
            x.Mesh = am;
        }
    }

    /// <summary>Bund senkrecht stellen (siehe <see cref="Gerade"/>). Rueckgabe: groesste Verschiebung (m).</summary>
    public static float Geradestellen(IList<MeshInstance3D> outfit)
    {
        var max = 0f;
        foreach (var x in outfit.Where(x => FigurRock.IstRock(x.Name.ToString()) && x.Mesh is ArrayMesh))
        {
            var q = (ArrayMesh)x.Mesh;
            var bund = Enumerable.Range(0, q.GetSurfaceCount()).Where(i => IstGuertel(q.SurfaceGetMaterial(i)?.ResourceName ?? "")).ToArray();
            if (bund.Length == 0) { continue; }
            var alle = bund.SelectMany(i => q.SurfaceGetArrays(i)[(int)Mesh.ArrayType.Vertex].AsVector3Array()).ToArray();
            var cx = alle.Average(v => v.X);
            var cz = alle.Average(v => v.Z);
            const int N = Abschnitte;
            int Ab(Vector3 v) => ((((int)MathF.Floor((MathF.Atan2(v.X - cx, v.Z - cz) + MathF.PI) / Mathf.Tau * N)) % N) + N) % N;
            var y0 = Enumerable.Repeat(float.MaxValue, N).ToArray();
            var y1 = Enumerable.Repeat(float.MinValue, N).ToArray();
            foreach (var v in alle) { var b = Ab(v); y0[b] = MathF.Min(y0[b], v.Y); y1[b] = MathF.Max(y1[b], v.Y); }
            var ru = Enumerable.Repeat(float.MaxValue, N).ToArray();
            var ro = Enumerable.Repeat(float.MaxValue, N).ToArray();
            foreach (var v in alle)
            {
                var b = Ab(v);
                var r = new Vector2(v.X - cx, v.Z - cz).Length();
                if (v.Y > (y0[b] + y1[b]) * 0.5f) { ro[b] = MathF.Min(ro[b], r); } else { ru[b] = MathF.Min(ru[b], r); }
            }
            var kipp = new float[N];
            for (var b = 0; b < N; b++) { kipp[b] = ru[b] < float.MaxValue && ro[b] < float.MaxValue ? MathF.Max(0f, ru[b] - ro[b]) : 0f; }
            var glatt = new float[N];
            for (var b = 0; b < N; b++) { glatt[b] = Enumerable.Range(-2, 5).Average(o => kipp[(b + o + N) % N]); }
            var am = new ArrayMesh();
            for (var i = 0; i < q.GetSurfaceCount(); i++)
            {
                var arr = q.SurfaceGetArrays(i);
                if (bund.Contains(i))
                {
                    var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    for (var j = 0; j < v.Length; j++)
                    {
                        var b = Ab(v[j]);
                        var h = Math.Clamp((v[j].Y - y0[b]) / MathF.Max(1e-4f, y1[b] - y0[b]), 0f, 1f);
                        var d = new Vector2(v[j].X - cx, v[j].Z - cz);
                        var r = d.Length();
                        if (r < 1e-4f || glatt[b] <= 0f) { continue; }
                        var rn = r + (glatt[b] * h);
                        max = MathF.Max(max, rn - r);
                        v[j] = new Vector3(cx + (d.X / r * rn), v[j].Y, cz + (d.Y / r * rn));
                    }
                    arr[(int)Mesh.ArrayType.Vertex] = v;
                }
                var st = ((int[])arr[(int)Mesh.ArrayType.Bones]).Length / arr[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
                am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, FigurNetz.Format(q, i, st));
                am.SurfaceSetMaterial(i, q.SurfaceGetMaterial(i));
                am.SurfaceSetName(i, q.SurfaceGetName(i));
            }
            am.ResourceName = q.ResourceName;
            x.Mesh = am;
        }
        return max;
    }

    /// <summary>Rock 5: Dreiecke des Oberteils, die ueber die Oberkante des Guertels reichen, werden dort geschnitten (neue Ecken auf der
    /// Oberkante, Schnitt je Kante, darum ohne Risse). Grund: die Dreiecke von Bluse und Kleid sind bis 3,2 cm hoch, der Guertel nur
    /// 2,4-3,5 cm; fast jedes Dreieck im Bund ragte ueber die Oberkante und war darum nur halb gefuellt und halb mit dem Guertel
    /// verbunden (Bluse: 26 von 154 Dreiecken im Bund ganz darunter). In Bewegung stachen diese Dreiecke durch den Bund (Bluse blitzt
    /// weiss, Kleid feine rote Striche). Nach dem Schnitt liegt alles unter der Oberkante ganz am Guertel, laeuft ganz mit ihm und
    /// traegt seinen Stoff. Einige hundert Dreiecke mehr. B2BUNDSCHNITT=aus nur fuer Vergleiche.</summary>
    public static readonly bool Schnitt = System.Environment.GetEnvironmentVariable("B2BUNDSCHNITT") != "aus";

    /// <summary>Neue Dreiecke durch <see cref="Schnitt"/> beim letzten <see cref="Fuellen"/>, fuer die Bau-Meldung.</summary>
    public static int SchnittDreiecke;

    /// <summary>Schneidet die Dreiecke einer Flaeche auf der Hoehe <paramref name="hoehe"/> (je Lage), nur Kanten, deren beide Ecken
    /// <paramref name="nahe"/> sind. Jede Kante wird genau einmal geschnitten (alle Dreiecke an ihr teilen die neue Ecke). Alle Daten der
    /// Ecke werden zwischen den beiden Enden geteilt (Gewichte: die staerksten Knochen beider Enden). Rueckgabe: neue Dreiecke.</summary>
    private static int Schneiden(Godot.Collections.Array arr, int st, Func<Vector3, float> hoehe, Func<Vector3, bool> nahe)
    {
        if (arr[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil) { return 0; }
        for (var c = (int)Mesh.ArrayType.Custom0; c <= (int)Mesh.ArrayType.Custom3; c++) { if (arr[c].VariantType != Variant.Type.Nil) { return 0; } }
        var ix = (int[])arr[(int)Mesh.ArrayType.Index];
        var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var nv0 = v.Length;
        var neu = new List<(int A, int B, float T)>();
        var kante = new Dictionary<(int, int), int>();
        int Punkt(int a, int b)
        {
            var key = a < b ? (a, b) : (b, a);
            if (kante.TryGetValue(key, out var k)) { return k; }
            var pa = v[key.Item1];
            var pb = v[key.Item2];
            float F(float t) { var q = pa.Lerp(pb, t); return q.Y - hoehe(q); }
            k = -1;
            var fa = F(0f);
            if (nahe(pa) && nahe(pb) && (fa < 0f) != (F(1f) < 0f))
            {
                // Schnittpunkt mit der (stetigen) Oberkante: Halbieren
                float lo = 0f, hi = 1f;
                for (var it = 0; it < 24; it++) { var m = (lo + hi) * 0.5f; if ((F(m) < 0f) == (fa < 0f)) { lo = m; } else { hi = m; } }
                k = nv0 + neu.Count;
                neu.Add((key.Item1, key.Item2, Math.Clamp((lo + hi) * 0.5f, 0.02f, 0.98f)));
            }
            kante[key] = k;
            return k;
        }
        var aus = new List<int>(ix.Length + 64);
        var dazu = 0;
        for (var t = 0; t + 2 < ix.Length; t += 3)
        {
            int[] e = [ix[t], ix[t + 1], ix[t + 2]];
            int[] p = [Punkt(e[0], e[1]), Punkt(e[1], e[2]), Punkt(e[2], e[0])];
            var n = p.Count(x => x >= 0);
            if (n == 0) { aus.AddRange(e); continue; }
            if (n == 3)
            {
                aus.AddRange([e[0], p[0], p[2], p[0], e[1], p[1], p[2], p[1], e[2], p[0], p[1], p[2]]);
                dazu += 3;
                continue;
            }
            // drehen: bei einem Schnitt liegt er auf Kante 0-1, bei zweien auf 0-1 und 2-0 (Ecke 0 gemeinsam)
            var r = n == 1 ? Array.FindIndex(p, x => x >= 0) : Array.FindIndex(p, x => x < 0) switch { 1 => 0, 2 => 1, _ => 2 };
            int E(int i) => e[(i + r) % 3];
            int P(int i) => p[(i + r) % 3];
            if (n == 1) { aus.AddRange([E(0), P(0), E(2), P(0), E(1), E(2)]); dazu += 1; }
            else { aus.AddRange([E(0), P(0), P(2), P(0), E(1), E(2), P(0), E(2), P(2)]); dazu += 2; }
        }
        if (neu.Count == 0) { return 0; }
        Vector3 L3(Vector3[] a, (int A, int B, float T) q) => a[q.A].Lerp(a[q.B], q.T);
        arr[(int)Mesh.ArrayType.Vertex] = v.Concat(neu.Select(q => L3(v, q))).ToArray();
        if (arr[(int)Mesh.ArrayType.Normal].VariantType != Variant.Type.Nil)
        {
            var no = arr[(int)Mesh.ArrayType.Normal].AsVector3Array();
            arr[(int)Mesh.ArrayType.Normal] = no.Concat(neu.Select(q => L3(no, q).Normalized())).ToArray();
        }
        if (arr[(int)Mesh.ArrayType.Tangent].VariantType != Variant.Type.Nil)
        {
            var ta = arr[(int)Mesh.ArrayType.Tangent].AsFloat32Array().ToList();
            foreach (var q in neu)
            {
                var a = new Vector3(ta[q.A * 4], ta[(q.A * 4) + 1], ta[(q.A * 4) + 2]);
                var b = new Vector3(ta[q.B * 4], ta[(q.B * 4) + 1], ta[(q.B * 4) + 2]);
                var m = a.Lerp(b, q.T).Normalized();
                ta.AddRange([m.X, m.Y, m.Z, ta[(q.A * 4) + 3]]);
            }
            arr[(int)Mesh.ArrayType.Tangent] = ta.ToArray();
        }
        if (arr[(int)Mesh.ArrayType.Color].VariantType != Variant.Type.Nil)
        {
            var co = arr[(int)Mesh.ArrayType.Color].AsColorArray();
            arr[(int)Mesh.ArrayType.Color] = co.Concat(neu.Select(q => co[q.A].Lerp(co[q.B], q.T))).ToArray();
        }
        foreach (var u in new[] { (int)Mesh.ArrayType.TexUV, (int)Mesh.ArrayType.TexUV2 })
        {
            if (arr[u].VariantType == Variant.Type.Nil) { continue; }
            var uv = arr[u].AsVector2Array();
            arr[u] = uv.Concat(neu.Select(q => uv[q.A].Lerp(uv[q.B], q.T))).ToArray();
        }
        var bo = ((int[])arr[(int)Mesh.ArrayType.Bones]).ToList();
        var we = ((float[])arr[(int)Mesh.ArrayType.Weights]).ToList();
        foreach (var q in neu)
        {
            var d = new Dictionary<int, float>();
            for (var k = 0; k < st; k++)
            {
                d[bo[(q.A * st) + k]] = d.GetValueOrDefault(bo[(q.A * st) + k]) + (we[(q.A * st) + k] * (1f - q.T));
                d[bo[(q.B * st) + k]] = d.GetValueOrDefault(bo[(q.B * st) + k]) + (we[(q.B * st) + k] * q.T);
            }
            var beste = d.Where(x => x.Value > 1e-5f).OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(st).ToArray();
            var summe = beste.Sum(x => x.Value);
            for (var k = 0; k < st; k++)
            {
                bo.Add(k < beste.Length ? beste[k].Key : 0);
                we.Add(k < beste.Length ? beste[k].Value / summe : 0f);
            }
        }
        arr[(int)Mesh.ArrayType.Bones] = bo.ToArray();
        arr[(int)Mesh.ArrayType.Weights] = we.ToArray();
        arr[(int)Mesh.ArrayType.Index] = aus.ToArray();
        return dazu;
    }

    /// <summary>Leere Abschnitte (Wert <paramref name="leer"/>) bekommen den Wert zwischen dem naechsten vollen Abschnitt links und rechts
    /// (im Kreis, linear nach Abstand). Ganz leer: bleibt.</summary>
    private static void LueckenFuellen(float[] a, float leer)
    {
        var n = a.Length;
        var voll = Enumerable.Range(0, n).Where(i => a[i] != leer).ToArray();
        if (voll.Length == 0 || voll.Length == n) { return; }
        var alt = (float[])a.Clone();
        for (var i = 0; i < n; i++)
        {
            if (alt[i] != leer) { continue; }
            var l = 1;
            while (alt[(i - l + n) % n] == leer) { l++; }
            var r = 1;
            while (alt[(i + r) % n] == leer) { r++; }
            a[i] = Mathf.Lerp(alt[(i - l + n) % n], alt[(i + r) % n], l / (float)(l + r));
        }
    }

    public static readonly bool GewichtVoll = System.Environment.GetEnvironmentVariable("B2BUNDGEWVOLL") == "1";

    private static float Wert(string n, float v) =>
        float.TryParse(System.Environment.GetEnvironmentVariable(n), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var w) ? w : v;

    /// <summary>Hoehe (m) ueber der Guertel-Oberkante, auf der das Oberteil in seine eigene Form zurueckgeht.</summary>
    public static readonly float Rampe = Wert("B2BUNDRAMPE", 0.012f);

    /// <summary>Winkel-Abschnitte um die Mitte des Guertels.</summary>
    public const int Abschnitte = 72;

    /// <summary>Groesste Verschiebung des letzten <see cref="Geradestellen"/> (m), fuer die Bau-Meldung.</summary>
    public static float GeradeMax;

    public static bool IstGuertel(string material) =>
        material.Contains("guertel", StringComparison.OrdinalIgnoreCase) || material.Contains("bund", StringComparison.OrdinalIgnoreCase);

    public static bool IstOberteil(string name) => name.Contains("Oberteil", StringComparison.Ordinal) || name.Contains("Bluse_Rock_Bluse", StringComparison.Ordinal)
        || name.Contains("Knopfleiste", StringComparison.Ordinal);

    /// <summary>Fuellt den Spalt zwischen Guertel und Oberteil (siehe oben). Rueckgabe: (verschobene Ecken, Guertel-Ecken, groesste
    /// Verschiebung m).</summary>
    public static (int Ecken, int Guertel, float Max) Fuellen(Skeleton3D sk, IList<MeshInstance3D> outfit)
    {
        GeradeMax = 0f;
        EngerMax = 0f;
        var abOben = AbstandObenFuer(outfit);
        if (Enger) { EngerMax = Engerstellen(outfit); }
        if (Steif) { Steifstellen(sk, outfit); }
        if (Gerade) { GeradeMax = Geradestellen(outfit); }
        if (Glatt) { GlattMax = Glattstellen(outfit); }
        TailleMax = Taille ? Taillieren(outfit) : 0f;
        var guertel = new List<Vector3>();
        var gGewichte = new List<Dictionary<string, float>>();
        var rockBind = new Dictionary<string, Transform3D>();
        Material? bundStoff = null;
        foreach (var x in outfit.Where(x => FigurRock.IstRock(x.Name.ToString())))
        {
            for (var i = 0; i < x.Mesh.GetSurfaceCount(); i++)
            {
                if (!IstGuertel(x.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "")) { continue; }
                bundStoff ??= x.Mesh.SurfaceGetMaterial(i);
                var ar = x.Mesh.SurfaceGetArrays(i);
                var gv = ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var gb = (int[])ar[(int)Mesh.ArrayType.Bones];
                var gw = (float[])ar[(int)Mesh.ArrayType.Weights];
                var gst = gb.Length / gv.Length;
                for (var bi = 0; bi < x.Skin.GetBindCount(); bi++) { rockBind.TryAdd(FigurNetz.KnochenName(sk, x.Skin, bi), x.Skin.GetBindPose(bi)); }
                for (var j = 0; j < gv.Length; j++)
                {
                    var d = new Dictionary<string, float>();
                    for (var q = 0; q < gst; q++)
                    {
                        if (gw[(j * gst) + q] > 0f) { var n0 = FigurNetz.KnochenName(sk, x.Skin, gb[(j * gst) + q]); d[n0] = d.GetValueOrDefault(n0) + gw[(j * gst) + q]; }
                    }
                    guertel.Add(gv[j]);
                    gGewichte.Add(d);
                }
            }
        }
        SchnittDreiecke = 0;
        if (guertel.Count == 0) { return (0, 0, 0f); }
        var cx = guertel.Average(v => v.X);
        var cz = guertel.Average(v => v.Z);
        const int N = Abschnitte;
        int Abschnitt(Vector3 v) => ((((int)MathF.Floor((MathF.Atan2(v.X - cx, v.Z - cz) + MathF.PI) / Mathf.Tau * N)) % N) + N) % N;
        // je Abschnitt: Hoehe des Guertels und innerster Abstand oben und unten (der Guertel ist ein schraeges Band: oben enger)
        var y0 = Enumerable.Repeat(float.MaxValue, N).ToArray();
        var y1 = Enumerable.Repeat(float.MinValue, N).ToArray();
        foreach (var v in guertel) { var b = Abschnitt(v); y0[b] = MathF.Min(y0[b], v.Y); y1[b] = MathF.Max(y1[b], v.Y); }
        var rOben = Enumerable.Repeat(float.MaxValue, N).ToArray();
        var rUnten = Enumerable.Repeat(float.MaxValue, N).ToArray();
        foreach (var v in guertel)
        {
            var b = Abschnitt(v);
            var r = new Vector2(v.X - cx, v.Z - cz).Length();
            if (v.Y > (y0[b] + y1[b]) * 0.5f) { rOben[b] = MathF.Min(rOben[b], r); } else { rUnten[b] = MathF.Min(rUnten[b], r); }
        }
        // Rock 5: beim Kleid hat der Guertel nur ~48 Ecken im Umfang (7,5 Grad), 22 der 72 Abschnitte (5 Grad) hatten keine Ecke. Dort
        // wurde das Kleid-Oberteil weder gefuellt noch mit dem Guertel verbunden: in Bewegung feine rote Striche durch den Guertel.
        // Leere Abschnitte bekommen jetzt die Werte zwischen den naechsten vollen Nachbarn (linear).
        LueckenFuellen(y0, float.MaxValue);
        LueckenFuellen(y1, float.MinValue);
        LueckenFuellen(rOben, float.MaxValue);
        LueckenFuellen(rUnten, float.MaxValue);
        // Oberkante stetig im Winkel (zwischen den Mitten zweier Abschnitte linear): Schnitt und "gefuellt" nach derselben Linie
        float Oberkante(Vector3 p)
        {
            var w = ((MathF.Atan2(p.X - cx, p.Z - cz) + MathF.PI) / Mathf.Tau * N) - 0.5f;
            var i0 = (int)MathF.Floor(w);
            return Mathf.Lerp(y1[((i0 % N) + N) % N], y1[(((i0 + 1) % N) + N) % N], w - i0);
        }
        var n = 0;
        var max = 0f;
        foreach (var x in outfit.Where(x => IstOberteil(x.Name.ToString()) && x.Mesh is ArrayMesh))
        {
            var q = (ArrayMesh)x.Mesh;
            if (MitRock) { x.Skin = (Skin)x.Skin.Duplicate(); }
            var bindVon = new Dictionary<string, int>();
            for (var bi = 0; bi < x.Skin.GetBindCount(); bi++) { bindVon.TryAdd(FigurNetz.KnochenName(sk, x.Skin, bi), bi); }
            int? Bind(string kn)
            {
                if (bindVon.TryGetValue(kn, out var bi)) { return bi; }
                if (!MitRock || !FigurFeder.IstRockKnochen(kn) || !rockBind.TryGetValue(kn, out var pose)) { return null; }
                bi = x.Skin.GetBindCount();
                x.Skin.AddNamedBind(kn, pose);
                bindVon[kn] = bi;
                return bi;
            }
            var am = new ArrayMesh();
            for (var i = 0; i < q.GetSurfaceCount(); i++)
            {
                var arr = q.SurfaceGetArrays(i);
                if (Schnitt)
                {
                    var st0 = ((int[])arr[(int)Mesh.ArrayType.Bones]).Length / arr[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
                    bool Nahe(Vector3 p)
                    {
                        var b = Abschnitt(p);
                        // 6 cm um die Oberkante: die Dreiecke sind bis 3,8 cm hoch, der Guertel nur 2,4 cm (mit Guertel+Rampe als Grenze blieben
                        // 80 von 108, mit 6 cm nur nach oben noch 76 von 106 Dreiecken ungeschnitten)
                        return y1[b] != float.MinValue && rOben[b] != float.MaxValue && MathF.Abs(p.Y - y1[b]) <= 0.06f
                            && new Vector2(p.X - cx, p.Z - cz).Length() < rOben[b] + 0.03f;
                    }
                    SchnittDreiecke += Schneiden(arr, st0, Oberkante, Nahe);
                }
                var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var bo = (int[])((int[])arr[(int)Mesh.ArrayType.Bones]).Clone();
                var we = (float[])((float[])arr[(int)Mesh.ArrayType.Weights]).Clone();
                var st = bo.Length / v.Length;
                var voll = new bool[v.Length];
                // Rock 6: auch alles unter dem Guertel (in den Rock gesteckt) traegt den Guertel-Stoff, sonst blieben die Dreiecke an der
                // Unterkante weiss und blitzten in Hocke, Kriechen und Sitzen durch den offenen Bund
                if (DunkelUnten)
                {
                    for (var j = 0; j < v.Length; j++)
                    {
                        var b = Abschnitt(v[j]);
                        voll[j] = y1[b] != float.MinValue && rOben[b] != float.MaxValue && v[j].Y < y0[b] - 0.005f
                            && new Vector2(v[j].X - cx, v[j].Z - cz).Length() < rOben[b] + 0.03f;
                    }
                }
                for (var j = 0; j < v.Length; j++)
                {
                    var b = Abschnitt(v[j]);
                    if (y1[b] == float.MinValue || rOben[b] == float.MaxValue || v[j].Y < y0[b] - 0.005f || v[j].Y > y1[b] + Rampe) { continue; }
                    var d = new Vector2(v[j].X - cx, v[j].Z - cz);
                    var r = d.Length();
                    var hoch = Math.Clamp((v[j].Y - y0[b]) / MathF.Max(1e-4f, y1[b] - y0[b]), 0f, 1f);
                    if (Von > 0f && (v[j].Y - y0[b]) / MathF.Max(1e-4f, y1[b] - y0[b]) < Von) { continue; }
                    var innen = rUnten[b] == float.MaxValue ? rOben[b] : Mathf.Lerp(rUnten[b], rOben[b], hoch);
                    var ziel = innen - AbstandBei(hoch, abOben);
                    if (r < 1e-4f) { continue; }
                    var s = v[j].Y <= y1[b] ? 1f : Mathf.SmoothStep(0f, 1f, 1f - ((v[j].Y - y1[b]) / Rampe));
                    // Ecken, die schon am Guertel liegen (seit dem engeren Guertel die meisten), bleiben, wo sie sind, bekommen aber ebenso
                    // die Guertel-Gewichte und zaehlen als gefuellt (sonst blieben sie hell und liefen mit dem Ruecken)
                    if (r < ziel)
                    {
                        var rn = r + (s * (ziel - r));
                        max = MathF.Max(max, rn - r);
                        v[j] = new Vector3(cx + (d.X / r * rn), v[j].Y, cz + (d.Y / r * rn));
                    }
                    // Gewichte der naechsten Guertel-Ecke im Mass s dazu (nur Knochen, die das Oberteil kennt)
                    var bestG = 0;
                    var bestA = float.MaxValue;
                    for (var g = 0; g < guertel.Count; g++) { var a = guertel[g].DistanceSquaredTo(v[j]); if (a < bestA) { bestA = a; bestG = g; } }
                    var sg = GewichtVoll ? 1f : s;
                    var neu = new Dictionary<int, float>();
                    for (var t = 0; t < st; t++) { if (we[(j * st) + t] > 0f) { neu[bo[(j * st) + t]] = neu.GetValueOrDefault(bo[(j * st) + t]) + (we[(j * st) + t] * (1f - sg)); } }
                    foreach (var (kn, w) in gGewichte[bestG]) { if (Bind(kn) is { } bi) { neu[bi] = neu.GetValueOrDefault(bi) + (w * sg); } }
                    var beste = neu.Where(e => e.Value > 1e-4f).OrderByDescending(e => e.Value).ThenBy(e => e.Key).Take(st).ToArray();
                    var summe = beste.Sum(e => e.Value);
                    for (var t = 0; t < st; t++)
                    {
                        bo[(j * st) + t] = t < beste.Length ? beste[t].Key : 0;
                        we[(j * st) + t] = t < beste.Length ? beste[t].Value / summe : 0f;
                    }
                    voll[j] = s >= 0.999f || v[j].Y <= Oberkante(v[j]) + 0.002f;
                    n++;
                }
                arr[(int)Mesh.ArrayType.Vertex] = v;
                arr[(int)Mesh.ArrayType.Bones] = bo;
                arr[(int)Mesh.ArrayType.Weights] = we;
                int[]? dunkelIdx = null;
                if (Dunkel && bundStoff is not null && arr[(int)Mesh.ArrayType.Index].VariantType != Variant.Type.Nil && (int[])arr[(int)Mesh.ArrayType.Index] is { Length: > 0 } ix)
                {
                    var hell = new List<int>();
                    var dunkel = new List<int>();
                    for (var t = 0; t + 2 < ix.Length; t += 3)
                    {
                        var ziel = voll[ix[t]] && voll[ix[t + 1]] && voll[ix[t + 2]] ? dunkel : hell;
                        ziel.Add(ix[t]); ziel.Add(ix[t + 1]); ziel.Add(ix[t + 2]);
                    }
                    if (dunkel.Count > 0 && hell.Count > 0) { arr[(int)Mesh.ArrayType.Index] = hell.ToArray(); dunkelIdx = dunkel.ToArray(); }
                }
                am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, FigurNetz.Format(q, i, st));
                am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, q.SurfaceGetMaterial(i));
                am.SurfaceSetName(am.GetSurfaceCount() - 1, q.SurfaceGetName(i));
                if (dunkelIdx is not null)
                {
                    arr[(int)Mesh.ArrayType.Index] = dunkelIdx;
                    am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, FigurNetz.Format(q, i, st));
                    am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, bundStoff);
                    am.SurfaceSetName(am.GetSurfaceCount() - 1, q.SurfaceGetName(i) + "_bund");
                }
            }
            am.ResourceName = q.ResourceName;
            x.Mesh = am;
        }
        // Rock 14: erst nach allen Schritten des Bunds (das Fuellen danach schob die Bluse am unteren Bundrand wieder nach aussen)
        if (TailleBluseInnen && outfit.Any(x => x.Name.ToString().Contains("Bluse_Rock", StringComparison.Ordinal))) { BluseInnenNachher(outfit); }
        return (n, guertel.Count, max);
    }

    /// <summary>Rock 9 (Nico 18.12.2026 19:54 und 20:09 MEZ, Skizze auf der Nahaufnahme von vorn: "der Guertel steht gerade nach oben wie
    /// ein Kessel, er muesste wie eine Kante abgeflacht zur Taille hochgehen", im Stehen und im Sitzen): seitlich stand der Guertel als
    /// waagerechte Kante ueber die Linie Taille -> Huefte hinaus. Jetzt laeuft in jedem Winkel-Abschnitt eine gerade Linie vom Oberteil
    /// <see cref="TailleOben"/> ueber der Oberkante des Guertels bis zum Rock <see cref="TailleUnten"/> unter der Unterkante; Guertel,
    /// Rock, Futter und Oberteil, die darueber hinausstehen, wandern nach innen (das Oberteil im Guertel um <see cref="Abstand"/> weiter,
    /// damit es unter dem Guertel bleibt; nie naeher als <see cref="Abstand"/> an den Radler). Nur nach innen. B2BUNDTAILLE=aus fuer
    /// Vergleiche.</summary>
    public static readonly bool Taille = System.Environment.GetEnvironmentVariable("B2BUNDTAILLE") != "aus";

    public static readonly float TailleOben = Wert("B2TAILLEOBEN", 0.03f), TailleUnten = Wert("B2TAILLEUNTEN", 0.015f);

    /// <summary>Rock 14: wie TailleOben/TailleUnten fuer Bluse und Rock (Nico 19.12.2026 12:42 MEZ: Rock ohne Kesselschnitt wie das Kleid).</summary>
    public static readonly float TailleObenRock = Wert("B2TAILLEOBENROCK", 0.015f), TailleUntenRock = Wert("B2TAILLEUNTENROCK", 0.05f);

    /// <summary>Rock 15: hinten (Po) fuer Bluse und Rock: Linie ab 1,5 cm ueber dem Bund bis 12 cm unter den Bund (weiteste Stelle
    /// des Pos); ab <see cref="TailleHintenAb"/> (-cos des Winkels, 1 = Mitte hinten) weich von den Rock-14-Werten auf diese.</summary>
    public static readonly float TailleObenHinten = Wert("B2TAILLEOBENHINTEN", 0.015f), TailleUntenHinten = Wert("B2TAILLEUNTENHINTEN", 0.12f);

    public static readonly float TailleHintenAb = Wert("B2TAILLEHINTENAB", 0.3f);

    public static float TailleMax, TailleRadlerMax;

    /// <summary>Ab welchem |sin| des Winkels (0 vorn/hinten, 1 Seite) abgeflacht wird; bis zum doppelten Rest weich auf voll.</summary>
    public static readonly float TailleSeiteAb = Wert("B2TAILLESEITE", 0.4f);

    public static float Taillieren(IList<MeshInstance3D> outfit)
    {
        // Rock 14: Bluse und Rock (Bund deutlich weiter als die Bluse darueber) mit flacherem Uebergang (Kesselschnitt weg wie beim Kleid)
        var bluseRock = outfit.Any(x => x.Name.ToString().Contains("Bluse_Rock", StringComparison.Ordinal));
        // Rock 15 (Nico 19.12.2026 17:06 MEZ "hinten hast du vergessen, den Kesselschnitt auch rauszunehmen, er geht da hinten gerade
        // nach oben am Po"): hinten endet die Linie erst 12 cm unter dem Bund (unter der weitesten Stelle des Pos), so laeuft der Rock wie das Kleid schraeg;
        // zu den Seiten hin weich auf die Werte von Rock 14
        float THinten(int b) => bluseRock ? Mathf.Clamp((-MathF.Cos(((b + 0.5f) / Abschnitte * Mathf.Tau) - MathF.PI) - TailleHintenAb) / (1f - TailleHintenAb), 0f, 1f) : 0f;
        var tObenB = Enumerable.Range(0, Abschnitte).Select(b => bluseRock ? Mathf.Lerp(TailleObenRock, TailleObenHinten, THinten(b)) : TailleOben).ToArray();
        var tUntenB = Enumerable.Range(0, Abschnitte).Select(b => bluseRock ? Mathf.Lerp(TailleUntenRock, TailleUntenHinten, THinten(b)) : TailleUnten).ToArray();
        var tOben = tObenB.Max();
        var tUnten = tUntenB.Max();
        var guertel = new List<Vector3>();
        foreach (var x in outfit.Where(x => FigurRock.IstRock(x.Name.ToString()) && x.Mesh is not null))
        {
            for (var i = 0; i < x.Mesh.GetSurfaceCount(); i++)
            {
                if (IstGuertel(x.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "")) { guertel.AddRange(x.Mesh.SurfaceGetArrays(i)[(int)Mesh.ArrayType.Vertex].AsVector3Array()); }
            }
        }
        if (guertel.Count == 0) { return 0f; }
        var cx = guertel.Average(v => v.X);
        var cz = guertel.Average(v => v.Z);
        const int N = Abschnitte;
        int Ab(Vector3 v) => ((((int)MathF.Floor((MathF.Atan2(v.X - cx, v.Z - cz) + MathF.PI) / Mathf.Tau * N)) % N) + N) % N;
        float R(Vector3 v) => new Vector2(v.X - cx, v.Z - cz).Length();
        var y0 = Enumerable.Repeat(float.MaxValue, N).ToArray();
        var y1 = Enumerable.Repeat(float.MinValue, N).ToArray();
        foreach (var v in guertel) { var b = Ab(v); y0[b] = MathF.Min(y0[b], v.Y); y1[b] = MathF.Max(y1[b], v.Y); }
        LueckenFuellen(y0, float.MaxValue);
        LueckenFuellen(y1, float.MinValue);
        // Stuetzpunkte: Oberteil oben (Band +-5 mm um y1 + tOben), Rock unten (Band um y0 - tUnten), je groesster Abstand
        var rA0 = Enumerable.Repeat(float.MinValue, N).ToArray();
        var rB0 = Enumerable.Repeat(float.MinValue, N).ToArray();
        var radler = new List<Vector3>();
        foreach (var x in outfit.Where(x => x.Mesh is not null))
        {
            var n = x.Name.ToString();
            var ob = IstOberteil(n);
            var rock = FigurRock.IstRock(n);
            if (IstRadler(n)) { continue; }
            if (!ob && !rock) { continue; }
            for (var i = 0; i < x.Mesh.GetSurfaceCount(); i++)
            {
                if (rock && IstGuertel(x.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "")) { continue; }
                // Punkte auf den Dreiecken (das Netz ist grob, Ecken oft 2 cm auseinander; wie Engerstellen)
                var sa = x.Mesh.SurfaceGetArrays(i);
                var sv = sa[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var si = sa[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? Enumerable.Range(0, sv.Length).ToArray() : (int[])sa[(int)Mesh.ArrayType.Index];
                var punkte = new List<Vector3>();
                const int S = 8;
                for (var t = 0; t + 2 < si.Length; t += 3)
                {
                    var (pa, pb, pc) = (sv[si[t]], sv[si[t + 1]], sv[si[t + 2]]);
                    for (var u = 0; u <= S; u++) { for (var w = 0; u + w <= S; w++) { punkte.Add(pa + ((pb - pa) * (u / (float)S)) + ((pc - pa) * (w / (float)S))); } }
                }
                foreach (var v in punkte)
                {
                    var b = Ab(v);
                    if (ob && MathF.Abs(v.Y - (y1[b] + tObenB[b])) < 0.005f) { rA0[b] = MathF.Max(rA0[b], R(v)); }
                    if (rock && MathF.Abs(v.Y - (y0[b] - tUntenB[b])) < 0.005f) { rB0[b] = MathF.Max(rB0[b], R(v)); }
                }
            }
        }
        var rA = Enumerable.Range(0, N).Select(b => Enumerable.Range(-2, 5).Max(o => rA0[(b + o + N) % N])).ToArray();
        var rB = Enumerable.Range(0, N).Select(b => Enumerable.Range(-2, 5).Max(o => rB0[(b + o + N) % N])).ToArray();
        var radlerMax = 0f;
        foreach (var x in outfit.Where(x => x.Mesh is ArrayMesh && IstRadler(x.Name.ToString())))
        {
            var q = (ArrayMesh)x.Mesh;
            var am = new ArrayMesh();
            for (var i = 0; i < q.GetSurfaceCount(); i++)
            {
                var arr = q.SurfaceGetArrays(i);
                var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                for (var j = 0; j < v.Length; j++)
                {
                    var b = Ab(v[j]);
                    var soll = Linie(b, v[j].Y);
                    if (soll == float.MaxValue) { continue; }
                    soll -= 2f * Abstand;
                    var r = R(v[j]);
                    if (r <= soll || r < 1e-4f) { continue; }
                    // unten am Ende der Linie weich auslaufen (sonst Stufe im Radler)
                    var auslauf = Mathf.Clamp((v[j].Y - (y0[b] - tUntenB[b])) / 0.02f, 0f, 1f);
                    var rn = Mathf.Lerp(r, soll, Seite(b) * auslauf);
                    radlerMax = MathF.Max(radlerMax, r - rn);
                    v[j] = new Vector3(cx + ((v[j].X - cx) / r * rn), v[j].Y, cz + ((v[j].Z - cz) / r * rn));
                }
                arr[(int)Mesh.ArrayType.Vertex] = v;
                radler.AddRange(v);
                var st = ((int[])arr[(int)Mesh.ArrayType.Bones]).Length / v.Length;
                am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, FigurNetz.Format(q, i, st));
                am.SurfaceSetMaterial(i, q.SurfaceGetMaterial(i));
                am.SurfaceSetName(i, q.SurfaceGetName(i));
            }
            am.ResourceName = q.ResourceName;
            x.Mesh = am;
        }
        TailleRadlerMax = radlerMax;
        // Radler: groesster Abstand je Abschnitt und Hoehen-Stufe (1 cm)
        var hMin = y0.Min() - tUnten - 0.02f;
        const float Stufe = 0.01f;
        var stufen = (int)MathF.Ceiling((y1.Max() + tOben + 0.02f - hMin) / Stufe) + 1;
        var rad = new float[N, stufen];
        for (var b = 0; b < N; b++) { for (var k = 0; k < stufen; k++) { rad[b, k] = float.MinValue; } }
        foreach (var v in radler)
        {
            var k = (int)MathF.Floor((v.Y - hMin) / Stufe);
            if (k >= 0 && k < stufen) { rad[Ab(v), k] = MathF.Max(rad[Ab(v), k], R(v)); }
        }
        // an den Seiten und hinten (Nico: Guertel-Enden links und rechts, Po); vorn bleibt alles, dazwischen weich (sin des Winkels)
        // Nico 21:40 MEZ: hinten am Po stand der Guertel auch noch gerade hoch -> hintere Haelfte voll, nur vorn (Bauch) weich ausgenommen
        float Seite(int b)
        {
            var w = ((b + 0.5f) / N * Mathf.Tau) - MathF.PI;
            return MathF.Cos(w) <= 0f ? 1f : Mathf.Clamp((MathF.Abs(MathF.Sin(w)) - TailleSeiteAb) / (1f - TailleSeiteAb) * 2f, 0f, 1f);
        }
        float Linie(int b, float y)
        {
            if (rA[b] == float.MinValue || rB[b] == float.MinValue || Seite(b) <= 0f) { return float.MaxValue; }
            var ya = y1[b] + tObenB[b];
            var yb = y0[b] - tUntenB[b];
            if (y < yb || y > ya) { return float.MaxValue; }
            return Mathf.Lerp(rB[b], rA[b], (y - yb) / (ya - yb));
        }
        float Rad(int b, float y)
        {
            var k = (int)MathF.Floor((y - hMin) / Stufe);
            var m = float.MinValue;
            for (var q = k - 1; q <= k + 1; q++) { if (q >= 0 && q < stufen) { m = MathF.Max(m, rad[b, q]); } }
            return m;
        }
        var max = 0f;
        foreach (var x in outfit.Where(x => x.Mesh is ArrayMesh && (FigurRock.IstRock(x.Name.ToString()) || IstFutter(x.Name.ToString()) || IstOberteil(x.Name.ToString()))))
        {
            var ob = IstOberteil(x.Name.ToString());
            var q = (ArrayMesh)x.Mesh;
            var am = new ArrayMesh();
            for (var i = 0; i < q.GetSurfaceCount(); i++)
            {
                var arr = q.SurfaceGetArrays(i);
                var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                for (var j = 0; j < v.Length; j++)
                {
                    var b = Ab(v[j]);
                    var soll = Linie(b, v[j].Y);
                    if (soll == float.MaxValue) { continue; }
                    // Oberteil im Guertel und darunter: um den Abstand weiter innen, damit es nicht durch den Guertel kommt
                    if (ob && v[j].Y <= y1[b] + 0.002f) { soll -= 2f * Abstand; }
                    var r = R(v[j]);
                    if (r <= soll || r < 1e-4f) { continue; }
                    var rn = Mathf.Lerp(r, soll, Seite(b));
                    if (Rad(b, v[j].Y) is var rr && rr > float.MinValue) { rn = MathF.Max(rn, MathF.Min(r, rr + Abstand)); }
                    max = MathF.Max(max, r - rn);
                    v[j] = new Vector3(cx + ((v[j].X - cx) / r * rn), v[j].Y, cz + ((v[j].Z - cz) / r * rn));
                }
                arr[(int)Mesh.ArrayType.Vertex] = v;
                var st = ((int[])arr[(int)Mesh.ArrayType.Bones]).Length / v.Length;
                am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, FigurNetz.Format(q, i, st));
                am.SurfaceSetMaterial(i, q.SurfaceGetMaterial(i));
                am.SurfaceSetName(i, q.SurfaceGetName(i));
            }
            am.ResourceName = q.ResourceName;
            x.Mesh = am;
        }
        return max;
    }

    /// <summary>Rock 14 (Rock ohne Kesselschnitt): nach dem Taillieren bleibt jede Ecke des Oberteils im Bund und darunter um den
    /// Abstand innerhalb der innersten Rock-Ecke derselben Richtung und Hoehe (Nachbarn je 1 Abschnitt und 5 mm); sonst kam die Bluse in
    /// einzelnen Punkten durch den Rock (weisse Punkte vorn am Bund).</summary>
    public static readonly bool TailleBluseInnen = System.Environment.GetEnvironmentVariable("B2TAILLEBLUSE") != "aus";

    private static void BluseInnenNachher(IList<MeshInstance3D> outfit)
    {
        var guertel = new List<Vector3>();
        foreach (var x in outfit.Where(x => FigurRock.IstRock(x.Name.ToString()) && x.Mesh is not null))
        {
            for (var i = 0; i < x.Mesh.GetSurfaceCount(); i++)
            {
                if (IstGuertel(x.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "")) { guertel.AddRange(x.Mesh.SurfaceGetArrays(i)[(int)Mesh.ArrayType.Vertex].AsVector3Array()); }
            }
        }
        if (guertel.Count == 0) { return; }
        var cx = guertel.Average(v => v.X);
        var cz = guertel.Average(v => v.Z);
        const int N = Abschnitte;
        int Ab(Vector3 v) => ((((int)MathF.Floor((MathF.Atan2(v.X - cx, v.Z - cz) + MathF.PI) / Mathf.Tau * N)) % N) + N) % N;
        float R(Vector3 v) => new Vector2(v.X - cx, v.Z - cz).Length();
        var y0 = Enumerable.Repeat(float.MaxValue, N).ToArray();
        var y1 = Enumerable.Repeat(float.MinValue, N).ToArray();
        foreach (var v in guertel) { var b = Ab(v); y0[b] = MathF.Min(y0[b], v.Y); y1[b] = MathF.Max(y1[b], v.Y); }
        LueckenFuellen(y0, float.MaxValue);
        LueckenFuellen(y1, float.MinValue);
        // Rock 15: die Ecken der Ober- und Unterkante des Bunds liegen versetzt; manche Abschnitte haben nur Ecken der Unterkante und
        // bekamen dadurch die Unterkante als "Oberkante" (die Bluse darueber blieb aussen: weisser Punkt links an der Seite). Jetzt die
        // hoechste Oberkante der Nachbarn (je 2 Abschnitte)
        var y1n = Enumerable.Range(0, N).Select(b => Enumerable.Range(-2, 5).Max(o => y1[(b + o + N) % N])).ToArray();
        BluseInnen(outfit, Ab, R, y1n, cx, cz, y0.Min() - MathF.Max(TailleUntenRock, TailleUntenHinten) - 0.03f);
    }

    public static readonly float BluseUeber = Wert("B2TAILLEBLUSEUEBER", 0.01f);

    /// <summary>Rock 15: Abstand der Bluse innen zur innersten Rock-Ecke (in Bewegung folgt die Bluse anderen Gewichten als der Bund; mit
    /// 3 mm kam sie vorn links noch in einzelnen Bildpunkten durch).</summary>
    public static readonly float BluseAbstand = Wert("B2TAILLEBLUSEAB", 0.003f);

    private static void BluseInnen(IList<MeshInstance3D> outfit, Func<Vector3, int> ab, Func<Vector3, float> rad, float[] y1, float cx, float cz, float hMin)
    {
        const int N = Abschnitte;
        const float Stufe = 0.005f;
        var hMax = y1.Max() + 0.01f;
        var stufen = (int)MathF.Ceiling((hMax - hMin) / Stufe) + 1;
        var rock = new float[N, stufen];
        for (var b = 0; b < N; b++) { for (var k = 0; k < stufen; k++) { rock[b, k] = float.MaxValue; } }
        foreach (var x in outfit.Where(x => x.Mesh is not null && FigurRock.IstRock(x.Name.ToString())))
        {
            for (var i = 0; i < x.Mesh.GetSurfaceCount(); i++)
            {
                foreach (var v in x.Mesh.SurfaceGetArrays(i)[(int)Mesh.ArrayType.Vertex].AsVector3Array())
                {
                    var k = (int)MathF.Floor((v.Y - hMin) / Stufe);
                    if (k >= 0 && k < stufen) { var b = ab(v); rock[b, k] = MathF.Min(rock[b, k], rad(v)); }
                }
            }
        }
        float Innen(int b, int k)
        {
            var m = float.MaxValue;
            for (var o = -1; o <= 1; o++) { for (var q = k - 1; q <= k + 1; q++) { if (q >= 0 && q < stufen) { m = MathF.Min(m, rock[(b + o + N) % N, q]); } } }
            return m;
        }
        // auch der Beleg (Innenkante der Bluse vorn, weiss): er gilt nicht als Oberteil, blieb aussen und kam vorn am Bund durch
        foreach (var x in outfit.Where(x => x.Mesh is ArrayMesh && (IstOberteil(x.Name.ToString()) || x.Name.ToString().Contains("Beleg", StringComparison.Ordinal))))
        {
            var q = (ArrayMesh)x.Mesh;
            var am = new ArrayMesh();
            for (var i = 0; i < q.GetSurfaceCount(); i++)
            {
                var arr = q.SurfaceGetArrays(i);
                var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                for (var j = 0; j < v.Length; j++)
                {
                    var b = ab(v[j]);
                    // bis 1 cm ueber dem Bund wie an der Oberkante des Bunds (die Dreiecke vom Rand der Bluse gehen sonst aussen am Bund vorbei)
                    if (v[j].Y > y1[b] + BluseUeber) { continue; }
                    var k = (int)MathF.Floor((MathF.Min(v[j].Y, y1[b]) - hMin) / Stufe);
                    if (k < 0 || k >= stufen) { continue; }
                    var soll = Innen(b, k);
                    if (soll == float.MaxValue) { continue; }
                    soll -= BluseAbstand;
                    var r = rad(v[j]);
                    if (r <= soll || r < 1e-4f) { continue; }
                    v[j] = new Vector3(cx + ((v[j].X - cx) / r * soll), v[j].Y, cz + ((v[j].Z - cz) / r * soll));
                }
                arr[(int)Mesh.ArrayType.Vertex] = v;
                var st = ((int[])arr[(int)Mesh.ArrayType.Bones]).Length / v.Length;
                am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, FigurNetz.Format(q, i, st));
                am.SurfaceSetMaterial(i, q.SurfaceGetMaterial(i));
                am.SurfaceSetName(i, q.SurfaceGetName(i));
            }
            am.ResourceName = q.ResourceName;
            x.Mesh = am;
        }
    }

    // ---------------------------------------------------------------------------------------------------------------------------
    // Rock 15 (Nico 19.12.2026 19:34 MEZ "bitte mach es exakt wie beim Kleid", 19:49 MEZ Probe "Ja genau so"): Bluse und Rock bekommen
    // von 0,80 m bis zur Oberkante des Bunds genau den Umriss des fertigen Kleids (gleicher Koerper, gleiche Lage). Der Bau misst den
    // Umriss beim Kleid (Kleid-Rock und Kleid-Oberteil, Radler) und legt ihn in zwischen/ ab; bei Bluse und Rock wandern Rock und Bund
    // genau auf ihn (unter 0,85 m weich auslaufend), Futter und Radler nur nach innen, Bluse, Knopfleiste und Beleg im Bund innen an den
    // neuen Rock. B2WIEKLEID=aus fuer Vergleiche.

    public static readonly bool WieKleidAn = System.Environment.GetEnvironmentVariable("B2WIEKLEID") != "aus";

    private const int UmN = 72, UmZeilen = 200;
    private const float UmY0 = 0.55f, UmH = 0.005f, UmVon = 0.80f, UmVoll = 0.85f, UmAbstand = 0.003f;

    /// <summary>Umriss eines Kleidungsstuecks: Mitte, je Abschnitt (5 Grad) und Hoehe (5 mm) groesster Abstand von Stoff und Radler.</summary>
    public sealed class Umriss
    {
        public float Cx, Cz;
        public float[] Stoff = new float[UmN * UmZeilen], Radler = new float[UmN * UmZeilen];

        public string Text()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(string.Create(CultureInfo.InvariantCulture, $"umriss 1 {Cx:R} {Cz:R}\n"));
            sb.AppendLine(string.Join(" ", Stoff.Select(v => v.ToString("R", CultureInfo.InvariantCulture))));
            sb.AppendLine(string.Join(" ", Radler.Select(v => v.ToString("R", CultureInfo.InvariantCulture))));
            return sb.ToString();
        }

        public static Umriss Lesen(string text)
        {
            var z = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var k = z[0].Split(' ');
            if (k[0] != "umriss" || k[1] != "1") { throw new InvalidOperationException("Umriss des Kleids: unbekanntes Format"); }
            var u = new Umriss { Cx = float.Parse(k[2], CultureInfo.InvariantCulture), Cz = float.Parse(k[3], CultureInfo.InvariantCulture) };
            u.Stoff = z[1].Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            u.Radler = z[2].Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            if (u.Stoff.Length != UmN * UmZeilen || u.Radler.Length != UmN * UmZeilen) { throw new InvalidOperationException("Umriss des Kleids: falsche Groesse"); }
            return u;
        }

        public int Ab(Vector3 v) => ((((int)MathF.Floor((MathF.Atan2(v.X - Cx, v.Z - Cz) + MathF.PI) / Mathf.Tau * UmN)) % UmN) + UmN) % UmN;

        public float R(Vector3 v) => new Vector2(v.X - Cx, v.Z - Cz).Length();

        public static int Zeile(float y) => Math.Clamp((int)MathF.Floor((y - UmY0) / UmH), 0, UmZeilen - 1);

        /// <summary>Kleinster Wert der Abschnitte a-1..a+1 in der Zeile (sonst Zacken); -1 = kein Stoff.</summary>
        public static float Nimm(float[] t, int a, int k) =>
            MathF.Min(MathF.Min(t[(a * UmZeilen) + k], t[(((a + 1) % UmN) * UmZeilen) + k]), t[(((a + UmN - 1) % UmN) * UmZeilen) + k]);

        public void Eintragen(float[] t, IEnumerable<MeshInstance3D> netze)
        {
            foreach (var x in netze)
            {
                for (var i = 0; i < x.Mesh.GetSurfaceCount(); i++)
                {
                    var sa = x.Mesh.SurfaceGetArrays(i);
                    var sv = sa[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var si = sa[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? Enumerable.Range(0, sv.Length).ToArray() : (int[])sa[(int)Mesh.ArrayType.Index];
                    for (var d = 0; d + 2 < si.Length; d += 3)
                    {
                        var (pa, pb, pc) = (sv[si[d]], sv[si[d + 1]], sv[si[d + 2]]);
                        foreach (var (u, w) in Proben)
                        {
                            var q = pa + ((pb - pa) * u) + ((pc - pa) * w);
                            var k = (int)MathF.Floor((q.Y - UmY0) / UmH);
                            if (k < 0 || k >= UmZeilen) { continue; }
                            var j = (Ab(q) * UmZeilen) + k;
                            t[j] = MathF.Max(t[j], R(q));
                        }
                    }
                }
            }
        }
    }

    private static readonly (float, float)[] Proben = [(0f, 0f), (1f, 0f), (0f, 1f), (1f / 3f, 1f / 3f), (0.5f, 0f), (0f, 0.5f), (0.5f, 0.5f), (0.25f, 0.25f), (0.5f, 0.25f), (0.25f, 0.5f)];

    /// <summary>Umriss des fertigen Kleids messen (nach <see cref="Fuellen"/>).</summary>
    public static Umriss KleidUmriss(IList<MeshInstance3D> outfit)
    {
        var guertel = GuertelEcken(outfit);
        var u = new Umriss { Cx = guertel.Average(v => v.X), Cz = guertel.Average(v => v.Z) };
        Array.Fill(u.Stoff, -1f);
        Array.Fill(u.Radler, -1f);
        u.Eintragen(u.Stoff, outfit.Where(x => x.Mesh is not null && (FigurRock.IstRock(x.Name.ToString()) || x.Name.ToString().Contains("Kleid_Oberteil", StringComparison.Ordinal))));
        u.Eintragen(u.Radler, outfit.Where(x => x.Mesh is not null && IstRadler(x.Name.ToString())));
        return u;
    }

    private static List<Vector3> GuertelEcken(IList<MeshInstance3D> outfit)
    {
        var guertel = new List<Vector3>();
        foreach (var x in outfit.Where(x => FigurRock.IstRock(x.Name.ToString()) && x.Mesh is not null))
        {
            for (var i = 0; i < x.Mesh.GetSurfaceCount(); i++)
            {
                if (IstGuertel(x.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "")) { guertel.AddRange(x.Mesh.SurfaceGetArrays(i)[(int)Mesh.ArrayType.Vertex].AsVector3Array()); }
            }
        }
        if (guertel.Count == 0) { throw new InvalidOperationException("Umriss: kein Bund gefunden"); }
        return guertel;
    }

    /// <summary>Bluse und Rock auf den Umriss des Kleids legen. Rueckgabe: groesste Bewegung (m) von Rock/Bund, Radler, Bluse.</summary>
    public static (float Rock, float Radler, float Bluse) WieKleid(IList<MeshInstance3D> outfit, Umriss u)
    {
        var ytop = GuertelEcken(outfit).Max(v => v.Y);
        float mRock = 0f, mRadler = 0f, mBluse = 0f;
        void Netz(MeshInstance3D x, Func<Vector3, float> ziel, ref float max)
        {
            var q = (ArrayMesh)x.Mesh;
            var am = new ArrayMesh();
            for (var i = 0; i < q.GetSurfaceCount(); i++)
            {
                var arr = q.SurfaceGetArrays(i);
                var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                for (var j = 0; j < v.Length; j++)
                {
                    var r = u.R(v[j]);
                    var rn = ziel(v[j]);
                    if (rn <= 0f || r < 1e-4f || MathF.Abs(rn - r) < 1e-7f) { continue; }
                    max = MathF.Max(max, MathF.Abs(rn - r));
                    v[j] = new Vector3(u.Cx + ((v[j].X - u.Cx) / r * rn), v[j].Y, u.Cz + ((v[j].Z - u.Cz) / r * rn));
                }
                arr[(int)Mesh.ArrayType.Vertex] = v;
                var st = ((int[])arr[(int)Mesh.ArrayType.Bones]).Length / v.Length;
                am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, FigurNetz.Format(q, i, st));
                am.SurfaceSetMaterial(i, q.SurfaceGetMaterial(i));
                am.SurfaceSetName(i, q.SurfaceGetName(i));
            }
            am.ResourceName = q.ResourceName;
            x.Mesh = am;
        }
        bool Bereich(Vector3 p) => p.Y > UmVon && p.Y < ytop + 0.01f;
        // 1 Radler: nie weiter aussen als der Radler des Kleids
        foreach (var x in outfit.Where(x => x.Mesh is ArrayMesh && IstRadler(x.Name.ToString())))
        {
            Netz(x, p => { if (!Bereich(p)) { return -1f; } var s = Umriss.Nimm(u.Radler, u.Ab(p), Umriss.Zeile(p.Y)); return s > 0f && u.R(p) > s ? s : -1f; }, ref mRadler);
        }
        // 2 Rock und Bund genau auf den Umriss (unter 0,85 m weich), Futter nur nach innen; nie naeher als der Abstand am Radler des Kleids
        foreach (var x in outfit.Where(x => x.Mesh is ArrayMesh && (FigurRock.IstRock(x.Name.ToString()) || IstFutter(x.Name.ToString()))))
        {
            var futter = IstFutter(x.Name.ToString());
            Netz(x, p =>
            {
                if (!Bereich(p)) { return -1f; }
                var a = u.Ab(p);
                var k = Umriss.Zeile(p.Y);
                var s = Umriss.Nimm(u.Stoff, a, k);
                if (s <= 0f) { return -1f; }
                s -= futter ? 0.002f : 0f;
                var rr = Umriss.Nimm(u.Radler, a, k);
                if (rr > 0f) { s = MathF.Max(s, rr + UmAbstand); }
                var r = u.R(p);
                if (futter) { return r > s ? s : -1f; }
                var w = Mathf.Clamp((p.Y - UmVon) / (UmVoll - UmVon), 0f, 1f);
                return r + ((s - r) * w);
            }, ref mRock);
        }
        // 3 Bluse, Knopfleiste, Beleg im Bund und bis 1 cm darueber: innen am neuen Rock (kleinster Rock der Nachbarn, 5 mm)
        var rock = new float[UmN * UmZeilen];
        Array.Fill(rock, -1f);
        u.Eintragen(rock, outfit.Where(x => x.Mesh is not null && FigurRock.IstRock(x.Name.ToString())));
        foreach (var x in outfit.Where(x => x.Mesh is ArrayMesh && (IstOberteil(x.Name.ToString()) || x.Name.ToString().Contains("Beleg", StringComparison.Ordinal))))
        {
            Netz(x, p =>
            {
                if (p.Y >= ytop + 0.01f) { return -1f; }
                var pk = new Vector3(p.X, MathF.Min(p.Y, ytop - 0.001f), p.Z);
                var a = u.Ab(pk);
                var k = Math.Clamp((int)MathF.Floor((pk.Y - UmY0) / UmH), 1, UmZeilen - 2);
                var inn = float.MaxValue;
                for (var da = -1; da <= 1; da++) { for (var dk = -1; dk <= 1; dk++) { var v = rock[(((a + da + UmN) % UmN) * UmZeilen) + k + dk]; if (v > 0f) { inn = MathF.Min(inn, v); } } }
                if (inn == float.MaxValue) { return -1f; }
                var s = inn - UmAbstand;
                return u.R(p) > s ? s : -1f;
            }, ref mBluse);
        }
        return (mRock, mRadler, mBluse);
    }
}
