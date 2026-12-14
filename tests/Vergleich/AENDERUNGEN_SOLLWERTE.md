# Änderungen der Sollwerte (tests/Vergleich)

Seit der Welle Sammelliste 217 (Weisung P12-14, Nico 05.11.2026 20:52 MEZ, Antworten 1a 2a 3a 4a 5a) sind die Dateien in `tests/Vergleich/` feste Sollwerte „Stand C# A 0.41.1“ (main 71de14c). Die CI erzeugt sie nicht mehr aus der Python-Linie v0.63.2, sondern prüft sie über `SOLLWERTE.sha256` (Test `SollwerteTests`, Job `sollwerte`).

Regeln:
- Ein Sollwert ändert sich nur mit Nicos Freigabe (Frage in einer Meldung mit vorher/nachher und Grund, Antwort als Weisung).
- Jede Änderung bekommt hier einen Abschnitt `## Nr. <n>` (fortlaufend, ohne Lücke); die Zeile `# Aenderung: <n>` in `SOLLWERTE.sha256` ist gleich der höchsten Nummer hier, sonst ist `SollwerteTests` rot.
- `SOLLWERTE.sha256` wird nur mit `python3 -I werkzeuge/vergleich/sollwerte.py schreiben <n>` geschrieben, nie von Hand.
- Die Nummern 1 bis 11 sind die früheren „festen Ausnahmen von Python“. Ihre Vergleichsdateien zeigen weiter das Verhalten von Python v0.63.2; das C#-Verhalten prüft jeweils der genannte Test (Nico 2a). Sie sind erledigt.

## Nr. 1
- Was: Gerätename nur „PC“ oder „Handy“, kein Rechnername (Sammelliste 24b).
- Freigabe: Weisung P11-10 (FW5a). Test: `GeraetetexteTests.Geraet_OhneRechnername_AusnahmeVonPython`, `Phase11FW5bTests.Hilfe_GeraetOhneRechnernamen_FesteAusnahmeUeberPaare`.

## Nr. 2
- Was: Kalender „Lerntage“ zählt Tage mit Rechen-Trainer mit (Sammelliste 33a).
- Freigabe: Weisung P11-10 (FW5a). Test: `TrainerSpeichernTests.DashboardUndFortschrittZaehlenMit`.

