using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 1 (Weisung GP-31 B, Frage 2a): die Stadt beim Start mit unserer Engine rechnen, genau wie der Ausleser der
/// Godot-Probe (der wiederum wie <c>SpielStart</c> der App baut): geltende Stadt-Fassung (aktiv.json), breite Grundrisse,
/// geaenderte Raeume, Inhalt mit Moebeln, Szene im Winter mit Fest weihnachten (wie die Probe, Tor 1). Die Netze kommen
/// direkt aus der Engine in <see cref="Stadtdaten"/> (keine Datei dazwischen). Alle Quelldateien liest <paramref name="lesen"/>
/// aus dem Programm selbst (eingebettet wie in der App). Danach die Schere (Weisung GP-33, <see cref="Schere"/>): Boden und
/// Stadtteile ersetzt, Dinge, Instanzen, Ampel-Lichter, Laternenlicht und die Figur auf den neuen Schichten. Ohne
/// <paramref name="schere"/> (Gegenprobe) sind alle Netze bytegleich mit dem Ausleser der Probe.
/// </summary>
public static class StadtRechnen
{
    /// <summary>Programmteile, die die Stadt rechnen (Schluessel des Stadt-Zwischenspeichers, gleiche Reihenfolge wie bis A 1.60.0).</summary>
    public static readonly Type[] Rechner = [typeof(StadtSzene), typeof(Stadt)];

