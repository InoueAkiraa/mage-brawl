"""Original suspended limestone ruins, carved arches, ivy and bronze mechanisms.
All geometry is Blender-authored and verified by FBX roundtrip."""
from pathlib import Path
import sys,math,random,json,bpy
from math import pi,tau,sin,cos
sys.path.insert(0,str(Path(__file__).parent))
from glacier_production import Mesh,make_materials,groups,radial,ashlar_block,stats
from adapt_environment_library import simplify,clean,uv_world
STONE="SkyMasonry";TRIM="SkyCarvedStone";DARK="SkyCliffDeep";ROCK="SkyCliff";GOLD="SkyBronze";MOSS="SkyMoss";ROOT="SkyRoot";RUNE="SkyRune"

def vine(m,pts,seed,thickness=.045):
    rng=random.Random(seed);m.tube(pts,thickness,ROOT,6)
    for j,p in enumerate(pts[:-1]):
        # Small succulent ivy leaves as real folded triangles. No billboard texture.
        x,y,z=p;sign=-1 if j%2 else 1;s=rng.uniform(.075,.13)
        vs=[(x,y,z),(x+sign*s*1.6,y-.025,z+s*.75),(x+sign*s*2.2,y-.04,z),(x+sign*s*1.3,y-.022,z-s*.75),(x+sign*s,y-.04,z)]
        m.add(vs,[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],MOSS,True)

def ivy_cluster(variant):
    rng=random.Random(1400+variant);m=Mesh("Hanging ivy with actual stems and folded leaves")
    for k in range(7):
        x=(k-3)*.31+rng.uniform(-.11,.11);depth=rng.uniform(2.0,3.85)
        points=[(x+.14*sin(j*.46+k),-.05+.115*cos(j*.52+k),-j*depth/14) for j in range(15)]
        m.tube(points,.027,ROOT,5)
        for j in range(2,14):
            px,py,pz=points[j];side=-1 if (j+k)%2 else 1
            size=rng.uniform(.10,.19);c=(px+side*.13,py-.055,pz+.03)
            # Broad pointed heart-shaped leaves on a branch, folded central rib.
            vs=[(px,py,pz),(c[0]+side*size*.38,c[1],c[2]+size*.61),
                (c[0]+side*size*1.48,c[1]-.05,c[2]+size*.04),
                (c[0]+side*size*.46,c[1],c[2]-size*.68),
                (c[0],c[1]-.09,c[2])]
            m.add(vs,[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],"SkyIvySun" if j%3==0 else "SkyIvyShade",True)
    return {m.name:m}

def winch():
    # The axle and moving wheel are separate nodes with a real pivot. The
    # damage top owns the wheel; the scene binds rotation to carrier offset.
    g=groups();base,low,mid,top=g.values()
    for z,r,h,mat in [(.10,.79,.20,DARK),(.27,.75,.15,STONE),(.39,.64,.12,TRIM)]:
        base.profile((0,0,0),[(z-h/2,r*.97),(z+h/2,r)],mat,8,pi/8)
    low.block((0,0,.57),(1.18,.94,.28),STONE,.055)
    for side in (-1,1):
        low.block((side*.56,0,.83),(.21,.63,.66),GOLD,.034)
        mid.block((side*.54,0,1.24),(.19,.38,.62),ROOT,.045)
        mid.tube([(side*.53,-.30,.64),(side*.43,-.24,1.03),(side*.28,-.10,1.40)],.055,GOLD,7)
        mid.tube([(side*.53,.30,.64),(side*.43,.24,1.03),(side*.28,.10,1.40)],.055,GOLD,7)
    top.profile((0,0,0),[(1.14,.17),(1.35,.20),(1.48,.17)],GOLD,10,pi/10)
    top.gem((0,-.37,1.36),.10,.22,RUNE,n=5)
    wheel=Mesh("WinchWheelPivot")
    for face in (-1,1):
        wheel.circle((0,face*.27,0),.60,.061,GOLD,normal=(0,1,0),n=32)
        wheel.circle((0,face*.30,0),.43,.035,GOLD,normal=(0,1,0),n=28)
        wheel.circle((0,face*.31,0),.19,.054,TRIM,normal=(0,1,0),n=18)
        for i in range(8):
            a=i*tau/8
            wheel.tube([(.15*cos(a),face*.30,.15*sin(a)),(.56*cos(a),face*.27,.56*sin(a))],.044,GOLD,6)
        for i in range(16):
            a=i*tau/16
            wheel.gem((.62*cos(a),face*.27,.62*sin(a)),.046,.13,GOLD,a,n=5)
    for i in range(8):
        a=i*tau/8
        wheel.tube([(.43*cos(a),-.26,.43*sin(a)),(.43*cos(a),.26,.43*sin(a))],.038,ROOT,5)
    wheel.tube([(0,-.42,0),(0,.42,0)],.14,GOLD,12)
    return g,wheel

