"""Reference-led original basalt sanctuary, architectural kit and volcanic geology.
All models are Blender meshes and are validated after FBX re-import; material
names resolve to existing audited CC0 textures or original Unity shaders."""
from pathlib import Path
import json,math,random,sys,bpy
from math import pi,tau,sin,cos,exp,sqrt,atan2
sys.path.insert(0,str(Path(__file__).parent))
from glacier_production import Mesh, make_materials, groups, noise, radial, panel_prism, facade_arch, arched_panel, ashlar_block, stats
ROCK="VolcanicRock";STONE="VolcanicMasonry";TRIM="VolcanicTrim";DARK="VolcanicRecess";GOLD="VolcanicBronze";FIRE="TempleRuneFire";LAVA="MoltenFissure";ASH="VolcanicAsh"

def banner(m, x, y, z, length, width, face):
    """Real tapered, draped cloth, border and an original flame glyph."""
    sections=12
    rows=[]
    for i in range(sections+1):
        t=i/sections;w=width*(.5-.11*t**4)
        rows.append([(x+w*a,y+face*(.042*sin(a*5+t*3)+.08*t*t),z-length*t+.11*t**6*(1-abs(a))) for a in (-1,-.85,0,.85,1)])
    vs=[p for row in rows for p in row]
    faces=[]
    for i in range(sections):
        for k in range(4):
            faces.append((i*5+k,i*5+k+1,(i+1)*5+k+1,(i+1)*5+k))
    m.add(vs,faces,"VolcanicBanner",True)
    # Closed slender golden border, hem and a diamond/ember motif.
    for k in (0,4):m.tube([row[k] for row in rows],.014,GOLD,5)
    m.tube(rows[-1],.014,GOLD,5)
    m.tube([(x,y+face*.11,z-.30*length),(x+width*.22,y+face*.12,z-.50*length),(x,y+face*.15,z-.73*length),(x-width*.22,y+face*.12,z-.50*length),(x,y+face*.11,z-.30*length)],.022,GOLD,5)
    m.tube([(x,y+face*.17,z-.43*length),(x,y+face*.18,z-.61*length)],.025,FIRE,5)
    m.tube([(x-width*.70,y,z+.04),(x+width*.70,y,z+.04)],.05,GOLD,8)

def courses(m,w,d,z0,z1,rng):
    count=max(1,round((z1-z0)/.53))
    for i in range(count):
        h=(z1-z0)/count;z=z0+(i+.5)*h;n=5+i%2
        for face in (-1,1):
            for k in range(n):
                x=-w*.5+(k+.5)*w/n
                ashlar_block(m,(x,face*d*.44,z),(w/n-.028,.22,h-.035),rng.choice([STONE,STONE,STONE,DARK,TRIM]),.049,0,rng)

