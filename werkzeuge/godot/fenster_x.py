# A 1.67.7 (Weisung GU-45bh, Meldung GU-90): das X eines Fensters wie ein Desktop (Nachricht WM_DELETE_WINDOW an das Fenster des
# Prozesses). Braucht python-xlib (nur CI und lokal, wird nie ausgeliefert).
#   fenster_x.py atome        legt WM_PROTOCOLS/WM_DELETE_WINDOW/_NET_WM_PING/_NET_WM_PID an. Ohne Fenstermanager gibt es sie im
#                             frischen Xvfb noch nicht, Godot fragt WM_DELETE_WINDOW nur "falls vorhanden" ab (sonst waere das X
#                             wirkungslos). Xvfb dazu mit -noreset starten, sonst sind die Atome nach dem letzten Programm wieder weg.
#   fenster_x.py schliessen <pid>   Rueckgabe 0 = gesendet, 2 = kein sichtbares Fenster des Prozesses
#   fenster_x.py sichtbar     Zahl der sichtbaren Fenster
#   fenster_x.py eingaben <pid> <anzahl>   GU-45bk 2a (Last-Probe): so viele Mausbewegungen ueber dem Fenster (XTest); jede wird in
#                             Godot ein Eingabe-Ereignis, das .NET als weggeworfenes Godot-Ding aufraeumen muss. Rueckgabe wie schliessen.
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
if sys.argv[1] == "eingaben":
    from Xlib.ext import xtest
    g = w.get_geometry()
    ursprung = w.translate_coords(d.screen().root, 0, 0)
    x0, y0 = -ursprung.x, -ursprung.y
    n = int(sys.argv[3])
    for i in range(n):
        xtest.fake_input(d, X.MotionNotify, x=x0 + 20 + (i * 7) % max(1, g.width - 40), y=y0 + 20 + (i * 3) % max(1, g.height - 40))
        if i % 200 == 0:
            d.sync()
    d.sync()
    print("eingaben %d" % n)
    sys.exit(0)
w.send_event(protocol.event.ClientMessage(window=w, client_type=proto, data=(32, [dele, X.CurrentTime, 0, 0, 0])))
d.flush()
print("gesendet")
