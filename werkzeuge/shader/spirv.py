#!/usr/bin/env python3
"""Welle Grafik G4b (A 1.52.0, Weisung P12-684): SPIR-V fuer den Vulkan-Weg aus derselben Shader-Quelle wie OpenGL.

Ablauf:
  python3 -I werkzeuge/shader/spirv.py schreiben   # nach jeder Aenderung an StadtFlaeche.Shader.cs (Desktop vorher bauen)
  python3 -I werkzeuge/shader/spirv.py pruefen     # passt das eingecheckte SPIR-V zur Quelle? (ohne glslang)

A 1.53.1 (Weisung P12-698/701, Shader-Budget): "schreiben" zaehlt je Programm im Pixel-Shader nach `spirv-opt -O`
Befehle, Texturabrufe (OpImageSample*) und Verzweigungen (OpBranchConditional) und legt sie als "budget" in programme.json
ab; der Test ShaderBudgetTests prueft sie auf allen Systemen gegen die feste Tabelle (ohne glslang/spirv-tools).

Das Programm schreibt mit dem Schalter LERNPLATTFORM_SPIRV_QUELLEN alle Quelltexte, die das Spiel unter Vulkan
uebersetzen kann (es meldet dort OpenGL ES 3.0). Dieses Werkzeug passt sie fuer Vulkan an (nur zwei feste Schritte:
'#version 300 es' -> '#version 310 es', Tiefe am Ende des Ecken-Shaders von OpenGL [-1, 1] auf Vulkan [0, 1]), uebersetzt
sie mit glslang (nur hier, nicht ausgeliefert) und legt SPIR-V und die Lage der Uniforms (Reflexion) unter
src/Lernplattform.App/Spiel/Vulkan/spirv/ ab. Das Programm findet beides ueber die Pruefsumme des Quelltexts.
"""
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile

WURZEL = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ZIEL = os.path.join(WURZEL, "src", "Lernplattform.App", "Spiel", "Vulkan", "spirv")
DLL = os.path.join(WURZEL, "src", "Lernplattform.Desktop", "bin", "Release", "net10.0", "Lernplattform.dll")
OPTIONEN = ["-V", "-R", "--aml", "--amb", "--stb", "2", "--ssb", "2", "--sdub", "Standard", "0", "0", "-l", "-q"]
TIEFE = "\nvoid main() { main_gl(); gl_Position.z = (gl_Position.z + gl_Position.w) * 0.5; }\n"
TYPEN = {"1406": "float", "8b50": "vec2", "8b51": "vec3", "8b52": "vec4", "8b5c": "mat4", "1404": "int",
         "8b5e": "sampler2D", "8dc1": "sampler2DArray"}


def quellen(ordner):
    """Laesst das Programm alle Quelltexte schreiben; Rueckgabe {Name: (ecke, pixel)}."""
    if not os.path.exists(DLL):
        sys.exit("FEHLER: erst bauen: dotnet build src/Lernplattform.Desktop -c Release")
    umgebung = dict(os.environ, LERNPLATTFORM_SPIRV_QUELLEN=ordner)
    subprocess.run(["dotnet", DLL], env=umgebung, check=True, timeout=300)
    erg = {}
    for name in sorted(os.listdir(ordner)):
        with open(os.path.join(ordner, name, "a.vert"), encoding="utf-8") as f:
            ecke = f.read()
        with open(os.path.join(ordner, name, "a.frag"), encoding="utf-8") as f:
            pixel = f.read()
        erg[name] = (ecke, pixel)
    if not erg:
        sys.exit("FEHLER: das Programm hat keine Quelltexte geschrieben")
    return erg


def summe(text):
    return hashlib.sha256(text.encode("utf-8")).hexdigest()


def anpassen(ecke, pixel):
    """Die zwei festen Schritte fuer Vulkan (siehe Kopf)."""
    kopf = "#version 300 es\n"
    if not ecke.startswith(kopf) or not pixel.startswith(kopf):
        sys.exit("FEHLER: Quelltext beginnt nicht mit '#version 300 es'")
    if ecke.count("void main()") != 1:
        sys.exit("FEHLER: Ecken-Shader ohne genau ein 'void main()'")
    ecke = "#version 310 es\n" + ecke[len(kopf):].replace("void main()", "void main_gl()") + TIEFE
    pixel = "#version 310 es\n" + pixel[len(kopf):]
    return ecke, pixel


