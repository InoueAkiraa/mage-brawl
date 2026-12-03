#!/usr/bin/env python3
"""Original Cidadela Arcana modular kit, generated with Blender 4.3+ in background.
Run: blender -b --factory-startup --python tools/art_pipeline/models.py
Every model is Z-up here; glTF converts to Godot Y-up, ground pivot at zero.
"""
from pathlib import Path
from math import sin, cos, pi, tau, sqrt
import random, math, json, sys
import bpy
from mathutils import Vector

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'client/assets/art/citadel/models'
SRC=ROOT/'tools/art_pipeline/source'
OUT.mkdir(parents=True,exist_ok=True); SRC.mkdir(parents=True,exist_ok=True)
PALETTE={
 'Sandstone':('a49a89',.0,.88), 'StoneLight':('c1b09b',.0,.83),
 'StoneDark':('796f68',.0,.92), 'Slate':('666d79',.0,.92),
 'Bronze':('b88a4c',.7,.46),'Patina':('577e73',.45,.64),
 'Wood':('78513b',.0,.72),'Cloth':('665162',.0,.93),
 'Crystal':('55c9c2',.12,.23),'Rune':('69c8bb',.08,.5),'Amber':('ffbd6c',.0,.45),
 'Moss':('626747',.0,.92),'Iron':('3e4650',.7,.68), 'Skin':('b98c74',.0,.84),
}

def lin(x): return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4

def make_materials():
    d={}
    for name,(hx,metal,rough) in PALETTE.items():
        m=bpy.data.materials.new(name);m.use_nodes=True
        c=tuple(lin(int(hx[i:i+2],16)/255) for i in (0,2,4))+(1,)
        m.diffuse_color=c; p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=c;p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough
        if name in ('Crystal','Rune','Amber'):
            p.inputs['Emission Color'].default_value=c;p.inputs['Emission Strength'].default_value=1.2 if name=='Crystal' else .65
        d[name]=m
    return d