    /// <summary>Netze, gleiche Bytes nur einmal (wie der Ausleser); Arten: 10 Boden, 11 Fernkaesten, 12/13 Stadtteil mit/ohne
    /// Kleingruen, 1 Haus, 4 Ampellicht, 5 Instanz-Satz.</summary>
    /// <remarks>Fest und Jahreszeit (Phase 2, P2-A): heute fest Winter mit Fest weihnachten wie die Probe (Tor 1); die Werte
    /// gehen auch in den Schluessel des Stadt-Zwischenspeichers (Haupt.Laden), damit ein anderes Fest nie eine alte Stadt liest.</remarks>
    /// <remarks>S 0.82.0 (Weisung P12-959, WG-01 Frage 1a): <paramref name="fassung"/> = die Stadt eines Werkzeug-Projekts oder eine
    /// bestimmte Fassung (Godot-Werkzeug, <c>Stadtbau.Godot</c> bindet diese Datei ein); null = die geltende Fassung aus aktiv.json
    /// wie bisher (das Spiel ruft immer so). Alles danach ist fuer beide dieselbe Rechnung. <paramref name="szeneFertig"/> bekommt die
    /// gebaute Szene (nur das Werkzeug; das Spiel gibt nichts mit).</remarks>
    /// <remarks>Weisung P12-964 G2: <paramref name="alleOrte"/> = Probestand des Werkzeugs (alle Orte sichtbar, <see cref="StadtbauSpiel.Probestand"/>);
    /// das Spiel ruft ohne (neuer Stand wie bisher).</remarks>
    /// <remarks>S 0.83.0 (P12-1008): <paramref name="grafikDazu"/> = Stuecke aus dem Katalog und selbst gebaute Gebaeude (nur Werkzeug).
    /// P12-1012: <paramref name="teilbau"/> = Vorrat des Werkzeugs; dann schneidet die Schere die ganze Stadt in einem Bau mit Vorrat
    /// (nur Geaendertes neu, Bytes wie ohne), die Stadtteile sind danach schon da.</remarks>
    /// <remarks>Umstieg Godot (GU-02, L2, Sammelliste 596): <paramref name="stand"/> = der Spielstand des Spielers (eine Kopie);
    /// dann zeigt die Stadt seine freigespielten Orte und Modellteile wie die App (<c>StadtSzene.Bauen(stadt, Ablauf.Stand, ...)</c>).
    /// Ohne Stand wie bisher ein neuer Stand (<see cref="StadtOrte.NeuerStand"/>).</remarks>
    /// <remarks>Umstieg Godot (Meldung GU-15, Plan Nachladen Schritt 1): <paramref name="pruefenSpaeter"/> bekommt die Pruefzeilen
    /// (Abgesenkt, Tuerwege, Parks, Wege-Stoss; zusammen ueber 20 s bei der Testkarte) als Arbeit, statt sie vor der Rueckgabe zu
    /// rechnen; der Aufrufer rechnet sie im Hintergrund nach dem Start (das Spiel), danach stehen sie in den Feldern von
    /// <see cref="Stadtdaten"/>. Kein Bild haengt von ihnen ab. Ohne (Werkzeug, Tests) wie bisher sofort. Die ganze Szene ("Vorbereiten",
    /// ein Netz der ganzen Stadt) rechnet das Spiel nicht mehr: davon wurde nur die Zahl der Haeuser im Protokoll gebraucht.</remarks>
    public static Stadtdaten Rechnen(Func<string, byte[]?> lesen, Action<string>? protokoll = null, bool schere = true, bool stellen = true,
        string? fest = Festzeit.Weihnachten, Jahreszeit jahreszeit = Jahreszeit.Winter, StadtFassung? fassung = null, Action<StadtSzene>? szeneFertig = null,
        bool alleOrte = false, Spielstand? stand = null, Action<Action>? pruefenSpaeter = null, bool teilbauPruefen = false,
        Func<GrafikBibliothek, GrafikBibliothek>? grafikDazu = null, Teilbau? teilbau = null, Action<Stadt>? stadtFertig = null)
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var (d, arbeit) = Vorbereiten(lesen, protokoll, schere, stellen, fest, jahreszeit, fassung, szeneFertig, alleOrte, stand, grafikDazu, teilbau,
            stadtFertig);
        // GU-15 Schritt 3: ohne Nachladen (Werkzeug, Tests, Proben) alle Stadtteile sofort, parallel, eingesetzt in ihrer Reihenfolge
        var vorTeile = uhr.ElapsedMilliseconds;
        protokoll?.Invoke(string.Create(CultureInfo.InvariantCulture, $"Stadt rechnen: Grundlage mit Boden und Schichten fertig nach {vorTeile} ms"));
        var teile = new Nachladen.Teil[arbeit.Anzahl];
        Parallel.For(0, teile.Length, k => teile[k] = arbeit.Schneiden(k));
        foreach (var t in teile)
        {
            arbeit.Einsetzen(t);
        }
        d.SchereMs += uhr.ElapsedMilliseconds - vorTeile;
        protokoll?.Invoke(string.Create(CultureInfo.InvariantCulture, $"Stadt rechnen: {teile.Length} Stadtteile geschnitten nach {uhr.ElapsedMilliseconds} ms"));
        arbeit.Abschliessen(protokoll, pruefenSpaeter);
        // GU-15 Schritt 2/3 (Nachladen): Probe "jeder Stadtteil einzeln mit Nachbarn = Bau der ganzen Stadt" (bitgleich), dazu der Weg
        // des Spiels (Grundlage + je Stadtteil) gegen den Bau der ganzen Stadt in einem Stueck
        if (teilbauPruefen && arbeit.Schere)
        {
            d.Teilbau = arbeit.TeilbauPruefen();
            protokoll?.Invoke("Teilbau: " + d.Teilbau);
        }
        d.GesamtMs = uhr.ElapsedMilliseconds;
        protokoll?.Invoke(string.Create(CultureInfo.InvariantCulture,
            $"Stadt gerechnet: {d.Titel}; Inhalt {d.LadenMs} ms, Bauen {d.BauenMs} ms, Schere {d.SchereMs} ms, zusammen {d.GesamtMs} ms, Netze {d.Netze.Count}, Haeuser {arbeit.Szene.Haeuser.Count}"));
        return d;
    }

    /// <summary>
    /// GU-15 Schritt 3 (Nachladen, Weisung GU-23): die Stadt ohne die Netze der Stadtteile (Art 12/13 bleiben leer, bis
    /// <see cref="Nachladen.Einsetzen"/> sie fuellt): Inhalt, Planung, Packen, Boden mit Flicken (Schere mit dem Boden-Netz),
    /// Schichten der ganzen Stadt (Hoehe von Dingen, Lichtern, Figur), Fernkaesten, Instanzen, Laufraster, Licht. Die Stadtteile
    /// schneidet danach <see cref="Nachladen.Schneiden"/> einzeln (Spiel: nahe zuerst, der Rest im Hintergrund). Zusammen
    /// bitgleich mit dem Bau der ganzen Stadt (Probe <c>--stadtteile-pruefen</c>). Parameter wie <see cref="Rechnen"/>.
    /// </summary>
    public static (Stadtdaten D, Nachladen Arbeit) Vorbereiten(Func<string, byte[]?> lesen, Action<string>? protokoll = null, bool schere = true, bool stellen = true,
        string? fest = Festzeit.Weihnachten, Jahreszeit jahreszeit = Jahreszeit.Winter, StadtFassung? fassung = null, Action<StadtSzene>? szeneFertig = null,
        bool alleOrte = false, Spielstand? stand = null, Func<GrafikBibliothek, GrafikBibliothek>? grafikDazu = null, Teilbau? teilbau = null,
        Action<Stadt>? stadtFertig = null)
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        byte[] Muss(string pfad) => lesen(pfad) ?? throw new FileNotFoundException(pfad);
        // S 0.83.0 (P12-1012 Teilbau): mit Vorrat nur, solange die Themen noch fehlen (die Lerninhalte dienen nur ihnen)
        if (teilbau is null || SpielThemen.Standard is null)
        {
            var lernen = Core.Inhalte.Lerninhalte.Laden(n => Muss("inhalte/" + n + ".json"));
            SpielThemen.Standard ??= new SpielThemen(lernen);
        }
        // P12-1024 B5: mit Vorrat die breiten Grundrisse und den Spiel-Inhalt ohne Karte nur einmal lesen (je Rechnung eine Kopie)
        var breit = teilbau is null ? GrundrisseBreit.Lesen(lesen) : teilbau.Breit ??= GrundrisseBreit.Lesen(lesen);
        var geltend = SpielRaumErsatz.Fassung(GrundrisseBreit.Fassung(fassung ?? AktiveFassung.Laden(lesen), breit));
        var karte = PythonJson.Utf8(PythonJson.Standard(geltend.Karte));
        var inhalt0 = teilbau is null ? SpielInhalt.Laden(name => name == "orte" ? karte : lesen("inhalte/spiel/" + name + ".json"), null)
            : teilbau.InhaltMitKarte(karte, () => SpielInhalt.Laden(name => name == "orte" ? null : lesen("inhalte/spiel/" + name + ".json"), null));
        var mitMoebeln = Geschaefte.NeueMoebelEinfuegen(inhalt0, teilbau is null ? Py.Lesen(Muss("inhalte_csharp/spiel/geschaefte.json")) as PyObjekt
            : teilbau.Geschaefte ??= Py.Lesen(Muss("inhalte_csharp/spiel/geschaefte.json")) as PyObjekt);
        var inhalt = SpielRaumErsatz.Inhalt(GrundrisseBreit.Einsetzen(mitMoebeln, GrundrisseBreit.Inhalt, breit), geltend);
        var stadt = geltend.StadtFuer(inhalt);
        // A 1.67.0 (Weisung GU-45b Punkt 1 = a): eine Paket-Stadt wird hier zur Paket-Stadt von Stadt 1 (AlsPaket, wie im Spielkern)
        stadtFertig?.Invoke(stadt);
        var feste = teilbau is null ? Py.Lesen(Muss("inhalte_csharp/spiel/festzeiten.json")) as PyObjekt
            : teilbau.Feste ??= Py.Lesen(Muss("inhalte_csharp/spiel/festzeiten.json")) as PyObjekt;
        var grafik = teilbau?.Basis ?? GrafikBibliothek.Laden(Muss("inhalte_csharp/grafik/modelle.bin"),
                Encoding.UTF8.GetString(Muss("inhalte_csharp/grafik/modelle.json")),
                Encoding.UTF8.GetString(Muss("inhalte_csharp/grafik/zuordnung.json")))
            .Mit(GrafikBibliothek.KatalogLaden(Muss("inhalte_csharp/grafik/katalog_verbaut.bin"),
                Encoding.UTF8.GetString(Muss("inhalte_csharp/grafik/katalog_verbaut.json"))));
        // S 0.83.0 (Weisung P12-1008, Fund der Farb-Probe): das Werkzeug zeichnet auch noch nicht eingebaute Stuecke aus dem Katalog
        // und selbst gebaute Gebaeude (wie die bisherige 3D-Ansicht, Ansicht3D.Bauen); das Spiel gibt nichts mit
        if (teilbau is not null)
        {
            teilbau.Basis = grafik;
        }
        if (grafikDazu is not null)
        {
            grafik = grafikDazu(grafik);
        }
        // P12-1012: gleiche Modelle = dieselbe Bibliothek wie beim letzten Bau (der Vorrat der Szene haengt an ihr)
        if (teilbau is not null)
        {
            grafik = teilbau.GleicheGrafik(grafik);
        }
        // Weisung P12-964 G2: mit alleOrte (nur Werkzeug und Bildvergleich --nur-stadt) der Probestand des Werkzeugs, in dem alle Orte
        // zu sehen sind (Lokschuppen, Gewerbehof, Filiale ...); das Spiel rechnet wie bisher mit einem neuen Stand
        var spielstand = alleOrte ? StadtbauSpiel.Probestand(stadt.Inhalt).Stand : stand ?? StadtOrte.NeuerStand(stadt);
        var ladenMs = uhr.ElapsedMilliseconds;
        var szene = StadtSzene.Bauen(stadt, spielstand, grafik, fest, feste, jahreszeit, teilbau?.Szene);
        // S 0.82.0 (P12-959): das Godot-Werkzeug braucht die Szene fuer Kamera und Orte (Hoehe des Gelaendes, Tueren, Parks)
        szeneFertig?.Invoke(szene);
        var grundlage = szene.GrundlageVorbereiten();
        var kacheln = Stadtteile.Alle(szene.Breite, szene.Tiefe).ToList();
        var (mitPakete, ohnePakete) = szene.KachelnPacken(kacheln);
        var bauMs = uhr.ElapsedMilliseconds - ladenMs;
        // S 0.84.0 (GU-45j Teil Android): Zwischenstand, damit das Protokoll eines langsamen Geraets zeigt, wo die Zeit bleibt
        protokoll?.Invoke(string.Create(CultureInfo.InvariantCulture, $"Stadt rechnen: Inhalt {ladenMs} ms, Bauen {bauMs} ms, Stadtteile {kacheln.Count}"));

        var d = new Stadtdaten
        {
            Format = 2,
            Titel = $"Stadt 1, Fassung {geltend.Nummer}, {jahreszeit}, Fest {fest ?? "keins"}, Engine-Stand {typeof(StadtSzene).Assembly.GetName().Version}",
            Breite = szene.Breite,
            Tiefe = szene.Tiefe,
            Meter = StadtSzene.Meter,
        };
        var nachSha = new Dictionary<string, int>(StringComparer.Ordinal);
        // S 0.83.0 (P12-1049, Teilbau unter 400 ms): mit Vorrat bekommt ein Netz, das dasselbe Objekt ist wie im letzten Bau (Stadtteil
        // oder Haus aus dem Vorrat der Szene), seine Felder und seine Pruefsumme von dort (gleiches Objekt, gleiche Bytes)
        var felderNeu = teilbau is null ? null : new Dictionary<Netz, (float[] E, int[] Ix, string Sha)>(ReferenceEqualityComparer.Instance);
        int Netz(string name, int art, Netz n)
        {
            if (felderNeu is not null && (teilbau!.Felder.TryGetValue(n, out var f) || felderNeu.TryGetValue(n, out f)))
            {
                felderNeu[n] = f;
                return Feld(name, art, f.E, f.Ix, f.Sha);
            }
            var e = n.EckenFeld.ToArray();
            var ix = MemoryMarshal.Cast<uint, int>(n.IndizesFeld).ToArray();
            var sha = Pruefsumme(e, ix);
            felderNeu?.Add(n, (e, ix, sha));
            return Feld(name, art, e, ix, sha);
        }
        static string Pruefsumme(float[] e, int[] ix)
        {
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            sha.AppendData(MemoryMarshal.AsBytes(e));
            sha.AppendData(MemoryMarshal.AsBytes(ix));
            return Convert.ToHexString(sha.GetHashAndReset());
        }
        int Feld(string name, int art, float[] e, int[] ix, string? pruefsumme = null)
        {
            var schluessel = (pruefsumme ?? Pruefsumme(e, ix)) + art.ToString(CultureInfo.InvariantCulture);
            if (nachSha.TryGetValue(schluessel, out var schon))
            {
                return schon;
            }
            nachSha[schluessel] = d.Netze.Count;
            d.Netze.Add(new Stadtdaten.NetzDaten(name, art, e, ix, true));
            return d.Netze.Count - 1;
        }
        Netz("boden", 10, grundlage.Boden);
        Netz("fernkaesten", 11, grundlage.FernKaesten);
        var kachelInfo = new List<(Stadtteile.Kachel K, int Mit, int Ohne, int[] HausMit, int[] HausOhne)>();
        foreach (var k in kacheln)
        {
            var pm = mitPakete.First(p => p.Kachel == k);
            var po = ohnePakete.First(p => p.Kachel == k);
            var name = $"kachel:{k.Spalte},{k.Reihe}";
            kachelInfo.Add((k, Netz(name + ":mit", 12, pm.Fest), Netz(name + ":ohne", 13, po.Fest),
                [.. pm.Haeuser.Select(h => Netz(name + ":haus:" + h.Haus.Id, 1, h.Netz))],
                [.. po.Haeuser.Select(h => Netz(name + ":haus_ohne:" + h.Haus.Id, 1, h.Netz))]));
        }
        if (felderNeu is not null)
        {
            teilbau!.Felder = felderNeu;
        }
        // GP-33 Schere: Boden und Stadtteile ersetzen (Name und Art bleiben), Dinge darauf mit herunter. GU-15 Schritt 3: hier nur der
        // Boden mit allen Flicken und die Schichten der ganzen Stadt; die Stadtteile schneidet Nachladen.Schneiden (Teilbau)
        Schere.Schichten? schichten = null;
        var arbeit = new Nachladen { Szene = szene, D = d, Schere = schere, Stellen = stellen };
        if (schere)
        {
            var vorSchere = uhr.ElapsedMilliseconds;
            // A 1.57.1 (Sammelliste 561): Herkunft der Dreiecke, Modellteile schneidet die Schere nie
            var modelle = Schere.Modelle.Aus(szene);
            var eingang = d.Netze.Select(n => (n.Name, n.Art, n.Ecken, n.Indizes)).ToList();
            var gleisDa = Schere.GleisDa(eingang, modelle);
            var boden = Enumerable.Range(0, eingang.Count).Where(n => eingang[n].Art == 10).ToHashSet();
            // S 0.83.0 (P12-1012 Teilbau des Werkzeugs): mit Vorrat die ganze Stadt in einem Bau (nur Geaendertes neu geschnitten);
            // die Stadtteile sind danach fertig (Nachladen.AlleGeschnitten), das Spiel schneidet sie einzeln (Nachladen.Schneiden)
            if (teilbau is not null)
            {
                teilbau.Schere.Pruefen = teilbau.Pruefen;
            }
            var (neu, sch, zaehlung) = teilbau is not null ? Schere.Bauen(eingang, stellen, protokoll, modelle, teilbau.Schere)
                : Schere.Bauen(eingang, stellen, protokoll, modelle, teil: new Schere.Teilbau(boden, gleisDa, PruefwerteSpaeter: true));
            foreach (var r in neu)
            {
                d.Netze[r.Nr] = d.Netze[r.Nr] with { Ecken = r.Ecken, Indizes = MemoryMarshal.Cast<uint, int>(r.Indizes.AsSpan()).ToArray() };
            }
            // die Stadtteile bleiben leer, bis ihr Schnitt eingesetzt ist (nie ungeschnitten zeigen)
            for (var n = 0; n < d.Netze.Count && teilbau is null; n++)
            {
                if (d.Netze[n].Art is 12 or 13)
                {
                    d.Netze[n] = d.Netze[n] with { Ecken = [], Indizes = [] };
                }
            }
            arbeit.Ganz = teilbau is not null ? zaehlung : null;
            arbeit.OhnePruefzeilen = teilbau is { Pruefen: false };
            (arbeit.Eingang, arbeit.Modelle, arbeit.GleisDa, arbeit.Grund) = (eingang, modelle, gleisDa, zaehlung);
            if (stellen)
            {
                schichten = arbeit.Schichten = sch;
                // A 1.58.2 (Sammelliste 567): je Stadtteil der Flicken fuer das Loch im Boden unter seinen Schichten (Art 24,
                // Name wie der Stadtteil); der Godot-Teil zeigt ihn nur, solange der Stadtteil nicht geladen ist
                // Umstieg Godot (L12): zwei Stadtteile koennen dasselbe Netz haben (bytegleich, z. B. leere Stadtteile der Testkarte:
                // Feld() legt gleiche Netze nur einmal an); bis hier brach ToDictionary dann ab. Gleiche Bytes = gleiche Lage, darum
                // gilt der erste Stadtteil (Stadt 1 hat keine zwei gleichen Netze, unveraendert)
                var ohneNetz = new Dictionary<int, Stadtteile.Kachel>();
                foreach (var ki in kachelInfo)
                {
                    ohneNetz.TryAdd(ki.Ohne, ki.K);
                }
                foreach (var f in zaehlung.Flicken)
                {
                    var k = ohneNetz[f.Nr];
                    Feld($"kachel:{k.Spalte},{k.Reihe}:flicken", 24, f.Ecken, MemoryMarshal.Cast<uint, int>(f.Indizes.AsSpan()).ToArray());
                }
            }
            d.SchereMs = uhr.ElapsedMilliseconds - vorSchere;
        }
        // Versatz einer Stelle: so viel, wie die oberste Schicht dort absinkt (0 ohne Schere oder ohne Schicht)
        float Absinken(Vector2 p) => schichten?.Oben(p) is { } o ? o.Neu - o.Alt : 0f;
        var masten = szene.Ampeln.SelectMany(a => a.Masten).Select(m => m.Fuss).ToList();
        for (var i = 0; i < grundlage.AmpelLichter.Count; i++)
        {
            var ampelLicht = grundlage.AmpelLichter[i];
            var e = ampelLicht.EckenFeld.ToArray();
            if (schichten is not null && masten.Count > 0)
            {
                // die Lichter haengen am Mast: je Ecke der Versatz am Fuss des naechsten Masts
                for (var k = 0; k < e.Length; k += Lernplattform.Core.Spiel.Probe.Netz.Zahlen)
                {
                    var p = new Vector2(e[k], e[k + 2]);
                    e[k + 1] += Absinken(masten.MinBy(m => Vector2.DistanceSquared(m, p)));
                }
            }
            Feld("ampel:" + i, 4, e, MemoryMarshal.Cast<uint, int>(ampelLicht.IndizesFeld).ToArray());
        }
        var saetze = grundlage.Instanzen?.Saetze ?? [];
        foreach (var s in saetze)
        {
            var nr = Netz("instanz:" + s.Modell + "@" + s.Ziel, 5, s.Nah);
            // Werte des Instanz-Shaders je Satz wie StadtFlaeche.Instanzen (nahe Form): Tanne an, Saat, Breite, Hoehe, Fuss, Laub-Hoehe
            var streck = Tannenersatz.Streckung(s.Modell);
            var lagen = new float[s.Lagen.Length * 16];
            for (var i = 0; i < s.Lagen.Length; i++)
            {
                var m = s.Lagen[i];
                if (schichten is not null)
                {
                    m.M42 += schichten.Versatz(new Vector2(m.M41, m.M43), m.M42);
                }
                ReadOnlySpan<float> f = [m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24, m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44];
                f.CopyTo(lagen.AsSpan(i * 16));
            }
            d.Saetze.Add(new Stadtdaten.Satz(nr, streck is null ? 0f : 1f, (float)Tannenersatz.Saat, streck?.X ?? 1f, streck?.Y ?? 1f, streck?.Z ?? 0f,
                Laubersatz.SatzHoehe(s.Modell) ?? 0f, lagen));
            d.SatzGruen.Add(s.Ziel == Instanzen.Gruen);
        }
        // Laternen wie StadtFlaeche.Jahreszeiten (Lampenlicht im Shader, hoechstens 22)
        foreach (var l in szene.Laternen)
        {
            d.Lampen.Add((l.Ort.X + (l.Richtung.X * 0.15f), 0.75f + Absinken(l.Ort), l.Ort.Y + (l.Richtung.Y * 0.15f)));
        }
        // Lichtkarte nur aus der Stadt-Datei (StadtSzene.LichtRechnen), nie selbst gerechnet
        if (szene.LichtRechnen().Result is { } licht)
        {
            (d.LichtBreite, d.LichtHoehe, d.LichtX, d.LichtZ, d.LichtZelle, d.LichtRg) = (licht.Breite, licht.Hoehe, licht.X, licht.Z, Lichtkarte.Zelle, licht.Rg);
        }
        // Laufraster und Bodenhoehe je Zelle (Mitte) fuer die Figur
        var weg = szene.Laufraster;
        d.Schritt = weg.Schritt;
        d.Spalten = (int)Math.Ceiling(szene.Breite / weg.Schritt);
        d.Zeilen = (int)Math.Ceiling(szene.Tiefe / weg.Schritt);
        d.Frei = new byte[((d.Spalten * d.Zeilen) + 7) / 8];
        d.Boden = new float[d.Spalten * d.Zeilen];
        // S 0.84.0 (GU-45j, Aenderung unter 0,4 s): je Zeile unabhaengig (alles nur gelesen), daher gleichzeitig; die Bits danach
        var frei = new bool[d.Boden.Length];
        Parallel.For(0, d.Zeilen, z =>
        {
            for (var x = 0; x < d.Spalten; x++)
            {
                var i = (z * d.Spalten) + x;
                frei[i] = weg.IstFrei((x, z));
                var (mx, mz) = weg.Mitte((x, z));
                d.Boden[i] = szene.BodenHoehe((float)mx, (float)mz);
                // GP-33: die Figur steht auf der neuen obersten Schicht (Gehweg, Pflaster-Weg, Strasse ...), sonst auf dem Gelaende
                if (schichten?.Oben(new Vector2((float)mx, (float)mz)) is { } oben)
                {
                    d.Boden[i] = Math.Max(d.Boden[i], oben.Neu);
                }
            }
        });
        for (var i = 0; i < frei.Length; i++)
        {
            if (frei[i])
            {
                d.Frei[i / 8] |= (byte)(1 << (i % 8));
            }
        }
        // Startpunkt wie im Spiel: Stehplatz des Start-Orts, sonst Mitte der Haeuser
        if (szene.Ort(((IStadtSicht)stadt).StartOrt) is { } startOrt)
        {
            (d.StartX, d.StartZ) = (startOrt.StehX, startOrt.StehZ);
        }
        else
        {
            var mx0 = szene.Haeuser.Count > 0 ? szene.Haeuser.Average(h => (h.Min.X + h.Max.X) / 2) : szene.Breite / 2;
            var mz0 = szene.Haeuser.Count > 0 ? szene.Haeuser.Average(h => (h.Min.Z + h.Max.Z) / 2) : szene.Tiefe / 2;
            var (fx, fz) = weg.Mitte(weg.NaechsteFreie(mx0, mz0) ?? (0, 0));
            (d.StartX, d.StartZ) = ((float)fx, (float)fz);
        }
        // Tageslicht im Winter je 10 Spielminuten (Hell, Ton, Nacht, Himmel) wie Tageslicht.Fuer
        for (var m = 0; m < 1440; m += 10)
        {
            var t = Tageslicht.Fuer(m, jahreszeit);
            d.Tageslicht.Add([t.Hell, t.Ton.X, t.Ton.Y, t.Ton.Z, t.Nacht, t.Himmel.X, t.Himmel.Y, t.Himmel.Z]);
        }
        // Stadtteile (GP-10)
        foreach (var (k, mit, ohne, hm, ho) in kachelInfo)
        {
            var (kugelMitte, halb) = Nachlader.Kugel(grundlage, k);
            var fb = grundlage.FernBereiche.TryGetValue(k, out var b) ? b : (0, 0);
            d.Kacheln.Add(new Stadtdaten.Kachel(k.Spalte, k.Reihe, k.Min.X, k.Min.Y, k.Max.X, k.Max.Y, kugelMitte.X, kugelMitte.Y, kugelMitte.Z, halb,
                fb.Item1, fb.Item2, mit, ohne, hm, ho));
        }
        d.Nah = Ladeplan.Nah;
        d.NahWeg = Ladeplan.NahWeg;
        d.LadenMs = ladenMs;
        d.BauenMs = bauMs;
        d.Tuerplatten = teilbau is { Pruefen: false } ? "" : TuerplattenPruefen(szene);
        protokoll?.Invoke("Tuerplatten: " + d.Tuerplatten);
        d.GesamtMs = uhr.ElapsedMilliseconds;
        arbeit.Vorbereitet();
        return (d, arbeit);
    }

    /// <summary>
    /// S 0.83.0 (Weisung P12-1012, Teilbau): Vorrat des Godot-Werkzeugs zwischen zwei Rechnungen derselben Stadt. Unveraenderliches
    /// (Grafik, Festzeiten, Geschaefte) wird nur einmal gelesen, die Szene baut mit <see cref="StadtSzene.Vorrat"/> (unveraenderte
    /// Orte und Hausnetze aus dem letzten Bau). Das Ergebnis ist dasselbe wie ohne Vorrat (Teilbauprobe des Werkzeugs, Bytes je Netz
    /// gegen einen frischen Bau). Das Spiel rechnet ohne.
    /// </summary>
    public sealed class Teilbau
    {
        internal GrafikBibliothek? Basis;
        internal PyObjekt? Feste;
        internal PyObjekt? Geschaefte;
        internal GrundrisseBreit.Daten? Breit;
        private PyObjekt? _inhaltOhneKarte;

        /// <summary>Gegenprobe P12-1024 (nur Probe/Tests): die Karte nicht einsetzen (der Inhalt behaelt die Orte der ersten Rechnung).</summary>
        internal bool KarteAltFuerProbe { get; set; }

        private PyObjekt? _ersteKarte;

        /// <summary>
        /// P12-1024 B5: Spiel-Inhalt wie <c>SpielInhalt.Laden</c> mit der Karte <paramref name="karte"/> als "orte". Alles ausser der Karte
        /// wird nur einmal gelesen (<paramref name="ohneKarte"/>, "orte" dort leer); jede Rechnung bekommt davon eine eigene tiefe Kopie
        /// (die Rechnung haengt Moebel an und setzt Raeume ein) und die Karte an derselben Stelle wie beim Laden.
        /// </summary>
        internal PyObjekt InhaltMitKarte(byte[] karte, Func<PyObjekt> ohneKarte)
        {
            _inhaltOhneKarte ??= ohneKarte();
            var inhalt = (PyObjekt)Py.Kopie(_inhaltOhneKarte)!;
            var orte = Py.Lesen(karte);
            _ersteKarte ??= orte as PyObjekt;
            Py.Setzen(inhalt, "orte", KarteAltFuerProbe ? Py.Kopie(_ersteKarte) : orte);
            return inhalt;
        }
        private GrafikBibliothek? _letzte;

        /// <summary>P12-1049: Felder und Pruefsumme je Netz-Objekt des letzten Baus (nach Objekt, nicht nach Inhalt).</summary>
        internal Dictionary<Netz, (float[] E, int[] Ix, string Sha)> Felder = new(ReferenceEqualityComparer.Instance);

        public StadtSzene.Vorrat Szene { get; } = new();

        /// <summary>Vorrat der Schere (nur geaenderte Stadtteile neu schneiden).</summary>
        public Schere.Vorrat Schere { get; } = new();

        /// <summary>Pruefzeilen des Spiels rechnen (Abgesenkt, Tuerwege, Parks, Wege-Stoss, Tuerplatten); aus nach dem ersten Bau.</summary>
        public bool Pruefen { get; set; } = true;

        /// <summary>Hat <paramref name="neu"/> dieselben Modelle (gleiche Namen, gleiche Daten) wie die letzte Bibliothek, gilt die letzte.</summary>
        internal GrafikBibliothek GleicheGrafik(GrafikBibliothek neu)
        {
            if (_letzte is { } alt && !ReferenceEquals(alt, neu) && Gleich(alt, neu))
            {
                return alt;
            }
            _letzte = neu;
            return neu;
        }

        private static bool Gleich(GrafikBibliothek a, GrafikBibliothek b)
        {
            if (!ReferenceEquals(a.Stamm, b.Stamm) || a.Modelle.Count != b.Modelle.Count || a.Bloecke.Count != b.Bloecke.Count)
            {
                return false;
            }
            foreach (var (k, v) in a.Bloecke)
            {
                if (!b.Bloecke.TryGetValue(k, out var w) || w != v)
                {
                    return false;
                }
            }
            foreach (var m in a.Modelle)
            {
                if (b.Modell(m.Name) is not { } n)
                {
                    return false;
                }
                if (!ReferenceEquals(m, n) && !(m.Ecken.AsSpan().SequenceEqual(n.Ecken) && m.Farben.AsSpan().SequenceEqual(n.Farben)
                    && (m.EckFarben ?? []).AsSpan().SequenceEqual(n.EckFarben ?? [])))
                {
                    return false;
                }
            }
            return true;
        }
    }

    /// <summary>A 1.58.2: Pruefzeile "Bodenflicken": Stadtteile mit Flicken, Flaeche des Lochs (Boden unter den Schichten) und
    /// aller Flicken in Quadratmetern (soll gleich; Gegenprobe Schere.FlickenAltFuerProbe: Flicken 0).</summary>
    internal static string Flickenzeile(Schere.Zaehlung z)
    {
        var m2 = StadtSzene.Meter * StadtSzene.Meter;
        return string.Create(CultureInfo.InvariantCulture,
            $"Stadtteile {z.Flicken.Select(f => f.Nr).Distinct().Count()}, Loch {z.LochFlaeche / m2:0.00} m2, Flicken {z.FlickenFlaeche / m2:0.00} m2")
            // P12-1015 (Boden je Stadtteil): Stuecke, Ecken auf den Naehten, offene (T-Stoss, soll 0), Flaeche der obersten Platte als
            // Summe der Stuecke und als ein Stueck geschnitten (soll gleich auf 0,01 m2)
            + string.Create(CultureInfo.InvariantCulture,
                $"; Boden je Stadtteil: Stuecke {z.BodenStuecke}, Naht-Ecken {z.NahtEcken}, offen {z.NahtOffen}, Flaeche Stuecke {z.BodenStueckFlaeche / m2:0.00} m2, ganz {z.BodenGanzFlaeche / m2:0.00} m2")
            // P12-1042 (Nico: Boden unter dem Hang wegschneiden): Zellen des Gelaendes, innere Zellen, Bodendreiecke unter inneren
            // Zellen (soll 0; Gegenprobe Schere.HangAltFuerProbe) und unter dem ganzen Gelaende (Auskunft, der Rand behaelt den Boden)
            + (z.HangZellen < 0 ? "" : string.Create(CultureInfo.InvariantCulture,
                $"; Hang: Zellen {z.HangZellen}, innen {z.HangInnen}, Boden unter innen {z.HangBodenInnen}, unter Gelaende {z.HangBodenGanz}"));
    }

    /// <summary>A 1.57.1 (Sammelliste 561): Pruefzeile "Modelle": Dreiecke von Modellen im Hoehenband der Schichten und davon
    /// geschnittene, dazu die Modelle mit den meisten geschnittenen Dreiecken (nur wenn welche geschnitten wurden).</summary>
    internal static string Modellzeile(Schere.Zaehlung z) =>
        string.Create(CultureInfo.InvariantCulture, $"im Band {z.ModellBand}, geschnitten {z.ModellGeschnitten}")
        + (z.GeschnittenJeModell.Count == 0 ? "" : " (" + string.Join(", ", z.GeschnittenJeModell.OrderByDescending(k => k.Value).ThenBy(k => k.Key, StringComparer.Ordinal)
            .Take(12).Select(k => string.Create(CultureInfo.InvariantCulture, $"{k.Key} {k.Value}"))) + ")");

    /// <summary>A 1.67.1 (Sammelliste 617): Zahl der Gehwegfarben und wie viele davon Farben der Fest-Deko sind (soll 0; vorher faerbte
    /// ein Osterei auf Gehweghoehe alle Gehwege seines Stadtteils).</summary>
    internal static string Gehwegfarbenzeile(Schere.Zaehlung z, StadtSzene szene)
    {
        var fest = szene.Teile.Skip(szene.FestTeileVon).Select(t => t.Farbe).ToHashSet();
        return string.Create(CultureInfo.InvariantCulture, $"{z.GehwegFarben.Count}, davon Fest-Deko {z.GehwegFarben.Count(fest.Contains)}");
    }

    /// <summary>GP-33 Pruefung "nichts schwebt": je Art (Laternen, Ampelmasten, Haltestellen) wie viele auf einer absinkenden
    /// Schicht stehen (soll) und wie viele davon nach der Schere auf ihr stehen oder in den Boden reichen (ist: ein Ding mit Fuss
    /// hoechstens 30 cm entfernt und Unterkante hoechstens 1,5 mm ueber der neuen Schicht).</summary>
    internal static string Pruefen(StadtSzene szene, Schere.Schichten s, List<(Vector2 Fuss, float Unten)> fuesse)
    {
        var fehlt = new List<string>();
        string Art(string name, IEnumerable<Vector2> orte)
        {
            int soll = 0, ist = 0;
            foreach (var p in orte)
            {
                if (s.Oben(p) is { } o && o.Neu != o.Alt)
                {
                    soll++;
                    if (fuesse.Any(f => Vector2.DistanceSquared(f.Fuss, p) < 0.3f * 0.3f && f.Unten <= o.Neu + 0.0015f))
                    {
                        ist++;
                    }
                    else if (fehlt.Count < 12)
                    {
                        fehlt.Add(string.Create(CultureInfo.InvariantCulture, $"{name} bei {p.X:0.##},{p.Y:0.##}"));
                    }
                }
            }
            return string.Create(CultureInfo.InvariantCulture, $"{name} {soll}/{ist}");
        }
        var zeile = string.Join(", ", Art("Laternen", szene.Laternen.Select(l => l.Ort)), Art("Ampelmasten", szene.Ampeln.SelectMany(a => a.Masten).Select(m => m.Fuss)),
            Art("Haltestellen", szene.Haltestellen.SelectMany(h => new[] { h.Haeuschen, h.Schild })));
        return fehlt.Count == 0 ? zeile : zeile + "; nicht abgesenkt: " + string.Join("; ", fehlt);
    }

    /// <summary>A 1.56.1 (Weisungen GP-71/GP-72 Punkt 4, Nico-Fund Kaufhaus/Stellwerk): Fehlerart "Tuerplatte deckt Fenster". Je Tuer
    /// mit Platte (Tuerfeld der Engine) zaehlt die Engine die Abtastpunkte mit Fenster unter der Platte ausserhalb von Tuer samt Rahmen und
    /// die Punkte ueber der Unterkante des Obergeschosses; beides muss 0 sein. Gegenprobe: <see cref="Tuerfeld.PlatteAltFuerProbe"/>
    /// (Platte bis A 1.55.4) zeigt Fehler am Kaufhaus (Test <c>TuerplatteTests</c>, alle Orte).</summary>
    public static string TuerplattenPruefen(StadtSzene szene)
    {
        var mit = szene.Tueren.Where(t => t.Platte is not null).ToList();
        // GP-74/GP-81: alle Fehlerarten der Platte (Tuerfeld.Feld.Fehlerhaft), wie Test TuerplatteTests
        var fehler = mit.Where(t => t.Platte!.Value.Fehlerhaft)
            .Select(t => string.Create(CultureInfo.InvariantCulture, $"{t.Ort} (Fenster {t.Platte!.Value.Fenster}, ueber Obergeschoss {t.Platte!.Value.UeberObergeschoss}, Band angeschnitten {t.Platte!.Value.BandAngeschnitten}, Kante {t.Platte!.Value.Kante:0.000}, Stufe neben Vordach {t.Platte!.Value.StufeNeben:0.00}, ueber Modell {(t.Platte!.Value.UeberModell < 1f ? t.Platte!.Value.UeberModell.ToString("0.000", CultureInfo.InvariantCulture) : "-")})"))
            .ToList();
        var zeile = string.Create(CultureInfo.InvariantCulture, $"Tueren {szene.Tueren.Count}, mit Platte {mit.Count}, deckt Fenster {fehler.Count}");
        return fehler.Count == 0 ? zeile : zeile + "; Fehler: " + string.Join("; ", fehler);
    }

    /// <summary>GP-56 Fund 2 (Nico, Kaufhaus: Weg zur Tuer schief, mit Rinne): Fehlerart "Pflasterstueck am Boden". Nach der
    /// Schere liegt jedes Pflaster (Marke 10: Tuerwege, Fusswege, Gehweg) eine Bordsteinhoehe ueber dem Boden (an der Rampe vor
    /// einem Bahnuebergang dazwischen); ein Stueck auf Hoehe des Bodens ist ein Fehler. Jedes Fehlerstueck zaehlt bei der naechsten Tuer (Anfang ihres Wegs). Gegenprobe: mit
    /// <see cref="Schere.WegAltFuerProbe"/> (Regel bis A 1.55.2) muss die Zeile Fehler zeigen.</summary>
    public static string TuerwegePruefen(StadtSzene szene, Stadtdaten d)
    {
        const int Z = Lernplattform.Core.Spiel.Probe.Netz.Zahlen;
        var tueren = szene.Tueren.Select(t => t.WegAnfang).ToList();
        var fehlerTueren = new HashSet<int>();
        var stuecke = 0;
        var beispiele = new List<string>();
        foreach (var n in d.Netze.Where(n => n.Art is 12 or 13))
        {
            var e = n.Ecken;
            var ix = n.Indizes;
            for (var t = 0; t + 2 < ix.Length; t += 3)
            {
                int a = ix[t], b = ix[t + 1], c = ix[t + 2];
                var farbe = new Vector3(e[(a * Z) + 6], e[(a * Z) + 7], e[(a * Z) + 8]);
                var y = Math.Max(e[(a * Z) + 1], Math.Max(e[(b * Z) + 1], e[(c * Z) + 1]));
                if (e[(a * Z) + 4] <= 0.9f || !Schere.Pflaster(farbe) || y >= StadtSzene.Hoehe.Boden + 0.002f)
                {
                    continue;
                }
                stuecke++;
                var m = new Vector2((e[a * Z] + e[b * Z] + e[c * Z]) / 3f, (e[(a * Z) + 2] + e[(b * Z) + 2] + e[(c * Z) + 2]) / 3f);
                if (tueren.Count > 0)
                {
                    var nr = Enumerable.Range(0, tueren.Count).MinBy(i => Vector2.DistanceSquared(tueren[i], m));
                    if (fehlerTueren.Add(nr) && beispiele.Count < 8)
                    {
                        beispiele.Add(string.Create(CultureInfo.InvariantCulture, $"{szene.Tueren[nr].Ort} bei {m.X:0.##},{m.Y:0.##}"));
                    }
                }
            }
        }
        var zeile = string.Create(CultureInfo.InvariantCulture, $"Tueren {tueren.Count}, mit Fehler {fehlerTueren.Count}, Pflasterstuecke am Boden {stuecke}");
        return beispiele.Count == 0 ? zeile : zeile + "; Fehler: " + string.Join("; ", beispiele);
    }

    /// <summary>
    /// A 1.58.3 (Sammelliste 580, Nico: "Parkflaechen muessen exakt auf Hoehe des normalen Bodens liegen", keine Kante): ueber alle
    /// Parks der aktiven Stadt. Jede Oberseite mit der Marke der Wiese im Rechteck eines Parks (nach der Schere) liegt genau auf dem
    /// Boden; Fehler sind Stuecke darueber (bis zur Hoehe des Ufers) und Seitenflaechen mit der Marke der Wiese bis zur alten
    /// Parkhoehe (die alte Kante). Gegenprobe: mit <see cref="Schere.ParkAltFuerProbe"/> (Park auf seiner Hoehe wie bis A 1.58.2)
    /// muss die Zeile Fehler zeigen.
    /// </summary>
    public static string ParksPruefen(StadtSzene szene, Stadtdaten d)
    {
        const int Z = Lernplattform.Core.Spiel.Probe.Netz.Zahlen;
        var parks = szene.Parks;
        long oben = 0, darueber = 0, seiten = 0;
        var beispiele = new List<string>();
        foreach (var n in d.Netze.Where(n => n.Art is 12 or 13))
        {
            var e = n.Ecken;
            var ix = n.Indizes;
            for (var t = 0; t + 2 < ix.Length; t += 3)
            {
                int a = ix[t], b = ix[t + 1], c = ix[t + 2];
                if (!Schere.Wiese(new Vector3(e[(a * Z) + 6], e[(a * Z) + 7], e[(a * Z) + 8])))
                {
                    continue;
                }
                var m = new Vector2((e[a * Z] + e[b * Z] + e[c * Z]) / 3f, (e[(a * Z) + 2] + e[(b * Z) + 2] + e[(c * Z) + 2]) / 3f);
                var ymax = Math.Max(e[(a * Z) + 1], Math.Max(e[(b * Z) + 1], e[(c * Z) + 1]));
                var ymin = Math.Min(e[(a * Z) + 1], Math.Min(e[(b * Z) + 1], e[(c * Z) + 1]));
                // im Rechteck eines Parks oder an seinem Rand (Seiten liegen genau auf der Kante)
                var park = parks.Any(p => m.X >= p.X1 - 0.01f && m.X <= p.X2 + 0.01f && m.Y >= p.Z1 - 0.01f && m.Y <= p.Z2 + 0.01f);
                if (!park || ymax > StadtSzene.Hoehe.Ufer - 0.0005f)
                {
                    continue;
                }
                var flach = e[(a * Z) + 4] > 0.9f;
                if (flach)
                {
                    oben++;
                    if (ymax > StadtSzene.Hoehe.Boden + 0.0005f)
                    {
                        darueber++;
                        if (beispiele.Count < 6)
                        {
                            beispiele.Add(string.Create(CultureInfo.InvariantCulture, $"ueber dem Boden {(ymax - StadtSzene.Hoehe.Boden) * 200f:0.0} cm bei {m.X:0.##},{m.Y:0.##}"));
                        }
                    }
                }
                else if (ymax - ymin > 0.002f)
                {
                    seiten++;
                    if (beispiele.Count < 6)
                    {
                        beispiele.Add(string.Create(CultureInfo.InvariantCulture, $"Seite bei {m.X:0.##},{m.Y:0.##}"));
                    }
                }
            }
        }
        var zeile = string.Create(CultureInfo.InvariantCulture, $"Parks {parks.Count}, Flaechenstuecke {oben}, ueber dem Boden {darueber}, Seiten {seiten}");
        return beispiele.Count == 0 ? zeile : zeile + "; Fehler: " + string.Join("; ", beispiele);
    }

    /// <summary>Pruefsummen je Netz wie stadt1_pruefsummen.txt des Auslesers (SHA-256 der Ecken- und Indexbytes, Name), zum
    /// Vergleich "bytegleich" mit der Probe.</summary>
    public static string Pruefsummen(Stadtdaten d)
    {
        var s = new StringBuilder();
        foreach (var n in d.Netze)
        {
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            sha.AppendData(MemoryMarshal.AsBytes(n.Ecken.AsSpan()));
            sha.AppendData(MemoryMarshal.AsBytes(n.Indizes.AsSpan()));
            s.Append(Convert.ToHexString(sha.GetHashAndReset())).Append(' ').Append(n.Name).Append('\n');
        }
        return s.ToString();
    }
}

