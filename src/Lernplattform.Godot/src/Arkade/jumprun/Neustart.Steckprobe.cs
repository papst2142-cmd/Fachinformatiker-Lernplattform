using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisung ARK-96: <c>--steckprobe [Level,Level]</c> sucht in jedem Level Teile der Einrichtung, die in der Spielebene liegen: dort, wo die Figur laeuft und
/// springt (0,3 m vor und hinter der Mitte; mit <c>--laeufe Ordner</c> genau dort, wo sie in den gespeicherten Laeufen war), und dort, wo die Bloecke aus Nullen und Einsen stehen (ihre ganze Tiefe). Was die Regeln als fest kennen
/// (<see cref="Umriss.Feste"/>) und die Dinge selbst zaehlen nicht. Gemessen wird am fertigen Netz, also an dem, was man sieht.
/// </summary>
public sealed partial class Neustart
{
    private static (int, int) Zelle(float x, float y) => ((int)MathF.Floor(x * 8), (int)MathF.Floor(y * 8));

    /// <summary>Jede Stelle (Felder von 12,5 cm), an der ein Teil der Figur in einem der gespeicherten Laeufe des Levels war; die Fuesse zaehlen erst ab 15 cm Hoehe.</summary>
    /// <param name="vorn">Der Vordergrund in Stuecken von 1 m (<see cref="VornPunkte"/>): kein Punkt davon darf von der Kamera aus vor der Figur stehen.</param>
    private HashSet<(int, int)> Gewesen(Level l, string kennung, string laeufe, Station station, Dictionary<int, List<Vector3>> vorn, SortedDictionary<int, int> verdeckt, SortedSet<float> meteore)
    {
        var war = new HashSet<(int, int)>();
        foreach (var datei in laeufe.Length == 0 ? [] : Directory.GetFiles(laeufe, kennung + "_*.txt"))
        {
            var (folge, schiessen) = Griffe.Gespeichert(File.ReadAllText(datei));
            var lauf = new Lauf(l, _werte);
            var (kameraY, abstand, voraus) = (lauf.Y, station.Abstand(lauf.X), 0f);
            for (var i = 0; i < folge.Length * Griffe.Schritte && !lauf.Geschafft; i++)
            {
                lauf.Schritt(Griffe.Lesen(lauf, folge[i / Griffe.Schritte] - '0', i % Griffe.Schritte, schiessen));
                // dieselbe Kamera wie im Spiel (Neustart.Zeichnen)
                var boden = lauf.BodenUnter(lauf.X, lauf.Y);
                kameraY = Mathf.Lerp(kameraY, boden < -50 ? kameraY : Math.Max(boden, lauf.Y - 3.4f), 1 - MathF.Exp(-Lauf.Dt * 5));
                voraus = Mathf.Lerp(voraus, Math.Clamp(lauf.Vx * 0.22f, -1.4f, 1.4f), 1 - MathF.Exp(-Lauf.Dt * 2));
                abstand = Mathf.Lerp(abstand, station.Abstand(lauf.X), 1 - MathF.Exp(-Lauf.Dt * 1.6f));
                var auge = new Vector3(lauf.X + voraus, kameraY + (abstand * 0.125f) + 1.6f, abstand);
                for (var m = (int)MathF.Floor(lauf.X) - 3; i % 3 == 0 && m <= lauf.X + 3; m++)
                {
                    foreach (var v in vorn.GetValueOrDefault(m) ?? [])
                    {
                        var p = auge + ((v - auge) * auge.Z / (auge.Z - v.Z));
                        if (Math.Abs(p.X - lauf.X) < Lauf.Halb && p.Y > lauf.Y + 0.05f && p.Y < lauf.Y + lauf.Hoehe)
                        {
                            verdeckt[m] = verdeckt.GetValueOrDefault(m) + 1;
                        }
                    }
                }
                foreach (var m in l.Meteore)
                {
                    if (m.Naht(lauf.Zeit) is > 0 and var naht && MeteorOrt(m, naht) is var stein
                        && (stein - new Vector3(lauf.X, Math.Clamp(stein.Y, lauf.Y, lauf.Y + lauf.Hoehe), 0)).Length() < Formen.MeteoritHalb + Lauf.Halb)
                    {
                        meteore.Add(m.X);
                    }
                }
                for (var x = -Lauf.Halb; x <= Lauf.Halb + 0.01f; x += 0.1f)
                {
                    for (var y = 0.15f; y <= lauf.Hoehe; y += 0.1f)
                    {
                        war.Add(Zelle(lauf.X + x, lauf.Y + y));
                    }
                }
            }
            GD.Print($"STECKPROBE Lauf {Path.GetFileName(datei)}: {(lauf.Geschafft ? "im Ziel" : FormattableString.Invariant($"endet bei x {lauf.X:0}"))}");
        }
        return war;
    }

