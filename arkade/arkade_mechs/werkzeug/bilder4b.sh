#!/bin/bash
# Bilder zu MX-4b: bilder4b.sh rechnen <1..4> (Gruppen, damit kein Zeitlimit greift) | setzen <zielordner>. Einzelbilder liegen in /tmp/o
cd "$(dirname "$0")/.."; W=/tmp/o; mkdir -p $W; export GP=no_lod_ellipse; ARTEN="scout bastion phantom titan spider viper crusher atlas specter aegis"
j(){ s=$1 n=$2; shift 2; werkzeug/r3.sh $s /tmp/o/$n.png "$@" | grep -E "ZAHL|rror" || echo "FEHLT $n"; }; export -f j; lauf(){ xargs -P2 -L1 bash -c 'j "$@"' _; }
if [ "$1" = rechnen ]; then case $2 in
1) lauf <<'T'
nahbild scout scout 25 2.9 16 26
nahbild bastion bastion 25 3.8 18 31
nahbild phantom phantom 25 4.1 18 33
nahbild titan titan 25 5.0 20 33
nahbild spider spider 28 3.7 18 36
nahbild viper viper 25 4.3 18 32 -0.9
nahbild crusher crusher 25 3.3 18 30
nahbild atlas atlas 28 3.2 18 35
nahbild specter specter 20 3.7 18 34
nahbild aegis aegis 15 3.7 18 34
T
;; 2) lauf <<'T'
nahbild h_scout scout 205 3.0 16 26
nahbild h_bastion bastion 205 3.8 18 31
nahbild h_phantom phantom 205 4.1 18 34
nahbild h_titan titan 205 5.0 20 33
nahbild h_spider spider 205 3.6 18 36
nahbild h_viper viper 205 4.3 18 32
nahbild h_crusher crusher 205 3.4 18 30
nahbild h_atlas atlas 205 3.3 18 35
nahbild h_specter specter 205 3.9 18 36
nahbild h_aegis aegis 205 3.7 18 35
T
;; 3) { for a in $ARTEN; do echo "reihe s_$a 0.8 1 $a 0 5.5,36,4.6,27"; done; } | lauf ;; 4) lauf <<'T'
waffenwand w1 0.8 kanone,gatling,schiene,laser,plasma,spritze,granat,saege,hammer
waffenwand w2 0.8 raketen,moerser,schwarm,turm,schild,kuppel
waffenwand w3 0.8 mini,sturm,schwer,praezision,artillerie,rotation,emp
waffenwand w4 0.8 klinge,faust,klaue,kasten9,doppel,waben
T
;; esac; exit; fi
Z=$2; mkdir -p "$Z"; F=schrift/fett.ttf; H=schrift/halbfett.ttf; N=schrift/normal.ttf; V=${VORBILD:-/mnt/project-files/arkade/mechs/nico_bilder}; A7=$V/Sieben_Kampfmechs_im_Start-Hangar.png; A3=$V/Atlas_Specter_Aegis_im_Hangar.png
marke(){ convert "$1" -font $H -pointsize 26 -fill '#f6f3ec' -undercolor '#12151bcc' -gravity south -annotate +0+12 " $2 " "$1"; }
kopf(){ convert -size 1920x90 xc:'#12151b' -font $F -pointsize 46 -fill '#ffb347' -gravity west -annotate +24+0 "$1" -font $N -pointsize 28 -fill '#f6f3ec' -gravity east -annotate +24+0 "$2" $3; }
blatt(){ # nummer art name vorbild ausschnitt satz
	convert "$4" -crop $5 +repage -resize 640x720 -background '#12151b' -gravity center -extent 640x720 $W/p0_$2.png; marke $W/p0_$2.png "Nicos Vorbild"
	for v in "" h_; do convert $W/$v$2.png -gravity center -crop 960x1080+0+0 +repage -resize 640x720 $W/p_$v$2.png; done; marke $W/p_$2.png "Spiel, von vorn"; marke $W/p_h_$2.png "Spiel, von schräg hinten"
	kopf "$3" "$6" $W/k_$2.png; convert $W/p0_$2.png $W/p_$2.png $W/p_h_$2.png +append $W/r_$2.png; convert $W/k_$2.png $W/r_$2.png -append "$Z/$1_$3.png"; }
