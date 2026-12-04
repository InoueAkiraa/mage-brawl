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
 'DarkTeal':('305a58',.32,.65),'TeamCloth':('777777',.0,.88),'TeamTrim':('a09885',.0,.83),
 'Leather':('573e30',.0,.84),'Hair':('d7c6ae',.0,.89),'Eye':('211d23',.0,.45),'Sclera':('e3d4bb',.0,.75),
 'Ice':('8eb9cd',.15,.2),'IceLight':('d6e8f2',.1,.27),'Basalt':('3a383c',.0,.92),'LavaRune':('ff823e',.0,.35),
 'Bark':('614732',.0,.95),'Leaf':('3c6243',.0,.94),'LeafDark':('264834',.0,.96),
}

def lin(x): return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4

def make_materials():
    d={}
    for name,(hx,metal,rough) in PALETTE.items():
        m=bpy.data.materials.new(name);m.use_nodes=True
        c=tuple(lin(int(hx[i:i+2],16)/255) for i in (0,2,4))+(1,)
        m.diffuse_color=c; p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=c;p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough
        if name in ('Crystal','Rune','Amber','LavaRune'):
            p.inputs['Emission Color'].default_value=c;p.inputs['Emission Strength'].default_value=1.2 if name=='Crystal' else .65
        d[name]=m
    return d

class Mesh:
    def __init__(self,name):self.name=name;self.v=[];self.f=[];self.m=[];self.sm=[]
    def add(self,vs,fs,mat,smooth=False):
        n=len(self.v);self.v.extend(vs);self.f.extend(tuple(n+i for i in f) for f in fs);self.m.extend([mat]*len(fs));self.sm.extend([smooth]*len(fs))
    def rows(self,rings,mat,caps=True,smooth=False):
        n=len(rings[0]);vs=[p for r in rings for p in r];fs=[]
        for j in range(len(rings)-1):
            for i in range(n):fs.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
        if caps:fs.extend([tuple(reversed(range(n))),tuple((len(rings)-1)*n+i for i in range(n))])
        self.add(vs,fs,mat,smooth)
    def profile(self,center,profile,mat,n=12,angle=0,ell=(1,1),ridge=0,smooth=False):
        x,y,z=center;rings=[]
        for j,(zz,r) in enumerate(profile):
            rings.append([(x+cos(angle+tau*i/n)*r*ell[0]*(1+ridge*sin(i*2.9+j*.6)),y+sin(angle+tau*i/n)*r*ell[1]*(1+ridge*sin(i*2.9+j*.6)),z+zz) for i in range(n)])
        self.rows(rings,mat,smooth=smooth)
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
    def tube(self,pts,r,mat,n=8,closed=False,smooth=True):
        rings=[]; points=[Vector(p) for p in pts]
        for i,p in enumerate(points):
            a=points[(i-1)%len(points)] if closed or i>0 else p
            b=points[(i+1)%len(points)] if closed or i<len(points)-1 else p
            t=(b-a).normalized();ref=Vector((0,0,1)) if abs(t.z)<.92 else Vector((0,1,0));u=t.cross(ref).normalized();v=t.cross(u).normalized()
            rr=r[i] if isinstance(r,(list,tuple)) else r
            rings.append([tuple(p+rr*(cos(tau*j/n)*u+sin(tau*j/n)*v)) for j in range(n)])
        if closed:rings.append(rings[0])
        self.rows(rings,mat,not closed,smooth)
    def circle(self,c,r,t,mat,normal=(0,0,1),n=32):
        p=Vector(c);k=Vector(normal).normalized();ref=Vector((0,0,1)) if abs(k.z)<.9 else Vector((0,1,0));u=k.cross(ref).normalized();v=k.cross(u).normalized()
        self.tube([p+r*(u*cos(tau*i/n)+v*sin(tau*i/n)) for i in range(n)],t,mat,6,True)
    def sphere(self,c,s,mat,n=12,rows=8):
        x,y,z=c;rx,ry,rz=s
        self.rows([[(x+rx*sin(pi*j/rows)*cos(tau*i/n),y+ry*sin(pi*j/rows)*sin(tau*i/n),z-rz*cos(pi*j/rows)) for i in range(n)] for j in range(1,rows)],mat,smooth=True)
        # low polygon spheres use small caps instead of degeneracies.
    def gem(self,c,w,h,mat='Crystal',rot=0,n=6):
        x,y,z=c
        self.rows([[(x+cos(rot+tau*i/n)*r,y+sin(rot+tau*i/n)*r,z+zz) for i in range(n)] for zz,r in [(0,w*.06),(h*.18,w*.78),(h*.56,w),(h*.74,w*.88),(h,w*.035)]],mat)
    def obj(self,materials):
        me=bpy.data.meshes.new(self.name);me.from_pydata(self.v,[],self.f);me.update()
        ob=bpy.data.objects.new(self.name,me);bpy.context.collection.objects.link(ob)
        names=list(dict.fromkeys(self.m));
        for name in names:me.materials.append(materials[name])
        for p,mat,sm in zip(me.polygons,self.m,self.sm):
            p.material_index=names.index(mat);p.use_smooth=sm
        # Preserve crisp facets but fix inconsistent winding via Blender normal recalculation.
        bpy.context.view_layer.objects.active=ob;ob.select_set(True);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');ob.select_set(False)
        # Project per face in metre coordinates, sharing texture scale across the modular kit.
        uv=me.uv_layers.new(name='UVMap')
        for p in me.polygons:
            n=p.normal; axis=max(range(3),key=lambda i:abs(n[i])); name=names[p.material_index];scale=1.7 if name in ('Wood','Cloth','Skin','TeamCloth','TeamTrim','Leather','Hair') else .72
            for li in p.loop_indices:
                v=me.vertices[me.loops[li].vertex_index].co
                co=(v.x,v.y) if axis==2 else ((v.y,v.z) if axis==0 else (v.x,v.z))
                uv.data[li].uv=(co[0]*scale,co[1]*scale)
        return ob

STONE=['Sandstone','Sandstone','StoneLight','StoneDark','Sandstone','Sandstone']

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







def cliff():
    m=Mesh('island_cliff');rng=random.Random(95); n=64; irregular=[rng.uniform(-1,1) for _ in range(n)]
    rings=[]
    for k,(z,r) in enumerate([(-.55,33.9),(-1.2,33.4),(-3.6,31.5),(-7.8,25),(-12.0,16),(-17.8,5),(-20.0,1.1)]):
        rings.append([(cos(tau*i/n)*(r+irregular[i]* (0.05 if k==0 else 1.3)),sin(tau*i/n)*(r+irregular[i]*(.05 if k==0 else 1.3)),z+(0 if k==0 else rng.uniform(-.6,.6))) for i in range(n)])
    # Shared vertices form a closed core, preventing backface holes between detached strata.
    start=len(m.f);m.rows(rings,'Slate')
    for i in range(start,len(m.f)-2):m.m[i]=rng.choice(['Slate','StoneDark','Slate','Sandstone'])
    for i in range(n):
        a=tau*i/n;m.wedge(a+.007,a+tau/n-.007,32.8,33.98,-.80,-.06,rng.choice(STONE),.08)
    for i in range(22):
        a=tau*i/22+rng.uniform(-.08,.08);r=rng.uniform(24,30); x,y,_=radial(r,a,0,0); depth=rng.uniform(4.2,10)
        m.profile((x,y,0),[(-depth-5,.25),(-depth-1,rng.uniform(.8,1.6)),(-5,rng.uniform(1.2,3.1)),(-2,.8)],rng.choice(['Slate','StoneDark']),6,a,ridge=.14)
    return m



