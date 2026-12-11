"""U525 (P12-766 R-A9, P12-769 A1, P12-771 A1, P12-778 A2, P12-782 A1): gemeinsame Skript-Pruefung je A-Regel.

Wird von u525.py gerufen (Befehle "pruefen" und "regeln"), nie allein. Grundlage: die Regel-Skripte der Teil-Threads
(U4 regelpruef.py/fallen.py, U6 Ortsliste), hier fuer alle neun Teile zusammengefasst. Jede Regel hat eine Gegenprobe im
Selbsttest (u525.py selbsttest): ein Fehler, den genau diese Regel findet.

HART (Befehl "pruefen", FEHLER = rot): Toleranz (R-A1, P12-769 A1, P12-782 A1), Punkte je Teilaufgabe (R-A8), Ersatzwert
ungleich Ergebnis (P12-772 A2), Vorgabewert ungleich Ergebnis (P12-775 A1), Haekchen beginnt nicht mit "z. B." (P12-775 A3),
Punkte nicht im Haekchentext (P12-770 A6, P12-779 A3), doppelte Einheit (P12-772 A1).
TABELLE (Befehl "regeln"): alle Regeln mit Zahl; Treffer der weichen Regeln prueft der Thread von Hand und traegt den Grund
in seine eigene Ausnahmedatei ein (--ok <datei.json>, {"<Fundtext>": "<Grund>"}), nie ins Repo.
"""
import json
import re
import sqlite3

ZW = {"eine": 1, "einer": 1, "zwei": 2, "drei": 3, "vier": 4}
ZAHLWORT = {"einem": 1, "einer": 1, "einen": 1, "eine": 1, "zwei": 2, "drei": 3, "vier": 4, "fünf": 5, "sechs": 6, "sieben": 7,
            "acht": 8, "neun": 9, "zehn": 10, "elf": 11, "zwölf": 12}
STELLEN_RX = re.compile(r"(?:Runden Sie (?:auf|das Ergebnis auf)|[Mm]it|auf|\()\s*(eine[r]?|zwei|drei|vier) Nachkommastellen?")
GELD_RX = re.compile(r"Euro|€|\bEUR\b")
VERB = re.compile(r"\b([A-ZÄÖÜ][a-zäöüß]+(?:en|ern|eln)) Sie\b")
VERB_OHNE = {"Runden", "Gehen", "Rechnen", "Beachten", "Verwenden", "Nutzen", "Nehmen"}
ORTE = ["Berlin", "Hamburg", "München", "Köln", "Frankfurt", "Stuttgart", "Düsseldorf", "Leipzig", "Dortmund", "Essen", "Bremen",
        "Dresden", "Hannover", "Nürnberg", "Duisburg", "Bochum", "Wuppertal", "Bielefeld", "Bonn", "Münster", "Mannheim", "Karlsruhe",
        "Augsburg", "Wiesbaden", "Kiel", "Rostock", "Erfurt", "Mainz", "Kassel", "Freiburg", "Lübeck", "Magdeburg", "Potsdam",
        "Saarbrücken", "Regensburg", "Würzburg", "Ulm", "Heidelberg", "Göttingen", "Osnabrück", "Oldenburg", "Wien", "Zürich",
        "Gera", "Jena", "Suhl", "Weimar", "Halle", "Chemnitz", "Zwickau", "Ortlieb"]
BETRIEB = re.compile(r"Hotel|Klinikum|Verband|Stadtwerke|Krankenhaus|Sparkasse|Volksbank")
NICHT_DATIV = ["Jahre", "Tage", "Aufträge", "Paare", "Arbeitstage", "Monate", "Stücke", "Fälle", "Geräte", "Pakete", "Schritte"]
EINHEIT_WORT = {"%": r"Prozent|%", "Euro": r"Euro|€", "€": r"Euro|€", "EUR": r"Euro|€|EUR", "min": r"Minute|\bmin\b", "Minuten": "Minute",
                "Stunden": "Stunde", "Tage": "Tag", "Jahre": "Jahr", "s": r"Sekunde|\bs\b", "ms": r"Millisekunde|\bms\b",
                "h": r"Stunde|\bh\b", "d": r"Tag|\bd\b", "mA": r"Milliampere|\bmA\b", "A": r"Ampere|\bA\b", "V": r"Volt|\bV\b",
                "W": r"Watt|\bW\b", "kW": r"Kilowatt|\bkW\b", "kWh": r"Kilowattstunde|\bkWh\b", "m": r"Meter|\bm\b",
                "km": r"Kilometer|\bkm\b", "kg": r"Kilogramm|\bkg\b", "t": r"Tonne|\bt\b", "°C": r"Grad|°C",
                "MB": r"Megabyte|\bMB\b", "GB": r"Gigabyte|\bGB\b", "TB": r"Terabyte|\bTB\b", "KB": r"Kilobyte|\bKB\b"}


def einheit_im_text(e, text):
    """P12-773 A3: die Einheit (oder ihr Wort) steht im Text; zusammengesetzte ("Flaschen/h") je Teil."""
    if re.search(EINHEIT_WORT.get(e, re.escape(e)), text):
        return True
    teile = [x for x in re.split(r"/| je ", e) if x]
    return len(teile) > 1 and all(re.search(EINHEIT_WORT.get(x, re.escape(x)), text) for x in teile)


ZEITLICH = re.compile(r"\d{4}-\d{2}-\d{2}|\d+\^\d+|\b\d{1,2}:\d{2}\b")