/// <summary>
/// GU-15 Schritt 3 (Nachladen, Weisung GU-23): Schnitt der Stadtteile nach <see cref="StadtRechnen.Vorbereiten"/>. Jeder Stadtteil
/// wird mit den Netzen seiner 8 Nachbarn geschnitten (<see cref="Schere.Teilbau"/>), unabhaengig von allen anderen (darf parallel und
/// im Hintergrund laufen); <see cref="Einsetzen"/> legt das Ergebnis in die Netze der Stadt (nur ein Strang zugleich). Ein Netz, das
/// zwei Stadtteile teilen (gleiche Bytes, z. B. leere Stadtteile der Testkarte), schneidet nur der erste (wie der ganze Bau).
/// </summary>
public sealed class Nachladen
{
    /// <summary>Ergebnis eines Stadtteils: Nummer in <see cref="Stadtdaten.Kacheln"/>, geschnittene Netze (Nummer in
    /// <see cref="Stadtdaten.Netze"/>), Zaehlung fuer die Pruefzeilen, Dauer.</summary>
    public sealed record Teil(int Kachel, List<(int Nr, float[] Ecken, int[] Indizes)> Netze, Schere.Zaehlung Zaehlung, double Ms);

    /// <summary>GU-15 Schritt 5: Stadtteile aus dem Zwischenspeicher lesen statt schneiden (zweiter Start).</summary>
    public static Nachladen AusSpeicher(Stadtdaten d, Func<int, List<(int Nr, float[] Ecken, int[] Indizes)>?> lesen)
    {
        var n = new Nachladen { D = d, Schere = true, Leser = lesen };
        n.Vorbereitet();
        return n;
    }