## Nr. 3
- Was: Exec-Zeile der Linux-Verknüpfung maskiert `\` und `%` nach der Desktop-Entry-Spezifikation (Sammelliste 76a).
- Freigabe: Weisung P11-10 (FW5a). Test: `VerknuepfungTests.ExecZeileMaskiert_AusnahmeVonPython`.

## Nr. 4
- Was: Sicherheitskopie bei gesperrter `einstellungen.json` ohne erfundenes Tagesziel (Sammelliste 67).
- Freigabe: Weisung P11-8 (FW3). Test: `WiederherstellungTests.KopieOhneErfundenesTagesziel`.

## Nr. 5
- Was: Sicherung ohne Tagesziel lässt beim Ersetzen das eigene Tagesziel stehen (Sammelliste 189).
- Freigabe: Weisung P11-9 (FW4). Test: `WiederherstellungTests.SicherungOhneTageszielBehaeltEigenes`.

## Nr. 6
- Was: Gleichnamige Geräte zählen in der Stadt-Uhr als ein Gerät (Sammelliste 118b).
- Freigabe: Weisungen P11-15/P11-16 (FW8). Test: `SpielAbgleichTests.TagesuhrGleichnamigeGeraeteSindEinGeraet_Ausnahme`.

## Nr. 7
- Was: Ergebniskasten des Rechners nur in der Anzeige: große Zahl nie zerteilt, Einheit bei der Zahl (FW7, Sammelliste 41/43); `Zeilen.Kasten` bleibt wie Python (G24).
- Freigabe: Weisungen P11-13/P11-14 (FW7). Test: `ZeilenAnzeigeTests` (Tests `…_AusnahmeVonPython`).

## Nr. 8
- Was: Dashboard zählt bei AE/DPA/DV nur die Sicht der Fachrichtung, SI wie Python (Sammelliste 169b).
- Freigabe: Weisung P11-11 (FW5b). Test: `Phase11FW5bTests`.

## Nr. 9
- Was: Bereinigung alter Fehlbuchungen aus AE/DPA/DV-Klausuren mit Kopie `vor_bereinigung_*` (Sammelliste 186b).
- Freigabe: Weisung P11-11 (FW5b). Test: `Phase11FW5bTests`.

## Nr. 10
- Was: Firmen-Tafel ohne Reiter „kredite“, Kredite nur am Bankschalter (Phase 12, P12-3); G47 und `Betrieb.Reiter` bleiben wie Python.
- Freigabe: Plan Phase 12 (Weisung P12-5, Nico 1a). Test: `SpielSpielweltTests.Firma_ReiterOhneKredite_AusnahmeVonPython`.

## Nr. 11
- Was: Der alte Kleiderschrank (340 €) steht in keinem Laden mehr, dafür die vier neuen Schränke im Möbelhaus (Phase 12 Welle 1, Nico 4a).
- Freigabe: Plan Phase 12 (Weisung P12-5). Test: `SpielGeschaefteTests.InhaltOhneFehler`.

## Nr. 12
- Was: Start der festen Sollwerte (Welle Sammelliste 217). Neu `quiz_python.json` (Fragetexte von `fisi_core.QUIZ_QUESTIONS` v0.63.2, einmalig mit `werkzeuge/vergleich/erzeuge_quiz_python.py` erzeugt); `pruefe_lerninhalte.py` (G52) liest sie statt der Python-Linie und erzeugt `lerninhalte_pruefung.json` bytegleich. Kein Sollwert hat sich im Inhalt geändert.
- Freigabe: Weisung P12-14 (Nico 05.11.2026 20:52 MEZ, 1a 2a 3a 4a 5a). Test: `SollwerteTests`.

## Nr. 13
- Was: Neu geschützt die Stadt-Fassungen in `inhalte_csharp/spiel/stadtbau/` (Phase 13 Welle 1 „Stadt aus Daten“): `stadt1_fassung0.fistadt` (Stadt 1 bis A 0.41.1: Karte aus `inhalte/spiel/orte.json`, `stadt.json`, `innenraeume.json` unverändert, dazu die 22 Laternenplätze und das Beet, die vorher fest im Programm standen) und `aktiv.json` (Stadt 1 → Fassung 0). Vorher: keine Datei, die Szene kam aus den drei Dateien und den festen Werten. Nachher: das Spiel zeichnet aus der Fassung; Szene-Prüfsumme in allen Jahres- und Festzeiten, alle Innenräume und alle Fingerabdrücke unverändert. Kein bisheriger Sollwert hat sich geändert.
- Freigabe: Plan Phase 13 (Weisung P12-16, Nico 05.11.2026 22:22 MEZ, 1a 2a 3a 4a 5a). Test: `StadtbauFassungTests`.

## Nr. 14
- Was: G52 `lerninhalte_pruefung.json` nach der SI-Inhalte-Welle A 0.53.0 (1 019 Karteikarten und 1 561 Prüfungsfragen für Systemintegration, angehängt in `inhalte_csharp/lernen/`). Vorher: Sicht SI 1 565 Karteikarten und 2 174 Prüfungsfragen. Nachher: 2 584 und 3 735 (gleich AE, DPA und DV). Sonst keine Zeile geändert; `inhalte/` unverändert.
- Freigabe: Weisung P12-97 (Nico: „Erweitere bitte den Aufgaben Pool für Fisis so das sie genau so viele Aufgaben haben wie die anderen Fachinformatiker“, gilt als Freigabe der Sollwert-Änderung Nr. 14). Test: `SollwerteTests`, `LerninhalteTests`.

## Nr. 15
- Was: `inhalte_csharp/spiel/stadtbau/aktiv.json` bekommt eine Formatnummer (Engine festigen Stufe 2 Teil 1, Sammelliste 286). Vorher: `{"_hinweis": [...], "stadt1": 0}` ohne Formatnummer; ein späteres Programm hätte eine neuere Fassung dieser Datei nicht als neuer erkannt. Nachher: zusätzlich die Zeile `"format": 1` vor `"stadt1"`; Stadt 1 gilt weiter mit Fassung 0. Das Spiel liest eine Datei ohne Feld als Format 1 (Dateien bis A 0.62.0 bleiben lesbar, echte Testdatei `tests/Stadtbau.Tests/Testdaten/aktiv_A0.62.0.json`), eine größere Nummer ist ein klarer Fehler. Fassung 0, Szene, Fingerabdrücke und alle anderen Sollwerte unverändert. Gleich dazu (kein Sollwert) bekommt `katalog_verbaut.json` die Nummer über `werkzeuge/stadtbau/verbaut.py`.
- Freigabe: Weisung P12-176 (Chat Frage 2 = a aus Meldung P12-106; bauen frei, gemergt erst nach Nicos OK, Frage in Meldung P12-107). Test: `SollwerteTests`, `EngineFormateTests.AktivJson_NeuereNummerFehler_EchteDateiOhneNummerLesbar`, `StadtbauFassungTests.AktivNenntFassung0`.

## Nr. 16
- Was: Stadt 1 von Nico wird im Spiel eingebaut (W4b). `inhalte_csharp/spiel/stadtbau/aktiv.json`: vorher `"stadt1": 0`, nachher `"stadt1": 1`. Neu dazu die Datei `inhalte_csharp/spiel/stadtbau/stadt1_fassung1.fistadt` = Nicos Stadt-Datei (`fi-fehlerberichte` main 2c9be3e, `stadtbau/2026-11-13_064738_PC_S0.47.0.fistadt`, Kopie `tests/Stadtbau.Tests/Testdaten/nico/stadt1_S0.47.0.fistadt`) mit dem Kopf Stadt `stadt1`, Fassung 1, Grundlage 0 und der Uhr 1 Minute je Schritt (vorher 2, Nico Frage 2 = a); alles andere bytegleich zu Nicos Datei. Fassung 0 (`stadt1_fassung0.fistadt`) bleibt unverändert liegen und ist weiter die Grundlage des Werkzeugs; Fingerabdrücke, Szene-Sollwerte der Fassung 0 und alte Spielstände unverändert (jede Weg-Zeile trägt ihre Minuten).
- Freigabe: Weisung P12-228 (Nico 13.11.2026 06:53 MEZ, Antworten 1 und 2 = a); gemergt erst nach Nicos OK (Frage in Meldung P12-130). Test: `SollwerteTests`, `StadtbauFassungTests.AktivNenntFassung1_Fassung0BleibtDaneben`, `StadtbauFassung1Tests`.

## Nr. 17
- Was: Stadt 1 von Nico in Fassung 2 (Patch A 0.75.2). `inhalte_csharp/spiel/stadtbau/aktiv.json`: vorher `"stadt1": 1`, nachher `"stadt1": 2`. Neu dazu die Datei `inhalte_csharp/spiel/stadtbau/stadt1_fassung2.fistadt` = Nicos Stadt-Datei (`fi-fehlerberichte` main c08f44d, `stadtbau/2026-11-14_182607_PC_S0.53.1.fistadt`, Kopie `tests/Stadtbau.Tests/Testdaten/nico/stadt1_S0.53.1.fistadt`) mit dem Kopf Stadt `stadt1`, Fassung 2, Grundlage 0 (Nicos Datei trug Fassung 1, Grundlage 0; Grundlage bleibt 0 wie bei Fassung 1, sonst lehnt das Werkzeug die Datei als fremd ab) und neu gerechneter Prüfsumme; alles andere bytegleich zu Nicos Datei (Uhr schon 1 Minute je Schritt). Fassung 0 und Fassung 1 bleiben unverändert liegen; Fingerabdrücke und alte Spielstände unverändert.
- Freigabe: Weisung P12-263 (Nico 14.11.2026, „Das ist die Stadt 1. Version 2.“); gemergt erst nach Nicos OK (Meldung P12-153). Test: `SollwerteTests`, `StadtbauFassungTests`, `StadtbauFassung2Tests`.

## Nr. 18
- Was: G52 `tests/Vergleich/lerninhalte_pruefung.json` (Welle W3 Prüfung im echten Format, A 0.79.0). Vorher gab es in G52 keinen Schlüssel für die Prüfungssätze; nachher steht dort der neue Schlüssel `pruefungssaetze` (Format, Fehlerliste, je Satz Fachrichtung, Bereich, Firma, Punkte und Teile je Aufgabe, Arten der Anlagen, Antwortformen, Operatoren, Punkte selbst/Programm; dazu je Fachrichtung die Sicht AP1/Bereich 1/Bereich 2), unabhängig in Python gerechnet von `werkzeuge/vergleich/pruefe_lerninhalte.py`. Inhalt: in `inhalte_csharp/lernen/pruefungssaetze.json` 15 neue Sätze nur angehängt (AP1 `alle_ap1_02` bis `06`, Konzeption `si_b1_02` bis `06`, Netzwerke `si_b2_01` bis `05`), die beiden Probesätze unverändert. Alle anderen Schlüssel von G52 unverändert.
- Freigabe: gehört zur Inhalte-Freigabe der 15 Sätze durch Nico (Weisung P12-267, Meldung P12-157); gemergt erst nach Nicos OK. Test: `SollwerteTests`, `EchtInhalteW3Tests` (G52 gleich der C#-Ladeprüfung, Gegenprobe mit verdorbenem Satz).

## Nr. 19
- Was: G52 `tests/Vergleich/lerninhalte_pruefung.json` (Prüfung im echten Format für AE, A 0.84.0). Im Schlüssel `pruefungssaetze` kommen unter `saetze` die 10 neuen Sätze hinzu (`ae_b1_01` bis `05` Planen eines Softwareproduktes, `ae_b2_01` bis `05` Entwicklung und Umsetzung von Algorithmen, nur angehängt in `inhalte_csharp/lernen/pruefungssaetze.json`), und die Sicht der Fachrichtung `ae` nennt sie unter `b1` und `b2` (vorher leer = Platzhalter). Vorher/nachher: die 17 bisherigen Sätze, die Sichten `si`, `dpa`, `dv`, die AP1-Sicht von `ae`, die Fehlerliste (leer) und alle anderen Schlüssel von G52 sind gleich, unabhängig in Python gerechnet von `werkzeuge/vergleich/pruefe_lerninhalte.py`.
- Freigabe: gehört zur Inhalte-Freigabe der 10 Sätze durch Nico (Weisung P12-285, Meldung P12-170); gemergt erst nach Nicos OK. Test: `SollwerteTests`, `EchtInhalteW3Tests` (G52 gleich der C#-Ladeprüfung, Gegenprobe mit verdorbenem Satz), `EchtInhalteAeTests`.

## Nr. 20
- Was: G52 `tests/Vergleich/lerninhalte_pruefung.json` (Prüfung im echten Format für DPA, A 0.85.0). Im Schlüssel `pruefungssaetze` kommen unter `saetze` die 10 neuen Sätze hinzu (`dpa_b1_01` bis `05` Durchführen einer Prozessanalyse, `dpa_b2_01` bis `05` Sicherstellen der Datenqualität, nur angehängt in `inhalte_csharp/lernen/pruefungssaetze.json`), und die Sicht der Fachrichtung `dpa` nennt sie unter `b1` und `b2` (vorher leer = Platzhalter). Vorher/nachher: die 27 bisherigen Sätze, die Sichten `si`, `ae`, `dv`, die AP1-Sicht von `dpa`, die Fehlerliste (leer) und alle anderen Schlüssel von G52 sind gleich, unabhängig in Python gerechnet von `werkzeuge/vergleich/pruefe_lerninhalte.py`.
- Freigabe: gehört zur Inhalte-Freigabe der 10 Sätze durch Nico (Weisung P12-291, Meldung P12-173); gemergt erst nach Nicos OK. Test: `SollwerteTests`, `EchtInhalteW3Tests` (G52 gleich der C#-Ladeprüfung, Gegenprobe mit verdorbenem Satz), `EchtInhalteDpaTests`.

## Nr. 21
- Was: G52 `tests/Vergleich/lerninhalte_pruefung.json` (Prüfung im echten Format für DV, A 0.86.0). Im Schlüssel `pruefungssaetze` kommen unter `saetze` die 10 neuen Sätze hinzu (`dv_b1_01` bis `05` Diagnose und Störungsbeseitigung in vernetzten Systemen, `dv_b2_01` bis `05` Betrieb und Erweiterung von vernetzten Systemen, nur angehängt in `inhalte_csharp/lernen/pruefungssaetze.json`), und die Sicht der Fachrichtung `dv` nennt sie unter `b1` und `b2` (vorher leer = Platzhalter). Vorher/nachher: die 37 bisherigen Sätze, die Sichten `si`, `ae`, `dpa`, die AP1-Sicht von `dv`, die Fehlerliste (leer) und alle anderen Schlüssel von G52 sind gleich, unabhängig in Python gerechnet von `werkzeuge/vergleich/pruefe_lerninhalte.py`. Danach zeigt keine Fachrichtung mehr den Platzhalter.
- Freigabe: gehört zur Inhalte-Freigabe der 10 Sätze durch Nico (Weisung P12-292, Meldung P12-174); gemergt erst nach Nicos OK. Test: `SollwerteTests`, `EchtInhalteW3Tests` (G52 gleich der C#-Ladeprüfung, Gegenprobe mit verdorbenem Satz), `EchtInhalteDvTests`.

## Nr. 22
- Was: G52 `tests/Vergleich/lerninhalte_pruefung.json` (AE-Satzpaare, A 0.94.0). Im Schlüssel `pruefungssaetze` steht `format` 3 statt 2; unter `saetze` kommen die 10 neuen Sätze hinzu (`ae_b1_06` bis `10` Planen eines Softwareproduktes, `ae_b2_06` bis `10` Entwicklung und Umsetzung von Algorithmen, je Satz mit `aufbau` „paar“ und `gebiete`, nur angehängt in `inhalte_csharp/lernen/pruefungssaetze.json`); neuer Schlüssel `ausgeschlossen` nennt die 10 alten AE-Sätze `ae_b1_01` bis `ae_b2_05` (Einträge in `inhalte_csharp/lernen/ausschluss.json` mit Stelle und Kennung), und die Sicht der Fachrichtung `ae` nennt unter `b1` und `b2` nur noch die neuen Sätze (vorher `ae_b1_01` bis `05` und `ae_b2_01` bis `05`). Vorher/nachher: die 47 bisherigen Sätze, die Sichten `si`, `dpa`, `dv`, die AP1-Sicht von `ae`, die Fehlerliste (leer) und alle anderen Schlüssel von G52 sind gleich, unabhängig in Python gerechnet von `werkzeuge/vergleich/pruefe_lerninhalte.py`.
- Freigabe: gehört zur Inhalte-Freigabe der 10 Sätze durch Nico (Weisung P12-304, Meldung P12-186); gemergt erst nach Nicos OK. Test: `SollwerteTests`, `EchtInhalteW3Tests` (G52 gleich der C#-Ladeprüfung, Gegenprobe mit verdorbenem Satzpaar), `EchtInhalteAePaareTests`.

## Nr. 23
- Was: Sieben C#-Sollwerte der Spiel-Erzeuger auf den breiten Grundrissen (Welle A 1.2.0, Flure wirklich breiter: Diele 1,32 m, Flure mindestens 1,80 m, Türen mindestens 0,90 m; Daten `inhalte_csharp/spiel/grundrisse_breit.json`). Nachgerechnet mit den eingefrorenen Erzeugern `werkzeuge/vergleich/erzeuge_spiel_*.py` auf einer Kopie der Python-Linie v0.63.2, in die `werkzeuge/vergleich/breite_grundrisse_python.py` die breiten Grundrisse einsetzt (Probe vorher: dieselben Erzeuger ohne Einsetzen geben alle 17 Spiel-Dateien byte-gleich wieder). Alle übrigen Spiel-Dateien und der Fingerabdruck (G43 f2b59ce8) bleiben byte-gleich.
  - `spiel_inhalte.json` (G42): 33 Stellen; die Prüfsummen von `gebaeude`, `kollegen`, `kunden`, `wohnungen`, `firma` und `aufgaben` sowie von 27 Aufträgen mit einer Stelle im Raum (z. B. Auftrag `diagnose-automat-ssd`: `stelle` [4.9, 10.5] → [4.9, 11.1]).
  - `spiel_pruefung.json` (G42 Teil Prüfung): 1 Stelle; Fall „Start-Einrichtung Tuer“: vorher „Matratze passt hier nicht hin: Es muss ganz in einem Raum stehen.“, nachher „Matratze würde eine Tür versperren.“
  - `spiel_aktionen.json` (G44 Aktionen): 22 518 Stellen; die gespielten Läufe stellen Möbel im breiten Grundriss (Lauf 1: 615 → 609 Ereignisse, z. B. Start-Matratze y 0,25 → 0,5).
  - `spiel_firma.json` (G47): 989 Stellen; Grundrisse der Firmen- und Filialstufen (z. B. Filiale, Flur-Deko y 5,35 → 5,85).
  - `spiel_neuaufbau.json` (G44): 3 Stellen; Protokoll „lang“, Prüfsummen der vorbereiteten Aufträge in drei Ständen (Stellen im breiten Büro).
  - `spiel_orte.json` (G49): 37 246 Stellen; Grundrisse, Personen und Texte der Orte (z. B. Wohnung, Fenster y 10 → 10,7).
  - `spiel_wege.json` (G48 Wege): 123 260 Stellen; Raster, Punkte und Wege (z. B. Büro, freie Rasterpunkte 3 310 → 3 781).
- Grund: Nico wählt Weg B „Neue Grundrisse als Daten“ (21.11.2026 11:28 MEZ, Weisung P12-334) und „Ja, mit Sollwert Nr. 23“ (21.11.2026 15:29 MEZ, Weisung P12-335): die C#-Sollwerte prüfen die Inhalte, wie Spiel und Werkzeug sie wirklich lesen.
- Freigabe: Weisungen P12-334 und P12-335 (Nico), Sprachregel C#-Sollwerte P12-336; gemergt erst nach Nicos OK (Meldung P12-208). Test: `SollwerteTests`, `SpielInhaltTests`, `SpielPruefungTests`, `SpielAktionenTests`, `SpielFirmaTests`, `SpielNeuaufbauTests`, `SpielOrteTests`, `SpielWegeTests` (auf `SpielInhaltTests.Inhalt` mit breiten Grundrissen), Gegenprobe `SollwerteNr23Tests` (mit den alten, schmalen Grundrissen rot).

## Nr. 24
- Was: G52 `tests/Vergleich/lerninhalte_pruefung.json` (Prüfung echt W1, A 1.8.0). Im Schlüssel `pruefungssaetze` steht `format` 4 statt 3; fünf AE-Sätze haben eine neue Fassung (`"fassung": 2`, ganzer Satz noch einmal hinten angehängt in `inhalte_csharp/lernen/pruefungssaetze.json`, die alte Fassung bleibt bytegleich), je Satz neu der Schlüssel `fassung` 2 und geänderte Zählwerte: `ae_b1_06` (4a Use-Case-Diagramm statt Stakeholder-Tabelle: `formen` zeichnen 1 → 2, zeilen 12 → 11, `operatoren` ergaenzen 4 → 3, neu zeichnen 1, `gebiete.diagramm` 25 → 31), `ae_b1_07` (2c Klassendiagramm im Baukasten: zeichnen 1 → 2, zeilen 11 → 10), `ae_b1_08` (3a: zeichnen 1 → 2, zeilen 13 → 12), `ae_b1_09` (2c: zeichnen 1 → 2, zeilen 11 → 10), `ae_b1_10` (1b Use-Case-Diagramm statt Zuordnungstabelle: tabelle 2 → 1, neu zeichnen 1, ergaenzen 3 → 2, zeichnen 1 → 2, `gebiete.diagramm` 24 → 30, `punkte_selbst` 85 → 91, `punkte_programm` 15 → 9). Vorher/nachher: alle anderen Sätze, die Sichten, `ausgeschlossen`, die Fehlerliste (leer) und alle anderen Schlüssel von G52 sind gleich, unabhängig in Python gerechnet von `werkzeuge/vergleich/pruefe_lerninhalte.py` (dort neu die Regel der Fassung: ab Format 4, Kennung doppelt nur mit höherer Fassung, die höhere ersetzt die vorige an ihrer Stelle).
- Grund: Weisung P12-371 (Nico 24.11.2026, Plan P12-232 Antworten 1a bis 5a: Klassen- und Use-Case-Diagramm im Baukasten, fünf neue AE-Fassungen) und Weisung P12-372 (Chat: Frage 1 = a mit Bedingung, E1 neue Fassung mit `"fassung": 2`, Format 4).
- Freigabe: gehört zur Inhalte-Freigabe der fünf Fassungen durch Chat (Dauerregel Nico 24.11.2026 23:06, Anlage `anlagen/P12-239_W1_AE_Fassungen.md`); gemergt erst nach Freigabe. Test: `SollwerteTests`, `EchtInhalteW3Tests` (G52 gleich der C#-Ladeprüfung, Gegenproben mit verdorbenem Satz und verdorbener neuer Fassung), `EchtW1BaukastenTests`.

## Nr. 25
- Was: G52 `tests/Vergleich/lerninhalte_pruefung.json` (Prüfung echt W2 Struktogramm, A 1.12.0). Im Schlüssel `pruefungssaetze` steht `format` 5 statt 4; ein AE-Satz hat eine neue Fassung (`"fassung": 2`, ganzer Satz noch einmal hinten angehängt in `inhalte_csharp/lernen/pruefungssaetze.json`, die alte Fassung bleibt bytegleich), neu der Schlüssel `fassung` 2 und geänderte Zählwerte: `ae_b2_08` (2b Struktogramm im Baukasten: neu zeichnen 1, zeilen 13 → 12). Punkte, Operatoren, Gebiete und `punkte_selbst` bleiben gleich (zeilen und zeichnen bewertet man beide selbst). Vorher/nachher: alle anderen Sätze (auch `ae_b2_02`), die Sichten, `ausgeschlossen`, die Fehlerliste (leer) und alle anderen Schlüssel von G52 sind gleich, unabhängig in Python gerechnet von `werkzeuge/vergleich/pruefe_lerninhalte.py` (unverändert).
- Grund: Weisung P12-390 (Chat: Kurzplan P12-250 Prüfung echt W2, Antworten alle a, Auflagen A–H; Struktogramm als Baukasten mit sieben Bausteinen; E1 neue Fassung mit `"fassung": 2` wie in W1, Format 5). Weisung P12-393 (Nico 26.11.2026, Frage 1 = b): die zuerst mit angehängte Fassung von `ae_b2_02` 2a kam wieder heraus, weil `ae_b2_02` seit A 0.94.0 über `ausschluss.json` ausgeschlossen ist und in der App nie zu sehen war.
- Freigabe: Bild-OK Nico 26.11.2026 06:37 MEZ (Weisung P12-393, Merge und Release nach neuem grünen Lauf freigegeben). Test: `SollwerteTests`, `EchtInhalteW3Tests` (G52 gleich der C#-Ladeprüfung), `EchtStruktogrammTests`.

## Nr. 26
- Was: G9 `tests/Vergleich/beschriftungen.json` (Prüfungsbereich W1 Variante B, A 1.15.0), nur die Abschnitte `seitenleiste_pc`, `navigation_handy` und `lernen`; `navigation_pc` und alle anderen Abschnitte bleiben gleich (Seitenkatalog unverändert).
  - `seitenleiste_pc`: `logo` und `texte` gleich; neu `zeilen` je Fachrichtung (si, ae, dpa, dv) wie das Deckblatt: Start, Gruppe „ABSCHLUSSPRÜFUNG <Kürzel>“, Teil 1 · AP1, Teil 2 · AP2 mit den drei Bereichen der Fachrichtung (FISI Konzeption und Administration, Analyse und Entwicklung von Netzwerken; FIAE, FIDP, FIDV ihre Bereiche) und Abschlussprojekt, Gruppe LERNEN (Karteikarten, Notizblock, Rechner), Gruppe SONSTIGES (Spiel, Fortschritt); neu `unten` (Hilfe, Optionen) und `gruppen` (Muster der drei Gruppenköpfe). Vorher gab es diese Liste nicht im Sollwert (Leiste aus `navigation_pc`).
  - `navigation_handy`: vorher Start, Lernen, Rechner, Spiel, Fortschritt, Optionen; nachher Start, Teil 1, Teil 2, Lernen, Spiel, Mehr (Symbole ZIFFER_1, ZIFFER_2, EDIT_NOTE_ROUNDED, MEHR).
  - `lernen`: `kopf` gleich; `eintraege` vorher Karteikarten, Prüfungstrainer, AP1-Szenarien, AP2-Szenarien, Testprojekte, Mein Projekt, Notizblock; nachher Karteikarten, Notizblock, Rechner (Prüfungstrainer, Szenarien und Projekt erreicht man jetzt über Teil 1 und Teil 2); neu `mehr` (Kopf „MEHR · ÜBERSICHT“, Fortschritt, Optionen, Hilfe und die ganze Liste AP2-Szenarien, damit sie am Handy in zwei Klicks erreichbar bleibt) für den Knopf „Mehr“ am Handy.
- Grund: Weisung P12-406 (Nico, Antworten 1a bis 5a zum Kurzplan P12-261: Seitenleiste wie das Deckblatt plus LERNEN und SONSTIGES, Leiste am Handy Start, Teil 1, Teil 2, Lernen, Spiel, Mehr) und Weisung P12-407 (Chat: Sollwert-Änderung Nr. 26 nur für diese Abschnitte erlaubt).
- Freigabe: Weisung P12-406 (Nico) mit P12-407; gemergt erst nach Nicos Bild-OK (Meldung P12-262). Test: `SollwerteTests`, `BeschriftungenTests` (Leiste, Handy-Leiste, Lernen und Mehr gleich dem Programm), `SeitenleisteOptionenTests`, `PruefungsteileTests` (Deckblatt je Fachrichtung, jede bisherige Seite in höchstens zwei Klicks, Gegenprobe).

## Nr. 27
- Was: G9 `tests/Vergleich/beschriftungen.json` (Reiter B und Symbole Satz 3, A 1.17.0), nur die Abschnitte `navigation_handy`, `seitenleiste_pc`, `kopfleiste_handy` und `lernen`; alle anderen Abschnitte bleiben gleich.
  - `navigation_handy`: vorher Start, Teil 1, Teil 2, Lernen, Spiel, Mehr; nachher Start, Prüfung, Lernen, Spiel, Mehr (neue Kennung `pruefung`; Symbole aus Satz 3: START, PRUEFUNG, LERNEN, SPIEL, MEHR).
  - `seitenleiste_pc`: `zeilen` je Fachrichtung vorher Start, Gruppe „ABSCHLUSSPRÜFUNG <Kürzel>“, Teil 1 · AP1, Teil 2 · AP2 mit Bereichen und Abschlussprojekt, Gruppe LERNEN, Gruppe SONSTIGES; nachher Start, Gruppe „ABSCHLUSSPRÜFUNG <Kürzel>“, Hauptpunkt Prüfung mit den Unterpunkten AP1, AP2, den drei Bereichen der Fachrichtung und Abschlussprojekt, Hauptpunkt Lernen mit Karteikarten, Notizblock, Rechner, dann Spiel und Fortschritt. `gruppen` nur noch „ABSCHLUSSPRÜFUNG %s“ (LERNEN und SONSTIGES sind jetzt Hauptpunkte). Neu `symbole` (Symbol je Hauptpunkt: dashboard START, pruefung PRUEFUNG, learn LERNEN, game SPIEL, progress FORTSCHRITT, help HILFE, settings OPTIONEN, mehr MEHR, beenden BEENDEN). `logo`, `texte` und `unten` gleich.
  - `kopfleiste_handy`: Symbol des Knopfs Hilfe vorher HELP_OUTLINE_ROUNDED, nachher HILFE (Wegweiser aus Satz 3); Titel und Lupe gleich.
  - `lernen`: in `mehr` der Satz zur Liste AP2-Szenarien „… aus allen Bereichen von Teil 2“ → „… von AP2“; dazu (Weisung P12-432, Nico 2b) hinten angehängt die Einträge „Testprojekte“ (`testproject`) und „Mein Projekt“ (`abschluss`), damit beide am Handy wieder in zwei Klicks erreichbar sind; alles andere gleich.
  - Startseite, Feld „Deine Abschlussprüfung“ (Weisung P12-432, Nico Frage 3 „jetzt mit beheben“): „TEIL 1 · AP1 · 20 %“ → „AP1 · 20 %“, „TEIL 2 · AP2 · 80 %“ → „AP2 · 80 %“. Diese Texte stehen in keiner Sollwert-Datei (nur `Pruefungsteile.StartTeil1/2`), darum ändert sich dafür keine Prüfsumme.
- Grund: Weisung P12-430 (Nico: Reiter B aus P12-268 und Symbole Satz 3 aus P12-271/272, Start = Sonnenaufgang; Sollwert-Änderung Nr. 27 für diese Beschriftungen freigegeben) und Weisung P12-432 (Nico 27.11.2026 11:21 MEZ: 2b, 3 jetzt).
- Freigabe: Weisung P12-430 (Nico); gemergt erst nach Nicos Bild-OK (Meldung P12-273). Test: `SollwerteTests`, `BeschriftungenTests` (Leiste, Handy-Leiste, Symbole und Mehr gleich dem Programm), `SeitenleisteOptionenTests.UntereLeisteWieNico`, `PruefungsteileTests` (Klickwege, Segment AP1/AP2), `SymbolSatzTests`.

## Nr. 28
- Was: L0 Aufräumen (A 1.18.0): Altbestand gelöscht, Python-Zuordnungen weg. Zwei Dateien ändern sich, drei freigegebene bleiben gleich.
  - G1 `tests/Vergleich/inhalte.json`: der Eintrag `umbenennungen.json` (56 alte Fragetexte, 3 Einträge) fällt weg, weil die Datei `inhalte/umbenennungen.json` gelöscht ist (Nico 2b). Die alten Fragetexte stehen nur noch in `src/Lernplattform.Core/Daten/alte_fragetexte.json` (gleicher Aufbau, nur für das einmalige Umschreiben des Lernstands beim Start, Weisung P12-437 1a). Alle anderen Einträge gleich.
  - G52 `tests/Vergleich/lerninhalte_pruefung.json`: (1) Fall `quiz_alter_text`: Meldung „… steht als alter Text in umbenennungen.json“ → „… in alte_fragetexte.json“. (2) `pruefungssaetze.ausgeschlossen`: vorher die 10 alten FIAE-Sätze `ae_b1_01`…`ae_b1_05`, `ae_b2_01`…`ae_b2_05`, nachher leer (`ausschluss.json` gibt es nicht mehr). (3) `pruefungssaetze.saetze`: diese 10 Sätze fallen weg; die Reihenfolge der übrigen folgt der Datei (FIAE: `ae_b2_06`, `ae_b2_07`, `ae_b2_09`, `ae_b2_10`, `ae_b1_06`…`ae_b1_10`, `ae_b2_08`, weil die älteren Fassungen gelöscht sind und die neuen allein hinten stehen); Inhalt je Satz gleich. (4) `sichten` (Karten, Fragen, Sätze je Fachrichtung) unverändert; die Sätze einer Sicht stehen jetzt nach Kennung geordnet, das ist genau die Reihenfolge davor.
  - `tests/Vergleich/uebernahme.json`, `tests/Vergleich/spiel_uebernahme.json`, `tests/Vergleich/rahmenplan_vorab.json`: freigegeben, aber unverändert (die Fälle der alten Python-Datenbank prüft C# nicht mehr; die Datei bleibt als Sollwert stehen).
- Grund: Weisung P12-424 (Nico 1b 2b 3a 4a 5a, Plan Meldung P12-269) und P12-436/P12-437: neue Fassung ersetzt die alte sofort (Löschliste `inhalte_csharp/lernen/geloescht.json`), `umbenennungen.json` und die Übernahme aus der alten Python-Datenbank entfallen.
- Freigabe: Weisung P12-424 (Nico, Sollwert-Änderung Nr. 28 für G1, G52, uebernahme.json, spiel_uebernahme.json, rahmenplan_vorab.json). Test: `SollwerteTests`, `DatenTests.InhalteGleichWiePython`, `EchtInhalteW3Tests.G52_Pruefungssaetze_GleichDerUnabhaengigenPruefung`, `LerninhalteTests` (Löschliste L1, Zahlen L2, L4), `EchtL0Tests`.

## Nr. 29
- Was: G9 `tests/Vergleich/beschriftungen.json` (Prüfungsbereich einheitlich, A 1.19.0), nur die Abschnitte `seitenleiste_pc` und `lernen`; alle anderen Abschnitte bleiben gleich (auch `kopfleiste_pc`: die Kopfzeilen der Seiten Prüfungstrainer, AP1-Szenarien und AP2-Szenarien bleiben im Katalog, die Seiten öffnen sich nur noch eingebettet in AP1 bzw. AP2).
  - `seitenleiste_pc`: `zeilen` je Fachrichtung (si, ae, dpa, dv) vorher unter „Prüfung“ AP1, AP2, die drei Bereiche und „Abschlussprojekt“ (`abschluss`), danach Lernen, Spiel, Fortschritt; nachher unter „Prüfung“ nur AP1, AP2 und die drei Bereiche (sie öffnen AP2 › Üben bei diesem Bereich), nach Fortschritt neu der Hauptpunkt „Mehr“ (`mehr`) mit den Unterpunkten „Testprojekte“ (`testproject`) und „Mein Projekt“ (`abschluss`). `logo`, `texte`, `unten`, `gruppen` und `symbole` gleich (das Symbol für `mehr` stand schon in `symbole`).
  - `lernen`: in `mehr` fällt der Eintrag „AP2-Szenarien“ (`scenarios`) weg; die Szenarien stehen jetzt unter AP2 › Üben je Bereich. Fortschritt, Optionen, Hilfe, Testprojekte und Mein Projekt gleich.
  - Neue Namen unter „Üben“ (Weisung P12-442): die Zeile heißt „Übungsaufgaben“ statt „Szenarien“ (Entwurf P12-278) bzw. statt „AP1-Szenarien“/„AP2-Szenarien“ (A 1.18.0), auch in Zurück- und Stand-Zeile (`Pruefungsteile.Szenarien`, `StandSzenarien`). Diese Texte stehen in keiner Sollwert-Datei, darum ändert sich dafür keine Prüfsumme.
- Grund: Weisung P12-440 (Nico 27.11.2026 19:08 MEZ, Antworten 1a 2a 3a 4a 5a zum Entwurf P12-278: Prüfungsbereich einheitlich, PC-Hauptpunkt „Mehr“ mit Testprojekte und Mein Projekt, Bereich-Unterpunkte bleiben, AP2-Szenarien nur noch je Bereich).
- Freigabe: Weisung P12-440 (Nico 5a, Sollwert-Änderung Nr. 29 für `beschriftungen.json`) mit P12-442 (Name „Übungsaufgaben“); gemergt erst nach Nicos Bild-OK (Meldung P12-280). Test: `SollwerteTests`, `BeschriftungenTests` (Leiste und Mehr gleich dem Programm), `SeitenleisteOptionenTests.UntereLeisteWieNico`, `PruefungsteileTests` (Klickwege, Mehr).

## Nr. 30
- Was: G52 `tests/Vergleich/lerninhalte_pruefung.json` (Schreibtischtest im Raster, A 1.20.0), nur der Abschnitt `pruefungssaetze`; alle anderen Abschnitte bleiben gleich.
  - `format`: vorher 5, nachher 6 (neue Antwortform „schreibtischtest“, neue Anlagen-Arten „ausgabe“ und „daten“).
  - `saetze.alle_ap1_03`, `saetze.alle_ap1_05`, `saetze.ae_b2_09`: je eine neue Fassung 2 (hinten angehängt, die alte bleibt bytegleich in der Datei). In `formen` wird je eine Teilaufgabe von „tabelle“ zu „schreibtischtest“ (alle_ap1_03 4 b, alle_ap1_05 4 a, ae_b2_09 2 a), dazu `"fassung": 2`. Punkte, Teile, Anlagen, Operatoren und die Aufteilung selbst/Programm bleiben gleich.
- Grund: Weisung P12-446 mit P12-445 (W2 Schreibtischtest als A 1.20.0) und Nicos Bild-OK P12-419 (Antworten 1a bis 5a; 4a: die drei vorhandenen Schreibtischtests werden eine neue Fassung im Raster). G52 nach jeder Inhalte-Änderung neu (gehört zur Inhalte-Freigabe).
- Freigabe: Weisung P12-446 (Nico P12-419 4a). Test: `SollwerteTests`, `EchtInhalteW3Tests.G52_Pruefungssaetze_GleichDerUnabhaengigenPruefung`, `EchtSchreibtischTests` (nur angehängt, genau diese Teile, Format 5 bleibt ladbar).

## Nr. 31
- Was: G52 `tests/Vergleich/lerninhalte_pruefung.json` (Prüfungsaufgaben FIDP, A 1.24.0), nur `sichten.echt.dpa`; alle anderen Abschnitte bleiben gleich.
  - `karteikarten`: vorher 2584, nachher 2644 (+60).
  - `quizfragen`: vorher 3735, nachher 3815 (+80).
  - `szenarien_ap2`: vorher 330, nachher 350 (+20, je Prüfungsbereich 10).
  - `szenarien_ap1`, `projektarbeiten`, `fachgespraech` und die Sichten si, ae, dv bleiben gleich; `echt` und `probe` (Funde) bleiben leer.
- Grund: Weisung P12-477 (Nacht-Vollmacht, Schritt 2: A 1.24.0 Prüfungsaufgaben FIDP, Sollwert-Änderung Nr. 31). Die neuen Einträge hängen hinten an `inhalte_csharp/lernen/karteikarten.json`, `quizfragen.json` und `szenarien_ap2.json` an (Feld `fachrichtung` = dpa). G52 nach jeder Inhalte-Änderung neu (gehört zur Inhalte-Freigabe).
- Freigabe: Weisung P12-477 (Sollwert-Änderung Nr. 31 ausdrücklich genannt). Test: `SollwerteTests`, `LerninhalteTests.SichtJeFachrichtung_GleichSkript`, `LerninhalteTests.DpaPruefung477_ZahlenJeArt_AndereBleibenGleich`.

## Nr. 32
- Was: G52 `tests/Vergleich/lerninhalte_pruefung.json` (Prüfungsaufgaben FIDV, A 1.25.0), nur `sichten.echt.dv`; alle anderen Abschnitte bleiben gleich.
  - `karteikarten`: vorher 2584, nachher 2644 (+60).
  - `quizfragen`: vorher 3735, nachher 3815 (+80).
  - `szenarien_ap2`: vorher 330, nachher 350 (+20, je Prüfungsbereich 10).
  - `szenarien_ap1`, `projektarbeiten`, `fachgespraech` und die Sichten si, ae, dpa bleiben gleich; `echt` und `probe` (Funde) bleiben leer.
- Grund: Weisung P12-477 (Nacht-Vollmacht, Schritt 3: A 1.25.0 Prüfungsaufgaben FIDV, Sollwert-Änderung Nr. 32). Die neuen Einträge hängen hinten an `inhalte_csharp/lernen/karteikarten.json`, `quizfragen.json` und `szenarien_ap2.json` an (Feld `fachrichtung` = dv), hinter den FIDP-Prüfungsaufgaben von A 1.24.0. G52 nach jeder Inhalte-Änderung neu (gehört zur Inhalte-Freigabe).
- Freigabe: Weisung P12-477 (Sollwert-Änderung Nr. 32 ausdrücklich genannt). Test: `SollwerteTests`, `LerninhalteTests.SichtJeFachrichtung_GleichSkript`, `LerninhalteTests.DvPruefung477_ZahlenJeArt_AndereBleibenGleich`.

## Nr. 33
- Was: G52 `tests/Vergleich/lerninhalte_pruefung.json` (Prüfungsaufgaben FIAE, A 1.26.0), nur `sichten.echt.ae`; alle anderen Abschnitte bleiben gleich.
  - `karteikarten`: vorher 2584, nachher 2644 (+60).
  - `quizfragen`: vorher 3735, nachher 3815 (+80).
  - `szenarien_ap2`: vorher 330, nachher 350 (+20, je Prüfungsbereich 10).
  - `szenarien_ap1`, `projektarbeiten`, `fachgespraech` und die Sichten si, dpa, dv bleiben gleich; `echt` und `probe` (Funde) bleiben leer.
- Grund: Weisung P12-479 (Nacht-Vollmacht P12-477, Schritt 4: A 1.26.0 Prüfungsaufgaben FIAE, Sollwert-Änderung Nr. 33). Die neuen Einträge hängen hinten an `inhalte_csharp/lernen/karteikarten.json`, `quizfragen.json` und `szenarien_ap2.json` an (Feld `fachrichtung` = ae), hinter den FIDV-Prüfungsaufgaben von A 1.25.0. G52 nach jeder Inhalte-Änderung neu (gehört zur Inhalte-Freigabe).
- Freigabe: Weisung P12-479 (Sollwert-Änderung Nr. 33 ausdrücklich genannt). Test: `SollwerteTests`, `LerninhalteTests.SichtJeFachrichtung_GleichSkript`, `LerninhalteTests.AePruefung477_ZahlenJeArt_AndereBleibenGleich`.

## Nr. 34
- Was: G9 `tests/Vergleich/beschriftungen.json` („Mehr“ ohne Doppelte, Pfad oben, A 1.27.0), nur der Abschnitt `seitenleiste_pc`; alle anderen Abschnitte bleiben gleich.
  - `zeilen` je Fachrichtung (si, ae, dpa, dv): vorher Start, Gruppe „ABSCHLUSSPRÜFUNG <Kürzel>“, Prüfung mit AP1, AP2 und den drei Bereichen, Lernen …; nachher dieselben Zeilen ohne die Gruppe „ABSCHLUSSPRÜFUNG <Kürzel>“ (16 statt 17 Zeilen). Die Fachrichtung steht jetzt im Pfad oben („PRÜFUNG / ABSCHLUSSPRÜFUNG <Kürzel> / AP1“ bzw. „… / AP2“, `Pruefungsteile.Kopf`).
  - `gruppen`: vorher „ABSCHLUSSPRÜFUNG %s“, nachher leer (die Seitenleiste hat keinen Gruppenkopf mehr).
  - `logo`, `texte`, `unten`, `symbole` gleich; `lernen.mehr` (Sammelseite „Mehr“ am Handy, fünf Karten) gleich. Die Karten von „Mehr“ mit Seitenleiste (nur Testprojekte und Mein Projekt, `Pruefungsteile.MehrFuer`) und der neue Pfad stehen in keiner Sollwert-Datei, darum ändert sich dafür keine Prüfsumme.
- Grund: Weisung P12-480 Abschnitt 2 (Nico 30.11.2026 05:38 MEZ: Entwurf P12-302 zu Wunsch 479 freigegeben mit 1a und 2a, Bilder 02/03 ohne die Zeile in der Seitenleiste).
- Freigabe: Nico 30.11.2026 07:34 MEZ im Thread (Karte „Ja, Nr. 34 für die Leiste“); gemergt erst nach Nicos Bild-OK (Meldung P12-306). Test: `SollwerteTests`, `BeschriftungenTests.SeitenleisteUndKopfleistePcWiePython`, `PruefungsteileTests.NamenWieDasDeckblatt`, `Wunsch479Tests`.

## Nr. 35
- Was: Stadt 1 bekommt **Fassung 3** mit gebackenem Licht (Welle G5b, A 1.50.0).
  - `inhalte_csharp/spiel/stadtbau/aktiv.json`: vorher `"stadt1": 2`, nachher `"stadt1": 3`.
  - neu `inhalte_csharp/spiel/stadtbau/stadt1_fassung3.fistadt` = `stadt1_fassung2.fistadt` Zeile fuer Zeile gleich, nur anders: `"formatversion"` vorher 1, nachher 6 (Format mit Licht); `"fassung"` vorher 2, nachher 3; die Pruefsumme; dazu genau eine neue Zeile `"licht"` vor der Pruefsumme (Schatten der Haeuser und Saum am Hausfuss, Zelle 0,04, Lauflaenge, Base64; rund 330 KB).
  - Fassung 0, 1 und 2 bleiben unveraendert liegen.
- Grund: Weisung P12-597 Punkt 1 (Nico 03.12.2026 16:25 MEZ, Antwort 1a zu Meldung P12-365): das Licht wird beim Speichern im Werkzeug gerechnet und steht in der Stadt-Datei; Stadt 1 bekommt dafuer eine neue Fassung 3. Erzeugt nur ueber `StadtbauFassung3Tests.Schreiben_NurMitSchalter` (`LERNPLATTFORM_FASSUNG3_SCHREIBEN=1`, `StadtFassung.MitLichtDatei`), nie von Hand.
- Freigabe: Weisung P12-597 (Sollwert-Aenderung Nr. 35 ausdruecklich genannt, von Nico freigegeben). Test: `SollwerteTests`, `StadtbauFassung3Tests` (Datei = Fassung 2 bis auf Kopf und Licht, Licht = Rechnung des Spiels, Schreiben bitgleich), Werkzeug `LichtExportTests`.

## Nr. 36
- Was: Darstellung der Tannen (Graveyard Kit `gy-pine`, `gy-pine-crooked` und ihre Herbstformen `gy-pine-fall`, `gy-pine-fall-crooked`), A 1.50.0.
  - `inhalte_csharp/grafik/modelle.bin`: vier reparierte Modelle `<Name>-r` hinten angehaengt (Erzeuger `wandle_modelle.py`, Regel `reparieren_tanne`), die alten bleiben bytegleich in der Datei; gewaehlt wird nur ueber die Tabelle `Tannenmodelle`.
  - je Tanne vorher 672 Dreiecke (das Netz steht in der Original-Datei zweimal, die braune Unterseite jeder Nadelschicht liegt genau in der Ebene der gruenen Oberseite), nachher 336 Dreiecke (Netz einmal, Unterseite 0,02 Modell-Einheiten unter der Oberseite). Kasten und Farben gleich.
  - feste Szenen-Werte: nur das nahe Paket-Netz wird kleiner, je Tanne 334 gezeichnete Dreiecke weniger (Stadt 1, Sommer: 11 Tannen, 3 674 Dreiecke weniger); Stadt-, Haus- und Gruen-Netze bleiben gleich. Die bisherigen festen Werte gelten weiter mit der Gegenprobe `Tannenmodelle.AltFuerTests`.
  - Keine Datei unter `tests/Vergleich/` und unter `inhalte/` aendert sich; Fingerabdruecke unveraendert (nur Darstellung).
- Grund: Fund von Chat „Gittermuster an den braunen Unterseiten des Nadelbaums“ (Weisung P12-597), Ursache 2 in Meldung P12-366 Frage 4. Korrektur: in P12-366 stand als Modell `wd-tree_4_a`; die Messung der deckungsgleichen Flaechen zeigt, dass das flackernde Modell die Tanne `gy-pine` (und ihre drei Geschwister) ist, `wd-tree_4_a` hat keine solchen Flaechen.
- Freigabe: Weisung P12-606 Punkt 4 (Nico 03.12.2026 18:48 MEZ, Karte a „reparieren“, Sollwert-Aenderung Nr. 36 ausdruecklich genannt). Test: `SollwerteTests`, `TannenReparaturTests` (keine Flaechen uebereinander, Gegenprobe alt; halb so viele Dreiecke, gleicher Kasten und gleiche Farben; Szene zeichnet die reparierte Tanne in Sommer und Herbst), `SpielGrafikTests.ModelleNurAngehaengt`.

## Nr. 37
- Was: Stadt 1 bekommt **Fassung 4** mit neu gerechnetem gebackenem Licht (A 1.51.0).
  - `inhalte_csharp/spiel/stadtbau/aktiv.json`: vorher `"stadt1": 3`, nachher `"stadt1": 4`.
  - neu `inhalte_csharp/spiel/stadtbau/stadt1_fassung4.fistadt` = `stadt1_fassung3.fistadt` Zeile fuer Zeile gleich, nur anders: `"fassung"` vorher 3, nachher 4; die Zeile `"licht"` (Licht der Szene des Spiels von heute); die Pruefsumme. Die Stadt selbst (Stadtdaten, Karte, Innenraeume) ist weiter genau Fassung 2 von Nico.
  - Fassung 0, 1, 2 und 3 bleiben unveraendert liegen.
- Grund: Weisung P12-640 (Tueren auf glatter Wand, weg von Hausecke und Pfeiler, Platte ueber Resten einer Modell-Tuer). Das Licht der Fassung 3 wurde mit den Tueren vor P12-640 gerechnet; an den Tueren passten Schatten und Saum am Hausfuss nicht mehr (Stadt 1: 69 127 von 1 908 312 Werten anders, groesste Abweichung 108). Erzeugt nur ueber `StadtbauFassung4Tests.Schreiben_NurMitSchalter` (`LERNPLATTFORM_FASSUNG4_SCHREIBEN=1`, `StadtFassung.MitLichtDatei`), nie von Hand.
- Freigabe: Nico 04.12.2026 12:19 MEZ im CC-Thread („Dann muss sie angepasst werden damit sie wieder passt das ist klar. Bitte kümmere dich darum“), Antwort auf die Frage Fassung 4 mit neuem Licht. Test: `SollwerteTests`, `StadtbauFassung4Tests` (Datei = Fassung 3 bis auf Nummer, Licht und Pruefsumme; Licht = Rechnung des Spiels, Gegenprobe Fassung 3; Schreiben bitgleich), `StadtbauFassung3Tests` (Licht der Fassung 3 = Rechnung mit den Tueren vor P12-640), Werkzeug `LichtExportTests`.

## Nr. 38
- Was: Stadt 1 bekommt **Fassung 5** mit neu gerechnetem gebackenem Licht (A 1.51.0).
  - `inhalte_csharp/spiel/stadtbau/aktiv.json`: vorher `"stadt1": 4`, nachher `"stadt1": 5`.
  - neu `inhalte_csharp/spiel/stadtbau/stadt1_fassung5.fistadt` = `stadt1_fassung4.fistadt` Zeile fuer Zeile gleich, nur anders: `"fassung"` vorher 4, nachher 5; die Zeile `"licht"` (Licht der Szene des Spiels von heute); die Pruefsumme. Die Stadt selbst (Stadtdaten, Karte, Innenraeume) ist weiter genau Fassung 2 von Nico.
  - Fassung 0 bis 4 bleiben unveraendert liegen.
- Grund: Weisung P12-648 (Kaesten aus Nicos Stadt-Datei, die blauen Fenster der Betriebswerkstatt, sitzen auf der echten Wand). Das Licht der Fassung 4 wurde mit den Kaesten an der Kante des Hauskastens gerechnet; am Fuss der Betriebswerkstatt passte der Saum nicht mehr (Stadt 1: 186 von 1 908 312 Werten anders, groesste Abweichung 60). Erzeugt nur ueber `StadtbauFassung5Tests.Schreiben_NurMitSchalter` (`LERNPLATTFORM_FASSUNG5_SCHREIBEN=1`, `StadtFassung.MitLichtDatei`), nie von Hand.
- Freigabe: Nico 04.12.2026 19:45 MEZ im CC-Thread, Karte „Fassung 5 der Stadt 1 mit neu gerechnetem Licht anlegen“, Antwort a („Fassung 5 mit neuem Licht“), Meldung P12-387. Test: `SollwerteTests`, `StadtbauFassung5Tests` (Datei = Fassung 4 bis auf Nummer, Licht und Pruefsumme; Licht = Rechnung des Spiels, Gegenprobe Fassung 4; Schreiben bitgleich), `StadtbauFassung4Tests` (Licht der Fassung 4 = Rechnung mit den Kaesten vor P12-648), Werkzeug `LichtExportTests`.

## Nr. 39
- Was: Update „Pruefung 2026“ (A 1.54.0, Thread L, Weisung L-29). Teil 1 (K4, Fortschritt): `tests/Vergleich/auswertung.json` (G18), Liste `pruefungen` der Faelle: Pruefungen der alten Form (Probeklausur vor dem Format 2026) heissen jetzt mit Zusatz.
  - Name: vorher z. B. `"AP2 · Analyse und Entwicklung von Netzwerken"`, nachher `"AP2 · Analyse und Entwicklung von Netzwerken (alte Form)"` (beim Update offen und als abgebrochen gebucht: `" (alte Form – abgebrochen)"`).
  - Kurzname: vorher z. B. `"Netzwerke"`, nachher `"Netzwerke · alte Form"` (abgebrochen: `" · alte Form, abgebrochen"`), gleich wie in „Letzte Prüfungen“ (Weisung L-23, F-K4-2).
  - 30 Zeilen in den Faellen (AP1, Konzeption, Netzwerke, WiSo); unbekannte Arten (`altform`, Pruefwerte) bleiben wie Python (rohe Kennung).
- Grund: Weisung L-18 (Entwurf L-07): die alte Form bleibt im Verlauf sichtbar, zaehlt aber nicht mehr ins Gesamtergebnis; Pruefungen im Format 2026 stehen ohne Zusatz.
- Freigabe: Nico 07.12.2026 20:12 MEZ (Karte, „So bauen, alte WiSo zaehlt nicht“), Weisung L-18 Punkt 3. Test: `SollwerteTests`, `FortschrittTests.AuswertungWiePython`.
- Teil 2 (Zusammenbau, Weisung L-23/L-29): `tests/Vergleich/lerninhalte_pruefung.json` (G52), Abschnitt `pruefungssaetze` neu mit `python3.12 -I werkzeuge/vergleich/pruefe_lerninhalte.py . tests/Vergleich/lerninhalte_pruefung.json`.
  - vorher: `format` 6, 47 Saetze; nachher: `format` 7, 46 Saetze. Weg 31 Kennungen (FISI `si_b1_01`–`06`, `si_b2_01`–`05`, FIDP `dpa_b1/b2_01`–`05`, FIDV `dv_b1/b2_01`–`05`; dazu die alten Fassungen von `alle_ap1_03`, `alle_ap1_05`, `ae_b2_09`, deren Kennung mit Fassung 2 bleibt), neu 30 Saetze 2026 (`si_`, `dpa_`, `dv_` je `b1`/`b2` `21`–`25`, Felder `aufbau` „2026“ und `gebiete`). Alle anderen Saetze und die Abschnitte `faelle`, `sichten`, `einteilung`, `echt`, `probe` unveraendert; `fehler` leer.
  - Grund: Loeschliste L-05 (S1–S4) und neue Saetze L-B/L-C (Freigaben Nico L-14, Chat L-15/L-16), Format 7 von L-A (L-09).
  - Freigabe: Nico (Saetze L-14, Aufgabenarten L-24/L-28, Loeschliste L-05/L-06), Weisung L-29. Test: `SollwerteTests`, `EchtInhalteW3Tests.G52_Pruefungssaetze_GleichDerUnabhaengigenPruefung`.
- Teil 3 (alte Probeklausur entfernt, Loeschliste L-05 G1): `tests/Vergleich/pruefung.json` (G1, Python `fisi_pruefung`), Abschnitt `neu` entfernt (Zusammenstellen einer neuen Probeklausur, `new_exam`/`used_items`: 90 Faelle, 5 Momente der Zeitumstellung, 18 Verlaeufe).
  - vorher: 14 Abschnitte, 6 205 799 Byte; nachher: 13 Abschnitte ohne `neu`, 5 448 099 Byte; alle anderen Abschnitte bytegleich (gleiche Schreibweise `json.dumps(ensure_ascii=False, separators=(",", ":"))`).
  - Grund: das Zusammenstellen (`Klausur.Neu`, `NeuOrtszeit`, `Gestellt`) ist mit dem Ablauf der alten Probeklausur entfernt (Loeschliste L-05 P1/P2/P5, Nico L-06/L-08). Es bleiben, weil der Abbruch eines offenen alten Laufs beim Start sie nutzt oder sie das echte Format rechnet: `zeit`, `bewertung`, `gesamt`, `migration`, `abschluss`, `kriterien`, `kontrolle`, `texte`.
  - Freigabe: Nico (Loeschliste L-05 mit G1, L-06, L-08 Punkt 5 a), Weisung L-29. Test: `SollwerteTests`, `KlausurTests`, `AlteKlausurTests`.

## Nr. 40
- Was: Stadt 1 bekommt **Fassung 6** mit neu gerechnetem gebackenem Licht (A 1.56.1).
  - `inhalte_csharp/spiel/stadtbau/aktiv.json`: vorher `"stadt1": 5`, nachher `"stadt1": 6`.
  - neu `inhalte_csharp/spiel/stadtbau/stadt1_fassung6.fistadt` = `stadt1_fassung5.fistadt` Zeile fuer Zeile gleich, nur anders: `"fassung"` vorher 5, nachher 6; die Zeile `"licht"` (Licht der Szene des Spiels von heute); die Pruefsumme. Die Stadt selbst (Stadtdaten, Karte, Innenraeume) ist weiter genau Fassung 2 von Nico. Kopie fuer das Werkzeug `tests/Stadtbau.Tests/Testdaten/stadt1_fassung6_S0.80.4.fistadt` (wie Fassung 3 bis 5).
  - Fassung 0 bis 5 bleiben unveraendert liegen.
- Grund: Weisungen GP-71/GP-74 (Tuerplatten nur so gross wie Tuer samt Rahmen, enden unter Obergeschoss und Band, gestufte Platte ohne Schneekante unter dem Band). Das Licht der Fassung 5 wurde mit den alten, breiten Tuerplatten gerechnet; an diesen Tueren passten Schatten und Saum am Hausfuss nicht mehr (Stadt 1: 9 936 von 1 908 312 Werten anders, groesste Abweichung 85). Erzeugt nur ueber `StadtbauFassung6Tests.Schreiben_NurMitSchalter` (`LERNPLATTFORM_FASSUNG6_SCHREIBEN=1`, `StadtFassung.MitLichtDatei`), nie von Hand.
- Freigabe: Nico 09.12.2026 17:29 MEZ (Karte, „Ja, Fassung 6 (Nr. 40)“), Weisung GP-75 zu Meldung GP-64 Frage 2 = a. Test: `SollwerteTests`, `StadtbauFassung6Tests` (Datei = Fassung 5 bis auf Nummer, Licht und Pruefsumme; Licht = Rechnung des Spiels, Gegenprobe Fassung 5; Schreiben bitgleich), `StadtbauFassung5Tests` und `StadtbauFassung4Tests` (Licht = Rechnung mit den Tuerplatten bis A 1.55.4, `Tuerfeld.PlatteAltFuerProbe`), Werkzeug `LichtExportTests`.

## Nr. 41
- Was: Stadt 1 bekommt **Fassung 7** mit der neuen Uhr "15 Minuten Gehen = ein Tag" (A 1.58.0).
  - `inhalte_csharp/spiel/stadtbau/aktiv.json`: vorher `"stadt1": 6`, nachher `"stadt1": 7`.
  - neu `inhalte_csharp/spiel/stadtbau/stadt1_fassung7.fistadt` = `stadt1_fassung6.fistadt` Zeile fuer Zeile gleich, nur anders: `"formatversion"` vorher 6, nachher 8 (Uhr mit Nenner); `"fassung"` vorher 6, nachher 7; in `"stadtdaten"` nur die Uhr: vorher `"minuten_je_schritt": 1`, nachher `"minuten_je_schritt": 13` und neu `"schritte_je_minuten": 105` (13 Spielminuten je 105 Schritte, Tag 07:00-20:00 = 6 300 Schritte = 15 Minuten Gehen, ohne Drift); die Pruefsumme. Karte, Innenraeume, Laternen, Beete und gebackenes Licht unveraendert. Kopie fuer das Werkzeug `tests/Stadtbau.Tests/Testdaten/stadt1_fassung7_S0.81.0.fistadt`.
  - Fassung 0 bis 6 bleiben unveraendert liegen.
- Grund: Phase 3 Welle 3a "Stadt lebt": Spieluhr nur beim Gehen draussen, ein Tag = 15 Minuten Gehen (Nico P12-747 "C aber 15min"). Erzeugt nur ueber `StadtbauFassung7Tests.Schreiben_NurMitSchalter` (`LERNPLATTFORM_FASSUNG7_SCHREIBEN=1`, `StadtFassung.Schreiben`), nie von Hand.
- Freigabe: Nico 10.12.2026 10:51 MEZ (Weisung P12-747, Regel 13/105 mit neuer Stadt-Fassung und Sollwert-Aenderung, Plan P3-01 Fassung 4 Abschnitt 7), Nummern Weisung P12-790 A (Fassung 7, Nr. 41). Test: `SollwerteTests`, `StadtbauFassung7Tests` (Datei = Fassung 6 bis auf Format, Nummer, Uhr und Pruefsumme; Uhr 13 je 105, Gegenprobe Fassung 6; Schreiben bitgleich), `StadtbauFassungTests`, `SpielGehuhrTests`.


## Nr. 42
- Was: U525 Übungsaufgaben im Format 2026 eingemischt (A 1.59.0, Weisung P12-846). Nur `tests/Vergleich/lerninhalte_pruefung.json` (G52) ändert sich:
  - `sichten/echt/<fr>/szenarien_ap2`: vorher ae 350, dpa 350, dv 350, si 330; nachher je 0 (alle alten AP2-Übungsaufgaben ersetzt: ae/dpa/dv als Platzhalter `"entfernt": true` in `inhalte_csharp/lernen/szenarien_ap2.json`, FISI über `inhalte_csharp/lernen/entfernt_bisher.json`).
  - `sichten/echt/<fr>/szenarien_ap1`: vorher je 265, nachher je 0 (alle alten AP1-Übungsaufgaben über `entfernt_bisher.json`; `inhalte/` bleibt byte-gleich Python v0.63.2).
  - Feld `python` (Version des Werkzeugs, von CI und Tests nicht verglichen): vorher 3.12.3, nachher die Version des Containers.
  - Neue Übungsaufgaben: 1 656 in neun Dateien `inhalte_csharp/lernen/uebungsaufgaben_2026_<teil>.json` (ae_b1/ae_b2/dpa_b1/dpa_b2/dv_b1 je 175, dv_b2 178, si_b1 229, si_b2 109, ap1 265; 11 neu ohne alte Stelle: si_b2 u9000-u9005 nach P12-817, dv_b2 u9000-u9002 und si_b2 u9006-u9007 nach P12-849, damit in keinem Bereich eine Aufgabe in einem Drittel oder mehr der Probeklausuren steckt). Pakete lernen_si_3, lernen_ae_9, lernen_dpa_6, lernen_dv_6 (braucht A 1.59.0).
- Grund: Plan U525 (P12-735, U525-11), alle Teile angenommen (P12-846: UP-62/UP-64, UQ-24, UQ-21, UQ-34); neue Aufgaben P12-849 angenommen mit UP-65 (u9007 mit Auflage, umgesetzt). Erzeugt nur über `werkzeuge/u525/einmischen.sh` (einmischen.py mischen, pruefe_lerninhalte.py), nie von Hand.
- Freigabe: Inhalte-Freigabe durch Chat (Dauerregel Nico 24.11.2026), Weisung P12-846 Punkt 2 (11.12.2026 11:10 MEZ), P12-849 Punkt 4. Test: `SollwerteTests`, `LerninhalteTests`, `U525EntferntBisherTests`, `U525VorherTests`, `Probe2026Tests` (echte Dateien), CI-Schritt "G52 gleich aus den Inhalten".


## Nr. 43
- Was: Stadt 1 bekommt **Fassung 8** mit der Uhr "ein Spieltag = 24 Minuten reines Gehen bei 3,0 m/s" (A 1.62.0).
  - `inhalte_csharp/spiel/stadtbau/aktiv.json`: vorher `"stadt1": 7`, nachher `"stadt1": 8`.
  - neu `inhalte_csharp/spiel/stadtbau/stadt1_fassung8.fistadt` = `stadt1_fassung7.fistadt` Zeile fuer Zeile gleich, nur anders: `"fassung"` vorher 7, nachher 8; in `"stadtdaten"` nur die Uhr: vorher `"minuten_je_schritt": 13` und `"schritte_je_minuten": 105`, nachher `"minuten_je_schritt": 65` und `"schritte_je_minuten": 144`; die Pruefsumme. Formatversion (8), Karte, Innenraeume, Laternen, Beete und gebackenes Licht unveraendert. Kopie fuer das Werkzeug `tests/Stadtbau.Tests/Testdaten/stadt1_fassung8_S0.81.0.fistadt`.
  - Rechnung: 24 min x 3,0 m/s = 4 320 m = 1 728 Zellen (je 2,5 m); Tag 07:00-20:00 = 780 Spielminuten; 780 je 1 728 = 65 je 144 (ganzzahlig, ohne Drift). Vorher kostete ein Tag 6 300 Zellen = 15 750 m (15 min bei 17,5 m/s, bei 3,0 m/s 87,5 min).
  - Fassung 0 bis 7 bleiben unveraendert liegen.
- Grund: das Godot-Spiel geht draussen hoechstens 3,0 m/s (B2P-31 F1 = a); Nico: ein Tag dauert dabei 24 Minuten. B2P-31 hatte das heutige Tempo mit 4,77 m/s angesetzt (echt 17,5 m/s, Befund B2P-32a); der Fehler wird in der Uhr ausgeglichen, nicht im Tempo. Fristen in Spielzeit bleiben gleich. Erzeugt nur ueber `StadtbauFassung8Tests.Schreiben_NurMitSchalter` (`LERNPLATTFORM_FASSUNG8_SCHREIBEN=1`, `StadtFassung.Schreiben`), nie von Hand.
- Freigabe: Nico 12.12.2026 09:35 MEZ (Weisung P12-876 Punkt 2 und 3: "Ein Spieltag (07-20 Uhr) dauert 24 Minuten reines Gehen", Uhr-Aenderung mit Sollwert-Aenderung und neuer Fassung). Test: `SollwerteTests`, `StadtbauFassung8Tests` (Datei = Fassung 7 bis auf Nummer, Uhr und Pruefsumme; Uhr 65 je 144, Gegenprobe Fassung 7; Schreiben bitgleich), `StadtbauFassungTests`, `GodotP3GehzeitTests` (ganzer Spieltag reines Gehen im Godot-Takt bei 3,0 m/s = 1 440 s, Toleranz nur die angefangene Zelle je Halt).


## Nr. 44
- Was: Drei C#-Sollwerte der Spiel-Erzeuger mit den neuen Bettmassen (A 1.62.0): jede Matratze 2,00 m lang, Einzelbett und Matratze 0,90 m breit, Doppelbett 1,40 m breit (Daten `inhalte_csharp/spiel/betten.json`, Ersatzstuecke wie `grundrisse_breit.json`, je Stueck nur bei passender alter Pruefsumme; `inhalte/` und die Stadt-Dateien bleiben byte-gleich, darum keine neue Stadt-Fassung). Nachgerechnet mit den eingefrorenen Erzeugern `werkzeuge/vergleich/erzeuge_spiel_*.py` auf einer Kopie der Python-Linie v0.63.2: erst `breite_grundrisse_python.py`, dann neu `werkzeuge/vergleich/betten_python.py` (Probe vorher: nur mit den breiten Grundrissen geben die Erzeuger alle 17 Spiel-Dateien byte-gleich wieder). Alle uebrigen Spiel-Dateien und der Fingerabdruck (G43 f2b59ce8) bleiben byte-gleich.
  - `spiel_inhalte.json` (G42): 1 Stelle, Pruefsumme von `wohnungen` (Moebel `matratze` vorher 1,8 x 3,2, `bett_einzel` 1,8 x 3,4, `bett_doppel` 3,0 x 3,6 Einheiten; nachher 1,5 x 3,75, 1,5 x 3,75, 2,333 x 3,75; 1 Einheit = 0,6 m).
  - `spiel_aktionen.json` (G44 Aktionen): 5 477 Stellen; die gespielten Laeufe stellen die laengere Matratze anders (z. B. Lauf 0 Ereignis 11: Start-Matratze y 0,5 -> 0,25).
  - `spiel_orte.json` (G49): 890 Stellen; Moebel der Wohnungen in den Orten (z. B. Wohnraum, Matratze w 1,8 -> 1,5, h 3,2 -> 3,75).
- Grund: Nico P12-883/884 (12.12.2026): "Jedes Bett hat eine Matratze von 2,00 m Laenge, Einzelbett 0,90 m, Doppelbett 1,40 m breit", Spiel = Werkzeug; vorher waren alle Liegeflaechen kuerzer als 1,95 m, ein Mann mit 1,85 m lag mit angewinkelten Knien. Die C#-Sollwerte pruefen die Inhalte, wie Spiel und Werkzeug sie wirklich lesen (wie Nr. 23).
- Freigabe: Weisungen P12-883 und P12-884 (Nico, Masse fest, Sollwert-Aenderung mit vorher/nachher an Chat), gemergt erst nach Nicos OK. Test: `SollwerteTests`, `SpielInhaltTests`, `SpielAktionenTests`, `SpielOrteTests` (auf `BettMasseTests.Alle`), `BettMasseTests` (Datei = Erzeugung, jede Liegeflaeche in Inhalt, Innenraeumen, aktiver Stadt-Fassung und Werkzeug-Katalog 2,00 m lang, Gegenprobe alte Masse; Betten passen in jede Wohnung und ins Moebelhaus), Gegenprobe `SollwerteNr44Tests` (mit den alten Bettmassen rot).


## Nr. 45
- Was: Stadt 1 bekommt **Fassung 9** mit der Uhr "ein Spieltag = 24 Minuten reines Joggen bei 6,0 m/s" (A 1.63.0).
  - `inhalte_csharp/spiel/stadtbau/aktiv.json`: vorher `"stadt1": 8`, nachher `"stadt1": 9`.
  - neu `inhalte_csharp/spiel/stadtbau/stadt1_fassung9.fistadt` = `stadt1_fassung8.fistadt` Zeile fuer Zeile gleich, nur anders: `"fassung"` vorher 8, nachher 9; in `"stadtdaten"` nur die Uhr: vorher `"schritte_je_minuten": 144`, nachher `"schritte_je_minuten": 288` (`"minuten_je_schritt": 65` bleibt); die Pruefsumme. Formatversion (8), Karte, Innenraeume, Laternen, Beete und gebackenes Licht unveraendert. Kopie fuer das Werkzeug `tests/Stadtbau.Tests/Testdaten/stadt1_fassung9_S0.81.0.fistadt`.
  - Rechnung: 24 min x 6,0 m/s = 8 640 m = 3 456 Zellen (je 2,5 m); Tag 07:00-20:00 = 780 Spielminuten; 780 je 3 456 = 65 je 288 (ganzzahlig, ohne Drift). Mit Fassung 8 kostete ein Tag 1 728 Zellen (bei 6,0 m/s 12 min Joggen).
  - Fassung 0 bis 8 bleiben unveraendert liegen.
- Grund: Joggen draussen 6,0 m/s statt 3,0 m/s (Weisung P12-902 Punkt 2, P12-904/905, Nico 13.12.2026: "die 24 Minuten fuer einen gesamten Spieltag soll bleiben, aber ... die Joggeschwindigkeit muss sich um das Doppelte erhoehen"). Die Uhr zaehlt den Weg; ohne neue Uhr dauerte ein Tag nur noch 12 Minuten. Gehen (0,98 m/s) kostet je Strecke halb so viele Spielminuten wie mit Fassung 8. Erzeugt nur ueber `StadtbauFassung9Tests.Schreiben_NurMitSchalter` (`LERNPLATTFORM_FASSUNG9_SCHREIBEN=1`, `StadtFassung.Schreiben`), nie von Hand.
- Freigabe: Nico 13.12.2026 18:12 MEZ woertlich ("dass ich quasi 24 Minuten dieses Joggen habe und erst dann ein Tag rum ist ... die 24 Minuten fuer einen gesamten Spieltag soll bleiben"), Weisung P12-906 (Antwort a auf Frage 1 von B2P-39a). Folge zur Kenntnis: ein ganzer Tag nur Gehen dauert 147 Minuten. Aendert Nico das Jogg-Tempo nach seinem Test, folgt eine neue Fassung. Test: `SollwerteTests`, `StadtbauFassung9Tests` (Datei = Fassung 8 bis auf Nummer, Uhr und Pruefsumme; Uhr 65 je 288, Gegenprobe Fassung 8; Schreiben bitgleich), `StadtbauFassungTests`, `GodotP3GehzeitTests` (ganzer Spieltag im Godot-Takt bei 6,0 m/s = 1 440 s, Gegenprobe Rechnung Fassung 8 = 12 min).
