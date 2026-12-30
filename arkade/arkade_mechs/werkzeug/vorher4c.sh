#!/bin/bash
# Vorher/Nachher je Fund aus MX-W10: vorher4c.sh <ordner MX-4b> <ordner MX-4c>; Einzelbilder aus /tmp/o
cd "$(dirname "$0")/.."; A=$1 Z=$2 W=/tmp/o; F=schrift/fett.ttf; H=schrift/halbfett.ttf; N=schrift/normal.ttf
kopf(){ convert -size 1920x90 xc:'#12151b' -font $F -pointsize 46 -fill '#ffb347' -gravity west -annotate +24+0 "$1" -font $N -pointsize 28 -fill '#f6f3ec' -gravity east -annotate +24+0 "$2" $3; }
marke(){ convert "$1" -font $H -pointsize 28 -fill '#f6f3ec' -undercolor '#12151bcc' -gravity north -annotate +0+10 " $2 " "$1"; }
convert $A/{01_Scout,02_Bastion,03_Phantom,04_Titan,05_Spider,06_Viper,10_Aegis}.png -crop 640x660+1280+90 +repage -resize 274x +append -resize 1920x $W/v1.png; marke $W/v1.png vorher
convert $Z/{01_Scout,02_Bastion,03_Phantom,04_Titan,05_Spider,06_Viper,10_Aegis}.png -crop 640x660+1280+90 +repage -resize 274x +append -resize 1920x $W/v2.png; marke $W/v2.png nachher
kopf "Fund 1: Rücken" "jede Art mit eigenem Rücken, keine blauen Lampenpaare" $W/k.png; convert $W/k.png $W/v1.png $W/v2.png -append $Z/20_Fund1_Ruecken.png
paar(){ # nummer name titel satz
	convert $A/$2.png -crop 1280x720+640+90 +repage -resize 960x $W/v1.png; convert $Z/$2.png -crop 1280x720+640+90 +repage -resize 960x $W/v2.png; marke $W/v1.png vorher; marke $W/v2.png nachher
	convert $W/v1.png $W/v2.png +append $W/v.png; kopf "$3" "$4" $W/k.png; convert $W/k.png $W/v.png -append $Z/$1.png; }
paar 21_Fund2_Phantom 03_Phantom "Fund 2: Phantom" "lange Klingenflügel, Panzer an Ober- und Unterschenkeln"
paar 22_Fund3_Viper 06_Viper "Fund 3: Viper" "schweres Doppelrohr mit Leuchtstreifen, gegliederte Beine und Schultern"
for q in "bastion Licht_wie_im_Spielbild" "bastion_gespiegelt Licht_von_der_anderen_Seite"; do set -- $q; convert $W/$1.png -gravity center -crop 960x1080+0+0 +repage -gravity north -crop 960x640+0+40 +repage $W/v_$1.png; marke $W/v_$1.png "${2//_/ }"; done
convert $W/v_bastion.png $W/v_bastion_gespiegelt.png +append $W/v.png; kopf "Fund 4: Bastion" "gleiche Farbe an beiden Kästen, der blaue Schimmer kommt vom kühlen Licht" $W/k.png; convert $W/k.png $W/v.png -append $Z/23_Fund4_Bastion_Licht.png
for i in 3 4; do n=$((10+i))_Waffen_$i; convert "$A/$n.png" -resize 960x $W/v1.png; convert "$Z/$n.png" -resize 960x $W/v2.png; marke $W/v1.png vorher; marke $W/v2.png nachher; convert $W/v1.png $W/v2.png -background '#12151b' -gravity north +append $W/v_$i.png; done
kopf "Fund 5: Waffentafeln" "Raketenkasten von schräg vorn, gleichmäßiges Licht, dichter angeordnet" $W/k.png; convert $W/k.png $W/v_3.png $W/v_4.png -append $Z/24_Fund5_Waffentafeln.png
mogrify -depth 8 $Z/*.png
