#!/usr/bin/env python3
# Erzeugt alle Klaenge und die zwei Musikschleifen selbst (nur gerechnet, keine fremden Aufnahmen). Aufruf: python3 klang.py <zielordner>
import sys,os,wave,subprocess,numpy as np
SR=44100; Z=np.random.default_rng(7); ziel=sys.argv[1]; NUR=set(sys.argv[2:]); os.makedirs(ziel,exist_ok=True)
def t(d): return np.arange(int(SR*d))/SR
def rausch(d): return Z.uniform(-1,1,int(SR*d))
def filt(x,lo=0,hi=20000,w=.25):       # weiches Bandfilter ueber die Frequenzen
    X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/SR)+1e-9
    g=1/(1+(f/hi)**(2/w)); g*=1/(1+(lo/f)**(2/w)) if lo else 1; return np.fft.irfft(X*g,len(x))
def aus(x,k): return x*np.exp(-t(len(x)/SR)[:len(x)]*k)
def an(x,d): n=int(SR*d); x=x.copy(); x[:n]*=np.linspace(0,1,n); return x
def gleit(f0,f1,d,k=1.0):  # Ton, der von f0 nach f1 gleitet
    u=(t(d)/d)**k; return np.sin(2*np.pi*np.cumsum(f0*(f1/f0)**u)/SR)
def mix(d,*l):
    o=np.zeros(int(SR*d))
    for a,s,x in l: i=int(a*SR); n=min(len(x),len(o)-i); o[i:i+n]+=s*x[:n]
    return o
def hall(x,d=.5,m=.25,hi=3500):
    r=filt(rausch(d),200,hi)*np.exp(-t(d)*6/d); n=len(x)+len(r); y=np.fft.irfft(np.fft.rfft(x,n)*np.fft.rfft(r,n),n); return np.concatenate([x,np.zeros(len(r))])+m*y/np.abs(y).max()*np.abs(x).max()