# ---------------------------------------------------------------------------
# Second-pass sculpted architecture and complete articulated character kit.
# All coordinates remain in the original physics envelopes. No collider meshes are exported.

def panel_prism(m,a,r,points,depth,mat):
    # Convex plane in tangent/Z, extruded towards the existing cylinder.
    n=len(points);vs=[radial(r-k,a,t,z) for k in (depth,0) for t,z in points]
    fs=[tuple(reversed(range(n))),tuple(range(n,2*n))]
    fs += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    m.add(vs,fs,mat)

def arched_panel(m,a,r,z,w,h,mat):
    arch=z+h-w
    pts=[(-w,z),(w,z),(w,arch)]+[(cos(i*pi/14)*w,arch+sin(i*pi/14)*w) for i in range(1,15)]
    panel_prism(m,a,r,pts,.09,mat)

def stone_arch(m,a,r,z,w,h,thickness=.16):
    top=z+h-w
    for s in (-1,1):
        for j in range(4):
            hh=(top-z)/4
            m.block(radial(r-.035,a,s*(w+thickness*.5),z+(j+.5)*hh), (thickness,.20,hh-.018),'Sandstone' if j%2 else 'StoneLight',.026,angle=a+pi/2)
    for i in range(9):
        a0=i*pi/9+.018;a1=(i+1)*pi/9-.018
        outer=w+thickness;inner=w
        pts=[(cos(a0)*inner,top+sin(a0)*inner),(cos(a0)*outer,top+sin(a0)*outer),(cos(a1)*outer,top+sin(a1)*outer),(cos(a1)*inner,top+sin(a1)*inner)]
        panel_prism(m,a,r+.03,pts,.18,'StoneLight' if i%3==0 else 'Sandstone')

def ornate_tower():
    m=Mesh('tower');rng=random.Random(593)
    m.profile((0,0,0),[(0,2.42),(.12,2.56),(.25,2.56),(.33,2.42),(.43,2.42),(.54,2.25),(.71,2.25),(.81,2.13)],'StoneDark',18)
    m.profile((0,0,0),[(.79,2.08),(4.64,2.08),(4.84,2.15)],'StoneDark',24)
    # Warm ashlar blocks with staggered courses; restrained variance, generous silhouettes.
    for j in range(7):
        z=.80+j*.53;n=14
        for i in range(n):
            a=tau*(i+(j%2)*.5)/n
            m.wedge(a+.008,a+tau/n-.008,2.03,2.20+rng.uniform(-.012,.027),z,z+.505,rng.choice(STONE),.027)
    # Four load-bearing pilasters framing the ornamental sealed panels.
    for i in range(8):
        a=tau*i/8; x,y,_=radial(2.04,a,0,0)
        m.profile((x,y,0),[(.43,.30),(.58,.37),(.72,.34),(.85,.28),(3.94,.22),(4.10,.31),(4.28,.36),(4.43,.37),(4.55,.30)],'StoneLight',8,a)
        for z in [.78,4.16]:m.profile((x,y,0),[(z,.28),(z+.035,.33),(z+.080,.28)],'Bronze',8,a)
        # narrow patinated band is set into the stone, rather than temporary neon.
        m.block(radial(2.22,a,0,3.26),(.19,.09,1.20),'DarkTeal',.017,angle=a+pi/2)
        m.tube([radial(2.30,a,0,2.63),radial(2.30,a,.08,2.83),radial(2.30,a,0,3.02),radial(2.30,a,-.08,2.83),radial(2.30,a,0,2.63)],.018,'Bronze',5)
    for i in range(4):
        a=tau*i/4+pi/8
        arched_panel(m,a,2.28,1.02,.70,2.85,'DarkTeal')
        stone_arch(m,a,2.34,1.02,.70,2.85,.15)
        facade_arch(m,a,2.393,1.13,.59,2.60,'Bronze',.031)
        rosette(m,a,2.40,2.39,.48,'Bronze')
        m.circle(radial(2.405,a,0,2.39),.31,.016,'Patina',(cos(a),sin(a),0),18)
        # engraved celestial spokes and lower bronze leaf motifs (all physically sealed).
        for side in (-1,1):
            pts=[radial(2.39,a,side*(.22+.08*sin(j*pi/8)),1.18+j*.065) for j in range(9)]
            m.tube(pts,.020,'Bronze',5)
            m.gem(radial(2.35,a,side*.61,3.61),.10,.19,'Rune',n=4)
            lantern(m,a+side*.37,2.38,2.63)
        m.block(radial(2.37,a,0,.84),(1.48,.14,.20),'StoneLight',.035,angle=a+pi/2)
    # Repeated stepped cornice, corbels, and carved band below the crown.
    m.profile((0,0,0),[(4.42,2.12),(4.57,2.22),(4.66,2.40),(4.77,2.45),(4.92,2.45),(5.00,2.35),(5.12,2.35)],'StoneLight',18)
    m.profile((0,0,0),[(4.97,2.35),(5.03,2.42),(5.10,2.42)],'Bronze',18)
    for i in range(12):
        a=tau*i/12;m.wedge(a-.11,a+.11,2.07,2.44,4.31,4.65,'Sandstone',.025)
        m.wedge(a-.095,a+.095,1.96,2.18,5.15,5.73,'StoneDark',.03)
        m.wedge(a-.12,a+.12,1.95,2.26,5.65,5.81,'StoneLight',.03)
    m.profile((0,0,0),[(5.10,1.91),(5.24,2.17),(5.41,2.06)],'DarkTeal',16)
    # Crown arms lock the animated orrery into the architecture.
    for side in (-1,1):
        a=pi/2 if side==1 else -pi/2
        pts=[radial(1.24,a,0,5.35),radial(1.18,a,0,5.77),radial(1.00,a,0,6.02),radial(.82,a,0,6.22)]
        m.tube(pts,[.18,.17,.13,.09],'Sandstone',8)
        m.tube([radial(1.34,a,0,5.38),radial(1.28,a,0,5.78),radial(1.10,a,0,6.05),radial(.91,a,0,6.23)],.037,'Bronze',6)
    m.profile((0,0,0),[(5.38,.76),(5.59,.91),(5.72,.58),(5.82,.41)],'Patina',12)
    return m

def tower_orrery():
    m=Mesh('tower_orrery')
    m.circle((0,0,0),.79,.047,'Bronze',(0,1,.40),32)
    m.circle((0,0,0),.66,.039,'Patina',(1,0,-.28),28)
    # Inlaid studs on the orbit instrument read at a distance.
    for i in range(8):
        a=tau*i/8;m.gem((cos(a)*.78,0,sin(a)*.78-.045),.048,.09,'Rune',n=4)
    return m

def tower_core():
    m=Mesh('tower_core');m.gem((0,0,-.43),.27,.86,'Crystal',n=6);return m

