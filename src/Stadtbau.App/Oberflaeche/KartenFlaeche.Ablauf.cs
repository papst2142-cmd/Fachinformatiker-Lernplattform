using System.Numerics;
using Avalonia;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using V2 = System.Numerics.Vector2;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// S 0.83.0 (Weisung P12-995 Schritt 0, WG-08 Frage 2 = a): der Ablauf der Karte (Setzen, Waehlen, Ziehen, Reihe, Gruppe, Tuer,
/// Pinsel, Strassenzug, Massband, Verlauf) steht in <see cref="AussenAblauf"/> (Stadtbau.Core, ohne Oberflaeche); die Karte
/// zeichnet, wertet Maus und Finger aus und reicht hier nur weiter. Dieselben Schritte nutzt das Godot-Werkzeug.
/// </summary>
public sealed partial class KartenFlaeche
{
    /// <summary>Der Ablauf dieser Karte (dieselben Schritte wie im Godot-Werkzeug).</summary>
    public AussenAblauf Ablauf { get; } = new();

    private static Point? Pkt(Punkt? p) => p is { } q ? new Point(q.X, q.Y) : null;

    public AussenArt? SetzenArt { get => Ablauf.SetzenArt; set => Ablauf.SetzenArt = value; }

    public bool MassbandAn { get => Ablauf.MassbandAn; set => Ablauf.MassbandAn = value; }

    public bool MehrereWaehlen { get => Ablauf.MehrereWaehlen; set => Ablauf.MehrereWaehlen = value; }

    public PinselArt? GelaendePinsel { get => Ablauf.GelaendePinsel; set => Ablauf.GelaendePinsel = value; }

    public bool ReiheAn { get => Ablauf.ReiheAn; set => Ablauf.ReiheAn = value; }

    public ReiheWahl ReiheWahl { get => Ablauf.ReiheWahl; set => Ablauf.ReiheWahl = value; }

    public Strassenzug? ZugVorlage { get => Ablauf.ZugVorlage; set => Ablauf.ZugVorlage = value; }

    public TuerFassade? Fassade => Ablauf.Fassade;

    public Massband Massband => Ablauf.Massband;

    public event Action? MassbandGeaendert { add => Ablauf.MassbandGeaendert += value; remove => Ablauf.MassbandGeaendert -= value; }

    public string? MassbandText => Ablauf.MassbandText;

    public void MassbandTippen(double x, double y, double? fang = null, bool dreiD = false) => Ablauf.MassbandTippen(x, y, fang, dreiD);

    public void MassbandSchweben3D(double x, double y, double fang) => Ablauf.MassbandSchweben3D(x, y, fang);

    public IReadOnlyList<AussenStelle> Gruppe => Ablauf.Gruppe;

    public bool GruppeAktiv => Ablauf.GruppeAktiv;

    public IReadOnlyList<AussenStelle> Gewaehlt => Ablauf.Gewaehlt;

    public event Action? MehrereGeaendert { add => Ablauf.MehrereGeaendert += value; remove => Ablauf.MehrereGeaendert -= value; }

    public void GruppeSetzen(IEnumerable<AussenStelle> stellen) => Ablauf.GruppeSetzen(stellen);

    public void Umschalten(AussenStelle s) => Ablauf.Umschalten(s);

    public bool BereichUmschalten(double x, double y) => Ablauf.BereichUmschalten(x, y);

    public void AlleWaehlen() => Ablauf.AlleWaehlen();

    public void GruppeVerschieben(double dx, double dy) => Ablauf.GruppeVerschieben(dx, dy);

    public void GruppeDrehen(bool rueckwaerts = false) => Ablauf.GruppeDrehen(rueckwaerts);

    public void GruppeKopieren() => Ablauf.GruppeKopieren();

    public void GruppeLoeschen() => Ablauf.GruppeLoeschen();

    public void RahmenWaehlen(IEnumerable<AussenStelle> drin, bool dazu) => Ablauf.RahmenWaehlen(drin, dazu);

    public void UmschaltenMitMeldung(AussenStelle s) => Ablauf.UmschaltenMitMeldung(s);

    public float PinselGroesse { get => Ablauf.PinselGroesse; set => Ablauf.PinselGroesse = value; }

    public float PinselStaerke { get => Ablauf.PinselStaerke; set => Ablauf.PinselStaerke = value; }

    public event Action? PinselGeaendert { add => Ablauf.PinselGeaendert += value; remove => Ablauf.PinselGeaendert -= value; }

    internal bool PinselZugAnwenden(IReadOnlyList<V2> zug) => Ablauf.PinselZugAnwenden(zug);

    public bool ReiheAktiv => Ablauf.ReiheAktiv;

    public Point? ReiheAnfang => Pkt(Ablauf.ReiheAnfang);

    public Point? ReiheZiel => Pkt(Ablauf.ReiheZiel);

    public ReihenPlan? ReiheVorschau => Ablauf.ReiheVorschau;

    public event Action? ReiheGeaendert { add => Ablauf.ReiheGeaendert += value; remove => Ablauf.ReiheGeaendert -= value; }

    public void ReiheAnfangSetzen(double x, double y) => Ablauf.ReiheAnfangSetzen(x, y);

    public void ReiheZielSetzen(double x, double y) => Ablauf.ReiheZielSetzen(x, y);

    public bool ReiheAbbrechen() => Ablauf.ReiheAbbrechen();

    public IReadOnlyList<AussenStelle> ReiheBis(double x, double y) => Ablauf.ReiheBis(x, y);

    public StrassenzugPlan? ZugVorschau => Ablauf.ZugVorschau;

    public event Action? ZugGeprueft { add => Ablauf.ZugGeprueft += value; remove => Ablauf.ZugGeprueft -= value; }