class Mesh:
    def __init__(self,name):self.name=name;self.v=[];self.f=[];self.m=[]
    def add(self,vs,fs,mat):
        n=len(self.v);self.v.extend(vs);self.f.extend(tuple(n+i for i in f) for f in fs);self.m.extend([mat]*len(fs))
    def rows(self,rings,mat,caps=True):
        n=len(rings[0]);vs=[p for r in rings for p in r];fs=[]
        for j in range(len(rings)-1):
            for i in range(n):fs.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
        if caps:fs.extend([tuple(reversed(range(n))),tuple((len(rings)-1)*n+i for i in range(n))])
        self.add(vs,fs,mat)
    def profile(self,center,profile,mat,n=12,angle=0,ell=(1,1),ridge=0):
        x,y,z=center;rings=[]
        for j,(zz,r) in enumerate(profile):
            rings.append([(x+cos(angle+tau*i/n)*r*ell[0]*(1+ridge*sin(i*2.9+j*.6)),y+sin(angle+tau*i/n)*r*ell[1]*(1+ridge*sin(i*2.9+j*.6)),z+zz) for i in range(n)])
        self.rows(rings,mat)
    def block(self,c,s,mat,bevel=.025,angle=0):
        x,y,z=c; a,b,h=[q*.5 for q in s];e=min(bevel,a*.45,b*.45,h*.45)
        def ring(z0, inset):
            A=a-inset;B=b-inset;E=min(e,A*.4,B*.4)
            pts=[(-A+E,-B),(A-E,-B),(A,-B+E),(A,B-E),(A-E,B),(-A+E,B),(-A,B-E),(-A,-B+E)]
            return [(x+u*cos(angle)-v*sin(angle),y+u*sin(angle)+v*cos(angle),z+z0) for u,v in pts]
        self.rows([ring(-h,e*.6),ring(-h+e,0),ring(h-e,0),ring(h,e*.6)],mat)
    def wedge(self,a0,a1,r0,r1,z0,z1,mat,bevel=.035):
        # bevel top and bottom edges; slight mortar gap between adjacent stones
        e=min(bevel,(z1-z0)*.25,(r1-r0)*.18)
        def ring(z,ins):
            ai=ins/max(r0,.4);lo=a0+ai;hi=a1-ai
            return [(cos(lo)*(r0+ins),sin(lo)*(r0+ins),z),(cos(lo)*(r1-ins),sin(lo)*(r1-ins),z),(cos((lo+hi)/2)*(r1-ins),sin((lo+hi)/2)*(r1-ins),z),(cos(hi)*(r1-ins),sin(hi)*(r1-ins),z),(cos(hi)*(r0+ins),sin(hi)*(r0+ins),z)]
        self.rows([ring(z0,e*.7),ring(z0+e,0),ring(z1-e,0),ring(z1,e*.7)],mat)
    def tube(self,pts,r,mat,n=8,closed=False):
        rings=[]; points=[Vector(p) for p in pts]
        for i,p in enumerate(points):
            a=points[(i-1)%len(points)] if closed or i>0 else p
            b=points[(i+1)%len(points)] if closed or i<len(points)-1 else p
            t=(b-a).normalized();ref=Vector((0,0,1)) if abs(t.z)<.92 else Vector((0,1,0));u=t.cross(ref).normalized();v=t.cross(u).normalized()
            rr=r[i] if isinstance(r,(list,tuple)) else r
            rings.append([tuple(p+rr*(cos(tau*j/n)*u+sin(tau*j/n)*v)) for j in range(n)])
        if closed:rings.append(rings[0])
        self.rows(rings,mat,not closed)
    def circle(self,c,r,t,mat,normal=(0,0,1),n=32):
        p=Vector(c);k=Vector(normal).normalized();ref=Vector((0,0,1)) if abs(k.z)<.9 else Vector((0,1,0));u=k.cross(ref).normalized();v=k.cross(u).normalized()
        self.tube([p+r*(u*cos(tau*i/n)+v*sin(tau*i/n)) for i in range(n)],t,mat,6,True)
    def sphere(self,c,s,mat,n=12,rows=8):
        x,y,z=c;rx,ry,rz=s
        self.rows([[(x+rx*sin(pi*j/rows)*cos(tau*i/n),y+ry*sin(pi*j/rows)*sin(tau*i/n),z-rz*cos(pi*j/rows)) for i in range(n)] for j in range(1,rows)],mat)
        # low polygon spheres use small caps instead of degeneracies.
    def gem(self,c,w,h,mat='Crystal',rot=0,n=6):
        x,y,z=c
        self.rows([[(x+cos(rot+tau*i/n)*r,y+sin(rot+tau*i/n)*r,z+zz) for i in range(n)] for zz,r in [(0,w*.06),(h*.18,w*.78),(h*.56,w),(h*.74,w*.88),(h,w*.035)]],mat)
    def obj(self,materials):
        me=bpy.data.meshes.new(self.name);me.from_pydata(self.v,[],self.f);me.update()
        ob=bpy.data.objects.new(self.name,me);bpy.context.collection.objects.link(ob)
        names=list(dict.fromkeys(self.m));
        for name in names:me.materials.append(materials[name])
        for p,mat in zip(me.polygons,self.m):p.material_index=names.index(mat)
        # Preserve crisp facets but fix inconsistent winding via Blender normal recalculation.
        bpy.context.view_layer.objects.active=ob;ob.select_set(True);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');ob.select_set(False)
        # Project per face in metre coordinates, sharing texture scale across the modular kit.
        uv=me.uv_layers.new(name='UVMap')
        for p in me.polygons:
            n=p.normal; axis=max(range(3),key=lambda i:abs(n[i])); name=names[p.material_index];scale=1.7 if name in ('Wood','Cloth','Skin') else .72
            for li in p.loop_indices:
                v=me.vertices[me.loops[li].vertex_index].co
                co=(v.x,v.y) if axis==2 else ((v.y,v.z) if axis==0 else (v.x,v.z))
                uv.data[li].uv=(co[0]*scale,co[1]*scale)
        return ob