def refined_column():
    m=Mesh('column');rng=random.Random(161)
    m.profile((0,0,0),[(0,.81),(.10,.88),(.24,.88),(.33,.75),(.45,.72),(.53,.64)],'StoneDark',12)
    m.profile((0,0,0),[(.50,.64),(.61,.68),(.67,.55),(2.95,.47),(3.18,.55)],'Sandstone',14, smooth=True)
    # A handful of thick subtly chipped dressed stones: fewer triangles than the old repeated brick shaft.
    for j in range(4):
        z=.71+j*.59;r=.61-j*.037
        for i in range(6):
            a=tau*(i+(j%2)*.5)/6
            m.wedge(a+.012,a+tau/6-.012,r-.09,r,z,z+.56,rng.choice(STONE),.028)
    for i in range(2):
        m.tube([(cos(tau*j/36+i*pi)*(.624-.16*j/36),sin(tau*j/36+i*pi)*(.624-.16*j/36),.73+j*.068) for j in range(37)],.028,'Bronze',6)
    for z,r in [(0.59,.69),(3.13,.55)]:m.profile((0,0,0),[(z,r-.015),(z+.045,r),(z+.088,r-.015)],'Bronze',12)
    m.profile((0,0,0),[(3.17,.55),(3.25,.63),(3.32,.59),(3.47,.75),(3.63,.81),(3.75,.75),(3.94,.85),(4.0,.79)],'StoneLight',12)
    for i in range(4):
        a=tau*i/4+pi/4;m.block(radial(.67,a,0,3.57),(.32,.17,.29),'DarkTeal',.025,angle=a+pi/2)
        m.tube([radial(.765,a,-.10,3.58),radial(.765,a,0,3.68),radial(.765,a,.10,3.58),radial(.765,a,0,3.48)],.019,'Bronze',5,True)
    return m

def refined_wall():
    m=Mesh('wall');rng=random.Random(319)
    m.block((0,0,.13),(6.94,.96,.26),'StoneDark',.055)
    for row in range(5):
        z=.27+row*.385;count=6 if row%2==0 else 7
        widths=[rng.uniform(.86,1.15) for _ in range(count)];total=sum(widths);widths=[w/total*6.86 for w in widths]
        x=-3.43
        for i,w in enumerate(widths):
            h=.354-(.10 if row==4 and i in (1,4) else 0)
            m.block((x+w*.5,rng.uniform(-.012,.012),z+h*.5),(w-.027,.82+rng.uniform(-.035,.06),h),rng.choice(STONE),.065)
            x+=w
    m.block((0,0,2.17),(6.94,.95,.19),'StoneDark',.041)
    for i in range(6):
        x=-2.88+i*1.15;h=.25 if i in (1,4) else .35
        m.block((x,0,2.27+h*.5),(1.10,.98,h),'StoneLight',.06)
    # Strong corner and center piers; horizontal detail stays inside the wall collider.
    for side in (-1,1):
        for x in [-2.76,0,2.76]:
            m.block((x,side*.439,1.27),(.71,.08,.69),'DarkTeal',.043)
            m.circle((x,side*.49,1.27),.24,.025,'Bronze',(0,side,0),18)
            m.tube([(x,side*.50,1.52),(x+.16,side*.50,1.27),(x,side*.50,1.02),(x-.16,side*.50,1.27)],.028,'Rune',5,True)
        m.tube([(-3.37,side*.47,.52),(3.37,side*.47,.52)],.027,'Bronze',5)
    return m

def refined_sky_rock(ruin=False):
    m=Mesh('sky_ruin' if ruin else 'sky_rock');rng=random.Random(202 if ruin else 558);n=12
    shape=[rng.uniform(.76,1.24) for _ in range(n)]
    rings=[]
    for j,(z,r,ox,oy) in enumerate([(-2.3,.11,-.24,.03),(-1.63,.36,-.17,.07),(-.96,.76,-.08,0),(-.52,.88,.04,-.04),(-.18,1.02,0,0),(.02,.91,0,0)]):
        rings.append([(ox+cos(tau*i/n)*r*shape[i],oy+sin(tau*i/n)*r*shape[i],z+rng.uniform(-.13,.13) if j not in (0,5) else z) for i in range(n)])
    start=len(m.f);m.rows(rings,'Slate')
    for i in range(start,len(m.f)-2):m.m[i]=rng.choice(['Slate','StoneDark','Basalt','Sandstone'])
    m.m[-1]='Moss'
    for i in range(7):
        a=tau*i/7+rng.uniform(-.2,.2);x,y,_=radial(.68,a,0,0);depth=rng.uniform(.8,2.1)
        m.profile((x,y,0),[(-depth,.035),(-depth*.72,.18),(-.39,.30),(-.07,.22)],rng.choice(['Slate','Basalt','StoneDark']),5,a,ridge=.16)
    if ruin:
        # Multiple arch fragments on the skyline rather than a single simple hoop.
        for x in (-.68,-.15,.45):
            m.profile((x,.05,0),[(.04,.125),(.13,.17),(.55,.105),(.69,.15)],'Sandstone',8)
        for center in (-.415,.15):
            m.tube([(center+cos(pi-i*pi/10)*.265,.05,.68+sin(pi-i*pi/10)*.28) for i in range(11)],.070,'StoneLight',6)
        m.block((.48,.36,.23),(.32,.30,.43),'StoneDark',.025)
        m.block((-.42,-.39,.16),(.48,.26,.27),'Sandstone',.035)
    return m

def refined_cliff():
    m=cliff();rng=random.Random(204)
    # Vertical strata along the lip: irregular rock ribs and ancient runes hang below the floor.
    for i in range(32):
        a=tau*i/32+rng.uniform(-.045,.045);d=rng.uniform(2.8,7.3);x,y,_=radial(rng.uniform(30.0,32.3),a,0,0)
        m.profile((x,y,0),[(-d-.8,.12),(-d*.8,.65),(-d*.40,1.38),(-1.05,1.68),(-.62,1.56)],rng.choice(['Slate','StoneDark','Basalt']),6,a,ridge=.21)
    for i in range(4):
        a=tau*i/4+pi/8
        pts=[radial(33.6,a,0,-1.0),radial(33.15,a,.45,-1.70),radial(32.55,a,0,-2.40),radial(33.15,a,-.45,-1.70)]
        m.tube(pts,.055,'Rune',5,True)
        m.tube([radial(33.25,a,0,-2.55),radial(32.40,a,0,-3.65)],.04,'Rune',5)
    # Corbels and broken masonry are bonded to the hanging rock. They give the citadel an
    # architectural underside, rather than a plain floating cylinder, entirely below the play plane.
    for i in range(8):
        a=tau*i/8+.18
        m.wedge(a-.10,a+.10,31.6,33.87,-1.42,-.58,'StoneDark',.075)
        m.wedge(a-.072,a+.072,31.2,33.45,-2.16,-1.43,'Sandstone',.075)
        m.wedge(a-.043,a+.043,30.9,32.91,-2.82,-2.17,'StoneDark',.07)
    # Roots and a broken lip, entirely under the walkable disc.
    for i in range(4):
        a=tau*(i+.37)/4
        sway=rng.uniform(-.35,.35)
        m.tube([radial(33.15,a,0,-.85),radial(32.2,a,sway,-2.6),radial(30.8,a,sway*1.6,-4.8)],.038,'StoneDark',5)
    return m

