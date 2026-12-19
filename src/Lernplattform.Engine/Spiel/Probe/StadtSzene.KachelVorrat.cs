using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// V3b (Weisung P12-481, Nico 1a aus P12-460): Vorrat je Stadtteil fuer Grenzen live im Werkzeug. Grenzen live packt nach jedem
/// Schritt alle Kacheln einer grossen Karte (<see cref="KachelVorbereiten"/>). Mit Vorrat merkt sich das Werkzeug je Kachel ihren
/// Eingabe-Abdruck (genau die Teile, Streifen, Flaechen, Modelle, Baeume, Kleingruen-Stuecke und Laternen, die der Bau der
/// Kachel nimmt, in derselben Reihenfolge, Gleitkommazahlen als Bitmuster, Modelle als dieselben Objekte, dazu alles, was die
/// ganze Stadt koppelt: Jahreszeit, Eis, Unterseiten, Groesse, Bahnuebergaenge, Ampeln, Haltestellen, Questgeber) und die fertigen
/// festen Netze (mit und ohne Kleingruen). Neu gebaut wird nur eine Kachel mit anderem Abdruck; Haeuser kommen wie im Teilbau
/// aus dem Vorrat, wenn ihre Eingaben (<see cref="HausEingang"/>) gleich sind. Das Ergebnis ist so dasselbe wie der volle Bau
/// (Test mit Gegenprobe <see cref="KachelVorratAusFuerTests"/> und eingebautem Fehler). Das Spiel packt ohne Vorrat wie bisher.
/// </summary>
public sealed partial class StadtSzene
{
    /// <summary>Abdruck einer Kachel: Bytes (Bitmuster, Zaehler, Texte) und Objekte (Modelle), beide in fester Reihenfolge.</summary>
    internal sealed class KachelAbdruck
    {
        internal readonly List<byte> Bytes = [];

        internal readonly List<object?> Objekte = [];


        public bool GleichWie(KachelAbdruck b)
        {
            if (Objekte.Count != b.Objekte.Count || !CollectionsMarshal.AsSpan(Bytes).SequenceEqual(CollectionsMarshal.AsSpan(b.Bytes)))
            {
                return false;
            }
            for (var i = 0; i < Objekte.Count; i++)
            {
                if (!ReferenceEquals(Objekte[i], b.Objekte[i]) && !InhaltGleich(Objekte[i], b.Objekte[i]))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Weisung P12-1020 (B2): ein Modell, das fuer dieselbe Stelle neu entstand (Ersatzbaum, Fernform), ist nicht dasselbe Objekt,
        /// zeichnet aber genau dasselbe, wenn Name, Ecken und Farben Zahl fuer Zahl gleich sind (mehr liest der Bau nicht aus dem
        /// Modell). Muster (<see cref="Netz"/>) bleiben beim Vergleich des Objekts.
        /// </summary>
        internal static bool InhaltGleich(object? a, object? b) =>
            a is GrafikModell x && b is GrafikModell y && x.Name == y.Name && x.Ecken.AsSpan().SequenceEqual(y.Ecken)
            && x.Farben.AsSpan().SequenceEqual(y.Farben) && (x.EckFarben is null ? y.EckFarben is null : y.EckFarben is not null && x.EckFarben.AsSpan().SequenceEqual(y.EckFarben));

        internal void Zahl(int v) => Roh(v);

        internal void Wahr(bool v) => Bytes.Add(v ? (byte)1 : (byte)0);

        internal void Roh<T>(T v) where T : unmanaged => Bytes.AddRange(MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in v)));

        internal void Punkte(IReadOnlyList<Vector2> punkte)
        {
            Zahl(punkte.Count);
            foreach (var p in punkte)
            {
                Roh(p);
            }
        }

        internal void Text(string s)
        {
            var b = Encoding.UTF8.GetBytes(s);
            Zahl(b.Length);
            Bytes.AddRange(b);
        }
    }

    /// <summary>Gegenprobe V3b: Grenzen live packt jede Kachel neu wie bisher (AsyncLocal, Sammelliste 307).</summary>
    public static bool KachelVorratAusFuerTests
    {
        get => KachelVorratAus.Value;
        set => KachelVorratAus.Value = value;
    }

