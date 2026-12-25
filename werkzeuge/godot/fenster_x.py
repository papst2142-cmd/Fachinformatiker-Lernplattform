# A 1.67.7 (Weisung GU-45bh, Meldung GU-90): das X eines Fensters wie ein Desktop (Nachricht WM_DELETE_WINDOW an das Fenster des
# Prozesses). Braucht python-xlib (nur CI und lokal, wird nie ausgeliefert).
#   fenster_x.py atome        legt WM_PROTOCOLS/WM_DELETE_WINDOW/_NET_WM_PING/_NET_WM_PID an. Ohne Fenstermanager gibt es sie im
#                             frischen Xvfb noch nicht, Godot fragt WM_DELETE_WINDOW nur "falls vorhanden" ab (sonst waere das X
#                             wirkungslos). Xvfb dazu mit -noreset starten, sonst sind die Atome nach dem letzten Programm wieder weg.
#   fenster_x.py schliessen <pid>   Rueckgabe 0 = gesendet, 2 = kein sichtbares Fenster des Prozesses
#   fenster_x.py sichtbar     Zahl der sichtbaren Fenster
import sys
from Xlib import display, X, protocol

d = display.Display()
if sys.argv[1] == "atome":
    for n in ("WM_PROTOCOLS", "WM_DELETE_WINDOW", "_NET_WM_PING", "_NET_WM_PID"):
        d.intern_atom(n)
    d.flush()
    print("Atome angelegt")
    sys.exit(0)
if sys.argv[1] == "sichtbar":
    print(sum(1 for k in d.screen().root.query_tree().children if k.get_attributes().map_state == X.IsViewable))
    sys.exit(0)
pid = int(sys.argv[2])
pidatom = d.intern_atom("_NET_WM_PID")
proto = d.intern_atom("WM_PROTOCOLS")
dele = d.intern_atom("WM_DELETE_WINDOW")


def suche(w):
    try:
        p = w.get_full_property(pidatom, X.AnyPropertyType)
        if p and p.value[0] == pid and w.get_attributes().map_state == X.IsViewable:
            return w
        for k in w.query_tree().children:
            r = suche(k)
            if r:
                return r
    except Exception:
        pass
    return None


w = suche(d.screen().root)
if not w:
    print("kein Fenster")
    sys.exit(2)
pp = w.get_full_property(proto, X.AnyPropertyType)
if not pp or dele not in list(pp.value):
    print("WM_DELETE_WINDOW fehlt im Fenster (WM_PROTOCOLS %s)" % (pp and list(pp.value)))
    sys.exit(3)
w.send_event(protocol.event.ClientMessage(window=w, client_type=proto, data=(32, [dele, X.CurrentTime, 0, 0, 0])))
d.flush()
print("gesendet")