def refined_staff():
    m=Mesh('staff')
    # Smooth carved wood with changing profile, wrapped grip, and warm bronze inlay.
    m.tube([(0,0,-.34),(.003,0,-.16),(-.008,0,.06),(.004,-.003,.27),(.006,-.004,.40),(0,0,.51)],[.028,.031,.027,.026,.024,.038],'Wood',12)
    m.profile((0,0,0),[(-.35,.031),(-.328,.044),(-.298,.035),(-.277,.028)],'Bronze',12)
    m.profile((0,0,0),[(-.14,.034),(-.12,.041),(.13,.039),(.16,.035)],'Leather',14)
    for i in range(8):
        z=-.10+i*.030;m.circle((0,0,z),.039,.004,'Iron',(0,0,1),12)
    for z in [.165,.36,.48]:
        m.profile((0,0,0),[(z,.029),(z+.012,.044),(z+.030,.046),(z+.046,.030)],'Bronze',14)
        m.profile((0,0,0),[(z+.015,.046),(z+.027,.047),(z+.029,.046)],'Patina',12)
    for s in (-1,1):
        pts=[(0,0,.50),(s*.037,0,.525),(s*.073,-.002,.563),(s*.108,0,.615),(s*.120,.002,.676),(s*.110,.003,.733),(s*.077,0,.781),(s*.042,-.005,.805),(s*.017,-.007,.807)]
        m.tube(pts,[.031,.040,.038,.034,.030,.024,.016,.010,.003],'Wood',12)
        m.tube([(x,y-.023,z) for x,y,z in pts],[.012,.017,.015,.013,.011,.008,.006,.004,.0018],'Bronze',8)
        # Deliberate carved scroll at the base of each crescent.
        m.circle((s*.043,-.033,.552),.025,.005,'Bronze',(0,1,0),12)
    m.circle((0,0,.568),.051,.009,'Patina',(0,0,1),20)
    m.circle((.035,0,.415),.025,.008,'Bronze',(1,0,0),14)
    # Organic fingers and cuff, smoothly shaded instead of boxes.
    m.sphere((-.043,.005,.015),(.046,.037,.055),'Skin',14,9)
    for i in range(4):
        z=-.052+i*.026;m.tube([(-.047,.017,z),(-.025,.037,z),(.017,.029,z),(.023,.001,z)],[.011,.013,.011,.009],'Skin',9)
    m.tube([(-.055,0,-.015),(-.10,.038,-.075),(-.17,.10,-.16)],[.043,.062,.077],'Cloth',12)
    return m

def staff_tassel():
    m=Mesh('staff_tassel')
    m.circle((0,0,-.014),.019,.006,'Bronze',(0,1,0),14)
    m.tube([(0,0,-.03),(.01,0,-.07),(0,0,-.10)],[.005,.006,.005],'Leather',6)
    m.sphere((0,0,-.11),(.016,.013,.021),'Bronze',10,6)
    for i in range(5):
        x=(i-2)*.010;m.tube([(0,0,-.13),(x,.005*sin(i),-.17),(x*1.3,.01*sin(i),-.24-random.Random(i+5).random()*.025)],[.009,.009,.004],'Cloth',6)
    return m

# Wizard kit uses local joint pivots and shared geometry. Godot drives articulated transforms from existing game states.
def wizard_torso():
    m=Mesh('wizard_torso')
    # Split layered coat; rounded shoulder-to-waist contour with sculpted asymmetrical drape.
    m.profile((0,0,0),[(.28,.35),(.38,.36),(.54,.33),(.73,.27),(.93,.25),(1.10,.32),(1.28,.36),(1.37,.27)],'TeamCloth',20,ell=(1,.72),ridge=.065,smooth=True)
    m.profile((0,0,0),[(.28,.35),(.31,.365),(.36,.36)],'TeamTrim',20,ell=(1,.72),ridge=.06,smooth=True)
    # Front tabard and side drape trim, engraved gold on dark fabric.
    pts=[(-.125,-.276,.34),(.125,-.276,.34),(.114,-.251,.58),(-.114,-.251,.58),(.103,-.224,.91),(-.103,-.224,.91)]
    m.add(pts,[(0,1,2,3),(3,2,4,5)],'DarkTeal')
    for s in (-1,1):
        m.tube([(s*.12,-.281,.34),(s*.105,-.251,.70),(s*.10,-.229,.91),(s*.18,-.286,1.14),(s*.14,-.25,1.34)],.014,'Bronze',7)
    m.profile((0,0,0),[(.83,.27),(.88,.277),(.96,.27)],'Leather',18,ell=(1,.78),smooth=True)
    m.block((0,-.229,.90),(.16,.045,.12),'Bronze',.014)
    m.block((-.24,-.04,.79),(.15,.14,.24),'Leather',.026,angle=.15)
    m.block((.24,-.055,.81),(.14,.13,.19),'Leather',.022,angle=-.16)
    # Short shoulder mantle; emblem and clasp make team contrast legible.
    m.profile((0,0,0),[(1.08,.35),(1.24,.405),(1.33,.36),(1.43,.21)],'TeamTrim',20,ell=(1,.75),ridge=.04,smooth=True)
    m.circle((0,-.315,1.22),.075,.012,'Bronze',(0,1,0),16)
    m.gem((0,-.326,1.18),.037,.09,'Rune',n=4)
    return m

def wizard_head():
    m=Mesh('wizard_head')
    # Local pivot at neck. Forward = -Y (glTF +Z in Godot).
    m.sphere((0,0,.10),(.088,.083,.105),'Skin',14,9)
    m.sphere((0,-.01,.247),(.174,.157,.204),'Skin',20,12)
    for s in (-1,1):
        m.sphere((s*.171,-.004,.232),(.037,.032,.071),'Skin',10,7)
        # Sheltered, narrower eyes and an inward-sloping brow: a veteran mage, not a school mascot.
        m.sphere((s*.064,-.151,.258),(.031,.013,.012),'Sclera',12,8)
        m.sphere((s*.064,-.162,.258),(.012,.009,.012),'Eye',10,7)
        m.tube([(s*.030,-.159,.278),(s*.067,-.161,.286),(s*.109,-.146,.296)],.013,'Hair',7)
    m.sphere((0,-.163,.219),(.040,.047,.066),'Skin',14,9)
    # Longer pointed beard with asymmetric curved locks, draping over the mantle.
    m.profile((0,-.131,0),[(-.174,.014),(-.117,.054),(-.042,.095),(.060,.128),(.164,.13)],'Hair',16,ell=(1,.55),ridge=.12,smooth=True)
    for i in range(5):
        x=(i-2)*.042;end_z=-.155+abs(i-2)*.032
        m.tube([(x,-.187,.143),(x*.94,-.203,.070),(x*.81+.008*sin(i),-.193,-.030),(x*.44,-.158,end_z)],[.010,.012,.010,.002],'Hair',7)
    for side in (-1,1):
        m.tube([(side*.016,-.188,.182),(side*.071,-.191,.168),(side*.128,-.156,.126)],[.019,.025,.004],'Hair',9)
        m.tube([(side*.153,-.04,.34),(side*.163,-.051,.212),(side*.145,-.108,.096)],[.039,.037,.015],'Hair',8)
    # Broad leather-cloth brim, hand-carved pleats, and metallic edge.
    rings=[]
    for z,r in [(.366,.22),(.392,.27),(.382,.420),(.413,.438),(.443,.407),(.446,.255),(.463,.224)]:
        rings.append([(cos(tau*i/24)*r,sin(tau*i/24)*r*.89,z+.016*sin(tau*i/24*2)+.008*sin(tau*i/24*5)) for i in range(24)])
    m.rows(rings,'TeamCloth',smooth=True)
    m.profile((0,0,0),[(.430,.236),(.464,.243),(.515,.234)],'Leather',20,smooth=True)
    m.block((0,-.238,.473),(.10,.045,.086),'Bronze',.012)
    m.gem((0,-.269,.44),.033,.075,'Rune',n=4)
    return m

