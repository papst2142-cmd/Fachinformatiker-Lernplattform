# A 1.67.7 (Weisung GU-45bh, Meldung GU-90): das X eines Fensters wie ein Desktop (Nachricht WM_DELETE_WINDOW an das Fenster des
# Prozesses). Braucht python-xlib (nur CI und lokal, wird nie ausgeliefert).
#   fenster_x.py atome        legt WM_PROTOCOLS/WM_DELETE_WINDOW/_NET_WM_PING/_NET_WM_PID an. Ohne Fenstermanager gibt es sie im
#                             frischen Xvfb noch nicht, Godot fragt WM_DELETE_WINDOW nur "falls vorhanden" ab (sonst waere das X
#                             wirkungslos). Xvfb dazu mit -noreset starten, sonst sind die Atome nach dem letzten Programm wieder weg.
#   fenster_x.py schliessen <pid>   Rueckgabe 0 = gesendet, 2 = kein sichtbares Fenster des Prozesses
#   fenster_x.py sichtbar     Zahl der sichtbaren Fenster
#   fenster_x.py eingaben <pid> <anzahl>   GU-45bk 2a (Last-Probe): so viele Mausbewegungen ueber dem Fenster (XTest); jede wird in
#                             Godot ein Eingabe-Ereignis, das .NET als weggeworfenes Godot-Ding aufraeumen muss. Rueckgabe wie schliessen.
#   fenster_x.py altf4 <pid>  Weisung GU-45cq (Bild 2 von AR-24): Alt+F4 wie ein Mensch, aber sicher am richtigen Fenster. Braucht einen
#                             Fenstermanager (z. B. openbox). Erst das Fenster des Prozesses nach vorn holen und warten, bis der
#                             Fenstermanager es als aktiv meldet, dann Alt+F4 (XTest), danach pruefen, dass es noch aktiv war. Ein
#                             Fenster, das gerade neu erscheint (anderes Spiel), holt sich sonst den Fokus, und Alt+F4 schliesst das
#                             falsche Fenster (das Ziel "hoert" das Alt+F4 nie). Rueckgabe 0 = gesendet, 4 = nicht aktiv geworden oder
#                             Fokus waehrend des Tastendrucks gewechselt (kein zweiter Versuch, der Lauf zaehlt dann nicht).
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
if sys.argv[1] == "altf4":
    import time
    from Xlib import XK
    from Xlib.ext import xtest
    wurzel = d.screen().root
    aktiv_atom = d.intern_atom("_NET_ACTIVE_WINDOW")

    def aktiv():
        a = wurzel.get_full_property(aktiv_atom, X.AnyPropertyType)
        return a.value[0] if a and len(a.value) else 0
    wurzel.send_event(protocol.event.ClientMessage(window=w, client_type=aktiv_atom, data=(32, [2, X.CurrentTime, 0, 0, 0])),
                      event_mask=X.SubstructureRedirectMask | X.SubstructureNotifyMask)
    d.flush()
    for _ in range(200):
        if aktiv() == w.id:
            break
        time.sleep(0.05)
    else:
        print("nicht aktiv geworden (aktiv %d, Ziel %d)" % (aktiv(), w.id))
        sys.exit(4)
    alt, f4 = d.keysym_to_keycode(XK.XK_Alt_L), d.keysym_to_keycode(XK.XK_F4)
    vorher = aktiv()
    for art, taste in ((X.KeyPress, alt), (X.KeyPress, f4), (X.KeyRelease, f4), (X.KeyRelease, alt)):
        xtest.fake_input(d, art, taste)
        d.sync()
        time.sleep(0.02)
    if vorher != w.id or aktiv() not in (w.id, 0):
        print("Fokus gewechselt waehrend Alt+F4 (aktiv %d, Ziel %d)" % (aktiv(), w.id))
        sys.exit(4)
    print("altf4 gesendet")
    sys.exit(0)
w.send_event(protocol.event.ClientMessage(window=w, client_type=proto, data=(32, [dele, X.CurrentTime, 0, 0, 0])))
d.flush()
print("gesendet")