# Regel -> (hart, Beschreibung des Skripts). Reihenfolge = Tabelle der Meldung (P12-782 A2: jede A-Regel mit Zahl).
REGELN = {
    "R-A1/P12-769 A1/UP-01 A1 Toleranz": (True, "Toleranz = halbe letzte VERLANGTE Stelle aus dem Fragetext (eine 0,05, zwei 0,005 ...; Geld immer 2 Stellen; Kommazahl ohne Vorgabe 0,005; ganze Zahl ohne Vorgabe 0 bis 0,005), nie aus dem gespeicherten Wert"),
    "P12-782 A1 Toleranz 0 bei Kommazahl": (True, "Rechenfeld mit Komma-Ergebnis oder Rundungsvorgabe und Toleranz 0"),
    "R-A8 Punkte je TA": (True, "Teilaufgabe (Buchstabe) 2 bis Hoechstwert des Formatblatts je Fachrichtung/Bereich, Aufgabe 20-30 (AP1 24-26, Eintrag 2-9), 3-6 TA"),
    "R-A10/P12-771 A2 Rundungsvorgabe": (False, "nicht ganzes Ergebnis oder Geldbetrag (auch 805 ohne Stellen) ohne Vorgabe 'zwei Nachkommastellen' im Text"),
    "P12-779 A5/UP-02 A1 gespeicherte Stellen": (True, "ergebnis und ersatz_ergebnis stehen in der Datei mit genau den verlangten Stellen (13.50, 70.00; Werkzeug: u525.py stellen <teil>)"),
    "R-A10 Haekchen wiederholt Ergebnis": (False, "Ergebnis des Rechenfelds (Komma/Punkt) im Haekchentext desselben Teils"),
    "R-A10 Inhalt doppelt": (False, "zwei Rechenfelder einer Aufgabe mit gleichem Ergebnis"),
    "R-A5 ein Operator": (False, "genau ein '<Verb> Sie' je Teiltext (ohne Runden/Rechnen/Gehen/Beachten/Verwenden/Nutzen/Nehmen Sie)"),
    "R-A6 Zahlwort": (False, "angaben > 1 -> Zahlwort oder 'je' im Text"),
    "P12-770 A5/P12-767 Komma+Punkt": (False, "Zahlenzelle mit Dezimalkomma auch in Punktform (nicht bei Tausendern/Listen)"),
    "P12-770 A6/P12-779 A3 Punkte im Haekchen": (True, "kein '(n P.)' oder 'n Punkte' im Haekchentext"),
    "P12-770 A8/P12-773 A2/P12-775 A6 Orte": (False, "echter Ort (Liste) zusammen mit Betrieb (Hotel, Klinikum, Verband, Stadtwerke ...) oder echte Marke in Firma/Lage"),
    "P12-771 A3 Ergebnis in Lage": (False, "Rechen-/Zellenergebnis (>= 10 oder mit Komma) steht schon in Lage, Einleitung oder Anlage"),
    "P12-771 A4 je richtige gleichwertig": (False, "Haekchen 'richtige ...' einer Teilaufgabe mit gleichen Punkten"),
    "P12-772 A1 doppelte Einheit": (True, "keine doppelte oder falsche Einheit in Einheit, Feld- oder Spaltennamen ('in € in €', zwei 'in <Einheit>', € bei Prozent/Menge/Minuten; UP-18 A1)"),
    "P12-772 A2 Ersatzwert": (True, "ersatz_ergebnis ungleich ergebnis"),
    "P12-773 A3/P12-778 A2c Einheit im Fragetext": (False, "Rechenfeld mit Einheit nennt sie im Teiltext ausserhalb von Klammerwerten (Zaehlwort 'Zahl/wie viele' genuegt)"),
    "P12-773 A4 Tausender nicht als Dezimal": (False, "Zelle mit Tausenderform (1.050) nimmt keine Dezimalform (1,05/1.05) an"),
    "P12-775 A1 Vorgabewert": (True, "'Falls Sie ... nicht ..., rechnen Sie mit X': X lesbar, ungleich Ergebnis des Vorteils, Rechenteil mit ersatz_ergebnis"),
    "P12-775 A3 Haekchen-Kern": (True, "kein Haekchen beginnt mit 'z. B.'"),
    "P12-775 A5/P12-781 A4 Themendoppel": (False, "zwei Aufgaben der ganzen Datei mit mindestens drei gleichen Rechenergebnissen (ohne 0-5 und 100) "
                                                  "ODER mindestens zwei Teilpaare mit gleichem Operator und gemeinsamem seltenem Schlagwort (in hoechstens 4 Aufgaben; staerkste zuerst; "
                                                  "alle Formen, auch Erklaerfragen; Themenliste: u525.py themen <teil>)"),
    "UP-50 2/6 gleiche Mechanik": (False, "zwei Aufgaben der ganzen Datei mit mindestens zwei gemeinsamen Rechen-Mechaniken aus MECHANIK (Wortfamilien und Rechenformen, auch mit anderen Woertern; UP-50 Punkt 2 und 6, UP-49 Punkt 3)"),
    "P12-778 A2a verraten": (False, "Rechenergebnis/Zellenwert (Zahl >= 10 oder mit Komma, Text >= 6 Zeichen) woertlich in Text eines anderen Teils oder Lage"),
    "P12-778 A2b erste/zweite": (False, "kein Haekchen 'erste/zweite/dritte ... z. B.' statt 'richtige ..., z. B.'"),
    "P12-778 A2d Trennschaerfe": (False, "Tabellenspalte mit >= 3 offenen Zellen nicht nur ein Loesungswert; Auswahl nicht alle oder keine Option richtig"),
    "P12-778 A4 gleichwertig": (False, "offene Angaben ('angaben' oder Haekchen 'richtige') mit Satz '... oder gleichwertige' in der Musterloesung"),
    "P12-779 A1 Einheit im Dativ": (False, "Zusatz 'in <Einheit>' im Dativ (in Jahren, Tagen, Auftraegen ...)"),
    "P12-779 A2 SQL-Fallen": (False, "je SQL-Teil: Mutationen des Musters (ohne ABS, Ganzzahldivision, INNER statt LEFT JOIN, ohne DISTINCT, > statt >=) liefern ein anderes Ergebnis und stehen als Gegenprobe drin"),
    "P12-779 A4 Stellen in Zellen": (False, "Zelle bei 'n Nachkommastellen': alle angenommenen Formen mit genau n Stellen"),
    "P12-781 A1/P12-782 A4 Ersatzwert Folgeteil": (False, "Text 'ungerundet' oder Rechenteil, dessen Musterloesung ein Ergebnis eines Vorteils nutzt -> ersatz_ergebnis bzw. Vorgabe"),
    "P12-781 A2 Doppelbewertung": (False, "Haekchen nennt Ergebnis eines anderen Teils; fast gleiche Haekchen in zwei Teilen; Summenfeld aus zwei bewerteten Ergebnissen"),
    "P12-781 A3 vorausgefuellte Zeilen": (False, "Tabellenzeile ohne offene Zelle nur mit Beschriftung 'Beispiel'"),
    "P12-782 A3 zwei Antworten je Haekchen": (False, "Haekchen mit zwei Antworten ('; '/'sowie') nur, wenn der Teiltext zwei/je/beide verlangt"),
    "P12-782 A3/R-A7 feste Massnahme": (False, "offene Frage (Massnahme, Vorteil, Grund, Risiko ...) mit Haekchen ohne 'richtige ..., z. B.'"),
    "P12-783 Frage 1 Geldspalten": (False, "Datenbank-Anlage: Spalte mit Geldnamen (Preis, Betrag, Kosten, Umsatz, Gehalt ...) und Zahlentyp ohne \"geld\": true"),
    "UP-17/UP-28 Geld und Zahlen": (False, "Betrag in Lage, Anlagen (ohne Code), Teiltext, Rechenweg, Ersatztext und Haekchen: '€' (nicht Euro/EUR), jeder €-Betrag "
                                              "mit zwei Stellen, ab 1.000 mit Tausenderpunkt ('1.250,50 €'), kein Leerzeichen-Tausender, keine 'Mio. €'; Zaehlzahlen ab "
                                              "1.000 mit Punkt; Geldfelder nehmen Punkt-, Ohne-Trenner- und (ganz) ganze Form, je auch mit €; Tabellen 'in €' im Titel: "
                                              "zwei Stellen bzw. \"geld\": true"),
    "UP-22 Teilfolge": (False, "Teilaufgaben lueckenlos: Buchstaben a, b, c ...; Unterteile aa, ab, ac ... ohne Luecke und nie einzeln ('ba' ohne 'bb')"),
    "Lader-Form": (True, "jedes Haekchen >= 1 P., Rechenteil: Haekchen + Ergebnis = Punkte"),
}
HART = [r for r, (h, _) in REGELN.items() if h]

# A-Regeln ohne Skript (UP-01 A2: jede Zeile mit Zahl, "0" nur mit Skriptbeleg): die Tabelle zeigt sie mit "-" und
# "von Hand"; der Thread nennt seine Zahl aus der Handpruefung selbst.
VON_HAND = {
    "R-A2 Folgefehler aus Rundung": "Text 'mit ungerundeten Werten' oder Ersatzwert (Skriptteil: P12-781 A1)",
    "R-A3 jedes Haekchen gefragt": "Haekchen gegen Fragetext lesen",
    "R-A4 alles Noetige in Lage/Anlage": "Musterloesung gegen Lage/Anlagen lesen",
    "R-A7 Schreibweisen weder zu eng noch zu weit": "Formenlisten lesen (Skriptteil: P12-770 A5, P12-773 A4, P12-779 A4)",
    "P12-770 A1/A2 Rundungs-Folgewert, Vorgabe in Klammern": "Skriptteil: R-A10, P12-781 A1 ('(zwei Nachkommastellen)' wird erkannt)",
    "P12-770 A3 SQL-Haekchen": "Haekchen nur fuer Merkmale des Wegs, nie 'Ergebnis erkannt'",
    "P12-770 A4/P12-775 A4 Einheit im Feldnamen, Raten": "Feldnamen lesen (Skriptteil: P12-772 A1)",
    "P12-770 A7/P12-773 A1 IPv6": "Feld-/Zellenart ipv6 (A 1.58.0); Listen der Schreibweisen entfallen",
    "P12-771 A5 Trennschaerfe Auswahl/Zellen": "Skriptteil: P12-778 A2d",
    "P12-772 A3 feste Nummern in Anlagen": "Verweise lesen",
    "P12-772 A4 Grenzfall eindeutig": "Grenzfall-Fragen lesen",
    "P12-773 A5 Teilaufgaben 3-6": "Skriptteil: R-A8",
    "P12-778 A1 README gelesen": "vor jeder Meldung",
    "P12-778 A3 Gesetzesauszuege": "verlangte Werte nicht woertlich im Auszug (Skriptteil: P12-778 A2a)",
    "P12-778 A5 Saetze nach Korrektur ganz gelesen": "geaenderte Saetze lesen",
    "P12-781 A5 AP1 flach": "nur AP1 (Skriptteil: R-A8 je Eintrag 2-9)",
    "P12-782 A2 Abschnitte A abgearbeitet": "README bis zur juengsten Weisung",
}