    private static readonly AsyncLocal<bool> KachelVorratAus = new();

    /// <summary>
    /// Gegenprobe der Gegenprobe V3b: jede Kachel mit anderem Abdruck kommt trotzdem aus dem Vorrat (Test muss rot werden). V3c: alle,
    /// nicht nur die erste (welche zuerst kam, hing von der Reihenfolge der Faeden ab; aenderte sie nur den Abdruck, nicht das Netz,
    /// war der Test falsch rot, Lauf 1346 macos-15).
    /// </summary>
    public static bool KachelFalschUebernehmenFuerTests
    {
        get => KachelFalsch.Value;
        set => KachelFalsch.Value = value;
    }

    private static readonly AsyncLocal<bool> KachelFalsch = new();

    /// <summary>
    /// Alle <paramref name="kacheln"/> packen, mit Kleingruen (Stufen Mittel, Hoch) und ohne (Niedrig), aus EINEM Bau je Kachel
    /// (<see cref="Nachlader.Packen(KachelNetze, bool)"/>). Mit Vorrat des Werkzeugs nur Kacheln mit geaendertem Abdruck neu.
    /// </summary>
    public (Nachlader.Paket[] Mit, Nachlader.Paket[] Ohne) KachelnPacken(IReadOnlyList<Stadtteile.Kachel> kacheln)
    {
        var grundlage = GrundlageVorbereiten();
        _ = Laternen;
        var mit = new Nachlader.Paket[kacheln.Count];
        var ohne = new Nachlader.Paket[kacheln.Count];
        if (_vorrat is not { } v || KachelVorratAus.Value)
        {
            Parallel.For(0, kacheln.Count, i =>
            {
                var n = KachelVorbereiten(kacheln[i]);
                mit[i] = Nachlader.Packen(n, mitGruen: true);
                ohne[i] = Nachlader.Packen(n, mitGruen: false);
            });
            return (mit, ohne);
        }
        lock (v.Sperre)
        {
            v.LaternenGenutzt.Clear();
        }
        var abdruecke = KachelAbdruecke(grundlage.Instanzen, kacheln);
        lock (v.Sperre)
        {
            // P12-1049: nur Laternen dieses Baus bleiben im Vorrat (geloeschte und verschobene fallen weg)
            foreach (var weg in v.Laternen.Keys.Where(x => !v.LaternenGenutzt.Contains(x)).ToList())
            {
                v.Laternen.Remove(weg);
            }
        }
        Dictionary<Stadtteile.Kachel, (KachelAbdruck Ein, Netz Mit, Netz Ohne)> alt;
        Dictionary<string, (HausEingang Ein, Netz Netz)> altHaeuser;
        lock (v.Sperre)
        {
            (alt, altHaeuser) = (v.Kacheln, v.KachelHaeuser);
        }
        var falsch = KachelFalsch.Value;
        var jeHaus = new (HausEingang Ein, Netz Netz)?[Haeuser.Count];
        var hausKachel = Haeuser.Select(KachelVon).ToArray();
        var uebernommen = 0;
        var haeuserNeu = 0;
        // P12-1022: Zaehlung der neu gebauten Hausnetze (Beleg B1: Baum setzen/loeschen baut kein Haus mehr neu)
        Netz HausNeu(StadtHaus haus)
        {
            Interlocked.Increment(ref haeuserNeu);
            return HausNetz(haus);
        }
        Parallel.For(0, kacheln.Count, i =>
        {
            var k = kacheln[i];
            var haeuser = new List<(StadtHaus, Netz)>();
            for (var h = 0; h < Haeuser.Count; h++)
            {
                if (hausKachel[h] != k)
                {
                    continue;
                }
                var haus = Haeuser[h];
                var ein = HausEingangFuer(haus);
                var netz = altHaeuser.TryGetValue(haus.Id, out var a) && a.Ein.GleichWie(ein) ? a.Netz : HausNeu(haus);
                jeHaus[h] = (ein, netz);
                haeuser.Add((haus, netz));
            }
            if (alt.TryGetValue(k, out var vorher) && (vorher.Ein.GleichWie(abdruecke[i]) || falsch))
            {
                mit[i] = Wieder(k, vorher.Mit, haeuser);
                ohne[i] = Wieder(k, vorher.Ohne, haeuser);
                Interlocked.Increment(ref uebernommen);
                return;
            }
            var n = KachelVorbereiten(k, haeuser);
            mit[i] = Nachlader.Packen(n, mitGruen: true);
            ohne[i] = Nachlader.Packen(n, mitGruen: false);
        });
        var neu = new Dictionary<Stadtteile.Kachel, (KachelAbdruck, Netz, Netz)>();
        for (var i = 0; i < kacheln.Count; i++)
        {
            neu[kacheln[i]] = (abdruecke[i], mit[i].Fest, ohne[i].Fest);
        }
        var neuHaeuser = new Dictionary<string, (HausEingang, Netz)>();
        for (var h = 0; h < Haeuser.Count; h++)
        {
            if (jeHaus[h] is { } e)
            {
                neuHaeuser[Haeuser[h].Id] = e;
            }
        }
        lock (v.Sperre)
        {
            (v.Kacheln, v.KachelHaeuser) = (neu, neuHaeuser);
            v.KachelnUebernommen = uebernommen;
            v.KachelnNeu = kacheln.Count - uebernommen;
            v.KachelHaeuserNeu = haeuserNeu;
        }
        return (mit, ohne);
    }