    public bool ZugAktiv => Ablauf.ZugAktiv;

    public AussenStelle? TuerFuer => Ablauf.TuerFuer;

    public event Action? TuerModusGeaendert { add => Ablauf.TuerModusGeaendert += value; remove => Ablauf.TuerModusGeaendert -= value; }

    public (Vector2 Punkt, Vector2 Aussen)? TuerVorschau => Ablauf.TuerVorschau;

    public IReadOnlyList<Vector2>? TuerModellTueren => Ablauf.TuerModellTueren;

    public TuerFassade.Platz? TuerPlatz => Ablauf.TuerPlatz;

    public void TuerSetzenStarten(AussenStelle s, bool still = false) => Ablauf.TuerSetzenStarten(s, still);

    public void TuerSetzenBeenden() => Ablauf.TuerSetzenBeenden();

    public void TuerModellTuerenAus(StadtSzene szene) => Ablauf.TuerModellTuerenAus(szene);

    public Task FassadeBereit => Ablauf.FassadeBereit;

    public int FassadeAufBedienfaden => Ablauf.FassadeAufBedienfaden;

    public static bool TippSofortAltFuerTests { get => AussenAblauf.TippSofortAltFuerTests; set => AussenAblauf.TippSofortAltFuerTests = value; }

    public bool AmHaus(double x, double y, double? weite = null) => Ablauf.AmHaus(x, y, weite);

    public void TuerVorschauAn(double x, double y) => Ablauf.TuerVorschauAn(x, y);

    public void TuerVorschauWeg() => Ablauf.TuerVorschauWeg();

    public string? TuerSetzenAn(double x, double y, double? weite = null) => Ablauf.TuerSetzenAn(x, y, weite);

    public event Action<string>? OrtGewaehlt { add => Ablauf.OrtGewaehlt += value; remove => Ablauf.OrtGewaehlt -= value; }

    public event Action? AuswahlGeaendert { add => Ablauf.AuswahlGeaendert += value; remove => Ablauf.AuswahlGeaendert -= value; }

    public event Action<string>? Gemeldet { add => Ablauf.Gemeldet += value; remove => Ablauf.Gemeldet -= value; }

    public AussenStelle? Auswahl => Ablauf.Auswahl;

    public event Action? SetzenGeaendert { add => Ablauf.SetzenGeaendert += value; remove => Ablauf.SetzenGeaendert -= value; }

    public void SetzenBeenden() => Ablauf.SetzenBeenden();

    public int SetzenDreh { get => Ablauf.SetzenDreh; set => Ablauf.SetzenDreh = value; }

    public static bool DrehbarBeimSetzen(AussenArt? art) => AussenAblauf.DrehbarBeimSetzen(art);

    public void SetzenDrehen(bool rueckwaerts = false) => Ablauf.SetzenDrehen(rueckwaerts);

    public string? SetzenModell { get => Ablauf.SetzenModell; set => Ablauf.SetzenModell = value; }

    public bool SetzenGespiegelt => Ablauf.SetzenGespiegelt;

    public void SetzenSpiegeln() => Ablauf.SetzenSpiegeln();

    public void Spiegeln() => Ablauf.Spiegeln();

    public Blueprint? SetzenBlueprint { get => Ablauf.SetzenBlueprint; set => Ablauf.SetzenBlueprint = value; }

    public bool Raster { get => Ablauf.Raster; set => Ablauf.Raster = value; }

    public List<StadtbauFund> Funde { get => Ablauf.Funde; set => Ablauf.Funde = value; }

    public Projekt? Projekt => Ablauf.Projekt;

    public ZiehArt? ZiehArtAktiv => Ablauf.ZiehArtAktiv;

    public Point? ZiehAnfang => Pkt(Ablauf.ZiehAnfang);

    public Point? ZiehZiel => Pkt(Ablauf.ZiehZiel);

    public string? ZiehGrund => Ablauf.ZiehGrund;

    public event Action? ZiehenGeaendert { add => Ablauf.ZiehenGeaendert += value; remove => Ablauf.ZiehenGeaendert -= value; }

    public void ZiehAnfangVerwerfen() => Ablauf.ZiehAnfangVerwerfen();

    public void ZiehAnfangSetzen(double x, double y) => Ablauf.ZiehAnfangSetzen(x, y);

    public void ZiehZielSetzen(double x, double y) => Ablauf.ZiehZielSetzen(x, y);

    public bool ZiehAbbrechen() => Ablauf.ZiehAbbrechen();

    public AussenStelle? ZiehenBis(double x, double y) => Ablauf.ZiehenBis(x, y);

    public void Waehlen(AussenStelle? s) => Ablauf.Waehlen(s);

    public void WaehlenMitMeldung(AussenStelle? s) => Ablauf.WaehlenMitMeldung(s);

    public bool InnenOeffnen(AussenStelle s) => Ablauf.InnenOeffnen(s);

    public AussenStelle? SetzenAn(double x, double y) => Ablauf.SetzenAn(x, y);

    public void Verschieben(double dx, double dy) => Ablauf.Verschieben(dx, dy);

    public void EckpunktDazu() => Ablauf.EckpunktDazu();

    public void EckpunktWeg() => Ablauf.EckpunktWeg();

    public void Drehen(bool rueckwaerts = false) => Ablauf.Drehen(rueckwaerts);

    public void DrehenUm(int grad) => Ablauf.DrehenUm(grad);

    public void WinkelSetzen(int grad) => Ablauf.WinkelSetzen(grad);

    public void Kopieren() => Ablauf.Kopieren();

    public void Loeschen() => Ablauf.Loeschen();

}