def reflexion(text):
    """Liest die Uniform-Reflexion von glslang (-q)."""
    uniforms = {}
    block = None
    teil = None
    for zeile in text.splitlines():
        if zeile.endswith("reflection:"):
            teil = zeile
            continue
        m = re.match(r"^(\w+): offset (-?\d+), type (\w+), size (\d+), index (-?\d+), binding (-?\d+), stages (\d+)(.*)$", zeile)
        if not m:
            continue
        name, offset, typ, groesse, _, binding, stufen, rest = m.groups()
        if teil == "Uniform reflection:":
            if typ not in TYPEN:
                sys.exit("FEHLER: unbekannter Uniform-Typ " + typ + " bei " + name)
            schritt = re.search(r"arrayStride (\d+)", rest)
            uniforms[name] = {"typ": TYPEN[typ], "offset": int(offset), "anzahl": int(groesse),
                              "schritt": int(schritt.group(1)) if schritt else 0, "binding": int(binding), "stufen": int(stufen)}
        elif teil == "Uniform block reflection:" and name == "Standard":
            block = {"groesse": int(groesse), "binding": int(binding)}
    if block is None:
        sys.exit("FEHLER: kein Uniform-Block in der Reflexion")
    return uniforms, block


def budget(frag_spv, pixel):
    """Shader-Budget des Pixel-Shaders (wie Meldung P12-411): spirv-opt -O, dann im Text ab der ersten Funktion zaehlen."""
    opt = frag_spv + ".opt"
    subprocess.run(["spirv-opt", "-O", frag_spv, "-o", opt], check=True)
    text = subprocess.run(["spirv-dis", opt], capture_output=True, text=True, check=True).stdout
    os.remove(opt)
    teil = text.split("OpFunction ", 1)[1]
    befehle = sum(1 for z in teil.splitlines() if "=" in z or z.strip().startswith("Op"))
    jz = re.search(r"^#define JZ (\d)$", pixel, re.M)
    # B-08 (B3): Teilprogramm nach den Schaltern im Pixel-Shader (voll, boden, haus, baum)
    ohne = set(re.findall(r"^#define OHNE_(BAUM|BODEN|FENSTER)\b", pixel, re.M))
    teile = {frozenset(): "voll", frozenset({"BAUM", "FENSTER"}): "boden", frozenset({"BAUM", "BODEN"}): "haus",
             frozenset({"BODEN", "FENSTER"}): "baum"}
    if frozenset(ohne) not in teile:
        sys.exit("FEHLER: unbekannte Schalter im Pixel-Shader: " + ", ".join(sorted(ohne)))
    return {"befehle": befehle, "abrufe": teil.count("OpImageSample"), "verzweigungen": teil.count("OpBranchConditional"),
            "jahreszeit": int(jz.group(1)) if jz else -1, "ohne_tex": bool(re.search(r"^#define OHNE_TEX\b", pixel, re.M)),
            "teil": teile[frozenset(ohne)],
            # B-13: Grafikstufe Niedrig ohne Normal-Maps (gleiche Grenze wie die Jahreszeit mit Texturteilen, nur weniger Code)
            "ohne_nm": bool(re.search(r"^#define OHNE_NORMALMAPS\b", pixel, re.M))}


def glslang_version():
    aus = subprocess.run(["glslangValidator", "--version"], capture_output=True, text=True, check=True).stdout
    return aus.splitlines()[0].strip()