def wizard_hat_tip():
    m=Mesh('wizard_hat_tip')
    # Local pivot at the top of the band, bent silhouette (animation is visual only).
    m.tube([(0,0,-.015),(.002,.006,.052),(.007,.014,.118),(.020,.026,.178),(.043,.045,.239),(.075,.060,.296),(.104,.076,.343),(.143,.089,.382),(.182,.097,.400),(.209,.098,.399)],[.227,.211,.190,.165,.140,.111,.082,.054,.024,.004],'TeamCloth',18)
    m.profile((0,0,0),[(-.025,.231),(.006,.236),(.025,.223)],'TeamTrim',18,smooth=True)
    return m

def wizard_cape():
    m=Mesh('wizard_cape');n=11
    rows=[]
    for j,(z,width,depth) in enumerate([(0,.33,.09),(-.22,.39,.15),(-.45,.38,.20),(-.68,.42,.26),(-.88,.43,.31)]):
        rows.append([(width*(2*i/(n-1)-1),depth+.035*cos(i*pi*.82+j*.5),z+.025*sin(i*1.8+j*.4)) for i in range(n)])
    front=[p for row in rows for p in row];N=len(front)
    vs=front+[(x,y+.022,z) for x,y,z in front];fs=[]
    for j in range(len(rows)-1):
        for i in range(n-1):
            f=(j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i)
            fs.extend([f,tuple(N+k for k in reversed(f))])
    perimeter=list(range(n))+[j*n+n-1 for j in range(1,len(rows))]+list(range(N-2,N-n-1,-1))+[j*n for j in range(len(rows)-2,0,-1)]
    for i,k in enumerate(perimeter):
        l=perimeter[(i+1)%len(perimeter)];fs.append((k,l,l+N,k+N))
    m.add(vs,fs,'TeamCloth',True)
    for i in (0,n-1):m.tube([row[i] for row in rows],.014,'TeamTrim',7)
    m.tube(rows[-1],.012,'Bronze',7)
    return m

def wizard_upper_arm():
    m=Mesh('wizard_upper_arm')
    m.tube([(0,0,.015),(0,0,-.105),(.015,-.01,-.205),(.012,-.025,-.31)],[.132,.134,.113,.098],'TeamCloth',14)
    m.profile((.005,0,0),[(-.075,.136),(-.048,.142),(-.025,.134)],'TeamTrim',12,smooth=True)
    return m

def wizard_forearm():
    m=Mesh('wizard_forearm')
    m.tube([(0,0,.02),(0,0,-.08),(.008,-.025,-.19),(.01,-.034,-.27)],[.102,.106,.098,.079],'TeamCloth',12)
    m.profile((.01,-.033,0),[(-.28,.079),(-.26,.095),(-.225,.095),(-.20,.087)],'Bronze',12,smooth=True)
    m.sphere((.01,-.035,-.315),(.082,.067,.085),'Skin',12,8)
    return m

def wizard_leg():
    m=Mesh('wizard_leg')
    m.tube([(0,0,.025),(0,0,-.16),(.005,.008,-.31),(0,.005,-.48)],[.122,.114,.093,.080],'TeamCloth',12)
    m.profile((0,0,0),[(-.49,.102),(-.43,.108),(-.29,.091)],'Leather',12,smooth=True)
    m.sphere((0,-.073,-.511),(.103,.163,.078),'Leather',14,8)
    m.profile((0,0,0),[(-.34,.095),(-.32,.105),(-.29,.097)],'Bronze',10)
    return m

def world_staff():
    m=Mesh('wizard_staff')
    m.tube([(0,0,-.65),(0,0,-.36),(.012,0,0),(-.01,0,.36),(0,0,.70)],[.040,.044,.041,.035,.054],'Wood',12)
    for z in [-.59,-.12,.24,.65]:m.profile((0,0,0),[(z,.043),(z+.025,.063),(z+.052,.062),(z+.076,.040)],'Bronze',12)
    m.profile((0,0,0),[(-.16,.052),(-.14,.058),(.13,.057),(.15,.052)],'Leather',12,smooth=True)
    for side in (-1,1):
        pts=[(0,0,.70),(side*.085,0,.77),(side*.137,0,.87),(side*.146,.009,.99),(side*.105,.006,1.10),(side*.045,0,1.14)]
        m.tube(pts,[.052,.051,.042,.031,.024,.004],'Wood',12)
        m.tube([(x,y-.024,z) for x,y,z in pts],[.017,.019,.016,.010,.007,.002],'Bronze',7)
    return m

def icepillar():
    m=Mesh('icepillar');rng=random.Random(81)
    m.profile((0,0,0),[(0,.77),(.15,.83),(.36,.71)],'Slate',8,ridge=.08)
    m.gem((0,0,.27),.64,4.15,'Ice',rot=.16,n=7)
    for i in range(4):
        a=tau*i/4+.35;m.gem(radial(.43,a,0,.18),.23,rng.uniform(1.25,2.4),'IceLight',a,n=5)
    for i in range(3):
        a=tau*i/3;m.tube([radial(.55,a,0,.53),radial(.58,a,.08,1.36),radial(.42,a,-.08,2.40)],.027,'Rune',5)
    return m

def basalt():
    m=Mesh('basalt');rng=random.Random(48)
    m.profile((0,0,0),[(0,.89),(.18,.97),(.44,.83)],'Basalt',8,ridge=.14)
    for i in range(5):
        a=tau*i/5;x,y,_=radial(.43,a,0,0);h=rng.uniform(2.6,4.4)
        m.profile((x,y,0),[(.29,.39),(.50,.43),(h-.38,.30),(h,.23)],'Basalt',6,a,ridge=.14)
        m.tube([radial(.72,a,0,.53),radial(.74,a,.07,1.15),radial(.69,a,-.08,1.82),radial(.57,a,.04,h-.48)],.022,'LavaRune',5)
    return m

