import json,sys,numpy as np
from multiprocessing import Pool
D=json.load(open('/tmp/dump.json')); N=56
def views():
    V=[]
    for yaw in np.radians([0,35,70,90,125,160]):
        for pit in np.radians([0,25]):
            f=np.array([np.sin(yaw)*np.cos(pit),-np.sin(pit),np.cos(yaw)*np.cos(pit)]);x=np.cross([0,1,0],f);x/=np.linalg.norm(x);y=np.cross(f,x);V.append(np.array([x,y]))
    return np.array(V)
W=views()
def raster(T,lo,h):
    out=np.zeros((len(W),N,N),bool); g=(np.arange(N)+.5)*h
    X,Y=np.meshgrid(lo[0]+g,lo[1]+g); 
    for k,w in enumerate(W):
        P=T@w.T
        for t in P:
            a,b,c=t; d=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
            if abs(d)<1e-9: continue
            i0,j0=np.floor((t.min(0)-lo)/h).astype(int); i1,j1=np.ceil((t.max(0)-lo)/h).astype(int)+1
            s=np.s_[max(j0,0):j1,max(i0,0):i1]; x=X[s];y=Y[s]
            u=((b[1]-c[1])*(x-c[0])+(c[0]-b[0])*(y-c[1]))/d; v=((c[1]-a[1])*(x-c[0])+(a[0]-c[0])*(y-c[1]))/d
            out[k][s]|=(u>=0)&(v>=0)&(u+v<=1)
    return out,np.stack([X,Y],-1)
def sdf(p,G,sym):
    # p: n x 7
    best=np.full((len(W),N,N),9.)
    for q in p:
        for m in ([1,-1] if sym and abs(q[0])+abs(q[3])>1e-6 else [1]):
            a=(q[:3]*[m,1,1])@W.transpose(0,2,1).reshape(-1,2,3)[0].T if 0 else W@(q[:3]*[m,1,1]); b=W@(q[3:6]*[m,1,1])
            d=b-a; l=(d*d).sum(1)+1e-9; r=G[None]-a[:,None,None]
            t=np.clip((r*d[:,None,None]).sum(-1)/l[:,None,None],0,1); e=r-t[...,None]*d[:,None,None]
            best=np.minimum(best,np.sqrt((e*e).sum(-1))-q[6])
    return best
def fit(a):
    ra,te,n,sym=a; V=np.array(D[ra][te]).reshape(-1,3,3); 
    if len(V)==0: return ra,te,None
    c=V.reshape(-1,3); R=np.abs(c@W.transpose(2,1,0).reshape(3,-1)).max()*1.15; h=2*R/N; T,G=raster(V,np.array([-R,-R]),h)
    lo,hi=c.min(0),c.max(0); best=None
    for seed in range(3):
        g=np.random.default_rng(seed); p=[]
        for i in range(n):
            q=c[g.integers(len(c))]*.6+(lo+hi)/2*.4; z=c[g.integers(len(c))]*.6+(lo+hi)/2*.4; p.append([*q,*z,.3*(hi-lo).min()])
        p=np.array(p); 
        if sym: p[0,[0,3]]=0
        f=lambda p:((sdf(p,G,sym)<0)!=T).sum()
        c0=f(p); st=.25
        for it in range(1100):
            st=.25*(.02/.25)**(it/1100); z=p.copy(); i=g.integers(n); z[i]+=g.normal(size=7)*st*(g.random(7)<.45); z[:,6]=np.clip(z[:,6],.06,2)
            if sym: z[0,[0,3]]=0
            c1=f(z)
            if c1<=c0: p,c0=z,c1
        if best is None or c0<best[0]: best=(c0,p)
    S=sdf(best[1],G,sym)<0
    return ra,te,best[1].round(2).tolist(),round(float((S&T).sum()/T.sum()),3),round(float((S&~T).sum()/T.sum()),3),lo.round(2).tolist(),hi.round(2).tolist()
if __name__=='__main__':
    J=[(ra,'rumpf',4,True) for ra in D]+[(ra,'arm1',3 if ra=='titan' else 2,False) for ra in D]
    with Pool(4) as P:
        R=[]
        for r in P.imap_unordered(fit,J): print(r,flush=True); R.append(r)
    json.dump(R,open('/tmp/fit.json','w'))
