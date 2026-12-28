"""U6 (EE-W34, Plan EE-28 Punkt 1): ein Android-Preset des Godot-Teils als das eine Programm einstellen.

Setzt im Abschnitt des genannten Presets von export_presets.cfg (nur in der Kopie eines Laufs, nie eingecheckt):
  package/unique_name  = io.github.papst2142cmd.lernplattform (echte Kennung, nie aendern)
  version/name         = Anzeige "A x.y.z" aus Directory.Build.props (plus --fix-plus N fuer Update-Proben)
  version/code         = Stufe x 1 000 000 + Haupt x 10 000 + Neben x 100 + Fix (A = 1, B = 2, ab 1.0 = 3)
  package/show_in_app_library = true (Symbol in der App-Liste)
  package/name         = "Fachinformatiker Lernplattform" (Name in der App-Liste wie die App; Fund GU 76 28.12.: bis dahin
                         "Lernplattform Spiel" aus dem Preset des Spiels)
Jeder alte Wert muss genau einmal im Abschnitt stehen, sonst Fehler (nie still weiter).

  python3 -I werkzeuge/godot/preset_programm.py <export_presets.cfg> <Directory.Build.props> <Preset-Name> [--fix-plus N]
Ausgabe: eine Zeile "PRESET <name> code=<code> name=<anzeige>".
"""
import re
import sys

KENNUNG = "io.github.papst2142cmd.lernplattform"
NAME = "Fachinformatiker Lernplattform"


def version(props: str, plus: int) -> tuple[int, str]:
    text = open(props, encoding="utf-8").read()
    treffer = re.search(r"<Version>(\d+)\.(\d+)\.(\d+)</Version>", text)
    if not treffer:
        raise SystemExit("FEHLER: keine <Version> in " + props)
    stufe_text = re.search(r"<Stufe>([A-Z]*)</Stufe>", text)
    stufe = stufe_text.group(1) if stufe_text else "A"
    haupt, neben, fix = (int(t) for t in treffer.groups())
    fix += plus
    if not 0 <= fix <= 99 or not 0 <= neben <= 99:
        raise SystemExit("FEHLER: Neben/Fix ausserhalb 0..99")
    ziffer = {"A": 1, "B": 2, "": 3}.get(stufe)
    if ziffer is None:
        raise SystemExit("FEHLER: unbekannte Stufe " + stufe)
    anzeige = (stufe + " " if stufe else "") + f"{haupt}.{neben}.{fix}"
    return ziffer * 1_000_000 + haupt * 10_000 + neben * 100 + fix, anzeige


def main(argv: list[str]) -> int:
    if len(argv) not in (4, 6) or (len(argv) == 6 and argv[4] != "--fix-plus"):
        print(__doc__)
        return 2
    datei, props, preset = argv[1:4]
    plus = int(argv[5]) if len(argv) == 6 else 0
    code, anzeige = version(props, plus)
    s = open(datei, encoding="utf-8").read()
    kopf = s.index(f'name="{preset}"')
    nummer = s.rfind("[preset.", 0, kopf)
    nr = s[nummer + 8:s.index("]", nummer)]
    teil = s.index(f"[preset.{nr}.options]", kopf)
    ende = s.find("\n[preset.", teil + 1)
    ende = len(s) if ende < 0 else ende + 1
    o = s[teil:ende]
    for schluessel, neu in [("version/code", str(code)), ("version/name", f'"{anzeige}"'),
                            ("package/unique_name", f'"{KENNUNG}"'), ("package/show_in_app_library", "true"),
                            ("package/name", f'"{NAME}"')]:
        zeilen = re.findall(rf"^{re.escape(schluessel)}=.*$", o, re.M)
        if len(zeilen) != 1:
            raise SystemExit(f"FEHLER: {schluessel} steht {len(zeilen)} mal im Preset {preset}")
        o = re.sub(rf"^{re.escape(schluessel)}=.*$", f"{schluessel}={neu}", o, flags=re.M)
    open(datei, "w", encoding="utf-8").write(s[:teil] + o + s[ende:])
    print(f"PRESET {preset} code={code} name={anzeige}")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