def foliage_cluster(m,center,size,mat,rng,n=10,levels=6):
    # Each crown mass has a scalloped, irregular silhouette instead of an identical UV sphere.
    # The deliberately low segment count keeps the dense forest within its geometry budget.
    x,y,z=center;rx,ry,rz=size;phase=rng.uniform(0,tau)
    lobes=[rng.uniform(.72,1.22) for _ in range(n)]
    rings=[]
    for j in range(1,levels):
        t=pi*j/levels;shift=(j%2)*pi/n
        rings.append([(x+rx*sin(t)*cos(tau*i/n+phase+shift)*lobes[i]*rng.uniform(.94,1.05),y+ry*sin(t)*sin(tau*i/n+phase+shift)*lobes[i]*rng.uniform(.94,1.05),z-rz*cos(t)+rz*rng.uniform(-.10,.10)) for i in range(n)])
    m.rows(rings,mat,smooth=True)


def tree_model(big=False):
    m=Mesh('bigtree' if big else 'tree');rng=random.Random(183 if big else 45)
    h=14.0 if big else 7.5;r=2.4 if big else .60
    # Tapered, subtly leaning trunk, exposed roots, and asymmetrical spreading branches.
    trunk=[]
    for z,radius,dx,dy in [(0,r*.84,0,0),(.18,r,0,0),(h*.19,r*.72,.08*r,-.04*r),(h*.42,r*.56,.25*r,.10*r),(h*.70,r*.40,.10*r,.27*r),(h*.89,r*.22,-.12*r,.22*r),(h,r*.08,-.20*r,.16*r)]:
        trunk.append([(dx+cos(tau*i/10)*radius*(.88+.12*sin(i*2.2)),dy+sin(tau*i/10)*radius*(.88+.12*sin(i*2.2)),z) for i in range(10)])
    m.rows(trunk,'Bark',smooth=True)
    for i in range(5):
        a=tau*i/5+.12;m.tube([radial(r*.55,a,0,r*.19),radial(r*.82,a,0,r*.06),radial(r*.98,a,0,.02)], [r*.23,r*.15,r*.04],'Bark',7)
    spread=5.4 if big else 2.05
    for i in range(6):
        a=tau*i/6+rng.uniform(-.28,.28);origin=h*.50+rng.uniform(-.5,.6);z=h*.72+rng.uniform(-.8,.85)
        reach=spread*rng.uniform(.55,.79);end=radial(reach,a,0,z)
        m.tube([radial(r*.36,a,0,origin),radial(reach*.64,a,.10,z-.7),end],[r*.22,r*.13,r*.045],'Bark',8)
        for j in range(2):
            p=radial(reach*(.72+.36*j),a+.12*j,0,z+j*.62)
            foliage_cluster(m,p,(spread*rng.uniform(.40,.54),spread*rng.uniform(.30,.46),spread*rng.uniform(.30,.42)),'Leaf' if (i+j)%3 else 'LeafDark',rng)
    foliage_cluster(m,(-r*.16,r*.14,h*.89),(spread*.66,spread*.54,spread*.49),'Leaf',rng,12,7)
    if not big:
        for i in range(3):
            a=tau*i/3;m.gem(radial(spread*.7,a,0,h*.67),.10,.24,'Rune',n=4)
    return m

def boulder():
    m=Mesh('boulder');rng=random.Random(70);n=11
    radii=[rng.uniform(.78,1.2) for _ in range(n)]
    rings=[]
    for z,r in [(0,1.0),(.27,1.35),(1.10,1.38),(1.78,1.0),(2.14,.56)]:rings.append([(cos(tau*i/n)*r*radii[i],sin(tau*i/n)*r*radii[i]*.82,z+rng.uniform(-.1,.10) if z else 0) for i in range(n)])
    m.rows(rings,'Slate')
    for i in range(6):
        a=tau*i/6;m.sphere(radial(.78,a,0,1.76),(.42,.37,.17),'Moss',8,5)
    return m

def obelisk():
    m=Mesh('obelisk')
    m.profile((0,0,0),[(0,.78),(.14,.88),(.34,.82),(.43,.64)],'Slate',8)
    m.profile((0,0,0),[(.42,.63),(.55,.66),(1.38,.45),(1.52,.52)],'Sandstone',8)
    m.profile((0,0,0),[(1.42,.48),(1.53,.65),(1.65,.58)],'Bronze',8)
    for i in range(4):
        a=tau*i/4;pts=[radial(.44,a,0,1.63),radial(.51,a,0,1.91),radial(.42,a,0,2.37),radial(.26,a,0,2.60)]
        m.tube(pts,[.12,.105,.072,.023],'DarkTeal',8)
        m.tube([radial(.54,a,0,1.65),radial(.60,a,0,1.9),radial(.50,a,0,2.35)],.026,'Bronze',6)
        rosette(m,a,.59,.99,.22,'Bronze')
    return m


def append_part(dst,part,xf,matmap):
    # Keep original face topology/UV generation and per-face smooth flags; transform local joint geometry.
    offset=len(dst.v);dst.v.extend(tuple(xf @ Vector(v)) for v in part.v)
    dst.f.extend(tuple(offset+i for i in f) for f in part.f);dst.m.extend(matmap.get(k,k) for k in part.m);dst.sm.extend(part.sm)

def refined_statue():
    from mathutils import Matrix, Euler
    m=Mesh('statue')
    # Heavy hex/octagonal plinth with carved face ornaments.
    m.profile((0,0,0),[(0,.81),(.12,.87),(.23,.87),(.34,.76),(.56,.69),(.64,.77),(.75,.73),(.81,.65)],'StoneDark',8,pi/8)
    for i in range(4):
        a=tau*i/4-pi/2
        m.block(radial(.67,a,0,.43),(.61,.12,.43),'Sandstone',.04,angle=a+pi/2)
        rosette(m,a,.751,.43,.18,'Bronze')
    matmap={'TeamCloth':'Sandstone','TeamTrim':'StoneLight','Leather':'StoneDark','Hair':'StoneLight','Skin':'Sandstone','Sclera':'StoneLight','Eye':'StoneDark','DarkTeal':'Slate','Wood':'StoneDark','Iron':'StoneDark','Cloth':'StoneDark'}
    scale=1.11;root=Matrix.Translation(Vector((0,0,.77))) @ Matrix.Diagonal((scale,scale,scale,1))
    append_part(m,wizard_torso(),root,matmap)
    append_part(m,wizard_head(),root @ Matrix.Translation(Vector((0,0,1.385))),matmap)
    append_part(m,wizard_hat_tip(),root @ Matrix.Translation(Vector((0,0,1.885))),matmap)
    append_part(m,wizard_cape(),root @ Matrix.Translation(Vector((0,0,1.28))),matmap)
    # Boots and traditional sculpted pose, staff raised on one side, arcane light held in the other.
    for side in (-1,1):
        append_part(m,wizard_leg(),root @ Matrix.Translation(Vector((side*.14,.005,.57))),matmap)
        sh=root @ Matrix.Translation(Vector((side*.31,0,1.27))) @ Euler((-.30 if side==1 else -.80,side*.42,0),'XYZ').to_matrix().to_4x4()
        append_part(m,wizard_upper_arm(),sh,matmap)
        elbow=sh @ Matrix.Translation(Vector((0,-.025,-.30))) @ Euler((-1.05 if side==1 else -1.30,0,0),'XYZ').to_matrix().to_4x4()
        append_part(m,wizard_forearm(),elbow,matmap)
        hand=elbow @ Vector((.01,-.035,-.315))
        if side==1:
            append_part(m,world_staff(),Matrix.Translation(hand) @ Matrix.Diagonal((.80,.80,.80,1)),matmap)
            m.gem((hand.x,hand.y,hand.z+.65),.104,.30,'Rune',n=5)
        else:
            m.gem((hand.x,hand.y,hand.z+.18),.10,.36,'Rune',n=5)
    return m

