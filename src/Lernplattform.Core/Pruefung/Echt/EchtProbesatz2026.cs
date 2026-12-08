namespace Lernplattform.Core.Pruefung.Echt;

/// <summary>
/// Pruefung 2026 (Thread L-A, A4, Nico Bild-OK L-28): Probesatz im Format 7 mit allen neuen Antwortformen (SQL mit Datenbank-Anlage,
/// Netzplan der Projektplanung, Achsen-Diagramm, eEPK mit Sinnbild-Anlage, Sequenzdiagramm mit Vorgabe, relationales Modell, Skizze),
/// nur fuer Tests und den Start-Test. Wird nie angeboten und nie gespeichert (wie <see cref="EchtProbesatz"/>); die echten Saetze
/// 2026 kommen aus den Inhalten.
/// </summary>
public static class EchtProbesatz2026
{
    public const string Kennung = "si_b1_98";

    /// <summary>Aufgabe (ab 1) und Teil der neuen Formen im Probesatz.</summary>
    public static readonly (int Aufgabe, string Teil) Sql = (1, "b"), Achsen = (2, "b"), Netzplan = (2, "d"), Epk = (3, "b"), Sequenz = (3, "f"),
        Relational = (4, "b"), Skizze = (4, "f");

    /// <summary>Datei im Format 7 mit genau dem Probesatz.</summary>
    public static byte[] Datei() => System.Text.Encoding.UTF8.GetBytes(Text);