    /// <summary>Punkte auf allen Dreiecken des Vordergrunds, hoechstens 15 cm auseinander, nach ganzen Metern geordnet.</summary>
    private static Dictionary<int, List<Vector3>> VornPunkte(Station station)
    {
        var punkte = new Dictionary<int, List<Vector3>>();
        foreach (var m in station.GetChildren().OfType<MeshInstance3D>().Where(m => m.Name.ToString().StartsWith('S') && m.Mesh is ArrayMesh))
        {
            var a = m.Mesh.SurfaceGetArrays(0);
            var (v, art, idx) = (a.Hole<Vector3[]>(Mesh.ArrayType.Vertex), a.Hole<Vector2[]>(Mesh.ArrayType.TexUV2), a.Hole<int[]>(Mesh.ArrayType.Index));
            for (var i = 0; i + 2 < idx.Length; i += 3)
            {
                if (art[idx[i]].X > Station.Vorn + 0.5f)
                {
                    continue;
                }
                var (p, q, r) = (v[idx[i]], v[idx[i + 1]], v[idx[i + 2]]);
                var n = Math.Max(1, (int)MathF.Ceiling(Math.Max((q - p).Length(), Math.Max((r - p).Length(), (r - q).Length())) / 0.15f));
                for (var s = 0; s <= n; s++)
                {
                    for (var t = 0; t <= n - s; t++)
                    {
                        var ort = p + ((q - p) * s / n) + ((r - p) * t / n);
                        var nr = (int)MathF.Floor(ort.X);
                        (punkte.TryGetValue(nr, out var liste) ? liste : punkte[nr] = []).Add(ort);
                    }
                }
            }
        }
        return punkte;
    }

