"""Packt die Pflanzenzellen aus pflanzen.py zu einem Bild (Farbe mit Durchsicht, Normale) und schreibt die Tafel der Ausschnitte.
Aufruf: python3 atlas.py ORDNER_ZELLEN ZIELORDNER"""
import os,sys,json,numpy as np
from PIL import Image,ImageFilter
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from gemalt import gemalt
Q,Z=sys.argv[1],sys.argv[2]
# Name: Platz x, y, Breite, Hoehe im Bild 2048 x 2048; Ausschnitt in Metern
P={'farn_a':(0,0,512,512,1.25,1.25),'farn_b':(512,0,512,512,1.25,1.25),'st_a':(1024,0,512,512,1.3,1.3),'st_b':(1536,0,512,512,1.3,1.3),
'st_c':(0,512,512,512,1.3,1.3),'st_d':(512,512,512,512,1.3,1.3),'gras_a':(1024,512,512,256,1.2,.6),'gras_b':(1024,768,512,256,1.2,.6),
'moos_a':(1536,512,512,256,2,1),'moos_b':(1536,768,512,256,2,1),'ranke_0':(0,1024,256,1024,1,4),'ranke_1':(256,1024,256,1024,1,4),'ranke_2':(512,1024,256,1024,1,4),'ranke_3':(768,1024,256,1024,1,4),
'baum':(1024,1024,600,700,2.4,2.8),'bl_rosa':(1632,1024,384,512,.75,1),'bl_gelb':(1632,1540,126,252,.5,1),'kopf_rosa':(1760,1540,126,126,1,1),'kopf_gelb':(1888,1540,126,126,1,1),'fels_a':(1024,1792,512,256,3.2,1.6),'fels_b':(1536,1792,512,256,3.2,1.6)}
farbe=np.zeros((2048,2048,3),np.float32); klar=np.zeros((2048,2048),np.uint8); norm=np.zeros((2048,2048,3),np.uint8); norm[:]=(128,128,255); T={}
def ton(n,a):
    r,g,b=a[...,0],a[...,1],a[...,2]
    if n.startswith('fels'):
        # braun -> graugruen wie das Gestein der Station, Zeichnung bleibt
        h=a@np.float32([.3,.59,.11]); return np.clip(h[...,None]*np.float32([1.12,1.2,1.08])*1.25*.8+a*.2,0,255)
    if n in('bl_rosa','ranke_3'):
        gelb=(r>g*1.05)&(b<g*.6)&(g>75); a=a.copy(); a[gelb]=np.stack([g*.62,g*.95,b*.8],-1)[gelb]
        rosa=(b>g*1.15)&(r>g*1.2); a[rosa]=np.clip(a[rosa]*1.35,0,255); return np.where(rosa[...,None],a,np.clip(a*1.35,0,255))
    if n[:4] in('gras','kopf'): return a
    if n=='bl_gelb': return np.clip(a*1.2,0,255)
    f=1. if n=='st_d' else 1.45 if n.startswith('st_') else 1.55
    if n=='st_c':
        rot=(r>g*1.8)[...,None]; return np.where(rot,np.clip(a*1.15,0,255),np.clip(a*f,0,255))
    return np.clip(a*f,0,255)
for n,(x,y,w,h,mb,mh) in P.items():
    # Graeser und grosse Bluetenkoepfe sind gemalt: die Halme und Bluetenblaetter der Modelle sind feiner als ein Bildpunkt
    f,m=gemalt(n,w-6,h-6) if n[:4] in('gras','kopf') else (Image.open(f'{Q}/{n}_farbe.png').convert('RGBA'),Image.open(f'{Q}/{n}_normale.png').convert('RGBA'))
    # Rand von 3 Punkten frei, damit kein Nachbar hineinlaeuft
    iw,ih=w-6,h-6; f=f.convert('RGBa').resize((iw,ih),Image.LANCZOS).convert('RGBA'); m=m.convert('RGBa').resize((iw,ih),Image.LANCZOS).convert('RGBA')
    F=np.asarray(f); A=F[...,3]; a=ton(n,F[...,:3].astype(np.float32)); s=np.s_[y+3:y+3+ih,x+3:x+3+iw]
    farbe[s]=a; klar[s]=A; M=np.asarray(m); norm[s]=np.where(M[...,3:]>8,M[...,:3],np.uint8([128,128,255]))
    zz,ss=np.where(A>100); l,r2,o,u=ss.min(),ss.max()+1,zz.min(),zz.max()+1
    # u0 v0 u1 v1 (Bild), dann links/unten/rechts/oben in Metern (0 = Mitte bzw. Unterkante, haengende: Oberkante)
    hoch0=mh if n[:4] not in('rank','moos') else 0
    T[n]=[round(float(v),5) for v in((x+3+l)/2048,(y+3+o)/2048,(x+3+r2)/2048,(y+3+u)/2048,(l/iw-.5)*mb,hoch0-u/ih*mh,(r2/iw-.5)*mb,hoch0-o/ih*mh)]
    print(n,a[A>200].mean(0).round(),T[n])
# Farbe unter die Raender ziehen (sonst dunkle Saeume in der Ferne)
k=np.clip(farbe,0,255).astype(np.uint8); da=klar>100; k[~da]=0
for r in(2,6,20,80):
    kb=np.asarray(Image.fromarray(k).filter(ImageFilter.BoxBlur(r))).astype(np.float32); gb=np.asarray(Image.fromarray(da.astype(np.uint8)*255).filter(ImageFilter.BoxBlur(r))).astype(np.float32)
    neu=~da&(gb>=6); k[neu]=np.clip(kb*255/np.maximum(gb,1)[...,None],0,255)[neu]; da=da|neu
Image.fromarray(np.dstack([k,klar])).save(f'{Z}/pflanzen_farbe.png'); Image.fromarray(norm).resize((1024,1024),Image.BOX).save(f'{Z}/pflanzen_normale.png'); json.dump(T,open(f'{Z}/pflanzen.json','w'),indent=0)
