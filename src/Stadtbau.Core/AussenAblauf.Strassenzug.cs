using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Core;

/// <summary>Teil von <see cref="AussenAblauf"/> (aus <c>KartenFlaeche.Strassenzug.cs</c>, Weisung P12-995 Schritt 0).</summary>
public sealed partial class AussenAblauf
{
    private Strassenzug? _zugVorlage;
    private CancellationTokenSource? _zugAbbruch;
    private (double Ax, double Ay, double Bx, double By, bool Raster, Strassenzug Vorlage)? _zugSchluessel;

    /// <summary>Gewaehlte Ausstattung fuer „Straße ziehen“ (null = nur die Straße, wie bisher).</summary>
    public Strassenzug? ZugVorlage
    {
        get => _zugVorlage;
        set
        {
            _zugVorlage = value;
            ZugPlanNeu();
            ZiehenGeaendert?.Invoke();
            Neuzeichnen();
        }
    }

    /// <summary>Plan der Vorschau (erst schnell, nach der Nachpruefung mit <see cref="StrassenzugPlan.Nachgeprueft"/>), null = keiner.</summary>
    public StrassenzugPlan? ZugVorschau { get; private set; }

    /// <summary>Die Nachpruefung im Hintergrund ist fertig, <see cref="ZugVorschau"/> ist jetzt der Plan des Schritts.</summary>
    public event Action? ZugGeprueft;

    /// <summary>Wird gerade eine Straße mit Ausstattung gezogen?</summary>
    public bool ZugAktiv => ZiehArtAktiv == ZiehArt.Strasse && _zugVorlage is not null;

    /// <summary>Vorschau neu planen (nach jeder Bewegung) und die Nachpruefung im Hintergrund anstossen.</summary>
    private void ZugPlanNeu()
    {
        _zugAbbruch?.Cancel();
        _zugAbbruch = null;
        if (!ZugAktiv || ZiehAnfang is not { } a || ZiehZiel is not { } z || Stand is not { } stand || _projekt is not { } projekt)
        {
            ZugVorschau = null;
            _zugSchluessel = null;
            return;
        }
        var vorlage = _zugVorlage!;
        var raster = Raster;
        var schluessel = (a.X, a.Y, z.X, z.Y, raster, vorlage);
        if (_zugSchluessel == schluessel && ZugVorschau is not null)
        {
            return;
        }
        _zugSchluessel = schluessel;
        ZugVorschau = AussenBearbeitung.StrassenzugPlanen(stand, a.X, a.Y, z.X, z.Y, raster, vorlage);
        if (!ZugVorschau.Gefunden || ZugVorschau.Stuecke.Count == 0)
        {
            return;
        }
        // Nachpruefung auf einer Kopie im Hintergrund (der Stand des Projekts bleibt unberuehrt)
        var kopie = (PyObjekt)Py.Kopie(stand)!;
        var pruefen = projekt.ZugPruefen();
        var abbruch = new CancellationTokenSource();
        _zugAbbruch = abbruch;
        _ = Task.Run(() =>
        {
            try
            {
                var fertig = AussenBearbeitung.StrassenzugPlanen(kopie, a.X, a.Y, z.X, z.Y, raster, vorlage, pruefen, abbruch.Token);
                Zurueck(() =>
                {
                    if (abbruch.IsCancellationRequested || !ReferenceEquals(_zugAbbruch, abbruch))
                    {
                        return;
                    }
                    ZugVorschau = fertig;
                    ZiehenGeaendert?.Invoke();
                    ZugGeprueft?.Invoke();
                    Neuzeichnen();
                });
            }
            catch (OperationCanceledException)
            {
                // neue Bewegung: diese Nachpruefung ist ueberholt
            }
        });
    }

    /// <summary>Der fertig nachgepruefte Plan genau dieser Punkte (sonst null, dann prueft der Schritt selbst).</summary>
    private StrassenzugPlan? ZugPlanFuer(double ax, double ay, double bx, double by, bool raster) =>
        ZugVorschau is { Nachgeprueft: true } p && _zugSchluessel == (ax, ay, bx, by, raster, _zugVorlage!) ? p : null;

    /// <summary>Straße mit Ausstattung ziehen (aus <see cref="ZiehenBis"/>): ein Schritt, Meldung mit Zahl der Stuecke.</summary>
    private AussenStelle? ZugZiehenBis(Punkt a, double x, double y)
    {
        if (_projekt is null)
        {
            return null;
        }
        var raster = Raster;
        var vorlage = _zugVorlage!;
        var (strasse, neu, plan) = _projekt.StrassenzugZiehen(a.X, a.Y, x, y, raster, vorlage, ZugPlanFuer(a.X, a.Y, x, y, raster));
        if (!plan.Gefunden)
        {
            ZiehGrund = plan.Plan.Grund;
            ZiehenGeaendert?.Invoke();
            Gemeldet?.Invoke(plan.Plan.Grund!);
            Neuzeichnen();
            return null;
        }
        _zugAbbruch?.Cancel();
        _zugAbbruch = null;
        ZugVorschau = null;
        _zugSchluessel = null;
        ZiehAnfang = null;
        ZiehZiel = null;
        ZiehGrund = null;
        ZiehenGeaendert?.Invoke();
        Gemeldet?.Invoke(Texte.ZugGesetzt(Verbindung.Stuecke(plan.Plan).Count, neu.Count, plan.Ausgelassen));
        Waehlen(strasse);
        return strasse;
    }
}