( blatt 01 scout Scout $A7 280x315+45+262 "schneller Aufklärer, zwei leichte Gatlings"; blatt 02 bastion Bastion $A7 330x400+288+165 "schwere Panzerung, zwei Raketenkästen"; blatt 03 phantom Phantom $A7 300x450+555+125 "wendiger Nahkämpfer mit Laserschwert" ) &
( blatt 04 titan Titan $A7 470x560+780+35 "der große Ritter mit Schwergewehr"; blatt 05 spider Spider $A7 500x450+1180+130 "vier Beine, zwei Artilleriegeschütze"; blatt 06 viper Viper $A7 310x450+1605+125 "Präzisionsgewehr auf der Schulter"; blatt 07 crusher Crusher $A7 370x380+1795+200 "Nahkampf mit zwei Hydraulikfäusten" ) &
( blatt 08 atlas Atlas $A3 780x510+25+115 "Ketten, Rotationskanone, Greifklaue, Bergekran"; blatt 09 specter Specter $A3 690x620+775+30 "drei Radbeine, Sturmgewehr, Störtechnik"; blatt 10 aegis Aegis $A3 740x560+1430+65 "vier Schwebetriebwerke, Schulterkanonen, Energieschilde" ) &
wait
uebersicht(){ # vorsatz breite hoehe oben titel zeile datei: alle zehn in zwei Reihen
	local L=(); for a in $ARTEN; do convert $W/$1$a.png -gravity north -crop $2x$3+0+$4 +repage -resize 384x $W/z_$a.png; marke $W/z_$a.png "${a^}"; L+=($W/z_$a.png); done
	kopf "$5" "$6" $W/kopf.png; convert "${L[@]:0:5}" +append $W/za.png; convert "${L[@]:5:5}" +append $W/zb.png; convert $W/kopf.png $W/za.png $W/zb.png -append "$Z/$7"; }
uebersicht s_ 680 760 200 "Alle zehn Arten" "gleicher Maßstab, gleiche Kamera" 00_Alle_zehn.png
uebersicht h_ 960 1080 0 "Alle zehn von schräg hinten" "jede Art mit eigenem Rücken" 15_Rueckansichten.png
# Waffentafel: je Waffe der Name aus der Liste, Ort aus der Rechnung
declare -A T=([kanone]=Kanone [gatling]=Gatling [schiene]=Schienenkanone [laser]=Lasergewehr [plasma]=Plasmawerfer [spritze]=Säurespritze [granat]=Granatwerfer [schwarm]=Schwarmraketen [raketen]=Raketenwerfer [moerser]=Mörser [turm]=Schulter-MG [kuppel]=Kuppelwerfer [saege]=Säge [hammer]=Hammer [schild]=Frontschild [mini]="Leichte Gatling (Scout)" [schwer]="Schwergewehr (Titan)" [sturm]="Sturmgewehr (Specter)" [emp]=EMP-Gewehr [praezision]="Präzisionsgewehr (Viper)" [artillerie]="Artilleriegeschütz (Spider)" [rotation]="Rotationskanone (Atlas)" [doppel]="Schulter-Doppelkanone (Aegis)" [kasten9]="Raketenkasten (Bastion)" [klinge]="Laserschwert (Phantom)" [faust]="Hydraulikfaust (Crusher)" [klaue]="Greifklaue (Atlas)" [waben]="Energieschild (Aegis)")
U=("" "bisherige Arm-Waffen" "bisherige Schulterwaffen und Schilde" "neue Gewehre und Kanonen" "neue Nahkampf-, Schulter- und Schildwaffen"); for i in 1 2 3 4; do A=(); while read -r _ n x y; do case $n in waben) y=$((y+46));; schild) y=$((y+26));; esac; A+=(-annotate +$((x-960))+$((y-44)) " ${T[$n]} "); done < <(grep -a PUNKT $W/w$i.png.log); convert $W/w$i.png -font $H -pointsize 32 -fill '#f6f3ec' -gravity north "${A[@]}" $W/wt.png; kopf "Waffentafel $i von 4" "${U[$i]}, gleicher Maßstab" $W/kopf.png; h=1080; [ $(grep -ac PUNKT $W/w$i.png.log) = 6 ] && h=760; convert $W/wt.png -crop 1920x$h+0+0 +repage $W/wt.png; convert $W/kopf.png $W/wt.png -append "$Z/$((10+i))_Waffen_$i.png"; done
