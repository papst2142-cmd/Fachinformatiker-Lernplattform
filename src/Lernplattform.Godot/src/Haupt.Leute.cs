using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 3 Welle 3a T4 "Leute" (Plan P3 Abschnitt 1, Nico 2a: ohne Fussgaenger; Uebergabe P3-L): die Leute des alten Spiels im
/// Godot-Teil, Lagen aus <see cref="LeuteAnsicht"/> (Godot rechnet nichts selbst).
/// <list type="bullet">
/// <item>Personen drinnen als echte Figur mit ihrem Aussehen (statt der Kapsel aus P2-D): ein Netz je Person beim Betreten, je Bild nur
/// die Lage (stehende schauen zur Spielfigur, sitzende zum Tisch); Material des Innenraums (immer Tageslicht). Auftrag = gruenes „!“.</item>
/// <item>Wartende an Haltestellen: eine <see cref="BewegtGruppe"/> (ein Aufruf, Instanz-Shader der Stadt mit Tag/Nacht); wer in den Bus
/// gestiegen ist, fehlt, bis er nach 25 s wieder dasteht (rechnet die Engine im Takt).</item>
/// </list>
/// Festgestalten zeichnet P3-V (sie fahren auf den Strecken der Autos). Je Bild keine neuen Objekte.
/// </summary>
public partial class Haupt
{
    private static readonly Color AuftragFarbe = new(0.20f, 0.78f, 0.35f);
    private readonly Dictionary<InnenPerson, (MeshInstance3D Koerper, Label3D? Ausruf)> _innenPersonen = [];
    private BewegtGruppe? _leuteWartend;
    private System.Numerics.Matrix4x4[] _leuteLagen = [];

    partial void BewegtLeuteNeu(BewegtTakt takt)
    {
        var anzahl = takt.Szene.Haltestellen.Count;
        if (anzahl == 0 || takt.Szene.Grafik is not { } grafik || grafik.Modell(FestVerkehr.WartendModell) is null)
        {
            return;
        }
        _leuteLagen = new System.Numerics.Matrix4x4[anzahl];
        _leuteWartend = BewegtGruppeAnlegen("Wartende", LeuteAnsicht.WartendNetz(grafik), anzahl);
    }

    partial void BewegtLeuteZeichnen(BewegtTakt takt)
    {
        if (_leuteWartend is not { } gruppe || takt.Szene.Grafik is not { } grafik)
        {
            return;
        }
        // "nur jedes zweite Auto" aus derselben Stufe wie die Autos (BewegtWerte, P12-790 B): dann bleibt mehr Platz fuer Wartende
        var n = LeuteAnsicht.WartendeLagen(takt.Verkehr, grafik, BewegtWerte().AutosHalb, _leuteLagen);
        for (var i = 0; i < n; i++)
        {
            gruppe.Setzen(i, _leuteLagen[i]);
        }
        gruppe.Zeigen(n);
    }

    partial void BewegtLeuteWeg()
    {
        // die Gruppe raeumt BewegtEntfernen selbst weg
        _leuteWartend = null;
        _leuteLagen = [];
    }

    /// <summary>Personen des Raums als Figur unter den Raumknoten (aus <see cref="InnenAufbauen"/>).</summary>
    private void LeuteInnenAufbauen(InnenAnsicht ansicht)
    {
        if (_innenKnoten is null || _innenMat is null)
        {
            return;
        }
        foreach (var p in ansicht.Raum.Personen)
        {
            if (InnenNetz(InnenAnsicht.Daten(LeuteAnsicht.PersonNetz(ansicht.Raum, p)), _innenMat) is not { } koerper)
            {
                continue;
            }
            Label3D? ausruf = null;
            if (p.Auftrag)
            {
                var o = LeuteAnsicht.AusrufOrt(ansicht.Raum, p);
                ausruf = new Label3D
                {
                    Text = "!", FontSize = 96, PixelSize = 0.006f, Modulate = AuftragFarbe, OutlineSize = 12,
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, Position = new Vector3(o.X, o.Y, o.Z),
                };
                _innenKnoten.AddChild(ausruf);
            }
            _innenPersonen[p] = (koerper, ausruf);
        }
    }

    /// <summary>Je Bild drinnen: Lage jeder Person (aus <see cref="InnenraumTakt"/>).</summary>
    private void LeuteInnenTakt(InnenAnsicht ansicht, StadtSpiel spiel)
    {
        foreach (var (p, k) in _innenPersonen)
        {
            k.Koerper.Transform = LeuteTransform(LeuteAnsicht.PersonLage(ansicht.Raum, p, spiel.FigurX, spiel.FigurZ));
        }
    }

    /// <summary>Personen vergessen (die Knoten gehen mit dem Raumknoten weg, aus <see cref="InnenAbbauen"/>).</summary>
    private void LeuteInnenAbbauen() => _innenPersonen.Clear();

    /// <summary>Matrix der Engine (Zeilen = Achsen, letzte Zeile = Ort) als Godot-Lage, ohne neue Objekte.</summary>
    private static Transform3D LeuteTransform(in System.Numerics.Matrix4x4 m) => new(
        new Basis(new Vector3(m.M11, m.M12, m.M13), new Vector3(m.M21, m.M22, m.M23), new Vector3(m.M31, m.M32, m.M33)),
        new Vector3(m.M41, m.M42, m.M43));
}