    /// <summary>Gegenprobe B2 (P12-1020): Laternen im Abdruck wieder mit dem grosszuegigen Umkreis (AsyncLocal, Sammelliste 307).</summary>
    public static bool KachelAbdruckGrosszuegigFuerTests
    {
        get => KachelAbdruckGrosszuegig.Value;
        set => KachelAbdruckGrosszuegig.Value = value;
    }

    private static readonly AsyncLocal<bool> KachelAbdruckGrosszuegig = new();

    /// <summary>Rahmen (x, z) aller Ecken, die <see cref="Nachtlicht.Hinzu"/> fuer die Laterne nah baut (wie im Paket-Netz der Kachel),
    /// und dieses Netz; in der Gegenprobe oder ohne Modell der Umkreis wie beim Bau und kein Netz.</summary>
    private (float MinX, float MaxX, float MinZ, float MaxZ, Netz? Netz) LaterneRahmen(Nachtlicht.Laterne l)
    {
        var umkreis = (l.Ort.X - LaterneUmkreis, l.Ort.X + LaterneUmkreis, l.Ort.Y - LaterneUmkreis, l.Ort.Y + LaterneUmkreis, (Netz?)null);
        if (KachelAbdruckGrosszuegig.Value || Grafik is null)
        {
            return umkreis;
        }
        var n = new Netz();
        Nachtlicht.Hinzu(n, Grafik, l, fern: false);
        if (n.AnzahlEcken == 0)
        {
            return umkreis;
        }
        float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        for (var e = 0; e < n.AnzahlEcken; e++)
        {
            var p = n.Ort(e);
            (minX, maxX, minZ, maxZ) = (MathF.Min(minX, p.X), MathF.Max(maxX, p.X), MathF.Min(minZ, p.Z), MathF.Max(maxZ, p.Z));
        }
        return (minX, maxX, minZ, maxZ, n);
    }

    /// <summary>Gegenprobe P12-1049: Laternen-Rahmen ohne Vorrat (AsyncLocal, Sammelliste 307).</summary>
    public static bool LaterneVorratAusFuerTests
    {
        get => LaterneVorratAus.Value;
        set => LaterneVorratAus.Value = value;
    }

    private static readonly AsyncLocal<bool> LaterneVorratAus = new();

