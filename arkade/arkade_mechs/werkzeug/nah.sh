cd /home/user/fachinformatiker-lernplattform/arkade/arkade_mechs; n(){ werkzeug/r3.sh nahbild /tmp/o/n_$1.png "$@" | grep ZAHL; }
(n niete 28 2.7 18 20.5 & n feile 40 3.5 18 25 & n meissel 24 4.5 18 35 -0.3& wait); (n ramme 30 3.4 18 41 -0.95 & n amboss 24 3.0 18 37 & n hochofen 22 5.0 24 38 -0.5 & wait)
cd /tmp/o; for i in 1 2; do [ $i = 1 ] && L="niete feile meissel" || L="ramme amboss hochofen"; P=""; for f in $L; do convert n_$f.png -gravity center -crop 640x1080+0+0 +repage p_$f.png; P="$P p_$f.png"; done; convert $P +append nn$i.png; done
