"""Gemeinsames der Bildtafeln fuer die Kulisse von "Neustart" (ARK-104): Modelle laden, Stoffe umbauen, Tafel aufnehmen.

Laeuft in Blender 4.5 (Cycles, CPU). Farbe traegt den Eckenschatten schon in sich, die Normale steht im Bildraum (rechts, oben, zur Kamera).
"""
import bpy,glob,math,random,os,numpy as np
from mathutils import Vector,Matrix,Euler
PH=os.environ['MODELLE']
def leer():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.device='CPU'; s.cycles.samples=24; s.cycles.use_denoising=False
    s.render.film_transparent=True; s.render.image_settings.file_format='PNG'; s.render.image_settings.color_mode='RGBA'
    s.cycles.max_bounces=1; s.cycles.transparent_max_bounces=48; s.render.threads_mode='AUTO'
    s.world=bpy.data.worlds.new('w')
def laden(name):
    vor=set(bpy.data.objects); vs=set(bpy.data.materials); bpy.ops.import_scene.gltf(filepath=f'{PH}/{name}/{name}.gltf')
    al=glob.glob(f'{PH}/{name}/ALPHA_*.png')
    for m in set(bpy.data.materials)-vs:
        # die JPG-Farbbilder tragen keine Durchsicht, sie liegt bei Poly Haven als eigenes Bild
        if al and not any(w in m.name for w in('bark','trunk','branches','pot') if not m.name.endswith('leaves')):
            t=m.node_tree; b=next(x for x in t.nodes if x.type=='BSDF_PRINCIPLED'); i=t.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(al[0]); i.image.colorspace_settings.name='Non-Color'
            t.links.new(i.outputs['Color'],b.inputs['Alpha'])
    d={}
    for o in set(bpy.data.objects)-vor:
        if o.type=='MESH':
            m=o.data; w=o.matrix_world.copy(); o.parent=None; o.matrix_world=Matrix.Identity(4); m.transform(w)
            mi=Vector((min(v.co.x for v in m.vertices)+max(v.co.x for v in m.vertices),min(v.co.y for v in m.vertices)+max(v.co.y for v in m.vertices),2*min(v.co.z for v in m.vertices)))/2
            m.transform(Matrix.Translation(-mi)); d[o.name.split('.')[0].replace('_LOD0','')]=m
        bpy.data.objects.remove(o)
    return d
def setz(m,ort,skala=1,dreh=(0,0,0)):
    o=bpy.data.objects.new('t',m); bpy.context.collection.objects.link(o)
    s=(skala,)*3 if not isinstance(skala,tuple) else skala
    o.matrix_world=Matrix.LocRotScale(Vector(ort),Euler([math.radians(a) for a in dreh]),Vector(s)); return o
def stoff(name,farbe,rau=0.6):
    m=bpy.data.materials.new(name); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*farbe,1); b.inputs['Roughness'].default_value=rau; return m
def umbauen(art,ao_weit=0.3,ao_stark=0.75):
    """jeder Stoff leuchtet seine Farbe (mal Eckenschatten), seine Normale oder Rauheit/Metall"""
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        t=m.node_tree; n=t.nodes; l=t.links
        b=next((x for x in n if x.type=='BSDF_PRINCIPLED'),None)
        if b is None: continue
        aus=next(x for x in n if x.type=='OUTPUT_MATERIAL')
        for x in [x for x in n if x.name.startswith('K_')]: n.remove(x)
        em=n.new('ShaderNodeEmission'); em.name='K_e'
        def quelle(i):
            s=b.inputs[i]
            if s.links: return s.links[0].from_socket
            r=n.new('ShaderNodeRGB'); r.name='K_r'; v=s.default_value
            r.outputs[0].default_value=tuple(v) if hasattr(v,'__len__') else (v,v,v,1); return r.outputs[0]
        if art=='farbe':
            ao=n.new('ShaderNodeAmbientOcclusion'); ao.name='K_a'; ao.samples=8; ao.inputs['Distance'].default_value=ao_weit
            mr=n.new('ShaderNodeMapRange'); mr.name='K_m'; mr.inputs['To Min'].default_value=1-ao_stark; l.new(ao.outputs['AO'],mr.inputs['Value'])
            mx=n.new('ShaderNodeVectorMath'); mx.name='K_x'; mx.operation='SCALE'; l.new(quelle('Base Color'),mx.inputs[0]); l.new(mr.outputs[0],mx.inputs['Scale']); l.new(mx.outputs[0],em.inputs['Color'])
        elif art=='normale':
            if b.inputs['Normal'].links: q=b.inputs['Normal'].links[0].from_socket
            else: g=n.new('ShaderNodeNewGeometry'); g.name='K_g'; q=g.outputs['Normal']
            sp=n.new('ShaderNodeSeparateXYZ'); sp.name='K_s'; l.new(q,sp.inputs[0]); co=n.new('ShaderNodeCombineXYZ'); co.name='K_c'
            # Blick laengs +Y: rechts=X, oben=Z, zur Kamera=-Y
            for a,i,f in (('X',0,.5),('Z',1,.5),('Y',2,-.5)):
                ma=n.new('ShaderNodeMath'); ma.name='K_q'; ma.operation='MULTIPLY_ADD'; ma.inputs[1].default_value=f; ma.inputs[2].default_value=.5; l.new(sp.outputs[a],ma.inputs[0]); l.new(ma.outputs[0],co.inputs[i])
            l.new(co.outputs[0],em.inputs['Color'])
        else:
            co=n.new('ShaderNodeCombineXYZ'); co.name='K_c'; co.inputs[0].default_value=1; l.new(quelle('Roughness'),co.inputs[1]); l.new(quelle('Metallic'),co.inputs[2]); l.new(co.outputs[0],em.inputs['Color'])
        al=b.inputs['Alpha']
        if al.links or al.default_value<1:
            tr=n.new('ShaderNodeBsdfTransparent'); tr.name='K_t'; mi=n.new('ShaderNodeMixShader'); mi.name='K_i'
            if al.links: l.new(al.links[0].from_socket,mi.inputs[0])
            else: mi.inputs[0].default_value=al.default_value
            l.new(tr.outputs[0],mi.inputs[1]); l.new(em.outputs[0],mi.inputs[2]); l.new(mi.outputs[0],aus.inputs['Surface'])
        else: l.new(em.outputs[0],aus.inputs['Surface'])
def aufnehmen(ziel,breit,hoch,px,py,mitte=(0,None),arten=('farbe','normale'),ao=0.3,stark=0.75):
    """Ausschnitt breit x hoch Meter; mitte = x und z der Mitte (z None = Unterkante bei 0)"""
    s=bpy.context.scene; c=bpy.data.cameras.new('c'); k=bpy.data.objects.new('c',c); bpy.context.collection.objects.link(k); s.camera=k
    c.type='ORTHO'; c.ortho_scale=max(breit,hoch*px/py) if px>=py else max(hoch,breit*py/px); c.clip_end=400
    z=hoch/2 if mitte[1] is None else mitte[1]
    k.location=(mitte[0],-100,z); k.rotation_euler=(math.pi/2,0,0); s.render.resolution_x=px; s.render.resolution_y=py; s.render.resolution_percentage=100
    for a in arten:
        umbauen(a,ao,stark); s.view_settings.view_transform='Standard' if a=='farbe' else 'Raw'; s.cycles.samples=32 if a=='farbe' else 12
        s.render.filepath=f'{ziel}_{a}.png'; bpy.ops.render.render(write_still=True)