def satt(x,g): return np.tanh(x*g)/np.tanh(g)
def metall(d,fs,k): return sum(np.sin(2*np.pi*f*t(d)+i)*np.exp(-t(d)*k*(1+i*.35)) for i,f in enumerate(fs))/len(fs)
L={}
def raus(n,x,laut=.8):
    if NUR and n not in NUR: return
    x=x-np.mean(x); m=int(SR*.004); x[-m:]*=np.linspace(1,0,m); x=x/np.abs(x).max()*laut; w=wave.open(f'{ziel}/{n}.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x*32767).astype('<i2').tobytes()); w.close(); L[n]=(len(x)/SR,np.sqrt(np.mean(x**2)))
def bumm(d,f0,f1,k,rk,hi): return mix(d,(0,1,gleit(f0,f1,d,.5)*np.exp(-t(d)*k)),(0,.8,filt(rausch(d),40,hi)*np.exp(-t(d)*rk)))
raus('klick',mix(.06,(0,1,aus(np.sin(2*np.pi*1500*t(.05)),110)),(0,.4,aus(filt(rausch(.03),2000,8000),160))),.35)
raus('schritt',hall(satt(mix(.38,(0,1,gleit(95,42,.36,.5)*np.exp(-t(.36)*13)),(0,.5,aus(filt(rausch(.2),60,900),24)),(.03,.18,metall(.3,[310,522,787],17))),1.6),.25,.12),.7)
raus('kanone',hall(satt(bumm(.55,190,45,8,11,2600),2.4),.7,.35,2200),.9)
raus('gatling',satt(mix(.12,(0,1,aus(filt(rausch(.11),180,4200),42)),(0,.8,gleit(210,90,.09)*np.exp(-t(.09)*38))),2),.6)
raus('schiene',hall(satt(mix(.8,(0,1,gleit(2600,70,.7,.35)*np.exp(-t(.7)*6)),(0,.9,aus(filt(rausch(.6),120,7000),12)),(0,.7,gleit(120,38,.7,.5)*np.exp(-t(.7)*6))),2),.8,.35),.9)
raus('laden',an(mix(.7,(0,1,gleit(140,1500,.7,1.4)*np.linspace(.2,1,int(SR*.7))),(0,.35,gleit(282,3010,.7,1.4)*np.linspace(0,1,int(SR*.7)))),.05),.5)
raus('laser',an(satt(mix(.24,(0,1,np.sin(2*np.pi*620*t(.24)+3*np.sin(2*np.pi*93*t(.24)))),(0,.35,filt(rausch(.24),2500,9000))),1.2)*np.sin(np.pi*t(.24)/.24)**.5,.01),.32)
raus('plasma',hall(satt(mix(.5,(0,1,gleit(900,110,.45,.4)*np.exp(-t(.45)*7)),(0,.6,np.sin(2*np.pi*70*t(.4)+6*np.exp(-t(.4)*9)*np.sin(2*np.pi*211*t(.4)))*np.exp(-t(.4)*8))),1.8),.4,.25),.75)
raus('spritze',an(filt(rausch(.16),900,5200)*np.exp(-t(.16)*10)*(1+.5*np.sin(2*np.pi*38*t(.16))),.01),.3)
raus('raketen',hall(an(mix(.8,(0,1,filt(rausch(.75),150,3800)*np.exp(-t(.75)*4)),(0,.5,gleit(160,60,.4)*np.exp(-t(.4)*9))),.015),.4,.2),.65)
raus('moerser',hall(satt(mix(.5,(0,1,gleit(150,52,.4,.4)*np.exp(-t(.4)*9)),(0,.4,aus(filt(rausch(.3),90,1400),18))),2),.5,.25),.8)
raus('treffer',mix(.22,(0,1,aus(filt(rausch(.2),300,5000),28)),(0,.6,metall(.22,[420,905,1370,2210],24))),.6)
raus('wirkt',mix(.32,(0,1,aus(np.sin(2*np.pi*1320*t(.3)),13)),(.045,.9,aus(np.sin(2*np.pi*1980*t(.27)),13))),.45)
raus('prallt',mix(.16,(0,1,metall(.16,[190,287,431],30)),(0,.4,aus(filt(rausch(.1),200,1200),45))),.4)
raus('treffer_schwer',hall(satt(mix(.8,(0,1,bumm(.8,130,36,6,8,1800)),(.01,.35,metall(.7,[233,371,618,993],7))),2.6),.6,.3),.95)
raus('einschlag',hall(satt(bumm(.9,110,32,5,6,1500),2.4),.9,.4,1600),.9)
raus('schild',mix(.3,(0,1,np.sin(2*np.pi*480*t(.3)+4*np.exp(-t(.3)*14)*np.sin(2*np.pi*720*t(.3)))*np.exp(-t(.3)*15))),.45)
raus('schild_bricht',hall(mix(.8,(0,1,gleit(1900,140,.7,.6)*np.exp(-t(.7)*5)),*[(.02+i*.035,.35,metall(.4,list(Z.uniform(1200,4800,3)),16)) for i in range(9)]),.7,.35,6000),.75)
raus('abriss',hall(satt(mix(1.0,(0,1,bumm(.9,120,38,6,7,2600)),(.05,.5,metall(.9,[157,263,419,702,1130],5)),(.12,.4,aus(filt(rausch(.6),800,5000),9))),2.2),.6,.3),.9)
raus('bruch',hall(satt(mix(.9,(0,1,aus(filt(rausch(.9),60,1500),5)),*[(.03+i*.06,.5,aus(filt(rausch(.2),200,2600),26)) for i in range(9)],(0,.8,gleit(90,34,.7)*np.exp(-t(.7)*6))),2),.6,.3),.9)
raus('stoss',an(mix(.42,(0,1,filt(rausch(.4),250,5200)*np.exp(-t(.4)*8)),(0,.4,gleit(240,80,.35)*np.exp(-t(.35)*10))),.012),.6)
raus('warnung',mix(.42,*[(i*.14,1,aus(np.sign(np.sin(2*np.pi*(740 if i<2 else 988)*t(.11)))*.4+np.sin(2*np.pi*(740 if i<2 else 988)*t(.11)),9)) for i in range(3)]),.38)
raus('ansturm',an(satt(mix(1.2,(0,1,np.sin(2*np.pi*np.cumsum(62+38*(t(1.2)/1.2))/SR)+.5*np.sin(4.03*np.pi*np.cumsum(62+38*(t(1.2)/1.2))/SR)),(0,.4,filt(rausch(1.2),80,900))),2.5)*np.minimum(1,(1.2-t(1.2))*4),.08),.32)
raus('knapp',an(mix(.35,(0,1,filt(rausch(.35),700,6000)*np.sin(np.pi*t(.35)/.35)**2),(.05,.25,gleit(900,1500,.25)*np.sin(np.pi*t(.25)/.25))),.01),.45)
raus('notaus',mix(1.3,(0,1,gleit(420,48,1.2,.7)*np.exp(-t(1.2)*1.5)),(.1,.5,an(filt(rausch(1.1),1500,7000)*np.exp(-t(1.1)*3),.05))),.6)
raus('einheit',hall(an(sum(np.sin(2*np.pi*f*t(1.1)+i)*np.exp(-t(1.1)*2.6) for i,f in enumerate([220,330,440,660,880])),.12),.9,.4,5000),.6)
raus('gong',hall(metall(1.9,[196,392*1.01,523,784*.99,1176],2.0),.8,.3),.65)
raus('ende',hall(satt(mix(1.8,(0,1,bumm(1.7,120,28,2.6,3.2,1300)),(.25,.7,bumm(1.2,90,30,4,5,1800))),2.2),1.0,.4),.95)
raus('einbau',mix(.75,(0,.8,metall(.4,[520,1040,1710],13)),*[(.12+i*.05,.45,aus(filt(rausch(.04),900,5000),60)) for i in range(7)],(.52,1,metall(.23,[330,660,1240],18)),(.52,.6,aus(filt(rausch(.1),200,2500),35))),.55)
# ---- Musik: schwerer Maschinentakt in e-Moll, 16 Takte, nahtlos (Nachklang laeuft am Anfang weiter)
def saege(f,d,n=14):
    x=t(d); return sum(np.sin(2*np.pi*f*k*x)/k for k in range(1,n+1) if f*k<9000)*.6
def schleife(bpm,takte,bauen,hi=16000):
    b=60/bpm; d=takte*4*b; N=int(round(d*SR)); o=np.zeros((2,N+SR*3))
    def setz(a,x,s=1.0,pan=0.0): i=int(a*b*SR); n=min(len(x),o.shape[1]-i); o[0,i:i+n]+=s*x[:n]*(1-max(pan,0)); o[1,i:i+n]+=s*x[:n]*(1+min(pan,0))
    bauen(setz,b,takte); y=o[:,:N].copy(); r=o[:,N:]; y[:,:r.shape[1]]+=r; y=np.tanh(y*.9); return y/np.abs(y).max()*.82
def note(n): return 440*2**((n-69)/12)
KICK=satt(mix(.32,(0,1,gleit(150,42,.3,.35)*np.exp(-t(.3)*10)),(0,.3,aus(filt(rausch(.02),1000,6000),200))),1.8)
SNARE=hall(satt(mix(.24,(0,1,aus(filt(rausch(.22),500,7500),17)),(0,.7,gleit(230,160,.14)*np.exp(-t(.14)*22))),1.6),.35,.25)
HUT=aus(filt(rausch(.06),6500,15000),70); AMB=hall(metall(.5,[317,811,1283,2011],9),.5,.3)
def kampfm(setz,b,T):
    G=[40,40,43,38, 40,40,45,47]
    def gitarre(n,d):
        x=saege(note(n),d)+saege(note(n)*1.006,d)+.8*saege(note(n+7),d); return filt(satt(x*np.exp(-t(d)*3.2),3.2),70,3600)
    cache={}
    for q in range(T):
        g=G[(q//2)%8] if T>8 else G[q%8]; a=q*4
        for s,p in enumerate([1,0,1,1,0,1,1,0]):
            if p:
                k=(g,s in(0,3)); cache.setdefault(k,an(gitarre(g,b*(.9 if k[1] else .42)),.003)); setz(a+s*.5,cache[k],.40,-.25); setz(a+s*.5+.012,cache[k],.40,.25)
        for s in ([0,1.5,2,3.5] if q%2 else [0,2,2.5]): setz(a+s,KICK,.85)
        for s in (1,3): setz(a+s,SNARE,.55)
        for s in range(8): setz(a+s*.5,HUT,.16 if s%2 else .10,.3)
        if q%4==3: [setz(a+3+i*.25,SNARE,.3+.08*i) for i in range(4)]
        setz(a+2.5,AMB,.16,.4)
        if q>=T//2:      # Melodie in der zweiten Haelfte
            m=[64,67,71,69, 67,66,64,62][q%8]; d=b*3.4; x=t(d); f=note(m); v=np.sin(2*np.pi*f*x+.25*np.sin(2*np.pi*5.5*x)*np.minimum(1,x))+.4*np.sin(4*np.pi*f*x)+.2*np.sin(6*np.pi*f*x); setz(a,hall(an(v*np.exp(-x*.7),.03),.6,.25),.12)
def werkm(setz,b,T):
    AK=[[52,59,64,67],[48,55,64,67],[45,52,60,64],[47,54,59,66]]
    for q in range(T):
        a=q*4; ak=AK[(q//2)%4]; d=b*4.6
        if q%2==0:
            for i,n in enumerate(ak): x=t(d*1.9); v=(np.sin(2*np.pi*note(n)*x)+.3*np.sin(2*np.pi*note(n)*2.003*x))*np.sin(np.pi*x/x[-1])**.8; setz(a,v,.10,[-.4,.3,-.2,.4][i])
        for s in range(8): n=ak[[0,2,1,3,2,1,3,2][s]]+12; x=t(.7); setz(a+s*.5,an(np.sin(2*np.pi*note(n)*x)*np.exp(-x*6),.004),.09,.35*(-1)**s)
        for s in (0,2.5): setz(a+s,filt(KICK,30,700),.45)
        setz(a+2,AMB,.12,.3); setz(a+.75+(q%3)*.5,HUT,.08,-.4); setz(a,filt(saege(note(ak[0]-12),b*3.6,6)*np.exp(-t(b*3.6)*.9),30,320),.28)
for n,(bpm,T,f) in {'musik_kampf':(128,32,kampfm),'musik_werkstatt':(92,16,werkm)}.items():
    if NUR and n not in NUR: continue
    y=schleife(bpm,T,f); p=subprocess.run(['ffmpeg','-loglevel','error','-y','-f','f32le','-ar',str(SR),'-ac','2','-i','-','-c:a','libvorbis','-q:a','4',f'{ziel}/{n}.ogg'],input=y.T.astype('<f4').tobytes()); L[n]=(y.shape[1]/SR,np.sqrt(np.mean(y**2)))
# ---- Waffen aus MX-5, eigener Zufall: die Klaenge davor bleiben gleich
Z=np.random.default_rng(23)
raus('schwer',hall(satt(mix(.5,(0,1,bumm(.45,240,52,10,15,3600)),(0,.4,metall(.2,[380,720,1310],30))),2.4),.5,.3,3000),.85)
raus('klinge',an(satt(mix(.46,(0,1,(gleit(150,70,.44)+.6*gleit(302,143,.44)+.3*gleit(760,240,.44))*np.sin(np.pi*t(.44)/.44)**1.3),(.02,.45,filt(rausch(.4),900,7000)*np.sin(np.pi*t(.4)/.4)**2)),1.5),.01),.6)
raus('emp',hall(satt(mix(.6,(0,1,gleit(60,620,.16,1.6)*np.linspace(.2,1,int(SR*.16))),(.14,1,gleit(1500,80,.42,.4)*np.exp(-t(.42)*8)),(.14,.5,aus(filt(rausch(.3),1200,9000),18))),1.8),.4,.25),.75)
raus('gelaehmt',an(satt(mix(1.5,(0,1,gleit(520,40,1.2,.6)*np.exp(-t(1.2)*2)),*[(.05+.13*i,.6,aus(filt(rausch(.07),1800,9500),45)) for i in range(10)],(0,.35,np.sign(np.sin(2*np.pi*50*t(1.3)))*np.exp(-t(1.3)*2))),1.6),.005),.65)
for n in L: print(f'{n:16} {L[n][0]:6.2f} s  Lautheit {20*np.log10(L[n][1]):6.1f} dB')
