#!/bin/bash
# Rechnet alle Einzelbilder fuer bilder4.sh nach /tmp/o (zwei zugleich, sonst laeuft das Zeitlimit ab). Danach: bilder4.sh <ziel>
cd "$(dirname "$0")/.."; mkdir -p /tmp/o; export GP=no_lod_ellipse
j(){ s=$1 n=$2; shift 2; werkzeug/r3.sh $s /tmp/o/$n.png "$@" | grep -E "ZAHL|rror" || echo "FEHLT $n"; }; export -f j
xargs -P2 -L1 bash -c 'j "$@"' _ <<'T'
reihe r1 0.8 1 niete,feile,meissel 9,0.5,-9 5.5,36,4.2,26
reihe r2 0.8 1 ramme,amboss,hochofen 10.5,1.3,-7.3 5.5,36,4.2,26
nahbild n_niete niete 28 2.7 18 24
nahbild n_feile feile 40 3.5 18 31 -0.5
nahbild n_meissel meissel 24 4.5 18 42 -0.9
nahbild n_ramme ramme 30 3.4 18 49 -0.6
nahbild n_amboss amboss 24 3.0 18 50
nahbild n_hochofen hochofen 22 5.0 24 48 -1
nahbild h_niete niete 205 2.8 18 21
nahbild h_feile feile 205 3.8 18 28
nahbild h_meissel meissel 205 4.7 18 33
nahbild h_ramme ramme 205 3.8 18 33
nahbild h_amboss amboss 205 3.3 18 33
nahbild h_hochofen hochofen 205 5.2 24 33
waffenwand ww
T
