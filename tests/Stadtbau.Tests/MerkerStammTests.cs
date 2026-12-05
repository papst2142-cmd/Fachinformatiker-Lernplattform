using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Xunit;

namespace Stadtbau.Tests;

/// <summary>
/// Lauf 1448 (Start-Test Werkzeug, Messpunkt „Aussehen tauschen Vorschau“ 405 bis 610 ms statt rund 180): das Werkzeug baut je
/// Pruefung eine neue Grafik mit den eigenen Gebaeuden; die Merker der Tueren (A 1.51.0) hingen an der Grafik und waren darum
/// immer leer. Seit dem gelten sie fuer alle Grafiken eines Stamms, solange jedes Modell dasselbe Objekt ist wie im Stamm.
/// </summary>
public sealed class MerkerStammTests
{
    private static PyObjekt Stadtdaten() => new()
    {
        {
            "bauteile", new PyObjekt
            {
                { "bau:probe", new PyObjekt { { "teile", Bauteile.TeileDaten([new(Bauteile.Praefix + "building-door", 0, 0, 0, 0)]) }, { "eingang", Bauteile.EingaengeDaten([new(0, 0, Bauteile.Seiten.Sued)]) } } },
            }
        },
    };

    [Fact]
    public void MerkerTraeger_StammFuerSpielModelle_EigeneGrafikFuerEigeneGebaeude_GegenprobeJeDreieck()
    {
        var basis = Daten.Spiel.Grafik!;
        var stamm = basis.Stamm; // die geladene modelle.bin (die Spielgrafik selbst entsteht schon mit Mit)
        Assert.Same(stamm, stamm.Stamm);
        var g1 = Bauteile.MitGebaeuden(basis, Stadtdaten(), Katalog.Bauteil)!;
        var g2 = Bauteile.MitGebaeuden(basis, Stadtdaten(), Katalog.Bauteil)!;
        Assert.NotSame(g1, g2);
        Assert.Same(stamm, g1.Stamm);
        Assert.Same(stamm, g2.Stamm);
        var spielModell = stamm.Modelle.First().Name;
        Assert.Same(stamm, g1.MerkerTraeger([spielModell]));
        Assert.Same(stamm, g2.MerkerTraeger([spielModell, "gibt-es-nicht"]));
        // ein eigenes Gebaeude: je Grafik eigene Merker (gleicher Name, vielleicht andere Form)
        Assert.Same(g1, g1.MerkerTraeger([spielModell, "bau:probe"]));
        Assert.Same(g2, g2.MerkerTraeger(["bau:probe"]));
        // Gegenprobe: eine Grafik mit anderen Modellobjekten (Farbe je Dreieck) ist ihr eigener Stamm
        var je = stamm.JeDreieck();
        Assert.Same(je, je.Stamm);
        Assert.Same(je, je.MerkerTraeger([spielModell]));
        Assert.Same(stamm, basis.MerkerTraeger([spielModell]));
    }
}
