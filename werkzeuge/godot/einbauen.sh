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
# Sammelliste 541 (APK 157 -> 306 MB): Assets mit derselben Packart wie in der Godot-APK uebernehmen (was Godot/Gradle
# ungepackt laesst, bleibt ungepackt; alles andere gepackt), statt alles ungepackt. Bibliotheken bleiben ungepackt.
python3 -I - "$go" "$arb/gepackt.txt" "$arb/ungepackt.txt" <<'PY'
import sys, zipfile
z = zipfile.ZipFile(sys.argv[1])
g, u = [], []
for i in z.infolist():
    n = i.filename
    if not n.startswith("assets/") or n.startswith("assets/dexopt/") or n.endswith("/"):
        continue
    (u if i.compress_type == zipfile.ZIP_STORED else g).append(n)
open(sys.argv[2], "w").write("".join(x + "\n" for x in g))
open(sys.argv[3], "w").write("".join(x + "\n" for x in u))
# Uebersicht fuer Sammelliste 541/542: Groesse je Ordner, groesste Dateien, C#-Dateien unter assets/src
gr = {}
for i in z.infolist():
    if i.filename.startswith("assets/") and not i.filename.endswith("/"):
        k = "/".join(i.filename.split("/")[:3]) if i.filename.startswith("assets/.godot/") else "/".join(i.filename.split("/")[:2])
        a = gr.setdefault(k, [0, 0, 0]); a[0] += 1; a[1] += i.file_size; a[2] += i.compress_size
print("== Godot-Assets je Ordner (Dateien, entpackt B, in der Godot-APK B), gepackt %d, ungepackt %d" % (len(g), len(u)))
for k, (n, f, c) in sorted(gr.items(), key=lambda x: -x[1][1])[:15]:
    print("ORDNER %-50s %5d %12d %12d" % (k, n, f, c))
for i in sorted((i for i in z.infolist() if i.filename.startswith("assets/")), key=lambda i: -i.file_size)[:12]:
    print("DATEI %-70s %12d %12d %s" % (i.filename, i.file_size, i.compress_size, "ungepackt" if i.compress_type == zipfile.ZIP_STORED else "gepackt"))
cs = [i for i in z.infolist() if i.filename.startswith("assets/") and i.filename.endswith(".cs")]
print("== C#-Dateien unter assets/: %d, davon mit Inhalt %d, zusammen %d B" % (len(cs), sum(1 for i in cs if i.file_size > 0), sum(i.file_size for i in cs)))
for i in cs[:5]:
    print("CS %-70s %d B" % (i.filename, i.file_size))
# Sammelliste 542: Godot .NET legt je Skript nur einen Platzhalter ab (1 B, dotnet/include_scripts_content=false); der Pfad
# wird fuer die Skript-Zuordnung gebraucht. Kaeme echter Quelltext in die APK, bricht der Einbau ab.
voll = [i.filename for i in cs if i.file_size > 16]
if voll:
    print("FEHLER: C#-Quelltext in der Godot-APK (%d Dateien, z. B. %s); export_presets.cfg dotnet/include_scripts_content pruefen" % (len(voll), voll[0]))
    sys.exit(1)
PY
(cd "$arb/g" && { [ ! -s "$arb/gepackt.txt" ] || zip -q -9 "$arb/roh.apk" -@ < "$arb/gepackt.txt"; } \
  && { [ ! -s "$arb/ungepackt.txt" ] || zip -q -0 "$arb/roh.apk" -@ < "$arb/ungepackt.txt"; } \
  && if [ ${#neu[@]} -gt 0 ]; then zip -q -0 "$arb/roh.apk" "${neu[@]}"; fi)
# Gegenprobe: jede Asset-Datei der Godot-APK ist genau einmal in der neuen APK
fehlt=$(comm -23 <(cat "$arb/gepackt.txt" "$arb/ungepackt.txt" | sort) <(unzip -Z1 "$arb/roh.apk" | sort) | wc -l)
[ "$fehlt" = 0 ] || { echo "FEHLER: $fehlt Godot-Assets fehlen in der APK"; exit 1; }
"$BT/zipalign" -p -f 4 "$arb/roh.apk" "$arb/ausgerichtet.apk"
# Release-Schluessel: eigenes Passwort fuer den Schluessel (EINBAU_KEY_PASSWORT); ohne Angabe gilt das der Schluesseldatei
schluessel_pw=(); [ -n "${EINBAU_KEY_PASSWORT:-}" ] && schluessel_pw=(--key-pass env:EINBAU_KEY_PASSWORT)
"$BT/apksigner" sign --ks "$ks" --ks-pass env:EINBAU_PASSWORT --ks-key-alias "${EINBAU_ALIAS:?EINBAU_ALIAS fehlt}" ${schluessel_pw[@]+"${schluessel_pw[@]}"} --out "$aus" "$arb/ausgerichtet.apk"
"$BT/apksigner" verify "$aus"
echo "== fertig: $aus $(stat -c %s "$aus") B, Assets $(cd "$arb/g" && find assets -type f | wc -l) Dateien"
rm -rf "$arb"