STONE=['Sandstone','Sandstone','StoneLight','StoneDark','Sandstone','Slate']

def radial(c,a,t,z):return (cos(a)*c-sin(a)*t,sin(a)*c+cos(a)*t,z)

def facade_arch(m,a,r,z,w,h,mat='Bronze',thick=.045):
    pts=[radial(r,a,-w,z),radial(r,a,-w,z+h-w)]
    pts += [radial(r,a,cos(pi-i*pi/18)*w,z+h-w+sin(pi-i*pi/18)*w) for i in range(1,19)]
    pts.append(radial(r,a,w,z));m.tube(pts,thick,mat,6)

def rosette(m,a,r,z,size,mat='Bronze'):
    # original celestial geometric emblem, raised metal relief.
    center=Vector(radial(r,a,0,z));normal=(cos(a),sin(a),0)
    m.circle(center,size,.025,mat,normal,24)
    pts=[radial(r+.012,a,cos(tau*i/8)*size*(1 if i%2==0 else .42),z+sin(tau*i/8)*size*(1 if i%2==0 else .42)) for i in range(8)]
    m.tube(pts,.028,mat,5,True)
    m.circle(center,size*.26,.025,'Rune',normal,12)

def lantern(m,a,r,z):
    c=radial(r,a,0,z);m.block(c,(.23,.23,.46),'Amber',.03,angle=a)
    for dz in [-.25,.25]:m.profile((c[0],c[1],z+dz),[(-.05,.17),(0,.20),(.07,.13)],'Bronze',8)
    for i in range(4):
        b=a+tau*i/4+pi/4;m.tube([(c[0]+cos(b)*.14,c[1]+sin(b)*.14,z-.23),(c[0]+cos(b)*.14,c[1]+sin(b)*.14,z+.23)],.018,'Iron',5)
    m.tube([radial(r-.4,a,0,z+.32),radial(r,a,0,z+.32),radial(r,a,0,z+.27)],.04,'Iron',6)

def tower():
    m=Mesh('tower');rng=random.Random(28)
    m.profile((0,0,0),[(0,2.42),(.14,2.55),(.30,2.50),(.42,2.35),(.70,2.34),(.82,2.19)],'Slate',16)
    m.profile((0,0,0),[(.78,2.10),(4.88,2.08),(5.18,2.18)],'StoneDark',24)
    for j in range(8):
        z=.84+j*.48;n=16
        for i in range(n):
            a=tau*(i+(j%2)*.5)/n
            m.wedge(a+.012,a+tau/n-.012,2.02,2.20+rng.uniform(-.025,.04),z,z+.448,rng.choice(STONE),.035)
    for i in range(8):
        a=tau*i/8; x,y,_=radial(2.10,a,0,0)
        m.profile((x,y,0),[(.44,.27),(.6,.38),(.82,.31),(1.0,.28),(4.25,.24),(4.45,.36),(4.64,.39),(4.82,.32)],'StoneLight',8,a)
        m.profile((x,y,0),[(1,.29),(1.12,.29),(1.12,.25)],'Bronze',8,a)
    # Recessed sealed arch relief on four fronts; no false traversal.
    for i in range(4):
        a=tau*i/4+pi/8
        # thin raised inset panels conform to the cylindrical facade
        for j in range(3):
            m.wedge(a-.34,a+.34,2.18,2.235,1.05+j*.69,1.69+j*.69,'Slate',.03)
        facade_arch(m,a,2.32,1.0,.72,2.7,'StoneLight',.10)
        facade_arch(m,a,2.36,1.12,.57,2.42,'Bronze',.045)
        rosette(m,a,2.36,2.17,.49)
        for t in [-.89,.89]:
            lantern(m,a + t/2.4,2.42,2.65)
    m.profile((0,0,0),[(4.56,2.17),(4.70,2.33),(4.86,2.43),(5.01,2.43),(5.11,2.38),(5.24,2.35)],'StoneLight',16)
    m.profile((0,0,0),[(5.06,2.35),(5.15,2.43),(5.21,2.43)],'Bronze',16)
    m.profile((0,0,0),[(5.22,1.98),(5.40,2.15),(5.54,2.07)],'Slate',16)
    for i in range(8):
        a=tau*i/8; m.wedge(a-.15,a+.15,1.91,2.4,5.23,5.82,'Sandstone',.035)
        m.wedge(a-.17,a+.17,1.87,2.41,5.78,5.92,'StoneLight',.035)
    # Celestial apparatus, embedded in the ancient stone crown.
    m.profile((0,0,0),[(5.35,.74),(5.58,.91),(5.75,.64),(5.88,.47)],'Bronze',12)
    m.circle((0,0,6.26),.78,.055,'Bronze',(0,1,.46),36)
    m.circle((0,0,6.26),.73,.047,'Patina',(1,0,-.38),32)
    m.gem((0,0,5.91),.23,.79,'Crystal',n=6)
    for i in range(4):
        a=tau*i/4; m.gem(radial(.82,a,0,5.55),.12,.28,'Rune',n=4)
    return m