def banner(m,c,w,h,seed):
    rng=random.Random(seed);x,y,z=c;rows=[]
    for j in range(13):
        t=j/12;span=w*(.50-.12*t**5)
        rows.append([(x+a*span,y+.065*sin(a*4+t*4)+.13*t*t,z-h*t+.10*t**5*(1-abs(a))) for a in (-1,-.85,0,.85,1)])
    vs=[p for row in rows for p in row];fs=[]
    for j in range(12):
        for k in range(4):fs.append((j*5+k,j*5+k+1,(j+1)*5+k+1,(j+1)*5+k))
    m.add(vs,fs,"SkyBanner",True)
    for k in (0,4):m.tube([row[k] for row in rows],.015,GOLD,5)
    m.tube(rows[-1],.016,GOLD,5)
    m.tube([(x-w*.64,y,z+.05),(x+w*.64,y,z+.05)],.047,GOLD,8)
    m.tube([(x,y-.12,z-h*.28),(x+w*.21,y-.11,z-h*.49),(x,y-.07,z-h*.68),(x-w*.21,y-.11,z-h*.49),(x,y-.12,z-h*.28)],.024,GOLD,5)
    m.tube([(x,y-.12,z-h*.37),(x,y-.12,z-h*.59)],.022,RUNE,5)

def cliff(variant):
    rng=random.Random(912+variant*273);m=Mesh("Limestone strata and hanging roots")
    n=21;profiles=[rng.uniform(.84,1.17) for i in range(n)]
    layers=[(-8.7,.93 if variant==0 else .43,.55),(-7.1,1.61 if variant==0 else 1.07,.76),(-5.5,1.93 if variant==0 else 1.63,.94),(-3.7,2.16,1.16),(-2.04,2.43,1.25),(-1.04,2.62,1.31),(-.42,2.67,1.28),(0,2.60,1.22)]
    rings=[]
    for j,(z,rx,ry) in enumerate(layers):
        rings.append([(cos(k*tau/n)*rx*profiles[k]*(1+.04*sin(j+k)),sin(k*tau/n)*ry*profiles[k],z+rng.uniform(-.15,.14)*(j!=len(layers)-1)) for k in range(n)])
    st=len(m.f);m.rows(rings,ROCK)
    for j in range(st,len(m.f)-2):
        layer=(j-st)//n
        if layer==0 or layer==2 and j%3==0:m.m[j]=DARK
        elif layer==5 and j%4!=0:m.m[j]=STONE
        elif (j-st)%n%9==3:m.m[j]=TRIM
    m.m[-1]=STONE
    # Plate-like geological protrusions; each closes in an irregular cap.
    for k in range(6):
        x=(k-2.5)*.75+rng.uniform(-.12,.10);y=-.97+rng.uniform(-.12,.08);h=rng.uniform(3.1,6)
        data=[(-h,.11),(-h*.68,.30),(-h*.36,.42),(-.52,.50),(-.21,.34)]
        m.profile((x,y,0),data,ROCK if k%3 else DARK,6,pi/6+k*.35,ridge=.13,ell=(1,.83))
    # Diagonal splintered strata break the long straight plank silhouette.
    for k in range(5):
        x=(k-2)*.91+rng.uniform(-.13,.13);z=rng.uniform(-3.2,-1.3);h=rng.uniform(1.3,2.8)
        m.profile((x,-1.12,0),[(z-h,.13),(z-h*.44,.38),(z,.55),(z+.24,.25)],TRIM if k%2 else ROCK,7,pi/7+k*.19,ridge=.18)
    # Fine weathered seams and moss ledges below actual walking lip.
    for j in range(3):
        z=-.62-j*1.35
        m.tube([(x,-1.27+.10*cos(x*2.3),z+.10*sin(x*2+j)) for x in (-2.08,-1.5,-.78,0,.72,1.48,2.06)],.025,DARK,5)
    for k in range(4):
        x=(k-1.5)*1.15;y=-1.26;h=rng.uniform(1.7,4.3)
        pts=[(x+.11*sin(j*.91+k),y+.04*j,-.18-j*h/8) for j in range(9)]
        vine(m,pts,variant*71+k,.044)
    for k in range(4):
        x=(k-1.5)*1.03+rng.uniform(-.18,.18);r=rng.uniform(.22,.42);z=rng.uniform(-.18,-.045)
        m.profile((x,-1.15,z),[(-.42,r*.43),(-.22,r),(-.08,r*.90),(.004,r*.63)],MOSS,9,pi/9,ridge=.16,ell=(1,.48),smooth=True)
    return {m.name:m}