    /// <summary>
    /// S 0.83.0 (Weisung P12-1049): <see cref="LaterneRahmen"/> mit dem Vorrat des Werkzeugs. Schluessel ist alles, was der Rahmen und
    /// <see cref="Netz.NurKachel"/> lesen: Ort, Art (Doppelt) und Richtung der Laterne (Bitmuster), Breite und Tiefe der Stadt; die Grafik
    /// haelt der Vorrat selbst (neue Grafik = leerer Vorrat). Die Antwort je Kachel wird beim ersten Fragen gerechnet und gemerkt. Ohne
    /// Vorrat (Spiel) wie bisher.
    /// </summary>
    private (float MinX, float MaxX, float MinZ, float MaxZ, Netz? Netz, Func<Stadtteile.Kachel, bool> InKachel) LaterneRahmenMitVorrat(Nachtlicht.Laterne l)
    {
        if (_vorrat is not { } v || LaterneVorratAus.Value)
        {
            var r = LaterneRahmen(l);
            return (r.MinX, r.MaxX, r.MinZ, r.MaxZ, r.Netz, k => r.Netz!.NurKachel(k, Breite, Tiefe).Indizes.Count > 0);
        }
        var schluessel = (l.Ort, l.Doppelt, l.Richtung, Breite, Tiefe, KachelAbdruckGrosszuegig.Value);
        LaterneVorrat e;
        lock (v.Sperre)
        {
            if (!v.Laternen.TryGetValue(schluessel, out e!))
            {
                var r = LaterneRahmen(l);
                v.Laternen[schluessel] = e = new LaterneVorrat(r.MinX, r.MaxX, r.MinZ, r.MaxZ, r.Netz, []);
            }
            v.LaternenGenutzt.Add(schluessel);
        }
        var (breite, tiefe) = (Breite, Tiefe);
        return (e.MinX, e.MaxX, e.MinZ, e.MaxZ, e.Netz, k =>
        {
            lock (e.Kacheln)
            {
                if (!e.Kacheln.TryGetValue(k, out var drin))
                {
                    e.Kacheln[k] = drin = e.Netz!.NurKachel(k, breite, tiefe).Indizes.Count > 0;
                }
                return drin;
            }
        });
    }

    /// <summary>Paket aus dem Vorrat: festes Netz von vorher, Haeuser von heute (Rechnung der Bytes wie <see cref="Nachlader.Packen(KachelNetze, bool)"/>).</summary>
    private static Nachlader.Paket Wieder(Stadtteile.Kachel k, Netz fest, IReadOnlyList<(StadtHaus Haus, Netz Netz)> haeuser) =>
        new(k, fest, haeuser, StadtLast.Bytes(fest) + haeuser.Sum(h => StadtLast.Bytes(h.Netz)), 0);

    /// <summary>
    /// Abdruck je Kachel: was <see cref="NetzBauenRoh"/>, <see cref="GruenNetzBauen(Instanzplan?, Stadtteile.Kachel?)"/> und
    /// <see cref="PaketNetzRoh(bool, Auswahl?)"/> fuer die Kachel nehmen, mit denselben Pruefungen (<c>Nimmt</c>), nur je Ding
    /// einmal verteilt statt fuer jede Kachel alle Dinge zu pruefen.
    /// </summary>
    private KachelAbdruck[] KachelAbdruecke(Instanzplan? plan, IReadOnlyList<Stadtteile.Kachel> kacheln)
    {
        var (spalten, reihen) = Stadtteile.Raster(Breite, Tiefe);
        var auswahl = new Auswahl[spalten * reihen];
        foreach (var k in Stadtteile.Alle(Breite, Tiefe))
        {
            auswahl[(k.Reihe * spalten) + k.Spalte] = new Auswahl(k, false, Breite, Tiefe);
        }
        var anzahl = auswahl.Length;
        var abdruck = new KachelAbdruck[anzahl];
        for (var i = 0; i < anzahl; i++)
        {
            abdruck[i] = new KachelAbdruck();
        }
        // ein Ding in alle Kacheln, deren Nimmt ja sagt (gesucht nur im Rahmen plus eine Kachel Rand; Nimmt entscheidet)
        void Verteilen(float minX, float maxX, float minZ, float maxZ, float rand, Func<Auswahl, bool> nimmt, Action<KachelAbdruck> schreiben)
        {
            int s0 = 0, s1 = spalten - 1, r0 = 0, r1 = reihen - 1;
            float a = minX - rand, b = maxX + rand, c = minZ - rand, d = maxZ + rand;
            if (float.IsFinite(a) && float.IsFinite(b) && float.IsFinite(c) && float.IsFinite(d) && MathF.Abs(a) + MathF.Abs(b) + MathF.Abs(c) + MathF.Abs(d) < 1e7f)
            {
                s0 = Math.Clamp((int)MathF.Floor(a / Stadtteile.Groesse) - 1, 0, spalten - 1);
                s1 = Math.Clamp((int)MathF.Floor(b / Stadtteile.Groesse) + 1, 0, spalten - 1);
                r0 = Math.Clamp((int)MathF.Floor(c / Stadtteile.Groesse) - 1, 0, reihen - 1);
                r1 = Math.Clamp((int)MathF.Floor(d / Stadtteile.Groesse) + 1, 0, reihen - 1);
            }
            for (var r = r0; r <= r1; r++)
            {
                for (var s = s0; s <= s1; s++)
                {
                    var j = (r * spalten) + s;
                    if (nimmt(auswahl[j]))
                    {
                        schreiben(abdruck[j]);
                    }
                }
            }
        }
        static (float, float, float, float) RahmenPunkte(IReadOnlyList<Vector2> punkte)
        {
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var p in punkte)
            {
                (minX, maxX, minZ, maxZ) = (MathF.Min(minX, p.X), MathF.Max(maxX, p.X), MathF.Min(minZ, p.Y), MathF.Max(maxZ, p.Y));
            }
            return (minX, maxX, minZ, maxZ);
        }
        void Modell(Matrix4x4 lage, GrafikModell modell, Action<KachelAbdruck> schreiben)
        {
            var massstab = MathF.Max(new Vector3(lage.M11, lage.M12, lage.M13).Length(), MathF.Max(new Vector3(lage.M21, lage.M22, lage.M23).Length(), new Vector3(lage.M31, lage.M32, lage.M33).Length()));
            var r = (Radius(modell) * massstab) + 0.01f;
            Verteilen(lage.M41 - r, lage.M41 + r, lage.M43 - r, lage.M43 + r, 0f, au => Nimmt(au, lage, modell), schreiben);
        }
        void Trenner(char art)
        {
            foreach (var x in abdruck)
            {
                x.Roh(art);
            }
        }

