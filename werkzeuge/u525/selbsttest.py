"""U525 (P12-766 R-A9 "Gegenprobe je Regel"): Selbsttest der Skript-Regeln in regeln.py.

Eine saubere Probeaufgabe muss in allen Regeln 0 Funde haben; je Regel baut eine Aenderung genau den Fehler ein, den die
Regel finden soll, und die Regel muss ihn finden. Aufruf: python3 -I werkzeuge/u525/u525.py selbsttest (Rueckgabe 0 = alle gut).
"""
import copy

import regeln


def probe():
    return {
        "kennung": "dv_b1_u700", "herkunft": 700, "thema": "Probe", "firma": "Kesselbach Messtechnik GmbH",
        "ausgangssituation": ["Die Firma misst Pegel an zwei Sensoren."],
        "anlagen": [{"nr": "1", "art": "datenbank", "titel": "Messwerte", "tabellen": [
            {"name": "sensor", "spalten": [{"name": "id", "typ": "INTEGER", "pk": True}, {"name": "pegel", "typ": "REAL"}],
             "zeilen": [[1, 4.0], [2, 5.0], [3, 7.5]]},
            {"name": "wartung", "spalten": [{"name": "id", "typ": "INTEGER", "pk": True}, {"name": "kosten", "typ": "REAL", "geld": True}],
             "zeilen": [[1, 3.8]]}]}],
        "aufgabe": {"titel": "Probe", "punkte": 20, "einleitung": "", "teile": [
            {"nr": "a", "punkte": 4, "text": "Berechnen Sie die mittlere Leistung in Watt. Runden Sie auf zwei Nachkommastellen.",
             "antwort": {"form": "rechnen", "einheit": "W", "ergebnis": 12.35, "toleranz": 0.005, "punkte_ergebnis": 2},
             "hinweise": [{"text": "Rechenweg mit Summe und Division", "punkte": 2}], "loesung": ["(10 + 14,7) / 2 = 12,35 W"]},
            {"nr": "b", "punkte": 4, "angaben": 2, "text": "Nennen Sie zwei Maßnahmen gegen Störungen.", "antwort": {"form": "angaben"},
             "loesung": ["Schirmung", "Filter", "Zulässig sind die Angaben der Musterlösung oder gleichwertige."]},
            {"nr": "c", "punkte": 4, "text": "Ergänzen Sie die Tabelle.",
             "antwort": {"form": "tabelle", "spalten": ["Sensor", "Status"],
                         "zeilen": [["S1", {"loesung": ["defekt"], "punkte": 2}], ["S2", {"loesung": ["in Ordnung"], "punkte": 2}]]}},
            {"nr": "d", "punkte": 4, "text": "Erstellen Sie eine Abfrage aller Sensoren mit Pegel ab 5.",
             "antwort": {"form": "sql", "datenbank": "1", "muster": "SELECT id FROM sensor WHERE pegel >= 5",
                         "gegenproben": ["SELECT id FROM sensor WHERE pegel > 5"], "punkte": 4}},
            {"nr": "e", "punkte": 4, "text": "Begründen Sie, warum der Sensor S1 getauscht wird.", "antwort": {"form": "zeilen", "zeilen": 4},
             "hinweise": [{"text": "Begründung mit dem Messwert", "punkte": 2}, {"text": "Bezug auf die Grenze aus der Anlage", "punkte": 2}]},
        ]},
    }


def teil(u, nr):
    return next(t for t in u["aufgabe"]["teile"] if t["nr"] == nr)


def rechnen(nr, ergebnis, text, loesung="Mittelwert der Messreihe"):
    return {"nr": nr, "punkte": 4, "text": text, "loesung": [loesung],
            "antwort": {"form": "rechnen", "einheit": "W", "ergebnis": ergebnis, "toleranz": 0.005, "punkte_ergebnis": 2},
            "hinweise": [{"text": "Rechenweg vollständig", "punkte": 2}]}


def _set(pfad, wert):
    def f(u):
        ziel = u
        for schritt in pfad[:-1]:
            ziel = next(t for t in ziel["teile"] if t["nr"] == schritt) if len(schritt) == 1 else ziel[schritt]
        ziel[pfad[-1]] = wert
    return f


def _mehrere(*schritte):
    def f(u):
        for s in schritte:
            s(u)
    return f


def _zwei_zellen(lo, text=None):
    def f(u):
        c = teil(u, "c")
        c["antwort"]["zeilen"][0][1]["loesung"] = lo
        if text:
            c["text"] = text
    return f