def gate():
    rng=random.Random(7061);g=groups();base,low,mid,top=g.values()
    # The reliquary is a solid cover volume. Recessed door relief, not false passage.
    for z,w,d,h,mat in [(.13,8.72,2.34,.26,DARK),(.42,8.34,2.25,.28,STONE),(.68,8.06,2.21,.22,TRIM),(.87,7.96,2.12,.16,GOLD)]:
        base.block((0,0,z),(w,d,h),mat,.065)
    for m,z0,z1,w,d in [(low,.95,3.07,7.74,1.75),(mid,3.07,6.08,7.52,1.62),(top,6.08,6.85,6.74,1.58)]:
        m.block((0,0,(z0+z1)/2),(w,d,z1-z0),DARK,.055)
        courses(m,w,d,z0,z1,rng)
    # Layered side pylons, chiseled flutes, capital and two crowns.
    for x in (-3.24,3.24):
        for m,z0,z1,hw in [(low,.95,3.07,.94),(mid,3.07,6.08,.78),(top,6.08,7.15,.74)]:
            m.block((x,0,(z0+z1)/2),(hw,2.12,z1-z0),STONE,.10)
            for f in (-1,1):
                for dx in (-.24,.24):m.block((x+dx,f*1.09,(z0+z1)/2),(.13,.15,z1-z0-.11),TRIM,.027)
        for z,m in [(1.02,low),(2.90,low),(5.86,mid),(6.93,top)]:
            m.block((x,0,z),(1.15,2.30,.23),TRIM,.05)
            m.block((x,0,z+.14),(1.07,2.28,.065),GOLD,.015)
        top.profile((x,0,0),[(7.02,.64),(7.28,.49),(7.78,.30),(8.17,.13),(8.24,.045)],STONE,6,pi/6,ell=(.86,1.27))
        for f in (-1,1):banner(mid,x,f*1.18,5.56,2.16,.68,f)
    # Tall ogive in front, ornamental ribs/cast-bronze jamb bordering a sealed door.
    for a in (-pi/2,pi/2):
        arched_panel(low,a,1.01,1.05,1.67,2.15,DARK)
        arched_panel(mid,a,.94,3.00,1.71,2.76,DARK)
        facade_arch(mid,a,1.10,3.0,1.58,2.79,TRIM,.20)
        facade_arch(mid,a,1.23,3.03,1.43,2.61,GOLD,.075)
        for f in (-1,1):
            for m,z0,z1 in ((low,1.03,3.03),(mid,3.03,4.20)):
                m.block(radial(1.08,a,f*1.58,(z0+z1)/2),(.25,.29,z1-z0),TRIM,.048,angle=a+pi/2)
            low.tube([radial(1.13,a,f*.22,1.23),radial(1.13,a,f*.22,2.88)],.032,GOLD,5)
        # Tall copper flame glyph etching in the central door.
        for m,z0,z1 in ((low,1.32,2.91),(mid,3.07,4.13)):
            m.tube([radial(1.18,a,0,z0),radial(1.18,a,.14,z0+.23),radial(1.18,a,0,z1)],.052,FIRE,5)
        # Central diamond-shaped ritual seal in a recessed bronze face.
        cz=5.12
        diamond=[(0,cz-.85),(.76,cz),(0,cz+.85),(-.76,cz)]
        panel_prism(mid,a,1.16,diamond,.12,GOLD)
        inner=[(0,cz-.62),(.55,cz),(0,cz+.62),(-.55,cz)]
        panel_prism(mid,a,1.26,inner,.07,DARK)
        for r,w,mat in ((1.30,.55,TRIM),(1.37,.43,FIRE)):
            mid.tube([radial(r,a,x*(w/.55),cz+(z-cz)*(w/.55)) for x,z in inner],.050,mat,6,True)
        # Large broken bronze halo and original crucible motif: a distant
        # readable landmark, not a tiny generic vertical glowing stripe.
        for start in (.12,pi+.12):
            pts=[radial(1.25,a,cos(start+j*(pi-.24)/28)*1.15,cz+sin(start+j*(pi-.24)/28)*.93) for j in range(29)]
            mid.tube(pts,.070,GOLD,7)
        for sign in (-1,1):
            mid.tube([radial(1.38,a,sign*.94,cz-.35),radial(1.39,a,sign*.73,cz-.61),radial(1.38,a,sign*.40,cz-.77)],.042,FIRE,5)
        mid.gem(radial(1.40,a,0,cz-.36),.19,.73,FIRE,a,n=5)
    # Stepped central gable with a tall basalt crown, irregular setbacks and fire-lit seams.
    for z,w,d,h,mat in [(6.60,6.25,1.91,.35,TRIM),(6.87,4.88,1.85,.25,GOLD),(7.11,4.51,1.67,.30,STONE),(7.52,3.67,1.52,.57,STONE),(8.02,2.70,1.44,.50,STONE),(8.48,1.83,1.22,.43,STONE)]:
        top.block((0,0,z),(w,d,h),mat,.085)
    top.profile((0,0,0),[(8.55,.72),(8.75,.63),(9.06,.37),(9.45,.06)],DARK,8,pi/8,ell=(1,.72))
    for a in (-pi/2,pi/2):
        for sign in (-1,1):
            top.tube([radial(.99,a,sign*2.70,6.77),radial(.97,a,sign*1.88,7.43),radial(.80,a,sign*1.16,8.04),radial(.68,a,sign*.49,8.56)],.048,GOLD,6)
        top.gem(radial(.96,a,0,7.10),.19,.98,FIRE,n=5)
    return g