    /// <summary>Gesetzt: die Stadtteile kommen aus dem Zwischenspeicher (keine Pruefzeilen, kein Schreiben).</summary>
    public Func<int, List<(int Nr, float[] Ecken, int[] Indizes)>?>? Leser { get; private init; }

    internal StadtSzene Szene = null!;
    internal Stadtdaten D = null!;
    internal bool Schere, Stellen, GleisDa;
    internal List<(string Name, int Art, float[] Ecken, int[] Indizes)> Eingang = [];
    internal Schere.Modelle? Modelle;
    internal Schere.Schichten? Schichten;
    internal Schere.Zaehlung? Grund;

    /// <summary>S 0.83.0 (P12-1012): Teilbau des Werkzeugs: die ganze Stadt ist schon geschnitten (Zaehlung des ganzen Baus).</summary>
    internal Schere.Zaehlung? Ganz;

    /// <summary>P12-1012: im Teilbau nach einer Aenderung keine Pruefzeilen (das Bild bleibt gleich; das Oeffnen rechnet sie).</summary>
    internal bool OhnePruefzeilen;
    private int[][] _eigene = [];
    private int[][] _nachbarNetze = [];
    private Schere.Zaehlung?[] _zaehlung = [];
    private bool[] _da = [];
    private int _fehlen;