def column():
    m=Mesh('column');rng=random.Random(32)
    m.profile((0,0,0),[(0,.82),(.11,.88),(.24,.88),(.31,.75),(.42,.73),(.48,.64)],'Slate',12)
    m.profile((0,0,0),[(.47,.65),(.54,.69),(.61,.69),(.67,.55),(3.15,.46),(3.25,.52)],'StoneDark',12)
    for j in range(5):
        z=.67+j*.49; r=.63-j*.030
        for i in range(7):
            a=tau*(i+(j%2)*.5)/7
            m.wedge(a+.018,a+tau/7-.018,r-.10,r,z,z+.45,rng.choice(STONE),.03)
    # Engraved spiral-like bands and tiny raised celestial studs, not overpowering.
    for i in range(2):
        m.tube([(cos(tau*j/28+i*pi)*(.64-.16*j/28),sin(tau*j/28+i*pi)*(.64-.16*j/28),.72+j*.086) for j in range(29)],.024,'Bronze',6)
    for z,r in [(0.58,.70),(2.16,.58),(3.16,.55)]:m.profile((0,0,0),[(z,r-.02),(z+.05,r),(z+.10,r-.02)],'Bronze',12)
    m.profile((0,0,0),[(3.18,.55),(3.28,.64),(3.35,.61),(3.47,.79),(3.63,.83),(3.77,.76),(3.94,.86),(4.0,.79)],'StoneLight',12)
    for i in range(2):
        a=pi*i+pi/4;rosette(m,a,.76,3.58,.19,'Patina')
    return m

def wall():
    m=Mesh('wall');rng=random.Random(41)
    m.block((0,0,.14),(6.93,.97,.28),'Slate',.055)
    for row in range(5):
        z=.29+row*.38; count=7 if row%2==0 else 8; w=6.86/count
        for i in range(count):
            x=-3.43+(i+.5)*w; height=.35
            if row==4 and i in (1,5):height=.25
            m.block((x,rng.uniform(-.012,.012),z+height*.5),(w-.027,.83+rng.uniform(-.02,.06),height),rng.choice(STONE),.05)
    m.block((0,0,2.18),(6.94,.94,.17),'StoneDark',.035)
    for i in range(7):
        x=-2.94+i*.98;m.block((x,0,2.42),(.94,.99,.32),'StoneLight',.055)
    for side in (-1,1):
        for x in [-2.64,0,2.64]:
            m.block((x,side*.453,1.27),(.69,.035,.53),'Slate',.02)
            m.circle((x,side*.475,1.27),.21,.025,'Bronze',(0,side,0),20)
            # central diamond glyph
            m.tube([(x,side*.50,1.49),(x+.16,side*.50,1.27),(x,side*.50,1.05),(x-.16,side*.50,1.27)],.022,'Rune',5,True)
        m.tube([(-3.33,side*.47,.57),(3.33,side*.47,.57)],.025,'Bronze',5)
    return m

