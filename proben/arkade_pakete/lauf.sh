#!/bin/bash
# lauf.sh <wirt-exe> args...  (Pfade absolut)
W=$1; shift
timeout 60 "$W" --headless -- "$@" 2>&1 | grep -E "ERGEBNIS|ERROR|SCRIPT ERROR|Exception" | head -6