def column(variant=0):
    rng=random.Random(821+variant);g=groups();base,low,mid,top=g.values()
    base.profile((0,0,0),[(0,.82),(.10,1.0),(.26,.94),(.42,.80),(.60,.69)],DARK,8,pi/8)
    base.profile((0,0,0),[(.48,.77),(.60,.79),(.72,.70)],TRIM,8,pi/8)
    for m,z0,z1,r0,r1 in [(low,.72,2.04,.69,.62),(mid,2.04,4.07,.62,.55),(top,4.07,4.93,.55,.74)]:
        m.profile((0,0,0),[(z0,r0),(z0+.13,r0+.045),(z1-.12,r1),(z1,r1+.035)],STONE,8,pi/8,ridge=.045)
        n=max(1,round((z1-z0)/.55))
        for j in range(n):
            z=z0+(j+.5)*(z1-z0)/n;rr=r0+(r1-r0)*(j+.5)/n
            for k in range(4):
                a=k*pi/2+pi/4
                m.block(radial(rr*.96,a,0,z),(.24,.16,(z1-z0)/n-.035),rng.choice([ROCK,STONE,TRIM]),.025,angle=a+pi/2)
        for k in range(4):
            a=k*pi/2
            m.tube([radial(r0+.01,a,0,z0+.11),radial((r0+r1)*.5+.025,a,0,(z0+z1)/2),radial(r1+.02,a,0,z1-.10)],.024,GOLD if variant else DARK,5)
    top.profile((0,0,0),[(4.81,.64),(4.96,.81),(5.13,.91),(5.33,.91),(5.43,.78)],TRIM,8,pi/8)
    top.profile((0,0,0),[(5.33,.91),(5.43,.86),(5.48,.80)],GOLD,8,pi/8)
    if variant:
        for face in (-1,1):banner(mid,0,face*.71,3.89,1.95,.58,face)
        top.profile((0,0,0),[(5.48,.67),(5.65,.64),(5.94,.42),(6.10,.09)],STONE,8,pi/8)
    else:
        # Weathered basalt break, not every column a perfectly prismatic cylinder.
        for j in range(3):
            a=j*tau/3+.24;top.gem(radial(.38,a,0,5.39),.19,rng.uniform(.16,.44),ROCK,a,n=5)
    return g

def cliff(variant):
    rng=random.Random(4022+variant);m=Mesh("Basalt strata and cooled columns")
    n=19;shape=[rng.uniform(.84,1.12) for _ in range(n)]
    rings=[]
    levels=[(-9.2,.43,.46),(-7.5,1.15,.72),(-5.8,1.83,1.02),(-3.6,2.31,1.17),(-1.88,2.52,1.26),(-.68,2.65,1.30),(-.22,2.68,1.25),(0,2.58,1.20)]
    for j,(z,rx,ry) in enumerate(levels):
        rings.append([(cos(k*tau/n)*rx*shape[k],sin(k*tau/n)*ry*shape[k],z+rng.uniform(-.20,.17)*(j!=len(levels)-1)) for k in range(n)])
    start=len(m.f);m.rows(rings,ROCK)
    for f in range(start,len(m.f)-2):
        j=(f-start)//n
        m.m[f]=ASH if j in (1,5) else DARK if j==0 else ROCK
    m.m[-1]=ASH
    # Columnar basalt extrusions run down the face. Rifts are lit from the exposed
    # caldera BELOW the walking mesh, never a fictitious hazard on safe paving.
    for k in range(7):
        x=(k-3)*.66+rng.uniform(-.12,.12);y=-1.05+rng.uniform(-.15,.10);rr=rng.uniform(.27,.44);depth=rng.uniform(3.6,6.5)
        m.profile((x,y,0),[(-depth,.10),(-depth*.72,rr*.70),(-depth*.40,rr),(-.52,rr*.96),(-.20,rr*.75)],ROCK,6,pi/6+k*.21,ridge=.08)
    for k in range(2):
        x=(-1.15 if k==0 else 1.10)+rng.uniform(-.14,.14)
        pts=[(x+.14*sin(j*1.8+variant),-1.29+max(0,j-4)*.16,-.44-j*.90) for j in range(8)]
        m.tube(pts,[.036,.06,.067,.049,.061,.08,.087,.044],LAVA,5)
    for k in range(3):
        z=-1.27-k*1.34
        m.tube([(x,-1.26+.08*cos(x*2),z+.14*sin(x*2.5+k)) for x in (-2.0,-1.4,-.68,0,.72,1.36,1.95)],.022,DARK,5)
    return {m.name:m}