def _themendoppel(liste):
    u = liste[0]
    u["aufgabe"]["teile"] += [rechnen("f", 47.5, "Berechnen Sie die Spitze in Watt. Runden Sie auf zwei Nachkommastellen."),
                              rechnen("g", 88.25, "Berechnen Sie die Last in Watt. Runden Sie auf zwei Nachkommastellen.")]
    u["aufgabe"]["punkte"] = 28
    zweite = copy.deepcopy(u)
    zweite["kennung"], zweite["herkunft"], zweite["firma"] = "dv_b1_u701", 701, "Auental Pumpen KG"
    liste.append(zweite)


def _mechanikdoppel(liste, zweite_gruppe=True):
    """UP-50 2/6: zwei Aufgaben mit gleicher Mechanik in ANDEREN Woertern (Kontrollsatz ~ Abstimmsumme, Ladevorgang ~ Ladeprotokoll)."""
    u = liste[0]
    zweite = copy.deepcopy(u)
    zweite["kennung"], zweite["herkunft"], zweite["firma"] = "dv_b1_u701", 701, "Auental Pumpen KG"
    u["aufgabe"]["teile"][1]["text"] = "Nennen Sie zwei Angaben im Kontrollsatz, mit denen der Ladevorgang geprüft wird."
    zweite["aufgabe"]["teile"][1]["text"] = ("Nennen Sie zwei Angaben, die neben der Abstimmsumme im Ladeprotokoll stehen."
                                             if zweite_gruppe else "Nennen Sie zwei Angaben, die neben der Abstimmsumme stehen.")
    for x in (u, zweite):
        x["aufgabe"]["teile"][0]["text"] = "Berechnen Sie den Mittelwert in Watt. Runden Sie auf zwei Nachkommastellen."
    zweite["aufgabe"]["teile"][0]["antwort"]["ergebnis"] = 13.5
    liste.append(zweite)


