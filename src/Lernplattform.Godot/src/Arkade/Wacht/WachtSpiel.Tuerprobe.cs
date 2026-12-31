using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur zum Pruefen (Nico 28.12.2026: mit der Maus kommt man nicht durch die Tuer): <c>--wacht-tuerprobe datei</c> geht in jedem Raum der Dungeons
/// <c>--wacht-tuerprobe-dungeons a:n,…</c> zu jeder Tuer, so wie ein Mensch es mit der Maus tut: auf eine Stelle der sichtbaren Oeffnung klicken (unten, in
/// der Mitte, oben im Bogen, links und rechts) oder dort die Taste halten. Der Bildpunkt geht durch die echte Kamera und <see cref="WachtBild.Unter"/>.
/// Gegenprobe <c>--wacht-tuerprobe-alt</c>: der Zeiger meint wie bis Testprogramm 8 nur den Boden hinter dem Bildpunkt.
/// </summary>
public sealed partial class WachtSpiel
{
    /// <summary>Gegenprobe zur Tuerprobe: eine Tuer ist fuer die Maus nur Boden.</summary>
    private static bool TuerNurBoden => Hat("--wacht-tuerprobe-alt");

    private async void Tuerprobe(string datei)
    {
        _probeAus = new StreamWriter(datei) { AutoFlush = true };
        _tafel.Schliessen();
        await Bilderlang(3);
        SetProcess(false);
        var fehler = new SortedDictionary<string, (int Alle, int Fest)>(StringComparer.Ordinal);
        foreach (var d in (Angabe("--wacht-tuerprobe-dungeons") ?? "0:1,1:1,2:1").Split(','))
        {
            var teile = d.Split(':').Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            DungeonBeginnen(teile[0], teile[1]);
            for (var r = 0; r < _dungeon.Raeume.Count; r++)
            {
                RaumBetreten(r, 0);
                _welt = new WachtWelt(_zahlen, _raum, _wege, 1, true, null, _dungeon.Schwierigkeit, _besitz) { WieTestprogramm8 = TuerNurBoden };
                BildNeu();
                var plan = _dungeon.Raeume[r];
                for (var t = 0; t < plan.Tueren.Count; t++)
                {
                    foreach (var halten in new[] { false, true })
                    {
                        foreach (var (name, ort) in Tuerstellen(plan.Tueren[t]))
                        {
                            if (halten && name.Contains("seitlich", StringComparison.Ordinal)) { continue; }
                            var gut = DurchDieTuer(t, ort, halten);
                            var fall = $"{(halten ? "halten" : "Klick")} {(plan.Tueren[t].Seite is WachtSeite.N or WachtSeite.W ? "Bogen" : "Luecke")} {name}";
                            fehler.TryGetValue(fall, out var z);
                            fehler[fall] = (z.Alle + 1, z.Fest + (gut ? 0 : 1));
                            if (!gut) { _probeAus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"steckt: Dungeon {d} Raum {r} Tuer {t} {plan.Tueren[t].Seite} {fall}, steht {NVec.Distance(_welt.Ort, _raum.TuerOrt(t)):0.00} m davor")); }
                        }
                    }
                }
                await Bilderlang(1);
            }
        }
        foreach (var (fall, (alle, fest)) in fehler) { Belegt($"{fall}: {alle - fest} von {alle} durch die Tuer", fest == 0); }
        ProbeFertig();
    }

    /// <summary>Stellen einer Tuer, auf die man klickt: im Bogen in vier Hoehen, bei einer Luecke in der Bruestung der dunkle Boden davor.</summary>
    private static IEnumerable<(string Name, Vector3 Ort)> Tuerstellen(WachtTuer t)
    {
        var (di, dj) = WachtGenerator.Schritt(t.Seite);
        var kante = WachtRaum.Mitte(t.I, t.J) + (new NVec(di, dj) * (WachtPlan.Zelle / 2));
        var quer = new NVec(-dj, di);
        foreach (var (seite, q) in new[] { ("", 0f), (" seitlich links", -0.55f), (" seitlich rechts", 0.55f) })
        {
            if (t.Seite is WachtSeite.N or WachtSeite.W) { foreach (var h in new[] { 0.1f, 0.9f, 1.7f, 2.3f }) { yield return (string.Create(CultureInfo.InvariantCulture, $"Hoehe {h:0.0} m{seite}"), WachtBild.Welt(kante + (quer * q), h)); } }
            else { foreach (var w in new[] { 0.2f, 1f, 1.7f }) { yield return (string.Create(CultureInfo.InvariantCulture, $"{w:0.0} m davor{seite}"), WachtBild.Welt(kante + (quer * q) + (new NVec(di, dj) * w))); } }
        }
    }

    private bool DurchDieTuer(int tuer, Vector3 ort, bool halten)
    {
        _welt = new WachtWelt(_zahlen, _raum, _wege, 1, true, null, _dungeon.Schwierigkeit, _besitz) { WieTestprogramm8 = TuerNurBoden };
        var t = _dungeon.Raeume[_raumNr].Tueren[tuer];
        var (di, dj) = WachtGenerator.Schritt(t.Seite);
        // drei Meter vor der Tuer und etwas daneben, wie man im Raum steht
        var vor = _raum.TuerOrt(tuer);
        var stand = new[] { 0.8f, -0.8f, 0f }.SelectMany(q => new[] { 3f, 2.5f, 2f }.Select(w => vor - (new NVec(di, dj) * w) + (new NVec(-dj, di) * q)))
            .Where(p => _raum.Frei(p, _zahlen.Held.Radius) && _raum.FreieLinie(p, vor, _zahlen.Held.Radius)).Cast<NVec?>().FirstOrDefault();
        if (stand is not { } platz) { _probeAus!.WriteLine($"kein freier Platz vor Tuer {tuer} in Raum {_raumNr}"); return false; }
        _welt.Hinstellen(platz);
        _bild.WeltFuerProbe(_welt);
        _bild.Merken();
        _bild.KameraFuerProbe();
        for (var i = 0; i < 300; i++)
        {
            var e = i > 0 && !halten ? default : Mauseingabe(_bild.Bildpunkt(ort), i == 0) with { Halten = halten };
            _welt.Schritt(e);
            if (_welt.Ereignisse.Any(x => x.Art == WachtArt.Tuer && x.Nr == tuer)) { return true; }
            if (halten) { _bild.KameraFuerProbe(); }
        }
        return false;
    }
}