    /// <summary>Zahl der Stadtteile.</summary>
    public int Anzahl => D.Kacheln.Count;

    /// <summary>Ist der Stadtteil eingesetzt?</summary>
    public bool Da(int kachel) => _da[kachel];

    /// <summary>Sind alle Stadtteile eingesetzt?</summary>
    public bool AlleDa => _fehlen == 0;

    internal void Vorbereitet()
    {
        var n = D.Kacheln.Count;
        _eigene = new int[n][];
        _nachbarNetze = new int[n][];
        _zaehlung = new Schere.Zaehlung?[n];
        _da = new bool[n];
        _fehlen = n;
        var besitzer = new Dictionary<int, int>();
        for (var k = 0; k < n; k++)
        {
            var kk = D.Kacheln[k];
            var eigene = new List<int>();
            foreach (var nr in (int[])[kk.FestMit, kk.FestOhne])
            {
                if (besitzer.TryAdd(nr, k))
                {
                    eigene.Add(nr);
                }
            }
            _eigene[k] = [.. eigene];
        }
        for (var k = 0; k < n; k++)
        {
            var kk = D.Kacheln[k];
            _nachbarNetze[k] = [.. D.Kacheln.Where(x => Math.Abs(x.Spalte - kk.Spalte) <= 1 && Math.Abs(x.Reihe - kk.Reihe) <= 1)
                .SelectMany(x => (int[])[x.FestMit, x.FestOhne]).Distinct().Order()];
        }
        if (!Schere || Ganz is not null)
        {
            // ohne Schere (Gegenprobe --ohne-schere) oder im Teilbau des Werkzeugs (ganze Stadt geschnitten) sind die Stadtteile fertig
            for (var k = 0; k < n; k++)
            {
                _da[k] = true;
                _zaehlung[k] = k == 0 && Ganz is not null ? Ganz : new Schere.Zaehlung();
            }
            _fehlen = 0;
        }
    }

