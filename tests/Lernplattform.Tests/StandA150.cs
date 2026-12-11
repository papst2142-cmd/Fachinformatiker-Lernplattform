using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.51.0 (Weisung P12-622): die festen Zaehlwerte und Hashes der Stadt gelten mit der Darstellung bis A 1.50.0. Die neuen,
/// von Nico freigegebenen Teile (Fenster b, Baeume B, Bitumen und Dachfarben) haben je eine eigene Probe mit Gegenprobe
/// (FensterBTests, BaeumeBTests, DaecherTests); hier schaltet ein Block sie fuer die festen Werte auf den alten Stand.
/// Die Senke (G5c) braucht keinen Schalter: ohne gemalte Senke baut die Stadt bitgleich wie vorher.
/// </summary>
internal sealed class StandA150 : IDisposable
{
    private readonly bool _fenster = StadtSzene.FensterAltFuerTests;
    private readonly bool _dach = StadtSzene.DachAltFuerTests;
    private readonly bool _umfaerben = Jahreszeitfarben.DachUmfaerbenAltFuerTests;
    private readonly bool _baum = Fernform.BaumAltFuerTests;
    private readonly bool _versatz = StadtTuerweg.VersatzAltFuerTests;
    private readonly bool _steg = Fusswege.GezeichnetAltFuerTests;
    private readonly bool _tuerfeld = Tuerfeld.AltFuerTests;
    private readonly bool _tannen = Tannenersatz.AusFuerTests;
    private readonly bool _laub = Laubersatz.AusFuerTests;
    private readonly bool _tor = StadtSzene.TorAltFuerTests;
    private readonly bool _laterne = Nachtlicht.AlterAbstandFuerTests;
    private readonly bool _park = StadtSzene.ParkAltFuerTests;

    public StandA150()
    {
        StadtSzene.FensterAltFuerTests = true;
        StadtSzene.DachAltFuerTests = true;
        Jahreszeitfarben.DachUmfaerbenAltFuerTests = true;
        Fernform.BaumAltFuerTests = true;
        // A 1.51.0 (P12-627): Wege mit Versatz und am Steg wie bis A 1.50.0 (eigene Proben in WegeTuerenTests)
        StadtTuerweg.VersatzAltFuerTests = true;
        Fusswege.GezeichnetAltFuerTests = true;
        // A 1.51.0 (P12-640): Tueren ohne Tuerfeld, Wege an den Tueren wie bisher (eigene Proben in TuerenNicoStadtTests)
        Tuerfeld.AltFuerTests = true;
        // A 1.51.0 (P12-644): die heutigen Tannen (eigene Proben in TannenersatzTests)
        Tannenersatz.AusFuerTests = true;
        // A 1.51.0 (P12-646): die heutigen Laubbaeume (eigene Proben in LaubersatzTests)
        Laubersatz.AusFuerTests = true;
        // A 1.51.0 (P12-648): Kaesten an der Kante des Hauskastens (eigene Probe in TuerenNicoStadtTests)
        StadtSzene.TorAltFuerTests = true;
        // A 1.57.1 (Sammelliste 530): Laternen wie bis A 1.57.0 bei Rand 0,5 (eigene Probe mit Gegenprobe in LaternenLaufwegTests)
        Nachtlicht.AlterAbstandFuerTests = true;
        // A 1.58.3 (Sammelliste 580): Parks als Quader wie bis A 1.58.2 (eigene Probe mit Gegenprobe in ParkEbenTests)
        StadtSzene.ParkAltFuerTests = true;
    }

    public void Dispose()
    {
        StadtSzene.FensterAltFuerTests = _fenster;
        StadtSzene.DachAltFuerTests = _dach;
        Jahreszeitfarben.DachUmfaerbenAltFuerTests = _umfaerben;
        Fernform.BaumAltFuerTests = _baum;
        StadtTuerweg.VersatzAltFuerTests = _versatz;
        Fusswege.GezeichnetAltFuerTests = _steg;
        Tuerfeld.AltFuerTests = _tuerfeld;
        Tannenersatz.AusFuerTests = _tannen;
        Laubersatz.AusFuerTests = _laub;
        StadtSzene.TorAltFuerTests = _tor;
        Nachtlicht.AlterAbstandFuerTests = _laterne;
        StadtSzene.ParkAltFuerTests = _park;
    }
}