def refined_crystal():
    m=Mesh('crystal');rng=random.Random(41)
    m.profile((0,0,0),[(0,.72),(.105,.78),(.20,.73),(.31,.64),(.37,.62)],'Slate',10)
    m.profile((0,0,0),[(.22,.70),(.27,.75),(.31,.70),(.35,.62)],'Bronze',12)
    for i in range(6):
        a=tau*i/6+.21;m.wedge(a-.18,a+.18,.34,.68,.31,.49,'Sandstone',.026)
        # narrow bronze prongs and angled-looking gem cluster.
        m.tube([radial(.59,a,0,.35),radial(.63,a,0,.54),radial(.53,a,0,.69)],.023,'Patina',5)
        m.gem(radial(.38,a,0,.43),rng.uniform(.12,.19),rng.uniform(.50,1.14),'Crystal',a,n=5)
    m.gem((0,0,.43),.34,1.74,'Crystal',n=6)
    return m

def refined_moss_cluster():
    m=Mesh('moss_cluster');rng=random.Random(912)
    for i in range(15):
        a=rng.uniform(0,tau);d=rng.uniform(.01,.19);x=cos(a)*d;y=sin(a)*d;h=rng.uniform(.06,.19);w=rng.uniform(.013,.033)
        vx,vy=cos(a)*w,sin(a)*w; sx,sy=-sin(a)*h*.52,cos(a)*h*.52
        # Bent blade with a ridge; two-sided triangles, visually fuller than single spikes.
        vs=[(x-vx,y-vy,0),(x+vx,y+vy,0),(x+vx*.72+sx*.35,y+vy*.72+sy*.35,h*.53),(x+sx,y+sy,h),(x-vx*.72+sx*.35,y-vy*.72+sy*.35,h*.53),(x+sx*.38,y+sy*.38-.006,h*.51)]
        fs=[(0,1,5),(1,2,5),(2,3,5),(3,4,5),(4,0,5)]
        m.add(vs,fs+[tuple(reversed(f)) for f in fs],'Moss')
    return m



def rubble_cluster():
    m=Mesh('rubble_cluster');rng=random.Random(820)
    # Broken pavers, flat on the ground. Same five blocks, so the instance budget holds.
    for i in range(5):
        a=tau*i/5+rng.uniform(-.25,.25);d=rng.uniform(.06,.32);h=rng.uniform(.022,.055)
        m.block((cos(a)*d,sin(a)*d,h*.5),(rng.uniform(.16,.40),rng.uniform(.10,.24),h),'Sandstone',.010,angle=a+rng.uniform(-.35,.35))
    return m

def courtyard_arcade():
    from mathutils import Matrix
    m=Mesh('arcade');rng=random.Random(808)
    # Remnant of a cloister, not a generic wall. Sealed bays are readable as solid reliefs.
    m.block((0,0,.12),(6.98,1.30,.24),'StoneDark',.055)
    m.block((0,0,.30),(6.90,1.21,.16),'Sandstone',.04)
    for row in range(4):
        widths=[1.38,1.38,1.38,1.38,1.38] if row%2==0 else [.69,1.38,1.38,1.38,1.38,.69]
        x=-3.45;z=.40+row*.585
        for w in widths:
            m.block((x+w*.5,0,z+.277),(w-.025,1.02,.554),rng.choice(STONE),.035)
            x+=w
    for x in [-3.14,-1.05,1.05,3.14]:
        m.block((x,0,.46),(.54,1.26,.28),'StoneDark',.035)
        m.block((x,0,1.67),(.38,1.17,2.20),'StoneLight',.033)
        m.block((x,0,2.72),(.63,1.27,.25),'Sandstone',.05)
    for side in (-1,1):
        a=side*pi/2
        for x in [-2.12,0,2.12]:
            sub=Mesh('relief')
            arched_panel(sub,a,.565,.55,.71,1.89,'DarkTeal')
            facade_arch(sub,a,.601,.52,.79,2.02,'Bronze',.024)
            # The dark arch contains a carved solid stone closure, never an illusory walkable hole.
            sub.tube([radial(.616,a,0,1.77),radial(.616,a,.25,1.47),radial(.616,a,0,1.17),radial(.616,a,-.25,1.47)],.024,'Bronze',5,True)
            sub.gem(radial(.619,a,0,1.38),.085,.19,'Rune',n=4)
            append_part(m,sub,Matrix.Translation(Vector((x,0,0))),{})
    m.block((0,0,2.91),(6.94,1.29,.23),'StoneDark',.045)
    for x,h in [(-2.95,.19),(-1.40,.26),(0,.12),(1.5,.24),(2.96,.16)]:
        m.block((x,0,3.02+h*.5),(.68,1.15,h),'StoneLight',.045)
    return m


def oath_shrine():
    m=Mesh('shrine');a=-pi/2
    # Sealed sanctuary facade, stacked sandstone plinth, bronze dedication and broken roof.
    m.block((0,0,.11),(2.99,2.09,.22),'StoneDark',.06)
    m.block((0,0,.33),(2.77,1.90,.22),'Sandstone',.055)
    m.block((0,.04,1.72),(2.62,1.63,2.60),'Slate',.08)
    for x in (-1.13,1.13):
        m.block((x,-.04,.55),(.60,2.02,.26),'StoneDark',.07)
        m.block((x,-.05,1.80),(.46,1.86,2.24),'Sandstone',.055)
        m.block((x,0,2.92),(.69,1.99,.24),'StoneLight',.055)
        m.block((x,0,3.13),(.76,2.02,.18),'StoneDark',.03)
        # Warm votive lights, carved capped bronze relief.
        m.block((x,-.98,1.71),(.23,.09,.47),'Bronze',.027)
        m.block((x,-1.028,1.72),(.13,.035,.32),'Amber',.018)
    arched_panel(m,a,.92,.48,.76,2.33,'DarkTeal')
    stone_arch(m,a,.96,.48,.76,2.33,.14)
    facade_arch(m,a,1.018,.53,.64,2.12,'Bronze',.026)
    rosette(m,a,1.028,1.61,.40,'Bronze')
    m.block((0,0,3.12),(2.94,2.06,.25),'StoneLight',.07)
    m.block((0,0,3.36),(2.51,1.72,.24),'StoneDark',.07)
    m.block((-.86,.25,3.52),(.43,.50,.22),'Sandstone',.045)
    m.block((.87,-.16,3.53),(.43,.51,.24),'StoneLight',.045)
    m.gem((0,-.82,3.30),.18,.35,'Rune',n=4)
    # Engraving on the rear, visible when approached from the edge.
    rosette(m,pi/2,.88,1.67,.41,'Patina')
    return m


