# Weisung EE-W1: Mittel, Streuung (pstdev), min, max je Teil/Weg/System ueber ALLE Laeufe der jsonl-Dateien
import json,sys,statistics as st
z=[json.loads(l) for f in sys.argv[1:] for l in open(f)]
keys=["aufbau_ms","bild_mittel_ms","bild_95_ms","bild_max_ms","speicher_verwaltet_mb","speicher_godot_mb","knoten","dialog_auf_ms","dialog_zu_ms","startbild_ms","erste_frage_nach_tipp_ms","start_bis_erste_frage_ms","daten_ms","schritt_mittel_ms","schritt_max_ms","fenster_ms","ruhig_ms"]
gr={}
for r in z: gr.setdefault((r["teil"],r["weg"],r["system"]),[]).append(r)
for g,rs in gr.items():
  print(g, "n=",len(rs))
  for k in keys:
    v=[r[k] for r in rs if r.get(k) is not None]
    if v: print("  %-26s Mittel %8.1f  Streuung %6.1f  min %8.1f  max %8.1f" % (k, st.mean(v), st.pstdev(v), min(v), max(v)))
