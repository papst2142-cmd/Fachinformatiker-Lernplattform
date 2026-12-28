"""Einzelbilder der Pflanzen und Felsen aus Poly-Haven-Modellen (CC0), Farbe mit Durchsicht und Normale.

Aufruf ueber kulisse.sh; NUR=name,name rechnet nur diese Bilder.
"""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from gemein import *
Z=os.environ['ZIEL']+'/'; os.makedirs(Z,exist_ok=True); nur=os.environ.get('NUR','').split(',') if os.environ.get('NUR') else None
random.seed(7); R=random.uniform
def zelle(name,breit,hoch,px,py,bau,**k):
    if nur and name not in nur: return
    leer(); random.seed(name); bau(); aufnehmen(Z+name,breit,hoch,px,py,**k); print('ZELLE',name,flush=True)
def farn(v):
    d=laden('fern_02'); n=list(d)
    def b():pass
    setz(d['fern_02_'+'bc'[v]],(0,0,0),1.05,(-18,0,40+90*v)); setz(d['fern_02_'+'cb'[v]],(0.02,.12,0),(.95,.95,1.35),(-8,0,200+50*v)); setz(d['fern_02_a'],(-.05,.2,.02),(1,1,2),(0,0,100+60*v))
def staude_pachira():
    d=laden('pachira_aquatica_01'); setz(d['pachira_aquatica_01_leaves_c'],(0,0,.1),1,(0,0,20)); setz(d['pachira_aquatica_01_leaves_b'],(.18,-.2,0),.9,(0,0,70)); setz(d['pachira_aquatica_01_leaves_b'],(-.25,-.1,0),.85,(0,0,190)); setz(d['pachira_aquatica_01_bark_a'],(0,.1,-.3),.8)
def staude_calathea():
    d=laden('calathea_orbifolia_01'); 
    for x,y,z,s,w in((0,.1,.12,2,10),(-.22,0,0,1.6,80),(.25,0,0,1.6,200),(.02,-.2,0,1.3,300)): setz(d['calathea_orbifolia_01_'+random.choice('ab')],(x,y,z),s,(-12,0,w))
def staude_topf():
    d=laden('potted_plant_02'); m=d['potted_plant_02_leaves']; setz(m,(0,0,0),1.35,(0,0,0)); setz(m,(.05,.3,.1),1.35,(0,0,140))
def staude_frucht():
    d=laden('anthurium_botany_01'); 
    for x,y,z,s,w in((0,.2,.2,1.1,10),(-.1,0,.05,1.1,120),(.15,-.1,0,1.1,240)): setz(d['anthurium_botany_01_'+random.choice('ab')],(x,y,z),s,(-15,0,w))
    ro=stoff('rot',(.62,.035,.02)); bpy.ops.mesh.primitive_uv_sphere_add(segments=32,ring_count=16); k=bpy.context.object; k.data.materials.append(ro); k.data.shade_smooth(); m=k.data; bpy.data.objects.remove(k)
    for i in range(9): x=R(-.33,.33); setz(m,(x,-.75+R(0,.1),R(.18,.75)-abs(x)*.5),.045+R(0,.02))
def gras(v):
    d=laden('grass_medium_01'); t=[m for k,m in d.items() if '_tall_' in k or '_mid_' in k]
    for i in range(16): setz(random.choice(t),(R(-.42,.42),R(-.1,.2),0),(1.5,1.5,R(1.1,1.75)),(R(-8,8),R(-10,10),R(0,360)))
def blume(gelb):
    if gelb:
        d=laden('dandelion_01'); setz(d['dandelion_01_a'],(0,0,0),(2,2,4.6),(0,0,30)); setz(d['dandelion_01_b'],(.03,.1,0),(2,2,5),(0,0,150))
    else:
        d=laden('periwinkle_plant')
        for i,(x,s,w) in enumerate(((0,2.1,20),(-.06,1.9,140),(.07,1.6,260))): setz(d[f'periwinkle_plant_0{i+1}'],(x,.1*i,0),s,(0,0,w))
def fels(v):
    a=laden('rock_moss_set_01'); b=laden('rock_moss_set_02')
    if v: setz(a['rock_moss_set_01_rock04'],(0,0,-.1),.85,(0,0,30)); setz(b['rock_moss_set_02_rock08'],(-.75,-1,-.1),.7)
    else: setz(a['rock_moss_set_01_rock01'],(.1,0,-.1),.68,(0,0,80)); setz(b['rock_moss_set_02_rock11'],(-.6,-1,-.1),.5,(0,0,50)); setz(b['rock_moss_set_02_rock13'],(.75,-1.1,-.1),.45)