# Formatblatt Abschnitt 3 (EchtSaetze.Spanne2026/SpannePaar, TaPunkteMax), fuer Uebungen hoechstens 14 (SpanneUebung)
TA_MAX = {"ae_b1": 14, "ae_b2": 14, "dpa_b1": 14, "dpa_b2": 9, "dv_b1": 9, "dv_b2": 8, "si_b1": 12, "si_b2": 7, "ap1": 9}


GELD_SPALTE = re.compile(r"preis|betrag|kosten|umsatz|gehalt|lohn|summe|euro|eur\b|gebühr|gebuehr|miete|honorar|rabatt|budget|wert_eur|netto|brutto", re.I)
THEMEN_STOP = set("""berechnen ermitteln erläutern beschreiben nennen begründen ergänzen erstellen bewerten beurteilen bestimmen vergleichen
geben welche welcher welches warum diese dieser dieses einer eines einem eine wird werden wurde sowie damit dabei dafür daher deshalb
nicht immer nachkommastellen nachkommastelle runden ergebnis angabe angaben anlage tabelle prozent zwei drei vier jeweils wenn falls
haben gelöst rechnen sekunde sekunden stunden stunde minuten minute tage tagen jahr jahre jahren monat monate woche euro kosten byte
bytes kilobyte megabyte gigabyte metern meter watt volt ampere milliampere kilowattstunden durch allein gesamt gesamte gesamten
insgesamt anzahl wert werte neue neuen neuer""".split())


def schlagworte(text):
    """P12-789 F9, UP-08 4: Schlagworte eines Teiltexts (Woerter ab 4 Buchstaben ohne Operatoren, Einheiten, Fuellwoerter)."""
    return {w.lower() for w in re.findall(r"[A-Za-zÄÖÜäöüß]{4,}", text)} - THEMEN_STOP


def themen(alle):
    """Themenliste je Aufgabe: [(nr, operator, schlagworte)] fuer alle Teile (auch Erklaerfragen)."""
    return {u["kennung"]: [(t["nr"], t.get("operator", ""), schlagworte(tx(t.get("text")))) for t in u["aufgabe"]["teile"]] for u in alle}


def themen_paare(alle, selten=4, mind=2):
    """UP-08 4, UP-23 6: Paare ueber die ganze Datei mit mind. zwei Teilpaaren gleichen Operators und gemeinsamem seltenem
    Schlagwort (in hoechstens vier Aufgaben); staerkste zuerst. Abgestimmt an den von Chat belegten Doppeln (ap1 8 von 12,
    dazu dv_b1 u726 ~ u786)."""
    th = themen(alle)
    df = {}
    for v in th.values():
        for w in set().union(*[s for _, _, s in v]) if v else set():
            df[w] = df.get(w, 0) + 1
    paare = {}
    keys = list(th)
    for i, a in enumerate(keys):
        for b in keys[i + 1:]:
            tp = [(x[0], y[0], {w for w in x[2] & y[2] if df[w] <= selten}) for x in th[a] for y in th[b] if x[1] == y[1]]
            tp = [p for p in tp if p[2]]
            if len(tp) >= mind:
                paare[(a, b)] = (len(tp), sorted({w for p in tp for w in p[2]}), [f"{x}/{y}" for x, y, _ in tp])
    return {k: v[1] + ["Teile " + " ".join(v[2])] for k, v in sorted(paare.items(), key=lambda kv: -kv[1][0])}


# UP-50 Punkt 2 und 6, UP-49 Punkt 3 (Skriptluecke Kontrollsatz/Kontrollsumme): gleiche Rechen-Mechanik mit anderen Woertern.
# Je Gruppe eine Wortfamilie oder Rechenform; gesucht in Titel, Situation, Teiltexten, Musterloesungen und Haekchen der Aufgabe.
MECHANIK = {
    "Amortisation": r"amortis|nutzen[- /]kosten|kosten[- /]nutzen|ersparnis|einsparung",
    "Kosten vorher/nachher": r"kosten (?:ohne|mit|heute|bisher|vorher|nachher)|(?:jährlichen|monatlichen) kosten|fehlerkosten",
    "DPMO/Sigma": r"dpmo|million möglichkeiten|sigma",
    "Fehlerquote": r"fehlermöglichkeit|fehler je|fehlerquote|\bdpu\b|fehlerhafte[nr]? (?:anträge|aufträge|datensätze|teile)",
    # UP-55 Auflage 1: Rechenform Reihung/Auswahl nach Kennzahl (u431 "nach Amortisation reihen" ~ u479 "im Budget auswaehlen")
    "Reihung/Auswahl nach Kennzahl": r"\breihen\b|gereiht|rangfolge|priorisier|im budget|budget von|budgetgrenze|innerhalb des budgets",
    "Gewinnschwelle/Gleichsetzen": r"gewinnschwelle|break[- ]even|gleichsetz|kostengleich",
    "Median": r"\bmedian",
    "Auslastung": r"auslastung|planungsgrenze|spitzenlast",
    "Buendelung": r"link aggregation|\blacp\b|gebündelt|bündel",
    "Bitrate/Leitungslaenge": r"bitrate|datenrate|mbit/s|gbit/s|leitungslänge|kabellänge",
    "Kontrollsumme": r"kontrollsatz|kontrollsumme|abstimmsumme|abstimmung der summe|betragssumme|prüfsumme|hashwert|\bhash\b",
    "Laden/Abgleich Quelle-Ziel": r"ladevorgang|ladeprozess|ladeprotokoll|ladung|geladen|quelle und ziel|data warehouse|\betl\b|übernahme|migration",
    "Verfuegbarkeit/Ausfall": r"verfügbarkeit|ausfallzeit|ausfall\b|ausfällt|\(1\s*[-−–]\s*0?[,.]\d+\s*\)\s*[·*×x]",
    "Pruefziffer/Modulo": r"prüfziffer|modulo|\bmod\b",
    "Klasse/Objekt": r"\bklasse|\bobjekt|attribut|methode|kapselung|vererb|polymorph|oberklasse",
    "Datentyp/Bitbreite": r"datentyp|bitzahl|wertebereich|\bint\d+|\bu?int(?:eger)?\b",
    # UP-45 Auflage 2: seltene Kernbegriffe (Unit Load, Totband, Topic-Filter, Datentyp, GiB), Gegenprobe dv_b2 e0d906a 984 ~ 834
    "Unit Load/Buslast": r"unit loads?\b|\bul\b|lastfaktor|buslast",
    "Abfragezyklus": r"abfragezyklus|zykluszeit|polling",
    "Totband/Hysterese": r"totband|hysterese",
    "Topic-Filter": r"topic|wildcard",
    "GiB/Binaerpraefix": r"\b[kmgt]ib\b|binärpräfix",
}


def mechanik(u):
    """Gruppen aus MECHANIK, die in der Aufgabe vorkommen (UP-50 Punkt 2 und 6)."""
    a = u["aufgabe"]
    teile = [tx(t.get("text")) + " " + tx(t.get("loesung")) + " " + " ".join(tx(h.get("text")) for h in t.get("hinweise", []))
             for t in a["teile"]]
    s = " ".join([tx(a.get("titel")), tx(a.get("einleitung")), tx(u.get("ausgangssituation"))] + teile).lower()
    return {g for g, m in MECHANIK.items() if re.search(m, s)}


