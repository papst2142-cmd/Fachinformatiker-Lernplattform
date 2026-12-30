"""Rechnet wand_4, die ruhige Tafel aus glatten Metallplatten (4 x 4 m, Platten 2 x 2 m, in beide Richtungen nahtlos).
Aufruf: python3 platten.py ZIELORDNER"""
import sys,numpy as np
from PIL import Image,ImageFilter
Z=sys.argv[1]; N=1024; r=np.random.default_rng(4)
def rau(bx,by):
    # nahtloses Rauschen: Zufall, ueber den Rand hinweg weichgezeichnet
    a=np.fft.rfft2(r.standard_normal((N,N))); fy,fx=np.fft.fftfreq(N)[:,None],np.fft.rfftfreq(N)[None]
    b=np.fft.irfft2(a*np.exp(-2*np.pi**2*((fx*bx)**2+(fy*by)**2)),(N,N)); return b/b.std()
y,x=np.mgrid[0:N,0:N]+.5; P=N//2; px,py=np.abs(x%P-P/2),np.abs(y%P-P/2)
# Abstand zum Plattenrand in Bildpunkten, Ecken leicht rund
R=22; qx,qy=np.maximum(px-(P/2-R),0),np.maximum(py-(P/2-R),0); rand=R-np.hypot(qx,qy)-0; innen=np.minimum(P/2-px,P/2-py); rand=np.where((qx>0)&(qy>0),rand,innen)
stufe=lambda a,l,h: np.clip((a-l)/(h-l),0,1)**2*(3-2*np.clip((a-l)/(h-l),0,1))
fuge=1-stufe(rand,2.5,6); fase=stufe(rand,3,12)
# umlaufende Sicke 16 cm vom Rand, Schrauben in den Ecken
sicke=np.exp(-((innen-44)/2.6)**2)*((px<P/2-40)&(py<P/2-40)); sx,sy=px-(P/2-24),py-(P/2-24); d=np.hypot(sx,sy); kopf=1-stufe(d,6,8); hof=np.exp(-((d-9)/2.2)**2)
hoehe=5*fase-1.6*sicke+2.4*kopf+.12*rau(1.2,14)
# jede Platte ein wenig anders
platte=np.float32([[1,.95],[.965,1.02]])[(y//P).astype(int),(x//P).astype(int)]
hell=(.66+.018*rau(30,60)+.012*rau(2,26))*platte*(1-.72*fuge)*(1-.22*sicke)*(1-.3*hof*(1-kopf))*(1+.1*kopf)*(1+.08*np.exp(-((rand-9)/3)**2))
Image.fromarray(np.uint8(np.clip(hell[...,None]*np.float32([.985,.995,1.015]),0,1)*255)).save(f'{Z}/wand_4_farbe.png')
gx=(np.roll(hoehe,-1,1)-np.roll(hoehe,1,1))/2; gy=(np.roll(hoehe,-1,0)-np.roll(hoehe,1,0))/2
n=np.dstack([-gx,gy,np.ones_like(gx)]); n/=np.linalg.norm(n,axis=2,keepdims=True)
klein=lambda b: Image.fromarray(np.uint8(np.clip(b,0,255))).resize((N//2,N//2),Image.BOX)
klein(n*127.5+127.5).save(f'{Z}/wand_4_normale.png')
klein(np.dstack([1-.6*fuge,.52+.05*rau(20,40)+.25*fuge,.8*np.ones_like(hell)])*255).save(f'{Z}/wand_4_orm.png')
