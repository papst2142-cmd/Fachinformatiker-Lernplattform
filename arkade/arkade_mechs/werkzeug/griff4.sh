# g4.sh name rahmen arm abstand [waffe]: Hand von vier Seiten
cd "$(dirname "$0")/.."; mkdir -p /tmp/o; i=0
for k in 1,0.4,-0.6 -1,0.4,-0.6 0.2,-0.5,-1 0.6,1,0.3; do i=$((i+1)); [ $3 = 0 ] && k=$(echo $k | awk -F, '{print -$1","$2","$3}'); werkzeug/r3.sh griff /tmp/o/$1_$i.png $2 $3 $k $4 $5 | grep -E "ERROR" | head -3 & [ $((i%2)) = 0 ] && wait; done; wait