    /// <param name="laeufe">Ordner mit gespeicherten Laeufen (<c>--laeufe</c>, z. B. die der Tests), "" = keine.</param>
    private void Steckprobe(string nur, string laeufe)
    {
        const float figur = 0.3f;
        string[] kennungen = nur.Length > 0 ? nur.Split(',') : [.. _reihe.MitBonus];
        var (funde, dreiecke) = (0, 0);
        var blockTief = Formen.Bit(false).GetAabb();
        foreach (var k in kennungen)
        {
            var l = _alle[k];
            var station = new Station(l, [.. _werte.Waffen.Select(w => w.Modell)], _ordner + "/grafik");
            var fest = Umriss.Feste(l).Where(f => f.Was != "Block").Select(f => new Rect2(f.L - 0.35f, f.U - 0.35f, f.R - f.L + 0.7f, f.O - f.U + 0.7f))
                .Concat(l.Dinge.Select(d => new Rect2(d.X - 1.2f, d.Y - 0.3f, 2.4f, 3.2f)))
                .Concat(l.Baender.Select(b => new Rect2(b.Von - 0.3f, b.Y - 0.8f, b.Bis - b.Von + 0.6f, 1.1f)))
                .Concat(l.Daempfe.Select(d => new Rect2(d.X - 0.8f, d.Y - 0.8f, 1.6f, 1.6f)))
                .Concat(l.Knoepfe.Select(d => new Rect2(d.X - 1, d.Y - 0.8f, 2, 1.6f))).ToList();
            // wo jemand hinkommt: mit gespeicherten Laeufen genau dort, wo die Figur in ihnen war, sonst bis Sprunghoehe ueber allem, worauf man steht
            var (vorn, verdeckt) = (VornPunkte(station), new SortedDictionary<int, int>());
            var meteore = new SortedSet<float>();
            var war = Gewesen(l, k, laeufe, station, vorn, verdeckt, meteore);
            foreach (var x in meteore)
            {
                funde++;
                GD.Print(FormattableString.Invariant($"STECKPROBE FEHLER {k}: der Meteor bei x {x} fliegt durch die Figur"));
            }
            foreach (var (m, n) in verdeckt)
            {
                funde++;
                GD.Print($"STECKPROBE FEHLER {k}: Vordergrund bei x {m} verdeckt die Figur ({n} Punkte)");
            }
            var stehen = Umriss.Feste(l).Where(f => f.Was is not "Decke").Select(f => new Rect2(f.L - 2.5f, f.O, f.R - f.L + 5, 3.6f)).ToList();
            var (links, rechts) = (l.Orte.Count > 0 ? l.Orte[0].Von : l.Boeden.Min(b => b.Von), l.Orte.Count > 0 ? l.Orte[^1].Bis : l.Boeden.Max(b => b.Bis));
            var bloecke = l.Bits.Select((b, i) => (i, Kasten: new Aabb(new(b.X - (b.Breite / 2) + 0.03f, b.Y - Umriss.BitDick + 0.03f, blockTief.Position.Z + 0.03f), new(b.Breite - 0.06f, Umriss.BitDick - 0.06f, blockTief.Size.Z - 0.06f)))).ToList();
            var orte = new SortedDictionary<string, (int Zahl, Aabb Kasten)>(StringComparer.Ordinal);
            foreach (var m in station.GetChildren().OfType<MeshInstance3D>().Where(m => m.Name.ToString().StartsWith('S') && m.Mesh is ArrayMesh))
            {
                var a = m.Mesh.SurfaceGetArrays(0);
                var (v, idx) = (a.Hole<Vector3[]>(Mesh.ArrayType.Vertex), a.Hole<int[]>(Mesh.ArrayType.Index));
                for (var i = 0; i + 2 < idx.Length; i += 3)
                {
                    dreiecke++;
                    var (p, q, r) = (v[idx[i]], v[idx[i + 1]], v[idx[i + 2]]);
                    var kasten = new Aabb(p, Vector3.Zero).Expand(q).Expand(r);
                    void Fund(string was, Vector3 ort)
                    {
                        funde++;
                        var name = FormattableString.Invariant($"{was} bei x {MathF.Round(ort.X):0} y {MathF.Round(ort.Y):0}");
                        orte[name] = orte.TryGetValue(name, out var alt) ? (alt.Zahl + 1, alt.Kasten.Merge(kasten)) : (1, kasten);
                    }
                    foreach (var (nr, b) in bloecke.Where(b => b.Kasten.Intersects(kasten)))
                    {
                        Fund($"Block {nr}", Geklemmt(b));
                    }
                    if (kasten.Position.Z < figur && kasten.End.Z > -figur)
                    {
                        // die Stuecke des Dreiecks in der Spielebene, in Schritten von hoechstens 25 cm
                        var n = Math.Clamp((int)(kasten.Size.Length() / 0.25f), 1, 60);
                        for (var s = 0; s <= n; s++)
                        {
                            for (var t = 0; t <= n - s; t++)
                            {
                                var ort = p + ((q - p) * s / n) + ((r - p) * t / n);
                                if (Math.Abs(ort.Z) < figur && ort.X > links && ort.X < rechts && (war.Count > 0 ? war.Contains(Zelle(ort.X, ort.Y)) : stehen.Any(f => f.HasPoint(new(ort.X, ort.Y)))) && !fest.Any(f => f.HasPoint(new(ort.X, ort.Y))))
                                {
                                    Fund("Spielebene", ort);
                                    (s, t) = (n, n);
                                }
                            }
                        }
                    }
                    Vector3 Geklemmt(Aabb b) => kasten.GetCenter().Clamp(b.Position, b.End);
                }
            }
            // der Rahmen zwischen zwei Orten steht 4,5 m hinter dem Weg und wandert im Blick um bis zu 1,3 m: so weit muss er von jedem glasklaren Block weg sein
            foreach (var o in l.Orte.Skip(1))
            {
                foreach (var b in l.Bits.Where(b => Math.Abs(b.X - o.Von) < (b.Breite / 2) + 0.6f + 1.3f))
                {
                    funde++;
                    GD.Print(FormattableString.Invariant($"STECKPROBE FEHLER {k}: Rahmen bei x {o.Von} scheint durch den Block bei x {b.X}"));
                }
            }
            foreach (var (was, (n, k0)) in orte)
            {
                GD.Print($"STECKPROBE FEHLER {k}: {was}, {n} Dreiecke, zusammen von {k0.Position.Snapped(0.01f)} bis {k0.End.Snapped(0.01f)}");
            }
            station.Free();
            GC.KeepAlive(station);
        }
        GD.Print($"STECKPROBE {(funde == 0 ? "gut" : "FEHLER")}: {kennungen.Length} Level, {dreiecke} Dreiecke geprueft, {funde} stecken in der Spielebene oder in einem Block");
        ArkadeEnde.Beenden(GetTree());
    }
}