# Regel -> Aenderung an der Probe (Funktion auf die Aufgabe; Themendoppel auf die Liste)
GEGENPROBEN = {
    "R-A1/P12-769 A1/UP-01 A1 Toleranz": _set(["aufgabe", "a", "antwort", "toleranz"], 0.01),
    "P12-782 A1 Toleranz 0 bei Kommazahl": _set(["aufgabe", "a", "antwort", "toleranz"], 0),
    "R-A8 Punkte je TA": _mehrere(_set(["aufgabe", "e", "punkte"], 12), lambda u: teil(u, "e")["hinweise"][0].update(punkte=10),
                                  _set(["aufgabe", "punkte"], 28)),
    "R-A10/P12-771 A2 Rundungsvorgabe": _set(["aufgabe", "a", "text"], "Berechnen Sie die mittlere Leistung in Watt."),
    "P12-779 A5/UP-02 A1 gespeicherte Stellen": _set(["aufgabe", "a", "antwort", "_stellen"], {"ergebnis": 1}),
    "R-A10 Haekchen wiederholt Ergebnis": lambda u: teil(u, "a")["hinweise"][0].update(text="Ergebnis 12,35 W"),
    "R-A10 Inhalt doppelt": _mehrere(lambda u: u["aufgabe"]["teile"].append(
        rechnen("f", 12.35, "Berechnen Sie den Pegel in Watt. Runden Sie auf zwei Nachkommastellen.")), _set(["aufgabe", "punkte"], 24)),
    "R-A5 ein Operator": _set(["aufgabe", "b", "text"], "Nennen Sie zwei Maßnahmen. Erläutern Sie diese."),
    "R-A6 Zahlwort": _set(["aufgabe", "b", "text"], "Nennen Sie Maßnahmen gegen Störungen."),
    "P12-770 A5/P12-767 Komma+Punkt": _zwei_zellen(["1,5"]),
    "P12-770 A6/P12-779 A3 Punkte im Haekchen": lambda u: teil(u, "e")["hinweise"][0].update(text="Begründung mit dem Messwert (2 P.)"),
    "P12-770 A8/P12-773 A2/P12-775 A6 Orte": _set(["firma"], "Hotel Berlin GmbH"),
    "P12-771 A3 Ergebnis in Lage": _set(["ausgangssituation"], ["Der Mittelwert beträgt 12,35 W."]),
    "P12-771 A4 je richtige gleichwertig": _mehrere(
        lambda u: teil(u, "e").update(hinweise=[{"text": "richtige Begründung, z. B. Messwert", "punkte": 3},
                                                {"text": "richtige Begründung, z. B. Grenze", "punkte": 1}],
                                      loesung=["Zulässig sind die Angaben der Musterlösung oder gleichwertige."])),
    "P12-772 A1 doppelte Einheit": lambda u: teil(u, "c")["antwort"]["spalten"].__setitem__(1, "Betrag in € in €"),
    "P12-772 A2 Ersatzwert": _set(["aufgabe", "a", "antwort", "ersatz_ergebnis"], 12.35),
    "P12-773 A3/P12-778 A2c Einheit im Fragetext": _set(["aufgabe", "a", "antwort", "einheit"], "kWh"),
    "P12-773 A4 Tausender nicht als Dezimal": _zwei_zellen(["1.050", "1050", "1.05"]),
    "P12-775 A1 Vorgabewert": lambda u: (u["aufgabe"]["teile"].append(dict(rechnen(
        "f", 30.0, "Berechnen Sie die Energie in Wh. Falls Sie a nicht gelöst haben, rechnen Sie mit 12,35 W."),
        antwort={"form": "rechnen", "einheit": "Wh", "ergebnis": 30.0, "ersatz_ergebnis": 31.0, "toleranz": 0, "punkte_ergebnis": 2})),
        u["aufgabe"].update(punkte=24)),
    "P12-775 A3 Haekchen-Kern": lambda u: teil(u, "e")["hinweise"][0].update(text="z. B. Messwert"),
    "P12-775 A5/P12-781 A4 Themendoppel": None,
    "UP-50 2/6 gleiche Mechanik": _mechanikdoppel,
    "P12-778 A2a verraten": _set(["aufgabe", "b", "text"], "Nennen Sie zwei Maßnahmen, damit die 12,35 W sinken."),
    "P12-778 A2b erste/zweite": lambda u: teil(u, "e")["hinweise"][0].update(text="erste Begründung, z. B. Messwert"),
    "P12-778 A2d Trennschaerfe": lambda u: teil(u, "c")["antwort"].update(zeilen=[
        ["S1", {"loesung": ["defekt"], "punkte": 2}], ["S2", {"loesung": ["defekt"], "punkte": 1}], ["S3", {"loesung": ["defekt"], "punkte": 1}]]),
    "P12-778 A4 gleichwertig": _set(["aufgabe", "b", "loesung"], ["Schirmung", "Filter"]),
    "P12-779 A1 Einheit im Dativ": _set(["aufgabe", "a", "text"],
                                       "Berechnen Sie die Leistung in Watt je Dauer in Tage. Runden Sie auf zwei Nachkommastellen."),
    "P12-779 A2 SQL-Fallen": _set(["aufgabe", "d", "antwort", "gegenproben"], []),
    "P12-779 A4 Stellen in Zellen": _zwei_zellen(["1,5", "1.5"], "Ergänzen Sie die Tabelle mit zwei Nachkommastellen."),
    "P12-781 A1/P12-782 A4 Ersatzwert Folgeteil": _set(["aufgabe", "a", "text"],
                                                         "Berechnen Sie mit ungerundeten Werten die Leistung in Watt. Runden Sie auf zwei Nachkommastellen."),
    "P12-781 A2 Doppelbewertung": lambda u: teil(u, "e")["hinweise"][0].update(text="Begründung mit dem Wert 12,35"),
    "P12-781 A3 vorausgefuellte Zeilen": lambda u: teil(u, "c")["antwort"]["zeilen"].append(["S3", "in Ordnung"]),
    "P12-782 A3 zwei Antworten je Haekchen": lambda u: teil(u, "e")["hinweise"][0].update(text="Messwert; Grenze"),
    "P12-782 A3/R-A7 feste Massnahme": lambda u: teil(u, "b").update(
        antwort={"form": "zeilen", "zeilen": 4}, angaben=1,
        hinweise=[{"text": "Schirmung", "punkte": 2}, {"text": "Filter", "punkte": 2}]),
    "P12-783 Frage 1 Geldspalten": lambda u: u["anlagen"][0]["tabellen"][1]["spalten"][1].pop("geld"),
    "UP-17/UP-28 Geld und Zahlen": _set(["ausgangssituation"], ["Die Wartung kostet 1250,50 €."]),
    "UP-22 Teilfolge": lambda u: teil(u, "d").update(nr="da"),
    "Lader-Form": lambda u: teil(u, "a")["hinweise"][0].update(punkte=1),
}


