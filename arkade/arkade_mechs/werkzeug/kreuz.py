from regeln import *
from concurrent.futures import ProcessPoolExecutor
B=list(bauten())
def best(g): return g,sorted((zeit(b,g),b) for b in B)
with ProcessPoolExecutor(4) as ex: R=dict(ex.map(best,G))
top={g:R[g][0][1] for g in G}
print('Start',[round(zeit(START,g)) for g in G])
for g in G: print(f"{g:20}",top[g],[round(zeit(top[g],x)) for x in G])
allr=min(B,key=lambda b:sum(zeit(b,g)/R[g][0][0] for g in G)); print('Allrounder',allr,[round(zeit(allr,g)) for g in G])
print('Verhaeltnis Allrounder/beste',[round(zeit(allr,g)/R[g][0][0],2) for g in G],'Start/beste',[round(zeit(START,g)/R[g][0][0],2) for g in G])
use={}
for g in G:
    lim=R[g][0][0]*1.2
    for t,b in R[g]:
        if t>lim: break
        for x in set(b): use.setdefault(x,set()).add(g[:4])
for w in W: print(w,W[w][0],ART[W[w][1]],sorted(use.get(w,[])))
