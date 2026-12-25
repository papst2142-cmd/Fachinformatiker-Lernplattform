#!/bin/bash
# Setzt die Spielbilder zu MX-4 zusammen: Kopfband, Namen darunter. Quelle /tmp/o, Ziel $1
Q=/tmp/o; Z=$1; S=$(dirname "$0")/../schrift; mkdir -p $Z
kopf(){ convert -size 1920x80 xc:'#12151b' -fill '#f6f3ec' -font $S/halbfett.ttf -pointsize 40 -gravity west -annotate +34+0 "$1" -fill '#ffb347' -pointsize 30 -gravity east -annotate +34+0 "$2" $Q/kopf.png; }
fuss(){ # Breiten und Texte: "breite|Name|Zeile" ...
	local P=(); for e in "$@"; do IFS='|' read -r b n z <<<"$e"; convert -size ${b}x120 xc:'#12151b' -font $S/fett.ttf -fill '#ffb347' -pointsize 40 -gravity north -annotate +0+12 "${n:- }" -font $S/normal.ttf -fill '#f6f3ec' -pointsize 27 -annotate +0+66 "${z:- }" $Q/f_${#P[@]}.png; P+=($Q/f_${#P[@]}.png); done; convert "${P[@]}" +append $Q/fuss.png; }
zeile(){ convert $Q/$1.png -crop 1920x700+0+160 +repage $Q/z_$1.png; }
zeile r1; fuss "200||" "350|Niete|rund" "220||" "350|Feile|schlank" "290||" "350|Meißel|hoch, scharf" "160||"; convert $Q/z_r1.png $Q/fuss.png -append $Q/m1.png
zeile r2; fuss "110||" "350|Ramme|Stier" "255||" "350|Amboss|flach, kantig" "265||" "350|Hochofen|Koloss" "240||"; convert $Q/z_r2.png $Q/fuss.png -append $Q/m2.png
kopf "Bild 1  Sechs Chassis, gleicher Maßstab" "je Reihe eine Godot-Szene"; convert $Q/kopf.png $Q/m1.png $Q/m2.png -append +repage -depth 8 PNG24:$Z/1_Sechs_Chassis_nebeneinander.png
# Einzelbilder 1920x1080: Mech mittig in 640 Breite schneiden (Versatz nach Augenmass, damit links und rechts Rand bleibt)
nah(){ local z=$1 h=$2 P=(); shift 2; for e in "$@"; do convert $Q/n_${e%:*}.png -gravity center -crop 640x${h}${e#*:}+20 +repage $Q/p_${e%:*}.png; P+=($Q/p_${e%:*}.png); done; convert "${P[@]}" +append $Q/$z; }
nah nn1.png 960 niete:+0 feile:+25 meissel:-28; nah nn2.png 760 ramme:+10 amboss:+36 hochofen:+0
rueck(){ local z=$1 P=(); shift; for f in "$@"; do convert $Q/h_$f.png -resize 64% -gravity center -crop 640x640+0+20 +repage $Q/ph_$f.png; P+=($Q/ph_$f.png); done; convert "${P[@]}" +append $Q/$z; }
b(){ kopf "$1" "$2"; convert $Q/kopf.png $Q/$3 $Q/fuss.png -append +repage -depth 8 PNG24:$Z/$4; }
fuss "640|Niete|runder Kessel, Kugelschultern" "640|Feile|spitze Nase, Vogelbeine, Leitflossen" "640|Meißel|Ritter aus Kanten, Klingenschultern"; b "Bild 2  Chassis von nah" "Niete, Feile, Meißel" nn1.png 2_Niete_Feile_Meissel.png
fuss "640|Ramme|Stiernacken, Hörner, Hufe" "640|Amboss|Klotz ohne Kopf, Plattenschultern" "640|Hochofen|Kessel mit Ofentür, Trommelschultern"; b "Bild 3  Chassis von nah" "Ramme, Amboss, Hochofen" nn2.png 3_Ramme_Amboss_Hochofen.png
kopf "Bild 4  Waffen, jede mit eigenem Umriss" "gleicher Maßstab"; A=(); while read -r x y n; do A+=(-annotate +$((x-960))+$((y-14)) "$n"); done <<'T'
234 330 Kanone
636 330 Gatling
1169 330 Schienenkanone
1711 330 Laser
170 672 Plasma
522 672 Säurespritze
874 672 Granatwerfer
1302 672 Säge
1739 672 Hammer
237 982 Raketenwerfer
712 982 Schwarmraketen
1188 982 Mörser
1682 982 Schulter-MG
T
convert $Q/ww.png -font $S/halbfett.ttf -pointsize 32 -fill '#f6f3ec' -stroke none -gravity north "${A[@]}" $Q/ww2.png; convert $Q/kopf.png $Q/ww2.png -append +repage -depth 8 PNG24:$Z/4_Waffenformen.png
[ -e $Q/k6.png ] && { kopf "Bild 5  Im Kampf" "Meißel gegen Ramme und Hochofen"; convert $Q/kopf.png $Q/k6.png -append +repage -depth 8 PNG24:$Z/5_Im_Kampf.png; }
rueck rr1.png niete feile meissel; rueck rr2.png ramme amboss hochofen
fuss "640|Niete|Kühlrippen, Auspufftöpfe" "640|Feile|Doppeldüse, Leitflossen" "640|Meißel|Kiel und Doppeldüse"; convert $Q/rr1.png $Q/fuss.png -append $Q/m1.png
fuss "640|Ramme|Panzerringe bis über den Rücken" "640|Amboss|Kühler, zwei Auspuffrohre" "640|Hochofen|zwei Schornsteine"; convert $Q/rr2.png $Q/fuss.png -append $Q/m2.png
kopf "Bild 6  Alle sechs von schräg hinten" "so sieht man den eigenen Mech im Kampf"; convert $Q/kopf.png $Q/m1.png $Q/m2.png -append +repage -depth 8 PNG24:$Z/6_Alle_von_hinten.png