    /// <summary>Schneidet einen Stadtteil (liest nur, darf parallel laufen).</summary>
    public Teil Schneiden(int kachel)
    {
        if (Ganz is not null)
        {
            // Teilbau des Werkzeugs: schon im ganzen Bau geschnitten
            return new Teil(kachel, [], _zaehlung[kachel] ?? new Schere.Zaehlung(), 0);
        }
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        if (Leser is not null)
        {
            var gelesen = Leser(kachel) ?? throw new InvalidDataException("Stadtteil " + kachel + " im Zwischenspeicher fehlt oder ist kaputt");
            return new Teil(kachel, gelesen, new Schere.Zaehlung(), uhr.Elapsed.TotalMilliseconds);
        }
        if (!Schere || _eigene[kachel].Length == 0)
        {
            return new Teil(kachel, [], new Schere.Zaehlung(), 0);
        }
        var satzNr = _nachbarNetze[kachel];
        var satz = satzNr.Select(i => Eingang[i]).ToList();
        var nur = new HashSet<int>();
        for (var i = 0; i < satzNr.Length; i++)
        {
            if (_eigene[kachel].Contains(satzNr[i]))
            {
                nur.Add(i);
            }
        }
        var (neu, _, z) = Lernplattform.GodotEngine.Schere.Bauen(satz, Stellen, null, Modelle, teil: new Schere.Teilbau(nur, GleisDa));
        var netze = neu.Select(r => (satzNr[r.Nr], r.Ecken, MemoryMarshal.Cast<uint, int>(r.Indizes.AsSpan()).ToArray())).ToList();
        return new Teil(kachel, netze, z, uhr.Elapsed.TotalMilliseconds);
    }

