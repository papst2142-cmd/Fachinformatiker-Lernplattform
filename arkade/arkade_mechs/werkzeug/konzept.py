import re,sys
sys.path.insert(0,'/tmp/mx3')
from regeln import *
t=open('/home/user/fi-austausch/anlagen/MX-2_Konzept_Mechs_Fassung2.md').read()
def r(a,b,n=1):
    global t
    assert t.count(a)>=1,a[:80]; t=t.replace(a,b)
def zw(a,b,neu):
    global t
    i=t.index(a); j=t.index(b,i); t=t[:i]+neu+t[j:]
def prozent(x): return {200:'**×2**',50:'½',25:'¼',0:'0'}.get(x,f'{x} %')
K='| '+' | '.join(ART)+' |'; L='|---|'+'---|'*6
TS='| Schildart '+K+'\n'+L+'\n'+'\n'.join(f"| {n} | "+' | '.join((f"geht hindurch" if d==100 else ('spiegelt zurück' if w==0 else prozent(w))+(f" ({d} % hindurch)" if d else '')) for w,d in zip(a,b))+' |' for n,(a,b,c) in SCH.items())
TP='| Panzerung '+K+'\n'+L+'\n'+'\n'.join(f"| {n} | "+' | '.join(prozent(x) for x in v)+' |' for n,v in PAN.items())
INFO={
'Maschinengewehr':('leichtes Dauerfeuer, trifft auch schnelle Ziele','kühl, viel Munition','wenig Wucht je Schuss','Start'),
'Gatling':('läuft erst an, dann Kugelregen; je länger, desto enger','viel Schaden durch den Schild auf die Panzerung','Anlauf, macht beim Feuern langsam','Story, Kapitel 2'),
'Präzisionsgewehr':('Einzelschuss, ein sauberer Treffer auf ein Gelenk zählt doppelt','große Reichweite, kühl','Fehlschuss kostet Zeit','Arena, Liga 1'),
'Streukanone':('Fächer aus Schrot, nah vernichtend','trifft fast immer, stößt zurück','ab 15 m schwach','Arena, Liga 1'),
'Schienenkanone':('laden, loslassen, durchschlägt alles in einer Linie','trifft zwei Gegner und Deckung zugleich','stehen bleiben, enormer Energiebedarf','Story, Kapitel 6'),
'Kanone':('wuchtiger Einzelschuss mit kleiner Explosion','bringt Gegner aus dem Tritt','lädt langsam, Geschoss braucht Zeit','Start'),
'Granatwerfer':('Granaten springen vom Boden und von Wänden ab','über Deckung und um Ecken','man muss den Bogen treffen','Arena, Liga 2'),
'Lasergewehr':('Strahl, den man auf dem Ziel hält; wird mit der Zeit stärker','trifft sofort','Ziel verloren heißt von vorn','Story, Kapitel 3'),
'Impulslaser':('drei schnelle Lichtblitze je Druck','trifft sofort, leicht und sparsam','man muss genau im Takt drücken','Bauplan, Kapitel 2'),
'Plasmawerfer':('langsame Kugel, die beim Einschlag eine Lache hinterlässt','reißt Schilde weg, sperrt Wege','langsam, gut auszuweichen','Bauplan, Kapitel 4'),
'Flammenwerfer':('Flammenkegel, treibt die Hitze des Gegners hoch','kann ihn zum Abschalten zwingen','nur ganz nah','Arena, Liga 3'),
'Blitzwerfer':('Blitz springt auf nahe Gegner und Metall über','stört Module, holt Schweber herunter','mittlere Reichweite','Bauplan, Kapitel 4'),
'Säurespritze':('Säurestrahl im Bogen, frisst weiter, wenn man längst weg ist','geht durch jeden Schild, macht Panzerung weich','wirkt langsam, kurzer Bogen','Bauplan, Kapitel 3'),
'Hammer':('Schlag mit Ausholen, wirft um','braucht kaum Energie, bricht den Frontschild','nur ganz nah, langsam','Arena, Boss Liga 1'),
'Säge':('festhalten und ein Bauteil abtrennen','trennt Arme und Schultern am schnellsten','man klebt am Gegner','Story, Kapitel 2'),
'Greifer':('zieht Gegner heran oder sich selbst zur Deckung','öffnet Kisten, holt Gegner aus der Kuppel','kaum Schaden','Start der Story'),
'Raketenwerfer':('ungelenkte Raketen geradeaus, große Explosion','stark gegen Gruppen und Deckung','langsam, wenig Munition','Start'),
'Suchraketen':('erst das Ziel erfassen, dann fliegen sie selbst','trifft Schweber und schnelle Gegner','Täuschkörper lenken sie ab','Arena, Liga 2'),
'Schwarmraketen':('zwanzig kleine Raketen, die sich verteilen','trifft alle Zonen, überlastet Abwehr','lange Nachladezeit','Bauplan, Kapitel 5'),
'Mörser':('hoher Bogen auf einen Punkt am Boden','trifft hinter Schildwand und Deckung','langsam, Schatten verrät den Einschlag','Start'),
'Brandmörser':('setzt eine Fläche in Brand','sperrt Wege, heizt Gegner auf','wirkt nur, wer darin stehen bleibt','Arena, Liga 4'),
'Schulter-MG':('schießt selbst auf das Ziel, das du ansiehst','Hände frei für andere Waffen','ungenau auf weite Sicht','Bauplan, Kapitel 3'),
'Schulterlaser':('schneidet eine Linie quer durch die Arena','trifft mehrere, bricht Aufstellschilde','muss vorher ausklappen','Bauplan, Kapitel 5'),
'Drohnen':('zwei Drohnen kreisen um den Gegner und schießen allein','greifen von hinten an, umgehen Frontschilde','lassen sich abschießen','Arena, Liga 5'),
'Säurekapseln':('Kapseln bleiben kleben und platzen nacheinander','durch jeden Schild, auch auf Vorrat','Wirkung kommt spät','Bauplan, Kapitel 5'),
'Störwerfer':('Störfeld: Schilde laden darin nicht nach','lähmt Schild und Zielhilfe','kaum eigener Schaden','Story, Kapitel 4')}
assert set(INFO)==set(W)
AW={0:'Projektil',1:'',2:'Energie',3:'Hitze',4:'Strom',5:'Korrosion'}
FORM={'Kanone':'Projektil','Granatwerfer':'Wurf','Hammer':'Nahkampf','Säge':'Nahkampf','Greifer':'Werkzeug','Raketenwerfer':'Rakete','Suchraketen':'Rakete','Schwarmraketen':'Rakete','Mörser':'Wurf','Brandmörser':'Wurf','Säurespritze':'Strahl','Säurekapseln':'Wurf','Flammenwerfer':'Strahl','Störwerfer':'Feld','Drohnen':'Helfer'}
def form(n):return FORM.get(n,'Projektil' if W[n][1]==0 else 'Energie')
TW='| Nr. | Waffe | Bauart | Schadensart | So spielt sie sich | Stärke | Schwäche | Energie | Gewicht | Hitze | Woher |\n'+'|---'*11+'|\n'
nr=0
for platz,ti in (('A','Arm'),('S','Schulter')):
    for n,(p,a,e,g,h,d) in W.items():
        if p!=platz: continue
        nr+=1; i=INFO[n]; TW+=f'| {nr} | **{n}** ({ti}) | {form(n)} | {ART[a]} | {i[0]} | {i[1]} | {i[2]} | {e} | {g} | {h} | {i[3]} |\n'