def schreiben():
    if shutil.which("glslangValidator") is None:
        sys.exit("FEHLER: glslangValidator fehlt (apt-get install glslang-tools)")
    if shutil.which("spirv-opt") is None or shutil.which("spirv-dis") is None:
        sys.exit("FEHLER: spirv-opt/spirv-dis fehlen (apt-get install spirv-tools)")
    with tempfile.TemporaryDirectory() as tmp:
        programme = quellen(os.path.join(tmp, "quellen"))
        neu = {}
        dateien = {}
        for name, (ecke, pixel) in programme.items():
            arbeit = os.path.join(tmp, "bau", name)
            os.makedirs(arbeit)
            v, f = anpassen(ecke, pixel)
            with open(os.path.join(arbeit, "a.vert"), "w", encoding="utf-8") as d:
                d.write(v)
            with open(os.path.join(arbeit, "a.frag"), "w", encoding="utf-8") as d:
                d.write(f)
            lauf = subprocess.run(["glslangValidator"] + OPTIONEN + ["a.vert", "a.frag"], cwd=arbeit, capture_output=True, text=True)
            if lauf.returncode != 0 or "ERROR" in lauf.stdout:
                sys.exit("FEHLER: glslang " + name + "\n" + lauf.stdout + lauf.stderr)
            uniforms, block = reflexion(lauf.stdout)
            eintrag = {"ecke": summe(ecke), "pixel": summe(pixel), "block": block, "uniforms": dict(sorted(uniforms.items()))}
            for stufe in ("vert", "frag"):
                with open(os.path.join(arbeit, stufe + ".spv"), "rb") as d:
                    daten = d.read()
                datei = name + "." + stufe + ".spv"
                dateien[datei] = daten
                eintrag[stufe] = {"datei": datei, "sha256": hashlib.sha256(daten).hexdigest()}
            eintrag["budget"] = budget(os.path.join(arbeit, "frag.spv"), pixel)
            neu[name] = eintrag
        os.makedirs(ZIEL, exist_ok=True)
        for alt in os.listdir(ZIEL):
            if alt.endswith(".spv") or alt == "programme.json":
                os.remove(os.path.join(ZIEL, alt))
        for datei, daten in dateien.items():
            with open(os.path.join(ZIEL, datei), "wb") as d:
                d.write(daten)
        kopf = {"glslang": glslang_version(), "optionen": " ".join(OPTIONEN), "programme": neu}
        with open(os.path.join(ZIEL, "programme.json"), "w", encoding="utf-8", newline="\n") as d:
            json.dump(kopf, d, indent=1, sort_keys=True, ensure_ascii=False)
            d.write("\n")
    print("SPIR-V geschrieben:", len(neu), "Programme nach", os.path.relpath(ZIEL, WURZEL))


def pruefen():
    with open(os.path.join(ZIEL, "programme.json"), encoding="utf-8") as d:
        kopf = json.load(d)
    fehler = []
    with tempfile.TemporaryDirectory() as tmp:
        programme = quellen(os.path.join(tmp, "quellen"))
    for name, (ecke, pixel) in programme.items():
        e = kopf["programme"].get(name)
        if e is None:
            fehler.append(name + ": kein SPIR-V (Shader geaendert? 'spirv.py schreiben' laufen lassen)")
            continue
        if e["ecke"] != summe(ecke) or e["pixel"] != summe(pixel):
            fehler.append(name + ": Pruefsumme der Quelle passt nicht")
        if not isinstance(e.get("budget"), dict):
            fehler.append(name + ": ohne Shader-Budget ('spirv.py schreiben' laufen lassen)")
        for stufe in ("vert", "frag"):
            with open(os.path.join(ZIEL, e[stufe]["datei"]), "rb") as d:
                if hashlib.sha256(d.read()).hexdigest() != e[stufe]["sha256"]:
                    fehler.append(e[stufe]["datei"] + ": Datei passt nicht zur Liste")
    ueberzaehlig = set(kopf["programme"]) - set(programme)
    for name in sorted(ueberzaehlig):
        fehler.append(name + ": SPIR-V ohne Quelle (veraltet)")
    for f in fehler:
        print("FEHLER:", f)
    if fehler:
        sys.exit(1)
    print("SPIR-V passt zur Quelle:", len(programme), "Programme")


if __name__ == "__main__":
    if len(sys.argv) != 2 or sys.argv[1] not in ("schreiben", "pruefen"):
        sys.exit("Aufruf: spirv.py schreiben|pruefen")
    schreiben() if sys.argv[1] == "schreiben" else pruefen()