def shattered_parapet():
    m=Mesh('parapet');rng=random.Random(393)
    m.block((0,0,.11),(3.98,1.08,.22),'StoneDark',.045)
    for i in range(6):
        x=-1.65+i*.66
        m.block((x,0,.46),(.635,.99,.46),'Sandstone' if i%2 else 'StoneDark',.055)
    for i,x in enumerate([-1.54,-.52,.55,1.58]):
        h=[.41,.26,.47,.34][i]
        m.block((x,.012,.69+h*.5),(.88,.91,h),rng.choice(STONE),.07)
    for x in [-1.47,-.46,.56,1.58]:
        m.block((x,0,1.19),(.84,1.07,.20),'StoneLight',.065,angle=rng.uniform(-.025,.025))
    for side in (-1,1):
        m.block((0,side*.505,.63),(.56,.075,.43),'DarkTeal',.035)
        m.tube([(-.23,side*.55,.63),(0,side*.55,.80),(.23,side*.55,.63),(0,side*.55,.46)],.025,'Bronze',5,True)
        m.gem((0,side*.569,.56),.06,.14,'Rune',n=4)
    return m


def ritual_reliquary():
    m=Mesh('reliquary')
    m.profile((0,0,0),[(0,.87),(.13,.93),(.25,.91),(.38,.68),(.54,.62)],'Slate',12)
    m.profile((0,0,0),[(.48,.61),(.62,.63),(1.13,.46),(1.23,.52),(1.32,.61)],'Sandstone',10)
    m.profile((0,0,0),[(1.25,.59),(1.39,.69),(1.50,.58),(1.58,.50)],'Bronze',12)
    # Four carved bronze ribs cradle a floating amber crystal. It is a ritual focus, not a mana pickup.
    for i in range(4):
        a=tau*i/4+pi/4
        pts=[radial(.49,a,0,1.46),radial(.69,a,0,1.74),radial(.61,a,0,2.18),radial(.36,a,0,2.48),radial(.14,a,0,2.58)]
        m.tube(pts,[.11,.103,.082,.056,.022],'DarkTeal',8)
        m.tube([radial(.58,a,0,1.56),radial(.75,a,0,1.77),radial(.68,a,0,2.17),radial(.40,a,0,2.46)],.023,'Bronze',6)
        m.gem(radial(.55,a,0,.81),.076,.22,'Rune',n=4)
    m.circle((0,0,2.56),.24,.028,'Bronze',n=18)
    return m


def broken_ruin():
    m=Mesh('ruin');rng=random.Random(1241)
    # A low shattered barricade, intentionally climbable. Every face stays inside the box footprint.
    m.block((0,0,.11),(3.39,1.16,.22),'StoneDark',.055)
    widths=[.75,.88,.92,.70];x=-1.625
    for i,w in enumerate(widths):
        m.block((x+w*.5,0,.41),(w-.028,1.04,.37),rng.choice(STONE),.065)
        x+=w
    for x,y,w,h in [(-1.12,.03,.97,.57),(-.10,-.025,1.04,.45),(.94,.035,.93,.60)]:
        m.block((x,y,.60+h*.5),(w,.94,h),'Sandstone' if x<0 else 'StoneLight',.086,angle=rng.uniform(-.018,.018))
    m.block((-.93,.04,1.20),(.68,.90,.30),'StoneDark',.08,angle=.045)
    # Shallow engraved bronze insets survive on the central and side stones.
    for side in (-1,1):
        m.block((-.1,side*.53,.73),(.60,.055,.41),'DarkTeal',.035)
        m.tube([(-.37,side*.574,.74),(-.1,side*.574,.89),(.17,side*.574,.74),(-.1,side*.574,.59)],.018,'Bronze',5,True)
        m.gem((-.10,side*.578,.68),.06,.13,'Rune',rot=pi/4,n=4)
    return m


def fracture_chunk():
    # Unit stone with chipped bevels, shared by every simulated debris piece.
    m=Mesh('fracture_chunk')
    m.block((0,0,0),(.96,.96,.96),'Sandstone',.13)
    return m


def hanging_vine():
    # Attachment at z=0. The mass hangs below the walk plane; Godot places it under the lip.
    m=Mesh('hanging_vine');rng=random.Random(441)
    for i in range(2):
        x=rng.uniform(-.16,.16);y=rng.uniform(-.06,.06)
        pts=[(x,y,.02),(x+rng.uniform(-.05,.1),y+rng.uniform(-.06,.06),-.48),(x+rng.uniform(-.18,.16),y,-1.15),(x+rng.uniform(-.22,.12),y,-1.82)]
        m.tube(pts,[.042,.028,.016,.007],'StoneDark' if i==0 else 'Moss',5)
    m.tube([(.04,-.02,-.08),(.14,.05,-.62),(-.02,.08,-1.28)],[.014,.01,.005],'Moss',4)
    return m


def orbit_chip():
    # A small fragment. Instances live outside the playable disc and cast no shadow.
    m=Mesh('orbit_chip');rng=random.Random(903)
    m.block((0,0,0),(.72,.42,.22),'Slate',.035,angle=.28)
    m.block((.1,.04,.08),(.34,.2,.14),'StoneDark',.025,angle=-.36)
    return m


def rim_post():
    # A broken baluster, short enough that the fall line stays readable.
    m=Mesh('rim_post')
    m.block((0,0,.14),(.26,.2,.28),'Sandstone',.028)
    m.block((.015,.008,.3),(.16,.12,.1),'StoneLight',.018,angle=.18)
    return m


def fallen_block():
    m=Mesh('fallen_block')
    m.block((0,0,.04),(.52,.3,.08),'Sandstone',.018,angle=.22)
    return m


def rim_crystal():
    m=Mesh('rim_crystal')
    m.gem((0,0,.02),.08,.2,'Crystal',n=5)
    return m


def sky_chain():
    # Unit catenary along X, sagging down. Godot scales it between distant islands.
    m=Mesh('sky_chain')
    pts=[(-.5+i/6.0,0,-.16*sin(pi*i/6.0)) for i in range(7)]
    m.tube(pts,.011,'Iron',5)
    return m


def mist_fall():
    # A thin sheet under the lip. Godot swaps in a fade shader; the mesh stays collision-free.
    m=Mesh('mist_fall')
    w,h=1.6,3.4
    vs=[(-w*.5,0,0),(w*.5,0,0),(w*.5,0,-h),(-w*.5,0,-h)]
    m.add(vs,[(0,1,2),(0,2,3),(0,2,1),(0,3,2)],'Slate')
    return m


def main():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    materials=make_materials(); builders=[ornate_tower,tower_orrery,tower_core,refined_column,refined_wall,refined_statue,refined_crystal,refined_staff,staff_tassel,refined_cliff,refined_sky_rock,lambda:refined_sky_rock(True),refined_moss_cluster,rubble_cluster,hanging_vine,orbit_chip,rim_post,fallen_block,rim_crystal,sky_chain,mist_fall,wizard_torso,wizard_head,wizard_hat_tip,wizard_cape,wizard_upper_arm,wizard_forearm,wizard_leg,world_staff,icepillar,basalt,lambda:tree_model(False),lambda:tree_model(True),boulder,obelisk,broken_ruin,fracture_chunk,courtyard_arcade,oath_shrine,shattered_parapet,ritual_reliquary]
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
