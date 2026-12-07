#!/usr/bin/env bash
# Phase 6 W1 (Weisung P6-2 Punkt 2): Regeln fuer Entwuerfe und Releases vor jedem Hochladen in release.yml.
# Laeuft nur in den Jobs mit contents: write, weil GitHub Entwuerfe nur mit Schreibrecht auflistet.
# Aufruf: pruefe_entwuerfe.sh <entwurf|nach-hochladen|veroeffentlichen> <tag> <commit> (Tag vS...: Entwuerfe nur des Stadtbau-Werkzeugs, vP...: nur der Inhaltspakete)
# Schreibt die id des Entwurfs (oder leer) nach entwurf_id.txt. Loescht und aendert nichts.
# Sammelliste 486/483 (Weisung B-02): "nach-hochladen" prueft nach dem Hochladen wie "entwurf" und verlangt zusaetzlich den
# Entwurf mit diesem Tag und Commit. Ein frisch angelegter Entwurf steht bei GitHub nicht sofort in der Liste (Paket-Release
# Lauf 23: entwurf_id leer, danach 404): bis zu 6 Abfragen mit 10 s Pause, dann FEHLER.
set -euo pipefail
ART="$1"; TAG="$2"; SHA="$3"
VERSUCHE=1
if [ "$ART" = "nach-hochladen" ]; then VERSUCHE=${PRUEFE_ENTWUERFE_VERSUCHE:-6}; fi
for versuch in $(seq 1 "$VERSUCHE"); do
gh api "repos/$GITHUB_REPOSITORY/releases?per_page=100" --paginate --slurp > releases_seiten.json
rc=0
python -I - "$ART" "$TAG" "$SHA" <<'PY' || rc=$?
import json, sys
art, tag, sha = sys.argv[1:4]
alle = [r for seite in json.load(open("releases_seiten.json", encoding="utf-8")) for r in seite]
for r in alle:
    print("Release: %s, Entwurf %s, Ziel %s" % (r["tag_name"], r["draft"], r["target_commitish"]))
def stopp(text):
    print("FEHLER: " + text)
    sys.exit(1)
if any(r["tag_name"] == tag and not r["draft"] for r in alle):
    stopp("ein veroeffentlichtes Release %s gibt es schon" % tag)
# Phase 13 Welle 2 (Weisung P12-17): zwei Linien teilen sich die Releases (Lernplattform vA/vB/v1, Stadtbau-Werkzeug vS);
# die Regel "hoechstens ein Entwurf" gilt je Linie, die Linie folgt aus dem Tag
# Welle A 0.89.0 (Weisung P12-297 W3-3): Inhaltspakete (vP...) sind eine dritte Linie mit eigenem Entwurf
def linie(t):
    t = str(t)
    return "stadtbau" if t.startswith("vS") else "paket" if t.startswith("vP") else "lernplattform"
entwuerfe = [r for r in alle if r["draft"] and linie(r["tag_name"]) == linie(tag)]
if len(entwuerfe) > 1:
    stopp("mehr als ein Entwurf (hoechstens einer; Loeschen macht nur Nico)")
if entwuerfe and entwuerfe[0]["tag_name"] != tag:
    stopp("es gibt schon einen Entwurf mit anderem Tag (%s)" % entwuerfe[0]["tag_name"])
if art == "nach-hochladen" and not entwuerfe:
    print("NOCH NICHT: kein Entwurf %s in der Liste" % tag)
    sys.exit(3)
if art in ("veroeffentlichen", "nach-hochladen"):
    if not entwuerfe:
        stopp("kein Entwurf %s zum Veroeffentlichen" % tag)
    if entwuerfe[0]["target_commitish"] != sha:
        stopp("der Entwurf gehoert zu %s, nicht zu diesem Commit %s" % (entwuerfe[0]["target_commitish"], sha))
open("entwurf_id.txt", "w").write(str(entwuerfe[0]["id"]) if entwuerfe else "")
print("Entwuerfe ok: %s" % ("Entwurf %s ersetzen" % tag if entwuerfe else "neuer Entwurf"))
PY
if [ "$rc" -ne 3 ]; then exit "$rc"; fi
if [ "$versuch" -lt "$VERSUCHE" ]; then sleep "${PRUEFE_ENTWUERFE_WARTEN:-10}"; fi
done
echo "FEHLER: Entwurf $TAG nach $VERSUCHE Abfragen nicht in der Liste"
exit 1
