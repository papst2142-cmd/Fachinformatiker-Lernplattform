"""Malt Grasbueschel und Bluetenkoepfe fuer atlas.py, je als Farbe mit Durchsicht und Normale, vierfach groesser gerechnet und dann verkleinert."""
import math,random
import numpy as np
from PIL import Image,ImageDraw
F=4
def _norm(x,y):
    z=math.sqrt(max(.05,1-x*x-y*y)); return tuple(int(127.5+127.5*c) for c in(x,y,z))+(255,)
def gemalt(name,w,h):
    r=random.Random(name); farbe=Image.new('RGBA',(w*F,h*F),(0,0,0,0)); norm=Image.new('RGBA',(w*F,h*F),(0,0,0,0)); f,n=ImageDraw.Draw(farbe),ImageDraw.Draw(norm)
    (_gras if name.startswith('gras') else _kopf)(name,r,f,n,w*F,h*F)
    return tuple(b.convert('RGBa').resize((w,h),Image.BOX).convert('RGBA') for b in(farbe,norm))
def _gras(name,r,f,n,w,h):
    halme=110
    for i in range(halme):
        # hinten dunkel und lang, vorn hell und kurz; aussen neigen sich die Halme nach aussen
        vorn=i/halme; q=r.uniform(-1,1); fuss=w*(.5+.36*q); lang=h*(r.uniform(.6,.98)-.4*vorn)*(1-.35*q*q); weit=w*(.1*q+r.uniform(-.06,.06)); dick=w*r.uniform(.008,.013)
        g=np.array([58,104,40])*(1-vorn)+np.array([128,186,74])*vorn; g=g*r.uniform(.85,1.12)
        S=14; mitte=lambda t:(fuss+weit*t**1.8,h-lang*(t-.12*t**3)/.88); breit=lambda t:dick*(1-t**1.6)*(.75+.5*t)
        for s in range(S):
            a,b=s/S,(s+1)/S; (xa,ya),(xb,yb)=mitte(a),mitte(b); ba,bb=breit(a),breit(b); c=g*(.5+.6*b)
            for seite,licht in((-1,.88),(1,1.1)):
                e=[(xa,ya),(xa+seite*ba,ya),(xb+seite*bb,yb),(xb,yb)]; f.polygon(e,fill=tuple(int(min(255,k*licht)) for k in c)+(255,)); n.polygon(e,fill=_norm(seite*.45,.2))
def _kopf(name,r,f,n,w,h):
    innen,aussen=((214,52,128),(255,150,205)) if name.endswith('rosa') else ((226,128,20),(255,214,84))
    m=w/2
    for lage,(gross,dreh,hell) in enumerate(((.49,0,.8),(.42,math.pi/6,1))):
        for i in range(6):
            w0=dreh+i*math.pi/3; R=m*2*gross
            for s in range(40,0,-1):
                # Blatt aus Querstreifen von der Spitze zur Mitte, laengs der Mitte gefaltet
                a,b=(s-1)/40,s/40; br=lambda t:R*.30*math.sin(math.pi*min(1,t**.8))**.8 if t<1 else 0
                P=lambda t,q:(m+math.cos(w0)*R*t-math.sin(w0)*q,h/2+math.sin(w0)*R*t+math.cos(w0)*q)
                c=[innen[k]+(aussen[k]-innen[k])*b for k in range(3)]
                for seite,licht in((-1,.9),(1,1.06)):
                    e=[P(a,0),P(a,seite*br(a)),P(b,seite*br(b)),P(b,0)]; f.polygon(e,fill=tuple(int(min(255,k*hell*licht)) for k in c)+(255,))
                    n.polygon(e,fill=_norm(-math.sin(w0)*seite*.4,-math.cos(w0)*seite*.4))
    for i in range(90):
        w0,d=r.uniform(0,math.tau),m*.2*math.sqrt(r.random()); x,y,k=m+math.cos(w0)*d,h/2+math.sin(w0)*d,m*.035
        l=r.uniform(.75,1.1); f.ellipse((x-k,y-k,x+k,y+k),fill=(int(min(255,232*l)),int(168*l),int(36*l),255)); n.ellipse((x-k,y-k,x+k,y+k),fill=_norm(0,.2))
