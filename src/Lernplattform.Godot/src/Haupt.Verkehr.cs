using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 3 Welle 3a T1 (Teil P3-V, Plan P3 Abschnitt 1): Autos, Ampellichter und Festgestalten im Godot-Spiel wie das Spiel der App.
/// Der Verkehr faehrt im <see cref="BewegtTakt"/> (Engine, haelt vor Figur, Ampel, Kreuzung und Schranke); hier werden nur Lagen gezeichnet
/// (<see cref="VerkehrAnsicht"/>, je Modell eine <see cref="BewegtGruppe"/>), die Ampellichter nach ihrem Takt (<see cref="Ampeln.GruppeAn"/>
/// mit der Fahrzeit des Verkehrs) ein- und ausgeschaltet und zu den Festzeiten die Gestalten statt der Autos gezeigt (Satz nach der
/// Spieluhr, neuer Satz im Hintergrund gebaut wie <c>StadtFlaeche.UebergangTakt</c>). Drinnen sind keine Autos zu sehen.
/// </summary>
public partial class Haupt
{
    private VerkehrAnsicht? _verkehrAnsicht;
    private BewegtGruppe?[] _verkehrGruppen = [];
    private readonly Dictionary<string, BewegtGruppe?> _verkehrVorrat = new(StringComparer.Ordinal);
    private (StadtSzene Szene, Task<VerkehrAnsicht> Aufgabe)? _verkehrBau;
    private long _verkehrGeprueft = -VerkehrPruefenAlle;
    private (int Knoten, int Gruppe)[] _ampelKnoten = [];
    private bool[] _ampelAn = [];

    /// <summary>So viele feste Schritte (1 s) zwischen zwei Pruefungen, ob sich der Satz mit der Spieluhr aendert.</summary>
    private const int VerkehrPruefenAlle = 60;

    partial void BewegtVerkehrNeu(BewegtTakt takt)
    {
        _verkehrBau = null;
        _verkehrGeprueft = -VerkehrPruefenAlle;
        AmpelKnotenSuchen();
        if (takt.Spiel?.Grafik is not { } grafik)
        {
            _verkehrAnsicht = null;
            return;
        }
        // wie SatzSetzen der App beim Start: der Satz zur Uhr sofort (Autos: der Verkehr des Takts, sonst der Verkehr der Gestalten)
        var satz = VerkehrAnsicht.SatzFuer(takt.Szene, takt.Spiel.Jetzt.Uhr);
        var halb = VerkehrWerte().AutosHalb;
        VerkehrEinsetzen(takt, satz == FestVerkehr.Satz.Autos
            ? VerkehrAnsicht.Bauen(takt.Szene, satz, grafik, halb, takt.Verkehr)
            : VerkehrAnsicht.Bauen(takt.Szene, satz, grafik, halb));
    }

    partial void BewegtVerkehrZeichnen(BewegtTakt takt)
    {
        AmpelnZeichnen(takt.Verkehr);
        if (_verkehrAnsicht is not { } ansicht || takt.Spiel is not { } spiel)
        {
            return;
        }
        if (spiel.ImInnenraum)
        {
            // drinnen keine Autos (wie die App); der Satz wechselt beim Hinausgehen
            VerkehrZeigen(0);
            return;
        }
        var werte = VerkehrWerte();
        if (_verkehrBau is { Aufgabe.IsCompleted: true } bau)
        {
            _verkehrBau = null;
            if (bau.Aufgabe.IsCompletedSuccessfully && ReferenceEquals(bau.Szene, takt.Szene) && bau.Aufgabe.Result.Halb == werte.AutosHalb)
            {
                ansicht = bau.Aufgabe.Result;
                VerkehrEinsetzen(takt, ansicht);
            }
            _verkehrGeprueft = -VerkehrPruefenAlle;
        }
        if (ansicht.Halb != werte.AutosHalb && spiel.Grafik is { } g)
        {
            // Stufe geaendert (nur jedes zweite Auto): gleicher Satz, gleicher Verkehr, Gruppen neu (wie AutoNetzeNeu der App)
            ansicht = VerkehrAnsicht.Bauen(takt.Szene, ansicht.Satz, g, werte.AutosHalb, ansicht.Verkehr);
            VerkehrEinsetzen(takt, ansicht);
        }
        if (_verkehrBau is null && takt.Schritte - _verkehrGeprueft >= VerkehrPruefenAlle && spiel.Grafik is { } grafik)
        {
            _verkehrGeprueft = takt.Schritte;
            var ziel = VerkehrAnsicht.SatzFuer(takt.Szene, spiel.Jetzt.Uhr);
            if (ziel != ansicht.Satz)
            {
                // im Hintergrund bauen (Gestalten und Verkehr, nur Engine), danach sofort einsetzen (wie die App bei Rundwegen)
                var szene = takt.Szene;
                var halb = werte.AutosHalb;
                _verkehrBau = (szene, Task.Run(() => VerkehrAnsicht.Bauen(szene, ziel, grafik, halb)));
            }
        }
        // ab dem Abstand der Stufe die Fernformen (wie StadtFlaeche.AutoLagenSetzen mit dem Abstand der Spielkamera)
        var abstand = _kameraFuehrung?.Aktuell.Abstand ?? _abstand;
        ansicht.LagenSetzen(werte.Fern(abstand));
        var eintraege = ansicht.Eintraege;
        for (var k = 0; k < eintraege.Count && k < _verkehrGruppen.Length; k++)
        {
            if (_verkehrGruppen[k] is not { } gruppe)
            {
                continue;
            }
            var e = eintraege[k];
            for (var i = 0; i < e.Anzahl; i++)
            {
                gruppe.Setzen(i, e.Lagen[i]);
            }
            gruppe.Zeigen(e.Anzahl);
        }
    }