def baum():
    d=laden('pachira_aquatica_01'); P='pachira_aquatica_01_'
    setz(d[P+'bark_d'],(0,0,0),(1.2,1.2,1.15)); setz(d[P+'leaves_d'],(0,0,.62),(1,1,.95)); setz(d[P+'leaves_c'],(-.3,.1,1.2),1,(0,0,60)); setz(d[P+'leaves_c'],(.32,-.1,1.12),.95,(0,0,160)); setz(d[P+'leaves_c'],(0,-.2,1.5),1,(0,0,250)); setz(d[P+'leaves_a'],(0,-.3,.95),1); setz(d[P+'leaves_c'],(-.55,0,1.35),.9,(0,-25,10)); setz(d[P+'leaves_c'],(.6,0,1.3),.9,(0,25,90)); setz(d[P+'leaves_c'],(-.3,-.1,1.75),.85,(0,-10,200)); setz(d[P+'leaves_c'],(.35,-.1,1.7),.85,(0,10,320))
def ranke(v):
    d=laden('nettle_plant' if v<3 else 'periwinkle_plant'); 
    st=stoff('stiel',(.05,.09,.02)); cu=bpy.data.curves.new('s','CURVE'); cu.dimensions='3D'; cu.bevel_depth=.006; sp=cu.splines.new('NURBS'); sp.points.add(24); f=lambda z:(.035*math.sin(z*2.6+v*2)+.012*math.sin(z*9+v))
    for i,p in enumerate(sp.points): z=4-i*4/24*.985; p.co=(f(z),0,z,1)
    cu.materials.append(st); o=bpy.data.objects.new('s',cu); bpy.context.collection.objects.link(o)
    # Spitzen haengen: Triebe kopfueber, unten kleiner
    z=4.1
    while z>.6:
        g=(.6+.5*min(1,z/1.5)); k=random.choice(list(d)) if v<3 else random.choice(['periwinkle_plant_03','periwinkle_plant_04','periwinkle_plant_05'])
        if 'small' in k: k='nettle_plant_medium_a'
        s=2.9*g if v<3 else 2*g
        setz(d[k],(f(z),R(-.05,.05),z),s,(180+R(-16,16),R(-28,28),R(0,360))); z-=R(.13,.25)*g*(1 if v<3 else 1.2)
def moos(v):
    d=laden('nettle_plant'); g=laden('grass_medium_01'); m=laden('moss_01'); mm=list(m.values())
    for i in range(1500):
        x=R(-1,1); t=.12+.10*math.sin(x*5+v)+.05*math.sin(x*13+v*3); setz(random.choice(mm),(x,R(-.05,.05),1-R(0,max(.05,t))),R(1.6,3),(R(90,190),R(-40,40),R(0,360)))
    for i in range(34):
        x=R(-.97,.97); setz(d[random.choice([k for k in d if 'small' not in k])],(x,R(-.03,.05),1-R(0,.06)),R(1.8,3.4),(180+R(-15,15),R(-14,14),R(0,360)))
    for i in range(18): setz(random.choice([a for k,a in g.items() if '_tall_' in k]),(R(-.95,.95),0,1),(1,1,R(.8,1.9)),(180,R(-14,14),R(0,360)))
zelle('farn_a',1.25,1.25,1024,1024,lambda:farn(0)); zelle('farn_b',1.25,1.25,1024,1024,lambda:farn(1))
zelle('st_a',1.3,1.3,1024,1024,staude_pachira); zelle('st_b',1.3,1.3,1024,1024,staude_calathea); zelle('st_c',1.3,1.3,1024,1024,staude_frucht); zelle('st_d',1.3,1.3,1024,1024,staude_topf)
zelle('gras_a',1.2,.6,1024,512,lambda:gras(0)); zelle('gras_b',1.2,.6,1024,512,lambda:gras(1))
zelle('bl_rosa',.75,1,768,1024,lambda:blume(0)); zelle('bl_gelb',.5,1,512,1024,lambda:blume(1))
zelle('fels_a',3.2,1.6,1024,512,lambda:fels(0)); zelle('fels_b',3.2,1.6,1024,512,lambda:fels(1))
zelle('baum',2.4,2.8,1024,1195,baum)
for v in range(4): zelle(f'ranke_{v}',1,4,384,1536,lambda:ranke(v))
zelle('moos_a',2,1,1024,512,lambda:moos(0)); zelle('moos_b',2,1,1024,512,lambda:moos(1))