        // was die ganze Stadt koppelt (in jede Kachel)
        var kopf = new KachelAbdruck();
        kopf.Roh(Jahreszeit);
        kopf.Wahr(Eis);
        kopf.Wahr(Unterseiten is not null);
        kopf.Roh(Unterseiten ?? 0f);
        kopf.Roh(Breite);
        kopf.Roh(Tiefe);
        kopf.Wahr(Grafik is null);
        kopf.Wahr(plan is null);
        kopf.Wahr(ZugImFestnetz.Value);
        kopf.Wahr(GruenKlein is null);
        kopf.Wahr(Grafik is not null || Andreaskreuze.Count > 0 || Ampeln.Count > 0 || Haltestellen.Count > 0);
        kopf.Text(QuestgeberSchluessel(QuestgeberImPaket));
        foreach (var x in abdruck)
        {
            x.Bytes.AddRange(kopf.Bytes);
        }

        // Netz der Stadt (NetzBauenRoh mit Auswahl, ohne Gelaende): Teile, Streifen, Flaechen, Stuecke, Baeume
        var teileHaus = new bool[Teile.Count];
        var stueckeHaus = new bool[Stuecke.Count];
        foreach (var h in Haeuser)
        {
            Array.Fill(teileHaus, true, h.TeileVon, h.TeileBis - h.TeileVon);
            Array.Fill(stueckeHaus, true, h.StueckeVon, h.StueckeBis - h.StueckeVon);
        }
        Trenner('T');
        for (var i = BodenTeile; i < Teile.Count; i++)
        {
            if (teileHaus[i])
            {
                continue;
            }
            var t = Teile[i];
            var vorFest = i < FestTeileVon;
            var (minX, maxX, minZ, maxZ) = Rahmen(t);
            var nr = i;
            Verteilen(minX, maxX, minZ, maxZ, 0.01f, au => Nimmt(au, nr, t, BodenTeile), x =>
            {
                x.Wahr(vorFest);
                x.Roh(t);
            });
        }
        Trenner('S');
        foreach (var streifen in Streifen)
        {
            if (streifen.Punkte.Count == 0)
            {
                continue;
            }
            var (minX, maxX, minZ, maxZ) = RahmenPunkte(streifen.Punkte);
            Verteilen(minX, maxX, minZ, maxZ, streifen.Breite + 0.5f, au => Nimmt(au, streifen), x =>
            {
                x.Roh(streifen.Breite);
                x.Roh(streifen.Unten);
                x.Roh(streifen.Oben);
                x.Roh(streifen.Farbe);
                x.Punkte(streifen.Punkte);
            });
        }
        Trenner('F');
        foreach (var flaeche in Flaechen)
        {
            if (flaeche.Punkte.Count == 0)
            {
                continue;
            }
            var (minX, maxX, minZ, maxZ) = RahmenPunkte(flaeche.Punkte);
            Verteilen(minX, maxX, minZ, maxZ, 0.5f, au => Nimmt(au, flaeche), x =>
            {
                x.Roh(flaeche.Hoehe);
                x.Roh(flaeche.Farbe);
                x.Punkte(flaeche.Punkte);
            });
        }
        // A 1.51.0 (G5c): Boegen der Bruecken (nur mit Senke, sonst bleibt der Abdruck wie vorher)
        if (Boegen.Count > 0)
        {
            Trenner('W');
            foreach (var v in Boegen)
            {
                var punkte = (IReadOnlyList<Vector2>)[v.Mitte, v.Mitte + new Vector2(0.01f, 0), v.Mitte + new Vector2(0, 0.01f)];
                var (minX, maxX, minZ, maxZ) = RahmenPunkte(punkte);
                Verteilen(minX, maxX, minZ, maxZ, 0.5f, au => Nimmt(au, new Bodenflaeche(punkte, 0f, BrueckeBeton)), x =>
                {
                    x.Punkte([new(v.A.X, v.A.Y), new(v.A.Z, v.B.X), new(v.B.Y, v.B.Z), new(v.C.X, v.C.Y), new(v.C.Z, v.D.X), new(v.D.Y, v.D.Z)]);
                    x.Punkte([new(v.NA.X, v.NA.Y), new(v.NA.Z, v.NC.X), new(v.NC.Y, v.NC.Z)]);
                });
            }
        }
        Trenner('M');
        var ohneStueck = plan?.Stuecke ?? Instanzplan.Leer.Stuecke;
        for (var i = 0; i < Stuecke.Count; i++)
        {
            if (stueckeHaus[i] || ohneStueck.Contains(i) || ZugAusFestnetz(i) || ImPaket(Stuecke[i].Name) || ZeichenAn(i) is not { } original)
            {
                continue;
            }
            var lage = Stuecke[i].Lage;
            var vorFest = i < FestStueckeVon;
            Modell(lage, original, x =>
            {
                x.Wahr(vorFest);
                x.Roh(lage);
                x.Objekte.Add(original);
            });
        }
        Trenner('B');
        var ohneBaum = plan?.Baeume ?? Instanzplan.Leer.Baeume;
        var nb = -1;
        foreach (var baum in GruenKlein?.Baeume ?? [])
        {
            nb++;
            if (ohneBaum.Contains(nb) || BaumZeichen(baum) is not { } modell)
            {
                continue;
            }
            var lage = baum.Lage;
            Modell(lage, modell, x =>
            {
                x.Roh(lage);
                x.Objekte.Add(modell);
            });
        }