def statue():
    m=Mesh('statue');
    m.profile((0,0,0),[(0,.78),(.16,.88),(.27,.88),(.40,.74),(.49,.74),(.58,.63)],'Slate',8,pi/8)
    m.profile((0,0,0),[(.57,.62),(.68,.69),(.77,.58),(.84,.58)],'StoneLight',12)
    # wizard faces Blender -Y; sculpted robe and folds, broad shoulders and tall draped hood/hat.
    m.profile((0,0,0),[(.81,.64),(.94,.57),(1.21,.51),(1.57,.39),(1.89,.34),(2.16,.46),(2.28,.26)],'Sandstone',18,ell=(1,.74),ridge=.055)
    for j in range(6):
        a=tau*j/6; m.tube([radial(.60,a,0,.90),radial(.49,a,.03,1.18),radial(.40,a,-.045,1.57),radial(.34,a,0,1.87)],.035,'StoneLight',6)
    m.profile((0,0,0),[(1.7,.37),(1.77,.39),(1.83,.36)],'StoneDark',14,ell=(1,.78))
    m.block((0,-.30,1.78),(.19,.08,.13),'Bronze',.025)
    # Cape falls from shoulders, side folds.
    m.profile((0,.12,0),[(.9,.60),(1.3,.52),(1.75,.46),(2.16,.49),(2.26,.33)],'StoneDark',12,ell=(1,.56),ridge=.09)
    m.sphere((0,-.035,2.43),(.225,.22,.28),'StoneLight',12,9)
    m.sphere((0,-.245,2.43),(.069,.085,.10),'Sandstone',8,7)
    for s in (-1,1):
        m.block((s*.093,-.226,2.47),(.085,.055,.041),'StoneDark',.01)
        m.tube([(s*.19,-.16,2.37),(s*.09,-.25,2.31),(s*.02,-.25,2.27)],.038,'StoneLight',6)
    m.profile((0,-.15,0),[(1.98,.045),(2.11,.13),(2.25,.22),(2.38,.21)],'StoneLight',12,ell=(1,.66),ridge=.10)
    m.profile((0,0,0),[(2.63,.40),(2.69,.48),(2.76,.42),(2.79,.28)],'StoneDark',16)
    # asymmetric worn point of the hat
    m.tube([(0,.025,2.77),(.02,.04,2.94),(.08,.06,3.16),(.23,.08,3.30)], [.29,.23,.12,.018],'Sandstone',12)
    m.profile((0,.025,0),[(2.76,.30),(2.83,.29),(2.86,.26)],'Bronze',14)
    # sleeves and arms: one grasps an astrolabe staff, one holds a raised sigil.
    m.tube([(.32,0,2.16),(.50,-.03,1.91),(.55,-.28,1.83)],[.17,.155,.11],'Sandstone',10)
    m.sphere((.58,-.29,1.84),(.12,.12,.12),'StoneLight',10,7)
    m.tube([(.58,-.29,.80),(.57,-.30,1.84),(.55,-.28,2.96)],.045,'StoneDark',8)
    m.circle((.55,-.28,3.06),.20,.023,'Bronze',(0,1,0),22)
    m.gem((.55,-.28,2.94),.072,.29,'Rune',n=5)
    m.tube([(-.33,0,2.15),(-.51,-.12,1.91),(-.48,-.34,2.17)],[.17,.15,.115],'Sandstone',10)
    m.sphere((-.48,-.36,2.23),(.12,.11,.11),'StoneLight',10,7)
    m.gem((-.48,-.36,2.38),.09,.27,'Rune',n=5)
    # engraved plinth emblem
    rosette(m,-pi/2,.72,.38,.20)
    return m

