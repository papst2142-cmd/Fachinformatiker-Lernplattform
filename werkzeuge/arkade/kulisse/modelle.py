"""Laedt die Poly-Haven-Modelle (CC0) fuer die Bildtafeln als glTF, dazu die Durchsicht der Blaetter (fehlt in den JPG-Farbbildern).

Aufruf: python3 -I modelle.py ORDNER
"""
import concurrent.futures as c
import json
import os
import sys
import urllib.request

NAMEN = ("anthurium_botany_01 calathea_orbifolia_01 dandelion_01 fern_02 grass_medium_01 modular_airduct_rectangular_01 modular_industrial_pipes_01 "
         "moss_01 nettle_plant pachira_aquatica_01 periwinkle_plant potted_plant_02 power_box_01 rock_moss_set_01 rock_moss_set_02").split()
KOPF = {"User-Agent": "asset-fetch/1.0"}


def offen(adresse):
    return urllib.request.urlopen(urllib.request.Request(adresse, headers=KOPF))


def holen(adresse, ziel):
    os.makedirs(os.path.dirname(ziel), exist_ok=True)
    if not os.path.exists(ziel):
        with offen(adresse) as q, open(ziel, "wb") as z:
            z.write(q.read())


def modell(name):
    d = json.load(offen("https://api.polyhaven.com/files/" + name))
    g = d["gltf"]["1k" if "1k" in d["gltf"] else sorted(d["gltf"])[0]]["gltf"]
    ordner = f"{sys.argv[1]}/{name}/"
    holen(g["url"], ordner + name + ".gltf")
    for pfad, v in g["include"].items():
        holen(v["url"], ordner + pfad)
    for art, v in d.items():
        if "alpha" in art.lower() or "opacity" in art.lower():
            holen(v["1k"]["png"]["url"], f"{ordner}ALPHA_{os.path.basename(v['1k']['png']['url'])}")
    return name


with c.ThreadPoolExecutor(8) as e:
    for n in e.map(modell, NAMEN):
        print(n)
