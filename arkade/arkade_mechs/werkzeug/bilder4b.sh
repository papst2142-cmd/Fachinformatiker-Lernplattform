#!/bin/bash
# Setzt die Bilder zu MX-4b zusammen: bilder4b.sh rechnen | setzen <zielordner>. Einzelbilder liegen in /tmp/o
cd "$(dirname "$0")/.."; mkdir -p /tmp/o; export GP=no_lod_ellipse
j(){ s=$1 n=$2; shift 2; werkzeug/r3.sh $s /tmp/o/$n.png "$@" | grep -E "ZAHL|rror" || echo "FEHLT $n"; }; export -f j
if [ "$1" = rechnen ]; then
xargs -P2 -L1 bash -c 'j "$@"' _ <<'T'
nahbild phantom phantom 25 4.0 18 29 -0.6
nahbild h_phantom phantom 205 4.0 18 29 0.6
nahbild spider spider 28 3.7 18 36
nahbild h_spider spider 205 3.6 18 36
nahbild viper viper 38 4.1 18 30 0.7
nahbild h_viper viper 205 4.1 18 29
nahbild crusher crusher 25 3.5 18 29
nahbild h_crusher crusher 205 3.6 18 29
nahbild atlas atlas 25 3.1 18 29
nahbild h_atlas atlas 205 3.1 18 29
nahbild specter specter 20 3.6 18 30
nahbild h_specter specter 205 3.7 18 30
nahbild aegis aegis 22 3.7 18 31
nahbild h_aegis aegis 205 3.7 18 32
nahbild bastion bastion 25 3.9 18 31
nahbild h_bastion bastion 205 3.9 18 31
reihe s_drei 0.8 1 niete,feile,meissel 7,0,-7 5.5,36,4.2,27
reihe s_phantom 0.8 1 phantom 0 5.5,36,4.2,27
reihe s_viper 0.8 1 viper 0 5.5,36,4.2,27
reihe s_spider 0.8 1 spider 0 5.5,36,4.2,27
reihe s_crusher 0.8 1 crusher 0 5.5,36,4.2,27
reihe s_atlas 0.8 1 atlas 0 5.5,36,4.2,27
reihe s_specter 0.8 1 specter 0 5.5,36,4.2,27
reihe s_aegis 0.8 1 aegis 0 5.5,36,4.2,27
reihe s_bastion 0.8 1 bastion 0 5.5,36,4.2,27
T
exit; fi
Z=$2; mkdir -p "$Z"; F=schrift/fett.ttf; H=schrift/halbfett.ttf; N=schrift/normal.ttf; W=/tmp/o
G=$(grep -a "PUNKT" $W/s_drei.png.log | awk '{print $2"="$3}'); eval "$G"; mitte=960      # Bildmitten der drei guten Mechs
aus(){ convert "$1" -crop ${3}x590+$(( $2 - $3 / 2 ))+250 +repage "$4"; }      # Streifen im gleichen Massstab
aus $W/s_drei.png $niete 440 $W/k_niete.png; aus $W/s_drei.png $feile 440 $W/k_feile.png; aus $W/s_drei.png $meissel 480 $W/k_meissel.png
for q in phantom viper spider crusher atlas specter aegis bastion; do aus $W/s_$q.png $mitte 560 $W/k_$q.png; done
marke(){ convert "$1" -font $H -pointsize 26 -fill '#f6f3ec' -undercolor '#12151bcc' -gravity south -annotate +0+12 " $2 " "$1"; }
marke $W/k_niete.png Niete; marke $W/k_feile.png Feile; marke $W/k_meissel.png Meißel
blatt(){ # nummer art titel satz
	for v in "" h_; do convert $W/$v$2.png -gravity center -crop 1152x1080+0+0 +repage -resize 960x900 $W/t_$v$2.png; done
	convert $W/t_$2.png -font $H -pointsize 26 -fill '#f6f3ec' -undercolor '#12151bcc' -gravity southwest -annotate +16+12 " von vorn " $W/t_$2.png; convert $W/t_h_$2.png -font $H -pointsize 26 -fill '#f6f3ec' -undercolor '#12151bcc' -gravity southwest -annotate +16+12 " von schräg hinten " $W/t_h_$2.png
	cp $W/k_$2.png $W/kk.png; marke $W/kk.png "$3"
	convert $W/t_$2.png $W/t_h_$2.png +append $W/oben.png; convert $W/k_niete.png $W/k_feile.png $W/k_meissel.png $W/kk.png +append $W/unten.png
	convert -size 1920x90 xc:'#12151b' -font $F -pointsize 46 -fill '#ffb347' -gravity west -annotate +24+0 "$3" -font $N -pointsize 28 -fill '#f6f3ec' -gravity east -annotate +24+0 "$4" $W/kopf.png
	convert -size 1920x44 xc:'#12151b' -font $N -pointsize 24 -fill '#f6f3ec' -gravity west -annotate +24+0 "Alle vier im gleichen Maßstab" $W/band.png
	convert $W/kopf.png $W/oben.png $W/band.png $W/unten.png -append "$Z/$1_$3.png"; }
blatt 1 phantom Phantom "schneller Nahkämpfer mit Energieklinge"
blatt 2 spider Spider "Artillerie auf vier Beinen"
blatt 3 viper Viper "Präzisionsschütze mit Schultergewehr"
blatt 4 crusher Crusher "schwerer Nahkämpfer mit Hydraulikfäusten"
blatt 5 atlas Atlas "Ketten, Rotationskanone, Kran und Greifer"
blatt 6 specter Specter "drei Radbeine, Sturmgewehr, Störtechnik"
blatt 7 aegis Aegis "vier Schwebetriebwerke, Schultertürme, Energieschilde"
blatt 8 bastion Bastion "Vorschlag: eigenes Chassis statt Niete"
# Alle zehn in zwei Reihen, gleicher Massstab
L=(); for q in "feile|Scout = Feile" "niete|Bastion = Niete" "phantom|Phantom" "meissel|Titan = Meißel" "spider|Spider" "viper|Viper" "crusher|Crusher" "atlas|Atlas" "specter|Specter" "aegis|Aegis"; do a=${q%%|*}; case $a in niete|feile|meissel) m=${!a}; d=$W/s_drei.png;; *) m=$mitte; d=$W/s_$a.png;; esac; aus $d $m 540 $W/z_$a.png; convert $W/z_$a.png -resize 384x $W/z_$a.png; convert $W/z_$a.png -font $H -pointsize 24 -fill '#f6f3ec' -undercolor '#12151bcc' -gravity south -annotate +0+8 " ${q##*|} " $W/z_$a.png; L+=($W/z_$a.png); done
convert "${L[@]:0:5}" +append $W/za.png; convert "${L[@]:5:5}" +append $W/zb.png
convert -size 1920x90 xc:'#12151b' -font $F -pointsize 44 -fill '#ffb347' -gravity west -annotate +24+0 "Alle zehn Arten, gleicher Maßstab" $W/kopf.png; convert $W/kopf.png $W/za.png $W/zb.png -append "$Z/0_Alle_zehn.png"
