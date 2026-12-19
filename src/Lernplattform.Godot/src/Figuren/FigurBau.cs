// A 1.62.0 (Weisung P12-861, Schritt E1): Bau-Werkzeug der Figurteile. Laeuft nur beim Bau am Rechner, nie im Spiel:
//   Godot --headless --path src/Lernplattform.Godot -- --figuren-bauen <quellen> <ziel>
// <quellen> (nie im Repo): ubc/ (Quaternius "Universal Base Characters[Standard]"), mco/ ("Modular Character Outfits -
// Fantasy[Standard]"), ual1/UAL1_RM.glb (Universal Animation Library Source, von Nico gekauft, CC0; Rohdatei nie ins Repo),
// alltag/<Male|Female>/<W>_Alltag2.gltf (eigene Alltagskleidung, Werkzeug mach_kleid2.py). Schreibt fertige glb nach <ziel>:
//   koerper_<k>.glb       Skelett, Augen, Augenbrauen, Haut je Kleidung (Haut_<kleidung>, Haut-Schnitt P12-852/855) + Fernfassung
//   kleidung_<k>_<n>.glb  Kleidung unveraendert (Peasant, Ranger) bzw. eigene Alltagskleidung + Fernfassung
//   frisur_<k>_<f>.glb    Frisur (Haar) und Kapuzen-Fassung (Haar_kapuze, P12-858) + Fernfassung
//   bewegungen.glb        die Bewegungen des Spiels aus UAL1 (unveraendert, nur ausgewaehlt; ohne Netz)
//   fusshoehe.json        Hoehe je Bewegung und Bild, damit der tiefste Ballen wie beim UAL-Original steht (P12-851 a)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public sealed class FigurBau
{
    private readonly Node _wurzel;
    private readonly string _q, _ziel;
    private readonly StringBuilder _bericht = new();

    /// <summary>Teil 25: gemerkte Umrisse der Sohle (Schluessel "koerper kleidung netz", Wert JSON des Umrisses).</summary>
    private readonly Dictionary<string, string> _umriss = new(StringComparer.Ordinal);

    private FigurBau(Node wurzel, string quellen, string ziel, string? nur = null, string? gegenprobe = null)
    {
        _gegenprobe = gegenprobe ?? "";
        _wurzel = wurzel;
        _q = quellen.TrimEnd('/') + "/";
        _ziel = ziel.TrimEnd('/') + "/";
        _nur = nur is null ? null : new HashSet<string>(nur.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), StringComparer.Ordinal);
    }

    /// <summary>Teil 25: Datei der gemerkten Umrisse schreiben (mit Pruefsumme der fertigen glb). Teilbau: Eintraege der nicht gebauten
    /// Kleidungen bleiben aus der Datei des letzten Baus.</summary>
    private void UmrissSchreiben()
    {
        var pfad = _ziel + FigurSchuhRand.UmrissDatei;
        var alle = new Dictionary<string, (string Sha, string Umriss)>(StringComparer.Ordinal);
        if (_nur is not null && System.IO.File.Exists(pfad))
        {
            foreach (var (key, e) in FigurSchuhRand.DateiLesen(System.IO.File.ReadAllText(pfad)))
            {
                var t = key.Split(' ');
                if (!BautKleidung(t[0], t[1])) { alle[key] = (e.Sha, e.Json); }
            }
        }
        foreach (var (key, json) in _umriss)
        {
            var t = key.Split(' ');
            var sha = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.IO.File.ReadAllBytes(_ziel + $"kleidung_{t[0]}_{t[1]}.glb")));
            alle[key] = (sha, json);
        }
        System.IO.File.WriteAllText(pfad, FigurSchuhRand.DateiJson(alle));
        Melde($"datei {FigurSchuhRand.UmrissDatei} schuhe {alle.Count}");
    }

    // ---------- Teilbau (A 1.65.0, Weisung P12-937 / B2P-44 Baustein 3) ----------
    // --figuren-bauen <quellen> <ziel> --nur <liste>: nur die genannten Teile neu bauen, alles andere bleibt aus dem letzten vollen Bau
    // in <ziel> stehen. Liste (Komma): kleidung:<koerper>:<kleidung> (Kleidung und die Haut dazu; koerper_<k>.glb wird mit den Haut-
    // Netzen der anderen Kleidungen aus dem Zwischenspeicher <ziel>/zwischen/ neu geschrieben) und frisur:<koerper>:<frisur>.
    // Bewegungen und Fusshoehen baut nur der volle Bau. Der Teilbau schreibt bau_bericht_teil.txt; einchecken darf man nur den vollen
    // Bau (jede Meldung: voller Bau und volle Pruefung). Abnahme: der Teilbau gibt dieselben Bytes wie der volle Bau (FigurTeilbauProbe).
    private readonly HashSet<string>? _nur;

    /// <summary>Gegenprobe der Naht-Pruefung (--gegenprobe naht-je-flaeche: Saum je Teilflaeche glaetten wie bis zum Fund 14.12.).</summary>
    private readonly string _gegenprobe;

    private bool NahtGegenprobe => _gegenprobe == "naht-je-flaeche";

    /// <summary>Naht-Pruefung nach einem Bauschritt (FigurNaht): Zeile im Bericht, rot ueber der Grenze.</summary>
    private void NahtMelden(FigurNaht naht, List<MeshInstance3D> outfit, string k, string kleidung, string schritt)
    {
        var (mm, w, offen, wo) = naht.Messen(outfit);
        Melde(string.Create(CultureInfo.InvariantCulture, $"  naht {k} {kleidung} nach {schritt}: naehte {naht.Anzahl} offen {offen} max {mm:0.000} mm gewicht {w:0.0000} {(offen > 0 ? "ROT bei " + wo : "ok")}"));
    }

    private bool BautKleidung(string k, string kl) => _nur is null || _nur.Contains($"kleidung:{k}:{kl}");

    private bool BautFrisur(string k, string f) => _nur is null || _nur.Contains($"frisur:{k}:{f}");

    private bool BautKoerper(string k) => _nur is null || FigurTabelle.KleidungenVon(k).Any(kl => BautKleidung(k, kl));

    private string Zwischen(string k, string kl) => _ziel + $"zwischen/haut_{k}_{kl}.res";

    private string UbcDir => _q + "ubc/Universal Base Characters[Standard]/";
    private string OutfitDir => _q + "mco/Modular Character Outfits - Fantasy[Standard]/Exports/glTF (Godot-Unreal)/Outfits/";
    private string HaarDir => UbcDir + "Hairstyles/Rigged to Head Bone/glTF (Godot -Unreal)/";

    private string OutfitDatei(string w, string kleidung) => kleidung switch
    {
        "alltag" => _q + $"alltag/{w}/{w}_Alltag2.gltf",
        "peasant" => OutfitDir + $"{w}_Peasant.gltf",
        "ranger" => OutfitDir + $"{w}_Ranger.gltf",
        _ when FigurTabelle.IstKw(kleidung) => _q + $"kw/{w}_{FigurTabelle.KwName(kleidung)}_Neutral.gltf",
        _ => throw new ArgumentException(kleidung),
    };

    public static void Ausfuehren(Node wurzel, string quellen, string ziel, string? nur = null, string? gegenprobe = null)
    {
        var b = new FigurBau(wurzel, quellen, ziel, nur, gegenprobe);
        System.IO.Directory.CreateDirectory(ziel);
        System.IO.Directory.CreateDirectory(b._ziel + "zwischen");
        foreach (var (k, w) in FigurTabelle.Koerper)
        {
            b.Koerper(k, w);
        }
        b._ual?.Free();
        if (b._nur is null) { b.Bewegungen(); }
        b.UmrissSchreiben();
        System.IO.File.WriteAllText(b._ziel + (b._nur is null ? "bau_bericht.txt" : "bau_bericht_teil.txt"), b._bericht.ToString());
        GD.Print(b._nur is null ? "FIGURBAU fertig" : "FIGURBAU teilbau fertig: " + string.Join(",", b._nur.Order(StringComparer.Ordinal)));
    }

    /// <summary>A 1.66.0 (P12-983): --figuren-saumform <quellen> <datei>: Saum-Ecken jeder Kleidung in der Datei-Form (Quelle vor dem
    /// Anpasser, Ruhehaltung) nach saum_form.json schreiben (FigurBuendchenPruefung.FormWerte). Die Pruefung "Zacke am Saum" zaehlt eine
    /// Ecke nur, soweit sie ueber dieselbe Ecke dieser Datei hinausgeht. Baut nichts um; die Datei liegt im Figurenordner neben den glb.
    /// A 1.66.0 Teil 15: daneben arm_haut.json (nackter Arm je Koerper, FigurAermelWeitePruefung).</summary>
    public static void SaumForm(Node wurzel, string quellen, string datei)
    {
        var b = new FigurBau(wurzel, quellen, System.IO.Path.GetTempPath());
        // P12-991: Bewegungen des Spiels aus der Quelle (wie der Bau) fuer die groesste Absenkung je Saum-Ecke der Datei-Form
        var bew = Lade(b._q + "ual1/UAL1_RM.glb");
        var ap = bew.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        var sb = new StringBuilder("{\"kleidung\":{");
        var erste = true;
        var arm = new StringBuilder("{");
        foreach (var (k, w) in FigurTabelle.Koerper)
        {
            var ubcDatei = b.UbcDir + $"Base Characters/Godot - UE/Superhero_{w}_FullBody.gltf";
            // A 1.66.0 Teil 15 (Nico-Fund Aermel steht ab, P12-992): nackter Arm des Koerpers (Quelle, Ruhe) fuer FigurAermelWeitePruefung
            var s0 = Lade(ubcDatei);
            arm.Append(arm.Length == 1 ? "" : ",").Append('"').Append(k).Append("\":").Append(FigurAermelWeitePruefung.ArmJson(Skelett(s0), Netze(s0).First(m => FigurNetz.IstKoerper(m.Name))));
            s0.Free();
            foreach (var kleidung in FigurTabelle.KleidungenVon(k))
            {
                var s = Lade(ubcDatei);
                var sk = Skelett(s);
                var teile = Anhaengen(sk, b.OutfitDatei(w, kleidung));
                var werte = FigurBuendchenPruefung.FormWerte(sk, teile);
                // Bewegt: das Skelett braucht den Baum, sonst bleibt die globale Knochenlage auf Ruhe stehen
                wurzel.AddChild(s);
                foreach (var (x, y) in FigurBuendchenPruefung.FormAbsenkung(sk, teile, ap)) { werte[x] = y; }
                wurzel.RemoveChild(s);
                sb.Append(erste ? "" : ",").Append('"').Append(k).Append('_').Append(kleidung).Append("\":{");
                sb.Append(string.Join(",", werte.Select(x => string.Create(CultureInfo.InvariantCulture, $"\"{x.Key}\":{x.Value:0.000000}"))));
                sb.Append('}');
                erste = false;
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURBAU saumform {k} {kleidung}: ecken {werte.Count} max {(werte.Count > 0 ? werte.Values.Max() * 1000 : 0):0.0} mm"));
                s.Free();
            }
        }
        bew.Free();
        sb.Append("}}\n");
        System.IO.File.WriteAllText(datei, sb.ToString());
        GD.Print("FIGURBAU saumform fertig: " + datei);
        var armDatei = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(datei)) ?? ".", FigurAermelWeitePruefung.Datei);
        System.IO.File.WriteAllText(armDatei, arm.Append("}\n").ToString());
        GD.Print("FIGURBAU armhaut fertig: " + armDatei);
    }

    private void Melde(string s)
    {
        GD.Print("FIGURBAU " + s);
        _bericht.AppendLine(s);
    }

    private static Node3D Lade(string datei)
    {
        var d = new GltfDocument();
        var st = new GltfState();
        var e = d.AppendFromFile(datei, st);
        if (e != Error.Ok) { throw new InvalidOperationException($"glTF {datei}: {e}"); }
        return (Node3D)d.GenerateScene(st);
    }

    private static Skeleton3D Skelett(Node n) => n.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();

    private static List<MeshInstance3D> Netze(Node n) => [.. n.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()];

    /// <summary>Netze einer Datei mit demselben Skelett (Bindung nach Knochennamen) an das Skelett <paramref name="sk"/> haengen.</summary>
    private static List<MeshInstance3D> Anhaengen(Skeleton3D sk, string datei)
    {
        var h = Lade(datei);
        var hsk = Skelett(h);
        var r = new List<MeshInstance3D>();
        foreach (var m in Netze(h))
        {
            var alt = m.Skin;
            var neu = new Skin();
            for (var i = 0; i < alt.GetBindCount(); i++)
            {
                var n = alt.GetBindName(i).ToString();
                if (n == "") { n = hsk.GetBoneName(alt.GetBindBone(i)); }
                neu.AddNamedBind(n, alt.GetBindPose(i));
            }
            m.GetParent().RemoveChild(m);
            sk.AddChild(m);
            m.Skin = neu;
            m.Skeleton = new NodePath("..");
            m.Transform = Transform3D.Identity;
            r.Add(m);
        }
        h.Free();
        return r;
    }

    private void Koerper(string k, string w)
    {
        var ubcDatei = UbcDir + $"Base Characters/Godot - UE/Superhero_{w}_FullBody.gltf";
        if (!BautKoerper(k))
        {
            foreach (var (frisur, datei) in FigurTabelle.Frisuren(k).Where(f => BautFrisur(k, f.Item1))) { Frisur(k, w, ubcDatei, frisur, datei); }
            return;
        }
        var teile = new List<(string Name, Mesh Netz, Skin Skin)>();
        // Augen und Augenbrauen bleiben unveraendert; Haut je Kleidung geschnitten
        {
            var s = Lade(ubcDatei);
            var sk = Skelett(s);
            var hoehe = Netze(s).Max(m => m.GetAabb().Size.Y);
            _hoehe[k] = hoehe;
            Melde(string.Create(CultureInfo.InvariantCulture, $"koerper {k} ({w}) knochen {sk.GetBoneCount()} hoehe {hoehe:0.0000} m"));
            foreach (var m in Netze(s).Where(m => !FigurNetz.IstKoerper(m.Name)))
            {
                teile.Add((m.Name.ToString(), m.Mesh, m.Skin));
                Melde($"  teil {m.Name} dreiecke {FigurNetz.Dreiecke(m.Mesh)}");
            }
            s.Free();
        }
        foreach (var kleidung in FigurTabelle.KleidungenVon(k))
        {
            if (!BautKleidung(k, kleidung))
            {
                // Teilbau: Haut dieser Kleidung aus dem Zwischenspeicher des letzten vollen Baus (Skin wie beim Bau aus der Quelle)
                var z = Lade(ubcDatei);
                var zskin = Netze(z).First(m => FigurNetz.IstKoerper(m.Name)).Skin;
                var alt = ResourceLoader.Load<ArrayMesh>(Zwischen(k, kleidung), "", ResourceLoader.CacheMode.Ignore)
                    ?? throw new InvalidOperationException($"Teilbau: {Zwischen(k, kleidung)} fehlt (erst einmal voll bauen)");
                teile.Add(($"Haut_{kleidung}", alt, zskin));
                Melde($"  haut {kleidung} aus dem Zwischenspeicher dreiecke {FigurNetz.Dreiecke(alt)}");
                z.Free();
                continue;
            }
            var s = Lade(ubcDatei);
            var sk = Skelett(s);
            var outfit = Anhaengen(sk, OutfitDatei(w, kleidung));
            var naht = FigurNaht.Erfassen(outfit);
            var bed = outfit.Where(m => FigurNetz.IstKopfbedeckung(m.Name)).ToList();
            var koerper = Netze(s).First(m => FigurNetz.IstKoerper(m.Name));
            HautTon(k, sk, koerper);
            // A 1.66.0 Teil 15 (Nico-Fund Aermel steht ab): abstehende Aermel der Quelle zuerst an den Arm ziehen (FigurAermelWeitePruefung.Enger)
            FigurAermelWeitePruefung.Enger(sk, outfit, koerper, kleidung, Melde);
            // A 1.66.0 Teil 16 (Nico 21:36 MEZ, Entwurf B): Hose des Hosenanzugs ab Mitte Oberschenkel fest enger (FigurHoseEnger)
            var hoseQuelle = FigurHoseEnger.Enger(sk, outfit, koerper, kleidung, FigurStrumpf.Traegt(k, kleidung) && !StrumpfAus, Melde);
            // A 1.65.0 (P12-939 Punkt 3, Nico-Fund Huefte): Gesaess des Koerpers weich vom Becken zum Oberschenkel, Hosen an der Huefte
            // mit den Gewichten des Koerpers (Baustein 1a des Kleidungs-Anpassers, FigurGesaess)
            var gesaessQuelle = new Dictionary<MeshInstance3D, Mesh> { [koerper] = koerper.Mesh };
            var gesaessK = FigurGesaess.KoerperGewichte(sk, koerper);
            var hosen = outfit.Where(m => FigurGesaess.IstHose(m.Name)).ToList();
            foreach (var hm in hosen) { gesaessQuelle[hm] = hm.Mesh; }
            // A 1.65.0 Teil 10 (Weisung P12-956 T1-T4): Schritt der Hose an den Schritt des Koerpers heben (FigurSchritt), vor den Gewichten
            var (sv, sn, sz, se) = FigurSchritt.Heben(sk, koerper, hosen);
            Melde(string.Create(CultureInfo.InvariantCulture, $"  schritt heben {k} {kleidung}: mitte ab {sv:0.000} -> {sn:0.000} m (ziel {sz:0.000}), ecken {se}"));
            var gesaessH = hosen.Sum(hm => FigurGesaess.HoseGewichte(sk, koerper, hm));
            // A 1.65.0 (P12-956 T1-T4): Schritt-Mitte mit den Gewichten der Koerper-Mitte
            // A 1.66.0 Teil 11 (Fund Pruefbilder 2 auf zg: "Stoff ueberlappt sich selbst" stieg bei Frau Ranger 360 -> 800 Stellen, mit
            // B2VSCHRITTGEW=aus wieder 360): nur wo das Heben einen Schritt-Lappen gefunden hat; Hosen, deren Beine schon getrennt sind
            // (Ranger, Bauer, Frau Alltag), behalten ihre Gewichte an der Mitte
            var schrittG = se > 0 ? FigurSchritt.MitteGewichte(sk, koerper, hosen) : 0;
            Melde($"  schritt gewichte {k} {kleidung}: ecken {schrittG}");
            Melde($"  gesaess {kleidung}: koerper-ecken {gesaessK}, hosen-ecken {gesaessH} ({string.Join(",", hosen.Select(x => x.Name))})");
            if (ObenGewichteVomKoerper)
            {
                // A 1.65.0 (Kleidungs-Anpasser Baustein 1a, Versuch): auch die Teile ueber der Hose (Pullover, Hemd, Jacke) bekommen an der
                // Huefte die Gewichte des Koerpers wie die Hose, damit beide Schichten in Bewegung gleich laufen (Fund 15.12.: seit die
                // Hose Koerper-Gewichte hat, stach die Jeans bei Frau Alltag in 58 statt 35 Bildern durch den Pullover)
                // Rock und Kleid nicht (sie sollen nicht wie eine Hose den Beinen folgen)
                var oben = outfit.Where(m => !FigurGesaess.IstHose(m.Name) && !IstSchuh(m.Name.ToString()) && !FigurNetz.IstKopfbedeckung(m.Name)
                    && !TeilWorte(m.Name.ToString()).Any(x => x is "Rock" or "Kleid" or "Radler")).ToList();
                var obenE = oben.Sum(om => FigurGesaess.HoseGewichte(sk, koerper, om, TeilWorte(om.Name.ToString()).Any(x => x is "Blazer" or "Sakko" or "Jacke")));
                Melde($"  gesaess oben {kleidung}: ecken {obenE} ({string.Join(",", oben.Select(x => x.Name))})");
                // A 1.65.0 (Weisung P12-957 N1): Bund unter dem Pullover mit dessen Gewichten (nur Alltag: dort liegt der Pullover-Saum
                // ueber dem Bund; Hemd und Sakko der anderen Outfits liegen in bzw. weit ueber der Hose)
                // A 1.66.0 Teil 14 (Weisung P12-989 N3, Bund Frau Hosenanzug beim Hocken 3 -> 20 Bilder seit "Blazer nur anliegend"): auch beim
                // Hosenanzug laeuft der Bund mit dem Oberteil darueber (Top unter dem Blazer); Schalter B2VBUNDHA=aus = Stand zk
                // Versuch 3: beim Hosenanzug nur der Blazer als Oberteil (aeusserste Schicht; B2VBUNDHA=alle = Versuch 2 mit Top)
                var vba = System.Environment.GetEnvironmentVariable("B2VBUNDHA");
                var bundOben = kleidung == "hosenanzug" && vba != "alle" ? oben.Where(om => TeilWorte(om.Name.ToString()).Contains("Blazer")).ToList() : oben;
                var bundE = kleidung == "alltag" || (kleidung == "hosenanzug" && vba != "aus") ? hosen.Sum(hm => FigurGesaess.Bund(sk, hm, bundOben)) : 0;
                Melde($"  bund unter oberteil {kleidung}: ecken {bundE}");
            }
            NahtMelden(naht, outfit, k, kleidung, "gesaess");
            // A 1.65.0 Teil 7 (Weisung P12-948 K1): Zickzack der Schuh-Unterkante ueber der Sohle glaetten (FigurSchuhRand)
            foreach (var sm in outfit.Where(x => FigurSchuhRand.IstSchuh(x.Name.ToString())))
            {
                var (zv, zn, ztief) = FigurSchuhRand.Glaetten(sm);
                var zg = FigurSchuhRand.GewichteVonSohle(sm);
                Melde(string.Create(CultureInfo.InvariantCulture, $"  schuhrand {k} {kleidung} {sm.Name}: zacken {zv} (tiefste {ztief * 1000:0.0} mm) -> {zn}, gewichte von der sohle {zg}"));
            }
            NahtMelden(naht, outfit, k, kleidung, "schuhrand");
            if (FigurKnoechelPruefung.LangeHose(k, kleidung)) { HoseBisSchuh(outfit, kleidung); NahtMelden(naht, outfit, k, kleidung, "hose-bis-schuh"); }
            if (FigurRock.Runden > 0 || FigurRock.BeinAnteil < 1f)
            {
                // A 1.65.0 Teil 6: Rock-Gewichte gemittelt, damit der Rock beim Joggen nicht wie eine Kiste abknickt (FigurRock)
                var roecke = outfit.Where(x => FigurRock.IstRock(x.Name.ToString())).ToList();
                if (FigurRock.AnpassenAn && roecke.Count > 0)
                {
                    // A 1.65.0 Teil 6 (Nico 16.12.2026 05:46 MEZ): so glatt wie Versuch 1, aber nur, wo das Bein nicht durch den Rock kommt;
                    // gemessen mit der Haut, wie sie spaeter geschnitten wird (FigurHautKw, Rock-Rand), in allen Bewegungen
                    _ualAp ??= (_ual = Lade(_q + "ual1/UAL1_RM.glb")).FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
                    var (probeHaut, _) = FigurHautKw.Schneiden(sk, koerper, new FigurHautKw.Stoff(sk, outfit), true);
                    var hautMi = new MeshInstance3D { Mesh = probeHaut, Skin = koerper.Skin, Name = "Haut_probe" };
                    _wurzel.AddChild(s);
                    foreach (var rm in roecke)
                    {
                        var (ar, az, arot, ab) = FigurRock.Anpassen(sk, _ualAp, rm, outfit, hautMi, FigurRock.Runden, FigurTabelle.FussBilderJeS, Melde);
                        Melde($"  rock gewichte {k} {kleidung} {rm.Name}: angepasst (runden {FigurRock.Runden}), anpass-runden {ar}, lagen naeher an der quelle {az}, rot {arot} von {ab}");
                    }
                    _wurzel.RemoveChild(s);
                    hautMi.Free();
                }
                else
                {
                    foreach (var rm in roecke)
                    {
                        Melde($"  rock gewichte {k} {kleidung} {rm.Name}: ecken {FigurRock.Glaetten(sk, rm, FigurRock.Runden)} (runden {FigurRock.Runden}, bein {FigurRock.BeinAnteil})");
                    }
                }
                NahtMelden(naht, outfit, k, kleidung, "rock");
            }
            SaumGlaetten(outfit, kleidung);
            NahtMelden(naht, outfit, k, kleidung, "saum");
            // A 1.65.0 Kleidungs-Anpasser Baustein 1b: Mindestabstand a (3/5/8 mm, Nico P12-939); B2VMINDEST=aus nur fuer Vergleichsbilder
            if (FigurMindestabstand.Variante is { } mv)
            {
                // A 1.68.0 Teil 28 (Nico 11:43 MEZ, Wade ausgebeult): unter der engeren Hose ab Mitte Oberschenkel an der geschnittenen Haut messen
                // (FigurMindestabstand, Teil -2); B2HOSEMINDESTALT=an = Stand vorher (ganze Haut, Hose wieder nach aussen geschoben)
                (Mesh, float)? hoseHaut = null;
                if (hoseQuelle.Count > 0 && FigurHoseEnger.MindestNeu)
                {
                    var so = outfit.Concat(hoseQuelle.Select(x => new MeshInstance3D { Name = x.Key.Name, Mesh = x.Value, Skin = x.Key.Skin })).ToList();
                    var (hs, _) = FigurHautKw.Schneiden(sk, koerper, new FigurHautKw.Stoff(sk, so), false, FigurStrumpf.Traegt(k, kleidung) && !StrumpfAus);
                    foreach (var o in so.Where(o => !outfit.Contains(o))) { o.Free(); }
                    var bis = FigurHoseEnger.MitteOberschenkel(sk);
                    hoseHaut = (hs, bis);
                    Melde(string.Create(CultureInfo.InvariantCulture, $"  hose mindestabstand hosenanzug: unter {bis:0.000} m an der geschnittenen haut, dreiecke {FigurNetz.Dreiecke(hs)}"));
                }
                FigurMindestabstand.Anwenden(outfit, koerper, mv, k + " " + kleidung, Melde, se > 0 ? FigurSchritt.Kern(sk, koerper) : null, hoseHaut);
                NahtMelden(naht, outfit, k, kleidung, "mindestabstand");
            }
            if (hosen.Count > 0)
            {
                // Kleidungs-Anpasser: Hose weiten, wo der Koerper in Bewegung noch heraussticht (FigurGesaess.Weiten)
                _ualAp ??= (_ual = Lade(_q + "ual1/UAL1_RM.glb")).FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
                _wurzel.AddChild(s);
                var (wr, we, wm) = FigurGesaess.Weiten(sk, _ualAp, koerper, hosen);
                _wurzel.RemoveChild(s);
                Melde(string.Create(CultureInfo.InvariantCulture, $"  hose weiten {k} {kleidung}: runden {wr} ecken {we} max {wm * 1000:0.0} mm bei {FigurGesaess.WeitenWo}"));
                NahtMelden(naht, outfit, k, kleidung, "weiten");
            }
            ArrayMesh haut;
            string[] sichtbar;
            string jeGruppe;
            if (FigurTabelle.IstKw(kleidung))
            {
                // A 1.63.0: Haut-Regel der Kleidungswelle (FigurHautKw), Rock/Kleid mit breitem Rand am Oberschenkel
                // A 1.68.0 Teil 28: unter der engeren Hose (FigurHoseEnger) zusaetzlich mit der Hose der Quelle schneiden, wie die Grenze dort
                // gemessen wurde (sonst bliebe die Wade, wo die Hose jetzt naeher liegt als die Haut, stehen und staeche durch); die fertige
                // Hose zaehlt weiter mit (Schritt, Gesaess)
                var stoffOutfit = outfit.Concat(hoseQuelle.Select(x => new MeshInstance3D { Name = x.Key.Name, Mesh = x.Value, Skin = x.Key.Skin })).ToList();
                var (hn, hb) = FigurHautKw.Schneiden(sk, koerper, new FigurHautKw.Stoff(sk, stoffOutfit), kleidung is "bluse_rock" or "kleid", FigurStrumpf.Traegt(k, kleidung) && !StrumpfAus);
                foreach (var o in stoffOutfit.Where(o => !outfit.Contains(o))) { o.Free(); }
                (haut, sichtbar, jeGruppe) = (hn, ["kw"], hb);
            }
            else { (haut, sichtbar, jeGruppe) = HautSchnitt(sk, koerper, outfit, bed); }
            // A 1.65.0 (P12-946, Weg a "Buendchen enger", fest): letzte 3 cm des Aermels zum Handgelenk, als Ganzes, ohne Zacken
            // (B2VBUENDCHEN=aus nur zum Vergleich mit Versuch 1, B2VBUENDCHENALT=an Gegenprobe Stand B2P-50a)
            if (FigurAermelZu.EngAn) { FigurAermelZu.Enger(sk, outfit, haut, koerper.Skin, kleidung, Melde); }
            haut = ArmBewegt(s, sk, haut, koerper.Skin, outfit, kleidung);
            NahtMelden(naht, outfit, k, kleidung, "arm");
            LoecherSchliessen(outfit, haut, kleidung);
            NahtMelden(naht, outfit, k, kleidung, "loecher");
            if (FigurTabelle.IstKw(kleidung) || kleidung == "alltag")
            {
                var randVorher = RandLagen(outfit);
                Dictionary<MeshInstance3D, Mesh>? radlerVorher = null;
                InnenVerdeckt(outfit, kleidung, NackenImNetz(sk, outfit));
                NahtMelden(naht, outfit, k, kleidung, "innen-verdeckt");
                if (outfit.Any(x => Enumerable.Range(0, x.Mesh.GetSurfaceCount()).Any(q => FigurOberteilPruefung.IstKrawatte(x.GetActiveMaterial(q)?.ResourceName ?? ""))))
                {
                    // A 1.65.0 Teil 6: Krawatte unter dem Sakko weg (FigurKrawatte)
                    var (ka, kw, kg) = FigurKrawatte.Schneiden(outfit);
                    Melde($"  krawatte verdeckt {k} {kleidung}: dreiecke {ka}, weg {kw}, lagen hinter das sakko {kg}");
                    NahtMelden(naht, outfit, k, kleidung, "krawatte");
                }
                if (kleidung is "bluse_rock" or "kleid")
                {
                    // A 1.65.0 Teil 5: Radlerhose nur, wo sie in den Haltungen der Pruefung bedeckt ist (FigurRadler)
                    _ualAp ??= (_ual = Lade(_q + "ual1/UAL1_RM.glb")).FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
                    radlerVorher = outfit.ToDictionary(x => x, x => x.Mesh);
                    _wurzel.AddChild(s);
                    var (re, rf, rw) = FigurRadler.Schneiden(sk, _ualAp, outfit);
                    _wurzel.RemoveChild(s);
                    Melde($"  radler bewegt {k} {kleidung}: ecken {re}, frei {rf}, dreiecke weg {rw}");
                    NahtMelden(naht, outfit, k, kleidung, "radler");
                }
                {
                    // A 1.65.0 Teil 5: Unterteil, das in den Haltungen der Pruefung durch das Oberteil sticht, nach innen (FigurDurch)
                    _ualAp ??= (_ual = Lade(_q + "ual1/UAL1_RM.glb")).FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
                    _wurzel.AddChild(s);
                    var (dd, dl, dm) = FigurDurch.Schieben(sk, _ualAp, outfit, randVorher);
                    _wurzel.RemoveChild(s);
                    Melde(string.Create(CultureInfo.InvariantCulture, $"  unterteil durch {k} {kleidung}: ecken {dd}, lagen verschoben {dl}, tiefe hoechstens {dm * 1000:0.0} mm"));
                    NahtMelden(naht, outfit, k, kleidung, "unterteil-durch");
                }
                // Fund volle Figurpruefung 14.12.: der Schnitt verdeckter Dreiecke (Hemd, Top, Radlerhose) laesst einen Treppen-Rand
                // (Saum-Zacken bis 17 mm); er wird wie jeder Saum geglaettet
                SaumGlaetten(outfit, kleidung, randVorher);
                NahtMelden(naht, outfit, k, kleidung, "saum-2");
                // A 1.65.0 Teil 6 (Fund volle Pruefung z2: "Durchblick mann alltag", Loch im Hosenbund 8 Ecken an der Huefte): nach
                // Schnitt, Schub und Glaetten neu entstandene kleine Loecher wie in der Quelle schliessen
                LoecherSchliessen(outfit, haut, kleidung);
                NahtMelden(naht, outfit, k, kleidung, "loecher-2");
                if (radlerVorher is not null)
                {
                    Melde($"  radler loecher nach saum-2 {k} {kleidung}: dreiecke weg {FigurRadler.LoecherWachsen(outfit, radlerVorher)}");
                }
            }
            else
            {
                // A 1.65.0: ohne Schnitt verdeckter Teile (Bauer, Waldlaeufer) werden nur die verdeckten Raender ganz geglaettet (Rand
                // vorher = Rand jetzt, also keine Schnittkanten); erst nach allen anderen Schritten, damit nichts davor anders laeuft
                SaumGlaetten(outfit, kleidung, RandLagen(outfit));
                NahtMelden(naht, outfit, k, kleidung, "saum-2");
            }
            // A 1.65.0 Teil 8: das Saum-Glaetten mittelt die Gewichte der Schuh-Raender und schiebt Rand-Ecken; darum Schuhrand noch
            // einmal glaetten und die Gewichte von der Sohle danach (sonst kommen in Bewegung Zacken zurueck)
            foreach (var sm in outfit.Where(x => FigurSchuhRand.IstSchuh(x.Name.ToString())))
            {
                var (zv2, zn2, _) = FigurSchuhRand.Glaetten(sm);
                var zg2 = FigurSchuhRand.GewichteVonSohle(sm);
                Melde(string.Create(CultureInfo.InvariantCulture, $"  schuhrand-2 {k} {kleidung} {sm.Name}: zacken {zv2} -> {zn2}, gewichte von der sohle {zg2}"));
            }
            NahtMelden(naht, outfit, k, kleidung, "schuhrand-2");
            // A 1.68.0 Teil 24 (Nico 18.12.2026 16:06 MEZ, schwarzes Dreieck am Schuh): Sohle vor dem Oberteil weg (FigurSchuhRand)
            foreach (var sm in outfit.Where(x => FigurSchuhRand.IstSchuh(x.Name.ToString())))
            {
                // Teil 25 (Nico 21:45 MEZ "Erst Pruefung umbauen"): Umriss der Sohle vor BrueckenWeg/KeileWeg merken; die Pruefung misst das
                // Leder gegen ihn (FigurSchuhRand.UmrissDatei), nur fuer Schuhe, an denen sich die Sohle aendert
                var umrissVorher = FigurSchuhRand.UmrissMerken(sm);
                var (bv, bn, bg) = FigurSchuhRand.BrueckenWeg(sm);
                Melde(string.Create(CultureInfo.InvariantCulture, $"  sohle-vor {k} {kleidung} {sm.Name}: dreiecke {bv} (bis {bg * 1000:0.0} mm) -> {bn}"));
                // Teil 24 (Nico 21:18 MEZ, Bild-OK 21:22 MEZ): Absatz-Ecke hinter das Leder
                var (kv, kn, kg) = FigurSchuhRand.KeileWeg(sm);
                Melde(string.Create(CultureInfo.InvariantCulture, $"  absatz-ecke {k} {kleidung} {sm.Name}: ecken {kv} (bis {kg * 1000:0.0} mm) -> {kn}"));
                if (umrissVorher is not null && ((FigurSchuhRand.BrueckeAn && bv > 0) || (FigurSchuhRand.KeilAn && kv > 0)))
                {
                    _umriss[$"{k} {kleidung} {sm.Name}"] = FigurSchuhRand.UmrissJson(umrissVorher);
                    Melde($"  umriss gemerkt {k} {kleidung} {sm.Name}");
                }
            }
            // A 1.65.0 (Weisung P12-940 Punkt 1): seit der ganze Unterarm unter dem Aermel bleibt, verschieben Innen-Schnitt und
            // zweites Saum-Glaetten den Aermel ueber ihm (Pruefung Durchstich Arm Mann Anzug: 5 Bilder bis 4,4 mm); die Haut folgt
            // dem fertigen Aermel noch einmal (meist eine Runde ohne Rest). Gilt fuer BEIDE Zweige (Kleidungswelle/Alltag und Bauer/
            // Waldlaeufer); beim Einmischen von rcu547 0a348b3 stand der Aufruf nur im zweiten (Durchstich Arm Anzug 305 von 1359, 1,5 cm)
            haut = ArmBewegt(s, sk, haut, koerper.Skin, outfit, kleidung);
            // A 1.65.0 (P12-941 Punkt 3, Probe c, nur Schalter B2VAERMELZU=an): Abschluss im langen Aermel, nach allen Aenderungen am Aermel
            if (FigurAermelZu.RingAn && FigurAermelZu.Bauen(sk, outfit, haut, koerper.Skin, kleidung, Melde) is { } ring) { outfit.Add(ring); }
            // A 1.68.0 Teil 17 (Nico 22:25, Blick unter den Blazer beim Liegen): Futter-Deckel im Oberteil und Pruefung "blick-saum"
            // (Zeile liest FigurBlickSaumPruefung; Gegenprobe = ohne Deckel)
            if (FigurFutterDeckel.Bauen(sk, outfit, kleidung, Melde) is { } deckel) { outfit.Add(deckel); }
            Melde("  " + FigurFutterDeckel.Zeile(k, kleidung, FigurFutterDeckel.Pruefen(sk, outfit, haut, koerper.Skin, true), FigurFutterDeckel.Pruefen(sk, outfit, haut, koerper.Skin, false)));
            {
                // Pruefung Gesaess (FigurGesaess.Pruefen, Zeile "gesaess" liest FigurHueftePruefung); Gegenprobe: Gewichte der Quelle (je Koerper
                // muss mindestens eine Kleidung in der Gegenprobe rot sein, das prueft FigurHueftePruefung)
                _wurzel.AddChild(s);
                var (gb, gr, gm, gw) = hosen.Count > 0 ? FigurGesaess.Pruefen(sk, _ualAp!, koerper, hosen, null) : (0, 0, 0f, "");
                var (_, ggr, ggm, _) = hosen.Count > 0 ? FigurGesaess.Pruefen(sk, _ualAp!, koerper, hosen, gesaessQuelle) : (0, 0, 0f, "");
                var sj = FigurSchritt.Pruefen(sk, _ualAp!, koerper, hosen, null);
                var sg = hosen.Count > 0 ? FigurSchritt.Pruefen(sk, _ualAp!, koerper, hosen, gesaessQuelle) : ((float, int, int, float, string)?)null;
                Melde("  " + FigurSchritt.Zeile(k, kleidung, sj, sg, hosen.Count));
                _wurzel.RemoveChild(s);
                var gok = gr == 0;
                Melde(string.Create(CultureInfo.InvariantCulture, $"  gesaess {k} {kleidung}: bilder {gb} rot {gr} max {gm * 1000:0.0} mm ({gw}) gegenprobe {(hosen.Count == 0 ? "-" : $"rot {ggr} max {ggm * 1000:0.0} mm")} {(gok ? "ok" : "ROT")}"));
            }
            if (FigurStrumpf.Traegt(k, kleidung) && !StrumpfAus)
            {
                // A 1.65.0 (Weisung P12-945 Frage 1 = a): Haut an Fuss und Unterschenkel als Strumpf (FigurStrumpf), Form gleich
                (haut, var sd) = FigurStrumpf.Anlegen(sk, haut, koerper.Skin);
                Melde($"  strumpf {k} {kleidung}: dreiecke {sd}");
            }
            teile.Add(($"Haut_{kleidung}", haut, koerper.Skin));
            var ez = ResourceSaver.Save(haut, Zwischen(k, kleidung));
            if (ez != Error.Ok) { throw new InvalidOperationException($"Zwischenspeicher {Zwischen(k, kleidung)}: {ez}"); }
            Melde($"  haut {kleidung} dreiecke {FigurNetz.Dreiecke(koerper.Mesh)} -> {FigurNetz.Dreiecke(haut)} weniger-als-halb-bedeckt={string.Join(",", sichtbar)} dreiecke-je-gruppe {jeGruppe} kopfbedeckung={(bed.Count == 0 ? "-" : string.Join(",", bed.Select(x => x.Name)))}");
            var kt = outfit.Select(m => (m.Name.ToString(), m.Mesh, m.Skin)).ToList();
            foreach (var (n, me, _) in kt) { Melde($"  kleidung {kleidung} teil {n} dreiecke {FigurNetz.Dreiecke(me)}"); }
            Schreiben(ubcDatei, k, kt, $"kleidung_{k}_{kleidung}.glb", lochZu: true);
            s.Free();
        }
        Schreiben(ubcDatei, k, teile, $"koerper_{k}.glb");
        foreach (var (frisur, datei) in FigurTabelle.Frisuren(k).Where(f => BautFrisur(k, f.Item1))) { Frisur(k, w, ubcDatei, frisur, datei); }
        if (_nur is null) { Fusshoehe(k, ubcDatei); }
    }

    private void Frisur(string k, string w, string ubcDatei, string frisur, string datei)
    {
        {
            var s = Lade(ubcDatei);
            var sk = Skelett(s);
            var haar = Anhaengen(sk, HaarDir + datei + ".gltf");
            // A 1.68.0 (Nico 18.12. 19:26 MEZ, heller Fleck am Hinterkopf beim Rennen): Haar nah an der Kopfhaut mit deren Gewichten
            // (Mann kurz: die Frisur ohne Kapuze kommt unten neu aus der Quelle mit Kappe, dort bekommt sie die Gewichte)
            var kappeOhneKapuze = HaarKappeAn && k == "mann" && frisur == "kurz";
            if (frisur != "bart" && !kappeOhneKapuze) { HaarAnHaut(s, sk, Netze(s).First(m => FigurNetz.IstKoerper(m.Name)), haar, frisur); }
            var ht = haar.Select(m => (m.Name.ToString(), m.Mesh, m.Skin)).ToList();
            s.Free();
            // Kapuzen-Fassung: Frisur unter der Kopfbedeckung der Ranger-Kleidung (P12-858)
            var s2 = Lade(ubcDatei);
            var sk2 = Skelett(s2);
            var outfit = Anhaengen(sk2, OutfitDatei(w, "ranger"));
            var bed = outfit.Where(m => FigurNetz.IstKopfbedeckung(m.Name)).ToList();
            var haar2 = Anhaengen(sk2, HaarDir + datei + ".gltf");
            HaarKapuze(sk2, haar2, bed, k == "mann" ? 0.035f : 0f, frisur);
            KapuzeBewegt(s2, sk2, haar2, bed, frisur);
            if (HaarKappeAn && frisur != "bart") { HaarKappe(sk2, haar2, ht, bed, frisur, k); }
            if (kappeOhneKapuze)
            {
                // A 1.65.0 (Weisung P12-939, Nico P12-923 "Haarlinie in der Mitte auffuellen, ruhig gerade, kein Knick"): bis hier lag die
                // Kappe nur in der Kapuzen-Fassung; ohne Kapuze war Mann kurz wie A 1.63.0. Die Frisur ohne Kapuze bekommt eine eigene
                // Kappe, die nur die Luecke der Haarlinie in der Stirnmitte schliesst (Kopfmitte wie bei der Kapuzen-Fassung).
                var haar3 = Anhaengen(sk2, HaarDir + datei + ".gltf");
                HaarAnHaut(s2, sk2, Netze(s2).First(m => FigurNetz.IstKoerper(m.Name)), haar3, frisur);
                HaarKappe(sk2, haar3, ht, bed, frisur, k, ohneKapuze: true);
                for (var i = 0; i < ht.Count; i++)
                {
                    Melde($"  frisur {frisur} kappe ohne kapuze: flaechen {ht[i].Item2.GetSurfaceCount()} -> {haar3[i].Mesh.GetSurfaceCount()}");
                    ht[i] = (ht[i].Item1, haar3[i].Mesh, haar3[i].Skin);
                }
            }
            var alle = new List<(string, Mesh, Skin)>();
            for (var i = 0; i < ht.Count; i++)
            {
                alle.Add(("Haar", ht[i].Item2, ht[i].Item3));
                for (var f = 0; f < haar2[i].Mesh.GetSurfaceCount(); f++) { haar2[i].Mesh.SurfaceSetMaterial(f, ht[i].Item2.SurfaceGetMaterial(Math.Min(f, ht[i].Item2.GetSurfaceCount() - 1))); }
                alle.Add(("Haar_kapuze", haar2[i].Mesh, haar2[i].Skin));
                Melde($"  frisur {frisur} ({datei}) dreiecke {FigurNetz.Dreiecke(ht[i].Item2)} kapuze {FigurNetz.Dreiecke(haar2[i].Mesh)}");
            }
            if (ht.Count != 1) { throw new InvalidOperationException($"Frisur {datei}: {ht.Count} Netze"); }
            // A 1.65.0 (P12-940 Punkt 4): Normalen des Haars runder (FigurHautTon.HaarNormalen), sonst liegt die Tolle im Schatten
            if (frisur != "bart") { for (var i = 0; i < alle.Count; i++) { alle[i] = (alle[i].Item1, FigurHautTon.HaarNormalen(alle[i].Item2), alle[i].Item3); } }
            Schreiben(ubcDatei, k, alle, $"frisur_{k}_{frisur}.glb");
            s2.Free();
        }
    }

    // ---------- Ein Hautton fuer Gesicht, Hals und Haende (A 1.64.0, P12-917 Punkt 6, FigurHautTon) ----------
    private readonly Dictionary<string, ImageTexture> _hautTon = new(StringComparer.Ordinal);

    private void HautTon(string k, Skeleton3D sk, MeshInstance3D koerper)
    {
        for (var f = 0; f < koerper.Mesh.GetSurfaceCount(); f++)
        {
            if (koerper.Mesh.SurfaceGetMaterial(f) is not BaseMaterial3D mat || mat.AlbedoTexture is not { } tex) { continue; }
            if (!_hautTon.TryGetValue(k, out var neu))
            {
                Melde($"  hautton {k} aus {tex.ResourceName}");
                var bild = FigurHautTon.Ausgleichen(tex.GetImage(), koerper.Mesh, FigurHautTon.TeileJeEcke(koerper.Mesh, koerper.Skin, sk), Melde);
                neu = ImageTexture.CreateFromImage(bild);
                neu.ResourceName = tex.ResourceName;
                _hautTon[k] = neu;
            }
            if (!ReferenceEquals(mat.AlbedoTexture, neu)) { mat.AlbedoTexture = neu; }
        }
    }

    // ---------- Loecher der Kleidung schliessen (P12-873 Fund 1) ----------
    // Die Quelle hat kleine Loecher (Quaternius Male_Peasant_Legs hinten Mitte, 4 Ecken; offene Fingerkuppen und Riemenenden):
    // jede Randschleife bis FigurNetz.LochEcken Ecken und FigurNetz.LochGroesse ohne Haut darin (nach dem Haut-Schnitt, wie im
    // Spiel) wird als Faecher aus ihren eigenen Ecken gefuellt (neue Dreiecke in
    // Gegenrichtung der Randkanten, also gleiche Aussenseite); Ecken, Gewichte und UV bleiben, nur Dreiecke kommen dazu.
    private void LoecherSchliessen(List<MeshInstance3D> outfit, Mesh haut, string kleidung)
    {
        var hp = Enumerable.Range(0, haut.GetSurfaceCount()).SelectMany(k => (Vector3[])haut.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex]).ToArray();
        foreach (var m in outfit)
        {
            var neu = new ArrayMesh();
            var zu = 0;
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var idx = ((int[])ar[(int)Mesh.ArrayType.Index]).ToList();
                foreach (var l in FigurNetz.Loecher(p, [.. idx], hp))
                {
                    for (var i = 1; i + 1 < l.Length; i++) { idx.Add(l[0]); idx.Add(l[i]); idx.Add(l[i + 1]); }
                    var mitte = l.Aggregate(Vector3.Zero, (a, q) => a + p[q]) / l.Length;
                    Melde(string.Create(CultureInfo.InvariantCulture, $"  loch geschlossen {kleidung} {m.Name}: ecken {l.Length} mitte ({mitte.X:0.000},{mitte.Y:0.000},{mitte.Z:0.000})"));
                    zu++;
                }
                ar[(int)Mesh.ArrayType.Index] = idx.ToArray();
                var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / p.Length;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
                neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
            }
            if (zu > 0) { neu.ResourceName = m.Mesh.ResourceName; m.Mesh = neu; }
        }
    }

    // ---------- Verdecktes Unterteil weg (A 1.64.0, Weisung P12-925 K3) ----------
    // Chat 14.12.2026: "Mann Hemd und Mann Jacke: helle Striche/Punkte auf der Brust (links und rechts, bei allen Farben)". Ursache:
    // das Unterhemd (Stoffe hemd/unterhemd/top der Kleidungswelle) liegt an der Brust bis auf wenige Millimeter unter Hemd und Jacke und
    // sticht dort durch. Jede Ecke des Unterteils, ueber der (entlang ihrer Normale, bis InnenSuche) ein anderer Stoff des Outfits liegt,
    // ist verdeckt; Dreiecke aus drei verdeckten Ecken, deren Mitte auch verdeckt ist, fallen weg (man sieht sie nie). Wo das Unterteil
    // sichtbar ist (Ausschnitt, Kragen, V des Sakkos), bleibt es, wie es ist. FigurOberteilPruefung prueft es in allen Bewegungen.

    /// <summary>A 1.65.0 Teil 6 (Fund: Saum frau alltag 7,9 mm an einem Loch von 12 Ecken im Jeans-Bund, das der Schnitt verdeckter
    /// Dreiecke liess): neue Loecher des Schnitts bis zu so vielen Ecken (statt FigurNetz.LochEcken) bekommen ihre Dreiecke zurueck.</summary>
    public const int SchnittLochEcken = 16;

    /// <summary>A 1.65.0 Teil 6 (Fund Saum mann alltag Hose 4,1 mm, Durchblick mann alltag: Loch von 8 Ecken, 7 cm lang, im Hosenbund vorn
    /// links unter dem Pullover; 6 cm (FigurNetz.LochGroesse) liessen es offen): neue Loecher des Schnitts bis zu dieser Groesse (m)
    /// bekommen ihre Dreiecke zurueck.</summary>
    public const float SchnittLochGroesse = 0.10f;

    /// <summary>A 1.66.0 (Weisung P12-974): so weit (m) ueber dem unteren Saum der deckenden Teile wird nichts Verdecktes geschnitten.</summary>
    public const float SaumFrei = 0.10f;

    /// <summary>Saum-Tabelle: Richtungen um die Koerperachse und Abstand (m) zur Achse, bis zu dem eine Ecke zum Rumpf zaehlt (ohne Arme).</summary>
    public const int SaumSektoren = 48;
    public const float SaumRumpf = 0.30f;

    /// <summary>Nur fuer Gegenprobe/Vergleich (B2SAUMFREI=aus): Schnitt wie bis A 1.65.0.</summary>
    private static bool SaumFreiAus => System.Environment.GetEnvironmentVariable("B2SAUMFREI") == "aus";

    /// <summary>So weit (m) wird ueber einer Ecke des Unterteils nach einem anderen Stoff gesucht.</summary>
    public const float InnenSuche = 0.05f;

    /// <summary>Stoffe, die unter dem Oberteil liegen (Hemd unter dem Sakko, Unterhemd, Top; Alltag: Hose/Jeans unter dem Pullover).</summary>
    public static bool IstInnen(string material) =>
        material.Contains("KW_hemd_", StringComparison.Ordinal) || material.Contains("KW_unterhemd_", StringComparison.Ordinal)
        || material.Contains("KW_top_", StringComparison.Ordinal) || material.Contains("M_Jeans_", StringComparison.Ordinal)
        || material.Contains("M_Hose_", StringComparison.Ordinal);

    /// <summary>Alltag: so nah (m) unter einer Ecke der Hose liegt der Pullover, wenn die Hose durch ihn sticht.</summary>
    public const float AlltagDurch = 0.01f;

    /// <summary>Nur ueber dieser Hoehe (m, Taille/Huefte; nicht am Schuh, dort steckt die Hose im Schuh).</summary>
    public const float AlltagDurchAb = 0.6f;

    /// <summary>Um den Halsansatz (m) schneidet InnenVerdeckt nichts (Kragen bewegt sich, darunter keine Haut).</summary>
    public const float NackenFrei = 0.13f;

    /// <summary>Ueber dieser Tiefe (m) unter dem Halsansatz (Schultern, oberer Ruecken) schneidet InnenVerdeckt nichts.</summary>
    public const float SchulterFrei = 0.05f;

    /// <summary>Alltag: liegt der Pullover bis so weit (m) innen unter dem Hosenbund, geht der Bund hinter den Pullover.</summary>
    public const float AlltagSchieben = 0.015f;

    /// <summary>So weit (m) hinter dem Pullover liegt der verschobene Hosenbund.</summary>
    public const float AlltagHinter = 0.003f;

    // ---------- Saeume gerade (A 1.64.0, Weisung P12-917 Punkt 3, P12-927 Nachtrag) ----------
    // Nico/Chat 14.12.2026: "Saeume des Pullovers gezackt ... Kragen, Saum unten und Aermelbuendchen haben eine Saegezahn-Kante"; Nico
    // 13:42: Hemd unten gezackt, Hose (Mann Alltag) endet am Knoechel in einem zerknitterten, gezackten Saum; Fehlerart ueber ALLE Outfits
    // und Teile (Hals, Bund, Aermel, Hosensaum). Die Randschleifen eines Teils (Kanten, die nur ein Dreieck haben) laufen in der Quelle
    // im Zickzack: die Ecken springen abwechselnd zwischen zwei Ringen (FigurSaum). Zacken und ihre Nachbarn kommen auf das Mittel ihrer
    // Nachbarschaft (FigurSaum.Glaetten); gerade und runde Kanten und echte Ecken bleiben, wie sie sind.
    // Vor dem Schnitt der Haut, damit die Haut-Regel den geglaetteten Saum sieht (keine neue Hautluecke am Knoechel).
    // ---------- Hose bis in den Schuh (A 1.64.0, Weisung P12-927 F-03/04) ----------
    // Chat 14.12.2026: "zwischen Hosensaum (Frau, Hose aus Jacke mit Hose) und Schuh ein heller Hautstreifen an beiden Fuessen". Der Saum
    // der Hose (Randschleifen unter KnoechelHoehe) endet in der Quelle ueber dem Schuh. Jede Saum-Ecke, die hoeher liegt als der Schuh
    // darunter (hoechste Ecke des Schuhs, waagerecht hoechstens SchuhSuche entfernt) minus SchuhUeberlapp,
    // kommt auf diese Hoehe: die Hose steckt im Schuh, dazwischen ist keine Haut mehr zu sehen. Reicht die Hose schon in den Schuh,
    // bleibt sie, wie sie ist. SchuhSuche 2,5 cm (vorher 6 cm, Fund 14.12.: beim flachen Schuh des Hosenanzugs sah der vordere Saum
    // die hohe Ferse und blieb ueber dem niedrigen Rand vorn, dort war der Fussruecken zu sehen).
    public const float KnoechelHoehe = 0.25f, SchuhSuche = 0.025f, SchuhUeberlapp = 0.03f;

    // Teil-Name <Koerper>_<Outfit>_<Teil>: nur das Teil zaehlt (sonst war im "Hosenanzug" jedes Teil, auch der Schuh, eine Hose)
    private static string[] TeilWorte(string name) => [.. name.Split('_').Skip(2)];

    private static bool IstHose(string name) => TeilWorte(name).Any(x => x is "Hose" or "Jeans");

    private static bool IstSchuh(string name) => TeilWorte(name).Contains("Schuhe");

    private void HoseBisSchuh(List<MeshInstance3D> outfit, string kleidung)
    {
        var rand = new List<Vector3>();
        foreach (var m in outfit.Where(x => IstSchuh(x.Name.ToString())))
        {
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                rand.AddRange(p.Select(q => m.Transform * q));
            }
        }
        if (rand.Count == 0) { return; }
        static (long, long, long) Lage(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));
        foreach (var m in outfit.Where(x => IstHose(x.Name.ToString())))
        {
            var neu = new ArrayMesh();
            var bewegt = 0;
            var weit = 0f;
            var inv = m.Transform.AffineInverse();
            // A 1.65.0 (Fund der Naht-Pruefung, FigurNaht): bis A 1.64.0 wurde jede Teilflaeche fuer sich verschoben; Ecken derselben
            // Lage in einer anderen Teilflaeche (Naht am Hosensaum Alltag) blieben stehen, die Naht riss bis 14,5 cm auf. Darum erst alle
            // Ziele je Lage sammeln und dann JEDE Ecke an dieser Lage in allen Teilflaechen gleich setzen.
            var zielJeLage = new Dictionary<(long, long, long), Vector3>();
            var ohneSchuhGezogen = 0;
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var (sch, _) = FigurSaum.Schleifen(p, (int[])ar[(int)Mesh.ArrayType.Index]);
                foreach (var schleife in sch.Where(x => x.Average(v => (m.Transform * p[v]).Y) < KnoechelHoehe))
                {
                    var ohneSchuh = new List<int>();
                    var mitZiel = new List<(Vector3 G, float Y)>();
                    foreach (var q in schleife)
                    {
                        var g = m.Transform * p[q];
                        var oben = rand.Where(r => new Vector2(r.X - g.X, r.Z - g.Z).Length() <= SchuhSuche).Select(r => r.Y).DefaultIfEmpty(float.NaN).Max();
                        if (float.IsNaN(oben)) { ohneSchuh.Add(q); continue; }
                        var y = oben - SchuhUeberlapp;
                        mitZiel.Add((g, Math.Min(g.Y, y)));
                        if (g.Y > y)
                        {
                            weit = Math.Max(weit, g.Y - y);
                            zielJeLage[Lage(p[q])] = inv * new Vector3(g.X, y, g.Z);
                        }
                    }
                    // A 1.65.0 (Weisung P12-945 Frage 2, Fund Pruefung "Loch": Schlitz am Jeans-Saum Frau): Saum-Ecken ohne Schuh-Ecke im
                    // Umkreis SchuhSuche (Innenseite des Beins, der Schuh ist dort schmaler) blieben bis 14,5 cm ueber ihren Nachbarn stehen;
                    // zwischen ihnen klaffte ein Schlitz bis zum Schuh. Sie nehmen jetzt die Zielhoehe der naechsten Saum-Ecke derselben
                    // Schleife mit Schuh (nur nach unten, nie hoeher als vorher).
                    if (mitZiel.Count == 0) { continue; }
                    foreach (var q in ohneSchuh)
                    {
                        var g = m.Transform * p[q];
                        var y = mitZiel.MinBy(x => new Vector2(x.G.X - g.X, x.G.Z - g.Z).Length()).Y;
                        if (g.Y > y)
                        {
                            weit = Math.Max(weit, g.Y - y);
                            zielJeLage[Lage(p[q])] = inv * new Vector3(g.X, y, g.Z);
                            ohneSchuhGezogen++;
                        }
                    }
                }
            }
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                for (var i = 0; i < p.Length; i++)
                {
                    if (zielJeLage.TryGetValue(Lage(p[i]), out var z)) { p[i] = z; bewegt++; }
                }
                ar[(int)Mesh.ArrayType.Vertex] = p;
                var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / p.Length;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
                neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
            }
            Melde(string.Create(CultureInfo.InvariantCulture, $"  hose bis schuh {kleidung} {m.Name}: ecken {bewegt} (davon ohne schuh darunter {ohneSchuhGezogen}), hoechstens {weit * 100:0.0} cm tiefer"));
            if (bewegt > 0) { neu.ResourceName = m.Mesh.ResourceName; m.Mesh = neu; }
        }
    }

    /// <summary>Kleidungs-Anpasser: Oberteile an der Huefte mit Koerper-Gewichten (seit A 1.65.0 Teil 5 vorgegeben: Oberteil frau alltag
    /// fremde Farbe 24 -> 6 Bilder; B2VOBERGEW=0 schaltet es fuer Vergleiche ab).</summary>
    public static readonly bool ObenGewichteVomKoerper = System.Environment.GetEnvironmentVariable("B2VOBERGEW") != "0";
    /// <summary>Runden des Gewichte-Mittels entlang jedes Saums (0 = nur bewegte Ecken, Stand A 1.64.0; seit A 1.65.0 Teil 5 vorgegeben 2: Saum gruen bei Mann Alltag, Jacke, Peasant beide).</summary>
    public static readonly int SaumGewichtRunden = int.TryParse(System.Environment.GetEnvironmentVariable("B2VSAUMGEW"), out var sgr) ? sgr : 2;

    private static (long, long, long) RandSchluessel(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));

    /// <summary>Lagen aller Rand-Ecken je Teil (vor dem Schnitt verdeckter Dreiecke), damit SaumGlaetten die neuen Schnittkanten erkennt.</summary>
    private static Dictionary<MeshInstance3D, HashSet<(long, long, long)>> RandLagen(List<MeshInstance3D> outfit)
    {
        var r = new Dictionary<MeshInstance3D, HashSet<(long, long, long)>>();
        foreach (var m in outfit)
        {
            var set = r[m] = [];
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var (sch, _) = FigurSaum.Schleifen(p, (int[])ar[(int)Mesh.ArrayType.Index]);
                foreach (var q in sch.SelectMany(x => x)) { set.Add(RandSchluessel(p[q])); }
            }
        }
        return r;
    }

    // ---------- Schnittkanten glatt (A 1.65.0, Kleidungs-Anpasser, bekannt_rot "Saum gezackt") ----------
    // Volle Figurpruefung 15.12.: die groesste Zacke (Mann Anzug 12 mm, schon im Stehen) lag an der Schnittkante des Hemds an der
    // Schulter unter dem Sakko (InnenVerdeckt). Die Kante laeuft als Treppe abwechselnd auf zwei Ringen; in Ruhe erkennt FigurSaum sie
    // nicht als Zacke (die Treppe folgt der Rundung der Schulter), in Bewegung klappt sie als Zickzack auf. Eine Schnittkante liegt immer
    // unter einem anderen Teil: jede ihrer Ecken (nicht nur Zacken) kommt SchnittRunden mal auf das Mittel (1/4, 1/2, 1/4) ihrer
    // Nachbarn, ebenso die Gewichte. Gesaeumte Raender der Quelle bleiben bei der Regel "nur Zacken".
    public const int SchnittRunden = 6;

    // Volle Figurpruefung 15.12. (Diagnose je Saum): auch Raender der Quelle, die unter einem anderen Teil liegen, zacken in Bewegung
    // (Armloch des Hemds unter dem Sakko 11,6 mm, Bund der Hose unter dem Hemd 3,9 mm, Jeans-Saum im Schuh 10,2 mm nach "Hose bis
    // Schuh"). Ein Rand gilt als verdeckt, wenn an mindestens VerdecktAnteil seiner Ecken ein anderes Teil des Outfits (Strahl entlang
    // der Flaechen-Normalen nach aussen, bis InnenSuche) darueber liegt; er wird wie eine Schnittkante ganz gemittelt. Sichtbare Saeume
    // bleiben bei der Regel "nur Zacken".
    public const float VerdecktAnteil = 0.9f;

    /// <summary>So viele Ecken braucht ein Lauf aus Schnitt- oder verdeckten Ecken in einer gemischten Randschleife, damit er als Kette
    /// gemittelt wird (A 1.65.0).</summary>
    public const int LaufMindest = 3;

    /// <summary>Teil-Laeufe nur in Randschleifen ab so vielen Ecken (gemischte grosse Schleifen wie Kragen+Schulter+Buendchen); kleine
    /// Loecher des Schnitts bleiben bei der Regel der ganzen Schleife (Teil-Lauf dort: Jeans frau 5,1 mm Zacke in Ruhe).</summary>
    public const int LaufSchleifeMindest = 40;

    /// <summary>Teile, die ganz unter dieser Hoehe (m) liegen, sind Schuhe (fuer "Saum im Schuh", A 1.65.0).</summary>
    public const float SchuhHoehe = 0.25f;

    private static Vector3[] Mitteln(Vector3[] lage, int runden)
    {
        var n = lage.Length;
        var a = (Vector3[])lage.Clone();
        for (var r = 0; r < runden; r++)
        {
            var b = new Vector3[n];
            for (var i = 0; i < n; i++) { b[i] = (a[(i + n - 1) % n] * 0.25f) + (a[i] * 0.5f) + (a[(i + 1) % n] * 0.25f); }
            a = b;
        }
        return a;
    }

    private void SaumGlaetten(List<MeshInstance3D> outfit, string kleidung, Dictionary<MeshInstance3D, HashSet<(long, long, long)>>? alterRand = null)
    {
        static (long, long, long) Schluessel(Vector3 q) => RandSchluessel(q);
        var schnittKanten = 0;
        var verdeckteRaender = 0;
        var teilLaeufe = 0;
        // Dreiecke aller Teile im gemeinsamen Raum, je mit ihrem Teil (fuer "Rand verdeckt")
        var alleDreiecke = new List<(MeshInstance3D M, Vector3 A, Vector3 B, Vector3 C, Aabb Box)>();
        if (alterRand is not null)
        {
            foreach (var m in outfit)
            {
                for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
                {
                    var ar = m.Mesh.SurfaceGetArrays(k);
                    var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                    var idx = (int[])ar[(int)Mesh.ArrayType.Index];
                    for (var i = 0; i + 2 < idx.Length; i += 3)
                    {
                        var (a, b, c) = (m.Transform * p[idx[i]], m.Transform * p[idx[i + 1]], m.Transform * p[idx[i + 2]]);
                        alleDreiecke.Add((m, a, b, c, new Aabb(a, Vector3.Zero).Expand(b).Expand(c)));
                    }
                }
            }
        }
        // Schuhe: Teile, deren Ecken alle unter SchuhHoehe liegen; schuhOben = ihre hoechste Ecke
        var schuhTeile = new HashSet<MeshInstance3D>();
        var schuhOben = 0f;
        foreach (var m in outfit)
        {
            var hoch = float.MinValue;
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                foreach (var q in (Vector3[])m.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex]) { hoch = Math.Max(hoch, (m.Transform * q).Y); }
            }
            if (hoch > float.MinValue && hoch < SchuhHoehe) { schuhTeile.Add(m); schuhOben = Math.Max(schuhOben, hoch); }
        }
        bool Bedeckt(MeshInstance3D eigen, Vector3 o, Vector3 d)
        {
            var ziel = new Aabb(o, Vector3.Zero).Expand(o + (d * InnenSuche)).Grow(0.001f);
            foreach (var (m, a, b, c, box) in alleDreiecke)
            {
                if (m == eigen || !box.Intersects(ziel)) { continue; }
                var t = Treffer(o, d, a, b, c);
                if (t > 0.0002f && t < InnenSuche) { return true; }
            }
            return false;
        }
        foreach (var m in outfit)
        {
            // Fund 14.12. (B2P-45, Bild "jetzt Hand"): das Aermelbuendchen Mann Alltag hatte Loecher bis 18,5 mm. Ursache: der Saum wurde je
            // Teilflaeche (Material) einzeln geglaettet; die Naht zwischen Pullover_0 und Pullover_1 ist in jeder Teilflaeche ein Rand, beide
            // Seiten wurden verschieden verschoben und rissen auseinander (A 1.63.0: alle 176 Nahtecken deckungsgleich). Darum erst alle
            // Vorschlaege (Lage und Gewichte) je Lage sammeln und dann JEDE Ecke an dieser Lage in ALLEN Teilflaechen gleich setzen (Mittel).
            var lageVor = new Dictionary<(long, long, long), (Vector3 Summe, int Anzahl)>();
            var gewVor = new Dictionary<(long, long, long), Dictionary<int, float>>();
            var gewAnzahl = new Dictionary<(long, long, long), int>();
            var stJe = new int[m.Mesh.GetSurfaceCount()];
            var neuJe = new Dictionary<int, Vector3>[m.Mesh.GetSurfaceCount()];
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var idx = (int[])ar[(int)Mesh.ArrayType.Index];
                var (schleifen, _) = FigurSaum.Schleifen(p, idx);
                var neuLage = new Dictionary<int, Vector3>();
                var alt = alterRand?.GetValueOrDefault(m);
                // je Schleife die Runden des Mittels: Schnittkante (mehr als die Haelfte der Ecken war vorher kein Rand) SchnittRunden,
                // sonst SaumGewichtRunden (0 = nur bewegte Ecken)
                var nor = ar[(int)Mesh.ArrayType.Normal].VariantType == Variant.Type.Nil ? null : (Vector3[])ar[(int)Mesh.ArrayType.Normal];
                var basis = m.Transform.Basis;
                bool Verdeckt(List<int> x) => nor is not null
                    && x.Count(q => nor[q].LengthSquared() > 1e-12f && Bedeckt(m, m.Transform * p[q], (basis * nor[q]).Normalized())) >= VerdecktAnteil * x.Count;
                // A 1.65.0 (Diagnose Saum frau alltag 6,3 mm, Teil 5): der Jeans-Saum liegt nach "Hose bis Schuh" im Schuh; seine Ecken
                // folgen abwechselnd Wade und Fuss und zacken in Bewegung. Die Normalen der Saum-Ecken zeigen dort nach unten/innen, der
                // Strahl entlang der Normalen trifft den Schuh nicht. Darum gilt ein Rand auch als verdeckt, wenn waagerecht von seiner Mitte
                // nach aussen an mindestens VerdecktAnteil seiner Ecken ein anderes Teil darueber liegt.
                // Rand ganz unter der Oberkante des Schuhs (Teil, das ganz unter SchuhHoehe liegt): Hosen-Saum im Schuh (nach "Hose bis Schuh")
                bool ImSchuh(List<int> x) => schuhOben > 0f && !schuhTeile.Contains(m) && x.All(q => (m.Transform * p[q]).Y < schuhOben - 0.005f);
                bool RadialVerdeckt(List<int> x)
                {
                    var mi = x.Aggregate(Vector3.Zero, (u, q) => u + (m.Transform * p[q])) / x.Count;
                    return x.Count(q =>
                    {
                        var w = m.Transform * p[q];
                        var r = new Vector3(w.X - mi.X, 0f, w.Z - mi.Z);
                        return r.LengthSquared() > 1e-8f && Bedeckt(m, w, r.Normalized());
                    }) >= VerdecktAnteil * x.Count;
                }
                var runden = schleifen.Select(x =>
                {
                    if (alt is null) { return SaumGewichtRunden; }
                    if (x.Count(q => !alt.Contains(Schluessel(p[q]))) * 2 > x.Count) { schnittKanten++; return SchnittRunden; }
                    if (Verdeckt(x) || RadialVerdeckt(x) || ImSchuh(x)) { verdeckteRaender++; return SchnittRunden; }
                    return SaumGewichtRunden;
                }).ToArray();
                // A 1.65.0 (Diagnose Saum mann anzug 12 mm, Teil 5): die Schnittkante des Hemds an der Schulter unter dem Sakko liegt in
                // EINER grossen Randschleife mit dem Kragen und den Buendchen (168 Ecken); als Ganzes ist sie weder ueberwiegend Schnittkante
                // noch verdeckt und blieb ungemittelt (Treppe in Ruhe bis 25 mm hoch). Darum je Ecke: Laeufe aus Ecken, die vorher kein Rand
                // waren oder verdeckt liegen, werden als offene Kette (Enden fest) SchnittRunden mal gemittelt, Lage und Gewichte.
                var lauf = new bool[schleifen.Count][];
                for (var si = 0; si < schleifen.Count; si++)
                {
                    if (alt is null || runden[si] == SchnittRunden || schleifen[si].Count < LaufSchleifeMindest) { continue; }
                    var x = schleifen[si];
                    var f = x.Select(q => !alt.Contains(Schluessel(p[q])) || (nor is not null && nor[q].LengthSquared() > 1e-12f && Bedeckt(m, m.Transform * p[q], (basis * nor[q]).Normalized()))).ToArray();
                    if (!f.Contains(true)) { continue; }
                    // ein Lauf braucht mindestens LaufMindest Ecken, kuerzere bleiben bei der Regel "nur Zacken"
                    var g = new bool[x.Count];
                    var start = Array.IndexOf(f, false);
                    if (start < 0) { continue; }
                    for (var o = 0; o < x.Count;)
                    {
                        var i0 = (start + o) % x.Count;
                        if (!f[i0]) { o++; continue; }
                        var len = 0;
                        while (o + len < x.Count && f[(start + o + len) % x.Count]) { len++; }
                        if (len >= LaufMindest) { for (var j = 0; j < len; j++) { g[(start + o + j) % x.Count] = true; } teilLaeufe++; }
                        o += len;
                    }
                    if (g.Contains(true)) { lauf[si] = g; }
                }
                static T[] KetteMitteln<T>(T[] a0, bool[] g, int runden, Func<T, T, T, T> mittel)
                {
                    var a = (T[])a0.Clone();
                    var n = a.Length;
                    for (var r = 0; r < runden; r++)
                    {
                        var b = (T[])a.Clone();
                        for (var i = 0; i < n; i++) { if (g[i]) { b[i] = mittel(a[(i + n - 1) % n], a[i], a[(i + 1) % n]); } }
                        a = b;
                    }
                    return a;
                }
                for (var si = 0; si < schleifen.Count; si++)
                {
                    var schleife = schleifen[si];
                    var glatt = alt is not null && runden[si] == SchnittRunden ? Mitteln(schleife.Select(q => p[q]).ToArray(), SchnittRunden) : FigurSaum.Glaetten(schleife.Select(q => p[q]).ToArray());
                    if (lauf[si] is { } lg)
                    {
                        // auf der schon von Zacken befreiten Lage (sonst passen Lauf und geglaettete Nachbarn nicht zusammen: Loch Jeans frau 5,1 mm)
                        var kette = KetteMitteln(glatt, lg, SchnittRunden, (u, v, w) => (u * 0.25f) + (v * 0.5f) + (w * 0.25f));
                        for (var i = 0; i < schleife.Count; i++) { if (lg[i]) { glatt[i] = kette[i]; } }
                    }
                    for (var i = 0; i < schleife.Count; i++) { neuLage[schleife[i]] = glatt[i]; }
                }
                neuJe[k] = neuLage;
                foreach (var (r, q) in neuLage)
                {
                    var key = Schluessel(p[r]);
                    var (su, n) = lageVor.GetValueOrDefault(key);
                    lageVor[key] = (su + q, n + 1);
                }
                var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / p.Length;
                stJe[k] = st;
                if (ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil) { continue; }
                // Fund der vollen Figurpruefung 14.12.: in Bewegung kamen die Zacken wieder, weil die Ecken der Zickzack-Kante abwechselnd
                // den Knochen-Gewichten zweier Ringe folgen. Gewichte jeder Saum-Ecke = Mittel (1/4, 1/2, 1/4) mit ihren Nachbarn im Saum,
                // nur an Ecken, die das Glaetten bewegt hat (Fund Hilfs-Thread: an jeder Saum-Ecke riss das Buendchen in der Haltung auf).
                var bo = (int[])ar[(int)Mesh.ArrayType.Bones];
                var we = (float[])ar[(int)Mesh.ArrayType.Weights];
                {
                    // A 1.65.0 (Kleidungs-Anpasser, bekannt_rot "Saum gezackt"): jede Ecke des Saums (nicht nur die bewegten) bekommt das
                    // Mittel ihrer Nachbarn im Saum, SaumGewichtRunden mal; bewegte nur die bewegten Ecken, blieb der Nachbar auf seinem
                    // Ring und der Saum zackte in Bewegung weiter (halbe Hoehe).
                    for (var si = 0; si < schleifen.Count; si++)
                    {
                        var schleife = schleifen[si];
                        if (runden[si] == 0) { continue; }
                        var n = schleife.Count;
                        var g = new Dictionary<int, float>[n];
                        for (var i = 0; i < n; i++)
                        {
                            g[i] = [];
                            for (var j = 0; j < st; j++)
                            {
                                var g0 = we[(schleife[i] * st) + j];
                                if (g0 > 0f) { g[i][bo[(schleife[i] * st) + j]] = g[i].GetValueOrDefault(bo[(schleife[i] * st) + j]) + g0; }
                            }
                        }
                        if (lauf[si] is { } lgx)
                        {
                            // Laeufe aus Schnitt- oder verdeckten Ecken zuerst als offene Kette SchnittRunden mal (siehe oben)
                            g = KetteMitteln(g, lgx, SchnittRunden, (u, v, w) =>
                            {
                                var d = new Dictionary<int, float>();
                                foreach (var (quelle, f) in new[] { (u, 0.25f), (v, 0.5f), (w, 0.25f) }) { foreach (var (kn, wv) in quelle) { d[kn] = d.GetValueOrDefault(kn) + (wv * f); } }
                                return d;
                            });
                        }
                        for (var r = 0; r < runden[si]; r++)
                        {
                            var g2 = new Dictionary<int, float>[n];
                            for (var i = 0; i < n; i++)
                            {
                                var d = new Dictionary<int, float>();
                                foreach (var (quelle, f) in new[] { (g[(i + n - 1) % n], 0.25f), (g[i], 0.5f), (g[(i + 1) % n], 0.25f) })
                                {
                                    foreach (var (kn, w) in quelle) { d[kn] = d.GetValueOrDefault(kn) + (w * f); }
                                }
                                g2[i] = d;
                            }
                            g = g2;
                        }
                        for (var i = 0; i < n; i++)
                        {
                            var key = Schluessel(p[schleife[i]]);
                            var su = gewVor.TryGetValue(key, out var d0) ? d0 : gewVor[key] = [];
                            gewAnzahl[key] = gewAnzahl.GetValueOrDefault(key) + 1;
                            foreach (var (kn, w) in g[i]) { su[kn] = su.GetValueOrDefault(kn) + w; }
                        }
                    }
                }
                for (var si = 0; si < schleifen.Count; si++)
                {
                    var schleife = schleifen[si];
                    if (runden[si] > 0) { continue; }
                    var n = schleife.Count;
                    if (lauf[si] is { } lg)
                    {
                        var g0s = new Dictionary<int, float>[n];
                        for (var i = 0; i < n; i++)
                        {
                            g0s[i] = [];
                            for (var j = 0; j < st; j++)
                            {
                                var g0 = we[(schleife[i] * st) + j];
                                if (g0 > 0f) { g0s[i][bo[(schleife[i] * st) + j]] = g0s[i].GetValueOrDefault(bo[(schleife[i] * st) + j]) + g0; }
                            }
                        }
                        var gk = KetteMitteln(g0s, lg, SchnittRunden, (u, v, w) =>
                        {
                            var d = new Dictionary<int, float>();
                            foreach (var (quelle, f) in new[] { (u, 0.25f), (v, 0.5f), (w, 0.25f) }) { foreach (var (kn, wv) in quelle) { d[kn] = d.GetValueOrDefault(kn) + (wv * f); } }
                            return d;
                        });
                        for (var i = 0; i < n; i++)
                        {
                            if (!lg[i]) { continue; }
                            var key = Schluessel(p[schleife[i]]);
                            var su = gewVor.TryGetValue(key, out var d0) ? d0 : gewVor[key] = [];
                            gewAnzahl[key] = gewAnzahl.GetValueOrDefault(key) + 1;
                            foreach (var (kn, w) in gk[i]) { su[kn] = su.GetValueOrDefault(kn) + w; }
                        }
                    }
                    for (var i = 0; i < n; i++)
                    {
                        if (lauf[si] is { } lg2 && lg2[i]) { continue; }
                        if (neuLage[schleife[i]].DistanceTo(p[schleife[i]]) <= 1e-6f) { continue; }
                        var key = Schluessel(p[schleife[i]]);
                        var su = gewVor.TryGetValue(key, out var d0) ? d0 : gewVor[key] = [];
                        gewAnzahl[key] = gewAnzahl.GetValueOrDefault(key) + 1;
                        foreach (var (v, f) in new[] { (schleife[(i + n - 1) % n], 0.25f), (schleife[i], 0.5f), (schleife[(i + 1) % n], 0.25f) })
                        {
                            for (var j = 0; j < st; j++)
                            {
                                var g0 = we[(v * st) + j];
                                if (g0 > 0f) { su[bo[(v * st) + j]] = su.GetValueOrDefault(bo[(v * st) + j]) + (g0 * f); }
                            }
                        }
                    }
                }
            }
            var neu = new ArrayMesh();
            var bewegt = 0;
            var gewichte = 0;
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var st = stJe[k];
                var mitGewicht = ar[(int)Mesh.ArrayType.Bones].VariantType != Variant.Type.Nil;
                var bo = mitGewicht ? (int[])ar[(int)Mesh.ArrayType.Bones] : [];
                var we = mitGewicht ? (float[])ar[(int)Mesh.ArrayType.Weights] : [];
                for (var i = 0; i < p.Length; i++)
                {
                    var key = Schluessel(p[i]);
                    if (mitGewicht && gewVor.TryGetValue(key, out var gw) && gw.Count > 0)
                    {
                        var oben = gw.OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(st).ToArray();
                        var ws = oben.Sum(x => x.Value);
                        for (var j = 0; j < st; j++)
                        {
                            bo[(i * st) + j] = j < oben.Length ? oben[j].Key : 0;
                            we[(i * st) + j] = j < oben.Length ? oben[j].Value / ws : 0f;
                        }
                        gewichte++;
                    }
                    if (NahtGegenprobe)
                    {
                        // Gegenprobe der Naht-Pruefung: jede Teilflaeche fuer sich (Stand bis zum Fund 14.12.), die Naht muss rot werden
                        if (neuJe[k].TryGetValue(i, out var qj) && qj.DistanceTo(p[i]) > 1e-6f) { p[i] = qj; bewegt++; }
                    }
                    else if (lageVor.TryGetValue(key, out var lv))
                    {
                        var q = lv.Summe / lv.Anzahl;
                        if (q.DistanceTo(p[i]) > 1e-6f) { p[i] = q; bewegt++; }
                    }
                }
                ar[(int)Mesh.ArrayType.Vertex] = p;
                if (mitGewicht) { ar[(int)Mesh.ArrayType.Bones] = bo; ar[(int)Mesh.ArrayType.Weights] = we; }
                {
                    // Bauzeile: Randschleifen, die nach dem Glaetten in Ruhe noch zacken (ueber 2 mm), mit Klasse und Lage
                    var (rs, _) = FigurSaum.Schleifen(p, (int[])ar[(int)Mesh.ArrayType.Index]);
                    foreach (var x in rs)
                    {
                        var z = FigurSaum.Zacke([.. x.Select(q => p[q])]);
                        if (z <= 0.002f) { continue; }
                        var mi = x.Aggregate(Vector3.Zero, (u, q) => u + p[q]) / x.Count;
                        Melde(string.Create(CultureInfo.InvariantCulture, $"  saum rest-zacke {kleidung} {m.Name} teil {k}: ecken {x.Count} zacke {z * 1000:0.0} mm bei {mi.X:0.000},{mi.Y:0.000},{mi.Z:0.000}{(alterRand is null ? "" : " (2. durchgang)")}"));
                    }
                }
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
                neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
            }
            Melde($"  saum gerade {kleidung} {m.Name}: ecken bewegt {bewegt}, gewichte gemittelt {gewichte}{(alterRand is null ? "" : $", schnittkanten bisher {schnittKanten}, verdeckte raender bisher {verdeckteRaender}, teil-laeufe bisher {teilLaeufe}")}");
            if (bewegt > 0 || gewichte > 0) { neu.ResourceName = m.Mesh.ResourceName; m.Mesh = neu; }
        }
    }

    /// <summary>Nur fuer Vergleichsbilder (Schalter B2VSTRUMPF=aus): Bau ohne Strumpf (Stand vor P12-945).</summary>
    public static bool StrumpfAus => System.Environment.GetEnvironmentVariable("B2VSTRUMPF") == "aus";

    /// <summary>Radlerhose unter Rock und Kleid (feste Farbe, K2).</summary>
    public static bool IstRadler(string material) => material.Contains("KW_radler_", StringComparison.Ordinal);

    /// <summary>So weit (m) endet die Radlerhose mindestens ueber dem Saum von Rock und Kleid (4 cm reichten im Gehen nicht: das Bein
    /// schwingt vor, der Saum bleibt zurueck; Fund volle Figurpruefung 14.12.). A 1.65.0 Teil 5: 16 cm (bei 10 cm im Springen und Joggen noch
    /// sichtbar, bluse_rock 9, kleid 5 Bilder).</summary>
    public const float RadlerRand = 0.16f;

    /// <summary>Hoechstens so viele Dreiecke hat ein Inselchen, das nach dem Schnitt verdeckter Teile mit weg kommt.</summary>
    public const int InselDreiecke = 4;

    /// <summary>Entfernt aus <paramref name="behalten"/> kleine Inseln (zusammenhaengend ueber Kanten, nach Lage verschweisst), die in
    /// der Quelle <paramref name="quelle"/> Nachbarn hatten, die jetzt alle fehlen. Gibt die Zahl entfernter Dreiecke zurueck.</summary>
    private static int InselnWeg(Vector3[] p, int[] quelle, List<int> behalten)
    {
        var rep = new Dictionary<(long, long, long), int>();
        var w = new int[p.Length];
        for (var i = 0; i < p.Length; i++)
        {
            var key = ((long)Math.Round(p[i].X / 0.0002f), (long)Math.Round(p[i].Y / 0.0002f), (long)Math.Round(p[i].Z / 0.0002f));
            if (!rep.TryGetValue(key, out var r)) { r = i; rep[key] = i; }
            w[i] = r;
        }
        static (int, int) K(int a, int b) => a < b ? (a, b) : (b, a);
        var kantenQuelle = new Dictionary<(int, int), int>();
        for (var t = 0; t + 2 < quelle.Length; t += 3)
        {
            for (var e = 0; e < 3; e++) { var k = K(w[quelle[t + e]], w[quelle[t + ((e + 1) % 3)]]); kantenQuelle[k] = kantenQuelle.GetValueOrDefault(k) + 1; }
        }
        var n = behalten.Count / 3;
        var jeKante = new Dictionary<(int, int), List<int>>();
        for (var t = 0; t < n; t++)
        {
            for (var e = 0; e < 3; e++)
            {
                var k = K(w[behalten[(3 * t) + e]], w[behalten[(3 * t) + ((e + 1) % 3)]]);
                (jeKante.TryGetValue(k, out var l) ? l : jeKante[k] = []).Add(t);
            }
        }
        var teil = new int[n];
        Array.Fill(teil, -1);
        var weg = new HashSet<int>();
        for (var s0 = 0; s0 < n; s0++)
        {
            if (teil[s0] >= 0) { continue; }
            var gruppe = new List<int> { s0 };
            teil[s0] = s0;
            for (var g = 0; g < gruppe.Count && gruppe.Count <= InselDreiecke; g++)
            {
                var t = gruppe[g];
                for (var e = 0; e < 3; e++)
                {
                    foreach (var u in jeKante[K(w[behalten[(3 * t) + e]], w[behalten[(3 * t) + ((e + 1) % 3)]])])
                    {
                        if (teil[u] < 0) { teil[u] = s0; gruppe.Add(u); }
                    }
                }
            }
            if (gruppe.Count > InselDreiecke) { continue; }
            // Rand der Insel jetzt; in der Quelle war mindestens eine dieser Kanten innen (zwei Dreiecke) -> Nachbar wurde geschnitten
            var warVerbunden = gruppe.Any(t => Enumerable.Range(0, 3).Any(e =>
            {
                var k = K(w[behalten[(3 * t) + e]], w[behalten[(3 * t) + ((e + 1) % 3)]]);
                return jeKante[k].Count == 1 && kantenQuelle.GetValueOrDefault(k) >= 2;
            }));
            if (warVerbunden) { weg.UnionWith(gruppe); }
        }
        if (weg.Count == 0) { return 0; }
        var neu = new List<int>();
        for (var t = 0; t < n; t++) { if (!weg.Contains(t)) { neu.AddRange([behalten[3 * t], behalten[(3 * t) + 1], behalten[(3 * t) + 2]]); } }
        behalten.Clear();
        behalten.AddRange(neu);
        return weg.Count;
    }

    /// <summary>Halsansatz (Knochen neck_01) im Raum der Kleidungsnetze: Umkehrung der Bindung des Knochens (das Skelett kann anders
    /// skaliert sein als die Netze).</summary>
    private static Vector3 NackenImNetz(Skeleton3D sk, List<MeshInstance3D> outfit)
    {
        foreach (var m in outfit.Where(x => x.Skin is not null))
        {
            for (var i = 0; i < m.Skin.GetBindCount(); i++)
            {
                if (FigurNetz.KnochenName(sk, m.Skin, i) == "neck_01") { return m.Skin.GetBindPose(i).AffineInverse().Origin; }
            }
        }
        throw new InvalidOperationException("neck_01 in keiner Bindung der Kleidung");
    }

    private void InnenVerdeckt(List<MeshInstance3D> outfit, string kleidung, Vector3 nacken)
    {
        // oberer Rand der Schuhe (hoechste Ecke, Netz-Raum wie die Strahlen unten); ohne Schuh nie (keine Hose-Ausnahme)
        var schuhOben = outfit.Where(x => IstSchuh(x.Name.ToString())).SelectMany(x => Enumerable.Range(0, x.Mesh.GetSurfaceCount())
            .SelectMany(k => (Vector3[])x.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex])).Select(q => q.Y).DefaultIfEmpty(float.NegativeInfinity).Max();
        var aussen = new List<(Vector3 A, Vector3 B, Vector3 C, Aabb Box)>();
        foreach (var m in outfit)
        {
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var mn = m.GetActiveMaterial(k)?.ResourceName ?? "";
                if (IstInnen(mn) || IstRadler(mn)) { continue; }
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var idx = (int[])ar[(int)Mesh.ArrayType.Index];
                for (var i = 0; i + 2 < idx.Length; i += 3)
                {
                    var (a, b, c) = (p[idx[i]], p[idx[i + 1]], p[idx[i + 2]]);
                    aussen.Add((a, b, c, new Aabb(a, Vector3.Zero).Expand(b).Expand(c)));
                }
            }
        }
        bool Verdeckt(Vector3 o, Vector3 d, float weit = InnenSuche)
        {
            var ziel = new Aabb(o, Vector3.Zero).Expand(o + (d * weit)).Grow(0.001f);
            foreach (var (a, b, c, box) in aussen)
            {
                if (!box.Intersects(ziel)) { continue; }
                var t = Treffer(o, d, a, b, c);
                if (t > 0.0002f && t < weit) { return true; }
            }
            return false;
        }
        float Abstand(Vector3 o, Vector3 d, float weit)
        {
            var ziel = new Aabb(o, Vector3.Zero).Expand(o + (d * weit)).Grow(0.001f);
            var best = float.MaxValue;
            foreach (var (a, b, c, box) in aussen)
            {
                if (!box.Intersects(ziel)) { continue; }
                var t = Treffer(o, d, a, b, c);
                if (t > 0.0002f && t < weit && t < best) { best = t; }
            }
            return best;
        }
        // A 1.66.0 (Weisung P12-974, Fund Nico: Hosenbund zackig, Pullover sticht in Streifen unten heraus): unterer Saum der deckenden
        // Teile (Stoffe nicht innen, ohne Hose, Schuh, Kopfbedeckung, nur Rumpf-Naehe) je Richtung um die Koerperachse. Dicht ueber diesem
        // Saum (SaumFrei) wird nichts geschnitten: in Bewegung hebt sich der Saum, die Schnittkante darunter waere sichtbar.
        var saumUnten = SaumTabelle(outfit);
        foreach (var m in outfit)
        {
            var amSaum = 0;
            var neu = new ArrayMesh();
            var weg = 0;
            var alle = 0;
            var zurueckGeholt = 0;
            var inselWeg = 0;
            var saumBleibt = 0;
            var istHose = IstHose(m.Name.ToString());
            var geschoben = 0;
            // Vorlauf (A 1.65.0): Verschiebung des Jeansbunds je Lage fuer alle Teilflaechen dieses Teils sammeln (erste Teilflaeche
            // mit dieser Lage gewinnt), damit Ecken derselben Lage in jeder Teilflaeche gleich verschoben werden
            var schubTeil = new Dictionary<(long, long, long), Vector3>();
            for (var k = 0; k < m.Mesh.GetSurfaceCount() && kleidung == "alltag"; k++)
            {
                if (!IstInnen(m.GetActiveMaterial(k)?.ResourceName ?? "")) { continue; }
                static (long, long, long) Lage(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var idx = (int[])ar[(int)Mesh.ArrayType.Index];
                var nach = new Dictionary<(long, long, long), Vector3>();
                for (var i = 0; i + 2 < idx.Length; i += 3)
                {
                    var n = (p[idx[i + 1]] - p[idx[i]]).Cross(p[idx[i + 2]] - p[idx[i]]);
                    for (var j = 0; j < 3; j++) { nach[Lage(p[idx[i + j]])] = nach.GetValueOrDefault(Lage(p[idx[i + j]])) + n; }
                }
                var mitteU = p.Aggregate(Vector3.Zero, (x, q) => x + q) / Math.Max(1, p.Length);
                var weg0 = 0;
                foreach (var q in p)
                {
                    var n = nach.GetValueOrDefault(Lage(q));
                    var r = new Vector3(q.X - mitteU.X, 0f, q.Z - mitteU.Z);
                    weg0 += n.Dot(r) > 0f ? 1 : -1;
                }
                var aussenZeichen = weg0 >= 0 ? 1f : -1f;
                var schub = new Dictionary<(long, long, long), Vector3>();
            for (var v = 0; v < p.Length; v++)
            {
                if (p[v].Y <= AlltagDurchAb || schub.ContainsKey(Lage(p[v]))) { continue; }
                var n = nach.GetValueOrDefault(Lage(p[v]));
                if (n.LengthSquared() < 1e-14f) { continue; }
                var d = n.Normalized() * aussenZeichen;
                if (Verdeckt(p[v], d)) { continue; }
                var t = Abstand(p[v], -d, AlltagSchieben);
                if (t < AlltagSchieben) { schub[Lage(p[v])] = -d * (t + AlltagHinter); }
            }
                foreach (var (lage, sv) in schub) { schubTeil.TryAdd(lage, sv); }
            }
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var mat = m.GetActiveMaterial(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var idx = (int[])ar[(int)Mesh.ArrayType.Index];
                if (IstRadler(mat?.ResourceName ?? ""))
                {
                    // A 1.64.0 (Weisung P12-925 K2: "rechts am Oberschenkel schaut ein schwarzes Stueck der Radlerhose unter dem Saum vor,
                    // links eine schwarze Linie ... sie darf nur nicht einseitig sichtbar sein"): die Radlerhose bleibt nur, wo Rock oder Kleid
                    // sie auch RadlerRand tiefer noch bedeckt (waagerecht nach aussen gesucht); so endet sie ueberall mindestens RadlerRand
                    // ueber dem Saum, auf beiden Beinen gleich
                    bool Bedeckt(Vector3 q)
                    {
                        var r = new Vector3(q.X, 0f, q.Z);
                        var tief = q - new Vector3(0f, RadlerRand, 0f);
                        foreach (var d in new[] { new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -1f), new Vector3(1f, 0f, 0f), new Vector3(-1f, 0f, 0f) })
                        {
                            if (d.Dot(r) < -0.02f) { continue; }
                            if (!Verdeckt(tief, d)) { return false; }
                        }
                        return true;
                    }
                    var gut = p.Select(Bedeckt).ToArray();
                    var behalten = new List<int>();
                    for (var i = 0; i + 2 < idx.Length; i += 3)
                    {
                        alle++;
                        if (!(gut[idx[i]] && gut[idx[i + 1]] && gut[idx[i + 2]])) { weg++; continue; }
                        behalten.AddRange([idx[i], idx[i + 1], idx[i + 2]]);
                    }
                    ar[(int)Mesh.ArrayType.Index] = behalten.ToArray();
                }
                else if (IstInnen(mat?.ResourceName ?? ""))
                {
                    // Normale je Ecke aus den Dreiecken (nach der Flaeche gewichtet), gleiche Lage = gleiche Normale (Naehte der UV)
                    var nach = new Dictionary<(long, long, long), Vector3>();
                    (long, long, long) Lage(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));
                    for (var i = 0; i + 2 < idx.Length; i += 3)
                    {
                        var n = (p[idx[i + 1]] - p[idx[i]]).Cross(p[idx[i + 2]] - p[idx[i]]);
                        for (var j = 0; j < 3; j++) { nach[Lage(p[idx[i + j]])] = nach.GetValueOrDefault(Lage(p[idx[i + j]])) + n; }
                    }
                    // Aussenseite: die Richtung der Normale aus dem Kreuzprodukt, die bei den meisten Ecken von der senkrechten Achse
                    // durch die Mitte des Unterteils weg zeigt (Mehrheit, damit die Reihenfolge der Ecken der Quelle keine Rolle spielt)
                    var mitteU = p.Aggregate(Vector3.Zero, (x, q) => x + q) / Math.Max(1, p.Length);
                    var weg0 = 0;
                    foreach (var q in p)
                    {
                        var n = nach.GetValueOrDefault(Lage(q));
                        var r = new Vector3(q.X - mitteU.X, 0f, q.Z - mitteU.Z);
                        weg0 += n.Dot(r) > 0f ? 1 : -1;
                    }
                    var aussenZeichen = weg0 >= 0 ? 1f : -1f;
                    if (kleidung == "alltag")
                    {
                        // Fund 14.12. (Pruefung Oberteil frau alltag rot, Weisung P12-934: "Fremde Farbe im Oberteil Alltag" weiter beheben):
                        // der Bund der Jeans liegt hinten und seitlich bis AlltagSchieben AUSSEN vor dem Pullover-Saum; wo der Saum Kerben
                        // hat, sieht man dort die Jeans im Pullover. Solche Ecken (nicht schon verdeckt, Pullover knapp innen) gehen
                        // AlltagHinter hinter den Pullover; gleiche Lage = gleiche Verschiebung (Naehte der UV bleiben zu)
                        // A 1.65.0 (Fund der Naht-Pruefung, FigurNaht): die Verschiebung gilt je Lage fuer das ganze Kleidungsteil (alle
                        // Teilflaechen, Vorlauf unten); bis A 1.64.0 je Teilflaeche, die Naht am Jeansbund riss bis 20 mm auf
                        var schub = schubTeil;
                        for (var v = 0; v < p.Length; v++)
                        {
                            if (schub.TryGetValue(Lage(p[v]), out var s)) { p[v] += s; geschoben++; }
                        }
                        ar[(int)Mesh.ArrayType.Vertex] = p;
                        if (schub.Count > 0)
                        {
                            nach.Clear();
                            for (var i = 0; i + 2 < idx.Length; i += 3)
                            {
                                var n = (p[idx[i + 1]] - p[idx[i]]).Cross(p[idx[i + 2]] - p[idx[i]]);
                                for (var j = 0; j < 3; j++) { nach[Lage(p[idx[i + j]])] = nach.GetValueOrDefault(Lage(p[idx[i + j]])) + n; }
                            }
                        }
                    }
                    var verdeckt = new bool[p.Length];
                    for (var v = 0; v < p.Length; v++)
                    {
                        var n = nach.GetValueOrDefault(Lage(p[v]));
                        if (n.LengthSquared() < 1e-14f) { continue; }
                        // Alltag (Fund Hilfs-Thread 14.12., P12-917 Punkt 4: Jeans sticht hinten in der Taille durch den Pullover): dort
                        // liegt die Hose auch dann verdeckt, wenn der Pullover knapp (AlltagDurch) INNEN unter ihr liegt; man sieht dann
                        // den Pullover statt der durchstechenden Hose
                        verdeckt[v] = Verdeckt(p[v], n.Normalized() * aussenZeichen)
                            || (kleidung == "alltag" && p[v].Y > AlltagDurchAb && Verdeckt(p[v], -n.Normalized() * aussenZeichen, AlltagDurch));
                    }
                    var behalten = new List<int>();
                    var geschnitten = new List<(int, int, int)>();
                    for (var i = 0; i + 2 < idx.Length; i += 3)
                    {
                        alle++;
                        var (a, b, c) = (idx[i], idx[i + 1], idx[i + 2]);
                        var mitte = (p[a] + p[b] + p[c]) / 3f;
                        var nm = (p[b] - p[a]).Cross(p[c] - p[a]);
                        var mitteVerdeckt = nm.LengthSquared() > 1e-14f && (Verdeckt(mitte, nm.Normalized() * aussenZeichen)
                            || (kleidung == "alltag" && mitte.Y > AlltagDurchAb && Verdeckt(mitte, -nm.Normalized() * aussenZeichen, AlltagDurch)));
                        // Fund 14.12. (Pruefung Nacken mann anzug rot 7 von 1359, A 1.63.0 0): unter dem Kragen des Sakkos fehlte beim
                        // Joggen das Hemd (geschnitten) und darunter die Haut; man sah unten am Nacken hindurch. Am Hals (NackenFrei um den
                        // Halsansatz) und ueber der Schulterlinie (SchulterFrei unter dem Halsansatz; dort deckte in A 1.63.0 das Hemd
                        // hinten die Strahlen beim Joggen) bleibt die Unterschicht ganz wie in A 1.63.0.
                        // Nur Anzug: beim Hemd unter Jacke und Unterhemd unter Hemd (Lauf 14.12. 23:00 MEZ) stach die behaltene Unterschicht
                        // am Hals durch (Oberteil mann hemd 11, jacke 46 Bilder rot); dort schneidet der Schnitt wie vorher.
                        var amHals = kleidung == "anzug" && (mitte.DistanceTo(nacken) < NackenFrei || mitte.Y > nacken.Y - SchulterFrei);
                        // A 1.65.0 (Weisung P12-945 Frage 2, Fund Pruefung "Loch": Schlitz am Jeans-Saum Frau): HoseBisSchuh zieht den Saum bis
                        // 14,5 cm in den Schuh; die langen Dreiecke dazwischen reichen von ueber dem Schuh bis hinein und galten als verdeckt
                        // (Strahl trifft den Schuh). Ihr Schnitt (mit den danach weggenommenen Inselchen) riss bis 12 cm hohe Schlitze ueber dem
                        // Schuh. Dreiecke der Hose unter KnoechelHoehe bleiben darum ganz (im Schuh sieht man sie nie); der Schnitt verdeckter
                        // Teile ist fuer die Hose unter dem Pullover an der Taille gedacht.
                        var ueberSchuh = istHose && schuhOben > float.NegativeInfinity && Math.Min(p[a].Y, Math.Min(p[b].Y, p[c].Y)) < KnoechelHoehe;
                        if (ueberSchuh && verdeckt[a] && verdeckt[b] && verdeckt[c] && mitteVerdeckt) { saumBleibt++; }
                        else if (verdeckt[a] && verdeckt[b] && verdeckt[c] && mitteVerdeckt && !amHals
                            && Math.Min(p[a].Y, Math.Min(p[b].Y, p[c].Y)) < saumUnten[SaumSektor(mitte)] + SaumFrei && !SaumFreiAus) { amSaum++; }
                        else if (verdeckt[a] && verdeckt[b] && verdeckt[c] && mitteVerdeckt && !amHals) { weg++; geschnitten.Add((a, b, c)); continue; }
                        behalten.Add(a);
                        behalten.Add(b);
                        behalten.Add(c);
                    }
                    // Fund volle Figurpruefung 14.12. (Durchblick rot: mann alltag/anzug/hemd/jacke, frau hosenanzug, je 1-Dreieck-Loecher):
                    // wo der Schnitt nur einzelne Dreiecke mitten in der Unterschicht nahm, blieb ein kleines Loch (Randschleife bis
                    // FigurNetz.LochEcken). Solche Dreiecke kommen zurueck, bis der Schnitt kein neues kleines Loch mehr macht; Loecher
                    // der Quelle bleiben, wie sie sind (zurueck kommen nur geschnittene Dreiecke).
                    string Zeichen(int[] l) => string.Join(";", l.Select(q => $"{Math.Round(p[q].X * 5000)},{Math.Round(p[q].Y * 5000)},{Math.Round(p[q].Z * 5000)}").Order());
                    var vorher = FigurNetz.Loecher(p, idx, null, SchnittLochEcken, SchnittLochGroesse).Select(Zeichen).ToHashSet();
                    for (var runde = 0; runde < 8; runde++)
                    {
                        var loecher = FigurNetz.Loecher(p, [.. behalten], null, SchnittLochEcken, SchnittLochGroesse).Where(l => !vorher.Contains(Zeichen(l))).ToList();
                        if (loecher.Count == 0 || geschnitten.Count == 0) { break; }
                        var zurueck = new List<(int, int, int)>();
                        foreach (var l in loecher)
                        {
                            var box = new Aabb(p[l[0]], Vector3.Zero);
                            foreach (var q in l) { box = box.Expand(p[q]); }
                            box = box.Grow(0.001f);
                            zurueck.AddRange(geschnitten.Where(t => box.HasPoint((p[t.Item1] + p[t.Item2] + p[t.Item3]) / 3f)));
                        }
                        if (zurueck.Count == 0) { break; }
                        foreach (var t in zurueck.Distinct())
                        {
                            geschnitten.Remove(t);
                            behalten.AddRange([t.Item1, t.Item2, t.Item3]);
                            weg--;
                            zurueckGeholt++;
                        }
                    }
                    // Fund 14.12. (Durchblick rot: Anzug-Hemd 12, Hosenanzug-Top 6, Alltag-Hose 2): mitten im geschnittenen Bereich blieben
                    // einzelne Dreiecke stehen (eine Ecke knapp nicht verdeckt). Ein solches Inselchen hat ringsum nur Rand und zaehlt in
                    // der Pruefung wie ein Loch. Inseln aus hoechstens InselDreiecke Dreiecken, deren Nachbarn in der Quelle alle
                    // geschnitten sind, liegen selbst im Verdeckten und kommen mit weg (Inseln der Quelle bleiben).
                    var iw = InselnWeg(p, idx, behalten);
                    // Lauf 14.12. 23:00 MEZ (Durchblick alltag: Loch im Hosenbund, 3 und 7 Ecken): bleibt nach dem Inselschnitt ein neues
                    // kleines Loch (z. B. eine Insel hing nur ueber eine Ecke an der Hose), kommen die geschnittenen Dreiecke zurueck, die
                    // eine Ecke mit dem Loch teilen, bis kein neues Loch mehr bleibt (hoechstens 8 Runden)
                    for (var runde = 0; runde < 8; runde++)
                    {
                        var neue = FigurNetz.Loecher(p, [.. behalten], null, SchnittLochEcken, SchnittLochGroesse).Where(l => !vorher.Contains(Zeichen(l))).ToList();
                        if (neue.Count == 0) { break; }
                        var ecken = neue.SelectMany(l => l).Select(q => Lage(p[q])).ToHashSet();
                        var zurueck = geschnitten.Where(t => ecken.Contains(Lage(p[t.Item1])) || ecken.Contains(Lage(p[t.Item2])) || ecken.Contains(Lage(p[t.Item3]))).ToList();
                        if (zurueck.Count == 0) { break; }
                        foreach (var t in zurueck)
                        {
                            geschnitten.Remove(t);
                            behalten.AddRange([t.Item1, t.Item2, t.Item3]);
                            weg--;
                            zurueckGeholt++;
                        }
                    }
                    inselWeg += iw;
                    ar[(int)Mesh.ArrayType.Index] = behalten.ToArray();
                }
                var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / p.Length;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
                neu.SurfaceSetMaterial(k, mat);
            }
            if (alle > 0)
            {
                Melde(string.Create(CultureInfo.InvariantCulture, $"  innen verdeckt {kleidung} halsansatz ({nacken.X:0.000},{nacken.Y:0.000},{nacken.Z:0.000})"));
                Melde($"  innen verdeckt {kleidung} {m.Name}: dreiecke {alle}, weg {weg}, gegen kleine Loecher zurueck {zurueckGeholt}, inseln weg {inselWeg}, hinter den Pullover {geschoben}, ueber dem schuh behalten {saumBleibt}, am saum behalten {amSaum}");
                if (weg > 0 || geschoben > 0) { neu.ResourceName = m.Mesh.ResourceName; m.Mesh = neu; }
            }
        }
    }

    /// <summary>Abstand entlang d bis zum Dreieck (beide Seiten), sonst float.MaxValue.</summary>
    private static float Treffer(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a;
        var e2 = c - a;
        var pv = d.Cross(e2);
        var det = e1.Dot(pv);
        if (MathF.Abs(det) < 1e-12f) { return float.MaxValue; }
        var inv = 1f / det;
        var tv = o - a;
        var uu = tv.Dot(pv) * inv;
        if (uu < 0f || uu > 1f) { return float.MaxValue; }
        var qv = tv.Cross(e1);
        var vv = d.Dot(qv) * inv;
        if (vv < 0f || uu + vv > 1f) { return float.MaxValue; }
        return e2.Dot(qv) * inv;
    }

    /// <summary>So weit reicht die Haut des Unterarms in den Aermel (P12-885: 6 cm, vorher 2 cm). A 1.65.0 (Weisung P12-940 Punkt 1,
    /// Pruefszene "Aermel hohl"): der ganze Unterarm bis zum Ellbogen bleibt unter dem Aermel. Mit 6 cm sah man beim Joggen (Arm
    /// angewinkelt, Blick in die Aermeloeffnung) hinter der Hand in einen leeren Aermel bis zum Ellbogen (seit A 1.63.0).</summary>
    public const float Aermeltiefe = 1f;

    /// <summary>A 1.66.0 (P12-974): unterer Saum (m, Ruhe) der deckenden Teile je Richtung um die Koerperachse (Stoffe nicht innen,
    /// ohne Hose, Schuh, Kopfbedeckung, nur Ecken bis SaumRumpf von der Achse); ohne deckendes Teil +unendlich.</summary>
    private static float[] SaumTabelle(List<MeshInstance3D> outfit)
    {
        var saum = Enumerable.Repeat(float.PositiveInfinity, SaumSektoren).ToArray();
        foreach (var m in outfit.Where(x => !IstSchuh(x.Name.ToString()) && !FigurNetz.IstKopfbedeckung(x.Name) && !IstHose(x.Name.ToString())))
        {
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var mn = m.GetActiveMaterial(k)?.ResourceName ?? "";
                if (IstInnen(mn) || IstRadler(mn)) { continue; }
                foreach (var q in (Vector3[])m.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex])
                {
                    if (new Vector2(q.X, q.Z).Length() > SaumRumpf) { continue; }
                    var s0 = SaumSektor(q);
                    saum[s0] = Math.Min(saum[s0], q.Y);
                }
            }
        }
        return saum;
    }

    /// <summary>A 1.66.0 (Gegenprobe Durchblick blind auf zj): oberer Rand der unteren Teile (Hose, Beine, Rock: reicht unter
    /// UntenBis, ohne Schuh und Kopfbedeckung, Stoffe nicht innen) je Richtung, nur Rumpf-Naehe; -unendlich = kein unteres Teil.</summary>
    private static float[] BundTabelle(List<MeshInstance3D> outfit)
    {
        var bund = Enumerable.Repeat(float.NegativeInfinity, SaumSektoren).ToArray();
        foreach (var m in outfit.Where(x => !IstSchuh(x.Name.ToString()) && !FigurNetz.IstKopfbedeckung(x.Name)))
        {
            var lagen = Enumerable.Range(0, m.Mesh.GetSurfaceCount())
                .Where(k => !IstInnen(m.GetActiveMaterial(k)?.ResourceName ?? "") && !IstRadler(m.GetActiveMaterial(k)?.ResourceName ?? ""))
                .SelectMany(k => (Vector3[])m.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex]).ToList();
            if (lagen.Count == 0 || lagen.Min(q => q.Y) >= UntenBis) { continue; }
            foreach (var q in lagen.Where(q => new Vector2(q.X, q.Z).Length() <= SaumRumpf))
            {
                var s0 = SaumSektor(q);
                bund[s0] = Math.Max(bund[s0], q.Y);
            }
        }
        return bund;
    }

    /// <summary>Ein Teil, das tiefer als diese Hoehe reicht, ist ein unteres Teil (Hose, Beine, Rock) fuer die BundTabelle.</summary>
    private const float UntenBis = 0.6f;

    /// <summary>Richtung (Sektor) einer Lage um die senkrechte Koerperachse.</summary>
    private static int SaumSektor(Vector3 q) => (int)MathF.Floor(((MathF.Atan2(q.Z, q.X) / MathF.Tau) + 1f) * SaumSektoren) % SaumSektoren;

    /// <summary>A 1.66.0 (Weisung P12-974 Punkt 2, Fund Nico: "von unten sieht man in den Pullover hinein, Haut und Innenseite"): die Haut des
    /// Rumpfs (erster Knochen der Ecke im Rumpf, wie die Pruefung "Haut") bleibt unter den deckenden Teilen ab HautSaumUnten unter ihrem Saum
    /// ganz stehen und wird HautSaumZug zur Koerperachse gezogen. Bis A 1.65.0 fiel der ganze bedeckte Rumpf weg, der Pullover war von unten
    /// hohl (Blick bis zum Hals); ein Hautring nur am Saum (Probe 17.12., 10 cm) liess den Blick durch den Ring offen.</summary>
    public const float HautSaumUnten = 0.03f, HautSaumZug = 0.012f;

    /// <summary>Nur fuer Gegenprobe/Vergleich (B2HAUTSAUM=aus): Rumpf-Haut wie bis A 1.65.0.</summary>
    /// <summary>A 1.66.0 Teil 12: so weit (m) innerhalb der Rumpf-Haut beginnt die Suche nach dem Stoff (Stoff kann in der Quelle tief in der Brust liegen); Schalter B2HAUTSTOFF=aus.</summary>
    public const float HautStoffNaehe = 0.06f;

    /// <summary>A 1.66.0 Teil 12: so viel Luft (m) muss zwischen Rumpf-Haut und naechstem Stoff sein, damit die Haut unter dem Saum bleibt.</summary>
    public const float HautLuft = 0.015f;

    /// <summary>A 1.66.0 Teil 14 (P12-989 N1): so hoch (m) ueber dem Saum des Oberteils reicht das Haut-Band unter dem Saum.</summary>
    public const float HautSaumOben = 0.12f;

    /// <summary>A 1.66.0 Teil 14 (Nico 19:47, Hals schwebt): so weit (m) unter dem Hals bleibt die Rumpf-Haut als Kragen-Band.</summary>
    public const float HautKragenUnten = 0.06f;

    /// <summary>A 1.66.0 Teil 12: Luft (m) von einer Rumpf-Haut-Ecke waagerecht nach aussen bis zum ersten Stoff-Dreieck (auch negativ: Stoff
    /// bis HautStoffNaehe innerhalb der Haut); kein Stoff in HautStoffNaehe innen bis 0,10 m aussen = unendlich.</summary>
    private static float LuftZumStoff(List<(Vector3 A, Vector3 B, Vector3 C)> stoff, Vector3 q0, Vector3? richtung = null)
    {
        var d = richtung ?? new Vector3(q0.X, 0f, q0.Z);
        if (d.Length() < 1e-4f) { return float.PositiveInfinity; }
        d = d.Normalized();
        var o = q0 - (d * HautStoffNaehe);
        var best = float.PositiveInfinity;
        foreach (var (a, b, c) in stoff)
        {
            var e1 = b - a; var e2 = c - a;
            var pv = d.Cross(e2);
            var det = e1.Dot(pv);
            if (MathF.Abs(det) < 1e-9f) { continue; }
            var tv = o - a;
            var u = tv.Dot(pv) / det;
            if (u < 0f || u > 1f) { continue; }
            var qv = tv.Cross(e1);
            var w = d.Dot(qv) / det;
            if (w < 0f || u + w > 1f) { continue; }
            var t = e2.Dot(qv) / det;
            if (t >= 0f && t <= HautStoffNaehe + 0.10f) { best = MathF.Min(best, t - HautStoffNaehe); }
        }
        return best;
    }

    private static bool HautStoffAus => System.Environment.GetEnvironmentVariable("B2HAUTSTOFF") == "aus";

    private static bool HautSaumAus => System.Environment.GetEnvironmentVariable("B2HAUTSAUM") == "aus";

    // ---------- Haut-Schnitt (P12-852 Hand/Unterarm automatisch, Kopf/Hals immer; P12-855 Kopfhaut unter Kopfbedeckung) ----------
    private static (ArrayMesh Netz, string[] Sichtbar, string JeGruppe) HautSchnitt(Skeleton3D sk, MeshInstance3D m, List<MeshInstance3D> outfit, List<MeshInstance3D> haube)
    {
        FigurFaecher? kf = null;
        var kopfKn = sk.FindBone("Head");
        if (haube.Count > 0)
        {
            var hl = haube.SelectMany(x => FigurNetz.HautVon(sk, x, null)).ToList();
            kf = new FigurFaecher(sk, kopfKn, hl, FigurFaecher.MitteVon(sk, kopfKn, hl));
        }
        var behalte = new HashSet<string> { "Head", "neck_01" };
        var oPunkte = outfit.SelectMany(o => Enumerable.Range(0, o.Mesh.GetSurfaceCount()).SelectMany(k => (Vector3[])o.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex])).ToArray();
        var gitter = new Dictionary<(int, int, int), List<Vector3>>();
        foreach (var q in oPunkte)
        {
            var key = ((int)Mathf.Floor(q.X / 0.04f), (int)Mathf.Floor(q.Y / 0.04f), (int)Mathf.Floor(q.Z / 0.04f));
            if (!gitter.TryGetValue(key, out var l)) { gitter[key] = l = []; }
            l.Add(q);
        }
        bool Bedeckt(Vector3 v)
        {
            var (x, y, z) = ((int)Mathf.Floor(v.X / 0.04f), (int)Mathf.Floor(v.Y / 0.04f), (int)Mathf.Floor(v.Z / 0.04f));
            for (var a = -1; a <= 1; a++)
            {
                for (var b = -1; b <= 1; b++)
                {
                    for (var c = -1; c <= 1; c++)
                    {
                        if (gitter.TryGetValue((x + a, y + b, z + c), out var l) && l.Any(q => (q - v).LengthSquared() < 0.0016f)) { return true; }
                    }
                }
            }
            return false;
        }
        // nur Hand und Unterarm koennen bei diesen Kleidungen frei liegen (Fuss, Wade, Oberarm unter Kleidung nie: Durchstich)
        var frei = new HashSet<string> { "hand", "unterarm" };
        var zahl = new SortedDictionary<string, (int Alle, int Bedeckt)>();
        var hk = FigurNetz.HautVon(sk, m, null);
        foreach (var h in hk)
        {
            foreach (var v in h.Punkte)
            {
                var g = FigurNetz.Gruppe(sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]));
                if (g == "") { continue; }
                var (al, be) = zahl.GetValueOrDefault(g);
                zahl[g] = (al + 1, be + (Bedeckt(h.V[v]) ? 1 : 0));
            }
        }
        // Kleidung mit eigener Hand (Handschuh, B2P-32 Fund: Fingerspitzen der Haut stachen beim Faustschluss als Splitter heraus):
        // hat die Kleidung mindestens ein Drittel so viele Hand-Ecken wie die Haut, ersetzt sie die Hand ganz (Aermel zaehlen zum
        // Unterarm und ersetzen ihn nie: hochgekrempelte Aermel zeigen den Unterarm).
        var oZahl = new Dictionary<string, int>();
        foreach (var o in outfit)
        {
            foreach (var oh in FigurNetz.HautVon(sk, o, null))
            {
                foreach (var v in oh.Punkte)
                {
                    var g = FigurNetz.Gruppe(sk.GetBoneName(oh.Knochen[oh.Bo[(v * oh.St) + FigurNetz.Staerkster(oh, v)]]));
                    if (g != "") { oZahl[g] = oZahl.GetValueOrDefault(g) + 1; }
                }
            }
        }
        var ersetzt = zahl.Where(x => x.Key == "hand" && oZahl.GetValueOrDefault(x.Key) * 3 >= x.Value.Alle).Select(x => x.Key).ToHashSet();
        var sichtbar = zahl.Where(x => x.Value.Alle > 0 && (float)x.Value.Bedeckt / x.Value.Alle < 0.5f && frei.Contains(x.Key) && !ersetzt.Contains(x.Key)).Select(x => x.Key).ToList();
        // A 1.64.0 (Weisung P12-918 Punkt 8, Nico 14.12.2026 09:03: "da guckt die dunkelblaue Hose zwischen Hand und Pullover durch"):
        // ist die Hand frei, ist auch der Unterarm frei und reicht Aermeltiefe in den Aermel (Schnitt entlang der Achse wie unten). Bis
        // A 1.63.0 fiel der Unterarm unter langen Aermeln (mehr als halb bedeckt) ganz weg; die Hand endete mit gerader Kante am
        // Handgelenk und zwischen Hand und Buendchen sah man durch (Alltag Mann und Frau, Figurwahl seitlich)
        if (sichtbar.Contains("hand") && !sichtbar.Contains("unterarm") && zahl.ContainsKey("unterarm")) { sichtbar.Add("unterarm"); }
        GD.Print($"FIGURBAU   haut-gruppen {string.Join(" ", zahl.Select(x => $"{x.Key}={x.Value.Alle}/{x.Value.Bedeckt}/kleidung{oZahl.GetValueOrDefault(x.Key)}"))} ersetzt={string.Join(",", ersetzt)}");
        // Unterarm (B2P-32 Fund: Haut-Zacken am Aermelrand des Bauern, Ecke fuer Ecke geschnitten stachen sie aus dem Aermel):
        // liegt der Unterarm frei (weniger als halb bedeckt), je Unterarm entlang der Knochenachse (Ellbogen 0 bis Handgelenk 1)
        // gerade schneiden, Aermeltiefe unter dem Aermel (Grenze = 90 % der bedeckten Ecken liegen davor): glatter Ring, keine Zacken.
        // P12-885 (Nico B2P-34a F2 = a): 6 cm statt 2 cm in den Aermel (von unten keine Hautkante im Aermel des Bauern).
        var achse = new Dictionary<string, (Vector3 Ellbogen, Vector3 Richtung, float Laenge, float Schnitt)>();
        foreach (var seite in new[] { "l", "r" })
        {
            var ua = sk.FindBone($"lowerarm_{seite}");
            var ha = sk.FindBone($"hand_{seite}");
            if (ua < 0 || ha < 0) { throw new InvalidOperationException($"Skelett ohne lowerarm/hand {seite}"); }
            var e = sk.GetBoneGlobalRest(ua).Origin;
            var d = sk.GetBoneGlobalRest(ha).Origin - e;
            var bedT = new List<float>();
            foreach (var h in hk)
            {
                foreach (var v in h.Punkte)
                {
                    var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                    if (FigurNetz.Gruppe(bn) == "unterarm" && bn.EndsWith("_" + seite, StringComparison.Ordinal) && Bedeckt(h.V[v])) { bedT.Add((h.V[v] - e).Dot(d.Normalized()) / d.Length()); }
                }
            }
            bedT.Sort();
            var schnitt = bedT.Count == 0 ? float.NegativeInfinity : bedT[(int)Math.Floor((bedT.Count - 1) * 0.9)] - (Aermeltiefe / d.Length());
            achse[seite] = (e, d.Normalized(), d.Length(), schnitt);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURBAU   unterarm {seite}: laenge {d.Length() * 100f:0.0} cm, bedeckt {bedT.Count}, schnitt bei {schnitt:0.00}"));
        }
        // P12-885 Durchstich Arm (Fund beim Bau: am Bauern-Mann lag die Ellbogen-Haut schon in Ruhe bis 2,5 cm ausserhalb des kurzen
        // Aermels): Haut des Unterarms unter dem Aermel radial bis HautUnterAermel innerhalb der naechsten Aermel-Ecke ziehen
        // (FigurAermel: Aermel = Kleidung an Ober- oder Unterarm derselben Seite, Abstand um die Achse ihres Knochens).
        // A 1.62.0 (Fund beim Bau B2P-37): die Ecken der Kleidung in Ruhe gehaeutet, nicht roh (die Outfits haben eigene
        // Bindungen: beim Bauern liegen die rohen Ecken bis 6,3 cm, im Mittel 2,4 cm neben der Ruhelage; Haut roh = Ruhelage)
        var stoffRuhe = outfit.SelectMany(o => FigurNetz.HautVon(sk, o, null)).Select(x => (x, FigurNetz.Gehaeutet(sk, x, sk.GetBoneGlobalRest))).ToList();
        var aermel = new[] { "l", "r" }.ToDictionary(x => x, x => FigurAermel.Bauen(sk, stoffRuhe, x, i => sk.GetBoneGlobalRest(i).Origin));
        var saumH = SaumTabelle(outfit);
        var bundH = BundTabelle(outfit);
        // A 1.66.0 Teil 12: Stoff-Lagen in Ruhe (ohne Innenseiten) fuer das Einziehen der Rumpf-Haut unter den engsten Stoff
        // (Dreiecke, Teil 12 Probe 3: der Abstand zu den naechsten Stoff-ECKEN taeuschte bei grossen Dreiecken an der Brust)
        var stoffNah = new List<(Vector3 A, Vector3 B, Vector3 C)>();
        foreach (var o in outfit)
        {
            for (var k = 0; k < o.Mesh.GetSurfaceCount(); k++)
            {
                if (IstInnen(o.GetActiveMaterial(k)?.ResourceName ?? "")) { continue; }
                var sa = o.Mesh.SurfaceGetArrays(k);
                var pv = (Vector3[])sa[(int)Mesh.ArrayType.Vertex];
                var ix = (int[])sa[(int)Mesh.ArrayType.Index];
                for (var t = 0; t + 2 < ix.Length; t += 3)
                {
                    var (ta, tb, tc) = (pv[ix[t]], pv[ix[t + 1]], pv[ix[t + 2]]);
                    if (new Vector2(ta.X, ta.Z).Length() > SaumRumpf + 0.1f) { continue; }
                    stoffNah.Add((ta, tb, tc));
                }
            }
        }
        var amSaum = 0;
        var gezogen = 0;
        var gewichte = 0;
        var neu = new ArrayMesh();
        var jeGr = new SortedDictionary<string, int>();
        for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
        {
            var ar = m.Mesh.SurfaceGetArrays(k);
            var h = hk[k];
            var gh = kf is null ? null : FigurNetz.Gehaeutet(sk, h);
            // A 1.66.0 Teil 14 (Nico 17.12.2026 19:47 MEZ zu Bild 2 N1: "der Hals schwebt", Luecke zwischen Hals und Kragen): unterer Rand des
            // Halses (tiefste Ecke, die am staerksten an neck_01 haengt) fuer das Kragen-Band
            var halsUnten = float.PositiveInfinity;
            foreach (var v in h.Punkte) { if (sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]) == "neck_01") { halsUnten = MathF.Min(halsUnten, h.V[v].Y); } }
            bool Bleibt(int v)
            {
                var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                var gg = FigurNetz.Gruppe(bn);
                if (gg == "unterarm" && sichtbar.Contains(gg) && achse.TryGetValue(bn.EndsWith("_l", StringComparison.Ordinal) ? "l" : "r", out var ax)) { return (h.V[v] - ax.Ellbogen).Dot(ax.Richtung) / ax.Laenge >= ax.Schnitt; }
                // A 1.64.0 (Weisung P12-918 Punkt 8, Fund der Pruefung Hand-Luecke): ist die Hand frei, bleibt auch ihr Teil unter dem
                // Buendchen (Handgelenk). Bis dahin fiel er weg, wo der Aermel in Ruhe ueber das Handgelenk reicht (Alltag Frau: Hand erst
                // ab 1,08 der Unterarm-Achse, Unterarm bis 1,00; dazwischen sah man in jeder Bewegung die Hose)
                if (gg == "hand" && sichtbar.Contains("hand") && sichtbar.Contains("unterarm")) { return true; }
                if (frei.Contains(gg) && !ersetzt.Contains(gg) && !Bedeckt(h.V[v])) { return true; }
                if (kf is not null && bn == "Head" && kf.Ueber(gh![v]) > -0.004f) { return false; }
                if (ImSaumBand(v)) { HautDiag(v, "saumband"); return true; }
                if (ImKragenBand(v)) { HautDiag(v, "kragenband"); return true; }
                if (behalte.Contains(bn)) { HautDiag(v, "behalte " + bn); }
                return behalte.Contains(bn);
            }
            void HautDiag(int v, string warum)
            {
                if (System.Environment.GetEnvironmentVariable("B2HAUTDIAG") != "an" || h.V[v].Y < 1.25f) { return; }
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"HAUTDIAG {m.Name} v{v} {h.V[v]} {warum} luft {Luft(v) * 1000:0.0} mm"));
            }
            // Kragen-Band: Rumpf-Haut bis HautKragenUnten unter dem Hals bleibt (sonst endet der Hals ueber dem Kragen und schwebt) und
            // geht wie das Saum-Band HautSaumZug unter den engsten Stoff. VERWORFEN (Pruefbilder 3: Durchstich 61 -> 79, Haut an Schultern), nur Versuch mit B2HAUTKRAGEN=an.
            bool ImKragenBand(int v) => System.Environment.GetEnvironmentVariable("B2HAUTKRAGEN") == "an" && float.IsFinite(halsUnten)
                && FigurNetz.Gruppe(sk.GetBoneName(h.Knochen[h.Bo[v * h.St]])) == "rumpf" && h.V[v].Y > halsUnten - HautKragenUnten && h.V[v].Y <= halsUnten + 0.02f && float.IsFinite(Luft(v));
            bool ImSaumBand(int v)
            {
                if (HautSaumAus || FigurNetz.Gruppe(sk.GetBoneName(h.Knochen[h.Bo[v * h.St]])) != "rumpf") { return false; }
                // nur ueber dem Bund des unteren Teils (bis HautSaumUnten hinein): darunter deckt die Hose die Haut, und ein Loch in
                // der Hose muss hohl bleiben, damit die Pruefung "Durchblick" es sieht (Gegenprobe Loch beim Bauern)
                var se = SaumSektor(h.V[v]);
                if (!(h.V[v].Y > saumH[se] - HautSaumUnten && h.V[v].Y > bundH[se] - HautSaumUnten)) { return false; }
                // A 1.66.0 Teil 14 (Weisung P12-989 N1, Pruefbilder 3: Frau Bauer Rumpf-Haut an Schultern und Stehkragen vor Bluse/Mieder):
                // das Band reicht nur HautSaumOben ueber den Saum; hoeher sieht man von unten nicht hinein, dort gelten die alten Regeln.
                // Bis zk hatte das Band keine Obergrenze (Brust und Schultern blieben, wo waagerecht Luft war). B2HAUTSAUMOBEN=aus = Stand zk.
                if (System.Environment.GetEnvironmentVariable("B2HAUTSAUMOBEN") != "aus" && h.V[v].Y > saumH[se] + HautSaumOben) { return false; }
                // A 1.66.0 Teil 12 (Fund Pruefbilder 3 auf zk: Bauer Ruecken, Waldlaeuferin Brust stachen weiter durch): unter engem Stoff
                // (weniger als HautLuft zwischen Haut und naechstem Stoff) faellt die Haut weg wie bis A 1.65.0; dort gibt es keinen Spalt,
                // durch den man von unten hineinsieht
                // kein Stoff waagerecht davor (Schulter, oberer Rand des Mieders): die Haut bleibt nur nach den alten Regeln (Fund Pruefbilder 3,
                // Frau Bauer: Linie am Schulterblatt)
                return HautStoffAus || (Luft(v) >= HautLuft && float.IsFinite(Luft(v)));
            }
            var luftJe = new Dictionary<int, float>();
            var normalen = ar[(int)Mesh.ArrayType.Normal].VariantType == Variant.Type.Nil ? null : (Vector3[])ar[(int)Mesh.ArrayType.Normal];
            float Luft(int v0)
            {
                if (!luftJe.TryGetValue(v0, out var l))
                {
                    l = LuftZumStoff(stoffNah, h.V[v0]);
                    // A 1.66.0 Teil 14 (Weisung P12-989 N1/N2, Pruefbilder 3: Frau Bauer Rumpf-Haut 0,6-10 mm VOR dem Mieder an Schultern und
                    // Stehkragen, Mann Anzug Haut durch das Hemd am Kragen): die Luft zaehlt auch laengs der Haut-Normale. Waagerecht nach aussen
                    // lag an Schulter und Kragen kein Stoff nah (der Stoff liegt dort ueber der Haut, nicht neben ihr), die Haut blieb stehen.
                    // Schalter B2HAUTNORMALE=aus = Stand zk.
                    if (normalen is not null && System.Environment.GetEnvironmentVariable("B2HAUTNORMALE") != "aus") { l = MathF.Min(l, LuftZumStoff(stoffNah, h.V[v0], normalen[v0])); }
                    luftJe[v0] = l;
                }
                return l;
            }
            var li = new List<int>();
            for (var t = 0; t < h.Idx.Length; t += 3)
            {
                if (Bleibt(h.Idx[t]) && Bleibt(h.Idx[t + 1]) && Bleibt(h.Idx[t + 2]))
                {
                    li.Add(h.Idx[t]); li.Add(h.Idx[t + 1]); li.Add(h.Idx[t + 2]);
                    var gk = FigurNetz.Gruppe(sk.GetBoneName(h.Knochen[h.Bo[h.Idx[t] * h.St]]));
                    if (gk == "") { gk = "kopf"; }
                    jeGr[gk] = jeGr.GetValueOrDefault(gk) + 1;
                }
            }
            {
                var vb = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                foreach (var v in li.Distinct())
                {
                    if (!ImSaumBand(v) && !ImKragenBand(v)) { continue; }
                    var rr = new Vector3(vb[v].X, 0f, vb[v].Z);
                    if (rr.Length() > 1e-3f)
                    {
                        // A 1.66.0 Teil 12 (Fund Pruefbilder 3 auf zj: bei Bauer und Ranger stach die Rumpf-Haut schon im Stehen an der Brust
                        // durch das enge Hemd): die Haut geht HautSaumZug unter den engsten Stoff in ihrer Naehe (HautStoffNaehe), nicht nur
                        // HautSaumZug unter ihre eigene Lage; Schalter B2HAUTSTOFF=aus = nur HautSaumZug (Gegenprobe)
                        var ziel = rr.Length() - HautSaumZug;
                        if (!HautStoffAus) { ziel = MathF.Min(ziel, rr.Length() + LuftZumStoff(stoffNah, vb[v]) - HautSaumZug); }
                        ziel = MathF.Max(ziel, 0.01f);
                        vb[v] = new Vector3(0f, vb[v].Y, 0f) + (rr.Normalized() * ziel);
                    }
                    amSaum++;
                }
                ar[(int)Mesh.ArrayType.Vertex] = vb;
            }
            if (sichtbar.Contains("unterarm"))
            {
                var vv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var bo = (int[])ar[(int)Mesh.ArrayType.Bones];
                var we = (float[])ar[(int)Mesh.ArrayType.Weights];
                var bindVon = new Dictionary<int, int>();
                for (var b = h.Knochen.Length - 1; b >= 0; b--) { bindVon[h.Knochen[b]] = b; }
                foreach (var v in li.Distinct())
                {
                    var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                    if (FigurNetz.Gruppe(bn) != "unterarm") { continue; }
                    // P12-885 (A 1.62.0, Fund Bauer Mann: die Ellbogen-Haut stach hinten aus dem kurzen Aermel, auch knapp hinter dem
                    // Saum): Haut unter dem Aermel und im Uebergang AermelUebergang hinter seinem Saum folgt (anteilig) den Knochen des
                    // Aermels und liegt radial HautUnterAermel innerhalb der naechsten Aermel-Ecke; im Uebergang gleitend zur eigenen Lage
                    var ae = aermel[bn.EndsWith("_l", StringComparison.Ordinal) ? "l" : "r"];
                    var ei = ae.NaechsteIndex(vv[v], out var e);
                    if (ei < 0) { continue; }
                    var hinter = (vv[v] - e.A).Dot(e.D) - (e.P - e.A).Dot(e.D);
                    var f = hinter <= FigurAermel.Saum ? 1f : Mathf.Clamp(1f - ((hinter - FigurAermel.Saum) / AermelUebergang), 0f, 1f);
                    if (f <= 0f) { continue; }
                    if (WeichtGewichte && ae.Gewichte(ei) is { Length: > 0 } gw && gw.All(x => bindVon.ContainsKey(x.Knochen)))
                    {
                        // die Haut-Ecke bleibt in der Gruppe Unterarm (staerkster Knochen ein Unterarm, Pruefung "Haut"): Anteil des
                        // Aermels notfalls in Schritten von 10 % kleiner
                        KeyValuePair<int, float>[] Mischen(float ff)
                        {
                            var su = new Dictionary<int, float>();
                            for (var q = 0; q < h.St; q++)
                            {
                                var w0 = we[(v * h.St) + q];
                                if (w0 > 0f) { su[bo[(v * h.St) + q]] = su.GetValueOrDefault(bo[(v * h.St) + q]) + (w0 * (1f - ff)); }
                            }
                            foreach (var (kn, w1) in gw) { su[bindVon[kn]] = su.GetValueOrDefault(bindVon[kn]) + (w1 * ff); }
                            return su.Where(x => x.Value > 0f).OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(h.St).ToArray();
                        }
                        var fg = f;
                        var beste = Mischen(fg);
                        while (fg > 0f && FigurNetz.Gruppe(sk.GetBoneName(h.Knochen[beste[0].Key])) != "unterarm")
                        {
                            fg = Math.Max(0f, fg - 0.1f);
                            beste = Mischen(fg);
                        }
                        var ws = beste.Sum(x => x.Value);
                        for (var q = 0; q < h.St; q++)
                        {
                            bo[(v * h.St) + q] = q < beste.Length ? beste[q].Key : 0;
                            we[(v * h.St) + q] = q < beste.Length ? beste[q].Value / ws : 0f;
                        }
                        gewichte++;
                    }
                    var r = FigurAermel.Radial(vv[v], e.A, e.D);
                    var ri = FigurAermel.Radial(e.P, e.A, e.D);
                    if (r <= ri - HautUnterAermel || r < 1e-4f) { continue; }
                    var t = (vv[v] - e.A).Dot(e.D);
                    var rad = vv[v] - e.A - (e.D * t);
                    var rz = Math.Max(0.5f * r, ri - HautUnterAermel);
                    vv[v] = e.A + (e.D * t) + (rad * ((f * rz) + ((1f - f) * r)) / r);
                    gezogen++;
                }
                ar[(int)Mesh.ArrayType.Vertex] = vv;
                ar[(int)Mesh.ArrayType.Bones] = bo;
                ar[(int)Mesh.ArrayType.Weights] = we;
            }
            FigurNetz.Kompakt(ar, li.ToArray());
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, h.St));
            neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
        }
        GD.Print($"FIGURBAU   haut unter aermel nach innen gezogen: {gezogen}, gewichte vom aermel: {gewichte}");
        return (neu, sichtbar.ToArray(), string.Join(" ", jeGr.Select(x => $"{x.Key}={x.Value}")));
    }

    /// <summary>P12-885: so weit liegt die Haut des Unterarms unter dem Aermel mindestens innerhalb der innersten Aermel-Ecke.</summary>
    public const float HautUnterAermel = 0.004f;

    /// <summary>P12-885 (A 1.62.0): so weit hinter dem Saum geht die Haut gleitend vom Aermel zur eigenen Lage und zu den eigenen Knochen ueber.</summary>
    public const float AermelUebergang = 0.02f;

    /// <summary>P12-885 (A 1.62.0): Haut unter dem Aermel bekommt die Gewichte des Aermels (B2VAERMELGEWICHT=0 = aus, Gegenprobe).</summary>
    private static readonly bool WeichtGewichte = System.Environment.GetEnvironmentVariable("B2VAERMELGEWICHT") != "0";

    /// <summary>P12-885: vorn unter der Kapuze (Haaransatz) liegt das Haar mindestens so weit ueber der Kopfhaut.</summary>
    public const float HaarVorn = 0.006f;

    // ---------- Kapuzen-Fassung der Frisur (P12-858) ----------
    // Richtung von der Kapuze bedeckt: Haar hoechstens bis zur Innenflaeche minus Rand (4 mm), sonst radial nach innen gezogen,
    // Gewichte von der naechsten Kapuzen-Ecke; offen und vorn (Gesichtsoeffnung) bleibt; offen und hinten: abgeschnitten.
    private void HaarKapuze(Skeleton3D sk, List<MeshInstance3D> haar, List<MeshInstance3D> haube, float sb, string frisur)
    {
        const float Rand = 0.004f;
        var kopf = sk.FindBone("Head");
        var hl = haube.SelectMany(m => FigurNetz.HautVon(sk, m, null)).ToList();
        var fa = new FigurFaecher(sk, kopf, hl, FigurFaecher.MitteVon(sk, kopf, hl));
        var hp = fa.Inv.AffineInverse();
        var vorn = (fa.Inv.Basis * new Vector3(0, 0, 1)).Normalized();
        var vornL = vorn;
        int dp = FigurFaecher.DP, dt = FigurFaecher.DT;
        var hoch = (fa.Inv.Basis * Vector3.Up).Normalized();
        var schub = sb == 0f ? Vector3.Zero : (-hoch * sb) + (vorn * sb * 0.3f);
        var rKopf = new float[dt * dp];
        foreach (var hk in Netze(sk).Where(x => FigurNetz.IstKoerper(x.Name)).SelectMany(x => FigurNetz.HautVon(sk, x, "Head")))
        {
            var gk = FigurNetz.Gehaeutet(sk, hk);
            foreach (var v in hk.Punkte)
            {
                var f = FigurFaecher.FachLokal((fa.Inv * gk[v]) - fa.Mitte, out var r);
                rKopf[f] = Mathf.Max(rKopf[f], r);
            }
        }
        float Innen(int f, out bool bed)
        {
            var a = f / dp;
            var b = f % dp;
            var r = 1e9f;
            bed = false;
            for (var da = -1; da <= 1; da++)
            {
                for (var db = -1; db <= 1; db++)
                {
                    var aa = a + da;
                    if (aa < 0 || aa >= dt) { continue; }
                    var ff = (aa * dp) + ((((b + db) % dp) + dp) % dp);
                    if (fa.Bed[ff]) { bed = true; r = Mathf.Min(r, fa.RMin[ff]); }
                }
            }
            return r;
        }
        var hpos = new List<(Vector3 P, FigurHaut H, int V)>();
        foreach (var hh in hl)
        {
            var gg = FigurNetz.Gehaeutet(sk, hh);
            foreach (var v in hh.Punkte) { hpos.Add((gg[v], hh, v)); }
        }
        foreach (var m in haar)
        {
            var neu = new ArrayMesh();
            int gez = 0, ab = 0, bleibt = 0, uebern = 0;
            var hs = FigurNetz.HautVon(sk, m, null);
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var h = hs[k];
                var g = FigurNetz.Gehaeutet(sk, h);
                var t = new Transform3D[h.Knochen.Length];
                for (var i = 0; i < t.Length; i++) { t[i] = sk.GetBoneGlobalPose(h.Knochen[i]) * h.Bind[i]; }
                var vv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var weg = new bool[vv.Length];
                foreach (var v in h.Punkte)
                {
                    // P12-885 (Nico): vorn unter der Kapuze bleibt der Haaransatz wie ohne Kapuze (keine kahle Stelle): der Schub
                    // nach unten wirkt nur hinten (vorn 0, ab der Kopfmitte nach hinten voll), vorn liegt das Haar mindestens
                    // HaarVorn ueber der Kopfhaut (sonst laege es auf der Haut und die Haut schiene zwischen den Straehnen durch)
                    var q0 = (fa.Inv * g[v]) - fa.Mitte;
                    var vornAnteil = q0.LengthSquared() > 1e-8f ? q0.Normalized().Dot(vorn) : 0f;
                    var q = q0 + (schub * Mathf.Clamp(-vornAnteil / 0.3f, 0f, 1f));
                    var f = FigurFaecher.FachLokal(q, out var r);
                    var ri = Innen(f, out var bed);
                    var qn = q;
                    if (bed)
                    {
                        var boden = rKopf[f] + (vornAnteil > 0.2f ? HaarVorn : 0.002f);
                        var ziel = Mathf.Max(ri - Rand, Mathf.Min(boden, fa.RMax[f] - 0.003f));
                        if (fa.RMax[f] <= 0f) { ziel = ri - Rand; }
                        if (r > ziel) { qn = q * (Mathf.Max(ziel, 0.01f) / r); gez++; } else { bleibt++; }
                    }
                    else if (q.Normalized().Dot(vorn) > 0f)
                    {
                        bleibt++;
                        if (schub != Vector3.Zero && r < rKopf[f] + 0.002f && rKopf[f] > 0f) { qn = q * ((rKopf[f] + 0.002f) / r); }
                    }
                    else { weg[v] = true; ab++; }
                    var neuGew = false;
                    if (bed)
                    {
                        var p0 = g[v];
                        var best = 0;
                        var bd = float.MaxValue;
                        for (var i = 0; i < hpos.Count; i++)
                        {
                            var dd = (hpos[i].P - p0).LengthSquared();
                            if (dd < bd) { bd = dd; best = i; }
                        }
                        var (_, hh, hv) = hpos[best];
                        for (var j = 0; j < h.St; j++) { h.Bo[(v * h.St) + j] = 0; h.We[(v * h.St) + j] = 0f; }
                        for (var j = 0; j < Math.Min(h.St, hh.St); j++)
                        {
                            var w = hh.We[(hv * hh.St) + j];
                            if (w <= 0f) { continue; }
                            var kn = hh.Knochen[hh.Bo[(hv * hh.St) + j]];
                            var bi = Array.IndexOf(h.Knochen, kn);
                            if (bi < 0) { throw new InvalidOperationException($"Kapuzen-Frisur {frisur}: Knochen {sk.GetBoneName(kn)} fehlt im Haar"); }
                            h.Bo[(v * h.St) + j] = bi;
                            h.We[(v * h.St) + j] = w;
                        }
                        neuGew = true;
                        uebern++;
                    }
                    if (neuGew || qn != q0 || schub != Vector3.Zero) { vv[v] = FigurNetz.Blend(t, h, v).AffineInverse() * (hp * (qn + fa.Mitte)); }
                }
                var li = new List<int>();
                for (var i = 0; i < h.Idx.Length; i += 3)
                {
                    if (!weg[h.Idx[i]] && !weg[h.Idx[i + 1]] && !weg[h.Idx[i + 2]]) { li.Add(h.Idx[i]); li.Add(h.Idx[i + 1]); li.Add(h.Idx[i + 2]); }
                }
                ar[(int)Mesh.ArrayType.Vertex] = vv;
                ar[(int)Mesh.ArrayType.Bones] = h.Bo;
                ar[(int)Mesh.ArrayType.Weights] = h.We;
                FigurNetz.Kompakt(ar, li.ToArray());
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, h.St));
                neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
            }
            m.Mesh = neu;
            Melde(string.Create(CultureInfo.InvariantCulture, $"  kapuze {frisur} {m.Name}: nach innen {gez}, abgeschnitten {ab}, unveraendert {bleibt}, schub {sb * 1000f:0} mm, gewichte-von-kapuze {uebern}"));
        }
    }

    private AnimationPlayer? _ualAp;
    private Node3D? _ual;

    /// <summary>
    /// A 1.68.0 (FigurHaarGewichte): Haar-Ecken nah an der Kopfhaut bekommen deren Gewichte; danach in jeder Bewegung des Spiels
    /// pruefen, dass keine bedeckte Kopfhaut vor dem Haar liegt (Zeile "haar-haut"), Gegenprobe mit den Gewichten der Quelle (rot).
    /// </summary>
    private void HaarAnHaut(Node3D s, Skeleton3D sk, MeshInstance3D koerper, List<MeshInstance3D> haar, string frisur)
    {
        if (_ualAp == null)
        {
            _ual = Lade(_q + "ual1/UAL1_RM.glb");
            _ualAp = _ual.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        }
        _wurzel.AddChild(s);
        try
        {
            foreach (var m in haar)
            {
                if (!FigurHaarGewichte.GleicheBindung(sk, koerper, m))
                {
                    Melde($"  haar-haut {frisur} {m.Name}: andere Bindung als der Koerper, Gewichte bleiben");
                    continue;
                }
                // erst die Quelle messen: nur wo dort Kopfhaut durch das Haar sticht, bekommt das Haar die Gewichte der Haut
                // (Frisur kurz beider Koerper); sonst bleibt die Frisur unveraendert (Nico: nichts sonst aendern)
                var quelle = m.Mesh;
                var (gb, gr, gmx, gwo, _) = FigurHaarGewichte.Messen(sk, _ualAp, koerper, quelle, m.Skin);
                if (gr == 0)
                {
                    Melde(string.Create(CultureInfo.InvariantCulture, $"  haar-haut {frisur} {m.Name}: quelle gruen (bilder {gb}, max {gmx * 1000f:0.00} mm), Gewichte bleiben"));
                    if (frisur == "kurz") { throw new InvalidOperationException($"Frisur {frisur}: Gegenprobe Haar-Haut nicht rot (Pruefung blind)"); }
                    continue;
                }
                var n = FigurHaarGewichte.Uebernehmen(sk, koerper, m);
                var (b, r, mx, wo, ru) = FigurHaarGewichte.Messen(sk, _ualAp, koerper, m.Mesh, m.Skin);
                Melde(string.Create(CultureInfo.InvariantCulture,
                    $"  haar-haut {frisur} {m.Name}: ecken mit haut-gewichten {n}, bilder {b}, rot {r}, max {mx * 1000f:0.00} mm ({wo}), ruhe {ru * 1000f:0.00} mm; gegenprobe quelle rot {gr}, max {gmx * 1000f:0.00} mm ({gwo})"));
                if (FigurHaarGewichte.Aus) { continue; }
                if (r > 0) { throw new InvalidOperationException($"Frisur {frisur}: Kopfhaut vor dem Haar in {r} Bildern"); }
            }
        }
        finally
        {
            _wurzel.RemoveChild(s);
        }
    }

    /// <summary>
    /// Kapuzen-Frisur in Bewegung (P12-855: kein Durchstich in jeder Bewegung des Spiels): wie die feste Pruefung je Bild
    /// (30 je s) den Ueberstand jeder Haar-Ecke ueber die Kopfbedeckung messen; ueberstehende Ecken im Kopfraum nach innen
    /// ziehen (Ueberstand + 3 mm, nie tiefer als 2 mm ueber der Kopfhaut); steht eine Ecke schon auf der Kopfhaut und
    /// sticht trotzdem durch, faellt sie weg (sie liegt dann ganz unter der Kopfbedeckung). Hoechstens 6 Runden.
    /// </summary>
    private void KapuzeBewegt(Node3D s2, Skeleton3D sk, List<MeshInstance3D> haar, List<MeshInstance3D> haube, string frisur)
    {
        if (_ualAp == null)
        {
            _ual = Lade(_q + "ual1/UAL1_RM.glb");
            _ualAp = _ual.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        }
        _wurzel.AddChild(s2);
        var kopf = sk.FindBone("Head");
        var hl = haube.SelectMany(m => FigurNetz.HautVon(sk, m, null)).ToList();
        sk.ResetBonePoses();
        var mitte = FigurFaecher.MitteVon(sk, kopf, hl);
        var fa0 = new FigurFaecher(sk, kopf, hl, mitte);
        var hp = fa0.Inv.AffineInverse();
        var rKopf = new float[FigurFaecher.DT * FigurFaecher.DP];
        foreach (var hk in Netze(sk).Where(x => FigurNetz.IstKoerper(x.Name)).SelectMany(x => FigurNetz.HautVon(sk, x, "Head")))
        {
            var gk = FigurNetz.Gehaeutet(sk, hk);
            foreach (var v in hk.Punkte)
            {
                var f = FigurFaecher.FachLokal((fa0.Inv * gk[v]) - mitte, out var r);
                rKopf[f] = Mathf.Max(rKopf[f], r);
            }
        }
        int gezogen = 0, weg = 0, runde = 0, rest = 0;
        for (runde = 1; runde <= 6; runde++)
        {
            var hs = haar.Select(m => FigurNetz.HautVon(sk, m, null)).ToList();
            var ueber = hs.Select(l => l.Select(h => new float[h.V.Length]).ToArray()).ToArray();
            foreach (var n in FigurTabelle.Bewegungen)
            {
                var a = _ualAp.GetAnimation(n);
                var zahl = Math.Max(1, (int)Math.Round(a.Length * FigurTabelle.FussBilderJeS));
                for (var i = 0; i <= zahl; i++)
                {
                    FigurHaltung.Setzen(sk, a, Math.Min(a.Length, i / (double)FigurTabelle.FussBilderJeS));
                    var fa = new FigurFaecher(sk, kopf, hl, mitte);
                    for (var mi = 0; mi < hs.Count; mi++)
                    {
                        for (var k = 0; k < hs[mi].Count; k++)
                        {
                            var h = hs[mi][k];
                            var g = FigurNetz.Gehaeutet(sk, h);
                            foreach (var v in h.Punkte)
                            {
                                var u = fa.Ueber(g[v]);
                                if (u > ueber[mi][k][v]) { ueber[mi][k][v] = u; }
                            }
                        }
                    }
                }
            }
            sk.ResetBonePoses();
            rest = 0;
            for (var mi = 0; mi < hs.Count; mi++)
            {
                var m = haar[mi];
                var neu = new ArrayMesh();
                for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
                {
                    var ar = m.Mesh.SurfaceGetArrays(k);
                    var h = hs[mi][k];
                    var g = FigurNetz.Gehaeutet(sk, h);
                    var t = new Transform3D[h.Knochen.Length];
                    for (var i = 0; i < t.Length; i++) { t[i] = sk.GetBoneGlobalPose(h.Knochen[i]) * h.Bind[i]; }
                    var vv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                    var raus = new bool[vv.Length];
                    foreach (var v in h.Punkte)
                    {
                        var u = ueber[mi][k][v];
                        if (!(u > 0.0015f)) { continue; }
                        rest++;
                        var q = (fa0.Inv * g[v]) - mitte;
                        var f = FigurFaecher.FachLokal(q, out var r);
                        var boden = rKopf[f] > 0f ? rKopf[f] + 0.002f : 0.01f;
                        var ziel = Mathf.Max(r - (u + 0.003f), boden);
                        if (r - ziel < 0.0005f) { raus[v] = true; weg++; continue; }
                        vv[v] = FigurNetz.Blend(t, h, v).AffineInverse() * (hp * ((q * (ziel / r)) + mitte));
                        gezogen++;
                    }
                    var li = new List<int>();
                    for (var i = 0; i < h.Idx.Length; i += 3)
                    {
                        if (!raus[h.Idx[i]] && !raus[h.Idx[i + 1]] && !raus[h.Idx[i + 2]]) { li.Add(h.Idx[i]); li.Add(h.Idx[i + 1]); li.Add(h.Idx[i + 2]); }
                    }
                    ar[(int)Mesh.ArrayType.Vertex] = vv;
                    FigurNetz.Kompakt(ar, li.ToArray());
                    neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, h.St));
                    neu.SurfaceSetMaterial(k, m.Mesh.SurfaceGetMaterial(k));
                }
                if (rest > 0) { m.Mesh = neu; }
            }
            if (rest == 0) { break; }
        }
        _wurzel.RemoveChild(s2);
        if (rest > 0) { throw new InvalidOperationException($"Kapuzen-Frisur {frisur}: nach 6 Runden noch {rest} Ecken mit Durchstich"); }
        Melde($"  kapuze-bewegt {frisur}: runden {runde}, nach innen gezogen {gezogen}, weggefallen {weg}");
    }

    /// <summary>
    /// A 1.63.0 (P12-895 Funde 1/2): Ecken, Normalen, Tangenten und Bildstellen der Kappe aus der unveraenderten Frisur. Je Kappen-
    /// Dreieck (Ecken <paramref name="ort"/>, Dreiecke <paramref name="idx"/>) das Haar-Dreieck, das ein Strahl von der Kopfmitte
    /// <paramref name="mitte"/> durch die Dreiecksmitte als erstes ausserhalb der Kappe trifft (sonst das naechste); die Ecken werden auf
    /// seine Ebene gelegt und daraus Bildstelle (auch etwas ueber den Rand hinaus) und geglaettete Normale genommen. Jedes Dreieck
    /// hat eigene Ecken (keine Naht ueber zwei Stellen des Bildes).
    /// </summary>
    private static (Vector3[] Pos, Vector3[] Nor, float[] Tan, Vector2[] Uv, int Treffer) KappeAusHaar(List<Vector3> ort, List<int> idx,
        List<(Vector3 A, Vector3 B, Vector3 C, Vector2 Ua, Vector2 Ub, Vector2 Uc)> haar, Vector3 mitte, Transform3D zuNetz)
    {
        // geglaettete Normalen der Frisur (nach aussen gerichtet), je Ort auf 0,1 mm
        static (long, long, long) Key(Vector3 v) => ((long)Math.Round(v.X * 1e4), (long)Math.Round(v.Y * 1e4), (long)Math.Round(v.Z * 1e4));
        var glatt = new Dictionary<(long, long, long), Vector3>();
        var flaeche = new Vector3[haar.Count];
        for (var i = 0; i < haar.Count; i++)
        {
            var (a, b, c, _, _, _) = haar[i];
            var n = (b - a).Cross(c - a);
            if (n.Dot(((a + b + c) / 3f) - mitte) < 0f) { n = -n; }
            flaeche[i] = n.LengthSquared() > 1e-20f ? n.Normalized() : ((a + b + c) / 3f - mitte).Normalized();
            foreach (var v in new[] { a, b, c }) { glatt[Key(v)] = glatt.GetValueOrDefault(Key(v)) + n; }
        }
        Vector3 Glatt(Vector3 v, Vector3 ersatz) => glatt.TryGetValue(Key(v), out var n) && n.LengthSquared() > 1e-20f ? n.Normalized() : ersatz;
        static Vector3 Bary(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            var (v0, v1, v2) = (b - a, c - a, p - a);
            var (d00, d01, d11, d20, d21) = (v0.Dot(v0), v0.Dot(v1), v1.Dot(v1), v2.Dot(v0), v2.Dot(v1));
            var den = (d00 * d11) - (d01 * d01);
            if (Math.Abs(den) < 1e-20f) { return new Vector3(1f / 3f, 1f / 3f, 1f / 3f); }
            var v = ((d11 * d20) - (d01 * d21)) / den;
            var w = ((d00 * d21) - (d01 * d20)) / den;
            return new Vector3(1f - v - w, v, w);
        }
        var n3 = idx.Count;
        var pos = new Vector3[n3];
        var nor = new Vector3[n3];
        var tan = new float[n3 * 4];
        var uv = new Vector2[n3];
        var treffer = 0;
        for (var t = 0; t < n3; t += 3)
        {
            var p = new[] { ort[idx[t]], ort[idx[t + 1]], ort[idx[t + 2]] };
            var mi = (p[0] + p[1] + p[2]) / 3f;
            var r0 = (mi - mitte).Length();
            var d = (mi - mitte) / Math.Max(r0, 1e-6f);
            int beste = -1;
            var bestT = float.PositiveInfinity;
            for (var i = 0; i < haar.Count; i++)
            {
                var (a, b, c, _, _, _) = haar[i];
                var e1 = b - a;
                var e2 = c - a;
                var h = d.Cross(e2);
                var det = e1.Dot(h);
                if (Math.Abs(det) < 1e-12f) { continue; }
                var f = 1f / det;
                var sv = mitte - a;
                var u = f * sv.Dot(h);
                if (u < 0f || u > 1f) { continue; }
                var q = sv.Cross(e1);
                var w = f * d.Dot(q);
                if (w < 0f || u + w > 1f) { continue; }
                var tt = f * e2.Dot(q);
                if (tt >= r0 - 0.002f && tt < bestT) { bestT = tt; beste = i; }
            }
            if (beste >= 0) { treffer++; }
            else
            {
                var bd = float.PositiveInfinity;
                for (var i = 0; i < haar.Count; i++)
                {
                    var (a, b, c, _, _, _) = haar[i];
                    var dd = (((a + b + c) / 3f) - mi).LengthSquared();
                    if (dd < bd) { bd = dd; beste = i; }
                }
            }
            var (ha, hb, hc, ua, ub, uc) = haar[beste];
            for (var j = 0; j < 3; j++)
            {
                var bz = Bary(p[j], ha, hb, hc);
                // A 1.63.0 (P12-906, helle Splitter am Kapuzenrand): die Bildstelle reicht hoechstens 10 % ueber den Rand des
                // Haar-Dreiecks hinaus; weiter draussen laege sie neben der Haar-Insel im Bild (helle Grundfarbe der Textur)
                var bu = new Vector3(Math.Max(-0.1f, bz.X), Math.Max(-0.1f, bz.Y), Math.Max(-0.1f, bz.Z));
                bu /= bu.X + bu.Y + bu.Z;
                uv[t + j] = (ua * bu.X) + (ub * bu.Y) + (uc * bu.Z);
                // Normale mit dem Gewicht auf dem Dreieck (nicht darueber hinaus)
                var bk = new Vector3(Math.Max(0f, bz.X), Math.Max(0f, bz.Y), Math.Max(0f, bz.Z));
                bk /= Math.Max(1e-6f, bk.X + bk.Y + bk.Z);
                var n = (Glatt(ha, flaeche[beste]) * bk.X) + (Glatt(hb, flaeche[beste]) * bk.Y) + (Glatt(hc, flaeche[beste]) * bk.Z);
                if (n.LengthSquared() < 1e-12f) { n = flaeche[beste]; }
                if (n.Dot(p[j] - mitte) < 0f) { n = -n; }
                pos[t + j] = zuNetz * p[j];
                nor[t + j] = (zuNetz.Basis * n.Normalized()).Normalized();
            }
            // Tangente aus den Bildstellen des Dreiecks (fuer die Normalenkarte der Frisur)
            var (q1, q2) = (pos[t + 1] - pos[t], pos[t + 2] - pos[t]);
            var (s1, s2) = (uv[t + 1] - uv[t], uv[t + 2] - uv[t]);
            var den = (s1.X * s2.Y) - (s2.X * s1.Y);
            var tg = Math.Abs(den) > 1e-12f ? ((q1 * s2.Y) - (q2 * s1.Y)) / den : Vector3.Zero;
            var bt = Math.Abs(den) > 1e-12f ? ((q2 * s1.X) - (q1 * s2.X)) / den : Vector3.Zero;
            for (var j = 0; j < 3; j++)
            {
                var n = nor[t + j];
                var tj = tg - (n * n.Dot(tg));
                if (tj.LengthSquared() < 1e-12f) { tj = n.Cross(Mathf.Abs(n.Y) < 0.9f ? Vector3.Up : Vector3.Right); }
                tj = tj.Normalized();
                tan[((t + j) * 4) + 0] = tj.X;
                tan[((t + j) * 4) + 1] = tj.Y;
                tan[((t + j) * 4) + 2] = tj.Z;
                tan[((t + j) * 4) + 3] = n.Cross(tj).Dot(bt) < 0f ? -1f : 1f;
            }
        }
        return (pos, nor, tan, uv, treffer);
    }

    /// <summary>P12-885 (A 1.62.0) Haarkappe an (B2VHAARKAPPE=0 = aus, Vergleichsbild).</summary>
    private static readonly bool HaarKappeAn = System.Environment.GetEnvironmentVariable("B2VHAARKAPPE") != "0";

    // ---------- Haarkappe unter der Kapuze (P12-885, Nico: Waldlaeufer ohne kahle Stelle vorn) ----------
    // Zwischen Kapuzenrand und Haaransatz sah man die Kopfhaut, weil das Haar am Rand unter die Haube gezogen wird. Die Kapuzen-
    // Fassung bekommt darum eine Kappe in Haarfarbe: die Dreiecke der Kopfhaut, ueber denen die unveraenderte Frisur Haar hat und
    // die die Kapuze nicht bedeckt (Faecher um die Kopfmitte wie bei der Kapuzen-Frisur), 1,5 mm ueber der Haut, am Kopfknochen,
    // mit dem Material der Frisur und je Ecke der Bildstelle der naechsten Haar-Ecke (Straehnen statt glatter Flaeche).
    // P12-893 (Fund Chat): Luecken im Haar (Scheitel/Hautkeil in der Stirnmitte) werden ueber die Haarlinie je Spalte geschlossen,
    // vorn schliesst sie die Stirn bis zur Haarlinie an beiden Schlaefen (hoechstens bis ueber die Augenbrauen), die Kante laeuft weich (Feld ueber die Fachmitten,
    // Dreiecke genau an der Linie 0,5 geschnitten), die Kappe hat eine einheitliche Haarfarbe (mittlere Helligkeit der Frisur).
    /// <summary>A 1.64.0: so viele Zeilen (je etwa 5 Grad) ueber der obersten Braue endet die Kappe vorn (Nico: Stirn mehr verdeckt).</summary>
    private const float StirnUeberBraue = 0.75f;

    /// <summary>A 1.64.0: beim Zopf endet die Kappe so viele Zeilen ueber der obersten Braue (die Straehnen decken die Stirn selbst).</summary>
    private const float ZopfUeberBraue = 4f;

    /// <summary>A 1.64.0: bis zu diesem Wert (cos des Winkels zur Stirnmitte, etwa 107 Grad) gilt die Linie der Stirn.</summary>
    private const float StirnVornW = -0.3f;

    /// <summary>A 1.64.0 (Weisung P12-923, Nico 14.12.2026 10:54 mit Skizze: "Bild 4 bitte so gestalten wie ich es mit rot im Bild
    /// eingezeichnet habe. Bitte Ungleichheiten ausgleichen"): bei Mann kurz liegt die Haarlinie vorn auf EINER Hoehe. Die Linie
    /// StirnUeberBraue ist eine Zeile gleichen Winkels um die Kopfmitte; weil die Stirn in der Mitte weiter vorsteht, lag sie dort
    /// hoeher (Bucht nach oben) und rechts aussen mit Knick. Je Spalte vorn (bis GeradeVornW) wird die Zeile so tief gelegt, dass die
    /// Hoehe der Haut an der Linie gleich der Hoehe links und rechts daneben ist (der tiefsten der Spalten von GeradeVornW bis
    /// GeradeRandW auf jeder Seite; die tiefere Seite gibt die Hoehe vor, so bleibt sie und die hoehere Seite verliert ihren Knick);
    /// gelegt wird bis GeradeAnW zur Seite, nie hoeher als bisher (nur mehr Haar), danach geglaettet.
    /// Andere Frisuren: 0 (keine Aenderung).</summary>
    private float[] GeradeLinie(string koerperName, string frisur, int stirnLinie, int brauenZeile, float[] rHaut, Vector3 vornL, Func<int, int, int> fach)
    {
        int dp = FigurFaecher.DP, dt = FigurFaecher.DT;
        var gerade = new float[dp];
        if (koerperName != "mann" || frisur != "kurz" || stirnLinie < 0) { return gerade; }
        var g0 = brauenZeile - StirnUeberBraue;
        var vorn2 = new Vector3(vornL.X, 0f, vornL.Z).Normalized();
        var w = new float[dp];
        var hoehe = new float[dp];
        var radius = new float[dp];
        for (var b = 0; b < dp; b++)
        {
            var ph = ((b + 0.5f) / dp * Mathf.Tau) - Mathf.Pi;
            var richtung = new Vector3(Mathf.Cos(ph), 0f, Mathf.Sin(ph));
            w[b] = richtung.Dot(vorn2);
            // Hautradius an der Linie (Nachbarzeilen, falls das Fach keine Hautecke hat)
            var r = 0f;
            var a0 = Math.Clamp((int)Mathf.Floor(g0), 0, dt - 1);
            for (var d = 0; d <= 3 && r <= 0f; d++)
            {
                foreach (var a in new[] { a0 + d, a0 - d })
                {
                    if (a >= 0 && a < dt && r <= 0f) { r = rHaut[fach(a, b)]; }
                }
            }
            radius[b] = r;
            hoehe[b] = r * Mathf.Cos(g0 / dt * Mathf.Pi);
        }
        // Bezugshoehe: je Seite die tiefste Linie zwischen GeradeRandW und GeradeVornW, davon die tiefere (Knick der hoeheren Seite faellt weg)
        float links = float.PositiveInfinity, rechts = float.PositiveInfinity;
        var seite = new Vector3(-vorn2.Z, 0f, vorn2.X);
        for (var b = 0; b < dp; b++)
        {
            if (w[b] <= GeradeRandW || w[b] >= GeradeVornW || radius[b] <= 0f) { continue; }
            var ph = ((b + 0.5f) / dp * Mathf.Tau) - Mathf.Pi;
            if (new Vector3(Mathf.Cos(ph), 0f, Mathf.Sin(ph)).Dot(seite) > 0f) { rechts = Math.Min(rechts, hoehe[b]); }
            else { links = Math.Min(links, hoehe[b]); }
        }
        if (float.IsInfinity(links) || float.IsInfinity(rechts)) { return gerade; }
        var ziel = Math.Min(links, rechts);
        var roh = new float[dp];
        for (var b = 0; b < dp; b++)
        {
            if (w[b] < GeradeAnW || radius[b] <= 0f || hoehe[b] <= ziel) { continue; }
            roh[b] = Mathf.Acos(Mathf.Clamp(ziel / radius[b], -1f, 1f)) / Mathf.Pi * dt;
        }
        // glaetten (Nachbarspalten), nie hoeher als bisher
        for (var b = 0; b < dp; b++)
        {
            if (roh[b] <= 0f) { continue; }
            var summe = 0f;
            var n = 0;
            for (var d = -1; d <= 1; d++)
            {
                var x = roh[(b + d + dp) % dp];
                summe += x > 0f ? x : g0;
                n++;
            }
            gerade[b] = Math.Max(g0, summe / n);
        }
        Melde(string.Create(CultureInfo.InvariantCulture, $"  haarkappe {koerperName} {frisur}: gerade linie ziel {ziel * 100f:0.00} cm (links {links * 100f:0.00}, rechts {rechts * 100f:0.00}), spalten {gerade.Count(x => x > g0)}, tiefer bis {(gerade.Max() - g0):0.00} zeilen"));
        return gerade;
    }

    /// <summary>A 1.64.0 (P12-923): Bereich der geraden Linie (cos zur Stirnmitte) und Bezugsspalten zwischen GeradeRandW und GeradeVornW.</summary>
    private const float GeradeVornW = 0.85f, GeradeRandW = 0.6f, GeradeAnW = 0.45f;

    private void HaarKappe(Skeleton3D sk, List<MeshInstance3D> haar, List<(string, Mesh Mesh, Skin Skin)> roh, List<MeshInstance3D> haube, string frisur, string koerperName, bool ohneKapuze = false)
    {
        const float Abstand = 0.0015f;
        var kopf = sk.FindBone("Head");
        sk.ResetBonePoses();
        var hl = haube.SelectMany(m => FigurNetz.HautVon(sk, m, null)).ToList();
        var fa = new FigurFaecher(sk, kopf, hl, FigurFaecher.MitteVon(sk, kopf, hl));
        var hp = fa.Inv.AffineInverse();
        var vorn = (fa.Inv.Basis * new Vector3(0, 0, 1)).Normalized();
        var vornL = vorn;
        int dp = FigurFaecher.DP, dt = FigurFaecher.DT;
        // Haar der unveraenderten Frisur je Fach (groesster Abstand zur Kopfmitte) und je Ecke Ort + Bildstelle
        var rHaar = new float[dt * dp];
        var haarDreiecke = new List<(Vector3 A, Vector3 B, Vector3 C, Vector2 Ua, Vector2 Ub, Vector2 Uc)>();
        foreach (var (_, me, sn) in roh)
        {
            var rh = FigurNetz.HautVon(sk, me, sn, null);
            for (var k = 0; k < rh.Count; k++)
            {
                var h = rh[k];
                var g = FigurNetz.Gehaeutet(sk, h);
                var uv = (Vector2[])me.SurfaceGetArrays(k)[(int)Mesh.ArrayType.TexUV];
                foreach (var v in h.Punkte)
                {
                    var f = FigurFaecher.FachLokal((fa.Inv * g[v]) - fa.Mitte, out var r);
                    rHaar[f] = Mathf.Max(rHaar[f], r);
                }
                for (var t = 0; t < h.Idx.Length; t += 3)
                {
                    var (i0, i1, i2) = (h.Idx[t], h.Idx[t + 1], h.Idx[t + 2]);
                    haarDreiecke.Add((g[i0], g[i1], g[i2], uv[i0], uv[i1], uv[i2]));
                }
            }
        }
        bool HatHaar(int f, float r)
        {
            var a = f / dp;
            var b = f % dp;
            for (var da = -1; da <= 1; da++)
            {
                for (var db = -1; db <= 1; db++)
                {
                    var aa = a + da;
                    if (aa < 0 || aa >= dt) { continue; }
                    if (rHaar[(aa * dp) + ((((b + db) % dp) + dp) % dp)] > r + 0.001f) { return true; }
                }
            }
            return false;
        }
        var koerper = Netze(sk).First(x => FigurNetz.IstKoerper(x.Name));
        var kh = FigurNetz.HautVon(sk, koerper, "Head");
        // P12-893 (B2P-37 F2 = a plus Fund): je Fach entscheiden, ob dort Kappe hin soll, Luecken schliessen (Scheitel/Hautkeil in der
        // Stirnmitte, Hautinseln) und die Kante weich: Feld ueber die Fachmitten bilinear, Dreiecke an der Linie 0,5 geschnitten.
        var rHaut = new float[dt * dp];
        foreach (var h in kh)
        {
            var g = FigurNetz.Gehaeutet(sk, h);
            foreach (var v in h.Punkte)
            {
                var f = FigurFaecher.FachLokal((fa.Inv * g[v]) - fa.Mitte, out var r);
                rHaut[f] = Mathf.Max(rHaut[f], r);
            }
        }
        var haarDa = new bool[dt * dp];
        for (var f = 0; f < dt * dp; f++) { haarDa[f] = rHaar[f] > 0f && rHaut[f] > 0f && HatHaar(f, rHaut[f]); }
        int Fach(int a, int b) => (a * dp) + ((((b % dp) + dp) % dp));
        // Haarlinie je Spalte (tiefste Zeile mit Haar), dann Luecken schliessen: in jeder Spalte reicht die Linie so tief wie die
        // hoehere der beiden tiefsten Linien links und rechts (je bis Breit Spalten) - Scheitel und Hautkeil fallen weg, die
        // Haarlinie am Rand bleibt, wie sie ist
        const int Breit = 6;
        var linie = new int[dp];
        for (var b = 0; b < dp; b++)
        {
            linie[b] = -1;
            for (var a = 0; a < dt; a++) { if (haarDa[Fach(a, b)]) { linie[b] = a; } }
        }
        static float ZeileVon(Vector3 q) => Mathf.Acos(Mathf.Clamp(q.Normalized().Y, -1f, 1f)) / Mathf.Pi * FigurFaecher.DT;
        // Stirn (Fund Chat P12-893: Hautkeil bis zum Kapuzenrand): Oberkante der Augenbrauen als Grenze nach unten
        var brauenZeile = dt;
        var braue = new float[dp];
        Array.Fill(braue, float.NaN);
        foreach (var bm in Netze(sk).Where(x => x.Name.ToString().Contains("Eyebrow", StringComparison.Ordinal)))
        {
            foreach (var h in FigurNetz.HautVon(sk, bm, null))
            {
                var g = FigurNetz.Gehaeutet(sk, h);
                foreach (var v in h.Punkte)
                {
                    var q = (fa.Inv * g[v]) - fa.Mitte;
                    var f = FigurFaecher.FachLokal(q, out _);
                    brauenZeile = Math.Min(brauenZeile, f / dp);
                    var th = ZeileVon(q);
                    braue[f % dp] = float.IsNaN(braue[f % dp]) ? th : Mathf.Min(braue[f % dp], th);
                }
            }
        }
        // vordere Haarlinie: Median der Haarlinien der Spalten in der Stirnmitte (bis etwa 25 Grad zur Seite)
        var mitteLinien = new List<int>();
        for (var b = 0; b < dp; b++)
        {
            var ph0 = ((b + 0.5f) / dp * Mathf.Tau) - Mathf.Pi;
            var w0 = new Vector3(Mathf.Cos(ph0), 0f, Mathf.Sin(ph0)).Dot(new Vector3(vornL.X, 0f, vornL.Z).Normalized());
            if (w0 > 0.9f && linie[b] >= 0) { mitteLinien.Add(linie[b]); }
        }
        mitteLinien.Sort();
        var stirnLinie = mitteLinien.Count == 0 ? -1 : mitteLinien[mitteLinien.Count / 2];
        Melde($"  haarkappe {frisur}: augenbrauen zeile {brauenZeile}, haarlinie stirn zeile {stirnLinie}");
        // A 1.63.0 (P12-895 Fund 2: keine Stufe von vorn und schraeg): unter der Kapuze endet die Kappe weich, wo der Platz unter der
        // Haube (kleinster Abstand der Haube im Fach; bis A 1.63.0 auch der Nachbarn) kleiner wird als Kappe plus 4,5 mm; vorher fiel
        // jede Ecke ohne Platz hart weg und die Kante lief stufig an den Dreiecken der Kopfhaut entlang
        // A 1.64.0 (Weisung P12-919 Punkt 3e, Fund Mann lang: Hautfleck oben rechts am Kapuzenrand): nur noch der Platz im eigenen Fach.
        // Der kleinste Platz der Nachbarfaecher (je 5 Grad) nahm am Kapuzenrand den Platz des Randes selbst und schnitt die Kappe dort
        // weg, wo unter der Haube noch Platz war; zwischen den Straehnen sah man dann die Haut (FigurHaaransatzPruefung, Pruefung (e))
        var raumFach = new float[dt * dp];
        for (var a = 0; a < dt; a++)
        {
            for (var b = 0; b < dp; b++)
            {
                var mn = float.PositiveInfinity;
                for (var da = 0; da <= 0; da++)
                {
                    for (var db = 0; db <= 0; db++)
                    {
                        var aa = a + da;
                        if (aa < 0 || aa >= dt) { continue; }
                        var ff = Fach(aa, b + db);
                        if (fa.Bed[ff]) { mn = Math.Min(mn, fa.RMin[ff]); }
                    }
                }
                raumFach[Fach(a, b)] = mn;
            }
        }
        var gerade = GeradeLinie(koerperName, frisur, stirnLinie, brauenZeile, rHaut, vornL, Fach);
        var feld = new float[dt * dp];
        for (var b = 0; b < dp; b++)
        {
            int links = -1, rechts = -1;
            for (var d = 1; d <= Breit; d++) { links = Math.Max(links, linie[(b - d + dp) % dp]); rechts = Math.Max(rechts, linie[(b + d) % dp]); }
            var tief = Math.Max(linie[b], Math.Min(links, rechts));
            var phi = ((b + 0.5f) / dp * Mathf.Tau) - Mathf.Pi;
            var richtung = new Vector3(Mathf.Cos(phi), 0f, Mathf.Sin(phi));
            var vornW = richtung.Dot(new Vector3(vornL.X, 0f, vornL.Z).Normalized());
            // A 1.64.0 (Weisung P12-909/910; Nico 14.12.2026 05:45 zu den Bildern aus B2P-39b: "Mann 1-2 war vorher besser ...
            // einfach die erste Frisur weiter nach unten verlaengern so das die Stirn etwas mehr verdeckt wird", "bei 5 und 6 bitte
            // den Farbkleks weg lassen", "Frau 7-10 sind furchtbar"). Vorn und seitlich am Gesicht (bis StirnVornW, etwa 107 Grad neben
            // der Stirnmitte) endet die Kappe an EINER Linie je Figur statt je Spalte:
            //  - Zopf: die Straehnen haengen selbst in die Stirn; die Kappe bleibt ZopfUeberBraue Zeilen ueber der obersten Braue
            //    (unter dem Kapuzenrand), sonst sieht man sie zwischen den Straehnen als Fleck.
            //  - sonst: die Stirn ist bis StirnUeberBraue Zeilen ueber der obersten Braue bedeckt, auch in Faechern ohne eigene
            //    Hautecke (grosse Stirndreiecke); die Kante ist ruhig und fast waagerecht wie in B2P-39, nur tiefer.
            // A 1.63.0 nahm je Spalte die Linie der Frisur mit Bogen zu den Schlaefen; an den Schlaefen und je nach Spalte blieben so
            // einzelne Kappenstuecke stehen (Haarinseln Frau kurz/lang, Flecken Mann Zopf; FigurHaaransatzPruefung).
            var grenzeF = (float)(tief + 1);
            var vornFrei = dt;
            // A 1.65.0 (P12-939 zu P12-923): ohne Kapuze schliesst die Kappe nur die Luecken der Haarlinie (tief: so tief wie links und
            // rechts daneben), sie reicht nicht in die Stirn (die Stirn verdeckt nur unter der Kapuze, P12-909/910)
            if (ohneKapuze) { }
            else if (vornW > StirnVornW && stirnLinie >= 0)
            {
                if (frisur == "zopf") { grenzeF = Math.Min(tief + 1f, brauenZeile - ZopfUeberBraue); }
                else
                {
                    grenzeF = Math.Max(brauenZeile - StirnUeberBraue, gerade[b]);
                    vornFrei = 0;
                    // A 1.64.0 (Weisung P12-919 Punkt 3e, Fund Frau lang: Hautfleck 4 mm an der Schlaefe zwischen den Straehnen, gleich
                    // unter der Kante der Kappe): bei langem Haar reicht die Kappe eine Zeile (5 Grad) tiefer, wo das Haar dieser Spalte
                    // noch mindestens zwei Zeilen tiefer reicht (Schlaefe); dort liegt die Kante unter den Straehnen. In der Stirnmitte
                    // endet das Haar an der Linie, dort bleibt sie.
                    if (frisur == "lang")
                    {
                        var unter = (int)Mathf.Floor(grenzeF);
                        if (unter < dt && linie[b] > unter + 1) { grenzeF += 1f; }
                    }
                }
            }
            for (var a = 0; a < dt && a < grenzeF; a++)
            {
                var f = Fach(a, b);
                if (rHaut[f] > 0f || a >= vornFrei) { feld[f] = Math.Clamp(grenzeF - a, 0f, 1f); }
            }
        }
        float Wert(Vector3 q)
        {
            var r = q.Length();
            var n = q / Mathf.Max(r, 1e-6f);
            var th = (Mathf.Acos(Mathf.Clamp(n.Y, -1f, 1f)) / Mathf.Pi * dt) - 0.5f;
            var ph = ((Mathf.Atan2(n.Z, n.X) + Mathf.Pi) / Mathf.Tau * dp) - 0.5f;
            var a0 = (int)Mathf.Floor(th);
            var b0 = (int)Mathf.Floor(ph);
            var ta = th - a0;
            var tb = ph - b0;
            float F(int a, int b) => a < 0 || a >= dt ? 0f : feld[Fach(a, b)];
            return ((1 - ta) * (((1 - tb) * F(a0, b0)) + (tb * F(a0, b0 + 1)))) + (ta * (((1 - tb) * F(a0 + 1, b0)) + (tb * F(a0 + 1, b0 + 1))));
        }
        float Raum(Vector3 q)
        {
            var r = q.Length();
            var n = q / Mathf.Max(r, 1e-6f);
            var th = (Mathf.Acos(Mathf.Clamp(n.Y, -1f, 1f)) / Mathf.Pi * dt) - 0.5f;
            var ph = ((Mathf.Atan2(n.Z, n.X) + Mathf.Pi) / Mathf.Tau * dp) - 0.5f;
            var a0 = (int)Mathf.Floor(th);
            var b0 = (int)Mathf.Floor(ph);
            var ta = th - a0;
            var tb = ph - b0;
            float F(int a, int b) => a < 0 || a >= dt ? r + 0.02f : Math.Min(r + 0.02f, raumFach[Fach(a, b)]);
            var rm = ((1 - ta) * (((1 - tb) * F(a0, b0)) + (tb * F(a0, b0 + 1)))) + (ta * (((1 - tb) * F(a0 + 1, b0)) + (tb * F(a0 + 1, b0 + 1))));
            return ohneKapuze ? 1f : Mathf.Clamp((rm - (r + Abstand + 0.0045f)) / 0.004f, -1f, 1f);
        }
        foreach (var m in haar)
        {
            var hs = FigurNetz.HautVon(sk, m, null);
            var vorlage = m.Mesh.SurfaceGetArrays(0);
            var st = ((int[])vorlage[(int)Mesh.ArrayType.Bones]).Length / ((Vector3[])vorlage[(int)Mesh.ArrayType.Vertex]).Length;
            var bi = Array.IndexOf(hs[0].Knochen, kopf);
            if (bi < 0) { throw new InvalidOperationException($"Haarkappe {frisur}: Kopfknochen fehlt im Haar"); }
            var zuNetz = (sk.GetBoneGlobalPose(kopf) * hs[0].Bind[bi]).AffineInverse();
            var ort = new List<Vector3>();
            var idx = new List<int>();
            int Neu(Vector3 gWelt)
            {
                var q = (fa.Inv * gWelt) - fa.Mitte;
                var richtung = q.Normalized();
                ort.Add(hp * (q + (richtung * Abstand) + fa.Mitte));
                return ort.Count - 1;
            }
            // A 1.63.0 (P12-906, Hautsplitter am Kapuzenrand): zwischen Kapuzenrand und Haarlinie liegt oft nur ein schmaler Streifen.
            // Ein grosses Dreieck der Kopfhaut, dessen drei Ecken alle draussen liegen (eine unter der Kapuze, eine unter der
            // Haarlinie), fiel bisher ganz weg, obwohl seine Mitte in der Kappe liegt (Loch, man sah die Haut). Solche Dreiecke werden
            // bis zu zweimal geviertelt und die Teile wie alle anderen an der Linie geschnitten.
            float SW(Vector3 gw)
            {
                var q = (fa.Inv * gw) - fa.Mitte;
                return q.Normalized().Dot(vorn) > -0.2f ? Mathf.Min(Wert(q) - 0.5f, Raum(q)) : -1f;
            }
            var neuP = new Dictionary<(long, long, long), int>();
            int NP(Vector3 gw)
            {
                var k = ((long)Math.Round(gw.X * 1e6), (long)Math.Round(gw.Y * 1e6), (long)Math.Round(gw.Z * 1e6));
                return neuP.TryGetValue(k, out var n) ? n : neuP[k] = Neu(gw);
            }
            void Teilen(Vector3 a, Vector3 b, Vector3 c, int stufe)
            {
                var p = new[] { a, b, c };
                var sw = new[] { SW(a), SW(b), SW(c) };
                if (sw.All(x => x < 0f))
                {
                    if (stufe >= 2) { return; }
                    var (ab, bc, ca) = ((a + b) * 0.5f, (b + c) * 0.5f, (c + a) * 0.5f);
                    if (SW(ab) < 0f && SW(bc) < 0f && SW(ca) < 0f && SW((a + b + c) / 3f) < 0f) { return; }
                    Teilen(a, ab, ca, stufe + 1);
                    Teilen(ab, b, bc, stufe + 1);
                    Teilen(ca, bc, c, stufe + 1);
                    Teilen(ab, bc, ca, stufe + 1);
                    return;
                }
                var poly = new List<int>();
                for (var j = 0; j < 3; j++)
                {
                    var (iv, iw) = (sw[j] >= 0f, sw[(j + 1) % 3] >= 0f);
                    if (iv) { poly.Add(NP(p[j])); }
                    if (iv != iw) { poly.Add(NP(p[j].Lerp(p[(j + 1) % 3], sw[j] / (sw[j] - sw[(j + 1) % 3])))); }
                }
                for (var j = 1; j + 1 < poly.Count; j++) { idx.Add(poly[0]); idx.Add(poly[j]); idx.Add(poly[j + 1]); }
            }
            foreach (var h in kh)
            {
                var g = FigurNetz.Gehaeutet(sk, h);
                var punkte = h.Punkte.ToHashSet();
                var sv = new Dictionary<int, float>();
                float S(int v)
                {
                    if (sv.TryGetValue(v, out var x)) { return x; }
                    var q = (fa.Inv * g[v]) - fa.Mitte;
                    // hinter der vorderen Kopfhaelfte hart aus, unter der Kapuze weich nach dem Platz (Raum)
                    x = q.Normalized().Dot(vorn) > -0.2f ? Mathf.Min(Wert(q) - 0.5f, Raum(q)) : -1f;
                    sv[v] = x;
                    return x;
                }
                var ecke = new Dictionary<int, int>();
                var kante = new Dictionary<(int, int), int>();
                int E(int v) => ecke.TryGetValue(v, out var n) ? n : ecke[v] = Neu(g[v]);
                int K(int v, int w)
                {
                    var key = v < w ? (v, w) : (w, v);
                    if (kante.TryGetValue(key, out var n)) { return n; }
                    var (sa, sb) = (S(key.Item1), S(key.Item2));
                    var t = sa / (sa - sb);
                    return kante[key] = Neu(g[key.Item1].Lerp(g[key.Item2], t));
                }
                for (var t = 0; t < h.Idx.Length; t += 3)
                {
                    var dr = new[] { h.Idx[t], h.Idx[t + 1], h.Idx[t + 2] };
                    // nur Dreiecke ganz aus Kopf-Ecken (die anderen Ecken haben hier keine Lage)
                    if (!dr.All(punkte.Contains)) { continue; }
                    var drin = dr.Count(v => S(v) >= 0f);
                    if (drin == 0) { Teilen(g[dr[0]], g[dr[1]], g[dr[2]], 0); continue; }
                    // Dreieck an der Linie schneiden (Reihenfolge der Ecken bleibt, damit die Vorderseite gleich bleibt)
                    var poly = new List<int>();
                    for (var j = 0; j < 3; j++)
                    {
                        var v = dr[j];
                        var w = dr[(j + 1) % 3];
                        var (iv, iw) = (S(v) >= 0f, S(w) >= 0f);
                        if (iv) { poly.Add(E(v)); }
                        if (iv != iw) { poly.Add(K(v, w)); }
                    }
                    for (var j = 1; j + 1 < poly.Count; j++) { idx.Add(poly[0]); idx.Add(poly[j]); idx.Add(poly[j + 1]); }
                }
            }
            if (idx.Count == 0) { Melde($"  haarkappe {frisur} {m.Name}: keine Kopfhaut frei"); continue; }
            // A 1.63.0 (P12-895 Funde 1/2, P12-897: echtes Haar statt grauer Flaeche): jedes Dreieck der Kappe bekommt Bildstelle und
            // Normale der unveraenderten Frisur darueber (Strahl von der Kopfmitte durch die Dreiecksmitte, innerste Haar-Flaeche
            // ausserhalb der Kappe; ohne Treffer die naechste Haar-Flaeche), je Ecke auf die Ebene dieses Haar-Dreiecks gelegt. So
            // zeigt die Kappe dasselbe Haar mit derselben Helligkeit wie die Frisur ohne Kapuze; Tangenten fuer die Normalenkarte.
            var (pos, nor, tan, uvs, dreiTreffer) = KappeAusHaar(ort, idx, haarDreiecke, hp * fa.Mitte, zuNetz);
            idx = [.. Enumerable.Range(0, pos.Length)];
            var ar = new Godot.Collections.Array();
            ar.Resize((int)Mesh.ArrayType.Max);
            ar[(int)Mesh.ArrayType.Vertex] = pos;
            ar[(int)Mesh.ArrayType.Normal] = nor;
            ar[(int)Mesh.ArrayType.Tangent] = tan;
            ar[(int)Mesh.ArrayType.TexUV] = uvs;
            var bo = new int[pos.Length * st];
            var we = new float[pos.Length * st];
            for (var i = 0; i < pos.Length; i++) { bo[i * st] = bi; we[i * st] = 1f; }
            ar[(int)Mesh.ArrayType.Bones] = bo;
            ar[(int)Mesh.ArrayType.Weights] = we;
            ar[(int)Mesh.ArrayType.Index] = idx.ToArray();
            var neu = new ArrayMesh();
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, m.Mesh.SurfaceGetArrays(k), null, null, FigurNetz.Format(m.Mesh, k, st));
                neu.SurfaceSetMaterial(k, m.Mesh.SurfaceGetMaterial(k));
            }
            var fmt = st == 8 ? Mesh.ArrayFormat.FlagUse8BoneWeights : 0;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, fmt);
            neu.SurfaceSetMaterial(m.Mesh.GetSurfaceCount(), m.Mesh.SurfaceGetMaterial(0));
            m.Mesh = neu;
            Melde($"  haarkappe {frisur} {m.Name}: dreiecke {idx.Count / 3}, ecken {pos.Length}, ueber-haar {dreiTreffer}");
        }
    }

    // ---------- Durchstich Arm in Bewegung (P12-885, A 1.62.0) ----------
    // Wie die Kapuzen-Frisur (KapuzeBewegt): alle Bewegungen Bild fuer Bild; jede Haut-Ecke des Unterarms, die in einem Bild unter
    // dem Aermel mehr als 1 mm ueber ihn hinausragt, wird im Bild mit dem groessten Ueberstand um ihn plus 5 mm zur Achse der
    // Aermel-Ecke hin geschoben (hoechstens die halbe Entfernung) und diese Verschiebung mit der Haeutung dieses Bilds in die
    // Ruhe zurueckgerechnet (P12-893: nur so werden auch die letzten Ecken am gebeugten Ellbogen 0), hoechstens 30 Runden. Unter
    // dem Aermel heisst auch laengs der Unterarm-Achse nicht hinter der Aermel-Ecke (sonst zaehlte bei gebeugtem Ellbogen der
    // Unterarm vor dem Saum als "unter dem Oberarm-Aermel" und wuerde eingedrueckt).
    private ArrayMesh ArmBewegt(Node3D s, Skeleton3D sk, ArrayMesh haut, Skin skin, List<MeshInstance3D> outfit, string kleidung)
    {
        if (_ualAp == null)
        {
            _ual = Lade(_q + "ual1/UAL1_RM.glb");
            _ualAp = _ual.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        }
        _wurzel.AddChild(s);
        var stoff = outfit.SelectMany(o => FigurNetz.HautVon(sk, o, null)).ToList();
        int gezogen = 0, runde, rest = 0;
        const int Runden = 30;
        var maxCm = 0f;
        for (runde = 1; runde <= Runden; runde++)
        {
            var hs = FigurNetz.HautVon(sk, haut, skin, null);
            var ueber = hs.Select(h => new float[h.V.Length]).ToArray();
            // P12-893 (Rest-Ecken auf 0): die Verschiebung wird im Bild mit dem groessten Ueberstand bestimmt (zur Achse der
            // Aermel-Ecke dieses Bilds hin) und mit der Haeutung dieses Bilds in die Ruhe zurueckgerechnet
            var schub = hs.Select(h => new Vector3[h.V.Length]).ToArray();
            foreach (var n in FigurTabelle.Bewegungen)
            {
                var a = _ualAp.GetAnimation(n);
                var zahl = Math.Max(1, (int)Math.Round(a.Length * FigurTabelle.FussBilderJeS));
                for (var i = 0; i <= zahl; i++)
                {
                    FigurHaltung.Setzen(sk, a, Math.Min(a.Length, i / (double)FigurTabelle.FussBilderJeS));
                    var stoffG = stoff.Select(h => (h, FigurNetz.Gehaeutet(sk, h))).ToList();
                    foreach (var seite in new[] { "l", "r" })
                    {
                        var aermel = FigurAermel.Bauen(sk, stoffG, seite, k => sk.GetBoneGlobalPose(k).Origin, true);
                        for (var k = 0; k < hs.Count; k++)
                        {
                            var h = hs[k];
                            var g = FigurNetz.Gehaeutet(sk, h);
                            Transform3D[]? t = null;
                            foreach (var v in h.Punkte)
                            {
                                var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                                if (FigurNetz.Gruppe(bn) != "unterarm" || !bn.EndsWith("_" + seite, StringComparison.Ordinal)) { continue; }
                                if (aermel.Ueber(g[v], out var e) is not { } u || !(u > ueber[k][v])) { continue; }
                                ueber[k][v] = u;
                                var r = g[v] - e.A;
                                var rad = r - (e.D * r.Dot(e.D));
                                if (rad.Length() < 1e-4f) { continue; }
                                if (t == null)
                                {
                                    t = new Transform3D[h.Knochen.Length];
                                    for (var j = 0; j < t.Length; j++) { t[j] = sk.GetBoneGlobalPose(h.Knochen[j]) * h.Bind[j]; }
                                }
                                var weg = -rad.Normalized() * Math.Min(u + 0.005f, 0.5f * rad.Length());
                                schub[k][v] = FigurNetz.Blend(t, h, v).Basis.Inverse() * weg;
                            }
                        }
                    }
                }
            }
            sk.ResetBonePoses();
            rest = 0;
            var neu = new ArrayMesh();
            for (var k = 0; k < haut.GetSurfaceCount(); k++)
            {
                var ar = haut.SurfaceGetArrays(k);
                var h = hs[k];
                var vv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                foreach (var v in h.Punkte)
                {
                    var u = ueber[k][v];
                    if (!(u > 0.001f)) { continue; }
                    rest++;
                    maxCm = Math.Max(maxCm, u * 100f);
                    var d = schub[k][v];
                    if (d.Length() > 0.025f) { d = d.Normalized() * 0.025f; }
                    vv[v] += d;
                    gezogen++;
                }
                ar[(int)Mesh.ArrayType.Vertex] = vv;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(haut, k, h.St));
                neu.SurfaceSetMaterial(k, haut.SurfaceGetMaterial(k));
            }
            haut = neu;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURBAU   arm-bewegt {kleidung} runde {runde}: rest {rest}"));
            if (rest == 0) { break; }
        }
        _wurzel.RemoveChild(s);
        Melde(string.Create(CultureInfo.InvariantCulture, $"  arm-bewegt {kleidung}: runden {runde}, nach innen gezogen {gezogen}, rest {rest}, groesster ueberstand {maxCm:0.00} cm"));
        return haut;
    }

    // ---------- Fernfassung (Godot/meshoptimizer), Ziel um 3 000 Dreiecke je ganze Figur (P12-853 nur Hinweis) ----------
    private static ArrayMesh Fern(Mesh m, int zielDreiecke, bool lochZu)
    {
        var anteil = Math.Min(1f, zielDreiecke / (float)Math.Max(1, FigurNetz.Dreiecke(m)));
        var im = new ImporterMesh();
        for (var k = 0; k < m.GetSurfaceCount(); k++)
        {
            im.AddSurface(Mesh.PrimitiveType.Triangles, m.SurfaceGetArrays(k), null, null, m.SurfaceGetMaterial(k), "", (ulong)FigurNetz.Format(m, k, ((int[])m.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Bones]).Length / Math.Max(1, ((Vector3[])m.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex]).Length)));
        }
        im.GenerateLods(25f, 60f, []);
        var neu = new ArrayMesh();
        for (var k = 0; k < m.GetSurfaceCount(); k++)
        {
            var ar = m.SurfaceGetArrays(k);
            var voll = ((int[])ar[(int)Mesh.ArrayType.Index]).Length;
            var ziel = voll * anteil;
            var best = (int[])ar[(int)Mesh.ArrayType.Index];
            for (var l = 0; l < im.GetSurfaceLodCount(k); l++)
            {
                var idx = im.GetSurfaceLodIndices(k, l);
                if (Math.Abs(idx.Length - ziel) < Math.Abs(best.Length - ziel)) { best = idx; }
            }
            if (lochZu)
            {
                // A 1.63.0 (Fund Pruefung "Durchblick mann hemd": vorn am Kragen der Quelle eine Oeffnung von 3 cm, 8 Ecken; nah
                // liegt die Halshaut darin, die Fernfassung der Haut hat dort aber keine Ecke mehr): in der Fernfassung der
                // Kleidung wird jede kleine Randschleife (FigurNetz.LochEcken/LochGroesse) gefuellt wie in LoecherSchliessen;
                // aus der Ferne ist ein Stueck Stoff von wenigen cm nicht zu sehen, ein Durchblick schon
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var liste = best.ToList();
                foreach (var s in FigurNetz.Loecher(p, best))
                {
                    for (var i = 1; i + 1 < s.Length; i++) { liste.Add(s[0]); liste.Add(s[i]); liste.Add(s[i + 1]); }
                }
                best = [.. liste];
            }
            FigurNetz.Kompakt(ar, best);
            var st = ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Length;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m, k, st));
            neu.SurfaceSetMaterial(k, m.SurfaceGetMaterial(k));
        }
        return neu;
    }

    /// <summary>
    /// Ziel der Fernfassung je Teil, zusammen um 3 000 Dreiecke je Figur (P12-853 nur Hinweis): Kleidung 1 700 (nach Anteil der
    /// Teile), Haut 600, Augen und Augenbrauen je 120, Frisur 450 (Bart 150).
    /// </summary>
    private static int FernZiel(string name, int dreiecke, int dateiDreiecke) => name switch
    {
        _ when name.StartsWith("Haut_", StringComparison.Ordinal) => 600,
        "Eyes" or "Eyebrows" => 120,
        "Haar" or "Haar_kapuze" => dreiecke < 1200 ? 150 : 450,
        _ => (int)(1700f * dreiecke / dateiDreiecke),
    };

    // ---------- Materialien und Texturen: je einmal als eigene Datei (materialien/*.tres, texturen/*.png), glb ohne Bilder ----------
    // (gleiche Texturen nur einmal im Repo und unveraendert bei einem neuen Bau der Netze; Groesse hoechstens
    // FigurTabelle.TexturGroesse, Frage 1 in B2P-32)
    private readonly Dictionary<ulong, ImageTexture> _texturen = [];
    private readonly Dictionary<ulong, string> _materialName = [];
    private readonly Dictionary<string, ImageTexture> _nachDatei = [];

    private ImageTexture Textur(Texture2D t, string vorschlag)
    {
        if (_texturen.TryGetValue(t.GetInstanceId(), out var fertig)) { return fertig; }
        var img = t.GetImage();
        if (img.IsCompressed()) { img.Decompress(); }
        var g = FigurTabelle.TexturGroesse;
        var vorher = $"{img.GetWidth()}x{img.GetHeight()}";
        if (img.GetWidth() > g || img.GetHeight() > g)
        {
            var f = (float)g / Math.Max(img.GetWidth(), img.GetHeight());
            img.Resize(Math.Max(1, (int)Math.Round(img.GetWidth() * f)), Math.Max(1, (int)Math.Round(img.GetHeight() * f)), Image.Interpolation.Lanczos);
        }
        // A 1.65.0 (P12-940 Punkt 4): grobe Helligkeit der Haar-Textur ausgleichen (FigurHautTon.HaarAusgleichen)
        if (t.ResourceName.StartsWith("T_Hair_", StringComparison.Ordinal) && t.ResourceName.EndsWith("_BaseColor", StringComparison.Ordinal))
        {
            img = FigurHautTon.HaarAusgleichen(img);
            Melde($"  haar ausgeglichen {t.ResourceName}");
        }
        var png = img.SavePngToBuffer();
        // Bildnamen der Quelle; ohne Namen (eigene Alltagskleidung: nur Nummern) nach Material und Art
        var name = Datei(t.ResourceName != "" && !t.ResourceName.All(char.IsAsciiDigit) ? t.ResourceName : vorschlag);
        var ordner = _ziel + "texturen/";
        System.IO.Directory.CreateDirectory(ordner);
        for (var n = 1; ; n++)
        {
            var kandidat = n == 1 ? name : $"{name}_{n}";
            var pfad = ordner + kandidat + ".png";
            if (System.IO.File.Exists(pfad) && !System.IO.File.ReadAllBytes(pfad).AsSpan().SequenceEqual(png)) { continue; }
            if (!System.IO.File.Exists(pfad))
            {
                System.IO.File.WriteAllBytes(pfad, png);
                Melde($"  textur {kandidat}.png {vorher} -> {img.GetWidth()}x{img.GetHeight()}");
            }
            name = kandidat;
            break;
        }
        var res = $"res://{FigurTabelle.Ordner}/texturen/{name}.png";
        if (!_nachDatei.TryGetValue(res, out var neu))
        {
            neu = ImageTexture.CreateFromImage(img);
            neu.ResourcePath = res;
            _nachDatei[res] = neu;
        }
        _texturen[t.GetInstanceId()] = neu;
        _texturen[neu.GetInstanceId()] = neu;
        return neu;
    }

    /// <summary>Mittlere Helligkeit eines Bildes (Mittel der drei Kanaele, 0..1).</summary>
    public static float TexturMittel(Image bild)
    {
        if (bild.IsCompressed()) { bild.Decompress(); }
        double summe = 0;
        long n = 0;
        for (var y = 0; y < bild.GetHeight(); y++)
        {
            for (var x = 0; x < bild.GetWidth(); x++)
            {
                var c = bild.GetPixel(x, y);
                summe += (c.R + c.G + c.B) / 3.0;
                n++;
            }
        }
        return n == 0 ? 1f : Math.Max(0.05f, (float)(summe / n));
    }

    private static string Datei(string s) => new([.. s.Select(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' ? c : '_')]);

    private void Material(Material m, string koerper)
    {
        if (_materialName.ContainsKey(m.GetInstanceId())) { return; }
        if (m is not BaseMaterial3D mat) { throw new InvalidOperationException($"Material {m.ResourceName}: {m.GetClass()}"); }
        foreach (var p in Enum.GetValues<BaseMaterial3D.TextureParam>())
        {
            if (p == BaseMaterial3D.TextureParam.Max || mat.GetTexture(p) is not Texture2D t) { continue; }
            mat.SetTexture(p, Textur(t, $"{koerper}_{mat.ResourceName}_{p}"));
        }
        // A 1.64.0 (Weisung P12-925 K1: "Weiss muss weiss aussehen"): Stoffe der Kleidungswelle (farbneutrale Textur mal gewaehlte Farbe)
        // bekommen als Farbe 1 / Mittel ihrer Textur; die Textur zaehlt so im Mittel 1 (Falten und Naehte bleiben), die gewaehlte Farbe
        // erscheint im Mittel unveraendert (vorher Schuhe etwa 0,6, Stoffe etwa 0,95). FigurFarbPruefung misst es nach.
        if (mat.ResourceName.Contains("KW_", StringComparison.Ordinal) && mat.AlbedoTexture is { } kwBild)
        {
            var mittel = TexturMittel(kwBild.GetImage());
            var a0 = mat.AlbedoColor;
            // Fund der vollen Figurpruefung 14.12.: Teile mit Faktor im Namen (_xNNN, etwa Schuhe _x072) trugen denselben Faktor auch
            // als Farbe der Quelle; Spielfigur rechnet den Namen-Faktor, zusammen also doppelt (gewaehltes Bordeaux #7A1F2B als #3A0F14
            // statt #58161F). Der Faktor zaehlt einmal: aus dem Namen.
            var xi = mat.ResourceName.IndexOf("_x", mat.ResourceName.IndexOf("KW_", StringComparison.Ordinal), StringComparison.Ordinal);
            if (xi > 0 && mat.ResourceName.Length >= xi + 5 && int.TryParse(mat.ResourceName.AsSpan(xi + 2, 3), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var nnn)
                && Math.Abs(a0.R - (nnn / 100f)) < 0.01f && Math.Abs(a0.G - (nnn / 100f)) < 0.01f && Math.Abs(a0.B - (nnn / 100f)) < 0.01f)
            {
                Melde(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"  stoff {koerper} {mat.ResourceName}: faktor {nnn / 100f:0.00} nur aus dem Namen (Quelle trug ihn doppelt als Farbe)"));
                a0 = new Color(1f, 1f, 1f, a0.A);
            }
            // A 1.65.0 (Weisung P12-950, Fund glTF-Validator VALUE_NOT_IN_RANGE): glTF erlaubt als Farbe nur 0..1; 1 / Mittel liegt darueber
            // (etwa 1,05). Die Farbe bleibt deshalb die der Quelle, der Faktor reist als glTF-Extra "farbfaktor" (Godot: Meta "extras")
            // mit, Spielfigur.KwErsatz rechnet ihn wie vorher ein; das Bild im Spiel bleibt gleich.
            mat.AlbedoColor = a0;
            mat.SetMeta("extras", new Godot.Collections.Dictionary { [Spielfigur.FarbFaktorSchluessel] = 1f / mittel });
            Melde(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"  stoff {koerper} {mat.ResourceName}: textur mittel {mittel:0.000}, farbe x {1f / mittel:0.000}"));
        }
        var grund = Datei($"{koerper}_{(mat.ResourceName != "" ? mat.ResourceName : "material")}");
        var ordner = _ziel + "materialien/";
        System.IO.Directory.CreateDirectory(ordner);
        for (var n = 1; ; n++)
        {
            var name = n == 1 ? grund : $"{grund}_{n}";
            mat.ResourceName = name;
            var tmp = _ziel + "materialien/_neu.tres";
            var e = ResourceSaver.Save(mat, tmp);
            if (e != Error.Ok) { throw new InvalidOperationException($"Material {name}: {e}"); }
            // feste Kennungen statt der zufaelligen von Godot (gleicher Bau = gleiche Datei)
            var text = System.IO.File.ReadAllText(tmp);
            var ids = System.Text.RegularExpressions.Regex.Matches(text, "id=\"([^\"]+)\"").Select(x => x.Groups[1].Value).Distinct().ToList();
            for (var i = 0; i < ids.Count; i++) { text = text.Replace($"\"{ids[i]}\"", $"\"{i + 1}\""); }
            System.IO.File.Delete(tmp);
            var pfad = ordner + name + ".tres";
            if (System.IO.File.Exists(pfad) && System.IO.File.ReadAllText(pfad) != text) { continue; }
            System.IO.File.WriteAllText(pfad, text);
            _materialName[m.GetInstanceId()] = name;
            break;
        }
    }

    // ---------- Schreiben: frische UBC-Szene (gleiches Skelett), eigene Netze daran, als glb ----------
    private void Schreiben(string ubcDatei, string koerper, List<(string Name, Mesh Netz, Skin Skin)> teile, string datei, bool lochZu = false)
    {
        var s = Lade(ubcDatei);
        var sk = Skelett(s);
        foreach (var m in Netze(s)) { m.GetParent().RemoveChild(m); m.Free(); }
        var nah = 0;
        var fern = 0;
        var alle = teile.Sum(t => FigurNetz.Dreiecke(t.Netz));
        // gleiche Materialien (gleicher Name aus derselben Quelle) nur einmal in die Datei (sonst jede Textur mehrfach)
        var nachName = new Dictionary<string, Material>();
        foreach (var (_, netz, _) in teile)
        {
            for (var k = 0; k < netz.GetSurfaceCount(); k++)
            {
                if (netz.SurfaceGetMaterial(k) is not { } mat || mat.ResourceName == "") { continue; }
                if (nachName.TryGetValue(mat.ResourceName, out var erstes)) { netz.SurfaceSetMaterial(k, erstes); }
                else { nachName[mat.ResourceName] = mat; }
            }
        }
        foreach (var (name, netz, skin) in teile)
        {
            for (var k = 0; k < netz.GetSurfaceCount(); k++)
            {
                if (netz.SurfaceGetMaterial(k) is { } mat) { Material(mat, koerper); }
            }
            var mi = new MeshInstance3D { Name = name, Mesh = netz, Skin = skin, Skeleton = new NodePath("..") };
            sk.AddChild(mi);
            var f = Fern(netz, FernZiel(name, FigurNetz.Dreiecke(netz), alle), lochZu);
            sk.AddChild(new MeshInstance3D { Name = name + "_fern", Mesh = f, Skin = skin, Skeleton = new NodePath("..") });
            nah += FigurNetz.Dreiecke(netz);
            fern += FigurNetz.Dreiecke(f);
        }
        foreach (var c in s.FindChildren("*", "", true, false)) { c.Owner = s; }
        // Bilder nicht in die glb (Materialien und Texturen liegen einmal unter materialien/ und texturen/)
        var d = new GltfDocument { ImageFormat = "None" };
        var st = new GltfState();
        var e1 = d.AppendFromScene(s, st);
        var e2 = d.WriteToFilesystem(st, _ziel + datei);
        if (e1 != Error.Ok || e2 != Error.Ok) { throw new InvalidOperationException($"glb {datei}: {e1} {e2}"); }
        FigurGlbFuellung.Nullen(_ziel + datei);
        Melde($"datei {datei} netze {teile.Count} dreiecke nah {nah} fern {fern}");
        s.Free();
    }

    // ---------- Bewegungen: aus UAL1 nur die Bewegungen des Spiels, unveraendert, ohne Netze ----------
    private void Bewegungen()
    {
        var ual = Lade(_q + "ual1/UAL1_RM.glb");
        var ap = ual.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        var lib = ap.GetAnimationLibrary("");
        var neu = new AnimationLibrary();
        foreach (var n in FigurTabelle.Bewegungen)
        {
            if (!lib.HasAnimation(n)) { throw new InvalidOperationException($"UAL1 ohne Bewegung {n}"); }
            neu.AddAnimation(n, lib.GetAnimation(n));
        }
        foreach (var m in Netze(ual)) { m.GetParent().RemoveChild(m); m.Free(); }
        ap.GetParent().RemoveChild(ap);
        ap.Free();
        var ap2 = new AnimationPlayer { Name = "AnimationPlayer" };
        ual.AddChild(ap2);
        ap2.AddAnimationLibrary("", neu);
        foreach (var c in ual.FindChildren("*", "", true, false)) { c.Owner = ual; }
        var d = new GltfDocument();
        var st = new GltfState();
        var e1 = d.AppendFromScene(ual, st);
        var e2 = d.WriteToFilesystem(st, _ziel + "bewegungen.glb");
        if (e2 == Error.Ok) { FigurGlbFuellung.Nullen(_ziel + "bewegungen.glb"); }
        if (e1 != Error.Ok || e2 != Error.Ok) { throw new InvalidOperationException($"bewegungen.glb: {e1} {e2}"); }
        Melde($"datei bewegungen.glb bewegungen {FigurTabelle.Bewegungen.Length} von {lib.GetAnimationList().Count}");
        ual.Free();
    }

    // ---------- Fusshoehe (P12-851 a): je Bewegung und Bild (30 je s) so heben, dass der tiefste Ballen wie beim UAL-Original steht ----------
    private readonly SortedDictionary<string, SortedDictionary<string, int[]>> _fuss = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, float> _hoehe = new(StringComparer.Ordinal);

    private void Fusshoehe(string k, string ubcDatei)
    {
        var ubc = Lade(ubcDatei);
        var ual = Lade(_q + "ual1/UAL1_RM.glb");
        _wurzel.AddChild(ubc);
        _wurzel.AddChild(ual);
        var sk = Skelett(ubc);
        var su = Skelett(ual);
        var ap = ual.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        var je = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
        var max = 0f;
        foreach (var n in FigurTabelle.Bewegungen)
        {
            var a = ap.GetAnimation(n);
            var bilder = Math.Max(1, (int)Math.Round(a.Length * FigurTabelle.FussBilderJeS));
            var roh = new float?[bilder + 1];
            for (var i = 0; i <= bilder; i++)
            {
                var t = Math.Min(a.Length, i / (double)FigurTabelle.FussBilderJeS);
                FigurHaltung.Setzen(sk, a, t);
                FigurHaltung.Setzen(su, a, t);
                var tu = Tief(su);
                // nur heben, nie senken; nur solange das Original mit dem Ballen am Boden steht (<= 3 cm)
                if (tu <= 0.03f) { roh[i] = Math.Max(0f, (tu - Tief(sk)) * sk.GlobalTransform.Basis.Y.Length()); }
            }
            var ersatz = FigurTabelle.Vorgaenger(n) is { } vg ? je[vg][^1] / 10000f : 0f;
            je[n] = FigurFusshoehe.Fuellen(roh, n.EndsWith("_Loop", StringComparison.Ordinal), ersatz);
            max = Math.Max(max, je[n].Max() / 10000f);
        }
        _fuss[k] = je;
        Melde(string.Create(CultureInfo.InvariantCulture, $"fusshoehe {k}: bewegungen {je.Count}, hoechste hebung {max * 100f:0.0} cm"));
        ubc.QueueFree();
        ual.QueueFree();
        if (_fuss.Count == FigurTabelle.Koerper.Length)
        {
            System.IO.File.WriteAllText(_ziel + "fusshoehe.json", FigurFusshoehe.AlsJson(_hoehe, _fuss));
            Melde("datei fusshoehe.json");
        }
    }

    private static float Tief(Skeleton3D s) => Math.Min(s.GetBoneGlobalPose(s.FindBone("ball_l")).Origin.Y, s.GetBoneGlobalPose(s.FindBone("ball_r")).Origin.Y);
}

