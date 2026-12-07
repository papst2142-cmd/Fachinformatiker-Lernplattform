#!/usr/bin/env bash
# Welle Grafik G4a (A 1.49.0, Weisungen P12-580/588/589): Vulkan-Probe im Emulator, nur Messung. Laeuft nach der Konfig-Probe
# im selben Emulator (emulator_proben.sh) mit der dort installierten Probe-APK. Die App misst (seit A 1.53.0 sofort, vorher
# 20 s) nach dem Start einmal je
# Version (VulkanMessung.ImHintergrund) und schreibt jede Ergebniszeile mit "VULKANPROBE:" ins Systemprotokoll; lag schon ein
# Ergebnis vor, schreibt sie es beim Start erneut. Diese Probe startet die App, wartet hoechstens 90 s auf die Zeile
# "VULKANPROBE: Vulkan-Probe:" und haengt alle Zeilen an die Ergebnisdatei an. Nie rot (ob der Emulator Vulkan hat, ist ein
# Messwert); fehlt die Zeile, steht ein HINWEIS in der Datei.
# Aufruf: vulkan_probe.sh <ergebnisdatei> [paket]
set -u
ERGEBNIS=$1
PAKET=${2:-io.github.papst2142cmd.lernplattform}
zeile() { echo "$*" | tee -a "$ERGEBNIS"; }
zeile "===== Vulkan-Probe $PAKET (nur Messung) ====="
KOMP=$(adb shell cmd package resolve-activity --brief "$PAKET" | tr -d '\r' | tail -n 1)
adb shell am force-stop "$PAKET"
adb logcat -c
adb shell am start -n "$KOMP" > /dev/null 2>&1
t=0
while [ "$t" -lt 90 ]; do
  if adb logcat -d -s VULKANPROBE:I 2>/dev/null | grep -q "VULKANPROBE: Vulkan-Probe:"; then
    break
  fi
  sleep 3; t=$((t + 3))
done
sleep 2
zeilen=$(adb logcat -d -s VULKANPROBE:I 2>/dev/null | tr -d '\r' | sed -n 's/^.*VULKANPROBE: //p')
if [ -n "$zeilen" ]; then
  echo "$zeilen" | tee -a "$ERGEBNIS"
  zeile "Vulkan-Probe nach ${t} s gelesen"
else
  zeile "HINWEIS: keine Zeile VULKANPROBE nach ${t} s (App laeuft: $(adb shell pidof "$PAKET" | tr -d '\r'))"
fi
adb shell am force-stop "$PAKET"
exit 0
