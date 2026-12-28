"""Bodenschnitte und Waende als Kacheln 4 x 4 m aus eigenen Formen und Poly-Haven-Modellen (CC0): Farbe, Normale, ORM.

Aufruf ueber kulisse.sh; NUR=name,name rechnet nur diese Bilder.
"""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from gemein import *
Z=os.environ['ZIEL']+'/'; nur=os.environ.get('NUR'); nur=nur.split(',') if nur else None; R=random.uniform
G={}
def met(name,farbe,rau=.55,metall=0.,fleck=.1,kante=.35):
    """lackiertes Blech: Flecken, Laufspuren nach unten, helle Kanten"""
    if name in G: return G[name]
    m=stoff(name,farbe,rau); t=m.node_tree; n=t.nodes; l=t.links; b=n['Principled BSDF']; b.inputs['Metallic'].default_value=metall
    tc=n.new('ShaderNodeNewGeometry'); mp=n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(5,5,.55); l.new(tc.outputs['Position'],mp.inputs[0])
    a=n.new('ShaderNodeTexNoise'); a.inputs['Scale'].default_value=2.2; a.inputs['Detail'].default_value=6; l.new(mp.outputs[0],a.inputs['Vector'])
    c=n.new('ShaderNodeTexNoise'); c.inputs['Scale'].default_value=7; c.inputs['Detail'].default_value=8; l.new(tc.outputs['Position'],c.inputs['Vector'])
    s=n.new('ShaderNodeMath'); s.operation='ADD'; l.new(a.outputs[0],s.inputs[0]); l.new(c.outputs[0],s.inputs[1])
    r=n.new('ShaderNodeMapRange'); r.inputs['From Min'].default_value=.7; r.inputs['From Max'].default_value=1.3; r.inputs['To Min'].default_value=1-fleck*1.6; r.inputs['To Max'].default_value=1+fleck; l.new(s.outputs[0],r.inputs[0])
    # Kante: weiche Normale (Bevel) weicht von der glatten ab
    be=n.new('ShaderNodeBevel'); be.samples=8; be.inputs['Radius'].default_value=.018
    d=n.new('ShaderNodeVectorMath'); d.operation='DOT_PRODUCT'; l.new(be.outputs[0],d.inputs[0]); l.new(tc.outputs['True Normal'],d.inputs[1])
    e=n.new('ShaderNodeMapRange'); e.inputs['From Min'].default_value=1; e.inputs['From Max'].default_value=.72; e.inputs['To Min'].default_value=0; e.inputs['To Max'].default_value=kante; l.new(d.outputs['Value'],e.inputs[0])
    vm=n.new('ShaderNodeVectorMath'); vm.operation='SCALE'; vm.inputs[0].default_value=farbe; l.new(r.outputs[0],vm.inputs['Scale'])
    mi=n.new('ShaderNodeMix'); mi.data_type='RGBA'; l.new(e.outputs[0],mi.inputs['Factor']); l.new(vm.outputs[0],mi.inputs['A']); mi.inputs['B'].default_value=(.75,.76,.78,1); l.new(mi.outputs['Result'],b.inputs['Base Color']); l.new(be.outputs[0],b.inputs['Normal'])
    rr=n.new('ShaderNodeMapRange'); rr.inputs['From Min'].default_value=.3; rr.inputs['From Max'].default_value=.7; rr.inputs['To Min'].default_value=rau-.15; rr.inputs['To Max'].default_value=rau+.2; l.new(c.outputs[0],rr.inputs[0]); l.new(rr.outputs[0],b.inputs['Roughness'])
    G[name]=m; return m
def frisch():
    leer(); G.clear()
    return dict(grau=met('grau',(.42,.43,.45)),hell=met('hell',(.62,.63,.65)),dunkel=met('dunkel',(.16,.17,.19)),tief=met('tief',(.045,.05,.06),.8,0,.1,.1),gelb=met('gelb',(.72,.42,.03)),rot=met('rot',(.55,.07,.04)),gruen=met('gruen',(.09,.33,.22)),rost=met('rost',(.5,.2,.06)),blau=met('blau',(.08,.2,.5)),stahl=met('stahl',(.35,.37,.4),.35,.8),weiss=met('weiss',(.75,.75,.74)),schwarz=met('schwarz',(.02,.02,.025),.6),holz=met('holz',(.42,.25,.12),.7,0,.18,.15),stoff=met('stoffb',(.34,.36,.42),.9,0,.1,.05),lampe=met('lampe',(.1,.75,.7),.3,0,0,0))