/// <summary>Haltung einer Bewegung zu einer Zeit direkt am Skelett setzen (ohne Bewegungsspieler; Wurzelspur bleibt in Ruhe).</summary>
public static class FigurHaltung
{
    /// <summary>
    /// Knochenname einer Spur: "Armature/Skeleton3D:pelvis" (Datei mit Netz) oder "Armature/root/pelvis" (importierte
    /// bewegungen.glb ohne Netz: Knochen als Knoten), jeweils der letzte Teil.
    /// </summary>
    public static string Knochen(string pfad) => pfad[(Math.Max(pfad.LastIndexOf(':'), pfad.LastIndexOf('/')) + 1)..];

    /// <summary>Setzt die Haltung; Rueckgabe: Zahl der angewandten Spuren (0 = Bewegung passt nicht zum Skelett, Fehler).</summary>
    public static int Setzen(Skeleton3D sk, Animation a, double t)
    {
        sk.ResetBonePoses();
        var n = 0;
        for (var i = 0; i < a.GetTrackCount(); i++)
        {
            var bn = Knochen(a.TrackGetPath(i).ToString());
            var b = sk.FindBone(bn);
            if (b < 0) { continue; }
            n++;
            switch (a.TrackGetType(i))
            {
                case Animation.TrackType.Position3D:
                    if (bn == FigurTabelle.Wurzel) { continue; }
                    sk.SetBonePosePosition(b, a.PositionTrackInterpolate(i, t));
                    break;
                case Animation.TrackType.Rotation3D:
                    sk.SetBonePoseRotation(b, a.RotationTrackInterpolate(i, t));
                    break;
                case Animation.TrackType.Scale3D:
                    sk.SetBonePoseScale(b, a.ScaleTrackInterpolate(i, t));
                    break;
            }
        }
        if (n == 0) { throw new InvalidOperationException($"Bewegung passt nicht zum Skelett (keine Spur angewandt): {a.ResourceName}"); }
        return n;
    }
}