def pier():
    rng=random.Random(2671);g=groups();base,low,mid,top=g.values()
    for z,r,h,mat in [(.12,.94,.24,DARK),(.35,.96,.24,TRIM),(.57,.80,.20,STONE),(.73,.71,.15,GOLD)]:
        base.profile((0,0,0),[(z-h*.5,r*.97),(z+h*.5,r)],mat,10,pi/10)
    for m,z0,z1,r0,r1 in [(low,.80,2.13,.67,.60),(mid,2.13,4.05,.60,.59),(top,4.05,4.83,.59,.77)]:
        m.profile((0,0,0),[(z0,r0),(z0+.11,r0+.04),(z1-.10,r1),(z1,r1+.04)],STONE,10,pi/10)
        for k in range(5):
            a=k*tau/5
            m.block(radial((r0+r1)*.49,a,0,(z0+z1)/2),(.16,.18,z1-z0-.10),TRIM,.032,angle=a+pi/2)
            m.tube([radial((r0+r1)*.51+.035,a,.02,z0+.13),radial((r0+r1)*.52+.035,a,.02,z1-.13)],.022,GOLD,5)
            if m is mid:m.gem(radial(.64,a,0,z0+.20),.078,.28,RUNE,a,n=5)
        for z in (z0+.1,z1-.08):
            m.profile((0,0,0),[(z-.06,r0+.04),(z+.065,r0+.075)],TRIM,10,pi/10)
    for z,r,h,key in [(4.71,.82,.19,TRIM),(4.90,.96,.18,STONE),(5.08,.93,.18,TRIM),(5.26,.78,.18,GOLD)]:
        top.profile((0,0,0),[(z-h*.5,r*.97),(z+h*.5,r)],key,10,pi/10)
    for k in range(3):
        a=k*tau/3+.50
        pts=[radial(.68+.06*sin(j*.5),a,.12*sin(j*.8+k),4.78-j*.30) for j in range(7)]
        vine(top,pts,111+k,.038)
    return g

def vault():
    rng=random.Random(941);m=Mesh("Carved limestone vault")
    # Thick layered arch, genuine opening with individual ashlars and bevels.
    for j in range(15):
        a=(j+.025)*pi/15;b=(j+.975)*pi/15
        r0=2.5;r1=3.14+(.16 if j==7 else .05*sin(j*2.1))
        def q(r,t,y):return (r*cos(t),y,r*sin(t))
        for face in (-1,1):
            # Separate raised carved bands on both sides.
            m.rows([[q(r0+.08,a,face*.49),q(r0+.08,b,face*.49),q(r1-.11,b,face*.49),q(r1-.11,a,face*.49)],
                    [q(r0+.12,a,face*.60),q(r0+.12,b,face*.60),q(r1-.15,b,face*.60),q(r1-.15,a,face*.60)]],TRIM if j%4==0 else STONE)
        m.rows([[q(r0,a,-.46),q(r0,b,-.46),q(r1,b,-.46),q(r1,a,-.46)],
                [q(r0,a,.46),q(r0,b,.46),q(r1,b,.46),q(r1,a,.46)]],STONE)
        if j%3==1:
            for face in (-1,1):m.tube([q(r1-.23,a,face*.64),q(r1-.18,(a+b)*.5,face*.64),q(r1-.23,b,face*.64)],.043,GOLD,5)
    for face in (-1,1):
        m.tube([(cos(j*pi/40)*2.61,face*.64,sin(j*pi/40)*2.61) for j in range(41)],.039,GOLD,6)
    # Crown and flanking greenery add a specific silhouette.
    m.block((0,0,3.21),(.78,1.26,.38),TRIM,.055)
    m.gem((0,-.68,2.91),.17,.55,RUNE,n=5)
    for side in (-1,1):
        px=side*2.03;z=2.42
        m.block((px,0,z+.40),(.58,.88,.58),STONE,.045,angle=0)
        pts=[(px+side*j*.115,-.65+.027*sin(j),z-j*.18) for j in range(9)]
        vine(m,pts,134+side,.040)
    banner(m,(-1.21,-.25,2.0),.83,1.68,73)
    return {m.name:m}