r('# Konzept „Schweiß, Stahl und Mechs“, Fassung 2 (Anlage zu Meldung MX-2, ersetzt MX-1)\nEingearbeitet: Nicos Antworten vom 25.12.2026 (Weisung MX-W1).','# Konzept „Schweiß, Stahl und Mechs“, Fassung 3 (Anlage zu Meldung MX-3, ersetzt Fassung 2)\nEingearbeitet: Nicos Antworten vom 25.12.2026 (Weisungen MX-W1 bis MX-W4). **Neu sind** die Abschnitte 3a bis 3d (Waffen, Schilde, Schadensarten, Gegner), der Schweber und die Lackiererei in Abschnitt 4, der Bösewicht und der freie Name in Abschnitt 6 und die drei Look-Stufen in Abschnitt 12. Bild-Nummern ohne Zusatz meinen `bilder/MX_3_Technik_Schweber_Schilde/`.')
r('**Abschnitt 6 enthält das Ende.**','**Abschnitt 6 enthält das Ende.** Nico hat weitere Ideen angekündigt, das Konzept bleibt dafür offen.')
r('Du zielst auf seinen Schildarm und feuerst, bis der Arm abfällt. Der Schild ist weg, aber deine Hitze steht bei 80 %.','Seine Frontwand steht, also schickst du Granaten: Sie treffen die Wand doppelt, und sie bricht. Jetzt durchlöchert die Gatling den blanken Stahl. Deine Hitze steht bei 80 %.')
r('(MX-1, Bild 5) |\n| Kreuz','(MX-1, Bild 5) |\n| Säule | Kreis unter einem Schweber, Schuss von unten | zur Seite gleiten oder landen |\n| Kreuz')
zw('**Waffen (9), dazu','## 4. Mech-Baukasten',f'''## 3a. Waffen: {len(W)} Arten
Jede Waffe hat eine eigene Handhabung, nicht nur andere Zahlen. Die frühere „Drehkanone“ heißt jetzt Gatling, so wie Nico sie nennt. Energie zählt gegen den Motor (Abschnitt 4). Gewicht 1 bis 5: Ein leichter Rahmen trägt zusammen 11, ein mittlerer 14, ein schwerer 17. Hitze 1 bis 5 je Sekunde Dauerfeuer; ein Mech ohne Kühler führt 11 ab.

{TW}
**Woher:** „Start“ hat man von Anfang an. „Arena“ kommt als Preis der Liga. „Story“ liegt fest in einer Mission. „Bauplan“ muss man aus Plan-Stücken zusammensetzen und entwickeln.

## 3b. Schadensarten: Der Mech muss zum Gegner passen
Sechs Arten mit fester Farbe. Dieselbe Farbe haben Schuss, Treffer und Zeichen an der Waffe.

| Art | Farbe | Kern in einem Satz |
|---|---|---|
| Projektil | gelb | geht zum Teil durch Schilde und trifft vor allem Panzerung |
| Wucht | orange | bricht feste Schildwände und Verbundpanzer |
| Energie | blau | reißt leuchtende Schilde weg, ist auf Panzerung schwächer |
| Hitze | rot | wirkt am besten auf Verbundpanzer und heizt den Gegner auf |
| Strom | violett | stört Schilde und Module, stark auf Spiegelpanzer |
| Korrosion | grün | geht durch jeden Schild direkt auf die Panzerung, wirkt aber langsam |

**So liest man die Tabellen:** ×2 heißt doppelte Wirkung, ½ halbe. „20 % hindurch“ heißt: Ein Fünftel des Schusses trifft trotz Schild sofort die Panzerung, der Rest trifft den Schild.

**Wirkung auf Schilde**

{TS}

**Wirkung auf Panzerung** (sobald der Schild weg ist, und für den Anteil, der hindurchgeht)

{TP}

- **Stahl:** glatte, lackierte Schalen. **Verbund:** matte Platten mit Wabenkante. **Reaktiv:** aufgesetzte Kacheln, die bei Explosionen wegplatzen. **Spiegel:** blanke Flächen, die Licht zurückwerfen.
- Die eigene Panzerung wählt man genauso. Jede Zone kann eine andere haben.
- Angelehnt an Aeterna: Auch dort zeigt die Chronik ×2 und ½. Arten, Tabellen und Farben sind hier eigene.

**Woran erkennt man die Schwäche?**
1. **Vor dem Kampf:** Die Gegner-Ansicht (Bild 8) zeigt den Mech zum Drehen, seinen Schild, seine Panzerung und was gut trifft. Von dort geht es direkt zum Umbauen. In der Arena ist alles offen. In der Story zeigt sie zuerst nur, was Späher gemeldet haben; der Rest erscheint nach dem ersten Kampf.
2. **Im Kampf, ohne Tafeln:** Man sieht es am Material (siehe oben) und am Treffer. Wirkt ein Schuss doppelt, blitzt der Treffer groß in der Farbe der Schadensart auf, mit hellem Klang und kleinem ×2. Prallt er ab, springen graue Funken weg, dumpfer Klang und kleines ½ (Bilder 6 und 7). Wer die Zahlen nicht will, schaltet sie ab.

## 3c. Schilde: sechs Arten
| Schild | Platz | Energie | Hält aus | Was er kann | Stärke | Schwäche |
|---|---|---|---|---|---|---|
| **Hüllschild** | Zusatzmodul | 10 | 300, lädt nach 6 s nach | liegt als leuchtende Haut am Mech | schützt rundum, Hände frei | Energie ×2, Geschosse gehen zu 30 % hindurch |
| **Frontschild** | Arm | 12 | 500 | steht wie eine Wand vor dem Mech, man hält ihn bewusst | bester Schutz gegen Geschosse | Rücken frei, Wucht ×2, belegt einen Arm |
| **Aufstellschild** | Schulter | 10 | 450 je Wand, 2 Stück | bleibt stehen, wo man ihn hinstellt | Deckung zum Dahinter-Kämpfen | man muss dahinter bleiben, Wucht ×2 |
| **Kuppelschild** | Schulter | 16 | 700, 10 s | Kuppel über dem Mech, eigene Schüsse gehen hinaus | hält Raketen und Mörser ab | nur an einem Ort, Strom ×2, Gegner können hineinlaufen |
| **Spiegelschild** | Arm | 14 | 250 | wirft Laser und Plasma zurück, wenn man rechtzeitig hebt | macht Energie-Gegner wehrlos | Projektile brechen ihn schnell |
| **Stoßschild** | Zusatzmodul | 8 | ein Stoß, alle 9 s | Druckwelle rundum | fegt Raketen, Granaten und Säure weg, stößt Nahkämpfer fort | hilft nicht gegen Geschosse und Strahlen |

**Zusammenspiel:**
- Man kann zwei Schilde kombinieren, solange der Motor es trägt. Beispiel Bild 7: Der Aufstellschild fängt die Gatling ab, die Kuppel den Mörser.
- Der Frontschild hält Säure nicht auf. Dagegen hilft der Stoßschild oder Ausweichen.
- Bricht ein Schild, dauert es 12 Sekunden, bis er halb gefüllt wiederkommt. In diesem Fenster entscheidet sich der Kampf.
- Hinter jeden Frontschild kommt man auch ohne passende Waffe: außen herum, mit dem Mörser oder mit Drohnen.

## 3d. Gegner mit Schwerpunkt, und lohnt sich das Umrüsten?
Ich habe alle möglichen Ausrüstungen aus zwei Arm- und zwei Schulterwaffen (schwerer Rahmen, 62 Energie für Waffen, 60 % Treffer) gegen acht Gegner durchgerechnet. **Gerechnet, nicht gespielt:** Bewegung, eigene Schäden und Können fehlen darin. Die Tabelle zeigt Sekunden bis zum Sieg.

@@RECH@@

Was die Rechnung zeigt:
- **Angepasst ist man gegen jeden Gegner schneller,** im stärksten Fall mehr als doppelt so schnell wie mit der Startausrüstung.
- **Die beste Allround-Ausrüstung** (Schienenkanone, Hammer, Raketenwerfer, Mörser) reicht gegen einfache Gegner fast an die beste heran. Gegen Glasfürst, Glucke und Igel braucht sie 60 bis 90 % länger. Umrüsten ist also nie Pflicht, aber bei starken Gegnern deutlich spürbar.
- **Falsch angepasst bestraft:** Die beste Ausrüstung gegen die Kesselwacht braucht gegen den Igel 369 statt 94 Sekunden.
- **Keine Waffe ist nutzlos:** Jede steckt gegen mindestens einen Gegner in einer Ausrüstung, die höchstens 20 % langsamer ist als die beste.
- Beim ersten Rechnen war die Säure viel zu stark und der Allrounder überall fast der Beste. Beides ist in den Tabellen oben schon korrigiert.

''')
r('Zehn Bauplätze (Bild 1)','Zehn Bauplätze (MX-2, Bild 1)'); r('Beispiel aus Bild 1, Motor','Beispiel aus MX-2, Bild 1, Motor'); r('Waffen 38 (Drehkanone 14','Waffen 38 (Gatling 14'); r('Schildwerfer 12, Mörser 12)','Frontschild 12, Mörser 12)'); r('statt der Drehkanone','statt der Gatling')
r('Dazu der Lack.','Dazu die Lackiererei (unten).')
r('| Zusatzmodul | Kühler, Sprungdüse,','| Zusatzmodul | Kühler, Hüllschild, Stoßschild, Sprungdüse,')
r('**Vier Unterteile, Werte 1 bis 5**','**Fünf Unterteile, Werte 1 bis 5**')
r('| am schnellsten geradeaus, dreht weit | Rampen, Zeit-Tore |','| am schnellsten geradeaus, dreht weit | Rampen, Zeit-Tore |\n| **Schweber** (neu, Bild 4) | 4 | 1 | 5 (28) | fliegt, kämpft von oben, Bahnen am Boden treffen ihn in der Luft nicht | über Schluchten, auf Dächer |')
r('schlecht gepanzert, wie Nico es beschrieben hat.','''schlecht gepanzert, wie Nico es beschrieben hat.

**Der Schweber im Einzelnen (Schubdüsen, Bild 4)**

| Wert | Startwert |
|---|---|
| Schub | 100, eigene Anzeige neben der Panzerung |
| Schweben | 8 Schub je Sekunde, also gut 12 Sekunden in der Luft |
| Steigen | 14 Schub je Sekunde, höchstens 12 m über Grund (knapp zwei Mechs hoch) |
| Nachladen | am Boden 20 je Sekunde, im Aufwind 50 je Sekunde |
| Leer | er sinkt langsam, stürzt nie ab |
| Lenken | gleitet nach, Bremsweg etwa eine Mechlänge |

- **Vorteile:** ganz neues Gefühl mit Höhe, trifft Mörser-Ziele und Rücken von oben, entgeht allen Bodenbahnen, erreicht versteckte Kisten.
- **Nachteile:** dünne Panzerung, der größte Energiebedarf aller Unterteile, daher kleinere Waffen. Wenig Deckung in der Luft. Suchraketen und Blitzwerfer sind seine Feinde, ein Blitztreffer schaltet den Schub für 1 Sekunde ab. Gegner bekommen dafür das neue Muster „Säule“.
- **Was die Arenen brauchen:** drei Ebenen (Boden, etwa 5 m, etwa 11 m), Aufwindschächte zum Nachladen, Deckung auch in der Höhe, eine sichtbare Obergrenze. Damit jeder mitkommt, führen Rampen und Brücken auf jede Ebene. Kein Kampf verlangt den Schweber.
- **Aufwand ehrlich:** Kamera, Gegner-Verhalten und Wegsuche müssen Höhe verstehen. Das ist der größte neue Einzelposten in Fassung 3. Empfehlung: Im kleinen Testprogramm noch nicht, danach als erstes neues Unterteil.

**Lackiererei (Bild 5):** eigene Halle im Hangar, kostenlos und jederzeit.
- **Sechs Zonen:** Hauptpanzer, Zweitfarbe, Technik, Waffen, Licht, Muster. Wer mag, lackiert jedes Bauteil einzeln.
- **Farben:** 18 fertige Töne und ein Farbkreis für jede beliebige Farbe.
- **Muster:** Rennstreifen, Splitter, Zacken, Verlauf, halb und halb, Waben. Größe und Farbe einstellbar.
- **Oberfläche:** Glanz und Abnutzung per Regler, von fabrikneu bis kampferprobt. Dazu eigene Nummer und Aufkleber.
- **Speichern:** mehrere Lackierungen, eine je Ausrüstung möglich. Besondere Muster gibt es als Arena-Preis.
- Lack ändert nur das Aussehen, nie die Werte. Schadensfarben im Kampf bleiben immer gleich, damit man sie erkennt.
- Technisch kostet Lack keine zusätzlichen Dreiecke oder Aufrufe.''')
r('| 2 | Eisenring (Bild 2) |','| 2 | Eisenring (Bilder 6 und 7) |'); r('| 3 | Kupferhof | Kreuz, Stromfelder am Boden |','| 3 | Kupferhof und Rote Schlucht (Bild 4) | Kreuz, Stromfelder am Boden, erste Höhen-Arena |'); r('| 5 | Glutkessel (MX-1, Bild 5) | Dreischlag, Glutspalten |','| 5 | Glutkessel (MX-1, Bild 5) | Dreischlag, Glutspalten, zweite Höhen-Arena |')
r('siehst du den Bauplan des Gegners und baust passend um.','siehst du in der Gegner-Ansicht (Bild 8) Schild, Panzerung und Schwächen des Gegners und baust passend um.')
r('Am Ende siegt er. Danach','Am Ende stürzt er Marek Drexler, der das Regime führt. Danach')
r('eine Akte, die sich schließt, sobald man hinsieht.','eine Akte, die sich schließt, sobald man hinsieht.\n\n**Der Bösewicht (Nico): Marek Drexler.** Er führt das Regime, sein Mech ist der **Darksider**. Man lernt ihn langsam kennen (Vorschlag): In Kapitel 1 ist er nur eine Stimme im Radio, die Verwundeten dankt. In Kapitel 3 verleiht er der Hauptfigur einen Orden. In Kapitel 4 zeigt die Akte seine Unterschrift. In Kapitel 5 greift der Darksider zum ersten Mal selbst ein, und man kann ihn nur aufhalten, nicht besiegen. In Kapitel 6 stürzt man ihn.')
zw('**Vorschläge für Namen:**','**36 Missionen in 6','''**Der Name gehört dem Spieler (Nico).** Beim Start gibt man ihn frei ein, bis 20 Zeichen. „Hagen Voss“ steht nur als Vorgabe im Feld.
- Alle Texte der Geschichte nennen immer den eingegebenen Namen, an einer Stelle gespeichert und überall eingesetzt.
- Die Texte biegen den Namen nie („der Mech von …“ statt „…s Mech“) und verwenden keine Anrede, die ein Geschlecht festlegt. Ein Prüflauf setzt sehr kurze, sehr lange und fremde Namen in jeden Text ein.
- Falls später Sprachausgabe kommt, spricht der Funk ein **Rufzeichen** („Sieben“, passend zur 07 auf dem Mech). Das Rufzeichen wählt man aus einer festen Liste.
- Auch der Mech bekommt einen frei wählbaren Namen. Vorschlag im Feld: „Alma“, nach der Sanitäterin vom Schlachtfeld. Die eigene Fraktion heißt „Freie Schmiede“ (Vorschlag).

''')
zw('- **Schlusskampf (Vorschlag):**','- **Die eigene Basis','''- **Schlusskampf: Marek Drexler im Darksider (Bild 8).** Der Mech ist zweigeteilt, eine Hälfte schwarz, eine silbern. Er wendet dir abwechselnd eine Seite zu. Die **helle Hälfte** trägt einen Hüllschild über Verbundpanzer: Energie und Korrosion helfen, Hitze und Geschosse kaum. Die **dunkle Hälfte** ist Spiegelpanzer ohne Schild: Strom und Wucht helfen, Energie prallt ab. Wer nur eine Schadensart mitbringt, steht die halbe Zeit ohne Antwort da. Drei Abschnitte: erst langsamer Wechsel, dann schneller Wechsel mit Kreuz und Dreischlag, zuletzt bricht die Mondsichel auf seiner Schulter ab, und beide Hälften liegen offen.
''')
r('Zange, 4 Beine, Raketen, Mörser, Motor 2 und 3','Zange, 4 Beine, Lasergewehr, Säurespritze, Motor 2 und 3'); r('Funke, Räder, Drehkanone, Schildwerfer, Zeichentisch','Funke, Räder, Gatling, Säge, Frontschild, Zeichentisch'); r('Ketten, Esse, Ramme, eigene','Ketten, Schweber, Esse, Ramme, Schwarmraketen, eigene')
r('Störwerfer, Feile, Meißel','Störwerfer, Aufstellschild, Feile, Meißel')
r('| Lack','| Lack') if '| Lack' in t else None
r('Von hinten (Bild 2) | Cockpit (Bild 3)','Von hinten (Bilder 4, 6, 7) | Cockpit (MX-2, Bild 3)')
r('Ausweichen, Schild, Sicht','Steigen und Sinken beim Schweber, Ausweichen, Schild, Sicht')
r('- **Bus-System:**','- **Säure und Metall:** Säure löst viele Metalle auf. Edelstahl schützt sich durch eine hauchdünne Schicht aus Chromoxid.\n- **Laser:** Ein blanker Spiegel wirft den größten Teil des Lichts zurück und nimmt deshalb wenig Energie auf.\n- **Bus-System:**')
i=t.index('## 12. Aussehen'); t=t[:i]+'''## 12. Aussehen: rund und modern, dazu mehr Technik
Runde, gewölbte Panzerschalen über dunkler Technik bleiben die Grundform. Nico möchte mehr Technik und Details. Drei Stufen desselben Mechs zeigen den Unterschied (Bilder 1 bis 3):

| | Stufe 0: heute | Stufe 1: mehr Technik | Stufe 2: volle Technik |
|---|---|---|---|
| Was man sieht | glatte Schalen, feine Fugen | dazu Bolzen, Schläuche, Kolben, Kühlrippen, Warnschilder, Kratzer an Kanten | dazu Lampen, Federn, viele Leitungen, starke Abnutzung |
| Dreiecke je Mech, Nahstufe | 13 162 | 16 658 (+27 %) | 19 886 (+51 %) |
| Aufrufe je Mech | 1 | 1 | 1 |
| Vorteil | am ruhigsten, spart am meisten | wirkt wie eine echte Maschine, die runde Form bleibt klar | im Hangar am eindrucksvollsten |
| Nachteil | wirkt etwas wie Spielzeug | etwas mehr Rechenarbeit | im Kampf kaum noch zu sehen, unruhiger, Lack weniger erkennbar |

**Empfehlung: Stufe 1 überall, Stufe 2 nur im Hangar.** Dort steht ein Mech allein nah vor der Kamera.

**Was das für Tablets heißt:**
- **Der Mech bleibt ein Netz:** Aufkleber, Kratzer und Muster rechnet die Grafikkarte auf der Oberfläche. Mehr Technik kostet Dreiecke, aber keinen zusätzlichen Aufruf.
- **Entfernte Mechs einfacher:** Je weiter weg, desto einfacher das Netz. Gemessen: nah 16 658, mittel 12 900 bis 14 000, fern 6 600 bis 10 300.
- **Wie viele gleichzeitig:** zwei Mechs beide in Stufe 1 ganz fein (Bild 3): 37 868, mit Schatten 43 032 und damit über der Grenze. Mit mittlerer und ferner Stufe bleiben zwei Mechs mit drei Schilden bei 34 502 (39 774 mit Schatten). Drei Mechs liegen bei 37 722 (45 106 mit Schatten). Regel daraus: **im Einzelkampf Stufe 1, ab drei Mechs eine Stufe gröber,** und die Schatten bekommen ein eigenes, einfacheres Netz.
- Grenze bleibt 40 000 Dreiecke und 32 Aufrufe je Bild. Bilder je Sekunde sind noch auf keinem Gerät gemessen.
- Auf „Niedrig“ schaltet das Spiel auf Stufe 0.

Eigene Formen; Mech Arena und Titanfall sind nur das Vorbild für das Gefühl.
'''
# Rechentabelle
B=list(bauten()); RT='| Gegner | Schild | Panzerung | Startausrüstung | Allrounder | Beste Ausrüstung | Zum Beispiel |\n|---|---|---|---|---|---|---|\n'
BE=[(g,sorted((zeit(b,g),b) for b in B)[0]) for g in G]
al=min(B,key=lambda b:sum(zeit(b,g)/x[0] for g,x in BE)); assert al==('Schienenkanone','Hammer','Raketenwerfer','Mörser')
for g,(z,b) in BE:
    u=[]; [u.append(('2 × ' if b.count(x)==2 else '')+x) for x in b if not any(x in y for y in u)]
    RT+=f"| {g} | {G[g][0] or 'keiner'} | {G[g][2]} | {zeit(START,g):.0f} | {zeit(al,g):.0f} | **{z:.0f}** | {', '.join(u)} |\n"
t=t.replace('@@RECH@@',RT+'\nStartausrüstung: Maschinengewehr, Kanone, Raketenwerfer, Mörser, voll bestückt ab Motorstufe 2.')
open('/tmp/mx3/K3.md','w').write(t); print(len(t.encode()),len(W))