    partial void BewegtVerkehrWeg()
    {
        // die Gruppen selbst raeumt BewegtEntfernen weg; die Ampellichter wieder wie ohne Spiel (alle an, nur Teil 0)
        _verkehrAnsicht = null;
        _verkehrGruppen = [];
        _verkehrVorrat.Clear();
        _verkehrBau = null;
        foreach (var (knoten, _) in _ampelKnoten)
        {
            if (knoten < _netzKnoten.Length && _netzKnoten[knoten] is { } n && IsInstanceValid(n))
            {
                n.Visible = _g.Teil == 0;
            }
        }
        _ampelKnoten = [];
        _ampelAn = [];
    }

    /// <summary>Werte der Grafikstufe (Uebergabe der App, sonst die Voreinstellung des Godot-Teils).</summary>
    private Grafikwerte VerkehrWerte() =>
        VerkehrAnsicht.Werte(_uebergabe?.Stufe ?? (_g.Stufe is >= 0 and < 3 ? Grafik.StufenNamen[_g.Stufe] : null));

    /// <summary>Ansicht einsetzen: Verkehr des Takts tauschen (anderer Satz), Gruppen aus dem Vorrat oder neu, alle anderen verstecken.</summary>
    private void VerkehrEinsetzen(BewegtTakt takt, VerkehrAnsicht ansicht)
    {
        if (!ReferenceEquals(takt.Verkehr, ansicht.Verkehr))
        {
            VerkehrAnsicht.SchrankenUebernehmen(takt.Verkehr, ansicht.Verkehr);
            takt.VerkehrSetzen(ansicht.Verkehr);
        }
        foreach (var alt in _verkehrVorrat.Values)
        {
            alt?.Zeigen(0);
        }
        var gruppen = new BewegtGruppe?[ansicht.Eintraege.Count];
        var neu = false;
        for (var k = 0; k < gruppen.Length; k++)
        {
            var e = ansicht.Eintraege[k];
            var schluessel = e.Name + "#" + e.Lagen.Length;
            if (!_verkehrVorrat.TryGetValue(schluessel, out var g))
            {
                g = e.Netz.Indizes.Count == 0 ? null : BewegtGruppeAnlegen(e.Name, e.Netz, e.Lagen.Length);
                _verkehrVorrat[schluessel] = g;
                neu |= g is not null;
            }
            gruppen[k] = g;
        }
        _verkehrGruppen = gruppen;
        _verkehrAnsicht = ansicht;
        if (neu)
        {
            // neue Materialien bekommen das Licht der Stadt (Hell, Ton, Nacht, Dunst); sonst blieben sie bis zum naechsten
            // Lichtwechsel schwarz (Fund P3-V-02 Bild 1 Tag)
            LichtSetzen();
        }
    }

    private void VerkehrZeigen(int anzahl)
    {
        foreach (var g in _verkehrGruppen)
        {
            g?.Zeigen(anzahl);
        }
    }

    /// <summary>Netze der Ampellichter (Art 4, "ampel:g") und ihre Gruppe.</summary>
    private void AmpelKnotenSuchen()
    {
        var liste = new List<(int, int)>();
        if (_d is not null)
        {
            for (var i = 0; i < _d.Netze.Count && i < _netzKnoten.Length; i++)
            {
                var gruppe = VerkehrAnsicht.AmpelGruppe(_d.Netze[i].Name, _d.Netze[i].Art);
                if (gruppe >= 0 && _netzKnoten[i] is not null)
                {
                    liste.Add((i, gruppe));
                }
            }
        }
        _ampelKnoten = [.. liste];
        _ampelAn = new bool[_ampelKnoten.Length];
        Array.Fill(_ampelAn, true);
    }

    /// <summary>Je Bild: nur die Gruppen leuchten, die zur Fahrzeit des Verkehrs an sind (wie AmpelLichterZeichnen der App).</summary>
    private void AmpelnZeichnen(Verkehr verkehr)
    {
        for (var k = 0; k < _ampelKnoten.Length; k++)
        {
            var (knoten, gruppe) = _ampelKnoten[k];
            var an = _g.Teil == 0 && VerkehrAnsicht.AmpelAn(gruppe, verkehr);
            if (an != _ampelAn[k] && _netzKnoten[knoten] is { } n)
            {
                n.Visible = an;
                _ampelAn[k] = an;
            }
        }
    }
}
