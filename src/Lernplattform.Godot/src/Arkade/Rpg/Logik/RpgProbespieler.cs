using System.Numerics;

namespace Lernplattform.GodotTeil.Arkade.Rpg;

/// <summary>Einfacher automatischer Spieler: fuer die Pruefung der Regeln, die Messung und das Video. Er haelt Abstand, zielt, sammelt und gibt Seelen aus.</summary>
public sealed class RpgProbespieler
{
    /// <summary>false = gibt nie Seelen aus (Gegenprobe: das Spiel muss dann deutlich schwerer sein).</summary>
    public bool NutztSeelen { get; init; } = true;

    private readonly IRpgWege _wege;
    private float _drehsinn = 1;

    public RpgProbespieler(IRpgWege wege) => _wege = wege;

    public RpgEingabe Naechste(RpgWelt w)
    {
        var h = w.Held;
        var gegner = w.Alle.Where(x => x.IstGegner && x.Lebt && x.Tun != WesenTun.Erscheint).OrderBy(x => Vector2.DistanceSquared(x.Ort, h.Ort)).ToList();
        var ziel = gegner.FirstOrDefault(x => w.Raum.Sicht(h.Ort, x.Ort)) ?? gegner.FirstOrDefault();
        // Seelenfresser an einer Seele zuerst
        if (gegner.FirstOrDefault(x => x.Tun == WesenTun.Frisst && Vector2.Distance(x.Ort, h.Ort) < w.Z.Funken.Reichweite && w.Raum.Sicht(h.Ort, x.Ort)) is { } dieb) { ziel = dieb; }

        var gehen = Vector2.Zero;
        var nah = gegner.FirstOrDefault();
        var seele = w.Vorrat < w.Z.Held.SeelenGrenze ? w.Seelen.OrderBy(s => Vector2.DistanceSquared(s.Ort, h.Ort)).FirstOrDefault() : null;
        if (nah is not null && Vector2.Distance(nah.Ort, h.Ort) < 2.8f)
        {
            // weg und im Bogen; an der Wand die andere Seite herum
            var weg = Vector2.Normalize(h.Ort - nah.Ort + new Vector2(0.001f, 0));
            gehen = Vector2.Normalize(weg + (new Vector2(-weg.Y, weg.X) * _drehsinn * 0.9f));
            if (!w.Raum.Sicht(h.Ort, h.Ort + (gehen * 0.9f), h.Radius)) { _drehsinn = -_drehsinn; gehen = new Vector2(-weg.Y, weg.X) * _drehsinn; }
        }
        else if (seele is not null) { gehen = Hin(w, seele.Ort); }
        else if (ziel is not null && Vector2.Distance(ziel.Ort, h.Ort) > 6f) { gehen = Hin(w, ziel.Ort); }

        var sicht = ziel is not null && Vector2.Distance(ziel.Ort, h.Ort) <= w.Z.Funken.Reichweite && w.Raum.Sicht(h.Ort, ziel.Ort);
        var gefahr = gegner.Any(x => x.Tun == WesenTun.HoltAus && x.Ziel == h.Nr && x.Zeit > 0.2f && Vector2.Distance(x.Ort, h.Ort) < 1.6f);
        return new(gehen, ziel is null ? null : ziel.Ort - h.Ort, sicht, gefahr,
            Kraft1: NutztSeelen && gegner.Count > 0 && w.Krieger < w.Z.Krieger.Hoechstens && w.Vorrat >= w.Z.Krieger.Seelen && (h.Leben > 45 || w.Vorrat >= w.Z.Krieger.Seelen + w.Z.Laterne.Seelen),
            Laterne: NutztSeelen && h.Leben <= h.LebenVoll - w.Z.Laterne.Heilt && w.Vorrat >= w.Z.Laterne.Seelen,
            AutoZiel: false);
    }

    private Vector2 Hin(RpgWelt w, Vector2 ort)
    {
        var p = w.Raum.Sicht(w.Held.Ort, ort, w.Held.Radius) ? ort : _wege.Naechster(w.Held.Ort, ort);
        return Vector2.DistanceSquared(p, w.Held.Ort) < 1e-4f ? Vector2.Zero : Vector2.Normalize(p - w.Held.Ort);
    }
}