    private const string Text = """
        {
         "format": 7,
         "saetze": [
          {
           "kennung": "si_b1_98",
           "fachrichtung": "si",
           "bereich": "b1",
           "aufbau": "2026",
           "firma": "Tierklinik Am Weidenhof GmbH (Probesatz)",
           "minuten": 90,
           "ausgangssituation": [
            "Die Kranich IT-Service GmbH betreut kleine und mittlere Betriebe im Landkreis Hollerbach. Sie sind Auszubildende oder Auszubildender zur Fachinformatikerin oder zum Fachinformatiker für Systemintegration im Team Infrastruktur.",
            "Neuer Kunde ist die Tierklinik Am Weidenhof GmbH mit 45 Beschäftigten. Die Klinik hat einen Notdienst rund um die Uhr. Ihre Praxissoftware läuft heute auf einem eigenen Server im Keller der Klinik.",
            "Sie sollen die folgenden Aufgaben bearbeiten:",
            "1. Praxissoftware in der Cloud",
            "2. Stromversorgung und Speicher im Serverraum",
            "3. Informationssicherheit und Zertifikate",
            "4. Sicherungen prüfen"
           ],
           "themen": [
            "Cloud und SLA",
            "USV und Speicher",
            "Sicherheit",
            "Sicherungen"
           ],
           "anlagen": [
            {
             "nr": "1",
             "art": "englisch",
             "titel": "Service Level Agreement Cloud Practice Suite (excerpt)",
             "zeilen": [
              "The monthly availability of the application is 99.9 %.",
              "Planned maintenance is announced five days in advance and is not counted as downtime.",
              "If the availability in a month is below 99.9 %, the customer receives a credit of 10 % of the monthly fee. Below 99.0 %, the credit is 25 %.",
              "Support is available 24/7 by phone. The response time for critical incidents is one hour.",
              "All customer data is stored in data centres within the European Union."
             ]
            },
            {
             "nr": "2",
             "art": "tabelle",
             "titel": "Geräte im Serverraum der Klinik",
             "spalten": [
              "Gerät",
              "Anzahl",
              "Leistung je Gerät"
             ],
             "zeilen": [
              [
               "Server",
               "2",
               "320 W"
              ],
              [
               "Speichersystem (NAS)",
               "1",
               "85 W"
              ],
              [
               "Switch",
               "1",
               "55 W"
              ],
              [
               "Firewall",
               "1",
               "30 W"
              ],
              [
               "Router",
               "1",
               "20 W"
              ]
             ]
            },
            {
             "nr": "3",
             "art": "tabelle",
             "titel": "Risikobewertung der Klinik (Auszug)",
             "spalten": [
              "Bedrohung",
              "Eintritt (1 bis 4)",
              "Schaden (1 bis 4)"
             ],
             "zeilen": [
              [
               "Schadsoftware über E-Mail-Anhang verschlüsselt Daten",
               "3",
               "4"
              ],
              [
               "Brand im Serverraum",
               "2",
               "4"
              ],
              [
               "Ausfall des Internetanschlusses",
               "2",
               "3"
              ],
              [
               "Defekt eines Etikettendruckers",
               "2",
               "1"
              ]
             ]
            },
            {
             "nr": "4",
             "art": "code",
             "titel": "Pseudocode zur Prüfung des Sicherungsprotokolls",
             "zeilen": [
              " 1  fehler ← 0",
              " 2  summeGB ← 0",
              " 3  FÜR i ← 1 BIS anzahl",
              " 4      WENN status[i] = \"OK\" DANN",
              " 5          summeGB ← summeGB + groesse[i]",
              " 6      SONST",
              " 7          fehler ← fehler + 1",
              " 8      ENDE WENN",
              " 9  ENDE FÜR",
              "10  AUSGABE fehler, summeGB"
             ]
            },
            {
             "nr": "5",
             "art": "tabelle",
             "titel": "Sicherungsprotokoll der letzten Nacht (anzahl = 3)",
             "spalten": [
              "i",
              "Auftrag",
              "status",
              "groesse (GB)"
             ],
             "zeilen": [
              [
               "1",
               "Datenbank der Praxissoftware",
               "OK",
               "120"
              ],
              [
               "2",
               "Röntgenbilder",
               "FEHLER",
               "0"
              ],
              [
               "3",
               "Dateiablage",
               "OK",
               "85"
              ]
             ]
            },
            {
             "nr": "6",
             "art": "datenbank",
             "titel": "Tabellen der Terminverwaltung",
             "heute": "2026-05-12",
             "zeigen": "modell_und_daten",
             "tabellen": [
              {
               "name": "Tierarzt",
               "spalten": [
                {
                 "name": "ArztNr",
                 "typ": "INTEGER",
                 "pk": true
                },
                {
                 "name": "Name",
                 "typ": "TEXT"
                }
               ],
               "zeilen": [
                [
                 1,
                 "Dr. Kaya"
                ],
                [
                 2,
                 "Dr. Brandt"
                ]
               ]
              },
              {
               "name": "Termin",
               "spalten": [
                {
                 "name": "TerminNr",
                 "typ": "INTEGER",
                 "pk": true
                },
                {
                 "name": "Datum",
                 "typ": "DATE"
                },
                {
                 "name": "Tierart",
                 "typ": "TEXT"
                },
                {
                 "name": "Dauer",
                 "typ": "INTEGER"
                },
                {
                 "name": "ArztNr",
                 "typ": "INTEGER",
                 "fk": "Tierarzt.ArztNr"
                }
               ],
               "zeilen": [
                [
                 1,
                 "2026-05-11",
                 "Hund",
                 30,
                 1
                ],
                [
                 2,
                 "2026-05-11",
                 "Katze",
                 20,
                 2
                ],
                [
                 3,
                 "2026-05-12",
                 "Hund",
                 45,
                 2
                ],
                [
                 4,
                 "2026-05-12",
                 "Pferd",
                 60,
                 1
                ],
                [
                 5,
                 "2026-05-13",
                 "Katze",
                 15,
                 1
                ]
               ]
              }
             ]
            },
            {
             "nr": "7",
             "art": "sinnbilder",
             "titel": "Sinnbilder der eEPK",
             "notation": "epk"
            },
            {
             "nr": "8",
             "art": "diagramm",
             "titel": "Terminbuchung heute (Ausschnitt)",
             "diagramm": {
              "art": "sequenz",
              "teilnehmer": [
               {
                "id": "k",
                "typ": "akteur",
                "text": "Tierhalter"
               },
               {
                "id": "w",
                "typ": "objekt",
                "text": ":Terminbuch"
               },
               {
                "id": "p",
                "typ": "objekt",
                "text": ":Praxissoftware"
               }
              ],
              "nachrichten": [
               {
                "von": "k",
                "nach": "w",
                "text": "terminWaehlen(tag)",
                "typ": "synchron"
               },
               {
                "von": "w",
                "nach": "p",
                "text": "freiePlaetze(tag)",
                "typ": "synchron"
               },
               {
                "von": "p",
                "nach": "w",
                "text": "plaetze",
                "typ": "antwort"
               }
              ]
             }
            }
           ],
           "aufgaben": [
            {
             "titel": "Praxissoftware in der Cloud",
             "punkte": 22,
             "einleitung": [
              "Die Klinikleitung überlegt, die Praxissoftware nicht mehr selbst zu betreiben, sondern als Cloud-Dienst zu nutzen."
             ],
             "teile": [
              {
               "nr": "a",
               "operator": "ergaenzen",
               "text": [
                "Ordnen Sie den Angeboten das passende Servicemodell (IaaS, PaaS oder SaaS) zu. Die erste Zeile ist ein Beispiel."
               ],
               "punkte": 5,
               "antwort": {
                "form": "tabelle",
                "spalten": [
                 "Angebot",
                 "Servicemodell"
                ],
                "zeilen": [
                 [
                  "Virtuelle Maschine, auf der die Klinik die Praxissoftware selbst installiert",
                  "IaaS"
                 ],
                 [
                  "Praxissoftware als Webanwendung im Browser, der Anbieter betreibt alles",
                  {
                   "loesung": [
                    "SaaS"
                   ],
                   "punkte": 1
                  }
                 ],
                 [
                  "Datenbank und Laufzeitumgebung, auf die der Hersteller seine Anwendung stellt",
                  {
                   "loesung": [
                    "PaaS"
                   ],
                   "punkte": 1
                  }
                 ],
                 [
                  "Speicherplatz für Sicherungskopien, abgerechnet je Terabyte",
                  {
                   "loesung": [
                    "IaaS"
                   ],
                   "punkte": 1
                  }
                 ],
                 [
                  "E-Mail und Kalender aus dem Rechenzentrum eines Anbieters",
                  {
                   "loesung": [
                    "SaaS"
                   ],
                   "punkte": 1
                  }
                 ],
                 [
                  "Umgebung, in der Entwickler eigene Skripte ausführen, ohne einen Server zu verwalten",
                  {
                   "loesung": [
                    "PaaS"
                   ],
                   "punkte": 1
                  }
                 ]
                ]
               },
               "loesung": [
                "SaaS, PaaS, IaaS, SaaS, PaaS"
               ]
              },
              {
               "nr": "b",
               "operator": "erstellen",
               "text": [
                "Die Klinik möchte wissen, wie viele Termine je Tierart gebucht sind. Erstellen Sie eine SQL-Anweisung, die je Tierart die Anzahl der Termine ausgibt. Die Spalte mit der Anzahl soll „Anzahl“ heißen."
               ],
               "punkte": 4,
               "antwort": {
                "form": "sql",
                "datenbank": "6",
                "muster": "SELECT Tierart, COUNT(*) AS Anzahl FROM Termin GROUP BY Tierart",
                "punkte_ergebnis": 3,
                "gegenproben": [
                 "SELECT Tierart FROM Termin"
                ]
               },
               "loesung": [
                "SELECT Tierart, COUNT(*) AS Anzahl",
                "FROM Termin",
                "GROUP BY Tierart;"
               ],
               "hinweise": [
                {
                 "text": "Spaltenname Anzahl per Alias",
                 "punkte": 1
                }
               ],
               "anlagen": [
                "6"
               ],
               "angaben": 1
              },
              {
               "nr": "c",
               "operator": "ermitteln",
               "text": [
                "Der Anbieter einer Praxissoftware legt seine Vertragsbedingungen vor (Anlage 1). Ermitteln Sie, welche Aussagen nach Anlage 1 zutreffen."
               ],
               "punkte": 3,
               "antwort": {
                "form": "auswahl",
                "optionen": [
                 "Geplante Wartungen zählen nicht als Ausfallzeit.",
                 "Bei einer Verfügbarkeit von 99,5 % in einem Monat gibt es keine Gutschrift.",
                 "Bei einem kritischen Fehler meldet sich der Anbieter innerhalb einer Stunde.",
                 "Die Daten liegen in Rechenzentren in den USA."
                ],
                "richtig": [
                 0,
                 2
                ]
               },
               "anlagen": [
                "1"
               ],
               "englisch": true,
               "loesung": [
                "Zutreffend: Wartungen zählen nicht als Ausfall; Reaktion bei kritischen Fehlern innerhalb einer Stunde."
               ]
              },
              {
               "nr": "d",
               "operator": "berechnen",
               "text": [
                "Berechnen Sie die Ausfallzeit in Minuten, die der Anbieter in einem Monat mit 30 Tagen höchstens haben darf, ohne gegen die zugesicherte Verfügbarkeit aus Anlage 1 zu verstoßen."
               ],
               "punkte": 4,
               "antwort": {
                "form": "rechnen",
                "einheit": "Minuten",
                "ergebnis": 43.2,
                "toleranz": 0.05,
                "punkte_ergebnis": 2
               },
               "anlagen": [
                "1"
               ],
               "loesung": [
                "30 Tage × 24 h × 60 min = 43 200 min",
                "100 % − 99,9 % = 0,1 %",
                "0,1 % von 43 200 min = 43,2 min"
               ],
               "hinweise": [
                {
                 "text": "Minuten im Monat berechnet",
                 "punkte": 1
                },
                {
                 "text": "zulässiger Anteil 0,1 % angesetzt",
                 "punkte": 1
                }
               ]
              },
              {
               "nr": "e",
               "operator": "begruenden",
               "text": [
                "Begründen Sie, ob die zugesicherte Verfügbarkeit für den Notdienst der Klinik ausreicht."
               ],
               "punkte": 3,
               "antwort": {
                "form": "zeilen",
                "zeilen": 4
               },
               "loesung": [
                "Bis zu 43 Minuten Ausfall im Monat sind erlaubt, der Ausfall kann auch nachts im Notdienst liegen.",
                "Im Notdienst werden Befunde und Medikamente sofort gebraucht.",
                "Die Klinik braucht deshalb einen Notfallplan (Ausdrucke, Zugriff im Nur-Lese-Modus) oder eine höhere Verfügbarkeit; eine Begründung für „reicht“ mit Notfallplan wird auch gewertet."
               ],
               "hinweise": [
                {
                 "text": "erlaubte Ausfallzeit auf den Notdienst bezogen",
                 "punkte": 1
                },
                {
                 "text": "Folge für die Behandlung genannt",
                 "punkte": 1
                },
                {
                 "text": "Entscheidung schlüssig begründet",
                 "punkte": 1
                }
               ]
              },
              {
               "nr": "f",
               "operator": "nennen",
               "text": [
                "Nennen Sie drei Punkte, die die Klinik vor dem Umzug vertraglich mit dem Anbieter regeln muss."
               ],
               "punkte": 3,
               "angaben": 3,
               "antwort": {
                "form": "angaben"
               },
               "loesung": [
                "Vertrag zur Auftragsverarbeitung nach DSGVO",
                "Standort der Daten",
                "Kündigung und Rückgabe der Daten in einem lesbaren Format",
                "Supportzeiten und Reaktionszeiten",
                "Verschlüsselung und Sicherung der Daten"
               ]
              }
             ]
            },
            {
             "titel": "Stromversorgung und Speicher",
             "punkte": 24,
             "einleitung": [
              "Für den Serverraum der Klinik soll eine neue unterbrechungsfreie Stromversorgung (USV) beschafft werden. Die Geräte stehen in Anlage 2."
             ],
             "teile": [
              {
               "nr": "a",
               "operator": "berechnen",
               "text": [
                "Berechnen Sie die gesamte Leistungsaufnahme der Geräte aus Anlage 2 in Watt."
               ],
               "punkte": 3,
               "antwort": {
                "form": "rechnen",
                "einheit": "W",
                "ergebnis": 830,
                "toleranz": 0,
                "punkte_ergebnis": 2
               },
               "anlagen": [
                "2"
               ],
               "loesung": [
                "2 × 320 W + 85 W + 55 W + 30 W + 20 W = 830 W"
               ],
               "hinweise": [
                {
                 "text": "Anzahl der Server beachtet",
                 "punkte": 1
                }
               ]
              },
              {
               "nr": "b",
               "operator": "skizzieren",
               "text": [
                "Im Jahr 2026 gab es im Januar 2, im Februar 0, im März 3 und im April 1 Stromausfall. Skizzieren Sie die Zahlen als Säulendiagramm mit beschrifteten Achsen."
               ],
               "punkte": 4,
               "antwort": {
                "form": "achsen",
                "arten": [
                 "saeulen",
                 "linie"
                ],
                "punkte_werte": 2,
                "muster": {
                 "art": "saeulen",
                 "x_titel": "Monat",
                 "y_titel": "Stromausfälle",
                 "einheit": "Anzahl",
                 "kategorien": [
                  "Jan",
                  "Feb",
                  "Mär",
                  "Apr"
                 ],
                 "reihen": [
                  {
                   "name": "2026",
                   "werte": [
                    2,
                    0,
                    3,
                    1
                   ]
                  }
                 ]
                }
               },
               "loesung": [
                "Säulendiagramm: Jan 2, Feb 0, Mär 3, Apr 1; x-Achse Monat, y-Achse Anzahl Stromausfälle."
               ],
               "hinweise": [
                {
                 "text": "Achsen beschriftet",
                 "punkte": 2
                }
               ],
               "angaben": 1
              },
              {
               "nr": "c",
               "operator": "berechnen",
               "text": [
                "Die Batterien der USV liefern nutzbar 600 Wh. Berechnen Sie die Überbrückungszeit bei der Last aus a) in Minuten. Runden Sie auf eine Nachkommastelle."
               ],
               "punkte": 4,
               "antwort": {
                "form": "rechnen",
                "einheit": "Minuten",
                "ergebnis": 43.4,
                "toleranz": 0.05,
                "ersatz_ergebnis": 40,
                "punkte_ergebnis": 2
               },
               "ersatzwert": {
                "bezug": "2a",
                "text": "Falls Sie a) nicht lösen konnten, rechnen Sie mit 900 W."
               },
               "loesung": [
                "600 Wh ÷ 830 W ≈ 0,7229 h",
                "0,7229 h × 60 ≈ 43,4 min",
                "Mit dem Ersatzwert: 600 Wh ÷ 900 W × 60 = 40,0 min"
               ],
               "hinweise": [
                {
                 "text": "Energie durch Leistung geteilt",
                 "punkte": 1
                },
                {
                 "text": "Stunden in Minuten umgerechnet",
                 "punkte": 1
                }
               ]
              },
              {
               "nr": "d",
               "operator": "zeichnen",
               "text": [
                "Der Einbau der USV wird als kleines Projekt geplant. Zeichnen Sie den Netzplan mit Vorgangsknoten. Tragen Sie FAZ, FEZ, SAZ, SEZ, GP und FP ein und kennzeichnen Sie den kritischen Pfad."
               ],
               "punkte": 4,
               "antwort": {
                "form": "netzplan",
                "einheit": "Tage",
                "modus": "zeichnen",
                "vorgaenge": [
                 {
                  "id": "A",
                  "name": "USV bestellen",
                  "dauer": 3,
                  "vor": []
                 },
                 {
                  "id": "B",
                  "name": "Elektriker",
                  "dauer": 5,
                  "vor": [
                   "A"
                  ]
                 },
                 {
                  "id": "C",
                  "name": "Rack umbauen",
                  "dauer": 2,
                  "vor": [
                   "A"
                  ]
                 },
                 {
                  "id": "D",
                  "name": "USV einbauen",
                  "dauer": 4,
                  "vor": [
                   "B",
                   "C"
                  ]
                 }
                ],
                "felder": [
                 "faz",
                 "fez",
                 "saz",
                 "sez",
                 "gp",
                 "fp"
                ],
                "vorgegeben": [
                 "A.faz",
                 "A.fez"
                ],
                "punkte_pfeile": 1,
                "punkte_werte": 2,
                "punkte_pfad": 1
               },
               "loesung": [
                "Kritischer Pfad: A – B – D, Projektdauer 12 Tage.",
                "C hat 3 Tage Gesamtpuffer und 3 Tage freien Puffer."
               ],
               "angaben": 1
              },
              {
               "nr": "e",
               "operator": "ergaenzen",
               "text": [
                "Das NAS bekommt vier Festplatten mit je 8 TB. Ergänzen Sie die Tabelle. Die erste Zeile ist ein Beispiel."
               ],
               "punkte": 6,
               "antwort": {
                "form": "tabelle",
                "spalten": [
                 "RAID-Level",
                 "Nutzbare Kapazität",
                 "Platten, die sicher ausfallen dürfen"
                ],
                "zeilen": [
                 [
                  "RAID 0",
                  "32 TB",
                  "0"
                 ],
                 [
                  "RAID 5",
                  {
                   "loesung": [
                    "24 TB",
                    "24"
                   ],
                   "punkte": 1
                  },
                  {
                   "loesung": [
                    "1"
                   ],
                   "punkte": 1
                  }
                 ],
                 [
                  "RAID 6",
                  {
                   "loesung": [
                    "16 TB",
                    "16"
                   ],
                   "punkte": 1
                  },
                  {
                   "loesung": [
                    "2"
                   ],
                   "punkte": 1
                  }
                 ],
                 [
                  "RAID 10",
                  {
                   "loesung": [
                    "16 TB",
                    "16"
                   ],
                   "punkte": 1
                  },
                  {
                   "loesung": [
                    "1"
                   ],
                   "punkte": 1
                  }
                 ]
                ]
               },
               "loesung": [
                "RAID 5: 24 TB, 1 Platte",
                "RAID 6: 16 TB, 2 Platten",
                "RAID 10: 16 TB, sicher 1 Platte (2 nur, wenn sie in verschiedenen Spiegeln liegen)"
               ]
              },
              {
               "nr": "f",
               "operator": "begruenden",
               "text": [
                "Begründen Sie, warum ein RAID keine Datensicherung ersetzt."
               ],
               "punkte": 3,
               "antwort": {
                "form": "zeilen",
                "zeilen": 4
               },
               "loesung": [
                "Ein RAID schützt nur vor dem Ausfall einzelner Platten.",
                "Gelöschte, überschriebene oder verschlüsselte Daten (Schadsoftware) werden sofort auf alle Platten übernommen.",
                "Bei Brand oder Diebstahl des Geräts sind alle Platten zugleich weg."
               ],
               "hinweise": [
                {
                 "text": "Zweck des RAID genannt",
                 "punkte": 1
                },
                {
                 "text": "Fehler wird auf alle Platten übernommen",
                 "punkte": 1
                },
                {
                 "text": "Gefahr für das ganze Gerät genannt",
                 "punkte": 1
                }
               ]
              }
             ]
            },
            {
             "titel": "Sicherheit und Zertifikate",
             "punkte": 26,
             "einleitung": [
              "Die Klinik bewertet ihre Risiken nach Anlage 3. Risikowert = Eintritt × Schaden. Regel der Klinik: ab 9 vermindern, von 5 bis 8 übertragen, bis 4 akzeptieren."
             ],
             "teile": [
              {
               "nr": "a",
               "operator": "ergaenzen",
               "text": [
                "Ergänzen Sie die Tabelle mit Risikowert und Behandlung nach der Regel der Klinik. Die erste Zeile ist ein Beispiel."
               ],
               "punkte": 6,
               "antwort": {
                "form": "tabelle",
                "spalten": [
                 "Bedrohung",
                 "Risikowert",
                 "Behandlung"
                ],
                "zeilen": [
                 [
                  "Schadsoftware über E-Mail-Anhang",
                  "12",
                  "vermindern"
                 ],
                 [
                  "Brand im Serverraum",
                  {
                   "loesung": [
                    "8"
                   ],
                   "punkte": 1
                  },
                  {
                   "loesung": [
                    "übertragen"
                   ],
                   "punkte": 1
                  }
                 ],
                 [
                  "Ausfall des Internetanschlusses",
                  {
                   "loesung": [
                    "6"
                   ],
                   "punkte": 1
                  },
                  {
                   "loesung": [
                    "übertragen"
                   ],
                   "punkte": 1
                  }
                 ],
                 [
                  "Defekt eines Etikettendruckers",
                  {
                   "loesung": [
                    "2"
                   ],
                   "punkte": 1
                  },
                  {
                   "loesung": [
                    "akzeptieren"
                   ],
                   "punkte": 1
                  }
                 ]
                ]
               },
               "anlagen": [
                "3"
               ],
               "loesung": [
                "Brand 2 × 4 = 8, übertragen",
                "Internet 2 × 3 = 6, übertragen",
                "Etikettendrucker 2 × 1 = 2, akzeptieren"
               ]
              },
              {
               "nr": "b",
               "operator": "skizzieren",
               "text": [
                "Skizzieren Sie den Ablauf eines Notfalls am Empfang als eEPK. Verwenden Sie die Sinnbilder aus Anlage 7."
               ],
               "punkte": 4,
               "antwort": {
                "form": "zeichnen",
                "diagramm": "epk",
                "muster": {
                 "art": "epk",
                 "elemente": [
                  {
                   "id": "e1",
                   "typ": "ereignis",
                   "text": "Notfall gemeldet",
                   "x": 0,
                   "y": 0
                  },
                  {
                   "id": "f1",
                   "typ": "funktion",
                   "text": "Dringlichkeit prüfen",
                   "x": 0,
                   "y": 1
                  },
                  {
                   "id": "o1",
                   "typ": "org",
                   "text": "Empfang",
                   "x": 1,
                   "y": 1
                  },
                  {
                   "id": "i1",
                   "typ": "info",
                   "text": "Patientenakte",
                   "x": 1,
                   "y": 0
                  },
                  {
                   "id": "x1",
                   "typ": "xor",
                   "x": 0,
                   "y": 2
                  },
                  {
                   "id": "e2",
                   "typ": "ereignis",
                   "text": "Lebensgefahr",
                   "x": 0,
                   "y": 3
                  },
                  {
                   "id": "e3",
                   "typ": "ereignis",
                   "text": "keine Lebensgefahr",
                   "x": 1,
                   "y": 3
                  },
                  {
                   "id": "f2",
                   "typ": "funktion",
                   "text": "sofort behandeln",
                   "x": 0,
                   "y": 4
                  },
                  {
                   "id": "f3",
                   "typ": "funktion",
                   "text": "Termin vergeben",
                   "x": 1,
                   "y": 4
                  },
                  {
                   "id": "x2",
                   "typ": "xor",
                   "x": 0,
                   "y": 5
                  },
                  {
                   "id": "e4",
                   "typ": "ereignis",
                   "text": "Notfall versorgt",
                   "x": 0,
                   "y": 6
                  }
                 ],
                 "verbindungen": [
                  {
                   "von": "e1",
                   "nach": "f1",
                   "typ": "fluss"
                  },
                  {
                   "von": "o1",
                   "nach": "f1",
                   "typ": "zuordnung"
                  },
                  {
                   "von": "i1",
                   "nach": "f1",
                   "typ": "zuordnung",
                   "richtung": "ein"
                  },
                  {
                   "von": "f1",
                   "nach": "x1",
                   "typ": "fluss"
                  },
                  {
                   "von": "x1",
                   "nach": "e2",
                   "typ": "fluss"
                  },
                  {
                   "von": "x1",
                   "nach": "e3",
                   "typ": "fluss"
                  },
                  {
                   "von": "e2",
                   "nach": "f2",
                   "typ": "fluss"
                  },
                  {
                   "von": "e3",
                   "nach": "f3",
                   "typ": "fluss"
                  },
                  {
                   "von": "f2",
                   "nach": "x2",
                   "typ": "fluss"
                  },
                  {
                   "von": "f3",
                   "nach": "x2",
                   "typ": "fluss"
                  },
                  {
                   "von": "x2",
                   "nach": "e4",
                   "typ": "fluss"
                  }
                 ]
                }
               },
               "loesung": [
                "eEPK: Notfall gemeldet → Dringlichkeit prüfen (Empfang, Patientenakte) → XOR → Lebensgefahr / keine Lebensgefahr → …"
               ],
               "hinweise": [
                {
                 "text": "Ablauf mit XOR richtig verzweigt",
                 "punkte": 4
                }
               ],
               "anlagen": [
                "7"
               ],
               "angaben": 1
              },
              {
               "nr": "c",
               "operator": "nennen",
               "text": [
                "Nennen Sie drei technische Maßnahmen, die das Risiko durch Schadsoftware in E-Mail-Anhängen vermindern."
               ],
               "punkte": 3,
               "angaben": 3,
               "antwort": {
                "form": "angaben"
               },
               "loesung": [
                "Anhänge im Mail-Gateway prüfen und gefährliche Dateitypen sperren",
                "Makros in Office-Dateien sperren",
                "Virenschutz aktuell halten",
                "Sicherungen offline oder unveränderbar aufbewahren",
                "Benutzer ohne Administratorrechte arbeiten lassen"
               ]
              },
              {
               "nr": "d",
               "operator": "beschreiben",
               "text": [
                "Das Online-Terminbuch der Klinik ist über HTTPS erreichbar. Beschreiben Sie drei Prüfungen, die der Browser beim Serverzertifikat vornimmt."
               ],
               "punkte": 6,
               "angaben": 3,
               "antwort": {
                "form": "zeilen",
                "zeilen": 6
               },
               "loesung": [
                "Gültigkeitszeitraum: das Zertifikat ist nicht abgelaufen und schon gültig.",
                "Name: die aufgerufene Adresse steht im Zertifikat (Subject Alternative Name).",
                "Vertrauenskette: die Signatur führt über Zwischenzertifikate zu einer vertrauenswürdigen Stammzertifizierungsstelle.",
                "Sperrstatus: das Zertifikat ist nicht widerrufen (OCSP oder Sperrliste)."
               ],
               "hinweise": [
                {
                 "text": "erste Prüfung beschrieben",
                 "punkte": 2
                },
                {
                 "text": "zweite Prüfung beschrieben",
                 "punkte": 2
                },
                {
                 "text": "dritte Prüfung beschrieben",
                 "punkte": 2
                }
               ]
              },
              {
               "nr": "e",
               "operator": "nennen",
               "text": [
                "Nennen Sie drei Angaben, die in einem X.509-Serverzertifikat stehen."
               ],
               "punkte": 3,
               "angaben": 3,
               "antwort": {
                "form": "angaben"
               },
               "loesung": [
                "Name des Servers (Subject, Subject Alternative Name)",
                "öffentlicher Schlüssel",
                "Aussteller (Zertifizierungsstelle)",
                "Gültig von und bis",
                "Seriennummer",
                "Signatur der Zertifizierungsstelle"
               ]
              },
              {
               "nr": "f",
               "operator": "zeichnen",
               "text": [
                "Anlage 8 zeigt die Terminbuchung bis zur Antwort der Praxissoftware. Ergänzen Sie das Sequenzdiagramm um die Antwort an den Tierhalter: Bestätigung, wenn ein Platz frei ist, sonst Vorschlag eines anderen Tages."
               ],
               "punkte": 4,
               "antwort": {
                "form": "zeichnen",
                "diagramm": "sequenz",
                "muster": {
                 "art": "sequenz",
                 "teilnehmer": [
                  {
                   "id": "k",
                   "typ": "akteur",
                   "text": "Tierhalter"
                  },
                  {
                   "id": "w",
                   "typ": "objekt",
                   "text": ":Terminbuch"
                  },
                  {
                   "id": "p",
                   "typ": "objekt",
                   "text": ":Praxissoftware"
                  }
                 ],
                 "nachrichten": [
                  {
                   "von": "k",
                   "nach": "w",
                   "text": "terminWaehlen(tag)",
                   "typ": "synchron"
                  },
                  {
                   "von": "w",
                   "nach": "p",
                   "text": "freiePlaetze(tag)",
                   "typ": "synchron"
                  },
                  {
                   "von": "p",
                   "nach": "w",
                   "text": "plaetze",
                   "typ": "antwort"
                  },
                  {
                   "von": "w",
                   "nach": "k",
                   "text": "bestaetigung",
                   "typ": "antwort"
                  },
                  {
                   "von": "w",
                   "nach": "k",
                   "text": "anderenTagVorschlagen",
                   "typ": "antwort"
                  }
                 ],
                 "fragmente": [
                  {
                   "typ": "alt",
                   "bedingung": "[Platz frei]",
                   "von": 3,
                   "bis": 4,
                   "sonst_ab": 4,
                   "sonst_bedingung": "[else]"
                  }
                 ]
                },
                "vorgabe": {
                 "art": "sequenz",
                 "teilnehmer": [
                  {
                   "id": "k",
                   "typ": "akteur",
                   "text": "Tierhalter"
                  },
                  {
                   "id": "w",
                   "typ": "objekt",
                   "text": ":Terminbuch"
                  },
                  {
                   "id": "p",
                   "typ": "objekt",
                   "text": ":Praxissoftware"
                  }
                 ],
                 "nachrichten": [
                  {
                   "von": "k",
                   "nach": "w",
                   "text": "terminWaehlen(tag)",
                   "typ": "synchron"
                  },
                  {
                   "von": "w",
                   "nach": "p",
                   "text": "freiePlaetze(tag)",
                   "typ": "synchron"
                  },
                  {
                   "von": "p",
                   "nach": "w",
                   "text": "plaetze",
                   "typ": "antwort"
                  }
                 ]
                }
               },
               "loesung": [
                "Nach „plaetze“: alt [Platz frei] bestaetigung an den Tierhalter, [else] anderenTagVorschlagen."
               ],
               "hinweise": [
                {
                 "text": "alt-Fragment mit Bedingungen",
                 "punkte": 4
                }
               ],
               "anlagen": [
                "8"
               ],
               "angaben": 1
              }
             ]
            },
            {
             "titel": "Sicherungen prüfen",
             "punkte": 28,
             "einleitung": [
              "Jede Nacht laufen drei Sicherungsaufträge. Ein Skript wertet das Protokoll aus (Anlagen 4 und 5)."
             ],
             "teile": [
              {
               "nr": "a",
               "operator": "ergaenzen",
               "text": [
                "Führen Sie mit dem Protokoll aus Anlage 5 einen Schreibtischtest des Pseudocodes aus Anlage 4 durch. Tragen Sie je Schritt nur die Werte ein, die in dieser Zeile zugewiesen oder ausgegeben werden. Die ersten drei Schritte sind vorgegeben."
               ],
               "punkte": 6,
               "antwort": {
                "form": "schreibtischtest",
                "code": "4",
                "spalten": [
                 "i",
                 "fehler",
                 "summeGB",
                 "Ausgabe"
                ],
                "leer_unveraendert": true,
                "schritte": [
                 {
                  "zeile": 1,
                  "werte": [
                   "",
                   "0",
                   "",
                   ""
                  ]
                 },
                 {
                  "zeile": 2,
                  "werte": [
                   "",
                   "",
                   "0",
                   ""
                  ]
                 },
                 {
                  "zeile": 3,
                  "werte": [
                   "1",
                   "",
                   "",
                   ""
                  ]
                 },
                 {
                  "zeile": 5,
                  "werte": [
                   "",
                   "",
                   {
                    "loesung": [
                     "120"
                    ],
                    "punkte": 1
                   },
                   ""
                  ]
                 },
                 {
                  "zeile": 3,
                  "werte": [
                   {
                    "loesung": [
                     "2"
                    ],
                    "punkte": 1
                   },
                   "",
                   "",
                   ""
                  ]
                 },
                 {
                  "zeile": 7,
                  "werte": [
                   "",
                   {
                    "loesung": [
                     "1"
                    ],
                    "punkte": 1
                   },
                   "",
                   ""
                  ]
                 },
                 {
                  "zeile": 3,
                  "werte": [
                   {
                    "loesung": [
                     "3"
                    ],
                    "punkte": 1
                   },
                   "",
                   "",
                   ""
                  ]
                 },
                 {
                  "zeile": 5,
                  "werte": [
                   "",
                   "",
                   {
                    "loesung": [
                     "205"
                    ],
                    "punkte": 1
                   },
                   ""
                  ]
                 },
                 {
                  "zeile": 10,
                  "werte": [
                   "",
                   "",
                   "",
                   {
                    "loesung": [
                     "1, 205",
                     "1,205",
                     "1 205",
                     "1; 205",
                     "1;205",
                     "1 und 205"
                    ],
                    "punkte": 1
                   }
                  ]
                 }
                ]
               },
               "anlagen": [
                "4",
                "5"
               ],
               "loesung": [
                "Zeile 5: summeGB = 120",
                "Zeile 3: i = 2",
                "Zeile 7: fehler = 1",
                "Zeile 3: i = 3",
                "Zeile 5: summeGB = 205",
                "Zeile 10: Ausgabe 1, 205"
               ]
              },
              {
               "nr": "b",
               "operator": "erstellen",
               "text": [
                "Ein Tierhalter kann mehrere Tiere haben. Ergänzen Sie das relationale Modell um die Tabelle Tier mit Primär- und Fremdschlüssel."
               ],
               "punkte": 4,
               "antwort": {
                "form": "relational",
                "vorgabe": [
                 {
                  "name": "Tierhalter",
                  "attribute": [
                   {
                    "name": "HalterNr",
                    "pk": true
                   },
                   {
                    "name": "Name"
                   }
                  ]
                 }
                ],
                "muster": [
                 {
                  "name": "Tierhalter",
                  "attribute": [
                   {
                    "name": "HalterNr",
                    "pk": true
                   },
                   {
                    "name": "Name"
                   }
                  ]
                 },
                 {
                  "name": "Tier",
                  "attribute": [
                   {
                    "name": "TierNr",
                    "pk": true
                   },
                   {
                    "name": "Name"
                   },
                   {
                    "name": "HalterNr",
                    "fk": "Tierhalter"
                   }
                  ]
                 }
                ]
               },
               "loesung": [
                "Tierhalter(HalterNr [PK], Name)",
                "Tier(TierNr [PK], Name, HalterNr [FK Tierhalter])"
               ],
               "hinweise": [
                {
                 "text": "Tabelle Tier mit Fremdschlüssel",
                 "punkte": 4
                }
               ],
               "angaben": 1
              },
              {
               "nr": "c",
               "operator": "ergaenzen",
               "text": [
                "Erweitern Sie den Pseudocode um die Ausgabe „Sicherung prüfen!“, wenn mindestens ein Auftrag fehlgeschlagen ist. Nennen Sie die Stelle, an der Ihre Zeilen stehen."
               ],
               "punkte": 4,
               "antwort": {
                "form": "zeilen",
                "zeilen": 4
               },
               "anlagen": [
                "4"
               ],
               "loesung": [
                "nach Zeile 10 (oder nach Zeile 9):",
                "WENN fehler > 0 DANN",
                "    AUSGABE \"Sicherung prüfen!\"",
                "ENDE WENN"
               ],
               "hinweise": [
                {
                 "text": "Stelle nach der Schleife",
                 "punkte": 1
                },
                {
                 "text": "Bedingung fehler > 0",
                 "punkte": 2
                },
                {
                 "text": "Ausgabe im Zweig",
                 "punkte": 1
                }
               ]
              },
              {
               "nr": "d",
               "operator": "berechnen",
               "text": [
                "Eine Vollsicherung umfasst 1,2 TB und läuft über eine Leitung mit 1 Gbit/s, von der 75 % nutzbar sind. Berechnen Sie die Dauer in Stunden. Runden Sie auf zwei Nachkommastellen (1 TB = 10¹² Byte)."
               ],
               "punkte": 4,
               "antwort": {
                "form": "rechnen",
                "einheit": "h",
                "ergebnis": 3.56,
                "toleranz": 0.005,
                "punkte_ergebnis": 2
               },
               "loesung": [
                "1,2 × 10¹² Byte × 8 = 9,6 × 10¹² bit",
                "nutzbar 0,75 × 10⁹ bit/s",
                "9,6 × 10¹² ÷ 0,75 × 10⁹ = 12 800 s",
                "12 800 s ÷ 3 600 ≈ 3,56 h"
               ],
               "hinweise": [
                {
                 "text": "Byte in Bit umgerechnet",
                 "punkte": 1
                },
                {
                 "text": "nutzbare Datenrate angesetzt",
                 "punkte": 1
                }
               ]
              },
              {
               "nr": "e",
               "operator": "berechnen",
               "text": [
                "Täglich ändern sich 3 % der Daten. Berechnen Sie die Dauer einer inkrementellen Sicherung in Minuten unter den Bedingungen aus d). Runden Sie auf eine Nachkommastelle."
               ],
               "punkte": 4,
               "antwort": {
                "form": "rechnen",
                "einheit": "Minuten",
                "ergebnis": 6.4,
                "toleranz": 0.05,
                "ersatz_ergebnis": 7.2,
                "punkte_ergebnis": 2
               },
               "ersatzwert": {
                "bezug": "4d",
                "text": "Falls Sie d) nicht lösen konnten, rechnen Sie mit 4 Stunden."
               },
               "loesung": [
                "3,56 h × 60 = 213,6 min",
                "213,6 min × 0,03 ≈ 6,4 min",
                "Mit dem Ersatzwert: 4 h × 60 × 0,03 = 7,2 min"
               ],
               "hinweise": [
                {
                 "text": "Stunden in Minuten umgerechnet",
                 "punkte": 1
                },
                {
                 "text": "Anteil 3 % angesetzt",
                 "punkte": 1
                }
               ]
              },
              {
               "nr": "f",
               "operator": "skizzieren",
               "text": [
                "Skizzieren Sie, wie die Klinik die 3-2-1-Regel mit ihren Geräten umsetzt."
               ],
               "punkte": 4,
               "antwort": {
                "form": "skizze",
                "hintergrund": "kaestchen",
                "muster": [
                 "NAS im Serverraum, Kopie auf USB-Platte im Tresor, Kopie in der Cloud",
                 "Pfeile von Server zu allen drei Zielen"
                ]
               },
               "loesung": [
                "Skizze: Server → NAS (Medium 1), → USB-Platte (Medium 2), → Cloud (außer Haus)."
               ],
               "hinweise": [
                {
                 "text": "drei Kopien, zwei Medien, eine außer Haus",
                 "punkte": 4
                }
               ],
               "angaben": 1
              },
              {
               "nr": "g",
               "operator": "nennen",
               "text": [
                "Nennen Sie zwei Orte für die Kopie außer Haus."
               ],
               "punkte": 2,
               "angaben": 2,
               "antwort": {
                "form": "angaben"
               },
               "loesung": [
                "Cloud-Speicher eines Anbieters in der EU",
                "Bankschließfach",
                "zweiter Standort (z. B. Rechenzentrum des Dienstleisters)",
                "Tresor in einem anderen Gebäude"
               ]
              }
             ]
            }
           ],
           "zeitfrage": {
            "text": "Wie sind Sie mit der Zeit ausgekommen?",
            "optionen": [
             "Die Zeit hat gut gereicht.",
             "Die Zeit war knapp.",
             "Die Zeit hat nicht gereicht."
            ]
           }
          }
         ]
        }
        """;
}