    /// <summary>Setzt den Schnitt eines Stadtteils in die Netze der Stadt (nur ein Strang zugleich).</summary>
    public void Einsetzen(Teil t)
    {
        foreach (var (nr, e, ix) in t.Netze)
        {
            D.Netze[nr] = D.Netze[nr] with { Ecken = e, Indizes = ix };
        }
        _zaehlung[t.Kachel] = t.Zaehlung;
        if (!_da[t.Kachel])
        {
            _da[t.Kachel] = true;
            _fehlen--;
        }
    }

    /// <summary>Zaehlung aller Stadtteile in der Reihenfolge ihrer Netze (wie der Bau der ganzen Stadt).</summary>
    private Schere.Zaehlung Summe()
    {
        var s = new Schere.Zaehlung();
        foreach (var z in _zaehlung)
        {
            if (z is null)
            {
                continue;
            }
            s.Dinge += z.Dinge;
            s.Abgesenkt += z.Abgesenkt;
            s.ModellBand += z.ModellBand;
            s.ModellGeschnitten += z.ModellGeschnitten;
            s.GehwegFarben.UnionWith(z.GehwegFarben);
            foreach (var (name, zahl) in z.GeschnittenJeModell)
            {
                s.GeschnittenJeModell[name] = s.GeschnittenJeModell.GetValueOrDefault(name) + zahl;
            }
            s.Fuesse[12].AddRange(z.Fuesse[12]);
            s.Fuesse[13].AddRange(z.Fuesse[13]);
        }
        return s;
    }

