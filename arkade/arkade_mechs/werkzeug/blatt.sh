# blatt.sh ziel spalten dateien...: Mitte jedes Bildes (Ausschnitt 640x540 nach Halbierung)
z=$1; s=$2; shift 2; cd /tmp/o; montage "${@/%/.png}" -resize 960x -gravity center -crop 640x540+0+0 +repage -tile ${s}x -geometry +4+4 $z.png
