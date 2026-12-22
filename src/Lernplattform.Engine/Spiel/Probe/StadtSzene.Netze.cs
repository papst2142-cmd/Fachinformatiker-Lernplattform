using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Daten;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Engine festigen 3 (A 1.16.0, Weisung P12-395/P12-399): Teil von <see cref="StadtSzene"/> mit dem Bau der Netze (Netz der
/// Stadt, Instancing-Plan, Hausnetze, Paket-Netz, Questgeber, Fernkaesten). Reiner Umzug aus StadtSzene.cs, nichts geaendert.
/// </summary>
public sealed partial class StadtSzene
{
    /// <summary>
    /// Form eines Stuecks im Fernbild: Baeume (<see cref="Fernform.IstBaum"/>) die grobe Fernform (A 1.51.0 Baeume B), sonst
    /// die Fernform nur fuer die Fest-Deko (<paramref name="fest"/>, seit D1) und das Original fuer alles andere.
    /// </summary>
    private static GrafikModell FernStueck(GrafikModell original, bool fest) =>
        Fernform.IstBaum(original.Name) ? Fernform.BaumVon(Laubersatz.FuerFernform(Tannenersatz.FuerFernform(original)), fest) : fest ? Fernform.Von(original) : original;

    private Netz NetzBauenRoh(bool fern, Instanzplan? plan, Auswahl? auswahl)
    {
        var ohneStueck = plan?.Stuecke ?? Instanzplan.Leer.Stuecke;
        var ohneBaum = plan?.Baeume ?? Instanzplan.Leer.Baeume;
        var teileHaus = new bool[Teile.Count];
        var stueckeHaus = new bool[Stuecke.Count];
        foreach (var h in Haeuser)
        {
            Array.Fill(teileHaus, true, h.TeileVon, h.TeileBis - h.TeileVon);
            Array.Fill(stueckeHaus, true, h.StueckeVon, h.StueckeBis - h.StueckeVon);
        }
        if (Jahreszeit == Jahreszeit.Sommer)
        {
            var netz = Netz.Aus(Teile.Where((t, i) => !teileHaus[i] && i < FestTeileVon && Nimmt(auswahl, i, t, BodenTeile)));
            // Weisung P8-56: die Fest-Teile danach, das Licht der eigenen Laternen leuchtet nachts
            for (var i = FestTeileVon; i < Teile.Count; i++)
            {
                if (!teileHaus[i] && Nimmt(auswahl, i, Teile[i], BodenTeile))
                {
                    var von = netz.AnzahlEcken;
                    netz.Hinzu(Teile[i]);
                    if (Teile[i].Farbe == FestDeko.LaternenLicht)
                    {
                        netz.Leuchten(von, netz.AnzahlEcken);
                    }
                }
            }
            foreach (var streifen in Streifen)
            {
                if (Nimmt(auswahl, streifen))
                {
                    netz.Hinzu(streifen);
                }
            }
            // S 0.8.0 (Weisung P12-47): Ufer und Wasser der Teiche im selben Netz (ohne Teiche nichts, bitgleich wie vorher)
            foreach (var flaeche in Flaechen)
            {
                if (Nimmt(auswahl, flaeche))
                {
                    netz.Hinzu(flaeche);
                }
            }
            RaenderHinzu(netz, auswahl);
            // Welle A 0.66.0: das Gelaende im selben Netz (kein neuer Zeichenaufruf; aus der Ferne Raster 1,0)
            if (auswahl is null || auswahl.NurBoden)
            {
                Gelaende?.Hinzu(netz, Breite, Tiefe, fern, !TexturenAus.Value);
            }
            netz.UnterseiteBis = Unterseiten;
            for (var i = 0; i < Stuecke.Count; i++)
            {
                if (!stueckeHaus[i] && !ohneStueck.Contains(i) && !ZugAusFestnetz(i) && !ImPaket(Stuecke[i].Name) && ZeichenAn(i) is { } original && Nimmt(auswahl, Stuecke[i].Lage, original))
                {
                    var von = netz.AnzahlEcken;
                    var modell = fern ? FernStueck(original, i >= FestStueckeVon) : original;
                    netz.Hinzu(modell, Stuecke[i].Lage, i < FestStueckeVon ? ((Tannenersatz.An && Tannenersatz.IstTanne(modell.Name)) || (Laubersatz.An && Laubersatz.IstLaub(modell.Name)) ? ModellFaerbung(modell, Stuecke[i].Lage, Faerbeart.Stadt) : null) : FestLicht(modell));
                    if (Katalogstueck.IstEffekt(modell.Name))
                    {
                        // Phase 13 Welle 4a: ein Effekt leuchtet nachts wie die Laternen
                        netz.Leuchten(von, netz.AnzahlEcken);
                    }
                }
            }
            var nb = -1;
            foreach (var baum in GruenKlein?.Baeume ?? [])
            {
                nb++;
                if (!ohneBaum.Contains(nb) && BaumZeichen(baum) is { } modell && Nimmt(auswahl, baum.Lage, modell))
                {
                    var form0 = fern ? FernStueck(modell, false) : modell;
                    netz.Hinzu(form0, baum.Lage, (Tannenersatz.An && Tannenersatz.IstTanne(form0.Name)) || (Laubersatz.An && Laubersatz.IstLaub(form0.Name)) ? ModellFaerbung(form0, baum.Lage, Faerbeart.Stadt) : null);
                }
            }
            return netz;
        }
        // Phase 8 W9: Farben nach der Jahreszeit; die Fest-Deko (ab FestTeileVon/FestStueckeVon) behaelt ihre Farben
        var gefaerbt = new Netz();
        for (var i = 0; i < Teile.Count; i++)
        {
            if (!teileHaus[i] && Nimmt(auswahl, i, Teile[i], BodenTeile))
            {
                var t = Teile[i];
                gefaerbt.Faerbung = i < FestTeileVon
                    ? Jahreszeitfarben.FuerTeile(Jahreszeit, Faerbeart.Stadt, Jahreszeitfarben.Samen(new Vector3((t.X1 + t.X2) / 2, 0, (t.Z1 + t.Z2) / 2)))
                    : null;
                var von = gefaerbt.AnzahlEcken;
                gefaerbt.Hinzu(t);
                if (i >= FestTeileVon && t.Farbe == FestDeko.LaternenLicht)
                {
                    gefaerbt.Leuchten(von, gefaerbt.AnzahlEcken);
                }
            }
        }
        gefaerbt.Faerbung = Jahreszeitfarben.FuerTeile(Jahreszeit, Faerbeart.Stadt);
        // S 0.8.0 (Weisung P12-47, Frage 6 = a): mit dem Schalter eis friert im Winter das Wasser (Fluss und Teiche) zu,
        // das Ufer ist im Winter weiss wie bisher; ohne Schalter bleibt alles wie vorher
        var eis = Eis && Jahreszeit == Jahreszeit.Winter;
        foreach (var streifen in Streifen)
        {
            if (Nimmt(auswahl, streifen))
            {
                gefaerbt.Hinzu(eis && streifen.Farbe == Farben.Wasser ? streifen with { Farbe = EisFarbe } : streifen);
            }
        }
        foreach (var flaeche in Flaechen)
        {
            if (Nimmt(auswahl, flaeche))
            {
                gefaerbt.Hinzu(eis && flaeche.Farbe == Farben.Wasser ? flaeche with { Farbe = EisFarbe } : flaeche);
            }
        }
        RaenderHinzu(gefaerbt, auswahl);
        if (auswahl is null || auswahl.NurBoden)
        {
            Gelaende?.Hinzu(gefaerbt, Breite, Tiefe, fern, !TexturenAus.Value);
        }
        gefaerbt.Faerbung = null;
        gefaerbt.UnterseiteBis = Unterseiten;
        for (var i = 0; i < Stuecke.Count; i++)
        {
            if (!stueckeHaus[i] && !ohneStueck.Contains(i) && !ZugAusFestnetz(i) && !ImPaket(Stuecke[i].Name) && ZeichenAn(i) is { } original && Nimmt(auswahl, Stuecke[i].Lage, original))
            {
                var modell = fern ? FernStueck(original, i >= FestStueckeVon) : original;
                if (Katalogstueck.IstEffekt(modell.Name))
                {
                    // Phase 13 Welle 4a: ein Effekt behaelt seine Farbe (kein Schnee) und leuchtet nachts
                    var von = gefaerbt.AnzahlEcken;
                    gefaerbt.Hinzu(modell, Stuecke[i].Lage, null);
                    gefaerbt.Leuchten(von, gefaerbt.AnzahlEcken);
                    continue;
                }
                gefaerbt.Hinzu(modell, Stuecke[i].Lage, i < FestStueckeVon ? ModellFaerbung(modell, Stuecke[i].Lage, Faerbeart.Stadt) : FestLicht(modell));
            }
        }
        var nbf = -1;
        foreach (var baum in GruenKlein?.Baeume ?? [])
        {
            nbf++;
            if (!ohneBaum.Contains(nbf) && BaumZeichen(baum) is { } modell && Nimmt(auswahl, baum.Lage, modell))
            {
                // A 1.51.0 Baeume B: im Fernbild die grobe Fernform (nah der heutige Baum)
                var form = fern ? FernStueck(modell, false) : modell;
                gefaerbt.Hinzu(form, baum.Lage, ModellFaerbung(form, baum.Lage, Faerbeart.Stadt));
            }
        }
        return gefaerbt;
    }

    /// <summary>
    /// Welle A 1.22.0: nur Tests (Gegenprobe der festen Werte): der Zug liegt wie bis A 1.21.1 im festen Netz der Stadt. So zeigen
    /// die festen Werte, dass sich ausser dem Zug nichts geaendert hat (AsyncLocal, Sammelliste 307).
    /// </summary>
    public static bool ZugImFestnetzFuerTests
    {
        get => ZugImFestnetz.Value;
        set => ZugImFestnetz.Value = value;
    }

    private static readonly AsyncLocal<bool> ZugImFestnetz = new();

    /// <summary>Gehoert Stueck <paramref name="i"/> zum Zug und kommt darum nicht ins feste Netz?</summary>
    private bool ZugAusFestnetz(int i) => IstZug(i) && !ZugImFestnetz.Value;

    /// <summary>Welle A 1.22.0: Dreiecke aller Wagen des Zugs (wie <see cref="ZugNetze"/>, einmal gezaehlt); 0 ohne Zug.</summary>
    public long ZugDreiecke => _zugDreiecke ??= Zug is null ? 0 : ZugNetze().Sum(n => (long)n.Indizes.Count / 3);

    private long? _zugDreiecke;

    /// <summary>
    /// Welle A 1.22.0 (V2 „Zug sichtbar“, Weisung P12-463): die Wagen des Zugs je fuer sich im Raum des Modells (Netz k = Wagen k,
    /// fuer einen Zeichenaufruf mit einer Lage je Wagen, <see cref="Zugbahn.Lagen"/>). Jede Entscheidung je Dreieck (Unterseite,
    /// Faerbung nach der Jahreszeit) wie bisher im festen Netz der Stadt an der Lage des stehenden Zugs; ohne Zug leer.
    /// </summary>
    public List<Netz> ZugNetze()
    {
        var netze = new List<Netz>();
        if (Zug is not { } z)
        {
            return netze;
        }
        for (var i = z.StueckeVon; i < z.StueckeBis; i++)
        {
            if (ModellAn(i) is not { } m)
            {
                continue;
            }
            var lage = Stuecke[i].Lage;
            var n = new Netz { UnterseiteBis = Unterseiten };
            var faerbung = Jahreszeit == Jahreszeit.Sommer ? null : ModellFaerbung(m, lage, Faerbeart.Stadt);
            // Nico 4b (Weisung P12-465): nachts leuchten nur die Scheiben, das Tuerfenster und die Scheinwerfer
            n.HinzuLokal(m, lage, Zuglicht.An ? Zuglicht.Faerbung(m, faerbung) : faerbung);
            if (Zuglicht.An && Zuglicht.MitKaesten && m.Name == Zuglicht.Kopf)
            {
                Zuglicht.Kaesten(n);
            }
            netze.Add(n);
        }
        return netze;
    }

    /// <summary>
    /// Welle D2 (Weisung P12-157, Nico 1a): welche CC0-Stuecke draussen (nicht am Haus, nicht im Paket-Netz, kein Effekt)
    /// mit Instancing gezeichnet werden. Jedes Stueck wird genau wie in <see cref="NetzBauen(bool, Instanzplan?)"/> bzw.
    /// <see cref="GruenNetzBauen(Instanzplan?)"/> entschieden und gefaerbt (Jahreszeit nach seiner Lage), nur im Raum des
    /// Modells; gleiche Netze bilden einen Satz (<see cref="Instanzen.Planen"/>). Fern zeigt jedes Stueck seine
    /// <see cref="Fernform"/> (Nico 1a: Fernform je Stueck), das Kleingruen wird fern nicht gezeichnet.
    /// </summary>
    public Instanzplan InstanzplanBauen()
    {
        if (Grafik is null)
        {
            return Instanzplan.Leer;
        }
        var stueckeHaus = new bool[Stuecke.Count];
        foreach (var h in Haeuser)
        {
            Array.Fill(stueckeHaus, true, h.StueckeVon, h.StueckeBis - h.StueckeVon);
        }
        // Welle Nachladen A 0.82.0: jedes Stueck fuer sich (auf allen Kernen), Reihenfolge wie bisher (Stuecke, Baeume, Kleingruen)
        Netz Lokal(GrafikModell m, Matrix4x4 lage, Modellfaerbung? f, float? unterseite)
        {
            var n = new Netz { UnterseiteBis = unterseite };
            n.HinzuLokal(m, lage, f);
            return n;
        }
        // Engine-Welle A 1.4.0 (Weisung P12-351): Stuecke, Baeume und Kleingruen in EINEM Durchgang auf allen Kernen (vorher
        // drei nacheinander), der Schluessel jedes Kandidaten gleich mit (vorher ein vierter Durchgang); Reihenfolge wie bisher
        var baeume = GruenKlein?.Baeume ?? [];
        var klein = GruenKlein?.Stuecke ?? [];
        var anzahl = Stuecke.Count + baeume.Count + klein.Count;
        var aus = new Instanzen.Kandidat?[anzahl];
        var schluessel = new string?[anzahl];
        void Kandidat(int nr)
        {
            Instanzen.Kandidat? k = null;
            if (nr < Stuecke.Count)
            {
                var i = nr;
                if (stueckeHaus[i] || ZugAusFestnetz(i) || ImPaket(Stuecke[i].Name) || ZeichenAn(i) is not { } original0 || Katalogstueck.IstEffekt(original0.Name)
                    || !Instanzen.Geeignet(Stuecke[i].Lage))
                {
                    return;
                }
                var lage = Stuecke[i].Lage;
                // A 1.51.0: Tannen der grossen Gruppen im gemeinsamen Netz ihrer Art (Schnee und Form waehlt die Grafikkarte), ebenso
                // die Laubbaeume (P12-650: Form je Baum waehlt die Grafikkarte)
                var original = Laubersatz.FuerSatz(Tannenersatz.FuerSatz(original0, lage));
                var fernModell = Fernform.IstBaum(original.Name) ? Fernform.BaumVon(Laubersatz.FuerFernform(Tannenersatz.FuerFernform(original)), true) : Fernform.Von(original);
                var nah = Lokal(original, lage, i < FestStueckeVon ? ModellFaerbung(original, lage, Faerbeart.Stadt, true) : FestLicht(original), Unterseiten);
                var fern = Lokal(fernModell, lage, i < FestStueckeVon ? ModellFaerbung(fernModell, lage, Faerbeart.Stadt, true) : FestLicht(fernModell), Unterseiten);
                if (nah.AnzahlEcken > 0)
                {
                    k = new(Instanzen.Stadt, 's', i, original.Name, lage, nah, fern);
                }
            }
            else if (nr < Stuecke.Count + baeume.Count)
            {
                var b = nr - Stuecke.Count;
                var baum = baeume[b];
                if (BaumZeichen(baum) is not { } modell0 || !Instanzen.Geeignet(baum.Lage))
                {
                    return;
                }
                var modell = Laubersatz.FuerSatz(Tannenersatz.FuerSatz(modell0, baum.Lage));
                var fernModell = Fernform.IstBaum(modell.Name) ? Fernform.BaumVon(Laubersatz.FuerFernform(Tannenersatz.FuerFernform(modell)), true) : Fernform.Von(modell);
                var nah = Lokal(modell, baum.Lage, ModellFaerbung(modell, baum.Lage, Faerbeart.Stadt, true), Unterseiten);
                var fern = Lokal(fernModell, baum.Lage, ModellFaerbung(fernModell, baum.Lage, Faerbeart.Stadt, true), Unterseiten);
                if (nah.AnzahlEcken > 0)
                {
                    k = new(Instanzen.Stadt, 'b', b, modell.Name, baum.Lage, nah, fern);
                }
            }
            else
            {
                var g = nr - Stuecke.Count - baeume.Count;
                var st = klein[g];
                if (Grafik.Modell(st.Name) is not { } m || !Instanzen.Geeignet(st.Lage))
                {
                    return;
                }
                var nah = Lokal(m, st.Lage, ModellFaerbung(m, st.Lage, Faerbeart.Klein), null);
                if (nah.AnzahlEcken > 0)
                {
                    k = new(Instanzen.Gruen, 'g', g, m.Name, st.Lage, nah, null);
                }
            }
            if (k is not null)
            {
                aus[nr] = k;
                schluessel[nr] = Instanzen.SchluesselVon(k);
            }
        }
        if (Nacheinander.Value)
        {
            for (var nr = 0; nr < anzahl; nr++)
            {
                Kandidat(nr);
            }
        }
        else
        {
            Parallel.For(0, anzahl, Kandidat);
        }
        var kandidaten = new List<Instanzen.Kandidat>();
        var schluesselListe = new List<string>();
        for (var nr = 0; nr < anzahl; nr++)
        {
            if (aus[nr] is { } k)
            {
                kandidaten.Add(k);
                schluesselListe.Add(schluessel[nr]!);
            }
        }
        return Instanzen.Planen(kandidaten, schluesselListe);
    }

    /// <summary>
    /// Weisung P8-56 (Nico, Bild 4): die Lampen der Fest-Deko an den Tueren leuchten nachts wie die Laternen: bei
    /// Laternen-Modellen nur Glas und Kerze (<see cref="FestVerkehr.Glut"/>), alles andere behaelt seine Farbe. Welle A 1.38.0
    /// (Weisungen P12-528, P12-533): ebenso die eigenen Formen der Fest-Deko ("fest-", werkzeuge/grafik/fest_formen.py), deren
    /// Lichter (Glas, Funken, Glut, Lichterkette) eine Lichtfarbe haben.
    /// </summary>
    private static Modellfaerbung? FestLicht(GrafikModell modell) =>
        modell.Name.Contains("lantern", StringComparison.Ordinal) || modell.Name.StartsWith("fest-", StringComparison.Ordinal)
            ? (d, grund, _, _) => FestVerkehr.Glut(modell, d, grund) : null;

    /// <summary>
    /// Das Netz eines Hauses (eigene Teile und CC0-Modelle). Welle D1: ohne Unterseiten am Boden; <paramref name="fern"/> =
    /// die CC0-Modelle in ihrer <see cref="Fernform"/> (Teil B), die eigenen Teile bleiben.
    /// </summary>
    public Netz HausNetz(StadtHaus haus, bool fern = false) => HausNetz(haus, fern, ModellAn, mitTexturen: true);

    /// <summary>
    /// Bildpruefung P12-645 (Gewerbehof Stufe 3: graue Rahmen statt Ziegel): Fassade des Hauses mit den Modellen vor dem Wegfaerben
    /// weiterer Tueren (<see cref="WeitereVorher"/>); null, wenn am Haus keine weggefaerbt wurde.
    /// </summary>
    private Vector3? FassadeVorher(StadtHaus haus, bool fern, IReadOnlyList<(int Von, int Bis)> ohne)
    {
        if (StadtTueren.FassadeAltFuerTests || TexturenAus.Value || !WeitereVorher.Keys.Any(i => i >= haus.StueckeVon && i < haus.StueckeBis))
        {
            return null;
        }
        var vorher = HausNetz(haus, fern, i => WeitereVorher.TryGetValue(i, out var m) ? m ?? Grafik?.Modell(Stuecke[i].Name) : ModellOhneFassadenfarbe(i),
            mitTexturen: false);
        return vorher.Fassade(TexturAlteMarkenFuerTests ? null : ohne);
    }

    /// <summary>Wie <see cref="ModellAn"/>, aber ohne eine gewaehlte Fassadenfarbe.</summary>
    private GrafikModell? ModellOhneFassadenfarbe(int i) => OhneFassadenfarbe.GetValueOrDefault(i) ?? ModellAn(i);

    /// <summary>
    /// Weisung GU-45v: welche Ecken eines Hauses mit gewaehlter Fassadenfarbe Wand sind: genau die, die es ohne diese Farbe sind (vorher
    /// entschied der Abstand zur neuen Farbe, je nach Farbe fielen ganze Waende heraus und behielten den Verlauf des Modells).
    /// </summary>
    private bool[] WandEcken(StadtHaus haus, bool fern, int wand, IReadOnlyList<(int Von, int Bis)>? ohne, Vector3? fassade, IReadOnlyList<(int Von, int Bis)>? platten)
    {
        var vorlage = HausNetz(haus, fern, ModellOhneFassadenfarbe, mitTexturen: false);
        vorlage.HausMarkieren(wand, -1, -1, ohne, null, fassade, platten);
        return vorlage.EckenMit(wand);
    }

    private Netz HausNetz(StadtHaus haus, bool fern, Func<int, GrafikModell?> modellAn, bool mitTexturen)
    {
        var ohne = new List<(int Von, int Bis)>();
        var sattel = new List<(int Von, int Bis)>();
        var platten = new List<(int Von, int Bis)>();
        if (Jahreszeit == Jahreszeit.Sommer)
        {
            var netz = new Netz { UnterseiteBis = Unterseiten };
            for (var i = haus.TeileVon; i < haus.TeileBis; i++)
            {
                var start = netz.AnzahlEcken;
                TeilHinzu(netz, i);
                SatteldachMerken(sattel, i, start, netz.AnzahlEcken);
                PlatteMerken(platten, i, start, netz.AnzahlEcken);
            }
            var eigeneBis = netz.AnzahlEcken;
            for (var i = haus.StueckeVon; i < haus.StueckeBis; i++)
            {
                if (!ImPaket(Stuecke[i].Name) && modellAn(i) is { } original)
                {
                    var modell = fern ? Fernform.Von(original) : original;
                    var von = netz.Indizes.Count;
                    var ecken = netz.AnzahlEcken;
                    var flaechen = new List<Vector3>();
                    netz.Hinzu(modell, Stuecke[i].Lage, null, flaechen);
                    OhneTexturMerken(ohne, Stuecke[i].Name, ecken, netz.AnzahlEcken);
                    TuerblattOhneTextur(ohne, ecken, netz.AnzahlEcken, flaechen);
                    Nachtlicht.GlasMarkieren(netz, von, GlasSaat(haus, i), flaechen);
                }
            }
            if (!mitTexturen)
            {
                return netz;
            }
            TexturenMarkieren(netz, haus, ohne, sattel, eigeneBis, FassadeVorher(haus, fern, ohne), platten, fern);
            QuestgeberAmHaus(netz, haus, fern);
            return netz;
        }
        // Phase 8 W9: am Haus Schnee nur auf dem Dach; Baeume am Haus (Modellname mit "tree") wie die Baeume der Stadt
        var gefaerbt = new Netz { Faerbung = Jahreszeitfarben.FuerTeile(Jahreszeit, Faerbeart.Haus), UnterseiteBis = Unterseiten };
        for (var i = haus.TeileVon; i < haus.TeileBis; i++)
        {
            var start = gefaerbt.AnzahlEcken;
            TeilHinzu(gefaerbt, i);
            SatteldachMerken(sattel, i, start, gefaerbt.AnzahlEcken);
            PlatteMerken(platten, i, start, gefaerbt.AnzahlEcken);
        }
        var eigeneBis2 = gefaerbt.AnzahlEcken;
        gefaerbt.Faerbung = null;
        for (var i = haus.StueckeVon; i < haus.StueckeBis; i++)
        {
            if (!ImPaket(Stuecke[i].Name) && modellAn(i) is { } original)
            {
                var modell = fern ? Fernform.Von(original) : original;
                var art = Stuecke[i].Name.Contains("tree", StringComparison.Ordinal) ? Faerbeart.Stadt : Faerbeart.Haus;
                var von = gefaerbt.Indizes.Count;
                var ecken = gefaerbt.AnzahlEcken;
                var flaechen = new List<Vector3>();
                // A 1.51.0 (P12-644): Baeume im Hausnetz bleiben wie heute, auch in der Faerbung (gebackenes Licht unveraendert)
                gefaerbt.Hinzu(modell, Stuecke[i].Lage, ModellFaerbungHeute(modell, Stuecke[i].Lage, art), flaechen);
                OhneTexturMerken(ohne, Stuecke[i].Name, ecken, gefaerbt.AnzahlEcken);
                TuerblattOhneTextur(ohne, ecken, gefaerbt.AnzahlEcken, flaechen);
                Nachtlicht.GlasMarkieren(gefaerbt, von, GlasSaat(haus, i), flaechen);
            }
        }
        if (!mitTexturen)
        {
            return gefaerbt;
        }
        TexturenMarkieren(gefaerbt, haus, ohne, sattel, eigeneBis2, FassadeVorher(haus, fern, ohne), platten, fern);
        QuestgeberAmHaus(gefaerbt, haus, fern);
        return gefaerbt;
    }

    /// <summary>
    /// Welle G5b (Uferrand b, Weisung P12-597): weicher Rand vom Ufer zur Wiese im Netz der Stadt, nur mit Texturen (ohne Texturen
    /// wie bis A 1.49.0); je Jahreszeit dieselben Ecken (gefaerbt wie die Flaechen).
    /// </summary>
    private void RaenderHinzu(Netz netz, Auswahl? auswahl)
    {
        BoegenHinzu(netz, auswahl);
        if (TexturenAus.Value || UferrandAus.Value)
        {
            return;
        }
        foreach (var rand in Uferraender)
        {
            if (Nimmt(auswahl, new Bodenflaeche(rand.Aussen, Hoehe.Ufer, Farben.Ufer)))
            {
                netz.HinzuRand(rand, Hoehe.Ufer, Farben.Ufer, Farben.Boden);
            }
        }
    }

    /// <summary>Gegenprobe Welle G5b: Netze mit Texturen, aber ohne die Uferraender (nur Tests, je Ablauf).</summary>
    public static bool UferrandAusFuerTests { get => UferrandAus.Value; set => UferrandAus.Value = value; }
    private static readonly AsyncLocal<bool> UferrandAus = new();

    /// <summary>Gegenprobe Welle G5a: Netze ohne Materialmarken wie bis A 1.49.0 (nur Tests, je Ablauf).</summary>
    public static bool TexturenAusFuerTests { get => TexturenAus.Value; set => TexturenAus.Value = value; }
    private static readonly AsyncLocal<bool> TexturenAus = new();

    /// <summary>Welle G5a: Texturwahl je Haus aus dem Werkzeug (<c>stadtdaten.texturen</c>, <see cref="Texturen.HausWahl"/>).</summary>
    public IReadOnlyDictionary<string, (int? Wand, int Ziegel)> TexturWahl { get; private init; } = new Dictionary<string, (int?, int)>();

    /// <summary>
    /// Welle G5a: Wand-, Dach- und Glasmarken eines Hauses (<see cref="Netz.HausMarkieren"/>), mit der Wahl aus dem Werkzeug.
    /// A 1.51.0 (Weisungen P12-611, P12-616, P12-622): Dachart aus der Quelle (<see cref="Dachregeln"/>), Bitumen auf allen
    /// Flachdaechern; Ziegel auf Satteldaechern nur mit Wahl im Werkzeug, fuer alle erst nach Nicos Bild-OK
    /// (<see cref="ZiegelFuerAlle"/>).
    /// </summary>
    private void TexturenMarkieren(Netz netz, StadtHaus haus, IReadOnlyList<(int Von, int Bis)> ohne, IReadOnlyList<(int Von, int Bis)> sattel,
        int eigeneBis, Vector3? fassade, IReadOnlyList<(int Von, int Bis)> platten, bool fern)
    {
        if (!TexturenAus.Value)
        {
            var (wand, ziegel) = TexturFuer(haus.Id);
            if (DachAltFuerTests)
            {
                netz.HausMarkieren(wand, -1, ziegel, TexturAlteMarkenFuerTests ? null : ohne, fassadeVorgabe: fassade);
                return;
            }
            var gefaerbt = GewaehlteFassaden.TryGetValue(FarbKennung(haus.Id), out var farbe) && wand >= 0;
            var waende = gefaerbt ? WandEcken(haus, fern, wand, TexturAlteMarkenFuerTests ? null : ohne, fassade, platten) : null;
            netz.HausMarkieren(wand, Texturen.Bitumen, ziegel, TexturAlteMarkenFuerTests ? null : ohne, sattel, fassade, platten, waende);
            // Weisung GU-45q Punkt 1 (Nico): eine gewaehlte Fassadenfarbe faerbt die Wandtextur ein, statt unter ihr zu verschwinden
            if (gefaerbt)
            {
                netz.FassadeEinfaerben(wand, farbe);
            }
            // A 1.51.0 Fenster b (Weisung P12-609 Punkt 2, P12-625 Punkt 2): jedes Haus mit eigenen Fenster-Kaesten (Bloecke mit
            // Fensterraster) bekommt das Fensterbild, nachts 2 Fenster an; nur auf den eigenen Teilen, nie auf den Grafik-Modellen
            if (!FensterAlt.Value && HatEigeneFenster(haus))
            {
                netz.FensterBild(eigeneBis);
            }
        }
    }

    /// <summary>A 1.51.0 (Weisung P12-625): hat das Haus Fenster-Kaesten eines eigenen Modells (<see cref="FensterTeile"/>)?</summary>
    public bool HatEigeneFenster(StadtHaus haus)
    {
        for (var i = haus.TeileVon; i < haus.TeileBis; i++)
        {
            if (FensterTeile.Contains(i))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Gegenprobe Fenster b: Bank und Amt mit den gelben Lichtflaechen wie bis A 1.50.0 (nur Tests, je Ablauf).</summary>
    public static bool FensterAltFuerTests { get => FensterAlt.Value; set => FensterAlt.Value = value; }
    private static readonly AsyncLocal<bool> FensterAlt = new();

    /// <summary>
    /// A 1.51.0: Ziegel auf allen Satteldaechern (Entwurf P12-371), von Nico freigegeben (04.12.2026 08:29 MEZ, Weisung P12-639
    /// Punkt 2); die Wahl je Haus im Werkzeug wirkt weiter.
    /// </summary>
    public static bool ZiegelFuerAlle => ZiegelAn.Value || ZiegelFreigegeben;

    /// <summary>Nicos Freigabe der Ziegel fuer alle Satteldaecher (Weisung P12-639 Punkt 2).</summary>
    public const bool ZiegelFreigegeben = true;

    /// <summary>Probe: Ziegel fuer alle Satteldaecher an (nur Tests und Foto-Werkzeug, je Ablauf).</summary>
    public static bool ZiegelFuerTests { get => ZiegelAn.Value; set => ZiegelAn.Value = value; }
    private static readonly AsyncLocal<bool> ZiegelAn = new();

    /// <summary>Gegenprobe A 1.51.0: Daecher wie A 1.50.0 (kein Bitumen, Dachart nach der Neigung), nur Tests, je Ablauf.</summary>
    public static bool DachAltFuerTests { get => DachAlt.Value; set => DachAlt.Value = value; }
    private static readonly AsyncLocal<bool> DachAlt = new();

    /// <summary>Wand und Ziegel eines Hauses: Wahl im Werkzeug, ohne Ziegelwahl mit <see cref="ZiegelFuerAlle"/> die Ziegel aller Satteldaecher.</summary>
    internal (int Wand, int Ziegel) TexturFuer(string hausId)
    {
        var (wand, ziegel) = Texturen.FuerHaus(TexturWahl, hausId);
        return (wand, ziegel < 0 && ZiegelFuerAlle ? Dachregeln.Ziegel : ziegel);
    }

    /// <summary>A 1.51.0: Eckbereich eines eigenen Satteldachs (auch Sheddach aus Satteldaechern) merken.</summary>
    private void SatteldachMerken(List<(int Von, int Bis)> sattel, int teil, int von, int bis)
    {
        if (Teile[teil].Art == TeilArt.Satteldach && bis > von)
        {
            sattel.Add((von, bis));
        }
    }

    /// <summary>Welle G5b (Weisung P12-597 Punkt 4): Ecken eines Modells ohne Textur (Baum, Deko am Haus) fuer die Marken sperren.</summary>
    /// <summary>
    /// Weisung P12-1037 (Tuer-Farbe 1:1): ein Tuerblatt (Dreieck in einer Tuer-Farbe oder mit der Marke einer eigenen Farbe,
    /// <see cref="StadtTueren.IstTuerblatt"/>) bekommt nie die Wand-Textur. Die Textur folgt der Eckfarbe (bis 0,22 an der
    /// Fassade): eine weisse Tuer an einer hellen Wand trug sonst die Wand-Textur und war nicht mehr zu sehen (Bild WG-28).
    /// <paramref name="flaechen"/> = Farbe je eingefuegtem Dreieck (je Dreieck drei Ecken ab <paramref name="von"/>).
    /// Gegenprobe <see cref="TuerTexturAltFuerTests"/>: wie bis S 0.83.0.
    /// </summary>
    private static void TuerblattOhneTextur(List<(int Von, int Bis)> ohne, int von, int bis, List<Vector3> flaechen)
    {
        if (TuerTexturAlt.Value || bis - von != flaechen.Count * 3)
        {
            return;
        }
        for (var k = 0; k < flaechen.Count; k++)
        {
            if (StadtTueren.IstTuerblatt(flaechen[k]))
            {
                ohne.Add((von + (k * 3), von + (k * 3) + 3));
            }
        }
    }

    /// <summary>Gegenprobe P12-1037: das Tuerblatt kann wie bis S 0.83.0 die Wand-Textur bekommen (nur Tests, je Ablauf).</summary>
    public static bool TuerTexturAltFuerTests { get => TuerTexturAlt.Value; set => TuerTexturAlt.Value = value; }
    private static readonly AsyncLocal<bool> TuerTexturAlt = new();

    private static void OhneTexturMerken(List<(int Von, int Bis)> ohne, string name, int von, int bis)
    {
        if (bis > von && Texturen.OhneTextur(name))
        {
            ohne.Add((von, bis));
        }
    }

    /// <summary>Gegenprobe Welle G5b: Marken am Haus wie vor dem Fund (auch auf Baeumen und Deko), nur Tests, je Ablauf.</summary>
    public static bool TexturAlteMarkenFuerTests { get => TexturAlteMarken.Value; set => TexturAlteMarken.Value = value; }
    private static readonly AsyncLocal<bool> TexturAlteMarken = new();

    /// <summary>Welle G5a: Bodenfarben der Stadt und ihre Texturen (Strasse, Weg/Gehweg, Gras, Park).</summary>
    public static readonly IReadOnlyList<(Vector3 Farbe, int Schicht)> BodenTexturen =
    [
        (Farben.Strasse, Texturen.Schicht("ph_clean_asphalt")),
        (Mischen(Farben.Strasse, Weiss, 0.45f), Texturen.Schicht("acg_PavingStones081")),
        (Farben.Boden, Texturen.Schicht("acg_Grass004")),
        (Farben.Park, Texturen.Schicht("acg_Grass004")),
        // Welle G5b (Uferrand b, Weisung P12-597): heller Kies am Ufer der Teiche und des Flusses
        (Farben.Ufer, Texturen.Schicht("acg_Gravel022")),
        // A 1.51.0 Jahreszeiten (Weisungen P12-609/P12-610, wie im Entwurf P12-367): die Wiese im Fruehling und Herbst behaelt
        // die Marke der Wiese (der Shader nimmt im Fruehling Grass008 mit Blumen, im Herbst Gras mit Laub); Wasser in allen
        // Jahreszeiten die Marke Wasser (Wellen, im Winter Eis)
        .. JahreszeitBoden(Jahreszeitfarben.WieseFruehling.Concat(Jahreszeitfarben.WieseHerbst), Texturen.Schicht("acg_Grass004"), [1f, 0.88f, 0.9f]),
        .. JahreszeitBoden(Jahreszeitfarben.WasserAlle, Texturen.Wasser, [1f, 0.85f]),
    ];

    /// <summary>A 1.51.0: Boden mit Schnee (Farbe ohne Schneemarke): Schnee auf der Wiese = Marke der Wiese, Eis und Wasser im Winter (traegt Schnee) = Marke Wasser.</summary>
    public static readonly IReadOnlyList<(Vector3 Farbe, int Schicht)> BodenTexturenSchnee =
    [
        .. JahreszeitBoden(Jahreszeitfarben.WieseWinter, Texturen.Schicht("acg_Grass004"), [1f, 0.88f, 0.9f]),
        .. JahreszeitBoden([Wasser.Eis, Jahreszeitfarben.WasserWinter], Texturen.Wasser, [1f, 0.85f]),
    ];

    private static IEnumerable<(Vector3, int)> JahreszeitBoden(IEnumerable<Vector3> farben, int schicht, float[] faktoren) =>
        farben.SelectMany(c => faktoren.Select(k => (c * k, schicht)));

    /// <summary>Welle G5b (Uferrand b): die zwei Raender des Flusses (links und rechts aussen am Ufer, <paramref name="halb"/> von der Mitte).</summary>
    private static IEnumerable<Uferrand> FlussRaender(IReadOnlyList<Vector2> linie, float halb)
    {
        var n = Kurve.Normalen(linie);
        foreach (var seite in new[] { 1f, -1f })
        {
            var innen = new List<Vector2>();
            var aussen = new List<Vector2>();
            for (var i = 0; i < linie.Count; i++)
            {
                innen.Add(linie[i] + (n[i].Quer * (seite * halb * n[i].Faktor)));
                aussen.Add(linie[i] + (n[i].Quer * (seite * (halb + Wasser.UferRand) * n[i].Faktor)));
            }
            yield return new Uferrand(innen, aussen, false);
        }
    }

    /// <summary>Welle Q2: die Questgeber draussen, die zu diesem Haus gehoeren, nah als Figur, fern als Kaesten.</summary>
    private void QuestgeberAmHaus(Netz netz, StadtHaus haus, bool fern)
    {
        if (QuestgeberJeHaus.TryGetValue(haus.Id, out var liste))
        {
            QuestgeberHinzu(netz, fern, liste);
        }
    }

    /// <summary>
    /// A 1.56.1 (GP-74 T1): Ecken eines Teils einer Tuerplatte (<see cref="PlattenTeile"/>) merken; ihre Oberseiten (Stufe neben dem
    /// Vordach, Oberkante unter dem Band) bekommen die Wand-Textur wie die Vorderseite (sonst ein Strich in der blanken Wandfarbe).
    /// </summary>
    private void PlatteMerken(List<(int Von, int Bis)> platten, int i, int von, int bis)
    {
        if (bis > von && !PlattenSchnee.Value && PlattenTeile.Contains(i))
        {
            platten.Add((von, bis));
        }
    }

    /// <summary>
    /// W10: eigenes Teil ins Netz, Fenster mit Licht mit der Marke "leuchtet nachts", aber nur die Scheibe selbst
    /// (Flaechen quer zur duennsten Seite): die schmalen Kanten des Fensterblocks (Seitenkante der Bank, Weisung
    /// P8-34) bleiben dunkel.
    /// </summary>
    /// <summary>Gegenprobe P12-1037: Teile in eigener Tuer-Farbe bekommen die Jahreszeit wie jeder Teil (nur Tests, je Ablauf).</summary>
    public static bool TuerJahreszeitAltFuerTests { get => TuerJahreszeitAlt.Value; set => TuerJahreszeitAlt.Value = value; }
    private static readonly AsyncLocal<bool> TuerJahreszeitAlt = new();

    private void TeilHinzu(Netz netz, int i)
    {
        if (ZugedeckteFenster.Contains(i))
        {
            return;
        }
        var von = netz.AnzahlEcken;
        var t = Teile[i];
        if (!PlattenSchnee.Value && PlattenTeile.Contains(i) && netz.Faerbung is { } faerbung)
        {
            // A 1.56.1 (GP-74 T1): Tuerplatte ohne Schnee, sonst wie eine senkrechte Wand gefaerbt
            netz.Faerbung = (farbe, _, hoehe) => faerbung(farbe, 0f, hoehe);
            netz.Hinzu(t);
            netz.Faerbung = faerbung;
        }
        else if (EigeneTuerFarben.Count > 0 && !TuerJahreszeitAlt.Value && netz.Faerbung is { } f2 && EigeneTuerFarben.Contains(t.Farbe))
        {
            // P12-1037: Tuer in eigener Farbe (z. B. gruen) wird nicht wie eine Hecke gefaerbt
            netz.Faerbung = null;
            netz.Hinzu(t);
            netz.Faerbung = f2;
        }
        else
        {
            netz.Hinzu(t);
        }
        if (!LichtTeile.Contains(i))
        {
            return;
        }
        var mass = new Vector3(MathF.Abs(t.X2 - t.X1), MathF.Abs(t.Y2 - t.Y1), MathF.Abs(t.Z2 - t.Z1));
        // das Zifferblatt der Bahnhofsuhr steht quer zur Suedwand: es leuchtet nach Osten und Westen (aus Streifen, die flacher als dick sind)
        var duenn = t.Farbe == UhrBlatt ? Vector3.UnitX
            : mass.X <= mass.Y && mass.X <= mass.Z ? Vector3.UnitX : mass.Y <= mass.Z ? Vector3.UnitY : Vector3.UnitZ;
        if (t.Dreh.Z != 0f && !LichtDrehAlt.Value)
        {
            // Welle A 0.70.0: das Netz hat den Teil gedreht, die duenne Seite dreht mit (sonst leuchtet ein schraeges Fenster nie)
            var (sin, cos) = MathF.SinCos(t.Dreh.Z * MathF.PI / 180);
            duenn = new Vector3((duenn.X * cos) - (duenn.Z * sin), duenn.Y, (duenn.X * sin) + (duenn.Z * cos));
        }
        for (var e = von; e < netz.AnzahlEcken; e++)
        {
            if (MathF.Abs(Vector3.Dot(netz.Normale(e), duenn)) > 0.9f)
            {
                netz.Leuchten(e, e + 1);
            }
        }
    }

    /// <summary>Gegenprobe A 0.70.0: duenne Seite eines gedrehten Teils ungedreht wie im ersten Entwurf (nur Tests, je Ablauf).</summary>
    public static bool LichtDrehAltFuerTests { get => LichtDrehAlt.Value; set => LichtDrehAlt.Value = value; }
    private static readonly AsyncLocal<bool> LichtDrehAlt = new();

    /// <summary>
    /// Phase 8 W11 (Nico 5a, P8-42): Modelle aus dem Graveyard Kit (Tannen, Kuerbisse) stehen nicht im Netz der Stadt
    /// oder eines Hauses, sondern mit den Laternen im eigenen Netz (<see cref="PaketNetzBauen"/>).
    /// </summary>
    public static bool ImPaket(string modell) => modell.StartsWith("gy-", StringComparison.Ordinal);

    /// <summary>
    /// Phase 8 W11 (Nico 5a, P8-42): eigenes Netz fuer Laternen, Tannen, Kuerbisse und Bahnuebergaenge (P8-49) (ein Zeichenaufruf mehr, die
    /// Grenze der Gesamtansicht bleibt): nah die Paket-Modelle, fern (<paramref name="fern"/>) einfache Kaesten.
    /// Tannen nach der Jahreszeit gefaerbt (im Herbst das orange Modell), Kuerbisse und Laternen behalten ihre Farben.
    /// </summary>
    /// <remarks>
    /// Welle 327 (Weisung P12-244, Weg a): das nahe Netz ist nach Zellen von <see cref="PaketZelle"/> geordnet
    /// (<see cref="Netz.NachZellenOrdnen"/>); gezeichnet und gezaehlt werden nur die Zellen im Bild. Ecken und Aussehen wie vorher.
    /// </remarks>
    public Netz PaketNetzBauen(bool fern) => PaketNetzBauen(fern, zellen: true);

    /// <summary>Welle 327: <paramref name="zellen"/> = false: das nahe Netz ungeteilt wie bis A 0.73.0 (Tests: dieselben Dreiecke).</summary>
    public Netz PaketNetzBauen(bool fern, bool zellen)
    {
        var netz = PaketNetzRoh(fern);
        if (!fern && zellen)
        {
            // die Fernform ist klein (alte Stadt 1 500, Stadt 1 5 448 Dreiecke) und meist ganz im Bild: ungeteilt ein Aufruf
            netz.NachZellenOrdnen(PaketZelle);
        }
        return netz;
    }

    /// <summary>Welle 327: Kantenlaenge der Zellen des Paket-Netzes (Felder).</summary>
    public const float PaketZelle = 8f;

    private Netz PaketNetzRoh(bool fern) => PaketNetzRoh(fern, null);

    /// <summary>Welle Nachladen: wie <see cref="PaketNetzRoh(bool)"/>, mit <paramref name="auswahl"/> nur die Stuecke nahe der Kachel (zuschneiden danach).</summary>
    private Netz PaketNetzRoh(bool fern, Auswahl? auswahl)
    {
        var netz = new Netz();
        // Welle Nachladen (grosse Karten): fuer eine Kachel nur Ausstattung, die sie beruehren kann (der Zuschnitt danach
        // liesse die anderen ohnehin ganz weg; gleiches Ergebnis, ohne jede Kachel die ganze Karte zu bauen)
        Func<Netz, Matrix4x4, bool>? nimmt = auswahl is { Kachel: { } kachel }
            ? (muster, lage) => muster.KannInKachel(lage, kachel, auswahl.Breite, auswahl.Tiefe)
            : null;
        // P8-49: Bahnuebergaenge nah und fern ganz (klein), ihre Lichter leuchten nachts rot
        Bahnuebergang.Hinzu(netz, Andreaskreuze, nimmt);
        // Welle A 0.60.0: Masten der Ampeln wie die Bahnuebergaenge (nah und fern ganz, klein); die Lampen leuchten im eigenen Aufruf
        Probe.Ampeln.Hinzu(netz, Ampeln, nimmt);
        // Welle A 0.61.0: Haeuschen und Mast der Haltestellen wie die Masten der Ampeln (nah und fern ganz, klein)
        Probe.Haltestellen.Hinzu(netz, Haltestellen, nimmt);
        // Welle Q2: Questgeber draussen (nah die Figur mit ihrem Aussehen, fern zwei Kaesten wie die wartenden Figuren)
        QuestgeberHinzu(netz, fern);
        if (Grafik is null)
        {
            return netz;
        }
        for (var i = 0; i < Stuecke.Count; i++)
        {
            if (!ImPaket(Stuecke[i].Name) || Grafik.Modell(Tannenmodelle.Zeichnen(TanneIn(Stuecke[i].Name, Jahreszeit))) is not { } m0 || Zeichenmodell(Stuecke[i].Name, m0, Stuecke[i].Lage) is not { } m || !Nimmt(auswahl, Stuecke[i].Lage, m))
            {
                continue;
            }
            var lage = Stuecke[i].Lage;
            var faerbung = i < FestStueckeVon ? ModellFaerbung(m, lage, Faerbeart.Stadt) : null;
            if (fern)
            {
                var mf = Tannenersatz.FuerFernform(m);
                FernKaesten(netz, mf, lage, i < FestStueckeVon ? ModellFaerbungHeute(mf, lage, Faerbeart.Stadt) : null);
            }
            else
            {
                netz.Hinzu(m, lage, faerbung);
            }
        }
        foreach (var l in Laternen)
        {
            if (auswahl is not { Kachel: { } k } || Beruehrt(auswahl, k, l.Ort.X, l.Ort.X, l.Ort.Y, l.Ort.Y, LaterneUmkreis))
            {
                Nachtlicht.Hinzu(netz, Grafik, l, fern);
            }
        }
        return netz;
    }

    /// <summary>Welle Nachladen: so weit reicht eine Laterne samt Arm und Licht hoechstens von ihrem Fuss (grosszuegig).</summary>
    private const float LaterneUmkreis = 3f;

    /// <summary>Groesster Radius, fuer den die Raster-Pruefung des Kleingruens gilt (groesser: ganze Listen).</summary>
    private const float FreiRMax = 0.35f;

    /// <summary>Welle A 1.38.0: Abstand des grossen Gruens (Parkbaeume) zu den Stuecken der Park-Szenen einer neuen Fassung.</summary>
    public const float ParkSzeneAbstand = 0.55f;

    /// <summary>
    /// Welle Q2: Questgeber draussen in ein Netz (Paket-Netz oder Netz ihres Hauses); Fuesse auf dem Boden an ihrem Platz, Blick wie im Werkzeug
    /// (0 = +y, 90 = +x). Ohne Grafik (Tests) die einfache Probefigur.
    /// </summary>
    private void QuestgeberHinzu(Netz netz, bool fern) => QuestgeberHinzu(netz, fern, QuestgeberImPaket);

    private void QuestgeberHinzu(Netz netz, bool fern, IEnumerable<Stadtbau.Questebene.Draussen> questgeber)
    {
        foreach (var q in questgeber)
        {
            var (bx, by) = Stadtbau.Etagen.Richtung(q.Blick);
            var lage = Matrix4x4.CreateRotationY(MathF.Atan2((float)bx, (float)by)) * Matrix4x4.CreateTranslation((float)q.X, 0f, (float)q.Z);
            netz.Hinzu(QuestgeberNetz(Grafik, q.Aussehen, fern), lage);
        }
    }

    /// <summary>Welle Q2: Netz eines Questgebers draussen (nah die Figur in Stadthoehe, fern Beine und Oberteil als Kaesten).</summary>
    public static Netz QuestgeberNetz(GrafikBibliothek? grafik, PyObjekt? aussehen, bool fern)
    {
        if (!fern)
        {
            return Figur.Netz(grafik, aussehen, Figur.StadtHoehe);
        }
        var a = Lernplattform.Core.Spiel.Aussehen.Normalisieren(aussehen);
        var h = Figur.StadtHoehe;
        var b = h * 0.14f;
        var oben = Netz.Farbe(Figur.Oberteil.GetValueOrDefault(Py.Str(a["oberteil"]), "#22D3EE"));
        var haut = Netz.Farbe(Figur.Haut.GetValueOrDefault(Py.Str(a["haut"]), "#F1C27D"));
        return Netz.Aus(
        [
            new Teil(TeilArt.Quader, -b * 0.8f, 0, -b * 0.5f, b * 0.8f, h * 0.45f, b * 0.5f, Netz.Farbe("#334155")),
            new Teil(TeilArt.Quader, -b, h * 0.45f, -b * 0.6f, b, h * 0.82f, b * 0.6f, oben),
            new Teil(TeilArt.Quader, -b * 0.55f, h * 0.82f, -b * 0.55f, b * 0.55f, h, b * 0.55f, haut),
        ]);
    }

    /// <summary>Ferne-Form eines Modells: untere und obere Haelfte als Kasten in der mittleren Farbe der Haelfte (oben schmaler).</summary>
    private static void FernKaesten(Netz netz, GrafikModell m, Matrix4x4 lage, Modellfaerbung? faerbung)
    {
        var mitteY = (m.Min.Y + m.Max.Y) / 2;
        var summe = new Vector3[2];
        var zahl = new int[2];
        for (var d = 0; d < m.Dreiecke; d++)
        {
            var y = (m.Ecken[(d * 9) + 1] + m.Ecken[(d * 9) + 4] + m.Ecken[(d * 9) + 7]) / 3;
            var h = y < mitteY ? 0 : 1;
            summe[h] += faerbung is null
                ? m.Farbe(d)
                : faerbung(d, m.Farbe(d), 0.5f, Vector3.Transform(new Vector3(0, y, 0), lage).Y);
            zahl[h]++;
        }
        var unten = Vector3.Transform(new Vector3((m.Min.X + m.Max.X) / 2, m.Min.Y, (m.Min.Z + m.Max.Z) / 2), lage);
        var oben = Vector3.Transform(new Vector3((m.Min.X + m.Max.X) / 2, m.Max.Y, (m.Min.Z + m.Max.Z) / 2), lage);
        var breite = MathF.Max(m.Max.X - m.Min.X, m.Max.Z - m.Min.Z) * new Vector3(lage.M11, lage.M12, lage.M13).Length() / 2;
        var mitte = (unten.Y + oben.Y) / 2;
        for (var h = 0; h < 2; h++)
        {
            if (zahl[h] == 0)
            {
                continue;
            }
            var b = breite * (h == 0 ? 1f : 0.55f);
            netz.Hinzu(new Teil(TeilArt.Quader, unten.X - b, h == 0 ? unten.Y : mitte, unten.Z - b, unten.X + b, h == 0 ? mitte : oben.Y, unten.Z + b, summe[h] / zahl[h]));
        }
    }
    /// <summary>
    /// S 0.83.0 (Weisung P12-1022, Nico 18.12.2026 „Ja, jedes Haus wuerfelt selbst“; P12-1023): Saat des Leucht-Wuerfels der Glasscheiben
    /// eines Modells am Haus aus dem Namen des Hauses (enthaelt den Ort) und der Nummer des Stuecks IM HAUS. Bis S 0.82.0 war es die
    /// Nummer in der Liste der ganzen Stadt: ein Baum mehr oder weniger verschob sie, dann leuchteten nachts in vielen Haeusern andere
    /// Scheiben und der Teilbau des Werkzeugs musste diese Hausnetze neu bauen. Die Abwechslung je Haus bleibt (Name des Hauses in der
    /// Saat, Test <c>GlasWuerfel_JedesHausWuerfeltSelbst</c>). Spiel und Werkzeug gleich.
    /// </summary>
    internal static string GlasSaat(StadtHaus haus, int i) => GlasWieBisher.Value
        ? haus.Id + "|" + i.ToString(CultureInfo.InvariantCulture)
        : (GlasOhneHaus.Value ? "" : haus.Id) + "|" + (i - haus.StueckeVon).ToString(CultureInfo.InvariantCulture);

    /// <summary>Gegenprobe P12-1022: Saat wie bis S 0.82.0 (Nummer in der ganzen Stadt; nur die festen Szenen-Werte und Tests, je Ablauf).</summary>
    public static bool GlasWieBisherFuerTests { get => GlasWieBisher.Value; set => GlasWieBisher.Value = value; }
    private static readonly AsyncLocal<bool> GlasWieBisher = new();

    /// <summary>Gegenprobe P12-1023: Saat ohne Namen des Hauses (gleiche Muster in gleichen Haeusern; nur Tests, je Ablauf).</summary>
    public static bool GlasOhneHausFuerTests { get => GlasOhneHaus.Value; set => GlasOhneHaus.Value = value; }
    private static readonly AsyncLocal<bool> GlasOhneHaus = new();
}
