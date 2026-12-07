using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Pruefung.Wiso2026;
using Lernplattform.Core.Texte;
using Lernplattform.Design;
using Lernplattform.Programm;

namespace Lernplattform.Views;

/// <summary>
/// Pruefung 2026, K4 (Weisung L-18, Entwurf L-07 woertlich): Ergebnis „Ganze AP2 am Stück“ nach dem letzten Teil, oben in der
/// Uebersicht nach der Pruefung. Je Teil Punkte und Note (nur aus <see cref="Core.Lernen.Trainer.Note"/>), Satzname mit den
/// Themen des echten Satzes (L-15), „ansehen“ zeigt das Ergebnis des Teils noch einmal.
/// </summary>
public sealed partial class EchtFormatTeil
{
    /// <summary>Zuletzt abgeschlossenes „am Stück“ (bis zum naechsten Start); null = keins.</summary>
    private JsonObject? _amStueckFertig;
    private DateTimeOffset _amStueckEnde;

    /// <summary>K4: Bereich bewertet und gebucht: Ergebnis im Stand merken (fuer die Karte und „ansehen“).</summary>
    private void AmStueckBereichMerken(JsonObject stand, string art, EchtErgebnis ergebnis)
    {
        if (EchtArten.Bereich(art) is not { } bereich)
        {
            return;
        }
        var aufgaben = new JsonArray([.. ergebnis.Aufgaben.Select(a => (JsonNode?)new JsonArray(a.Titel, a.Erreicht, a.Hoechst))]);
        EchtAmStueck.ErgebnisMerken(stand, bereich.Rolle, ergebnis.Punkte, ergebnis.Note, ergebnis.Dauer,
            Json.Text(ergebnis.Daten["satz"]) ?? "", new JsonObject { ["art"] = art, ["aufgaben"] = aufgaben });
        _amStueck.Speichern(stand);
    }

    /// <summary>K4: WiSo gebucht: Ergebnis im Stand merken.</summary>
    private void AmStueckWisoMerken(WisoSatz satz, JsonObject wisoStand, DateTimeOffset jetzt)
    {
        if (_amStueck.Laden() is not { } stand)
        {
            return;
        }
        var (punkte, note, dauer, daten) = Wiso2026Ablauf.Ergebnis(satz, wisoStand, jetzt);
        var d = (JsonObject)JsonNode.Parse(daten)!;
        EchtAmStueck.ErgebnisMerken(stand, EchtAmStueck.Wiso, punkte, note, dauer, satz.Kennung,
            new JsonObject { ["art"] = WisoLader.Art, ["richtig"] = d["richtig"]?.DeepClone(), ["aufgaben"] = d["aufgaben"]?.DeepClone(),
                [Wiso2026Ablauf.BogenSchluessel] = d[Wiso2026Ablauf.BogenSchluessel]?.DeepClone() });
        _amStueck.Speichern(stand);
    }

    /// <summary>K4: alle Teile fertig: Stand fuer die Karte behalten, gespeicherten Stand entfernen.</summary>
    private void AmStueckAbschliessen(JsonObject stand)
    {
        _amStueckFertig = stand;
        _amStueckEnde = DateTimeOffset.Now;
        _amStueck.Loeschen();
    }

    /// <summary>Karte „Ganze AP2 am Stück · Ergebnis“ oder null.</summary>
    internal Border? AmStueckErgebnisKarte()
    {
        if (_amStueckFertig is not { } stand)
        {
            return null;
        }
        var fachrichtung = Fachrichtung.Nach(Json.Text(stand["fachrichtung"]) ?? Zustand.Sicht);
        var s = new StackPanel { Spacing = 6 };
        var datum = _amStueckEnde.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        s.Children.Add(new LernText(Beschriftungen.Einsetzen(EchtTexte.AmStueckAbgeschlossen, datum,
            EchtAmStueck.DauerText(EchtAmStueck.ErgebnisDauer(stand))), "Mittel", FontWeight.Bold, "Pinsel.text"));
        var knoepfe = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        for (var i = 0; i < EchtAmStueck.Teile.Count; i++)
        {
            var teil = EchtAmStueck.Teile[i];
            if (EchtAmStueck.ErgebnisVon(stand, teil) is not { } e)
            {
                continue;       // WiSo entfallen (kein Satz): keine Zeile
            }
            var punkte = Json.Zahl(e["punkte"]) ?? 0;
            string name, angabe, kurz;
            if (teil == EchtAmStueck.Wiso)
            {
                name = EchtTexte.AmStueckWisoName;
                angabe = Beschriftungen.Einsetzen(EchtTexte.AmStueckRichtig, (int)(Json.Zahl(e["richtig"]) ?? 0), (int)(Json.Zahl(e["aufgaben"]) ?? 0));
                kurz = EchtTexte.AmStueckWisoKurz;
            }
            else
            {
                name = Beschriftungen.Einsetzen(EchtTexte.AmStueckBereich, i + 1, fachrichtung.Bereich(teil).Name.Replace("AP2 · ", "", StringComparison.Ordinal));
                angabe = SatzAngabe(fachrichtung, teil, Json.Text(e["satz"]));
                kurz = Beschriftungen.Einsetzen(EchtTexte.AmStueckBereichKurz, i + 1);
            }
            var z = new StackPanel { Spacing = 1 };
            z.Children.Add(new LernText(name, "Normal", FontWeight.Bold, "Pinsel.text"));
            z.Children.Add(new LernText(angabe, "Klein", FontWeight.Normal, "Pinsel.muted"));
            var r = new StackPanel { Spacing = 1, HorizontalAlignment = HorizontalAlignment.Right };
            r.Children.Add(Schrift.Text(Beschriftungen.Einsetzen(EchtTexte.AmStueckPunkte, Core.Mathe.PythonRunden.PunkteText(punkte)), "Normal",
                FontWeight.Bold, LernTeile.Pinsel(Gesamtstand.Notenfarbe(punkte))));
            r.Children.Add(Schrift.Text(Beschriftungen.Einsetzen(EchtTexte.AmStueckNote, Core.Lernen.Trainer.Note(punkte)), "Klein",
                FontWeight.Normal, "Pinsel.text_soft"));
            s.Children.Add(new Border
            {
                Padding = new Thickness(14, 10),
                CornerRadius = new CornerRadius(12),
                Child = new NebenOderUnter(260, 10) { Children = { z, r } },
            }.Farbe(Border.BackgroundProperty, "Pinsel.card_alt"));
            var ansehen = LernTeile.Knopf(Beschriftungen.Einsetzen(EchtTexte.AmStueckAnsehen, kurz), knoepfe.Children.Count == 0);
            var teilName = teil;
            ansehen.Click += (_, _) => AmStueckAnsehen(teilName);
            knoepfe.Children.Add(ansehen);
        }
        s.Children.Add(new LernText(EchtTexte.AmStueckErgebnisHinweis, "Klein", FontWeight.Normal, "Pinsel.text_soft"));
        s.Children.Add(knoepfe);
        return Schrift.KopfKarte(EchtTexte.AmStueckErgebnisTitel, null, s, "Pinsel.pink");
    }

