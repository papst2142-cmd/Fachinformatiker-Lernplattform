#!/bin/bash
# Phase 1 (GP-31 B, Plan GP-14 Schritt 6; aus der Huelle der Godot-Probe GP-04): Godot-Teile aus dem Godot-Export in die
# gebaute Lernplattform-APK (Bau mit -p:GodotAar, Activity "Spiel") legen, ausrichten, neu signieren.
#   einbauen.sh <lernplattform.apk> <godot.apk> <abi> <keystore> <ausgabe.apk>
# Schluessel-Alias und Passwort aus EINBAU_ALIAS / EINBAU_PASSWORT (+ EINBAU_KEY_PASSWORT) (nie im Repo; CI setzt sie).
# Uebernommen werden assets/ der Godot-APK (Projekt, .NET-Baugruppen des Spiels unter assets/.godot/mono) und die
# Native-Bibliotheken unter lib/<abi>/, die die Lernplattform-APK noch nicht hat. Gleichnamige Bibliotheken bleiben die der
# Lernplattform; die Liste "GLEICH/VERSCHIEDEN" zeigt, ob beide Seiten dieselbe Datei haetten (wichtig: libmonosgen-2.0.so).
set -euo pipefail
lp=$(realpath "$1"); go=$(realpath "$2"); abi=$3; ks=$(realpath "$4"); aus=$5
BT=$(ls -d "$ANDROID_HOME"/build-tools/* | sort -V | tail -n 1)
arb=$(mktemp -d)
mkdir -p "$arb/g" "$arb/l"
echo "== lib-Ordner Godot-APK: $(unzip -l "$go" | grep -oE 'lib/[^/]+/' | sort -u | tr '\n' ' ')"
echo "== lib-Ordner Lernplattform-APK: $(unzip -l "$lp" | grep -oE 'lib/[^/]+/' | sort -u | tr '\n' ' ')"
(cd "$arb/g" && unzip -q "$go" 'assets/*' -x 'assets/dexopt/*' && { unzip -q "$go" "lib/$abi/*" || echo "WARNUNG: Godot-APK ohne lib/$abi"; })
(cd "$arb/l" && { unzip -q "$lp" "lib/$abi/*" || echo "WARNUNG: Lernplattform-APK ohne lib/$abi"; })
mkdir -p "$arb/g/lib/$abi" "$arb/l/lib/$abi"
echo "== Bibliotheken der Godot-APK ($abi) gegen die Lernplattform-APK"
neu=()
for f in "$arb"/g/lib/$abi/*.so; do
  [ -f "$f" ] || continue
  n=$(basename "$f")
  if [ -f "$arb/l/lib/$abi/$n" ]; then
    if cmp -s "$f" "$arb/l/lib/$abi/$n"; then echo "GLEICH      $n"; else echo "VERSCHIEDEN $n (Godot $(stat -c %s "$f") B, Lernplattform $(stat -c %s "$arb/l/lib/$abi/$n") B)"; fi
  else
    echo "NEU         $n"; neu+=("lib/$abi/$n")
  fi
done
cp "$lp" "$arb/roh.apk"
# alte Signatur entfernen, Godot-Teile ungepackt dazu (Bibliotheken muessen ungepackt und ausgerichtet sein)
zip -q -d "$arb/roh.apk" 'META-INF/*.SF' 'META-INF/*.RSA' 'META-INF/*.MF' 'META-INF/*.EC' 2>/dev/null || true
(cd "$arb/g" && zip -q -0 -r "$arb/roh.apk" assets && if [ ${#neu[@]} -gt 0 ]; then zip -q -0 "$arb/roh.apk" "${neu[@]}"; fi)
"$BT/zipalign" -p -f 4 "$arb/roh.apk" "$arb/ausgerichtet.apk"
# Release-Schluessel: eigenes Passwort fuer den Schluessel (EINBAU_KEY_PASSWORT); ohne Angabe gilt das der Schluesseldatei
schluessel_pw=(); [ -n "${EINBAU_KEY_PASSWORT:-}" ] && schluessel_pw=(--key-pass env:EINBAU_KEY_PASSWORT)
"$BT/apksigner" sign --ks "$ks" --ks-pass env:EINBAU_PASSWORT --ks-key-alias "${EINBAU_ALIAS:?EINBAU_ALIAS fehlt}" ${schluessel_pw[@]+"${schluessel_pw[@]}"} --out "$aus" "$arb/ausgerichtet.apk"
"$BT/apksigner" verify "$aus"
echo "== fertig: $aus $(stat -c %s "$aus") B, Assets $(cd "$arb/g" && find assets -type f | wc -l) Dateien"
rm -rf "$arb"