def _folgeteil(loesung, ergebnis=15.35, vorteil=None):
    """Haengt (wahlweise nach einem Vorteil f) einen Rechenteil an, dessen Musterloesung ein Vorergebnis nutzt."""
    def f(u):
        if vorteil:
            u["aufgabe"]["teile"].append(vorteil)
        nr = "g" if vorteil else "f"
        u["aufgabe"]["teile"].append(rechnen(nr, ergebnis, "Berechnen Sie die Summe in Watt. Runden Sie auf zwei Nachkommastellen.", loesung))
        u["aufgabe"]["punkte"] = 28 if vorteil else 24
    return f


def _luecke(wert):
    return {"nr": "f", "punkte": 2, "text": "Ergänzen Sie die Zahl der Sensoren.",
            "antwort": {"form": "luecke", "felder": [{"name": "Sensoren", "art": "zahl", "loesung": [wert], "punkte": 2}]},
            "loesung": ["laut Anlage"]}


def _tabelle(wert):
    return {"nr": "f", "punkte": 2, "text": "Ergänzen Sie die Tabelle.",
            "antwort": {"form": "tabelle", "spalten": ["Sensor", "Ausfälle"], "zeilen": [["S9", {"loesung": [wert], "punkte": 2}]]},
            "loesung": ["laut Anlage"]}


def _erklaerdoppel(liste):
    zweite = copy.deepcopy(liste[0])
    zweite["kennung"], zweite["herkunft"], zweite["firma"] = "dv_b1_u701", 701, "Auental Pumpen KG"
    teil(zweite, "a")["antwort"]["ergebnis"] = 47.5
    liste.append(zweite)


