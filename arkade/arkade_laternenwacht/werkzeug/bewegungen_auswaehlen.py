# Arkade-Prototyp Laternenwacht: gewaehlte Bewegungen aus Nicos UAL1.glb (Quaternius Universal Animation Library Source, CC0) unveraendert in
# eine kleine Datei ohne Netz schreiben (Knochen als Knoten).  bewegungen_auswaehlen.py <UAL1.glb> <ziel.glb> <Name> ...
import json,struct,sys
q,z,*namen=sys.argv[1:]
d=open(q,'rb').read(); n=struct.unpack('<I',d[12:16])[0]; j=json.loads(d[20:20+n]); b=d[20+n+8:]
an=[a for a in j['animations'] if a['name'] in namen]; fehlt=set(namen)-{a['name'] for a in an}
assert not fehlt,fehlt
neu=bytearray(); acc=[]; bv=[]; karte={}
G={'SCALAR':1,'VEC3':3,'VEC4':4,'VEC2':2,'MAT4':16}; K={5126:4,5123:2,5125:4,5121:1,5122:2,5120:1}
def nimm(i):
    if i in karte: return karte[i]
    a=dict(j['accessors'][i]); v=j['bufferViews'][a['bufferView']]
    g=G[a['type']]*K[a['componentType']]; assert v.get('byteStride',g)==g and 'sparse' not in a
    s=v.get('byteOffset',0)+a.get('byteOffset',0); roh=b[s:s+g*a['count']]
    while len(neu)%4: neu.append(0)
    bv.append({'buffer':0,'byteOffset':len(neu),'byteLength':len(roh)}); neu.extend(roh)
    a['bufferView']=len(bv)-1; a.pop('byteOffset',None); acc.append(a); karte[i]=len(acc)-1; return karte[i]
for a in an:
    for s in a['samplers']: s['input']=nimm(s['input']); s['output']=nimm(s['output'])
skins=j.get('skins',[])
for s in skins: s['inverseBindMatrices']=nimm(s['inverseBindMatrices'])
for k in j['nodes']: k.pop('mesh',None); k.pop('skin',None)
while len(neu)%4: neu.append(0)
o={'asset':j['asset'],'scene':j['scene'],'scenes':j['scenes'],'nodes':j['nodes'],'animations':an,'accessors':acc,'bufferViews':bv,'buffers':[{'byteLength':len(neu)}]}
t=json.dumps(o,separators=(',',':')).encode(); t+=b' '*(-len(t)%4)
open(z,'wb').write(struct.pack('<4sII',b'glTF',2,28+len(t)+len(neu))+struct.pack('<I4s',len(t),b'JSON')+t+struct.pack('<I4s',len(neu),b'BIN\0')+neu)
print(z,len(an),'Bewegungen',28+len(t)+len(neu),'Byte')