def massif(variant,active=False):
    m=Mesh("Active eroded caldera" if active else "Volcanic massif")
    seed=718+variant*71
    peaks=[(-.55,.1,.64,.64,.78),(.05,-.03,1.04,.82,.86),(.67,.18,.78,.50,.64)]
    if variant==1:peaks=[(-.62,-.12,.84,.61,.70),(-.06,.13,.71,.69,.70),(.48,-.07,1.12,.71,.82)]
    def height(x,y):
        a=atan2(y,x);r=sqrt(x*x+y*y)
        if active:
            r2=sqrt((x*.96)**2+(y*1.13)**2)
            base=max(0,1-r2*(1.02+.13*sin(a*7)+.055*sin(a*15)))**1.17
            # Actual concave bowl and irregular lip, not a pointed cone.
            base-=.225*exp(-(r2/.14)**2)
            base+=.07*exp(-((r2-.19)/.055)**2)
        else:
            base=0
            for cx,cy,h,rx,ry in peaks:
                dx=(x-cx)/rx;dy=(y-cy)/ry;aa=atan2(dy,dx)
                d=sqrt(dx*dx+dy*dy)*(1+.16*sin(aa*5+cx*3)+.09*cos(aa*11))
                base=max(base,h*max(0,1-d*.82)**1.1)
        rib=abs(sin(a*10+r*7+noise(x*5,y*5,seed)*2))
        rough=noise(x*16,y*16,seed+1)*.65+noise(x*38,y*38,seed+2)*.35
        env=max(0,min(1,(1-abs(x))/.15,(1-abs(y))/.15))
        return max(0,(base*(.82+.15*rib)+base*(rough-.5)*.105)*env)
    n=81 if active else 47;v=[]
    for j in range(n):
        for i in range(n):
            x=i/(n-1)*2-1;y=j/(n-1)*2-1;v.append((x,y,height(x,y)))
    faces=[];mats=[]
    for j in range(n-1):
        for i in range(n-1):
            k=j*n+i;row=[(k,k+1,k+n+1),(k,k+n+1,k+n)]
            for f in row:
                x=sum(v[i][0] for i in f)/3;y=sum(v[i][1] for i in f)/3;h=sum(v[i][2] for i in f)/3
                a=atan2(y,x);r=sqrt(x*x+y*y)
                # Three nonuniform luminous streams cut down the vent flanks;
                # all triangles remain part of the actual mountain surface.
                stream=min(abs(math.atan2(sin(a-t-.15*sin(r*15+v0)),cos(a-t-.15*sin(r*15+v0)))) for v0,t in enumerate((-1.15,.65,2.7)))
                molten=active and (r<.116 or (r>.16 and r<.72 and stream<.060+.035*sin(r*22)**2))
                mat=LAVA if molten else ASH if (noise(x*12,y*10,seed+3)>.58 and h>.18) else DARK if h<.14 else ROCK
                mats.append(mat);faces.append(f)
    m.add(v,faces,ROCK,True);m.m[:]=mats
    return {m.name:m}

def export(out,report):
    out=Path(out);out.mkdir(parents=True,exist_ok=True);rows=[]
    jobs=[("hero_volcano_gateway",gate,25000),("hero_volcano_column",column,7500),("hero_volcano_ward",lambda:column(1),9500)]
    jobs += [(f"volcano_basalt_cliff_{i+1}",lambda i=i:cliff(i),4500) for i in range(2)]
    jobs += [(f"volcano_massif_{i+1}",lambda i=i:massif(i),5000) for i in range(2)]
    jobs += [("volcano_active_caldera",lambda:massif(3,True),13500)]
    for name,fn,budget in jobs:
        bpy.ops.wm.read_factory_settings(use_empty=True);mats=make_materials()
        for key,src in [(ROCK,"Slate"),(STONE,"StoneDark"),(TRIM,"StoneLight"),(DARK,"Slate"),(GOLD,"Bronze"),(FIRE,"Rune"),(LAVA,"Rune"),(ASH,"StoneDark"),("VolcanicBanner","Cloth")]:
            mats[key]=mats[src].copy();mats[key].name=key
        gs=fn()
        for mesh in gs.values():mesh.obj(mats)
        before=stats();dst=out/(name+".fbx")
        bpy.ops.export_scene.fbx(filepath=str(dst),object_types={"MESH"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
        bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(dst));after=stats()
        if after["degenerate_triangles"] or not after["uv"] or not after["normals_finite"] or after["triangles"]>budget:raise ValueError((name,after,budget))
        assert before["triangles"]==after["triangles"]
        rows.append({"output":dst.name,"groups":list(gs),"triangles":after["triangles"],"uv":after["uv"],"normals_finite":after["normals_finite"],"degenerate_triangles":0,"materials":after["materials"],"roundtrip":"pass"})
        print("VOLCANO PRODUCTION PASS",name,after["triangles"],flush=True)
    Path(report).write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":export(*sys.argv[sys.argv.index("--")+1:])