def kasten(x0,z0,x1,z1,vorn,m,fase=.02,hinten=0,ecken=0,dreh=0):
    """Kasten vor der Wand: von x0/z0 bis x1/z1, Vorderseite vorn Meter vor der Ebene"""
    bpy.ops.mesh.primitive_cube_add(size=1); o=bpy.context.object; o.scale=(x1-x0,vorn-hinten,z1-z0); o.location=((x0+x1)/2,-(vorn+hinten)/2,(z0+z1)/2); bpy.ops.object.transform_apply(location=False,rotation=False)
    o.rotation_euler[1]=math.radians(dreh); o.data.materials.append(m)
    if ecken:
        # nur die Ecken in der Bildebene runden
        b=o.modifiers.new('e','BEVEL'); b.width=ecken; b.segments=4; b.limit_method='WEIGHT'; w=o.data.attributes.new('bevel_weight_edge','FLOAT','EDGE')
        for i,e in enumerate(o.data.edges):
            p,q=(o.data.vertices[v].co for v in e.vertices); w.data[i].value=1 if abs(p.y-q.y)>1e-4 else 0
    if fase: b=o.modifiers.new('b','BEVEL'); b.width=min(fase,.45*min(x1-x0,z1-z0,vorn-hinten)); b.segments=2; b.limit_method='ANGLE'
    return o
def rohr(a,b,dick,m,seg=32):
    a,b=Vector(a),Vector(b); bpy.ops.mesh.primitive_cylinder_add(radius=dick,depth=(b-a).length,vertices=seg); o=bpy.context.object; o.location=(a+b)/2; o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler(); o.data.materials.append(m)
    for p in o.data.polygons: p.use_smooth=len(p.vertices)==4
    # harte Kante am Deckel, sonst kippt die Normale ueber die ganze Laenge
    for e in o.data.edges: v=o.data.vertices; e.use_edge_sharp=abs(v[e.vertices[0]].co.z-v[e.vertices[1]].co.z)<1e-5
    return o
def schraube(x,z,vorn,m,dick=.035):
    rohr((x,-vorn+.02,z),(x,-vorn-.018,z),dick*1.35,m,24); rohr((x,-vorn,z),(x,-vorn-.04,z),dick,m,6)
def kabel(punkte,dick,m):
    cu=bpy.data.curves.new('k','CURVE'); cu.dimensions='3D'; cu.bevel_depth=dick; cu.bevel_resolution=4; s=cu.splines.new('BEZIER'); s.bezier_points.add(len(punkte)-1)
    for p,q in zip(s.bezier_points,punkte): p.co=(q[0],-q[1],q[2]); p.handle_left_type=p.handle_right_type='AUTO'
    cu.materials.append(m); o=bpy.data.objects.new('k',cu); bpy.context.collection.objects.link(o)
def gitter(x0,z0,x1,z1,m,vorn=.05,lam=.09):
    kasten(x0,z0,x1,z1,.004,F['tief'],0,-.02)
    z=z0+lam/2
    while z<z1-.02:
        o=kasten(x0+.02,z-.012,x1-.02,z+.012,vorn,m,.004,.0); o.rotation_euler[0]=math.radians(-32); z+=lam
    r=.05
    for a in((x0-r,z0-r,x1+r,z0),(x0-r,z1,x1+r,z1+r),(x0-r,z0,x0,z1),(x1,z0,x1+r,z1)): kasten(*a,vorn+.03,m,.012)
def streifen(x0,z0,x1,z1,vorn):
    """schwarz-gelbe Warnstreifen"""
    kasten(x0,z0,x1,z1,vorn,F['gelb'],.004); h=z1-z0; x=x0-h
    while x<x1:
        a,b=max(x,x0),min(x+h*.9,x1); 
        me=bpy.data.meshes.new('s'); v=[]
        def kl(xx,zz): return (min(max(xx,x0),x1),-vorn-.002,zz)
        # Parallelogramm, an den Enden beschnitten
        n=6; ob=[kl(x+h+h*.5*t,z1) for t in(0,1)]; un=[kl(x+h*.5*t,z0) for t in(0,1)]
        v=[un[0],un[1],ob[1],ob[0]]; me.from_pydata(v,[],[(0,1,2,3)]); me.materials.append(F['schwarz']); o=bpy.data.objects.new('s',me); bpy.context.collection.objects.link(o); x+=h*1.05