def mechanik_paare(alle, mind=2):
    """UP-50 Punkt 2/5/6: Paare der GANZEN Datei (jede gegen jede) mit mindestens mind gemeinsamen Mechanik-Gruppen, davon
    mindestens eine selten (in hoechstens einem Zehntel der Aufgaben, wie bei den Themen-Schlagworten); staerkste zuerst."""
    m = {u["kennung"]: mechanik(u) for u in alle}
    df = {}
    for g in m.values():
        for x in g:
            df[x] = df.get(x, 0) + 1
    selten = max(2, len(alle) // 10)
    keys = list(m)
    paare = {}
    for i, a in enumerate(keys):
        for b in keys[i + 1:]:
            g = m[a] & m[b]
            if len(g) >= mind and any(df[x] <= selten for x in g):
                paare[(a, b)] = sorted(g)
    return dict(sorted(paare.items(), key=lambda kv: -len(kv[1])))


GELD_BETRAG = re.compile(r"(?<![\d.,])(-?\d[\d.\u00a0\u202f ]*\d(?:,\d+)?|-?\d(?:,\d+)?)\s?(€|Euro\b|EUR\b)")


def geld_betraege(text):
    """UP-17: Fundtexte fuer Betraege, die nicht "1.250,50 €" (ab 1.000) bzw. "€" schreiben."""
    funde = [f"{m.group(0)} statt ausgeschrieben" for m in re.finditer(r"\d+(?:,\d+)?\s?(?:Mio|Mrd)\.?\s?(?:€|Euro)", text)]  # UP-21 3
    funde += [f"{m.group(0)} Leerzeichen als Tausendertrenner" for m in re.finditer(r"(?<![\d,.])\d{1,3}(?:[\u00a0\u202f ]\d{3})+(?![\d])(?!\s?(?:€|Euro|EUR))", text)]
    for m in GELD_BETRAG.finditer(text):
        zahl, einheit = m.group(1), m.group(2)
        if einheit != "€":
            funde.append(f"{zahl} {einheit} statt €")
            continue
        if re.search(r"\d[\u00a0\u202f ]\d{3}\b", zahl):
            funde.append(f"{zahl} € Leerzeichen als Tausendertrenner")
            continue
        ganz = zahl.split(",")[0].replace(".", "").lstrip("-")
        if not re.search(r",\d{2}$", zahl):  # UP-28 1: jeder Betrag mit € hat zwei Stellen, auch im Rechenweg
            funde.append(f"{zahl} € ohne zwei Nachkommastellen")
        elif ganz.isdigit() and int(ganz) >= 1000 and not re.fullmatch(r"-?\d{1,3}(?:\.\d{3})+,\d{2}", zahl):
            funde.append(f"{zahl} € ohne Tausenderpunkt")
    # UP-28 2: Nicht-Geld-Zahlen ab 1.000 mit Zaehlwort (Stueck, Minuten, Personen ...) mit Tausenderpunkt
    funde += [f"{m.group(0)} ohne Tausenderpunkt" for m in re.finditer(
        r"(?<![\d,.:/-])\d{4,}(?![\d,.:])\s?(?:Stück|Minuten|Audiominuten|Sekunden|Stunden|Personen|Mitarbeitende[nr]?|Beschäftigte[nr]?|Kunden|"
        r"Kundinnen|Datensätze[n]?|Zeilen|Geräte[n]?|Nutzer(?:innen)?|Anfragen|Aufrufe[n]?|Seiten|Bestellungen|Artikel[n]?|Pakete[n]?|Tickets|km|kg)\b", text)]
    return funde


def tx(x):
    return " ".join(tx(y) for y in x) if isinstance(x, list) else str(x or "")


def komma(v):
    s = repr(float(v))
    return (s[:-2] if s.endswith(".0") else s).replace(".", ",")


def stellen(v):
    s = repr(float(v))
    return 0 if s.endswith(".0") or "e" in s else len(s.split(".")[1])


def zahl_rx(v):
    """Zahl als Suchmuster: Komma oder Punkt, Tausender mit oder ohne Trenner ("6000", "6.000", "6 000"; UP-18 A2), nicht Teil
    einer laengeren Zahl."""
    roh = komma(v)
    vz, roh = ("-", roh[1:]) if roh.startswith("-") else ("", roh)
    ganz, _, rest = roh.partition(",")
    gruppen = []
    while len(ganz) > 3:
        gruppen.insert(0, ganz[-3:])
        ganz = ganz[:-3]
    muster = re.escape(vz) + "[.\u00a0\u202f ]?".join([ganz] + gruppen) + ("[,.]" + rest if rest else "")
    return r"(?<![\d,.])" + muster + r"(?:[,.]0+)?(?![\d]|[,.]\d)"   # "6.000,00" ist 6000


EINHEIT_DAZWISCHEN = r"(?:\s*[A-Za-zÄÖÜäöüßµ/€%°]+(?:/[A-Za-z]+)?)?"


def summand(v, loes):
    """UP-08 1: Ergebnis steht als Summand/Minuend/Subtrahend in der Rechnung, Einheit dazwischen erlaubt ("132 W + 75 W")."""
    z = zahl_rx(v)
    return bool(re.search(z + EINHEIT_DAZWISCHEN + r"\s*[+\-−]\s*\d", loes) or re.search(r"\d" + EINHEIT_DAZWISCHEN + r"\s*[+\-−]\s*" + z, loes)
                or re.search(z + r"[^;:=]{0,40}?" + WORT_SUMME + r"[^.;:]{0,40}?\d", loes, re.I)
                or re.search(WORT_SUMME + r"[^.;:]{0,40}?" + z, loes, re.I)
                or re.search(r"summe (?:aus|von) [^.;:]{0,30}?" + z, loes, re.I))


# UP-45 Auflage 2 (aus UP-44 U6): Rechnung in Worten ("8 Minuten bis 6,0 °C, dazu 5 Minuten Verzögerung: 13 Minuten")
WORT_SUMME = r"\b(?:dazu|plus|zuzüglich|zzgl\.|abzüglich|abzgl\.|minus|weniger|addiert|zusammen mit)\b"


def zahl_von(x):
    """Zahl aus einer Loesungszelle ("1.050", "13,5", "76 %"), sonst None."""
    m = re.fullmatch(r"\s*([+\-−]?\d{1,3}(?:\.\d{3})+(?:,\d+)?|[+\-−]?\d+(?:[,.]\d+)?)(?:\s?[^\d\s].*)?", str(x))
    if not m:
        return None
    roh = m.group(1).replace("−", "-")
    roh = roh.replace(".", "") if re.fullmatch(r"-?\+?\d{1,3}(?:\.\d{3})+(?:,\d+)?", roh.lstrip("+")) else roh
    return float(roh.replace(",", "."))


def eigene_werte(an):
    """UP-08 2: Ergebnisse eines Teils in allen Formen (Rechenfeld, Zahlenfelder der Luecke, offene Tabellenzellen)."""
    if an["form"] == "rechnen":
        return [an["ergebnis"]]
    zellen = an.get("felder", []) if an["form"] == "luecke" else [c for z in an.get("zeilen", []) for c in z if isinstance(c, dict)]
    werte = [zahl_von(c["loesung"][0]) for c in zellen if c.get("loesung")]
    return [w for w in werte if w is not None]


def vorgabe(text):
    """Verlangte Nachkommastellen aus dem Teiltext, sonst None."""
    m = STELLEN_RX.search(text)
    return ZW[m.group(1)] if m else None


def toleranz_soll(an, text):
    """(soll, stellen): halbe letzte Stelle der Anzeige (P12-769 A1), nie aus dem gespeicherten Wert."""
    # UP-59 Auflage 1: auch "auf eine ganze Zahl (gerundet)"; Auflage 2: "nicht auf ganze ... runden" ist keine Rundung auf ganze
    # (dann gilt die verlangte Stelle, z. B. "eine Nachkommastelle" = 0,05)
    # Selbst gefunden (si_b1_u261 e): "rundet die PT auf eine ganze Zahl auf ... Runden Sie auf zwei Nachkommastellen" -
    # die ausdrueckliche Stellen-Vorgabe gilt fuer das Ergebnis, "ganze" nur fuer einen Zwischenschritt
    if (re.search(r"\bauf (?:eine )?ganze\b", text) and not re.search(r"\bnicht auf (?:eine )?ganze\b", text)
            and vorgabe(text) is None):
        # UP-18 A3, UP-10 Punkt 3: "auf ganze ... gerundet" = halbe Einheit
        # UP-34 Nr. 3, UP-37 Nr. 5, UQ-02 (feste Lehre): beim AUFrunden auf ganze ist nur genau die Zahl richtig = Toleranz 0;
        # UP-58 (UP-42, UP-44 Nr. 9, UP-51): ebenso beim ABrunden
        if re.search(r"aufrund|aufgerundet|abrund|abgerundet|\brunden sie\b[^.]*\bauf (?:eine )?ganze\b[^.]*\b(auf|ab)\s*(\.|$)", text, re.I):
            return 0.0, 0
        return 0.5, 0
    n = vorgabe(text)
    if n is None and GELD_RX.search(an.get("einheit", "")):
        n = 2
    if n is not None:
        return 0.5 * 10 ** -n, n
    return (0.005, None) if stellen(an["ergebnis"]) else (0.0, None)


def _db(anl):
    c = sqlite3.connect(":memory:")
    for t in anl["tabellen"]:
        sp = ", ".join('"%s" %s' % (s["name"], "TEXT" if s["typ"] == "DATE" else s["typ"]) for s in t["spalten"])
        c.execute('CREATE TABLE "%s" (%s)' % (t["name"], sp))
        for z in t["zeilen"]:
            c.execute('INSERT INTO "%s" VALUES (%s)' % (t["name"], ",".join("?" * len(z))), z)
    return c


def _lauf(c, q, ordnung):
    try:
        r = [tuple(x) for x in c.execute(q).fetchall()]
    except Exception:  # noqa: BLE001 - jede fehlerhafte Mutation zaehlt als "anderes Ergebnis"
        return None
    return r if ordnung else sorted(r, key=repr)


SQL_MUT = [("ohne ABS", r"\bABS\(", "("), ("Ganzzahldivision", r"(?<![\d.])(\d+)\.0\b", r"\1"),
           ("INNER statt LEFT JOIN", r"\bLEFT (?:OUTER )?JOIN\b", "JOIN"), ("ohne DISTINCT", r"COUNT\(DISTINCT ", "COUNT("),
           ("> statt >=", r">=", ">"), ("< statt <=", r"<=", "<")]


def sql_fallen(u, F):
    dbs = {x["nr"]: x for x in u.get("anlagen", []) if x.get("art") == "datenbank"}
    for t in u["aufgabe"]["teile"]:
        an = t["antwort"]
        if an["form"] != "sql" or an.get("datenbank") not in dbs:
            continue
        c = _db(dbs[an["datenbank"]])
        o = an.get("reihenfolge", False)
        soll = _lauf(c, an["muster"], o)
        if soll is None:
            F["P12-779 A2 SQL-Fallen"].append(f"{u['kennung']} {t['nr']}: Muster laeuft nicht")
            continue
        for name, rx, ers in SQL_MUT:
            m = re.sub(rx, ers, an["muster"])
            if m == an["muster"] or (name == "Ganzzahldivision" and "/" not in an["muster"]):
                continue
            r = _lauf(c, m, o)
            if r == soll:
                F["P12-779 A2 SQL-Fallen"].append(f"{u['kennung']} {t['nr']}: Falle fehlt ({name})")
            elif r is not None and m not in an.get("gegenproben", []):
                F["P12-779 A2 SQL-Fallen"].append(f"{u['kennung']} {t['nr']}: Gegenprobe fehlt ({name})")


def _wortmenge(x):
    return {w.lower() for w in re.findall(r"[A-Za-zÄÖÜäöüß_]{4,}", x)} - {"richtige", "richtiger", "richtiges", "beschreibung",
                                                                           "erläuterung", "begründung", "nicht", "werden", "wird"}


def aufgabe(u, teil, F):
    k, au = u["kennung"], u["aufgabe"]
    lage = (tx(u.get("ausgangssituation")) + " " + tx(au.get("einleitung")) + " "
            + json.dumps(u.get("anlagen", []), ensure_ascii=False)).replace(" ", " ")
    lage_n = ZEITLICH.sub(" ", lage)
    texte = {t["nr"]: tx(t.get("text")) for t in au["teile"]}
    ap1 = teil == "ap1"

    def andere(nr):
        return ZEITLICH.sub(" ", " ".join(v for n, v in texte.items() if n != nr).replace(" ", " "))

    # Orte (P12-770 A8, P12-773 A2, P12-775 A6)
    kopf = (u.get("firma") or "") + " " + tx(u.get("ausgangssituation"))
    for o in ORTE:
        if re.search(r"\b" + o + r"\b", kopf) and (BETRIEB.search(kopf) or o == "Ortlieb"):
            F["P12-770 A8/P12-773 A2/P12-775 A6 Orte"].append(f"{k}: {o}")
    # Punkte (R-A8)
    spanne = (24, 26) if ap1 else (20, 30)
    if not spanne[0] <= au["punkte"] <= spanne[1]:
        F["R-A8 Punkte je TA"].append(f"{k}: Aufgabe {au['punkte']} P.")
    ta = {}
    for t in au["teile"]:
        b = t["nr"] if ap1 else t["nr"][0]
        ta[b] = ta.get(b, 0) + t["punkte"]
    for b, p in ta.items():
        if not 2 <= p <= TA_MAX[teil]:
            F["R-A8 Punkte je TA"].append(f"{k}: TA {b} {p} P. (2-{TA_MAX[teil]})")
    if not ap1 and not 3 <= len(ta) <= 6:
        F["R-A8 Punkte je TA"].append(f"{k}: {len(ta)} TA")

    if not ap1:  # UP-22 2: Teilfolge
        nrs = [t["nr"] for t in au["teile"]]
        haupt = sorted({x[0] for x in nrs})
        if haupt != [chr(ord("a") + i) for i in range(len(haupt))]:
            F["UP-22 Teilfolge"].append(f"{k}: Teile {haupt}")
        for hb in haupt:
            unter = [x[1:] for x in nrs if x[0] == hb and len(x) > 1]
            if unter and (len(unter) < 2 or unter != [chr(ord("a") + i) for i in range(len(unter))] or hb in nrs):
                F["UP-22 Teilfolge"].append(f"{k}: {hb} mit {[hb + x for x in unter]}")
    erg, vorerg = {}, []
    for t in au["teile"]:
        n, text, an, hs = t["nr"], texte[t["nr"]], t["antwort"], t.get("hinweise", [])
        verben = [v for v in VERB.findall(re.sub(r"Geben Sie (?:das Ergebnis|den Wert|die Zahl)", " ", text)) if v not in VERB_OHNE]
        if len(verben) != 1 and not (not verben and an["form"] == "sql"):
            F["R-A5 ein Operator"].append(f"{k} {n}: {verben}")
        if t.get("angaben", 1) > 1 and not re.search(r"\b(zwei|drei|vier|fünf|sechs|je|beide[nr]?)\b", text):
            F["R-A6 Zahlwort"].append(f"{k} {n}: angaben {t['angaben']}")
        for h in hs:
            ht = h["text"]
            if re.search(r"\(\s*\d+\s*P\.\s*\)|\(\s*\d+\s*Punkte?\s*\)\s*$|\b\d+\s*P\.\s*$", ht):
                F["P12-770 A6/P12-779 A3 Punkte im Haekchen"].append(f"{k} {n}: {ht[:50]}")
            if h["punkte"] < 1:
                F["Lader-Form"].append(f"{k} {n}: Haekchen {h['punkte']} P.")
            if ht.lstrip().startswith("z. B."):
                F["P12-775 A3 Haekchen-Kern"].append(f"{k} {n}: {ht[:50]}")
            if re.match(r"(erste|zweite|dritte|vierte)[rsn]?\b", ht, re.I) and re.search(r"z\. B\.|andere", ht):
                F["P12-778 A2b erste/zweite"].append(f"{k} {n}: {ht[:50]}")
            if (not re.search(r"\b(zwei|drei|vier|je|beide[nr]?|und)\b", text) and re.search(r"; |\bsowie\b", ht)
                    and not re.match(r"(ja|nein|nicht|kein)\b", ht)):
                F["P12-782 A3 zwei Antworten je Haekchen"].append(f"{k} {n}: {ht[:50]}")
        richtige = [h["punkte"] for h in hs if re.match(r"(?:\S+ )?richtig", h["text"])]
        if len(set(richtige)) > 1:
            F["P12-771 A4 je richtige gleichwertig"].append(f"{k} {n}: {richtige}")
        if (re.search(r"\b(?:eine[nr]?|ein|zwei|drei|vier|je)\s+(?:\w+e[nr]?\s+)?(Maßnahmen?|Vorteile?|Nachteile?|Gründe?|Risiken|Risiko|"
                      r"Ursachen?|Vorschläge?|Möglichkeiten?|Verbesserung(?:en)?)\b", text)
                and an["form"] in ("zeilen", "angaben") and hs and not all(re.match(r"(?:\S+ )?(?:richtig|passend)", h["text"]) for h in hs)
                and not text.startswith("Begründen")):
            F["P12-782 A3/R-A7 feste Massnahme"].append(f"{k} {n}: {text[:50]}")
        if (an["form"] == "angaben" or any(re.match(r"(?:\S+ )?richtig", h["text"]) for h in hs)) and not any("gleichwertig" in x for x in t.get("loesung", [])):
            F["P12-778 A4 gleichwertig"].append(f"{k} {n}")
        for mw in re.finditer(r"\bin ([A-ZÄÖÜ][a-zäöüß]+e)\b(?! [a-zäöü])", text):
            if mw.group(1) in NICHT_DATIV:
                F["P12-779 A1 Einheit im Dativ"].append(f"{k} {n}: in {mw.group(1)}")
        if an["form"] == "auswahl" and (not an["richtig"] or len(an["richtig"]) == len(an["optionen"])):
            F["P12-778 A2d Trennschaerfe"].append(f"{k} {n}: Auswahl {len(an['richtig'])}/{len(an['optionen'])}")
        namen = [f.get("name", "") for f in an.get("felder", [])] + list(an.get("spalten", [])) + [an.get("einheit", "")]
        for s0 in namen:
            # UP-61 (dpa_b1 u480 c "Ergebnis bei −20 % in €"): Prozent in einer Fallbezeichnung "bei ±n %" ist keine Einheit
            s = re.sub(r"\bbei\s*[±+\-−]?\s*\d+(?:,\d+)?\s*%", "bei Fall", s0)
            # UP-63 Frage 1 a (ae_b2 u236 b "Anzahl bei 3,70 €"): "bei <Betrag> €" ist ebenso eine Fallbezeichnung
            s = re.sub(r"\bbei\s*\d{1,3}(?:\.\d{3})*(?:,\d+)?\s*€", "bei Fall", s)
            einh = [e for e in re.findall(r"\bin (€|%|[A-Za-zÄÖÜäöüß/]+)", s) if e not in ("der", "die", "den", "dem", "einem", "einer", "eine", "Summe")]
            if (re.search(r"\bin (\S+).*\bin \1(?!\w)|(€|%)\s*in\s*\2", s) or len(einh) >= 2
                    or ("€" in s and re.search(r"Prozent|%|Menge|Anzahl|[Mm]inuten|\bStunden\b|Tage", s))):  # UP-18 A1
                F["P12-772 A1 doppelte Einheit"].append(f"{k} {n}: {s0}")
        if "Falls Sie" in text:
            mf = re.search(r"Falls Sie (\w+)\)?(?: (?:und|oder) (\w+)\)?)? nicht [^,]*, rechnen Sie mit (?:[^\d]{0,40}?)(-?\d[\d.,\u00a0 ]*)", text)
            mw = re.search(r"Falls Sie (\w+)\)?(?: (?:und|oder) (\w+)\)?)? nicht [^,]*, rechnen Sie mit (?:\S+ ){0,3}?(" + "|".join(ZAHLWORT) + r")\b", text)
            vor = {x["nr"]: x for x in au["teile"]}
            if not (mf or mw) or (mf or mw).group(1) not in vor:
                F["P12-775 A1 Vorgabewert"].append(f"{k} {n}: Vorgabe nicht lesbar")
            else:
                if mf:
                    roh = re.sub(r"[\u00a0 ]", "", mf.group(3)).rstrip(".,")
                    roh = roh.replace(".", "") if re.fullmatch(r"-?\d{1,3}(\.\d{3})+(,\d+)?", roh) else roh
                    try:
                        xv = float(roh.replace(",", "."))
                    except ValueError:  # Datum oder Uhrzeit als Vorgabe ("15.05.2026"): keine Zahl zum Vergleichen
                        xv = None
                else:
                    xv = float(ZAHLWORT[mw.group(3)])
                mf = mf or mw
                if xv is not None and abs(xv - vor[mf.group(1)]["antwort"].get("ergebnis", 1e300)) < 1e-9:
                    F["P12-775 A1 Vorgabewert"].append(f"{k} {n}: Vorgabe {komma(xv)} = Ergebnis {mf.group(1)}")
                if an["form"] == "rechnen" and "ersatz_ergebnis" not in an:
                    F["P12-775 A1 Vorgabewert"].append(f"{k} {n}: Vorgabe ohne ersatz_ergebnis")
        if an["form"] == "rechnen":
            v, tol, e = an["ergebnis"], an.get("toleranz", 0), an.get("einheit", "")
            soll, n_st = toleranz_soll(an, text)
            if abs(tol - soll) > 1e-12 and not (soll == 0 and tol <= 0.005):
                F["R-A1/P12-769 A1/UP-01 A1 Toleranz"].append(f"{k} {n}: toleranz {tol}, soll {soll}")
            if tol == 0 and (stellen(v) or n_st):
                F["P12-782 A1 Toleranz 0 bei Kommazahl"].append(f"{k} {n}: {komma(v)}")
            if (stellen(v) and n_st is None) or (GELD_RX.search(e) and vorgabe(text) != 2):
                F["R-A10/P12-771 A2 Rundungsvorgabe"].append(f"{k} {n}: {komma(v)} {e}, Vorgabe {n_st if n_st is not None else '-'}")
            if n_st is None:  # UP-08 5: ganze Zahl ohne Vorgabe mit gespeicherten Stellen ("2.00" Tage)
                for feld in ("ergebnis", "ersatz_ergebnis"):
                    gesp = an.get("_stellen", {}).get(feld)
                    if feld in an and gesp and float(an[feld]) == int(float(an[feld])):
                        F["P12-779 A5/UP-02 A1 gespeicherte Stellen"].append(f"{k} {n}: {feld} {an[feld]} ganze Zahl mit {gesp} Stellen")
            if n_st is not None:
                for feld in ("ergebnis", "ersatz_ergebnis"):
                    gesp = an.get("_stellen", {}).get(feld)
                    if feld in an and (gesp if gesp is not None else stellen(an[feld])) != n_st:
                        F["P12-779 A5/UP-02 A1 gespeicherte Stellen"].append(f"{k} {n}: {feld} {an[feld]} statt {n_st} Stellen")
            for h in hs:
                ht = h["text"].replace(" ", " ")
                if abs(v) >= 1 and re.search(r"(?<![\d,.])" + re.escape(komma(v)) + r"(?!\d)", ht):
                    F["R-A10 Haekchen wiederholt Ergebnis"].append(f"{k} {n}: {ht[:50]}")
            if v in erg:
                F["R-A10 Inhalt doppelt"].append(f"{k} {n} = {erg[v]}: {komma(v)}")
            erg[v] = n
            if (abs(v) >= 10 or stellen(v)) and re.search(zahl_rx(v), lage_n):
                F["P12-771 A3 Ergebnis in Lage"].append(f"{k} {n}: {komma(v)}")
            if (abs(v) >= 10 or stellen(v)) and re.search(zahl_rx(v), andere(n)):
                F["P12-778 A2a verraten"].append(f"{k} {n}: {komma(v)} in anderem Teil")
            zaehl = bool(re.fullmatch(r"[A-ZÄÖÜ][a-zäöüß]+", e)) and e not in EINHEIT_WORT
            ohne_klammer = re.sub(r"\([^)]*\)", " ", text)  # P12-784, UP-08 3: Einheit nur in Klammer ("(Angabe in dBm)") = fehlt
            if e and not einheit_im_text(e, ohne_klammer) and not (zaehl and re.search(r"Zahl|[Ww]ie viele|Anzahl", text)):
                F["P12-773 A3/P12-778 A2c Einheit im Fragetext"].append(f"{k} {n}: {e}")
            if "ersatz_ergebnis" in an and an["ersatz_ergebnis"] == v:
                F["P12-772 A2 Ersatzwert"].append(f"{k} {n}: {komma(v)}")
            if t["punkte"] != an["punkte_ergebnis"] + sum(h["punkte"] for h in hs):
                F["Lader-Form"].append(f"{k} {n}: Punktesumme")
            if re.search(r"ungerundet", text) and "ersatz_ergebnis" not in an:
                F["P12-781 A1/P12-782 A4 Ersatzwert Folgeteil"].append(f"{k} {n}: 'ungerundet' ohne ersatz_ergebnis")
        # UP-08 1/2: Folgeteil und Summenfeld fuer ALLE Antwortformen (Rechnen, Luecke, Tabelle), Vorergebnisse aus allen
        # Formen (auch Zaehlergebnisse aus Luecken und Tabellen), ab 2 (0 und 1 sind zu haeufig)
        if an["form"] in ("rechnen", "luecke", "tabelle"):
            loes = re.sub(r"(?<=\d)[ \u00a0\u202f](?=\d{3}\b)", "", tx(t.get("loesung")))
            mit_ersatz = "ersatz_ergebnis" in an or "Falls Sie" in text or "ersatzwert" in t
            genutzt = [(n0, v0) for n0, v0 in vorerg
                       if (abs(v0) >= 2 or stellen(v0)) and re.search(zahl_rx(v0), loes) and not re.search(zahl_rx(v0), lage_n)]
            if not mit_ersatz:
                for n0, v0 in genutzt:
                    F["P12-781 A1/P12-782 A4 Ersatzwert Folgeteil"].append(f"{k} {n}: nutzt {komma(v0)} aus {n0}")
            summanden = sorted({n0 for n0, v0 in genutzt if summand(v0, loes)})
            if summanden:
                F["P12-781 A2 Doppelbewertung"].append(f"{k} {n}: Summe/Differenz mit Ergebnis aus {summanden}")
            vorerg += [(n, v1) for v1 in eigene_werte(an)]
        if an["form"] == "luecke" and vorgabe(text) is None:  # UP-08 5: "2,00" Tage als erste Loesung ohne Vorgabe
            for fd in an.get("felder", []):
                x = (fd.get("loesung") or [""])[0]
                if re.fullmatch(r"[+\-−]?\d+,0+(?:\s?\D.*)?", x) and not GELD_RX.search(x + " " + fd.get("name", "")):
                    F["P12-779 A4 Stellen in Zellen"].append(f"{k} {n}: {x} ganze Zahl mit Stellen ohne Vorgabe")
        if an["form"] == "tabelle":
            n_st = vorgabe(text)
            offene = [c for z in an["zeilen"] for c in z if isinstance(c, dict)]
            alle_zellen = [c["loesung"][0] if isinstance(c, dict) else str(c) for z in an["zeilen"] for c in z]
            for c in offene:
                lo = c["loesung"]
                for x in lo:
                    if n_st is None and x == lo[0] and re.fullmatch(r"[+\-−]?\d+,0+(?:\s?\D.*)?", x) and not GELD_RX.search(x + " " + " ".join(an["spalten"])):
                        F["P12-779 A4 Stellen in Zellen"].append(f"{k} {n}: {x} ganze Zahl mit Stellen ohne Vorgabe")
                    if n_st is not None:
                        z2 = re.sub(r"(?<=\d)[ \u00a0\u202f](?=\d{3}\b)", "", x)
                        z2 = z2.replace(".", "") if "," in z2 and "." in z2 else z2
                        mz = re.fullmatch(r"[+\-−]?\d+(?:[,.](\d+))?(?:\s?\D.*)?", z2)
                        if mz and len(mz.group(1) or "") != n_st:
                            F["P12-779 A4 Stellen in Zellen"].append(f"{k} {n}: {x}")
                    if re.fullmatch(r"[+\-−]?\d+,\d+", x) and x.replace(",", ".") not in lo and not re.fullmatch(r"\d{1,3},\d{3}", x):
                        F["P12-770 A5/P12-767 Komma+Punkt"].append(f"{k} {n}: {x}")
                for x in lo:
                    mt = re.fullmatch(r"(\d{1,3}(?:\.\d{3})+)(?:\s?\S+)?", x)
                    if mt and any(re.fullmatch(r"\d+[,.]\d+", y) and not re.fullmatch(r"\d{1,3}(?:\.\d{3})+", y) and abs(float(y.replace(",", ".")) * 1000 - int(mt.group(1).replace(".", ""))) < 1e-6
                                  for y in lo):
                        F["P12-773 A4 Tausender nicht als Dezimal"].append(f"{k} {n}: {x}")
                x0 = lo[0]
                if re.fullmatch(r"\d+,\d+|\d{2,}", x0) and len(x0) >= 3 and re.search(r"(?<![\d,.])" + re.escape(x0) + r"(?![\d]|,\d)", lage_n):
                    F["P12-771 A3 Ergebnis in Lage"].append(f"{k} {n}: Zelle {x0}")
                if ((re.fullmatch(r"\d+,\d+|\d{2,}", x0) and len(x0) >= 3 and re.search(r"(?<![\d,.])" + re.escape(x0) + r"(?![\d]|,\d)", andere(n)))
                        or (len(x0) >= 6 and not re.search(r"\d", x0) and x0 not in text and alle_zellen.count(x0) < 2
                            and re.search(r"(?<!\w)" + re.escape(x0) + r"(?!\w)", andere(n)))):
                    F["P12-778 A2a verraten"].append(f"{k} {n}: Zelle {x0}")
            for ci, sp in enumerate(an["spalten"]):
                werte = [z[ci]["loesung"][0].lower() for z in an["zeilen"] if ci < len(z) and isinstance(z[ci], dict)]
                if len(werte) >= 3 and len(set(werte)) == 1:
                    F["P12-778 A2d Trennschaerfe"].append(f"{k} {n}: Spalte {sp} nur '{werte[0]}'")
            for z in an["zeilen"]:
                if not any(isinstance(c, dict) for c in z) and not re.search(r"Beispiel", str(z[0])):
                    F["P12-781 A3 vorausgefuellte Zeilen"].append(f"{k} {n}: Zeile {z[0]}")
    # Doppelbewertung ueber Teile (P12-781 A2)
    hk = [(t["nr"], h["text"]) for t in au["teile"] for h in t.get("hinweise", [])]
    rechen = {t["nr"]: t["antwort"]["ergebnis"] for t in au["teile"] if t["antwort"]["form"] == "rechnen"}
    for nr, ht in hk:
        for n2, v2 in rechen.items():
            if n2 != nr and (abs(v2) >= 10 or stellen(v2)) and re.search(zahl_rx(v2), ht.replace(" ", " ")):
                F["P12-781 A2 Doppelbewertung"].append(f"{k} {nr}: Haekchen nennt Ergebnis {komma(v2)} aus {n2}")
    for i in range(len(hk)):
        for j in range(i + 1, len(hk)):
            (n1, t1), (n2, t2) = hk[i], hk[j]
            w1, w2 = _wortmenge(t1), _wortmenge(t2)
            if n1 != n2 and len(w1) >= 3 and len(w2) >= 3 and len(w1 & w2) / len(w1 | w2) >= 0.6:
                F["P12-781 A2 Doppelbewertung"].append(f"{k} {n1}/{n2}: fast gleiche Haekchen")
    sql_fallen(u, F)
    lage_geld = (tx(u.get("ausgangssituation")) + " " + tx(au.get("einleitung")) + " "  # UP-28 6: Code-Anlagen ausgenommen
                 + json.dumps([x for x in u.get("anlagen", []) if x.get("art") != "code"], ensure_ascii=False))
    geldtexte = [("Lage", lage_geld)] + [(t["nr"], tx(t.get("text")) + " " + tx(t.get("loesung")) + " "
                                     + tx((t.get("ersatzwert") or {}).get("text")) + " " + " ".join(h["text"] for h in t.get("hinweise", [])))
                                    for t in au["teile"]]
    for wo, gt in geldtexte:  # UP-17 (Nico 16:37 MEZ)
        for f in geld_betraege(gt):
            F["UP-17/UP-28 Geld und Zahlen"].append(f"{k} {wo}: {f}")
    for t in au["teile"]:  # UP-28 3: Loesungsformen von Geldfeldern
        an = t["antwort"]
        zellen = [(f.get("name", ""), f.get("loesung", [])) for f in an.get("felder", [])] if an["form"] == "luecke" else [
            (sp, z[i]["loesung"]) for z in an.get("zeilen", []) for i, sp in enumerate(an.get("spalten", [])) if i < len(z) and isinstance(z[i], dict)] if an["form"] == "tabelle" else []
        for name, lo in zellen:
            if not lo or not re.search(r"\bin (?:€|Euro\b|EUR\b)|\((?:in )?€\)", name) or (wert := zahl_von(lo[0])) is None:
                continue
            ganz, cent = f"{abs(wert):.2f}".split(".")
            vz = "-" if wert < 0 else ""
            punkt = re.sub(r"(?<=\d)(?=(\d{3})+$)", ".", ganz)
            soll = {vz + punkt + "," + cent, vz + ganz + "," + cent}
            if cent == "00":
                soll |= {vz + ganz, vz + punkt}
            soll |= {x + " €" for x in soll}
            fehlt = sorted(soll - {x.strip() for x in lo})
            if fehlt:
                F["UP-17/UP-28 Geld und Zahlen"].append(f"{k} {t['nr']}: {name}: Formen fehlen {fehlt}")
    for x in u.get("anlagen", []):  # UP-28 5: Tabellen mit "in €" im Titel
        if "in €" in (x.get("titel") or "") and x.get("art") == "tabelle":
            for z in x.get("zeilen", []):
                for c in z:
                    if isinstance(c, str) and re.fullmatch(r"-?[\d.]+(?:,\d+)?(?:\s?€)?", c.strip()) and not re.search(r",\d{2}(?:\s?€)?$", c.strip()):
                        F["UP-17/UP-28 Geld und Zahlen"].append(f"{k}: Anlage {x.get('nr')} Zelle {c} ohne zwei Stellen")
        if "in €" in (x.get("titel") or "") and x.get("art") == "datenbank":
            for tb in x.get("tabellen", []):
                for sp in tb.get("spalten", []):
                    if (str(sp.get("typ", "")).upper() in ("REAL", "INTEGER") and not sp.get("pk") and not sp.get("fk") and not sp.get("geld")
                            and not re.search(r"(?:^|_)id$|nr$|anzahl|menge", sp.get("name", ""), re.I)):
                        F["UP-17/UP-28 Geld und Zahlen"].append(f"{k}: Anlage {x.get('nr')} {tb.get('name')}.{sp.get('name')} ohne \"geld\": true (Titel in €)")
    for x in u.get("anlagen", []):  # P12-783 Frage 1, UP-08 5
        if x.get("art") == "datenbank":
            for tb in x.get("tabellen", []):
                for sp in tb.get("spalten", []):
                    if (GELD_SPALTE.search(sp.get("name", "")) and not re.search(r"(?:^|_)id$|^id_|nr$", sp.get("name", ""), re.I) and str(sp.get("typ", "")).upper() in ("REAL", "NUMERIC", "DECIMAL", "INTEGER")
                            and not sp.get("geld")):
                        F["P12-783 Frage 1 Geldspalten"].append(f"{k}: Anlage {x.get('nr')} {tb.get('name')}.{sp.get('name')}")


GESAMT = {}


def pruefe(alle, teil, von=None, bis=None):
    """Alle Regeln fuer die Aufgaben des Teils (wahlweise nur Herkunft von..bis); Rueckgabe Regel -> Liste der Funde."""
    F = {r: [] for r in REGELN}
    auswahl = [u for u in alle if (von is None or u.get("herkunft", -1) >= von) and (bis is None or u.get("herkunft", -1) <= bis)]
    for u in auswahl:
        aufgabe(u, teil, F)
    erg = {u["kennung"]: {t["antwort"]["ergebnis"] for t in u["aufgabe"]["teile"]
                          if t["antwort"]["form"] == "rechnen" and t["antwort"]["ergebnis"] not in (0, 1, 2, 3, 4, 5, 100)} for u in alle}
    gewaehlt = {u["kennung"] for u in auswahl}
    GESAMT[teil] = len(alle)
    for u in auswahl:
        for k2, e2 in erg.items():
            gleich = erg[u["kennung"]] & e2
            if k2 != u["kennung"] and len(gleich) >= 3:
                F["P12-775 A5/P12-781 A4 Themendoppel"].append(f"{u['kennung']} ~ {k2}: {sorted(gleich)}")
    for (a, b), worte in themen_paare(alle).items():
        if a in gewaehlt or b in gewaehlt:
            F["P12-775 A5/P12-781 A4 Themendoppel"].append(f"{a} ~ {b}: Thema {worte}")
    for (a, b), gruppen in mechanik_paare(alle).items():
        if a in gewaehlt or b in gewaehlt:
            F["UP-50 2/6 gleiche Mechanik"].append(f"{a} ~ {b}: {gruppen}")
    return F, len(auswahl)


def tabelle(F, anzahl, teil, ok, von=None, bis=None):
    """Markdown-Tabelle fuer die Meldung (P12-771 A1, P12-782 A2); Rueckgabe Zahl der offenen Funde."""
    geprueft = []
    for r in F:
        geprueft += [(r, f, ok[f]) for f in F[r] if f in ok]
        F[r] = [f for f in F[r] if f not in ok]
    bereich = f" {von}-{bis}" if von is not None else ""
    print(f"Skript-Pruefung {teil}{bereich} ({anzahl} Aufgaben, werkzeuge/u525/regeln.py)")
    print(f"Doppel-Regeln: jede gepruefte Aufgabe gegen alle {GESAMT.get(teil, '?')} Aufgaben der Datei (UP-50 Punkt 5)\n")
    print("| Regel | hart | Funde | von Hand geprueft | Skript |\n|---|---|---|---|---|")
    for r, (hart, s) in REGELN.items():
        print(f"| {r} | {'ja' if hart else 'nein'} | {len(F[r])} | {sum(1 for g in geprueft if g[0] == r)} | {s} |")
    for r, b in VON_HAND.items():
        print(f"| {r} | nein | - | von Hand | kein Skript: {b} |")
    if geprueft:
        print(f"\nVon Hand geprueft, kein Verstoss: {len(geprueft)}")
        for r, f, g in geprueft:
            print(f"- {r}: {f} ({g})")
    offen = [(r, f) for r in F for f in F[r]]
    if offen:
        print("\nFunde:")
        for r, f in offen:
            print(f"- {r}: {f}")
    return len(offen)