# UP-08: weitere Gegenproben je Fund aus der Pruefung (Regel, Name, Aenderung; None = Liste mit zweiter Aufgabe)
ZUSATZ = [
    ("P12-781 A2 Doppelbewertung", "UP-08 1 Summand ohne + dahinter, Einheit dazwischen",
     _folgeteil(["3 W + 12,35 W = 15,35 W"])),
    ("P12-781 A2 Doppelbewertung", "UP-08 1 Differenz, ein Summand", _folgeteil(["20 W − 12,35 W = 7,65 W"], 7.65)),
    ("P12-781 A2 Doppelbewertung", "UP-08 1 Einheit zwischen Zahl und +", _folgeteil(["12,35 W + 3 W = 15,35 W"])),
    ("P12-781 A2 Doppelbewertung", "UP-45 2 Rechnung in Worten ('dazu ... :')",
     _folgeteil(["12,35 W Grundlast bei 230 V, dazu 3 W Reserve: 15,35 W"], 15.35)),
    ("P12-781 A2 Doppelbewertung", "UP-45 2 Rechnung in Worten, mehrere Zeilen",
     _folgeteil(["Grundlast aus a)", "zuzüglich 12,35 W fuer den zweiten Sensor ergibt 24,70 W"], 24.7)),
    ("P12-781 A1/P12-782 A4 Ersatzwert Folgeteil", "UP-08 2 Zaehlergebnis aus Luecke", _folgeteil(["48 / 2 = 24"], 24.0, _luecke("48"))),
    ("P12-781 A1/P12-782 A4 Ersatzwert Folgeteil", "UP-08 2 Ergebnis 2 aus Tabelle", _mehrere(
        _folgeteil(["2 · 7 = 14"], 14.0, _tabelle("2")),  # Sensor-Nummern 11-13, damit die 2 nicht schon in der Anlage steht
        lambda u: u["anlagen"][0]["tabellen"][0].update(zeilen=[[11, 4.0], [12, 5.0], [13, 7.5]]))),
    ("P12-773 A3/P12-778 A2c Einheit im Fragetext", "UP-08 3 Einheit nur in Klammer", _mehrere(
        _set(["aufgabe", "a", "antwort", "einheit"], "dBm"),
        _set(["aufgabe", "a", "text"], "Berechnen Sie den mittleren Pegel (Angabe in dBm). Runden Sie auf zwei Nachkommastellen."))),
    ("P12-775 A5/P12-781 A4 Themendoppel", "UP-08 4 Themendoppel ohne gleiche Rechenergebnisse", None),
    ("P12-779 A5/UP-02 A1 gespeicherte Stellen", "UP-08 5 ganze Zahl mit Stellen ohne Vorgabe", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie die Zahl der Tage in Tagen."), _set(["aufgabe", "a", "antwort", "ergebnis"], 2.0),
        _set(["aufgabe", "a", "antwort", "einheit"], "Tage"), _set(["aufgabe", "a", "antwort", "toleranz"], 0),
        _set(["aufgabe", "a", "antwort", "_stellen"], {"ergebnis": 2}))),
    ("UP-17/UP-28 Geld und Zahlen", "UP-17 Leerzeichen als Tausendertrenner", _set(["ausgangssituation"], ["Budget 1 893,00 €."])),
    ("UP-17/UP-28 Geld und Zahlen", "UP-17 Euro statt €", _set(["ausgangssituation"], ["Die Wartung kostet 380,00 Euro."])),
    ("P12-772 A1 doppelte Einheit", "UP-18 A1 zwei Einheiten im Feldnamen", lambda u: (u["aufgabe"]["teile"].append(
        dict(_luecke("300000,00"), text="Ergänzen Sie die kritische Menge.")), u["aufgabe"]["teile"][-1]["antwort"]["felder"][0].update(
        name="kritische Menge in Audiominuten je Jahr in €"), u["aufgabe"].update(punkte=22))),
    ("P12-772 A1 doppelte Einheit", "UP-18 A1 € bei Prozent", lambda u: (u["aufgabe"]["teile"].append(
        dict(_luecke("4,49"), text="Ergänzen Sie den Gewinn.")), u["aufgabe"]["teile"][-1]["antwort"]["felder"][0].update(
        name="Gewinn in Prozent der Selbstkosten in €"), u["aufgabe"].update(punkte=22))),
    ("P12-772 A1 doppelte Einheit", "UP-61 Fallbezeichnung bleibt, % in € trotzdem rot", lambda u: (u["aufgabe"]["teile"].append(
        dict(_luecke("4,49"), text="Ergänzen Sie den Gewinn.")), u["aufgabe"]["teile"][-1]["antwort"]["felder"][0].update(
        name="Gewinn bei −20 % in Prozent in €"), u["aufgabe"].update(punkte=22))),
    ("P12-772 A1 doppelte Einheit", "UP-63 1 Stunden in € bleibt rot", lambda u: (u["aufgabe"]["teile"].append(
        dict(_luecke("4,49"), text="Ergänzen Sie den Wert.")), u["aufgabe"]["teile"][-1]["antwort"]["felder"][0].update(
        name="Stunden in €"), u["aufgabe"].update(punkte=22))),
    ("P12-772 A1 doppelte Einheit", "UP-63 1 Anzahl in € bleibt rot (ohne bei-Betrag)", lambda u: (u["aufgabe"]["teile"].append(
        dict(_luecke("4,49"), text="Ergänzen Sie den Wert.")), u["aufgabe"]["teile"][-1]["antwort"]["felder"][0].update(
        name="Anzahl in €"), u["aufgabe"].update(punkte=22))),
    ("P12-781 A1/P12-782 A4 Ersatzwert Folgeteil", "UP-18 A2 Kette Luecke 6000 -> 6.000,00 €", _folgeteil(["6.000,00 € / 2 = 3.000,00 €"], 3000.0, _luecke("6000,00"))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UP-18 A3 auf ganze gerundet braucht 0,5", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie die Dauer in Watt, auf ganze Watt gerundet."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12),
        _set(["aufgabe", "a", "loesung"], ["12 W"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0.005))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UP-34 3/UP-37 5/UQ-02 auf ganze aufgerundet braucht 0", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie die Zahl der Server, auf ganze Server aufgerundet."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12),
        _set(["aufgabe", "a", "loesung"], ["12 Server"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0.5))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UP-58 'Runden Sie auf ganze Pakete ab.' braucht 0", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie die Zahl der Pakete. Runden Sie auf ganze Pakete ab."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12),
        _set(["aufgabe", "a", "loesung"], ["12 Pakete"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0.5))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UP-58 auf ganze abgerundet braucht 0", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie die Zahl der Pakete, auf ganze Pakete abgerundet."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12),
        _set(["aufgabe", "a", "loesung"], ["12 Pakete"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0.5))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UP-59 1 auf eine ganze Zahl gerundet braucht 0,5", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie den Faktor, auf eine ganze Zahl gerundet."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12),
        _set(["aufgabe", "a", "loesung"], ["12"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0.005))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UP-59 1 auf eine ganze Zahl aufgerundet braucht 0", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie die Zahl der Server, auf eine ganze Zahl aufgerundet."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12),
        _set(["aufgabe", "a", "loesung"], ["12 Server"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0.5))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UP-59 2 nicht auf ganze runden braucht die verlangte Stelle", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie die Zahl der Auftraege pro Monat (eine Nachkommastelle, nicht auf ganze Auftraege runden)."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12.5),
        _set(["aufgabe", "a", "loesung"], ["12,5 Auftraege"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0.5))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "ganze nur im Zwischenschritt, Ergebnis zwei Nachkommastellen braucht 0,005", _mehrere(
        _set(["aufgabe", "a", "text"], "Die Leitung rundet die PT auf eine ganze Zahl auf. Berechnen Sie den Preis in €. Runden Sie auf zwei Nachkommastellen."), _set(["aufgabe", "a", "antwort", "ergebnis"], 114920.0),
        _set(["aufgabe", "a", "loesung"], ["169 · 680,00 € = 114.920,00 €"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0))),
    ("UP-17/UP-28 Geld und Zahlen", "UP-21 3 Mio. €", _set(["ausgangssituation"], ["Das Budget beträgt 1,2 Mio. €."])),
    ("UP-17/UP-28 Geld und Zahlen", "UP-21 3 Leerzeichen-Tausender im Rechenweg", _set(["aufgabe", "a", "loesung"], ["52 800 + 3 000 = 55 800"])),
    ("UP-17/UP-28 Geld und Zahlen", "UP-28 1 Betrag ohne zwei Stellen im Rechenweg", _set(["aufgabe", "a", "loesung"], ["45 € + 3 € = 48 €"])),
    ("UP-17/UP-28 Geld und Zahlen", "UP-28 2 Zaehlzahl ohne Tausenderpunkt", _set(["ausgangssituation"], ["Es laufen 1500 Stück je Tag."])),
    ("UP-17/UP-28 Geld und Zahlen", "UP-28 3 Geldfeld ohne Form ohne Trenner", lambda u: (u["aufgabe"]["teile"].append(dict(
        _luecke("1.250,50"), text="Ergänzen Sie die Kosten.")), u["aufgabe"]["teile"][-1]["antwort"]["felder"][0].update(
        name="Kosten in €", loesung=["1.250,50", "1.250,50 €"]), u["aufgabe"].update(punkte=22))),
    ("UP-17/UP-28 Geld und Zahlen", "UP-28 5 Tabelle in € im Titel", lambda u: u["anlagen"].append(
        {"nr": "2", "art": "tabelle", "titel": "Kosten in €", "spalten": ["Posten", "Betrag"], "zeilen": [["Wartung", "380"]]})),
    ("P12-779 A4 Stellen in Zellen", "UP-08 5 Zelle 2,00 ohne Vorgabe", _zwei_zellen(["2,00", "2.00"])),
    # UP-48 Punkt 5 / UP-50 Punkt 1: Haekchen "ein richtiges ...", "eine richtige ..." wie "je richtige ..." erkennen
    ("P12-778 A4 gleichwertig", "UP-48 5 'eine richtige' ohne gleichwertig", lambda u: teil(u, "b").update(
        antwort={"form": "zeilen", "zeilen": 4}, angaben=1, loesung=["Schirmung der Leitung"],
        hinweise=[{"text": "eine richtige Maßnahme, z. B. Schirmung", "punkte": 4}])),
    ("P12-771 A4 je richtige gleichwertig", "UP-48 5 'ein richtiges' mit anderen Punkten", lambda u: teil(u, "b").update(
        antwort={"form": "zeilen", "zeilen": 4}, angaben=1, hinweise=[{"text": "ein richtiges Merkmal, z. B. Schirmung", "punkte": 1},
                                                                     {"text": "eine richtige Begründung, z. B. weniger Störungen", "punkte": 3}])),
    ("P12-779 A4 Stellen in Zellen", "UP-08 5 Lueckenfeld 2,00 Tage ohne Vorgabe", lambda u: (u["aufgabe"]["teile"].append(_luecke("2,00 Tage")),
                                                                                         u["aufgabe"].update(punkte=22))),
]


