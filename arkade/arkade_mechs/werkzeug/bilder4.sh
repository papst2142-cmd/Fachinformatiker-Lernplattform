#!/bin/bash
# Setzt die Spielbilder zu MX-4 zusammen: Kopfband, Namen darunter. Quelle /tmp/o, Ziel $1
Q=/tmp/o; Z=$1; S=$(dirname "$0")/../schrift; mkdir -p $Z
kopf(){ convert -size 1920x80 xc:'#12151b' -fill '#f6f3ec' -font $S/halbfett.ttf -pointsize 40 -gravity west -annotate +34+0 "$1" -fill '#ffb347' -pointsize 30 -gravity east -annotate +34+0 "$2" $Q/kopf.png; }
fuss(){ # Breiten und Texte: "breite|Name|Zeile" ...
	local P=(); for e in "$@"; do IFS='|' read -r b n z <<<"$e"; convert -size ${b}x120 xc:'#12151b' -font $S/fett.ttf -fill '#ffb347' -pointsize 40 -gravity north -annotate +0+12 "$n" -font $S/normal.ttf -fill '#f6f3ec' -pointsize 27 -annotate +0+66 "$z" $Q/f_${#P[@]}.png; P+=($Q/f_${#P[@]}.png); done; convert "${P[@]}" +append $Q/fuss.png; }
convert \( $Q/r1.png -gravity center -crop 832x780+0+0 +repage \) \( -size 8x780 xc:'#12151b' \) \( $Q/r2.png -gravity center -crop 1080x780+0+0 +repage \) +append $Q/m.png
kopf "Bild 1  Sechs Chassis, gleicher Maßstab" "je Bildhälfte eine Godot-Szene"; fuss "300|Niete|rund" "216|Feile|schlank" "320|Meißel|hoch, scharf" "376|Ramme|Stier" "368|Amboss|flach, kantig" "340|Hochofen|Koloss"; convert $Q/kopf.png $Q/m.png $Q/fuss.png -append +repage -depth 8 PNG24:$Z/1_Sechs_Chassis_nebeneinander.png
b(){ kopf "$1" "$2"; convert $Q/kopf.png $Q/$3 $Q/fuss.png -append +repage -depth 8 PNG24:$Z/$4; }
fuss "640|Niete|runder Kessel, Kugelschultern" "640|Feile|spitze Nase, Vogelbeine, Leitflossen" "640|Meißel|Ritter aus Kanten, Klingenschultern"; b "Bild 2  Chassis von nah" "Niete, Feile, Meißel" nn1.png 2_Niete_Feile_Meissel.png
fuss "640|Ramme|Stiernacken, Hörner, Hufe" "640|Amboss|Klotz ohne Kopf, Plattenschultern" "640|Hochofen|Kessel mit Ofentür, Trommelschultern"; b "Bild 3  Chassis von nah" "Ramme, Amboss, Hochofen" nn2.png 3_Ramme_Amboss_Hochofen.png
kopf "Bild 4  Waffen, jede mit eigenem Umriss" "gleicher Maßstab"; A=(); while read -r x y n; do A+=(-annotate +$((x-960))+$((y-14)) "$n"); done <<'T'
199 307 Kanone
636 330 Gatling
1169 307 Schienenkanone
1711 307 Laser
170 639 Plasma
522 639 Säurespritze
874 639 Granatwerfer
1302 672 Säge
1739 639 Hammer
237 982 Raketenwerfer
712 982 Schwarmraketen
1188 982 Mörser
1682 982 Schulter-MG
T
convert $Q/ww.png -font $S/halbfett.ttf -pointsize 32 -fill '#f6f3ec' -stroke none -gravity north "${A[@]}" $Q/ww2.png; convert $Q/kopf.png $Q/ww2.png -append +repage -depth 8 PNG24:$Z/4_Waffenformen.png
kopf "Bild 5  Im Kampf" "Meißel gegen Ramme und Hochofen"; convert $Q/kopf.png $Q/k6.png -append +repage -depth 8 PNG24:$Z/5_Im_Kampf.png