        // Kleingruen (GruenNetzBauen mit Kachel)
        Trenner('G');
        if (GruenKlein is { } g && Grafik is not null)
        {
            foreach (var t in g.Teile)
            {
                var (minX, maxX, minZ, maxZ) = Rahmen(t);
                Verteilen(minX, maxX, minZ, maxZ, 0.01f, au => Nimmt(au, BodenTeile, t, BodenTeile), x => x.Roh(t));
            }
            Trenner('g');
            var ohne = plan?.Gruen ?? Instanzplan.Leer.Gruen;
            var nr = -1;
            foreach (var st in g.Stuecke)
            {
                nr++;
                if (ohne.Contains(nr) || Grafik.Modell(st.Name) is not { } m)
                {
                    continue;
                }
                var lage = st.Lage;
                Modell(lage, m, x =>
                {
                    x.Roh(lage);
                    x.Objekte.Add(m);
                });
            }
        }

        // Paket-Netz (PaketNetzRoh mit Kachel): Bahnuebergaenge, Ampeln und Haltestellen nehmen je Muster und Lage, was ihre
        // Pruefung fuer die Kachel nimmt (hier nur gemerkt, nichts gebaut); dann Paket-Modelle und Laternen. Die Questgeber
        // stehen ganz im Kopf (sie kommen in jede Kachel und werden erst beim Zuschneiden verteilt)
        Trenner('P');
        bool Merken(Netz muster, Matrix4x4 lage)
        {
            for (var j = 0; j < anzahl; j++)
            {
                if (muster.KannInKachel(lage, auswahl[j].Kachel!.Value, Breite, Tiefe))
                {
                    abdruck[j].Roh(lage);
                    abdruck[j].Objekte.Add(muster);
                }
            }
            return false;
        }
        var leer = new Netz();
        Bahnuebergang.Hinzu(leer, Andreaskreuze, Merken);
        Trenner('A');
        Probe.Ampeln.Hinzu(leer, Ampeln, Merken);
        Trenner('H');
        Probe.Haltestellen.Hinzu(leer, Haltestellen, Merken);
        Trenner('p');
        if (Grafik is not null)
        {
            for (var i = 0; i < Stuecke.Count; i++)
            {
                if (!ImPaket(Stuecke[i].Name) || Grafik.Modell(Tannenmodelle.Zeichnen(TanneIn(Stuecke[i].Name, Jahreszeit))) is not { } m0 || Zeichenmodell(Stuecke[i].Name, m0, Stuecke[i].Lage) is not { } m)
                {
                    continue;
                }
                var lage = Stuecke[i].Lage;
                var vorFest = i < FestStueckeVon;
                Modell(lage, m, x =>
                {
                    x.Wahr(vorFest);
                    x.Roh(lage);
                    x.Objekte.Add(m);
                });
            }
            Trenner('L');
            foreach (var l in Laternen)
            {
                // Weisung P12-1020 (B2): nur Kacheln, in denen nach dem Zuschneiden (Netz.NurKachel, je Dreieck fuer sich) wirklich ein
                // Dreieck der Laterne bleibt. Der Bau nimmt die Laterne mit dem grosszuegigen Umkreis; bleibt beim Zuschneiden keines
                // ihrer Dreiecke in der Kachel, aendert sie deren Netz nicht (vorher: Nachbar-Kachel neu gepackt)
                // S 0.83.0 (P12-1049, Teilbau unter 400 ms): mit Vorrat kommen Rahmen und Kachel-Antworten einer Laterne aus dem letzten
                // Bau, wenn alles gleich ist, was Nachtlicht.Hinzu und NurKachel lesen (Ort, Art, Richtung, Groesse, Grafik); sonst neu
                var (lx0, lx1, lz0, lz1, laterne, inKachel) = LaterneRahmenMitVorrat(l);
                Verteilen(lx0, lx1, lz0, lz1, 0f, au => laterne is null
                    ? Beruehrt(au, au.Kachel!.Value, l.Ort.X, l.Ort.X, l.Ort.Y, l.Ort.Y, LaterneUmkreis)
                    : Netz.Beruehrt(au.Kachel!.Value, lx0, lx1, lz0, lz1, Breite, Tiefe) && inKachel(au.Kachel!.Value), x =>
                {
                    // Weisung P12-1012 (Teilbau): ohne die Nummer, das Netz der Laterne nimmt sie nicht (Nachtlicht.Hinzu); eine neue
                    // Laterne nummerte sonst alle spaeteren um und jede Kachel mit einer solchen wurde neu gepackt
                    // P12-1020 (B2): ohne das Ziel aus der Skizze, das Netz nimmt nur Ort, Art und Richtung (Nachtlicht.Hinzu, Lage);
                    // das Ziel braucht nur die Pruefung "verschoben" (eine Laterne nebenan rueckte sonst ihr Ziel und packte neu)
                    x.Roh(l.Ort);
                    x.Wahr(l.Doppelt);
                    x.Roh(l.Richtung);
                });
            }
        }
        var ergebnis = new KachelAbdruck[kacheln.Count];
        for (var i = 0; i < kacheln.Count; i++)
        {
            ergebnis[i] = abdruck[(kacheln[i].Reihe * spalten) + kacheln[i].Spalte];
        }
        return ergebnis;
    }
}