# Erlaubte Faelle (Regel darf NICHT finden): Antworten von Chat auf Fragen der Teil-Threads
NEGATIV = [
    ("P12-772 A1 doppelte Einheit", "UP-63 1 Stundensatz in € ist Geld (ae_b2 u228 c)", lambda u: (u["aufgabe"]["teile"].append(
        dict(_luecke("4,49"), text="Ergänzen Sie den Wert.")), u["aufgabe"]["teile"][-1]["antwort"]["felder"][0].update(
        name="Stundensatz in €"), u["aufgabe"].update(punkte=22))),
    ("P12-772 A1 doppelte Einheit", "UP-63 1 Fallbezeichnung bei 3,70 € (ae_b2 u236 b)", lambda u: (u["aufgabe"]["teile"].append(
        dict(_luecke("4,49"), text="Ergänzen Sie den Wert.")), u["aufgabe"]["teile"][-1]["antwort"]["felder"][0].update(
        name="Anzahl bei 3,70 €"), u["aufgabe"].update(punkte=22))),
    ("P12-772 A1 doppelte Einheit", "UP-61 Fallbezeichnung 'bei −20 %' ist keine Einheit (dpa_b1 u480 c)", lambda u: (u["aufgabe"]["teile"].append(
        dict(_luecke("4,49"), text="Ergänzen Sie den Gewinn.")), u["aufgabe"]["teile"][-1]["antwort"]["felder"][0].update(
        name="Ergebnis bei −20 % in €"), u["aufgabe"].update(punkte=22))),
    ("UP-17/UP-28 Geld und Zahlen", "UP-28 3/4 vollstaendige Formen, Euro als Wort ohne Betrag", lambda u: (u["aufgabe"]["teile"].append(dict(
        _luecke("1.250,00"), text="Ergänzen Sie die Kosten, die wenige Euro je Stunde ausmachen.")), u["aufgabe"]["teile"][-1]["antwort"]["felder"][0].update(
        name="Kosten in €", loesung=["1.250,00", "1250,00", "1250", "1.250", "1.250,00 €", "1250,00 €", "1250 €", "1.250 €", "1250 Euro"]),
        u["aufgabe"].update(punkte=22))),
    ("P12-782 A3/R-A7 feste Massnahme", "UP-18 A4 'je richtige ..., z. B.' ist erfuellt", lambda u: teil(u, "b").update(
        antwort={"form": "zeilen", "zeilen": 4}, angaben=1,
        hinweise=[{"text": "je richtige Maßnahme, z. B. Schirmung", "punkte": 2}, {"text": "je richtige Maßnahme, z. B. Filter", "punkte": 2}])),
    ("P12-782 A3/R-A7 feste Massnahme", "UP-48 5 'eine richtige ..., z. B.' ist erfuellt", lambda u: teil(u, "b").update(
        antwort={"form": "zeilen", "zeilen": 4}, angaben=1,
        hinweise=[{"text": "eine richtige Maßnahme, z. B. Schirmung", "punkte": 2}, {"text": "eine richtige Maßnahme, z. B. Filter", "punkte": 2}])),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UP-18 A3 auf ganze gerundet mit 0,5", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie die Dauer in Watt, auf ganze Watt gerundet."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12),
        _set(["aufgabe", "a", "loesung"], ["12 W"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0.5))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UP-34 3/UP-37 5/UQ-02 auf ganze aufgerundet mit 0", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie die Zahl der Server, auf ganze Server aufgerundet."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12),
        _set(["aufgabe", "a", "loesung"], ["12 Server"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UQ-02 'Runden Sie auf ganze Server auf.' mit 0", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie die Zahl der Server. Runden Sie auf ganze Server auf."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12),
        _set(["aufgabe", "a", "loesung"], ["12 Server"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UP-58 'Runden Sie auf ganze Pakete ab.' mit 0", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie die Zahl der Pakete. Runden Sie auf ganze Pakete ab."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12),
        _set(["aufgabe", "a", "loesung"], ["12 Pakete"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UP-59 1 kaufmaennisch gerundet auf eine ganze Zahl mit 0,5", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie den Rohwert, kaufmännisch gerundet auf eine ganze Zahl."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12),
        _set(["aufgabe", "a", "loesung"], ["12"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0.5))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UP-59 1 auf eine ganze Zahl aufgerundet mit 0", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie die Zahl der Server, auf eine ganze Zahl aufgerundet."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12),
        _set(["aufgabe", "a", "loesung"], ["12 Server"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "UP-59 2 nicht auf ganze runden, eine Nachkommastelle mit 0,05", _mehrere(
        _set(["aufgabe", "a", "text"], "Berechnen Sie die Zahl der Auftraege pro Monat (eine Nachkommastelle, nicht auf ganze Auftraege runden)."), _set(["aufgabe", "a", "antwort", "ergebnis"], 12.5),
        _set(["aufgabe", "a", "loesung"], ["12,5 Auftraege"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0.05))),
    ("R-A1/P12-769 A1/UP-01 A1 Toleranz", "ganze nur im Zwischenschritt, Ergebnis zwei Nachkommastellen mit 0,005", _mehrere(
        _set(["aufgabe", "a", "text"], "Die Leitung rundet die PT auf eine ganze Zahl auf. Berechnen Sie den Preis in €. Runden Sie auf zwei Nachkommastellen."), _set(["aufgabe", "a", "antwort", "ergebnis"], 114920.0),
        _set(["aufgabe", "a", "loesung"], ["169 · 680,00 € = 114.920,00 €"]), _set(["aufgabe", "a", "antwort", "toleranz"], 0.005))),
]


def lauf():
    fehler = 0
    F, _ = regeln.pruefe([probe()], "dv_b1")
    sauber = {r: f for r, f in F.items() if f}
    if sauber:
        fehler += 1
        print("FEHLER: saubere Probe hat Funde: " + "; ".join(f"{r}: {f}" for r, f in sauber.items()))
    for r in regeln.REGELN:
        if r not in GEGENPROBEN:
            fehler += 1
            print(f"FEHLER: Regel ohne Gegenprobe: {r}")
            continue
        liste = [probe()]
        if GEGENPROBEN[r] is None:
            _themendoppel(liste)
        elif GEGENPROBEN[r] is _mechanikdoppel:
            _mechanikdoppel(liste)
        else:
            GEGENPROBEN[r](liste[0])
        F, _ = regeln.pruefe(liste, "dv_b1")
        if F[r]:
            print(f"gut  {r}: {F[r][0]}")
        else:
            fehler += 1
            print(f"FEHLER: Gegenprobe ohne Fund: {r} (gefunden nur: {[x for x in F if F[x]]})")
    for r, name, aenderung in ZUSATZ:
        liste = [probe()]
        if aenderung is None:
            _erklaerdoppel(liste)
        else:
            aenderung(liste[0])
        F, _ = regeln.pruefe(liste, "dv_b1")
        if F[r]:
            print(f"gut  {name}: {F[r][0]}")
        else:
            fehler += 1
            print(f"FEHLER: Gegenprobe ohne Fund: {name} (gefunden nur: {[x for x in F if F[x]]})")
    for r, name, aenderung in NEGATIV:
        liste = [probe()]
        aenderung(liste[0])
        F, _ = regeln.pruefe(liste, "dv_b1")
        if F[r]:
            fehler += 1
            print(f"FEHLER: erlaubter Fall gefunden: {name}: {F[r][0]}")
        else:
            print(f"gut  {name}: kein Fund")
    liste = [probe()]
    _mechanikdoppel(liste, zweite_gruppe=False)
    F, _ = regeln.pruefe(liste, "dv_b1")
    if F["UP-50 2/6 gleiche Mechanik"]:
        fehler += 1
        print("FEHLER: erlaubter Fall gefunden: UP-50 2 nur eine gemeinsame Mechanik: " + F["UP-50 2/6 gleiche Mechanik"][0])
    else:
        print("gut  UP-50 2 nur eine gemeinsame Mechanik (Kontrollsumme): kein Fund")
    liste = [probe()]
    _mechanikdoppel(liste)
    liste[0]["aufgabe"]["teile"][1]["text"] = "Nennen Sie zwei Vorschläge und reihen Sie sie nach der Amortisationszeit."
    liste[1]["aufgabe"]["teile"][1]["text"] = "Nennen Sie die Maßnahmen, die im Budget nach dem Nutzen-Kosten-Verhältnis umgesetzt werden."
    F, _ = regeln.pruefe(liste, "dv_b1")
    if any("Reihung/Auswahl nach Kennzahl" in f for f in F["UP-50 2/6 gleiche Mechanik"]):
        print("gut  UP-55 1 Reihung/Auswahl nach Kennzahl (reihen ~ im Budget): " + F["UP-50 2/6 gleiche Mechanik"][0])
    else:
        fehler += 1
        print(f"FEHLER: Gegenprobe ohne Fund: UP-55 1 Reihung/Auswahl nach Kennzahl ({F['UP-50 2/6 gleiche Mechanik']})")
    # UP-57: die zwei Mechanik-Proben oben (eine Zusatzprobe UP-55 1, ein erlaubter Fall UP-50 2) zaehlen mit
    print(f"Selbsttest: {len(regeln.REGELN)} Regeln, {len(ZUSATZ) + 1} Zusatzproben, {len(NEGATIV) + 1} erlaubte Faelle, {fehler} Fehler")
    return 1 if fehler else 0