    /// <summary>
    /// Nach dem letzten Stadtteil: Pruefzeile "Modelle" und die Pruefzeilen (Abgesenkt, Tuerwege, Parks, Wege-Stoss; lesen alle
    /// Stadtteile), sofort oder als Arbeit fuer <paramref name="pruefenSpaeter"/> (GU-15 Schritt 1).
    /// </summary>
    public void Abschliessen(Action<string>? protokoll, Action<Action>? pruefenSpaeter)
    {
        if (!AlleDa)
        {
            throw new InvalidOperationException("Nachladen.Abschliessen: noch nicht alle Stadtteile geschnitten");
        }
        if (!Schere || !Stellen || Schichten is not { } sch || OhnePruefzeilen)
        {
            return;
        }
        var zaehlung = Summe();
        var d = D;
        var szene = Szene;
        // A 1.57.1: Pruefzeile "Modelle" (soll: im Band > 0, geschnitten 0; Gegenprobe Schere.HerkunftAltFuerProbe)
        d.Modelle = StadtRechnen.Modellzeile(zaehlung);
        protokoll?.Invoke("Modelle: " + d.Modelle);
        protokoll?.Invoke("Gehwegfarben: " + StadtRechnen.Gehwegfarbenzeile(zaehlung, szene));
        // GU-15 Schritt 1: die Pruefzeilen lesen nur die fertigen Netze der Stadtteile (Art 12/13) und die Szene
        var fuesse = zaehlung.Fuesse[13];
        var grund = Grund!;
        var eingang = Eingang;
        var modelle = Modelle;
        void Pruefzeilen()
        {
            // GU-15 Schritt 3: Pruefwerte der ganzen Bodenplatte (vorher im Start, ueber 10 s bei der Testkarte) hier
            if (double.IsNaN(grund.BodenGanzFlaeche))
            {
                Lernplattform.GodotEngine.Schere.BodenPruefwerte(eingang, modelle, grund);
            }
            d.Bodenflicken = StadtRechnen.Flickenzeile(grund);
            protokoll?.Invoke("Bodenflicken: " + d.Bodenflicken);
            d.Abgesenkt = StadtRechnen.Pruefen(szene, sch, fuesse);
            protokoll?.Invoke("Abgesenkt (soll/ist): " + d.Abgesenkt);
            d.Tuerwege = StadtRechnen.TuerwegePruefen(szene, d);
            protokoll?.Invoke("Tuerwege: " + d.Tuerwege);
            // A 1.58.3 (Sammelliste 580): Parks genau auf Bodenhoehe, ohne Seiten (Gegenprobe Schere.ParkAltFuerProbe)
            d.Parks = StadtRechnen.ParksPruefen(szene, d);
            protokoll?.Invoke("Parks: " + d.Parks);
            // P12-1042 Punkt 2 (Nico): Baeume und Dinge am Gelaende duerfen tief im Hang stecken; Fehler nur, wenn eine Kante in den
            // Hang hineingeht und an anderer Stelle sichtbar wieder herauskommt (soll 0). Steht in der Zeile Bodenflicken (Zwischenspeicher).
            if (szene.Gelaende is { } gel)
            {
                var hp = HangPruefung.Pruefen(gel, d.Netze.Where(n => n.Art is 12 or 1).Select(n => (n.Ecken, n.Indizes)));
                d.Bodenflicken += string.Create(CultureInfo.InvariantCulture,
                    $"; Hang-Dinge: Kanten am Gelaende {hp.KantenAmGelaende}, im Hang {hp.KantenImHang}, rein und wieder raus {hp.KantenReinRaus}")
                    + (hp.Beispiele.Count == 0 ? "" : " (" + string.Join("; ", hp.Beispiele.Select(b => string.Create(CultureInfo.InvariantCulture, $"{b.X:0.##},{b.Y:0.###},{b.Z:0.##}"))) + ")");
                protokoll?.Invoke("Bodenflicken: " + d.Bodenflicken);
            }
            // GP-72: Wege-Stoesse (Strich, Spalt, Stufe); ganze Liste nur auf Wunsch (GP_WEGESTOSS_LISTE = Datei)
            var (stoss, stoesse) = WegeStoss.Pruefen(szene, d);
            d.WegeStoss = stoss;
            protokoll?.Invoke("Wege-Stoss: " + d.WegeStoss);
            if (Environment.GetEnvironmentVariable("GP_WEGESTOSS_LISTE") is { Length: > 0 } liste)
            {
                File.WriteAllText(liste, WegeStoss.Liste(stoesse));
            }
        }
        if (pruefenSpaeter is null)
        {
            Pruefzeilen();
        }
        else
        {
            pruefenSpaeter(Pruefzeilen);
        }
    }

    /// <summary>
    /// GU-15 Schritt 2/3, Probe: (1) jeder Stadtteil einzeln mit Nachbarn gegen den Bau der ganzen Stadt (<see cref="Schere.TeilbauPruefen"/>),
    /// (2) der Weg des Spiels (Boden aus der Grundlage + Stadtteile aus <see cref="Schneiden"/>) gegen den Bau der ganzen Stadt in einem
    /// Stueck: Boden, jedes Stadtteil-Netz und jeder Flicken bitgleich.
    /// </summary>
    public string TeilbauPruefen()
    {
        var (ganz, _, z) = Lernplattform.GodotEngine.Schere.Bauen(Eingang, Stellen, null, Modelle);
        var einzeln = Lernplattform.GodotEngine.Schere.TeilbauPruefen(Eingang, Stellen, Modelle, ganz, z);
        int gleich = 0, alle = 0;
        var abweichend = new List<string>();
        foreach (var r in ganz)
        {
            alle++;
            var n = D.Netze[r.Nr];
            if (n.Ecken.AsSpan().SequenceEqual(r.Ecken) && MemoryMarshal.Cast<int, uint>(n.Indizes.AsSpan()).SequenceEqual(r.Indizes))
            {
                gleich++;
            }
            else
            {
                abweichend.Add(n.Name);
            }
        }
        var flicken = D.Netze.Where(n => n.Art == 24).ToList();
        var flickenGleich = flicken.Count == z.Flicken.Count && flicken.Zip(z.Flicken).All(p => p.First.Ecken.AsSpan().SequenceEqual(p.Second.Ecken)
            && MemoryMarshal.Cast<int, uint>(p.First.Indizes.AsSpan()).SequenceEqual(p.Second.Indizes));
        var ok = abweichend.Count == 0 && flickenGleich && alle > 0;
        return einzeln + string.Create(CultureInfo.InvariantCulture,
            $"; Spiel-Weg {(ok ? "gleich" : "FEHLER")}: Netze {gleich}/{alle}, Flicken {(flickenGleich ? "gleich" : "FEHLER")} {flicken.Count}/{z.Flicken.Count}")
            + (abweichend.Count > 0 ? ", abweichend: " + string.Join(" ", abweichend.Take(12)) : "");
    }
}
