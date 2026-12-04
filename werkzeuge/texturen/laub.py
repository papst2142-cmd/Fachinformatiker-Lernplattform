# A 1.51.0 Herbst V3 Bunt (Nico 03.12.2026, Weisung P12-609 Punkt 1, Entwurf P12-603/P12-368): Laub-Kachel aus einzelnen
# Blaettern der ambientCG-LeafSets 007, 011, 021, 027, 028 (CC0), verstreut mit festem Samen.
# Aufruf: python3 -I werkzeuge/texturen/laub.py <ordner mit L007/LeafSet007_1K-PNG_Color.png usw.> <ausgabeordner>
# Ausgabe je Variante: <name>_farbe.jpg (Blattfarbe), <name>m_farbe.jpg (R Deckung, G Rang, B Schattensaum), dazu flache _normal.jpg
import sys, random, numpy as np
from PIL import Image, ImageFilter
Q=sys.argv[1]; AUS=sys.argv[2]
N=2048; KACHEL_M=2.4
def blaetter(nr):
    c=np.asarray(Image.open(f'{Q}/L{nr}/LeafSet{nr}_1K-PNG_Color.png').convert('RGB')).astype(np.float32)
    o=np.asarray(Image.open(f'{Q}/L{nr}/LeafSet{nr}_1K-PNG_Opacity.png').convert('L')).astype(np.float32)/255
    out=[]
    def teile(y0,y1,x0,x1,tief=0):
        sub=o[y0:y1,x0:x1]>0.5
        if sub.sum()<200: return
        rows=np.where(sub.any(1))[0]; cols=np.where(sub.any(0))[0]
        y0,y1,x0,x1=y0+rows[0],y0+rows[-1]+1,x0+cols[0],x0+cols[-1]+1
        sub=o[y0:y1,x0:x1]>0.5
        for achse in (0,1):
            prof=sub.any(1-achse) if achse==0 else sub.any(0)
            leer=np.where(~prof)[0]
            if len(leer)>0 and tief<8:
                # an der laengsten leeren Luecke teilen
                g=leer[len(leer)//2]
                if achse==0: teile(y0,y0+g,x0,x1,tief+1); teile(y0+g,y1,x0,x1,tief+1)
                else: teile(y0,y1,x0,x0+g,tief+1); teile(y0,y1,x0+g,x1,tief+1)
                return
        out.append((c[y0:y1,x0:x1].copy(), o[y0:y1,x0:x1].copy()))
    teile(0,o.shape[0],0,o.shape[1])
    return out
def kachel(name, sets, anzahl, seed, hell=0.9):
    rnd=random.Random(seed)
    alle=[]
    for nr,gew in sets:
        bl=blaetter(nr); print(name,nr,len(bl),'Blaetter')
        alle+= [b for b in bl for _ in range(gew)]
    farbe=np.zeros((N,N,3),np.float32); deck=np.zeros((N,N),np.float32); rang=np.ones((N,N),np.float32); saum=np.zeros((N,N),np.float32)
    raenge=sorted([rnd.random() for _ in range(anzahl)], reverse=True)  # hohe Raenge zuerst, niedrige oben drauf
    for r in raenge:
        cb,ob=rnd.choice(alle)
        laenge=rnd.uniform(0.13,0.22)/KACHEL_M*N
        im=Image.fromarray(np.dstack([cb,ob*255]).clip(0,255).astype(np.uint8),'RGBA')
        s=laenge/max(im.size); im=im.resize((max(2,int(im.size[0]*s)),max(2,int(im.size[1]*s))),Image.LANCZOS)
        im=im.rotate(rnd.uniform(0,360),resample=Image.BICUBIC,expand=True)
        a=np.asarray(im).astype(np.float32); al=a[...,3]/255; rgb=a[...,:3]*hell
        # Schattensaum: Deckung weichgezeichnet, leicht versetzt
        sm=np.asarray(Image.fromarray((al*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(laenge*0.06))).astype(np.float32)/255
        h,w=al.shape; x=rnd.randrange(N); y=rnd.randrange(N)
        ys=(np.arange(h)+y)%N; xs=(np.arange(w)+x)%N
        Y,X=np.ix_(ys,xs)
        m=al>0.02
        farbe[Y,X]=np.where(al[...,None]>0.5, rgb, farbe[Y,X])
        deck[Y,X]=np.maximum(deck[Y,X]*(1-al), al)
        rang[Y,X]=np.where(al>0.35, r, np.where(sm>0.05, np.minimum(rang[Y,X], r), rang[Y,X]))
        saum[Y,X]=np.where(al>0.35, saum[Y,X]*(1-al), np.maximum(saum[Y,X], sm))
    mittel=farbe[deck>0.5].mean(0)
    farbe=np.where(deck[...,None]>0.5, farbe, mittel)
    Image.fromarray(farbe.clip(0,255).astype(np.uint8)).save(f'{AUS}/eigen_{name}_farbe.jpg',quality=95)
    Image.fromarray(np.dstack([deck*255,rang*255,saum*255]).clip(0,255).astype(np.uint8)).save(f'{AUS}/eigen_{name}m_farbe.jpg',quality=97)
    flach=Image.new('RGB',(64,64),(128,128,255))
    for n2 in (name,name+'m'): flach.save(f'{AUS}/eigen_{n2}_normal.jpg',quality=95)
    print(name,'Deckung bei Rang<1:',(deck>0.5).mean().round(3))
if __name__=='__main__':
    kachel('LaubBunt',[('027',3),('028',3),('021',1),('007',2),('011',1)],1000,3)