def relic():
    g=groups();base,low,mid,top=g.values()
    for z,r,h,mat in [(.09,.86,.18,DARK),(.27,.84,.18,STONE),(.45,.69,.18,TRIM),(.58,.62,.12,GOLD)]:
        base.profile((0,0,0),[(z-h*.5,r*.98),(z+h*.5,r)],mat,12,pi/12)
    low.profile((0,0,0),[(.59,.59),(.73,.53),(.90,.43)],STONE,10,pi/10)
    for k in range(3):
        a=k*tau/3
        low.gem(radial(.43,a,0,.63),.14,.56,"AstralCrystal",a,n=5)
    mid.circle((0,0,.96),.53,.046,GOLD,n=32)
    mid.gem((0,0,.83),.28,.79,"AstralCrystal",pi/6,n=6)
    top.gem((0,0,1.43),.33,1.12,"AstralCrystal",pi/6,n=6)
    for k in range(3):
        a=k*tau/3
        top.tube([radial(.47,a,0,1.05),radial(.49,a,0,1.29),radial(.37,a,0,1.46)],.034,GOLD,6)
    return g

def scenic(variant):
    rng=random.Random(881+variant);m=Mesh("Entire layered floating island")
    n=24;shape=[rng.uniform(.86,1.18) for _ in range(n)]
    rings=[]
    for j,(z,rx,ry) in enumerate([(-11,.44,.34),(-8.8,1.65,1.37),(-6.3,3.0,2.2),(-4.1,4.4,3.2),(-2,5.65,3.77),(-.45,6.0,4.0),(0,5.8,3.8)]):
        rings.append([(cos(k*tau/n)*rx*shape[k],sin(k*tau/n)*ry*shape[k],z+.18*sin(k*2.1+j)*(j!=6)) for k in range(n)])
    m.rows(rings,ROCK)
    for j in range((len(rings)-1)*n):
        if j//n==0 or j%7==0:m.m[j]=DARK
    m.m[-1]=MOSS
    # Irregular breakwater pillars and horizontal strata.
    for k in range(8):
        a=k*tau/8;rr=5.1+rng.uniform(-.17,.19);h=rng.uniform(3.9,7.4)
        m.profile((cos(a)*rr,sin(a)*rr*.70,0),[(-h,.19),(-h*.64,.42),(-h*.31,.63),(-.35,.75),(-.12,.54)],ROCK,6,a,ridge=.12)
    for k in range(7):
        a=k*tau/7;pt=(cos(a)*5.5,sin(a)*3.5,0)
        vine(m,[(pt[0]+.10*sin(j),pt[1]+.04*cos(j),-.10-j*.39) for j in range(6)],441+k,.064)
    # A second set of lower terraces and broken side walls gives each island
    # an authored ruin silhouette rather than an empty circular slab.
    for k in range(6):
        a=k*tau/6+.13;x=cos(a)*5.1;y=sin(a)*3.15
        m.block((x,y,.18),(.76,.64,.39),"SkyMasonryMoss" if k%2==0 else STONE,.05,a)
        pts=[(x+.20*sin(j*.65+k),y+.10*cos(j*.54),-.10-j*.31) for j in range(10)]
        vine(m,pts,700+variant*30+k,.054)
    for side in (-1,1):
        x=side*4.1;y=.89 if variant!=1 else -.65
        m.block((x,y,.35),(1.15,1.08,.53),STONE,.07)
        h=1.9 if variant==2 else 1.15
        m.profile((x,y,0),[(.56,.48),(.75,.42),(.75+h,.35),(.88+h,.52)],TRIM,8,pi/8)
        m.block((x,y,.95+h),(.81,.72,.28),"SkyMasonryMoss",.045)
    # Actual raised terraces and stairway in the distant ruin silhouette.
    m.block((0,.40,.25),(8.5,4.3,.50),STONE,.10)
    for j in range(5):
        m.block((0,-3.32+j*.52,.09+j*.14),(3.15,.62,.18),TRIM,.038)
    m.block((0,.58,.80),(6.2,3.1,.62),TRIM,.08)
    for side in (-1,1):
        x=side*2.40
        for z,r,h,mat in [(1.18,.72,.31,DARK),(1.45,.61,.24,TRIM),(2.69,.47,2.25,STONE),(3.92,.68,.26,TRIM)]:
            m.profile((x,.64,0),[(z-h*.5,r*.97),(z+h*.5,r)],mat,8,pi/8)
    if variant!=1:
        for j in range(11):
            a=(j+.05)*pi/11;b=(j+.95)*pi/11
            def q(r,t,y):return (cos(t)*r,y+.64,4.04+sin(t)*r)
            m.rows([[q(2.01,a,-.38),q(2.01,b,-.38),q(2.64,b,-.38),q(2.64,a,-.38)],
                    [q(2.01,a,.38),q(2.01,b,.38),q(2.64,b,.38),q(2.64,a,.38)]],STONE if j%4 else TRIM)
        banner(m,(-.99,.14,5.25),.65,1.28,391)
        m.gem((0,.64,4.52),.23,.81,RUNE,n=5)
        m.circle((0,.64,4.96),.72,.045,GOLD,normal=(0,1,0),n=24)
        if variant==2:
            for j in range(7):
                a=(j+.07)*pi/12;b=(j+.93)*pi/12
                def q2(r,t,y):return (cos(t)*r+1.9,y-1.28,2.85+sin(t)*r)
                m.rows([[q2(1.45,a,-.30),q2(1.45,b,-.30),q2(1.94,b,-.30),q2(1.94,a,-.30)],
                        [q2(1.45,a,.30),q2(1.45,b,.30),q2(1.94,b,.30),q2(1.94,a,.30)]],TRIM)
    else:
        for x in (-2.4,2.4):
            m.block((x,.64,4.31),(1.15,1.25,.53),TRIM,.055)
        for j in range(4):
            x=-2.4+j*1.38;z=1.38;jitter=rng.uniform(.25,1.1)
            m.block((x,1.65,z+jitter*.5),(1.25,.72,jitter),STONE,.085)
        m.block((-.97,.62,1.47),(1.17,1.14,.36),TRIM,.055)
        m.gem((-.97,.62,1.67),.21,.69,RUNE,n=5)
    return {m.name:m}