def flansch(x,z,y,dick,m,wie='x'):
    v=Vector((1,0,0)) if wie=='x' else Vector((0,0,1)); p=Vector((x,-y,z)); rohr(p-v*.035,p+v*.035,dick*1.35,m)
    for i in range(8):
        w=i*math.pi/4; q=(Vector((0,math.cos(w),math.sin(w))) if wie=='x' else Vector((math.cos(w),math.sin(w),0)))*dick*1.17; rohr(p+q-v*.055,p+q+v*.055,dick*.1+.006,F['stahl'],6)
def platten(z0,z1,teile,m,vorn=.03,fuge=.02):
    """Platten ueber die ganze Breite, am Rand laufen sie in die naechste Kachel"""
    x=-2
    for b in teile: kasten(x+fuge/2,z0+fuge/2,x+b-fuge/2,z1-fuge/2,vorn,m,.014); x+=b
def teil(d,name,ort,skala=1,dreh=(0,0,0)): return setz(d[name],ort,skala,dreh)
def schnitt(v):
    kasten(-2.1,-.1,2.1,4.1,0,F['tief'],0,-.1)
    # Traeger oben mit Schrauben, unten Platten
    kasten(-2.1,3.46,2.1,3.86,.16,F['dunkel'],.02); kasten(-2.1,3.4,2.1,3.47,.2,F['grau'],.012); kasten(-2.1,3.8,2.1,4.1,.2,F['grau'],.012)
    for i in range(8): schraube(-1.75+i*.5,3.63,.16,F['stahl'])
    platten(0,.82,(1.6,2.4) if v%2 else (2.4,1.6),F['grau']); platten(.82,1.62,(2.4,1.6) if v%2 else (1.6,2.4),F['grau'],.045)
    for x in(-1.84,1.84):
        for z in(.12,.7,.94,1.5): schraube(x,z,.04,F['stahl'],.022)
    # Pfosten an der Naht
    for x in(-2,2):
        kasten(x-.17,-.1,x+.17,3.45,.13,F['dunkel'],.02); kasten(x-.09,-.1,x+.09,3.45,.17,F['grau'],.02)
        for z in(.45,1.2,2,2.8,3.25): schraube(x,z,.17,F['stahl'],.026)
    if v==0:
        for z,d,m in((3.05,.2,'rost'),(2.58,.14,'weiss'),(2.22,.12,'gruen'),(1.92,.09,'blau')):
            rohr((-2.6,.08,z),(2.6,.08,z),d,F[m]); [flansch(x,z,-.08,d,F['dunkel']) for x in((-1.1,.75) if d>.13 else (-.4,))]
        p=laden('modular_industrial_pipes_01'); teil(p,'modular_industrial_pipes_01_pipe08',(1.35,-.2,1.82),1.7,(0,0,0)); 
        for x in(-1.5,.2): kasten(x-.05,1.75,x+.05,3.3,.09,F['dunkel'],.01,.0)
    elif v==1:
        gitter(-1.6,1.86,.5,3.2,F['grau']); 
        e=laden('power_box_01'); teil(e,'power_box_01_box',(1.15,-.05,2.2),2.2); teil(e,'power_box_01_door',(1.15,-.16,2.2),2.2)
        kabel([(1.15,.06,2.2),(1.1,.1,1.95),(.82,.08,1.86),(.5,.03,2.0)],.025,F['schwarz']); kabel([(1.3,.06,3.28),(1.32,.08,3.38),(1.3,.06,3.45)],.03,F['rot'])
        kasten(-.9,1.67,-.1,1.8,.06,F['gelb'],.008)
    elif v==2:
        platten(1.62,3.42,(.75,2.5,.75),F['grau'],.03); kasten(-1.05,1.82,1.05,3.22,.07,F['dunkel'],.03,0,.12); kasten(-.95,1.92,.95,3.12,.13,F['hell'],.03,0,.1)
        for x in(-.8,.8):
            for z in(2.05,2.98): schraube(x,z,.13,F['stahl'])
        kasten(-.32,2.4,.32,2.62,.135,F['tief'],.02,0,.06); rohr((-.24,-.19,2.51),(.24,-.19,2.51),.032,F['gelb']); [kasten(x-.03,2.47,x+.03,2.55,.2,F['gelb'],.01) for x in(-.24,.24)]
        streifen(-.8,2.86,.8,2.96,.135); kasten(.45,2.16,.75,2.28,.14,F['weiss'],.006); 
        for i in range(4): kasten(-.75+i*.09,2.16,-.71+i*.09,2.28,.137,F['schwarz'],0)
        for x in(-1.5,1.5): kasten(x-.17,2.1,x+.17,3,.06,F['dunkel'],.02,0,.05); [kasten(x-.1,z,x+.1,z+.05,.075,F['tief'],.006) for z in(2.25,2.4,2.55,2.7,2.85)]
    else:
        d=laden('modular_airduct_rectangular_01'); 
        for i in range(4): teil(d,'modular_airduct_rectangular_01_double_01',(-1.7+i*1.2*1.05,-.02,2.42),(1.3,1.05,1.3),(0,0,90))
        for x in(-1.4,-.2,1): kasten(x-.05,1.7,x+.05,3.4,.42,F['stahl'],.01,.36)
        for i in range(5): kabel([(-2.1,.05,1.72+.07*i),(-1,.05,1.70+.07*i+R(0,.02)),(0,.07,1.72+.07*i),(1,.05,1.70+.07*i),(2.1,.05,1.72+.07*i)],.026,F[('schwarz','rot','schwarz','blau','gelb')[i]])