    /// <summary>„Satz 2 · Thema, Thema …“ wie in der Satzliste (Nummer = Stelle in der Liste, Themen = Titel der Aufgaben, L-15).</summary>
    private string SatzAngabe(Fachrichtung fachrichtung, string rolle, string? kennung)
    {
        var saetze = (_probeBestand ?? Zustand.EchtBestand).Fuer(rolle, fachrichtung.Id);
        for (var i = 0; i < saetze.Count; i++)
        {
            if (saetze[i].Kennung == kennung)
            {
                return Pruefungsteile.SatzName(i + 1, saetze[i].Aufgaben.Select(a => a.Titel));
            }
        }
        return kennung ?? "";
    }

    /// <summary>„… ansehen“: Ergebnis des Teils wie direkt nach der Pruefung; „Zurück“ fuehrt zur Uebersicht mit der Karte.</summary>
    private void AmStueckAnsehen(string teil)
    {
        if (_amStueckFertig is not { } stand || EchtAmStueck.ErgebnisVon(stand, teil) is not { } e)
        {
            return;
        }
        var punkte = (int)(Json.Zahl(e["punkte"]) ?? 0);
        var note = Json.Text(e["note"]) ?? Core.Lernen.Trainer.Note(punkte);
        if (teil == EchtAmStueck.Wiso)
        {
            if (Zustand.WisoSaetze.FirstOrDefault(s => s.Kennung == Json.Text(e["satz"])) is not { } satz)
            {
                return;
            }
            _leeren();
            Aktiv = true;
            var ansicht = new Wiso2026Teil(_koerper, satz, WisoBogen.Aus(satz, e[Wiso2026Ablauf.BogenSchluessel] as JsonObject), Zustand.Sicht)
            {
                Bewertet = true,
            };
            ansicht.Zeigen(Wiso2026Teil.ReiterBogen, 1);
            var zurueck = LernTeile.Knopf(PruefungTexte.ZurAuswahl);
            zurueck.HorizontalAlignment = HorizontalAlignment.Left;
            zurueck.Click += (_, _) => _zurAuswahl();
            _koerper.Children.Add(zurueck);
            return;
        }
        var aufgaben = (e["aufgaben"] as JsonArray ?? []).OfType<JsonArray>()
            .Select(a => (Json.Text(a[0]) ?? "", (int)(Json.Zahl(a[1]) ?? 0), (int)(Json.Zahl(a[2]) ?? 0))).ToList();
        ErgebnisZeigen(Json.Text(e["art"])!, new EchtErgebnis(punkte, note, (long)(Json.Zahl(e["dauer"]) ?? 0), aufgaben, new JsonObject()));
    }

    /// <summary>
    /// Meldungen der Ladepruefung der Saetze dieser Fachrichtung (nie still leer, P12-261): je Bereich eine rote Zeile; keine
    /// Meldung = keine Karte.
    /// </summary>
    internal IEnumerable<Control> FehlerKarten(Fachrichtung fachrichtung)
    {
        var bestand = _probeBestand ?? Zustand.EchtBestand;
        var inhalt = new StackPanel { Spacing = 4 };
        foreach (var rolle in new[] { EchtSaetze.Ap1, EchtSaetze.B1, EchtSaetze.B2 })
        {
            foreach (var fehler in bestand.FehlerFuer(rolle, fachrichtung.Id))
            {
                inhalt.Children.Add(new LernText(Beschriftungen.Einsetzen(EchtTexte.FehlerHinweis, fehler.Kennung + ": " + fehler.Meldung),
                    "Klein", FontWeight.Normal, "Pinsel.red"));
            }
        }
        if (inhalt.Children.Count > 0)
        {
            yield return Schrift.KopfKarte(EchtTexte.KarteTitel, EchtTexte.KarteUntertitel, inhalt);
        }
    }
}