def crystal():
    m=Mesh('crystal');rng=random.Random(3)
    m.profile((0,0,0),[(0,.72),(.13,.78),(.25,.70),(.34,.58),(.47,.61)],'Slate',10)
    m.profile((0,0,0),[(.24,.72),(.30,.73),(.34,.63)],'Bronze',10)
    for i in range(5):
        a=tau*i/5+.3;m.wedge(a-.21,a+.21,.32,.68,.32,.58,'Sandstone',.04)
        m.gem(radial(.4,a,0,.43),rng.uniform(.105,.17),rng.uniform(.60,1.08),'Crystal',a,n=5)
    m.gem((0,0,.46),.34,1.72,'Crystal',n=6)
    return m

def staff():
    m=Mesh('staff')
    # Camera staff coordinates: origin at hand. The carved shaft is intentionally compact.
    m.tube([(0,0,-.34),(.006,.006,-.12),(-.005,0,.18),(.007,-.004,.40),(.0,0,.52)],[.027,.027,.023,.022,.036],'Wood',10)
    m.profile((0,0,0),[(-.35,.034),(-.32,.036),(-.29,.026)],'Bronze',10)
    m.profile((0,0,0),[(-.14,.034),(-.12,.038),(.13,.036),(.16,.032)],'Cloth',12)
    for i in range(10):
        z=-.10+i*.024;m.circle((0,0,z),.037,.004,'Iron',(0,0,1),14)
    for z in [.17,.36,.50]:m.profile((0,0,0),[(z,.029),(z+.013,.040),(z+.027,.040),(z+.045,.028)],'Bronze',12)
    # Carved crescent cradle around a separately animated in-game elemental crystal.
    for s in (-1,1):
        pts=[(0,0,.51),(s*.055,0,.55),(s*.093,0,.61),(s*.101,0,.70),(s*.069,0,.76),(s*.029,0,.79)]
        m.tube(pts,[.030,.032,.029,.021,.014,.004],'Wood',10)
        m.tube([(x,y-.017,z) for x,y,z in pts], [.012,.013,.011,.009,.006,.003], 'Bronze',6)
    m.circle((0,0,.57),.048,.008,'Patina',(0,0,1),20)
    # Finger segments and wrist cuff integrated into the viewmodel.
    m.sphere((-.043,.005,.015),(.044,.036,.052),'Skin',10,7)
    for i in range(4):
        z=-.052+i*.026;m.tube([(-.044,.018,z),(-.023,.034,z),(.016,.026,z),(.022,.002,z)],[.011,.012,.011,.009],'Skin',8)
    m.tube([(-.05,.0,-.015),(-.10,.035,-.075),(-.17,.10,-.15)],[.042,.06,.077],'Cloth',10)
    return m

def cliff():
    m=Mesh('island_cliff');rng=random.Random(95); n=64; irregular=[rng.uniform(-1,1) for _ in range(n)]
    rings=[]
    for k,(z,r) in enumerate([(-.55,33.9),(-1.2,33.4),(-3.6,31.5),(-7.8,25),(-12.0,16),(-17.8,5),(-20.0,1.1)]):
        rings.append([(cos(tau*i/n)*(r+irregular[i]* (0.05 if k==0 else 1.3)),sin(tau*i/n)*(r+irregular[i]*(.05 if k==0 else 1.3)),z+(0 if k==0 else rng.uniform(-.6,.6))) for i in range(n)])
    # The core is faceted, each stratum alternates mineral colours.
    for k in range(len(rings)-1):
        for i in range(n):
            vs=[rings[k][i],rings[k][(i+1)%n],rings[k+1][(i+1)%n],rings[k+1][i]]
            m.add(vs,[(0,1,2,3)],rng.choice(['Slate','StoneDark','Slate','Sandstone']))
    for i in range(n):
        a=tau*i/n;m.wedge(a+.007,a+tau/n-.007,32.8,33.98,-.80,-.06,rng.choice(STONE),.08)
    for i in range(22):
        a=tau*i/22+rng.uniform(-.08,.08);r=rng.uniform(24,30); x,y,_=radial(r,a,0,0); depth=rng.uniform(4.2,10)
        m.profile((x,y,0),[(-depth-5,.25),(-depth-1,rng.uniform(.8,1.6)),(-5,rng.uniform(1.2,3.1)),(-2,.8)],rng.choice(['Slate','StoneDark']),6,a,ridge=.14)
    return m

