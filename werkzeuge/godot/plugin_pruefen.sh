#!/bin/bash
# Eine Engine U6: prueft, dass das Plugin LernUpdate wirklich in einer exportierten APK steckt: Klasse im Dex, Eintrag im
# Manifest und die Erlaubnisse INTERNET und REQUEST_INSTALL_PACKAGES (aapt2 aus dem neuesten build-tools); dazu libe_sqlite3.so.
#   plugin_pruefen.sh <apk>
set -euo pipefail
apk=$1
unzip -p "$apk" 'classes*.dex' | grep -aq 'Lio/github/papst2142cmd/lernplattform/LernUpdate;' \
  || { echo "FEHLER: Plugin LernUpdate fehlt im Dex von $apk"; exit 1; }
at=$(ls -d "$ANDROID_HOME"/build-tools/* | sort -V | tail -n 1)/aapt2
"$at" dump xmltree --file AndroidManifest.xml "$apk" | grep -q 'org.godotengine.plugin.v2.LernUpdate' \
  || { echo "FEHLER: Plugin-Eintrag fehlt im Manifest von $apk"; exit 1; }
rechte=$("$at" dump permissions "$apk")
# dieselben Erlaubnisse wie die App (src/Lernplattform.Android/Properties/AndroidManifest.xml)
for r in android.permission.INTERNET android.permission.REQUEST_INSTALL_PACKAGES android.permission.UPDATE_PACKAGES_WITHOUT_USER_ACTION android.permission.ACCESS_NETWORK_STATE; do
  grep -q "$r" <<< "$rechte" || { echo "FEHLER: Erlaubnis $r fehlt in $apk"; exit 1; }
done
# SQLite fuer den Lernstand: libe_sqlite3.so fuer Android (bionic, aus der AAR) muss in lib/<abi> liegen (M3 Lauf 52168018875)
unzip -l "$apk" | grep -qE ' lib/[^/]+/libe_sqlite3\.so$' || { echo "FEHLER: lib/<abi>/libe_sqlite3.so fehlt in $apk (Lernstand ohne SQLite)"; exit 1; }
echo "Plugin LernUpdate in $(basename "$apk"): Dex, Manifest, INTERNET und REQUEST_INSTALL_PACKAGES da"