def wand(v):
    kasten(-2.1,-.1,2.1,4.1,0,F['tief'],0,-.1)
    if v==0:
        platten(0,2,(2,2),F['grau']); platten(2,4,(1,2,1),F['grau'])
        for x0 in(-2,0): kasten(x0+.2,.3,x0+1.8,1.7,.06,F['hell'],.02,0,.12); [schraube(x0+a,b,.06,F['stahl'],.02) for a in(.32,1.68) for b in(.42,1.58)]
        gitter(-1.55,.7,-.45,1.3,F['grau'],.09,.08); kasten(.45,.62,1.55,1.38,.075,F['grau'],.02,0,.06); kasten(.5,1.06,.95,1.3,.085,F['weiss'],.004); [kasten(.55,1.24-.06*i,.55+R(.2,.36),1.26-.06*i,.088,F['schwarz'],0) for i in range(3)]; rohr((1.3,-.08,.9),(1.3,-.13,.9),.07,F['gelb'])
        kasten(-.8,2.25,.8,3.75,.06,F['hell'],.02,0,.12); kasten(-.62,2.45,.62,3.55,.075,F['grau'],.02,0,.08); streifen(-.62,2.5,.62,2.6,.08); [schraube(a,b,.075,F['stahl'],.02) for a in(-.5,.5) for b in(2.72,3.44)]
        for x in(-1.5,1.5): kasten(x-.3,2.3,x+.3,3.7,.05,F['dunkel'],.02,0,.05); [kasten(x-.2,2.5+.16*i,x+.2,2.58+.16*i,.06,F['tief'],.006) for i in range(7)]
    elif v==1:
        platten(0,2,(1.3,1.4,1.3),F['grau']); platten(2,4,(1.4,1.2,1.4),F['grau'])
        for i,(m,d) in enumerate((('schwarz',.035),('rot',.028),('schwarz',.035),('blau',.028),('gelb',.022),('schwarz',.035))): kabel([(-2.1,.06,1.5-.075*i),(-1.2,.06,1.49-.075*i+R(-.02,.02)),(-.3,.07,1.5-.075*i),(.7,.06,1.48-.075*i+R(-.02,.02)),(2.1,.06,1.5-.075*i)],d,F[m])
        for x in(-1.5,-.2,1.1): kasten(x-.05,1.02,x+.05,1.62,.12,F['stahl'],.01)
        e=laden('power_box_01'); teil(e,'power_box_01_box',(.62,-.05,.15),1.4); teil(e,'power_box_01_door',(.62,-.13,.15),1.4); kabel([(.62,.06,.85),(.6,.09,1),(.62,.06,1.15)],.02,F['schwarz'])
        kasten(-1.7,.2,-.5,.8,.06,F['hell'],.02,0,.08); streifen(-1.6,.27,-.6,.35,.065)
        for z,d,m in((3.4,.2,'weiss'),(2.95,.12,'rost'),(2.62,.09,'gruen')): rohr((-2.6,-.08,z),(2.6,-.08,z),d,F[m]); [flansch(x,z,.08,d,F['dunkel']) for x in((-1,1.1) if d>.1 else (0,))]
        [kasten(x-.05,2.4,x+.05,3.7,.13,F['stahl'],.01) for x in(-1.6,.4)]
    elif v==2:
        # Wohnen: gepolsterte Felder, Holzleiste, Lamellen
        platten(0,.9,(1,1,1,1),F['holz'],.05,.015); kasten(-2.1,.9,2.1,1.02,.11,F['hell'],.02)
        for i in range(4): kasten(-1.95+i,1.08,-1.05+i,1.95,.09,F['stoff'],.045,0,.05)
        for i in range(20): kasten(-1.98+i*.2,2.08,-1.82+i*.2,3.5,.06,F['hell'],.02)
        kasten(-2.1,2.0,2.1,2.08,.1,F['holz'],.015); kasten(-2.1,3.5,2.1,3.62,.11,F['holz'],.02); platten(3.62,4,(2,2),F['hell'],.03)
    elif v==3:
        # Reaktor: schwere Panzerplatten, Warnstreifen, Waermeschlitze
        for x0 in(-2,0): kasten(x0+.03,.05,x0+1.97,1.95,.1,F['grau'],.05,0,.28); kasten(x0+.3,.35,x0+1.7,1.65,.14,F['dunkel'],.03,0,.16); [schraube(x0+a,b,.1,F['stahl'],.045) for a in(.2,1,1.8) for b in(.2,1.8)]
        for i in range(5): kasten(-1.5,.55+i*.2,-.5,.66+i*.2,.145,F['tief'],.01); kasten(-1.5,.57+i*.2,-.5,.6+i*.2,.15,F['rost'],0)
        kasten(.55,.6,1.45,1.4,.17,F['hell'],.02,0,.06); me=bpy.data.meshes.new('d'); me.from_pydata([(.72,-.175,.72),(1.28,-.175,.72),(1,-.175,1.24)],[],[(0,1,2)]); me.materials.append(F['gelb']); bpy.context.collection.objects.link(bpy.data.objects.new('d',me)); kasten(.975,.9,1.025,1.1,.18,F['schwarz'],0); kasten(.975,.8,1.025,.85,.18,F['schwarz'],0)
        kasten(-1,2.05,1,3.95,.1,F['grau'],.05,0,.28); [kasten(s*1.03 if s>0 else -2.1,2.05,2.1 if s>0 else -1.03,3.95,.1,F['grau'],.05) for s in(-1,1)]; streifen(-.8,2.2,.8,2.36,.105)
        kasten(-.7,2.55,.7,3.7,.15,F['dunkel'],.04,0,.2); rohr((0,-.12,3.12),(0,-.19,3.12),.42,F['stahl'],48); rohr((0,-.18,3.12),(0,-.22,3.12),.3,F['rost'],48); [schraube(.36*math.cos(a*math.pi/4),3.12+.36*math.sin(a*math.pi/4),.19,F['stahl'],.03) for a in range(8)]
        [schraube(a,b,.1,F['stahl'],.045) for a in(-1.85,-1.18,1.18,1.85,-.88,.88) for b in(2.22,3,3.78)]
F={}
def tafel(name,bau):
    global F
    if nur and name not in nur: return
    F=frisch(); random.seed(name); bau()
    for o in bpy.data.objects: o.select_set(False)
    aufnehmen(Z+name,4,4,1024,1024,arten=('farbe','normale','orm'),ao=.35,stark=.8); print('TAFEL',name,flush=True)
for i in range(4): tafel(f'schnitt_{i}',lambda:schnitt(i))
for i in range(4): tafel(f'wand_{i}',lambda:wand(i))