def export(out,report):
    out=Path(out);out.mkdir(parents=True,exist_ok=True);rows=[]
    def fresh():bpy.ops.wm.read_factory_settings(use_empty=True)
    def finish(name,budget,staged=False):
        before=stats();p=out/(name+".fbx")
        bpy.ops.export_scene.fbx(filepath=str(p),object_types={"MESH","EMPTY"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
        fresh();bpy.ops.import_scene.fbx(filepath=str(p));after=stats()
        if after["degenerate_triangles"] or not after["uv"] or not after["normals_finite"] or after["triangles"]>budget:raise ValueError((name,after,budget))
        if staged and not all(bpy.data.objects.get(k) for k in ("RuinBase","DamageLower","DamageMiddle","DamageTop")):raise ValueError("Lost stage "+name)
        if abs(before["triangles"]-after["triangles"])>2:raise ValueError((name,before["triangles"],after["triangles"]))
        rows.append({"output":p.name,"triangles":after["triangles"],"pre_export_triangles":before["triangles"],"uv":True,"normals_finite":True,"degenerate_triangles":0,"materials":after["materials"],"roundtrip":"pass"})
        print("SKY PRODUCTION PASS",name,after["triangles"],flush=True)
    jobs=[("hero_sky_pier",pier,8500,True),("hero_sky_relic",relic,3500,True),("hero_sky_winch",winch,5500,True),("sky_carved_vault",vault,6000,False)]
    jobs += [(f"sky_limestone_cliff_{i+1}",lambda i=i:cliff(i),3500,False) for i in range(2)]
    jobs += [(f"sky_scenic_island_{i+1}",lambda i=i:scenic(i),9000,False) for i in range(3)]
    jobs += [(f"sky_hanging_ivy_{i+1}",lambda i=i:ivy_cluster(i),2500,False) for i in range(2)]
    for name,fn,budget,staged in jobs:
        fresh();mats=make_materials()
        for key,src in [(STONE,"Sandstone"),(TRIM,"StoneLight"),(DARK,"Slate"),(ROCK,"Sandstone"),(GOLD,"Bronze"),(MOSS,"Moss"),(ROOT,"Wood"),(RUNE,"Rune"),("SkyBanner","Cloth"),("AstralCrystal","Crystal"),("SkyMasonryMoss","Moss"),("SkyIvySun","Leaf"),("SkyIvyShade","LeafDark")]:
            mats[key]=mats[src].copy();mats[key].name=key
        result=fn()
        if name=="hero_sky_winch":
            group,wheel=result
            for m in group.values():m.obj(mats)
            ob=wheel.obj(mats);ob.parent=bpy.data.objects["DamageTop"];ob.location.z=1.38
        else:
            for m in result.values():m.obj(mats)
        finish(name,budget,staged)
    Path(report).write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":export(*sys.argv[sys.argv.index("--")+1:])