def sky_rock(ruin=False):
    m=Mesh('sky_ruin' if ruin else 'sky_rock');rng=random.Random(68 if ruin else 99)
    m.profile((0,0,0),[(-2.35,.07),(-1.76,.32),(-.94,.77),(-.25,1.0),(.02,.91)],'Slate',11,ridge=.19)
    m.profile((0,0,0),[(-.09,1.04),(.02,1.03),(.11,.85)],'StoneDark',11,ridge=.12)
    for i in range(5):
        a=tau*i/5; x,y,_=radial(.61,a,0,0);m.profile((x,y,0),[(-1.45,.04),(-.66,.29),(-.13,.31)],'StoneDark',5,ridge=.18)
    if ruin:
        for s in (-1,1):
            m.profile((s*.52,0,0),[(.1,.16),(.18,.17),(.73,.115),(.8,.16)],'Sandstone',8)
        m.tube([(cos(pi-i*pi/14)*.52,0,.80+sin(pi-i*pi/14)*.51) for i in range(15)],.105,'StoneLight',7)
        m.block((-.60,.37,.34),(.19,.22,.45),'Slate',.025);m.block((.5,.46,.25),(.21,.25,.27),'Sandstone',.02)
    return m

def moss_cluster():
    m=Mesh('moss_cluster');rng=random.Random(541)
    for i in range(9):
        a=rng.uniform(0,tau);d=rng.uniform(.015,.18);x=cos(a)*d;y=sin(a)*d;h=rng.uniform(.09,.22);r=rng.uniform(.012,.026)
        vx,vy=cos(a)*r,sin(a)*r
        sx,sy=-sin(a)*h*.4,cos(a)*h*.4
        m.add([(x-vx,y-vy,0),(x+vx,y+vy,0),(x+vx*.75+sx*.35,y+vy*.75+sy*.35,h*.52),(x+sx,y+sy,h),(x-vx*.75+sx*.35,y-vy*.75+sy*.35,h*.52)],[(0,1,2,4),(4,2,3),(4,2,1,0),(3,2,4)],'Moss')
    return m


def main():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    materials=make_materials(); builders=[tower,column,wall,statue,crystal,staff,cliff,sky_rock,lambda:sky_rock(True),moss_cluster]
    info=[]
    for build in builders:
        model=build(); ob=model.obj(materials)
        bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
        bpy.ops.export_scene.gltf(filepath=str(OUT/(model.name+'.glb')),export_format='GLB',use_selection=True,export_yup=True,export_apply=True,export_animations=False)
        ob.data.calc_loop_triangles(); info.append({'name':model.name,'vertices':len(ob.data.vertices),'triangles':len(ob.data.loop_triangles),'materials':len(ob.data.materials),'bounds':list(ob.dimensions)})
        ob.location.x=len(info)*12 if model.name!='island_cliff' else -50
    bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'citadel_library.blend'),compress=True)
    (SRC/'model_stats.json').write_text(json.dumps(info,indent=2)+'\n')
    print(json.dumps(info,indent=2))

if __name__=='__main__':main()
