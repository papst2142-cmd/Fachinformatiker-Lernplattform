import itertools
ART=['Projektil','Wucht','Energie','Hitze','Strom','Korrosion']
# Schild: (Wirkung auf den Schild, Durchlass zur Panzerung), Abdeckung, Vorrat
SCH={
'Hüllschild':   ([50,75,200,50,150,100],[30,5,0,10,0,100],1.0),
'Frontschild':  ([25,200,75,50,75,100],[20,0,0,0,0,100],.8),
'Aufstellschild':([50,200,75,100,75,100],[15,0,0,0,0,100],.7),
'Kuppelschild': ([50,50,150,25,200,100],[15,0,0,0,0,100],1.0),
'Spiegelschild':([150,150,0,50,75,100],[40,10,0,10,0,100],.8),
}
PAN={'Stahl':[125,75,75,100,75,150],'Verbund':[50,150,75,150,100,75],'Reaktiv':[150,50,125,75,100,75],'Spiegel':[75,125,50,50,150,125]}
# Name: Platz, Art, Energie, Gewicht, Hitze/s, Schaden/s
W={
'Maschinengewehr':('A',0,8,1,2,30),'Gatling':('A',0,14,3,5,46),'Präzisionsgewehr':('A',0,10,2,2,33),'Streukanone':('A',0,12,3,4,42),'Schienenkanone':('A',0,26,4,5,70),
'Kanone':('A',1,14,3,3,38),'Granatwerfer':('A',1,12,3,3,35),
'Lasergewehr':('A',2,16,2,5,48),'Impulslaser':('A',2,12,1,4,34),'Plasmawerfer':('A',2,20,3,5,60),
'Flammenwerfer':('A',3,12,2,3,42),'Blitzwerfer':('A',4,16,2,4,44),'Säurespritze':('A',5,14,2,2,17),
'Hammer':('A',1,10,4,1,44),'Säge':('A',0,10,3,1,42),'Greifer':('A',1,8,2,1,12),
'Raketenwerfer':('S',1,14,3,3,38),'Suchraketen':('S',1,16,3,3,31),'Schwarmraketen':('S',1,20,4,5,46),'Mörser':('S',1,12,4,2,32),'Brandmörser':('S',3,14,4,3,36),
'Schulter-MG':('S',0,14,3,4,34),'Schulterlaser':('S',2,18,3,4,42),'Drohnen':('S',2,18,3,1,30),'Säurekapseln':('S',5,16,3,2,14),'Störwerfer':('S',4,10,2,2,18),
}
G={ # Name: Schild, Vorrat, Panzerung, Punkte
'Rostlaube (Liga 1)':(None,0,'Stahl',1),'Kesselwacht':(None,0,'Verbund',1),'Bulldogge':('Frontschild',1,'Stahl',1),'Glasfürst':('Hüllschild',2,'Spiegel',.6),
'Glucke':('Kuppelschild',1.6,'Verbund',.7),'Igel':('Hüllschild',.8,'Reaktiv',1),'Bastion':('Aufstellschild',1.6,'Verbund',.8),'Prisma':('Spiegelschild',1.3,'Stahl',.8)}
NAH=('Hammer','Säge','Flammenwerfer','Streukanone','Säurespritze','Greifer'); TR=.6; KUEHL=11
def zeit(waf,g,P=6000,S=3200):
    s,sv,p,pv=G[g]; hp=P*pv; h=sum(W[w][4] for w in waf); d=min(1,KUEHL/h) if h else 1
    offen=zu=brech=0
    for w in waf:
        _,a,_,_,_,dm=W[w]; dm*=d*TR*(.7 if w in NAH else 1); k=PAN[p][a]/100; offen+=dm*k
        if s: c=SCH[s][2]; du=SCH[s][1][a]/100; zu+=dm*k*(1-c+c*du); brech+=dm*c*(1-du)*SCH[s][0][a]/100
    if not s: return hp/offen
    t=0; sh=S*sv
    while t<900:
        n=sh/brech if brech>0 else 1e9
        if zu*n>=hp: return t+hp/zu
        hp-=zu*n; t+=n
        if offen*12>=hp: return t+hp/offen
        hp-=offen*12; t+=12; sh=S*sv*.5
    return 900
A=[w for w in W if W[w][0]=='A']; SU=[w for w in W if W[w][0]=='S']
START=('Maschinengewehr','Kanone','Raketenwerfer','Mörser')
E=62  # Energie fuer Waffen
def bauten():
    for a in itertools.combinations_with_replacement(A,2):
        for s in itertools.combinations_with_replacement(SU,2):
            if sum(W[x][2] for x in a+s)<=E and sum(W[x][3] for x in a+s)<=17: yield a+s
if __name__=='__main__':
    B=list(bauten()); print(len(B)); use={}
    for g in G:
        r=sorted((zeit(b,g),b) for b in B); med=r[len(r)//2][0]
        print(f"{g:20} Start {zeit(START,g):5.0f}  beste {r[0][0]:5.0f} Mitte {med:5.0f} schlecht {r[-1][0]:5.0f}", r[0][1])
        for t,b in r[:120]:
            for x in set(b): use.setdefault(x,set()).add(g[:4])
    for w in W: print(w, sorted(use.get(w,[])))
